namespace AuthGateway.Poc.Api.Persistence;

public sealed class PocBackchannelLogoutAckState
{
    private int _pendingAcknowledgements;

    public int PendingAcknowledgements => Volatile.Read(ref _pendingAcknowledgements);

    public void Begin() => Interlocked.Increment(ref _pendingAcknowledgements);

    public void End() => Interlocked.Decrement(ref _pendingAcknowledgements);
}
