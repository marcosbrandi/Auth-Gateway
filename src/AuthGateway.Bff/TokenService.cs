using System.Net.Http.Headers;
using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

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
    TimeProvider timeProvider,
    ILogger<BffTokenService> logger) : IAuthGatewayBffTokenService
{
    private static readonly TimeSpan LeaseLifetime = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan ExpirySkew = TimeSpan.FromSeconds(60);

    private readonly IDataProtector _protector =
        dataProtection.CreateProtector("AuthGateway.Bff.SessionPayload.v1");

    public async Task<string?> GetAccessTokenAsync(
        HttpContext context, CancellationToken cancellationToken)
    {
        using var activity = AuthGatewayBffDiagnostics.ActivitySource
            .StartActivity("bff.get_access_token");
        AuthGatewayBffDiagnostics.AccessTokenRequests.Add(1);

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

        if (!result.Properties.Items.TryGetValue(BffTicketStore.HandleHashItem, out var handleHash) ||
            handleHash is null)
        {
            // No offline grant: renewal inside the central ceiling is silent
            // SSO at the issuer (prompt=none), not a refresh token. The
            // caller re-challenges; nothing is replayed here.
            return null;
        }

        // Discovery can involve network I/O. Resolve it before taking the
        // short refresh lease so a slow metadata fetch cannot outlive the lease.
        OpenIdConnectConfiguration configuration;
        try
        {
            var oidc = oidcOptions.Get(OpenIdConnectDefaults.AuthenticationScheme);
            configuration = await oidc.ConfigurationManager!
                .GetConfigurationAsync(cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return null;
        }

        var owner = Guid.NewGuid().ToString("N");
        var fencing = await store.TryAcquireRefreshLeaseAsync(
            handleHash, owner, timeProvider.GetUtcNow() + LeaseLifetime, cancellationToken);
        if (fencing is null)
        {
            // A process may have crashed after persisting that dispatch could
            // have occurred. Once that lease expires, never reuse its refresh
            // token; retire the session and require a new authentication.
            var pending = await store.RetrieveSessionAsync(handleHash, cancellationToken);
            if (pending is not null &&
                (pending.Revoked ||
                 (pending.RefreshLeaseDispatchStartedAt is not null &&
                  (pending.RefreshLeaseExpiresAt is null ||
                   pending.RefreshLeaseExpiresAt <= timeProvider.GetUtcNow()))))
            {
                logger.LogWarning(
                    "Refresh lease is revoked or has an expired ambiguous dispatch marker; retiring the local session.");
                await store.RemoveSessionAsync(handleHash, CancellationToken.None);
            }

            // Another replica may still be refreshing; do not race the rotation.
            return null;
        }

        try
        {
            // AuthenticateAsync loaded a ticket before the lease was acquired.
            // Another request may have rotated and committed the refresh token
            // in between. Always reload the durable ticket after winning the
            // lease; never send the stale in-memory token to the issuer.
            var currentRecord = await store.RetrieveSessionAsync(handleHash, cancellationToken);
            if (currentRecord is null || currentRecord.Revoked ||
                currentRecord.ClientId != options.ClientId ||
                currentRecord.Issuer != (result.Principal?.FindFirst("iss")?.Value ??
                    options.Authority) ||
                currentRecord.Subject != (result.Principal?.FindFirst("sub")?.Value ?? string.Empty))
            {
                await store.ReleaseRefreshLeaseAsync(
                    handleHash, owner, fencing.Value, CancellationToken.None);
                return null;
            }

            AuthenticationTicket? currentTicket;
            try
            {
                currentTicket = TicketSerializer.Default.Deserialize(
                    _protector.Unprotect(currentRecord.ProtectedPayload));
            }
            catch (System.Security.Cryptography.CryptographicException)
            {
                await store.RemoveSessionAsync(handleHash, CancellationToken.None);
                return null;
            }

            if (currentTicket is null)
            {
                await store.RemoveSessionAsync(handleHash, CancellationToken.None);
                return null;
            }

            var latestAccessToken = currentTicket.Properties.GetTokenValue("access_token");
            var latestExpiry = ParseExpiry(currentTicket.Properties.GetTokenValue("expires_at"));
            if (latestAccessToken is not null &&
                latestExpiry > timeProvider.GetUtcNow() + ExpirySkew)
            {
                await store.ReleaseRefreshLeaseAsync(
                    handleHash, owner, fencing.Value, CancellationToken.None);
                return latestAccessToken;
            }

            var currentRefreshToken = currentTicket.Properties.GetTokenValue("refresh_token");
            if (string.IsNullOrWhiteSpace(currentRefreshToken))
            {
                await store.ReleaseRefreshLeaseAsync(
                    handleHash, owner, fencing.Value, CancellationToken.None);
                return null;
            }

            // Persist the ambiguity boundary before the network call. If this
            // process dies after this point, a later owner must reauthenticate
            // instead of trying the same refresh token again.
            var dispatchMarked = await store.MarkRefreshDispatchStartedAsync(
                handleHash, owner, fencing.Value, cancellationToken);
            if (!dispatchMarked)
            {
                await store.ReleaseRefreshLeaseAsync(
                    handleHash, owner, fencing.Value, CancellationToken.None);
                return null;
            }

            var refreshed = await RefreshAtIssuerAsync(
                currentRefreshToken, configuration, currentRecord.Subject, cancellationToken);
            if (refreshed is null)
            {
                logger.LogWarning(
                    "BFF refresh did not produce a valid token response; retiring the local session.");
                await store.RemoveSessionAsync(handleHash, CancellationToken.None);
                return null;
            }

            var record = await store.RetrieveSessionAsync(handleHash, cancellationToken);
            if (record is null || record.Revoked)
            {
                return null;
            }

            var ticket = TicketSerializer.Default.Deserialize(
                _protector.Unprotect(record.ProtectedPayload));
            if (ticket is null)
            {
                await store.RemoveSessionAsync(handleHash, CancellationToken.None);
                return null;
            }

            var tokens = ticket.Properties.GetTokens().ToList();
            tokens.RemoveAll(t => t.Name is "access_token" or "expires_at" or "token_type");
            tokens.Add(new AuthenticationToken { Name = "access_token", Value = refreshed.AccessToken });
            if (refreshed.RefreshToken is not null)
            {
                tokens.RemoveAll(t => t.Name == "refresh_token");
                tokens.Add(new AuthenticationToken { Name = "refresh_token", Value = refreshed.RefreshToken });
            }

            if (refreshed.IdToken is not null)
            {
                tokens.RemoveAll(t => t.Name == "id_token");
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
            if (!committed)
            {
                logger.LogWarning(
                    "BFF refresh result failed the lease/fencing commit; retiring the local session.");
                await store.RemoveSessionAsync(handleHash, CancellationToken.None);
                return null;
            }

            return refreshed.AccessToken;
        }
        catch (Exception exception)
        {
            // Once the refresh operation may have reached the issuer, every
            // exception (including cancellation and malformed success JSON)
            // is ambiguous. Retire the local session before allowing another
            // request to use the persisted refresh token. If retirement fails,
            // let the exception escape and deliberately do not release the lease.
            logger.LogWarning(
                "BFF refresh failed with {FailureType}; retiring the local session.",
                exception.GetType().Name);
            await store.RemoveSessionAsync(handleHash, CancellationToken.None);
            return null;
        }

    }

    private sealed record RefreshedTokens(
        string AccessToken, string? RefreshToken, string? IdToken, DateTimeOffset ExpiresAt);

    private async Task<RefreshedTokens?> RefreshAtIssuerAsync(
        string refreshToken,
        OpenIdConnectConfiguration configuration,
        string expectedSubject,
        CancellationToken cancellationToken)
    {
        if (!IsTrustedTokenEndpoint(options.Authority, configuration.TokenEndpoint))
        {
            logger.LogWarning(
                "BFF refresh was refused because discovery returned a token endpoint outside the configured issuer origin.");
            return null;
        }

        var oidc = oidcOptions.Get(OpenIdConnectDefaults.AuthenticationScheme);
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

        // Reuse the OIDC handler's managed backchannel instead of allocating
        // an HttpClient/handler for every refresh. Bound both headers and body.
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(10));
        HttpResponseMessage response;
        try
        {
            response = await oidc.Backchannel.SendAsync(
                request, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(
                "BFF token endpoint request failed with {FailureType}.",
                ex.GetType().Name);
            return null;
        }

        using (response)
        {
            if (response.RequestMessage?.RequestUri is { } responseUri &&
                !IsTrustedTokenEndpoint(options.Authority, responseUri.AbsoluteUri))
            {
                logger.LogWarning(
                    "BFF refresh was refused because the token endpoint response came from an untrusted origin.");
                return null;
            }

            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning(
                    "BFF token endpoint returned HTTP {StatusCode}.",
                    (int)response.StatusCode);
                return null;
            }

            if (response.Content.Headers.ContentLength is > MaximumTokenResponseBytes)
            {
                logger.LogWarning("BFF token endpoint response exceeded the configured size limit.");
                return null;
            }

            var responseBody = await ReadBoundedResponseBodyAsync(
                response.Content, timeout.Token);
            if (responseBody is null)
            {
                logger.LogWarning("BFF token endpoint response exceeded the configured size limit.");
                return null;
            }
            JsonDocument document;
            try
            {
                document = JsonDocument.Parse(responseBody);
            }
            catch (JsonException exception)
            {
                logger.LogWarning(
                    "BFF token endpoint returned malformed JSON (content type {ContentType}, length {ContentLength}, first character code {FirstCharacterCode}, line {LineNumber}, byte {BytePosition}).",
                    response.Content.Headers.ContentType?.MediaType,
                    responseBody.Length,
                    responseBody.Length == 0 ? -1 : (int)responseBody[0],
                    exception.LineNumber,
                    exception.BytePositionInLine);
                return null;
            }

            using (document)
                {
                var root = document.RootElement;
                if (root.ValueKind != JsonValueKind.Object ||
                    !root.TryGetProperty("access_token", out var access) ||
                    access.ValueKind != JsonValueKind.String ||
                    access.GetString() is not { Length: > 0 } accessToken)
                {
                    return null;
                }
    
                var expiresIn = root.TryGetProperty("expires_in", out var seconds) &&
                                seconds.TryGetInt32(out var value) && value > 0
                    ? value
                    : 300;
    
                string? validatedIdToken = null;
                if (root.TryGetProperty("id_token", out var idTokenElement))
                {
                    var rawIdToken = idTokenElement.ValueKind == JsonValueKind.String
                        ? idTokenElement.GetString()
                        : null;
                    if (string.IsNullOrWhiteSpace(rawIdToken))
                    {
                        return null;
                    }
    
                    validatedIdToken = rawIdToken;
                    var validation = await new JsonWebTokenHandler().ValidateTokenAsync(
                        rawIdToken,
                        new TokenValidationParameters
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
                    if (!validation.IsValid ||
                        validation.SecurityToken is not JsonWebToken validatedToken ||
                        !string.Equals(validatedToken.Subject, expectedSubject, StringComparison.Ordinal))
                    {
                        // OIDC refresh must preserve the subject of the original
                        // authentication. A correctly signed token for another
                        // subject is still not the identity bound to this session.
                        return null;
                    }
    
                    if (!IsRefreshedIdTokenBoundToSession(
                            validatedToken, expectedSubject, options.ClientId))
                    {
                        return null;
                    }
                }
    
                var replacementRefreshToken = root.TryGetProperty("refresh_token", out var refresh) &&
                                              refresh.ValueKind == JsonValueKind.String
                    ? refresh.GetString()
                    : null;
                return new RefreshedTokens(
                    accessToken,
                    replacementRefreshToken,
                    validatedIdToken,
                    timeProvider.GetUtcNow() + TimeSpan.FromSeconds(expiresIn));
                }
        }
    }

    private const int MaximumTokenResponseBytes = 64 * 1024;

    internal static bool IsTrustedTokenEndpoint(string authorityValue, string endpointValue)
    {
        if (!Uri.TryCreate(authorityValue, UriKind.Absolute, out var authority) ||
            !Uri.TryCreate(endpointValue, UriKind.Absolute, out var endpoint))
        {
            return false;
        }

        return string.IsNullOrEmpty(endpoint.UserInfo) &&
               string.IsNullOrEmpty(endpoint.Fragment) &&
               string.Equals(endpoint.Scheme, authority.Scheme, StringComparison.OrdinalIgnoreCase) &&
               string.Equals(endpoint.IdnHost, authority.IdnHost, StringComparison.OrdinalIgnoreCase) &&
               endpoint.Port == authority.Port;
    }

    private static async Task<string?> ReadBoundedResponseBodyAsync(
        HttpContent content, CancellationToken cancellationToken)
    {
        await using var source = await content.ReadAsStreamAsync(cancellationToken);
        using var buffer = new MemoryStream();
        var chunk = new byte[8192];

        while (true)
        {
            var read = await source.ReadAsync(chunk.AsMemory(), cancellationToken);
            if (read == 0)
            {
                break;
            }

            if (buffer.Length + read > MaximumTokenResponseBytes)
            {
                return null;
            }

            await buffer.WriteAsync(chunk.AsMemory(0, read), cancellationToken);
        }

        return Encoding.UTF8.GetString(buffer.ToArray());
    }

    internal static bool IsRefreshedIdTokenBoundToSession(
        JsonWebToken token, string expectedSubject, string clientId)
    {
        if (!string.Equals(token.Subject, expectedSubject, StringComparison.Ordinal))
        {
            return false;
        }

        var audiences = token.Audiences.ToArray();
        var authorizedParty = token.Claims.FirstOrDefault(claim => claim.Type == "azp")?.Value;
        return !((audiences.Length > 1 && authorizedParty != clientId) ||
                 (!string.IsNullOrEmpty(authorizedParty) && authorizedParty != clientId));
    }

    private static DateTimeOffset ParseExpiry(string? value) =>
        DateTimeOffset.TryParse(value, out var parsed) ? parsed : DateTimeOffset.MinValue;
}
