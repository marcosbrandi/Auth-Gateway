namespace AuthGateway.Poc.Bff.Data;

public sealed class BffBackchannelLogoutReplayRecord
{
    public required string Issuer { get; set; }
    public required string ClientId { get; set; }
    public required string TokenId { get; set; }
    public DateTimeOffset ReceivedAt { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
}
