using AuthGateway.Bff;
using AuthGateway.Bff.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Npgsql;

namespace AuthGateway.Bff.PostgreSql.Tests;

[TestClass]
public sealed class PostgreSqlReadinessHealthCheckTests
{
    private static string ConnectionString =>
        Environment.GetEnvironmentVariable("AUTHGATEWAY_POSTGRES_TEST_CONNECTION")
        ?? throw new InvalidOperationException(
            "AUTHGATEWAY_POSTGRES_TEST_CONNECTION must point to an isolated PostgreSQL test database.");

    [TestMethod]
    public async Task Readiness_check_verifies_postgres_connectivity_and_session_table()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddAuthGatewayBffEntityFrameworkCore(
            options => options.UseNpgsql(ConnectionString));
        services.AddAuthGatewayBffReadinessChecks();
        await using var provider = services.BuildServiceProvider(validateScopes: true);

        var factory = provider.GetRequiredService<IDbContextFactory<AuthGatewayBffDbContext>>();
        await using (var db = await factory.CreateDbContextAsync())
        {
            await db.Database.EnsureCreatedAsync();
            Assert.IsTrue(await db.Database.CanConnectAsync(),
                "The PostgreSQL readiness fixture must be reachable.");
            _ = await db.Sessions.AsNoTracking()
                .Select(session => session.HandleHash)
                .Take(1)
                .AnyAsync();
        }

        var report = await provider.GetRequiredService<HealthCheckService>()
            .CheckHealthAsync(check => check.Tags.Contains("ready"));

        Assert.AreEqual(HealthStatus.Healthy, report.Status);
        Assert.AreEqual(
            "BFF session persistence is reachable.",
            report.Entries["authgateway-bff-session-store"].Description);
    }

    [TestMethod]
    public async Task Readiness_check_returns_generic_unhealthy_result_when_postgres_is_unavailable()
    {
        var unavailable = new NpgsqlConnectionStringBuilder(ConnectionString)
        {
            Host = "127.0.0.1",
            Port = 1,
            Timeout = 1,
            CommandTimeout = 1
        }.ConnectionString;

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddAuthGatewayBffEntityFrameworkCore(
            options => options.UseNpgsql(unavailable));
        services.AddAuthGatewayBffReadinessChecks();
        await using var provider = services.BuildServiceProvider(validateScopes: true);

        var report = await provider.GetRequiredService<HealthCheckService>()
            .CheckHealthAsync();

        Assert.AreEqual(HealthStatus.Unhealthy, report.Status);
        var entry = report.Entries["authgateway-bff-session-store"];
        Assert.IsNull(entry.Exception);
        Assert.AreEqual(
            "BFF session persistence is unavailable or misconfigured.",
            entry.Description);
        Assert.IsFalse(entry.Description!.Contains("127.0.0.1", StringComparison.Ordinal));
    }
}
