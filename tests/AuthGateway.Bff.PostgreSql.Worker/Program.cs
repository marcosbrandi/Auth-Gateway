using Microsoft.AspNetCore.Http.Json;
using System.Threading;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Security.Claims;
using AuthGateway.Bff;
using AuthGateway.Bff.EntityFrameworkCore;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;



if (string.Equals(Environment.GetEnvironmentVariable("AUTHGATEWAY_TEST_FAKE_ISSUER"), "true", StringComparison.OrdinalIgnoreCase))
{
    var fakeBuilder = WebApplication.CreateBuilder(args);
    var fakeIssuer = fakeBuilder.Build();
    var certificateDirectory = Environment.GetEnvironmentVariable(
        "AUTHGATEWAY_TEST_CERTIFICATE_DIRECTORY");
    if (!string.IsNullOrWhiteSpace(certificateDirectory))
    {
        var certificatePassword = Environment.GetEnvironmentVariable(
            "AUTHGATEWAY_TEST_DP_CERTIFICATE_PASSWORD")
            ?? throw new InvalidOperationException("A test certificate password is required.");
        Directory.CreateDirectory(certificateDirectory);
        File.WriteAllBytes(
            Path.Combine(certificateDirectory, "dp-old.pfx"),
            CreateTestDataProtectionCertificate("CN=AuthGateway BFF old container test key", certificatePassword));
        File.WriteAllBytes(
            Path.Combine(certificateDirectory, "dp-new.pfx"),
            CreateTestDataProtectionCertificate("CN=AuthGateway BFF new container test key", certificatePassword));
    }
    var refreshCount = 0;
    var refreshEntered = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
    var releaseRefresh = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
    const string fakeIssuerAuthority = "http://fake-issuer:8080";

    fakeIssuer.MapGet("/health", () => Results.Ok(new { status = "ready" }));
    fakeIssuer.MapGet("/.well-known/openid-configuration", () => Results.Json(new
    {
        issuer = fakeIssuerAuthority,
        authorization_endpoint = $"{fakeIssuerAuthority}/connect/authorize",
        token_endpoint = $"{fakeIssuerAuthority}/connect/token",
        jwks_uri = $"{fakeIssuerAuthority}/.well-known/jwks.json",
        response_types_supported = new[] { "code" },
        subject_types_supported = new[] { "public" },
        id_token_signing_alg_values_supported = new[] { "RS256" },
        token_endpoint_auth_methods_supported = new[] { "client_secret_post" }
    }));
    fakeIssuer.MapGet("/.well-known/jwks.json", () => Results.Json(new { keys = Array.Empty<object>() }));
    fakeIssuer.MapGet("/test/issuer/state", () => Results.Json(new
    {
        count = Volatile.Read(ref refreshCount),
        entered = refreshEntered.Task.IsCompleted,
        released = releaseRefresh.Task.IsCompleted
    }));
    fakeIssuer.MapPost("/test/issuer/release", () =>
    {
        releaseRefresh.TrySetResult(true);
        return Results.NoContent();
    });
    fakeIssuer.MapPost("/test/issuer/reset", () =>
    {
        Interlocked.Exchange(ref refreshCount, 0);
        refreshEntered = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        releaseRefresh = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        return Results.NoContent();
    });
    fakeIssuer.MapPost("/connect/token", async (HttpContext context) =>
    {
        var form = await context.Request.ReadFormAsync(context.RequestAborted);
        if (form["grant_type"] != "refresh_token" ||
            form["refresh_token"] != "shared-refresh-token" ||
            form["client_id"] != "postgresql-dp-worker" ||
            form["client_secret"] != "test-only-worker-secret")
        {
            return Results.BadRequest(new { error = "invalid_request" });
        }

        Interlocked.Increment(ref refreshCount);
        refreshEntered.TrySetResult(true);
        await releaseRefresh.Task.WaitAsync(context.RequestAborted);
        return Results.Json(new
        {
            access_token = "container-refreshed-access-token",
            refresh_token = "container-rotated-refresh-token",
            token_type = "Bearer",
            expires_in = 3600
        });
    });

    await fakeIssuer.RunAsync();
    return;
}


var connectionString = Environment.GetEnvironmentVariable("AUTHGATEWAY_POSTGRES_TEST_CONNECTION")
    ?? throw new InvalidOperationException("The PostgreSQL test connection string is required.");

