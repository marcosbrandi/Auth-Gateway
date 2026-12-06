using AuthGateway.Poc.Bff;
using AuthGateway.Poc.Api.Data;
using AuthGateway.Poc.Api.Persistence;
using AuthGateway.Poc.Bff.Data;
using AuthGateway.Poc.Bff.Persistence;
using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using OpenIddict.Server;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace AuthGateway.Poc.Tests;

[TestClass]
[DoNotParallelize]
public sealed class OpenIddictProtocolTests
{
    private WebApplicationFactory<ApiProgram> _factory = null!;
    private HttpClient _client = null!;
    private string? _previousConnectionString;
    private string? _previousIssuer;
    private string? _previousBackchannelLogoutUri;

    [TestInitialize]
    public void Initialize()
    {
        var connectionString = Environment.GetEnvironmentVariable("AUTHGATEWAY_POC_TEST_CONNECTION")
            ?? "Host=localhost;Port=5432;Database=authgateway_poc_tests;Username=postgres;Password=postgres";

        _previousConnectionString = Environment.GetEnvironmentVariable("ConnectionStrings__authgateway-poc");
        _previousIssuer = Environment.GetEnvironmentVariable("OpenIddict__Issuer");
        _previousBackchannelLogoutUri = Environment.GetEnvironmentVariable(
            "BackchannelLogout__Clients__rockpedia-bff-poc");

        // Minimal hosting reads configuration while Program.cs is executing.
        // Set the standard environment keys before WebApplicationFactory starts the host.
        Environment.SetEnvironmentVariable("ConnectionStrings__authgateway-poc", connectionString);
        Environment.SetEnvironmentVariable("OpenIddict__Issuer", "https://localhost/");
        Environment.SetEnvironmentVariable(
            "BackchannelLogout__Clients__rockpedia-bff-poc",
            "https://rockpedia-bff.local/bff/backchannel-logout");

        _factory = new WebApplicationFactory<ApiProgram>()
            .WithWebHostBuilder(builder => builder.UseEnvironment("Development"));

        _client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri("https://localhost")
        });
    }

    [TestCleanup]
    public void Cleanup()
    {
        _client?.Dispose();
        _factory?.Dispose();

        Environment.SetEnvironmentVariable("ConnectionStrings__authgateway-poc", _previousConnectionString);
        Environment.SetEnvironmentVariable("OpenIddict__Issuer", _previousIssuer);
        Environment.SetEnvironmentVariable(
            "BackchannelLogout__Clients__rockpedia-bff-poc",
            _previousBackchannelLogoutUri);
    }

    [TestMethod]
    public async Task Discovery_PublishesExpectedIssuerAndProtocolEndpoints()
    {
        using var response = await _client.GetAsync("/.well-known/openid-configuration");

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = document.RootElement;

        Assert.AreEqual("https://localhost/", root.GetProperty("issuer").GetString());
        Assert.AreEqual(
            "https://localhost/connect/authorize",
            root.GetProperty("authorization_endpoint").GetString());
        Assert.AreEqual(
            "https://localhost/connect/token",
            root.GetProperty("token_endpoint").GetString());
        Assert.AreEqual(
            "https://localhost/connect/logout",
            root.GetProperty("end_session_endpoint").GetString());

        Assert.IsTrue(root.GetProperty("backchannel_logout_supported").GetBoolean());
        Assert.IsTrue(root.GetProperty("backchannel_logout_session_supported").GetBoolean());

        var methods = root.GetProperty("code_challenge_methods_supported")
            .EnumerateArray()
            .Select(value => value.GetString())
            .ToArray();

        CollectionAssert.Contains(methods, "S256");
    }

    [TestMethod]
    public async Task EndSessionEndpoint_RejectsUnregisteredPostLogoutRedirectUri()
    {
        var query = QueryString.Create(new Dictionary<string, string?>
        {
            ["client_id"] = "rockpedia-bff-poc",
            ["post_logout_redirect_uri"] = "https://attacker.example/logout",
            ["state"] = "test-state"
        });

        using var response = await _client.GetAsync("/connect/logout" + query);

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
        var errorBody = await response.Content.ReadAsStringAsync();
        Assert.IsTrue(errorBody.Contains("invalid_request", StringComparison.Ordinal));
    }

    [TestMethod]
    public async Task AuthorizationEndpoint_RejectsUnregisteredRedirectUri()
    {
        var query = new Dictionary<string, string?>
        {
            ["client_id"] = "rockpedia-poc",
            ["response_type"] = "code",
            ["scope"] = "openid profile",
            ["redirect_uri"] = "https://attacker.example/callback",
            ["state"] = "test-state",
            ["code_challenge"] = new string('A', 43),
            ["code_challenge_method"] = "S256"
        };

        var request = QueryString.Create(query);
        using var response = await _client.GetAsync("/connect/authorize" + request);

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [TestMethod]
    public async Task AuthorizationEndpoint_RejectsPublicClientRequestWithoutPkce()
    {
        var query = new Dictionary<string, string?>
        {
            ["client_id"] = "rockpedia-poc",
            ["response_type"] = "code",
            ["scope"] = "openid profile",
            ["redirect_uri"] = "http://localhost:7002/signin-oidc",
            ["state"] = "test-state"
        };

        var request = QueryString.Create(query);
        using var response = await _client.GetAsync("/connect/authorize" + request);

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [TestMethod]
    public async Task TestLogin_PostWithoutAntiforgeryToken_IsRejected()
    {
        using var response = await _client.PostAsync(
            "/test/login",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["username"] = "poc-user",
                ["password"] = "poc-password",
                ["returnUrl"] = "/"
            }));

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [TestMethod]
    public async Task TestLogin_ExternalReturnUrlFallsBackToRootAfterValidSignIn()
    {
        using var getResponse = await _client.GetAsync(
            "/test/login?returnUrl=https%3A%2F%2Fattacker.example");

        Assert.AreEqual(HttpStatusCode.OK, getResponse.StatusCode);

        var html = await getResponse.Content.ReadAsStringAsync();
        var tokenMatch = Regex.Match(
            html,
            @"name=""__RequestVerificationToken"" value=""([^""]+)""");

        Assert.IsTrue(tokenMatch.Success, "The login form must contain an antiforgery request token.");

        Assert.IsTrue(
            getResponse.Headers.TryGetValues("Set-Cookie", out var setCookieHeaders),
            "The login page must issue an antiforgery cookie.");

        var cookieHeader = string.Join(
            "; ",
            setCookieHeaders!.Select(value => value.Split(';', 2)[0]));

        using var request = new HttpRequestMessage(HttpMethod.Post, "/test/login")
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["username"] = "poc-user",
                ["password"] = "poc-password",
                ["returnUrl"] = "https://attacker.example",
                ["__RequestVerificationToken"] = WebUtility.HtmlDecode(tokenMatch.Groups[1].Value)
            })
        };
        request.Headers.Add("Cookie", cookieHeader);

        using var response = await _client.SendAsync(request);

        Assert.AreEqual(HttpStatusCode.Redirect, response.StatusCode);
        Assert.AreEqual("/", response.Headers.Location?.OriginalString);
    }

    [TestMethod]
    public async Task AuthorizationCodeFlow_CompletesPkceAndRejectsAuthorizationCodeReplay()
    {
        const string redirectUri = "http://localhost:7002/signin-oidc";
        const string nonce = "poc-nonce-2026";
        const string state = "poc-state-2026";
        const string verifier = "dBjftJeZ4CVP-mB92K27uhbUJU1p1r_wW1gFWFOEjXk";
        const string challenge = "E9Melhoa2OwvFrEMTJguCHaoeK1t8URWbuGJSstw-cM";

        var authorizationQuery = QueryString.Create(new Dictionary<string, string?>
        {
            ["client_id"] = "rockpedia-poc",
            ["response_type"] = "code",
            ["scope"] = "openid profile",
            ["redirect_uri"] = redirectUri,
            ["state"] = state,
            ["nonce"] = nonce,
            ["code_challenge"] = challenge,
            ["code_challenge_method"] = "S256"
        });

        var authorizationPath = "/connect/authorize" + authorizationQuery;
        using var unauthenticatedResponse = await _client.GetAsync(authorizationPath);
        Assert.AreEqual(HttpStatusCode.Redirect, unauthenticatedResponse.StatusCode);

        var loginUri = new Uri(_client.BaseAddress!, unauthenticatedResponse.Headers.Location!);
        Assert.AreEqual("/test/login", loginUri.AbsolutePath);
        var loginQuery = QueryHelpers.ParseQuery(loginUri.Query);
        Assert.IsTrue(loginQuery.TryGetValue("returnUrl", out var returnUrlValues));
        var returnUrl = returnUrlValues.ToString();
        Assert.AreEqual(authorizationPath, returnUrl);

        using var loginPageResponse = await _client.GetAsync(loginUri.PathAndQuery);
        Assert.AreEqual(HttpStatusCode.OK, loginPageResponse.StatusCode);

        var loginHtml = await loginPageResponse.Content.ReadAsStringAsync();
        var tokenMatch = Regex.Match(
            loginHtml,
            @"name=""__RequestVerificationToken"" value=""([^""]+)""");
        Assert.IsTrue(tokenMatch.Success, "The login form must contain an antiforgery request token.");

        var antiforgeryCookies = GetCookiePairs(loginPageResponse);
        Assert.IsTrue(antiforgeryCookies.Length > 0, "The login page must issue an antiforgery cookie.");

        using var loginRequest = new HttpRequestMessage(HttpMethod.Post, "/test/login")
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["username"] = "poc-user",
                ["password"] = "poc-password",
                ["returnUrl"] = returnUrl,
                ["__RequestVerificationToken"] = WebUtility.HtmlDecode(tokenMatch.Groups[1].Value)
            })
        };
        loginRequest.Headers.Add("Cookie", string.Join("; ", antiforgeryCookies));

        using var loginResponse = await _client.SendAsync(loginRequest);
        Assert.AreEqual(HttpStatusCode.Redirect, loginResponse.StatusCode);
        Assert.AreEqual(returnUrl, loginResponse.Headers.Location?.OriginalString);

        var sessionCookies = GetCookiePairs(loginResponse)
            .Where(cookie => cookie.StartsWith("authgateway-poc.session=", StringComparison.Ordinal))
            .ToArray();
        Assert.IsTrue(sessionCookies.Length > 0, "Successful login must issue the server-side session cookie.");

        using var authenticatedRequest = new HttpRequestMessage(HttpMethod.Get, authorizationPath);
        authenticatedRequest.Headers.Add("Cookie", string.Join("; ", sessionCookies));

        using var callbackResponse = await _client.SendAsync(authenticatedRequest);
        Assert.AreEqual(HttpStatusCode.Redirect, callbackResponse.StatusCode);
        Assert.IsNotNull(callbackResponse.Headers.Location);

        var callbackUri = callbackResponse.Headers.Location.IsAbsoluteUri
            ? callbackResponse.Headers.Location
            : new Uri(new Uri(redirectUri), callbackResponse.Headers.Location!);
        Assert.AreEqual(redirectUri, callbackUri.GetLeftPart(UriPartial.Path));

        var callbackQuery = QueryHelpers.ParseQuery(callbackUri.Query);
        Assert.IsTrue(callbackQuery.TryGetValue("code", out var codeValues));
        Assert.IsFalse(string.IsNullOrWhiteSpace(codeValues.ToString()));
        Assert.AreEqual(state, callbackQuery["state"].ToString());
        var authorizationCode = codeValues.ToString();

        var tokenRequestValues = new Dictionary<string, string>
        {
            ["grant_type"] = "authorization_code",
            ["client_id"] = "rockpedia-poc",
            ["redirect_uri"] = redirectUri,
            ["code"] = authorizationCode,
            ["code_verifier"] = verifier
        };

        var invalidVerifierValues = new Dictionary<string, string>(tokenRequestValues)
        {
            ["code_verifier"] = verifier + "x"
        };
        using var invalidVerifierResponse = await _client.PostAsync(
            "/connect/token",
            new FormUrlEncodedContent(invalidVerifierValues));
        Assert.AreEqual(HttpStatusCode.BadRequest, invalidVerifierResponse.StatusCode);

        using var tokenResponse = await _client.PostAsync(
            "/connect/token",
            new FormUrlEncodedContent(tokenRequestValues));
        Assert.AreEqual(HttpStatusCode.OK, tokenResponse.StatusCode);

        using var tokenDocument = JsonDocument.Parse(await tokenResponse.Content.ReadAsStringAsync());
        var tokenRoot = tokenDocument.RootElement;
        Assert.IsTrue(tokenRoot.TryGetProperty("access_token", out var accessToken));
        Assert.IsFalse(string.IsNullOrWhiteSpace(accessToken.GetString()));
        Assert.IsTrue(tokenRoot.TryGetProperty("id_token", out var idToken));
        Assert.IsFalse(string.IsNullOrWhiteSpace(idToken.GetString()));

        var idTokenParts = idToken.GetString()!.Split('.');
        Assert.AreEqual(3, idTokenParts.Length, "The ID Token must be a compact signed JWT.");

        using var idTokenHeader = JsonDocument.Parse(DecodeBase64Url(idTokenParts[0]));
        Assert.AreEqual("RS256", idTokenHeader.RootElement.GetProperty("alg").GetString());

        using var discoveryResponse = await _client.GetAsync("/.well-known/openid-configuration");
        discoveryResponse.EnsureSuccessStatusCode();
        using var discovery = JsonDocument.Parse(await discoveryResponse.Content.ReadAsStringAsync());
        var jwksUri = discovery.RootElement.GetProperty("jwks_uri").GetString();
        Assert.IsFalse(string.IsNullOrWhiteSpace(jwksUri));

        using var jwksResponse = await _client.GetAsync(new Uri(jwksUri!));
        jwksResponse.EnsureSuccessStatusCode();
        using var jwks = JsonDocument.Parse(await jwksResponse.Content.ReadAsStringAsync());

        var keyId = idTokenHeader.RootElement.GetProperty("kid").GetString();
        var signingKey = jwks.RootElement.GetProperty("keys")
            .EnumerateArray()
            .Single(key => key.GetProperty("kid").GetString() == keyId);
        Assert.AreEqual("RSA", signingKey.GetProperty("kty").GetString());

        using var rsa = RSA.Create();
        rsa.ImportParameters(new RSAParameters
        {
            Modulus = DecodeBase64Url(signingKey.GetProperty("n").GetString()!),
            Exponent = DecodeBase64Url(signingKey.GetProperty("e").GetString()!)
        });

        var signedContent = Encoding.ASCII.GetBytes($"{idTokenParts[0]}.{idTokenParts[1]}");
        Assert.IsTrue(
            rsa.VerifyData(
                signedContent,
                DecodeBase64Url(idTokenParts[2]),
                HashAlgorithmName.SHA256,
                RSASignaturePadding.Pkcs1),
            "The ID Token signature must validate with the published signing key.");

        using var idTokenPayload = JsonDocument.Parse(DecodeBase64Url(idTokenParts[1]));
        var claims = idTokenPayload.RootElement;
        Assert.AreEqual(nonce, claims.GetProperty("nonce").GetString());
        Assert.AreEqual("https://localhost/", claims.GetProperty("iss").GetString());
        Assert.AreEqual("rockpedia-poc", claims.GetProperty("aud").GetString());
        Assert.IsFalse(string.IsNullOrWhiteSpace(claims.GetProperty("sub").GetString()));
        Assert.IsTrue(
            claims.GetProperty("exp").GetInt64() > DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            "The ID Token must not be expired.");

        using var replayResponse = await _client.PostAsync(
            "/connect/token",
            new FormUrlEncodedContent(tokenRequestValues));
        Assert.AreEqual(HttpStatusCode.BadRequest, replayResponse.StatusCode,
            "An authorization code must be single-use.");
    }




    [TestMethod]
    public async Task AuthorizationEndpoint_RejectsRedirectUriRegisteredToDifferentClient()
    {
        // This callback is registered exclusively to the confidential BFF client.
        // The localhost callback is intentionally shared by the two disposable POC clients
        // for the Aspire smoke topology and therefore is not suitable for this isolation assertion.
        var cases = new[]
        {
            (ClientId: "rockpedia-poc", RedirectUri: "https://rockpedia-bff.local/signin-oidc")
        };

        foreach (var testCase in cases)
        {
            var query = QueryString.Create(new Dictionary<string, string?>
            {
                ["client_id"] = testCase.ClientId,
                ["response_type"] = "code",
                ["scope"] = "openid profile",
                ["redirect_uri"] = testCase.RedirectUri,
                ["state"] = "client-isolation-test",
                ["code_challenge"] = "E9Melhoa2OwvFrEMTJguCHaoeK1t8URWbuGJSstw-cM",
                ["code_challenge_method"] = "S256"
            });

            using var response = await _client.GetAsync("/connect/authorize" + query);
            Assert.AreEqual(
                HttpStatusCode.BadRequest,
                response.StatusCode,
                $"Client '{testCase.ClientId}' must not use another client's registered redirect URI.");
        }
    }

    [TestMethod]
    public async Task BffTokenValidation_RejectsWrongAudience()
    {
        using var bffFactory = new WebApplicationFactory<BffProgram>()
            .WithWebHostBuilder(builder => builder.UseEnvironment("Development"));

        var validationParameters = bffFactory.Services
            .GetRequiredService<IOptionsMonitor<OpenIdConnectOptions>>()
            .Get(OpenIdConnectDefaults.AuthenticationScheme)
            .TokenValidationParameters
            .Clone();

        var signingKey = new SymmetricSecurityKey(RandomNumberGenerator.GetBytes(32));
        validationParameters.IssuerSigningKey = signingKey;

        var handler = new JsonWebTokenHandler();
        var token = handler.CreateToken(CreateTestTokenDescriptor(
            signingKey,
            audience: "another-registered-client",
            expires: DateTime.UtcNow.AddMinutes(5)));

        var result = await handler.ValidateTokenAsync(token, validationParameters);

        Assert.IsFalse(result.IsValid, "The BFF must reject an ID Token issued for a different client.");
        Assert.IsInstanceOfType(result.Exception, typeof(SecurityTokenInvalidAudienceException));
    }

    [TestMethod]
    public async Task BffTokenValidation_RejectsExpiredToken()
    {
        using var bffFactory = new WebApplicationFactory<BffProgram>()
            .WithWebHostBuilder(builder => builder.UseEnvironment("Development"));

        var validationParameters = bffFactory.Services
            .GetRequiredService<IOptionsMonitor<OpenIdConnectOptions>>()
            .Get(OpenIdConnectDefaults.AuthenticationScheme)
            .TokenValidationParameters
            .Clone();

        var signingKey = new SymmetricSecurityKey(RandomNumberGenerator.GetBytes(32));
        validationParameters.IssuerSigningKey = signingKey;

        var handler = new JsonWebTokenHandler();
        var token = handler.CreateToken(CreateTestTokenDescriptor(
            signingKey,
            audience: "rockpedia-bff-poc",
            expires: DateTime.UtcNow.AddMinutes(-2)));

        var result = await handler.ValidateTokenAsync(token, validationParameters);

        Assert.IsFalse(result.IsValid, "The BFF must reject an expired ID Token.");
        Assert.IsInstanceOfType(result.Exception, typeof(SecurityTokenExpiredException));
    }



    private static async Task SeedActiveBffSessionAsync(
        WebApplicationFactory<BffProgram> factory,
        string sessionHash)
    {
        var databaseFactory = factory.Services.GetRequiredService<IDbContextFactory<BffSessionDbContext>>();
        await using var database = await databaseFactory.CreateDbContextAsync();
        var now = DateTimeOffset.UtcNow;
        database.Sessions.Add(new BffSessionRecord
        {
            SessionHandleHash = sessionHash,
            ClientId = "rockpedia-bff-poc",
            Issuer = "https://localhost/",
            Subject = "poc-refresh-user",
            ProtectedTicket = "test-only-protected-ticket",
            CreatedAt = now,
            LastSeenAt = now,
            IdleExpiresAt = now.AddHours(1),
            AbsoluteExpiresAt = now.AddHours(12),
            ConcurrencyVersion = 1
        });
        await database.SaveChangesAsync();
    }

    [TestMethod]
    public async Task BffRefreshCoordinator_OnlyOneInstanceAcquiresTheSameSession()
    {
        using var firstFactory = new WebApplicationFactory<BffProgram>()
            .WithWebHostBuilder(builder => builder.UseEnvironment("Development"));
        using var secondFactory = new WebApplicationFactory<BffProgram>()
            .WithWebHostBuilder(builder => builder.UseEnvironment("Development"));

        var first = firstFactory.Services.GetRequiredService<BffRefreshCoordinator>();
        var second = secondFactory.Services.GetRequiredService<BffRefreshCoordinator>();
        var sessionHash = Convert.ToHexString(SHA256.HashData(Guid.NewGuid().ToByteArray()));
        await SeedActiveBffSessionAsync(firstFactory, sessionHash);

        var results = await Task.WhenAll(
            first.TryAcquireAsync(sessionHash, TimeSpan.FromSeconds(10)),
            second.TryAcquireAsync(sessionHash, TimeSpan.FromSeconds(10)));

        Assert.AreEqual(1, results.Count(result => result.Status == RefreshAcquireStatus.Acquired));
        Assert.AreEqual(1, results.Count(result => result.Status == RefreshAcquireStatus.InProgress));
    }

    [TestMethod]
    public async Task BffRefreshCoordinator_DispatchedLeaseExpiryRequiresReauthenticationAndRejectsLateWorker()
    {
        using var factory = new WebApplicationFactory<BffProgram>()
            .WithWebHostBuilder(builder => builder.UseEnvironment("Development"));
        var coordinator = factory.Services.GetRequiredService<BffRefreshCoordinator>();
        var sessionHash = Convert.ToHexString(SHA256.HashData(Guid.NewGuid().ToByteArray()));
        await SeedActiveBffSessionAsync(factory, sessionHash);

        var acquired = await coordinator.TryAcquireAsync(sessionHash, TimeSpan.FromMilliseconds(250));
        Assert.AreEqual(RefreshAcquireStatus.Acquired, acquired.Status);
        var lease = acquired.Lease!;
        Assert.IsTrue(await coordinator.MarkRequestDispatchedAsync(lease));

        await Task.Delay(500);

        var afterExpiry = await coordinator.TryAcquireAsync(sessionHash, TimeSpan.FromSeconds(10));
        Assert.AreEqual(RefreshAcquireStatus.ReauthenticationRequired, afterExpiry.Status);
        Assert.IsFalse(await coordinator.CompleteAsync(lease),
            "A late worker must not resurrect a session after the lease outcome became ambiguous.");

        var repeated = await coordinator.TryAcquireAsync(sessionHash, TimeSpan.FromSeconds(10));
        Assert.AreEqual(RefreshAcquireStatus.ReauthenticationRequired, repeated.Status,
            "A dispatched refresh token must never be redeemed again after an ambiguous outcome.");
    }

    [TestMethod]
    public async Task BffRefreshCoordinator_ExpiredUndispatchedLeaseCanBeFencedAndReacquired()
    {
        using var factory = new WebApplicationFactory<BffProgram>()
            .WithWebHostBuilder(builder => builder.UseEnvironment("Development"));
        var coordinator = factory.Services.GetRequiredService<BffRefreshCoordinator>();
        var sessionHash = Convert.ToHexString(SHA256.HashData(Guid.NewGuid().ToByteArray()));
        await SeedActiveBffSessionAsync(factory, sessionHash);

        var first = await coordinator.TryAcquireAsync(sessionHash, TimeSpan.FromMilliseconds(30));
        Assert.AreEqual(RefreshAcquireStatus.Acquired, first.Status);
        await Task.Delay(80);

        var second = await coordinator.TryAcquireAsync(sessionHash, TimeSpan.FromSeconds(10));
        Assert.AreEqual(RefreshAcquireStatus.Acquired, second.Status);
        Assert.IsTrue(second.Lease!.Generation > first.Lease!.Generation);
        Assert.IsFalse(await coordinator.MarkRequestDispatchedAsync(first.Lease),
            "A stale owner must not dispatch after a newer fencing generation has acquired the lease.");
        Assert.IsTrue(await coordinator.MarkRequestDispatchedAsync(second.Lease));
        Assert.IsTrue(await coordinator.CompleteAsync(second.Lease));
    }

    [TestMethod]
    public async Task BffLogoutRevocationWinsAgainstConcurrentRefreshCompletion()
    {
        using var factory = new WebApplicationFactory<BffProgram>()
            .WithWebHostBuilder(builder => builder.UseEnvironment("Development"));
        var coordinator = factory.Services.GetRequiredService<BffRefreshCoordinator>();
        var ticketStore = factory.Services.GetRequiredService<ITicketStore>();
        var principal = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim("sub", "poc-refresh-user")], "test"));
        var ticket = new AuthenticationTicket(
            principal,
            new AuthenticationProperties { ExpiresUtc = DateTimeOffset.UtcNow.AddMinutes(30) },
            CookieAuthenticationDefaults.AuthenticationScheme);

        var sessionHandle = await ticketStore.StoreAsync(ticket);
        var sessionHash = Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(sessionHandle)));
        var acquired = await coordinator.TryAcquireAsync(sessionHash, TimeSpan.FromSeconds(10));
        Assert.AreEqual(RefreshAcquireStatus.Acquired, acquired.Status);
        Assert.IsTrue(await coordinator.MarkRequestDispatchedAsync(acquired.Lease!));

        // The final persisted state must be revoked regardless of which database
        // update wins the race against completion of the refresh worker.
        await Task.WhenAll(
            coordinator.CompleteAsync(acquired.Lease!),
            ticketStore.RemoveAsync(sessionHandle));

        var databaseFactory = factory.Services.GetRequiredService<IDbContextFactory<BffSessionDbContext>>();
        await using var database = await databaseFactory.CreateDbContextAsync();
        var session = await database.Sessions.SingleAsync(item => item.SessionHandleHash == sessionHash);
        var attempt = await database.RefreshAttempts.SingleAsync(item => item.SessionHandleHash == sessionHash);
        Assert.IsNotNull(session.RevokedAt);
        Assert.AreEqual(RefreshAttemptStates.Revoked, attempt.State);

        var afterRevocation = await coordinator.TryAcquireAsync(sessionHash, TimeSpan.FromSeconds(10));
        Assert.AreEqual(RefreshAcquireStatus.Revoked, afterRevocation.Status);
    }

    private static SecurityTokenDescriptor CreateTestTokenDescriptor(
        SecurityKey signingKey,
        string audience,
        DateTime expires)
    {
        var issuedAt = expires.AddMinutes(-6);
        return new SecurityTokenDescriptor
        {
            Issuer = "https://localhost/",
            Audience = audience,
            IssuedAt = issuedAt,
            NotBefore = issuedAt,
            Expires = expires,
            Subject = new ClaimsIdentity([new Claim("sub", "poc-user-1")]),
            SigningCredentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256)
        };
    }

    private static byte[] DecodeBase64Url(string value)
    {
        var normalized = value.Replace('-', '+').Replace('_', '/');
        normalized = normalized.PadRight(normalized.Length + ((4 - normalized.Length % 4) % 4), '=');
        return Convert.FromBase64String(normalized);
    }

    private static string[] GetCookiePairs(HttpResponseMessage response)
    {
        if (!response.Headers.TryGetValues("Set-Cookie", out var values))
        {
            return [];
        }

        return values
            .Select(value => value.Split(';', 2)[0])
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .ToArray();
    }

    [TestMethod]
    public async Task Bff_UsesServerSideTokensOpaqueCookieAndAntiforgeryProtectedLogout()
    {
        const string bffHost = "https://rockpedia-bff.local";
        const string clientId = "rockpedia-bff-poc";
        var capturedRefreshTokens = new List<string>();

        using var bffFactory = new WebApplicationFactory<BffProgram>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Development");
                builder.ConfigureAppConfiguration((_, configuration) =>
                    configuration.AddInMemoryCollection(new Dictionary<string, string?>
                    {
                        ["Oidc:EnableRefreshTokens"] = "true"
                    }));
                builder.ConfigureServices(services =>
                    services.Configure<OpenIdConnectOptions>(
                        OpenIdConnectDefaults.AuthenticationScheme,
                        options => options.Backchannel = new HttpClient(
                            new RefreshTokenCaptureHandler(
                                _factory.Server.CreateHandler(),
                                capturedRefreshTokens))));
            });

        using var bffClient = bffFactory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true,
            BaseAddress = new Uri(bffHost)
        });

        using var challengeResponse = await bffClient.GetAsync("/bff/login");
        Assert.AreEqual(HttpStatusCode.Redirect, challengeResponse.StatusCode);
        Assert.IsNotNull(challengeResponse.Headers.Location);

        var authorizationUri = challengeResponse.Headers.Location.IsAbsoluteUri
            ? challengeResponse.Headers.Location
            : new Uri(new Uri("https://localhost/"), challengeResponse.Headers.Location!);
        Assert.AreEqual("https://localhost", authorizationUri.GetLeftPart(UriPartial.Authority));

        var authorizationParameters = QueryHelpers.ParseQuery(authorizationUri.Query);
        Assert.AreEqual(clientId, authorizationParameters["client_id"].ToString());
        Assert.AreEqual("code", authorizationParameters["response_type"].ToString());
        Assert.AreEqual("S256", authorizationParameters["code_challenge_method"].ToString());
        Assert.IsFalse(string.IsNullOrWhiteSpace(authorizationParameters["code_challenge"].ToString()));

        using var issuerChallenge = await _client.GetAsync(authorizationUri.PathAndQuery);
        Assert.AreEqual(HttpStatusCode.Redirect, issuerChallenge.StatusCode);
        var loginUri = new Uri(_client.BaseAddress!, issuerChallenge.Headers.Location!);
        var loginParameters = QueryHelpers.ParseQuery(loginUri.Query);
        var returnUrl = loginParameters["returnUrl"].ToString();

        using var loginPage = await _client.GetAsync(loginUri.PathAndQuery);
        Assert.AreEqual(HttpStatusCode.OK, loginPage.StatusCode);
        var loginHtml = await loginPage.Content.ReadAsStringAsync();
        var tokenMatch = Regex.Match(
            loginHtml,
            @"name=""__RequestVerificationToken"" value=""([^""]+)""");
        Assert.IsTrue(tokenMatch.Success);

        var antiforgeryCookies = GetCookiePairs(loginPage);
        Assert.IsTrue(antiforgeryCookies.Length > 0);
        using var loginRequest = new HttpRequestMessage(HttpMethod.Post, "/test/login")
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["username"] = "poc-user",
                ["password"] = "poc-password",
                ["returnUrl"] = returnUrl,
                ["__RequestVerificationToken"] = WebUtility.HtmlDecode(tokenMatch.Groups[1].Value)
            })
        };
        loginRequest.Headers.Add("Cookie", string.Join("; ", antiforgeryCookies));
        using var loginResponse = await _client.SendAsync(loginRequest);
        Assert.AreEqual(HttpStatusCode.Redirect, loginResponse.StatusCode);

        var issuerSessionCookies = GetCookiePairs(loginResponse)
            .Where(cookie => cookie.StartsWith("authgateway-poc.session=", StringComparison.Ordinal))
            .ToArray();
        Assert.IsTrue(issuerSessionCookies.Length > 0);

        using var authenticatedAuthorization = new HttpRequestMessage(
            HttpMethod.Get,
            authorizationUri.PathAndQuery);
        authenticatedAuthorization.Headers.Add("Cookie", string.Join("; ", issuerSessionCookies));
        using var callbackRedirect = await _client.SendAsync(authenticatedAuthorization);
        Assert.AreEqual(HttpStatusCode.Redirect, callbackRedirect.StatusCode);
        Assert.IsNotNull(callbackRedirect.Headers.Location);

        var callbackUri = callbackRedirect.Headers.Location.IsAbsoluteUri
            ? callbackRedirect.Headers.Location
            : new Uri(new Uri(bffHost), callbackRedirect.Headers.Location!);
        Assert.AreEqual(bffHost, callbackUri.GetLeftPart(UriPartial.Authority));
        Assert.AreEqual("/signin-oidc", callbackUri.AbsolutePath);

        using var bffCallback = await bffClient.GetAsync(callbackUri.PathAndQuery);
        Assert.AreEqual(HttpStatusCode.Redirect, bffCallback.StatusCode);
        Assert.AreEqual("/bff/session", bffCallback.Headers.Location?.OriginalString);

        using var sessionResponse = await bffClient.GetAsync("/bff/session");
        Assert.AreEqual(HttpStatusCode.OK, sessionResponse.StatusCode);
        var sessionJson = await sessionResponse.Content.ReadAsStringAsync();
        using var sessionDocument = JsonDocument.Parse(sessionJson);
        var session = sessionDocument.RootElement;
        Assert.IsTrue(session.GetProperty("authenticated").GetBoolean());
        Assert.IsTrue(session.GetProperty("hasServerSideAccessToken").GetBoolean());
        var bffDatabaseFactory = bffFactory.Services.GetRequiredService<IDbContextFactory<BffSessionDbContext>>();
        await using var bffDatabase = await bffDatabaseFactory.CreateDbContextAsync();
        var persistedSession = await bffDatabase.Sessions.AsNoTracking().SingleAsync(session => session.Subject == "poc-user-1");
        Assert.IsFalse(string.IsNullOrWhiteSpace(persistedSession.ProtectedTicket),
            "The ticket and its tokens must be protected and persisted server-side.");
        Assert.IsFalse(sessionJson.Contains("access_token", StringComparison.OrdinalIgnoreCase));
        Assert.IsFalse(sessionJson.Contains("id_token", StringComparison.OrdinalIgnoreCase));
        Assert.IsFalse(sessionJson.Contains("eyJ", StringComparison.Ordinal));

        var sessionCookie = GetCookiePairs(bffCallback)
            .Single(cookie => cookie.StartsWith("rockpedia-bff.session=", StringComparison.Ordinal));
        var consumedRefreshToken = capturedRefreshTokens.FirstOrDefault();
        Assert.IsFalse(string.IsNullOrWhiteSpace(consumedRefreshToken),
            "The authorization-code token response must include a refresh token for this explicit POC profile.");
        Assert.IsFalse(sessionCookie.Contains("eyJ", StringComparison.Ordinal),
            "The browser cookie must be an opaque server-side ticket reference, not a JWT.");
        Assert.IsTrue(
            bffCallback.Headers.TryGetValues("Set-Cookie", out var bffSetCookies));
        var sessionCookieHeader = bffSetCookies!.Single(value =>
            value.StartsWith("rockpedia-bff.session=", StringComparison.Ordinal));
        Assert.IsTrue(sessionCookieHeader.Contains("httponly", StringComparison.OrdinalIgnoreCase));
        Assert.IsTrue(sessionCookieHeader.Contains("secure", StringComparison.OrdinalIgnoreCase));
        Assert.IsTrue(sessionCookieHeader.Contains("samesite=lax", StringComparison.OrdinalIgnoreCase));
        Assert.IsFalse(sessionCookieHeader.Contains("domain=", StringComparison.OrdinalIgnoreCase),
            "The session cookie must remain host-only.");

        // A second independent host must be able to decrypt the cookie and retrieve
        // the same ticket using only the shared PostgreSQL session/key stores.
        using var replicaFactory = new WebApplicationFactory<BffProgram>()
            .WithWebHostBuilder(builder => builder.UseEnvironment("Development"));
        using var replicaClient = replicaFactory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri(bffHost)
        });
        using var replicaRequest = new HttpRequestMessage(HttpMethod.Get, "/bff/session");
        replicaRequest.Headers.Add("Cookie", sessionCookie);
        using var replicaResponse = await replicaClient.SendAsync(replicaRequest);
        Assert.AreEqual(HttpStatusCode.OK, replicaResponse.StatusCode,
            "A separate BFF host must accept the persisted session cookie.");
        using var replicaDocument = JsonDocument.Parse(await replicaResponse.Content.ReadAsStringAsync());
        Assert.IsTrue(replicaDocument.RootElement.GetProperty("authenticated").GetBoolean());

        // A host configured for another OIDC client must not accept this session,
        // even when it can access the same persistence database and Data Protection key ring.
        using var otherClientFactory = new WebApplicationFactory<BffProgram>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Development");
                builder.ConfigureAppConfiguration((_, configuration) =>
                    configuration.AddInMemoryCollection(new Dictionary<string, string?>
                    {
                        ["Oidc:ClientId"] = "another-consumer-client"
                    }));
                builder.ConfigureServices(services =>
                    services.Configure<OpenIdConnectOptions>(
                        OpenIdConnectDefaults.AuthenticationScheme,
                        options => options.Backchannel = new HttpClient(_factory.Server.CreateHandler())));
            });
        using var otherClient = otherClientFactory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri(bffHost)
        });
        using var crossClientRequest = new HttpRequestMessage(HttpMethod.Get, "/bff/session");
        crossClientRequest.Headers.Add("Cookie", sessionCookie);
        using var crossClientResponse = await otherClient.SendAsync(crossClientRequest);
        Assert.AreEqual(HttpStatusCode.Redirect, crossClientResponse.StatusCode,
            "A different consumer client must not accept another client's persisted BFF ticket.");

        using var stillValidRequest = new HttpRequestMessage(HttpMethod.Get, "/bff/session");
        stillValidRequest.Headers.Add("Cookie", sessionCookie);
        using var stillValidResponse = await replicaClient.SendAsync(stillValidRequest);
        Assert.AreEqual(HttpStatusCode.OK, stillValidResponse.StatusCode,
            "A cross-client lookup failure must not revoke or mutate the owning client's session.");

        using var csrfResponse = await bffClient.GetAsync("/bff/csrf");
        Assert.AreEqual(HttpStatusCode.OK, csrfResponse.StatusCode);
        using var csrfDocument = JsonDocument.Parse(await csrfResponse.Content.ReadAsStringAsync());
        var requestToken = csrfDocument.RootElement.GetProperty("requestToken").GetString();
        Assert.IsFalse(string.IsNullOrWhiteSpace(requestToken));

        using var refreshRequest = new HttpRequestMessage(HttpMethod.Post, "/bff/refresh")
        {
            Content = new StringContent(string.Empty)
        };
        refreshRequest.Headers.Add("X-CSRF-TOKEN", requestToken);
        using var refreshResponse = await bffClient.SendAsync(refreshRequest);
        Assert.AreEqual(HttpStatusCode.NoContent, refreshResponse.StatusCode,
            "The BFF must redeem the refresh token server-side and persist its rotated successor.");
        Assert.IsTrue(
            refreshResponse.Headers.TryGetValues("Set-Cookie", out var refreshedCookies) &&
            refreshedCookies.Any(value => value.StartsWith(
                "rockpedia-bff.session=", StringComparison.Ordinal)),
            "The BFF must renew the opaque browser cookie without creating a new session.");

        var refreshAttempt = await bffDatabase.RefreshAttempts.AsNoTracking().SingleAsync(attempt => attempt.SessionHandleHash == persistedSession.SessionHandleHash);
        Assert.AreEqual(RefreshAttemptStates.Ready, refreshAttempt.State);
        Assert.AreEqual(1L, refreshAttempt.Generation);
        var refreshedSession = await bffDatabase.Sessions.AsNoTracking().SingleAsync(session => session.SessionHandleHash == persistedSession.SessionHandleHash);
        Assert.AreNotEqual(persistedSession.ProtectedTicket, refreshedSession.ProtectedTicket,
            "The protected server-side ticket must be replaced with the rotated token set.");
        Assert.AreEqual(persistedSession.AbsoluteExpiresAt, refreshedSession.AbsoluteExpiresAt,
            "Refreshing must not extend the session's absolute lifetime.");
        Assert.IsTrue(refreshedSession.IdleExpiresAt >= persistedSession.IdleExpiresAt,
            "A successful refresh must slide the idle lifetime.");
        Assert.AreEqual(1, await bffDatabase.Sessions.CountAsync(session => session.Subject == "poc-user-1"),
            "Refreshing must reuse the existing server-side session instead of creating another session.");
        var rotatedRefreshToken = capturedRefreshTokens.Skip(1).FirstOrDefault();
        Assert.IsFalse(string.IsNullOrWhiteSpace(rotatedRefreshToken));
        Assert.AreNotEqual(consumedRefreshToken, rotatedRefreshToken,
            "The issuer must return a new refresh token after redemption.");

        // The issuer's zero reuse leeway must reject the consumed token and revoke
        // the authorization family, including the successor token.
        using var replayedTokenResponse = await _client.PostAsync("/connect/token",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["grant_type"] = "refresh_token",
                ["client_id"] = "rockpedia-bff-poc",
                ["client_secret"] = "poc-bff-secret",
                ["refresh_token"] = consumedRefreshToken!
            }));
        Assert.AreEqual(HttpStatusCode.BadRequest, replayedTokenResponse.StatusCode,
            "A consumed refresh token must be rejected immediately with zero reuse leeway.");

        using var revokedSuccessorResponse = await _client.PostAsync("/connect/token",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["grant_type"] = "refresh_token",
                ["client_id"] = "rockpedia-bff-poc",
                ["client_secret"] = "poc-bff-secret",
                ["refresh_token"] = rotatedRefreshToken!
            }));
        Assert.AreEqual(HttpStatusCode.BadRequest, revokedSuccessorResponse.StatusCode,
            "Replaying the consumed token must revoke the whole authorization family.");

        using var rejectedLogout = await bffClient.PostAsync("/bff/logout", new StringContent(string.Empty));
        Assert.AreEqual(HttpStatusCode.BadRequest, rejectedLogout.StatusCode);

        using var logoutRequest = new HttpRequestMessage(HttpMethod.Post, "/bff/logout")
        {
            Content = new StringContent(string.Empty)
        };
        logoutRequest.Headers.Add("X-CSRF-TOKEN", requestToken);
        using var logoutResponse = await bffClient.SendAsync(logoutRequest);
        Assert.AreEqual(HttpStatusCode.NoContent, logoutResponse.StatusCode);
        Assert.IsTrue(await bffDatabase.Sessions.AnyAsync(session =>
                session.SessionHandleHash == persistedSession.SessionHandleHash &&
                session.RevokedAt != null && session.RevocationReason == "local-logout"),
            "Local logout must revoke the persisted server-side session.");

        using var afterLogout = await bffClient.GetAsync("/bff/session");
        Assert.AreEqual(HttpStatusCode.Redirect, afterLogout.StatusCode,
            "The local BFF session must be invalidated after logout.");
    }

    [TestMethod]
    public async Task Bff_RpInitiatedLogout_RevokesLocalSessionBeforeIssuerRedirect()
    {
        const string bffHost = "https://rockpedia-bff.local";
        var capturedRefreshTokens = new List<string>();

        using var bffFactory = new WebApplicationFactory<BffProgram>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Development");
                builder.ConfigureServices(services =>
                    services.Configure<OpenIdConnectOptions>(
                        OpenIdConnectDefaults.AuthenticationScheme,
                        options => options.Backchannel = new HttpClient(
                            new RefreshTokenCaptureHandler(
                                _factory.Server.CreateHandler(),
                                capturedRefreshTokens))));
            });

        using var bffClient = bffFactory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true,
            BaseAddress = new Uri(bffHost)
        });

        using var challengeResponse = await bffClient.GetAsync("/bff/login");
        Assert.AreEqual(HttpStatusCode.Redirect, challengeResponse.StatusCode);
        var authorizationUri = challengeResponse.Headers.Location!.IsAbsoluteUri
            ? challengeResponse.Headers.Location
            : new Uri(new Uri("https://localhost/"), challengeResponse.Headers.Location!);

        using var issuerChallenge = await _client.GetAsync(authorizationUri.PathAndQuery);
        Assert.AreEqual(HttpStatusCode.Redirect, issuerChallenge.StatusCode);
        var loginUri = new Uri(_client.BaseAddress!, issuerChallenge.Headers.Location!);
        var loginParameters = QueryHelpers.ParseQuery(loginUri.Query);

        using var loginPage = await _client.GetAsync(loginUri.PathAndQuery);
        Assert.AreEqual(HttpStatusCode.OK, loginPage.StatusCode);
        var loginHtml = await loginPage.Content.ReadAsStringAsync();
        var tokenMatch = Regex.Match(
            loginHtml,
            @"name=""__RequestVerificationToken"" value=""([^""]+)""");
        Assert.IsTrue(tokenMatch.Success);

        var antiforgeryCookies = GetCookiePairs(loginPage);
        using var loginRequest = new HttpRequestMessage(HttpMethod.Post, "/test/login")
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["username"] = "poc-user",
                ["password"] = "poc-password",
                ["returnUrl"] = loginParameters["returnUrl"].ToString(),
                ["__RequestVerificationToken"] = WebUtility.HtmlDecode(tokenMatch.Groups[1].Value)
            })
        };
        loginRequest.Headers.Add("Cookie", string.Join("; ", antiforgeryCookies));
        using var loginResponse = await _client.SendAsync(loginRequest);
        Assert.AreEqual(HttpStatusCode.Redirect, loginResponse.StatusCode);

        var issuerSessionCookies = GetCookiePairs(loginResponse)
            .Where(cookie => cookie.StartsWith("authgateway-poc.session=", StringComparison.Ordinal))
            .ToArray();
        Assert.IsTrue(issuerSessionCookies.Length > 0);

        using var authenticatedAuthorization = new HttpRequestMessage(
            HttpMethod.Get,
            authorizationUri.PathAndQuery);
        authenticatedAuthorization.Headers.Add("Cookie", string.Join("; ", issuerSessionCookies));
        using var callbackRedirect = await _client.SendAsync(authenticatedAuthorization);
        Assert.AreEqual(HttpStatusCode.Redirect, callbackRedirect.StatusCode);

        var callbackUri = callbackRedirect.Headers.Location!.IsAbsoluteUri
            ? callbackRedirect.Headers.Location
            : new Uri(new Uri(bffHost), callbackRedirect.Headers.Location!);
        using var bffCallback = await bffClient.GetAsync(callbackUri.PathAndQuery);
        Assert.AreEqual(HttpStatusCode.Redirect, bffCallback.StatusCode);
        Assert.AreEqual("/bff/session", bffCallback.Headers.Location?.OriginalString);

        using var sessionResponse = await bffClient.GetAsync("/bff/session");
        Assert.AreEqual(HttpStatusCode.OK, sessionResponse.StatusCode);

        var databaseFactory = bffFactory.Services.GetRequiredService<IDbContextFactory<BffSessionDbContext>>();
        await using var database = await databaseFactory.CreateDbContextAsync();
        var session = await database.Sessions.AsNoTracking()
            .Where(item => item.Subject == "poc-user-1" && item.ClientId == "rockpedia-bff-poc")
            .OrderByDescending(item => item.CreatedAt)
            .FirstAsync();
        Assert.IsNull(session.RevokedAt);
        Assert.IsFalse(string.IsNullOrWhiteSpace(session.ProviderSessionId),
            "The BFF must persist the issuer's stable OP session identifier from the validated ID Token.");

        await using (var issuerScope = _factory.Services.CreateAsyncScope())
        {
            var issuerDatabase = issuerScope.ServiceProvider.GetRequiredService<PocDbContext>();
            var opSession = await issuerDatabase.OpSessions.AsNoTracking()
                .SingleAsync(item => item.SessionId == session.ProviderSessionId);
            Assert.IsNull(opSession.RevokedAt);
            Assert.IsTrue(await issuerDatabase.OpClientSessions.AnyAsync(item =>
                item.SessionId == session.ProviderSessionId &&
                item.ClientId == "rockpedia-bff-poc" &&
                item.Subject == "poc-user-1"));
        }

        using var csrfResponse = await bffClient.GetAsync("/bff/csrf");
        Assert.AreEqual(HttpStatusCode.OK, csrfResponse.StatusCode);
        using var csrfDocument = JsonDocument.Parse(await csrfResponse.Content.ReadAsStringAsync());
        var requestToken = csrfDocument.RootElement.GetProperty("requestToken").GetString();
        Assert.IsFalse(string.IsNullOrWhiteSpace(requestToken));

        using var rejectedLogout = new HttpRequestMessage(HttpMethod.Post, "/bff/logout/oidc")
        {
            Content = new StringContent(string.Empty)
        };
        using var rejectedResponse = await bffClient.SendAsync(rejectedLogout);
        Assert.AreEqual(HttpStatusCode.BadRequest, rejectedResponse.StatusCode);

        using var logoutRequest = new HttpRequestMessage(HttpMethod.Post, "/bff/logout/oidc")
        {
            Content = new StringContent(string.Empty)
        };
        logoutRequest.Headers.Add("X-CSRF-TOKEN", requestToken);
        using var logoutResponse = await bffClient.SendAsync(logoutRequest);
        Assert.AreEqual(HttpStatusCode.Redirect, logoutResponse.StatusCode);
        Assert.IsNotNull(logoutResponse.Headers.Location);

        var endSessionUri = logoutResponse.Headers.Location.IsAbsoluteUri
            ? logoutResponse.Headers.Location
            : new Uri(new Uri("https://localhost/"), logoutResponse.Headers.Location!);
        Assert.AreEqual("/connect/logout", endSessionUri.AbsolutePath);
        var endSessionParameters = QueryHelpers.ParseQuery(endSessionUri.Query);
        // RP-Initiated Logout permits the client to be identified by id_token_hint;
        // client_id is optional when the hint is present.
        if (endSessionParameters.TryGetValue("client_id", out var endSessionClientId))
        {
            Assert.AreEqual("rockpedia-bff-poc", endSessionClientId.ToString());
        }
        Assert.IsFalse(string.IsNullOrWhiteSpace(endSessionParameters["id_token_hint"].ToString()));
        Assert.AreEqual(
            $"{bffHost}/signout-callback-oidc",
            endSessionParameters["post_logout_redirect_uri"].ToString());
        var state = endSessionParameters["state"].ToString();
        Assert.IsFalse(string.IsNullOrWhiteSpace(state));

        await using var refreshedDatabase = await databaseFactory.CreateDbContextAsync();
        var revokedSession = await refreshedDatabase.Sessions.AsNoTracking()
            .SingleAsync(item => item.SessionHandleHash == session.SessionHandleHash);
        Assert.IsNotNull(revokedSession.RevokedAt,
            "The local BFF session must be revoked before the browser is sent to the OP.");

        using var issuerLogoutRequest = new HttpRequestMessage(HttpMethod.Get, endSessionUri.PathAndQuery);
        issuerLogoutRequest.Headers.Add("Cookie", string.Join("; ", issuerSessionCookies));
        using var issuerLogoutResponse = await _client.SendAsync(issuerLogoutRequest);
        Assert.AreEqual(HttpStatusCode.Redirect, issuerLogoutResponse.StatusCode);

        await using (var issuerScope = _factory.Services.CreateAsyncScope())
        {
            var issuerDatabase = issuerScope.ServiceProvider.GetRequiredService<PocDbContext>();
            var revokedOpSession = await issuerDatabase.OpSessions.AsNoTracking()
                .SingleAsync(item => item.SessionId == session.ProviderSessionId);
            Assert.IsNotNull(revokedOpSession.RevokedAt,
                "RP-Initiated Logout must revoke the OP session record.");
        }

        string issuerLogoutToken;
        await using (var outboxScope = _factory.Services.CreateAsyncScope())
        {
            var issuerDatabase = outboxScope.ServiceProvider.GetRequiredService<PocDbContext>();
            var delivery = await issuerDatabase.BackchannelLogoutOutbox.AsNoTracking()
                .SingleAsync(item =>
                    item.SessionId == session.ProviderSessionId &&
                    item.ClientId == "rockpedia-bff-poc");
            Assert.AreEqual("pending", delivery.Status,
                "The issuer must persist the Logout Token before attempting delivery.");
            Assert.AreEqual(
                "https://rockpedia-bff.local/bff/backchannel-logout",
                delivery.Endpoint);
            Assert.IsFalse(string.IsNullOrWhiteSpace(delivery.TokenId));
            issuerLogoutToken = delivery.LogoutToken;
            var issuedLogoutToken = new JsonWebTokenHandler().ReadJsonWebToken(issuerLogoutToken);
            Assert.AreEqual(SecurityAlgorithms.RsaSha256, issuedLogoutToken.Alg);
            Assert.AreEqual("logout+jwt", issuedLogoutToken.Typ);
        }

        using var backchannelDelivery = new FormUrlEncodedContent(
            new Dictionary<string, string> { ["logout_token"] = issuerLogoutToken });
        using var backchannelResponse = await bffClient.PostAsync(
            "/bff/backchannel-logout",
            backchannelDelivery);
        Assert.AreEqual(HttpStatusCode.NoContent, backchannelResponse.StatusCode,
            "The consumer must accept the issuer-signed Logout Token using discovery JWKS.");

        using var revokedSessionRequest = new HttpRequestMessage(
            HttpMethod.Get,
            authorizationUri.PathAndQuery);
        revokedSessionRequest.Headers.Add("Cookie", string.Join("; ", issuerSessionCookies));
        using var revokedSessionResponse = await _client.SendAsync(revokedSessionRequest);
        Assert.AreEqual(HttpStatusCode.Redirect, revokedSessionResponse.StatusCode,
            "A revoked OP session cookie must no longer authorize a new protocol request.");
        var reauthenticationLocation = revokedSessionResponse.Headers.Location;
        var reauthenticationPath = reauthenticationLocation is null
            ? null
            : reauthenticationLocation.IsAbsoluteUri
                ? reauthenticationLocation.AbsolutePath
                : reauthenticationLocation.OriginalString.Split('?', 2)[0];
        Assert.AreEqual(
            "/test/login",
            reauthenticationPath,
            "A revoked OP session must be forced back through authentication.");

        Assert.IsNotNull(issuerLogoutResponse.Headers.Location);

        var postLogoutCallback = issuerLogoutResponse.Headers.Location.IsAbsoluteUri
            ? issuerLogoutResponse.Headers.Location
            : new Uri(new Uri(bffHost), issuerLogoutResponse.Headers.Location!);
        Assert.AreEqual("/signout-callback-oidc", postLogoutCallback.AbsolutePath);
        Assert.AreEqual(state, QueryHelpers.ParseQuery(postLogoutCallback.Query)["state"].ToString());

        using var callbackResponse = await bffClient.GetAsync(postLogoutCallback.PathAndQuery);
        Assert.AreEqual(HttpStatusCode.Redirect, callbackResponse.StatusCode);
        Assert.AreEqual("/", callbackResponse.Headers.Location?.OriginalString);

        using var afterLogout = await bffClient.GetAsync("/bff/session");
        Assert.AreEqual(HttpStatusCode.Redirect, afterLogout.StatusCode,
            "The browser must remain signed out after the RP-Initiated Logout callback.");
    }

    [TestMethod]
    public async Task Bff_BackchannelLogout_ValidatesTokenRevokesOnlyMatchingSessionAndIsIdempotent()
    {
        using var bffFactory = new WebApplicationFactory<BffProgram>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Development");
                builder.ConfigureServices(services =>
                    services.Configure<OpenIdConnectOptions>(
                        OpenIdConnectDefaults.AuthenticationScheme,
                        options => options.Backchannel = new HttpClient(_factory.Server.CreateHandler())));
            });

        using var bffClient = bffFactory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri("https://rockpedia-bff.local")
        });

        var databaseFactory = bffFactory.Services
            .GetRequiredService<IDbContextFactory<BffSessionDbContext>>();
        const string targetHash = "bcl-target-session-hash";
        const string otherSessionHash = "bcl-other-session-hash";
        const string otherClientHash = "bcl-other-client-session-hash";
        await using (var database = await databaseFactory.CreateDbContextAsync())
        {
            database.Sessions.AddRange(
                new BffSessionRecord
                {
                    SessionHandleHash = targetHash,
                    ClientId = "rockpedia-bff-poc",
                    Issuer = "https://localhost/",
                    Subject = "poc-user-1",
                    ProviderSessionId = "bcl-target-sid",
                    ProtectedTicket = "protected-ticket",
                    CreatedAt = DateTimeOffset.UtcNow,
                    LastSeenAt = DateTimeOffset.UtcNow,
                    IdleExpiresAt = DateTimeOffset.UtcNow.AddMinutes(20),
                    AbsoluteExpiresAt = DateTimeOffset.UtcNow.AddHours(1),
                    ConcurrencyVersion = 1
                },
                new BffSessionRecord
                {
                    SessionHandleHash = otherSessionHash,
                    ClientId = "rockpedia-bff-poc",
                    Issuer = "https://localhost/",
                    Subject = "poc-user-1",
                    ProviderSessionId = "bcl-other-sid",
                    ProtectedTicket = "other-protected-ticket",
                    CreatedAt = DateTimeOffset.UtcNow,
                    LastSeenAt = DateTimeOffset.UtcNow,
                    IdleExpiresAt = DateTimeOffset.UtcNow.AddMinutes(20),
                    AbsoluteExpiresAt = DateTimeOffset.UtcNow.AddHours(1),
                    ConcurrencyVersion = 1
                },
                new BffSessionRecord
                {
                    SessionHandleHash = otherClientHash,
                    ClientId = "another-client",
                    Issuer = "https://localhost/",
                    Subject = "poc-user-1",
                    ProviderSessionId = "bcl-target-sid",
                    ProtectedTicket = "another-client-ticket",
                    CreatedAt = DateTimeOffset.UtcNow,
                    LastSeenAt = DateTimeOffset.UtcNow,
                    IdleExpiresAt = DateTimeOffset.UtcNow.AddMinutes(20),
                    AbsoluteExpiresAt = DateTimeOffset.UtcNow.AddHours(1),
                    ConcurrencyVersion = 1
                });
            await database.SaveChangesAsync();
        }

        var signingCredentials = _factory.Services
            .GetRequiredService<IOptionsMonitor<OpenIddictServerOptions>>()
            .CurrentValue.SigningCredentials
            .First();

        var now = DateTimeOffset.UtcNow;
        var tokenId = Guid.NewGuid().ToString("N");
        var logoutToken = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = "https://localhost/",
            Audience = "rockpedia-bff-poc",
            IssuedAt = now.UtcDateTime,
            NotBefore = now.AddSeconds(-1).UtcDateTime,
            Expires = now.AddMinutes(1).UtcDateTime,
            TokenType = "logout+jwt",
            SigningCredentials = signingCredentials,
            Claims = new Dictionary<string, object>
            {
                ["jti"] = tokenId,
                ["sub"] = "poc-user-1",
                ["sid"] = "bcl-target-sid",
                ["events"] = new Dictionary<string, object>
                {
                    ["http://schemas.openid.net/event/backchannel-logout"] =
                        new Dictionary<string, object>()
                }
            }
        });

        using var delivery = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["logout_token"] = logoutToken
        });
        using var response = await bffClient.PostAsync("/bff/backchannel-logout", delivery);
        Assert.AreEqual(HttpStatusCode.NoContent, response.StatusCode);

        await using (var database = await databaseFactory.CreateDbContextAsync())
        {
            var target = await database.Sessions.AsNoTracking()
                .SingleAsync(session => session.SessionHandleHash == targetHash);
            var otherSession = await database.Sessions.AsNoTracking()
                .SingleAsync(session => session.SessionHandleHash == otherSessionHash);
            var otherClient = await database.Sessions.AsNoTracking()
                .SingleAsync(session => session.SessionHandleHash == otherClientHash);

            Assert.IsNotNull(target.RevokedAt);
            Assert.AreEqual("backchannel-logout", target.RevocationReason);
            Assert.AreEqual(string.Empty, target.ProtectedTicket);
            Assert.IsNull(otherSession.RevokedAt,
                "A sid-specific logout must not revoke another OP session for the same subject.");
            Assert.IsNull(otherClient.RevokedAt,
                "A BCL request must never revoke a session belonging to another client.");
            var replayRecord = await database.BackchannelLogoutReplays.SingleAsync(item => item.TokenId == tokenId);
            Assert.AreEqual(1, await database.BackchannelLogoutReplays.CountAsync(item => item.TokenId == tokenId));
            Assert.IsTrue(replayRecord.ExpiresAt > DateTimeOffset.UtcNow,
                "Replay protection must be retained until the signed Logout Token can no longer be accepted.");
        }

        var longLivedToken = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = "https://localhost/",
            Audience = "rockpedia-bff-poc",
            IssuedAt = now.UtcDateTime,
            NotBefore = now.AddSeconds(-1).UtcDateTime,
            Expires = now.AddMinutes(10).UtcDateTime,
            TokenType = "logout+jwt",
            SigningCredentials = signingCredentials,
            Claims = new Dictionary<string, object>
            {
                ["jti"] = Guid.NewGuid().ToString("N"),
                ["sub"] = "poc-user-1",
                ["sid"] = "bcl-target-sid",
                ["events"] = new Dictionary<string, object>
                {
                    ["http://schemas.openid.net/event/backchannel-logout"] = new Dictionary<string, object>()
                }
            }
        });
        using var longLivedDelivery = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["logout_token"] = longLivedToken
        });
        using var longLivedResponse = await bffClient.PostAsync("/bff/backchannel-logout", longLivedDelivery);
        Assert.AreEqual(HttpStatusCode.BadRequest, longLivedResponse.StatusCode,
            "The consumer must reject Logout Tokens with an excessive lifetime.");

        using var replay = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["logout_token"] = logoutToken
        });
        using var replayResponse = await bffClient.PostAsync("/bff/backchannel-logout", replay);
        Assert.AreEqual(HttpStatusCode.NoContent, replayResponse.StatusCode);

        await using var replayDatabase = await databaseFactory.CreateDbContextAsync();
        Assert.AreEqual(1, await replayDatabase.BackchannelLogoutReplays.CountAsync(item => item.TokenId == tokenId),
            "A duplicate valid Logout Token must be acknowledged without a second mutation.");
    }

    [TestMethod]
    public async Task Bff_BackchannelLogout_UnknownSigningKeyReturnsRetryableUnavailable()
    {
        using var bffFactory = new WebApplicationFactory<BffProgram>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Development");
                builder.ConfigureServices(services =>
                    services.Configure<OpenIdConnectOptions>(
                        OpenIdConnectDefaults.AuthenticationScheme,
                        options => options.Backchannel = new HttpClient(_factory.Server.CreateHandler())));
            });

        using var bffClient = bffFactory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri("https://rockpedia-bff.local")
        });

        using var rsa = RSA.Create(2048);
        var credentials = new SigningCredentials(
            new RsaSecurityKey(rsa) { KeyId = "unpublished-rollover-key" },
            SecurityAlgorithms.RsaSha256);
        var now = DateTimeOffset.UtcNow;
        var tokenId = Guid.NewGuid().ToString("N");
        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = "https://localhost/",
            Audience = "rockpedia-bff-poc",
            IssuedAt = now.UtcDateTime,
            NotBefore = now.AddSeconds(-1).UtcDateTime,
            Expires = now.AddMinutes(1).UtcDateTime,
            TokenType = "logout+jwt",
            SigningCredentials = credentials,
            Claims = new Dictionary<string, object>
            {
                ["jti"] = tokenId,
                ["sub"] = "poc-user-1",
                ["sid"] = "unknown-key-session",
                ["events"] = new Dictionary<string, object>
                {
                    ["http://schemas.openid.net/event/backchannel-logout"] = new Dictionary<string, object>()
                }
            }
        });

        using var delivery = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["logout_token"] = token
        });
        using var response = await bffClient.PostAsync("/bff/backchannel-logout", delivery);
        Assert.AreEqual(HttpStatusCode.ServiceUnavailable, response.StatusCode,
            "An unknown signing key may indicate JWKS rollover and must remain retryable.");

        var databaseFactory = bffFactory.Services
            .GetRequiredService<IDbContextFactory<BffSessionDbContext>>();
        await using var database = await databaseFactory.CreateDbContextAsync();
        Assert.AreEqual(0, await database.BackchannelLogoutReplays.CountAsync(item => item.TokenId == tokenId),
            "An unvalidated token must not consume a replay key.");
        Assert.AreEqual(0, await database.Sessions.CountAsync(item => item.ProviderSessionId == "unknown-key-session"),
            "An unvalidated token must not mutate local sessions.");
    }

    [TestMethod]
    public async Task Issuer_BackchannelLogoutDispatcher_DeliversPersistedOutboxTokenAndAcknowledgesOnlyAfterSuccess()
    {
        var completion = new TaskCompletionSource<(Uri? Uri, string? Body)>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        using var httpClient = new HttpClient(new BackchannelDeliveryHandler(completion));
        var dispatcher = new PocBackchannelLogoutDispatcher(
            _factory.Services.GetRequiredService<IServiceScopeFactory>(),
            new FixedHttpClientFactory(httpClient),
            TimeProvider.System,
            _factory.Services.GetRequiredService<IConfiguration>(),
            _factory.Services.GetRequiredService<PocBackchannelLogoutAckState>(),
            _factory.Services.GetRequiredService<PocBackchannelLogoutDispatchState>(),
            NullLogger<PocBackchannelLogoutDispatcher>.Instance);

        var sessionId = Guid.NewGuid().ToString("N");
        var clientId = "dispatcher-test-client";
        var outboxId = Guid.NewGuid();
        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            var database = scope.ServiceProvider.GetRequiredService<PocDbContext>();
            await database.BackchannelLogoutOutbox
                .Where(record => record.Status == "pending" || record.Status == "processing")
                .ExecuteUpdateAsync(update => update
                    .SetProperty(record => record.Status, "delivered")
                    .SetProperty(record => record.DeliveredAt, DateTimeOffset.UtcNow)
                    .SetProperty(record => record.LeaseExpiresAt, (DateTimeOffset?)null));
            database.BackchannelLogoutOutbox.Add(new PocBackchannelLogoutOutboxRecord
            {
                Id = outboxId,
                SessionId = sessionId,
                ClientId = clientId,
                Endpoint = "https://consumer.example/bff/backchannel-logout",
                LogoutToken = "opaque-test-logout-token",
                TokenId = Guid.NewGuid().ToString("N"),
                Status = "pending",
                Attempts = 0,
                NextAttemptAt = DateTimeOffset.UtcNow,
                ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(2),
                CreatedAt = DateTimeOffset.UtcNow
            });
            await database.SaveChangesAsync();
        }

        await dispatcher.StartAsync(CancellationToken.None);
        try
        {
            var deliveredRequest = await completion.Task.WaitAsync(TimeSpan.FromSeconds(10));
            var deadline = DateTimeOffset.UtcNow.AddSeconds(5);
            PocBackchannelLogoutOutboxRecord? persisted = null;
            while (DateTimeOffset.UtcNow < deadline)
            {
                await using var pollScope = _factory.Services.CreateAsyncScope();
                var pollDatabase = pollScope.ServiceProvider.GetRequiredService<PocDbContext>();
                persisted = await pollDatabase.BackchannelLogoutOutbox.AsNoTracking()
                    .SingleAsync(record => record.Id == outboxId);
                if (persisted.Status == "delivered")
                {
                    break;
                }

                await Task.Delay(TimeSpan.FromMilliseconds(50));
            }

            Assert.AreEqual(
                new Uri("https://consumer.example/bff/backchannel-logout"),
                deliveredRequest.Uri);
            Assert.AreEqual(
                "logout_token=opaque-test-logout-token",
                deliveredRequest.Body);

            Assert.IsNotNull(persisted);
            Assert.AreEqual("delivered", persisted.Status);
            Assert.AreEqual(1, persisted.Attempts);
            Assert.IsNotNull(persisted.DeliveredAt);
            Assert.IsNull(persisted.LeaseExpiresAt);
            Assert.IsNull(persisted.LeaseId);
        }
        finally
        {
            await dispatcher.StopAsync(CancellationToken.None);
        }
    }

    [TestMethod]
    public async Task Issuer_BackchannelLogoutDispatcher_MarksPermanentClientErrorsAsFailed()
    {
        var handler = new StatusCodeDeliveryHandler(HttpStatusCode.TemporaryRedirect);
        using var httpClient = new HttpClient(handler);
        var dispatcher = new PocBackchannelLogoutDispatcher(
            _factory.Services.GetRequiredService<IServiceScopeFactory>(),
            new FixedHttpClientFactory(httpClient),
            TimeProvider.System,
            _factory.Services.GetRequiredService<IConfiguration>(),
            _factory.Services.GetRequiredService<PocBackchannelLogoutAckState>(),
            _factory.Services.GetRequiredService<PocBackchannelLogoutDispatchState>(),
            NullLogger<PocBackchannelLogoutDispatcher>.Instance);
        var outboxId = Guid.NewGuid();

        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            var database = scope.ServiceProvider.GetRequiredService<PocDbContext>();
            database.BackchannelLogoutOutbox.Add(new PocBackchannelLogoutOutboxRecord
            {
                Id = outboxId,
                SessionId = Guid.NewGuid().ToString("N"),
                ClientId = "permanent-error-test-client",
                Endpoint = "https://consumer.example/bff/backchannel-logout",
                LogoutToken = "opaque-test-logout-token",
                TokenId = Guid.NewGuid().ToString("N"),
                Status = PocBackchannelLogoutOutboxStates.Pending,
                Attempts = 0,
                NextAttemptAt = DateTimeOffset.UtcNow,
                ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(2),
                CreatedAt = DateTimeOffset.UtcNow
            });
            await database.SaveChangesAsync();
        }

        await dispatcher.StartAsync(CancellationToken.None);
        try
        {
            PocBackchannelLogoutOutboxRecord? persisted = null;
            var deadline = DateTimeOffset.UtcNow.AddSeconds(10);
            while (DateTimeOffset.UtcNow < deadline)
            {
                await using var pollScope = _factory.Services.CreateAsyncScope();
                var database = pollScope.ServiceProvider.GetRequiredService<PocDbContext>();
                persisted = await database.BackchannelLogoutOutbox.AsNoTracking()
                    .SingleAsync(record => record.Id == outboxId);
                if (persisted.Status == PocBackchannelLogoutOutboxStates.Failed)
                {
                    break;
                }

                await Task.Delay(TimeSpan.FromMilliseconds(50));
            }

            Assert.IsNotNull(persisted);
            Assert.AreEqual(PocBackchannelLogoutOutboxStates.Failed, persisted.Status);
            Assert.AreEqual("http-307", persisted.LastError);
            Assert.AreEqual(1, persisted.Attempts);
            Assert.IsNull(persisted.LeaseId);
            Assert.AreEqual(1, handler.RequestCount);
        }
        finally
        {
            await dispatcher.StopAsync(CancellationToken.None);
        }
    }

    [TestMethod]
    public async Task Issuer_BackchannelLogoutDispatcher_RetriesTransientErrorsWithoutChangingLogoutToken()
    {
        var handler = new StatusCodeDeliveryHandler(HttpStatusCode.ServiceUnavailable);
        using var httpClient = new HttpClient(handler);
        var dispatcher = new PocBackchannelLogoutDispatcher(
            _factory.Services.GetRequiredService<IServiceScopeFactory>(),
            new FixedHttpClientFactory(httpClient),
            TimeProvider.System,
            _factory.Services.GetRequiredService<IConfiguration>(),
            _factory.Services.GetRequiredService<PocBackchannelLogoutAckState>(),
            _factory.Services.GetRequiredService<PocBackchannelLogoutDispatchState>(),
            NullLogger<PocBackchannelLogoutDispatcher>.Instance);
        var outboxId = Guid.NewGuid();
        const string logoutToken = "same-logout-token-for-every-retry";

        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            var database = scope.ServiceProvider.GetRequiredService<PocDbContext>();
            database.BackchannelLogoutOutbox.Add(new PocBackchannelLogoutOutboxRecord
            {
                Id = outboxId,
                SessionId = Guid.NewGuid().ToString("N"),
                ClientId = "transient-error-test-client",
                Endpoint = "https://consumer.example/bff/backchannel-logout",
                LogoutToken = logoutToken,
                TokenId = Guid.NewGuid().ToString("N"),
                Status = PocBackchannelLogoutOutboxStates.Pending,
                Attempts = 0,
                NextAttemptAt = DateTimeOffset.UtcNow,
                ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(2),
                CreatedAt = DateTimeOffset.UtcNow
            });
            await database.SaveChangesAsync();
        }

        await dispatcher.StartAsync(CancellationToken.None);
        try
        {
            PocBackchannelLogoutOutboxRecord? persisted = null;
            var deadline = DateTimeOffset.UtcNow.AddSeconds(10);
            while (DateTimeOffset.UtcNow < deadline)
            {
                await using var pollScope = _factory.Services.CreateAsyncScope();
                var database = pollScope.ServiceProvider.GetRequiredService<PocDbContext>();
                persisted = await database.BackchannelLogoutOutbox.AsNoTracking()
                    .SingleAsync(record => record.Id == outboxId);
                if (persisted.Status == PocBackchannelLogoutOutboxStates.Pending &&
                    persisted.Attempts == 1)
                {
                    break;
                }

                await Task.Delay(TimeSpan.FromMilliseconds(50));
            }

            Assert.IsNotNull(persisted);
            Assert.AreEqual(PocBackchannelLogoutOutboxStates.Pending, persisted.Status);
            Assert.AreEqual("http-503", persisted.LastError);
            Assert.AreEqual(1, persisted.Attempts);
            Assert.IsNull(persisted.LeaseId);
            Assert.IsTrue(persisted.NextAttemptAt > DateTimeOffset.UtcNow);
            Assert.AreEqual(1, handler.RequestCount);
            Assert.AreEqual(logoutToken, handler.LastLogoutToken);
        }
        finally
        {
            await dispatcher.StopAsync(CancellationToken.None);
        }
    }

    [TestMethod]
    public async Task Issuer_BackchannelLogoutDispatcher_ExpiresPendingTokensWithoutAttemptingDelivery()
    {
        var handler = new StatusCodeDeliveryHandler(HttpStatusCode.NoContent);
        using var httpClient = new HttpClient(handler);
        var dispatcher = new PocBackchannelLogoutDispatcher(
            _factory.Services.GetRequiredService<IServiceScopeFactory>(),
            new FixedHttpClientFactory(httpClient),
            TimeProvider.System,
            _factory.Services.GetRequiredService<IConfiguration>(),
            _factory.Services.GetRequiredService<PocBackchannelLogoutAckState>(),
            _factory.Services.GetRequiredService<PocBackchannelLogoutDispatchState>(),
            NullLogger<PocBackchannelLogoutDispatcher>.Instance);
        var outboxId = Guid.NewGuid();

        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            var database = scope.ServiceProvider.GetRequiredService<PocDbContext>();
            database.BackchannelLogoutOutbox.Add(new PocBackchannelLogoutOutboxRecord
            {
                Id = outboxId,
                SessionId = Guid.NewGuid().ToString("N"),
                ClientId = "expired-token-test-client",
                Endpoint = "https://consumer.example/bff/backchannel-logout",
                LogoutToken = "expired-test-logout-token",
                TokenId = Guid.NewGuid().ToString("N"),
                Status = PocBackchannelLogoutOutboxStates.Pending,
                Attempts = 0,
                NextAttemptAt = DateTimeOffset.UtcNow.AddMinutes(-3),
                ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(-1),
                CreatedAt = DateTimeOffset.UtcNow.AddMinutes(-3)
            });
            await database.SaveChangesAsync();
        }

        await dispatcher.StartAsync(CancellationToken.None);
        try
        {
            PocBackchannelLogoutOutboxRecord? persisted = null;
            var deadline = DateTimeOffset.UtcNow.AddSeconds(10);
            while (DateTimeOffset.UtcNow < deadline)
            {
                await using var pollScope = _factory.Services.CreateAsyncScope();
                var database = pollScope.ServiceProvider.GetRequiredService<PocDbContext>();
                persisted = await database.BackchannelLogoutOutbox.AsNoTracking()
                    .SingleAsync(record => record.Id == outboxId);
                if (persisted.Status == PocBackchannelLogoutOutboxStates.Expired)
                {
                    break;
                }

                await Task.Delay(TimeSpan.FromMilliseconds(50));
            }

            Assert.IsNotNull(persisted);
            Assert.AreEqual(PocBackchannelLogoutOutboxStates.Expired, persisted.Status);
            Assert.AreEqual("logout-token-expired", persisted.LastError);
            Assert.AreEqual(0, persisted.Attempts);
            Assert.IsNull(persisted.LeaseId);
            Assert.AreEqual(0, handler.RequestCount);
        }
        finally
        {
            await dispatcher.StopAsync(CancellationToken.None);
        }
    }

    [TestMethod]
    public async Task Issuer_BackchannelLogoutDispatcher_RedeliversAfterProcessStopsBeforeAcknowledgement()
    {
        const string logoutToken = "same-logout-token-after-ambiguous-delivery";
        var outboxId = Guid.NewGuid();

        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            var database = scope.ServiceProvider.GetRequiredService<PocDbContext>();
            database.BackchannelLogoutOutbox.Add(new PocBackchannelLogoutOutboxRecord
            {
                Id = outboxId,
                SessionId = Guid.NewGuid().ToString("N"),
                ClientId = "crash-recovery-test-client",
                Endpoint = "https://consumer.example/bff/backchannel-logout",
                LogoutToken = logoutToken,
                TokenId = Guid.NewGuid().ToString("N"),
                Status = PocBackchannelLogoutOutboxStates.Pending,
                Attempts = 0,
                NextAttemptAt = DateTimeOffset.UtcNow,
                ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(3),
                CreatedAt = DateTimeOffset.UtcNow
            });
            await database.SaveChangesAsync();
        }

        // The consumer accepts/processes the Logout Token, but the issuer never
        // receives its HTTP acknowledgement before this worker is stopped.
        var firstHandler = new DeliveryAcceptedButAckWithheldHandler();
        using var firstClient = new HttpClient(firstHandler);
        var firstDispatcher = new PocBackchannelLogoutDispatcher(
            _factory.Services.GetRequiredService<IServiceScopeFactory>(),
            new FixedHttpClientFactory(firstClient),
            TimeProvider.System,
            _factory.Services.GetRequiredService<IConfiguration>(),
            _factory.Services.GetRequiredService<PocBackchannelLogoutAckState>(),
            _factory.Services.GetRequiredService<PocBackchannelLogoutDispatchState>(),
            NullLogger<PocBackchannelLogoutDispatcher>.Instance);

        await firstDispatcher.StartAsync(CancellationToken.None);
        try
        {
            Assert.AreEqual(
                logoutToken,
                await firstHandler.AcceptedToken.Task.WaitAsync(TimeSpan.FromSeconds(10)));
        }
        finally
        {
            await firstDispatcher.StopAsync(CancellationToken.None);
        }

        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            var database = scope.ServiceProvider.GetRequiredService<PocDbContext>();
            var interrupted = await database.BackchannelLogoutOutbox.AsNoTracking()
                .SingleAsync(record => record.Id == outboxId);

            Assert.AreEqual(PocBackchannelLogoutOutboxStates.Processing, interrupted.Status);
            Assert.AreEqual(1, interrupted.Attempts);
            Assert.IsNotNull(interrupted.LeaseId);
            Assert.IsNull(interrupted.DeliveredAt);

            // Move the persisted lease past its expiry to deterministically model
            // recovery by a new process without waiting the production one-minute lease.
            await database.BackchannelLogoutOutbox
                .Where(record => record.Id == outboxId)
                .ExecuteUpdateAsync(update => update
                    .SetProperty(record => record.LeaseExpiresAt, DateTimeOffset.UtcNow.AddSeconds(-1)));
        }

        // The consumer's existing replay protection treats the same Logout Token
        // as an idempotent success, so the issuer can safely acknowledge the retry.
        var retryHandler = new StatusCodeDeliveryHandler(HttpStatusCode.NoContent);
        using var retryClient = new HttpClient(retryHandler);
        var retryDispatcher = new PocBackchannelLogoutDispatcher(
            _factory.Services.GetRequiredService<IServiceScopeFactory>(),
            new FixedHttpClientFactory(retryClient),
            TimeProvider.System,
            _factory.Services.GetRequiredService<IConfiguration>(),
            _factory.Services.GetRequiredService<PocBackchannelLogoutAckState>(),
            _factory.Services.GetRequiredService<PocBackchannelLogoutDispatchState>(),
            NullLogger<PocBackchannelLogoutDispatcher>.Instance);

        await retryDispatcher.StartAsync(CancellationToken.None);
        try
        {
            PocBackchannelLogoutOutboxRecord? delivered = null;
            var deadline = DateTimeOffset.UtcNow.AddSeconds(10);
            while (DateTimeOffset.UtcNow < deadline)
            {
                await using var scope = _factory.Services.CreateAsyncScope();
                var database = scope.ServiceProvider.GetRequiredService<PocDbContext>();
                delivered = await database.BackchannelLogoutOutbox.AsNoTracking()
                    .SingleAsync(record => record.Id == outboxId);
                if (delivered.Status == PocBackchannelLogoutOutboxStates.Delivered)
                {
                    break;
                }

                await Task.Delay(TimeSpan.FromMilliseconds(50));
            }

            Assert.IsNotNull(delivered);
            Assert.AreEqual(PocBackchannelLogoutOutboxStates.Delivered, delivered.Status);
            Assert.AreEqual(2, delivered.Attempts);
            Assert.IsNotNull(delivered.DeliveredAt);
            Assert.IsNull(delivered.LeaseId);
            Assert.AreEqual(1, retryHandler.RequestCount);
            Assert.AreEqual(logoutToken, retryHandler.LastLogoutToken);
        }
        finally
        {
            await retryDispatcher.StopAsync(CancellationToken.None);
        }
    }

    [TestMethod]
    public async Task AspireBackchannelRewrite_ChangesOnlyThePublicIssuerAuthority()
    {
        var innerHandler = new RecordingHandler();
        using var invoker = new HttpMessageInvoker(
            new IssuerAuthorityRewriteHandler(
                "http://localhost:7001/",
                "http://authgateway-poc-api:8080/")
            {
                InnerHandler = innerHandler
            });

        using var issuerRequest = new HttpRequestMessage(
            HttpMethod.Post,
            "http://localhost:7001/connect/token?grant_type=authorization_code");
        using var issuerResponse = await invoker.SendAsync(issuerRequest, CancellationToken.None);
        Assert.AreEqual(HttpStatusCode.OK, issuerResponse.StatusCode);
        Assert.AreEqual(
            new Uri("http://authgateway-poc-api:8080/connect/token?grant_type=authorization_code"),
            innerHandler.LastRequestUri);
        Assert.AreEqual("localhost:7001", innerHandler.LastHost);

        using var externalRequest = new HttpRequestMessage(
            HttpMethod.Get,
            "https://example.org/health");
        using var externalResponse = await invoker.SendAsync(externalRequest, CancellationToken.None);
        Assert.AreEqual(HttpStatusCode.OK, externalResponse.StatusCode);
        Assert.AreEqual(new Uri("https://example.org/health"), innerHandler.LastRequestUri);
    }

    private sealed class RefreshTokenCaptureHandler(
        HttpMessageHandler innerHandler,
        List<string> capturedTokens) : DelegatingHandler(innerHandler)
    {
        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            var response = await base.SendAsync(request, cancellationToken);
            if (request.Method == HttpMethod.Post &&
                request.RequestUri?.AbsolutePath.EndsWith("/connect/token", StringComparison.Ordinal) == true &&
                response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync(cancellationToken);
                using var document = JsonDocument.Parse(body);
                if (document.RootElement.TryGetProperty("refresh_token", out var token) &&
                    token.ValueKind == JsonValueKind.String &&
                    !string.IsNullOrWhiteSpace(token.GetString()))
                {
                    capturedTokens.Add(token.GetString()!);
                }

                var mediaType = response.Content.Headers.ContentType?.MediaType ?? "application/json";
                response.Content.Dispose();
                response.Content = new StringContent(body, Encoding.UTF8, mediaType);
            }

            return response;
        }
    }

    private sealed class FixedHttpClientFactory(HttpClient client) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => client;
    }

    [TestMethod]
    public async Task Issuer_BackchannelLogoutDispatcher_ClaimsOutboxItemOnlyOnceAcrossConcurrentWorkers()
    {
        var outboxId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            var database = scope.ServiceProvider.GetRequiredService<PocDbContext>();
            database.BackchannelLogoutOutbox.Add(new PocBackchannelLogoutOutboxRecord
            {
                Id = outboxId,
                SessionId = Guid.NewGuid().ToString("N"),
                ClientId = "concurrent-dispatcher-test-client",
                Endpoint = "https://consumer.example/bff/backchannel-logout",
                LogoutToken = "same-token-for-concurrent-claim-test",
                TokenId = Guid.NewGuid().ToString("N"),
                Status = PocBackchannelLogoutOutboxStates.Pending,
                Attempts = 0,
                NextAttemptAt = now,
                ExpiresAt = now.AddMinutes(5),
                CreatedAt = now
            });
            await database.SaveChangesAsync();
        }

        var handler = new ConcurrentDeliveryHandler();
        using var httpClient = new HttpClient(handler);
        var httpClientFactory = new FixedHttpClientFactory(httpClient);
        var firstDispatcher = new PocBackchannelLogoutDispatcher(
            _factory.Services.GetRequiredService<IServiceScopeFactory>(),
            httpClientFactory,
            TimeProvider.System,
            _factory.Services.GetRequiredService<IConfiguration>(),
            _factory.Services.GetRequiredService<PocBackchannelLogoutAckState>(),
            _factory.Services.GetRequiredService<PocBackchannelLogoutDispatchState>(),
            NullLogger<PocBackchannelLogoutDispatcher>.Instance);
        var secondDispatcher = new PocBackchannelLogoutDispatcher(
            _factory.Services.GetRequiredService<IServiceScopeFactory>(),
            httpClientFactory,
            TimeProvider.System,
            _factory.Services.GetRequiredService<IConfiguration>(),
            _factory.Services.GetRequiredService<PocBackchannelLogoutAckState>(),
            _factory.Services.GetRequiredService<PocBackchannelLogoutDispatchState>(),
            NullLogger<PocBackchannelLogoutDispatcher>.Instance);

        await firstDispatcher.StartAsync(CancellationToken.None);
        try
        {
            await handler.RequestReceived.Task.WaitAsync(TimeSpan.FromSeconds(10));
            await secondDispatcher.StartAsync(CancellationToken.None);

            // Give the second worker more than one polling interval to attempt
            // the same claim while the first worker still owns its lease.
            await Task.Delay(TimeSpan.FromSeconds(3));
            Assert.AreEqual(1, handler.RequestCount,
                "Only one dispatcher may send a given outbox record while its lease is active.");

            handler.Complete();
            PocBackchannelLogoutOutboxRecord? delivered = null;
            var deadline = DateTimeOffset.UtcNow.AddSeconds(10);
            while (DateTimeOffset.UtcNow < deadline)
            {
                await using var verifyScope = _factory.Services.CreateAsyncScope();
                var database = verifyScope.ServiceProvider.GetRequiredService<PocDbContext>();
                delivered = await database.BackchannelLogoutOutbox.AsNoTracking()
                    .SingleAsync(record => record.Id == outboxId);
                if (delivered.Status == PocBackchannelLogoutOutboxStates.Delivered)
                {
                    break;
                }

                await Task.Delay(100);
            }

            Assert.IsNotNull(delivered);
            Assert.AreEqual(PocBackchannelLogoutOutboxStates.Delivered, delivered.Status);
            Assert.AreEqual(1, delivered.Attempts);
            Assert.IsNull(delivered.LeaseId);
            Assert.IsNotNull(delivered.DeliveredAt);
            Assert.AreEqual(1, handler.RequestCount);
        }
        finally
        {
            await secondDispatcher.StopAsync(CancellationToken.None);
            await firstDispatcher.StopAsync(CancellationToken.None);
        }
    }

    [TestMethod]
    public async Task Issuer_BackchannelLogoutDispatcher_StaleLeaseCannotAcknowledgeAfterAnotherWorkerClaims()
    {
        var outboxId = Guid.NewGuid();
        var replacementLeaseId = Guid.NewGuid();
        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            var database = scope.ServiceProvider.GetRequiredService<PocDbContext>();
            database.BackchannelLogoutOutbox.Add(new PocBackchannelLogoutOutboxRecord
            {
                Id = outboxId,
                SessionId = Guid.NewGuid().ToString("N"),
                ClientId = "lease-fencing-test-client",
                Endpoint = "https://consumer.example/bff/backchannel-logout",
                LogoutToken = "opaque-test-logout-token",
                TokenId = Guid.NewGuid().ToString("N"),
                Status = PocBackchannelLogoutOutboxStates.Pending,
                Attempts = 0,
                NextAttemptAt = DateTimeOffset.UtcNow,
                ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(2),
                CreatedAt = DateTimeOffset.UtcNow
            });
            await database.SaveChangesAsync();
        }

        var handler = new LeaseReplacingDeliveryHandler(async cancellationToken =>
        {
            await using var scope = _factory.Services.CreateAsyncScope();
            var database = scope.ServiceProvider.GetRequiredService<PocDbContext>();
            await database.BackchannelLogoutOutbox
                .Where(record => record.Id == outboxId)
                .ExecuteUpdateAsync(update => update
                    .SetProperty(record => record.Status, PocBackchannelLogoutOutboxStates.Processing)
                    .SetProperty(record => record.LeaseId, (Guid?)replacementLeaseId)
                    .SetProperty(record => record.LeaseExpiresAt, DateTimeOffset.UtcNow.AddMinutes(1)),
                    cancellationToken);
        });
        using var httpClient = new HttpClient(handler);
        var dispatcher = new PocBackchannelLogoutDispatcher(
            _factory.Services.GetRequiredService<IServiceScopeFactory>(),
            new FixedHttpClientFactory(httpClient),
            TimeProvider.System,
            _factory.Services.GetRequiredService<IConfiguration>(),
            _factory.Services.GetRequiredService<PocBackchannelLogoutAckState>(),
            _factory.Services.GetRequiredService<PocBackchannelLogoutDispatchState>(),
            NullLogger<PocBackchannelLogoutDispatcher>.Instance);

        await dispatcher.StartAsync(CancellationToken.None);
        try
        {
            await handler.RequestReceived.Task.WaitAsync(TimeSpan.FromSeconds(10));
            await using var verifyScope = _factory.Services.CreateAsyncScope();
            var database = verifyScope.ServiceProvider.GetRequiredService<PocDbContext>();
            var persisted = await database.BackchannelLogoutOutbox.AsNoTracking()
                .SingleAsync(record => record.Id == outboxId);
            Assert.AreEqual(PocBackchannelLogoutOutboxStates.Processing, persisted.Status);
            Assert.AreEqual(replacementLeaseId, persisted.LeaseId,
                "A worker whose lease was replaced must not acknowledge another worker's delivery.");
        }
        finally
        {
            await dispatcher.StopAsync(CancellationToken.None);
        }
    }

    private sealed class ConcurrentDeliveryHandler : HttpMessageHandler
    {
        private readonly TaskCompletionSource<HttpResponseMessage> _response =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int _requestCount;

        public TaskCompletionSource RequestReceived { get; } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        public int RequestCount => Volatile.Read(ref _requestCount);

        public void Complete() =>
            _response.TrySetResult(new HttpResponseMessage(HttpStatusCode.NoContent));

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref _requestCount);
            RequestReceived.TrySetResult();
            return await _response.Task.WaitAsync(cancellationToken);
        }
    }

    private sealed class DeliveryAcceptedButAckWithheldHandler : HttpMessageHandler
    {
        public TaskCompletionSource<string> AcceptedToken { get; } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            var body = request.Content is null
                ? string.Empty
                : await request.Content.ReadAsStringAsync(cancellationToken);
            var token = QueryHelpers.ParseQuery("?" + body)["logout_token"].ToString();
            AcceptedToken.TrySetResult(token);

            // Simulate a lost response after the consumer has already committed
            // the logout. Stopping the issuer cancels this wait and leaves its
            // durable outbox row in Processing until the lease expires.
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.NoContent);
        }
    }

    private sealed class LeaseReplacingDeliveryHandler(
        Func<CancellationToken, Task> replaceLease) : HttpMessageHandler
    {
        public TaskCompletionSource RequestReceived { get; } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            await replaceLease(cancellationToken);
            RequestReceived.TrySetResult();
            return new HttpResponseMessage(HttpStatusCode.NoContent);
        }
    }

    private sealed class StatusCodeDeliveryHandler(HttpStatusCode statusCode) : HttpMessageHandler
    {
        private int _requestCount;

        public int RequestCount => Volatile.Read(ref _requestCount);

        public string? LastLogoutToken { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref _requestCount);
            if (request.Content is not null)
            {
                var form = await request.Content.ReadAsStringAsync(cancellationToken);
                LastLogoutToken = QueryHelpers.ParseQuery("?" + form)["logout_token"].ToString();
            }

            return new HttpResponseMessage(statusCode);
        }
    }

    private sealed class BackchannelDeliveryHandler(
        TaskCompletionSource<(Uri? Uri, string? Body)> completion) : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            var body = request.Content is null
                ? null
                : await request.Content.ReadAsStringAsync(cancellationToken);
            completion.TrySetResult((request.RequestUri, body));
            return new HttpResponseMessage(HttpStatusCode.NoContent);
        }
    }

    private sealed class RecordingHandler : HttpMessageHandler
    {
        public Uri? LastRequestUri { get; private set; }

        public string? LastHost { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            LastRequestUri = request.RequestUri;
            LastHost = request.Headers.Host;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
        }
    }
}
