using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace AuthGateway.Poc.Api.Endpoints;

public static class PocSessionDiagnostics
{
    public static IEndpointRouteBuilder MapPocSessionDiagnostics(
        this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/test/session", async (HttpContext context) =>
        {
            var authentication = await context.AuthenticateAsync(
                CookieAuthenticationDefaults.AuthenticationScheme);
            var sessionId = authentication.Principal?.FindFirst("sid")?.Value;

            if (!authentication.Succeeded || string.IsNullOrWhiteSpace(sessionId))
            {
                return Results.Unauthorized();
            }

            return Results.Ok(new
            {
                authenticated = true,
                sessionId
            });
        });

        return endpoints;
    }
}
