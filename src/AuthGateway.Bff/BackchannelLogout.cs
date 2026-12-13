using System.Text.Json;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

namespace AuthGateway.Bff;

/// <summary>
/// Back-Channel Logout receiver (item 9E/9F): validates the Logout Token
/// against the issuer discovery/JWKS (issuer, audience = this client,
/// lifetime, asymmetric signature), requires the backchannel-logout event
/// and sid or sub, rejects nonce, records jti for replay, then revokes the
/// matching durable sessions. Central revocation proceeds even if this
/// consumer is down; delivery/retry is the issuer's outbox (next slice).
/// </summary>
internal static class BackchannelLogout
{
    private const string EventUri = "http://schemas.openid.net/event/backchannel-logout";

    public static async Task<IResult> HandleAsync(
        HttpContext context,
        IBffSessionStore store,
        AuthGatewayBffOptions options,
        IOptionsMonitor<OpenIdConnectOptions> oidcOptions,
        TimeProvider timeProvider)
    {
        context.Response.Headers.CacheControl = "no-store";
        if (!context.Request.HasFormContentType)
        {
            return Results.BadRequest();
        }

        var form = await context.Request.ReadFormAsync(context.RequestAborted);
        var logoutToken = form["logout_token"].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(logoutToken))
        {
            return Results.BadRequest();
        }

        var oidc = oidcOptions.Get(OpenIdConnectDefaults.AuthenticationScheme);
        OpenIdConnectConfiguration configuration;
        try
        {
            configuration = await oidc.ConfigurationManager!
                .GetConfigurationAsync(context.RequestAborted);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        var handler = new JsonWebTokenHandler();
        var validation = await handler.ValidateTokenAsync(logoutToken, new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = configuration.Issuer,
            ValidateAudience = true,
            ValidAudience = options.ClientId,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKeys = configuration.SigningKeys,
            ValidAlgorithms =
            [
                SecurityAlgorithms.RsaSha256, SecurityAlgorithms.RsaSha384,
                SecurityAlgorithms.RsaSha512, SecurityAlgorithms.EcdsaSha256,
                SecurityAlgorithms.EcdsaSha384, SecurityAlgorithms.EcdsaSha512
            ],
            ClockSkew = TimeSpan.FromSeconds(30)
        });
        if (!validation.IsValid || validation.SecurityToken is not JsonWebToken jwt)
        {
            return Results.BadRequest();
        }

        // OIDC Back-Channel Logout rules: events claim with the logout event,
        // sid and/or sub present, nonce absent, jti present for replay.
        if (Claim(jwt, "nonce") is not null ||
            string.IsNullOrWhiteSpace(jwt.Id) ||
            !HasLogoutEvent(jwt))
        {
            return Results.BadRequest();
        }

        var sessionId = Claim(jwt, "sid");
        var subject = Claim(jwt, "sub");
        if (string.IsNullOrWhiteSpace(sessionId) && string.IsNullOrWhiteSpace(subject))
        {
            return Results.BadRequest();
        }

        var replayExpiry = jwt.ValidTo == DateTime.MinValue
            ? timeProvider.GetUtcNow() + TimeSpan.FromMinutes(10)
            : new DateTimeOffset(DateTime.SpecifyKind(jwt.ValidTo, DateTimeKind.Utc))
                + TimeSpan.FromMinutes(5);
        if (!await store.TryRecordLogoutReplayAsync(
                jwt.Id, replayExpiry, context.RequestAborted))
        {
            return Results.BadRequest();
        }

        if (!string.IsNullOrWhiteSpace(sessionId))
        {
            await store.RevokeSessionsBySessionIdAsync(sessionId, context.RequestAborted);
        }
        else
        {
            await store.RevokeSessionsBySubjectAsync(
                configuration.Issuer, subject!, context.RequestAborted);
        }

        return Results.Ok();
    }

    private static string? Claim(JsonWebToken jwt, string type) =>
        jwt.Claims.FirstOrDefault(c => c.Type == type)?.Value;

    private static bool HasLogoutEvent(JsonWebToken jwt)
    {
        var events = Claim(jwt, "events");
        if (string.IsNullOrWhiteSpace(events))
        {
            return false;
        }

        try
        {
            using var document = JsonDocument.Parse(events);
            return document.RootElement.ValueKind == JsonValueKind.Object &&
                   document.RootElement.TryGetProperty(EventUri, out _);
        }
        catch (JsonException)
        {
            return false;
        }
    }
}
