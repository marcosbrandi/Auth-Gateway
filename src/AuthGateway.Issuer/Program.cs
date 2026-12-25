using System.Security.Cryptography.X509Certificates;
using System.Threading.RateLimiting;
using AuthGateway.Infrastructure;
using AuthGateway.Issuer;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.DataProtection;
using OpenIddict.Abstractions;
using OpenIddict.Server;

var builder = WebApplication.CreateBuilder(args);
var isDevelopment = builder.Environment.IsDevelopment();
var issuerOptions = builder.Configuration.GetSection("Issuer").Get<IssuerOptions>() ?? new IssuerOptions();
var connectionString = builder.Configuration.GetConnectionString("auth-gateway-db")
    ?? builder.Configuration.GetConnectionString("AuthGatewayDb");
var issuerUri = issuerOptions.Validate(isDevelopment, connectionString);

// Unique per host: a fixed in-memory name would share state between test
// hosts running in the same process. Captured once, not per context.
var inMemoryDatabaseName = $"auth-gateway-development-{Guid.NewGuid():N}";
builder.Services.AddDbContext<AuthGatewayDbContext>(options =>
{
    if (string.IsNullOrWhiteSpace(connectionString))
    {
        options.UseInMemoryDatabase(inMemoryDatabaseName);
    }
    else
    {
        options.UseNpgsql(connectionString);
    }
    options.UseOpenIddict();
});

// Central OP session cookie (item 4): HttpOnly, host-only, SameSite=Lax,
// 7-day absolute ceiling in the ticket; the 8-hour idle ceiling is enforced
// against the OpSession record on every authorize.
builder.Services.AddAuthentication(CentralSession.Scheme)
    .AddCookie(CentralSession.Scheme, options =>
    {
        options.Cookie.Name = CentralSession.CookieName;
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = isDevelopment
            ? CookieSecurePolicy.SameAsRequest
            : CookieSecurePolicy.Always;
        options.ExpireTimeSpan = CentralSession.AbsoluteLifetime;
        options.SlidingExpiration = false;
        options.LoginPath = "/login";
    });
builder.Services.AddAuthorization();
builder.Services.AddSingleton<AttemptLimiter>();
// Persistent, named key ring: provider secrets, the provider-flow cookie
// and the central session cookie must survive restarts and be shared by
// replicas. Outside Development the path is mandatory (fail-closed in
// IssuerOptions.Validate); Development may run ephemeral.
var dataProtection = builder.Services.AddDataProtection()
    .SetApplicationName("AuthGateway");
if (!string.IsNullOrWhiteSpace(issuerOptions.DataProtectionKeyRingPath))
{
    dataProtection.PersistKeysToFileSystem(
        new DirectoryInfo(issuerOptions.DataProtectionKeyRingPath));
}
builder.Services.AddMemoryCache();
builder.Services.AddScoped<ProviderSecretProtector>();
builder.Services.AddScoped<ProviderRegistry>();
builder.Services.AddScoped<OidcProviderAdapter>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<TokenEntryAssociationHandler>();
builder.Services.AddScoped<TokenEntryAssociationCleanupService>();
builder.Services.AddSingleton(issuerOptions.TokenEntryCleanup);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddHostedService<TokenEntryAssociationCleanupWorker>();
// Upstream provider calls: no redirects, short timeout, and a connect
// callback that re-validates resolved addresses against SSRF (item 7).
builder.Services.AddHttpClient(OidcProviderAdapter.HttpClientName, client =>
    {
        client.Timeout = TimeSpan.FromSeconds(10);
        client.DefaultRequestHeaders.UserAgent.ParseAdd("Auth-Gateway/1.0");
    })
    .ConfigurePrimaryHttpMessageHandler(() =>
        ProviderUriPolicy.CreateHandler(isDevelopment));
builder.Services.AddAntiforgery(options =>
{
    options.Cookie.Name = "auth-gateway.antiforgery";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.Cookie.SecurePolicy = isDevelopment
        ? CookieSecurePolicy.SameAsRequest
        : CookieSecurePolicy.Always;
});

