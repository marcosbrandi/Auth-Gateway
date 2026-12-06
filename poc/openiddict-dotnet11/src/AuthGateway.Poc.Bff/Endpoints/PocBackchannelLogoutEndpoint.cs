using System.Text.Json;
using AuthGateway.Poc.Bff.Data;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

namespace AuthGateway.Poc.Bff.Endpoints;

public static class PocBackchannelLogoutEndpoint
{
    private const string BackchannelLogoutEvent =
        "http://schemas.openid.net/event/backchannel-logout";
    private const int MaximumTokenLength = 16 * 1024;
    private static readonly TimeSpan MaximumTokenLifetime = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan TokenClockSkew = TimeSpan.FromSeconds(30);

    public static IEndpointRouteBuilder MapPocBackchannelLogoutEndpoint(
        this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/bff/backchannel-logout", HandleAsync)
            .DisableAntiforgery();

        return endpoints;
    }

    private static async Task<IResult> HandleAsync(
        HttpContext context,
        IDbContextFactory<BffSessionDbContext> databaseFactory,
        IOptionsMonitor<OpenIdConnectOptions> oidcOptions,
        TimeProvider timeProvider)
    {
        context.Response.Headers.CacheControl = "no-store";

        if (context.Request.ContentLength is null or > MaximumTokenLength ||
            !string.Equals(
                context.Request.ContentType?.Split(';', 2)[0].Trim(),
                "application/x-www-form-urlencoded",
                StringComparison.OrdinalIgnoreCase))
        {
            return Results.BadRequest();
        }

        IFormCollection form;
        try
        {
            form = await context.Request.ReadFormAsync(context.RequestAborted);
        }
        catch (InvalidDataException)
        {
            return Results.BadRequest();
        }

        var logoutToken = form["logout_token"].ToString();
        if (string.IsNullOrWhiteSpace(logoutToken) ||
            logoutToken.Length > MaximumTokenLength ||
            !new JsonWebTokenHandler().CanReadToken(logoutToken))
        {
            return Results.BadRequest();
        }

        var options = oidcOptions.Get(OpenIdConnectDefaults.AuthenticationScheme);
        var authority = options.Authority
            ?? throw new InvalidOperationException("The OIDC authority is required.");
        var clientId = options.ClientId
            ?? throw new InvalidOperationException("The OIDC client ID is required.");
        var manager = options.ConfigurationManager
            ?? throw new InvalidOperationException("OIDC discovery configuration is unavailable.");

        OpenIdConnectConfiguration metadata;
        try
        {
            metadata = await manager.GetConfigurationAsync(context.RequestAborted);
        }
        catch (Exception exception) when (
            exception is HttpRequestException or IOException or InvalidOperationException)
        {
            return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        var validation = await new JsonWebTokenHandler().ValidateTokenAsync(
            logoutToken,
            new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = authority,
                ValidateAudience = true,
                ValidAudience = clientId,
                ValidateLifetime = true,
                RequireExpirationTime = true,
                RequireSignedTokens = true,
                ValidateIssuerSigningKey = true,
                IssuerSigningKeys = metadata.SigningKeys,
                ValidTypes = ["logout+jwt"],
                ValidAlgorithms = [SecurityAlgorithms.RsaSha256],
                ClockSkew = TokenClockSkew
            });

        if (!validation.IsValid)
        {
            if (validation.Exception is SecurityTokenSignatureKeyNotFoundException)
            {
                // Key rollover is a transient delivery failure, not a permanently
                // invalid Logout Token. Ask discovery to refresh so the OP outbox retries.
                manager.RequestRefresh();
                return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
            }

            return Results.BadRequest();
        }

        using var tokenDocument = JsonDocument.Parse(
            Base64UrlEncoder.DecodeBytes(logoutToken.Split('.')[1]));
        var payload = tokenDocument.RootElement;

        if (!TryGetString(payload, "iss", out var issuer) ||
            !string.Equals(issuer, authority, StringComparison.Ordinal) ||
            !TryGetString(payload, "jti", out var tokenId) ||
            !TryGetInt64(payload, "iat", out var issuedAt) ||
            !TryGetInt64(payload, "exp", out var expiresAt) ||
            !TryGetLogoutEvent(payload) ||
            payload.TryGetProperty("nonce", out _))
        {
            return Results.BadRequest();
        }

        var now = timeProvider.GetUtcNow();
        DateTimeOffset issuedAtUtc;
        DateTimeOffset expiresAtUtc;
        try
        {
            issuedAtUtc = DateTimeOffset.FromUnixTimeSeconds(issuedAt);
            expiresAtUtc = DateTimeOffset.FromUnixTimeSeconds(expiresAt);
        }
        catch (ArgumentOutOfRangeException)
        {
            return Results.BadRequest();
        }

        if (issuedAtUtc > now.Add(TokenClockSkew) ||
            issuedAtUtc < now.AddMinutes(-2) ||
            expiresAtUtc <= issuedAtUtc ||
            expiresAtUtc - issuedAtUtc > MaximumTokenLifetime)
        {
            return Results.BadRequest();
        }

        var subject = TryGetString(payload, "sub", out var sub) ? sub : null;
        var sessionId = TryGetString(payload, "sid", out var sid) ? sid : null;
        if (subject is null && sessionId is null)
        {
            return Results.BadRequest();
        }

        if (!HasExactAudience(payload, clientId))
        {
            return Results.BadRequest();
        }

        await using var database = await databaseFactory.CreateDbContextAsync(
            context.RequestAborted);
        await using var transaction = await database.Database.BeginTransactionAsync(
            context.RequestAborted);

        await database.BackchannelLogoutReplays
            .Where(item => item.ExpiresAt <= now)
            .ExecuteDeleteAsync(context.RequestAborted);

        if (await database.BackchannelLogoutReplays.AnyAsync(
                item => item.Issuer == issuer &&
                        item.ClientId == clientId &&
                        item.TokenId == tokenId,
                context.RequestAborted))
        {
            await transaction.RollbackAsync(context.RequestAborted);
            return Results.NoContent();
        }

        database.BackchannelLogoutReplays.Add(new BffBackchannelLogoutReplayRecord
        {
            Issuer = issuer,
            ClientId = clientId,
            TokenId = tokenId,
            ReceivedAt = now,
            ExpiresAt = expiresAtUtc.Add(TokenClockSkew)
        });

        var matchingSessions = database.Sessions.Where(session =>
            session.Issuer == issuer &&
            session.ClientId == clientId &&
            session.RevokedAt == null &&
            (sessionId != null
                ? session.ProviderSessionId == sessionId &&
                  (subject == null || session.Subject == subject)
                : session.Subject == subject));

        var sessionHashes = await matchingSessions
            .Select(session => session.SessionHandleHash)
            .ToListAsync(context.RequestAborted);

        foreach (var hash in sessionHashes)
        {
            var refreshAttempt = await database.RefreshAttempts.SingleOrDefaultAsync(
                item => item.SessionHandleHash == hash,
                context.RequestAborted);
            if (refreshAttempt is not null)
            {
                refreshAttempt.State = "revoked";
                refreshAttempt.FailureCode = "backchannel-logout";
                refreshAttempt.LeaseId = null;
                refreshAttempt.LeaseExpiresAt = null;
                refreshAttempt.UpdatedAt = now;
            }
        }

        await matchingSessions.ExecuteUpdateAsync(update => update
            .SetProperty(session => session.RevokedAt, now)
            .SetProperty(session => session.RevocationReason, "backchannel-logout")
            .SetProperty(session => session.ProtectedTicket, string.Empty)
            .SetProperty(session => session.ConcurrencyVersion,
                session => session.ConcurrencyVersion + 1),
            context.RequestAborted);

        try
        {
            await database.SaveChangesAsync(context.RequestAborted);
            await transaction.CommitAsync(context.RequestAborted);
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync(context.RequestAborted);
            await using var verification = await databaseFactory.CreateDbContextAsync(
                context.RequestAborted);
            if (await verification.BackchannelLogoutReplays.AnyAsync(
                    item => item.Issuer == issuer &&
                            item.ClientId == clientId &&
                            item.TokenId == tokenId,
                    context.RequestAborted))
            {
                return Results.NoContent();
            }

            throw;
        }

        return Results.NoContent();
    }

