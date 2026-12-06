namespace AuthGateway.Poc.Api.Data;

public sealed class PocOpSessionRecord
{
    public required string SessionId { get; set; }
    public required string Subject { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? RevokedAt { get; set; }
}
