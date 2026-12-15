using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Net.Http.Json;
using System.Net.Sockets;
using AuthGateway.Bff;
using AuthGateway.Bff.EntityFrameworkCore;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Npgsql;

[assembly: DoNotParallelize]

namespace AuthGateway.Bff.PostgreSql.Tests;

[TestClass]
public sealed class PostgreSqlSessionStoreTests
{
    [TestMethod]
    public async Task Two_independent_service_providers_share_durable_sessions_and_fenced_refresh_state()
    {
        var connectionString = GetConnectionString();

        await using var servicesA = CreateServices(connectionString);
        await using var servicesB = CreateServices(connectionString);

        var factoryA = servicesA.GetRequiredService<IDbContextFactory<AuthGatewayBffDbContext>>();
        await using (var db = await factoryA.CreateDbContextAsync())
        {
            await PostgreSqlTestDatabase.EnsureTablesCreatedInCurrentSchemaAsync(db);
        }

        var storeA = servicesA.GetRequiredService<IBffSessionStore>();
        var storeB = servicesB.GetRequiredService<IBffSessionStore>();
        var now = DateTimeOffset.UtcNow;
        var handleHash = $"bff-provider-test-{Guid.NewGuid():N}";

        await storeA.StoreSessionAsync(CreateSession(handleHash, now), CancellationToken.None);

        var fromB = await storeB.RetrieveSessionAsync(handleHash, CancellationToken.None);
        Assert.IsNotNull(fromB);
        Assert.AreEqual("integration-client", fromB.ClientId);
        Assert.AreEqual("subject-001", fromB.Subject);
        Assert.AreEqual(now, fromB.CreatedAt);
        CollectionAssert.AreEqual(new byte[] { 1, 2, 3, 4 }, fromB.ProtectedPayload);
        Assert.IsNull(fromB.RefreshLeaseExpiresAt);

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

        Assert.IsTrue(await winningStore.MarkRefreshDispatchStartedAsync(
            handleHash, owner, fencingToken, CancellationToken.None));
        Assert.IsTrue(await winningStore.CommitRefreshAsync(
            handleHash, owner, fencingToken, [9, 8, 7, 6], CancellationToken.None));

        var afterRefresh = await storeB.RetrieveSessionAsync(handleHash, CancellationToken.None);
        Assert.IsNotNull(afterRefresh);
        CollectionAssert.AreEqual(new byte[] { 9, 8, 7, 6 }, afterRefresh.ProtectedPayload);
        Assert.IsNull(afterRefresh.RefreshLeaseOwner);
        Assert.IsNull(afterRefresh.RefreshLeaseExpiresAt);

        Assert.IsTrue(await storeA.ProcessBackchannelLogoutAsync(
            "https://issuer.integration.test",
            "integration-client",
            $"logout-provider-{Guid.NewGuid():N}",
            now.AddHours(1),
            "session-001",
            "subject-001",
            CancellationToken.None));

        var afterLogout = await storeB.RetrieveSessionAsync(handleHash, CancellationToken.None);
        Assert.IsNotNull(afterLogout);
        Assert.IsTrue(afterLogout.Revoked);

        Assert.IsFalse(await storeB.RenewSessionAsync(
            handleHash, [5, 5, 5], now, now.AddMinutes(20), CancellationToken.None));
    }

    [TestMethod]
    public async Task Expired_refresh_lease_is_retired_instead_of_replayed_by_a_new_worker()
    {
        var connectionString = GetConnectionString();
        await using var servicesA = CreateServices(connectionString);
        await using var servicesB = CreateServices(connectionString);
        var factory = servicesA.GetRequiredService<IDbContextFactory<AuthGatewayBffDbContext>>();
        await using (var db = await factory.CreateDbContextAsync())
        {
            await PostgreSqlTestDatabase.EnsureTablesCreatedInCurrentSchemaAsync(db);
        }

        var storeA = servicesA.GetRequiredService<IBffSessionStore>();
        var storeB = servicesB.GetRequiredService<IBffSessionStore>();
        var now = DateTimeOffset.UtcNow;
        var handleHash = $"bff-crashed-refresh-{Guid.NewGuid():N}";
        await storeA.StoreSessionAsync(CreateSession(handleHash, now), CancellationToken.None);

        // Model a process that acquired a lease and may have dispatched the
        // one-time refresh token, then crashed before committing the response.
        var crashedWorkerToken = await storeA.TryAcquireRefreshLeaseAsync(
            handleHash, "crashed-worker", now.AddMilliseconds(500), CancellationToken.None);
        Assert.IsNotNull(crashedWorkerToken);
        Assert.IsTrue(await storeA.MarkRefreshDispatchStartedAsync(
            handleHash, "crashed-worker", crashedWorkerToken.Value, CancellationToken.None));

        // The process may die after the dispatch marker but before receiving
        // or committing the issuer response.
        await Task.Delay(TimeSpan.FromMilliseconds(650));

        var replacementToken = await storeB.TryAcquireRefreshLeaseAsync(
            handleHash, "replacement-worker", now.AddMinutes(2), CancellationToken.None);
        Assert.IsNull(replacementToken,
            "An expired in-flight refresh lease must never be transferred to another worker.");

        var retired = await storeB.RetrieveSessionAsync(handleHash, CancellationToken.None);
        Assert.IsNotNull(retired);
        Assert.IsTrue(retired.Revoked);
        Assert.IsNull(retired.RefreshLeaseOwner);
        Assert.IsNull(retired.RefreshLeaseExpiresAt);
        Assert.IsTrue(retired.RefreshFencingToken > crashedWorkerToken.Value);
        Assert.IsFalse(await storeB.RenewSessionAsync(
            handleHash, [9, 9, 9], now, now.AddMinutes(10), CancellationToken.None));
    }

    [TestMethod]
    public async Task Expired_pre_dispatch_lease_can_be_taken_over_and_fences_the_stale_owner()
    {
        var connectionString = GetConnectionString();
        await using var servicesA = CreateServices(connectionString);
        await using var servicesB = CreateServices(connectionString);
        var factory = servicesA.GetRequiredService<IDbContextFactory<AuthGatewayBffDbContext>>();
        await using (var db = await factory.CreateDbContextAsync())
        {
            await PostgreSqlTestDatabase.EnsureTablesCreatedInCurrentSchemaAsync(db);
        }

        var storeA = servicesA.GetRequiredService<IBffSessionStore>();
        var storeB = servicesB.GetRequiredService<IBffSessionStore>();
        var now = DateTimeOffset.UtcNow;
        var handleHash = $"bff-pre-dispatch-crash-{Guid.NewGuid():N}";
        await storeA.StoreSessionAsync(CreateSession(handleHash, now), CancellationToken.None);

        // Model a worker that acquired the lease and crashed before persisting
        // the dispatch marker. Its lease is already expired at the recovery
        // boundary, so a new worker may safely take ownership.
        var staleFence = await storeA.TryAcquireRefreshLeaseAsync(
            handleHash, "crashed-before-dispatch", now.AddTicks(-1), CancellationToken.None);
        Assert.IsNotNull(staleFence);
        var beforeTakeover = await storeA.RetrieveSessionAsync(handleHash, CancellationToken.None);
        Assert.IsNotNull(beforeTakeover);
        Assert.IsNull(beforeTakeover.RefreshLeaseDispatchStartedAt);

        var currentFence = await storeB.TryAcquireRefreshLeaseAsync(
            handleHash, "replacement-worker", now.AddMinutes(2), CancellationToken.None);
        Assert.IsNotNull(currentFence);
        Assert.IsTrue(currentFence.Value > staleFence.Value);

        Assert.IsFalse(await storeA.MarkRefreshDispatchStartedAsync(
            handleHash, "crashed-before-dispatch", staleFence.Value, CancellationToken.None),
            "The stale owner must not mark dispatch after another worker has taken over.");
        Assert.IsFalse(await storeA.CommitRefreshAsync(
            handleHash, "crashed-before-dispatch", staleFence.Value,
            [1, 1, 1], CancellationToken.None),
            "The stale owner must not commit after takeover.");
        await storeA.ReleaseRefreshLeaseAsync(
            handleHash, "crashed-before-dispatch", staleFence.Value, CancellationToken.None);

        var afterStaleOperations = await storeA.RetrieveSessionAsync(
            handleHash, CancellationToken.None);
        Assert.IsNotNull(afterStaleOperations);
        Assert.AreEqual("replacement-worker", afterStaleOperations.RefreshLeaseOwner);
        Assert.IsNull(afterStaleOperations.RefreshLeaseDispatchStartedAt);

        Assert.IsTrue(await storeB.MarkRefreshDispatchStartedAsync(
            handleHash, "replacement-worker", currentFence.Value, CancellationToken.None));
        Assert.IsTrue(await storeB.CommitRefreshAsync(
            handleHash, "replacement-worker", currentFence.Value,
            [2, 2, 2], CancellationToken.None));

        var committed = await storeA.RetrieveSessionAsync(handleHash, CancellationToken.None);
        Assert.IsNotNull(committed);
        CollectionAssert.AreEqual(new byte[] { 2, 2, 2 }, committed.ProtectedPayload);
        Assert.IsNull(committed.RefreshLeaseOwner);
        Assert.IsNull(committed.RefreshLeaseDispatchStartedAt);
    }

