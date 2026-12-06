using System.Security.Cryptography;
using System.Text;
using AuthGateway.Poc.Bff.Data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;

namespace AuthGateway.Poc.Bff.Persistence;

public sealed class EfTicketStore(
    IDbContextFactory<BffSessionDbContext> contextFactory,
    IDataProtectionProvider protectionProvider,
    IConfiguration configuration,
    TimeProvider timeProvider) : ITicketStore
{
    private static readonly TimeSpan AbsoluteLifetime = TimeSpan.FromHours(12);
    private static readonly TimeSpan IdleLifetime = TimeSpan.FromMinutes(30);
    private readonly IDataProtector _protector =
        protectionProvider.CreateProtector("AuthGateway.Poc.Bff.SessionTicket.v1");

    private readonly string _clientId =
        configuration["Oidc:ClientId"] ?? "rockpedia-bff-poc";

    private readonly string _issuer =
        configuration["Oidc:Authority"] ?? "https://localhost/";

    public async Task<string> StoreAsync(AuthenticationTicket ticket)
    {
        ArgumentNullException.ThrowIfNull(ticket);

        var now = timeProvider.GetUtcNow();
        ticket.Properties.Items.TryGetValue("bff.session-handle", out var existingHandle);
        var handle = string.IsNullOrWhiteSpace(existingHandle)
            ? WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32))
            : existingHandle;
        var hash = HashHandle(handle);
        if (ticket.Properties.Items.TryGetValue("bff.session-hash", out var storedHash) &&
            !string.Equals(storedHash, hash, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("The BFF session handle binding is invalid.");
        }

        ticket.Properties.Items["bff.session-handle"] = handle;
        ticket.Properties.Items["bff.session-hash"] = hash;
        var protectedTicket = Convert.ToBase64String(
            _protector.Protect(TicketSerializer.Default.Serialize(ticket)));
        var ticketExpiry = ticket.Properties.ExpiresUtc ?? now.Add(IdleLifetime);

        await using var database = await contextFactory.CreateDbContextAsync();
        if (!string.IsNullOrWhiteSpace(existingHandle))
        {
            var existingSession = await database.Sessions.SingleOrDefaultAsync(
                session => session.SessionHandleHash == hash);
            if (existingSession is null || existingSession.RevokedAt is not null ||
                existingSession.IdleExpiresAt <= now ||
                existingSession.AbsoluteExpiresAt <= now)
            {
                throw new InvalidOperationException("The BFF session is no longer active.");
            }

            EnsureSessionBinding(existingSession, ticket);
            existingSession.ProtectedTicket = protectedTicket;
            existingSession.LastSeenAt = now;
            existingSession.IdleExpiresAt = Min(
                ticketExpiry,
                Min(now.Add(IdleLifetime), existingSession.AbsoluteExpiresAt));
            existingSession.ConcurrencyVersion++;
            await database.SaveChangesAsync();
            return handle;
        }

        database.Sessions.Add(new BffSessionRecord
        {
            SessionHandleHash = hash,
            ClientId = _clientId,
            Issuer = _issuer,
            Subject = ticket.Principal.FindFirst("sub")?.Value
                ?? ticket.Principal.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
                ?? throw new InvalidOperationException("A BFF session requires a stable subject."),
            ProviderSessionId = ticket.Principal.FindFirst("sid")?.Value,
            ProtectedTicket = protectedTicket,
            CreatedAt = now,
            LastSeenAt = now,
            IdleExpiresAt = Min(ticketExpiry, now.Add(IdleLifetime)),
            AbsoluteExpiresAt = now.Add(AbsoluteLifetime),
            ConcurrencyVersion = 1
        });

        await database.SaveChangesAsync();
        return handle;
    }

    public async Task RenewAsync(string key, AuthenticationTicket ticket)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentNullException.ThrowIfNull(ticket);

        var now = timeProvider.GetUtcNow();
        var hash = HashHandle(key);
        await using var database = await contextFactory.CreateDbContextAsync();
        var session = await database.Sessions.SingleOrDefaultAsync(
            item => item.SessionHandleHash == hash && item.RevokedAt == null);

        if (session is null || session.IdleExpiresAt <= now || session.AbsoluteExpiresAt <= now)
        {
            throw new InvalidOperationException("The BFF session is no longer active.");
        }

        EnsureSessionBinding(session, ticket);
        session.ProtectedTicket = Convert.ToBase64String(_protector.Protect(TicketSerializer.Default.Serialize(ticket)));
        session.LastSeenAt = now;
        session.IdleExpiresAt = Min(
            ticket.Properties.ExpiresUtc ?? now.Add(IdleLifetime),
            Min(now.Add(IdleLifetime), session.AbsoluteExpiresAt));
        session.ConcurrencyVersion++;
        await database.SaveChangesAsync();
    }

    public async Task<AuthenticationTicket?> RetrieveAsync(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);

        var now = timeProvider.GetUtcNow();
        var hash = HashHandle(key);
        await using var database = await contextFactory.CreateDbContextAsync();
        var session = await database.Sessions.AsNoTracking().SingleOrDefaultAsync(
            item => item.SessionHandleHash == hash);

        if (session is null ||
            session.RevokedAt is not null ||
            session.IdleExpiresAt <= now ||
            session.AbsoluteExpiresAt <= now)
        {
            return null;
        }

        try
        {
            var serializedTicket = _protector.Unprotect(Convert.FromBase64String(session.ProtectedTicket));
            var ticket = TicketSerializer.Default.Deserialize(serializedTicket);
            if (ticket is null ||
                !ticket.Properties.Items.TryGetValue("bff.session-hash", out var storedHash) ||
                !string.Equals(storedHash, hash, StringComparison.Ordinal))
            {
                return null;
            }

            EnsureSessionBinding(session, ticket);
            return ticket;
        }
        catch (Exception exception) when (
            exception is CryptographicException or InvalidOperationException or FormatException)
        {
            // A ticket that cannot be decrypted or no longer matches its persisted
            // session binding is not an authenticated session.
            return null;
        }
    }

    public async Task RemoveAsync(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);

        await using var database = await contextFactory.CreateDbContextAsync();
        await using var transaction = await database.Database.BeginTransactionAsync();
        var hash = HashHandle(key);
        var session = await database.Sessions.SingleOrDefaultAsync(
            item => item.SessionHandleHash == hash);

        if (session is not null)
        {
            var now = timeProvider.GetUtcNow();
            session.RevokedAt = now;
            session.RevocationReason = "local-logout";
            session.ProtectedTicket = string.Empty;
            session.ConcurrencyVersion++;

            var refreshAttempt = await database.RefreshAttempts.SingleOrDefaultAsync(
                attempt => attempt.SessionHandleHash == hash);
            if (refreshAttempt is not null)
            {
                if (refreshAttempt.State != RefreshAttemptStates.ReauthenticationRequired)
                {
                    refreshAttempt.State = RefreshAttemptStates.Revoked;
                    refreshAttempt.FailureCode = "local-logout";
                }
                refreshAttempt.LeaseId = null;
                refreshAttempt.LeaseExpiresAt = null;
                refreshAttempt.UpdatedAt = now;
            }

            await database.SaveChangesAsync();
        }

        await transaction.CommitAsync();
    }

    private void EnsureSessionBinding(BffSessionRecord session, AuthenticationTicket ticket)
    {
        var subject = ticket.Principal.FindFirst("sub")?.Value
            ?? ticket.Principal.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

        if (!string.Equals(session.ClientId, _clientId, StringComparison.Ordinal) ||
            !string.Equals(session.Issuer, _issuer, StringComparison.Ordinal) ||
            !string.Equals(session.Subject, subject, StringComparison.Ordinal) ||
            !string.Equals(session.ProviderSessionId, ticket.Principal.FindFirst("sid")?.Value, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("The BFF ticket does not match its persisted session binding.");
        }
    }

    private static string HashHandle(string handle) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(handle)));

    private static DateTimeOffset Min(DateTimeOffset left, DateTimeOffset right) =>
        left <= right ? left : right;
}
