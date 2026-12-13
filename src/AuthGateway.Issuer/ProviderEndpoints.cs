using System.Security.Claims;
using System.Text.Json;
using AuthGateway.Domain;
using AuthGateway.Infrastructure;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace AuthGateway.Issuer;

/// <summary>
/// Hosted sign-in through upstream providers (items 6, 7 and 8). What the
/// login page offers is the intersection global (enabled instance) ∩ client
/// (server-side provider allowlist) ∩ user (linked identity not disabled or
/// unlinked, when the account is known from the central session cookie).
/// The callback re-checks every layer: a hand-crafted start request gains
/// nothing. Identity is the exact (iss, sub) pair, never email. A first
/// sign-in creates the account in quarantine (Pending): open clients only,
/// no closed client and no sensitive scope until verification passes.
/// </summary>
public static class ProviderEndpoints
{
    private const string FlowCookiePrefix = "auth-gateway.provider-flow";
    private static readonly TimeSpan FlowLifetime = TimeSpan.FromMinutes(10);

    private sealed record ProviderFlow(
        string ProviderKey, string State, string Nonce, string CodeVerifier,
        string ReturnUrl, DateTimeOffset ExpiresAt,
        bool PromptLogin, long? MaxAgeSeconds, DateTimeOffset StartedAt);

    public static async Task<IResult> LoginPageAsync(
        HttpContext context, AuthGatewayDbContext db, OidcProviderAdapter adapter,
        IssuerOptions options, bool isDevelopment, string? returnUrl,
        CancellationToken cancellationToken)
    {
        var safe = IssuerEndpoints.SafeReturnUrl(returnUrl);
        var providers = await OfferedProvidersAsync(context, db, safe, cancellationToken);
        await SetLoginCspAsync(context, adapter, providers, cancellationToken);
        return HtmlPages.SignIn(context, safe,
            isDevelopment && options.DevelopmentAccountConfigured,
            providers: providers.Select(p => (p.ProviderKey, p.DisplayName)).ToArray());
    }

    /// <summary>
    /// The provider button posts to us and redirects to the provider's
    /// authorization endpoint, which may live on a different origin than
    /// the issuer: form-action must allow that discovered origin (cached
    /// discovery), on the error page too, or retrying after an error is
    /// blocked by the browser.
    /// </summary>
    private static async Task SetLoginCspAsync(
        HttpContext context, OidcProviderAdapter adapter,
        IReadOnlyList<Provider> providers, CancellationToken cancellationToken)
    {
        var origins = new HashSet<string>(StringComparer.Ordinal);
        foreach (var provider in providers)
        {
            origins.Add(new Uri(provider.Issuer).GetLeftPart(UriPartial.Authority));
            try
            {
                var discovery = await adapter.DiscoverAsync(provider, cancellationToken);
                origins.Add(discovery.AuthorizationEndpoint.GetLeftPart(UriPartial.Authority));
            }
            catch (Exception exception) when (
                exception is InvalidOperationException or HttpRequestException)
            {
                // Unavailable provider: its button will surface the error;
                // the issuer origin above keeps CSP from masking it.
            }
        }
        context.Response.Headers.ContentSecurityPolicy =
            "default-src 'none'; frame-ancestors 'none'; base-uri 'none'; " +
            $"form-action 'self' {string.Join(" ", origins)}".TrimEnd();
    }

