using System.Security.Cryptography.X509Certificates;
using AuthGateway.Infrastructure;
using AuthGateway.Issuer;
using Microsoft.EntityFrameworkCore;
using OpenIddict.Abstractions;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

var builder = WebApplication.CreateBuilder(args);
var isDevelopment = builder.Environment.IsDevelopment();
var issuerOptions = builder.Configuration.GetSection("Issuer").Get<IssuerOptions>() ?? new IssuerOptions();
var connectionString = builder.Configuration.GetConnectionString("auth-gateway-db")
    ?? builder.Configuration.GetConnectionString("AuthGatewayDb");
var issuerUri = issuerOptions.Validate(isDevelopment, connectionString);

builder.Services.AddDbContext<AuthGatewayDbContext>(options =>
{
    if (string.IsNullOrWhiteSpace(connectionString))
    {
        options.UseInMemoryDatabase("auth-gateway-development");
    }
    else
    {
        options.UseNpgsql(connectionString);
    }
    options.UseOpenIddict();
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
        options.AllowAuthorizationCodeFlow().AllowRefreshTokenFlow();
        options.RequireProofKeyForCodeExchange();
        options.SetAuthorizationCodeLifetime(TimeSpan.FromMinutes(2));
        options.SetAccessTokenLifetime(TimeSpan.FromMinutes(5));
        options.SetRefreshTokenLifetime(TimeSpan.FromDays(7));
        // offline_access is off by default (item 4): it is not registered
        // globally and becomes available only to credentialed clients.
        options.RegisterScopes(
            OpenIddictConstants.Scopes.OpenId,
            OpenIddictConstants.Scopes.Profile);
        options.RegisterClaims(
            OpenIddictConstants.Claims.Subject,
            "sid");
        options.DisableAccessTokenEncryption();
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
        app.Logger.LogWarning(
            "Development database uses EnsureCreated: an existing volume is not migrated " +
            "and may silently lag the current model. Delete the development volume after schema changes.");
    }
    db.Database.EnsureCreated();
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
        context.Request.Path.StartsWithSegments("/connect"))
    {
        context.Response.Headers.CacheControl = "no-store";
    }
    await next();
});

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

app.MapGet("/login", () => Results.Content("""
    <!doctype html>
    <html lang="en">
    <head><meta charset="utf-8"><title>Sign in - Auth-Gateway</title></head>
    <body>
      <main>
        <h1>Sign in</h1>
        <p>No sign-in providers are enabled yet.</p>
      </main>
    </body>
    </html>
    """, "text/html; charset=utf-8"));

app.MapMethods("/connect/authorize", ["GET", "POST"], async (HttpContext context) =>
{
    // Preserve the original authorization request so sign-in can resume it.
    var query = context.Request.QueryString.Value;
    if (HttpMethods.IsPost(context.Request.Method) && context.Request.HasFormContentType)
    {
        var form = await context.Request.ReadFormAsync();
        query = "?" + string.Join("&", form.SelectMany(pair =>
            pair.Value.Select(value =>
                $"{Uri.EscapeDataString(pair.Key)}={Uri.EscapeDataString(value ?? string.Empty)}")));
    }
    var returnUrl = "/connect/authorize" + query;
    return Results.Redirect("/login?returnUrl=" + Uri.EscapeDataString(returnUrl));
});
app.MapPost("/connect/token", () => Results.Problem("Token issuance is not available in this slice.", statusCode: StatusCodes.Status501NotImplemented));
app.MapMethods("/connect/userinfo", ["GET", "POST"], () => Results.Problem("Userinfo is not available in this slice.", statusCode: StatusCodes.Status501NotImplemented));
app.MapMethods("/connect/logout", ["GET", "POST"], () => Results.Problem("Logout is not available in this slice.", statusCode: StatusCodes.Status501NotImplemented));

app.Run();

public partial class Program;
