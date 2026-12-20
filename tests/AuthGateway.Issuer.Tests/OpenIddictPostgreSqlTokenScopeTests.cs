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
using Npgsql;
using OpenIddict.Abstractions;

namespace AuthGateway.Issuer.Tests;

[TestClass]
public sealed class OpenIddictPostgreSqlTokenScopeTests
{
    private const string ConnectionEnvironmentVariable = "AUTHGATEWAY_POSTGRES_TEST_CONNECTION";
    private const string ClientId = "dev-client";
    private const string ClientSecret = "dev-client-secret-for-tests";
    private const string RedirectUri = "https://client.example/callback";
    private const string PostLogoutRedirectUri = "https://client.example/signed-out";
    private const string DevPassword = "dev-password-for-tests";
    private const string Subject = "development:developer";

    [TestMethod]
    public async Task PostgreSqlTokenPayloadsAndRefreshReplay_ExposeSidAndCrossSessionRevocationScope()
    {
        var database = await CreateDatabaseAsync();
        try
        {
            using var factory = CreateFactory(database.ConnectionString);
            using var firstClient = CreateClient(factory);
            using var secondClient = CreateClient(factory);

            const string firstVerifier = "verifier-postgres-session-one-0123456789-abcdef";
            const string secondVerifier = "verifier-postgres-session-two-0123456789-abcdef";

            var firstAuthorizeUrl = AuthorizeUrl("openid offline_access", firstVerifier, "session-one");
            await SignInAsync(firstClient, firstAuthorizeUrl);
            var firstTokens = await AuthorizeAndExchangeAsync(
                firstClient, firstVerifier, approveConsent: true);

            var secondAuthorizeUrl = AuthorizeUrl("openid offline_access", secondVerifier, "session-two");
            await SignInAsync(secondClient, secondAuthorizeUrl);
            var secondTokens = await AuthorizeAndExchangeAsync(
                secondClient, secondVerifier, approveConsent: false);

            var firstSid = ExtractJwtSid(firstTokens.IdToken);
            var secondSid = ExtractJwtSid(secondTokens.IdToken);
            Assert.IsFalse(string.IsNullOrWhiteSpace(firstSid));
            Assert.IsFalse(string.IsNullOrWhiteSpace(secondSid));
            Assert.AreNotEqual(firstSid, secondSid,
                "Independent browser sessions for the same account/client must receive different sid values.");

            Guid firstSessionId;
            Guid secondSessionId;
            string clientApplicationId;
            Guid firstFamilyId;
            Guid secondFamilyId;

            using (var scope = factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AuthGatewayDbContext>();
                var client = await db.OidcClients.SingleAsync(c => c.ClientId == ClientId);
                var grant = await db.ClientGrants.SingleAsync(g =>
                    g.OidcClientId == client.Id);
                var firstSession = await db.OpSessions.SingleAsync(s =>
                    s.SessionIdHash == CentralSession.Hash(firstSid!));
                var secondSession = await db.OpSessions.SingleAsync(s =>
                    s.SessionIdHash == CentralSession.Hash(secondSid!));

                Assert.AreEqual(firstSession.AccountId, secondSession.AccountId);
                Assert.AreEqual(2, await db.OpSessions.CountAsync(s => s.State == OpSessionState.Active));
                Assert.AreEqual(1, await db.ClientGrants.CountAsync(g =>
                    g.AccountId == firstSession.AccountId && g.OidcClientId == client.Id));

                var firstFamily = await db.RefreshTokenFamilies.SingleAsync(f =>
                    f.ClientGrantId == grant.Id && f.OpSessionId == firstSession.Id);
                var secondFamily = await db.RefreshTokenFamilies.SingleAsync(f =>
                    f.ClientGrantId == grant.Id && f.OpSessionId == secondSession.Id);

                Assert.AreEqual(RefreshFamilyState.Active, firstFamily.State);
                Assert.AreEqual(RefreshFamilyState.Active, secondFamily.State);
                Assert.AreNotEqual(firstFamily.Id, secondFamily.Id);

                firstSessionId = firstSession.Id;
                secondSessionId = secondSession.Id;
                var applications = scope.ServiceProvider.GetRequiredService<IOpenIddictApplicationManager>();
                var application = await applications.FindByClientIdAsync(ClientId)
                    ?? throw new AssertFailedException("The development OpenIddict application was not found.");
                clientApplicationId = await applications.GetIdAsync(application)
                    ?? throw new AssertFailedException("The development OpenIddict application has no id.");
                firstFamilyId = firstFamily.Id;
                secondFamilyId = secondFamily.Id;
            }

            // The persisted payload for JWT token types is the compact JWT and
            // exposes sid as a structured claim. Refresh tokens are opaque.
            using (var scope = factory.Services.CreateScope())
            {
                var tokens = scope.ServiceProvider.GetRequiredService<IOpenIddictTokenManager>();

                var firstAccess = await FindTokenByPayloadAsync(tokens, firstTokens.AccessToken);
                var firstIdentity = await FindTokenByPayloadAsync(tokens, firstTokens.IdToken);
                var firstRefresh = await FindTokenByPayloadAsync(tokens, firstTokens.RefreshToken);
                var secondRefresh = await FindTokenByPayloadAsync(tokens, secondTokens.RefreshToken);

                Assert.AreEqual(OpenIddictConstants.TokenTypeHints.AccessToken, firstAccess.Type);
                Assert.AreEqual(OpenIddictConstants.TokenTypeHints.RefreshToken, firstRefresh.Type);
                Assert.AreEqual(OpenIddictConstants.TokenTypeHints.RefreshToken, secondRefresh.Type);
                Assert.AreEqual(firstSid, ExtractJwtSid(firstAccess.Payload!));
                Assert.AreEqual(firstSid, ExtractJwtSid(firstIdentity.Payload!));
                Assert.IsFalse(firstRefresh.Payload!.Contains(firstSid!, StringComparison.Ordinal),
                    "The opaque refresh-token payload does not expose the raw sid for substring matching.");
                Assert.IsFalse(secondRefresh.Payload!.Contains(secondSid!, StringComparison.Ordinal),
                    "The second opaque refresh-token payload does not expose the raw sid for substring matching.");

                Assert.AreEqual(clientApplicationId, firstAccess.ApplicationId);
                Assert.AreEqual(clientApplicationId, firstRefresh.ApplicationId);
                Assert.AreEqual(clientApplicationId, secondRefresh.ApplicationId);
                Assert.AreEqual(OpenIddictConstants.Statuses.Valid, firstRefresh.Status);
                Assert.AreEqual(OpenIddictConstants.Statuses.Valid, secondRefresh.Status);
            }

            // Rotate the first session's refresh token, then replay its consumed
            // predecessor. The current replay path revokes every OpenIddict
            // token for subject + client, while the domain family remains
            // session-scoped. This probes the existing scope mismatch only.
            using (var refreshed = await RefreshAsync(firstClient, firstTokens.RefreshToken))
            {
                var refreshedBody = await refreshed.Content.ReadAsStringAsync();
                Assert.AreEqual(HttpStatusCode.OK, refreshed.StatusCode, refreshedBody);
            }

            using (var replay = await RefreshAsync(firstClient, firstTokens.RefreshToken))
            {
                Assert.AreEqual(HttpStatusCode.BadRequest, replay.StatusCode,
                    await replay.Content.ReadAsStringAsync());
            }

            using (var scope = factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AuthGatewayDbContext>();
                var firstFamily = await db.RefreshTokenFamilies.SingleAsync(f => f.Id == firstFamilyId);
                var secondFamily = await db.RefreshTokenFamilies.SingleAsync(f => f.Id == secondFamilyId);

                Assert.AreEqual(RefreshFamilyState.Revoked, firstFamily.State);
                Assert.AreEqual(RefreshFamilyState.Active, secondFamily.State,
                    "Refresh replay should only revoke the domain family that owns the consumed refresh token.");
                Assert.AreEqual(firstSessionId, firstFamily.OpSessionId);
                Assert.AreEqual(secondSessionId, secondFamily.OpSessionId);
            }

            using (var scope = factory.Services.CreateScope())
            {
                var tokens = scope.ServiceProvider.GetRequiredService<IOpenIddictTokenManager>();
                var secondRefresh = await FindTokenByPayloadAsync(tokens, secondTokens.RefreshToken);
                Assert.AreEqual(OpenIddictConstants.Statuses.Revoked, secondRefresh.Status,
                    "The current subject+client OpenIddict replay revocation also revokes the other session's token.");
            }

            using (var rejected = await RefreshAsync(secondClient, secondTokens.RefreshToken))
            {
                Assert.AreEqual(HttpStatusCode.BadRequest, rejected.StatusCode,
                    "The second session's refresh token is rejected even though its domain family remains active.");
            }
        }
        finally
        {
            await DropDatabaseAsync(database);
        }
    }

