using AuthGateway.Poc.Bff.Data;
using Microsoft.EntityFrameworkCore;

namespace AuthGateway.Poc.Bff.Persistence;

public static class RefreshAttemptStates
{
    public const string Ready = "Ready";
    public const string InProgress = "InProgress";
    public const string ReauthenticationRequired = "ReauthenticationRequired";
    public const string Revoked = "Revoked";
}

public enum RefreshAcquireStatus
{
    Acquired,
    InProgress,
    ReauthenticationRequired,
    Revoked
}

public sealed record BffRefreshLease(
    string SessionHandleHash,
    Guid LeaseId,
    long Generation,
    DateTimeOffset ExpiresAt);

public sealed record RefreshAcquireResult(
    RefreshAcquireStatus Status,
    BffRefreshLease? Lease = null);

/// <summary>
/// Coordinates refresh-token redemption across BFF instances using PostgreSQL compare-and-set updates.
/// No database transaction is held while the caller performs the upstream HTTP request.
/// </summary>
public sealed class BffRefreshCoordinator(
    IDbContextFactory<BffSessionDbContext> contextFactory,
    TimeProvider timeProvider)
{
    public async Task<RefreshAcquireResult> TryAcquireAsync(
        string sessionHandleHash,
        TimeSpan leaseDuration,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sessionHandleHash);
        if (sessionHandleHash.Length != 64)
            throw new ArgumentException("A SHA-256 session handle hash is required.", nameof(sessionHandleHash));
        if (leaseDuration <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(leaseDuration));

        var now = timeProvider.GetUtcNow();
        await using var database = await contextFactory.CreateDbContextAsync(cancellationToken);
        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);

        var session = await database.Sessions
            .FromSql($"""SELECT * FROM bff_sessions WHERE "SessionHandleHash" = {sessionHandleHash} FOR UPDATE""")
            .SingleOrDefaultAsync(cancellationToken);
        if (session is null || session.RevokedAt is not null ||
            session.IdleExpiresAt <= now || session.AbsoluteExpiresAt <= now)
        {
            await transaction.CommitAsync(cancellationToken);
            return new RefreshAcquireResult(RefreshAcquireStatus.Revoked);
        }

        await database.Database.ExecuteSqlAsync($"""
            INSERT INTO bff_refresh_attempts
                (session_handle_hash, state, generation, updated_at)
            VALUES
                ({sessionHandleHash}, {RefreshAttemptStates.Ready}, 0, {now})
            ON CONFLICT (session_handle_hash) DO NOTHING
            """, cancellationToken);

        // Once dispatch may have happened, lease expiry is not permission to redeem
        // the same refresh token again. Fail closed and require a fresh authorization.
        await database.RefreshAttempts
            .Where(attempt =>
                attempt.SessionHandleHash == sessionHandleHash &&
                attempt.State == RefreshAttemptStates.InProgress &&
                attempt.LeaseExpiresAt <= now &&
                attempt.DispatchStartedAt != null)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(attempt => attempt.State, RefreshAttemptStates.ReauthenticationRequired)
                .SetProperty(attempt => attempt.LeaseId, (Guid?)null)
                .SetProperty(attempt => attempt.LeaseExpiresAt, (DateTimeOffset?)null)
                .SetProperty(attempt => attempt.FailureCode, "refresh-outcome-unknown")
                .SetProperty(attempt => attempt.UpdatedAt, now), cancellationToken);

        var leaseId = Guid.NewGuid();
        var expiresAt = now.Add(leaseDuration);
        var acquired = await database.RefreshAttempts
            .Where(attempt =>
                attempt.SessionHandleHash == sessionHandleHash &&
                (attempt.State == RefreshAttemptStates.Ready ||
                 (attempt.State == RefreshAttemptStates.InProgress &&
                  attempt.LeaseExpiresAt <= now &&
                  attempt.DispatchStartedAt == null)))
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(attempt => attempt.State, RefreshAttemptStates.InProgress)
                .SetProperty(attempt => attempt.LeaseId, leaseId)
                .SetProperty(attempt => attempt.LeaseExpiresAt, expiresAt)
                .SetProperty(attempt => attempt.DispatchStartedAt, (DateTimeOffset?)null)
                .SetProperty(attempt => attempt.Generation, attempt => attempt.Generation + 1)
                .SetProperty(attempt => attempt.FailureCode, (string?)null)
                .SetProperty(attempt => attempt.UpdatedAt, now), cancellationToken);

        var current = await database.RefreshAttempts.AsNoTracking()
            .SingleAsync(attempt => attempt.SessionHandleHash == sessionHandleHash, cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        if (acquired == 1)
        {
            return new RefreshAcquireResult(
                RefreshAcquireStatus.Acquired,
                new BffRefreshLease(sessionHandleHash, leaseId, current.Generation, expiresAt));
        }

        var status = current.State switch
        {
            RefreshAttemptStates.ReauthenticationRequired => RefreshAcquireStatus.ReauthenticationRequired,
            RefreshAttemptStates.Revoked => RefreshAcquireStatus.Revoked,
            _ => RefreshAcquireStatus.InProgress
        };

        return new RefreshAcquireResult(status);
    }

    public async Task<bool> MarkRequestDispatchedAsync(
        BffRefreshLease lease,
        CancellationToken cancellationToken = default)
    {
        var now = timeProvider.GetUtcNow();
        await using var database = await contextFactory.CreateDbContextAsync(cancellationToken);
        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
        var session = await database.Sessions
            .FromSql($"""SELECT * FROM bff_sessions WHERE "SessionHandleHash" = {lease.SessionHandleHash} FOR UPDATE""")
            .SingleOrDefaultAsync(cancellationToken);
        if (session is null || session.RevokedAt is not null ||
            session.IdleExpiresAt <= now || session.AbsoluteExpiresAt <= now)
        {
            await transaction.CommitAsync(cancellationToken);
            return false;
        }

        var updated = await database.RefreshAttempts
            .Where(attempt =>
                attempt.SessionHandleHash == lease.SessionHandleHash &&
                attempt.State == RefreshAttemptStates.InProgress &&
                attempt.LeaseId == lease.LeaseId &&
                attempt.Generation == lease.Generation &&
                attempt.LeaseExpiresAt > now &&
                attempt.DispatchStartedAt == null)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(attempt => attempt.DispatchStartedAt, now)
                .SetProperty(attempt => attempt.UpdatedAt, now), cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return updated == 1;
    }

    public async Task<bool> CompleteAsync(
        BffRefreshLease lease,
        CancellationToken cancellationToken = default)
    {
        var now = timeProvider.GetUtcNow();
        await using var database = await contextFactory.CreateDbContextAsync(cancellationToken);
        return await database.RefreshAttempts
            .Where(attempt =>
                attempt.SessionHandleHash == lease.SessionHandleHash &&
                attempt.State == RefreshAttemptStates.InProgress &&
                attempt.LeaseId == lease.LeaseId &&
                attempt.Generation == lease.Generation &&
                attempt.LeaseExpiresAt > now &&
                attempt.DispatchStartedAt != null)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(attempt => attempt.State, RefreshAttemptStates.Ready)
                .SetProperty(attempt => attempt.LeaseId, (Guid?)null)
                .SetProperty(attempt => attempt.LeaseExpiresAt, (DateTimeOffset?)null)
                .SetProperty(attempt => attempt.DispatchStartedAt, (DateTimeOffset?)null)
                .SetProperty(attempt => attempt.FailureCode, (string?)null)
                .SetProperty(attempt => attempt.UpdatedAt, now), cancellationToken) == 1;
    }

    public async Task<bool> MarkAmbiguousAsync(
        BffRefreshLease lease,
        CancellationToken cancellationToken = default)
    {
        var now = timeProvider.GetUtcNow();
        await using var database = await contextFactory.CreateDbContextAsync(cancellationToken);
        return await database.RefreshAttempts
            .Where(attempt =>
                attempt.SessionHandleHash == lease.SessionHandleHash &&
                attempt.State == RefreshAttemptStates.InProgress &&
                attempt.LeaseId == lease.LeaseId &&
                attempt.Generation == lease.Generation)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(attempt => attempt.State, RefreshAttemptStates.ReauthenticationRequired)
                .SetProperty(attempt => attempt.LeaseId, (Guid?)null)
                .SetProperty(attempt => attempt.LeaseExpiresAt, (DateTimeOffset?)null)
                .SetProperty(attempt => attempt.FailureCode, "refresh-outcome-unknown")
                .SetProperty(attempt => attempt.UpdatedAt, now), cancellationToken) == 1;
    }

    public async Task<bool> MarkDefinitiveFailureAsync(
        BffRefreshLease lease,
        string failureCode,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(failureCode);
        failureCode = failureCode.Length > 100 ? failureCode[..100] : failureCode;
        var now = timeProvider.GetUtcNow();
        await using var database = await contextFactory.CreateDbContextAsync(cancellationToken);
        return await database.RefreshAttempts
            .Where(attempt =>
                attempt.SessionHandleHash == lease.SessionHandleHash &&
                attempt.State == RefreshAttemptStates.InProgress &&
                attempt.LeaseId == lease.LeaseId &&
                attempt.Generation == lease.Generation)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(attempt => attempt.State, RefreshAttemptStates.Revoked)
                .SetProperty(attempt => attempt.LeaseId, (Guid?)null)
                .SetProperty(attempt => attempt.LeaseExpiresAt, (DateTimeOffset?)null)
                .SetProperty(attempt => attempt.FailureCode, failureCode)
                .SetProperty(attempt => attempt.UpdatedAt, now), cancellationToken) == 1;
    }

    public async Task RevokeAsync(
        string sessionHandleHash,
        string reason,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        var now = timeProvider.GetUtcNow();
        await using var database = await contextFactory.CreateDbContextAsync(cancellationToken);
        await database.RefreshAttempts
            .Where(attempt => attempt.SessionHandleHash == sessionHandleHash)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(attempt => attempt.State, RefreshAttemptStates.Revoked)
                .SetProperty(attempt => attempt.LeaseId, (Guid?)null)
                .SetProperty(attempt => attempt.LeaseExpiresAt, (DateTimeOffset?)null)
                .SetProperty(attempt => attempt.FailureCode, reason)
                .SetProperty(attempt => attempt.UpdatedAt, now), cancellationToken);
    }
}
