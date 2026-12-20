namespace AuthGateway.Domain;

public enum AccountStatus { Pending, Active, Suspended, Closed }
public enum ExternalIdentityState { Active, Disabled, Unlinked }
public enum ProviderState { Disabled, Enabled }
public enum OidcClientType { ConfidentialBff, CredentialedSpa, Service }
public enum OidcClientStatus { PendingApproval, Active, Blocked, Suspended, Rejected }
public enum ClientAccessPolicy { Open, AssignedOnly }
public enum AssignmentStatus { Pending, Active, Revoked, Expired }
public enum ConsentStatus { Pending, Granted, Refused, Revoked, Expired, Invalidated }
public enum OpSessionState { Active, Expired, Revoked }
public enum GrantState { Active, Narrowed, Superseded, Revoked, Expired }
public enum RefreshFamilyState { Active, Revoked, Expired }
public enum DeliveryState { Pending, InFlight, Acknowledged, RetryScheduled, DeadLetter }

public abstract class Entity
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class Account : Entity
{
    public required string Subject { get; set; }
    public AccountStatus Status { get; set; } = AccountStatus.Active;
    // Designated administrators only (item 6): the admin portal is outside
    // open registration. Granted by bootstrap or another administrator.
    public bool IsAdministrator { get; set; }
    public DateTimeOffset? AdministratorGrantedAt { get; set; }
    public DateTimeOffset? SuspendedAt { get; set; }
    public DateTimeOffset? ClosedAt { get; set; }
}

public sealed class Provider : Entity
{
    public required string ProviderKey { get; set; }
    public required string DisplayName { get; set; }
    public required string Issuer { get; set; }
    public required string ProtocolType { get; set; }
    public required string ClientId { get; set; }
    public string Scopes { get; set; } = "openid profile";
    public ProviderState State { get; set; } = ProviderState.Disabled;
    // Write-only: only the Data Protection ciphertext is stored; the plain
    // secret is never persisted or returned by any read path (item 7).
    public string? EncryptedSecret { get; set; }
    // Test-before-enable (item 7): enabling requires a successful discovery
    // test recorded after the last configuration change.
    public DateTimeOffset? LastTestedAt { get; set; }
    public string? LastTestOutcome { get; set; }
}

public sealed class ExternalIdentity : Entity
{
    public Guid AccountId { get; set; }
    public Guid ProviderId { get; set; }
    public required string IssuerNamespace { get; set; }
    public required string ExactSubject { get; set; }
    public ExternalIdentityState State { get; set; } = ExternalIdentityState.Active;
    public DateTimeOffset LinkedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? UnlinkedAt { get; set; }
    public DateTimeOffset? TombstoneExpiresAt { get; set; }
}

public sealed class ExternalIdentityLinkEvent : Entity
{
    public Guid ExternalIdentityId { get; set; }
    public Guid AccountId { get; set; }
    public required string EventType { get; set; }
    public string? Actor { get; set; }
    public string? CorrelationId { get; set; }
}

public sealed class OidcClient : Entity
{
    public required string ClientId { get; set; }
    public required string DisplayName { get; set; }
    public OidcClientType ClientType { get; set; }
    public OidcClientStatus Status { get; set; } = OidcClientStatus.PendingApproval;
    public string? SecretVerifier { get; set; }
    public string? PreviousSecretVerifier { get; set; }
    public DateTimeOffset? PreviousSecretExpiresAt { get; set; }
    public string? BackchannelLogoutUri { get; set; }
    public bool OfflineAccessCredentialed { get; set; }
    // One registration per environment (item 5): dev/hml/prd are separate
    // clients with separate credentials.
    public string Environment { get; set; } = "production";
    public ClientAccessPolicy AccessPolicy { get; set; } = ClientAccessPolicy.Open;
    public Guid? RequestedByAccountId { get; set; }
    public Guid? ResponsibleAccountId { get; set; }
}

public sealed class ClientRedirectUri : Entity
{
    public Guid OidcClientId { get; set; }
    public required string Kind { get; set; }
    public required string ExactUri { get; set; }
}

public sealed class ClientProviderPolicy : Entity
{
    public Guid OidcClientId { get; set; }
    public Guid ProviderId { get; set; }
    public bool Allowed { get; set; }
    public int PolicyVersion { get; set; } = 1;
}

public sealed class ClientAssignment : Entity
{
    public Guid AccountId { get; set; }
    public Guid OidcClientId { get; set; }
    public AssignmentStatus Status { get; set; } = AssignmentStatus.Active;
    public string? Source { get; set; }
    public DateTimeOffset? RevokedAt { get; set; }
}

public sealed class UserConsent : Entity
{
    public Guid AccountId { get; set; }
    public Guid OidcClientId { get; set; }
    public string? Resource { get; set; }
    public required string ScopeSet { get; set; }
    public int PolicyVersion { get; set; } = 1;
    public ConsentStatus Status { get; set; } = ConsentStatus.Pending;
    public DateTimeOffset? GrantedAt { get; set; }
    public DateTimeOffset? RevokedAt { get; set; }
    public DateTimeOffset? ExpiresAt { get; set; }
}

public sealed class UserConsentEvent : Entity
{
    public Guid UserConsentId { get; set; }
    public required string EventType { get; set; }
    public string? Actor { get; set; }
    public string? CorrelationId { get; set; }
}

