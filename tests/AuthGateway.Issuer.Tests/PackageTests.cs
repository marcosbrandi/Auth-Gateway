using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using AuthGateway.Domain;
using AuthGateway.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace AuthGateway.Issuer.Tests;

/// <summary>
/// Pre-merge review package for slice 2: logout scope, refresh family,
/// refresh rechecks, validated consent, audit and attempt limiting.
/// </summary>
[TestClass]
public sealed class PackageTests
{
    private const string ClientId = "dev-client";
    private const string ClientSecret = "dev-client-secret-for-tests";
    private const string RedirectUri = "https://client.example/callback";
    private const string PostLogoutRedirectUri = "https://client.example/signed-out";
    private const string DevPassword = "dev-password-for-tests";
    private const string Verifier = "verifier-package-0123456789-abcdefghijklmnopqr";

    private static WebApplicationFactory<Program> CreateFactory() =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("Issuer:Uri", "http://localhost/");
            builder.UseSetting("Issuer:DevelopmentAccountPassword", DevPassword);
            builder.UseSetting("Issuer:DevelopmentClient:ClientId", ClientId);
            builder.UseSetting("Issuer:DevelopmentClient:ClientSecret", ClientSecret);
            builder.UseSetting("Issuer:DevelopmentClient:RedirectUri", RedirectUri);
            builder.UseSetting("Issuer:DevelopmentClient:PostLogoutRedirectUri", PostLogoutRedirectUri);
            builder.UseSetting("Issuer:DevelopmentClient:OfflineAccessCredentialed", "True");
        });

    private static HttpClient CreateClient(WebApplicationFactory<Program> factory) =>
        factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true
        });

    private static string AuthorizeUrl(string scope, string extra = "")
    {
        var challenge = Base64UrlEncoder.Encode(SHA256.HashData(Encoding.ASCII.GetBytes(Verifier)));
        var query = new Dictionary<string, string>
        {
            ["response_type"] = "code",
            ["client_id"] = ClientId,
            ["redirect_uri"] = RedirectUri,
            ["scope"] = scope,
            ["state"] = "state-123",
            ["nonce"] = "nonce-123",
            ["code_challenge"] = challenge,
            ["code_challenge_method"] = "S256"
        };
        return "/connect/authorize?" + string.Join("&",
            query.Select(p => $"{p.Key}={Uri.EscapeDataString(p.Value)}")) + extra;
    }

    private static string AntiforgeryToken(string html) =>
        Regex.Match(html, "name=\"__RequestVerificationToken\" value=\"([^\"]+)\"").Groups[1].Value;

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

    private static async Task SignInAsync(HttpClient client)
    {
        var returnUrl = AuthorizeUrl("openid");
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

    private static async Task<string> GetCodeAsync(HttpClient client, string scope)
    {
        var response = await client.GetAsync(AuthorizeUrl(scope));
        Assert.AreEqual(HttpStatusCode.Redirect, response.StatusCode,
            await response.Content.ReadAsStringAsync());
        var location = response.Headers.Location!.ToString();
        Assert.IsTrue(location.StartsWith(RedirectUri, StringComparison.Ordinal), location);
        return ParseQuery(location)["code"];
    }

    private static async Task<JsonDocument> ExchangeCodeOkAsync(HttpClient client, string code)
    {
        var response = await client.PostAsync("/connect/token", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["grant_type"] = "authorization_code",
                ["client_id"] = ClientId,
                ["client_secret"] = ClientSecret,
                ["code"] = code,
                ["redirect_uri"] = RedirectUri,
                ["code_verifier"] = Verifier
            }));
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

    /// <summary>Signs in, approves offline consent if asked, returns a refresh token.</summary>
    private static async Task<string> OfflineRefreshTokenAsync(HttpClient client)
    {
        await SignInAsync(client);
        var authorize = await client.GetAsync(AuthorizeUrl("openid offline_access"));
        var location = authorize.Headers.Location!.ToString();
        if (location.Contains("/consent?returnUrl="))
        {
            var consentPage = await client.GetStringAsync(location);
            var decision = await client.PostAsync("/consent", new FormUrlEncodedContent(
                new Dictionary<string, string>
                {
                    ["__RequestVerificationToken"] = AntiforgeryToken(consentPage),
                    ["returnUrl"] = ParseQuery(location)["returnUrl"],
                    ["decision"] = "approve"
                }));
            Assert.AreEqual(HttpStatusCode.Redirect, decision.StatusCode);
        }
        var code = await GetCodeAsync(client, "openid offline_access");
        using var tokens = await ExchangeCodeOkAsync(client, code);
        return tokens.RootElement.GetProperty("refresh_token").GetString()!;
    }

    private static async Task LogoutAsync(HttpClient client, string scope, string? postLogout = null)
    {
        var logoutUrl = "/connect/logout?client_id=" + ClientId +
            "&post_logout_redirect_uri=" + Uri.EscapeDataString(PostLogoutRedirectUri) + "&state=bye";
        var confirmation = await client.GetStringAsync(logoutUrl);
        var response = await client.PostAsync("/connect/logout", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = AntiforgeryToken(confirmation),
                ["client_id"] = ClientId,
                ["post_logout_redirect_uri"] = postLogout ?? PostLogoutRedirectUri,
                ["state"] = "bye",
                ["scope"] = scope
            }));
        // A tampered post-logout URI may be rejected outright by OpenIddict
        // request validation (400, fail-closed) or ignored by the handler
        // (200 signed-out page); both are safe, an open redirect is not.
        Assert.IsTrue(
            response.StatusCode is HttpStatusCode.Redirect or HttpStatusCode.OK ||
            (postLogout is not null && response.StatusCode is HttpStatusCode.BadRequest),
            await response.Content.ReadAsStringAsync());
        if (postLogout is not null)
        {
            // A tampered post-logout URI is never honored: no redirect to it,
            // whether OpenIddict or the handler rejects/ignores it.
            Assert.IsTrue(response.Headers.Location is null ||
                          !response.Headers.Location.ToString()
                              .StartsWith(postLogout, StringComparison.Ordinal));
        }
    }

    [TestMethod]
    public async Task LogoutScopes_AppOnlyKeepsOtherDevice_EverywhereEndsAllSessions()
    {
        using var factory = CreateFactory();
        using var first = CreateClient(factory);
        using var second = CreateClient(factory);
        var firstRefresh = await OfflineRefreshTokenAsync(first);
        var secondRefresh = await OfflineRefreshTokenAsync(second);

        // App-only in the first browser: its refresh dies, the second
        // device keeps working for the same client.
        await LogoutAsync(first, "app");
        Assert.AreEqual(HttpStatusCode.BadRequest, (await RefreshAsync(first, firstRefresh)).StatusCode);
        var secondRefreshed = await RefreshAsync(second, secondRefresh);
        Assert.AreEqual(HttpStatusCode.OK, secondRefreshed.StatusCode,
            await secondRefreshed.Content.ReadAsStringAsync());
        using var secondJson = JsonDocument.Parse(await secondRefreshed.Content.ReadAsStringAsync());
        secondRefresh = secondJson.RootElement.GetProperty("refresh_token").GetString()!;
        // Central session of the first browser survived app-only sign-out.
        _ = await GetCodeAsync(first, "openid");

        // Everywhere from the second browser ends every central session.
        await LogoutAsync(second, "everywhere");
        foreach (var browser in new[] { first, second })
        {
            var after = await browser.GetAsync(AuthorizeUrl("openid"));
            Assert.AreEqual(HttpStatusCode.Redirect, after.StatusCode);
            StringAssert.Contains(
                Uri.UnescapeDataString(after.Headers.Location!.ToString()), "/login?returnUrl=");
        }
        Assert.AreEqual(HttpStatusCode.BadRequest, (await RefreshAsync(second, secondRefresh)).StatusCode);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AuthGatewayDbContext>();
        Assert.AreEqual(0, await db.OpSessions.CountAsync(s => s.State == OpSessionState.Active));
        Assert.AreEqual(0, await db.RefreshTokenFamilies.CountAsync(f => f.State == RefreshFamilyState.Active));
        Assert.IsTrue(await db.LogoutDeliveries.CountAsync() >= 2,
            "App-only and everywhere sign-out each record a logout delivery.");
        Assert.IsTrue(await db.SecurityAuditEvents.AnyAsync(e => e.EventType == "sign-out-everywhere"));

        // Signing out everywhere is not revoking future sign-in.
        await SignInAsync(first);
        _ = await GetCodeAsync(first, "openid");
    }

    [TestMethod]
    public async Task RefreshReplay_RevokesSuccessorAndFamily()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory);
        var refresh = await OfflineRefreshTokenAsync(client);

        var rotatedResponse = await RefreshAsync(client, refresh);
        Assert.AreEqual(HttpStatusCode.OK, rotatedResponse.StatusCode);
        using var rotatedJson = JsonDocument.Parse(await rotatedResponse.Content.ReadAsStringAsync());
        var successor = rotatedJson.RootElement.GetProperty("refresh_token").GetString()!;

        Assert.AreEqual(HttpStatusCode.BadRequest, (await RefreshAsync(client, refresh)).StatusCode);
        // The successor issued from the consumed token dies with the family.
        Assert.AreEqual(HttpStatusCode.BadRequest, (await RefreshAsync(client, successor)).StatusCode);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AuthGatewayDbContext>();
        var family = await db.RefreshTokenFamilies.SingleAsync();
        Assert.AreEqual(RefreshFamilyState.Revoked, family.State);
        Assert.IsTrue(await db.SecurityAuditEvents.AnyAsync(e => e.EventType == "refresh-replay"));
    }

    [TestMethod]
    public async Task RefreshRecheck_ConsentRevokedStopsRefresh()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory);
        var refresh = await OfflineRefreshTokenAsync(client);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AuthGatewayDbContext>();
            var consent = await db.UserConsents.SingleAsync();
            consent.Status = ConsentStatus.Revoked;
            consent.RevokedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync();
        }
        Assert.AreEqual(HttpStatusCode.BadRequest, (await RefreshAsync(client, refresh)).StatusCode);
    }

    [TestMethod]
    public async Task RefreshRecheck_ClientAccessRemovedStopsRefresh()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory);
        var refresh = await OfflineRefreshTokenAsync(client);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AuthGatewayDbContext>();
            // The client becomes assignment-closed and this account has no
            // assignment: refresh must stop (item 6).
            var other = new Account { Subject = "someone-else", Status = AccountStatus.Active };
            db.Accounts.Add(other);
            var oidcClient = await db.OidcClients.SingleAsync();
            db.ClientAssignments.Add(new ClientAssignment
            {
                AccountId = other.Id,
                OidcClientId = oidcClient.Id,
                Status = AssignmentStatus.Active
            });
            await db.SaveChangesAsync();
        }
        Assert.AreEqual(HttpStatusCode.BadRequest, (await RefreshAsync(client, refresh)).StatusCode);
    }

    [TestMethod]
    public async Task RefreshRecheck_NarrowedGrantCeilingStopsRefresh()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory);
        var refresh = await OfflineRefreshTokenAsync(client);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AuthGatewayDbContext>();
            var grant = await db.ClientGrants.SingleAsync();
            grant.State = GrantState.Narrowed;
            grant.ScopeCeiling = "openid";
            await db.SaveChangesAsync();
        }
        Assert.AreEqual(HttpStatusCode.BadRequest, (await RefreshAsync(client, refresh)).StatusCode);
        // Inside the remaining ceiling the narrowed grant still serves.
        _ = await GetCodeAsync(client, "openid");
    }

    [TestMethod]
    public async Task RefreshFamily_AbsoluteCeilingStopsRotation()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory);
        var refresh = await OfflineRefreshTokenAsync(client);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AuthGatewayDbContext>();
            var family = await db.RefreshTokenFamilies.SingleAsync();
            Assert.IsTrue(family.AbsoluteExpiresAt - family.CreatedAt <= TimeSpan.FromDays(7));
            family.AbsoluteExpiresAt = DateTimeOffset.UtcNow.AddMinutes(-1);
            await db.SaveChangesAsync();
        }
        Assert.AreEqual(HttpStatusCode.BadRequest, (await RefreshAsync(client, refresh)).StatusCode);
        using var scope2 = factory.Services.CreateScope();
        var db2 = scope2.ServiceProvider.GetRequiredService<AuthGatewayDbContext>();
        Assert.AreEqual(RefreshFamilyState.Expired,
            (await db2.RefreshTokenFamilies.SingleAsync()).State);
    }

    [TestMethod]
    public async Task SilentSso_PromptNone_AndNoRefreshWithoutOfflineAccess()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory);
        await SignInAsync(client);

        // Session renewal inside the central ceiling is silent SSO.
        var silent = await client.GetAsync(AuthorizeUrl("openid profile", "&prompt=none"));
        Assert.AreEqual(HttpStatusCode.Redirect, silent.StatusCode);
        var location = silent.Headers.Location!.ToString();
        Assert.IsTrue(location.StartsWith(RedirectUri, StringComparison.Ordinal), location);
        using var tokens = await ExchangeCodeOkAsync(client, ParseQuery(location)["code"]);
        Assert.IsFalse(tokens.RootElement.TryGetProperty("refresh_token", out _),
            "No refresh token without offline_access.");

        using var anonymous = CreateClient(factory);
        var denied = await anonymous.GetAsync(AuthorizeUrl("openid", "&prompt=none"));
        Assert.AreEqual(HttpStatusCode.Redirect, denied.StatusCode);
        Assert.AreEqual("login_required", ParseQuery(denied.Headers.Location!.ToString())["error"]);
    }

    [TestMethod]
    public async Task PromptConsent_ForcesPage_MaxAgeForcesSignIn()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory);
        _ = await OfflineRefreshTokenAsync(client);

        // Consent is remembered, but prompt=consent asks again.
        var authorize = await client.GetAsync(AuthorizeUrl("openid offline_access", "&prompt=consent"));
        Assert.AreEqual(HttpStatusCode.Redirect, authorize.StatusCode);
        var consentLocation = authorize.Headers.Location!.ToString();
        StringAssert.Contains(consentLocation, "/consent?returnUrl=");
        var consentPage = await client.GetStringAsync(consentLocation);
        var decision = await client.PostAsync("/consent", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = AntiforgeryToken(consentPage),
                ["returnUrl"] = ParseQuery(consentLocation)["returnUrl"],
                ["decision"] = "approve"
            }));
        Assert.AreEqual(HttpStatusCode.Redirect, decision.StatusCode);
        var resumed = await client.GetAsync(decision.Headers.Location!.ToString());
        Assert.IsTrue(resumed.Headers.Location!.ToString()
            .StartsWith(RedirectUri, StringComparison.Ordinal));

        var stale = await client.GetAsync(AuthorizeUrl("openid", "&max_age=0"));
        Assert.AreEqual(HttpStatusCode.Redirect, stale.StatusCode);
        StringAssert.Contains(
            Uri.UnescapeDataString(stale.Headers.Location!.ToString()), "/login?returnUrl=");
    }

    [TestMethod]
    public async Task Consent_TamperedReturnUrlRecordsNothing()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory);
        await SignInAsync(client);
        var authorize = await client.GetAsync(AuthorizeUrl("openid offline_access"));
        var consentLocation = authorize.Headers.Location!.ToString();
        var consentPage = await client.GetStringAsync(consentLocation);
        // The inner authorize query stays escaped after one decode of the
        // outer returnUrl, so the tamper must replace the escaped form.
        var tampered = ParseQuery(consentLocation)["returnUrl"]
            .Replace(Uri.EscapeDataString(RedirectUri),
                Uri.EscapeDataString("https://evil.example/callback"));
        StringAssert.Contains(tampered,
            Uri.EscapeDataString("https://evil.example/callback"));
        var decision = await client.PostAsync("/consent", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = AntiforgeryToken(consentPage),
                ["returnUrl"] = tampered,
                ["decision"] = "approve"
            }));
        Assert.AreEqual(HttpStatusCode.BadRequest, decision.StatusCode);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AuthGatewayDbContext>();
        Assert.AreEqual(0, await db.UserConsents.CountAsync());
    }

    [TestMethod]
    public async Task PostLogoutRedirect_TamperedUriIsIgnored()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory);
        await SignInAsync(client);
        await LogoutAsync(client, "app", postLogout: "https://evil.example/signed-out");
    }

    [TestMethod]
    public async Task LoginAttempts_RateLimitedPerAccount_AndAudited()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory);
        HttpStatusCode last = HttpStatusCode.OK;
        for (var attempt = 0; attempt < 11; attempt++)
        {
            var login = await client.GetStringAsync("/login?returnUrl=" +
                Uri.EscapeDataString(AuthorizeUrl("openid")));
            var response = await client.PostAsync("/login", new FormUrlEncodedContent(
                new Dictionary<string, string>
                {
                    ["__RequestVerificationToken"] = AntiforgeryToken(login),
                    ["returnUrl"] = AuthorizeUrl("openid"),
                    ["username"] = "developer",
                    ["password"] = "wrong-password"
                }));
            last = response.StatusCode;
        }
        Assert.AreEqual(HttpStatusCode.TooManyRequests, last);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AuthGatewayDbContext>();
        Assert.IsTrue(await db.SecurityAuditEvents.AnyAsync(
            e => e.EventType == "sign-in" && e.Outcome == "failed"));
        Assert.IsTrue(await db.SecurityAuditEvents.AnyAsync(
            e => e.EventType == "sign-in" && e.Outcome == "rate-limited"));
    }
}
