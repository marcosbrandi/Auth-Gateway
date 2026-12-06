namespace AuthGateway.Poc.Api.Persistence;

public sealed class PocBackchannelLogoutDispatchState
{
    private int _pendingDispatches;
    public int PendingDispatches => Volatile.Read(ref _pendingDispatches);
    public void Begin() => Interlocked.Increment(ref _pendingDispatches);
    public void End() => Interlocked.Decrement(ref _pendingDispatches);
}
