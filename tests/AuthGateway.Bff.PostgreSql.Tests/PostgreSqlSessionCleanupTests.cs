using AuthGateway.Bff;
using AuthGateway.Bff.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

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
            await db.Database.EnsureCreatedAsync();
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

        await Assert.ThrowsExceptionAsync<ArgumentOutOfRangeException>(() =>
            store.DeleteExpiredSessionsAsync(DateTimeOffset.UtcNow, 0, CancellationToken.None));
        await Assert.ThrowsExceptionAsync<ArgumentOutOfRangeException>(() =>
            store.DeleteExpiredSessionsAsync(DateTimeOffset.UtcNow, 501, CancellationToken.None));
    }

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
