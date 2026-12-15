using AuthGateway.Bff;
using AuthGateway.Bff.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace AuthGateway.Bff.PostgreSql.Tests;

[TestClass]
public sealed class PostgreSqlSessionStoreTests
{
    [TestMethod]
    public async Task Two_independent_service_providers_share_durable_sessions_and_fenced_refresh_state()
    {
        var connectionString =
            Environment.GetEnvironmentVariable("AUTHGATEWAY_POSTGRES_TEST_CONNECTION");

        Assert.IsFalse(string.IsNullOrWhiteSpace(connectionString),
            "AUTHGATEWAY_POSTGRES_TEST_CONNECTION must point to an isolated PostgreSQL test database.");

        await using var servicesA = CreateServices(connectionString!);
        await using var servicesB = CreateServices(connectionString!);

        var factoryA = servicesA.GetRequiredService<IDbContextFactory<AuthGatewayBffDbContext>>();
        await using (var db = await factoryA.CreateDbContextAsync())
        {
            await db.Database.EnsureCreatedAsync();
        }

        var storeA = servicesA.GetRequiredService<IBffSessionStore>();
        var storeB = servicesB.GetRequiredService<IBffSessionStore>();
        var now = DateTimeOffset.UtcNow;
        const string handleHash = "bff-test-handle-hash-0001";

        await storeA.StoreSessionAsync(new BffSessionRecord
        {
            HandleHash = handleHash,
            ClientId = "integration-client",
            Issuer = "https://issuer.integration.test",
            Subject = "subject-001",
            SessionId = "session-001",
            LocalUserId = "local-user-001",
            ProtectedPayload = [1, 2, 3, 4],
            CreatedAt = now.ToOffset(TimeSpan.FromHours(-3)),
            LastUsedAt = now,
            IdleExpiresAt = now.AddMinutes(30),
            AbsoluteExpiresAt = now.AddHours(8),
            Revoked = false,
            RefreshLeaseOwner = null,
            RefreshLeaseExpiresAt = null,
            RefreshFencingToken = 0
        }, CancellationToken.None);

        // A different service provider and DbContextFactory must observe the
        // committed record; no shared in-memory store participates.
        var fromB = await storeB.RetrieveSessionAsync(handleHash, CancellationToken.None);
        Assert.IsNotNull(fromB);
        Assert.AreEqual("integration-client", fromB.ClientId);
        Assert.AreEqual("subject-001", fromB.Subject);
        Assert.AreEqual(now, fromB.CreatedAt);
        CollectionAssert.AreEqual(new byte[] { 1, 2, 3, 4 }, fromB.ProtectedPayload);
        Assert.IsNull(fromB.RefreshLeaseExpiresAt);

        // Competing leases from separate service providers must be serialized
        // by PostgreSQL conditional updates, not by a process-local lock.
        var leaseResults = await Task.WhenAll(
            storeA.TryAcquireRefreshLeaseAsync(
                handleHash, "instance-a", now.AddMinutes(2), CancellationToken.None),
            storeB.TryAcquireRefreshLeaseAsync(
                handleHash, "instance-b", now.AddMinutes(2), CancellationToken.None));

        Assert.AreEqual(1, leaseResults.Count(result => result.HasValue),
            "Exactly one independent store may acquire the live refresh lease.");

        var winningIndex = Array.FindIndex(leaseResults, result => result.HasValue);
        var owner = winningIndex == 0 ? "instance-a" : "instance-b";
        var fencingToken = leaseResults[winningIndex]!.Value;
        var winningStore = winningIndex == 0 ? storeA : storeB;

        var committed = await winningStore.CommitRefreshAsync(
            handleHash, owner, fencingToken, [9, 8, 7, 6], CancellationToken.None);
        Assert.IsTrue(committed);

        var afterRefresh = await storeB.RetrieveSessionAsync(handleHash, CancellationToken.None);
        Assert.IsNotNull(afterRefresh);
        CollectionAssert.AreEqual(new byte[] { 9, 8, 7, 6 }, afterRefresh.ProtectedPayload);
        Assert.IsNull(afterRefresh.RefreshLeaseOwner);
        Assert.IsNull(afterRefresh.RefreshLeaseExpiresAt);

        // Logout replay processing in one instance must revoke the shared row
        // as observed by the other instance, and prevent a later renewal.
        var firstLogout = await storeA.ProcessBackchannelLogoutAsync(
            "https://issuer.integration.test",
            "integration-client",
            "logout-token-001",
            now.AddHours(1),
            "session-001",
            "subject-001",
            CancellationToken.None);
        Assert.IsTrue(firstLogout);

        var afterLogout = await storeB.RetrieveSessionAsync(handleHash, CancellationToken.None);
        Assert.IsNotNull(afterLogout);
        Assert.IsTrue(afterLogout.Revoked);

        var renewed = await storeB.RenewSessionAsync(
            handleHash, [5, 5, 5], now, now.AddMinutes(20), CancellationToken.None);
        Assert.IsFalse(renewed);

        // Re-delivery of the same logout token is idempotent.
        var duplicateLogout = await storeB.ProcessBackchannelLogoutAsync(
            "https://issuer.integration.test",
            "integration-client",
            "logout-token-001",
            now.AddHours(1),
            "session-001",
            "subject-001",
            CancellationToken.None);
        Assert.IsTrue(duplicateLogout);
    }

    private static ServiceProvider CreateServices(string connectionString)
    {
        var services = new ServiceCollection();
        services.AddSingleton(TimeProvider.System);
        services.AddAuthGatewayBffEntityFrameworkCore(
            options => options.UseNpgsql(connectionString));
        return services.BuildServiceProvider(validateScopes: true);
    }
}