    [TestMethod]
    public async Task Expired_lease_takeover_fences_a_stale_worker_commit()
    {
        var connectionString = GetConnectionString();
        await using var servicesA = CreateServices(connectionString);
        await using var servicesB = CreateServices(connectionString);
        var factory = servicesA.GetRequiredService<IDbContextFactory<AuthGatewayBffDbContext>>();
        await using (var db = await factory.CreateDbContextAsync())
        {
            await PostgreSqlTestDatabase.EnsureTablesCreatedInCurrentSchemaAsync(db);
        }

        var storeA = servicesA.GetRequiredService<IBffSessionStore>();
        var storeB = servicesB.GetRequiredService<IBffSessionStore>();
        var now = DateTimeOffset.UtcNow;
        var handleHash = $"bff-stale-worker-{Guid.NewGuid():N}";
        await storeA.StoreSessionAsync(CreateSession(handleHash, now), CancellationToken.None);

        var staleFencingToken = await storeA.TryAcquireRefreshLeaseAsync(
            handleHash, "stale-worker", now.AddMinutes(2), CancellationToken.None);
        Assert.IsNotNull(staleFencingToken);
        await storeA.ReleaseRefreshLeaseAsync(
            handleHash, "stale-worker", staleFencingToken.Value, CancellationToken.None);

        var currentFencingToken = await storeB.TryAcquireRefreshLeaseAsync(
            handleHash, "current-worker", now.AddMinutes(2), CancellationToken.None);
        Assert.IsNotNull(currentFencingToken);
        Assert.IsTrue(currentFencingToken.Value > staleFencingToken.Value);
        Assert.IsTrue(await storeB.MarkRefreshDispatchStartedAsync(
            handleHash, "current-worker", currentFencingToken.Value, CancellationToken.None));

        Assert.IsFalse(await storeA.CommitRefreshAsync(
            handleHash, "stale-worker", staleFencingToken.Value,
            [1, 1, 1], CancellationToken.None),
            "A stale worker must not overwrite a newer owner's commit after its lease was released and replaced.");

        Assert.IsTrue(await storeB.CommitRefreshAsync(
            handleHash, "current-worker", currentFencingToken.Value,
            [2, 2, 2], CancellationToken.None));

        var committed = await storeA.RetrieveSessionAsync(handleHash, CancellationToken.None);
        Assert.IsNotNull(committed);
        CollectionAssert.AreEqual(new byte[] { 2, 2, 2 }, committed.ProtectedPayload);
    }

    [TestMethod]
    public async Task Two_os_processes_share_postgresql_sessions_leases_and_logout_state_across_restart()
    {
        var connectionString = GetConnectionString();
        await using var schemaServices = CreateServices(connectionString);
        var factory = schemaServices.GetRequiredService<IDbContextFactory<AuthGatewayBffDbContext>>();
        await using (var db = await factory.CreateDbContextAsync())
        {
            await PostgreSqlTestDatabase.EnsureTablesCreatedInCurrentSchemaAsync(db);
        }

        var repositoryRoot = FindRepositoryRoot();
        var workerPath = Path.Combine(
            repositoryRoot,
            "tests",
            "AuthGateway.Bff.PostgreSql.Worker",
            "bin",
            "Release",
            "net11.0",
            "AuthGateway.Bff.PostgreSql.Worker.dll");
        Assert.IsTrue(File.Exists(workerPath), $"The worker executable was not built: {workerPath}");

        await using var workerA = await WorkerProcess.StartAsync(repositoryRoot, workerPath, connectionString);
        await using var workerB = await WorkerProcess.StartAsync(repositoryRoot, workerPath, connectionString);

        var now = DateTimeOffset.UtcNow;
        var handleHash = $"bff-process-test-{Guid.NewGuid():N}";
        var created = await workerA.Client.PostAsJsonAsync("/sessions", CreateSession(handleHash, now));
        Assert.AreEqual(HttpStatusCode.Created, created.StatusCode);

        var visibleFromB = await workerB.Client.GetFromJsonAsync<BffSessionRecord>($"/sessions/{handleHash}");
        Assert.IsNotNull(visibleFromB);
        Assert.AreEqual("subject-001", visibleFromB.Subject);

        var leaseResponses = await Task.WhenAll(
            workerA.Client.PostAsJsonAsync(
                $"/sessions/{handleHash}/lease",
                new { owner = "process-a", expiresAt = now.AddMinutes(2) }),
            workerB.Client.PostAsJsonAsync(
                $"/sessions/{handleHash}/lease",
                new { owner = "process-b", expiresAt = now.AddMinutes(2) }));

        var leaseResults = await Task.WhenAll(
            leaseResponses[0].Content.ReadFromJsonAsync<LeaseResponse>(),
            leaseResponses[1].Content.ReadFromJsonAsync<LeaseResponse>());
        var leaseTokens = leaseResults.Select(result => result?.FencingToken).ToArray();

        Assert.AreEqual(1, leaseTokens.Count(token => token.HasValue),
            "Exactly one OS process may acquire the shared refresh lease.");

        var winningIndex = Array.FindIndex(leaseTokens, token => token.HasValue);
        var winningWorker = winningIndex == 0 ? workerA : workerB;
        var winningOwner = winningIndex == 0 ? "process-a" : "process-b";
        var dispatchMarked = await winningWorker.Client.PostAsJsonAsync(
            $"/sessions/{handleHash}/dispatch",
            new { owner = winningOwner, fencingToken = leaseTokens[winningIndex]!.Value });
        Assert.IsTrue(await dispatchMarked.Content.ReadFromJsonAsync<bool>());

        var committed = await winningWorker.Client.PostAsJsonAsync(
            $"/sessions/{handleHash}/commit",
            new
            {
                owner = winningOwner,
                fencingToken = leaseTokens[winningIndex]!.Value,
                protectedPayload = new byte[] { 7, 7, 7, 7 }
            });
        Assert.IsTrue(await committed.Content.ReadFromJsonAsync<bool>());

        var refreshedFromOtherProcess = await workerB.Client
            .GetFromJsonAsync<BffSessionRecord>($"/sessions/{handleHash}");
        Assert.IsNotNull(refreshedFromOtherProcess);
        CollectionAssert.AreEqual(new byte[] { 7, 7, 7, 7 }, refreshedFromOtherProcess.ProtectedPayload);

        // Restart process A with no shared memory. The row must remain readable
        // because PostgreSQL, not the process, owns the session state.
        await workerA.DisposeAsync();
        await using var restartedA = await WorkerProcess.StartAsync(repositoryRoot, workerPath, connectionString);
        var afterRestart = await restartedA.Client.GetFromJsonAsync<BffSessionRecord>($"/sessions/{handleHash}");
        Assert.IsNotNull(afterRestart);
        CollectionAssert.AreEqual(new byte[] { 7, 7, 7, 7 }, afterRestart.ProtectedPayload);

        var logout = await workerB.Client.PostAsJsonAsync(
            $"/sessions/{handleHash}/logout",
            new
            {
                issuer = "https://issuer.integration.test",
                clientId = "integration-client",
                tokenId = $"logout-process-{Guid.NewGuid():N}",
                replayExpiresAt = now.AddHours(1),
                sessionId = "session-001",
                subject = "subject-001"
            });
        Assert.IsTrue(await logout.Content.ReadFromJsonAsync<bool>());

        var revokedInRestartedProcess = await restartedA.Client
            .GetFromJsonAsync<BffSessionRecord>($"/sessions/{handleHash}");
        Assert.IsNotNull(revokedInRestartedProcess);
        Assert.IsTrue(revokedInRestartedProcess.Revoked);

        var renewal = await restartedA.Client.PostAsJsonAsync(
            $"/sessions/{handleHash}/renew",
            new
            {
                protectedPayload = new byte[] { 6, 6, 6 },
                lastUsedAt = now,
                idleExpiresAt = now.AddMinutes(15)
            });
        Assert.IsFalse(await renewal.Content.ReadFromJsonAsync<bool>());
    }

