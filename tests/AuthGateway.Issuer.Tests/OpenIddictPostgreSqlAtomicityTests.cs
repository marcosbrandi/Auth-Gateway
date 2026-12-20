using AuthGateway.Domain;
using AuthGateway.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Npgsql;
using OpenIddict.Abstractions;

namespace AuthGateway.Issuer.Tests;

[TestClass]
public sealed class OpenIddictPostgreSqlAtomicityTests
{
    private const string ConnectionEnvironmentVariable = "AUTHGATEWAY_POSTGRES_TEST_CONNECTION";

    [TestMethod]
    public async Task Rollback_RevertsDomainAndOpenIddictTokenChangesTogether()
    {
        var database = await CreateDatabaseAsync();
        try
        {
            await using var services = CreateServices(database.ConnectionString);
            await EnsureCreatedAsync(services);

            var subject = "atomicity-rollback-" + Guid.NewGuid().ToString("N");
            string tokenId;
            await using (var scope = services.CreateAsyncScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AuthGatewayDbContext>();
                var tokens = scope.ServiceProvider.GetRequiredService<IOpenIddictTokenManager>();
                var account = new Account { Subject = subject, Status = AccountStatus.Active };
                db.Accounts.Add(account);
                await db.SaveChangesAsync();

                var token = await CreateTokenAsync(tokens, subject);
                tokenId = await tokens.GetIdAsync(token) ?? throw new AssertFailedException("Token ID was not created.");

                await using var transaction = await db.Database.BeginTransactionAsync();
                account.Status = AccountStatus.Suspended;
                await db.SaveChangesAsync();

                Assert.IsTrue(await tokens.TryRevokeAsync(token));
                await transaction.RollbackAsync();
            }

            // A fresh service provider bypasses any process-local OpenIddict entity cache.
            await using var verification = CreateServices(database.ConnectionString, disableEntityCaching: true);
            await using var verifyScope = verification.CreateAsyncScope();
            var verifyDb = verifyScope.ServiceProvider.GetRequiredService<AuthGatewayDbContext>();
            var verifyTokens = verifyScope.ServiceProvider.GetRequiredService<IOpenIddictTokenManager>();
            var persistedAccount = await verifyDb.Accounts.SingleAsync(a => a.Subject == subject);
            var persistedToken = await verifyTokens.FindByIdAsync(tokenId);

            Assert.AreEqual(AccountStatus.Active, persistedAccount.Status);
            Assert.IsNotNull(persistedToken);
            Assert.AreEqual(OpenIddictConstants.Statuses.Valid,
                await verifyTokens.GetStatusAsync(persistedToken));
        }
        finally
        {
            await DropDatabaseAsync(database);
        }
    }

    [TestMethod]
    public async Task Commit_PersistsDomainAndOpenIddictTokenChangesTogether()
    {
        var database = await CreateDatabaseAsync();
        try
        {
            await using var services = CreateServices(database.ConnectionString);
            await EnsureCreatedAsync(services);

            var subject = "atomicity-commit-" + Guid.NewGuid().ToString("N");
            string tokenId;
            await using (var scope = services.CreateAsyncScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AuthGatewayDbContext>();
                var tokens = scope.ServiceProvider.GetRequiredService<IOpenIddictTokenManager>();
                var account = new Account { Subject = subject, Status = AccountStatus.Active };
                db.Accounts.Add(account);
                await db.SaveChangesAsync();

                var token = await CreateTokenAsync(tokens, subject);
                tokenId = await tokens.GetIdAsync(token) ?? throw new AssertFailedException("Token ID was not created.");

                await using var transaction = await db.Database.BeginTransactionAsync();
                account.Status = AccountStatus.Suspended;
                await db.SaveChangesAsync();

                Assert.IsTrue(await tokens.TryRevokeAsync(token));
                await transaction.CommitAsync();
            }

            await using var verification = CreateServices(database.ConnectionString, disableEntityCaching: true);
            await using var verifyScope = verification.CreateAsyncScope();
            var verifyDb = verifyScope.ServiceProvider.GetRequiredService<AuthGatewayDbContext>();
            var verifyTokens = verifyScope.ServiceProvider.GetRequiredService<IOpenIddictTokenManager>();
            var persistedAccount = await verifyDb.Accounts.SingleAsync(a => a.Subject == subject);
            var persistedToken = await verifyTokens.FindByIdAsync(tokenId);

            Assert.AreEqual(AccountStatus.Suspended, persistedAccount.Status);
            Assert.IsNotNull(persistedToken);
            Assert.AreEqual(OpenIddictConstants.Statuses.Revoked,
                await verifyTokens.GetStatusAsync(persistedToken));
        }
        finally
        {
            await DropDatabaseAsync(database);
        }
    }

