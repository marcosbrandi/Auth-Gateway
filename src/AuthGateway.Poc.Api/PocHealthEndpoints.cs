using AuthGateway.Poc.Api.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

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

        endpoints.MapGet("/health/ready", async (
            PocDbContext database,
            CancellationToken cancellationToken) =>
        {
            var canConnect = await database.Database.CanConnectAsync(cancellationToken);
            return canConnect
                ? Results.Ok(new { status = "Healthy", database = "Available" })
                : Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
        });

        return endpoints;
    }
}
