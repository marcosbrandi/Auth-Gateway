using AuthGateway.Bff;
using AuthGateway.Bff.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Npgsql;
using System.Diagnostics;

namespace AuthGateway.Bff.PostgreSql.Tests;

[TestClass]
public sealed class PostgreSqlSessionCleanupTests
{
    [TestMethod]
    public async Task Cleanup_deletes_expired_sessions_in_bounded_batches_and_preserves_live_or_ambiguous_leases()
    {
        var connectionString = Environment.GetEnvironmentVariable(
            "AUTHGATEWAY_POSTGRES_TEST_CONNECTION");
        Assert.IsFalse(string.IsNullOrWhiteSpace(connectionString),
            "AUTHGATEWAY_POSTGRES_TEST_CONNECTION must point to an isolated PostgreSQL test database.");

        var services = new ServiceCollection();
        services.AddSingleton(TimeProvider.System);
        services.AddAuthGatewayBffEntityFrameworkCore(
            options => options.UseNpgsql(connectionString));
        await using var provider = services.BuildServiceProvider(validateScopes: true);
        var factory = provider.GetRequiredService<IDbContextFactory<AuthGatewayBffDbContext>>();
        await using (var db = await factory.CreateDbContextAsync())
        {
            await PostgreSqlTestDatabase.EnsureTablesCreatedInCurrentSchemaAsync(db);
        }

        var store = provider.GetRequiredService<IBffSessionStore>();
        var now = DateTimeOffset.UtcNow;
        var expiredIdle = CreateSession($"cleanup-expired-idle-{Guid.NewGuid():N}", now);
        expiredIdle.IdleExpiresAt = now.AddMinutes(-10);

        var expiredAbsolute = CreateSession($"cleanup-expired-absolute-{Guid.NewGuid():N}", now);
        // Deliberately inconsistent timestamps prove absolute expiry is an
        // independent deletion condition rather than relying on idle expiry.
        expiredAbsolute.IdleExpiresAt = now.AddMinutes(10);
        expiredAbsolute.AbsoluteExpiresAt = now.AddMinutes(-1);

        var expiredPreDispatchLease = CreateSession($"cleanup-expired-pre-dispatch-{Guid.NewGuid():N}", now);
        expiredPreDispatchLease.IdleExpiresAt = now.AddMinutes(-5);
        expiredPreDispatchLease.RefreshLeaseOwner = "stale-worker";
        expiredPreDispatchLease.RefreshLeaseExpiresAt = now.AddMinutes(-1);

        var expiredRevoked = CreateSession($"cleanup-expired-revoked-{Guid.NewGuid():N}", now);
        expiredRevoked.IdleExpiresAt = now.AddMinutes(-4);
        expiredRevoked.Revoked = true;

        var active = CreateSession($"cleanup-active-{Guid.NewGuid():N}", now);

        var expiredWithLiveLease = CreateSession($"cleanup-live-lease-{Guid.NewGuid():N}", now);
        expiredWithLiveLease.IdleExpiresAt = now.AddMinutes(-3);
        expiredWithLiveLease.RefreshLeaseOwner = "active-worker";
        expiredWithLiveLease.RefreshLeaseExpiresAt = now.AddMinutes(1);

        var expiredWithAmbiguousDispatch = CreateSession($"cleanup-dispatched-{Guid.NewGuid():N}", now);
        expiredWithAmbiguousDispatch.IdleExpiresAt = now.AddMinutes(-2);
        expiredWithAmbiguousDispatch.RefreshLeaseOwner = "crashed-worker";
        expiredWithAmbiguousDispatch.RefreshLeaseExpiresAt = now.AddMinutes(-1);
        expiredWithAmbiguousDispatch.RefreshLeaseDispatchStartedAt = now.AddMinutes(-2);

        var expiredWithOrphanFutureLease = CreateSession($"cleanup-orphan-future-lease-{Guid.NewGuid():N}", now);
        expiredWithOrphanFutureLease.IdleExpiresAt = now.AddMinutes(-2);
        expiredWithOrphanFutureLease.RefreshLeaseExpiresAt = now.AddMinutes(1);

        var records = new[]
        {
            expiredIdle, expiredAbsolute, expiredPreDispatchLease, expiredRevoked,
            active, expiredWithLiveLease, expiredWithAmbiguousDispatch,
            expiredWithOrphanFutureLease
        };
        foreach (var record in records)
        {
            await store.StoreSessionAsync(record, CancellationToken.None);
        }

        var firstBatch = await store.DeleteExpiredSessionsAsync(
            now, batchSize: 2, CancellationToken.None);
        var secondBatch = await store.DeleteExpiredSessionsAsync(
            now, batchSize: 2, CancellationToken.None);
        var emptyBatch = await store.DeleteExpiredSessionsAsync(
            now, batchSize: 2, CancellationToken.None);

        Assert.AreEqual(2, firstBatch, "A cleanup pass must never exceed its requested batch size.");
        Assert.AreEqual(2, secondBatch);
        Assert.AreEqual(0, emptyBatch);

        foreach (var deleted in new[]
                 { expiredIdle, expiredAbsolute, expiredPreDispatchLease, expiredRevoked })
        {
            Assert.IsNull(await store.RetrieveSessionAsync(
                deleted.HandleHash, CancellationToken.None),
                $"Expired eligible session {deleted.HandleHash} should have been deleted.");
        }

        foreach (var preserved in new[]
                 {
                     active, expiredWithLiveLease, expiredWithAmbiguousDispatch,
                     expiredWithOrphanFutureLease
                 })
        {
            Assert.IsNotNull(await store.RetrieveSessionAsync(
                preserved.HandleHash, CancellationToken.None),
                $"Session {preserved.HandleHash} must be preserved.");
        }
    }

