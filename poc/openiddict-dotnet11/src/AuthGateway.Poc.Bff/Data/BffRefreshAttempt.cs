namespace AuthGateway.Poc.Bff.Data;

public sealed class BffRefreshAttempt
{
    public required string SessionHandleHash { get; set; }
    public required string State { get; set; }
    public long Generation { get; set; }
    public Guid? LeaseId { get; set; }
    public DateTimeOffset? LeaseExpiresAt { get; set; }
    public DateTimeOffset? DispatchStartedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public string? FailureCode { get; set; }
}
