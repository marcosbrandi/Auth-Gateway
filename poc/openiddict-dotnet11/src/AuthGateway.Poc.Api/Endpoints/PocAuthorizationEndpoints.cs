using System.Security.Claims;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.EntityFrameworkCore;
using AuthGateway.Poc.Api.Data;
using AuthGateway.Poc.Api.Persistence;
using OpenIddict.Abstractions;
using OpenIddict.Server.AspNetCore;
using Microsoft.IdentityModel.Tokens;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace AuthGateway.Poc.Api.Endpoints;

public static class PocAuthorizationEndpoints
{
    public static IEndpointRouteBuilder MapPocAuthorizationEndpoints(
        this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapMethods("/connect/authorize", ["GET", "POST"], async (
            HttpContext context,
            PocDbContext database,
            IConfiguration configuration) =>
        {
            var request = context.GetOpenIddictServerRequest()
                ?? throw new InvalidOperationException("The OpenID Connect request is unavailable.");

            var authentication = await context.AuthenticateAsync(
                CookieAuthenticationDefaults.AuthenticationScheme);

            if (!authentication.Succeeded || authentication.Principal is null)
            {
                return Results.Challenge(
                    new AuthenticationProperties
                    {
                        RedirectUri = string.Concat(context.Request.PathBase, context.Request.Path, context.Request.QueryString)
                    },
                    [CookieAuthenticationDefaults.AuthenticationScheme]);
            }

            var subject = authentication.Principal.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? throw new InvalidOperationException("The test identity has no stable subject.");

            var identity = new ClaimsIdentity(
                TokenValidationParameters.DefaultAuthenticationType,
                Claims.Name,
                Claims.Role);

            identity.SetClaim(Claims.Subject, subject);
            var sessionId = authentication.Principal.FindFirstValue("sid")
                ?? throw new InvalidOperationException("The OP session has no stable session identifier.");
            identity.AddClaim(new Claim("sid", sessionId)
                .SetDestinations(Destinations.IdentityToken));
            identity.AddClaim(new Claim(Claims.Name, "POC User")
                .SetDestinations(Destinations.IdentityToken));
            identity.SetScopes(request.GetScopes());

            var backchannelLogoutUri = configuration[$"BackchannelLogout:Clients:{request.ClientId}"];
            if (!string.IsNullOrWhiteSpace(backchannelLogoutUri) &&
                (!Uri.TryCreate(backchannelLogoutUri, UriKind.Absolute, out var parsedUri) ||
                 (parsedUri.Scheme != Uri.UriSchemeHttps && parsedUri.Scheme != Uri.UriSchemeHttp) ||
                 !string.IsNullOrEmpty(parsedUri.UserInfo)))
            {
                throw new InvalidOperationException(
                    "The configured back-channel logout URI must be an absolute HTTP(S) URI without user information.");
            }

            var existingAssociation = await database.OpClientSessions.FindAsync(sessionId, request.ClientId!);
            if (existingAssociation is null)
            {
                database.OpClientSessions.Add(new PocOpClientSessionRecord
                {
                    SessionId = sessionId,
                    ClientId = request.ClientId!,
                    Subject = subject,
                    BackchannelLogoutUri = backchannelLogoutUri,
                    CreatedAt = DateTimeOffset.UtcNow
                });
                await database.SaveChangesAsync();
            }
            else if (!string.Equals(existingAssociation.BackchannelLogoutUri, backchannelLogoutUri, StringComparison.Ordinal))
            {
                existingAssociation.BackchannelLogoutUri = backchannelLogoutUri;
                await database.SaveChangesAsync();
            }

            return Results.SignIn(
                new ClaimsPrincipal(identity),
                authenticationScheme: OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
        });

        endpoints.MapMethods("/connect/logout", ["GET", "POST"], async (
            HttpContext context,
            PocDbContext database,
            PocLogoutTokenFactory logoutTokenFactory) =>
        {
            // OpenIddict has already validated the end-session request, including
            // client ownership and the registered post-logout redirect URI.
            var authentication = await context.AuthenticateAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            var sessionId = authentication.Principal?.FindFirstValue("sid");
            if (!string.IsNullOrWhiteSpace(sessionId))
            {
                var session = await database.OpSessions.SingleOrDefaultAsync(item => item.SessionId == sessionId);
                if (session is not null && session.RevokedAt is null)
                {
                    var now = DateTimeOffset.UtcNow;
                    var associations = await database.OpClientSessions
                        .Where(item => item.SessionId == sessionId)
                        .ToListAsync();
                    foreach (var association in associations.Where(item =>
                        !string.IsNullOrWhiteSpace(item.BackchannelLogoutUri)))
                    {
                        var generated = logoutTokenFactory.Create(
                            association.ClientId,
                            association.Subject,
                            sessionId);
                        database.BackchannelLogoutOutbox.Add(new PocBackchannelLogoutOutboxRecord
                        {
                            Id = Guid.NewGuid(),
                            SessionId = sessionId,
                            ClientId = association.ClientId,
                            Endpoint = association.BackchannelLogoutUri!,
                            LogoutToken = generated.Token,
                            TokenId = generated.TokenId,
                            ExpiresAt = generated.ExpiresAt,
                            Status = PocBackchannelLogoutOutboxStates.Pending,
                            Attempts = 0,
                            NextAttemptAt = now,
                            CreatedAt = now
                        });
                    }

                    session.RevokedAt = now;
                    await database.SaveChangesAsync();
                }
            }

            await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return Results.SignOut(
                new AuthenticationProperties(),
                [OpenIddictServerAspNetCoreDefaults.AuthenticationScheme]);
        });

        endpoints.MapGet("/test/login", (HttpContext context, IAntiforgery antiforgery, string? returnUrl) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            context.Response.Headers.Pragma = "no-cache";
            context.Response.Headers.ContentSecurityPolicy =
                "default-src 'none'; form-action 'self' http://localhost:7001 http://localhost:7006; base-uri 'none'; frame-ancestors 'none'";
            context.Response.Headers["Referrer-Policy"] = "no-referrer";

            var tokens = antiforgery.GetAndStoreTokens(context);
            var encodedReturnUrl = HtmlEncoder.Default.Encode(returnUrl ?? "/");
            var encodedRequestToken = HtmlEncoder.Default.Encode(tokens.RequestToken ?? string.Empty);
            var html = $"""
                <!doctype html>
                <html lang="en">
                <head><meta charset="utf-8"><title>Auth-Gateway POC sign in</title></head>
                <body>
                  <h1>Auth-Gateway POC sign in</h1>
                  <form method="post" action="/test/login">
                    <input type="hidden" name="__RequestVerificationToken" value="{encodedRequestToken}">
                    <label>Username <input name="username" autocomplete="username" required></label>
                    <label>Password <input name="password" type="password" autocomplete="current-password" required></label>
                    <input type="hidden" name="returnUrl" value="{encodedReturnUrl}">
                    <button type="submit">Sign in</button>
                  </form>
                </body>
                </html>
                """;

            return Results.Content(html, "text/html", Encoding.UTF8);
        });

        endpoints.MapPost("/test/login", async (HttpContext context, IAntiforgery antiforgery, PocDbContext database) =>
        {
            try
            {
                await antiforgery.ValidateRequestAsync(context);
            }
            catch (AntiforgeryValidationException)
            {
                return Results.BadRequest();
            }

            var form = await context.Request.ReadFormAsync();
            var username = Encoding.UTF8.GetBytes(form["username"].ToString());
            var password = Encoding.UTF8.GetBytes(form["password"].ToString());
            var expectedUsername = Encoding.UTF8.GetBytes("poc-user");
            var expectedPassword = Encoding.UTF8.GetBytes("poc-password");

            var validUsername = username.Length == expectedUsername.Length &&
                System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(
                    username, expectedUsername);
            var validPassword = password.Length == expectedPassword.Length &&
                System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(
                    password, expectedPassword);

            if (!validUsername || !validPassword)
            {
                return Results.Unauthorized();
            }

            var identity = new ClaimsIdentity(
                CookieAuthenticationDefaults.AuthenticationScheme);
            identity.AddClaim(new Claim(ClaimTypes.NameIdentifier, "poc-user-1"));
            identity.AddClaim(new Claim(ClaimTypes.Name, "POC User"));
            var sessionId = Guid.NewGuid().ToString("N");
            identity.AddClaim(new Claim("sid", sessionId));
            database.OpSessions.Add(new PocOpSessionRecord
            {
                SessionId = sessionId,
                Subject = "poc-user-1",
                CreatedAt = DateTimeOffset.UtcNow
            });
            await database.SaveChangesAsync();

            await context.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(identity));

            var returnUrl = form["returnUrl"].ToString();
            if (!IsLocalReturnUrl(returnUrl))
            {
                returnUrl = "/";
            }

            return Results.Redirect(returnUrl);
        });

        return endpoints;
    }

    private static bool IsLocalReturnUrl(string? value) =>
        !string.IsNullOrWhiteSpace(value) &&
        value.StartsWith('/', StringComparison.Ordinal) &&
        !value.StartsWith("//", StringComparison.Ordinal) &&
        !value.StartsWith("/\\", StringComparison.Ordinal);
}