    [TestMethod]
    public async Task Cleanup_rechecks_expiry_after_a_concurrent_renewal_commits()
    {
        var baseConnectionString = Environment.GetEnvironmentVariable(
            "AUTHGATEWAY_POSTGRES_TEST_CONNECTION");
        Assert.IsFalse(string.IsNullOrWhiteSpace(baseConnectionString),
            "AUTHGATEWAY_POSTGRES_TEST_CONNECTION must point to an isolated PostgreSQL test database.");

        var applicationName = "bff-cleanup-race-" + Guid.NewGuid().ToString("N");
        var storeConnection = new NpgsqlConnectionStringBuilder(baseConnectionString)
        {
            ApplicationName = applicationName
        };
        var observerConnection = new NpgsqlConnectionStringBuilder(baseConnectionString)
        {
            ApplicationName = applicationName + "-observer"
        };

        var services = new ServiceCollection();
        services.AddSingleton(TimeProvider.System);
        services.AddAuthGatewayBffEntityFrameworkCore(
            options => options.UseNpgsql(storeConnection.ConnectionString));
        await using var provider = services.BuildServiceProvider(validateScopes: true);
        var factory = provider.GetRequiredService<IDbContextFactory<AuthGatewayBffDbContext>>();
        await using (var schema = await factory.CreateDbContextAsync())
        {
            await PostgreSqlTestDatabase.EnsureTablesCreatedInCurrentSchemaAsync(schema);
        }

        var store = provider.GetRequiredService<IBffSessionStore>();
        var now = DateTimeOffset.UtcNow;
        var session = CreateSession($"cleanup-renewal-race-{Guid.NewGuid():N}", now);
        session.IdleExpiresAt = now.AddMinutes(-1);
        await store.StoreSessionAsync(session, CancellationToken.None);

        await using var locker = new NpgsqlConnection(storeConnection.ConnectionString);
        await locker.OpenAsync();
        await using var transaction = await locker.BeginTransactionAsync();
        await using (var lockCommand = new NpgsqlCommand(
            "SELECT \"HandleHash\" FROM bff_sessions WHERE \"HandleHash\" = @handle FOR UPDATE",
            locker, transaction))
        {
            lockCommand.Parameters.AddWithValue("handle", session.HandleHash);
            var lockedHandle = await lockCommand.ExecuteScalarAsync();
            Assert.AreEqual(session.HandleHash, lockedHandle as string);
        }

        var cleanup = store.DeleteExpiredSessionsAsync(
            now, batchSize: 1, CancellationToken.None);
        var waitingForDelete = false;
        var transactionCommitted = false;
        var renewedExpiry = now.AddMinutes(10);
        try
        {
            await using var observer = new NpgsqlConnection(observerConnection.ConnectionString);
            await observer.OpenAsync();
            var stopwatch = Stopwatch.StartNew();
            while (stopwatch.Elapsed < TimeSpan.FromSeconds(10))
            {
                await using var waitCommand = new NpgsqlCommand(
                    """
                    SELECT EXISTS (
                        SELECT 1
                        FROM pg_stat_activity
                        WHERE application_name = @application
                          AND wait_event_type = 'Lock'
                          AND query ILIKE 'DELETE%'
                    )
                    """,
                    observer);
                waitCommand.Parameters.AddWithValue("application", applicationName);
                waitingForDelete = (bool)(await waitCommand.ExecuteScalarAsync() ?? false);
                if (waitingForDelete)
                {
                    break;
                }

                await Task.Delay(TimeSpan.FromMilliseconds(20));
            }

            Assert.IsTrue(waitingForDelete,
                "Cleanup should reach its DELETE and wait on the row lock after selecting the expired candidate.");

            await using (var renewCommand = new NpgsqlCommand(
                "UPDATE bff_sessions SET \"IdleExpiresAt\" = @expiry WHERE \"HandleHash\" = @handle",
                locker, transaction))
            {
                renewCommand.Parameters.AddWithValue("expiry", renewedExpiry.UtcTicks);
                renewCommand.Parameters.AddWithValue("handle", session.HandleHash);
                Assert.AreEqual(1, await renewCommand.ExecuteNonQueryAsync());
            }

            await transaction.CommitAsync();
            transactionCommitted = true;
        }
        finally
        {
            if (!transactionCommitted)
            {
                await transaction.RollbackAsync();
            }

            if (!cleanup.IsCompleted)
            {
                await cleanup;
            }
        }

        var deleted = await cleanup;
        Assert.AreEqual(0, deleted,
            "The DELETE must re-evaluate expiry after waiting for a concurrent renewal.");
        var persisted = await store.RetrieveSessionAsync(session.HandleHash, CancellationToken.None);
        Assert.IsNotNull(persisted);
        Assert.AreEqual(renewedExpiry, persisted.IdleExpiresAt);
    }

