namespace AuthGateway.Poc.Api.Data;

public sealed class PocOpClientSessionRecord
{
    public required string SessionId { get; set; }
    public required string ClientId { get; set; }
    public required string Subject { get; set; }
    public string? BackchannelLogoutUri { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
