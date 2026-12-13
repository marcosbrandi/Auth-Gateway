using System.Security.Cryptography;
using System.Text;
using AuthGateway.Bff.Sample;
using Microsoft.AspNetCore.WebUtilities;

namespace AuthGateway.Poc.ConsumerSample;

// Disposable in-memory consumer used only by this sample. A real consumer
// owns its local users, roles and linking rules in its own database; the
// generic BFF never owns them. The external identity carries no email,
// so email can never link accounts here.
public sealed class SampleConsumerIdentityStore(TimeProvider timeProvider)
    : ILocalIdentityProvisioner, IAccountLinkingService
{
    public const string SeededLocalUserId = "local-user-1";
    public const string SeededSubject = "sample-subject-1";

    private static readonly TimeSpan TransactionLifetime = TimeSpan.FromMinutes(10);

    private readonly object _gate = new();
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

    public ValueTask<LocalIdentityResolution> ResolveOrProvisionAsync(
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
                return ValueTask.FromResult(LocalIdentityResolution.Deny(LocalIdentityDenial.AccessDenied));
            }

            // Unknown identities provision a brand-new local user; they are
            // never attached to an existing one without the explicit,
            // session-bound linking transaction.
            var localUserId = $"local-user-{Guid.NewGuid():N}";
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

        return ValueTask.FromResult(new AccountLinkTransaction(expiresAt) { Token = token });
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

            // Only the explicit, session-bound transaction creates this link.
            _localUserByIdentity[(identity.Issuer, identity.Subject)] = currentBinding.LocalUserId;
            return ValueTask.FromResult(AccountLinkOutcome.Linked);
        }
    }

    private static string HashToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
