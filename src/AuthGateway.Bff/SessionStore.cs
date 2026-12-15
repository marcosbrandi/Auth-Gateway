namespace AuthGateway.Bff;

/// <summary>
/// One durable BFF session. The browser cookie carries only the opaque
/// handle; the store keeps its SHA-256 hash. The ticket payload (claims and
/// saved tokens) is Data-Protection-protected before it reaches the store.
/// </summary>
public sealed class BffSessionRecord
{
    public required string HandleHash { get; set; }
    public required string ClientId { get; set; }
    public required string Issuer { get; set; }
    public required string Subject { get; set; }
    public string? SessionId { get; set; }
    public string? LocalUserId { get; set; }
    public required byte[] ProtectedPayload { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset LastUsedAt { get; set; }
    public DateTimeOffset IdleExpiresAt { get; set; }
    public DateTimeOffset AbsoluteExpiresAt { get; set; }
    public bool Revoked { get; set; }
    public string? RefreshLeaseOwner { get; set; }
    public DateTimeOffset? RefreshLeaseExpiresAt { get; set; }
    public DateTimeOffset? RefreshLeaseDispatchStartedAt { get; set; }
    public long RefreshFencingToken { get; set; }
}

/// <summary>Counts of expired auxiliary records removed by one bounded cleanup pass.</summary>
public sealed record BffExpiredAuxiliaryCleanupResult(
    int LinkTransactionsDeleted,
    int LogoutReplaysDeleted)
{
    public int TotalDeleted => LinkTransactionsDeleted + LogoutReplaysDeleted;
}

/// <summary>A one-time, expiring account-linking transaction (hash only).</summary>
public sealed class BffLinkTransactionRecord
{
    public required string TokenHash { get; set; }
    public required string LocalUserId { get; set; }
    public required string SessionId { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
}

/// <summary>
/// Durable BFF persistence (item 9): sessions, linking transactions and
/// Back-Channel Logout replay records, in the consumer's own database.
/// Implementations must make lease acquisition, refresh commit and
/// transaction consumption atomic (conditional update / compare-and-swap).
/// An expired lease with an owner is ambiguous: the refresh request may have
/// reached the issuer before the owner crashed. The session must be retired,
/// never transferred to another owner for replay of the old refresh token.
/// </summary>
public interface IBffSessionStore
{
    Task StoreSessionAsync(BffSessionRecord record, CancellationToken cancellationToken);

    Task<BffSessionRecord?> RetrieveSessionAsync(string handleHash, CancellationToken cancellationToken);

    /// <summary>Renews payload/activity only if still live; false if revoked/expired.</summary>
    Task<bool> RenewSessionAsync(
        string handleHash, byte[] protectedPayload,
        DateTimeOffset lastUsedAt, DateTimeOffset idleExpiresAt,
        CancellationToken cancellationToken);

    /// <summary>Atomically updates activity without replacing the ticket payload.</summary>
    Task<bool> TouchSessionAsync(
        string handleHash, DateTimeOffset lastUsedAt, DateTimeOffset idleExpiresAt,
        CancellationToken cancellationToken);

    /// <summary>
    /// Atomically records a client-scoped logout replay key and revokes only
    /// sessions matching issuer/client/sid, plus sub when supplied.
    /// Returns true for both first delivery and an idempotent duplicate.
    /// </summary>
    Task<bool> ProcessBackchannelLogoutAsync(
        string issuer, string clientId, string tokenId, DateTimeOffset replayExpiresAt,
        string sessionId, string? subject, CancellationToken cancellationToken);

    /// <summary>
    /// Deletes at most <paramref name="batchSize"/> expired sessions. A session
    /// is expired when its idle or absolute expiry is at/before <paramref name="now"/>.
    /// Active refresh leases and ambiguous dispatched refreshes are preserved.
    /// Implementations must recheck eligibility when deleting to avoid racing renewal.
    /// Batch size must be between 1 and 500.
    /// </summary>
    Task<int> DeleteExpiredSessionsAsync(
        DateTimeOffset now, int batchSize, CancellationToken cancellationToken);