    [TestMethod]
    public async Task Crash_after_refresh_dispatch_retires_session_without_redeeming_the_token_again()
    {
        var connectionString = GetConnectionString();
        await using var schemaServices = CreateServices(connectionString);
        var factory = schemaServices.GetRequiredService<IDbContextFactory<AuthGatewayBffDbContext>>();
        await using (var db = await factory.CreateDbContextAsync())
        {
            await PostgreSqlTestDatabase.EnsureTablesCreatedInCurrentSchemaAsync(db);
        }

        await using var issuer = await FakeIssuerServer.StartAsync();
        var repositoryRoot = FindRepositoryRoot();
        var workerPath = Path.Combine(
            repositoryRoot,
            "tests",
            "AuthGateway.Bff.PostgreSql.Worker",
            "bin",
            "Release",
            "net11.0",
            "AuthGateway.Bff.PostgreSql.Worker.dll");
        Assert.IsTrue(File.Exists(workerPath), $"The worker executable was not built: {workerPath}");

        var testStartedAt = DateTimeOffset.UtcNow.AddSeconds(-1);
        var directory = Directory.CreateDirectory(
            Path.Combine(Path.GetTempPath(), $"bff-refresh-crash-{Guid.NewGuid():N}"));
        var keyRingPath = Path.Combine(directory.FullName, "shared-key-ring");
        Directory.CreateDirectory(keyRingPath);
        var settings = new DataProtectionWorkerSettings(
            keyRingPath,
            string.Empty,
            [],
            string.Empty,
            issuer.Authority,
            "postgresql-refresh-client",
            EnableRefreshProbe: true);

        await using var workerA = await WorkerProcess.StartAsync(
            repositoryRoot, workerPath, connectionString, settings);
        await using var workerB = await WorkerProcess.StartAsync(
            repositoryRoot, workerPath, connectionString, settings);

        var seeded = await workerA.Client.PostAsync("/test/seed-session", content: null);
        Assert.AreEqual(HttpStatusCode.NoContent, seeded.StatusCode);
        Assert.IsTrue(seeded.Headers.TryGetValues("Set-Cookie", out var cookieHeaders));
        var cookie = cookieHeaders!
            .Single(value => value.StartsWith("authgateway.bff.session=", StringComparison.Ordinal))
            .Split(';', 2)[0];

        var inFlightRequest = SendAccessTokenRequestAsync(workerA.Client, cookie);
        await issuer.WaitForRefreshStartedAsync();

        string handleHash;
        await using (var db = await factory.CreateDbContextAsync())
        {
            handleHash = await db.Sessions.AsNoTracking()
                .Where(session => session.Subject == "process-refresh-subject" &&
                                  session.CreatedAt >= testStartedAt)
                .Select(session => session.HandleHash)
                .SingleAsync();
            var pending = await db.Sessions.AsNoTracking()
                .SingleAsync(session => session.HandleHash == handleHash);
            Assert.IsNotNull(pending.RefreshLeaseDispatchStartedAt,
                "The dispatch marker must be durable before the issuer request begins.");
        }

        // Kill the BFF process while its issuer request is in flight. No catch
        // block or graceful cleanup can retire the session for this crash case.
        await workerA.CrashAsync();
        try
        {
            using var abandonedResponse = await inFlightRequest;
        }
        catch (Exception exception) when (
            exception is HttpRequestException or TaskCanceledException)
        {
            // Expected: the client connection is interrupted by process death.
        }

        issuer.ReleaseRefresh();

        // Move the persisted lease expiry forward deterministically instead of
        // sleeping for the production 30-second lease duration.
        await using (var db = await factory.CreateDbContextAsync())
        {
            var afterCrash = await db.Sessions.AsNoTracking()
                .SingleAsync(session => session.HandleHash == handleHash);
            Assert.IsNotNull(afterCrash.RefreshLeaseDispatchStartedAt,
                $"The killed worker must leave the durable dispatch marker intact. Worker logs: {workerA.Logs}");
            Assert.IsNotNull(afterCrash.RefreshLeaseOwner,
                "The killed worker must leave its lease for expiry/recovery handling.");

            var updated = await db.Sessions
                .Where(session => session.HandleHash == handleHash)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(session => session.RefreshLeaseExpiresAt,
                        DateTimeOffset.UtcNow.AddSeconds(-1)));
            Assert.AreEqual(1, updated);
        }

        var retry = await SendAccessTokenRequestAsync(workerB.Client, cookie);
        Assert.AreEqual(HttpStatusCode.Unauthorized, retry.StatusCode);
        Assert.AreEqual(1, issuer.RefreshCount,
            "A new process must not redeem the refresh token again after dispatch may have occurred.");

