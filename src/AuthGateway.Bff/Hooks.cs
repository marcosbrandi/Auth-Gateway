namespace AuthGateway.Bff;

// Frozen hook signatures (owner decision 2026-12-12, item 10F,
// docs/architecture/bff-public-api-contract.md section 12.4). Do not change
// these shapes without a new owner decision.

/// <summary>
/// A validated external identity. The stable key is (Issuer, Subject).
/// Email is deliberately absent so it can never be used as an account key
/// or linking signal.
/// </summary>
public sealed record AuthGatewayExternalIdentity(
    string Issuer,
    string Subject,
    string? SessionId);

/// <summary>Closed set of BFF-known local identity denial reasons.</summary>
public enum LocalIdentityDenial
{
    AccessDenied,
    ExplicitLinkRequired
}

/// <summary>
/// Result of resolving/provisioning the consumer-local user for a validated
/// external identity, before any ticket is persisted or cookie is issued.
/// LocalUserId is an opaque consumer-owned string. A denial means no local
/// session exists.
/// </summary>
public sealed record LocalIdentityResolution(
    bool IsAllowed,
    string? LocalUserId,
    LocalIdentityDenial? Denial,
    string? DenialDetail)
{
    public static LocalIdentityResolution Allow(string localUserId) =>
        new(true, localUserId, null, null);

    public static LocalIdentityResolution Deny(
        LocalIdentityDenial denial,
        string? denialDetail = null) =>
        new(false, null, denial, denialDetail);
}

/// <summary>
/// Consumer-owned hook invoked after OIDC validation and before the BFF
/// persists a ticket or issues the session cookie (invariant 10F). The
/// consumer resolves/provisions its local user keyed by the validated
/// (Issuer, Subject); it never links by email.
/// </summary>
public interface ILocalIdentityProvisioner
{
    ValueTask<LocalIdentityResolution> ResolveOrProvisionAsync(
        AuthGatewayExternalIdentity identity,
        CancellationToken cancellationToken);
}

/// <summary>
/// The already-authenticated consumer-local user and OP session a linking
/// transaction is bound to. Completion must present the same binding.
/// </summary>
public sealed record AccountLinkBinding(string LocalUserId, string SessionId);

/// <summary>
/// A one-time linking transaction as seen by the consumer: expiry only.
/// The transaction token is generated and held by the BFF (only its hash is
/// stored, consumed once) and is never exposed on the public surface; the
/// consumer's CompleteAsync receives it from the BFF and matches it against
/// the transaction it recorded in BeginAsync by binding and expiry, or
/// simply validates the binding and identity (the BFF already enforced
/// one-time use).
/// </summary>
public sealed record AccountLinkTransaction(DateTimeOffset ExpiresAt);

public enum AccountLinkOutcome
{
    Linked,
    UnknownOrReplayedTransaction,
    ExpiredTransaction,
    SessionMismatch,
    IdentityAlreadyLinked
}

/// <summary>
/// Consumer-owned explicit account linking. A transaction is one-time,
/// expiring, and bound to the current local user/session; completing it
/// preserves the original consumer-local session and issues no new cookie
/// for the newly linked identity (invariant 10F).
/// </summary>
public interface IAccountLinkingService
{
    ValueTask<AccountLinkTransaction> BeginAsync(
        AccountLinkBinding binding,
        CancellationToken cancellationToken);

    ValueTask<AccountLinkOutcome> CompleteAsync(
        string token,
        AccountLinkBinding currentBinding,
        AuthGatewayExternalIdentity identity,
        CancellationToken cancellationToken);
}

/// <summary>
/// Minimal browser session DTO (principle 10B): no tokens, no raw claims,
/// no roles or permissions. Display projection beyond this is consumer-owned.
/// </summary>
public sealed record AuthGatewayBffSessionDto(
    bool Authenticated,
    string? LocalUserId);