    [TestMethod]
    public async Task TryRevokeAsync_ReturnsFalseForAStaleConcurrentTokenUpdate()
    {
        var database = await CreateDatabaseAsync();
        try
        {
            await using var firstReplica = CreateServices(database.ConnectionString);
            await using var secondReplica = CreateServices(database.ConnectionString);
            await EnsureCreatedAsync(firstReplica);

            var subject = "atomicity-concurrency-" + Guid.NewGuid().ToString("N");
            string tokenId;
            await using (var scope = firstReplica.CreateAsyncScope())
            {
                var tokens = scope.ServiceProvider.GetRequiredService<IOpenIddictTokenManager>();
                var token = await CreateTokenAsync(tokens, subject);
                tokenId = await tokens.GetIdAsync(token) ?? throw new AssertFailedException("Token ID was not created.");
            }

            await using var firstScope = firstReplica.CreateAsyncScope();
            await using var secondScope = secondReplica.CreateAsyncScope();
            var firstTokens = firstScope.ServiceProvider.GetRequiredService<IOpenIddictTokenManager>();
            var secondTokens = secondScope.ServiceProvider.GetRequiredService<IOpenIddictTokenManager>();
            var firstCopy = await firstTokens.FindByIdAsync(tokenId);
            var staleCopy = await secondTokens.FindByIdAsync(tokenId);
            Assert.IsNotNull(firstCopy);
            Assert.IsNotNull(staleCopy);

            Assert.IsTrue(await firstTokens.TryRevokeAsync(firstCopy));
            Assert.IsFalse(await secondTokens.TryRevokeAsync(staleCopy),
                "A stale concurrent update must not be reported as a successful revocation.");

            await using var verification = CreateServices(database.ConnectionString, disableEntityCaching: true);
            await using var verifyScope = verification.CreateAsyncScope();
            var verifyTokens = verifyScope.ServiceProvider.GetRequiredService<IOpenIddictTokenManager>();
            var persistedToken = await verifyTokens.FindByIdAsync(tokenId);
            Assert.IsNotNull(persistedToken);
            Assert.AreEqual(OpenIddictConstants.Statuses.Revoked,
                await verifyTokens.GetStatusAsync(persistedToken));
        }
        finally
        {
            await DropDatabaseAsync(database);
        }
    }

    [TestMethod]
    public async Task SubjectEnumeration_SeesTokensCreatedByAnotherReplica()
    {
        var database = await CreateDatabaseAsync();
        try
        {
            await using var writer = CreateServices(database.ConnectionString);
            await using var cachedReplica = CreateServices(database.ConnectionString);
            await using var uncachedReplica = CreateServices(database.ConnectionString, disableEntityCaching: true);
            await EnsureCreatedAsync(writer);

            const string subject = "atomicity-cache-probe";
            await using (var scope = writer.CreateAsyncScope())
            {
                var tokens = scope.ServiceProvider.GetRequiredService<IOpenIddictTokenManager>();
                await CreateTokenAsync(tokens, subject);
            }

            Assert.AreEqual(1, await CountBySubjectAsync(cachedReplica, subject));

            await using (var scope = writer.CreateAsyncScope())
            {
                var tokens = scope.ServiceProvider.GetRequiredService<IOpenIddictTokenManager>();
                await CreateTokenAsync(tokens, subject);
            }

            Assert.AreEqual(2, await CountBySubjectAsync(cachedReplica, subject),
                "Subject enumeration must observe a token inserted by another replica.");
            Assert.AreEqual(2, await CountBySubjectAsync(uncachedReplica, subject),
                "Disabling entity caching must also observe the current subject token set.");
        }
        finally
        {
            await DropDatabaseAsync(database);
        }
    }