    Task RemoveSessionAsync(string handleHash, CancellationToken cancellationToken);

    /// <summary>
    /// Atomically acquires the refresh lease. Returns the fencing token, or
    /// null when another owner holds an unexpired lease.
    /// </summary>
    Task<long?> TryAcquireRefreshLeaseAsync(
        string handleHash, string owner, DateTimeOffset expiresAt,
        CancellationToken cancellationToken);

    /// <summary>
    /// Persistently marks that the refresh-token request may now be dispatched.
    /// After this marker is set, an expired lease must fail closed rather than
    /// allowing another process to reuse the same refresh token.
    /// </summary>
    Task<bool> MarkRefreshDispatchStartedAsync(
        string handleHash, string owner, long fencingToken,
        CancellationToken cancellationToken);

    /// <summary>
    /// Commits a refreshed payload only for the current lease owner/fencing
    /// token on a live session; a successful commit clears the dispatch marker.
    /// False means the commit lost and the caller must not use refreshed tokens.
    /// </summary>
    Task<bool> CommitRefreshAsync(
        string handleHash, string owner, long fencingToken, byte[] protectedPayload,
        CancellationToken cancellationToken);

    Task ReleaseRefreshLeaseAsync(
        string handleHash, string owner, long fencingToken, CancellationToken cancellationToken);

    /// <summary>
    /// Deletes expired account-link transactions and Back-Channel Logout replay
    /// records. Each table is independently limited to <paramref name="batchSize"/>
    /// rows per call (1–500), and expiry is rechecked by the persistence operation.
    /// </summary>
    Task<BffExpiredAuxiliaryCleanupResult> DeleteExpiredAuxiliaryRecordsAsync(
        DateTimeOffset now, int batchSize, CancellationToken cancellationToken);

    Task StoreLinkTransactionAsync(BffLinkTransactionRecord record, CancellationToken cancellationToken);

    /// <summary>Deletes at most 500 expired one-time account-link transactions.</summary>
    Task<int> DeleteExpiredLinkTransactionsAsync(
        DateTimeOffset now, int batchSize, CancellationToken cancellationToken);

    /// <summary>Deletes at most 500 expired Back-Channel Logout replay records.</summary>
    Task<int> DeleteExpiredLogoutReplaysAsync(
        DateTimeOffset now, int batchSize, CancellationToken cancellationToken);

    /// <summary>Atomically consumes a linking transaction; null if unknown/replayed.</summary>
    Task<BffLinkTransactionRecord?> ConsumeLinkTransactionAsync(
        string tokenHash, CancellationToken cancellationToken);

}

/// <summary>
/// In-memory store for tests and Development only. Registration outside
/// Development fails closed at startup (durable store is mandatory, 10C).
/// </summary>
/// <summary>
/// Non-invasive readiness probe for the configured BFF session persistence.
/// Implementations must not return or log connection details or session data.
/// </summary>
public interface IBffSessionStoreHealthProbe
{
    Task<bool> CheckHealthAsync(CancellationToken cancellationToken);
}

public sealed class InMemoryBffSessionStore(TimeProvider timeProvider) : IBffSessionStore, IBffSessionStoreHealthProbe
{
    private readonly object _gate = new();
    private readonly Dictionary<string, BffSessionRecord> _sessions = new(StringComparer.Ordinal);
    private readonly Dictionary<string, BffLinkTransactionRecord> _links = new(StringComparer.Ordinal);
    private readonly Dictionary<string, DateTimeOffset> _replays = new(StringComparer.Ordinal);

    public Task<bool> CheckHealthAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(true);
    }

    public Task StoreSessionAsync(BffSessionRecord record, CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            _sessions[record.HandleHash] = Clone(record);
        }

