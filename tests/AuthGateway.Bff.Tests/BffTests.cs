using System.Net;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using AuthGateway.Bff;
using AuthGateway.Bff.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Npgsql;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

[assembly: DoNotParallelize]

namespace AuthGateway.Bff.Tests;

[TestClass]
public sealed class BffTests
{
    private const string ClientId = "dev-client";
    private const string ClientSecret = "dev-client-secret-for-tests";
    private const string DevPassword = "dev-password-for-tests";
    private const string IssuerBase = "http://issuer.local";
    private const string ConsumerBase = "http://consumer.local";

    private static string PostgreSqlConnectionString =>
        Environment.GetEnvironmentVariable("AUTHGATEWAY_POSTGRES_TEST_CONNECTION")
        ?? throw new InvalidOperationException(
            "AUTHGATEWAY_POSTGRES_TEST_CONNECTION must point to an isolated PostgreSQL test database.");

    private static async Task EnsureTablesCreatedInCurrentSchemaAsync(
        AuthGatewayBffDbContext db,
        CancellationToken cancellationToken = default)
    {
        await db.Database.OpenConnectionAsync(cancellationToken);
        try
        {
            await using var command = db.Database.GetDbConnection().CreateCommand();
            command.CommandText = "SELECT to_regclass('bff_sessions') IS NOT NULL";
            var sessionTableExists = (bool)(await command.ExecuteScalarAsync(cancellationToken) ?? false);

            if (!sessionTableExists)
            {
                await db.GetService<IRelationalDatabaseCreator>()
                    .CreateTablesAsync(cancellationToken);
            }
        }
        finally
        {
            await db.Database.CloseConnectionAsync();
        }
    }

    private sealed class MutableTimeProvider(DateTimeOffset initial) : TimeProvider
    {
        public DateTimeOffset UtcNow { get; set; } = initial;
        public override DateTimeOffset GetUtcNow() => UtcNow;
    }

    private sealed class TestHooks : ILocalIdentityProvisioner, IAccountLinkingService
    {
        public bool Deny { get; set; }
        public DateTimeOffset? LinkExpiresAt { get; set; }
        public int LinkCompletions { get; private set; }
        private readonly Dictionary<(string, string), string> _users = new();
        private readonly Dictionary<string, AccountLinkBinding> _pending = new();

        public ValueTask<LocalIdentityResolution> ResolveOrProvisionAsync(
            AuthGatewayExternalIdentity identity, CancellationToken cancellationToken)
        {
            if (Deny)
            {
                return ValueTask.FromResult(
                    LocalIdentityResolution.Deny(LocalIdentityDenial.AccessDenied));
            }

            if (!_users.TryGetValue((identity.Issuer, identity.Subject), out var localUserId))
            {
                localUserId = $"local-user-{_users.Count + 1}";
                _users[(identity.Issuer, identity.Subject)] = localUserId;
            }

            return ValueTask.FromResult(LocalIdentityResolution.Allow(localUserId));
        }

        public ValueTask<AccountLinkTransaction> BeginAsync(
            AccountLinkBinding binding, CancellationToken cancellationToken)
        {
            _pending[binding.SessionId] = binding;
            return ValueTask.FromResult(
                new AccountLinkTransaction(LinkExpiresAt ??
                    DateTimeOffset.UtcNow + TimeSpan.FromMinutes(10)));
        }

        public ValueTask<AccountLinkOutcome> CompleteAsync(
            string token, AccountLinkBinding currentBinding,
            AuthGatewayExternalIdentity identity, CancellationToken cancellationToken)
        {
            LinkCompletions++;
            if (!_pending.Remove(currentBinding.SessionId, out var pending) ||
                !pending.Equals(currentBinding))
            {
                return ValueTask.FromResult(AccountLinkOutcome.SessionMismatch);
            }

            if (_users.TryGetValue((identity.Issuer, identity.Subject), out var existing) &&
                existing != currentBinding.LocalUserId)
            {
                return ValueTask.FromResult(AccountLinkOutcome.IdentityAlreadyLinked);
            }

            _users[(identity.Issuer, identity.Subject)] = currentBinding.LocalUserId;
            return ValueTask.FromResult(AccountLinkOutcome.Linked);
        }
    }

    private sealed class RotatingConfigurationManager(
        OpenIdConnectConfiguration initial, OpenIdConnectConfiguration refreshed)
        : Microsoft.IdentityModel.Protocols.IConfigurationManager<OpenIdConnectConfiguration>
    {
        private OpenIdConnectConfiguration _current = initial;
        public int RefreshRequests { get; private set; }

        public Task<OpenIdConnectConfiguration> GetConfigurationAsync(
            CancellationToken cancellationToken) => Task.FromResult(_current);

        public void RequestRefresh()
        {
            RefreshRequests++;
            _current = refreshed;
        }
    }

