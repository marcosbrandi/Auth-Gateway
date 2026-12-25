using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using AuthGateway.Domain;
using AuthGateway.Infrastructure;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using OpenIddict.Abstractions;

namespace AuthGateway.Issuer;

/// <summary>
/// The central OP session (item 4): 8 hours idle, 7 days absolute. The
/// browser cookie carries the raw session id inside the protected ticket;
/// the database stores only its SHA-256 hash, so a database leak does not
/// hand out usable session ids.
/// </summary>
public static class CentralSession
{
    public const string Scheme = "AuthGatewaySession";
    public const string CookieName = "auth-gateway.session";
    public static readonly TimeSpan IdleLifetime = TimeSpan.FromHours(8);
    public static readonly TimeSpan AbsoluteLifetime = TimeSpan.FromDays(7);

    public static string NewSessionId() =>
        Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(32));

    public static string Hash(string sessionId) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(sessionId))).ToLowerInvariant();

    public static async Task<(Account Account, OpSession Session, string SessionId)> CreateAsync(
        AuthGatewayDbContext db, Account account, CancellationToken cancellationToken,
        ExternalIdentity? externalIdentity = null, Provider? provider = null,
        DateTimeOffset? authenticatedAt = null)
    {
        var now = DateTimeOffset.UtcNow;
        // Honest freshness (item 8G): the session authentication time is the
        // provider's validated auth_time when present, never silently "now"
        // for an old upstream SSO. Idle/absolute ceilings still run from
        // session creation. A future auth_time beyond clock skew is capped.
        var authTime = authenticatedAt is { } claimed && claimed < now
            ? claimed
            : now;
        var sessionId = NewSessionId();
        var session = new OpSession
        {
            SessionIdHash = Hash(sessionId),
            AccountId = account.Id,
            State = OpSessionState.Active,
            AuthenticatedAt = authTime,
            LastActivityAt = now,
            IdleExpiresAt = now + IdleLifetime,
            AbsoluteExpiresAt = now + AbsoluteLifetime
        };
        db.OpSessions.Add(session);
        var authenticationEvent = new AuthenticationEvent
        {
            OpSessionId = session.Id,
            ExternalIdentityId = externalIdentity?.Id,
            ProviderId = provider?.Id,
            EventType = "sign-in",
            AuthenticatedAt = authTime,
            Result = "success"
        };
        db.AuthenticationEvents.Add(authenticationEvent);
        if (externalIdentity is not null || provider is not null)
        {
            // The session depends on this identity/provider: unlinking or
            // disabling it revokes the sessions that came from it (item 8).
            db.AuthenticationEventDependencies.Add(new AuthenticationEventDependency
            {
                AuthenticationEventId = authenticationEvent.Id,
                ExternalIdentityId = externalIdentity?.Id,
                ProviderId = provider?.Id,
                Purpose = "sign-in"
            });
        }
        await db.SaveChangesAsync(cancellationToken);
        return (account, session, sessionId);
    }

    public static ClaimsPrincipal PrincipalFor(Account account, OpSession session, string sessionId, string displayName)
    {
        var identity = new ClaimsIdentity(Scheme);
        identity.AddClaim(new Claim(OpenIddictConstants.Claims.Subject, account.Subject));
        identity.AddClaim(new Claim("sid", sessionId));
        identity.AddClaim(new Claim(OpenIddictConstants.Claims.AuthenticationTime,
            session.AuthenticatedAt.ToUnixTimeSeconds().ToString()));
        identity.AddClaim(new Claim(OpenIddictConstants.Claims.Name, displayName));
        return new ClaimsPrincipal(identity);
    }

    public static AuthenticationProperties PropertiesFor(OpSession session) => new()
    {
        IsPersistent = true,
        IssuedUtc = session.CreatedAt,
        ExpiresUtc = session.AbsoluteExpiresAt,
        AllowRefresh = false
    };

    /// <summary>
    /// Resolves the cookie principal to a live central session, enforcing the
    /// idle and absolute ceilings and touching activity. Returns null when
    /// there is no usable session; the caller decides between sign-in
    /// redirect and a protocol error.
    /// </summary>
    public static async Task<(Account Account, OpSession Session, string SessionId)?> ResolveAsync(
        HttpContext context, AuthGatewayDbContext db, CancellationToken cancellationToken)
    {
        var result = await context.AuthenticateAsync(Scheme);
        if (!result.Succeeded || result.Principal is null)
        {
            return null;
        }
        var subject = result.Principal.FindFirstValue(OpenIddictConstants.Claims.Subject);
        var sessionId = result.Principal.FindFirstValue("sid");
        if (string.IsNullOrEmpty(subject) || string.IsNullOrEmpty(sessionId))
        {
            return null;
        }
        var hash = Hash(sessionId);
        var session = await db.OpSessions.SingleOrDefaultAsync(s => s.SessionIdHash == hash, cancellationToken);
        var now = DateTimeOffset.UtcNow;
        if (session is null || session.State != OpSessionState.Active ||
            now >= session.IdleExpiresAt || now >= session.AbsoluteExpiresAt)
        {
            if (session is { State: OpSessionState.Active })
            {
                session.State = OpSessionState.Expired;
                session.TerminatedAt = now;
                await db.SaveChangesAsync(cancellationToken);
            }
            return null;
        }
        var account = await db.Accounts.SingleOrDefaultAsync(a => a.Id == session.AccountId, cancellationToken);
        // Pending is the new-account quarantine (item 6): the session is
        // real, but closed clients and sensitive scopes stay out of reach
        // until verification passes. Suspended/Closed never resolve.
        if (account is null || account.Subject != subject ||
            account.Status is not (AccountStatus.Active or AccountStatus.Pending))
        {
            return null;
        }
        // Touch at most once a minute: writing on every authorize makes
        // parallel requests from the same browser collide on the xmin
        // concurrency token. A lost race is harmless — the other request
        // already extended the idle ceiling.
        if (now - session.LastActivityAt >= TimeSpan.FromMinutes(1))
        {
            session.LastActivityAt = now;
            var idle = now + IdleLifetime;
            session.IdleExpiresAt = idle < session.AbsoluteExpiresAt ? idle : session.AbsoluteExpiresAt;
            try
            {
                await db.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                db.Entry(session).State = EntityState.Detached;
            }
        }
        return (account, session, sessionId);
    }

    /// <summary>Checks a session id coming from a token principal (refresh).</summary>
    public static async Task<bool> IsLiveAsync(
        AuthGatewayDbContext db, string? sessionId, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(sessionId))
        {
            return false;
        }

        var hash = Hash(sessionId);
        var session = await db.OpSessions.AsNoTracking()
            .SingleOrDefaultAsync(item => item.SessionIdHash == hash, cancellationToken);
        return IsLive(session);
    }

    /// <summary>Checks the persisted liveness of a session already resolved by its internal ID.</summary>
    public static async Task<bool> IsLiveAsync(
        AuthGatewayDbContext db, Guid sessionId, CancellationToken cancellationToken)
    {
        var session = await db.OpSessions.AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == sessionId, cancellationToken);
        return IsLive(session);
    }

    private static bool IsLive(OpSession? session)
    {
        var now = DateTimeOffset.UtcNow;
        return session is { State: OpSessionState.Active } &&
               now < session.IdleExpiresAt && now < session.AbsoluteExpiresAt;
    }

    public static async Task TerminateAsync(
        AuthGatewayDbContext db, OpSession session, CancellationToken cancellationToken)
    {
        session.State = OpSessionState.Revoked;
        session.TerminatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Sign-out-everywhere (items 4 and 9): terminates every live central
    /// session of the account, not just the browser asking. The caller saves.
    /// </summary>
    public static async Task<IReadOnlyList<OpSession>> TerminateAllAsync(
        AuthGatewayDbContext db, Guid accountId, CancellationToken cancellationToken)
    {
        var sessions = await db.OpSessions
            .Where(s => s.AccountId == accountId && s.State == OpSessionState.Active)
            .ToListAsync(cancellationToken);
        var now = DateTimeOffset.UtcNow;
        foreach (var session in sessions)
        {
            session.State = OpSessionState.Revoked;
            session.TerminatedAt = now;
        }
        return sessions;
    }
}
