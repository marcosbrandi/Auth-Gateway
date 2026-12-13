using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using AuthGateway.Domain;
using AuthGateway.Infrastructure;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace AuthGateway.Issuer.Tests;

/// <summary>
/// Slice 3: real upstream provider through the generic OIDC adapter, with
/// an in-process fake identity provider on loopback (Development only).
/// </summary>
[TestClass]
public sealed class ProviderTests
{
    private const string ClientId = "dev-client";
    private const string ClientSecret = "dev-client-secret-for-tests";
    private const string RedirectUri = "https://client.example/callback";
    private const string ProviderClientId = "auth-gateway-at-fake";
    private const string ProviderSecret = "fake-provider-secret-for-tests";

    /// <summary>Minimal OIDC provider: discovery, authorize, token, JWKS.</summary>
    private sealed class FakeIdp : IAsyncDisposable
    {
        private readonly WebApplication _app;
        private readonly RSA _rsa = RSA.Create(2048);
        private readonly Dictionary<string, (string Challenge, string Nonce, string RedirectUri)> _codes = [];
        public string Issuer { get; } = "https://fake-idp.example";
        public HttpMessageHandler Handler { get; private set; } = null!;
        public string Subject { get; set; } = "fake-subject-1";
        public string Email { get; set; } = "person@example.com";

        private FakeIdp(WebApplication app) => _app = app;

