using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.WebUtilities;

namespace AuthGateway.Bff;

/// <summary>
/// Server-side ticket custody (item 9): the cookie carries only a
/// high-entropy opaque handle, stored as a SHA-256 hash; the ticket
/// (claims + saved tokens) is Data-Protection-protected in the durable
/// store, bound to client/issuer/subject and to idle/absolute ceilings
/// enforced at persistence time.
/// </summary>
internal sealed class BffTicketStore(
    IBffSessionStore store,
    IDataProtectionProvider dataProtection,
    AuthGatewayBffOptions options,
    TimeProvider timeProvider) : ITicketStore
{
    internal const string LocalUserIdClaim = "local_user_id";
    internal const string HandleHashItem = "authgateway.bff.handle-hash";

    private readonly IDataProtector _protector =
        dataProtection.CreateProtector("AuthGateway.Bff.SessionPayload.v1");

    public async Task<string> StoreAsync(AuthenticationTicket ticket)
    {
        var handle = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
        var now = timeProvider.GetUtcNow();
        var record = new BffSessionRecord
        {
            HandleHash = HashHandle(handle),
            ClientId = options.ClientId,
            Issuer = Claim(ticket, "iss") ?? options.Authority,
            Subject = Claim(ticket, "sub") ?? string.Empty,
            SessionId = Claim(ticket, "sid"),
            LocalUserId = Claim(ticket, LocalUserIdClaim),
            ProtectedPayload = Protect(ticket),
            CreatedAt = now,
            LastUsedAt = now,
            IdleExpiresAt = Min(now + options.SessionIdleTimeout, now + options.SessionAbsoluteLifetime),
            AbsoluteExpiresAt = now + options.SessionAbsoluteLifetime
        };
        await store.StoreSessionAsync(record, CancellationToken.None);
        return handle;
    }

    public async Task RenewAsync(string key, AuthenticationTicket ticket)
    {
        var handleHash = HashHandle(key);
        var existing = await store.RetrieveSessionAsync(handleHash, CancellationToken.None);
        if (existing is null || !BindingMatches(existing, ticket))
        {
            return;
        }

        var now = timeProvider.GetUtcNow();
        // Idle/absolute ceilings are enforced at the point of persistence:
        // a request that started before the deadline must not revive an
        // expired session (POC invariant carried into the package).
        var idleExpiresAt = Min(now + options.SessionIdleTimeout, existing.AbsoluteExpiresAt);
        await store.RenewSessionAsync(
            handleHash, Protect(ticket), now, idleExpiresAt, CancellationToken.None);
    }

    public async Task<AuthenticationTicket?> RetrieveAsync(string key)
    {
        var handleHash = HashHandle(key);
        var record = await store.RetrieveSessionAsync(handleHash, CancellationToken.None);
        var now = timeProvider.GetUtcNow();
        if (record is null || record.Revoked ||
            record.IdleExpiresAt <= now || record.AbsoluteExpiresAt <= now ||
            record.ClientId != options.ClientId)
        {
            return null;
        }

        AuthenticationTicket? ticket;
        try
        {
            var payload = _protector.Unprotect(record.ProtectedPayload);
            ticket = TicketSerializer.Default.Deserialize(payload);
        }
        catch (CryptographicException)
        {
            // Key loss/change fails closed: reauthenticate (item 9).
            return null;
        }

        if (ticket is null || !BindingMatches(record, ticket))
        {
            return null;
        }

        var idleExpiresAt = Min(now + options.SessionIdleTimeout, record.AbsoluteExpiresAt);
        if (!await store.TouchSessionAsync(
                handleHash, now, idleExpiresAt, CancellationToken.None))
        {
            return null;
        }

        ticket.Properties.Items[HandleHashItem] = handleHash;
        return ticket;
    }

    public Task RemoveAsync(string key) =>
        store.RemoveSessionAsync(HashHandle(key), CancellationToken.None);

    internal static string HashHandle(string handle) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(handle)));

    private byte[] Protect(AuthenticationTicket ticket) =>
        _protector.Protect(TicketSerializer.Default.Serialize(ticket));

    private bool BindingMatches(BffSessionRecord record, AuthenticationTicket ticket) =>
        record.ClientId == options.ClientId &&
        (Claim(ticket, "iss") ?? options.Authority) == record.Issuer &&
        (Claim(ticket, "sub") ?? string.Empty) == record.Subject;

    private static string? Claim(AuthenticationTicket ticket, string type) =>
        ticket.Principal.FindFirst(type)?.Value;

    private static DateTimeOffset Min(DateTimeOffset a, DateTimeOffset b) => a < b ? a : b;
}
