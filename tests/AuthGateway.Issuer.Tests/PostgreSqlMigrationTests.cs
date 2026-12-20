using AuthGateway.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;

namespace AuthGateway.Issuer.Tests;

[TestClass]
public sealed class PostgreSqlMigrationTests
{
    private const string ConnectionEnvironmentVariable = "AUTHGATEWAY_POSTGRES_TEST_CONNECTION";
    private const string InitialMigration = "20261213114723_InitialCreate";

    [TestMethod]
    public async Task FreshDatabase_AppliesCompleteMigrationChain_AndCreatesExpectedIndex()
    {
        var database = await CreateDatabaseAsync();
        try
        {
            await using var db = CreateContext(database.ConnectionString);
            await db.Database.MigrateAsync();

            var applied = (await db.Database.GetAppliedMigrationsAsync()).ToArray();
            var known = db.Database.GetMigrations().ToArray();

            Assert.IsTrue(known.Length > 0);
            CollectionAssert.AreEqual(known, applied,
                "A fresh database must apply every migration in the current chain.");

            var connection = (NpgsqlConnection)db.Database.GetDbConnection();
            await db.Database.OpenConnectionAsync();

            Assert.IsTrue(await IndexExistsAsync(connection,
                "ix_external_identities_provider_issuer_subject"));
            Assert.IsFalse(await IndexExistsAsync(connection,
                "IX_external_identities_issuer_namespace_exact_subject"));
        }
        finally
        {
            await DropDatabaseAsync(database);
        }
    }

    [TestMethod]
    public async Task UpgradeFromInitialMigration_PreservesIdentityRows_AndAppliesProviderScopedUniqueness()
    {
        var database = await CreateDatabaseAsync();
        try
        {
            await using var db = CreateContext(database.ConnectionString);
            var migrator = db.GetService<IMigrator>();
            await migrator.MigrateAsync(InitialMigration);

            var accountId = Guid.NewGuid();
            var providerId = Guid.NewGuid();
            var identityId = Guid.NewGuid();
            var secondAccountId = Guid.NewGuid();
            var secondProviderId = Guid.NewGuid();
            var secondIdentityId = Guid.NewGuid();
            var now = DateTimeOffset.UtcNow;

            var connection = (NpgsqlConnection)db.Database.GetDbConnection();
            await db.Database.OpenConnectionAsync();

            await InsertAccountAsync(connection, accountId, "migration-account-one", now);
            await InsertProviderAsync(connection, providerId, "migration-provider-one", now);
            await InsertIdentityAsync(connection, identityId, accountId, providerId,
                "https://issuer.example", "same-subject", now);

            await migrator.MigrateAsync(null);

            Assert.IsTrue(await IndexExistsAsync(connection,
                "ix_external_identities_provider_issuer_subject"));
            Assert.IsFalse(await IndexExistsAsync(connection,
                "IX_external_identities_issuer_namespace_exact_subject"));

            await using (var preserved = new NpgsqlCommand(
                "SELECT count(*) FROM external_identities WHERE id = @id AND provider_id = @provider_id " +
                "AND issuer_namespace = @issuer AND exact_subject = @subject", connection))
            {
                preserved.Parameters.AddWithValue("id", identityId);
                preserved.Parameters.AddWithValue("provider_id", providerId);
                preserved.Parameters.AddWithValue("issuer", "https://issuer.example");
                preserved.Parameters.AddWithValue("subject", "same-subject");
                Assert.AreEqual(1L, (long)(await preserved.ExecuteScalarAsync())!);
            }

            await InsertAccountAsync(connection, secondAccountId, "migration-account-two", now);
            await InsertProviderAsync(connection, secondProviderId, "migration-provider-two", now);

            // The same issuer + subject is valid for a different provider instance.
            await InsertIdentityAsync(connection, secondIdentityId, secondAccountId, secondProviderId,
                "https://issuer.example", "same-subject", now);

            // The exact provider + issuer + subject tuple remains unique.
            var duplicateRejected = false;
            try
            {
                await InsertIdentityAsync(connection, Guid.NewGuid(), secondAccountId, secondProviderId,
                    "https://issuer.example", "same-subject", now);
            }
            catch (PostgresException exception) when (
                exception.SqlState == PostgresErrorCodes.UniqueViolation)
            {
                duplicateRejected = true;
            }

            Assert.IsTrue(duplicateRejected,
                "The same provider + issuer + subject tuple must remain unique.");

            var applied = (await db.Database.GetAppliedMigrationsAsync()).ToArray();
            var known = (await db.Database.GetMigrations()).ToArray();
            CollectionAssert.AreEqual(known, applied);
        }
        finally
        {
            await DropDatabaseAsync(database);
        }
    }