    private static bool TryGetString(
        JsonElement payload,
        string name,
        out string value)
    {
        value = string.Empty;
        return payload.TryGetProperty(name, out var property) &&
            property.ValueKind == JsonValueKind.String &&
            !string.IsNullOrWhiteSpace(value = property.GetString()!);
    }

    private static bool TryGetInt64(
        JsonElement payload,
        string name,
        out long value)
    {
        value = 0;
        return payload.TryGetProperty(name, out var property) &&
            property.ValueKind == JsonValueKind.Number &&
            property.TryGetInt64(out value);
    }

    private static bool TryGetLogoutEvent(JsonElement payload) =>
        payload.TryGetProperty("events", out var events) &&
        events.ValueKind == JsonValueKind.Object &&
        events.TryGetProperty(BackchannelLogoutEvent, out var logoutEvent) &&
        logoutEvent.ValueKind == JsonValueKind.Object &&
        !logoutEvent.EnumerateObject().Any();

    private static bool HasExactAudience(JsonElement payload, string clientId)
    {
        if (!payload.TryGetProperty("aud", out var audience))
        {
            return false;
        }

        return audience.ValueKind == JsonValueKind.String
            ? string.Equals(audience.GetString(), clientId, StringComparison.Ordinal)
            : audience.ValueKind == JsonValueKind.Array &&
              audience.GetArrayLength() == 1 &&
              audience[0].ValueKind == JsonValueKind.String &&
              string.Equals(audience[0].GetString(), clientId, StringComparison.Ordinal);
    }
}
