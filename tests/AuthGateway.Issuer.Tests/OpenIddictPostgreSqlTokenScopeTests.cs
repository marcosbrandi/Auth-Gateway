using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using AuthGateway.Domain;
using AuthGateway.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Npgsql;
using OpenIddict.Abstractions;
using OpenIddict.Server;

namespace AuthGateway.Issuer.Tests;

[TestClass]
public sealed class OpenIddictPostgreSqlTokenScopeTests
{
    private const string ConnectionEnvironmentVariable = "AUTHGATEWAY_POSTGRES_TEST_CONNECTION";
    private const string ClientId = "dev-client";
    private const string ClientSecret = "dev-client-secret-for-tests";
    private const string RedirectUri = "https://client.example/callback";
    private const string PostLogoutRedirectUri = "https://client.example/signed-out";
    private const string DevPassword = "dev-password-for-tests";
    private const string Subject = "development:developer";

    [TestMethod]
    public async Task PostgreSqlTokenPayloadsAndRefreshReplay_ExposeSidAndCrossSessionRevocationScope()
    {
        var database = await CreateDatabaseAsync();
        try
        {
            using var factory = CreateFactory(database.ConnectionString);
            using var firstClient = CreateClient(factory);
            using var secondClient = CreateClient(factory);

            const string firstVerifier = "verifier-postgres-session-one-0123456789-abcdef";
            const string secondVerifier = "verifier-postgres-session-two-0123456789-abcdef";

            var firstAuthorizeUrl = AuthorizeUrl("openid offline_access", firstVerifier, "session-one");
            await SignInAsync(firstClient, firstAuthorizeUrl);
            var firstTokens = await AuthorizeAndExchangeAsync(
                firstClient, firstVerifier, approveConsent: true);

            var secondAuthorizeUrl = AuthorizeUrl("openid offline_access", secondVerifier, "session-two");
            await SignInAsync(secondClient, secondAuthorizeUrl);
            var secondTokens = await AuthorizeAndExchangeAsync(
                secondClient, secondVerifier, approveConsent: false);

            var firstSid = ExtractJwtSid(firstTokens.IdToken);
            var secondSid = ExtractJwtSid(secondTokens.IdToken);
            Assert.IsFalse(string.IsNullOrWhiteSpace(firstSid));
            Assert.IsFalse(string.IsNullOrWhiteSpace(secondSid));
            Assert.AreNotEqual(firstSid, secondSid,
                "Independent browser sessions for the same account/client must receive different sid values.");

            var firstAccessTokenId = ExtractJwtClaim(firstTokens.AccessToken, OpenIddictConstants.Claims.Private.TokenId);
            var firstIdentityTokenId = ExtractJwtClaim(firstTokens.IdToken, OpenIddictConstants.Claims.Private.TokenId);
            Assert.IsFalse(string.IsNullOrWhiteSpace(firstAccessTokenId));
            Assert.IsFalse(string.IsNullOrWhiteSpace(firstIdentityTokenId));

            Guid firstSessionId;
            Guid secondSessionId;
            string clientApplicationId;
            Guid firstFamilyId;
            Guid secondFamilyId;

            using (var scope = factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AuthGatewayDbContext>();
                var client = await db.OidcClients.SingleAsync(c => c.ClientId == ClientId);
                var grant = await db.ClientGrants.SingleAsync(g =>
                    g.OidcClientId == client.Id);
                var firstSession = await db.OpSessions.SingleAsync(s =>
                    s.SessionIdHash == CentralSession.Hash(firstSid!));
                var secondSession = await db.OpSessions.SingleAsync(s =>
                    s.SessionIdHash == CentralSession.Hash(secondSid!));

                Assert.AreEqual(firstSession.AccountId, secondSession.AccountId);
                Assert.AreEqual(2, await db.OpSessions.CountAsync(s => s.State == OpSessionState.Active));
                Assert.AreEqual(1, await db.ClientGrants.CountAsync(g =>
                    g.AccountId == firstSession.AccountId && g.OidcClientId == client.Id));

                var firstFamily = await db.RefreshTokenFamilies.SingleAsync(f =>
                    f.ClientGrantId == grant.Id && f.OpSessionId == firstSession.Id);
                var secondFamily = await db.RefreshTokenFamilies.SingleAsync(f =>
                    f.ClientGrantId == grant.Id && f.OpSessionId == secondSession.Id);

                Assert.AreEqual(RefreshFamilyState.Active, firstFamily.State);
                Assert.AreEqual(RefreshFamilyState.Active, secondFamily.State);
                Assert.AreNotEqual(firstFamily.Id, secondFamily.Id);

                firstSessionId = firstSession.Id;
                secondSessionId = secondSession.Id;
                var applications = scope.ServiceProvider.GetRequiredService<IOpenIddictApplicationManager>();
                var application = await applications.FindByClientIdAsync(ClientId)
                    ?? throw new AssertFailedException("The development OpenIddict application was not found.");
                clientApplicationId = await applications.GetIdAsync(application)
                    ?? throw new AssertFailedException("The development OpenIddict application has no id.");
                firstFamilyId = firstFamily.Id;
                secondFamilyId = secondFamily.Id;
            }

            // OpenIddict stores token-entry metadata by default, but does not
            // persist JWT access/identity token or opaque refresh-token payloads
            // unless reference access/refresh tokens are explicitly enabled.
            Assert.AreEqual(firstSid, ExtractJwtSid(firstTokens.AccessToken));
            Assert.AreEqual(firstSid, ExtractJwtSid(firstTokens.IdToken));
            Assert.AreEqual(secondSid, ExtractJwtSid(secondTokens.AccessToken));
            Assert.AreEqual(secondSid, ExtractJwtSid(secondTokens.IdToken));
            Assert.IsFalse(firstTokens.RefreshToken.Contains(firstSid!, StringComparison.Ordinal));
            Assert.IsFalse(secondTokens.RefreshToken.Contains(secondSid!, StringComparison.Ordinal));

            // The test-only GenerateTokenContext probe must observe every persisted
            // entry immediately after CreateTokenEntry, including opaque refresh tokens.
            var associations = await GetAssociationsAsync(factory.Services);
            foreach (var sid in new[] { firstSid!, secondSid! })
            {
                var sessionAssociations = associations.Where(entry => entry.Sid == sid).ToList();
                CollectionAssert.AreEquivalent(
                    new[]
                    {
                        OpenIddictConstants.TokenTypeIdentifiers.Private.AuthorizationCode,
                        OpenIddictConstants.TokenTypeIdentifiers.AccessToken,
                        OpenIddictConstants.TokenTypeIdentifiers.IdentityToken,
                        OpenIddictConstants.TokenTypeIdentifiers.RefreshToken
                    },
                    sessionAssociations.Select(entry => entry.TokenType).ToArray(),
                    "Each authorization-code, access, ID and opaque refresh token must be associated with its exact sid.");
                Assert.IsTrue(sessionAssociations.All(entry =>
                    entry.ClientId == ClientId && entry.ExpiresAt is not null));
                Assert.AreEqual(4, sessionAssociations.Select(entry => entry.TokenId).Distinct().Count());
            }

            using (var scope = factory.Services.CreateScope())
            {
                var tokens = scope.ServiceProvider.GetRequiredService<IOpenIddictTokenManager>();
                var firstAccessEntry = await tokens.FindByIdAsync(firstAccessTokenId!);
                var firstIdentityEntry = await tokens.FindByIdAsync(firstIdentityTokenId!);
                Assert.IsNotNull(firstAccessEntry,
                    "The access JWT's private token-id claim must identify its persisted OpenIddict token entry.");
                Assert.IsNotNull(firstIdentityEntry,
                    "The ID JWT's private token-id claim must identify its persisted OpenIddict token entry.");
                Assert.AreEqual(OpenIddictConstants.TokenTypeIdentifiers.AccessToken,
                    await tokens.GetTypeAsync(firstAccessEntry!));
                Assert.AreEqual(OpenIddictConstants.TokenTypeIdentifiers.IdentityToken,
                    await tokens.GetTypeAsync(firstIdentityEntry!));

                var inventory = await GetTokenInventoryAsync(tokens);
                var accessEntries = inventory.Where(entry =>
                    entry.Type == OpenIddictConstants.TokenTypeIdentifiers.AccessToken &&
                    entry.ApplicationId == clientApplicationId).ToList();
                var identityEntries = inventory.Where(entry =>
                    entry.Type == OpenIddictConstants.TokenTypeIdentifiers.IdentityToken &&
                    entry.ApplicationId == clientApplicationId).ToList();
                var refreshEntries = inventory.Where(entry =>
                    entry.Type == OpenIddictConstants.TokenTypeIdentifiers.RefreshToken &&
                    entry.ApplicationId == clientApplicationId).ToList();

                Assert.AreEqual(2, accessEntries.Count);
                Assert.AreEqual(2, identityEntries.Count);
                Assert.AreEqual(2, refreshEntries.Count);
                Assert.IsTrue(accessEntries.All(entry => entry.Payload is null),
                    "Default JWT access-token entries contain metadata but no persisted payload.");
                Assert.IsTrue(identityEntries.All(entry => entry.Payload is null),
                    "Identity-token entries do not persist their JWT payload.");
                Assert.IsTrue(refreshEntries.All(entry => entry.Payload is null),
                    "Default opaque refresh-token entries contain metadata but no persisted payload.");
                Assert.IsTrue(refreshEntries.All(entry =>
                    entry.Status == OpenIddictConstants.Statuses.Valid));
            }

            using (var beforeReplayRequest = new HttpRequestMessage(HttpMethod.Get, "/connect/userinfo"))
            {
                beforeReplayRequest.Headers.Authorization =
                    new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", secondTokens.AccessToken);
                using var beforeReplay = await secondClient.SendAsync(beforeReplayRequest);
                Assert.AreEqual(HttpStatusCode.OK, beforeReplay.StatusCode,
                    await beforeReplay.Content.ReadAsStringAsync());
            }

            // Rotate the first session's refresh token, then replay its consumed
            // predecessor. The current replay path revokes every OpenIddict
            // token for subject + client, while the domain family remains
            // session-scoped. This probes the existing scope mismatch only.
            using (var refreshed = await RefreshAsync(firstClient, firstTokens.RefreshToken))
            {
                var refreshedBody = await refreshed.Content.ReadAsStringAsync();
                Assert.AreEqual(HttpStatusCode.OK, refreshed.StatusCode, refreshedBody);
            }

            using (var replay = await RefreshAsync(firstClient, firstTokens.RefreshToken))
            {
                Assert.AreEqual(HttpStatusCode.BadRequest, replay.StatusCode,
                    await replay.Content.ReadAsStringAsync());
            }

            using (var scope = factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AuthGatewayDbContext>();
                var firstFamily = await db.RefreshTokenFamilies.SingleAsync(f => f.Id == firstFamilyId);
                var secondFamily = await db.RefreshTokenFamilies.SingleAsync(f => f.Id == secondFamilyId);

                Assert.AreEqual(RefreshFamilyState.Revoked, firstFamily.State);
                Assert.AreEqual(RefreshFamilyState.Active, secondFamily.State,
                    "Refresh replay should only revoke the domain family that owns the consumed refresh token.");
                Assert.AreEqual(firstSessionId, firstFamily.OpSessionId);
                Assert.AreEqual(secondSessionId, secondFamily.OpSessionId);
            }

            using (var scope = factory.Services.CreateScope())
            {
                var tokens = scope.ServiceProvider.GetRequiredService<IOpenIddictTokenManager>();
                var inventory = await GetTokenInventoryAsync(tokens);
                var refreshEntries = inventory.Where(entry =>
                    entry.Type == OpenIddictConstants.TokenTypeIdentifiers.RefreshToken &&
                    entry.ApplicationId == clientApplicationId).ToList();
                Assert.IsTrue(refreshEntries.Count >= 2);
                Assert.IsTrue(refreshEntries.All(entry =>
                    entry.Status == OpenIddictConstants.Statuses.Revoked),
                    "The current subject+client replay revocation revokes refresh-token entries across both sessions.");
            }

            // The second session's domain family is still active, but the
            // subject+client OpenIddict token revocation invalidates its access
            // JWT at the protected UserInfo endpoint.
            using (var userInfoRequest = new HttpRequestMessage(HttpMethod.Get, "/connect/userinfo"))
            {
                userInfoRequest.Headers.Authorization =
                    new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", secondTokens.AccessToken);
                using var userInfo = await secondClient.SendAsync(userInfoRequest);
                Assert.AreEqual(HttpStatusCode.Unauthorized, userInfo.StatusCode,
                    await userInfo.Content.ReadAsStringAsync());
            }

            using (var rejected = await RefreshAsync(secondClient, secondTokens.RefreshToken))
            {
                Assert.AreEqual(HttpStatusCode.BadRequest, rejected.StatusCode,
                    "The second session's refresh token is rejected even though its domain family remains active.");
            }
        }
        finally
        {
            await DropDatabaseAsync(database);
        }
    }

