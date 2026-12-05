using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

internal static class PocHealthEndpoints
{
    public static IEndpointRouteBuilder MapPocHealthEndpoints(
        this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/health/live", () => Results.Ok(new
        {
            status = "Healthy",
            application = "AuthGateway.Poc.Api"
        }));

        return endpoints;
    }
}
