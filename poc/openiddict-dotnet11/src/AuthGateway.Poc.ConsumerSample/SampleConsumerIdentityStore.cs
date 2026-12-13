using System.Security.Cryptography;
using System.Text;
using AuthGateway.Bff.Sample;
using Microsoft.AspNetCore.WebUtilities;

namespace AuthGateway.Poc.ConsumerSample;

// Disposable in-memory consumer used only by this sample. A real consumer
// owns its local users, roles and linking rules in its own database; the
// generic BFF never owns them. Email equality never links accounts here.
public sealed class SampleConsumerIdentityStore(TimeProvider timeProvider)
    : ILocalIdentityProvisioner, IAccountLinkingService
{
    public const string SeededLocalUserId = "local-user-1";
    public const string SeededEmail = "owner@example.test";
    public const string SeededSubject = "sample-subject-1";

    private static readonly TimeSpan TransactionLifetime = TimeSpan.FromMinutes(10);

    private readonly object _gate = new();
    private readonly Dictionary<string, string> _emailByLocalUserId = new(StringComparer.Ordinal)
    {
        [SeededLocalUserId] = SeededEmail
    };
    private readonly Dictionary<(string Issuer, string Subject), string> _localUserByIdentity = new();
    private readonly Dictionary<string, PendingLink> _pendingByTokenHash = new(StringComparer.Ordinal);

    private sealed record PendingLink(AccountLinkBinding Binding, DateTimeOffset ExpiresAt);

    public void SeedKnownIdentity(string issuer)
    {
        lock (_gate)
        {
            _localUserByIdentity[(issuer, SeededSubject)] = SeededLocalUserId;
        }
    }

    public ValueTask<LocalIdentityResolution> ResolveAsync(
        AuthGatewayExternalIdentity identity,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(identity);
        lock (_gate)
        {
            if (_localUserByIdentity.TryGetValue((identity.Issuer, identity.Subject), out var known))
            {
                return ValueTask.FromResult(LocalIdentityResolution.Allow(known));
            }

            if (identity.Subject.StartsWith("denied-", StringComparison.Ordinal))
            {
                return ValueTask.FromResult(LocalIdentityResolution.Deny("access-denied"));
            }

            // An email match with an existing local user is never a link:
            // the user must complete the explicit linking flow instead.
            if (!string.IsNullOrWhiteSpace(identity.Email) &&
                _emailByLocalUserId.Values.Contains(identity.Email, StringComparer.OrdinalIgnoreCase))
            {
                return ValueTask.FromResult(LocalIdentityResolution.Deny("explicit-link-required"));
            }

            var localUserId = $"local-user-{Guid.NewGuid():N}";
            _emailByLocalUserId[localUserId] = identity.Email ?? string.Empty;
            _localUserByIdentity[(identity.Issuer, identity.Subject)] = localUserId;
            return ValueTask.FromResult(LocalIdentityResolution.Allow(localUserId));
        }
    }

    public ValueTask<AccountLinkTransaction> BeginAsync(
        AccountLinkBinding binding,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(binding);
        var token = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
        var expiresAt = timeProvider.GetUtcNow().Add(TransactionLifetime);
        lock (_gate)
        {
            _pendingByTokenHash[HashToken(token)] = new PendingLink(binding, expiresAt);
        }

        return ValueTask.FromResult(new AccountLinkTransaction(token, expiresAt));
    }

    public ValueTask<AccountLinkOutcome> CompleteAsync(
        string token,
        AccountLinkBinding currentBinding,
        AuthGatewayExternalIdentity identity,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(token);
        ArgumentNullException.ThrowIfNull(currentBinding);
        ArgumentNullException.ThrowIfNull(identity);

        lock (_gate)
        {
            // One-time: any completion attempt consumes the transaction,
            // so replay and mismatch retries fail closed.
            if (!_pendingByTokenHash.Remove(HashToken(token), out var pending))
            {
                return ValueTask.FromResult(AccountLinkOutcome.UnknownOrReplayedTransaction);
            }

            if (pending.ExpiresAt <= timeProvider.GetUtcNow())
            {
                return ValueTask.FromResult(AccountLinkOutcome.ExpiredTransaction);
            }

            if (!pending.Binding.Equals(currentBinding))
            {
                return ValueTask.FromResult(AccountLinkOutcome.SessionMismatch);
            }

            if (_localUserByIdentity.TryGetValue((identity.Issuer, identity.Subject), out var existing))
            {
                return ValueTask.FromResult(
                    existing == currentBinding.LocalUserId
                        ? AccountLinkOutcome.Linked
                        : AccountLinkOutcome.IdentityAlreadyLinked);
            }

            // Email is deliberately not consulted: only the explicit,
            // session-bound transaction creates this link.
            _localUserByIdentity[(identity.Issuer, identity.Subject)] = currentBinding.LocalUserId;
            return ValueTask.FromResult(AccountLinkOutcome.Linked);
        }
    }

    private static string HashToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
