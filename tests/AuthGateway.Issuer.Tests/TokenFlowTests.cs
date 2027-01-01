using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using AuthGateway.Domain;
using AuthGateway.Infrastructure;
using AuthGateway.Issuer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

[assembly: DoNotParallelize]

namespace AuthGateway.Issuer.Tests;

[TestClass]
public sealed class TokenFlowTests
{
    private const string ClientId = "dev-client";
    private const string ClientSecret = "dev-client-secret-for-tests";
    private const string RedirectUri = "https://client.example/callback";
    private const string PostLogoutRedirectUri = "https://client.example/signed-out";
    private const string DevPassword = "dev-password-for-tests";

    private static WebApplicationFactory<Program> CreateFactory(bool offlineCredentialed = true) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("Issuer:Uri", "http://localhost/");
            builder.UseSetting("Issuer:DevelopmentAccountPassword", DevPassword);
            builder.UseSetting("Issuer:DevelopmentClient:ClientId", ClientId);
            builder.UseSetting("Issuer:DevelopmentClient:ClientSecret", ClientSecret);
            builder.UseSetting("Issuer:DevelopmentClient:RedirectUri", RedirectUri);
            builder.UseSetting("Issuer:DevelopmentClient:PostLogoutRedirectUri", PostLogoutRedirectUri);
            builder.UseSetting("Issuer:DevelopmentClient:OfflineAccessCredentialed",
                offlineCredentialed.ToString());
        });

    private static HttpClient CreateClient(WebApplicationFactory<Program> factory) =>
        factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true
        });

    private static string AuthorizeUrl(string scope, string verifier, string state = "state-123")
    {
        var challenge = Base64UrlEncoder.Encode(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));
        var query = new Dictionary<string, string>
        {
            ["response_type"] = "code",
            ["client_id"] = ClientId,
            ["redirect_uri"] = RedirectUri,
            ["scope"] = scope,
            ["state"] = state,
            ["nonce"] = "nonce-123",
            ["code_challenge"] = challenge,
            ["code_challenge_method"] = "S256"
        };
        return "/connect/authorize?" + string.Join("&",
            query.Select(p => $"{p.Key}={Uri.EscapeDataString(p.Value)}"));
    }

    private static string AntiforgeryToken(string html) =>
        Regex.Match(html, "name=\"__RequestVerificationToken\" value=\"([^\"]+)\"").Groups[1].Value;

    private static async Task SignInAsync(HttpClient client, string returnUrl)
    {
        var login = await client.GetStringAsync("/login?returnUrl=" + Uri.EscapeDataString(returnUrl));
        var response = await client.PostAsync("/login", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = AntiforgeryToken(login),
                ["returnUrl"] = returnUrl,
                ["username"] = "developer",
                ["password"] = DevPassword
            }));
        Assert.AreEqual(HttpStatusCode.Redirect, response.StatusCode,
            await response.Content.ReadAsStringAsync());
    }

    private static async Task<string> GetCodeAsync(HttpClient client, string scope, string verifier)
    {
        var response = await client.GetAsync(AuthorizeUrl(scope, verifier));
        Assert.AreEqual(HttpStatusCode.Redirect, response.StatusCode,
            await response.Content.ReadAsStringAsync());
        var location = response.Headers.Location!.ToString();
        Assert.IsTrue(location.StartsWith(RedirectUri, StringComparison.Ordinal), location);
        var query = ParseQuery(location);
        Assert.AreEqual("state-123", query["state"]);
        return query["code"];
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

    private static async Task<HttpResponseMessage> ExchangeCodeAsync(
        HttpClient client, string code, string verifier) =>
        await client.PostAsync("/connect/token", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["grant_type"] = "authorization_code",
                ["client_id"] = ClientId,
                ["client_secret"] = ClientSecret,
                ["code"] = code,
                ["redirect_uri"] = RedirectUri,
                ["code_verifier"] = verifier
            }));

    private static async Task<JsonDocument> ExchangeCodeOkAsync(HttpClient client, string code, string verifier)
    {
        var response = await ExchangeCodeAsync(client, code, verifier);
        var body = await response.Content.ReadAsStringAsync();
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, body);
        return JsonDocument.Parse(body);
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

    [TestMethod]
    public async Task FullFlow_CodeTokensUserInfoAndSingleGrant()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory);
        const string verifier = "verifier-full-flow-0123456789-abcdefghijklmnop";

        // Unauthenticated authorize preserves the request through sign-in.
        var authorize = AuthorizeUrl("openid profile", verifier);
        var challenge = await client.GetAsync(authorize);
        Assert.AreEqual(HttpStatusCode.Redirect, challenge.StatusCode);
        StringAssert.Contains(Uri.UnescapeDataString(challenge.Headers.Location!.ToString()),
            "/login?returnUrl=/connect/authorize");

        await SignInAsync(client, authorize);
        var code = await GetCodeAsync(client, "openid profile", verifier);
        using var tokens = await ExchangeCodeOkAsync(client, code, verifier);
        var root = tokens.RootElement;
        Assert.AreEqual("Bearer", root.GetProperty("token_type").GetString());
        Assert.IsTrue(root.GetProperty("expires_in").GetInt32() <= 300);
        var accessToken = root.GetProperty("access_token").GetString()!;
        var idToken = root.GetProperty("id_token").GetString()!;
        Assert.AreEqual(3, accessToken.Split('.').Length, "Access token must be a JWT.");
        var idClaims = DecodeJwtPayload(idToken);
        Assert.AreEqual("development:developer", idClaims.GetProperty("sub").GetString());
        var idTokenSid = idClaims.GetProperty("sid").GetString();
        Assert.IsFalse(string.IsNullOrWhiteSpace(idTokenSid));
        Assert.AreEqual("nonce-123", idClaims.GetProperty("nonce").GetString());

        using var userInfoRequest = new HttpRequestMessage(HttpMethod.Get, "/connect/userinfo");
        userInfoRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        var userInfo = await client.SendAsync(userInfoRequest);
        Assert.AreEqual(HttpStatusCode.OK, userInfo.StatusCode);
        using var userInfoJson = JsonDocument.Parse(await userInfo.Content.ReadAsStringAsync());
        Assert.AreEqual("development:developer", userInfoJson.RootElement.GetProperty("sub").GetString());
        Assert.AreEqual("developer", userInfoJson.RootElement.GetProperty("name").GetString());

        // Second authorize reuses the central session (SSO) and the single grant.
        var secondCode = await GetCodeAsync(client, "openid profile", verifier);
        using var secondTokens = await ExchangeCodeOkAsync(client, secondCode, verifier);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AuthGatewayDbContext>();
        Assert.AreEqual(1, await db.ClientGrants.CountAsync());
        Assert.AreEqual(1, await db.OpSessions.CountAsync(s => s.State == OpSessionState.Active));
        var session = await db.OpSessions.SingleAsync();
        Assert.AreEqual(session.SessionIdHash, CentralSession.Hash(idTokenSid!));
        var secondIdToken = secondTokens.RootElement.GetProperty("id_token").GetString()!;
        var secondIdClaims = DecodeJwtPayload(secondIdToken);
        var secondIdTokenSid = secondIdClaims.GetProperty("sid").GetString();
        Assert.IsFalse(string.IsNullOrWhiteSpace(secondIdTokenSid));
        Assert.AreEqual(session.SessionIdHash, CentralSession.Hash(secondIdTokenSid!));
        // Idle ceiling runs from last activity (the session was touched by the
        // second authorize), absolute ceiling from authentication.
        Assert.IsTrue(session.IdleExpiresAt - session.LastActivityAt <= TimeSpan.FromHours(8));
        Assert.IsTrue(session.AbsoluteExpiresAt - session.AuthenticatedAt <= TimeSpan.FromDays(7));
    }

    [TestMethod]
    public async Task CodeReplay_AndWrongVerifier_AreRejected()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory);
        const string verifier = "verifier-replay-0123456789-abcdefghijklmnopqrs";
        await SignInAsync(client, AuthorizeUrl("openid", verifier));

        var code = await GetCodeAsync(client, "openid", verifier);
        using var tokens = await ExchangeCodeOkAsync(client, code, verifier);
        var replay = await ExchangeCodeAsync(client, code, verifier);
        Assert.AreEqual(HttpStatusCode.BadRequest, replay.StatusCode);
        StringAssert.Contains(await replay.Content.ReadAsStringAsync(), "invalid_grant");

        var secondCode = await GetCodeAsync(client, "openid", verifier);
        var wrongVerifier = await ExchangeCodeAsync(client, secondCode,
            "wrong-verifier-0123456789-abcdefghijklmnopqrstu");
        Assert.AreEqual(HttpStatusCode.BadRequest, wrongVerifier.StatusCode);
    }

    [TestMethod]
    public async Task OfflineAccess_RequiresConsent_ThenRefreshRotatesWithoutGrace()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory);
        const string verifier = "verifier-offline-0123456789-abcdefghijklmnopqr";
        await SignInAsync(client, AuthorizeUrl("openid offline_access", verifier));

        // Sensitive scope: consent page first, no code yet.
        var authorize = await client.GetAsync(AuthorizeUrl("openid offline_access", verifier));
        Assert.AreEqual(HttpStatusCode.Redirect, authorize.StatusCode);
        var consentLocation = authorize.Headers.Location!.ToString();
        StringAssert.Contains(consentLocation, "/consent?returnUrl=");
        var consentPage = await client.GetStringAsync(consentLocation);
        StringAssert.Contains(consentPage, "Offline access");
        var returnUrl = ParseQuery(consentLocation)["returnUrl"];
        var decision = await client.PostAsync("/consent", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = AntiforgeryToken(consentPage),
                ["returnUrl"] = returnUrl,
                ["decision"] = "approve"
            }));
        Assert.AreEqual(HttpStatusCode.Redirect, decision.StatusCode);

        var code = await GetCodeAsync(client, "openid offline_access", verifier);
        using var tokens = await ExchangeCodeOkAsync(client, code, verifier);
        var refreshToken = tokens.RootElement.GetProperty("refresh_token").GetString()!;

        // Consent is remembered: the next offline authorize needs no page.
        var secondCode = await GetCodeAsync(client, "openid offline_access", verifier);
        using var secondTokens = await ExchangeCodeOkAsync(client, secondCode, verifier);

        var refreshed = await RefreshAsync(client, refreshToken);
        var refreshedBody = await refreshed.Content.ReadAsStringAsync();
        Assert.AreEqual(HttpStatusCode.OK, refreshed.StatusCode, refreshedBody);
        using var refreshedJson = JsonDocument.Parse(refreshedBody);
        var rotated = refreshedJson.RootElement.GetProperty("refresh_token").GetString()!;
        Assert.AreNotEqual(refreshToken, rotated);

        // No grace window: the consumed refresh token is dead.
        var replay = await RefreshAsync(client, refreshToken);
        Assert.AreEqual(HttpStatusCode.BadRequest, replay.StatusCode);
    }

    [TestMethod]
    public async Task OfflineAccess_NotCredentialedClient_IsRejected()
    {
        using var factory = CreateFactory(offlineCredentialed: false);
        using var client = CreateClient(factory);
        const string verifier = "verifier-not-credentialed-0123456789-abcdefghi";
        await SignInAsync(client, AuthorizeUrl("openid offline_access", verifier));
        var response = await client.GetAsync(AuthorizeUrl("openid offline_access", verifier));
        Assert.AreEqual(HttpStatusCode.Redirect, response.StatusCode);
        var location = response.Headers.Location!.ToString();
        Assert.IsTrue(location.StartsWith(RedirectUri, StringComparison.Ordinal), location);
        Assert.AreEqual("invalid_scope", ParseQuery(location)["error"]);
    }

    [TestMethod]
    public async Task ConsentDenied_RedirectsAccessDenied()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory);
        const string verifier = "verifier-denied-0123456789-abcdefghijklmnopqrst";
        await SignInAsync(client, AuthorizeUrl("openid offline_access", verifier));
        var authorize = await client.GetAsync(AuthorizeUrl("openid offline_access", verifier));
        var consentLocation = authorize.Headers.Location!.ToString();
        var consentPage = await client.GetStringAsync(consentLocation);
        var decision = await client.PostAsync("/consent", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = AntiforgeryToken(consentPage),
                ["returnUrl"] = ParseQuery(consentLocation)["returnUrl"],
                ["decision"] = "deny"
            }));
        Assert.AreEqual(HttpStatusCode.Redirect, decision.StatusCode);
        var location = decision.Headers.Location!.ToString();
        Assert.AreEqual("access_denied", ParseQuery(location)["error"]);
        Assert.AreEqual("state-123", ParseQuery(location)["state"]);
    }

    [TestMethod]
    public async Task Logout_ConfirmationAntiforgery_AppOnlyThenEverywhere()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory);
        const string verifier = "verifier-logout-0123456789-abcdefghijklmnopqrstu";
        await SignInAsync(client, AuthorizeUrl("openid offline_access", verifier));
        // Approve consent once.
        var authorize = await client.GetAsync(AuthorizeUrl("openid offline_access", verifier));
        var consentLocation = authorize.Headers.Location!.ToString();
        var consentPage = await client.GetStringAsync(consentLocation);
        await client.PostAsync("/consent", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = AntiforgeryToken(consentPage),
            ["returnUrl"] = ParseQuery(consentLocation)["returnUrl"],
            ["decision"] = "approve"
        }));
        var code = await GetCodeAsync(client, "openid offline_access", verifier);
        using var tokens = await ExchangeCodeOkAsync(client, code, verifier);
        var refreshToken = tokens.RootElement.GetProperty("refresh_token").GetString()!;

        var logoutUrl = "/connect/logout?client_id=" + ClientId +
            "&post_logout_redirect_uri=" + Uri.EscapeDataString(PostLogoutRedirectUri) + "&state=bye";
        // GET only confirms; it never signs out.
        var confirmation = await client.GetStringAsync(logoutUrl);
        StringAssert.Contains(confirmation, "Sign out of this app only");
        StringAssert.Contains(confirmation, "Sign out everywhere");
        _ = await GetCodeAsync(client, "openid", verifier);

        // POST without antiforgery is rejected.
        var forged = await client.PostAsync("/connect/logout", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["client_id"] = ClientId,
                ["post_logout_redirect_uri"] = PostLogoutRedirectUri,
                ["state"] = "bye",
                ["scope"] = "everywhere"
            }));
        Assert.AreEqual(HttpStatusCode.BadRequest, forged.StatusCode);

        // App-only: refresh revoked, central session survives.
        var appOnly = await client.PostAsync("/connect/logout", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = AntiforgeryToken(confirmation),
                ["client_id"] = ClientId,
                ["post_logout_redirect_uri"] = PostLogoutRedirectUri,
                ["state"] = "bye",
                ["scope"] = "app"
            }));
        Assert.AreEqual(HttpStatusCode.Redirect, appOnly.StatusCode);
        Assert.IsTrue(appOnly.Headers.Location!.ToString()
            .StartsWith(PostLogoutRedirectUri, StringComparison.Ordinal));
        Assert.AreEqual(HttpStatusCode.BadRequest, (await RefreshAsync(client, refreshToken)).StatusCode);
        _ = await GetCodeAsync(client, "openid", verifier);

        // Everywhere: central session terminated, authorize needs sign-in again.
        var confirmation2 = await client.GetStringAsync(logoutUrl);
        var everywhere = await client.PostAsync("/connect/logout", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = AntiforgeryToken(confirmation2),
                ["client_id"] = ClientId,
                ["post_logout_redirect_uri"] = PostLogoutRedirectUri,
                ["state"] = "bye",
                ["scope"] = "everywhere"
            }));
        Assert.AreEqual(HttpStatusCode.Redirect, everywhere.StatusCode);
        var after = await client.GetAsync(AuthorizeUrl("openid", verifier));
        Assert.AreEqual(HttpStatusCode.Redirect, after.StatusCode);
        StringAssert.Contains(Uri.UnescapeDataString(after.Headers.Location!.ToString()), "/login?returnUrl=");
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AuthGatewayDbContext>();
        Assert.AreEqual(0, await db.OpSessions.CountAsync(s => s.State == OpSessionState.Active));
    }

    [TestMethod]
    public async Task IdleExpiredSession_RequiresSignInAgain()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory);
        const string verifier = "verifier-idle-0123456789-abcdefghijklmnopqrstuv";
        await SignInAsync(client, AuthorizeUrl("openid", verifier));
        _ = await GetCodeAsync(client, "openid", verifier);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AuthGatewayDbContext>();
            var session = await db.OpSessions.SingleAsync();
            session.IdleExpiresAt = DateTimeOffset.UtcNow.AddMinutes(-1);
            await db.SaveChangesAsync();
        }
        var response = await client.GetAsync(AuthorizeUrl("openid", verifier));
        Assert.AreEqual(HttpStatusCode.Redirect, response.StatusCode);
        StringAssert.Contains(Uri.UnescapeDataString(response.Headers.Location!.ToString()), "/login?returnUrl=");
    }

    [TestMethod]
    public void DevelopmentConfiguration_FailsClosedOutsideDevelopment()
    {
        var withDevAccount = new IssuerOptions
        {
            Uri = "https://auth.example.com/",
            SigningCertificatePath = "signing.pfx",
            EncryptionCertificatePath = "encryption.pfx",
            DevelopmentAccountPassword = "secret"
        };
        Assert.ThrowsExactly<InvalidOperationException>(() => withDevAccount.Validate(false, "Host=db"));
        var withDevClient = new IssuerOptions
        {
            Uri = "https://auth.example.com/",
            SigningCertificatePath = "signing.pfx",
            EncryptionCertificatePath = "encryption.pfx",
            DevelopmentClient = new DevelopmentClientOptions
            {
                ClientId = "x",
                ClientSecret = "y",
                RedirectUri = "https://client.example/callback"
            }
        };
        Assert.ThrowsExactly<InvalidOperationException>(() => withDevClient.Validate(false, "Host=db"));
    }

    private static JsonElement DecodeJwtPayload(string jwt)
    {
        var payload = jwt.Split('.')[1];
        var json = Encoding.UTF8.GetString(Base64UrlEncoder.DecodeBytes(payload));
        return JsonDocument.Parse(json).RootElement.Clone();
    }
}
