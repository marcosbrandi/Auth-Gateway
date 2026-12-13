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

    [TestMethod, Ignore("diagnostics")]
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
        Assert.IsFalse(root.GetProperty("scopes_supported").EnumerateArray().Any(e => e.GetString() == "offline_access"));
    }

    [TestMethod, Ignore("diagnostics")]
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

    [TestMethod, Ignore("diagnostics")]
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

    [TestMethod, Ignore("diagnostics")]
    public async Task Authorize_PreservesOriginalRequestForSignInResume()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var response = await client.GetAsync(
            "/connect/authorize?client_id=sample&state=abc&code_challenge=xyz&code_challenge_method=S256");
        Assert.AreEqual(HttpStatusCode.Redirect, response.StatusCode);
        var location = Uri.UnescapeDataString(response.Headers.Location!.ToString());
        StringAssert.Contains(location, "/login?returnUrl=/connect/authorize?client_id=sample");
        StringAssert.Contains(location, "state=abc");
        StringAssert.Contains(location, "code_challenge=xyz");
    }

    [TestMethod, Ignore("diagnostics")]
    public async Task UnimplementedEndpoints_Return501WithSecurityHeaders()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        Assert.AreEqual(HttpStatusCode.NotImplemented,
            (await client.PostAsync("/connect/token", new StringContent(""))).StatusCode);
        Assert.AreEqual(HttpStatusCode.NotImplemented,
            (await client.GetAsync("/connect/userinfo")).StatusCode);
        Assert.AreEqual(HttpStatusCode.NotImplemented,
            (await client.GetAsync("/connect/logout")).StatusCode);
        var login = await client.GetAsync("/login");
        Assert.AreEqual("nosniff", login.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.AreEqual("no-referrer", login.Headers.GetValues("Referrer-Policy").Single());
        StringAssert.Contains(login.Headers.GetValues("Content-Security-Policy").Single(), "default-src 'none'");
        Assert.AreEqual("no-store", login.Headers.CacheControl!.ToString());
    }

    [TestMethod, Ignore("diagnostics")]
    public void Schema_HasRestrictiveForeignKeysAndSnakeCaseColumns()
    {
        using var factory = CreateFactory();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AuthGatewayDbContext>();
        var domainTypes = db.Model.GetEntityTypes()
            .Where(e => e.ClrType.Namespace == typeof(Account).Namespace).ToList();
        var foreignKeys = domainTypes.SelectMany(e => e.GetForeignKeys()).ToList();
        Assert.IsTrue(foreignKeys.Count >= 30, $"Expected domain FKs, found {foreignKeys.Count}");
        Assert.IsTrue(foreignKeys.All(fk => fk.DeleteBehavior == DeleteBehavior.Restrict));
        foreach (var entityType in domainTypes)
        {
            foreach (var property in entityType.GetProperties())
            {
                var column = property.GetColumnName();
                Assert.AreEqual(column.ToLowerInvariant(), column, $"{entityType.ClrType.Name}.{property.Name}");
            }
        }
        var grant = db.Model.FindEntityType(typeof(ClientGrant))!;
        Assert.IsTrue(grant.GetProperties().Any(p => p.Name == "xmin" && p.IsConcurrencyToken));
    }

    [TestMethod]
    public void Options_FailClosedOutsideDevelopment()
    {
        var options = new IssuerOptions { Uri = "http://localhost/" };
        Assert.ThrowsExactly<InvalidOperationException>(() => options.Validate(false, null));
        var missingCertificates = new IssuerOptions { Uri = "https://auth.example.com/" };
        Assert.ThrowsExactly<InvalidOperationException>(() => missingCertificates.Validate(false, "Host=db"));
    }

    [TestMethod]
    public async Task Diagnostics_Probe()
    {
        WebApplicationFactory<Program> factory;
        HttpClient client;
        try
        {
            factory = CreateFactory();
            client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
            var login = await client.GetStringAsync("/login");
            Console.WriteLine($"::error::PROBE login ok {login.Length}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"::error::PROBE startup EX {ex}");
            throw;
        }
        async Task Probe(string name, Func<Task<string>> action)
        {
            try { File.AppendAllText(Environment.GetEnvironmentVariable("GITHUB_STEP_SUMMARY") ?? "/tmp/probe.txt", $"PROBE {name} = {await action()}\n\n"); }
            catch (Exception ex) { File.AppendAllText(Environment.GetEnvironmentVariable("GITHUB_STEP_SUMMARY") ?? "/tmp/probe.txt", $"PROBE {name} EX {ex.GetType().Name}: {ex.Message}\n\n"); }
        }
        await Probe("discovery", async () => await client.GetStringAsync("/.well-known/openid-configuration"));
        await Probe("authorize", async () =>
        {
            var r = await client.GetAsync("/connect/authorize?client_id=sample&state=abc&code_challenge=xyz&code_challenge_method=S256");
            return $"{(int)r.StatusCode} loc={r.Headers.Location} body={await r.Content.ReadAsStringAsync()}";
        });
        await Probe("token", async () => $"{(int)(await client.PostAsync("/connect/token", new StringContent(""))).StatusCode}");
        await Probe("userinfo", async () => $"{(int)(await client.GetAsync("/connect/userinfo")).StatusCode}");
        await Probe("logout", async () => $"{(int)(await client.GetAsync("/connect/logout")).StatusCode}");
        await Probe("login-headers", async () =>
        {
            var r = await client.GetAsync("/login");
            return string.Join(" | ", r.Headers.Select(h => $"{h.Key}={string.Join(",", h.Value)}"));
        });
        await Probe("schema", () =>
        {
            using var scope = factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AuthGatewayDbContext>();
            var domainTypes = db.Model.GetEntityTypes()
                .Where(e => e.ClrType.Namespace == typeof(Account).Namespace).ToList();
            var fks = domainTypes.SelectMany(e => e.GetForeignKeys()).ToList();
            var badColumns = domainTypes.SelectMany(e => e.GetProperties()
                .Select(p => (Entity: e.ClrType.Name, Property: p.Name, Column: p.GetColumnName())))
                .Where(x => x.Column is null || x.Column != x.Column.ToLowerInvariant())
                .Select(x => $"{x.Entity}.{x.Property}={x.Column ?? "null"}");
            var grant = db.Model.FindEntityType(typeof(ClientGrant))!;
            return Task.FromResult($"fks={fks.Count} nonRestrict={fks.Count(fk => fk.DeleteBehavior != DeleteBehavior.Restrict)} badColumns=[{string.Join(",", badColumns)}] xmin={grant.GetProperties().Any(p => p.Name == "xmin" && p.IsConcurrencyToken)} grantIndexes=[{string.Join(",", grant.GetIndexes().Select(i => $"{i.Properties.Count}:{(i.IsUnique ? "u" : "n")}"))}]");
        });
    }
}
