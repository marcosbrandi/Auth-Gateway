namespace AuthGateway.Poc.Bff.Data;

public sealed class BffSessionRecord
{
    public required string SessionHandleHash { get; set; }
    public required string ClientId { get; set; }
    public required string Issuer { get; set; }
    public required string Subject { get; set; }
    public string? ProviderSessionId { get; set; }
    public required string ProtectedTicket { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset LastSeenAt { get; set; }
    public DateTimeOffset IdleExpiresAt { get; set; }
    public DateTimeOffset AbsoluteExpiresAt { get; set; }
    public DateTimeOffset? RevokedAt { get; set; }
    public string? RevocationReason { get; set; }
    public long ConcurrencyVersion { get; set; }
}
