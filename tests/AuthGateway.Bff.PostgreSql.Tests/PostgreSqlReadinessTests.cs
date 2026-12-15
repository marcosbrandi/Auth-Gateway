using AuthGateway.Bff;
using AuthGateway.Bff.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Npgsql;

namespace AuthGateway.Bff.PostgreSql.Tests;

[TestClass]
public sealed class PostgreSqlReadinessTests
{
    [TestMethod]
    public async Task Readiness_is_healthy_for_an_empty_session_table_and_unhealthy_when_the_table_is_missing()
    {
        var baseConnectionString = Environment.GetEnvironmentVariable(
            "AUTHGATEWAY_POSTGRES_TEST_CONNECTION");
        Assert.IsFalse(string.IsNullOrWhiteSpace(baseConnectionString),
            "AUTHGATEWAY_POSTGRES_TEST_CONNECTION must point to an isolated PostgreSQL test database.");

        var schema = "bff_health_" + Guid.NewGuid().ToString("N");
        var connection = new NpgsqlConnectionStringBuilder(baseConnectionString)
        {
            SearchPath = schema,
            ApplicationName = "bff-readiness-" + Guid.NewGuid().ToString("N")
        };

        await using (var admin = new NpgsqlConnection(baseConnectionString))
        {
            await admin.OpenAsync();
            await using var createSchema = new NpgsqlCommand(
                $"CREATE SCHEMA \"{schema}\"", admin);
            await createSchema.ExecuteNonQueryAsync();
        }

        try
        {
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddAuthGatewayBffEntityFrameworkCore(
                options => options.UseNpgsql(connection.ConnectionString));
            services.AddAuthGatewayBffReadinessChecks();

            await using (var provider = services.BuildServiceProvider(validateScopes: true))
            {
                var factory = provider.GetRequiredService<IDbContextFactory<AuthGatewayBffDbContext>>();
                await using (var db = await factory.CreateDbContextAsync())
                {
                    await db.Database.OpenConnectionAsync();
                    await db.GetService<IRelationalDatabaseCreator>().CreateTablesAsync();
                    Assert.AreEqual(0, await db.Sessions.CountAsync(),
                        "The isolated readiness schema must start with an empty session table.");
                }

                var healthChecks = provider.GetRequiredService<HealthCheckService>();
                var ready = await healthChecks.CheckHealthAsync(
                    registration => registration.Tags.Contains("ready"));
                Assert.AreEqual(HealthStatus.Healthy, ready.Status);
                Assert.AreEqual(
                    "BFF session persistence is reachable.",
                    ready.Entries["authgateway-bff-session-store"].Description);

                await using (var db = await factory.CreateDbContextAsync())
                {
                    await db.Database.ExecuteSqlRawAsync("DROP TABLE bff_sessions");
                }

                var missingTable = await healthChecks.CheckHealthAsync(
                    registration => registration.Tags.Contains("ready"));
                Assert.AreEqual(HealthStatus.Unhealthy, missingTable.Status);
                Assert.AreEqual(
                    "BFF session persistence is unavailable or misconfigured.",
                    missingTable.Entries["authgateway-bff-session-store"].Description);
                Assert.IsNull(missingTable.Entries["authgateway-bff-session-store"].Exception,
                    "Provider exceptions must not be exposed by the readiness result.");
            }
        }
        finally
        {
            NpgsqlConnection.ClearAllPools();
            await using var admin = new NpgsqlConnection(baseConnectionString);
            await admin.OpenAsync();
            await using var dropSchema = new NpgsqlCommand(
                $"DROP SCHEMA IF EXISTS \"{schema}\" CASCADE", admin);
            await dropSchema.ExecuteNonQueryAsync();
        }
    }
}