    [TestMethod]
    public async Task EntityCache_UsesReplicaLocalTokenInstancesAfterAnotherReplicaRevokes()
    {
        var database = await CreateDatabaseAsync();
        try
        {
            await using var writer = CreateServices(database.ConnectionString);
            await using var cachedReplica = CreateServices(database.ConnectionString);
            await using var uncachedReplica = CreateServices(database.ConnectionString, disableEntityCaching: true);
            await EnsureCreatedAsync(writer);

            var subject = "atomicity-stale-token-" + Guid.NewGuid().ToString("N");
            string tokenId;
            await using (var scope = writer.CreateAsyncScope())
            {
                var tokens = scope.ServiceProvider.GetRequiredService<IOpenIddictTokenManager>();
                var token = await CreateTokenAsync(tokens, subject);
                tokenId = await tokens.GetIdAsync(token) ?? throw new AssertFailedException("Token ID was not created.");
            }

            await using (var scope = cachedReplica.CreateAsyncScope())
            {
                var tokens = scope.ServiceProvider.GetRequiredService<IOpenIddictTokenManager>();
                var token = await tokens.FindByIdAsync(tokenId);
                Assert.IsNotNull(token);
                Assert.AreEqual(OpenIddictConstants.Statuses.Valid, await tokens.GetStatusAsync(token));
            }

            await using (var scope = writer.CreateAsyncScope())
            {
                var tokens = scope.ServiceProvider.GetRequiredService<IOpenIddictTokenManager>();
                var token = await tokens.FindByIdAsync(tokenId);
                Assert.IsNotNull(token);
                Assert.IsTrue(await tokens.TryRevokeAsync(token));
            }

            await using (var scope = cachedReplica.CreateAsyncScope())
            {
                var tokens = scope.ServiceProvider.GetRequiredService<IOpenIddictTokenManager>();
                var token = await tokens.FindByIdAsync(tokenId);
                Assert.IsNotNull(token);
                Assert.AreEqual(OpenIddictConstants.Statuses.Valid, await tokens.GetStatusAsync(token),
                    "This assertion characterizes whether another replica's update invalidates the local entity cache.");
            }

            await using (var scope = uncachedReplica.CreateAsyncScope())
            {
                var tokens = scope.ServiceProvider.GetRequiredService<IOpenIddictTokenManager>();
                var token = await tokens.FindByIdAsync(tokenId);
                Assert.IsNotNull(token);
                Assert.AreEqual(OpenIddictConstants.Statuses.Revoked, await tokens.GetStatusAsync(token));
            }
        }
        finally
        {
            await DropDatabaseAsync(database);
        }
    }

    private static async Task<object> CreateTokenAsync(
        IOpenIddictTokenManager tokens, string subject)
    {
        return await tokens.CreateAsync(new OpenIddictTokenDescriptor
        {
            CreationDate = DateTimeOffset.UtcNow,
            ExpirationDate = DateTimeOffset.UtcNow.AddMinutes(10),
            Payload = "test-payload",
            Status = OpenIddictConstants.Statuses.Valid,
            Subject = subject,
            Type = OpenIddictConstants.TokenTypeHints.AccessToken
        });
    }

    private static async Task<long> CountBySubjectAsync(IServiceProvider services, string subject)
    {
        await using var scope = services.CreateAsyncScope();
        var tokens = scope.ServiceProvider.GetRequiredService<IOpenIddictTokenManager>();
        long count = 0;
        await foreach (var _ in tokens.FindBySubjectAsync(subject))
        {
            count++;
        }
        return count;
    }

    private static ServiceProvider CreateServices(
        string connectionString, bool disableEntityCaching = false)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddMemoryCache();
        services.AddDbContext<AuthGatewayDbContext>(options =>
        {
            options.UseNpgsql(connectionString);
            options.UseOpenIddict();
        });
        services.AddOpenIddict()
            .AddCore(options =>
            {
                options.UseEntityFrameworkCore()
                    .UseDbContext<AuthGatewayDbContext>();
                if (disableEntityCaching)
                {
                    options.DisableEntityCaching();
                }
            });
        return services.BuildServiceProvider(validateScopes: true);
    }

    private static async Task EnsureCreatedAsync(IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AuthGatewayDbContext>();
        await db.Database.EnsureCreatedAsync();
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
            Database = "authgateway_issuer_atomicity_" + Guid.NewGuid().ToString("N")
        };
        var maintenance = new NpgsqlConnectionStringBuilder(database.ConnectionString)
        {
            Database = "postgres"
        };

        await using var connection = new NpgsqlConnection(maintenance.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand("CREATE DATABASE \"" + database.Database + "\"", connection);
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
