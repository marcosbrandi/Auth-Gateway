using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Microsoft.Extensions.DependencyInjection;

namespace AuthGateway.Bff.EntityFrameworkCore;

/// <summary>
/// Dedicated BFF persistence context (item 9A): only the BFF session
/// tables, in the consumer's own database, separated from business tables
/// and from the Auth-Gateway database. The consumer provisions the schema
/// and runs migrations; nothing migrates automatically in production.
/// </summary>
public sealed class AuthGatewayBffDbContext(
    DbContextOptions<AuthGatewayBffDbContext> options) : DbContext(options)
{
    private static readonly ValueConverter<DateTimeOffset, long> UtcTicksConverter =
        new(value => value.UtcTicks,
            value => new DateTimeOffset(value, TimeSpan.Zero));

    private static readonly ValueConverter<DateTimeOffset?, long?> NullableUtcTicksConverter =
        new(value => value.HasValue ? value.Value.UtcTicks : null,
            value => value.HasValue ? new DateTimeOffset(value.Value, TimeSpan.Zero) : null);

    public DbSet<BffSessionEntity> Sessions => Set<BffSessionEntity>();
    public DbSet<BffLinkTransactionEntity> LinkTransactions => Set<BffLinkTransactionEntity>();
    public DbSet<BffLogoutReplayEntity> LogoutReplays => Set<BffLogoutReplayEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<BffSessionEntity>(entity =>
        {
            entity.ToTable("bff_sessions");
            entity.HasKey(e => e.HandleHash);
            entity.Property(e => e.HandleHash).HasMaxLength(64);
            entity.Property(e => e.ClientId).HasMaxLength(200);
            entity.Property(e => e.Issuer).HasMaxLength(500);
            entity.Property(e => e.Subject).HasMaxLength(200);
            entity.Property(e => e.SessionId).HasMaxLength(200);
            entity.Property(e => e.LocalUserId).HasMaxLength(200);
            entity.Property(e => e.CreatedAt).HasConversion(UtcTicksConverter);
            entity.Property(e => e.LastUsedAt).HasConversion(UtcTicksConverter);
            entity.Property(e => e.IdleExpiresAt).HasConversion(UtcTicksConverter);
            entity.Property(e => e.AbsoluteExpiresAt).HasConversion(UtcTicksConverter);
            entity.Property(e => e.RefreshLeaseExpiresAt).HasConversion(NullableUtcTicksConverter);
            entity.Property(e => e.RefreshLeaseDispatchStartedAt).HasConversion(NullableUtcTicksConverter);
            entity.HasIndex(e => e.SessionId);
            entity.HasIndex(e => new { e.Issuer, e.Subject });
            entity.HasIndex(e => e.IdleExpiresAt);
            entity.HasIndex(e => e.AbsoluteExpiresAt);
        });
        modelBuilder.Entity<BffLinkTransactionEntity>(entity =>
        {
            entity.ToTable("bff_link_transactions");
            entity.HasKey(e => e.TokenHash);
            entity.Property(e => e.TokenHash).HasMaxLength(64);
            entity.Property(e => e.LocalUserId).HasMaxLength(200);
            entity.Property(e => e.SessionId).HasMaxLength(200);
            entity.Property(e => e.ExpiresAt).HasConversion(UtcTicksConverter);
            entity.HasIndex(e => e.ExpiresAt);
        });
        modelBuilder.Entity<BffLogoutReplayEntity>(entity =>
        {
            entity.ToTable("bff_logout_replays");
            entity.HasKey(e => e.ReplayKey);
            entity.Property(e => e.ReplayKey).HasMaxLength(64);
            entity.Property(e => e.Issuer).HasMaxLength(500);
            entity.Property(e => e.ClientId).HasMaxLength(200);
            entity.Property(e => e.TokenId).HasMaxLength(200);
            entity.Property(e => e.ExpiresAt).HasConversion(UtcTicksConverter);
            entity.HasIndex(e => e.ExpiresAt);
        });
    }
}

public sealed class BffSessionEntity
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

