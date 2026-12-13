using System.Net;
using System.Text.Json;
using AuthGateway.Domain;
using AuthGateway.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AuthGateway.Issuer.Tests;

[TestClass]
public sealed class IssuerTests
{
    private static WebApplicationFactory<Program> CreateFactory() =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("Issuer:Uri", "http://localhost/");
        });

    [TestMethod]
    public async Task Discovery_AdvertisesCodeFlowPkceAndJwks()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        var json = await client.GetStringAsync("/.well-known/openid-configuration");
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        Assert.AreEqual("http://localhost/", root.GetProperty("issuer").GetString());
        Assert.IsTrue(root.GetProperty("jwks_uri").GetString()!.EndsWith("/.well-known/jwks", StringComparison.Ordinal));
        Assert.IsTrue(root.GetProperty("response_types_supported").EnumerateArray().Any(e => e.GetString() == "code"));
        Assert.IsTrue(root.GetProperty("grant_types_supported").EnumerateArray().Any(e => e.GetString() == "authorization_code"));
        Assert.IsTrue(root.GetProperty("code_challenge_methods_supported").EnumerateArray().Any(e => e.GetString() == "S256"));
    }

    [TestMethod]
    public async Task Jwks_PublishesSigningKey()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        var json = await client.GetStringAsync("/.well-known/jwks");
        using var document = JsonDocument.Parse(json);
        Assert.IsTrue(document.RootElement.GetProperty("keys").GetArrayLength() >= 1);
    }

    [TestMethod]
    public async Task LoginPage_IsEnglishAndHealthIsOk()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        var login = await client.GetStringAsync("/login");
        StringAssert.Contains(login, "Sign in");
        StringAssert.Contains(login, "No sign-in providers are enabled yet.");
        Assert.AreEqual(HttpStatusCode.OK, (await client.GetAsync("/health")).StatusCode);
    }

    [TestMethod]
    public void Schema_ContainsItem11AggregatesAndSingleGrantIndex()
    {
        using var factory = CreateFactory();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AuthGatewayDbContext>();
        var tables = db.Model.GetEntityTypes().Select(e => e.GetTableName()).ToHashSet();
        foreach (var table in new[]
                 {
                     "accounts", "external_identities", "providers", "oidc_clients", "client_assignments",
                     "user_consents", "op_sessions", "authentication_events", "client_grants",
                     "refresh_token_families", "revocation_events", "logout_deliveries",
                     "security_audit_events", "security_outbox_events"
                 })
        {
            Assert.IsTrue(tables.Contains(table), $"Missing table {table}");
        }
        var grantIndex = db.Model.FindEntityType(typeof(ClientGrant))!.GetIndexes()
            .Single(i => i.Properties.Count == 2);
        Assert.IsTrue(grantIndex.IsUnique);
    }

    [TestMethod]
    public void Options_FailClosedOutsideDevelopment()
    {
        var options = new IssuerOptions { Uri = "http://localhost/" };
        Assert.ThrowsExactly<InvalidOperationException>(() => options.Validate(false, null));
        var missingCertificates = new IssuerOptions { Uri = "https://auth.example.com/" };
        Assert.ThrowsExactly<InvalidOperationException>(() => missingCertificates.Validate(false, "Host=db"));
    }
}
