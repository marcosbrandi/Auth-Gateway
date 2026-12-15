using AuthGateway.Bff;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace AuthGateway.Bff.Tests;

[TestClass]
public sealed class BffReadinessTests
{
    private sealed class FixedHealthProbe(
        bool result,
        Exception? exception = null) : IBffSessionStoreHealthProbe
    {
        public Task<bool> CheckHealthAsync(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (exception is not null)
            {
                throw exception;
            }

            return Task.FromResult(result);
        }
    }

    [TestMethod]
    public async Task Readiness_check_reports_healthy_when_exactly_one_probe_is_healthy()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IBffSessionStoreHealthProbe>(new FixedHealthProbe(true));
        services.AddAuthGatewayBffReadinessChecks();
        await using var provider = services.BuildServiceProvider();

        var report = await provider.GetRequiredService<HealthCheckService>()
            .CheckHealthAsync(check => check.Tags.Contains("ready"));

        Assert.AreEqual(HealthStatus.Healthy, report.Status);
        Assert.IsTrue(report.Entries.ContainsKey("authgateway-bff-session-store"));
    }

    [TestMethod]
    public async Task Readiness_check_fails_closed_when_probe_is_missing_or_ambiguous()
    {
        var missingServices = new ServiceCollection();
        missingServices.AddLogging();
        missingServices.AddAuthGatewayBffReadinessChecks();
        await using var missingProvider = missingServices.BuildServiceProvider();

        var missingReport = await missingProvider.GetRequiredService<HealthCheckService>()
            .CheckHealthAsync();
        Assert.AreEqual(HealthStatus.Unhealthy, missingReport.Status);

        var duplicateServices = new ServiceCollection();
        duplicateServices.AddLogging();
        duplicateServices.AddSingleton<IBffSessionStoreHealthProbe>(new FixedHealthProbe(true));
        duplicateServices.AddSingleton<IBffSessionStoreHealthProbe>(new FixedHealthProbe(true));
        duplicateServices.AddAuthGatewayBffReadinessChecks();
        await using var duplicateProvider = duplicateServices.BuildServiceProvider();

        var duplicateReport = await duplicateProvider.GetRequiredService<HealthCheckService>()
            .CheckHealthAsync();
        Assert.AreEqual(HealthStatus.Unhealthy, duplicateReport.Status);
    }

    [TestMethod]
    public async Task Readiness_check_does_not_expose_provider_exception_details()
    {
        const string sensitiveConnectionDetail = "Host=db.internal;Password=do-not-disclose";
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IBffSessionStoreHealthProbe>(
            new FixedHealthProbe(false, new InvalidOperationException(sensitiveConnectionDetail)));
        services.AddAuthGatewayBffReadinessChecks();
        await using var provider = services.BuildServiceProvider();

        var report = await provider.GetRequiredService<HealthCheckService>()
            .CheckHealthAsync();

        Assert.AreEqual(HealthStatus.Unhealthy, report.Status);
        var entry = report.Entries["authgateway-bff-session-store"];
        Assert.IsNull(entry.Exception);
        Assert.IsFalse(entry.Description?.Contains("db.internal", StringComparison.Ordinal) == true);
        Assert.IsFalse(entry.Description?.Contains("do-not-disclose", StringComparison.Ordinal) == true);
    }
}