public sealed class BffLinkTransactionEntity
{
    public required string TokenHash { get; set; }
    public required string LocalUserId { get; set; }
    public required string SessionId { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
}

public sealed class BffLogoutReplayEntity
{
    public required string ReplayKey { get; set; }
    public required string Issuer { get; set; }
    public required string ClientId { get; set; }
    public required string TokenId { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
}

public static class AuthGatewayBffEntityFrameworkCoreExtensions
{
    /// <summary>
    /// Registers the durable EF Core session store. The consumer supplies
    /// its database provider/connection; the BFF never chooses one.
    /// </summary>
    public static IServiceCollection AddAuthGatewayBffEntityFrameworkCore(
        this IServiceCollection services,
        Action<DbContextOptionsBuilder> configure)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configure);
        services.AddDbContextFactory<AuthGatewayBffDbContext>(configure);
        services.AddSingleton<IBffSessionStore, EfBffSessionStore>();
        services.AddSingleton<IBffSessionStoreHealthProbe, EfBffSessionStoreHealthProbe>();
        services.AddSingleton(new AuthGatewayBffExtensions.BffStoreMarker(IsDurable: true));
        return services;
    }
}

/// <summary>
/// Verifies that the consumer database is reachable and the required BFF
/// session table can be queried. No session payload or identifier is read.
/// </summary>
internal sealed class EfBffSessionStoreHealthProbe(
    IDbContextFactory<AuthGatewayBffDbContext> factory) : IBffSessionStoreHealthProbe
{
    public async Task<bool> CheckHealthAsync(CancellationToken cancellationToken)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        if (!await db.Database.CanConnectAsync(cancellationToken))
        {
            return false;
        }

        // Execute the query to prove the table is present, but do not
        // interpret an empty session table as an unhealthy store.
        _ = await db.Sessions.AsNoTracking()
            .Select(session => session.HandleHash)
            .Take(1)
            .AnyAsync(cancellationToken);
        return true;
    }
}

