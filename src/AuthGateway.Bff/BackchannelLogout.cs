using System.Text.Json;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

namespace AuthGateway.Bff;

/// <summary>
/// Back-Channel Logout receiver (item 9E/9F): validates the Logout Token
/// against the issuer discovery/JWKS (issuer, audience = this client,
/// lifetime, asymmetric signature), requires the backchannel-logout event
/// and sid, rejects nonce, records jti for replay, then revokes only sessions
/// bound to this issuer/client and optional subject. Central revocation proceeds even if this
/// consumer is down; delivery/retry is the issuer's outbox (next slice).
/// </summary>
internal static class BackchannelLogout
{
    private const string EventUri = "http://schemas.openid.net/event/backchannel-logout";
    private static readonly TimeSpan MaximumTokenAge = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan ClockSkew = TimeSpan.FromSeconds(30);
    private const long MaximumRequestBytes = 32 * 1024;
    private const int MaximumLogoutTokenLength = 16 * 1024;

    public static async Task<IResult> HandleAsync(
        HttpContext context,
        IBffSessionStore store,
        AuthGatewayBffOptions options,
        IOptionsMonitor<OpenIdConnectOptions> oidcOptions,
        TimeProvider timeProvider)
    {
        context.Response.Headers.CacheControl = "no-store";
        if (!context.Request.HasFormContentType ||
            context.Request.ContentLength is > MaximumRequestBytes)
        {
            return Results.BadRequest();
        }

        var requestSizeLimit = context.Features.Get<IHttpMaxRequestBodySizeFeature>();
        if (requestSizeLimit is { IsReadOnly: false })
        {
            requestSizeLimit.MaxRequestBodySize = MaximumRequestBytes;
        }

        IFormCollection form;
        try
        {
            form = await context.Request.ReadFormAsync(context.RequestAborted);
        }
        catch (Exception exception) when (
            exception is InvalidDataException or BadHttpRequestException)
        {
            return Results.BadRequest();
        }

        var logoutTokens = form["logout_token"];
        if (logoutTokens.Count != 1 ||
            string.IsNullOrWhiteSpace(logoutTokens[0]) ||
            logoutTokens[0]!.Length > MaximumLogoutTokenLength)
        {
            return Results.BadRequest();
        }

        var logoutToken = logoutTokens[0]!;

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
        TokenValidationResult validation;
        try
        {
            validation = await handler.ValidateTokenAsync(logoutToken, new TokenValidationParameters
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
                ClockSkew = ClockSkew
            });
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Malformed/hostile token input is a client error, not an
            // unhandled exception or a diagnostic data leak.
            return Results.BadRequest();
        }

        if (!validation.IsValid)
        {
            if (validation.Exception is SecurityTokenSignatureKeyNotFoundException)
            {
                oidc.ConfigurationManager!.RequestRefresh();
                return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
            }

            return Results.BadRequest();
        }

        if (validation.SecurityToken is not JsonWebToken jwt)
        {
            return Results.BadRequest();
        }

        // Confidential BFF clients require sid. The optional sub is used
        // only as an additional consistency check for sessions matching sid.
        var issuedAtValue = Claim(jwt, "iat");
        if (jwt.Typ != "logout+jwt" ||
            Claim(jwt, "nonce") is not null ||
            string.IsNullOrWhiteSpace(jwt.Id) ||
            string.IsNullOrWhiteSpace(issuedAtValue) ||
            !long.TryParse(issuedAtValue, out var issuedAtSeconds) ||
            !HasLogoutEvent(jwt))
        {
            return Results.BadRequest();
        }

        DateTimeOffset issuedAt;
        try
        {
            issuedAt = DateTimeOffset.FromUnixTimeSeconds(issuedAtSeconds);
        }
        catch (ArgumentOutOfRangeException)
        {
            return Results.BadRequest();
        }

        var now = timeProvider.GetUtcNow();
        if (issuedAt > now + ClockSkew || now - issuedAt > MaximumTokenAge + ClockSkew)
        {
            return Results.BadRequest();
        }

        var sessionId = Claim(jwt, "sid");
        var subject = Claim(jwt, "sub");
        if (string.IsNullOrWhiteSpace(sessionId) ||
            (subject is not null && string.IsNullOrWhiteSpace(subject)))
        {
            return Results.BadRequest();
        }

        var replayExpiry = issuedAt + MaximumTokenAge + ClockSkew;
        await store.ProcessBackchannelLogoutAsync(
            configuration.Issuer,
            options.ClientId,
            jwt.Id,
            replayExpiry,
            sessionId,
            subject,
            context.RequestAborted);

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
                   document.RootElement.TryGetProperty(EventUri, out var value) &&
                   value.ValueKind == JsonValueKind.Object &&
                   !value.EnumerateObject().Any();
        }
        catch (JsonException)
        {
            return false;
        }
    }
}
