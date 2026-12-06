namespace AuthGateway.Poc.Api.Persistence;

public sealed class PocRefreshResponseDelayState
{
    private int _refreshResponses;
    private int _pendingResponses;

    public int RefreshResponses => Volatile.Read(ref _refreshResponses);

    public int PendingResponses => Volatile.Read(ref _pendingResponses);

    public void MarkResponsePending()
    {
        Interlocked.Increment(ref _refreshResponses);
        Interlocked.Increment(ref _pendingResponses);
    }

    public void MarkResponseCompleted() =>
        Interlocked.Decrement(ref _pendingResponses);
}