    [TestMethod]
    public async Task Cleanup_deletes_expired_link_transactions_and_logout_replays_in_bounded_batches()
    {
        var connectionString = Environment.GetEnvironmentVariable(
            "AUTHGATEWAY_POSTGRES_TEST_CONNECTION");
        Assert.IsFalse(string.IsNullOrWhiteSpace(connectionString),
            "AUTHGATEWAY_POSTGRES_TEST_CONNECTION must point to an isolated PostgreSQL test database.");

        var services = new ServiceCollection();
        services.AddSingleton(TimeProvider.System);
        services.AddAuthGatewayBffEntityFrameworkCore(
            options => options.UseNpgsql(connectionString));
        await using var provider = services.BuildServiceProvider(validateScopes: true);
        var factory = provider.GetRequiredService<IDbContextFactory<AuthGatewayBffDbContext>>();
        await using (var db = await factory.CreateDbContextAsync())
        {
            await PostgreSqlTestDatabase.EnsureTablesCreatedInCurrentSchemaAsync(db);
        }

        var store = provider.GetRequiredService<IBffSessionStore>();
        var now = DateTimeOffset.UtcNow;
        var expiredLinks = Enumerable.Range(0, 5)
            .Select(_ => new BffLinkTransactionRecord
            {
                TokenHash = Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32)),
                LocalUserId = "cleanup-user",
                SessionId = "cleanup-session",
                ExpiresAt = now.AddMinutes(-1)
            })
            .ToArray();
        var activeLinks = Enumerable.Range(0, 2)
            .Select(_ => new BffLinkTransactionRecord
            {
                TokenHash = Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32)),
                LocalUserId = "cleanup-user",
                SessionId = "cleanup-session",
                ExpiresAt = now.AddMinutes(5)
            })
            .ToArray();

        foreach (var record in expiredLinks.Concat(activeLinks))
        {
            await store.StoreLinkTransactionAsync(record, CancellationToken.None);
        }

        var expiredReplays = Enumerable.Range(0, 4)
            .Select(_ => CreateReplay(now.AddMinutes(-1)))
            .ToArray();
        var activeReplays = Enumerable.Range(0, 2)
            .Select(_ => CreateReplay(now.AddMinutes(5)))
            .ToArray();
        await using (var db = await factory.CreateDbContextAsync())
        {
            db.LogoutReplays.AddRange(expiredReplays.Concat(activeReplays));
            await db.SaveChangesAsync();
        }

        var first = await store.DeleteExpiredAuxiliaryRecordsAsync(
            now, batchSize: 2, CancellationToken.None);
        var second = await store.DeleteExpiredAuxiliaryRecordsAsync(
            now, batchSize: 2, CancellationToken.None);
        var third = await store.DeleteExpiredAuxiliaryRecordsAsync(
            now, batchSize: 2, CancellationToken.None);
        var empty = await store.DeleteExpiredAuxiliaryRecordsAsync(
            now, batchSize: 2, CancellationToken.None);

        Assert.AreEqual(2, first.LinkTransactionsDeleted);
        Assert.AreEqual(2, first.LogoutReplaysDeleted);
        Assert.AreEqual(2, second.LinkTransactionsDeleted);
        Assert.AreEqual(2, second.LogoutReplaysDeleted);
        Assert.AreEqual(1, third.LinkTransactionsDeleted);
        Assert.AreEqual(0, third.LogoutReplaysDeleted);
        Assert.AreEqual(0, empty.TotalDeleted);

        await using (var db = await factory.CreateDbContextAsync())
        {
            var activeLinkHashes = activeLinks.Select(record => record.TokenHash).ToArray();
            var expiredLinkHashes = expiredLinks.Select(record => record.TokenHash).ToArray();
            var activeReplayKeys = activeReplays.Select(record => record.ReplayKey).ToArray();
            var expiredReplayKeys = expiredReplays.Select(record => record.ReplayKey).ToArray();

            Assert.AreEqual(2, await db.LinkTransactions.CountAsync(
                e => activeLinkHashes.Contains(e.TokenHash)));
            Assert.AreEqual(0, await db.LinkTransactions.CountAsync(
                e => expiredLinkHashes.Contains(e.TokenHash)));
            Assert.AreEqual(2, await db.LogoutReplays.CountAsync(
                e => activeReplayKeys.Contains(e.ReplayKey)));
            Assert.AreEqual(0, await db.LogoutReplays.CountAsync(
                e => expiredReplayKeys.Contains(e.ReplayKey)));
            Assert.IsTrue(await db.LinkTransactions.Where(
                e => activeLinkHashes.Contains(e.TokenHash)).AllAsync(e => e.ExpiresAt > now));
            Assert.IsTrue(await db.LogoutReplays.Where(
                e => activeReplayKeys.Contains(e.ReplayKey)).AllAsync(e => e.ExpiresAt > now));
        }
    }

    [TestMethod]
    public async Task Expired_account_link_transaction_cannot_be_consumed()
    {
        var connectionString = Environment.GetEnvironmentVariable(
            "AUTHGATEWAY_POSTGRES_TEST_CONNECTION");
        Assert.IsFalse(string.IsNullOrWhiteSpace(connectionString),
            "AUTHGATEWAY_POSTGRES_TEST_CONNECTION must point to an isolated PostgreSQL test database.");

        var services = new ServiceCollection();
        services.AddSingleton(TimeProvider.System);
        services.AddAuthGatewayBffEntityFrameworkCore(
            options => options.UseNpgsql(connectionString));
        await using var provider = services.BuildServiceProvider(validateScopes: true);
        var factory = provider.GetRequiredService<IDbContextFactory<AuthGatewayBffDbContext>>();
        await using (var db = await factory.CreateDbContextAsync())
        {
            await PostgreSqlTestDatabase.EnsureTablesCreatedInCurrentSchemaAsync(db);
        }

        var store = provider.GetRequiredService<IBffSessionStore>();
        var expired = new BffLinkTransactionRecord
        {
            TokenHash = Convert.ToHexString(
                System.Security.Cryptography.RandomNumberGenerator.GetBytes(32)),
            LocalUserId = "expired-link-user",
            SessionId = "expired-link-session",
            ExpiresAt = DateTimeOffset.UtcNow.AddSeconds(-1)
        };
        await store.StoreLinkTransactionAsync(expired, CancellationToken.None);

        Assert.IsNull(await store.ConsumeLinkTransactionAsync(
            expired.TokenHash, CancellationToken.None));
        Assert.IsNull(await store.ConsumeLinkTransactionAsync(
            expired.TokenHash, CancellationToken.None));

        await using var verification = await factory.CreateDbContextAsync();
        Assert.IsFalse(await verification.LinkTransactions.AnyAsync(
            e => e.TokenHash == expired.TokenHash));
    }

    [TestMethod]
    public async Task Cleanup_rejects_unbounded_or_empty_batch_sizes()
    {
        var connectionString = Environment.GetEnvironmentVariable(
            "AUTHGATEWAY_POSTGRES_TEST_CONNECTION");
        Assert.IsFalse(string.IsNullOrWhiteSpace(connectionString),
            "AUTHGATEWAY_POSTGRES_TEST_CONNECTION must point to an isolated PostgreSQL test database.");

        var services = new ServiceCollection();
        services.AddSingleton(TimeProvider.System);
        services.AddAuthGatewayBffEntityFrameworkCore(
            options => options.UseNpgsql(connectionString));
        await using var provider = services.BuildServiceProvider(validateScopes: true);
        var store = provider.GetRequiredService<IBffSessionStore>();

        await Assert.ThrowsExactlyAsync<ArgumentOutOfRangeException>(() =>
            store.DeleteExpiredSessionsAsync(DateTimeOffset.UtcNow, 0, CancellationToken.None));
        await Assert.ThrowsExactlyAsync<ArgumentOutOfRangeException>(() =>
            store.DeleteExpiredSessionsAsync(DateTimeOffset.UtcNow, 501, CancellationToken.None));
        await Assert.ThrowsExactlyAsync<ArgumentOutOfRangeException>(() =>
            store.DeleteExpiredAuxiliaryRecordsAsync(DateTimeOffset.UtcNow, 0, CancellationToken.None));
        await Assert.ThrowsExactlyAsync<ArgumentOutOfRangeException>(() =>
            store.DeleteExpiredAuxiliaryRecordsAsync(DateTimeOffset.UtcNow, 501, CancellationToken.None));
    }

    private static BffLogoutReplayEntity CreateReplay(DateTimeOffset expiresAt) => new()
    {
        ReplayKey = Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32)),
        Issuer = "https://issuer.cleanup.test",
        ClientId = "cleanup-client",
        TokenId = Guid.NewGuid().ToString("N"),
        ExpiresAt = expiresAt
    };

    private static BffSessionRecord CreateSession(string handleHash, DateTimeOffset now) => new()
    {
        HandleHash = handleHash,
        ClientId = "cleanup-test-client",
        Issuer = "https://issuer.cleanup.test",
        Subject = "cleanup-subject",
        SessionId = "cleanup-session",
        LocalUserId = "cleanup-user",
        ProtectedPayload = [1, 2, 3],
        CreatedAt = now,
        LastUsedAt = now,
        IdleExpiresAt = now.AddMinutes(30),
        AbsoluteExpiresAt = now.AddHours(8),
        Revoked = false,
        RefreshLeaseOwner = null,
        RefreshLeaseExpiresAt = null,
        RefreshLeaseDispatchStartedAt = null,
        RefreshFencingToken = 0
    };
}