    [TestMethod]
    public async Task TokenAssociationFailure_RollsBackTokenEntryAndKeepsAuthorizationCodeRedeemable()
    {
        var database = await CreateDatabaseAsync();
        try
        {
            using var factory = CreateFactory(database.ConnectionString);
            using var client = CreateClient(factory);
            const string verifier = "verifier-association-failure-0123456789-abcdef";

            await SignInAsync(client, AuthorizeUrl("openid offline_access", verifier, "association-failure"));
            var code = await AuthorizeForCodeAsync(client, verifier, "association-failure");

            using (var request = new HttpRequestMessage(HttpMethod.Post, "/connect/token")
            {
                Content = new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["grant_type"] = "authorization_code",
                    ["client_id"] = ClientId,
                    ["client_secret"] = ClientSecret,
                    ["code"] = code,
                    ["redirect_uri"] = RedirectUri,
                    ["code_verifier"] = verifier
                })
            })
            {
                request.Headers.Add("X-Test-Fail-Token-Association", "true");
                HttpResponseMessage? failedResponse = null;
                try
                {
                    failedResponse = await client.SendAsync(request);
                }
                catch (Exception exception) when (
                    exception is HttpRequestException or InvalidOperationException)
                {
                    // TestServer may propagate an unhandled pipeline exception instead
                    // of converting it into an HTTP 500 response.
                }

                Assert.IsTrue(failedResponse is null || !failedResponse.IsSuccessStatusCode,
                    "A token response must not succeed when the association write fails.");
                failedResponse?.Dispose();
            }

