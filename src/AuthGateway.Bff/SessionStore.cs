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
    public long RefreshFencingToken { get; set; }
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
/// transaction consumption atomic (conditional update / compare-and-swap):
/// an expired lease never authorizes token reuse, and a revoked session is
/// never resurrected by a concurrent renewal.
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
    /// sessions matching issuer/client and sid (plus sub when supplied), or
    /// issuer/client/sub for an explicitly subject-wide token.
    /// Returns true for both first delivery and an idempotent duplicate.
    /// </summary>
    Task<bool> ProcessBackchannelLogoutAsync(
        string issuer, string clientId, string tokenId, DateTimeOffset replayExpiresAt,
        string? sessionId, string? subject, CancellationToken cancellationToken);

    Task RemoveSessionAsync(string handleHash, CancellationToken cancellationToken);

    /// <summary>Revokes every session for the OP session id; returns the count.</summary>
    Task<int> RevokeSessionsBySessionIdAsync(string sessionId, CancellationToken cancellationToken);

    /// <summary>Revokes every session for the subject; returns the count.</summary>
    Task<int> RevokeSessionsBySubjectAsync(
        string issuer, string subject, CancellationToken cancellationToken);

    /// <summary>
    /// Atomically acquires the refresh lease. Returns the fencing token, or
    /// null when another owner holds an unexpired lease.
    /// </summary>
    Task<long?> TryAcquireRefreshLeaseAsync(
        string handleHash, string owner, DateTimeOffset expiresAt,
        CancellationToken cancellationToken);

    /// <summary>
    /// Commits a refreshed payload only for the current lease owner/fencing
    /// token on a live session; false means the commit lost and the caller
    /// must not use the refreshed tokens.
    /// </summary>
    Task<bool> CommitRefreshAsync(
        string handleHash, string owner, long fencingToken, byte[] protectedPayload,
        CancellationToken cancellationToken);

    Task ReleaseRefreshLeaseAsync(
        string handleHash, string owner, long fencingToken, CancellationToken cancellationToken);

    Task StoreLinkTransactionAsync(BffLinkTransactionRecord record, CancellationToken cancellationToken);

    /// <summary>Atomically consumes a linking transaction; null if unknown/replayed.</summary>
    Task<BffLinkTransactionRecord?> ConsumeLinkTransactionAsync(
        string tokenHash, CancellationToken cancellationToken);

    /// <summary>
    /// Records a Back-Channel Logout token id for replay protection. False
    /// when the jti was already seen.
    /// </summary>
    Task<bool> TryRecordLogoutReplayAsync(
        string tokenId, DateTimeOffset expiresAt, CancellationToken cancellationToken);
}

/// <summary>
/// In-memory store for tests and Development only. Registration outside
/// Development fails closed at startup (durable store is mandatory, 10C).
/// </summary>
public sealed class InMemoryBffSessionStore(TimeProvider timeProvider) : IBffSessionStore
{
    private readonly object _gate = new();
    private readonly Dictionary<string, BffSessionRecord> _sessions = new(StringComparer.Ordinal);
    private readonly Dictionary<string, BffLinkTransactionRecord> _links = new(StringComparer.Ordinal);
    private readonly Dictionary<string, DateTimeOffset> _replays = new(StringComparer.Ordinal);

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
        string? sessionId, string? subject, CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            var now = timeProvider.GetUtcNow();
            foreach (var stale in _replays.Where(p => p.Value <= now).Select(p => p.Key).ToList())
            {
                _replays.Remove(stale);
            }

            var replayKey = $"{issuer}\n{clientId}\n{tokenId}";
            if (_replays.ContainsKey(replayKey))
            {
                return Task.FromResult(true);
            }

            _replays.Add(replayKey, replayExpiresAt);
            foreach (var record in _sessions.Values.Where(r =>
                         !r.Revoked &&
                         r.Issuer == issuer &&
                         r.ClientId == clientId &&
                         (sessionId is not null
                             ? r.SessionId == sessionId &&
                               (subject is null || r.Subject == subject)
                             : r.Subject == subject)))
            {
                record.Revoked = true;
                record.RefreshLeaseOwner = null;
                record.RefreshLeaseExpiresAt = null;
                record.RefreshFencingToken++;
            }

            return Task.FromResult(true);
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

    public Task<int> RevokeSessionsBySessionIdAsync(
        string sessionId, CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            var count = 0;
            foreach (var record in _sessions.Values.Where(
                         r => !r.Revoked && r.SessionId == sessionId))
            {
                record.Revoked = true;
                count++;
            }

            return Task.FromResult(count);
        }
    }

    public Task<int> RevokeSessionsBySubjectAsync(
        string issuer, string subject, CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            var count = 0;
            foreach (var record in _sessions.Values.Where(
                         r => !r.Revoked && r.Issuer == issuer && r.Subject == subject))
            {
                record.Revoked = true;
                count++;
            }

            return Task.FromResult(count);
        }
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
            if (record.RefreshLeaseOwner is not null &&
                record.RefreshLeaseOwner != owner &&
                record.RefreshLeaseExpiresAt > now)
            {
                return Task.FromResult<long?>(null);
            }

            record.RefreshLeaseOwner = owner;
            record.RefreshLeaseExpiresAt = expiresAt;
            record.RefreshFencingToken++;
            return Task.FromResult<long?>(record.RefreshFencingToken);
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
                record.RefreshLeaseExpiresAt is null ||
                record.RefreshLeaseExpiresAt <= now)
            {
                return Task.FromResult(false);
            }

            record.ProtectedPayload = protectedPayload;
            record.RefreshLeaseOwner = null;
            record.RefreshLeaseExpiresAt = null;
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
                record.RefreshFencingToken == fencingToken)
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

    public Task<BffLinkTransactionRecord?> ConsumeLinkTransactionAsync(
        string tokenHash, CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            return Task.FromResult(
                _links.Remove(tokenHash, out var record) ? record : null);
        }
    }

    public Task<bool> TryRecordLogoutReplayAsync(
        string tokenId, DateTimeOffset expiresAt, CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            var now = timeProvider.GetUtcNow();
            foreach (var stale in _replays.Where(p => p.Value <= now).Select(p => p.Key).ToList())
            {
                _replays.Remove(stale);
            }

            return Task.FromResult(_replays.TryAdd(tokenId, expiresAt));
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
        RefreshFencingToken = record.RefreshFencingToken
    };
}