builder.Services.AddOpenIddict()
    .AddCore(options =>
    {
        options.UseEntityFrameworkCore().UseDbContext<AuthGatewayDbContext>();
    })
    .AddServer(options =>
    {
        options.SetIssuer(issuerUri);
        options.AddEventHandler<OpenIddictServerEvents.GenerateTokenContext>(handler =>
            handler.UseScopedHandler<TokenEntryAssociationHandler>()
                .SetOrder(OpenIddictServerHandlers.Protection.CreateTokenEntry.Descriptor.Order + 500)
                .SetType(OpenIddictServerHandlerType.Custom));
        options.SetAuthorizationEndpointUris("connect/authorize");
        options.SetTokenEndpointUris("connect/token");
        options.SetUserInfoEndpointUris("connect/userinfo");
        options.SetEndSessionEndpointUris("connect/logout");
        options.AllowAuthorizationCodeFlow()
            .AllowRefreshTokenFlow();
        options.RequireProofKeyForCodeExchange();
        options.SetAuthorizationCodeLifetime(TimeSpan.FromMinutes(2));
        options.SetAccessTokenLifetime(TimeSpan.FromMinutes(5));
        options.SetIdentityTokenLifetime(TimeSpan.FromMinutes(5));
        options.SetRefreshTokenLifetime(TimeSpan.FromDays(7));
        // No grace window for refresh-token reuse (item 4): a consumed
        // refresh token is dead immediately, lost response = reauthenticate.
        options.SetRefreshTokenReuseLeeway(TimeSpan.Zero);
        // offline_access is registered so credentialed clients can request
        // it, but issuance is gated per client + consent in the authorize
        // and token handlers (off by default, item 4).
        options.RegisterScopes(
            OpenIddictConstants.Scopes.OpenId,
            OpenIddictConstants.Scopes.Profile,
            OpenIddictConstants.Scopes.OfflineAccess);
        options.RegisterClaims(
            OpenIddictConstants.Claims.Subject,
            OpenIddictConstants.Claims.Name,
            OpenIddictConstants.Claims.AuthenticationTime,
            "sid");
        options.DisableAccessTokenEncryption();
        // The domain ClientGrant is the authorization record (item 11C);
        // OpenIddict authorization entries would be adhoc without
        // offline_access and die at code redemption, invalidating the
        // access token at userinfo. Token entries still back revocation.
        options.DisableAuthorizationStorage();
        if (isDevelopment)
        {
            options.AddDevelopmentEncryptionCertificate();
            options.AddDevelopmentSigningCertificate();
        }
        else
        {
            options.AddEncryptionCertificate(X509CertificateLoader.LoadPkcs12FromFile(
                issuerOptions.EncryptionCertificatePath!, issuerOptions.EncryptionCertificatePassword));
            options.AddSigningCertificate(X509CertificateLoader.LoadPkcs12FromFile(
                issuerOptions.SigningCertificatePath!, issuerOptions.SigningCertificatePassword));
        }
        var aspNetCore = options.UseAspNetCore()
            .EnableAuthorizationEndpointPassthrough()
            .EnableTokenEndpointPassthrough()
            .EnableUserInfoEndpointPassthrough()
            .EnableEndSessionEndpointPassthrough();
        if (isDevelopment)
        {
            aspNetCore.DisableTransportSecurityRequirement();
        }
    });

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 120,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));
});

var app = builder.Build();

if (isDevelopment)
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AuthGatewayDbContext>();
    if (db.Database.IsRelational())
    {
        // Development only: apply migrations automatically so the local
        // database tracks the model. Outside Development nothing migrates
        // automatically; applying migrations in production stays a separate,
        // explicitly authorized operational step.
        db.Database.Migrate();
    }
    else
    {
        db.Database.EnsureCreated();
    }
    await DevelopmentSeed.SeedDevelopmentClientAsync(app.Services, issuerOptions);
}
if (issuerOptions.Providers.Count > 0)
{
    // Provider instances are data (item 7); configuration seeds them until
    // the administration UI lands. Secrets are stored only encrypted, and
    // seeding never re-enables an administrator-disabled instance.
    using var scope = app.Services.CreateScope();
    var registry = scope.ServiceProvider.GetRequiredService<ProviderRegistry>();
    foreach (var configured in issuerOptions.Providers)
    {
        var provider = await registry.RegisterAsync(
            configured.Key!, configured.DisplayName ?? configured.Key!,
            configured.Issuer!, configured.ClientId!, configured.ClientSecret!,
            configured.Scopes ?? "openid profile", configured.Enabled, default);
        // Creation only: seeding never forces an administrator-removed
        // allowlist entry back to allowed on restart.
        foreach (var allowedClientId in configured.AllowedClientIds.Distinct())
        {
            await registry.EnsureClientPolicyAsync(provider, allowedClientId, default);
        }
    }
}

if (!isDevelopment)
{
    app.UseHsts();
}

app.UseRateLimiter();

app.Use(async (context, next) =>
{
    context.Response.Headers.XContentTypeOptions = "nosniff";
    context.Response.Headers.XFrameOptions = "DENY";
    context.Response.Headers["Referrer-Policy"] = "no-referrer";
    context.Response.Headers.ContentSecurityPolicy =
        "default-src 'none'; frame-ancestors 'none'; base-uri 'none'; form-action 'self'";
    if (context.Request.Path.StartsWithSegments("/login") ||
        context.Request.Path.StartsWithSegments("/consent") ||
        context.Request.Path.StartsWithSegments("/connect") ||
        context.Request.Path.StartsWithSegments("/admin"))
    {
        context.Response.Headers.CacheControl = "no-store";
    }
    await next();
});

// Token entries and their domain associations must commit or roll back together.
// Protocol errors are normal responses and still commit intentional security writes;
// only an exception (including association failure) rolls the request transaction back.
app.Use(async (context, next) =>
{
    var path = context.Request.Path;
    var tokenPipelineRequest =
        path.Equals("/connect/authorize", StringComparison.OrdinalIgnoreCase) ||
        path.Equals("/connect/token", StringComparison.OrdinalIgnoreCase) ||
        (path.Equals("/connect/logout", StringComparison.OrdinalIgnoreCase) &&
         HttpMethods.IsPost(context.Request.Method));

    if (!tokenPipelineRequest)
    {
        await next();
        return;
    }

    var db = context.RequestServices.GetRequiredService<AuthGatewayDbContext>();
    if (!db.Database.IsRelational())
    {
        await next();
        return;
    }

    await using var transaction = await db.Database.BeginTransactionAsync(context.RequestAborted);
    try
    {
        await next();
        await transaction.CommitAsync(CancellationToken.None);
    }
    catch
    {
        await transaction.RollbackAsync(CancellationToken.None);
        throw;
    }
});

// Refresh replay detection must run before OpenIddict validation rejects
// the redeemed token ahead of the passthrough token handler.
app.Use(async (context, next) =>
{
    await IssuerEndpoints.DetectRefreshReplayAsync(context);
    await next();
});

app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.MapIssuerEndpoints(issuerOptions, isDevelopment, issuerUri);
app.MapAdminEndpoints(issuerOptions, isDevelopment);

app.Run();

public partial class Program;
