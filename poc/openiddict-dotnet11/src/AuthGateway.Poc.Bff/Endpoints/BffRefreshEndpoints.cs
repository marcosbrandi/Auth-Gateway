using AuthGateway.Poc.Bff;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace AuthGateway.Poc.Bff.Endpoints;

public static class BffRefreshEndpoints
{
    public static IEndpointRouteBuilder MapBffRefreshEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/bff/refresh", async (
            HttpContext context,
            IAntiforgery antiforgery,
            BffRefreshService refreshService) =>
        {
            try
            {
                await antiforgery.ValidateRequestAsync(context);
            }
            catch (AntiforgeryValidationException)
            {
                return Results.BadRequest();
            }

            var authentication = await context.AuthenticateAsync(
                CookieAuthenticationDefaults.AuthenticationScheme);
            if (!authentication.Succeeded || authentication.Ticket is null)
                return Results.Unauthorized();

            var result = await refreshService.RefreshAsync(
                authentication.Ticket,
                context.RequestAborted);

            return result.Outcome switch
            {
                BffRefreshOutcome.Succeeded => Results.NoContent(),
                BffRefreshOutcome.Busy => Results.Conflict(),
                BffRefreshOutcome.NotConfigured => Results.StatusCode(StatusCodes.Status404NotFound),
                BffRefreshOutcome.Rejected or BffRefreshOutcome.ReauthenticationRequired => Results.Unauthorized(),
                _ => Results.StatusCode(StatusCodes.Status503ServiceUnavailable)
            };
        }).RequireAuthorization();

        return endpoints;
    }
}
