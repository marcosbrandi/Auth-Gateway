using System.Security.Cryptography.X509Certificates;
using System.Threading.RateLimiting;
using AuthGateway.Bff;
using AuthGateway.Bff.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;

// Compiled consumer example for the BFF package (slice 5). A real consumer
// owns its local users/roles in its own database; this sample keeps an
// in-memory map keyed by the validated (issuer, subject) — never by email.
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<SampleIdentityStore>();
builder.Services.AddAuthGatewayBffHooks<SampleIdentityStore>(ServiceLifetime.Singleton);
builder.Services.AddAuthGatewayBffEntityFrameworkCore(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("BffSessions")
        ?? throw new InvalidOperationException(
            "ConnectionStrings:BffSessions must point to the consumer-owned PostgreSQL database.")));

builder.Services.AddAuthGatewayBffReadinessChecks();

// The anonymous Back-Channel Logout endpoint needs host-level abuse
// protection. This sample uses a conservative per-source-IP policy;
// production hosts behind a proxy must configure trusted forwarded headers.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("bff-backchannel-logout", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 30,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
});

using var keyEncryptionCertificate = builder.Environment.IsDevelopment()
    ? null
    : X509CertificateLoader.LoadPkcs12FromFile(
        builder.Configuration["AuthGateway:DataProtectionCertificatePath"]
            ?? throw new InvalidOperationException(
                "AuthGateway:DataProtectionCertificatePath is required outside Development."),
        builder.Configuration["AuthGateway:DataProtectionCertificatePassword"]
            ?? throw new InvalidOperationException(
                "AuthGateway:DataProtectionCertificatePassword is required outside Development."));

var keyDecryptionCertificatePaths = builder.Configuration
    .GetSection("AuthGateway:DataProtectionKeyDecryptionCertificatePaths")
    .GetChildren()
    .Select(section => section.Value)
    .Where(path => !string.IsNullOrWhiteSpace(path))
    .Cast<string>()
    .ToArray();
var keyDecryptionCertificates = keyDecryptionCertificatePaths
    .Select(path => X509CertificateLoader.LoadPkcs12FromFile(
        path,
        builder.Configuration["AuthGateway:DataProtectionKeyDecryptionCertificatePassword"]
            ?? throw new InvalidOperationException(
                "AuthGateway:DataProtectionKeyDecryptionCertificatePassword is required when previous decryption certificate paths are configured.")))
    .ToArray();

builder.AddAuthGatewayBff(new AuthGatewayBffOptions
{
    Authority = builder.Configuration["AuthGateway:Authority"] ?? "https://localhost:7001",
    ClientId = builder.Configuration["AuthGateway:ClientId"] ?? "sample-consumer",
    ClientSecret = builder.Configuration["AuthGateway:ClientSecret"]
        ?? throw new InvalidOperationException("AuthGateway:ClientSecret is required."),
    CookieName = builder.Environment.IsDevelopment()
        ? "authgateway-bff.session"
        : "__Host-authgateway.session",
    DataProtectionKeyRingPath = builder.Configuration["AuthGateway:DataProtectionKeyRingPath"],
    DataProtectionKeyEncryptionCertificate = keyEncryptionCertificate,
    DataProtectionKeyDecryptionCertificates = keyDecryptionCertificates
});

var app = builder.Build();

// Development convenience only: production consumers provision the schema
// with their own migrations (item 9A), never automatic migration.
if (app.Environment.IsDevelopment())
{
    var factory = app.Services
        .GetRequiredService<IDbContextFactory<AuthGatewayBffDbContext>>();
    await using var db = await factory.CreateDbContextAsync();
    await db.Database.EnsureCreatedAsync();
}

app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapAuthGatewayBffEndpoints(backchannelLogout =>
    backchannelLogout.RequireRateLimiting("bff-backchannel-logout"));

// Liveness is process-only; readiness checks the BFF session database.
// Expose readiness only on the deployment's internal probe network.
app.MapGet("/health/live", () => Results.Ok(new { status = "live" }));
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = registration => registration.Tags.Contains("ready"),
    ResponseWriter = async (context, report) =>
    {
        context.Response.Headers.CacheControl = "no-store";
        context.Response.ContentType = "text/plain";
        await context.Response.WriteAsync(report.Status.ToString());
    }
});
app.MapGet("/me", (HttpContext context) => Results.Json(new
{
    localUserId = context.User.FindFirst("local_user_id")?.Value
})).RequireAuthorization();
try
{
    await app.RunAsync();
}
finally
{
    foreach (var certificate in keyDecryptionCertificates)
    {
        certificate.Dispose();
    }
}

public sealed class SampleIdentityStore : ILocalIdentityProvisioner, IAccountLinkingService
{
    private readonly object _gate = new();
    private readonly Dictionary<(string Issuer, string Subject), string> _users = new();
    private readonly Dictionary<string, AccountLinkBinding> _pending = new(StringComparer.Ordinal);

    public ValueTask<LocalIdentityResolution> ResolveOrProvisionAsync(
        AuthGatewayExternalIdentity identity, CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            if (!_users.TryGetValue((identity.Issuer, identity.Subject), out var localUserId))
            {
                localUserId = $"local-user-{Guid.NewGuid():N}";
                _users[(identity.Issuer, identity.Subject)] = localUserId;
            }

            return ValueTask.FromResult(LocalIdentityResolution.Allow(localUserId));
        }
    }

    public ValueTask<AccountLinkTransaction> BeginAsync(
        AccountLinkBinding binding, CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            _pending[binding.SessionId] = binding;
        }

        return ValueTask.FromResult(
            new AccountLinkTransaction(DateTimeOffset.UtcNow + TimeSpan.FromMinutes(10)));
    }

    public ValueTask<AccountLinkOutcome> CompleteAsync(
        string token, AccountLinkBinding currentBinding,
        AuthGatewayExternalIdentity identity, CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            if (!_pending.Remove(currentBinding.SessionId, out var pending) ||
                !pending.Equals(currentBinding))
            {
                return ValueTask.FromResult(AccountLinkOutcome.SessionMismatch);
            }

            if (_users.TryGetValue((identity.Issuer, identity.Subject), out var existing))
            {
                return ValueTask.FromResult(existing == currentBinding.LocalUserId
                    ? AccountLinkOutcome.Linked
                    : AccountLinkOutcome.IdentityAlreadyLinked);
            }

            _users[(identity.Issuer, identity.Subject)] = currentBinding.LocalUserId;
            return ValueTask.FromResult(AccountLinkOutcome.Linked);
        }
    }
}
