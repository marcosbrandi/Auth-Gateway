using System.Security.Cryptography.X509Certificates;
using System.Threading.RateLimiting;
using AuthGateway.Infrastructure;
using AuthGateway.Issuer;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using OpenIddict.Abstractions;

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
        context.Request.Path.StartsWithSegments("/connect"))
    {
        context.Response.Headers.CacheControl = "no-store";
    }
    await next();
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
app.MapIssuerEndpoints(issuerOptions, isDevelopment);

app.Run();

public partial class Program;