    private sealed class RefreshResponseOverrideHandler(
        HttpMessageHandler inner, string responseBody) : DelegatingHandler(inner)
    {
        public bool RefreshIntercepted { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = request.Content is null
                ? string.Empty
                : await request.Content.ReadAsStringAsync(cancellationToken);
            if (request.RequestUri?.AbsolutePath.EndsWith("/connect/token", StringComparison.Ordinal) == true &&
                body.Contains("grant_type=refresh_token", StringComparison.Ordinal))
            {
                RefreshIntercepted = true;
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(responseBody, Encoding.UTF8, "application/json")
                };
            }

            return await base.SendAsync(request, cancellationToken);
        }
    }

    private sealed class RefreshTokenCaptureHandler(HttpMessageHandler inner) : DelegatingHandler(inner)
    {
        public string? PresentedRefreshToken { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = request.Content is null
                ? string.Empty
                : await request.Content.ReadAsStringAsync(cancellationToken);
            if (request.RequestUri?.AbsolutePath.EndsWith("/connect/token", StringComparison.Ordinal) == true &&
                body.Contains("grant_type=refresh_token", StringComparison.Ordinal))
            {
                PresentedRefreshToken = System.Web.HttpUtility.ParseQueryString(body)["refresh_token"];
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(
                        """{"access_token":"fresh-access-token","expires_in":300}""",
                        Encoding.UTF8, "application/json")
                };
            }

            return await base.SendAsync(request, cancellationToken);
        }
    }

    private sealed class RefreshTokenSwapStore(
        InMemoryBffSessionStore inner,
        IDataProtectionProvider dataProtection) : IBffSessionStore
    {
        private readonly IDataProtector _protector =
            dataProtection.CreateProtector("AuthGateway.Bff.SessionPayload.v1");

        public InMemoryBffSessionStore Inner => inner;

        public async Task<long?> TryAcquireRefreshLeaseAsync(
            string handleHash, string owner, DateTimeOffset expiresAt,
            CancellationToken cancellationToken)
        {
            // Simulate the first concurrent request having committed a rotated
            // refresh token after this request authenticated its stale cookie
            // ticket but before it acquired the lease.
            var record = await inner.RetrieveSessionAsync(handleHash, cancellationToken);
            if (record is not null)
            {
                var ticket = TicketSerializer.Default.Deserialize(
                    _protector.Unprotect(record.ProtectedPayload))!;
                var tokens = ticket.Properties.GetTokens().ToList();
                tokens.RemoveAll(t => t.Name == "refresh_token");
                tokens.Add(new AuthenticationToken
                {
                    Name = "refresh_token",
                    Value = "already-rotated-refresh-token"
                });
                ticket.Properties.StoreTokens(tokens);
                await inner.RenewSessionAsync(
                    handleHash,
                    _protector.Protect(TicketSerializer.Default.Serialize(ticket)),
                    record.LastUsedAt, record.IdleExpiresAt, cancellationToken);
            }

            return await inner.TryAcquireRefreshLeaseAsync(
                handleHash, owner, expiresAt, cancellationToken);
        }

        public Task StoreSessionAsync(BffSessionRecord record, CancellationToken cancellationToken) =>
            inner.StoreSessionAsync(record, cancellationToken);
        public Task<BffSessionRecord?> RetrieveSessionAsync(string handleHash, CancellationToken cancellationToken) =>
            inner.RetrieveSessionAsync(handleHash, cancellationToken);
        public Task<bool> RenewSessionAsync(string handleHash, byte[] protectedPayload,
            DateTimeOffset lastUsedAt, DateTimeOffset idleExpiresAt, CancellationToken cancellationToken) =>
            inner.RenewSessionAsync(handleHash, protectedPayload, lastUsedAt, idleExpiresAt, cancellationToken);
        public Task<bool> TouchSessionAsync(string handleHash, DateTimeOffset lastUsedAt,
            DateTimeOffset idleExpiresAt, CancellationToken cancellationToken) =>
            inner.TouchSessionAsync(handleHash, lastUsedAt, idleExpiresAt, cancellationToken);
        public Task<bool> ProcessBackchannelLogoutAsync(string issuer, string clientId, string tokenId,
            DateTimeOffset replayExpiresAt, string sessionId, string? subject, CancellationToken cancellationToken) =>
            inner.ProcessBackchannelLogoutAsync(issuer, clientId, tokenId, replayExpiresAt,
                sessionId, subject, cancellationToken);
        public Task<int> DeleteExpiredSessionsAsync(DateTimeOffset now, int batchSize,
            CancellationToken cancellationToken) =>
            inner.DeleteExpiredSessionsAsync(now, batchSize, cancellationToken);
        public Task<BffExpiredAuxiliaryCleanupResult> DeleteExpiredAuxiliaryRecordsAsync(
            DateTimeOffset now, int batchSize, CancellationToken cancellationToken) =>
            inner.DeleteExpiredAuxiliaryRecordsAsync(now, batchSize, cancellationToken);
        public Task RemoveSessionAsync(string handleHash, CancellationToken cancellationToken) =>
            inner.RemoveSessionAsync(handleHash, cancellationToken);
        public Task<bool> MarkRefreshDispatchStartedAsync(string handleHash, string owner, long fencingToken,
            CancellationToken cancellationToken) =>
            inner.MarkRefreshDispatchStartedAsync(handleHash, owner, fencingToken, cancellationToken);
        public Task<bool> CommitRefreshAsync(string handleHash, string owner, long fencingToken,
            byte[] protectedPayload, CancellationToken cancellationToken) =>
            inner.CommitRefreshAsync(handleHash, owner, fencingToken, protectedPayload, cancellationToken);
        public Task ReleaseRefreshLeaseAsync(string handleHash, string owner, long fencingToken,
            CancellationToken cancellationToken) =>
            inner.ReleaseRefreshLeaseAsync(handleHash, owner, fencingToken, cancellationToken);
        public Task StoreLinkTransactionAsync(BffLinkTransactionRecord record, CancellationToken cancellationToken) =>
            inner.StoreLinkTransactionAsync(record, cancellationToken);
        public Task<BffLinkTransactionRecord?> ConsumeLinkTransactionAsync(string tokenHash,
            CancellationToken cancellationToken) =>
            inner.ConsumeLinkTransactionAsync(tokenHash, cancellationToken);
    }

    private sealed class RefreshCancellationHandler(HttpMessageHandler inner)
        : DelegatingHandler(inner)
    {
        private readonly TaskCompletionSource _refreshStarted =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task RefreshStarted => _refreshStarted.Task;

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = request.Content is null
                ? string.Empty
                : await request.Content.ReadAsStringAsync(cancellationToken);
            if (request.RequestUri?.AbsolutePath.EndsWith("/connect/token", StringComparison.Ordinal) == true &&
                body.Contains("grant_type=refresh_token", StringComparison.Ordinal))
            {
                _refreshStarted.TrySetResult();
                await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            }

            return await base.SendAsync(request, cancellationToken);
        }
    }

    private sealed class CookieJarHandler(HttpMessageHandler inner) : DelegatingHandler(inner)
    {
        public Dictionary<string, string> Cookies { get; } = new(StringComparer.Ordinal);

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (Cookies.Count > 0)
            {
                request.Headers.TryAddWithoutValidation("Cookie",
                    string.Join("; ", Cookies.Select(c => $"{c.Key}={c.Value}")));
            }

            var response = await base.SendAsync(request, cancellationToken);
            if (response.Headers.TryGetValues("Set-Cookie", out var values))
            {
                foreach (var value in values)
                {
                    var pair = value.Split(';')[0];
                    var parts = pair.Split('=', 2);
                    if (parts.Length == 2)
                    {
                        if (parts[1].Length == 0)
                        {
                            Cookies.Remove(parts[0]);
                        }
                        else
                        {
                            Cookies[parts[0]] = parts[1];
                        }
                    }
                }
            }

            return response;
        }
    }

    private static WebApplicationFactory<Program> CreateIssuerFactory() =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseContentRoot(FindIssuerContentRoot());
            builder.UseEnvironment("Development");
            builder.UseSetting("Issuer:Uri", IssuerBase + "/");
            builder.UseSetting("Issuer:DevelopmentAccountPassword", DevPassword);
            builder.UseSetting("Issuer:DevelopmentClient:ClientId", ClientId);
            builder.UseSetting("Issuer:DevelopmentClient:ClientSecret", ClientSecret);
            builder.UseSetting("Issuer:DevelopmentClient:RedirectUri",
                ConsumerBase + "/signin-oidc");
            builder.UseSetting("Issuer:DevelopmentClient:PostLogoutRedirectUri",
                ConsumerBase + "/signout-callback-oidc");
            builder.UseSetting("Issuer:DevelopmentClient:OfflineAccessCredentialed", "true");
        });

    private static async Task<(WebApplication App, HttpClient Client, CookieJarHandler Jar)>
        CreateConsumerAsync(
            TestHooks hooks,
            HttpMessageHandler backchannel,
            Action<IServiceCollection> registerStore,
            string authority = IssuerBase,
            bool offline = false,
            string? keyRingPath = null,
            Action<RouteHandlerBuilder>? configureBackchannelLogout = null)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            EnvironmentName = "Development"
        });
        builder.WebHost.UseTestServer();
        builder.Services.AddSingleton<ILocalIdentityProvisioner>(hooks);
        builder.Services.AddSingleton<IAccountLinkingService>(hooks);
        registerStore(builder.Services);
        builder.AddAuthGatewayBff(new AuthGatewayBffOptions
        {
            Authority = authority,
            ClientId = ClientId,
            ClientSecret = ClientSecret,
            CookieName = "authgateway-bff.session",
            Scopes = offline
                ? ["openid", "profile", "offline_access"]
                : ["openid", "profile"],
            DataProtectionKeyRingPath = keyRingPath,
            BackchannelHttpHandler = backchannel
        });

        var app = builder.Build();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapAuthGatewayBffEndpoints(configureBackchannelLogout);
        app.MapGet("/access-token", async (
            HttpContext context, IAuthGatewayBffTokenService tokens) =>
        {
            var token = await tokens.GetAccessTokenAsync(context, context.RequestAborted);
            return token is null ? Results.Unauthorized() : Results.Text(token);
        }).RequireAuthorization();
        await app.StartAsync();
        var jar = new CookieJarHandler(app.GetTestServer().CreateHandler());
        var client = new HttpClient(jar) { BaseAddress = new Uri(ConsumerBase) };
        return (app, client, jar);
    }

    // Minimal browser: follows redirects between the two hosts, submits the
    // issuer login and consent forms when they appear.
    private static async Task<HttpResponseMessage> BrowseAsync(
        HttpClient consumer, HttpClient issuer, string startUrl)
    {
        var url = startUrl;
        var current = startUrl.StartsWith(IssuerBase, StringComparison.Ordinal)
            ? issuer
            : consumer;
        for (var step = 0; step < 20; step++)
        {
            var response = await current.GetAsync(url);
            if (response.StatusCode is HttpStatusCode.Redirect or HttpStatusCode.Found)
            {
                var location = response.Headers.Location!.IsAbsoluteUri ? response.Headers.Location.AbsoluteUri : response.Headers.Location.ToString();
                var absolute = location.StartsWith("http", StringComparison.Ordinal)
                    ? location
                    : (current == consumer ? ConsumerBase : IssuerBase) + location;
                current = absolute.StartsWith(IssuerBase, StringComparison.Ordinal)
                    ? issuer
                    : consumer;
                url = absolute;
                continue;
            }

            var body = await response.Content.ReadAsStringAsync();
            if (body.Contains("name=\"password\"", StringComparison.Ordinal))
            {
                var fields = HiddenFields(body);
                fields["username"] = "developer";
                fields["password"] = DevPassword;
                var post = await issuer.PostAsync(
                    IssuerBase + "/login", new FormUrlEncodedContent(fields));
                Assert.AreEqual(HttpStatusCode.Redirect, post.StatusCode,
                    await post.Content.ReadAsStringAsync());
                url = Absolute(post.Headers.Location!.ToString(), IssuerBase);
                current = url.StartsWith(IssuerBase, StringComparison.Ordinal) ? issuer : consumer;
                continue;
            }

            if (body.Contains("action=\"/consent\"", StringComparison.Ordinal))
            {
                var fields = HiddenFields(body);
                fields["decision"] = "approve";
                var post = await issuer.PostAsync(
                    IssuerBase + "/consent", new FormUrlEncodedContent(fields));
                Assert.AreEqual(HttpStatusCode.Redirect, post.StatusCode,
                    await post.Content.ReadAsStringAsync());
                url = Absolute(post.Headers.Location!.ToString(), IssuerBase);
                current = url.StartsWith(IssuerBase, StringComparison.Ordinal) ? issuer : consumer;
                continue;
            }

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                throw new AssertFailedException(
                    $"404 at {url}: {body}");
            }

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                throw new AssertFailedException($"404 at {url}: {body}");
            }

            return response;
        }

        throw new AssertFailedException("Browser flow did not settle.");
    }

    private static string Absolute(string location, string baseAddress) =>
        location.StartsWith("http", StringComparison.Ordinal)
            ? location
            : baseAddress + location;

    private static Dictionary<string, string> HiddenFields(string html)
    {
        var fields = new Dictionary<string, string>();
        foreach (Match match in Regex.Matches(html,
                     "<input type=\"hidden\" name=\"([^\"]+)\" value=\"([^\"]*)\""))
        {
            fields[match.Groups[1].Value] = WebUtility.HtmlDecode(match.Groups[2].Value);
        }

        return fields;
    }

    private static string FindIssuerContentRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, "src", "AuthGateway.Issuer");
            if (Directory.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("Issuer content root not found.");
    }

    private static HttpClient IssuerClient(WebApplicationFactory<Program> factory) =>
        factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true,
            BaseAddress = new Uri(IssuerBase)
        });

    private static async Task<string> CsrfTokenAsync(HttpClient consumer)
    {
        var json = await consumer.GetStringAsync(ConsumerBase + "/bff/csrf");
        return JsonDocument.Parse(json).RootElement.GetProperty("requestToken").GetString()!;
    }

    [TestMethod]
    public async Task FullLoginSessionCsrfLogoutAgainstRealIssuer()
    {
        using var issuerFactory = CreateIssuerFactory();
        var issuer = IssuerClient(issuerFactory);
        var (app, consumer, jar) = await CreateConsumerAsync(
            new TestHooks(), issuerFactory.Server.CreateHandler(),
            services => services.AddAuthGatewayBffInMemoryStore());
        await using var appScope = app;

        var landing = await BrowseAsync(consumer, issuer, ConsumerBase + "/bff/login");
        Assert.AreEqual(HttpStatusCode.OK, landing.StatusCode,
            await landing.Content.ReadAsStringAsync());

        var session = JsonDocument.Parse(
            await consumer.GetStringAsync(ConsumerBase + "/bff/session")).RootElement;
        Assert.IsTrue(session.GetProperty("authenticated").GetBoolean());
        Assert.AreEqual("local-user-1", session.GetProperty("localUserId").GetString());
        Assert.IsFalse(session.TryGetProperty("accessToken", out _));

        // Opaque handle only: no JWT reaches the browser.
        Assert.IsTrue(jar.Cookies.TryGetValue("authgateway-bff.session", out var cookie));
        Assert.IsFalse(cookie.Contains('.'), cookie);

        var noCsrf = await consumer.PostAsync(ConsumerBase + "/bff/logout", null);
        Assert.AreEqual(HttpStatusCode.BadRequest, noCsrf.StatusCode);

        var request = new HttpRequestMessage(HttpMethod.Post, ConsumerBase + "/bff/logout");
        request.Headers.Add("X-CSRF-TOKEN", await CsrfTokenAsync(consumer));
        var logout = await consumer.SendAsync(request);
        Assert.AreEqual(HttpStatusCode.Redirect, logout.StatusCode);
        Assert.IsNotNull(logout.Headers.Location);
        Assert.IsTrue(logout.Headers.Location.ToString().Contains(
            "/connect/logout", StringComparison.Ordinal));

        // The local cookie/session is gone before the browser reaches the OP.
        Assert.IsFalse(jar.Cookies.ContainsKey("authgateway-bff.session"));
        var after = JsonDocument.Parse(
            await consumer.GetStringAsync(ConsumerBase + "/bff/session")).RootElement;
        Assert.IsFalse(after.GetProperty("authenticated").GetBoolean());
    }

    [TestMethod]
    public async Task DurableSessionSurvivesConsumerRestart()
    {
        using var issuerFactory = CreateIssuerFactory();
        var issuer = IssuerClient(issuerFactory);
        var directory = Directory.CreateDirectory(
            Path.Combine(Path.GetTempPath(), $"bff-test-{Guid.NewGuid():N}"));
        var keyRing = Path.Combine(directory.FullName, "keys");
        var testStartedAt = DateTimeOffset.UtcNow;
        var schema = "bff_restart_" + Guid.NewGuid().ToString("N");
        var connection = new NpgsqlConnectionStringBuilder(PostgreSqlConnectionString)
        {
            SearchPath = schema,
            ApplicationName = "bff-restart-" + Guid.NewGuid().ToString("N")
        };

        await using (var admin = new NpgsqlConnection(PostgreSqlConnectionString))
        {
            await admin.OpenAsync();
            await using var createSchema = new NpgsqlCommand(
                $"CREATE SCHEMA \"{schema}\"", admin);
            await createSchema.ExecuteNonQueryAsync();
        }

        try
        {
            void RegisterStore(IServiceCollection services) =>
                services.AddAuthGatewayBffEntityFrameworkCore(
                    options => options.UseNpgsql(connection.ConnectionString));

            var hooks = new TestHooks();
            var (app1, consumer1, jar1) = await CreateConsumerAsync(
                hooks, issuerFactory.Server.CreateHandler(), RegisterStore,
                keyRingPath: keyRing);
            var factory1 = app1.Services.GetRequiredService<IDbContextFactory<AuthGatewayBffDbContext>>();
            await using (var db = await factory1.CreateDbContextAsync())
            {
                await db.Database.OpenConnectionAsync();
                await db.GetService<IRelationalDatabaseCreator>().CreateTablesAsync();
            }

            await BrowseAsync(consumer1, issuer, ConsumerBase + "/bff/login");
            var cookie = jar1.Cookies["authgateway-bff.session"];
            await app1.StopAsync();
            await app1.DisposeAsync();

            // Second host, same isolated schema + key ring: the session is still there.
            var (app2, consumer2, jar2) = await CreateConsumerAsync(
                hooks, issuerFactory.Server.CreateHandler(), RegisterStore,
                keyRingPath: keyRing);
            await using var _ = app2;
            jar2.Cookies["authgateway-bff.session"] = cookie;
            var session = JsonDocument.Parse(
                await consumer2.GetStringAsync(ConsumerBase + "/bff/session")).RootElement;
            Assert.IsTrue(session.GetProperty("authenticated").GetBoolean());
            Assert.AreEqual("local-user-1", session.GetProperty("localUserId").GetString());

            // Payload at rest is protected: the database stores encrypted bytes,
            // not a plaintext JWT. The query is scoped to this test's newly-created session.
            var factory2 = app2.Services.GetRequiredService<IDbContextFactory<AuthGatewayBffDbContext>>();
            await using var verificationDb = await factory2.CreateDbContextAsync();
            var persistedSessions = await verificationDb.Sessions.AsNoTracking()
                .Where(session => session.LocalUserId == "local-user-1" &&
                                  session.CreatedAt >= testStartedAt.AddSeconds(-1))
                .ToListAsync();
            Assert.IsTrue(persistedSessions.Count > 0,
                "The session must be persisted by the PostgreSQL provider.");
            Assert.IsTrue(persistedSessions.All(session =>
                    !Encoding.ASCII.GetString(session.ProtectedPayload)
                        .Contains("eyJ", StringComparison.Ordinal)),
                "The persisted session payload must not contain a plaintext JWT.");
        }
        finally
        {
            NpgsqlConnection.ClearAllPools();
            await using var admin = new NpgsqlConnection(PostgreSqlConnectionString);
            await admin.OpenAsync();
            await using var dropSchema = new NpgsqlCommand(
                $"DROP SCHEMA IF EXISTS \"{schema}\" CASCADE", admin);
            await dropSchema.ExecuteNonQueryAsync();
        }
    }

    [TestMethod]
    public void RefreshedIdTokenMustPreserveSubjectAndAuthorizedParty()
    {
        static JsonWebToken CreateToken(string subject, string audiences, string? azp)
        {
            var header = Base64UrlEncoder.Encode(
                Encoding.UTF8.GetBytes("""{"alg":"none","typ":"JWT"}"""));
            var payload = "{\"sub\":\"" + subject + "\",\"aud\":" + audiences +
                (azp is null ? string.Empty : ",\"azp\":\"" + azp + "\"") + "}";
            return new JsonWebToken(
                $"{header}.{Base64UrlEncoder.Encode(Encoding.UTF8.GetBytes(payload))}.");
        }

        Assert.IsFalse(BffTokenService.IsRefreshedIdTokenBoundToSession(
            CreateToken("different-subject", """["dev-client"]""", null),
            "session-subject", ClientId));

        Assert.IsFalse(BffTokenService.IsRefreshedIdTokenBoundToSession(
            CreateToken("session-subject", """["dev-client","other-client"]""", null),
            "session-subject", ClientId));

        Assert.IsFalse(BffTokenService.IsRefreshedIdTokenBoundToSession(
            CreateToken("session-subject", """["dev-client"]""", "other-client"),
            "session-subject", ClientId));

        Assert.IsTrue(BffTokenService.IsRefreshedIdTokenBoundToSession(
            CreateToken("session-subject", """["dev-client","other-client"]""", ClientId),
            "session-subject", ClientId));
    }

    [TestMethod]
    public async Task BackchannelLogoutEndpointExposesConsumerConventionHook()
    {
        using var rsa = RSA.Create(2048);
        var key = new RsaSecurityKey(rsa) { KeyId = "convention-test-key" };
        var configured = false;
        var (app, _, _) = await CreateConsumerAsync(
            new TestHooks(),
            new StubAuthorityHandler(IssuerBase, key),
            services => services.AddAuthGatewayBffInMemoryStore(),
            configureBackchannelLogout: endpoint =>
            {
                configured = true;
                endpoint.WithMetadata(new object());
            });
        await using var appScope = app;

        Assert.IsTrue(configured,
            "Consumers must be able to attach host-specific policies to the anonymous Back-Channel Logout endpoint.");
    }

    [TestMethod]
    public void DefaultBackchannelHandlerDoesNotFollowRedirects()
    {
        using var defaultHandler = AuthGatewayBffExtensions.CreateBackchannelHandler(null);
        Assert.IsInstanceOfType<HttpClientHandler>(defaultHandler);
        Assert.IsFalse(((HttpClientHandler)defaultHandler).AllowAutoRedirect);

        using var configuredHandler = new HttpClientHandler { AllowAutoRedirect = true };
        var selected = AuthGatewayBffExtensions.CreateBackchannelHandler(configuredHandler);
        Assert.AreSame(configuredHandler, selected);
        Assert.IsFalse(configuredHandler.AllowAutoRedirect,
            "A supplied HttpClientHandler must be hardened before it is used by the OIDC backchannel.");

        using var socketsHandler = new SocketsHttpHandler { AllowAutoRedirect = true };
        _ = AuthGatewayBffExtensions.CreateBackchannelHandler(socketsHandler);
        Assert.IsFalse(socketsHandler.AllowAutoRedirect);
    }

    [TestMethod]
    public void RefreshTokenEndpointMustRemainOnConfiguredIssuerOrigin()
    {
        Assert.IsTrue(BffTokenService.IsTrustedTokenEndpoint(
            "https://issuer.example", "https://issuer.example/connect/token"));
        Assert.IsTrue(BffTokenService.IsTrustedTokenEndpoint(
            "http://issuer.local:8080", "http://issuer.local:8080/connect/token"));

        Assert.IsFalse(BffTokenService.IsTrustedTokenEndpoint(
            "https://issuer.example", "https://attacker.example/connect/token"));
        Assert.IsFalse(BffTokenService.IsTrustedTokenEndpoint(
            "https://issuer.example", "https://issuer.example.attacker.test/connect/token"));
        Assert.IsFalse(BffTokenService.IsTrustedTokenEndpoint(
            "https://issuer.example", "http://issuer.example/connect/token"));
        Assert.IsFalse(BffTokenService.IsTrustedTokenEndpoint(
            "https://issuer.example", "https://user:secret@issuer.example/connect/token"));
        Assert.IsFalse(BffTokenService.IsTrustedTokenEndpoint(
            "https://issuer.example", "//issuer.example/connect/token"));
        Assert.IsFalse(BffTokenService.IsTrustedTokenEndpoint(
            "https://issuer.example", "https://issuer.example/redirect#fragment"));
    }

    [TestMethod]
    public async Task RefreshReloadsPersistedRotatedTokenAfterAcquiringLease()
    {
        using var issuerFactory = CreateIssuerFactory();
        var issuer = IssuerClient(issuerFactory);
        var handler = new RefreshTokenCaptureHandler(issuerFactory.Server.CreateHandler());
        var (app, consumer, _) = await CreateConsumerAsync(
            new TestHooks(), handler,
            services =>
            {
                services.AddAuthGatewayBffInMemoryStore();
                services.AddSingleton<IBffSessionStore>(provider =>
                    new RefreshTokenSwapStore(
                        new InMemoryBffSessionStore(provider.GetRequiredService<TimeProvider>()),
                        provider.GetRequiredService<IDataProtectionProvider>()));
            },
            offline: true);
        await using var appScope = app;

        await BrowseAsync(consumer, issuer, ConsumerBase + "/bff/login");
        Assert.IsTrue((await consumer.GetStringAsync(ConsumerBase + "/access-token")).Length > 20);

        var store = app.Services.GetRequiredService<IBffSessionStore>();
        var protector = app.Services.GetRequiredService<IDataProtectionProvider>()
            .CreateProtector("AuthGateway.Bff.SessionPayload.v1");
        var record = await SingleSessionAsync(store);
        var ticket = TicketSerializer.Default.Deserialize(
            protector.Unprotect(record.ProtectedPayload))!;
        var tokens = ticket.Properties.GetTokens().ToList();
        tokens.RemoveAll(t => t.Name == "expires_at");
        tokens.Add(new AuthenticationToken
        {
            Name = "expires_at",
            Value = DateTimeOffset.UtcNow.AddMinutes(-1).ToString("o")
        });
        ticket.Properties.StoreTokens(tokens);
        Assert.IsTrue(await store.RenewSessionAsync(
            record.HandleHash,
            protector.Protect(TicketSerializer.Default.Serialize(ticket)),
            DateTimeOffset.UtcNow, record.IdleExpiresAt, CancellationToken.None));

        var refreshed = await consumer.GetStringAsync(ConsumerBase + "/access-token");
        Assert.AreEqual("fresh-access-token", refreshed);
        Assert.AreEqual("already-rotated-refresh-token", handler.PresentedRefreshToken);
    }

    [TestMethod]
    public async Task RefreshRotatesUnderLeaseAgainstRealIssuer()
    {
        using var issuerFactory = CreateIssuerFactory();
        var issuer = IssuerClient(issuerFactory);
        var (app, consumer, _) = await CreateConsumerAsync(
            new TestHooks(), issuerFactory.Server.CreateHandler(),
            services => services.AddAuthGatewayBffInMemoryStore(), offline: true);
        await using var appScope = app;

        await BrowseAsync(consumer, issuer, ConsumerBase + "/bff/login");
        var first = await consumer.GetStringAsync(ConsumerBase + "/access-token");
        Assert.IsTrue(first.Length > 20);

        // Force the stored access token to look expired, then refresh.
        var store = app.Services.GetRequiredService<IBffSessionStore>();
        var protector = app.Services.GetRequiredService<IDataProtectionProvider>()
            .CreateProtector("AuthGateway.Bff.SessionPayload.v1");
        var record = await SingleSessionAsync(store);
        var ticket = TicketSerializer.Default.Deserialize(
            protector.Unprotect(record.ProtectedPayload))!;
        var tokens = ticket.Properties.GetTokens().ToList();
        tokens.RemoveAll(t => t.Name == "expires_at");
        tokens.Add(new AuthenticationToken
        {
            Name = "expires_at",
            Value = DateTimeOffset.UtcNow.AddMinutes(-1).ToString("o")
        });
        ticket.Properties.StoreTokens(tokens);
        Assert.IsTrue(await store.RenewSessionAsync(
            record.HandleHash,
            protector.Protect(TicketSerializer.Default.Serialize(ticket)),
            DateTimeOffset.UtcNow, record.IdleExpiresAt, CancellationToken.None));

        var second = await consumer.GetStringAsync(ConsumerBase + "/access-token");
        Assert.AreNotEqual(first, second);
        var session = JsonDocument.Parse(
            await consumer.GetStringAsync(ConsumerBase + "/bff/session")).RootElement;
        Assert.IsTrue(session.GetProperty("authenticated").GetBoolean());
    }

    [TestMethod]
    public async Task AmbiguousRefreshResponsesRetireTheLocalSession()
    {
        using var issuerFactory = CreateIssuerFactory();
        var issuer = IssuerClient(issuerFactory);
        foreach (var responseBody in new[]
                 {
                     "{",
                     """{"access_token":"new-access","expires_in":300,"refresh_token":"new-refresh","id_token":"not-a-jwt"}"""
                 })
        {
            var handler = new RefreshResponseOverrideHandler(
                issuerFactory.Server.CreateHandler(), responseBody);
            var (app, consumer, _) = await CreateConsumerAsync(
                new TestHooks(), handler,
                services => services.AddAuthGatewayBffInMemoryStore(), offline: true);
            await using var appScope = app;
            await BrowseAsync(consumer, issuer, ConsumerBase + "/bff/login");
            Assert.IsTrue((await consumer.GetStringAsync(ConsumerBase + "/access-token")).Length > 20);

            var store = app.Services.GetRequiredService<IBffSessionStore>();
            var protector = app.Services.GetRequiredService<IDataProtectionProvider>()
                .CreateProtector("AuthGateway.Bff.SessionPayload.v1");
            var record = await SingleSessionAsync(store);
            var ticket = TicketSerializer.Default.Deserialize(
                protector.Unprotect(record.ProtectedPayload))!;
            var tokens = ticket.Properties.GetTokens().ToList();
            tokens.RemoveAll(t => t.Name == "expires_at");
            tokens.Add(new AuthenticationToken
            {
                Name = "expires_at",
                Value = DateTimeOffset.UtcNow.AddMinutes(-1).ToString("o")
            });
            ticket.Properties.StoreTokens(tokens);
            Assert.IsTrue(await store.RenewSessionAsync(
                record.HandleHash,
                protector.Protect(TicketSerializer.Default.Serialize(ticket)),
                DateTimeOffset.UtcNow, record.IdleExpiresAt, CancellationToken.None));

            var refresh = await consumer.GetAsync(ConsumerBase + "/access-token");
            Assert.AreEqual(HttpStatusCode.Unauthorized, refresh.StatusCode);
            Assert.IsTrue(handler.RefreshIntercepted);
            Assert.IsNull(await store.RetrieveSessionAsync(record.HandleHash, CancellationToken.None));
        }
    }

    [TestMethod]
    public async Task CancellationAfterRefreshDispatchRetiresTheLocalSession()
    {
        using var issuerFactory = CreateIssuerFactory();
        var issuer = IssuerClient(issuerFactory);
        var handler = new RefreshCancellationHandler(issuerFactory.Server.CreateHandler());
        var (app, consumer, _) = await CreateConsumerAsync(
            new TestHooks(), handler,
            services => services.AddAuthGatewayBffInMemoryStore(), offline: true);
        await using var appScope = app;
        await BrowseAsync(consumer, issuer, ConsumerBase + "/bff/login");
        Assert.IsTrue((await consumer.GetStringAsync(ConsumerBase + "/access-token")).Length > 20);

        var store = app.Services.GetRequiredService<IBffSessionStore>();
        var protector = app.Services.GetRequiredService<IDataProtectionProvider>()
            .CreateProtector("AuthGateway.Bff.SessionPayload.v1");
        var record = await SingleSessionAsync(store);
        var ticket = TicketSerializer.Default.Deserialize(
            protector.Unprotect(record.ProtectedPayload))!;
        var tokens = ticket.Properties.GetTokens().ToList();
        tokens.RemoveAll(t => t.Name == "expires_at");
        tokens.Add(new AuthenticationToken
        {
            Name = "expires_at",
            Value = DateTimeOffset.UtcNow.AddMinutes(-1).ToString("o")
        });
        ticket.Properties.StoreTokens(tokens);
        Assert.IsTrue(await store.RenewSessionAsync(
            record.HandleHash,
            protector.Protect(TicketSerializer.Default.Serialize(ticket)),
            DateTimeOffset.UtcNow, record.IdleExpiresAt, CancellationToken.None));

        using var cancellation = new CancellationTokenSource();
        var request = consumer.GetAsync(ConsumerBase + "/access-token", cancellation.Token);
        await handler.RefreshStarted.WaitAsync(TimeSpan.FromSeconds(10));
        cancellation.Cancel();
        try
        {
            await request;
        }
        catch (OperationCanceledException)
        {
            // Expected: the client disconnected after the refresh reached the issuer.
        }

        Assert.IsNull(await store.RetrieveSessionAsync(record.HandleHash, CancellationToken.None));
    }

    [TestMethod]
    public async Task RefreshWithoutNewIdTokenRetainsPreviouslyValidatedIdToken()
    {
        using var issuerFactory = CreateIssuerFactory();
        var issuer = IssuerClient(issuerFactory);
        var handler = new RefreshResponseOverrideHandler(
            issuerFactory.Server.CreateHandler(),
            """{"access_token":"new-access","expires_in":300}""");
        var (app, consumer, _) = await CreateConsumerAsync(
            new TestHooks(), handler,
            services => services.AddAuthGatewayBffInMemoryStore(), offline: true);
        await using var appScope = app;
        await BrowseAsync(consumer, issuer, ConsumerBase + "/bff/login");

        var store = app.Services.GetRequiredService<IBffSessionStore>();
        var protector = app.Services.GetRequiredService<IDataProtectionProvider>()
            .CreateProtector("AuthGateway.Bff.SessionPayload.v1");
        var record = await SingleSessionAsync(store);
        var originalTicket = TicketSerializer.Default.Deserialize(
            protector.Unprotect(record.ProtectedPayload))!;
        var originalIdToken = originalTicket.Properties.GetTokenValue("id_token");
        Assert.IsFalse(string.IsNullOrWhiteSpace(originalIdToken));

        var tokens = originalTicket.Properties.GetTokens().ToList();
        tokens.RemoveAll(t => t.Name == "expires_at");
        tokens.Add(new AuthenticationToken
        {
            Name = "expires_at",
            Value = DateTimeOffset.UtcNow.AddMinutes(-1).ToString("o")
        });
        originalTicket.Properties.StoreTokens(tokens);
        Assert.IsTrue(await store.RenewSessionAsync(
            record.HandleHash,
            protector.Protect(TicketSerializer.Default.Serialize(originalTicket)),
            DateTimeOffset.UtcNow, record.IdleExpiresAt, CancellationToken.None));

        var response = await consumer.GetStringAsync(ConsumerBase + "/access-token");
        Assert.AreEqual("new-access", response);
        Assert.IsTrue(handler.RefreshIntercepted);
        var refreshedRecord = await store.RetrieveSessionAsync(record.HandleHash, CancellationToken.None);
        var refreshedTicket = TicketSerializer.Default.Deserialize(
            protector.Unprotect(refreshedRecord!.ProtectedPayload))!;
        Assert.AreEqual(originalIdToken, refreshedTicket.Properties.GetTokenValue("id_token"));
    }

    private static async Task<BffSessionRecord> SingleSessionAsync(IBffSessionStore store)
    {
        // The in-memory store has no enumeration API by design; reach the
        // record through the lease-free path used by the test host below.
        var field = typeof(InMemoryBffSessionStore).GetField(
            "_sessions", System.Reflection.BindingFlags.NonPublic |
                         System.Reflection.BindingFlags.Instance)!;
        var target = store is RefreshTokenSwapStore swap ? swap.Inner : store;
        var sessions = (Dictionary<string, BffSessionRecord>)field.GetValue(target)!;
        return await Task.FromResult(sessions.Values.Single());
    }

    [TestMethod]
    public async Task LinkingPreservesOriginalSession()
    {
        using var issuerFactory = CreateIssuerFactory();
        var issuer = IssuerClient(issuerFactory);
        var hooks = new TestHooks();
        var (app, consumer, jar) = await CreateConsumerAsync(
            hooks, issuerFactory.Server.CreateHandler(),
            services => services.AddAuthGatewayBffInMemoryStore());
        await using var appScope = app;

        await BrowseAsync(consumer, issuer, ConsumerBase + "/bff/login");
        var cookieBefore = jar.Cookies["authgateway-bff.session"];

        var start = new HttpRequestMessage(HttpMethod.Post, ConsumerBase + "/bff/link/start");
        start.Headers.Add("X-CSRF-TOKEN", await CsrfTokenAsync(consumer));
        var challenge = await consumer.SendAsync(start);
        Assert.AreEqual(HttpStatusCode.Redirect, challenge.StatusCode);
        var landing = await BrowseAsync(
            consumer, issuer, challenge.Headers.Location!.AbsoluteUri);
        var body = await landing.Content.ReadAsStringAsync();
        StringAssert.Contains(body, "Linked");
        Assert.AreEqual(1, hooks.LinkCompletions);
        Assert.AreEqual(cookieBefore, jar.Cookies["authgateway-bff.session"]);
    }

    [TestMethod]
    public async Task ExpiredAndOverlongLinkTransactionsAreRejected()
    {
        using var issuerFactory = CreateIssuerFactory();
        var issuer = IssuerClient(issuerFactory);
        foreach (var expiry in new[]
                 {
                     DateTimeOffset.UtcNow - TimeSpan.FromMinutes(1),
                     DateTimeOffset.UtcNow + TimeSpan.FromMinutes(11)
                 })
        {
            var hooks = new TestHooks { LinkExpiresAt = expiry };
            var (app, consumer, _) = await CreateConsumerAsync(
                hooks, issuerFactory.Server.CreateHandler(),
                services => services.AddAuthGatewayBffInMemoryStore());
            await using var appScope = app;
            await BrowseAsync(consumer, issuer, ConsumerBase + "/bff/login");

            var start = new HttpRequestMessage(HttpMethod.Post, ConsumerBase + "/bff/link/start");
            start.Headers.Add("X-CSRF-TOKEN", await CsrfTokenAsync(consumer));
            var response = await consumer.SendAsync(start);
            Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
        }
    }

    [TestMethod]
    public async Task EfStoreEnforcesExpiredLeaseAndAtomicClientScopedLogout()
    {
        var now = DateTimeOffset.UtcNow;
        var time = new MutableTimeProvider(now);
        var keyPrefix = $"ef-{Guid.NewGuid():N}";
        var sessionId = $"ef-session-{Guid.NewGuid():N}";
        var schema = "bff_ef_store_" + Guid.NewGuid().ToString("N");
        var connection = new NpgsqlConnectionStringBuilder(PostgreSqlConnectionString)
        {
            SearchPath = schema,
            ApplicationName = "bff-ef-store-" + Guid.NewGuid().ToString("N")
        };

        await using (var admin = new NpgsqlConnection(PostgreSqlConnectionString))
        {
            await admin.OpenAsync();
            await using var createSchema = new NpgsqlCommand(
                $"CREATE SCHEMA \\"{schema}\\"", admin);
            await createSchema.ExecuteNonQueryAsync();
        }

        try
        {
            var services = new ServiceCollection();
            services.AddSingleton<TimeProvider>(time);
            services.AddAuthGatewayBffEntityFrameworkCore(
                options => options.UseNpgsql(connection.ConnectionString));
            using var provider = services.BuildServiceProvider();
            var factory = provider.GetRequiredService<IDbContextFactory<AuthGatewayBffDbContext>>();
            await using (var db = await factory.CreateDbContextAsync())
            {
                await db.Database.OpenConnectionAsync();
                await db.GetService<IRelationalDatabaseCreator>().CreateTablesAsync();
            }

            var store = provider.GetRequiredService<IBffSessionStore>();
            async Task Add(string hash, string issuer, string client, string subject)
            {
                await store.StoreSessionAsync(new BffSessionRecord
                {
                    HandleHash = hash,
                    ClientId = client,
                    Issuer = issuer,
                    Subject = subject,
                    SessionId = sessionId,
                    ProtectedPayload = [1],
                    CreatedAt = now,
                    LastUsedAt = now,
                    IdleExpiresAt = now + TimeSpan.FromHours(1),
                    AbsoluteExpiresAt = now + TimeSpan.FromHours(2)
                }, CancellationToken.None);
            }

            var leaseHash = $"{keyPrefix}-lease";
            var matchingHash = $"{keyPrefix}-matching";
            var otherClientHash = $"{keyPrefix}-other-client";
            var otherSubjectHash = $"{keyPrefix}-other-subject";
            await Add(leaseHash, IssuerBase, ClientId, "subject-1");
            await Add(matchingHash, IssuerBase, ClientId, "subject-1");
            await Add(otherClientHash, IssuerBase, "other-client", "subject-1");
            await Add(otherSubjectHash, IssuerBase, ClientId, "subject-2");

            var fencing = await store.TryAcquireRefreshLeaseAsync(
                leaseHash, "ef-owner", now + TimeSpan.FromSeconds(30), CancellationToken.None);
            Assert.IsNotNull(fencing);
            Assert.IsTrue(await store.MarkRefreshDispatchStartedAsync(
                leaseHash, "ef-owner", fencing.Value, CancellationToken.None));
            time.UtcNow = now + TimeSpan.FromSeconds(31);
            Assert.IsFalse(await store.CommitRefreshAsync(
                leaseHash, "ef-owner", fencing.Value, [2], CancellationToken.None));

            Assert.IsTrue(await store.ProcessBackchannelLogoutAsync(
                IssuerBase, ClientId, $"{keyPrefix}-jti", time.GetUtcNow() + TimeSpan.FromMinutes(5),
                sessionId, "subject-1", CancellationToken.None));
            Assert.IsTrue((await store.RetrieveSessionAsync(matchingHash, CancellationToken.None))!.Revoked);
            Assert.IsFalse((await store.RetrieveSessionAsync(otherClientHash, CancellationToken.None))!.Revoked);
            Assert.IsFalse((await store.RetrieveSessionAsync(otherSubjectHash, CancellationToken.None))!.Revoked);
            Assert.IsTrue(await store.ProcessBackchannelLogoutAsync(
                IssuerBase, ClientId, $"{keyPrefix}-jti", time.GetUtcNow() + TimeSpan.FromMinutes(5),
                sessionId, "subject-1", CancellationToken.None));
        }
        finally
        {
            NpgsqlConnection.ClearAllPools();
            await using var admin = new NpgsqlConnection(PostgreSqlConnectionString);
            await admin.OpenAsync();
            await using var dropSchema = new NpgsqlCommand(
                $"DROP SCHEMA IF EXISTS \\"{schema}\\" CASCADE", admin);
            await dropSchema.ExecuteNonQueryAsync();
        }
    }

    [TestMethod]
    public async Task StartupRequiresAccountLinkingHookWhenLinkEndpointIsMapped()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            EnvironmentName = "Development"
        });
        builder.WebHost.UseTestServer();
        builder.Services.AddSingleton<ILocalIdentityProvisioner, TestHooks>();
        builder.Services.AddAuthGatewayBffInMemoryStore();
        builder.AddAuthGatewayBff(new AuthGatewayBffOptions
        {
            Authority = IssuerBase,
            ClientId = ClientId,
            ClientSecret = ClientSecret,
            CookieName = "authgateway-bff.session",
            BackchannelHttpHandler = new StubAuthorityHandler(
                IssuerBase, new RsaSecurityKey(RSA.Create(2048)) { KeyId = "startup-key" })
        });
        var app = builder.Build();
        app.MapAuthGatewayBffEndpoints();
        await Assert.ThrowsExactlyAsync<InvalidOperationException>(
            () => app.StartAsync());
        await app.DisposeAsync();
    }

    [TestMethod]
    public async Task DeniedProvisioningIssuesNoSession()
    {
        using var issuerFactory = CreateIssuerFactory();
        var issuer = IssuerClient(issuerFactory);
        var (app, consumer, jar) = await CreateConsumerAsync(
            new TestHooks { Deny = true }, issuerFactory.Server.CreateHandler(),
            services => services.AddAuthGatewayBffInMemoryStore());
        await using var appScope = app;

        try
        {
            await BrowseAsync(consumer, issuer, ConsumerBase + "/bff/login");
        }
        catch (Exception)
        {
            // Remote failure surfaces as an error response/throw in the
            // test host; the invariant is that no session was issued.
        }

        var session = JsonDocument.Parse(
            await consumer.GetStringAsync(ConsumerBase + "/bff/session")).RootElement;
        Assert.IsFalse(session.GetProperty("authenticated").GetBoolean());
        Assert.IsFalse(jar.Cookies.ContainsKey("authgateway-bff.session"));
    }

    [TestMethod]
    public async Task ActiveSessionUseSlidesIdleExpiryButNotAbsoluteExpiry()
    {
        var now = DateTimeOffset.UtcNow;
        var time = new MutableTimeProvider(now);
        var store = new InMemoryBffSessionStore(time);
        var absolute = now + TimeSpan.FromHours(2);
        await store.StoreSessionAsync(new BffSessionRecord
        {
            HandleHash = "active-session",
            ClientId = ClientId,
            Issuer = IssuerBase,
            Subject = "subject",
            ProtectedPayload = [1],
            CreatedAt = now,
            LastUsedAt = now,
            IdleExpiresAt = now + TimeSpan.FromMinutes(10),
            AbsoluteExpiresAt = absolute
        }, CancellationToken.None);

        time.UtcNow = now + TimeSpan.FromMinutes(5);
        Assert.IsTrue(await store.TouchSessionAsync(
            "active-session", time.GetUtcNow(),
            time.GetUtcNow() + TimeSpan.FromMinutes(10), CancellationToken.None));
        var touched = await store.RetrieveSessionAsync("active-session", CancellationToken.None);
        Assert.AreEqual(now + TimeSpan.FromMinutes(15), touched!.IdleExpiresAt);
        Assert.AreEqual(absolute, touched.AbsoluteExpiresAt);

        time.UtcNow = touched.IdleExpiresAt.AddSeconds(1);
        Assert.IsFalse(await store.TouchSessionAsync(
            "active-session", time.GetUtcNow(),
            time.GetUtcNow() + TimeSpan.FromMinutes(10), CancellationToken.None));
    }

    [TestMethod]
    public async Task ExpiredRefreshLeaseCannotCommitWithoutTakeover()
    {
        var now = DateTimeOffset.UtcNow;
        var time = new MutableTimeProvider(now);
        var store = new InMemoryBffSessionStore(time);
        await store.StoreSessionAsync(new BffSessionRecord
        {
            HandleHash = "lease-session",
            ClientId = ClientId,
            Issuer = IssuerBase,
            Subject = "subject",
            ProtectedPayload = [1],
            CreatedAt = now,
            LastUsedAt = now,
            IdleExpiresAt = now + TimeSpan.FromHours(1),
            AbsoluteExpiresAt = now + TimeSpan.FromHours(2)
        }, CancellationToken.None);

        var fencing = await store.TryAcquireRefreshLeaseAsync(
            "lease-session", "owner-1", now + TimeSpan.FromSeconds(30), CancellationToken.None);
        Assert.IsNotNull(fencing);
        Assert.IsTrue(await store.MarkRefreshDispatchStartedAsync(
            "lease-session", "owner-1", fencing.Value, CancellationToken.None));

        time.UtcNow = now + TimeSpan.FromSeconds(31);
        Assert.IsFalse(await store.CommitRefreshAsync(
            "lease-session", "owner-1", fencing.Value, [2], CancellationToken.None));
    }

    [TestMethod]
    public async Task BackchannelLogoutIsScopedAndDuplicateDeliveryIsIdempotent()
    {
        var now = DateTimeOffset.UtcNow;
        var store = new InMemoryBffSessionStore(new MutableTimeProvider(now));
        async Task Add(string hash, string issuer, string client, string subject)
        {
            await store.StoreSessionAsync(new BffSessionRecord
            {
                HandleHash = hash,
                ClientId = client,
                Issuer = issuer,
                Subject = subject,
                SessionId = "shared-sid",
                ProtectedPayload = [1],
                CreatedAt = now,
                LastUsedAt = now,
                IdleExpiresAt = now + TimeSpan.FromHours(1),
                AbsoluteExpiresAt = now + TimeSpan.FromHours(2)
            }, CancellationToken.None);
        }

        await Add("match", IssuerBase, ClientId, "subject-1");
        await Add("other-client", IssuerBase, "other-client", "subject-1");
        await Add("other-issuer", "https://other-issuer.example", ClientId, "subject-1");
        await Add("other-subject", IssuerBase, ClientId, "subject-2");

        Assert.IsTrue(await store.ProcessBackchannelLogoutAsync(
            IssuerBase, ClientId, "jti-1", now + TimeSpan.FromMinutes(6),
            "shared-sid", "subject-1", CancellationToken.None));
        Assert.IsTrue((await store.RetrieveSessionAsync("match", CancellationToken.None))!.Revoked);
        Assert.IsFalse((await store.RetrieveSessionAsync("other-client", CancellationToken.None))!.Revoked);
        Assert.IsFalse((await store.RetrieveSessionAsync("other-issuer", CancellationToken.None))!.Revoked);
        Assert.IsFalse((await store.RetrieveSessionAsync("other-subject", CancellationToken.None))!.Revoked);

        Assert.IsTrue(await store.ProcessBackchannelLogoutAsync(
            IssuerBase, ClientId, "jti-1", now + TimeSpan.FromMinutes(6),
            "shared-sid", "subject-1", CancellationToken.None));
        Assert.IsFalse((await store.RetrieveSessionAsync("other-client", CancellationToken.None))!.Revoked);
    }

    [TestMethod]
    public async Task ExpiredAccountLinkTransactionCannotBeConsumed()
    {
        var now = DateTimeOffset.UtcNow;
        var time = new MutableTimeProvider(now);
        var store = new InMemoryBffSessionStore(time);
        var expired = new BffLinkTransactionRecord
        {
            TokenHash = "expired-link-consume",
            LocalUserId = "link-user",
            SessionId = "link-session",
            ExpiresAt = now.AddSeconds(1)
        };
        await store.StoreLinkTransactionAsync(expired, CancellationToken.None);

        time.UtcNow = now.AddSeconds(2);

        Assert.IsNull(await store.ConsumeLinkTransactionAsync(
            expired.TokenHash, CancellationToken.None));
        Assert.IsNull(await store.ConsumeLinkTransactionAsync(
            expired.TokenHash, CancellationToken.None),
            "An expired or already-consumed linking transaction must remain unusable.");
    }

    [TestMethod]
    public async Task InMemoryAuxiliaryCleanupDeletesExpiredLinkAndReplayRecordsOnly()
    {
        var now = DateTimeOffset.UtcNow;
        var time = new MutableTimeProvider(now);
        var store = new InMemoryBffSessionStore(time);
        var expiredLink = new BffLinkTransactionRecord
        {
            TokenHash = "expired-link-hash",
            LocalUserId = "cleanup-user",
            SessionId = "cleanup-session",
            ExpiresAt = now.AddSeconds(-1)
        };
        var activeLink = new BffLinkTransactionRecord
        {
            TokenHash = "active-link-hash",
            LocalUserId = "cleanup-user",
            SessionId = "cleanup-session",
            ExpiresAt = now.AddMinutes(5)
        };
        await store.StoreLinkTransactionAsync(expiredLink, CancellationToken.None);
        await store.StoreLinkTransactionAsync(activeLink, CancellationToken.None);

        await store.ProcessBackchannelLogoutAsync(
            IssuerBase, ClientId, "active-replay", now.AddMinutes(5),
            "unused-session", null, CancellationToken.None);
        await store.ProcessBackchannelLogoutAsync(
            IssuerBase, ClientId, "expired-replay", now.AddSeconds(-1),
            "unused-session", null, CancellationToken.None);

        var deleted = await store.DeleteExpiredAuxiliaryRecordsAsync(
            now, batchSize: 1, CancellationToken.None);

        Assert.AreEqual(1, deleted.LinkTransactionsDeleted);
        Assert.AreEqual(1, deleted.LogoutReplaysDeleted);
        Assert.AreEqual(2, deleted.TotalDeleted);
        Assert.IsNull(await store.ConsumeLinkTransactionAsync(
            expiredLink.TokenHash, CancellationToken.None));
        Assert.IsNotNull(await store.ConsumeLinkTransactionAsync(
            activeLink.TokenHash, CancellationToken.None));

        Assert.IsTrue(await store.ProcessBackchannelLogoutAsync(
            IssuerBase, ClientId, "active-replay", now.AddMinutes(5),
            "unused-session", null, CancellationToken.None),
            "An unexpired logout replay marker must remain present after cleanup.");
    }

    [TestMethod]
    public async Task BackchannelLogoutRevokesAndRejectsReplay()
    {
        using var rsa = RSA.Create(2048);
        var key = new RsaSecurityKey(rsa) { KeyId = "test-key" };
        var authority = "https://issuer.example";
        var handler = new StubAuthorityHandler(authority, key);
        var (app, consumer, _) = await CreateConsumerAsync(
            new TestHooks(), handler,
            services => services.AddAuthGatewayBffInMemoryStore(),
            authority: authority);
        await using var appScope = app;

        var store = app.Services.GetRequiredService<IBffSessionStore>();
        await store.StoreSessionAsync(new BffSessionRecord
        {
            HandleHash = "handle-hash",
            ClientId = ClientId,
            Issuer = authority,
            Subject = "subject-1",
            SessionId = "sid-1",
            LocalUserId = "local-user-1",
            ProtectedPayload = [1, 2, 3],
            CreatedAt = DateTimeOffset.UtcNow,
            LastUsedAt = DateTimeOffset.UtcNow,
            IdleExpiresAt = DateTimeOffset.UtcNow + TimeSpan.FromHours(1),
            AbsoluteExpiresAt = DateTimeOffset.UtcNow + TimeSpan.FromDays(1)
        }, CancellationToken.None);

        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = authority,
            Audience = ClientId,
            SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.RsaSha256),
            Claims = new Dictionary<string, object>
            {
                ["sub"] = "subject-1",
                ["sid"] = "sid-1",
                ["jti"] = "logout-1",
                ["events"] = new Dictionary<string, object>
                {
                    ["http://schemas.openid.net/event/backchannel-logout"] =
                        new Dictionary<string, object>()
                }
            },
            IssuedAt = DateTime.UtcNow,
            Expires = DateTime.UtcNow + TimeSpan.FromMinutes(2),
            TokenType = "logout+jwt"
        });

        var form = new FormUrlEncodedContent(
            new Dictionary<string, string> { ["logout_token"] = token });
        var first = await consumer.PostAsync(ConsumerBase + "/bff/backchannel-logout", form);
        Assert.AreEqual(HttpStatusCode.OK, first.StatusCode,
            await first.Content.ReadAsStringAsync());
        var record = await store.RetrieveSessionAsync("handle-hash", CancellationToken.None);
        Assert.IsTrue(record!.Revoked);

        var replay = await consumer.PostAsync(
            ConsumerBase + "/bff/backchannel-logout",
            new FormUrlEncodedContent(
                new Dictionary<string, string> { ["logout_token"] = token }));
        Assert.AreEqual(HttpStatusCode.OK, replay.StatusCode);
    }

    private sealed class StubAuthorityHandler(
        string authority, RsaSecurityKey key, RsaSecurityKey? rotatedKey = null)
        : HttpMessageHandler
    {
        private int _jwksRequests;

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var url = request.RequestUri!.ToString();
            string json;
            if (url.Contains(".well-known/openid-configuration", StringComparison.Ordinal))
            {
                json = JsonSerializer.Serialize(new Dictionary<string, object>
                {
                    ["issuer"] = authority,
                    ["authorization_endpoint"] = authority + "/connect/authorize",
                    ["token_endpoint"] = authority + "/connect/token",
                    ["jwks_uri"] = authority + "/.well-known/jwks"
                });
            }
            else
            {
                var publishedKey = rotatedKey is not null &&
                                   Interlocked.Increment(ref _jwksRequests) > 1
                    ? rotatedKey
                    : key;
                var parameters = publishedKey.Rsa!.ExportParameters(false);
                json = JsonSerializer.Serialize(new
                {
                    keys = new[]
                    {
                        new Dictionary<string, string>
                        {
                            ["kty"] = "RSA",
                            ["kid"] = publishedKey.KeyId!,
                            ["use"] = "sig",
                            ["alg"] = "RS256",
                            ["n"] = Base64UrlEncoder.Encode(parameters.Modulus!),
                            ["e"] = Base64UrlEncoder.Encode(parameters.Exponent!)
                        }
                    }
                });
            }

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            });
        }
    }

    [TestMethod]
    public async Task BackchannelLogoutRejectsOversizedDuplicateAndMalformedTokenInputs()
    {
        using var rsa = RSA.Create(2048);
        var key = new RsaSecurityKey(rsa) { KeyId = "test-key" };
        var authority = "https://issuer.example";
        var handler = new StubAuthorityHandler(authority, key);
        var (app, consumer, _) = await CreateConsumerAsync(
            new TestHooks(), handler,
            services => services.AddAuthGatewayBffInMemoryStore(),
            authority: authority);
        await using var appScope = app;

        var oversized = await consumer.PostAsync(
            ConsumerBase + "/bff/backchannel-logout",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["logout_token"] = new string('a', 16 * 1024 + 1)
            }));
        Assert.AreEqual(HttpStatusCode.BadRequest, oversized.StatusCode);

        using var duplicateContent = new StringContent(
            "logout_token=first&logout_token=second",
            Encoding.UTF8,
            "application/x-www-form-urlencoded");
        var duplicate = await consumer.PostAsync(
            ConsumerBase + "/bff/backchannel-logout", duplicateContent);
        Assert.AreEqual(HttpStatusCode.BadRequest, duplicate.StatusCode);

        var malformed = await consumer.PostAsync(
            ConsumerBase + "/bff/backchannel-logout",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["logout_token"] = "not-a-valid-jwt"
            }));
        Assert.AreEqual(HttpStatusCode.BadRequest, malformed.StatusCode);
    }

    [TestMethod]
    public async Task BackchannelLogoutRejectsSubjectOnlyAndMalformedClaims()
    {
        using var rsa = RSA.Create(2048);
        var key = new RsaSecurityKey(rsa) { KeyId = "strict-key" };
        var authority = "https://issuer.example";
        var (app, consumer, _) = await CreateConsumerAsync(
            new TestHooks(), new StubAuthorityHandler(authority, key),
            services => services.AddAuthGatewayBffInMemoryStore(),
            authority: authority);
        await using var appScope = app;

        var store = app.Services.GetRequiredService<IBffSessionStore>();
        await store.StoreSessionAsync(new BffSessionRecord
        {
            HandleHash = "strict-session",
            ClientId = ClientId,
            Issuer = authority,
            Subject = "strict-subject",
            SessionId = "strict-sid",
            ProtectedPayload = [1],
            CreatedAt = DateTimeOffset.UtcNow,
            LastUsedAt = DateTimeOffset.UtcNow,
            IdleExpiresAt = DateTimeOffset.UtcNow + TimeSpan.FromHours(1),
            AbsoluteExpiresAt = DateTimeOffset.UtcNow + TimeSpan.FromDays(1)
        }, CancellationToken.None);

        var invalidClaims = new[]
        {
            new Dictionary<string, object>
            {
                ["sub"] = "strict-subject",
                ["jti"] = "subject-only",
                ["events"] = new Dictionary<string, object>
                {
                    ["http://schemas.openid.net/event/backchannel-logout"] =
                        new Dictionary<string, object>()
                }
            },
            new Dictionary<string, object>
            {
                ["sub"] = "strict-subject",
                ["sid"] = "strict-sid",
                ["jti"] = "non-empty-event",
                ["events"] = new Dictionary<string, object>
                {
                    ["http://schemas.openid.net/event/backchannel-logout"] =
                        new Dictionary<string, object> { ["unexpected"] = true }
                }
            },
            new Dictionary<string, object>
            {
                ["sub"] = "strict-subject",
                ["sid"] = "strict-sid",
                ["jti"] = "missing-iat",
                ["events"] = new Dictionary<string, object>
                {
                    ["http://schemas.openid.net/event/backchannel-logout"] =
                        new Dictionary<string, object>()
                }
            }
        };

        for (var index = 0; index < invalidClaims.Length; index++)
        {
            var descriptor = new SecurityTokenDescriptor
            {
                Issuer = authority,
                Audience = ClientId,
                SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.RsaSha256),
                Claims = invalidClaims[index],
                IssuedAt = DateTime.UtcNow,
                Expires = DateTime.UtcNow + TimeSpan.FromMinutes(2),
                TokenType = index == 2 ? "JWT" : "logout+jwt"
            };

            var token = new JsonWebTokenHandler().CreateToken(descriptor);
            var response = await consumer.PostAsync(
                ConsumerBase + "/bff/backchannel-logout",
                new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["logout_token"] = token
                }));
            Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
        }

        var header = Base64UrlEncoder.Encode(JsonSerializer.SerializeToUtf8Bytes(
            new Dictionary<string, object>
            {
                ["alg"] = "RS256",
                ["typ"] = "logout+jwt",
                ["kid"] = key.KeyId!
            }));
        var payload = Base64UrlEncoder.Encode(JsonSerializer.SerializeToUtf8Bytes(
            new Dictionary<string, object>
            {
                ["iss"] = authority,
                ["aud"] = ClientId,
                ["exp"] = DateTimeOffset.UtcNow.AddMinutes(2).ToUnixTimeSeconds(),
                ["sub"] = "strict-subject",
                ["sid"] = "strict-sid",
                ["jti"] = "missing-issued-at",
                ["events"] = new Dictionary<string, object>
                {
                    ["http://schemas.openid.net/event/backchannel-logout"] =
                        new Dictionary<string, object>()
                }
            }));
        var signingInput = $"{header}.{payload}";
        var signature = key.Rsa!.SignData(
            Encoding.ASCII.GetBytes(signingInput),
            HashAlgorithmName.SHA256,
            RSASignaturePadding.Pkcs1);
        var tokenWithoutIssuedAt = $"{signingInput}.{Base64UrlEncoder.Encode(signature)}";
        var missingIatResponse = await consumer.PostAsync(
            ConsumerBase + "/bff/backchannel-logout",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["logout_token"] = tokenWithoutIssuedAt
            }));
        Assert.AreEqual(HttpStatusCode.BadRequest, missingIatResponse.StatusCode);

        Assert.IsFalse((await store.RetrieveSessionAsync(
            "strict-session", CancellationToken.None))!.Revoked);
    }

    [TestMethod]
    public async Task UnknownBackchannelSigningKeyRequestsRefreshAndCanRetry()
    {
        using var oldRsa = RSA.Create(2048);
        using var newRsa = RSA.Create(2048);
        var oldKey = new RsaSecurityKey(oldRsa) { KeyId = "old-key" };
        var newKey = new RsaSecurityKey(newRsa) { KeyId = "rotated-key" };
        var authority = "https://issuer.example";
        var handler = new StubAuthorityHandler(authority, oldKey, newKey);
        var (app, consumer, _) = await CreateConsumerAsync(
            new TestHooks(), handler,
            services => services.AddAuthGatewayBffInMemoryStore(),
            authority: authority);
        await using var appScope = app;

        var oidc = app.Services.GetRequiredService<IOptionsMonitor<OpenIdConnectOptions>>()
            .Get(OpenIdConnectDefaults.AuthenticationScheme);
        var initialConfiguration = new OpenIdConnectConfiguration { Issuer = authority };
        initialConfiguration.SigningKeys.Add(oldKey);
        var refreshedConfiguration = new OpenIdConnectConfiguration { Issuer = authority };
        refreshedConfiguration.SigningKeys.Add(newKey);
        var configurationManager = new RotatingConfigurationManager(
            initialConfiguration, refreshedConfiguration);
        oidc.ConfigurationManager = configurationManager;

        var store = app.Services.GetRequiredService<IBffSessionStore>();
        await store.StoreSessionAsync(new BffSessionRecord
        {
            HandleHash = "rotation-session",
            ClientId = ClientId,
            Issuer = authority,
            Subject = "subject-rotation",
            SessionId = "sid-rotation",
            ProtectedPayload = [1],
            CreatedAt = DateTimeOffset.UtcNow,
            LastUsedAt = DateTimeOffset.UtcNow,
            IdleExpiresAt = DateTimeOffset.UtcNow + TimeSpan.FromHours(1),
            AbsoluteExpiresAt = DateTimeOffset.UtcNow + TimeSpan.FromDays(1)
        }, CancellationToken.None);

        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = authority,
            Audience = ClientId,
            SigningCredentials = new SigningCredentials(newKey, SecurityAlgorithms.RsaSha256),
            Claims = new Dictionary<string, object>
            {
                ["sub"] = "subject-rotation",
                ["sid"] = "sid-rotation",
                ["jti"] = "rotation-jti",
                ["events"] = new Dictionary<string, object>
                {
                    ["http://schemas.openid.net/event/backchannel-logout"] =
                        new Dictionary<string, object>()
                }
            },
            IssuedAt = DateTime.UtcNow,
            Expires = DateTime.UtcNow + TimeSpan.FromMinutes(2),
            TokenType = "logout+jwt"
        });
        async Task<HttpResponseMessage> SendAsync() =>
            await consumer.PostAsync(ConsumerBase + "/bff/backchannel-logout",
                new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["logout_token"] = token
                }));

        var first = await SendAsync();
        Assert.AreEqual(HttpStatusCode.ServiceUnavailable, first.StatusCode);
        Assert.AreEqual(1, configurationManager.RefreshRequests);
        Assert.IsFalse((await store.RetrieveSessionAsync(
            "rotation-session", CancellationToken.None))!.Revoked);

        var retry = await SendAsync();
        Assert.AreEqual(HttpStatusCode.OK, retry.StatusCode);
        Assert.IsTrue((await store.RetrieveSessionAsync(
            "rotation-session", CancellationToken.None))!.Revoked);
    }

    private static X509Certificate2 CreateDataProtectionCertificate()
    {
        using var rsa = RSA.Create(2048);
        var request = new CertificateRequest(
            "CN=AuthGateway BFF test key protection",
            rsa,
            HashAlgorithmName.SHA256,
            RSASignaturePadding.Pkcs1);
        return request.CreateSelfSigned(
            DateTimeOffset.UtcNow.AddMinutes(-1),
            DateTimeOffset.UtcNow.AddDays(1));
    }

    [TestMethod]
    public void IssuerAuthorityRejectsUserInfoQueryAndFragment()
    {
        foreach (var authority in new[]
                 {
                     "https://user:password@issuer.example",
                     "https://issuer.example?redirect=https://attacker.example",
                     "https://issuer.example#fragment"
                 })
        {
            var options = new AuthGatewayBffOptions
            {
                Authority = authority,
                ClientId = ClientId,
                ClientSecret = ClientSecret,
                DataProtectionKeyRingPath = "/tmp/authgateway-test-keyring",
                DataProtectionKeyEncryptionCertificate = CreateDataProtectionCertificate()
            };

            Assert.ThrowsExactly<InvalidOperationException>(() => options.Validate(isDevelopment: false));
        }
    }

    [TestMethod]
    public void ProductionWithoutKeyEncryptionCertificateFailsClosed()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            EnvironmentName = "Production"
        });
        Assert.ThrowsExactly<InvalidOperationException>(() =>
            builder.AddAuthGatewayBff(new AuthGatewayBffOptions
            {
                Authority = "https://identity.example",
                ClientId = ClientId,
                ClientSecret = ClientSecret,
                DataProtectionKeyRingPath = Path.GetTempPath()
            }));
    }

    [TestMethod]
    public void ProductionWithoutKeyRingFailsClosed()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            EnvironmentName = "Production"
        });
        Assert.ThrowsExactly<InvalidOperationException>(() =>
            builder.AddAuthGatewayBff(new AuthGatewayBffOptions
            {
                Authority = "https://identity.example",
                ClientId = ClientId,
                ClientSecret = ClientSecret
            }));
    }

    [TestMethod]
    public async Task InMemoryStoreOutsideDevelopmentFailsClosed()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            EnvironmentName = "Production"
        });
        builder.WebHost.UseTestServer();
        builder.Services.AddSingleton(new TestHooks());
        builder.Services.AddAuthGatewayBffHooks<TestHooks>(ServiceLifetime.Singleton);
        builder.Services.AddAuthGatewayBffInMemoryStore();
        using var certificate = CreateDataProtectionCertificate();
        builder.AddAuthGatewayBff(new AuthGatewayBffOptions
        {
            Authority = "https://identity.example",
            ClientId = ClientId,
            ClientSecret = ClientSecret,
            DataProtectionKeyRingPath = Path.GetTempPath(),
            DataProtectionKeyEncryptionCertificate = certificate
        });
        var app = builder.Build();
        await Assert.ThrowsExactlyAsync<InvalidOperationException>(
            () => app.StartAsync());
    }
}
