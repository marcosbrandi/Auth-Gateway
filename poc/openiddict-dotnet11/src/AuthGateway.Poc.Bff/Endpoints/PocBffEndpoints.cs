using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Antiforgery;

namespace AuthGateway.Poc.Bff.Endpoints;

public static class PocBffEndpoints
{
    public static IEndpointRouteBuilder MapPocBffEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/bff/login", (string? returnUrl) =>
            Results.Challenge(
                new AuthenticationProperties
                {
                    RedirectUri = IsLocalReturnUrl(returnUrl) ? returnUrl! : "/bff/session"
                },
                [OpenIdConnectDefaults.AuthenticationScheme]));

        endpoints.MapGet("/bff/browser/session", (HttpContext context) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            var authenticated = context.User.Identity?.IsAuthenticated == true;
            return Results.Json(new
            {
                authenticated,
                displayName = authenticated
                    ? context.User.FindFirst("name")?.Value ?? "Authenticated user"
                    : null
            });
        });

        endpoints.MapGet("/bff/session", async (HttpContext context) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            var accessToken = await context.GetTokenAsync("access_token");
            return Results.Json(new
            {
                authenticated = context.User.Identity?.IsAuthenticated == true,
                hasServerSideAccessToken = !string.IsNullOrWhiteSpace(accessToken),
                claims = context.User.Claims.Select(claim => new
                {
                    type = claim.Type,
                    value = claim.Value
                })
            });
        }).RequireAuthorization();

        endpoints.MapGet("/bff/csrf", (HttpContext context, IAntiforgery antiforgery) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            var tokens = antiforgery.GetAndStoreTokens(context);
            return Results.Json(new { requestToken = tokens.RequestToken });
        }).RequireAuthorization();

        endpoints.MapPost("/bff/logout", async (
            HttpContext context,
            IAntiforgery antiforgery) =>
        {
            try
            {
                await antiforgery.ValidateRequestAsync(context);
            }
            catch (AntiforgeryValidationException)
            {
                return Results.BadRequest();
            }

            await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return Results.NoContent();
        }).RequireAuthorization();

        endpoints.MapPost("/bff/logout/oidc", async (
            HttpContext context,
            IAntiforgery antiforgery) =>
        {
            try
            {
                await antiforgery.ValidateRequestAsync(context);
            }
            catch (AntiforgeryValidationException)
            {
                return Results.BadRequest();
            }

            // Preserve only the previously validated ID Token as the logout hint.
            // The local session is revoked before redirecting to the OP.
            var idToken = await context.GetTokenAsync("id_token");
            var properties = new AuthenticationProperties { RedirectUri = "/" };
            if (!string.IsNullOrWhiteSpace(idToken))
            {
                properties.StoreTokens(
                [
                    new AuthenticationToken
                    {
                        Name = "id_token",
                        Value = idToken
                    }
                ]);
            }

            await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return Results.SignOut(
                properties,
                [OpenIdConnectDefaults.AuthenticationScheme]);
        }).RequireAuthorization();

        return endpoints;
    }

    private static bool IsLocalReturnUrl(string? value) =>
        !string.IsNullOrWhiteSpace(value) &&
        value.StartsWith('/', StringComparison.Ordinal) &&
        !value.StartsWith("//", StringComparison.Ordinal) &&
        !value.StartsWith("/\\", StringComparison.Ordinal);
}