    public static async Task<IResult> StartAsync(
        HttpContext context, AuthGatewayDbContext db, IAntiforgery antiforgery,
        OidcProviderAdapter adapter, IssuerOptions options, Uri issuerUri,
        bool isDevelopment, AttemptLimiter limiter, CancellationToken cancellationToken)
    {
        if (!await IssuerEndpoints.IsAntiforgeryValidAsync(context, antiforgery))
        {
            return Results.BadRequest();
        }
        var form = await context.Request.ReadFormAsync(cancellationToken);
        var returnUrl = IssuerEndpoints.SafeReturnUrl(form["returnUrl"].FirstOrDefault());
        var providerKey = form["provider"].FirstOrDefault() ?? string.Empty;
        if (!limiter.TryAcquire(
                $"provider-login:{IssuerEndpoints.ClientIp(context)}:{providerKey}",
                limit: 20, TimeSpan.FromMinutes(1)))
        {
            return Results.StatusCode(StatusCodes.Status429TooManyRequests);
        }
        var offered = await OfferedProvidersAsync(context, db, returnUrl, cancellationToken);
        var provider = offered.SingleOrDefault(p => p.ProviderKey == providerKey);
        if (provider is null)
        {
            SecurityAudit.Record(db, "provider-sign-in", "not-offered",
                targetType: "provider", targetId: providerKey);
            await db.SaveChangesAsync(cancellationToken);
            return Results.BadRequest();
        }
        ProviderDiscovery discovery;
        try
        {
            discovery = await adapter.DiscoverAsync(provider, cancellationToken);
        }
        catch (Exception exception) when (
            exception is InvalidOperationException or HttpRequestException or
            System.Security.Cryptography.CryptographicException or JsonException)
        {
            SecurityAudit.Record(db, "provider-sign-in", "discovery-failed",
                targetType: "provider", targetId: providerKey,
                safeMetadata: exception.GetType().Name);
            await db.SaveChangesAsync(cancellationToken);
            return await LoginErrorAsync(context, db, adapter, options, isDevelopment, returnUrl,
                "This sign-in provider is unavailable right now.", cancellationToken);
        }
        // Freshness demanded by the client travels in the return URL:
        // prompt=login as the marker authorize left, max_age as itself.
        var returnQuery = IssuerEndpoints.ParseQuery(returnUrl);
        var promptLogin = returnQuery.GetValueOrDefault("auth_gateway_prompt") == "login" ||
            (returnQuery.GetValueOrDefault("prompt") ?? string.Empty)
                .Split(' ').Contains("login");
        long? maxAgeSeconds = long.TryParse(
            returnQuery.GetValueOrDefault("max_age"), out var parsedMaxAge) && parsedMaxAge >= 0
            ? parsedMaxAge
            : null;
        var startedAt = DateTimeOffset.UtcNow;
        var flow = new ProviderFlow(
            providerKey, OidcProviderAdapter.NewOpaqueValue(),
            OidcProviderAdapter.NewOpaqueValue(), OidcProviderAdapter.NewOpaqueValue(),
            returnUrl, startedAt + FlowLifetime, promptLogin, maxAgeSeconds, startedAt);
        var protector = FlowProtector(context);
        // One cookie per flow (named by state hash): parallel tabs no
        // longer overwrite each other's flow.
        context.Response.Cookies.Append(FlowCookieName(flow.State),
            protector.Protect(JsonSerializer.Serialize(flow)),
            FlowCookieOptions(isDevelopment, flow.ExpiresAt));
        var redirectUri = CallbackUri(issuerUri, providerKey);
        return Results.Redirect(adapter.BuildAuthorizationUrl(
            provider, discovery, redirectUri, flow.State, flow.Nonce,
            OidcProviderAdapter.CodeChallenge(flow.CodeVerifier),
            promptLogin, maxAgeSeconds));
    }

