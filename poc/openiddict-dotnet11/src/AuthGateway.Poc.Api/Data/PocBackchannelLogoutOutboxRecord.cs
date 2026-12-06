namespace AuthGateway.Poc.Api.Data;

public sealed class PocBackchannelLogoutOutboxRecord
{
    public Guid Id { get; set; }
    public required string SessionId { get; set; }
    public required string ClientId { get; set; }
    public required string Endpoint { get; set; }
    public required string LogoutToken { get; set; }
    public required string TokenId { get; set; }
    public required string Status { get; set; }
    public int Attempts { get; set; }
    public DateTimeOffset NextAttemptAt { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? LeaseExpiresAt { get; set; }
    public Guid? LeaseId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? DeliveredAt { get; set; }
    public string? LastError { get; set; }
}
