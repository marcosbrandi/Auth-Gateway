using System.Security.Cryptography.X509Certificates;
using AuthGateway.Infrastructure;
using AuthGateway.Issuer;
using Microsoft.EntityFrameworkCore;
using OpenIddict.Abstractions;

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
        options.RegisterScopes(
            OpenIddictConstants.Scopes.OpenId,
            OpenIddictConstants.Scopes.Profile,
            OpenIddictConstants.Scopes.OfflineAccess);
        options.RegisterClaims(
            OpenIddictConstants.Claims.Subject,
            OpenIddictConstants.Claims.SessionId);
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

var app = builder.Build();

if (isDevelopment)
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AuthGatewayDbContext>();
    db.Database.EnsureCreated();
}

app.Use(async (context, next) =>
{
    context.Response.Headers.XContentTypeOptions = "nosniff";
    context.Response.Headers.XFrameOptions = "DENY";
    context.Response.Headers.CacheControl = "no-store";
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

app.MapMethods("/connect/authorize", ["GET", "POST"], () => Results.Redirect("/login"));
app.MapPost("/connect/token", () => Results.Problem("Token issuance is not available in this slice.", statusCode: StatusCodes.Status501NotImplemented));
app.MapMethods("/connect/userinfo", ["GET", "POST"], () => Results.Problem("Userinfo is not available in this slice.", statusCode: StatusCodes.Status501NotImplemented));
app.MapMethods("/connect/logout", ["GET", "POST"], () => Results.Problem("Logout is not available in this slice.", statusCode: StatusCodes.Status501NotImplemented));

app.Run();

public partial class Program;
