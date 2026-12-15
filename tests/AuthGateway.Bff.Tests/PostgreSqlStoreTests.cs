using System.Security.Cryptography;
using AuthGateway.Bff;
using AuthGateway.Bff.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AuthGateway.Bff.Tests;

[TestClass]
[DoNotParallelize]
public sealed class PostgreSqlStoreTests
{
    private static string GetConnectionString()
    {
        var connectionString =
            Environment.GetEnvironmentVariable("AUTHGATEWAY_POSTGRES_TEST_CONNECTION");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            Assert.Inconclusive(
                "Set AUTHGATEWAY_POSTGRES_TEST_CONNECTION to run PostgreSQL provider tests.");
        }

        return connectionString!;
    }

    private static async Task<(ServiceProvider Provider, IBffSessionStore Store)> CreateStoreAsync()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(TimeProvider.System);
        services.AddAuthGatewayBffEntityFrameworkCore(
            options => options.UseNpgsql(GetConnectionString()));

        var provider = services.BuildServiceProvider();
        var factory = provider.GetRequiredService<IDbContextFactory<AuthGatewayBffDbContext>>();

        await using var db = await factory.CreateDbContextAsync();
        await db.Database.EnsureCreatedAsync();

        return (provider, provider.GetRequiredService<IBffSessionStore>());
    }

    private static BffSessionRecord NewSession(
        string? clientId = null,
        string? issuer = null,
        string? subject = null,
        string? sessionId = null,
        DateTimeOffset? expiresAt = null)
    {
        var now = DateTimeOffset.UtcNow;

        return new BffSessionRecord
        {
            HandleHash = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)),
            ClientId = clientId ?? "postgres-test-client",
            Issuer = issuer ?? "https://issuer.test",
            Subject = subject ?? $"subject-{Guid.NewGuid():N}",
            SessionId = sessionId ?? $"sid-{Guid.NewGuid():N}",
            LocalUserId = $"local-{Guid.NewGuid():N}",
            ProtectedPayload = RandomNumberGenerator.GetBytes(96),
            CreatedAt = now.AddMinutes(-5),
            LastUsedAt = now.AddMinutes(-1),
            IdleExpiresAt = expiresAt ?? now.AddHours(1),
            AbsoluteExpiresAt = now.AddDays(1),
            Revoked = false,
            RefreshFencingToken = 0
        };
    }

    [TestMethod]
    public async Task Session_lifecycle_round_trips_timestamp_and_nullable_fields()
    {
        var (provider, store) = await CreateStoreAsync();
        await using (provider)
        {
            var record = NewSession();
            record.RefreshLeaseOwner = "worker-a";
            record.RefreshLeaseExpiresAt = DateTimeOffset.UtcNow.AddSeconds(30);
            record.RefreshFencingToken = 7;

            await store.StoreSessionAsync(record, CancellationToken.None);
            var loaded = await store.RetrieveSessionAsync(
                record.HandleHash, CancellationToken.None);

            Assert.IsNotNull(loaded);
            Assert.AreEqual(record.HandleHash, loaded.HandleHash);
            Assert.AreEqual(record.ClientId, loaded.ClientId);
            Assert.AreEqual(record.Issuer, loaded.Issuer);
            Assert.AreEqual(record.Subject, loaded.Subject);
            Assert.AreEqual(record.SessionId, loaded.SessionId);
            Assert.AreEqual(record.LocalUserId, loaded.LocalUserId);
            CollectionAssert.AreEqual(record.ProtectedPayload, loaded.ProtectedPayload);
            Assert.AreEqual(record.CreatedAt.UtcTicks, loaded.CreatedAt.UtcTicks);
            Assert.AreEqual(record.LastUsedAt.UtcTicks, loaded.LastUsedAt.UtcTicks);
            Assert.AreEqual(record.IdleExpiresAt.UtcTicks, loaded.IdleExpiresAt.UtcTicks);
            Assert.AreEqual(record.AbsoluteExpiresAt.UtcTicks, loaded.AbsoluteExpiresAt.UtcTicks);
            Assert.AreEqual(record.RefreshLeaseExpiresAt!.Value.UtcTicks,
                loaded.RefreshLeaseExpiresAt!.Value.UtcTicks);
            Assert.AreEqual(record.RefreshLeaseOwner, loaded.RefreshLeaseOwner);
            Assert.AreEqual(record.RefreshFencingToken, loaded.RefreshFencingToken);
        }
    }

    [TestMethod]
    public async Task Refresh_lease_is_exclusive_and_fencing_rejects_stale_commit()
    {
        var (provider, store) = await CreateStoreAsync();
        await using (provider)
        {
            var record = NewSession();
            await store.StoreSessionAsync(record, CancellationToken.None);

            var firstLease = await store.TryAcquireRefreshLeaseAsync(
                record.HandleHash, "worker-a", DateTimeOffset.UtcNow.AddMinutes(1),
                CancellationToken.None);
            Assert.IsNotNull(firstLease);

            var blockedLease = await store.TryAcquireRefreshLeaseAsync(
                record.HandleHash, "worker-b", DateTimeOffset.UtcNow.AddMinutes(1),
                CancellationToken.None);
            Assert.IsNull(blockedLease);

            await store.ReleaseRefreshLeaseAsync(
                record.HandleHash, "worker-a", firstLease.Value, CancellationToken.None);

            var secondLease = await store.TryAcquireRefreshLeaseAsync(
                record.HandleHash, "worker-b", DateTimeOffset.UtcNow.AddMinutes(1),
                CancellationToken.None);
            Assert.IsNotNull(secondLease);
            Assert.IsTrue(secondLease.Value > firstLease.Value);

            var staleCommit = await store.CommitRefreshAsync(
                record.HandleHash, "worker-a", firstLease.Value,
                RandomNumberGenerator.GetBytes(64), CancellationToken.None);
            Assert.IsFalse(staleCommit);

            var expectedPayload = RandomNumberGenerator.GetBytes(80);
            var currentCommit = await store.CommitRefreshAsync(
                record.HandleHash, "worker-b", secondLease.Value,
                expectedPayload, CancellationToken.None);
            Assert.IsTrue(currentCommit);

            var loaded = await store.RetrieveSessionAsync(
                record.HandleHash, CancellationToken.None);
            Assert.IsNotNull(loaded);
            CollectionAssert.AreEqual(expectedPayload, loaded.ProtectedPayload);
            Assert.IsNull(loaded.RefreshLeaseOwner);
            Assert.IsNull(loaded.RefreshLeaseExpiresAt);
        }
    }

    [TestMethod]
    public async Task Renewal_rejects_revoked_and_expired_sessions()
    {
        var (provider, store) = await CreateStoreAsync();
        await using (provider)
        {
            var expired = NewSession(expiresAt: DateTimeOffset.UtcNow.AddMinutes(-1));
            var revoked = NewSession();
            revoked.Revoked = true;

            await store.StoreSessionAsync(expired, CancellationToken.None);
            await store.StoreSessionAsync(revoked, CancellationToken.None);

            var payload = RandomNumberGenerator.GetBytes(64);
            var expiredRenewal = await store.RenewSessionAsync(
                expired.HandleHash, payload, DateTimeOffset.UtcNow,
                DateTimeOffset.UtcNow.AddHours(1), CancellationToken.None);
            var revokedRenewal = await store.RenewSessionAsync(
                revoked.HandleHash, payload, DateTimeOffset.UtcNow,
                DateTimeOffset.UtcNow.AddHours(1), CancellationToken.None);

            Assert.IsFalse(expiredRenewal);
            Assert.IsFalse(revokedRenewal);
        }
    }

    [TestMethod]
    public async Task Backchannel_logout_is_atomic_idempotent_and_client_session_scoped()
    {
        var (provider, store) = await CreateStoreAsync();
        await using (provider)
        {
            const string issuer = "https://issuer.test";
            const string client = "consumer-a";
            const string subject = "subject-a";
            const string sessionId = "issuer-session-a";

            var matching = NewSession(client, issuer, subject, sessionId);
            var otherClient = NewSession("consumer-b", issuer, subject, sessionId);
            var otherSession = NewSession(client, issuer, subject, "issuer-session-b");
            var otherSubject = NewSession(client, issuer, "subject-b", sessionId);

            foreach (var record in new[] { matching, otherClient, otherSession, otherSubject })
            {
                await store.StoreSessionAsync(record, CancellationToken.None);
            }

            var replayExpiry = DateTimeOffset.UtcNow.AddHours(1);
            var first = await store.ProcessBackchannelLogoutAsync(
                issuer, client, "logout-jti-a", replayExpiry, sessionId, subject,
                CancellationToken.None);
            var duplicate = await store.ProcessBackchannelLogoutAsync(
                issuer, client, "logout-jti-a", replayExpiry, sessionId, subject,
                CancellationToken.None);

            Assert.IsTrue(first);
            Assert.IsTrue(duplicate);
            Assert.IsTrue((await store.RetrieveSessionAsync(
                matching.HandleHash, CancellationToken.None))!.Revoked);
            Assert.IsFalse((await store.RetrieveSessionAsync(
                otherClient.HandleHash, CancellationToken.None))!.Revoked);
            Assert.IsFalse((await store.RetrieveSessionAsync(
                otherSession.HandleHash, CancellationToken.None))!.Revoked);
            Assert.IsFalse((await store.RetrieveSessionAsync(
                otherSubject.HandleHash, CancellationToken.None))!.Revoked);
        }
    }

    [TestMethod]
    public async Task Account_link_transaction_is_consumed_once()
    {
        var (provider, store) = await CreateStoreAsync();
        await using (provider)
        {
            var transaction = new BffLinkTransactionRecord
            {
                TokenHash = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)),
                LocalUserId = $"local-{Guid.NewGuid():N}",
                SessionId = $"sid-{Guid.NewGuid():N}",
                ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(5)
            };

            await store.StoreLinkTransactionAsync(transaction, CancellationToken.None);

            var first = await store.ConsumeLinkTransactionAsync(
                transaction.TokenHash, CancellationToken.None);
            var replay = await store.ConsumeLinkTransactionAsync(
                transaction.TokenHash, CancellationToken.None);

            Assert.IsNotNull(first);
            Assert.AreEqual(transaction.LocalUserId, first.LocalUserId);
            Assert.AreEqual(transaction.SessionId, first.SessionId);
            Assert.IsNull(replay);
        }
    }
}