var urls = Environment.GetEnvironmentVariable("ASPNETCORE_URLS")
    ?? throw new InvalidOperationException("ASPNETCORE_URLS must be explicitly configured.");

var allowPrivateContainerBinding = string.Equals(
    Environment.GetEnvironmentVariable("AUTHGATEWAY_TEST_ALLOW_PRIVATE_CONTAINER_BINDING"),
    "true",
    StringComparison.OrdinalIgnoreCase);

if (!allowPrivateContainerBinding &&
    !urls.StartsWith("http://127.0.0.1:", StringComparison.Ordinal))
{
    throw new InvalidOperationException("The PostgreSQL test worker must bind to loopback only unless the explicit private-container test opt-in is enabled.");
}

if (allowPrivateContainerBinding &&
    !string.Equals(urls, "http://0.0.0.0:8080", StringComparison.Ordinal))
{
    throw new InvalidOperationException("Private-container test mode requires the exact internal listener http://0.0.0.0:8080.");
}

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddAuthGatewayBffEntityFrameworkCore(
    options => options.UseNpgsql(connectionString));

var keyRingPath = Environment.GetEnvironmentVariable("AUTHGATEWAY_TEST_DP_KEY_RING_PATH");
var enableRefreshProbe = string.Equals(
    Environment.GetEnvironmentVariable("AUTHGATEWAY_TEST_ENABLE_REFRESH_PROBE"),
    "true",
    StringComparison.OrdinalIgnoreCase);
var authority = Environment.GetEnvironmentVariable("AUTHGATEWAY_TEST_ISSUER_AUTHORITY")
    ?? "https://issuer.integration.test";
var clientId = Environment.GetEnvironmentVariable("AUTHGATEWAY_TEST_BFF_CLIENT_ID")
    ?? "postgresql-dp-worker";

if (!string.IsNullOrWhiteSpace(keyRingPath))
{
    var encryptionCertificatePath = Environment.GetEnvironmentVariable(
        "AUTHGATEWAY_TEST_DP_ENCRYPTION_CERT_PATH");
    var certificatePassword = Environment.GetEnvironmentVariable(
        "AUTHGATEWAY_TEST_DP_CERTIFICATE_PASSWORD");
    X509Certificate2? encryptionCertificate = null;
    if (!string.IsNullOrWhiteSpace(encryptionCertificatePath))
    {
        encryptionCertificate = X509CertificateLoader.LoadPkcs12FromFile(
            encryptionCertificatePath,
            certificatePassword ?? throw new InvalidOperationException(
                "AUTHGATEWAY_TEST_DP_CERTIFICATE_PASSWORD is required with an encryption certificate."));
    }

    var decryptionCertificatePaths = Environment
        .GetEnvironmentVariable("AUTHGATEWAY_TEST_DP_DECRYPTION_CERT_PATHS")
        ?.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
        ?? [];
    if (decryptionCertificatePaths.Length > 0 && string.IsNullOrWhiteSpace(certificatePassword))
    {
        throw new InvalidOperationException(
            "AUTHGATEWAY_TEST_DP_CERTIFICATE_PASSWORD is required with decryption certificates.");
    }

    var requiredCertificatePaths = new[] { encryptionCertificatePath }
        .Concat(decryptionCertificatePaths)
        .Where(path => !string.IsNullOrWhiteSpace(path))
        .ToArray();
    for (var attempt = 0; attempt < 100 && requiredCertificatePaths.Any(path => !File.Exists(path)); attempt++)
    {
        await Task.Delay(TimeSpan.FromMilliseconds(100));
    }

    var missingCertificatePaths = requiredCertificatePaths.Where(path => !File.Exists(path)).ToArray();
    if (missingCertificatePaths.Length > 0)
    {
        throw new FileNotFoundException(
            $"The test certificate bootstrap did not create: {string.Join(", ", missingCertificatePaths)}");
    }

    var decryptionCertificates = decryptionCertificatePaths
        .Select(path => X509CertificateLoader.LoadPkcs12FromFile(path, certificatePassword))
        .ToArray();

    builder.Services.AddAuthGatewayBffHooks<WorkerHooks>(ServiceLifetime.Singleton);
    builder.AddAuthGatewayBff(new AuthGatewayBffOptions
    {
        Authority = authority,
        ClientId = clientId,
        ClientSecret = "test-only-worker-secret",
        CookieName = "authgateway.bff.session",
        DataProtectionKeyRingPath = keyRingPath,
        DataProtectionKeyEncryptionCertificate = encryptionCertificate,
        DataProtectionKeyDecryptionCertificates = decryptionCertificates
    });
}

