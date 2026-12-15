using System.Diagnostics;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using AuthGateway.Bff;
using AuthGateway.Bff.EntityFrameworkCore;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace AuthGateway.Bff.PostgreSql.Tests;

[TestClass]
public sealed class PostgreSqlCoordinatedBackupTests
{
    [TestMethod]
    public async Task Coordinated_database_and_key_ring_backup_restores_existing_bff_ticket()
    {
        var configuredConnection = Environment.GetEnvironmentVariable("AUTHGATEWAY_POSTGRES_TEST_CONNECTION");
        Assert.IsFalse(string.IsNullOrWhiteSpace(configuredConnection),
            "AUTHGATEWAY_POSTGRES_TEST_CONNECTION must point to an isolated PostgreSQL 17 test server.");

        var database = new NpgsqlConnectionStringBuilder(configuredConnection);
        Assert.IsTrue(database.Host is "localhost" or "127.0.0.1" or "::1",
            "The test expects PostgreSQL to be published on the local host so Docker can reach it.");

        // Never drop or recreate the database supplied by the test runner.
        // Each execution owns a fresh database with a unique, generated name.
        database.Database = "authgateway_backup_" + Guid.NewGuid().ToString("N");
        var root = Path.Combine(Path.GetTempPath(), "authgateway-coordinated-backup-" + Guid.NewGuid().ToString("N"));
        var keyRing = Path.Combine(root, "active-key-ring");
        var keyRingBackup = Path.Combine(root, "backup", "key-ring");
        var emptyKeyRing = Path.Combine(root, "empty-key-ring");
        var dumpPath = Path.Combine(root, "backup", "authgateway.dump");
        Directory.CreateDirectory(keyRing);
        Directory.CreateDirectory(Path.GetDirectoryName(dumpPath)!);

        using var certificate = CreateEncryptionCertificate();
        try
        {
            await CreateDatabaseAsync(database);
            string handle;
            using (var dataProtection = CreateDataProtectionServices(keyRing, certificate))
            {
                var protector = dataProtection.GetRequiredService<IDataProtectionProvider>()
                    .CreateProtector("AuthGateway.Bff.PostgreSql.CoordinatedBackup");
                var protectedTicket = protector.Protect("ticket-payload-before-disaster");
                handle = "coordinated-backup-" + Guid.NewGuid().ToString("N");

                await using var provider = CreateSessionServices(database.ConnectionString);
                var factory = provider.GetRequiredService<IDbContextFactory<AuthGatewayBffDbContext>>();
                await using (var db = await factory.CreateDbContextAsync())
                {
                    await db.Database.EnsureCreatedAsync();
                }

                var now = DateTimeOffset.UtcNow;
                await provider.GetRequiredService<IBffSessionStore>().StoreSessionAsync(
                    new BffSessionRecord
                    {
                        HandleHash = handle,
                        ClientId = "coordinated-backup-client",
                        Issuer = "https://issuer.integration.test",
                        Subject = "coordinated-backup-subject",
                        SessionId = "coordinated-backup-session",
                        LocalUserId = "coordinated-backup-user",
                        ProtectedPayload = Encoding.UTF8.GetBytes(protectedTicket),
                        CreatedAt = now,
                        LastUsedAt = now,
                        IdleExpiresAt = now.AddMinutes(30),
                        AbsoluteExpiresAt = now.AddHours(8),
                        Revoked = false,
                        RefreshLeaseOwner = null,
                        RefreshLeaseExpiresAt = null,
                        RefreshLeaseDispatchStartedAt = null,
                        RefreshFencingToken = 0
                    },
                    CancellationToken.None);
            }

            // Quiescence is explicit: all writers/providers are disposed before
            // the DB dump and key-ring copy form one recovery point.
            await RunPostgresToolAsync(database, Path.GetDirectoryName(dumpPath)!, "pg_dump",
                "--format=custom", "--no-owner", "--no-acl",
                "--file=/backup/authgateway.dump", "--dbname=" + database.Database);
            CopyDirectory(keyRing, keyRingBackup);

            // Disposed EF providers may leave physical connections in Npgsql's
            // pool. Clear them before DROP DATABASE WITH (FORCE), otherwise a
            // later operation can pick up a connector terminated by PostgreSQL.
            NpgsqlConnection.ClearAllPools();
            await DropDatabaseAsync(database);
            await CreateDatabaseAsync(database);
            Directory.Delete(keyRing, recursive: true);
            Directory.CreateDirectory(keyRing);

            await RunPostgresToolAsync(database, Path.GetDirectoryName(dumpPath)!, "pg_restore",
                "--exit-on-error", "--no-owner", "--no-acl",
                "--dbname=" + database.Database, "/backup/authgateway.dump");

            await using var restoredProvider = CreateSessionServices(database.ConnectionString);
            var restored = await restoredProvider.GetRequiredService<IBffSessionStore>()
                .RetrieveSessionAsync(handle, CancellationToken.None);
            Assert.IsNotNull(restored, "The BFF session row must be recovered from PostgreSQL.");

            // A database-only/partial restore must fail closed: the persisted
            // ticket is not accepted until its matching key ring is restored.
            Directory.CreateDirectory(emptyKeyRing);
            using (var missingKeys = CreateDataProtectionServices(emptyKeyRing, certificate))
            {
                var missingKeyProtector = missingKeys.GetRequiredService<IDataProtectionProvider>()
                    .CreateProtector("AuthGateway.Bff.PostgreSql.CoordinatedBackup");
                var failedClosed = false;
                try
                {
                    missingKeyProtector.Unprotect(Encoding.UTF8.GetString(restored!.ProtectedPayload));
                }
                catch (CryptographicException)
                {
                    failedClosed = true;
                }

                Assert.IsTrue(failedClosed,
                    "A database restored without its matching Data Protection key ring must not yield a usable ticket.");
            }

            Directory.Delete(keyRing, recursive: true);
            CopyDirectory(keyRingBackup, keyRing);
            using var restoredDataProtection = CreateDataProtectionServices(keyRing, certificate);
            var restoredProtector = restoredDataProtection.GetRequiredService<IDataProtectionProvider>()
                .CreateProtector("AuthGateway.Bff.PostgreSql.CoordinatedBackup");
            Assert.AreEqual("ticket-payload-before-disaster",
                restoredProtector.Unprotect(Encoding.UTF8.GetString(restored!.ProtectedPayload)));
        }
        finally
        {
            NpgsqlConnection.ClearAllPools();
            await DropDatabaseAsync(database);
            if (Directory.Exists(root))
            {
                Directory.Delete(root, recursive: true);
            }
        }
    }