    public static async Task<IResult> CallbackAsync(
        HttpContext context, AuthGatewayDbContext db, OidcProviderAdapter adapter,
        IssuerOptions options, Uri issuerUri, bool isDevelopment,
        AttemptLimiter limiter, string providerKey,
        CancellationToken cancellationToken)
    {
        if (!limiter.TryAcquire(
                $"provider-callback:{IssuerEndpoints.ClientIp(context)}:{providerKey}",
                limit: 20, TimeSpan.FromMinutes(1)))
        {
            return Results.StatusCode(StatusCodes.Status429TooManyRequests);
        }
        var query = context.Request.Query;
        var presentedState = query["state"].FirstOrDefault();
        var flow = ReadFlow(context, presentedState);
        if (!string.IsNullOrEmpty(presentedState))
        {
            context.Response.Cookies.Delete(
                FlowCookieName(presentedState), FlowCookieOptions(isDevelopment, null));
        }
        // Single-use server-side: a captured flow cookie + fresh code cannot
        // replay the callback. The consumed set is per-instance memory;
        // state/nonce/PKCE and the provider's single-use code remain the
        // cross-replica guarantees.
        var cache = context.RequestServices.GetRequiredService<IMemoryCache>();
        var consumedKey = "provider-flow-consumed:" +
            (presentedState is null ? string.Empty : CentralSession.Hash(presentedState));
        var replayed = presentedState is not null &&
            cache.TryGetValue(consumedKey, out _);
        if (flow is null || flow.ProviderKey != providerKey ||
            flow.ExpiresAt <= DateTimeOffset.UtcNow || replayed ||
            !string.Equals(presentedState, flow.State, StringComparison.Ordinal))
        {
            SecurityAudit.Record(db, "provider-sign-in", "invalid-state",
                targetType: "provider", targetId: providerKey);
            await db.SaveChangesAsync(cancellationToken);
            return Results.BadRequest();
        }
        cache.Set(consumedKey, true, FlowLifetime);
        var returnUrl = IssuerEndpoints.SafeReturnUrl(flow.ReturnUrl);
        if (!string.IsNullOrEmpty(query["error"].FirstOrDefault()) ||
            string.IsNullOrEmpty(query["code"].FirstOrDefault()))
        {
            SecurityAudit.Record(db, "provider-sign-in", "provider-error",
                targetType: "provider", targetId: providerKey);
            await db.SaveChangesAsync(cancellationToken);
            return await LoginErrorAsync(context, db, adapter, options, isDevelopment, returnUrl,
                "Sign-in was not completed.", cancellationToken);
        }
        // Re-check global ∩ client at callback time: disabling the instance
        // or removing it from the client allowlist mid-flow stops the login.
        var offered = await OfferedProvidersAsync(context, db, returnUrl, cancellationToken);
        var provider = offered.SingleOrDefault(p => p.ProviderKey == providerKey);
        if (provider is null)
        {
            SecurityAudit.Record(db, "provider-sign-in", "not-offered",
                targetType: "provider", targetId: providerKey);
            await db.SaveChangesAsync(cancellationToken);
            return Results.BadRequest();
        }

        ExternalSignInResult external;
        try
        {
            external = await adapter.ExchangeCodeAsync(
                provider, query["code"].FirstOrDefault()!,
                CallbackUri(issuerUri, providerKey), flow.CodeVerifier, flow.Nonce,
                cancellationToken);
        }
        catch (Exception exception) when (
            exception is InvalidOperationException or HttpRequestException or
            System.Security.Cryptography.CryptographicException or JsonException)
        {
            SecurityAudit.Record(db, "provider-sign-in", "exchange-failed",
                targetType: "provider", targetId: providerKey,
                safeMetadata: exception.GetType().Name);
            await db.SaveChangesAsync(cancellationToken);
            return await LoginErrorAsync(context, db, adapter, options, isDevelopment, returnUrl,
                "Sign-in could not be verified.", cancellationToken);
        }

        // Freshness is verified, not trusted: prompt=login requires an
        // auth_time from this flow, max_age bounds its age, and a future
        // auth_time beyond clock skew is rejected. Without auth_time the
        // freshness demand cannot be proven and the sign-in is denied.
        var now = DateTimeOffset.UtcNow;
        var skew = TimeSpan.FromMinutes(2);
        var stale =
            (external.AuthenticatedAt is { } authTime && authTime > now + skew) ||
            (flow.PromptLogin &&
             (external.AuthenticatedAt is null ||
              external.AuthenticatedAt < flow.StartedAt - skew)) ||
            (flow.MaxAgeSeconds is { } maxAge &&
             (external.AuthenticatedAt is null ||
              (now - external.AuthenticatedAt.Value).TotalSeconds > maxAge + skew.TotalSeconds));
        if (stale)
        {
            SecurityAudit.Record(db, "provider-sign-in", "stale-auth-time",
                targetType: "provider", targetId: providerKey);
            await db.SaveChangesAsync(cancellationToken);
            return await LoginErrorAsync(context, db, adapter, options, isDevelopment, returnUrl,
                "Sign-in could not be verified.", cancellationToken);
        }

        // Account creation, session and audit commit atomically on a
        // relational store; a mid-flow failure leaves no orphan account.
        await using var transaction = db.Database.IsRelational()
            ? await db.Database.BeginTransactionAsync(cancellationToken)
            : null;
        var (account, identity, denial) = await ResolveAccountAsync(
            db, provider, external, cancellationToken);
        if (account is null || identity is null)
        {
            SecurityAudit.Record(db, "provider-sign-in", denial ?? "denied",
                targetType: "provider", targetId: providerKey);
            await db.SaveChangesAsync(cancellationToken);
            if (transaction is not null)
            {
                await transaction.CommitAsync(cancellationToken);
            }
            return await LoginErrorAsync(context, db, adapter, options, isDevelopment, returnUrl,
                "This sign-in method is not available for your account.", cancellationToken);
        }

        // A fresh sign-in in this browser replaces its previous central
        // session (fixation hygiene); other browsers keep theirs.
        var previous = await context.AuthenticateAsync(CentralSession.Scheme);
        var previousSessionId = previous.Principal?.FindFirstValue("sid");
        if (!string.IsNullOrEmpty(previousSessionId))
        {
            var previousHash = CentralSession.Hash(previousSessionId);
            var previousSession = await db.OpSessions.SingleOrDefaultAsync(
                s => s.SessionIdHash == previousHash && s.State == OpSessionState.Active,
                cancellationToken);
            if (previousSession is not null)
            {
                // Any previous account: signing in as someone else must not
                // leave the old central session alive in the database.
                previousSession.State = OpSessionState.Revoked;
                previousSession.TerminatedAt = DateTimeOffset.UtcNow;
            }
        }
        var (_, session, sessionId) = await CentralSession.CreateAsync(
            db, account, cancellationToken, identity, provider,
            authenticatedAt: external.AuthenticatedAt);
        SecurityAudit.Record(db, "provider-sign-in", "success",
            accountId: account.Id, actor: account.Subject,
            targetType: "provider", targetId: providerKey,
            safeMetadata: account.Status == AccountStatus.Pending ? "quarantine" : null);
        await db.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }
        await context.SignInAsync(
            CentralSession.Scheme,
            CentralSession.PrincipalFor(account, session, sessionId,
                external.DisplayName ?? account.Subject),
            CentralSession.PropertiesFor(session));
        return Results.Redirect(returnUrl);
    }

    /// <summary>
    /// Maps the verified (iss, sub) to an account. An existing active
    /// identity signs its account in; a disabled or tombstoned identity is
    /// denied; an unknown pair creates a quarantined account. Email plays
    /// no part in any of these decisions.
    /// </summary>
    private static async Task<(Account? Account, ExternalIdentity? Identity, string? Denial)>
        ResolveAccountAsync(
            AuthGatewayDbContext db, Provider provider, ExternalSignInResult external,
            CancellationToken cancellationToken)
    {
        var identity = await db.ExternalIdentities.SingleOrDefaultAsync(
            i => i.ProviderId == provider.Id &&
                 i.IssuerNamespace == external.Issuer && i.ExactSubject == external.Subject &&
                 i.State != ExternalIdentityState.Unlinked, cancellationToken);
        if (identity is not null)
        {
            if (identity.State != ExternalIdentityState.Active)
            {
                return (null, null, "identity-disabled");
            }
            var existing = await db.Accounts.SingleOrDefaultAsync(
                a => a.Id == identity.AccountId, cancellationToken);
            if (existing is null ||
                existing.Status is not (AccountStatus.Active or AccountStatus.Pending))
            {
                return (null, null, "account-not-active");
            }
            return (existing, identity, null);
        }
        var tombstone = await db.ExternalIdentities.AnyAsync(
            i => i.ProviderId == provider.Id &&
                 i.IssuerNamespace == external.Issuer && i.ExactSubject == external.Subject &&
                 i.State == ExternalIdentityState.Unlinked &&
                 i.TombstoneExpiresAt > DateTimeOffset.UtcNow, cancellationToken);
        if (tombstone)
        {
            // Re-linking inside the tombstone window is a controlled
            // process (item 8), never a silent fresh account.
            return (null, null, "identity-tombstoned");
        }

        var account = new Account
        {
            // Opaque local subject: stable, unguessable, and derived from
            // nothing the provider asserted (no email, no provider sub).
            Subject = "u_" + OidcProviderAdapter.NewOpaqueValue()[..22],
            Status = AccountStatus.Pending
        };
        var createdIdentity = new ExternalIdentity
        {
            AccountId = account.Id,
            ProviderId = provider.Id,
            IssuerNamespace = external.Issuer,
            ExactSubject = external.Subject,
            State = ExternalIdentityState.Active
        };
        db.Accounts.Add(account);
        db.ExternalIdentities.Add(createdIdentity);
        db.ExternalIdentityLinkEvents.Add(new ExternalIdentityLinkEvent
        {
            ExternalIdentityId = createdIdentity.Id,
            AccountId = account.Id,
            EventType = "linked",
            Actor = account.Subject
        });
        SecurityAudit.Record(db, "account", "created-quarantine",
            accountId: account.Id, actor: account.Subject,
            targetType: "provider", targetId: provider.ProviderKey);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // Concurrent first sign-in for the same (iss, sub) won the
            // unique index; resolve to the winner (item 11E).
            db.ChangeTracker.Clear();
            var winner = await db.ExternalIdentities.SingleOrDefaultAsync(
                i => i.ProviderId == provider.Id &&
                     i.IssuerNamespace == external.Issuer &&
                     i.ExactSubject == external.Subject &&
                     i.State == ExternalIdentityState.Active, cancellationToken);
            if (winner is null)
            {
                return (null, null, "identity-race");
            }
            var winnerAccount = await db.Accounts.SingleAsync(
                a => a.Id == winner.AccountId, cancellationToken);
            return winnerAccount.Status is AccountStatus.Active or AccountStatus.Pending
                ? (winnerAccount, winner, null)
                : (null, null, "account-not-active");
        }
        return (account, createdIdentity, null);
    }

    /// <summary>
    /// Global ∩ client ∩ user. Without a client in the return URL (a direct
    /// visit to /login) only the global layer applies; with one, the client
    /// must be active and its server-side allowlist must name the provider.
    /// The user layer applies when the central session identifies the
    /// account: providers whose identity for that account is disabled or
    /// unlinked disappear.
    /// </summary>
    private static async Task<IReadOnlyList<Provider>> OfferedProvidersAsync(
        HttpContext context, AuthGatewayDbContext db, string returnUrl,
        CancellationToken cancellationToken)
    {
        var providers = await db.Providers.AsNoTracking()
            .Where(p => p.State == ProviderState.Enabled && p.ProtocolType == "oidc")
            .OrderBy(p => p.DisplayName)
            .ToListAsync(cancellationToken);
        if (providers.Count == 0)
        {
            return providers;
        }
        var clientId = IssuerEndpoints.ParseQuery(returnUrl).GetValueOrDefault("client_id");
        if (!string.IsNullOrEmpty(clientId))
        {
            var client = await db.OidcClients.AsNoTracking()
                .SingleOrDefaultAsync(c => c.ClientId == clientId, cancellationToken);
            if (client is null || client.Status != OidcClientStatus.Active)
            {
                return [];
            }
            var allowed = await db.ClientProviderPolicies.AsNoTracking()
                .Where(p => p.OidcClientId == client.Id && p.Allowed)
                .Select(p => p.ProviderId)
                .ToListAsync(cancellationToken);
            providers = providers.Where(p => allowed.Contains(p.Id)).ToList();
        }
        var resolved = await CentralSession.ResolveAsync(context, db, cancellationToken);
        if (resolved is not null && providers.Count > 0)
        {
            var accountId = resolved.Value.Account.Id;
            var blocked = await db.ExternalIdentities.AsNoTracking()
                .Where(i => i.AccountId == accountId &&
                            i.State != ExternalIdentityState.Active)
                .Select(i => i.ProviderId)
                .ToListAsync(cancellationToken);
            providers = providers.Where(p => !blocked.Contains(p.Id)).ToList();
        }
        return providers;
    }

    private static async Task<IResult> LoginErrorAsync(
        HttpContext context, AuthGatewayDbContext db, OidcProviderAdapter adapter,
        IssuerOptions options, bool isDevelopment, string returnUrl, string error,
        CancellationToken cancellationToken)
    {
        var providers = await OfferedProvidersAsync(context, db, returnUrl, cancellationToken);
        await SetLoginCspAsync(context, adapter, providers, cancellationToken);
        return HtmlPages.SignIn(context, returnUrl,
            isDevelopment && options.DevelopmentAccountConfigured, error,
            providers.Select(p => (p.ProviderKey, p.DisplayName)).ToArray());
    }

    private static string CallbackUri(Uri issuerUri, string providerKey) =>
        new Uri(issuerUri, $"login/callback/{providerKey}").ToString();

    private static IDataProtector FlowProtector(HttpContext context) =>
        context.RequestServices.GetRequiredService<IDataProtectionProvider>()
            .CreateProtector("AuthGateway.ProviderFlow.v1");

    private static string FlowCookieName(string state) =>
        FlowCookiePrefix + "." + CentralSession.Hash(state)[..16];

    private static ProviderFlow? ReadFlow(HttpContext context, string? state)
    {
        if (string.IsNullOrEmpty(state) ||
            !context.Request.Cookies.TryGetValue(FlowCookieName(state), out var value) ||
            string.IsNullOrEmpty(value))
        {
            return null;
        }
        try
        {
            return JsonSerializer.Deserialize<ProviderFlow>(FlowProtector(context).Unprotect(value));
        }
        catch (Exception exception) when (
            exception is System.Security.Cryptography.CryptographicException or JsonException)
        {
            return null;
        }
    }

    private static CookieOptions FlowCookieOptions(bool isDevelopment, DateTimeOffset? expires) => new()
    {
        HttpOnly = true,
        // Lax: the callback is a top-level GET from the provider.
        SameSite = SameSiteMode.Lax,
        Secure = !isDevelopment,
        Path = "/login",
        Expires = expires,
        IsEssential = true
    };
}
