using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

namespace AuthGateway.Bff;

/// <summary>
/// Server-side access-token custody for consumer APIs. The browser never
/// sees tokens; consumer server code asks here and calls downstream APIs
/// itself. Refresh (only when offline_access was granted) is coordinated
/// by the durable lease with fencing (item 9): a lost/ambiguous refresh
/// response revokes the local session instead of replaying the consumed
/// refresh token — reauthentication is required.
/// </summary>
public interface IAuthGatewayBffTokenService
{
    /// <summary>
    /// Returns a usable access token for the current BFF session, refreshing
    /// under lease when needed, or null when the session has no usable token
    /// (caller should challenge/reauthenticate).
    /// </summary>
    Task<string?> GetAccessTokenAsync(HttpContext context, CancellationToken cancellationToken);
}

internal sealed class BffTokenService(
    IBffSessionStore store,
    IDataProtectionProvider dataProtection,
    AuthGatewayBffOptions options,
    IOptionsMonitor<OpenIdConnectOptions> oidcOptions,
    TimeProvider timeProvider) : IAuthGatewayBffTokenService
{
    private static readonly TimeSpan LeaseLifetime = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan ExpirySkew = TimeSpan.FromSeconds(60);

    private readonly IDataProtector _protector =
        dataProtection.CreateProtector("AuthGateway.Bff.SessionPayload.v1");

    public async Task<string?> GetAccessTokenAsync(
        HttpContext context, CancellationToken cancellationToken)
    {
        var result = await context.AuthenticateAsync(
            CookieAuthenticationDefaults.AuthenticationScheme);
        if (!result.Succeeded || result.Properties is null)
        {
            return null;
        }

        var accessToken = result.Properties.GetTokenValue("access_token");
        var expiresAt = ParseExpiry(result.Properties.GetTokenValue("expires_at"));
        if (accessToken is not null && expiresAt > timeProvider.GetUtcNow() + ExpirySkew)
        {
            return accessToken;
        }

        var refreshToken = result.Properties.GetTokenValue("refresh_token");
        if (refreshToken is null ||
            !result.Properties.Items.TryGetValue(BffTicketStore.HandleHashItem, out var handleHash) ||
            handleHash is null)
        {
            // No offline grant: renewal inside the central ceiling is silent
            // SSO at the issuer (prompt=none), not a refresh token. The
            // caller re-challenges; nothing is replayed here.
            return null;
        }

        var owner = Guid.NewGuid().ToString("N");
        var fencing = await store.TryAcquireRefreshLeaseAsync(
            handleHash, owner, timeProvider.GetUtcNow() + LeaseLifetime, cancellationToken);
        if (fencing is null)
        {
            // Another replica is refreshing; never race the rotation.
            return null;
        }

        try
        {
            var refreshed = await RefreshAtIssuerAsync(refreshToken, cancellationToken);
            if (refreshed is null)
            {
                // Ambiguous or rejected refresh: the consumed token may
                // already be rotated issuer-side. Fail closed (item 9).
                await store.RemoveSessionAsync(handleHash, cancellationToken);
                return null;
            }

            var record = await store.RetrieveSessionAsync(handleHash, cancellationToken);
            if (record is null)
            {
                return null;
            }

            var ticket = TicketSerializer.Default.Deserialize(
                _protector.Unprotect(record.ProtectedPayload));
            if (ticket is null)
            {
                return null;
            }

            var tokens = ticket.Properties.GetTokens().ToList();
            tokens.RemoveAll(t => t.Name is "access_token" or "refresh_token" or
                "id_token" or "expires_at" or "token_type");
            tokens.Add(new AuthenticationToken { Name = "access_token", Value = refreshed.AccessToken });
            if (refreshed.RefreshToken is not null)
            {
                tokens.Add(new AuthenticationToken { Name = "refresh_token", Value = refreshed.RefreshToken });
            }

            if (refreshed.IdToken is not null)
            {
                tokens.Add(new AuthenticationToken { Name = "id_token", Value = refreshed.IdToken });
            }

            tokens.Add(new AuthenticationToken
            {
                Name = "expires_at",
                Value = refreshed.ExpiresAt.ToString("o")
            });
            ticket.Properties.StoreTokens(tokens);

            var payload = _protector.Protect(TicketSerializer.Default.Serialize(ticket));
            var committed = await store.CommitRefreshAsync(
                handleHash, owner, fencing.Value, payload, cancellationToken);
            return committed ? refreshed.AccessToken : null;
        }
        finally
        {
            await store.ReleaseRefreshLeaseAsync(
                handleHash, owner, fencing.Value, cancellationToken);
        }
    }

    private sealed record RefreshedTokens(
        string AccessToken, string? RefreshToken, string? IdToken, DateTimeOffset ExpiresAt);

    private async Task<RefreshedTokens?> RefreshAtIssuerAsync(
        string refreshToken, CancellationToken cancellationToken)
    {
        var oidc = oidcOptions.Get(OpenIdConnectDefaults.AuthenticationScheme);
        OpenIdConnectConfiguration configuration;
        try
        {
            configuration = await oidc.ConfigurationManager!
                .GetConfigurationAsync(cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return null;
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, configuration.TokenEndpoint)
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["grant_type"] = "refresh_token",
                ["refresh_token"] = refreshToken,
                ["client_id"] = options.ClientId,
                ["client_secret"] = options.ClientSecret
            })
        };
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        using var http = new HttpClient(
            options.BackchannelHttpHandler ?? oidc.BackchannelHttpHandler ??
            new HttpClientHandler(),
            disposeHandler: false)
        {
            Timeout = TimeSpan.FromSeconds(10)
        };
        HttpResponseMessage response;
        try
        {
            response = await http.SendAsync(request, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return null;
        }

        using (response)
        {
            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            using var document = JsonDocument.Parse(
                await response.Content.ReadAsStringAsync(cancellationToken));
            var root = document.RootElement;
            if (!root.TryGetProperty("access_token", out var access) ||
                access.GetString() is not { Length: > 0 } accessToken)
            {
                return null;
            }

            var expiresIn = root.TryGetProperty("expires_in", out var seconds) &&
                            seconds.TryGetInt32(out var value)
                ? value
                : 300;
            return new RefreshedTokens(
                accessToken,
                root.TryGetProperty("refresh_token", out var refresh) ? refresh.GetString() : null,
                root.TryGetProperty("id_token", out var idToken) ? idToken.GetString() : null,
                timeProvider.GetUtcNow() + TimeSpan.FromSeconds(expiresIn));
        }
    }

    private static DateTimeOffset ParseExpiry(string? value) =>
        DateTimeOffset.TryParse(value, out var parsed) ? parsed : DateTimeOffset.MinValue;
}
