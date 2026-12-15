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
    public async Task Coordinated_database_and_data_protection_backup_restores_existing_bff_ticket()
    {
        var connectionString = Environment.GetEnvironmentVariable("AUTHGATEWAY_POSTGRES_TEST_CONNECTION");
        Assert.IsFalse(string.IsNullOrWhiteSpace(connectionString),
            "AUTHGATEWAY_POSTGRES_TEST_CONNECTION must point to an isolated PostgreSQL 17 test database.");

        var database = new NpgsqlConnectionStringBuilder(connectionString);
        Assert.IsTrue(
            database.Host is "localhost" or "127.0.0.1" or "::1",
            "The backup integration test expects PostgreSQL to be published on the local host so Docker can reach it.");
        Assert.IsTrue(database.Port > 0);
        Assert.IsFalse(string.IsNullOrWhiteSpace(database.Database));
        Assert.IsFalse(string.IsNullOrWhiteSpace(database.Username));

        var root = Path.Combine(Path.GetTempPath(), $"authgateway-coordinated-backup-{Guid.NewGuid():N}");
        var keyRing = Path.Combine(root, "active-key-ring");
        var keyRingBackup = Path.Combine(root, "backup", "key-ring");
        var dumpPath = Path.Combine(root, "backup", "authgateway.dump");
        Directory.CreateDirectory(root);
        Directory.CreateDirectory(keyRing);
        Directory.CreateDirectory(Path.GetDirectoryName(dumpPath)!);

        using var certificate = CreateEncryptionCertificate();
        try
        {
            var services = CreateDataProtectionServices(keyRing, certificate);
            string protectedTicket;
            var handle = $"coordinated-backup-{Guid.NewGuid():N}";
            try
            {
                var protector = services.GetRequiredService<IDataProtectionProvider>()
                    .CreateProtector("AuthGateway.Bff.PostgreSql.CoordinatedBackup");
                protectedTicket = protector.Protect("ticket-payload-before-disaster");

                await using var provider = CreateSessionServices(connectionString!);
                var factory = provider.GetRequiredService<IDbContextFactory<AuthGatewayBffDbContext>>();
                await using (var db = await factory.CreateDbContextAsync())
                {
                    await db.Database.EnsureCreatedAsync();
                }

                var now = DateTimeOffset.UtcNow;
                var store = provider.GetRequiredService<IBffSessionStore>();
                await store.StoreSessionAsync(new BffSessionRecord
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
                    RefreshFencingToken = 0
                }, CancellationToken.None);
            }
            finally
            {
                await services.DisposeAsync();
            }

            // The test has quiesced all writers before taking both halves of the
            // recovery point: a PostgreSQL custom-format dump and the DP key ring.
            await RunPostgresToolAsync(database, "pg_dump",
                "--format=custom",
                "--no-owner",
                "--no-acl",
                "--file=/backup/authgateway.dump");
            CopyDirectory(keyRing, keyRingBackup);

            // Simulate loss of both the database and the live key ring.
            await RecreateDatabaseAsync(database);
            Directory.Delete(keyRing, recursive: true);
            Directory.CreateDirectory(keyRing);

            // Restore both artifacts from the same recovery point before
            // allowing a BFF worker to read any persisted ticket.
            await RunPostgresToolAsync(database, "pg_restore",
                "--exit-on-error",
                "--no-owner",
                "--no-acl",
                "--dbname=" + database.Database,
                "/backup/authgateway.dump");
            Directory.Delete(keyRing, recursive: true);
            CopyDirectory(keyRingBackup, keyRing);

            await using var restoredServices = CreateSessionServices(connectionString!);
            var restoredStore = restoredServices.GetRequiredService<IBffSessionStore>();
            var restored = await restoredStore.RetrieveSessionAsync(handle, CancellationToken.None);
            Assert.IsNotNull(restored, "The BFF session row must be recovered from the PostgreSQL backup.");
            Assert.AreEqual("coordinated-backup-subject", restored.Subject);

            using var restoredDataProtection = CreateDataProtectionServices(keyRing, certificate);
            var restoredProtector = restoredDataProtection.GetRequiredService<IDataProtectionProvider>()
                .CreateProtector("AuthGateway.Bff.PostgreSql.CoordinatedBackup");
            var restoredTicket = Encoding.UTF8.GetString(restored.ProtectedPayload);
            Assert.AreEqual(
                "ticket-payload-before-disaster",
                restoredProtector.Unprotect(restoredTicket),
                "The restored database ticket must remain decryptable with the key ring from the same backup point.");
        }
        finally
        {
            try
            {
                await RecreateDatabaseAsync(database);
            }
            catch
            {
                // Preserve the original assertion/process failure; the test
                // database is isolated and the CI service is discarded per run.
            }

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
            DateTimeOffset.UtcNow.AddMinutes(-5),
            DateTimeOffset.UtcNow.AddDays(7));
        return X509CertificateLoader.LoadPkcs12(
            generated.Export(X509ContentType.Pfx),
            password: null);
    }

    private static async Task RecreateDatabaseAsync(NpgsqlConnectionStringBuilder database)
    {
        var maintenance = new NpgsqlConnectionStringBuilder(database.ConnectionString)
        {
            Database = "postgres"
        };
        await using var connection = new NpgsqlConnection(maintenance.ConnectionString);
        await connection.OpenAsync();
        var quotedDatabase = NpgsqlCommandBuilder.QuoteIdentifier(database.Database);
        await using (var drop = new NpgsqlCommand($"DROP DATABASE IF EXISTS {quotedDatabase} WITH (FORCE)", connection))
        {
            await drop.ExecuteNonQueryAsync();
        }

        await using var create = new NpgsqlCommand($"CREATE DATABASE {quotedDatabase}", connection);
        await create.ExecuteNonQueryAsync();
    }

    private static async Task RunPostgresToolAsync(
        NpgsqlConnectionStringBuilder database,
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
        start.ArgumentList.Add($"{Path.GetFullPath(Path.GetTempPath())}:/host-temp");
        // Use the dedicated test directory mounted at /backup. The caller's
        // dump path is fixed under the unique temporary directory.
        var backupDirectory = Directory.GetDirectories(Path.GetTempPath(), "authgateway-coordinated-backup-*")
            .OrderByDescending(Directory.GetLastWriteTimeUtc)
            .FirstOrDefault()
            ?? throw new DirectoryNotFoundException("The coordinated backup directory was not found.");
        start.ArgumentList[start.ArgumentList.Count - 1] = $"{backupDirectory}:/backup";
        start.ArgumentList.Add("postgres:17-alpine");
        start.ArgumentList.Add(tool);
        start.ArgumentList.Add("--host=host.docker.internal");
        start.ArgumentList.Add($"--port={database.Port}");
        start.ArgumentList.Add($"--username={database.Username}");
        if (tool == "pg_dump")
        {
            start.ArgumentList.Add($"--dbname={database.Database}");
        }

        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        using var process = Process.Start(start)
            ?? throw new InvalidOperationException($"Could not start Docker to run {tool}.");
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
            throw new TimeoutException($"{tool} did not finish within two minutes.");
        }

        var output = await stdout;
        var error = await stderr;
        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException(
                $"Dockerized {tool} failed with exit code {process.ExitCode}. Output: {output} {error}");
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
