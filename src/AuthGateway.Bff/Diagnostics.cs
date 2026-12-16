using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace AuthGateway.Bff;

/// <summary>
/// Low-cardinality diagnostics for BFF consumers. Activities and metrics
/// intentionally carry no user, session, token, cookie, issuer or client tags.
/// </summary>
public static class AuthGatewayBffDiagnostics
{
    /// <summary>ActivitySource name for consumer OpenTelemetry configuration.</summary>
    public const string ActivitySourceName = "AuthGateway.Bff";

    /// <summary>Meter name for consumer OpenTelemetry configuration.</summary>
    public const string MeterName = "AuthGateway.Bff";

    private static readonly ActivitySource Source = new(ActivitySourceName);
    private static readonly Meter DiagnosticsMeter = new(MeterName);

    internal static ActivitySource ActivitySource => Source;

    internal static Counter<long> AccessTokenRequests { get; } =
        DiagnosticsMeter.CreateCounter<long>(
            "authgateway.bff.access_token.requests",
            unit: "{request}",
            description: "Number of BFF server-side access-token retrieval requests.");
}
