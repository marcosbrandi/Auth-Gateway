using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Hosting;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace AuthGateway.Poc.Tests;

[TestClass]
[DoNotParallelize]
public sealed class OpenIddictProtocolTests
{
    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;
    private string? _previousConnectionString;
    private string? _previousIssuer;

    [TestInitialize]
    public void Initialize()
    {
        var connectionString = Environment.GetEnvironmentVariable("AUTHGATEWAY_POC_TEST_CONNECTION")
            ?? "Host=localhost;Port=5432;Database=authgateway_poc_tests;Username=postgres;Password=postgres";

        _previousConnectionString = Environment.GetEnvironmentVariable("ConnectionStrings__authgateway-poc");
        _previousIssuer = Environment.GetEnvironmentVariable("OpenIddict__Issuer");

        // Minimal hosting reads configuration while Program.cs is executing.
        // Set the standard environment keys before WebApplicationFactory starts the host.
        Environment.SetEnvironmentVariable("ConnectionStrings__authgateway-poc", connectionString);
        Environment.SetEnvironmentVariable("OpenIddict__Issuer", "https://localhost/");

        _factory = new WebApplicationFactory<Program>()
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

        var methods = root.GetProperty("code_challenge_methods_supported")
            .EnumerateArray()
            .Select(value => value.GetString())
            .ToArray();

        CollectionAssert.Contains(methods, "S256");
    }

    [TestMethod]
    public async Task AuthorizationEndpoint_RejectsUnregisteredRedirectUri()
    {
        var query = new Dictionary<string, string>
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
        var query = new Dictionary<string, string>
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
}
