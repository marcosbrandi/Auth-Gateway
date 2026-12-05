using System.Net;
using System.Text.Json;
using AuthGateway.Poc.Bff.Persistence;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

namespace AuthGateway.Poc.Bff;

public enum BffRefreshOutcome
{
    Succeeded,
    NotConfigured,
    Busy,
    ReauthenticationRequired,
    Rejected
}

public sealed record BffRefreshResult(BffRefreshOutcome Outcome);

/// <summary>
/// Performs one server-side refresh-token exchange under the distributed session lease.
/// Tokens are never returned to the browser or written to logs.
/// </summary>
public sealed class BffRefreshService(
    BffRefreshCoordinator coordinator,
    ITicketStore ticketStore,
    IOptionsMonitor<OpenIdConnectOptions> optionsMonitor,
    IConfiguration configuration,
    TimeProvider timeProvider)
{
    public async Task<BffRefreshResult> RefreshAsync(
        AuthenticationTicket ticket,
        CancellationToken cancellationToken = default)
    {
        if (!configuration.GetValue<bool>("Oidc:EnableRefreshTokens"))
            return new BffRefreshResult(BffRefreshOutcome.NotConfigured);

        if (!ticket.Properties.Items.TryGetValue("bff.session-handle", out var handle) ||
            string.IsNullOrWhiteSpace(handle) ||
            !ticket.Properties.Items.TryGetValue("bff.session-hash", out var sessionHash) ||
            string.IsNullOrWhiteSpace(sessionHash))
        {
            return new BffRefreshResult(BffRefreshOutcome.ReauthenticationRequired);
        }

        var refreshToken = ticket.Properties.GetTokenValue("refresh_token");
        if (string.IsNullOrWhiteSpace(refreshToken))
            return new BffRefreshResult(BffRefreshOutcome.ReauthenticationRequired);

        var acquired = await coordinator.TryAcquireAsync(
            sessionHash,
            // Longer than the 30-second token endpoint timeout so a timed-out
            // worker has time to persist the ambiguous state before lease recovery.
            TimeSpan.FromSeconds(45),
            cancellationToken);

        if (acquired.Status == RefreshAcquireStatus.InProgress)
            return new BffRefreshResult(BffRefreshOutcome.Busy);

        if (acquired.Status != RefreshAcquireStatus.Acquired || acquired.Lease is null)
        {
            await ticketStore.RemoveAsync(handle);
            return new BffRefreshResult(BffRefreshOutcome.ReauthenticationRequired);
        }

        var lease = acquired.Lease;
        if (!await coordinator.MarkRequestDispatchedAsync(lease, cancellationToken))
        {
            // No upstream request was dispatched, so this is safe to retry after
            // the current lease expires or the session state is rechecked.
            return new BffRefreshResult(BffRefreshOutcome.Busy);
        }

        try
        {
            var options = optionsMonitor.Get(OpenIdConnectDefaults.AuthenticationScheme);
            var configurationManager = options.ConfigurationManager
                ?? throw new InvalidOperationException("OIDC configuration manager is unavailable.");
            var oidcConfiguration = await configurationManager.GetConfigurationAsync(cancellationToken);

            using var request = new HttpRequestMessage(HttpMethod.Post, oidcConfiguration.TokenEndpoint)
            {
                Content = new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["grant_type"] = "refresh_token",
                    ["refresh_token"] = refreshToken,
                    ["client_id"] = options.ClientId!,
                    ["client_secret"] = options.ClientSecret!
                })
            };
            request.Headers.Accept.ParseAdd("application/json");

            using var response = await options.Backchannel.SendAsync(
                request,
                HttpCompletionOption.ResponseHeadersRead,
                cancellationToken);

            if (response.StatusCode == HttpStatusCode.BadRequest ||
                response.StatusCode == HttpStatusCode.Unauthorized ||
                response.StatusCode == HttpStatusCode.Forbidden)
            {
                var errorCode = await ReadOAuthErrorCodeAsync(response, cancellationToken);
                await coordinator.MarkDefinitiveFailureAsync(lease, errorCode, cancellationToken);
                await ticketStore.RemoveAsync(handle);
                return new BffRefreshResult(BffRefreshOutcome.Rejected);
            }

            if (!response.IsSuccessStatusCode)
            {
                await coordinator.MarkAmbiguousAsync(lease, cancellationToken);
                await ticketStore.RemoveAsync(handle);
                return new BffRefreshResult(BffRefreshOutcome.ReauthenticationRequired);
            }

            using var document = await JsonDocument.ParseAsync(
                await response.Content.ReadAsStreamAsync(cancellationToken),
                cancellationToken: cancellationToken);
            var root = document.RootElement;
            var accessToken = GetString(root, "access_token");
            var rotatedRefreshToken = GetString(root, "refresh_token");
            var tokenType = GetString(root, "token_type");
            var expiresIn = root.TryGetProperty("expires_in", out var expiresElement) &&
                expiresElement.TryGetInt32(out var seconds) ? seconds : 0;

            // Rolling refresh is mandatory in this POC: never keep using the token
            // that was just redeemed if the issuer failed to return its successor.
            if (string.IsNullOrWhiteSpace(accessToken) ||
                string.IsNullOrWhiteSpace(rotatedRefreshToken) ||
                string.Equals(refreshToken, rotatedRefreshToken, StringComparison.Ordinal) ||
                expiresIn <= 0)
            {
                await coordinator.MarkAmbiguousAsync(lease, cancellationToken);
                await ticketStore.RemoveAsync(handle);
                return new BffRefreshResult(BffRefreshOutcome.ReauthenticationRequired);
            }

            ticket.Properties.UpdateTokenValue("access_token", accessToken);
            ticket.Properties.UpdateTokenValue("refresh_token", rotatedRefreshToken);
            if (!string.IsNullOrWhiteSpace(tokenType))
                ticket.Properties.UpdateTokenValue("token_type", tokenType);
            // Do not replace the stored ID Token with an unvalidated token-endpoint
            // response. A future logout implementation must validate any refreshed
            // ID Token before using it as an id_token_hint.
            var now = timeProvider.GetUtcNow();
            ticket.Properties.IssuedUtc = now;
            ticket.Properties.ExpiresUtc = now.AddMinutes(30);
            ticket.Properties.UpdateTokenValue("expires_at", now.AddSeconds(expiresIn).ToString("O"));

            await ticketStore.RenewAsync(handle, ticket);
            if (!await coordinator.CompleteAsync(lease, cancellationToken))
            {
                await ticketStore.RemoveAsync(handle);
                return new BffRefreshResult(BffRefreshOutcome.ReauthenticationRequired);
            }

            return new BffRefreshResult(BffRefreshOutcome.Succeeded);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            await coordinator.MarkAmbiguousAsync(lease, CancellationToken.None);
            await ticketStore.RemoveAsync(handle);
            return new BffRefreshResult(BffRefreshOutcome.ReauthenticationRequired);
        }
        catch (HttpRequestException)
        {
            await coordinator.MarkAmbiguousAsync(lease, CancellationToken.None);
            await ticketStore.RemoveAsync(handle);
            return new BffRefreshResult(BffRefreshOutcome.ReauthenticationRequired);
        }
        catch
        {
            // Once the token request was dispatched, an unclassified failure is
            // treated as ambiguous. Do not retry the previous refresh token.
            await coordinator.MarkAmbiguousAsync(lease, CancellationToken.None);
            await ticketStore.RemoveAsync(handle);
            throw;
        }
    }

    private static string? GetString(JsonElement root, string propertyName) =>
        root.TryGetProperty(propertyName, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    private static async Task<string> ReadOAuthErrorCodeAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        try
        {
            using var document = await JsonDocument.ParseAsync(
                await response.Content.ReadAsStreamAsync(cancellationToken),
                cancellationToken: cancellationToken);
            return GetString(document.RootElement, "error") ?? "token-endpoint-rejected";
        }
        catch (JsonException)
        {
            return "token-endpoint-rejected";
        }
    }
}