            using (var scope = factory.Services.CreateScope())
            {
                var tokens = scope.ServiceProvider.GetRequiredService<IOpenIddictTokenManager>();
                var inventory = await GetTokenInventoryAsync(tokens);
                Assert.AreEqual(1, inventory.Count(entry =>
                    entry.Type == OpenIddictConstants.TokenTypeIdentifiers.Private.AuthorizationCode));
                Assert.AreEqual(0, inventory.Count(entry =>
                    entry.Type is OpenIddictConstants.TokenTypeIdentifiers.AccessToken or
                        OpenIddictConstants.TokenTypeIdentifiers.IdentityToken or
                        OpenIddictConstants.TokenTypeIdentifiers.RefreshToken),
                    "The token-entry creation performed before the injected association failure must roll back.");
                var codeEntry = inventory.Single(entry =>
                    entry.Type == OpenIddictConstants.TokenTypeIdentifiers.Private.AuthorizationCode);
                Assert.AreEqual(OpenIddictConstants.Statuses.Valid, codeEntry.Status,
                    "The authorization code redemption must roll back with the failed token issuance.");
            }

            var afterFailure = await GetAssociationsAsync(factory.Services);
            Assert.AreEqual(1, afterFailure.Count);
            Assert.AreEqual(
                OpenIddictConstants.TokenTypeIdentifiers.Private.AuthorizationCode,
                afterFailure[0].TokenType);

