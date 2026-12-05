using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.AspNetCore.Hosting;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace AuthGateway.Poc.Tests;

[TestClass]
public sealed class OpenIddictProtocolTests
{
    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;

    [TestInitialize]
    public void Initialize()
    {
        var connectionString = Environment.GetEnvironmentVariable("AUTHGATEWAY_POC_TEST_CONNECTION")
            ?? throw new InvalidOperationException(
                "AUTHGATEWAY_POC_TEST_CONNECTION must point to the CI PostgreSQL service.");

        _factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Development");
                builder.ConfigureAppConfiguration((_, configuration) =>
                {
                    configuration.AddInMemoryCollection(new Dictionary<string, string?>
                    {
                        ["ConnectionStrings:authgateway-poc"] = connectionString,
                        ["OpenIddict:Issuer"] = "https://localhost/"
                    });
                });
            });

        _client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri("https://localhost")
        });
    }

    [TestCleanup]
    public void Cleanup()
    {
        _client.Dispose();
        _factory.Dispose();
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
    public async Task TestLogin_ReturnUrlCannotRedirectToExternalHost()
    {
        using var response = await _client.GetAsync(
            "/test/login?returnUrl=https%3A%2F%2Fattacker.example");

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        var html = await response.Content.ReadAsStringAsync();
        Assert.IsFalse(
            Regex.IsMatch(html, "value=\"https://attacker\\.example", RegexOptions.IgnoreCase),
            "The rendered form must not contain an untrusted external return URL.");
    }
}
