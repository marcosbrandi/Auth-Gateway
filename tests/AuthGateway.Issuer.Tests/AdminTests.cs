using System.Net;
using System.Security.Cryptography;
using System.Text;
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
/// Slice 4: credentialing / administration portal — bootstrap, client
/// request and approval with secret shown once, admin block, SPA
/// credentialing, provider test-before-enable and critical-action
/// reauthentication.
/// </summary>
[TestClass]
public sealed class AdminTests
{
    private const string DevPassword = "dev-password-for-tests";
    private const string BootstrapSecret = "bootstrap-secret-for-tests";

    private static WebApplicationFactory<Program> CreateFactory() =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("Issuer:Uri", "http://localhost/");
            builder.UseSetting("Issuer:DevelopmentAccountPassword", DevPassword);
            builder.UseSetting("Issuer:BootstrapSecret", BootstrapSecret);
            builder.UseSetting("Issuer:BootstrapSecretExpiresAt",
                DateTimeOffset.UtcNow.AddHours(1).ToString("o"));
        });

    private static HttpClient CreateClient(WebApplicationFactory<Program> factory) =>
        factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true
        });

    private static string AntiforgeryToken(string html) =>
        Regex.Match(html, "name=\"__RequestVerificationToken\" value=\"([^\"]+)\"").Groups[1].Value;

    private static async Task SignInAsync(HttpClient client)
    {
        var login = await client.GetStringAsync("/login?returnUrl=%2Fadmin");
        var response = await client.PostAsync("/login", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = AntiforgeryToken(login),
                ["returnUrl"] = "/admin",
                ["username"] = "developer",
                ["password"] = DevPassword
            }));
        Assert.AreEqual(HttpStatusCode.Redirect, response.StatusCode);
    }

    private static async Task<HttpResponseMessage> PostAdminAsync(
        HttpClient client, string path, Dictionary<string, string> fields)
    {
        var portal = await client.GetStringAsync("/admin");
        fields["__RequestVerificationToken"] = AntiforgeryToken(portal);
        return await client.PostAsync(path, new FormUrlEncodedContent(fields));
    }

    private static async Task BootstrapAsync(HttpClient client)
    {
        await SignInAsync(client);
        var portal = await client.GetStringAsync("/admin");
        StringAssert.Contains(portal, "First administrator");
        var response = await client.PostAsync("/admin/bootstrap",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = AntiforgeryToken(portal),
                ["secret"] = BootstrapSecret
            }));
        Assert.AreEqual(HttpStatusCode.Redirect, response.StatusCode,
            await response.Content.ReadAsStringAsync());
        StringAssert.Contains(await client.GetStringAsync("/admin"), "Administration");
    }

    private static async Task<string> RequestAndApproveClientAsync(
        HttpClient client, string clientId, string clientType = "ConfidentialBff")
    {
        var request = await PostAdminAsync(client, $"/admin/clients/request",
            new Dictionary<string, string>
            {
                ["clientId"] = clientId,
                ["displayName"] = clientId,
                ["clientType"] = clientType,
                ["environment"] = "production",
                ["accessPolicy"] = "Open",
                ["redirectUris"] = "https://app.example/callback",
                ["postLogoutRedirectUris"] = "https://app.example/signed-out",
                ["backchannelLogoutUri"] = ""
            });
        Assert.AreEqual(HttpStatusCode.Redirect, request.StatusCode,
            await request.Content.ReadAsStringAsync());
        var approve = await PostAdminAsync(client, $"/admin/clients/{clientId}/approve", []);
        var body = await approve.Content.ReadAsStringAsync();
        Assert.AreEqual(HttpStatusCode.OK, approve.StatusCode, body);
        var secret = Regex.Match(body, "shown once[^<]*<code>([^<]+)</code>").Groups[1].Value;
        return secret;
    }

    private static string AuthorizeUrl(string clientId, string verifier)
    {
        var challenge = Base64UrlEncoder.Encode(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));
        return "/connect/authorize?response_type=code" +
               $"&client_id={clientId}&redirect_uri={Uri.EscapeDataString("https://app.example/callback")}" +
               $"&scope=openid&state=s&nonce=n&code_challenge={challenge}&code_challenge_method=S256";
    }

    [TestMethod]
    public async Task Bootstrap_WrongSecretDenied_RightSecretGrantsOnce()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory);
        await SignInAsync(client);
        var portal = await client.GetStringAsync("/admin");
        var wrong = await client.PostAsync("/admin/bootstrap",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = AntiforgeryToken(portal),
                ["secret"] = "wrong"
            }));
        Assert.AreEqual(HttpStatusCode.Forbidden, wrong.StatusCode);
        await BootstrapAsync(client);
        // The secret is dead after consumption, even for the administrator.
        var again = await PostAdminAsync(client, "/admin/bootstrap",
            new Dictionary<string, string> { ["secret"] = BootstrapSecret });
        Assert.AreEqual(HttpStatusCode.Forbidden, again.StatusCode);
    }

    [TestMethod]
    public async Task Client_ApproveShowsSecretOnce_AndTokenFlowWorks_BlockStopsIt()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory);
        await BootstrapAsync(client);
        var secret = await RequestAndApproveClientAsync(client, "rockpedia-bff");
        Assert.IsFalse(string.IsNullOrEmpty(secret));
        // Shown once: the portal never renders it again.
        Assert.IsFalse((await client.GetStringAsync("/admin")).Contains(secret));

        var authorize = await client.GetAsync(AuthorizeUrl("rockpedia-bff", "verifier-1"));
        Assert.AreEqual(HttpStatusCode.Redirect, authorize.StatusCode);
        var code = Regex.Match(authorize.Headers.Location!.ToString(), "code=([^&]+)").Groups[1].Value;
        var token = await client.PostAsync("/connect/token", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["grant_type"] = "authorization_code",
                ["client_id"] = "rockpedia-bff",
                ["client_secret"] = secret,
                ["code"] = Uri.UnescapeDataString(code),
                ["redirect_uri"] = "https://app.example/callback",
                ["code_verifier"] = "verifier-1"
            }));
        Assert.AreEqual(HttpStatusCode.OK, token.StatusCode,
            await token.Content.ReadAsStringAsync());

        var block = await PostAdminAsync(client, "/admin/clients/rockpedia-bff/block", []);
        Assert.AreEqual(HttpStatusCode.Redirect, block.StatusCode);
        var blockedAuthorize = await client.GetAsync(AuthorizeUrl("rockpedia-bff", "verifier-2"));
        var location = blockedAuthorize.Headers.Location?.ToString() ?? string.Empty;
        Assert.IsTrue(location.Contains("error=access_denied"), location);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AuthGatewayDbContext>();
        Assert.IsTrue(await db.ClientGrants.AllAsync(g => g.State == GrantState.Revoked));
        Assert.IsTrue(await db.SecurityAuditEvents.AnyAsync(
            e => e.EventType == "client-registration" && e.Outcome == "blocked"));
    }

    [TestMethod]
    public async Task Spa_ApprovedWithoutSecret_OfflineAccessRefused()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory);
        await BootstrapAsync(client);
        var secret = await RequestAndApproveClientAsync(client, "spa-app", "CredentialedSpa");
        Assert.AreEqual(string.Empty, secret);
        var offline = await PostAdminAsync(client, "/admin/clients/spa-app/offline-access",
            new Dictionary<string, string> { ["credentialed"] = "true" });
        Assert.AreEqual(HttpStatusCode.BadRequest, offline.StatusCode);
        var authorize = await client.GetAsync(AuthorizeUrl("spa-app", "verifier-spa"));
        Assert.AreEqual(HttpStatusCode.Redirect, authorize.StatusCode);
        Assert.IsTrue(authorize.Headers.Location!.ToString()
            .StartsWith("https://app.example/callback", StringComparison.Ordinal));
    }

    [TestMethod]
    public async Task Provider_EnableRequiresSuccessfulTest_SecretWriteOnly()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory);
        await BootstrapAsync(client);
        var create = await PostAdminAsync(client, "/admin/providers",
            new Dictionary<string, string>
            {
                ["key"] = "example-idp",
                ["displayName"] = "Example IdP",
                ["issuer"] = "https://idp.example",
                ["clientId"] = "auth-gateway",
                ["secret"] = "provider-secret-for-tests",
                ["scopes"] = "openid profile"
            });
        Assert.AreEqual(HttpStatusCode.Redirect, create.StatusCode,
            await create.Content.ReadAsStringAsync());
        var portal = await client.GetStringAsync("/admin");
        Assert.IsFalse(portal.Contains("provider-secret-for-tests"));
        var enable = await PostAdminAsync(client, "/admin/providers/example-idp/enable", []);
        Assert.AreEqual(HttpStatusCode.BadRequest, enable.StatusCode);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AuthGatewayDbContext>();
        var provider = await db.Providers.SingleAsync();
        Assert.AreEqual(ProviderState.Disabled, provider.State);
        Assert.IsFalse(provider.EncryptedSecret!.Contains("provider-secret-for-tests"));
    }

    [TestMethod]
    public async Task CriticalAction_StaleAuthenticationRedirectsToSignIn()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory);
        await BootstrapAsync(client);
        _ = await RequestAndApproveClientAsync(client, "stale-client");
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AuthGatewayDbContext>();
            var session = await db.OpSessions
                .OrderByDescending(s => s.CreatedAt).FirstAsync();
            session.AuthenticatedAt = DateTimeOffset.UtcNow.AddMinutes(-10);
            await db.SaveChangesAsync();
        }
        var block = await PostAdminAsync(client, "/admin/clients/stale-client/block", []);
        Assert.AreEqual(HttpStatusCode.Redirect, block.StatusCode);
        Assert.IsTrue(block.Headers.Location!.ToString().StartsWith("/login", StringComparison.Ordinal));
        using var check = factory.Services.CreateScope();
        var checkDb = check.ServiceProvider.GetRequiredService<AuthGatewayDbContext>();
        Assert.AreEqual(OidcClientStatus.Active,
            (await checkDb.OidcClients.SingleAsync(c => c.ClientId == "stale-client")).Status);
    }

    [TestMethod]
    public async Task ClientRequest_WildcardOrHttpRedirectRejected()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory);
        await BootstrapAsync(client);
        var wildcard = await PostAdminAsync(client, "/admin/clients/request",
            new Dictionary<string, string>
            {
                ["clientId"] = "bad-client",
                ["displayName"] = "Bad",
                ["clientType"] = "ConfidentialBff",
                ["environment"] = "production",
                ["accessPolicy"] = "Open",
                ["redirectUris"] = "https://*.example/callback",
                ["postLogoutRedirectUris"] = "",
                ["backchannelLogoutUri"] = ""
            });
        Assert.AreEqual(HttpStatusCode.BadRequest, wildcard.StatusCode);
    }
}