/// <summary>
/// EF implementation with conditional updates for lease/fencing, renewal
/// and one-time consumption, so replicas sharing the consumer database
/// cannot resurrect revoked sessions or replay consumed transactions.
/// </summary>
internal sealed class EfBffSessionStore(
    IDbContextFactory<AuthGatewayBffDbContext> factory,
    TimeProvider timeProvider) : IBffSessionStore
{
    public async Task StoreSessionAsync(BffSessionRecord record, CancellationToken cancellationToken)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        db.Sessions.Add(ToEntity(record));
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<BffSessionRecord?> RetrieveSessionAsync(
        string handleHash, CancellationToken cancellationToken)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        var entity = await db.Sessions.AsNoTracking()
            .SingleOrDefaultAsync(e => e.HandleHash == handleHash, cancellationToken);
        return entity is null ? null : ToRecord(entity);
    }

    public async Task<bool> RenewSessionAsync(
        string handleHash, byte[] protectedPayload,
        DateTimeOffset lastUsedAt, DateTimeOffset idleExpiresAt,
        CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        var updated = await db.Sessions
            .Where(e => e.HandleHash == handleHash && !e.Revoked &&
                        e.IdleExpiresAt > now && e.AbsoluteExpiresAt > now)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(e => e.ProtectedPayload, protectedPayload)
                .SetProperty(e => e.LastUsedAt, lastUsedAt)
                .SetProperty(e => e.IdleExpiresAt, idleExpiresAt), cancellationToken);
        return updated == 1;
    }

    public async Task<bool> TouchSessionAsync(
        string handleHash, DateTimeOffset lastUsedAt, DateTimeOffset idleExpiresAt,
        CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        var updated = await db.Sessions
            .Where(e => e.HandleHash == handleHash && !e.Revoked &&
                        e.IdleExpiresAt > now && e.AbsoluteExpiresAt > now)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(e => e.LastUsedAt,
                    e => e.LastUsedAt > lastUsedAt ? e.LastUsedAt : lastUsedAt)
                .SetProperty(e => e.IdleExpiresAt,
                    e => e.IdleExpiresAt > idleExpiresAt ? e.IdleExpiresAt : idleExpiresAt),
                cancellationToken);
        return updated == 1;
    }

    public async Task<int> DeleteExpiredSessionsAsync(
        DateTimeOffset now, int batchSize, CancellationToken cancellationToken)
    {
        if (batchSize is < 1 or > 500)
        {
            throw new ArgumentOutOfRangeException(nameof(batchSize),
                "Session cleanup batch size must be between 1 and 500.");
        }

        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        var candidates = await db.Sessions.AsNoTracking()
            .Where(e =>
                (e.IdleExpiresAt <= now || e.AbsoluteExpiresAt <= now) &&
                e.RefreshLeaseDispatchStartedAt == null &&
                ((e.RefreshLeaseOwner == null && e.RefreshLeaseExpiresAt == null) ||
                 (e.RefreshLeaseExpiresAt != null && e.RefreshLeaseExpiresAt <= now)))
            .OrderBy(e => e.IdleExpiresAt)
            .ThenBy(e => e.AbsoluteExpiresAt)
            .ThenBy(e => e.HandleHash)
            .Select(e => e.HandleHash)
            .Take(batchSize)
            .ToListAsync(cancellationToken);

        if (candidates.Count == 0)
        {
            return 0;
        }

        // Repeat every eligibility predicate in the DELETE statement. If a
        // concurrent request renewed a candidate or acquired a live lease
        // after selection, the row is re-evaluated and is not deleted.
        return await db.Sessions
            .Where(e => candidates.Contains(e.HandleHash) &&
                (e.IdleExpiresAt <= now || e.AbsoluteExpiresAt <= now) &&
                e.RefreshLeaseDispatchStartedAt == null &&
                ((e.RefreshLeaseOwner == null && e.RefreshLeaseExpiresAt == null) ||
                 (e.RefreshLeaseExpiresAt != null && e.RefreshLeaseExpiresAt <= now)))
            .ExecuteDeleteAsync(cancellationToken);
    }

    public async Task RemoveSessionAsync(string handleHash, CancellationToken cancellationToken)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        await db.Sessions.Where(e => e.HandleHash == handleHash)
            .ExecuteDeleteAsync(cancellationToken);
    }

    public async Task<long?> TryAcquireRefreshLeaseAsync(
        string handleHash, string owner, DateTimeOffset expiresAt,
        CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        await using var db = await factory.CreateDbContextAsync(cancellationToken);

        // Once dispatch is durably marked, an expired lease is ambiguous:
        // the issuer may have redeemed the one-time token before the process
        // crashed. Retire the session instead of transferring that lease.
        var expiredLease = await db.Sessions
            .Where(e => e.HandleHash == handleHash && !e.Revoked &&
                        e.RefreshLeaseDispatchStartedAt != null &&
                        (e.RefreshLeaseOwner == null || e.RefreshLeaseExpiresAt == null ||
                         e.RefreshLeaseExpiresAt <= now))
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(e => e.Revoked, true)
                .SetProperty(e => e.RefreshLeaseOwner, (string?)null)
                .SetProperty(e => e.RefreshLeaseExpiresAt, (DateTimeOffset?)null)
                .SetProperty(e => e.RefreshLeaseDispatchStartedAt, (DateTimeOffset?)null)
                .SetProperty(e => e.RefreshFencingToken, e => e.RefreshFencingToken + 1),
                cancellationToken);
        if (expiredLease == 1)
        {
            return null;
        }

        var updated = await db.Sessions
            .Where(e => e.HandleHash == handleHash && !e.Revoked &&
                        e.IdleExpiresAt > now && e.AbsoluteExpiresAt > now &&
                        e.RefreshLeaseDispatchStartedAt == null &&
                        (e.RefreshLeaseOwner == null || e.RefreshLeaseExpiresAt == null ||
                         e.RefreshLeaseExpiresAt <= now))
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(e => e.RefreshLeaseOwner, owner)
                .SetProperty(e => e.RefreshLeaseExpiresAt, expiresAt)
                .SetProperty(e => e.RefreshFencingToken, e => e.RefreshFencingToken + 1),
                cancellationToken);
        if (updated != 1)
        {
            return null;
        }

        return await db.Sessions.AsNoTracking()
            .Where(e => e.HandleHash == handleHash)
            .Select(e => (long?)e.RefreshFencingToken)
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<bool> MarkRefreshDispatchStartedAsync(
        string handleHash, string owner, long fencingToken,
        CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        var updated = await db.Sessions
            .Where(e => e.HandleHash == handleHash && !e.Revoked &&
                        e.IdleExpiresAt > now && e.AbsoluteExpiresAt > now &&
                        e.RefreshLeaseOwner == owner &&
                        e.RefreshFencingToken == fencingToken &&
                        e.RefreshLeaseExpiresAt > now &&
                        e.RefreshLeaseDispatchStartedAt == null)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(e => e.RefreshLeaseDispatchStartedAt, now),
                cancellationToken);
        return updated == 1;
    }

    public async Task<bool> CommitRefreshAsync(
        string handleHash, string owner, long fencingToken, byte[] protectedPayload,
        CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        var updated = await db.Sessions
            .Where(e => e.HandleHash == handleHash && !e.Revoked &&
                        e.IdleExpiresAt > now && e.AbsoluteExpiresAt > now &&
                        e.RefreshLeaseOwner == owner &&
                        e.RefreshFencingToken == fencingToken &&
                        e.RefreshLeaseDispatchStartedAt != null &&
                        e.RefreshLeaseExpiresAt > now)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(e => e.ProtectedPayload, protectedPayload)
                .SetProperty(e => e.RefreshLeaseOwner, (string?)null)
                .SetProperty(e => e.RefreshLeaseExpiresAt, (DateTimeOffset?)null)
                .SetProperty(e => e.RefreshLeaseDispatchStartedAt, (DateTimeOffset?)null),
                cancellationToken);
        return updated == 1;
    }

    public async Task ReleaseRefreshLeaseAsync(
        string handleHash, string owner, long fencingToken, CancellationToken cancellationToken)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        await db.Sessions
            .Where(e => e.HandleHash == handleHash &&
                        e.RefreshLeaseOwner == owner &&
                        e.RefreshFencingToken == fencingToken &&
                        e.RefreshLeaseDispatchStartedAt == null)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(e => e.RefreshLeaseOwner, (string?)null)
                .SetProperty(e => e.RefreshLeaseExpiresAt, (DateTimeOffset?)null),
                cancellationToken);
    }

    public async Task<BffExpiredAuxiliaryCleanupResult> DeleteExpiredAuxiliaryRecordsAsync(
        DateTimeOffset now, int batchSize, CancellationToken cancellationToken)
    {
        if (batchSize is < 1 or > 500)
        {
            throw new ArgumentOutOfRangeException(nameof(batchSize),
                "Auxiliary cleanup batch size must be between 1 and 500.");
        }

        await using var db = await factory.CreateDbContextAsync(cancellationToken);

        var expiredLinkHashes = await db.LinkTransactions.AsNoTracking()
            .Where(e => e.ExpiresAt <= now)
            .OrderBy(e => e.ExpiresAt)
            .ThenBy(e => e.TokenHash)
            .Select(e => e.TokenHash)
            .Take(batchSize)
            .ToListAsync(cancellationToken);
        var linksDeleted = expiredLinkHashes.Count == 0
            ? 0
            : await db.LinkTransactions
                .Where(e => expiredLinkHashes.Contains(e.TokenHash) && e.ExpiresAt <= now)
                .ExecuteDeleteAsync(cancellationToken);

        var expiredReplayKeys = await db.LogoutReplays.AsNoTracking()
            .Where(e => e.ExpiresAt <= now)
            .OrderBy(e => e.ExpiresAt)
            .ThenBy(e => e.ReplayKey)
            .Select(e => e.ReplayKey)
            .Take(batchSize)
            .ToListAsync(cancellationToken);
        var replaysDeleted = expiredReplayKeys.Count == 0
            ? 0
            : await db.LogoutReplays
                .Where(e => expiredReplayKeys.Contains(e.ReplayKey) && e.ExpiresAt <= now)
                .ExecuteDeleteAsync(cancellationToken);

        return new BffExpiredAuxiliaryCleanupResult(linksDeleted, replaysDeleted);
    }

    public async Task StoreLinkTransactionAsync(
        BffLinkTransactionRecord record, CancellationToken cancellationToken)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        db.LinkTransactions.Add(new BffLinkTransactionEntity
        {
            TokenHash = record.TokenHash,
            LocalUserId = record.LocalUserId,
            SessionId = record.SessionId,
            ExpiresAt = record.ExpiresAt
        });
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<int> DeleteExpiredLinkTransactionsAsync(
        DateTimeOffset now, int batchSize, CancellationToken cancellationToken)
    {
        ValidateCleanupBatchSize(batchSize);
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        var candidates = await db.LinkTransactions.AsNoTracking()
            .Where(e => e.ExpiresAt <= now)
            .OrderBy(e => e.ExpiresAt)
            .ThenBy(e => e.TokenHash)
            .Select(e => e.TokenHash)
            .Take(batchSize)
            .ToListAsync(cancellationToken);
        if (candidates.Count == 0)
        {
            return 0;
        }

        return await db.LinkTransactions
            .Where(e => candidates.Contains(e.TokenHash) && e.ExpiresAt <= now)
            .ExecuteDeleteAsync(cancellationToken);
    }

    public async Task<int> DeleteExpiredLogoutReplaysAsync(
        DateTimeOffset now, int batchSize, CancellationToken cancellationToken)
    {
        ValidateCleanupBatchSize(batchSize);
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        var candidates = await db.LogoutReplays.AsNoTracking()
            .Where(e => e.ExpiresAt <= now)
            .OrderBy(e => e.ExpiresAt)
            .ThenBy(e => e.ReplayKey)
            .Select(e => e.ReplayKey)
            .Take(batchSize)
            .ToListAsync(cancellationToken);
        if (candidates.Count == 0)
        {
            return 0;
        }

        return await db.LogoutReplays
            .Where(e => candidates.Contains(e.ReplayKey) && e.ExpiresAt <= now)
            .ExecuteDeleteAsync(cancellationToken);
    }

    private static void ValidateCleanupBatchSize(int batchSize)
    {
        if (batchSize is < 1 or > 500)
        {
            throw new ArgumentOutOfRangeException(nameof(batchSize),
                "Cleanup batch size must be between 1 and 500.");
        }
    }

    public async Task<BffLinkTransactionRecord?> ConsumeLinkTransactionAsync(
        string tokenHash, CancellationToken cancellationToken)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        var entity = await db.LinkTransactions.AsNoTracking()
            .SingleOrDefaultAsync(e => e.TokenHash == tokenHash, cancellationToken);
        if (entity is null)
        {
            return null;
        }

        var deleted = await db.LinkTransactions
            .Where(e => e.TokenHash == tokenHash)
            .ExecuteDeleteAsync(cancellationToken);
        return deleted == 1
            ? new BffLinkTransactionRecord
            {
                TokenHash = entity.TokenHash,
                LocalUserId = entity.LocalUserId,
                SessionId = entity.SessionId,
                ExpiresAt = entity.ExpiresAt
            }
            : null;
    }

    public async Task<bool> ProcessBackchannelLogoutAsync(
        string issuer, string clientId, string tokenId, DateTimeOffset replayExpiresAt,
        string sessionId, string? subject, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var replayKey = ReplayKey(issuer, clientId, tokenId);
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        if (await db.LogoutReplays.AnyAsync(
                e => e.ReplayKey == replayKey && e.ExpiresAt > now, cancellationToken))
        {
            return true;
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        // Only remove a previous expired row for this exact replay key. Bulk
        // retention cleanup is a separate bounded maintenance operation.
        await db.LogoutReplays
            .Where(e => e.ReplayKey == replayKey && e.ExpiresAt <= now)
            .ExecuteDeleteAsync(cancellationToken);
        db.LogoutReplays.Add(new BffLogoutReplayEntity
        {
            ReplayKey = replayKey,
            Issuer = issuer,
            ClientId = clientId,
            TokenId = tokenId,
            ExpiresAt = replayExpiresAt
        });

        try
        {
            await db.SaveChangesAsync(cancellationToken);
            var sessions = db.Sessions.Where(e =>
                !e.Revoked && e.Issuer == issuer && e.ClientId == clientId &&
                e.SessionId == sessionId &&
                (subject == null || e.Subject == subject));
            await sessions.ExecuteUpdateAsync(setters => setters
                .SetProperty(e => e.Revoked, true)
                .SetProperty(e => e.RefreshLeaseOwner, (string?)null)
                .SetProperty(e => e.RefreshLeaseExpiresAt, (DateTimeOffset?)null)
                .SetProperty(e => e.RefreshLeaseDispatchStartedAt, (DateTimeOffset?)null)
                .SetProperty(e => e.RefreshFencingToken, e => e.RefreshFencingToken + 1),
                cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync(CancellationToken.None);
            await using var check = await factory.CreateDbContextAsync(cancellationToken);
            var duplicate = await check.LogoutReplays.AnyAsync(
                e => e.ReplayKey == replayKey, cancellationToken);
            if (duplicate)
            {
                return true;
            }

            throw;
        }
    }

    private static string ReplayKey(string issuer, string clientId, string tokenId) =>
        Convert.ToHexString(SHA256.HashData(
            Encoding.UTF8.GetBytes($"{issuer}\n{clientId}\n{tokenId}")));

    private static BffSessionEntity ToEntity(BffSessionRecord record) => new()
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

    private static BffSessionRecord ToRecord(BffSessionEntity entity) => new()
    {
        HandleHash = entity.HandleHash,
        ClientId = entity.ClientId,
        Issuer = entity.Issuer,
        Subject = entity.Subject,
        SessionId = entity.SessionId,
        LocalUserId = entity.LocalUserId,
        ProtectedPayload = entity.ProtectedPayload,
        CreatedAt = entity.CreatedAt,
        LastUsedAt = entity.LastUsedAt,
        IdleExpiresAt = entity.IdleExpiresAt,
        AbsoluteExpiresAt = entity.AbsoluteExpiresAt,
        Revoked = entity.Revoked,
        RefreshLeaseOwner = entity.RefreshLeaseOwner,
        RefreshLeaseExpiresAt = entity.RefreshLeaseExpiresAt,
        RefreshLeaseDispatchStartedAt = entity.RefreshLeaseDispatchStartedAt,
        RefreshFencingToken = entity.RefreshFencingToken
    };
}