        public static async Task<FakeIdp> StartAsync()
        {
            var builder = WebApplication.CreateBuilder();
            // In-process TestServer: no sockets, deterministic in CI and in
            // sandboxes that block direct TCP.
            builder.WebHost.UseTestServer();
            var app = builder.Build();
            var fake = new FakeIdp(app);
            app.MapGet("/.well-known/openid-configuration", () => Results.Json(new
            {
                issuer = fake.Issuer,
                authorization_endpoint = fake.Issuer + "/authorize",
                token_endpoint = fake.Issuer + "/token",
                jwks_uri = fake.Issuer + "/jwks",
                response_types_supported = new[] { "code" },
                subject_types_supported = new[] { "public" },
                id_token_signing_alg_values_supported = new[] { "RS256" },
                token_endpoint_auth_methods_supported = new[] { "client_secret_basic" },
                code_challenge_methods_supported = new[] { "S256" }
            }));
            app.MapGet("/authorize", (HttpRequest request) =>
            {
                var query = request.Query;
                Assert.AreEqual(ProviderClientId, query["client_id"].FirstOrDefault());
                Assert.AreEqual("S256", query["code_challenge_method"].FirstOrDefault());
                var code = Guid.NewGuid().ToString("N");
                fake._codes[code] = (
                    query["code_challenge"].FirstOrDefault()!,
                    query["nonce"].FirstOrDefault()!,
                    query["redirect_uri"].FirstOrDefault()!);
                var redirect = query["redirect_uri"].FirstOrDefault()!;
                return Results.Redirect(
                    $"{redirect}?code={code}&state={Uri.EscapeDataString(query["state"].FirstOrDefault()!)}");
            });
            app.MapPost("/token", async (HttpRequest request) =>
            {
                var expected = "Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes(
                    $"{Uri.EscapeDataString(ProviderClientId)}:{Uri.EscapeDataString(ProviderSecret)}"));
                if (request.Headers.Authorization.FirstOrDefault() != expected)
                {
                    return Results.Unauthorized();
                }
                var form = await request.ReadFormAsync();
                var code = form["code"].FirstOrDefault()!;
                if (!fake._codes.Remove(code, out var stored) ||
                    form["redirect_uri"].FirstOrDefault() != stored.RedirectUri)
                {
                    return Results.BadRequest(new { error = "invalid_grant" });
                }
                var verifier = form["code_verifier"].FirstOrDefault()!;
                var challenge = Base64UrlEncoder.Encode(
                    SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));
                if (challenge != stored.Challenge)
                {
                    return Results.BadRequest(new { error = "invalid_grant" });
                }
                var key = new RsaSecurityKey(fake._rsa) { KeyId = "fake-key-1" };
                var now = DateTime.UtcNow;
                var descriptor = new SecurityTokenDescriptor
                {
                    Issuer = fake.Issuer,
                    Audience = ProviderClientId,
                    IssuedAt = now,
                    Expires = now.AddMinutes(5),
                    SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.RsaSha256),
                    Claims = new Dictionary<string, object>
                    {
                        ["sub"] = fake.Subject,
                        ["nonce"] = stored.Nonce,
                        ["name"] = "Fake Person",
                        ["email"] = fake.Email,
                        ["auth_time"] = new DateTimeOffset(now).ToUnixTimeSeconds()
                    }
                };
                var idToken = new JsonWebTokenHandler().CreateToken(descriptor);
                return Results.Json(new
                {
                    access_token = "fake-access-token",
                    token_type = "Bearer",
                    expires_in = 300,
                    id_token = idToken
                });
            });
            app.MapGet("/jwks", () =>
            {
                var parameters = fake._rsa.ExportParameters(false);
                return Results.Json(new
                {
                    keys = new[]
                    {
                        new
                        {
                            kty = "RSA",
                            kid = "fake-key-1",
                            use = "sig",
                            alg = "RS256",
                            n = Base64UrlEncoder.Encode(parameters.Modulus!),
                            e = Base64UrlEncoder.Encode(parameters.Exponent!)
                        }
                    }
                });
            });
            await app.StartAsync();
            fake.Handler = app.GetTestServer().CreateHandler();
            return fake;
        }

        public async ValueTask DisposeAsync()
        {
            await _app.StopAsync();
            await _app.DisposeAsync();
            _rsa.Dispose();
        }
    }

    private static WebApplicationFactory<Program> CreateFactory(
        FakeIdp fake, bool allowClient = true) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("Issuer:Uri", "http://localhost/");
            builder.UseSetting("Issuer:DevelopmentClient:ClientId", ClientId);
            builder.UseSetting("Issuer:DevelopmentClient:ClientSecret", ClientSecret);
            builder.UseSetting("Issuer:DevelopmentClient:RedirectUri", RedirectUri);
            builder.UseSetting("Issuer:DevelopmentClient:OfflineAccessCredentialed", "true");
            builder.UseSetting("Issuer:Providers:0:Key", "fake");
            builder.UseSetting("Issuer:Providers:0:DisplayName", "Fake Provider");
            builder.UseSetting("Issuer:Providers:0:Issuer", fake.Issuer);
            builder.UseSetting("Issuer:Providers:0:ClientId", ProviderClientId);
            builder.UseSetting("Issuer:Providers:0:ClientSecret", ProviderSecret);
            builder.UseSetting("Issuer:Providers:0:Enabled", "true");
            if (allowClient)
            {
                builder.UseSetting("Issuer:Providers:0:AllowedClientIds:0", ClientId);
            }
            builder.ConfigureServices(services =>
                services.Configure<HttpClientFactoryOptions>(
                    AuthGateway.Issuer.OidcProviderAdapter.HttpClientName,
                    options => options.HttpMessageHandlerBuilderActions.Add(
                        handlerBuilder => handlerBuilder.PrimaryHandler = fake.Handler)));
        });

    private static HttpClient CreateClient(WebApplicationFactory<Program> factory) =>
        factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true
        });

    private static string AuthorizeUrl(string scope, string verifier)
    {
        var challenge = Base64UrlEncoder.Encode(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));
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
            query.Select(p => $"{p.Key}={Uri.EscapeDataString(p.Value)}"));
    }

    private static string AntiforgeryToken(string html) =>
        Regex.Match(html, "name=\"__RequestVerificationToken\" value=\"([^\"]+)\"").Groups[1].Value;

    /// <summary>Runs login page → provider → fake authorize → callback.</summary>
    private static async Task<HttpResponseMessage> SignInWithProviderAsync(
        HttpClient client, string returnUrl, FakeIdp fake)
    {
        var login = await client.GetStringAsync("/login?returnUrl=" + Uri.EscapeDataString(returnUrl));
        StringAssert.Contains(login, "Continue with Fake Provider");
        var start = await client.PostAsync("/login/provider", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = AntiforgeryToken(login),
                ["provider"] = "fake",
                ["returnUrl"] = returnUrl
            }));
        Assert.AreEqual(HttpStatusCode.Redirect, start.StatusCode,
            await start.Content.ReadAsStringAsync());
        var providerUrl = start.Headers.Location!.ToString();
        using var direct = new HttpClient(fake.Handler, disposeHandler: false);
        var providerResponse = await direct.GetAsync(providerUrl);
        Assert.AreEqual(HttpStatusCode.Redirect, providerResponse.StatusCode);
        var callback = providerResponse.Headers.Location!.ToString();
        var callbackPath = new Uri(callback).PathAndQuery;
        return await client.GetAsync(callbackPath);
    }

    private static Dictionary<string, string> ParseQuery(string url) =>
        url[(url.IndexOf('?') + 1)..].Split('&', StringSplitOptions.RemoveEmptyEntries)
            .Select(pair => pair.Split('=', 2))
            .ToDictionary(p => Uri.UnescapeDataString(p[0]),
                p => p.Length > 1 ? Uri.UnescapeDataString(p[1]) : string.Empty);

    [TestMethod]
    public async Task ProviderSignIn_CreatesQuarantinedAccountAndIssuesTokens()
    {
        await using var fake = await FakeIdp.StartAsync();
        using var factory = CreateFactory(fake);
        using var client = CreateClient(factory);
        const string verifier = "verifier-provider-0123456789-abcdefghijklmnop";
        var authorize = AuthorizeUrl("openid profile", verifier);

        var callback = await SignInWithProviderAsync(client, authorize, fake);
        Assert.AreEqual(HttpStatusCode.Redirect, callback.StatusCode,
            await callback.Content.ReadAsStringAsync());
        Assert.AreEqual(authorize, callback.Headers.Location!.ToString());

        var codeResponse = await client.GetAsync(authorize);
        Assert.AreEqual(HttpStatusCode.Redirect, codeResponse.StatusCode);
        var code = ParseQuery(codeResponse.Headers.Location!.ToString())["code"];
        var tokenResponse = await client.PostAsync("/connect/token", new FormUrlEncodedContent(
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
        using var tokens = JsonDocument.Parse(body);
        var payload = tokens.RootElement.GetProperty("id_token").GetString()!.Split('.')[1];
        using var claims = JsonDocument.Parse(Base64UrlEncoder.DecodeBytes(payload));
        var subject = claims.RootElement.GetProperty("sub").GetString()!;
        Assert.IsTrue(subject.StartsWith("u_", StringComparison.Ordinal), subject);
        Assert.AreNotEqual(fake.Email, subject);
        Assert.AreNotEqual(fake.Subject, subject);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AuthGatewayDbContext>();
        var account = await db.Accounts.SingleAsync();
        Assert.AreEqual(AccountStatus.Pending, account.Status, "New account is quarantined.");
        var identity = await db.ExternalIdentities.SingleAsync();
        Assert.AreEqual(fake.Issuer, identity.IssuerNamespace);
        Assert.AreEqual(fake.Subject, identity.ExactSubject);
        Assert.AreEqual(ExternalIdentityState.Active, identity.State);
        var provider = await db.Providers.SingleAsync();
        Assert.IsNotNull(provider.EncryptedSecret);
        Assert.AreNotEqual(ProviderSecret, provider.EncryptedSecret);
        StringAssert.DoesNotMatch(provider.EncryptedSecret!,
            new Regex(Regex.Escape(ProviderSecret)));
        Assert.AreEqual(1, await db.OpSessions.CountAsync(s => s.State == OpSessionState.Active));
        Assert.IsTrue(await db.SecurityAuditEvents.AnyAsync(
            e => e.EventType == "provider-sign-in" && e.Outcome == "success"));
    }

    [TestMethod]
    public async Task ProviderNotInClientAllowlist_IsNotOfferedAndStartIsRejected()
    {
        await using var fake = await FakeIdp.StartAsync();
        using var factory = CreateFactory(fake, allowClient: false);
        using var client = CreateClient(factory);
        var authorize = AuthorizeUrl("openid", "verifier-allowlist-0123456789-abcdefghijklm");
        var login = await client.GetStringAsync(
            "/login?returnUrl=" + Uri.EscapeDataString(authorize));
        Assert.IsFalse(login.Contains("Continue with Fake Provider", StringComparison.Ordinal),
            login);
        var start = await client.PostAsync("/login/provider", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = AntiforgeryToken(login),
                ["provider"] = "fake",
                ["returnUrl"] = authorize
            }));
        Assert.AreEqual(HttpStatusCode.BadRequest, start.StatusCode);
    }

    [TestMethod]
    public async Task SameEmailDifferentSubject_CreatesDistinctAccounts()
    {
        await using var fake = await FakeIdp.StartAsync();
        using var factory = CreateFactory(fake);
        var authorize = AuthorizeUrl("openid", "verifier-email-0123456789-abcdefghijklmnopqr");

        using var first = CreateClient(factory);
        var firstCallback = await SignInWithProviderAsync(first, authorize, fake);
        Assert.AreEqual(HttpStatusCode.Redirect, firstCallback.StatusCode);

        fake.Subject = "fake-subject-2"; // same email, different (iss, sub)
        using var second = CreateClient(factory);
        var secondCallback = await SignInWithProviderAsync(second, authorize, fake);
        Assert.AreEqual(HttpStatusCode.Redirect, secondCallback.StatusCode);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AuthGatewayDbContext>();
        Assert.AreEqual(2, await db.Accounts.CountAsync(),
            "Email must never link two provider subjects into one account.");
        Assert.AreEqual(2, await db.ExternalIdentities.CountAsync());
    }

    [TestMethod]
    public async Task DisabledIdentity_IsHiddenAndCallbackDenied()
    {
        await using var fake = await FakeIdp.StartAsync();
        using var factory = CreateFactory(fake);
        using var client = CreateClient(factory);
        var authorize = AuthorizeUrl("openid", "verifier-disabled-0123456789-abcdefghijklmno");
        var callback = await SignInWithProviderAsync(client, authorize, fake);
        Assert.AreEqual(HttpStatusCode.Redirect, callback.StatusCode);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AuthGatewayDbContext>();
            var identity = await db.ExternalIdentities.SingleAsync();
            identity.State = ExternalIdentityState.Disabled;
            await db.SaveChangesAsync();
        }

        // User layer: the known account no longer sees the provider.
        var login = await client.GetStringAsync(
            "/login?returnUrl=" + Uri.EscapeDataString(authorize));
        Assert.IsFalse(login.Contains("Continue with Fake Provider", StringComparison.Ordinal),
            login);
        // A hand-crafted start is rejected by the same intersection.
        var start = await client.PostAsync("/login/provider", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = AntiforgeryToken(login),
                ["provider"] = "fake",
                ["returnUrl"] = authorize
            }));
        Assert.AreEqual(HttpStatusCode.BadRequest, start.StatusCode);
    }

    [TestMethod]
    public async Task QuarantinedAccount_CannotReachClosedClientOrOfflineAccess()
    {
        await using var fake = await FakeIdp.StartAsync();
        using var factory = CreateFactory(fake);
        using var client = CreateClient(factory);
        var authorize = AuthorizeUrl("openid", "verifier-quarantine-0123456789-abcdefghijklm");
        var callback = await SignInWithProviderAsync(client, authorize, fake);
        Assert.AreEqual(HttpStatusCode.Redirect, callback.StatusCode);

        // Sensitive scope is out of reach while quarantined.
        var offline = await client.GetAsync(
            AuthorizeUrl("openid offline_access", "verifier-quarantine-0123456789-abcdefghijklm"));
        Assert.AreEqual(HttpStatusCode.Redirect, offline.StatusCode);
        StringAssert.Contains(offline.Headers.Location!.ToString(), "error=access_denied");

        // Making the client closed (an assignment exists for someone else)
        // puts it out of reach too.
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AuthGatewayDbContext>();
            var other = new Account { Subject = "u_other", Status = AccountStatus.Active };
            var oidcClient = await db.OidcClients.SingleAsync(c => c.ClientId == ClientId);
            db.Accounts.Add(other);
            db.ClientAssignments.Add(new ClientAssignment
            {
                AccountId = other.Id,
                OidcClientId = oidcClient.Id,
                Status = AssignmentStatus.Active
            });
            await db.SaveChangesAsync();
        }
        var closed = await client.GetAsync(authorize);
        Assert.AreEqual(HttpStatusCode.Redirect, closed.StatusCode);
        StringAssert.Contains(closed.Headers.Location!.ToString(), "error=access_denied");
    }

    [TestMethod]
    public void ProviderUriPolicy_RejectsMetadataAndPrivateEndpoints()
    {
        Assert.ThrowsExactly<InvalidOperationException>(() =>
            ProviderUriPolicy.ValidateIssuerUri("https://169.254.169.254/latest", false));
        Assert.ThrowsExactly<InvalidOperationException>(() =>
            ProviderUriPolicy.ValidateIssuerUri("https://10.0.0.5/issuer", false));
        Assert.ThrowsExactly<InvalidOperationException>(() =>
            ProviderUriPolicy.ValidateIssuerUri("http://provider.example/issuer", false));
        Assert.ThrowsExactly<InvalidOperationException>(() =>
            ProviderUriPolicy.ValidateIssuerUri("https://localhost/issuer", false));
        Assert.AreEqual("https://provider.example/issuer",
            ProviderUriPolicy.ValidateIssuerUri("https://provider.example/issuer/", false));
        Assert.IsFalse(ProviderUriPolicy.IsPublicAddress(IPAddress.Parse("::ffff:169.254.169.254")));
        Assert.IsTrue(ProviderUriPolicy.IsPublicAddress(IPAddress.Parse("8.8.8.8")));
    }
}