    private static AuthGatewayDbContext CreateContext(string connectionString)
    {
        var options = new DbContextOptionsBuilder<AuthGatewayDbContext>()
            .UseNpgsql(connectionString)
            .Options;
        return new AuthGatewayDbContext(options);
    }

    private static async Task<bool> IndexExistsAsync(NpgsqlConnection connection, string name)
    {
        await using var command = new NpgsqlCommand(
            "SELECT EXISTS (SELECT 1 FROM pg_indexes " +
            "WHERE schemaname = current_schema() AND tablename = 'external_identities' AND indexname = @name)",
            connection);
        command.Parameters.AddWithValue("name", name);
        return (bool)(await command.ExecuteScalarAsync())!;
    }

    private static async Task InsertAccountAsync(
        NpgsqlConnection connection, Guid id, string subject, DateTimeOffset now)
    {
        await using var command = new NpgsqlCommand(
            "INSERT INTO accounts (id, subject, status, suspended_at, closed_at, created_at, updated_at) " +
            "VALUES (@id, @subject, 0, NULL, NULL, @now, @now)", connection);
        command.Parameters.AddWithValue("id", id);
        command.Parameters.AddWithValue("subject", subject);
        command.Parameters.AddWithValue("now", now);
        await command.ExecuteNonQueryAsync();
    }

    private static async Task InsertProviderAsync(
        NpgsqlConnection connection, Guid id, string key, DateTimeOffset now)
    {
        await using var command = new NpgsqlCommand(
            "INSERT INTO providers (id, provider_key, issuer, protocol_type, state, encrypted_secret, created_at, updated_at) " +
            "VALUES (@id, @key, 'https://issuer.example', 'oidc', 0, NULL, @now, @now)", connection);
        command.Parameters.AddWithValue("id", id);
        command.Parameters.AddWithValue("key", key);
        command.Parameters.AddWithValue("now", now);
        await command.ExecuteNonQueryAsync();
    }

    private static async Task InsertIdentityAsync(
        NpgsqlConnection connection,
        Guid id,
        Guid accountId,
        Guid providerId,
        string issuer,
        string subject,
        DateTimeOffset now)
    {
        await using var command = new NpgsqlCommand(
            "INSERT INTO external_identities " +
            "(id, account_id, provider_id, issuer_namespace, exact_subject, state, linked_at, " +
            "unlinked_at, tombstone_expires_at, created_at, updated_at) " +
            "VALUES (@id, @account_id, @provider_id, @issuer, @subject, 0, @now, NULL, NULL, @now, @now)",
            connection);
        command.Parameters.AddWithValue("id", id);
        command.Parameters.AddWithValue("account_id", accountId);
        command.Parameters.AddWithValue("provider_id", providerId);
        command.Parameters.AddWithValue("issuer", issuer);
        command.Parameters.AddWithValue("subject", subject);
        command.Parameters.AddWithValue("now", now);
        await command.ExecuteNonQueryAsync();
    }

    private static async Task<NpgsqlConnectionStringBuilder> CreateDatabaseAsync()
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionEnvironmentVariable);
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            Assert.Inconclusive(
                $"{ConnectionEnvironmentVariable} must point to an isolated PostgreSQL test server.");
        }

        var database = new NpgsqlConnectionStringBuilder(connectionString)
        {
            Database = "authgateway_migrations_" + Guid.NewGuid().ToString("N")
        };
        var maintenance = new NpgsqlConnectionStringBuilder(database.ConnectionString)
        {
            Database = "postgres"
        };

        await using var connection = new NpgsqlConnection(maintenance.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            "CREATE DATABASE \"" + database.Database + "\"", connection);
        await command.ExecuteNonQueryAsync();
        return database;
    }

    private static async Task DropDatabaseAsync(NpgsqlConnectionStringBuilder database)
    {
        var maintenance = new NpgsqlConnectionStringBuilder(database.ConnectionString)
        {
            Database = "postgres"
        };
        await using var connection = new NpgsqlConnection(maintenance.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            "DROP DATABASE IF EXISTS \"" + database.Database + "\" WITH (FORCE)", connection);
        await command.ExecuteNonQueryAsync();
    }
}