    private static WebApplicationFactory<Program> CreateFactory(string connectionString) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("ConnectionStrings:auth-gateway-db", connectionString);
            builder.UseSetting("Issuer:Uri", "http://localhost/");
            builder.UseSetting("Issuer:DevelopmentAccountPassword", DevPassword);
            builder.UseSetting("Issuer:DevelopmentClient:ClientId", ClientId);
            builder.UseSetting("Issuer:DevelopmentClient:ClientSecret", ClientSecret);
            builder.UseSetting("Issuer:DevelopmentClient:RedirectUri", RedirectUri);
            builder.UseSetting("Issuer:DevelopmentClient:PostLogoutRedirectUri", PostLogoutRedirectUri);
            builder.UseSetting("Issuer:DevelopmentClient:OfflineAccessCredentialed", "true");
        });

    private static HttpClient CreateClient(WebApplicationFactory<Program> factory) =>
        factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true
        });

    private static string AuthorizeUrl(string scope, string verifier, string state)
    {
        var challenge = Base64UrlEncoder.Encode(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));
        var query = new Dictionary<string, string>
        {
            ["response_type"] = "code",
            ["client_id"] = ClientId,
            ["redirect_uri"] = RedirectUri,
            ["scope"] = scope,
            ["state"] = state,
            ["nonce"] = "nonce-" + state,
            ["code_challenge"] = challenge,
            ["code_challenge_method"] = "S256"
        };
        return "/connect/authorize?" + string.Join("&",
            query.Select(p => $"{p.Key}={Uri.EscapeDataString(p.Value)}"));
    }

    private static async Task SignInAsync(HttpClient client, string returnUrl)
    {
        var login = await client.GetStringAsync("/login?returnUrl=" + Uri.EscapeDataString(returnUrl));
        var antiforgery = Regex.Match(login,
            "name=\"__RequestVerificationToken\" value=\"([^\"]+)\"").Groups[1].Value;
        Assert.IsFalse(string.IsNullOrEmpty(antiforgery), "Login page did not render an antiforgery token.");

        using var response = await client.PostAsync("/login", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = antiforgery,
                ["returnUrl"] = returnUrl,
                ["username"] = "developer",
                ["password"] = DevPassword
            }));
        Assert.AreEqual(HttpStatusCode.Redirect, response.StatusCode,
            await response.Content.ReadAsStringAsync());
    }

    private static async Task<TokenSet> AuthorizeAndExchangeAsync(
        HttpClient client, string verifier, bool approveConsent)
    {
        const string requestedScope = "openid offline_access";
        var authorize = await client.GetAsync(AuthorizeUrl(requestedScope, verifier, "token-scope"));
        Assert.AreEqual(HttpStatusCode.Redirect, authorize.StatusCode,
            await authorize.Content.ReadAsStringAsync());
        var location = authorize.Headers.Location!.ToString();

        string code;
        if (location.Contains("/consent?returnUrl=", StringComparison.Ordinal))
        {
            Assert.IsTrue(approveConsent, "Consent was requested when the test expected remembered consent.");
            var consentPage = await client.GetStringAsync(location);
            var antiforgery = Regex.Match(consentPage,
                "name=\"__RequestVerificationToken\" value=\"([^\"]+)\"").Groups[1].Value;
            var returnUrl = ParseQuery(location)["returnUrl"];
            using var decision = await client.PostAsync("/consent", new FormUrlEncodedContent(
                new Dictionary<string, string>
                {
                    ["__RequestVerificationToken"] = antiforgery,
                    ["returnUrl"] = returnUrl,
                    ["decision"] = "approve"
                }));
            Assert.AreEqual(HttpStatusCode.Redirect, decision.StatusCode);
            code = await GetCodeAsync(client, requestedScope, verifier);
        }
        else
        {
            Assert.IsFalse(approveConsent, "The first browser session should have required offline-access consent.");
            Assert.IsTrue(location.StartsWith(RedirectUri, StringComparison.Ordinal), location);
            code = ParseQuery(location)["code"];
        }

        using var tokenResponse = await client.PostAsync("/connect/token", new FormUrlEncodedContent(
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
        using var json = JsonDocument.Parse(body);
        return new TokenSet(
            code,
            json.RootElement.GetProperty("access_token").GetString()!,
            json.RootElement.GetProperty("id_token").GetString()!,
            json.RootElement.GetProperty("refresh_token").GetString()!);
    }

    private static async Task<string> GetCodeAsync(HttpClient client, string scope, string verifier)
    {
        var response = await client.GetAsync(AuthorizeUrl(scope, verifier, "token-scope"));
        Assert.AreEqual(HttpStatusCode.Redirect, response.StatusCode,
            await response.Content.ReadAsStringAsync());
        var location = response.Headers.Location!.ToString();
        Assert.IsTrue(location.StartsWith(RedirectUri, StringComparison.Ordinal), location);
        return ParseQuery(location)["code"];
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

    private static async Task<TokenSnapshot> FindTokenByPayloadAsync(
        IOpenIddictTokenManager tokens, string payload)
    {
        await foreach (var token in tokens.FindBySubjectAsync(Subject))
        {
            var currentPayload = await tokens.GetPayloadAsync(token);
            if (string.Equals(currentPayload, payload, StringComparison.Ordinal))
            {
                return new TokenSnapshot(
                    await tokens.GetTypeAsync(token) ?? string.Empty,
                    await tokens.GetStatusAsync(token) ?? string.Empty,
                    await tokens.GetApplicationIdAsync(token),
                    currentPayload!);
            }
        }

        throw new AssertFailedException("No OpenIddict token entry matched the issued token payload.");
    }

    private static string? ExtractJwtSid(string token)
    {
        var segments = token.Split('.');
        if (segments.Length != 3)
        {
            return null;
        }

        using var payload = JsonDocument.Parse(Base64UrlEncoder.DecodeBytes(segments[1]));
        return payload.RootElement.TryGetProperty("sid", out var sid)
            ? sid.GetString()
            : null;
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

    private static async Task<NpgsqlConnectionStringBuilder> CreateDatabaseAsync()
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionEnvironmentVariable);
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new AssertInconclusiveException(
                $"{ConnectionEnvironmentVariable} must point to an isolated PostgreSQL test server.");
        }

        var database = new NpgsqlConnectionStringBuilder(connectionString)
        {
            Database = "authgateway_token_scope_" + Guid.NewGuid().ToString("N")
        };
        var maintenance = new NpgsqlConnectionStringBuilder(database.ConnectionString)
        {
            Database = "postgres"
        };

        await using var connection = new NpgsqlConnection(maintenance.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand("CREATE DATABASE \"" + database.Database + "\"", connection);
        await command.ExecuteNonQueryAsync();
        await InitializeCurrentModelAsync(database.ConnectionString);
        return database;
    }

    private static async Task InitializeCurrentModelAsync(string connectionString)
    {
        var services = new ServiceCollection();
        services.AddDbContext<AuthGatewayDbContext>(options =>
        {
            options.UseNpgsql(connectionString);
            options.UseOpenIddict();
        });

        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AuthGatewayDbContext>();

        // This token-flow probe targets current runtime persistence behavior.
        // EnsureCreated uses the current model; marking its known migrations as
        // applied avoids the separate, already-reported fresh-database migration
        // index-name mismatch. This setup deliberately does not validate migrations.
        await db.Database.EnsureCreatedAsync();
        var migrations = db.Database.GetMigrations().ToArray();

        await db.Database.OpenConnectionAsync();
        var connection = (NpgsqlConnection)db.Database.GetDbConnection();
        await using (var history = new NpgsqlCommand(
            """
            CREATE TABLE IF NOT EXISTS "__EFMigrationsHistory" (
                "MigrationId" character varying(150) NOT NULL,
                "ProductVersion" character varying(32) NOT NULL,
                CONSTRAINT "PK___EFMigrationsHistory" PRIMARY KEY ("MigrationId")
            );
            """, connection))
        {
            await history.ExecuteNonQueryAsync();
        }

        await using var insert = new NpgsqlCommand(
            """
            INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
            VALUES (@migrationId, @productVersion)
            ON CONFLICT ("MigrationId") DO NOTHING;
            """, connection);
        insert.Parameters.AddWithValue("migrationId", string.Empty);
        insert.Parameters.AddWithValue("productVersion", "11.0.1");

        foreach (var migration in migrations)
        {
            insert.Parameters["migrationId"].Value = migration;
            await insert.ExecuteNonQueryAsync();
        }
    }

    private static async Task DropDatabaseAsync(NpgsqlConnectionStringBuilder database)
    {
        var maintenance = new NpgsqlConnectionStringBuilder(database.ConnectionString)
        {
            Database = "postgres"
        };
        await using var connection = new NpgsqlConnection(maintenance.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            "DROP DATABASE IF EXISTS \"" + database.Database + "\" WITH (FORCE)", connection);
        await command.ExecuteNonQueryAsync();
    }

    private sealed record TokenSet(string Code, string AccessToken, string IdToken, string RefreshToken);
    private sealed record TokenSnapshot(string Type, string Status, string? ApplicationId, string Payload);
}
