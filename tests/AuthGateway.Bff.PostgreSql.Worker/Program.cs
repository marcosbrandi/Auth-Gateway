using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using AuthGateway.Bff;
using AuthGateway.Bff.EntityFrameworkCore;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

var connectionString = Environment.GetEnvironmentVariable("AUTHGATEWAY_POSTGRES_TEST_CONNECTION")
    ?? throw new InvalidOperationException("The PostgreSQL test connection string is required.");

var urls = Environment.GetEnvironmentVariable("ASPNETCORE_URLS")
    ?? throw new InvalidOperationException("ASPNETCORE_URLS must be explicitly configured.");

if (!urls.StartsWith("http://127.0.0.1:", StringComparison.Ordinal))
{
    throw new InvalidOperationException("The PostgreSQL test worker must bind to loopback only.");
}

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddAuthGatewayBffEntityFrameworkCore(
    options => options.UseNpgsql(connectionString));

var keyRingPath = Environment.GetEnvironmentVariable("AUTHGATEWAY_TEST_DP_KEY_RING_PATH");
if (!string.IsNullOrWhiteSpace(keyRingPath))
{
    var encryptionCertificatePath = RequiredEnvironment("AUTHGATEWAY_TEST_DP_ENCRYPTION_CERT_PATH");
    var certificatePassword = RequiredEnvironment("AUTHGATEWAY_TEST_DP_CERTIFICATE_PASSWORD");
    var encryptionCertificate = X509CertificateLoader.LoadPkcs12FromFile(
        encryptionCertificatePath, certificatePassword);
    var decryptionCertificatePaths = Environment
        .GetEnvironmentVariable("AUTHGATEWAY_TEST_DP_DECRYPTION_CERT_PATHS")
        ?.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
        ?? [];
    var decryptionCertificates = decryptionCertificatePaths
        .Select(path => X509CertificateLoader.LoadPkcs12FromFile(path, certificatePassword))
        .ToArray();

    builder.Services.AddAuthGatewayBffHooks<WorkerHooks>(ServiceLifetime.Singleton);
    builder.AddAuthGatewayBff(new AuthGatewayBffOptions
    {
        Authority = "https://issuer.integration.test",
        ClientId = "postgresql-dp-worker",
        ClientSecret = "test-only-worker-secret",
        CookieName = "authgateway.bff.session",
        DataProtectionKeyRingPath = keyRingPath,
        DataProtectionKeyEncryptionCertificate = encryptionCertificate,
        DataProtectionKeyDecryptionCertificates = decryptionCertificates
    });
}

var app = builder.Build();
app.MapGet("/health", () => Results.Ok(new { status = "ready" }));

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

static string RequiredEnvironment(string name) =>
    Environment.GetEnvironmentVariable(name)
    ?? throw new InvalidOperationException($"{name} must be configured.");

internal sealed record ProtectionRequest(string Value);
internal sealed record LeaseRequest(string Owner, DateTimeOffset ExpiresAt);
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