        return Task.CompletedTask;
    }

    public Task<BffSessionRecord?> RetrieveSessionAsync(
        string handleHash, CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            return Task.FromResult(
                _sessions.TryGetValue(handleHash, out var record) ? Clone(record) : null);
        }
    }

    public Task<bool> RenewSessionAsync(
        string handleHash, byte[] protectedPayload,
        DateTimeOffset lastUsedAt, DateTimeOffset idleExpiresAt,
        CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            if (!_sessions.TryGetValue(handleHash, out var record) || !IsLive(record))
            {
                return Task.FromResult(false);
            }

            record.ProtectedPayload = protectedPayload;
            record.LastUsedAt = lastUsedAt;
            record.IdleExpiresAt = idleExpiresAt;
            return Task.FromResult(true);
        }
    }

    public Task<bool> TouchSessionAsync(
        string handleHash, DateTimeOffset lastUsedAt, DateTimeOffset idleExpiresAt,
        CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            if (!_sessions.TryGetValue(handleHash, out var record) || !IsLive(record))
            {
                return Task.FromResult(false);
            }

            if (lastUsedAt >= record.LastUsedAt)
            {
                record.LastUsedAt = lastUsedAt;
                var boundedIdleExpiry = idleExpiresAt < record.AbsoluteExpiresAt
                    ? idleExpiresAt
                    : record.AbsoluteExpiresAt;
                if (boundedIdleExpiry > record.IdleExpiresAt)
                {
                    record.IdleExpiresAt = boundedIdleExpiry;
                }
            }

            return Task.FromResult(true);
        }
    }

    public Task<bool> ProcessBackchannelLogoutAsync(
        string issuer, string clientId, string tokenId, DateTimeOffset replayExpiresAt,
        string sessionId, string? subject, CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            var now = timeProvider.GetUtcNow();
            var replayKey = $"{issuer}\n{clientId}\n{tokenId}";
            if (_replays.TryGetValue(replayKey, out var existingExpiry))
            {
                if (existingExpiry > now)
                {
                    return Task.FromResult(true);
                }

                // Reuse of the same replay key after its retention boundary
                // removes only that one expired key; bulk cleanup is explicit.
                _replays.Remove(replayKey);
            }

            _replays.Add(replayKey, replayExpiresAt);
            foreach (var record in _sessions.Values.Where(r =>
                         !r.Revoked &&
                         r.Issuer == issuer &&
                         r.ClientId == clientId &&
                         r.SessionId == sessionId &&
                         (subject is null || r.Subject == subject)))
            {
                record.Revoked = true;
                record.RefreshLeaseOwner = null;
                record.RefreshLeaseExpiresAt = null;
                record.RefreshLeaseDispatchStartedAt = null;
                record.RefreshFencingToken++;
            }

            return Task.FromResult(true);
        }
    }

    public Task<int> DeleteExpiredSessionsAsync(
        DateTimeOffset now, int batchSize, CancellationToken cancellationToken)
    {
        if (batchSize is < 1 or > 500)
        {
            throw new ArgumentOutOfRangeException(nameof(batchSize),
                "Session cleanup batch size must be between 1 and 500.");
        }

        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            var expired = _sessions.Values
                .Where(record =>
                    (record.IdleExpiresAt <= now || record.AbsoluteExpiresAt <= now) &&
                    record.RefreshLeaseDispatchStartedAt is null &&
                    ((record.RefreshLeaseOwner is null && record.RefreshLeaseExpiresAt is null) ||
                     (record.RefreshLeaseExpiresAt is not null && record.RefreshLeaseExpiresAt <= now)))
                .OrderBy(record => record.IdleExpiresAt)
                .ThenBy(record => record.AbsoluteExpiresAt)
                .ThenBy(record => record.HandleHash, StringComparer.Ordinal)
                .Take(batchSize)
                .Select(record => record.HandleHash)
                .ToArray();

            foreach (var handleHash in expired)
            {
                _sessions.Remove(handleHash);
            }

            return Task.FromResult(expired.Length);
        }
    }

    public Task RemoveSessionAsync(string handleHash, CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            _sessions.Remove(handleHash);
        }

        return Task.CompletedTask;
    }

    public Task<long?> TryAcquireRefreshLeaseAsync(
        string handleHash, string owner, DateTimeOffset expiresAt,
        CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            if (!_sessions.TryGetValue(handleHash, out var record) || !IsLive(record))
            {
                return Task.FromResult<long?>(null);
            }

            var now = timeProvider.GetUtcNow();
            if (record.RefreshLeaseDispatchStartedAt is not null ||
                (record.RefreshLeaseOwner is not null &&
                 record.RefreshLeaseExpiresAt > now))
            {
                return Task.FromResult<long?>(null);
            }

            // An expired lease without a dispatch marker is safe to transfer:
            // the previous process durably recorded that it had not sent the
            // one-time refresh token to the issuer.
            record.RefreshLeaseOwner = owner;
            record.RefreshLeaseExpiresAt = expiresAt;
            record.RefreshFencingToken++;
            return Task.FromResult<long?>(record.RefreshFencingToken);
        }
    }

    public Task<bool> MarkRefreshDispatchStartedAsync(
        string handleHash, string owner, long fencingToken,
        CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            var now = timeProvider.GetUtcNow();
            if (!_sessions.TryGetValue(handleHash, out var record) || !IsLive(record) ||
                record.RefreshLeaseOwner != owner ||
                record.RefreshFencingToken != fencingToken ||
                record.RefreshLeaseExpiresAt is null ||
                record.RefreshLeaseExpiresAt <= now ||
                record.RefreshLeaseDispatchStartedAt is not null)
            {
                return Task.FromResult(false);
            }

            record.RefreshLeaseDispatchStartedAt = now;
            return Task.FromResult(true);
        }
    }

    public Task<bool> CommitRefreshAsync(
        string handleHash, string owner, long fencingToken, byte[] protectedPayload,
        CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            var now = timeProvider.GetUtcNow();
            if (!_sessions.TryGetValue(handleHash, out var record) || !IsLive(record) ||
                record.RefreshLeaseOwner != owner ||
                record.RefreshFencingToken != fencingToken ||
                record.RefreshLeaseDispatchStartedAt is null ||
                record.RefreshLeaseExpiresAt is null ||
                record.RefreshLeaseExpiresAt <= now)
            {
                return Task.FromResult(false);
            }

            record.ProtectedPayload = protectedPayload;
            record.RefreshLeaseOwner = null;
            record.RefreshLeaseExpiresAt = null;
            record.RefreshLeaseDispatchStartedAt = null;
            return Task.FromResult(true);
        }
    }

    public Task ReleaseRefreshLeaseAsync(
        string handleHash, string owner, long fencingToken, CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            if (_sessions.TryGetValue(handleHash, out var record) &&
                record.RefreshLeaseOwner == owner &&
                record.RefreshFencingToken == fencingToken &&
                record.RefreshLeaseDispatchStartedAt is null)
            {
                record.RefreshLeaseOwner = null;
                record.RefreshLeaseExpiresAt = null;
            }
        }

        return Task.CompletedTask;
    }

    public Task StoreLinkTransactionAsync(
        BffLinkTransactionRecord record, CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            _links[record.TokenHash] = record;
        }

        return Task.CompletedTask;
    }

    public Task<BffExpiredAuxiliaryCleanupResult> DeleteExpiredAuxiliaryRecordsAsync(
        DateTimeOffset now, int batchSize, CancellationToken cancellationToken)
    {
        if (batchSize is < 1 or > 500)
        {
            throw new ArgumentOutOfRangeException(nameof(batchSize),
                "Auxiliary cleanup batch size must be between 1 and 500.");
        }

        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            var expiredLinks = _links.Values
                .Where(record => record.ExpiresAt <= now)
                .OrderBy(record => record.ExpiresAt)
                .ThenBy(record => record.TokenHash, StringComparer.Ordinal)
                .Take(batchSize)
                .Select(record => record.TokenHash)
                .ToArray();
            foreach (var tokenHash in expiredLinks)
            {
                _links.Remove(tokenHash);
            }

            var expiredReplays = _replays
                .Where(record => record.Value <= now)
                .OrderBy(record => record.Value)
                .ThenBy(record => record.Key, StringComparer.Ordinal)
                .Take(batchSize)
                .Select(record => record.Key)
                .ToArray();
            foreach (var replayKey in expiredReplays)
            {
                _replays.Remove(replayKey);
            }

            return Task.FromResult(new BffExpiredAuxiliaryCleanupResult(
                expiredLinks.Length, expiredReplays.Length));
        }
    }

    public Task<int> DeleteExpiredLinkTransactionsAsync(
        DateTimeOffset now, int batchSize, CancellationToken cancellationToken)
    {
        ValidateCleanupBatchSize(batchSize);
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            var expired = _links.Values
                .Where(record => record.ExpiresAt <= now)
                .OrderBy(record => record.ExpiresAt)
                .ThenBy(record => record.TokenHash, StringComparer.Ordinal)
                .Take(batchSize)
                .Select(record => record.TokenHash)
                .ToArray();

            foreach (var tokenHash in expired)
            {
                _links.Remove(tokenHash);
            }

            return Task.FromResult(expired.Length);
        }
    }

    public Task<int> DeleteExpiredLogoutReplaysAsync(
        DateTimeOffset now, int batchSize, CancellationToken cancellationToken)
    {
        ValidateCleanupBatchSize(batchSize);
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            var expired = _replays
                .Where(pair => pair.Value <= now)
                .OrderBy(pair => pair.Value)
                .ThenBy(pair => pair.Key, StringComparer.Ordinal)
                .Take(batchSize)
                .Select(pair => pair.Key)
                .ToArray();

            foreach (var replayKey in expired)
            {
                _replays.Remove(replayKey);
            }

            return Task.FromResult(expired.Length);
        }
    }

    private static void ValidateCleanupBatchSize(int batchSize)
    {
        if (batchSize is < 1 or > 500)
        {
            throw new ArgumentOutOfRangeException(nameof(batchSize),
                "Cleanup batch size must be between 1 and 500.");
        }
    }

    public Task<BffLinkTransactionRecord?> ConsumeLinkTransactionAsync(
        string tokenHash, CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            return Task.FromResult(
                _links.Remove(tokenHash, out var record) ? record : null);
        }
    }

    private bool IsLive(BffSessionRecord record)
    {
        var now = timeProvider.GetUtcNow();
        return !record.Revoked && record.IdleExpiresAt > now && record.AbsoluteExpiresAt > now;
    }

    private static BffSessionRecord Clone(BffSessionRecord record) => new()
    {
        HandleHash = record.HandleHash,
        ClientId = record.ClientId,
        Issuer = record.Issuer,
        Subject = record.Subject,
        SessionId = record.SessionId,
        LocalUserId = record.LocalUserId,
        ProtectedPayload = record.ProtectedPayload,
        CreatedAt = record.CreatedAt,
        LastUsedAt = record.LastUsedAt,
        IdleExpiresAt = record.IdleExpiresAt,
        AbsoluteExpiresAt = record.AbsoluteExpiresAt,
        Revoked = record.Revoked,
        RefreshLeaseOwner = record.RefreshLeaseOwner,
        RefreshLeaseExpiresAt = record.RefreshLeaseExpiresAt,
        RefreshLeaseDispatchStartedAt = record.RefreshLeaseDispatchStartedAt,
        RefreshFencingToken = record.RefreshFencingToken
    };
}