var app = builder.Build();
app.MapGet("/health", () => Results.Ok(new { status = "ready" }));

if (allowPrivateContainerBinding)
{
    // Deliberately terminate the worker without graceful cleanup to exercise
    // Docker restart and durable refresh-dispatch recovery in the private harness.
    app.MapPost("/test/crash", () =>
    {
        Environment.FailFast("Intentional test-only BFF worker crash.");
        return Results.NoContent();
    });

    app.MapPost("/test/expire-dispatched-refresh-leases", async (
        IDbContextFactory<AuthGatewayBffDbContext> factory,
        CancellationToken cancellationToken) =>
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        var updated = await db.Sessions
            .Where(session => session.RefreshLeaseDispatchStartedAt != null)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(session => session.RefreshLeaseExpiresAt, DateTimeOffset.UtcNow.AddSeconds(-1)),
                cancellationToken);
        return Results.Ok(new { updated });
    });

    app.MapGet("/test/dispatched-session-count", async (
        IDbContextFactory<AuthGatewayBffDbContext> factory,
        CancellationToken cancellationToken) =>
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        var count = await db.Sessions.CountAsync(
            session => session.RefreshLeaseDispatchStartedAt != null,
            cancellationToken);
        return Results.Ok(new { count });
    });

    app.MapPost("/test/initialize", async (
        IDbContextFactory<AuthGatewayBffDbContext> factory,
        CancellationToken cancellationToken) =>
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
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

        return Results.NoContent();
    });
}

if (enableRefreshProbe)
{
    app.UseAuthentication();

    app.MapPost("/test/seed-session", async (HttpContext context) =>
    {
        var identity = new ClaimsIdentity(CookieAuthenticationDefaults.AuthenticationScheme);
        identity.AddClaim(new Claim("iss", authority));
        identity.AddClaim(new Claim("sub", "process-refresh-subject"));
        identity.AddClaim(new Claim("sid", "process-refresh-session"));
        identity.AddClaim(new Claim("local_user_id", "process-refresh-local-user"));

        var properties = new AuthenticationProperties();
        properties.StoreTokens(
        [
            new AuthenticationToken { Name = "access_token", Value = "expired-access-token" },
            new AuthenticationToken { Name = "refresh_token", Value = "shared-refresh-token" },
            new AuthenticationToken
            {
                Name = "expires_at",
                Value = DateTimeOffset.UtcNow.AddMinutes(-5).ToString("o")
            },
            new AuthenticationToken { Name = "token_type", Value = "Bearer" }
        ]);

        await context.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity),
            properties);
        return Results.NoContent();
    });

    app.MapGet("/access-token", async (
        HttpContext context,
        IAuthGatewayBffTokenService tokenService,
        CancellationToken cancellationToken) =>
    {
        var accessToken = await tokenService.GetAccessTokenAsync(context, cancellationToken);
        return accessToken is null ? Results.Unauthorized() : Results.Ok(accessToken);
    });
}

app.MapPost("/sessions", async (
    BffSessionRecord record,
    IBffSessionStore store,
    CancellationToken cancellationToken) =>
{
    await store.StoreSessionAsync(record, cancellationToken);
    return Results.Created($"/sessions/{record.HandleHash}", new { record.HandleHash });
});

app.MapGet("/sessions/{handleHash}", async (
    string handleHash,
    IBffSessionStore store,
    CancellationToken cancellationToken) =>
{
    var record = await store.RetrieveSessionAsync(handleHash, cancellationToken);
    return record is null ? Results.NotFound() : Results.Ok(record);
});

app.MapPost("/sessions/{handleHash}/lease", async (
    string handleHash,
    LeaseRequest request,
    IBffSessionStore store,
    CancellationToken cancellationToken) =>
{
    var lease = await store.TryAcquireRefreshLeaseAsync(
        handleHash, request.Owner, request.ExpiresAt, cancellationToken);
    return Results.Json(new { fencingToken = lease });
});

app.MapPost("/sessions/{handleHash}/dispatch", async (
    string handleHash,
    DispatchRequest request,
    IBffSessionStore store,
    CancellationToken cancellationToken) =>
{
    var marked = await store.MarkRefreshDispatchStartedAsync(
        handleHash, request.Owner, request.FencingToken, cancellationToken);
    return Results.Ok(marked);
});

