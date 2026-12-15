using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace AuthGateway.Bff;

/// <summary>
/// Readiness check for the consumer-owned BFF session persistence.
/// It intentionally emits only a generic status and never exposes exceptions,
/// connection strings, session identifiers or protected ticket data.
/// </summary>
public sealed class BffSessionStoreHealthCheck(
    IEnumerable<IBffSessionStoreHealthProbe> probes) : IHealthCheck
{
    private const string HealthyDescription = "BFF session persistence is reachable.";
    private const string UnhealthyDescription = "BFF session persistence is unavailable or misconfigured.";

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        var registeredProbes = probes.Take(2).ToArray();
        if (registeredProbes.Length != 1)
        {
            return HealthCheckResult.Unhealthy(UnhealthyDescription);
        }

        try
        {
            return await registeredProbes[0].CheckHealthAsync(cancellationToken)
                ? HealthCheckResult.Healthy(HealthyDescription)
                : HealthCheckResult.Unhealthy(UnhealthyDescription);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception)
        {
            // Do not attach the exception: provider exceptions may disclose
            // connection details, server names or schema information.
            return HealthCheckResult.Unhealthy(UnhealthyDescription);
        }
    }
}

public static class AuthGatewayBffHealthCheckExtensions
{
    /// <summary>
    /// Registers an opt-in readiness check tagged "ready". The consumer
    /// chooses whether and where to map a health endpoint.
    /// </summary>
    public static IHealthChecksBuilder AddAuthGatewayBffReadinessChecks(
        this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        return services.AddHealthChecks()
            .AddCheck<BffSessionStoreHealthCheck>(
                "authgateway-bff-session-store",
                failureStatus: HealthStatus.Unhealthy,
                tags: ["ready"]);
    }
}