    private static ServiceProvider CreateSessionServices(string connectionString)
    {
        var services = new ServiceCollection();
        services.AddSingleton(TimeProvider.System);
        services.AddAuthGatewayBffEntityFrameworkCore(options => options.UseNpgsql(connectionString));
        return services.BuildServiceProvider(validateScopes: true);
    }

    private static ServiceProvider CreateDataProtectionServices(string keyRingPath, X509Certificate2 certificate)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDataProtection()
            .SetApplicationName("AuthGateway.Bff.PostgreSql.CoordinatedBackup")
            .PersistKeysToFileSystem(new DirectoryInfo(keyRingPath))
            .ProtectKeysWithCertificate(certificate);
        return services.BuildServiceProvider(validateScopes: true);
    }

    private static X509Certificate2 CreateEncryptionCertificate()
    {
        using var rsa = RSA.Create(2048);
        var request = new CertificateRequest(
            "CN=AuthGateway BFF coordinated backup test",
            rsa,
            HashAlgorithmName.SHA256,
            RSASignaturePadding.Pkcs1);
        using var generated = request.CreateSelfSigned(
            DateTimeOffset.UtcNow.AddMinutes(-5), DateTimeOffset.UtcNow.AddDays(7));
        return X509CertificateLoader.LoadPkcs12(generated.Export(X509ContentType.Pfx), password: null);
    }

    private static async Task CreateDatabaseAsync(NpgsqlConnectionStringBuilder database)
    {
        var maintenance = new NpgsqlConnectionStringBuilder(database.ConnectionString) { Database = "postgres" };
        await using var connection = new NpgsqlConnection(maintenance.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand("CREATE DATABASE " + database.Database, connection);
        await command.ExecuteNonQueryAsync();
    }

    private static async Task DropDatabaseAsync(NpgsqlConnectionStringBuilder database)
    {
        var maintenance = new NpgsqlConnectionStringBuilder(database.ConnectionString) { Database = "postgres" };
        await using var connection = new NpgsqlConnection(maintenance.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            "DROP DATABASE IF EXISTS " + database.Database + " WITH (FORCE)", connection);
        await command.ExecuteNonQueryAsync();
    }

    private static async Task RunPostgresToolAsync(
        NpgsqlConnectionStringBuilder database,
        string backupDirectory,
        string tool,
        params string[] arguments)
    {
        var start = new ProcessStartInfo("docker")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        start.ArgumentList.Add("run");
        start.ArgumentList.Add("--rm");
        start.ArgumentList.Add("--add-host=host.docker.internal:host-gateway");
        start.ArgumentList.Add("--env");
        start.ArgumentList.Add("PGPASSWORD");
        start.Environment["PGPASSWORD"] = database.Password;
        start.ArgumentList.Add("--volume");
        start.ArgumentList.Add(Path.GetFullPath(backupDirectory) + ":/backup");
        start.ArgumentList.Add("postgres:17-alpine");
        start.ArgumentList.Add(tool);
        start.ArgumentList.Add("--host=host.docker.internal");
        start.ArgumentList.Add("--port=" + database.Port);
        start.ArgumentList.Add("--username=" + database.Username);
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        using var process = Process.Start(start)
            ?? throw new InvalidOperationException("Could not start Docker PostgreSQL client.");
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(2));
        try
        {
            await process.WaitForExitAsync(timeout.Token);
        }
        catch (OperationCanceledException)
        {
            process.Kill(entireProcessTree: true);
            throw new TimeoutException(tool + " did not finish within two minutes.");
        }

        var output = await stdout;
        var error = await stderr;
        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException(
                "Dockerized " + tool + " failed with exit code " + process.ExitCode + ". " + output + " " + error);
        }
    }

    private static void CopyDirectory(string source, string destination)
    {
        Directory.CreateDirectory(destination);
        foreach (var file in Directory.EnumerateFiles(source))
        {
            File.Copy(file, Path.Combine(destination, Path.GetFileName(file)), overwrite: true);
        }

        foreach (var child in Directory.EnumerateDirectories(source))
        {
            CopyDirectory(child, Path.Combine(destination, Path.GetFileName(child)));
        }
    }
}