        await using (var db = await factory.CreateDbContextAsync())
        {
            Assert.IsNull(await db.Sessions.AsNoTracking()
                .SingleOrDefaultAsync(session => session.HandleHash == handleHash),
                "The ambiguous session must be retired and require reauthentication.");
        }
    }

    [TestMethod]
    public async Task Crash_after_issuer_response_before_refresh_commit_retires_session_without_replay()
    {
        var connectionString = GetConnectionString();
        await using var schemaServices = CreateServices(connectionString);
        var factory = schemaServices.GetRequiredService<IDbContextFactory<AuthGatewayBffDbContext>>();
        await using (var db = await factory.CreateDbContextAsync())
        {
            await PostgreSqlTestDatabase.EnsureTablesCreatedInCurrentSchemaAsync(db);
        }

        await using var issuer = await FakeIssuerServer.StartAsync();
        var repositoryRoot = FindRepositoryRoot();
        var workerPath = Path.Combine(
            repositoryRoot,
            "tests",
            "AuthGateway.Bff.PostgreSql.Worker",
            "bin",
            "Release",
            "net11.0",
            "AuthGateway.Bff.PostgreSql.Worker.dll");
        Assert.IsTrue(File.Exists(workerPath), $"The worker executable was not built: {workerPath}");

        var directory = Directory.CreateDirectory(
            Path.Combine(Path.GetTempPath(), $"bff-refresh-commit-crash-{Guid.NewGuid():N}"));
        var keyRingPath = Path.Combine(directory.FullName, "shared-key-ring");
        Directory.CreateDirectory(keyRingPath);
        var settings = new DataProtectionWorkerSettings(
            keyRingPath,
            string.Empty,
            [],
            string.Empty,
            issuer.Authority,
            "postgresql-refresh-client",
            EnableRefreshProbe: true);

        var applicationName = "bff-commit-crash-" + Guid.NewGuid().ToString("N");
        var workerConnection = new NpgsqlConnectionStringBuilder(connectionString)
        {
            ApplicationName = applicationName
        }.ConnectionString;
        var observerConnection = new NpgsqlConnectionStringBuilder(connectionString)
        {
            ApplicationName = applicationName + "-observer"
        }.ConnectionString;

        await using var workerA = await WorkerProcess.StartAsync(
            repositoryRoot, workerPath, workerConnection, settings);
        await using var workerB = await WorkerProcess.StartAsync(
            repositoryRoot, workerPath, connectionString, settings);

        var testStartedAt = DateTimeOffset.UtcNow.AddSeconds(-1);
        var seeded = await workerA.Client.PostAsync("/test/seed-session", content: null);
        Assert.AreEqual(HttpStatusCode.NoContent, seeded.StatusCode);
        Assert.IsTrue(seeded.Headers.TryGetValues("Set-Cookie", out var cookieHeaders));
        var cookie = cookieHeaders!
            .Single(value => value.StartsWith("authgateway.bff.session=", StringComparison.Ordinal))
            .Split(';', 2)[0];

        var inFlightRequest = SendAccessTokenRequestAsync(workerA.Client, cookie);
        await issuer.WaitForRefreshStartedAsync();

        string handleHash;
        byte[] originalProtectedPayload;
        await using (var db = await factory.CreateDbContextAsync())
        {
            var seededRecord = await db.Sessions.AsNoTracking()
                .Where(session => session.Subject == "process-refresh-subject" &&
                                  session.CreatedAt >= testStartedAt)
                .SingleAsync();
            handleHash = seededRecord.HandleHash;
            originalProtectedPayload = seededRecord.ProtectedPayload;
        }

        await using var locker = new NpgsqlConnection(connectionString);
        await locker.OpenAsync();
        await using var transaction = await locker.BeginTransactionAsync();
        await using (var lockCommand = new NpgsqlCommand(
            "SELECT \"HandleHash\" FROM bff_sessions WHERE \"HandleHash\" = @handle FOR UPDATE",
            locker, transaction))
        {
            lockCommand.Parameters.AddWithValue("handle", handleHash);
            Assert.AreEqual(handleHash, await lockCommand.ExecuteScalarAsync() as string);
        }

        issuer.ReleaseRefresh();

        var commitWaiting = false;
        var blockedBackendPid = 0;
        var transactionReleased = false;
        try
        {
            await using var observer = new NpgsqlConnection(observerConnection);
            await observer.OpenAsync();
            var stopwatch = Stopwatch.StartNew();
            while (stopwatch.Elapsed < TimeSpan.FromSeconds(10))
            {
                await using var waitCommand = new NpgsqlCommand(
                    """
                    SELECT pid
                    FROM pg_stat_activity
                    WHERE application_name = @application
                      AND wait_event_type = 'Lock'
                      AND query ILIKE '%RefreshLeaseDispatchStartedAt%'
                    LIMIT 1
                    """,
                    observer);
                waitCommand.Parameters.AddWithValue("application", applicationName);
                var backend = await waitCommand.ExecuteScalarAsync();
                if (backend is int pid)
                {
                    blockedBackendPid = pid;
                    commitWaiting = true;
                    break;
                }

                await Task.Delay(TimeSpan.FromMilliseconds(20));
            }

            Assert.IsTrue(commitWaiting,
                "The issuer response should have returned and the BFF should be blocked committing the refreshed ticket.");

            // The issuer has already returned the one-time replacement token.
            // Kill the BFF and its blocked PostgreSQL backend before releasing
            // the row lock, so the UPDATE cannot commit after client disconnect.
            await workerA.CrashAsync();
            await using (var terminateCommand = new NpgsqlCommand(
                "SELECT pg_terminate_backend(@pid)", observer))
            {
                terminateCommand.Parameters.AddWithValue("pid", blockedBackendPid);
                Assert.IsTrue((bool)(await terminateCommand.ExecuteScalarAsync() ?? false),
                    "The blocked PostgreSQL command must be terminated before the row lock is released.");
            }

            try
            {
                using var abandonedResponse = await inFlightRequest;
            }
            catch (Exception exception) when (
                exception is HttpRequestException or TaskCanceledException)
            {
                // Expected: the client connection is interrupted by process death.
            }

            await transaction.RollbackAsync();
            transactionReleased = true;
        }
        finally
        {
            if (!transactionReleased)
            {
                await transaction.RollbackAsync();
            }
        }

        await using (var db = await factory.CreateDbContextAsync())
        {
            var afterCrash = await db.Sessions.AsNoTracking()
                .SingleAsync(session => session.HandleHash == handleHash);
            Assert.IsNotNull(afterCrash.RefreshLeaseDispatchStartedAt,
                "The dispatch marker must remain durable when the process dies before its commit.");
            Assert.IsNotNull(afterCrash.RefreshLeaseOwner,
                "The crashed process lease must remain recorded until expiry recovery.");
            CollectionAssert.AreEqual(originalProtectedPayload, afterCrash.ProtectedPayload,
                "The replacement ticket must not be committed when the process dies during the blocked update.");

            var updated = await db.Sessions
                .Where(session => session.HandleHash == handleHash)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(session => session.RefreshLeaseExpiresAt,
                        DateTimeOffset.UtcNow.AddSeconds(-1)));
            Assert.AreEqual(1, updated);
        }

        var retry = await SendAccessTokenRequestAsync(workerB.Client, cookie);
        Assert.AreEqual(HttpStatusCode.Unauthorized, retry.StatusCode);
        Assert.AreEqual(1, issuer.RefreshCount,
            "A new process must not redeem the old refresh token after the issuer already returned a replacement.");
        await using (var db = await factory.CreateDbContextAsync())
        {
            Assert.IsNull(await db.Sessions.AsNoTracking()
                .SingleOrDefaultAsync(session => session.HandleHash == handleHash),
                "The ambiguous refresh session must be retired and require reauthentication.");
        }
    }

    [TestMethod]
    public async Task Two_bff_processes_redeem_one_refresh_token_and_share_the_committed_ticket()
    {
        var connectionString = GetConnectionString();
        await using var schemaServices = CreateServices(connectionString);
        var factory = schemaServices.GetRequiredService<IDbContextFactory<AuthGatewayBffDbContext>>();
        await using (var db = await factory.CreateDbContextAsync())
        {
            await PostgreSqlTestDatabase.EnsureTablesCreatedInCurrentSchemaAsync(db);
        }

        await using var issuer = await FakeIssuerServer.StartAsync();
        var repositoryRoot = FindRepositoryRoot();
        var workerPath = Path.Combine(
            repositoryRoot,
            "tests",
            "AuthGateway.Bff.PostgreSql.Worker",
            "bin",
            "Release",
            "net11.0",
            "AuthGateway.Bff.PostgreSql.Worker.dll");
        Assert.IsTrue(File.Exists(workerPath), $"The worker executable was not built: {workerPath}");

        var directory = Directory.CreateDirectory(
            Path.Combine(Path.GetTempPath(), $"bff-refresh-process-{Guid.NewGuid():N}"));
        var keyRingPath = Path.Combine(directory.FullName, "shared-key-ring");
        Directory.CreateDirectory(keyRingPath);
        var settings = new DataProtectionWorkerSettings(
            keyRingPath,
            string.Empty,
            [],
            string.Empty,
            issuer.Authority,
            "postgresql-refresh-client",
            EnableRefreshProbe: true);

        await using var workerA = await WorkerProcess.StartAsync(
            repositoryRoot, workerPath, connectionString, settings);
        await using var workerB = await WorkerProcess.StartAsync(
            repositoryRoot, workerPath, connectionString, settings);

        var seeded = await workerA.Client.PostAsync("/test/seed-session", content: null);
        Assert.AreEqual(HttpStatusCode.NoContent, seeded.StatusCode);
        Assert.IsTrue(seeded.Headers.TryGetValues("Set-Cookie", out var cookieHeaders));
        var cookie = cookieHeaders!
            .Single(value => value.StartsWith("authgateway.bff.session=", StringComparison.Ordinal))
            .Split(';', 2)[0];

        var requestA = SendAccessTokenRequestAsync(workerA.Client, cookie);
        var requestB = SendAccessTokenRequestAsync(workerB.Client, cookie);

        await issuer.WaitForRefreshStartedAsync();
        var earlyRequest = await Task.WhenAny(requestA, requestB)
            .WaitAsync(TimeSpan.FromSeconds(15));
        var earlyResponse = await earlyRequest;
        Assert.AreEqual(HttpStatusCode.Unauthorized, earlyResponse.StatusCode,
            "The process that does not own the refresh lease must not redeem the same refresh token.");
        Assert.AreEqual(1, issuer.RefreshCount);

        issuer.ReleaseRefresh();
        var firstWave = await Task.WhenAll(requestA, requestB);
        Assert.AreEqual(1, firstWave.Count(response => response.IsSuccessStatusCode),
            $"Exactly one worker should complete the refresh.\nWorker A logs:\n{workerA.Logs}\nWorker B logs:\n{workerB.Logs}");
        foreach (var response in firstWave)
        {
            if (response.IsSuccessStatusCode)
            {
                Assert.AreEqual("fresh-access-token",
                    await response.Content.ReadFromJsonAsync<string>());
            }
            else
            {
                Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
            }

            response.Dispose();
        }

        // Both independent BFF processes must now observe the committed ticket.
        var retryA = await SendAccessTokenRequestAsync(workerA.Client, cookie);
        var retryB = await SendAccessTokenRequestAsync(workerB.Client, cookie);
        Assert.AreEqual(HttpStatusCode.OK, retryA.StatusCode);
        Assert.AreEqual(HttpStatusCode.OK, retryB.StatusCode);
        Assert.AreEqual("fresh-access-token", await retryA.Content.ReadFromJsonAsync<string>());
        Assert.AreEqual("fresh-access-token", await retryB.Content.ReadFromJsonAsync<string>());
        Assert.AreEqual(1, issuer.RefreshCount,
            "A retry on either process must reuse the committed access token, not redeem the refresh token again.");
    }

    private static async Task<HttpResponseMessage> SendAccessTokenRequestAsync(
        HttpClient client, string cookie)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/access-token");
        request.Headers.TryAddWithoutValidation("Cookie", cookie);
        return await client.SendAsync(request);
    }

    private static int ReserveLoopbackPortForTest()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }

    private sealed class FakeIssuerServer : IAsyncDisposable
    {
        private readonly WebApplication _application;
        private readonly TaskCompletionSource _refreshStarted =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _releaseRefresh =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int _refreshCount;

        private FakeIssuerServer(WebApplication application, string authority)
        {
            _application = application;
            Authority = authority;
        }

        public string Authority { get; }
        public int RefreshCount => Volatile.Read(ref _refreshCount);

        public static async Task<FakeIssuerServer> StartAsync()
        {
            var authority = $"http://127.0.0.1:{ReserveLoopbackPortForTest()}";
            var builder = WebApplication.CreateBuilder();
            builder.WebHost.UseUrls(authority);
            var application = builder.Build();
            var server = new FakeIssuerServer(application, authority);

            application.MapGet("/.well-known/openid-configuration", () => Results.Json(new
            {
                issuer = authority,
                authorization_endpoint = $"{authority}/connect/authorize",
                token_endpoint = $"{authority}/connect/token",
                jwks_uri = $"{authority}/.well-known/jwks",
                response_types_supported = new[] { "code" },
                subject_types_supported = new[] { "public" },
                id_token_signing_alg_values_supported = new[] { "RS256" },
                scopes_supported = new[] { "openid", "profile", "offline_access" },
                token_endpoint_auth_methods_supported = new[] { "client_secret_post" },
                grant_types_supported = new[] { "authorization_code", "refresh_token" }
            }));
            application.MapGet("/.well-known/jwks", () => Results.Json(new { keys = Array.Empty<object>() }));
            Func<HttpContext, Task<IResult>> tokenHandler = server.HandleTokenRequestAsync;
            application.MapPost("/connect/token", (Delegate)tokenHandler);

            await application.StartAsync();
            return server;
        }

        public Task WaitForRefreshStartedAsync() =>
            _refreshStarted.Task.WaitAsync(TimeSpan.FromSeconds(15));

        public void ReleaseRefresh() => _releaseRefresh.TrySetResult();

        private async Task<IResult> HandleTokenRequestAsync(HttpContext context)
        {
            var form = await context.Request.ReadFormAsync();
            if (form["grant_type"] != "refresh_token" ||
                form["refresh_token"] != "shared-refresh-token" ||
                form["client_id"] != "postgresql-refresh-client" ||
                form["client_secret"] != "test-only-worker-secret")
            {
                return Results.Unauthorized();
            }

            Interlocked.Increment(ref _refreshCount);
            _refreshStarted.TrySetResult();
            try
            {
                await _releaseRefresh.Task.WaitAsync(context.RequestAborted);
            }
            catch (OperationCanceledException)
            {
                return Results.StatusCode(499);
            }

            return Results.Json(new
            {
                access_token = "fresh-access-token",
                refresh_token = "fresh-refresh-token",
                expires_in = 3600,
                token_type = "Bearer"
            });
        }

        public async ValueTask DisposeAsync() => await _application.DisposeAsync();
    }

    [TestMethod]
    public async Task DataProtectionKeyRingSupportsCrossProcessCertificateRollover()
    {
        var connectionString = GetConnectionString();
        var repositoryRoot = FindRepositoryRoot();
        var workerPath = Path.Combine(
            repositoryRoot,
            "tests",
            "AuthGateway.Bff.PostgreSql.Worker",
            "bin",
            "Release",
            "net11.0",
            "AuthGateway.Bff.PostgreSql.Worker.dll");
        Assert.IsTrue(File.Exists(workerPath), $"The worker executable was not built: {workerPath}");

        var directory = Directory.CreateDirectory(
            Path.Combine(Path.GetTempPath(), $"bff-dp-rollover-{Guid.NewGuid():N}"));
        var keyRingPath = Path.Combine(directory.FullName, "shared-key-ring");
        Directory.CreateDirectory(keyRingPath);
        const string certificatePassword = "test-only-dp-password";
        var oldCertificatePath = Path.Combine(directory.FullName, "old-certificate.pfx");
        var newCertificatePath = Path.Combine(directory.FullName, "new-certificate.pfx");

        await File.WriteAllBytesAsync(
            oldCertificatePath,
            CreateDataProtectionCertificate("CN=AuthGateway BFF old test key", certificatePassword));
        await File.WriteAllBytesAsync(
            newCertificatePath,
            CreateDataProtectionCertificate("CN=AuthGateway BFF new test key", certificatePassword));

        var oldCertificateSettings = new DataProtectionWorkerSettings(
            keyRingPath, oldCertificatePath, [], certificatePassword);
        await using var workerA = await WorkerProcess.StartAsync(
            repositoryRoot, workerPath, connectionString, oldCertificateSettings);

        var oldProtectionResponse = await workerA.Client.PostAsJsonAsync(
            "/data-protection/protect", new { value = "payload-protected-before-rollover" });
        Assert.AreEqual(HttpStatusCode.OK, oldProtectionResponse.StatusCode);
        var oldProtectedPayload = await oldProtectionResponse.Content.ReadFromJsonAsync<string>();
        Assert.IsFalse(string.IsNullOrWhiteSpace(oldProtectedPayload));

        await workerA.DisposeAsync();

        var rolloverSettings = new DataProtectionWorkerSettings(
            keyRingPath, newCertificatePath, [oldCertificatePath], certificatePassword);
        await using var workerB = await WorkerProcess.StartAsync(
            repositoryRoot, workerPath, connectionString, rolloverSettings);

        var oldPayloadResponse = await workerB.Client.PostAsJsonAsync(
            "/data-protection/unprotect", new { value = oldProtectedPayload });
        Assert.AreEqual(HttpStatusCode.OK, oldPayloadResponse.StatusCode);
        Assert.AreEqual(
            "payload-protected-before-rollover",
            await oldPayloadResponse.Content.ReadFromJsonAsync<string>());

        var rotation = await workerB.Client.PostAsync("/data-protection/rotate", content: null);
        Assert.AreEqual(HttpStatusCode.OK, rotation.StatusCode);
        Assert.IsFalse(string.IsNullOrWhiteSpace(
            await rotation.Content.ReadFromJsonAsync<string>()));

        await workerB.DisposeAsync();

        await using var workerC = await WorkerProcess.StartAsync(
            repositoryRoot, workerPath, connectionString, rolloverSettings);
        var newProtectionResponse = await workerC.Client.PostAsJsonAsync(
            "/data-protection/protect", new { value = "payload-protected-after-rollover" });
        Assert.AreEqual(HttpStatusCode.OK, newProtectionResponse.StatusCode);
        var newProtectedPayload = await newProtectionResponse.Content.ReadFromJsonAsync<string>();
        Assert.IsFalse(string.IsNullOrWhiteSpace(newProtectedPayload));

        var oldPayloadAfterRollover = await workerC.Client.PostAsJsonAsync(
            "/data-protection/unprotect", new { value = oldProtectedPayload });
        Assert.AreEqual(HttpStatusCode.OK, oldPayloadAfterRollover.StatusCode);
        Assert.AreEqual(
            "payload-protected-before-rollover",
            await oldPayloadAfterRollover.Content.ReadFromJsonAsync<string>());

        var newPayloadAfterRollover = await workerC.Client.PostAsJsonAsync(
            "/data-protection/unprotect", new { value = newProtectedPayload });
        Assert.AreEqual(HttpStatusCode.OK, newPayloadAfterRollover.StatusCode);
        Assert.AreEqual(
            "payload-protected-after-rollover",
            await newPayloadAfterRollover.Content.ReadFromJsonAsync<string>());
    }

    [TestMethod]
    public async Task DataProtectionKeyRingBackupRestoreRecoversTicketsAndMissingKeyRingFailsClosed()
    {
        var connectionString = GetConnectionString();
        var repositoryRoot = FindRepositoryRoot();
        var workerPath = Path.Combine(
            repositoryRoot,
            "tests",
            "AuthGateway.Bff.PostgreSql.Worker",
            "bin",
            "Release",
            "net11.0",
            "AuthGateway.Bff.PostgreSql.Worker.dll");
        Assert.IsTrue(File.Exists(workerPath), $"The PostgreSQL worker executable was not built: {workerPath}");

        var directory = Directory.CreateDirectory(
            Path.Combine(Path.GetTempPath(), $"bff-dp-backup-restore-{Guid.NewGuid():N}"));
        var keyRingPath = Path.Combine(directory.FullName, "active-key-ring");
        var backupPath = Path.Combine(directory.FullName, "backup-key-ring");
        const string certificatePassword = "test-only-dp-backup-password";
        var certificatePath = Path.Combine(directory.FullName, "key-encryption-certificate.pfx");
        await File.WriteAllBytesAsync(
            certificatePath,
            CreateDataProtectionCertificate("CN=AuthGateway BFF backup test key", certificatePassword));

        var settings = new DataProtectionWorkerSettings(
            keyRingPath, certificatePath, [], certificatePassword);

        try
        {
            string protectedPayload;
            await using (var workerA = await WorkerProcess.StartAsync(
                repositoryRoot, workerPath, connectionString, settings))
            {
                var protect = await workerA.Client.PostAsJsonAsync(
                    "/data-protection/protect", new { value = "payload-before-backup" });
                Assert.AreEqual(HttpStatusCode.OK, protect.StatusCode);
                protectedPayload = await protect.Content.ReadFromJsonAsync<string>()
                    ?? throw new AssertFailedException("The worker returned no protected payload.");
            }

            CopyDirectory(keyRingPath, backupPath);

            // Simulate restoring the key ring from the retained backup copy.
            Directory.Delete(keyRingPath, recursive: true);
            CopyDirectory(backupPath, keyRingPath);

            await using (var restoredWorker = await WorkerProcess.StartAsync(
                repositoryRoot, workerPath, connectionString, settings))
            {
                var unprotect = await restoredWorker.Client.PostAsJsonAsync(
                    "/data-protection/unprotect", new { value = protectedPayload });
                Assert.AreEqual(HttpStatusCode.OK, unprotect.StatusCode);
                Assert.AreEqual(
                    "payload-before-backup",
                    await unprotect.Content.ReadFromJsonAsync<string>());
            }

            // Losing the key ring must not silently recreate access to old tickets.
            Directory.Delete(keyRingPath, recursive: true);
            Directory.CreateDirectory(keyRingPath);
            await using var emptyKeyRingWorker = await WorkerProcess.StartAsync(
                repositoryRoot, workerPath, connectionString, settings);
            var failedUnprotect = await emptyKeyRingWorker.Client.PostAsJsonAsync(
                "/data-protection/unprotect", new { value = protectedPayload });
            Assert.AreEqual(HttpStatusCode.BadRequest, failedUnprotect.StatusCode);
        }
        finally
        {
            Directory.Delete(directory.FullName, recursive: true);
        }
    }

    private static void CopyDirectory(string source, string destination)
    {
        Directory.CreateDirectory(destination);
        foreach (var file in Directory.EnumerateFiles(source))
        {
            File.Copy(file, Path.Combine(destination, Path.GetFileName(file)), overwrite: true);
        }

        foreach (var subdirectory in Directory.EnumerateDirectories(source))
        {
            CopyDirectory(
                subdirectory,
                Path.Combine(destination, Path.GetFileName(subdirectory)));
        }
    }

    private static byte[] CreateDataProtectionCertificate(string subject, string password)
    {
        using var rsa = RSA.Create(2048);
        var request = new CertificateRequest(
            subject, rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        using var certificate = request.CreateSelfSigned(
            DateTimeOffset.UtcNow.AddMinutes(-5),
            DateTimeOffset.UtcNow.AddDays(30));
        return certificate.Export(X509ContentType.Pfx, password);
    }

    [TestMethod]
    public async Task Session_lifecycle_round_trips_timestamps_and_nullable_refresh_fields()
    {
        var connectionString = GetConnectionString();
        await using var services = CreateServices(connectionString);
        var factory = services.GetRequiredService<IDbContextFactory<AuthGatewayBffDbContext>>();
        await using (var db = await factory.CreateDbContextAsync())
        {
            await PostgreSqlTestDatabase.EnsureTablesCreatedInCurrentSchemaAsync(db);
        }

        var store = services.GetRequiredService<IBffSessionStore>();
        var now = DateTimeOffset.UtcNow;
        var record = CreateSession($"bff-timestamp-{Guid.NewGuid():N}", now);
        record.RefreshLeaseOwner = "worker-a";
        record.RefreshLeaseExpiresAt = now.AddSeconds(30);
        record.RefreshFencingToken = 7;

        await store.StoreSessionAsync(record, CancellationToken.None);
        var loaded = await store.RetrieveSessionAsync(record.HandleHash, CancellationToken.None);

        Assert.IsNotNull(loaded);
        Assert.AreEqual(record.CreatedAt.UtcTicks, loaded.CreatedAt.UtcTicks);
        Assert.AreEqual(record.LastUsedAt.UtcTicks, loaded.LastUsedAt.UtcTicks);
        Assert.AreEqual(record.IdleExpiresAt.UtcTicks, loaded.IdleExpiresAt.UtcTicks);
        Assert.AreEqual(record.AbsoluteExpiresAt.UtcTicks, loaded.AbsoluteExpiresAt.UtcTicks);
        Assert.AreEqual(record.RefreshLeaseExpiresAt.Value.UtcTicks,
            loaded.RefreshLeaseExpiresAt!.Value.UtcTicks);
        Assert.AreEqual(record.RefreshLeaseOwner, loaded.RefreshLeaseOwner);
        Assert.AreEqual(record.RefreshFencingToken, loaded.RefreshFencingToken);
        Assert.IsNull(loaded.RefreshLeaseDispatchStartedAt);
    }

    [TestMethod]
    public async Task Refresh_lease_is_exclusive_and_fencing_rejects_stale_commit()
    {
        var connectionString = GetConnectionString();
        await using var services = CreateServices(connectionString);
        var factory = services.GetRequiredService<IDbContextFactory<AuthGatewayBffDbContext>>();
        await using (var db = await factory.CreateDbContextAsync())
        {
            await PostgreSqlTestDatabase.EnsureTablesCreatedInCurrentSchemaAsync(db);
        }

        var store = services.GetRequiredService<IBffSessionStore>();
        var now = DateTimeOffset.UtcNow;
        var record = CreateSession($"bff-lease-{Guid.NewGuid():N}", now);
        await store.StoreSessionAsync(record, CancellationToken.None);

        var firstLease = await store.TryAcquireRefreshLeaseAsync(
            record.HandleHash, "worker-a", now.AddMinutes(1), CancellationToken.None);
        Assert.IsNotNull(firstLease);

        var blockedLease = await store.TryAcquireRefreshLeaseAsync(
            record.HandleHash, "worker-b", now.AddMinutes(1), CancellationToken.None);
        Assert.IsNull(blockedLease);

        await store.ReleaseRefreshLeaseAsync(
            record.HandleHash, "worker-a", firstLease.Value, CancellationToken.None);

        var secondLease = await store.TryAcquireRefreshLeaseAsync(
            record.HandleHash, "worker-b", now.AddMinutes(1), CancellationToken.None);
        Assert.IsNotNull(secondLease);
        Assert.IsTrue(secondLease.Value > firstLease.Value);
        Assert.IsTrue(await store.MarkRefreshDispatchStartedAsync(
            record.HandleHash, "worker-b", secondLease.Value, CancellationToken.None));

        var staleCommit = await store.CommitRefreshAsync(
            record.HandleHash, "worker-a", firstLease.Value,
            RandomNumberGenerator.GetBytes(64), CancellationToken.None);
        Assert.IsFalse(staleCommit);

        var expectedPayload = RandomNumberGenerator.GetBytes(80);
        Assert.IsTrue(await store.CommitRefreshAsync(
            record.HandleHash, "worker-b", secondLease.Value,
            expectedPayload, CancellationToken.None));

        var loaded = await store.RetrieveSessionAsync(record.HandleHash, CancellationToken.None);
        Assert.IsNotNull(loaded);
        CollectionAssert.AreEqual(expectedPayload, loaded.ProtectedPayload);
        Assert.IsNull(loaded.RefreshLeaseOwner);
        Assert.IsNull(loaded.RefreshLeaseExpiresAt);
        Assert.IsNull(loaded.RefreshLeaseDispatchStartedAt);
    }

    [TestMethod]
    public async Task Renewal_rejects_revoked_and_expired_sessions()
    {
        var connectionString = GetConnectionString();
        await using var services = CreateServices(connectionString);
        var factory = services.GetRequiredService<IDbContextFactory<AuthGatewayBffDbContext>>();
        await using (var db = await factory.CreateDbContextAsync())
        {
            await PostgreSqlTestDatabase.EnsureTablesCreatedInCurrentSchemaAsync(db);
        }

        var store = services.GetRequiredService<IBffSessionStore>();
        var now = DateTimeOffset.UtcNow;
        var expired = CreateSession($"bff-expired-{Guid.NewGuid():N}", now);
        expired.IdleExpiresAt = now.AddMinutes(-1);
        var revoked = CreateSession($"bff-revoked-{Guid.NewGuid():N}", now);
        revoked.Revoked = true;

        await store.StoreSessionAsync(expired, CancellationToken.None);
        await store.StoreSessionAsync(revoked, CancellationToken.None);

        var payload = RandomNumberGenerator.GetBytes(64);
        Assert.IsFalse(await store.RenewSessionAsync(
            expired.HandleHash, payload, now, now.AddHours(1), CancellationToken.None));
        Assert.IsFalse(await store.RenewSessionAsync(
            revoked.HandleHash, payload, now, now.AddHours(1), CancellationToken.None));
    }

    [TestMethod]
    public async Task Backchannel_logout_is_atomic_idempotent_and_client_session_scoped()
    {
        var connectionString = GetConnectionString();
        await using var services = CreateServices(connectionString);
        var factory = services.GetRequiredService<IDbContextFactory<AuthGatewayBffDbContext>>();
        await using (var db = await factory.CreateDbContextAsync())
        {
            await PostgreSqlTestDatabase.EnsureTablesCreatedInCurrentSchemaAsync(db);
        }

        var store = services.GetRequiredService<IBffSessionStore>();
        var now = DateTimeOffset.UtcNow;
        var matching = CreateSession($"bff-logout-match-{Guid.NewGuid():N}", now);
        var otherClient = CreateSession($"bff-logout-client-{Guid.NewGuid():N}", now);
        otherClient.ClientId = "other-client";
        var otherSession = CreateSession($"bff-logout-session-{Guid.NewGuid():N}", now);
        otherSession.SessionId = "other-session";
        var otherSubject = CreateSession($"bff-logout-subject-{Guid.NewGuid():N}", now);
        otherSubject.Subject = "other-subject";

        foreach (var record in new[] { matching, otherClient, otherSession, otherSubject })
        {
            await store.StoreSessionAsync(record, CancellationToken.None);
        }

        var tokenId = $"logout-{Guid.NewGuid():N}";
        var replayExpiry = now.AddHours(1);
        Assert.IsTrue(await store.ProcessBackchannelLogoutAsync(
            matching.Issuer, matching.ClientId, tokenId, replayExpiry,
            matching.SessionId!, matching.Subject, CancellationToken.None));
        Assert.IsTrue(await store.ProcessBackchannelLogoutAsync(
            matching.Issuer, matching.ClientId, tokenId, replayExpiry,
            matching.SessionId!, matching.Subject, CancellationToken.None));

        Assert.IsTrue((await store.RetrieveSessionAsync(
            matching.HandleHash, CancellationToken.None))!.Revoked);
        Assert.IsFalse((await store.RetrieveSessionAsync(
            otherClient.HandleHash, CancellationToken.None))!.Revoked);
        Assert.IsFalse((await store.RetrieveSessionAsync(
            otherSession.HandleHash, CancellationToken.None))!.Revoked);
        Assert.IsFalse((await store.RetrieveSessionAsync(
            otherSubject.HandleHash, CancellationToken.None))!.Revoked);
    }

    [TestMethod]
    public async Task Account_link_transaction_is_consumed_once()
    {
        var connectionString = GetConnectionString();
        await using var services = CreateServices(connectionString);
        var factory = services.GetRequiredService<IDbContextFactory<AuthGatewayBffDbContext>>();
        await using (var db = await factory.CreateDbContextAsync())
        {
            await PostgreSqlTestDatabase.EnsureTablesCreatedInCurrentSchemaAsync(db);
        }

        var store = services.GetRequiredService<IBffSessionStore>();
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

    private static string GetConnectionString()
    {
        var connectionString =
            Environment.GetEnvironmentVariable("AUTHGATEWAY_POSTGRES_TEST_CONNECTION");
        Assert.IsFalse(string.IsNullOrWhiteSpace(connectionString),
            "AUTHGATEWAY_POSTGRES_TEST_CONNECTION must point to an isolated PostgreSQL test database.");
        return connectionString!;
    }

    private static BffSessionRecord CreateSession(string handleHash, DateTimeOffset now) => new()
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
    };

    private static ServiceProvider CreateServices(string connectionString)
    {
        var services = new ServiceCollection();
        services.AddSingleton(TimeProvider.System);
        services.AddAuthGatewayBffEntityFrameworkCore(
            options => options.UseNpgsql(connectionString));
        return services.BuildServiceProvider(validateScopes: true);
    }

    private static string FindRepositoryRoot()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "AuthGateway.slnx")))
        {
            directory = directory.Parent;
        }

        Assert.IsNotNull(directory, "Could not locate the Auth-Gateway repository root.");
        return directory!.FullName;
    }

    private sealed record LeaseResponse(long? FencingToken);
    private sealed record DataProtectionWorkerSettings(
        string KeyRingPath,
        string EncryptionCertificatePath,
        IReadOnlyList<string> DecryptionCertificatePaths,
        string CertificatePassword,
        string? Authority = null,
        string? ClientId = null,
        bool EnableRefreshProbe = false);

    private sealed class WorkerProcess : IAsyncDisposable
    {
        private readonly Process _process;
        private readonly ConcurrentQueue<string> _logs = new();
        private bool _disposed;

        private WorkerProcess(Process process, HttpClient client)
        {
            _process = process;
            Client = client;
        }

        public HttpClient Client { get; }
        public string Logs => string.Join(Environment.NewLine, _logs);

        public static async Task<WorkerProcess> StartAsync(
            string repositoryRoot,
            string workerPath,
            string connectionString,
            DataProtectionWorkerSettings? dataProtection = null)
        {
            var port = ReserveLoopbackPort();
            var address = new Uri($"http://127.0.0.1:{port}");
            var startInfo = new ProcessStartInfo
            {
                FileName = "dotnet",
                WorkingDirectory = repositoryRoot,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            startInfo.ArgumentList.Add(workerPath);
            startInfo.Environment["ASPNETCORE_URLS"] = address.ToString().TrimEnd('/');
            startInfo.Environment["AUTHGATEWAY_POSTGRES_TEST_CONNECTION"] = connectionString;
            startInfo.Environment["DOTNET_ENVIRONMENT"] = "Development";
            if (dataProtection is not null)
            {
                startInfo.Environment["AUTHGATEWAY_TEST_DP_KEY_RING_PATH"] = dataProtection.KeyRingPath;
                startInfo.Environment["AUTHGATEWAY_TEST_DP_ENCRYPTION_CERT_PATH"] =
                    dataProtection.EncryptionCertificatePath;
                startInfo.Environment["AUTHGATEWAY_TEST_DP_DECRYPTION_CERT_PATHS"] =
                    string.Join(Path.PathSeparator, dataProtection.DecryptionCertificatePaths);
                startInfo.Environment["AUTHGATEWAY_TEST_DP_CERTIFICATE_PASSWORD"] =
                    dataProtection.CertificatePassword;
                if (!string.IsNullOrWhiteSpace(dataProtection.Authority))
                {
                    startInfo.Environment["AUTHGATEWAY_TEST_ISSUER_AUTHORITY"] = dataProtection.Authority;
                }

                if (!string.IsNullOrWhiteSpace(dataProtection.ClientId))
                {
                    startInfo.Environment["AUTHGATEWAY_TEST_BFF_CLIENT_ID"] = dataProtection.ClientId;
                }

                if (dataProtection.EnableRefreshProbe)
                {
                    startInfo.Environment["AUTHGATEWAY_TEST_ENABLE_REFRESH_PROBE"] = "true";
                }
            }

            var process = Process.Start(startInfo)
                ?? throw new InvalidOperationException("Could not start the PostgreSQL worker process.");
            var client = new HttpClient(new HttpClientHandler { UseCookies = false })
            { BaseAddress = address, Timeout = TimeSpan.FromSeconds(5) };
            var worker = new WorkerProcess(process, client);
            process.OutputDataReceived += (_, eventArgs) =>
            {
                if (eventArgs.Data is not null)
                {
                    worker._logs.Enqueue(eventArgs.Data);
                }
            };
            process.ErrorDataReceived += (_, eventArgs) =>
            {
                if (eventArgs.Data is not null)
                {
                    worker._logs.Enqueue(eventArgs.Data);
                }
            };
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();

            try
            {
                using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
                while (!timeout.IsCancellationRequested)
                {
                    if (process.HasExited)
                    {
                        throw new InvalidOperationException(
                            $"PostgreSQL worker exited before becoming healthy (exit code {process.ExitCode}).");
                    }

                    try
                    {
                        using var response = await client.GetAsync("/health", timeout.Token);
                        if (response.IsSuccessStatusCode)
                        {
                            return worker;
                        }
                    }
                    catch (HttpRequestException)
                    {
                        // The process is still starting and has not bound its loopback port yet.
                    }

                    await Task.Delay(TimeSpan.FromMilliseconds(200), timeout.Token);
                }

                throw new TimeoutException("PostgreSQL worker did not become healthy within 30 seconds.");
            }
            catch
            {
                await worker.DisposeAsync();
                throw;
            }
        }

        public async ValueTask CrashAsync()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            if (!_process.HasExited)
            {
                _process.Kill(entireProcessTree: true);
            }

            await _process.WaitForExitAsync();
            Client.Dispose();
            _process.Dispose();
        }

        public async ValueTask DisposeAsync()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            Client.Dispose();

            if (!_process.HasExited)
            {
                _process.Kill(entireProcessTree: true);
            }

            await _process.WaitForExitAsync();
            _process.Dispose();
        }

        private static int ReserveLoopbackPort()
        {
            using var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            return ((IPEndPoint)listener.LocalEndpoint).Port;
        }
    }
}