public sealed class OpSession : Entity
{
    public required string SessionIdHash { get; set; }
    public Guid AccountId { get; set; }
    public OpSessionState State { get; set; } = OpSessionState.Active;
    public DateTimeOffset AuthenticatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset LastActivityAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset IdleExpiresAt { get; set; }
    public DateTimeOffset AbsoluteExpiresAt { get; set; }
    public DateTimeOffset? TerminatedAt { get; set; }
}

public sealed class AuthenticationEvent : Entity
{
    public Guid OpSessionId { get; set; }
    public Guid? ExternalIdentityId { get; set; }
    public Guid? ProviderId { get; set; }
    public required string EventType { get; set; }
    public DateTimeOffset AuthenticatedAt { get; set; } = DateTimeOffset.UtcNow;
    public string? AuthenticationContextClass { get; set; }
    public string? AuthenticationMethods { get; set; }
    public string? CorrelationId { get; set; }
    public required string Result { get; set; }
}

public sealed class AuthenticationEventDependency : Entity
{
    public Guid AuthenticationEventId { get; set; }
    public Guid? ExternalIdentityId { get; set; }
    public Guid? ProviderId { get; set; }
    public required string Purpose { get; set; }
}

public sealed class AuthorizationTransaction : Entity
{
    public Guid OidcClientId { get; set; }
    public Guid? AccountId { get; set; }
    public Guid? OpSessionId { get; set; }
    public required string ExactRedirectUri { get; set; }
    public required string RequestedScopes { get; set; }
    public string? Resource { get; set; }
    public required string CodeChallenge { get; set; }
    public required string CodeChallengeMethod { get; set; } = "S256";
    public required string State { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
}

public sealed class ClientGrant : Entity
{
    public Guid AccountId { get; set; }
    public Guid OidcClientId { get; set; }
    public required string ScopeCeiling { get; set; }
    public int AuthorizationVersion { get; set; } = 1;
    public GrantState State { get; set; } = GrantState.Active;
    public DateTimeOffset? ExpiresAt { get; set; }
    public DateTimeOffset? RevokedAt { get; set; }
}

public sealed class RefreshTokenFamily : Entity
{
    public Guid ClientGrantId { get; set; }
    public Guid OpSessionId { get; set; }
    public required string Resource { get; set; }
    public RefreshFamilyState State { get; set; } = RefreshFamilyState.Active;
    public int RotationVersion { get; set; }
    public DateTimeOffset? LastRotatedAt { get; set; }
    public DateTimeOffset AbsoluteExpiresAt { get; set; }
    public DateTimeOffset? RevokedAt { get; set; }
}

public sealed class TokenSessionAssociation : Entity
{
    public required string TokenEntryId { get; set; }
    public Guid OpSessionId { get; set; }
    public Guid OidcClientId { get; set; }
    public Guid ClientGrantId { get; set; }
    public Guid? RefreshTokenFamilyId { get; set; }
    public required string Resource { get; set; }
    public required string TokenType { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
}

public sealed class RefreshTokenRecord : Entity
{
    public Guid RefreshTokenFamilyId { get; set; }
    public required string KeyedHash { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? ConsumedAt { get; set; }
    public DateTimeOffset? RevokedAt { get; set; }
    public Guid? ReplacementTokenId { get; set; }
}

public sealed class RevocationEvent : Entity
{
    public Guid? AccountId { get; set; }
    public required string EventType { get; set; }
    public required string Scope { get; set; }
    public string? AffectedRecordIds { get; set; }
    public string? Actor { get; set; }
    public string? CorrelationId { get; set; }
    public DateTimeOffset OccurredAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class LogoutDelivery : Entity
{
    public Guid RevocationEventId { get; set; }
    public Guid OidcClientId { get; set; }
    public string? TargetSessionId { get; set; }
    public string? TargetSubject { get; set; }
    public required string DeduplicationKey { get; set; }
    public DeliveryState State { get; set; } = DeliveryState.Pending;
    public string? EncryptedLogoutToken { get; set; }
    public int AttemptCount { get; set; }
    public DateTimeOffset? NextAttemptAt { get; set; }
    public DateTimeOffset? LastAttemptAt { get; set; }
    public DateTimeOffset? AcknowledgedAt { get; set; }
}

public sealed class LogoutDeliveryAttempt : Entity
{
    public Guid LogoutDeliveryId { get; set; }
    public DateTimeOffset AttemptedAt { get; set; } = DateTimeOffset.UtcNow;
    public required string Outcome { get; set; }
    public int? HttpStatus { get; set; }
    public string? SafeDiagnostics { get; set; }
}

public sealed class SecurityAuditEvent : Entity
{
    public required string EventType { get; set; }
    public string? Actor { get; set; }
    public Guid? AccountId { get; set; }
    public string? TargetType { get; set; }
    public string? TargetId { get; set; }
    public string? CorrelationId { get; set; }
    public required string Outcome { get; set; }
    public string? SafeMetadata { get; set; }
    public DateTimeOffset OccurredAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class SecurityOutboxEvent : Entity
{
    public required string EventType { get; set; }
    public string? AggregateReference { get; set; }
    public required string SafePayload { get; set; }
    public int PayloadVersion { get; set; } = 1;
    public DateTimeOffset? ProcessedAt { get; set; }
}

/// <summary>
/// First-administrator bootstrap consumption (item 8F): the one-time
/// installation secret dies forever once this row exists.
/// </summary>
public sealed class AdministratorBootstrap : Entity
{
    public Guid AccountId { get; set; }
    public DateTimeOffset ConsumedAt { get; set; } = DateTimeOffset.UtcNow;
}