            // Reusing the same authorization code proves its redemption and all
            // token-entry changes were rolled back with the failed association.
            using var retry = await ExchangeCodeAsync(client, code, verifier);
            var retryBody = await retry.Content.ReadAsStringAsync();
            Assert.AreEqual(HttpStatusCode.OK, retry.StatusCode, retryBody);
            var afterRetry = await GetAssociationsAsync(factory.Services);
            CollectionAssert.AreEquivalent(
                new[]
                {
                    OpenIddictConstants.TokenTypeIdentifiers.Private.AuthorizationCode,
                    OpenIddictConstants.TokenTypeIdentifiers.AccessToken,
                    OpenIddictConstants.TokenTypeIdentifiers.IdentityToken,
                    OpenIddictConstants.TokenTypeIdentifiers.RefreshToken
                },
                afterRetry.Select(entry => entry.TokenType).ToArray());
        }
        finally
        {
            await DropDatabaseAsync(database);
        }
    }

    [TestMethod]
    public async Task AppOnlyLogout_RevokesOnlyTargetRefreshFamilyButLeavesDefaultJwtEntriesUsable()
    {
        var database = await CreateDatabaseAsync();
        try
        {
            using var factory = CreateFactory(database.ConnectionString);
            using var firstClient = CreateClient(factory);
            using var secondClient = CreateClient(factory);

            const string firstVerifier = "verifier-app-logout-session-one-0123456789";
            const string secondVerifier = "verifier-app-logout-session-two-0123456789";

            await SignInAsync(firstClient, AuthorizeUrl("openid offline_access", firstVerifier, "app-logout-one"));
            var firstTokens = await AuthorizeAndExchangeAsync(firstClient, firstVerifier, approveConsent: true);

            await SignInAsync(secondClient, AuthorizeUrl("openid offline_access", secondVerifier, "app-logout-two"));
            var secondTokens = await AuthorizeAndExchangeAsync(secondClient, secondVerifier, approveConsent: false);

            var firstSid = ExtractJwtSid(firstTokens.IdToken);
            var secondSid = ExtractJwtSid(secondTokens.IdToken);
            Assert.IsFalse(string.IsNullOrWhiteSpace(firstSid));
            Assert.IsFalse(string.IsNullOrWhiteSpace(secondSid));
            Assert.AreNotEqual(firstSid, secondSid);

            Guid firstSessionId;
            Guid secondSessionId;
            Guid firstFamilyId;
            Guid secondFamilyId;
            string clientApplicationId;

            using (var scope = factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AuthGatewayDbContext>();
                var client = await db.OidcClients.SingleAsync(c => c.ClientId == ClientId);
                var grant = await db.ClientGrants.SingleAsync(g => g.OidcClientId == client.Id);
                var firstSession = await db.OpSessions.SingleAsync(s =>
                    s.SessionIdHash == CentralSession.Hash(firstSid!));
                var secondSession = await db.OpSessions.SingleAsync(s =>
                    s.SessionIdHash == CentralSession.Hash(secondSid!));
                var firstFamily = await db.RefreshTokenFamilies.SingleAsync(f =>
                    f.ClientGrantId == grant.Id && f.OpSessionId == firstSession.Id);
                var secondFamily = await db.RefreshTokenFamilies.SingleAsync(f =>
                    f.ClientGrantId == grant.Id && f.OpSessionId == secondSession.Id);
                var applications = scope.ServiceProvider.GetRequiredService<IOpenIddictApplicationManager>();
                var application = await applications.FindByClientIdAsync(ClientId)
                    ?? throw new AssertFailedException("The development OpenIddict application was not found.");

                firstSessionId = firstSession.Id;
                secondSessionId = secondSession.Id;
                firstFamilyId = firstFamily.Id;
                secondFamilyId = secondFamily.Id;
                clientApplicationId = await applications.GetIdAsync(application)
                    ?? throw new AssertFailedException("The development OpenIddict application has no id.");
            }

            await AppOnlyLogoutAsync(firstClient);

            using (var scope = factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AuthGatewayDbContext>();
                var firstSession = await db.OpSessions.SingleAsync(s => s.Id == firstSessionId);
                var secondSession = await db.OpSessions.SingleAsync(s => s.Id == secondSessionId);
                var firstFamily = await db.RefreshTokenFamilies.SingleAsync(f => f.Id == firstFamilyId);
                var secondFamily = await db.RefreshTokenFamilies.SingleAsync(f => f.Id == secondFamilyId);

                Assert.AreEqual(OpSessionState.Active, firstSession.State,
                    "App-only logout must leave the central OP session active.");
                Assert.AreEqual(OpSessionState.Active, secondSession.State);
                Assert.AreEqual(RefreshFamilyState.Revoked, firstFamily.State);
                Assert.AreEqual(RefreshFamilyState.Active, secondFamily.State);
            }

            using (var scope = factory.Services.CreateScope())
            {
                var tokens = scope.ServiceProvider.GetRequiredService<IOpenIddictTokenManager>();
                var inventory = await GetTokenInventoryAsync(tokens);
                var accessEntries = inventory.Where(entry =>
                    entry.Type == OpenIddictConstants.TokenTypeIdentifiers.AccessToken &&
                    entry.ApplicationId == clientApplicationId).ToList();
                var identityEntries = inventory.Where(entry =>
                    entry.Type == OpenIddictConstants.TokenTypeIdentifiers.IdentityToken &&
                    entry.ApplicationId == clientApplicationId).ToList();
                var refreshEntries = inventory.Where(entry =>
                    entry.Type == OpenIddictConstants.TokenTypeIdentifiers.RefreshToken &&
                    entry.ApplicationId == clientApplicationId).ToList();

                Assert.AreEqual(2, accessEntries.Count);
                Assert.AreEqual(2, identityEntries.Count);
                Assert.AreEqual(2, refreshEntries.Count);
                Assert.IsTrue(accessEntries.All(entry =>
                    entry.Status == OpenIddictConstants.Statuses.Valid),
                    "The session-specific sid filter cannot revoke default access-token entries when their payload is null.");
                Assert.IsTrue(identityEntries.All(entry =>
                    entry.Status == OpenIddictConstants.Statuses.Valid));
                Assert.IsTrue(refreshEntries.All(entry =>
                    entry.Status == OpenIddictConstants.Statuses.Valid),
                    "The domain refresh-family state, not the OpenIddict token entry, rejects the logged-out session's refresh token.");
            }

            using (var firstRefresh = await RefreshAsync(firstClient, firstTokens.RefreshToken))
            {
                Assert.AreEqual(HttpStatusCode.BadRequest, firstRefresh.StatusCode,
                    "The target session's domain refresh family must reject its refresh token.");
            }

            using (var secondRefresh = await RefreshAsync(secondClient, secondTokens.RefreshToken))
            {
                Assert.AreEqual(HttpStatusCode.OK, secondRefresh.StatusCode,
                    await secondRefresh.Content.ReadAsStringAsync());
            }

            using (var firstUserInfo = await GetUserInfoAsync(firstClient, firstTokens.AccessToken))
            {
                Assert.AreEqual(HttpStatusCode.OK, firstUserInfo.StatusCode,
                    "The target session's access JWT remains accepted after app-only logout because its default token entry payload is null.");
            }

            using (var secondUserInfo = await GetUserInfoAsync(secondClient, secondTokens.AccessToken))
            {
                Assert.AreEqual(HttpStatusCode.OK, secondUserInfo.StatusCode,
                    "The unrelated session remains usable after app-only logout.");
            }
        }
        finally
        {
            await DropDatabaseAsync(database);
        }
    }

    private static async Task AppOnlyLogoutAsync(HttpClient client)
    {
        var logoutUrl = "/connect/logout?client_id=" + ClientId +
            "&post_logout_redirect_uri=" + Uri.EscapeDataString(PostLogoutRedirectUri) + "&state=app-only";
        var confirmation = await client.GetStringAsync(logoutUrl);
        var antiforgery = Regex.Match(confirmation,
            "name=\\\"__RequestVerificationToken\\\" value=\\\"([^\\\"]+)\\\"").Groups[1].Value;
        Assert.IsFalse(string.IsNullOrEmpty(antiforgery), "Logout confirmation did not render an antiforgery token.");

        using var response = await client.PostAsync("/connect/logout", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = antiforgery,
                ["client_id"] = ClientId,
                ["post_logout_redirect_uri"] = PostLogoutRedirectUri,
                ["state"] = "app-only",
                ["scope"] = "app"
            }));
        Assert.AreEqual(HttpStatusCode.Redirect, response.StatusCode,
            await response.Content.ReadAsStringAsync());
    }

    private static async Task<HttpResponseMessage> GetUserInfoAsync(HttpClient client, string accessToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/connect/userinfo");
        request.Headers.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);
        return await client.SendAsync(request);
    }

    private static WebApplicationFactory<Program> CreateFactory(string connectionString) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("ConnectionStrings:auth-gateway-db", connectionString);
            builder.UseSetting("Issuer:Uri", "http://localhost/");
            builder.UseSetting("Issuer:DevelopmentAccountPassword", DevPassword);
            builder.UseSetting("Issuer:DevelopmentClient:ClientId", ClientId);
            builder.UseSetting("Issuer:DevelopmentClient:ClientSecret", ClientSecret);
            builder.UseSetting("Issuer:DevelopmentClient:RedirectUri", RedirectUri);
            builder.UseSetting("Issuer:DevelopmentClient:PostLogoutRedirectUri", PostLogoutRedirectUri);
            builder.UseSetting("Issuer:DevelopmentClient:OfflineAccessCredentialed", "true");
            builder.ConfigureTestServices(services =>
            {
                services.AddHttpContextAccessor();
                services.AddScoped<TestTokenEntryAssociationProbe>();
                services.AddTransient<IStartupFilter, TestTokenGenerationTransactionStartupFilter>();
                services.PostConfigure<OpenIddictServerOptions>(options =>
                    options.Handlers.Add(
                        OpenIddictServerHandlerDescriptor.CreateBuilder<OpenIddictServerEvents.GenerateTokenContext>()
                            .UseScopedHandler<TestTokenEntryAssociationProbe>()
                            .SetOrder(OpenIddictServerHandlers.Protection.CreateTokenEntry.Descriptor.Order + 500)
                            .SetType(OpenIddictServerHandlerType.Custom)
                            .Build()));
            });
        });

    private static HttpClient CreateClient(WebApplicationFactory<Program> factory) =>
        factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true
        });

    private static string AuthorizeUrl(string scope, string verifier, string state)
    {
        var challenge = Base64UrlEncoder.Encode(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));
        var query = new Dictionary<string, string>
        {
            ["response_type"] = "code",
            ["client_id"] = ClientId,
            ["redirect_uri"] = RedirectUri,
            ["scope"] = scope,
            ["state"] = state,
            ["nonce"] = "nonce-" + state,
            ["code_challenge"] = challenge,
            ["code_challenge_method"] = "S256"
        };
        return "/connect/authorize?" + string.Join("&",
            query.Select(p => $"{p.Key}={Uri.EscapeDataString(p.Value)}"));
    }

    private static async Task SignInAsync(HttpClient client, string returnUrl)
    {
        var login = await client.GetStringAsync("/login?returnUrl=" + Uri.EscapeDataString(returnUrl));
        var antiforgery = Regex.Match(login,
            "name=\"__RequestVerificationToken\" value=\"([^\"]+)\"").Groups[1].Value;
        Assert.IsFalse(string.IsNullOrEmpty(antiforgery), "Login page did not render an antiforgery token.");

        using var response = await client.PostAsync("/login", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = antiforgery,
                ["returnUrl"] = returnUrl,
                ["username"] = "developer",
                ["password"] = DevPassword
            }));
        Assert.AreEqual(HttpStatusCode.Redirect, response.StatusCode,
            await response.Content.ReadAsStringAsync());
    }

    private static async Task<TokenSet> AuthorizeAndExchangeAsync(
        HttpClient client, string verifier, bool approveConsent)
    {
        const string requestedScope = "openid offline_access";
        var authorize = await client.GetAsync(AuthorizeUrl(requestedScope, verifier, "token-scope"));
        Assert.AreEqual(HttpStatusCode.Redirect, authorize.StatusCode,
            await authorize.Content.ReadAsStringAsync());
        var location = authorize.Headers.Location!.ToString();

        string code;
        if (location.Contains("/consent?returnUrl=", StringComparison.Ordinal))
        {
            Assert.IsTrue(approveConsent, "Consent was requested when the test expected remembered consent.");
            var consentPage = await client.GetStringAsync(location);
            var antiforgery = Regex.Match(consentPage,
                "name=\"__RequestVerificationToken\" value=\"([^\"]+)\"").Groups[1].Value;
            var returnUrl = ParseQuery(location)["returnUrl"];
            using var decision = await client.PostAsync("/consent", new FormUrlEncodedContent(
                new Dictionary<string, string>
                {
                    ["__RequestVerificationToken"] = antiforgery,
                    ["returnUrl"] = returnUrl,
                    ["decision"] = "approve"
                }));
            Assert.AreEqual(HttpStatusCode.Redirect, decision.StatusCode);
            code = await GetCodeAsync(client, requestedScope, verifier);
        }
        else
        {
            Assert.IsFalse(approveConsent, "The first browser session should have required offline-access consent.");
            Assert.IsTrue(location.StartsWith(RedirectUri, StringComparison.Ordinal), location);
            code = ParseQuery(location)["code"];
        }

        using var tokenResponse = await client.PostAsync("/connect/token", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["grant_type"] = "authorization_code",
                ["client_id"] = ClientId,
                ["client_secret"] = ClientSecret,
                ["code"] = code,
                ["redirect_uri"] = RedirectUri,
                ["code_verifier"] = verifier
            }));
        var body = await tokenResponse.Content.ReadAsStringAsync();
        Assert.AreEqual(HttpStatusCode.OK, tokenResponse.StatusCode, body);
        using var json = JsonDocument.Parse(body);
        return new TokenSet(
            code,
            json.RootElement.GetProperty("access_token").GetString()!,
            json.RootElement.GetProperty("id_token").GetString()!,
            json.RootElement.GetProperty("refresh_token").GetString()!);
    }

    private static async Task<string> AuthorizeForCodeAsync(
        HttpClient client, string verifier, string state)
    {
        const string scope = "openid offline_access";
        var authorize = await client.GetAsync(AuthorizeUrl(scope, verifier, state));
        Assert.AreEqual(HttpStatusCode.Redirect, authorize.StatusCode,
            await authorize.Content.ReadAsStringAsync());
        var location = authorize.Headers.Location!.ToString();
        if (location.Contains("/consent?returnUrl=", StringComparison.Ordinal))
        {
            var page = await client.GetStringAsync(location);
            var antiforgery = Regex.Match(page,
                "name=\\\"__RequestVerificationToken\\\" value=\\\"([^\\\"]+)\\\"").Groups[1].Value;
            var returnUrl = ParseQuery(location)["returnUrl"];
            using var decision = await client.PostAsync("/consent", new FormUrlEncodedContent(
                new Dictionary<string, string>
                {
                    ["__RequestVerificationToken"] = antiforgery,
                    ["returnUrl"] = returnUrl,
                    ["decision"] = "approve"
                }));
            Assert.AreEqual(HttpStatusCode.Redirect, decision.StatusCode);
            return await GetCodeAsync(client, scope, verifier);
        }

        Assert.IsTrue(location.StartsWith(RedirectUri, StringComparison.Ordinal), location);
        return ParseQuery(location)["code"];
    }

    private static Task<HttpResponseMessage> ExchangeCodeAsync(
        HttpClient client, string code, string verifier) =>
        client.PostAsync("/connect/token", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "authorization_code",
            ["client_id"] = ClientId,
            ["client_secret"] = ClientSecret,
            ["code"] = code,
            ["redirect_uri"] = RedirectUri,
            ["code_verifier"] = verifier
        }));

    private static async Task<IReadOnlyList<TokenAssociationSnapshot>> GetAssociationsAsync(
        IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AuthGatewayDbContext>();
        await db.Database.OpenConnectionAsync();
        await using var command = db.Database.GetDbConnection().CreateCommand();
        command.CommandText =
            "SELECT token_id, sid, client_id, token_type, expires_at " +
            "FROM test_token_session_associations ORDER BY token_id";
        await using var reader = await command.ExecuteReaderAsync();
        var entries = new List<TokenAssociationSnapshot>();
        while (await reader.ReadAsync())
        {
            entries.Add(new TokenAssociationSnapshot(
                reader.GetString(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetString(3),
                reader.IsDBNull(4) ? null : reader.GetFieldValue<DateTimeOffset>(4)));
        }
        return entries;
    }

    private static async Task<string> GetCodeAsync(HttpClient client, string scope, string verifier)
    {
        var response = await client.GetAsync(AuthorizeUrl(scope, verifier, "token-scope"));
        Assert.AreEqual(HttpStatusCode.Redirect, response.StatusCode,
            await response.Content.ReadAsStringAsync());
        var location = response.Headers.Location!.ToString();
        Assert.IsTrue(location.StartsWith(RedirectUri, StringComparison.Ordinal), location);
        return ParseQuery(location)["code"];
    }

    private static async Task<HttpResponseMessage> RefreshAsync(HttpClient client, string refreshToken) =>
        await client.PostAsync("/connect/token", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["grant_type"] = "refresh_token",
                ["client_id"] = ClientId,
                ["client_secret"] = ClientSecret,
                ["refresh_token"] = refreshToken
            }));

    private static async Task<IReadOnlyList<TokenSnapshot>> GetTokenInventoryAsync(
        IOpenIddictTokenManager tokens)
    {
        var entries = new List<TokenSnapshot>();
        await foreach (var token in tokens.FindBySubjectAsync(Subject))
        {
            entries.Add(new TokenSnapshot(
                await tokens.GetTypeAsync(token) ?? string.Empty,
                await tokens.GetStatusAsync(token) ?? string.Empty,
                await tokens.GetApplicationIdAsync(token),
                await tokens.GetPayloadAsync(token)));
        }

        return entries;
    }

    private static string? ExtractJwtSid(string token) =>
        ExtractJwtClaim(token, "sid");

    private static string? ExtractJwtClaim(string token, string claimType)
    {
        var segments = token.Split('.');
        if (segments.Length != 3)
        {
            return null;
        }

        using var payload = JsonDocument.Parse(Base64UrlEncoder.DecodeBytes(segments[1]));
        return payload.RootElement.TryGetProperty(claimType, out var claim)
            ? claim.GetString()
            : null;
    }

    private static Dictionary<string, string> ParseQuery(string url)
    {
        var result = new Dictionary<string, string>();
        foreach (var pair in url[(url.IndexOf('?') + 1)..].Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var parts = pair.Split('=', 2);
            result[Uri.UnescapeDataString(parts[0])] =
                parts.Length > 1 ? Uri.UnescapeDataString(parts[1]) : string.Empty;
        }
        return result;
    }

    private static async Task<NpgsqlConnectionStringBuilder> CreateDatabaseAsync()
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionEnvironmentVariable);
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new AssertInconclusiveException(
                $"{ConnectionEnvironmentVariable} must point to an isolated PostgreSQL test server.");
        }

        var database = new NpgsqlConnectionStringBuilder(connectionString)
        {
            Database = "authgateway_token_scope_" + Guid.NewGuid().ToString("N")
        };
        var maintenance = new NpgsqlConnectionStringBuilder(database.ConnectionString)
        {
            Database = "postgres"
        };

        await using var connection = new NpgsqlConnection(maintenance.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand("CREATE DATABASE \"" + database.Database + "\"", connection);
        await command.ExecuteNonQueryAsync();
        await InitializeCurrentModelAsync(database.ConnectionString);
        return database;
    }

    private static async Task InitializeCurrentModelAsync(string connectionString)
    {
        var services = new ServiceCollection();
        services.AddDbContext<AuthGatewayDbContext>(options =>
        {
            options.UseNpgsql(connectionString);
            options.UseOpenIddict();
        });

        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AuthGatewayDbContext>();

        // This token-flow probe targets current runtime persistence behavior.
        // EnsureCreated uses the current model; marking its known migrations as
        // applied avoids the separate, already-reported fresh-database migration
        // index-name mismatch. This setup deliberately does not validate migrations.
        await db.Database.EnsureCreatedAsync();
        var migrations = db.Database.GetMigrations().ToArray();

        await db.Database.OpenConnectionAsync();
        var connection = (NpgsqlConnection)db.Database.GetDbConnection();
        await using (var history = new NpgsqlCommand(
            """
            CREATE TABLE IF NOT EXISTS "__EFMigrationsHistory" (
                "MigrationId" character varying(150) NOT NULL,
                "ProductVersion" character varying(32) NOT NULL,
                CONSTRAINT "PK___EFMigrationsHistory" PRIMARY KEY ("MigrationId")
            );
            """, connection))
        {
            await history.ExecuteNonQueryAsync();
        }

        await using var insert = new NpgsqlCommand(
            """
            INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
            VALUES (@migrationId, @productVersion)
            ON CONFLICT ("MigrationId") DO NOTHING;
            """, connection);
        insert.Parameters.AddWithValue("migrationId", string.Empty);
        insert.Parameters.AddWithValue("productVersion", "11.0.1");

        foreach (var migration in migrations)
        {
            insert.Parameters["migrationId"].Value = migration;
            await insert.ExecuteNonQueryAsync();
        }

        // Test-only association table: deliberately not part of the EF model or
        // any production migration. The probe writes through the request DbContext.
        await using var associationTable = new NpgsqlCommand(
            """
            CREATE TABLE test_token_session_associations (
                token_id text PRIMARY KEY,
                sid text NOT NULL,
                client_id text NOT NULL,
                token_type text NOT NULL,
                expires_at timestamp with time zone NULL
            );
            """, connection);
        await associationTable.ExecuteNonQueryAsync();
    }

    private static async Task DropDatabaseAsync(NpgsqlConnectionStringBuilder database)
    {
        var maintenance = new NpgsqlConnectionStringBuilder(database.ConnectionString)
        {
            Database = "postgres"
        };
        await using var connection = new NpgsqlConnection(maintenance.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            "DROP DATABASE IF EXISTS \"" + database.Database + "\" WITH (FORCE)", connection);
        await command.ExecuteNonQueryAsync();
    }

    private sealed record TokenSet(string Code, string AccessToken, string IdToken, string RefreshToken);
    private sealed record TokenSnapshot(string Type, string Status, string? ApplicationId, string? Payload);
    private sealed record TokenAssociationSnapshot(
        string TokenId, string Sid, string ClientId, string TokenType, DateTimeOffset? ExpiresAt);
}
