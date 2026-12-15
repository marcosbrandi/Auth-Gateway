using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Net.Sockets;
using AuthGateway.Bff;
using AuthGateway.Bff.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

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
            await db.Database.EnsureCreatedAsync();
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
    public async Task Two_os_processes_share_postgresql_sessions_leases_and_logout_state_across_restart()
    {
        var connectionString = GetConnectionString();
        await using var schemaServices = CreateServices(connectionString);
        var factory = schemaServices.GetRequiredService<IDbContextFactory<AuthGatewayBffDbContext>>();
        await using (var db = await factory.CreateDbContextAsync())
        {
            await db.Database.EnsureCreatedAsync();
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

    private sealed class WorkerProcess : IAsyncDisposable
    {
        private readonly Process _process;
        private bool _disposed;

        private WorkerProcess(Process process, HttpClient client)
        {
            _process = process;
            Client = client;
        }

        public HttpClient Client { get; }

        public static async Task<WorkerProcess> StartAsync(
            string repositoryRoot, string workerPath, string connectionString)
        {
            var port = ReserveLoopbackPort();
            var address = new Uri($"http://127.0.0.1:{port}");
            var startInfo = new ProcessStartInfo
            {
                FileName = "dotnet",
                WorkingDirectory = repositoryRoot,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            startInfo.ArgumentList.Add(workerPath);
            startInfo.Environment["ASPNETCORE_URLS"] = address.ToString().TrimEnd('/');
            startInfo.Environment["AUTHGATEWAY_POSTGRES_TEST_CONNECTION"] = connectionString;
            startInfo.Environment["DOTNET_ENVIRONMENT"] = "Development";

            var process = Process.Start(startInfo)
                ?? throw new InvalidOperationException("Could not start the PostgreSQL worker process.");
            var client = new HttpClient { BaseAddress = address, Timeout = TimeSpan.FromSeconds(5) };
            var worker = new WorkerProcess(process, client);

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