app.MapPost("/sessions/{handleHash}/commit", async (
    string handleHash,
    CommitRequest request,
    IBffSessionStore store,
    CancellationToken cancellationToken) =>
{
    var committed = await store.CommitRefreshAsync(
        handleHash, request.Owner, request.FencingToken,
        request.ProtectedPayload, cancellationToken);
    return Results.Ok(committed);
});

app.MapPost("/sessions/{handleHash}/renew", async (
    string handleHash,
    RenewRequest request,
    IBffSessionStore store,
    CancellationToken cancellationToken) =>
{
    var renewed = await store.RenewSessionAsync(
        handleHash, request.ProtectedPayload, request.LastUsedAt,
        request.IdleExpiresAt, cancellationToken);
    return Results.Ok(renewed);
});

if (!string.IsNullOrWhiteSpace(keyRingPath))
{
    app.MapPost("/data-protection/protect", (
        ProtectionRequest request,
        IDataProtectionProvider provider) =>
    {
        var protectedValue = provider.CreateProtector("AuthGateway.Bff.PostgreSql.Tests")
            .Protect(request.Value);
        return Results.Ok(protectedValue);
    });

    app.MapPost("/data-protection/unprotect", (
        ProtectionRequest request,
        IDataProtectionProvider provider) =>
    {
        try
        {
            var value = provider.CreateProtector("AuthGateway.Bff.PostgreSql.Tests")
                .Unprotect(request.Value);
            return Results.Ok(value);
        }
        catch (CryptographicException)
        {
            return Results.BadRequest(new { error = "unprotect_failed" });
        }
    });

    app.MapPost("/data-protection/rotate", (IKeyManager keyManager) =>
    {
        var now = DateTimeOffset.UtcNow;
        var key = keyManager.CreateNewKey(now.AddMinutes(-1), now.AddDays(90));
        return Results.Ok(key.KeyId);
    });
}

app.MapPost("/sessions/{handleHash}/logout", async (
    string handleHash,
    LogoutRequest request,
    IBffSessionStore store,
    CancellationToken cancellationToken) =>
{
    var processed = await store.ProcessBackchannelLogoutAsync(
        request.Issuer, request.ClientId, request.TokenId, request.ReplayExpiresAt,
        request.SessionId, request.Subject, cancellationToken);
    return Results.Ok(processed);
});

await app.RunAsync();

static byte[] CreateTestDataProtectionCertificate(string subject, string password)
{
    using var rsa = RSA.Create(2048);
    var request = new CertificateRequest(
        subject,
        rsa,
        HashAlgorithmName.SHA256,
        RSASignaturePadding.Pkcs1);
    using var certificate = request.CreateSelfSigned(
        DateTimeOffset.UtcNow.AddDays(-1),
        DateTimeOffset.UtcNow.AddDays(365));
    return certificate.Export(X509ContentType.Pfx, password);
}

internal sealed record ProtectionRequest(string Value);
internal sealed record LeaseRequest(string Owner, DateTimeOffset ExpiresAt);
internal sealed record DispatchRequest(string Owner, long FencingToken);
internal sealed record CommitRequest(string Owner, long FencingToken, byte[] ProtectedPayload);
internal sealed record RenewRequest(byte[] ProtectedPayload, DateTimeOffset LastUsedAt, DateTimeOffset IdleExpiresAt);
internal sealed record LogoutRequest(
    string Issuer,
    string ClientId,
    string TokenId,
    DateTimeOffset ReplayExpiresAt,
    string SessionId,
    string? Subject);


internal sealed class WorkerHooks : ILocalIdentityProvisioner, IAccountLinkingService
{
    public ValueTask<LocalIdentityResolution> ResolveOrProvisionAsync(
        AuthGatewayExternalIdentity identity, CancellationToken cancellationToken) =>
        ValueTask.FromResult(LocalIdentityResolution.Allow("postgresql-worker-local-user"));

    public ValueTask<AccountLinkTransaction> BeginAsync(
        AccountLinkBinding binding, CancellationToken cancellationToken) =>
        ValueTask.FromResult(new AccountLinkTransaction(DateTimeOffset.UtcNow.AddMinutes(10)));

    public ValueTask<AccountLinkOutcome> CompleteAsync(
        string token,
        AccountLinkBinding currentBinding,
        AuthGatewayExternalIdentity identity,
        CancellationToken cancellationToken) =>
        ValueTask.FromResult(AccountLinkOutcome.Linked);
}
