using System.Net;
using AuthGateway.Domain;
using AuthGateway.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;
using System.Text.Json;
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
        Assert.IsTrue(root.GetProperty("grant_types_supported").EnumerateArray().Any(e => e.GetString() == "refresh_token"));
        // offline_access is advertised for credentialed clients; issuance is
        // gated per client + consent in the handlers (item 4).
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
    public async Task UnknownClient_AuthorizeIsRejectedByValidation()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var response = await client.GetAsync(
            "/connect/authorize?response_type=code&client_id=sample&redirect_uri=https%3A%2F%2Fclient.example%2Fcallback&scope=openid&state=abc&code_challenge=xyz&code_challenge_method=S256");
        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [TestMethod]
    public async Task ProtocolEndpoints_RejectUnauthenticatedWithSecurityHeaders()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        Assert.AreEqual(HttpStatusCode.BadRequest,
            (await client.PostAsync("/connect/token", new StringContent(""))).StatusCode);
        Assert.AreEqual(HttpStatusCode.Unauthorized,
            (await client.GetAsync("/connect/userinfo")).StatusCode);
        // Logout GET renders the confirmation page; it never signs out.
        var logout = await client.GetAsync("/connect/logout");
        Assert.AreEqual(HttpStatusCode.OK, logout.StatusCode);
        StringAssert.Contains(await logout.Content.ReadAsStringAsync(), "Sign out everywhere");
        var login = await client.GetAsync("/login");
        Assert.AreEqual("nosniff", login.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.AreEqual("no-referrer", login.Headers.GetValues("Referrer-Policy").Single());
        StringAssert.Contains(login.Headers.GetValues("Content-Security-Policy").Single(), "default-src 'none'");
        Assert.AreEqual("no-store", login.Headers.CacheControl!.ToString());
    }

    [TestMethod]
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
        // xmin/check constraints/partial indexes are relational-only model
        // configuration; prove them on the Npgsql model without connecting.
        var relationalOptions = new DbContextOptionsBuilder<AuthGatewayDbContext>()
            .UseNpgsql("Host=localhost;Database=model-only")
            .Options;
        using var relationalDb = new AuthGatewayDbContext(relationalOptions);
        var grant = relationalDb.Model.FindEntityType(typeof(ClientGrant))!;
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
    public void TokenEntryCleanupOptions_DefaultToApprovedRetentionAndDailyBatch()
    {
        var options = new TokenEntryAssociationCleanupOptions();
        options.Validate();

        Assert.IsTrue(options.Enabled);
        Assert.AreEqual(90, options.RetentionDays);
        Assert.AreEqual(500, options.AssociationBatchSize);
        Assert.AreEqual(new TimeSpan(2, 0, 0), options.RunAtUtc);
    }

    [TestMethod]
    public void TokenEntryCleanupOptions_RejectRetentionBelowApprovedMinimum()
    {
        var options = new TokenEntryAssociationCleanupOptions { RetentionDays = 89 };
        Assert.ThrowsExactly<InvalidOperationException>(() => options.Validate());
    }

    [TestMethod]
    public void TokenEntryCleanupWorker_SchedulesNextUtcOccurrence()
    {
        var beforeRun = new DateTimeOffset(2026, 12, 25, 22, 59, 59, TimeSpan.FromHours(-3));
        var expected = new DateTimeOffset(2026, 12, 26, 2, 0, 0, TimeSpan.Zero);
        Assert.AreEqual(expected,
            TokenEntryAssociationCleanupWorker.GetNextRunUtc(beforeRun, new TimeSpan(2, 0, 0)));

        var afterRun = new DateTimeOffset(2026, 12, 26, 2, 0, 0, TimeSpan.Zero);
        var nextDay = new DateTimeOffset(2026, 12, 27, 2, 0, 0, TimeSpan.Zero);
        Assert.AreEqual(nextDay,
            TokenEntryAssociationCleanupWorker.GetNextRunUtc(afterRun, new TimeSpan(2, 0, 0)));
    }

    [TestMethod]
    public void Migrations_InitialCreateExistsAndModelHasNoPendingChanges()
    {
        var options = new DbContextOptionsBuilder<AuthGatewayDbContext>()
            .UseNpgsql("Host=localhost;Database=model-only")
            .UseOpenIddict()
            .Options;
        using var db = new AuthGatewayDbContext(options);
        Assert.IsTrue(db.Database.GetMigrations().Any(m => m.EndsWith("_InitialCreate", StringComparison.Ordinal)));
        if (db.Database.HasPendingModelChanges())
        {
            var migrations = db.GetService<IMigrationsAssembly>();
            var differ = db.GetService<IMigrationsModelDiffer>();
            var designTimeModel = db.GetService<IDesignTimeModel>().Model;
            var operations = differ.GetDifferences(
                migrations.ModelSnapshot?.Model.GetRelationalModel(),
                designTimeModel.GetRelationalModel());
            var details = string.Join(Environment.NewLine, operations.Select(operation =>
                $"{operation.GetType().Name}: " + string.Join(", ",
                    operation.GetType().GetProperties()
                        .Where(property => property.PropertyType == typeof(string))
                        .Select(property => $"{property.Name}={property.GetValue(operation)}"))));
            Assert.Fail($"The current model differs from the latest snapshot:{Environment.NewLine}{details}");
        }
    }
}
