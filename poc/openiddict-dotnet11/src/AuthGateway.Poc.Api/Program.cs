using AuthGateway.Poc.Api.Data;
using Microsoft.AspNetCore.Authentication;
using AuthGateway.Poc.Api.Endpoints;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using OpenIddict.Abstractions;
using AuthGateway.Poc.Api.Persistence;
using OpenIddict.Server;
using OpenIddict.Server.AspNetCore;
using static OpenIddict.Abstractions.OpenIddictConstants;
using System.Security.Cryptography.X509Certificates;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// The POC issuer seeds disposable clients, a hard-coded test login and
// development certificates. Refuse to start outside Development so the POC
// image can never be exposed as a functional identity provider by accident.
if (!builder.Environment.IsDevelopment())
{
    throw new InvalidOperationException(
        "The Auth-Gateway POC issuer is restricted to the Development environment.");
}

var connectionString = builder.Configuration.GetConnectionString("authgateway-poc")
    ?? throw new InvalidOperationException(
        "The Aspire authgateway-poc PostgreSQL connection string is required.");

var issuer = builder.Configuration["OpenIddict:Issuer"]
    ?? "http://localhost:7001/";
var refreshResponseDelayMilliseconds =
    builder.Configuration.GetValue<int>("Poc:RefreshResponseDelayMilliseconds");
var backchannelLogoutAckDelayMilliseconds =
    builder.Configuration.GetValue<int>("BackchannelLogout:AckDelayMilliseconds");
var backchannelLogoutDispatchDelayMilliseconds =
    builder.Configuration.GetValue<int>("BackchannelLogout:DispatchDelayMilliseconds");
var signingCertificatePath = builder.Configuration["Poc:SigningCertificatePath"];
var encryptionCertificatePath = builder.Configuration["Poc:EncryptionCertificatePath"];
if (string.IsNullOrWhiteSpace(signingCertificatePath) != string.IsNullOrWhiteSpace(encryptionCertificatePath) ||
    ((!string.IsNullOrWhiteSpace(signingCertificatePath) || !string.IsNullOrWhiteSpace(encryptionCertificatePath)) &&
     !builder.Environment.IsDevelopment()))
{
    throw new InvalidOperationException(
        "Shared issuer signing/encryption certificates are supported only as a complete Development-only pair.");
}

if (refreshResponseDelayMilliseconds < 0 ||
    (refreshResponseDelayMilliseconds > 0 && !builder.Environment.IsDevelopment()) ||
    backchannelLogoutAckDelayMilliseconds < 0 ||
    (backchannelLogoutAckDelayMilliseconds > 0 && !builder.Environment.IsDevelopment()) ||
    backchannelLogoutDispatchDelayMilliseconds < 0 ||
    (backchannelLogoutDispatchDelayMilliseconds > 0 && !builder.Environment.IsDevelopment()))
{
    throw new InvalidOperationException(
        "POC fault injection is restricted to non-negative Development-only delays.");
}

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<PocRefreshResponseDelayState>();
builder.Services.AddSingleton<PocBackchannelLogoutAckState>();
builder.Services.AddSingleton<PocBackchannelLogoutDispatchState>();
builder.Services.AddSingleton<PocLogoutTokenFactory>();
builder.Services.AddHttpClient("backchannel-logout", client =>
    client.Timeout = TimeSpan.FromSeconds(10))
    .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
    {
        AllowAutoRedirect = false
    });
if (builder.Configuration.GetValue<bool>("BackchannelLogout:DispatchEnabled"))
{
    builder.Services.AddHostedService<PocBackchannelLogoutDispatcher>();
}

builder.Services.AddDbContext<PocDbContext>(options =>
{
    options.UseNpgsql(connectionString);
    options.UseOpenIddict();
});
builder.Services.AddDataProtection()
    .PersistKeysToDbContext<PocDbContext>()
    .SetApplicationName("AuthGateway.Poc.Issuer");

builder.Services.AddOpenIddict()
    .AddCore(options =>
    {
        options.UseEntityFrameworkCore()
            .UseDbContext<PocDbContext>();
    })
    .AddServer(options =>
    {
        options.SetIssuer(new Uri(issuer))
            .SetAuthorizationEndpointUris("/connect/authorize")
            .SetTokenEndpointUris("/connect/token")
            .SetEndSessionEndpointUris("/connect/logout");

        // The POC has a registered BFF logout endpoint and implements session-scoped
        // Logout Tokens. Publish the standard OIDC discovery capability metadata.
        options.AddEventHandler<OpenIddictServerEvents.HandleConfigurationRequestContext>(builder =>
            builder.UseInlineHandler(context =>
            {
                context.Metadata["backchannel_logout_supported"] = true;
                context.Metadata["backchannel_logout_session_supported"] = true;
                return default;
            }));

        options.AllowAuthorizationCodeFlow()
            .AllowRefreshTokenFlow()
            .RequireProofKeyForCodeExchange();

        // The POC explicitly exercises single-use refresh-token rotation.
        // A zero reuse leeway matches the proposed issuer policy.
        options.SetRefreshTokenReuseLeeway(TimeSpan.Zero);
        options.RegisterScopes(Scopes.Profile, Scopes.OfflineAccess);
        options.SetAuthorizationCodeLifetime(TimeSpan.FromMinutes(2));
        options.SetAccessTokenLifetime(TimeSpan.FromMinutes(5));

        if (!string.IsNullOrWhiteSpace(signingCertificatePath) &&
            !string.IsNullOrWhiteSpace(encryptionCertificatePath))
        {
            options.AddEncryptionCertificate(X509CertificateLoader.LoadPkcs12FromFile(
                    encryptionCertificatePath,
                    password: null,
                    keyStorageFlags: X509KeyStorageFlags.EphemeralKeySet))
                .AddSigningCertificate(X509CertificateLoader.LoadPkcs12FromFile(
                    signingCertificatePath,
                    password: null,
                    keyStorageFlags: X509KeyStorageFlags.EphemeralKeySet));
        }
        else
        {
            options.AddDevelopmentEncryptionCertificate()
                .AddDevelopmentSigningCertificate();
        }

        var aspNetCore = options.UseAspNetCore()
            .EnableAuthorizationEndpointPassthrough()
            .EnableEndSessionEndpointPassthrough();

        // HTTP is permitted only for this isolated local protocol spike.
        // Production must use HTTPS and must not disable this requirement.
        if (builder.Environment.IsDevelopment())
        {
            aspNetCore.DisableTransportSecurityRequirement();
        }
    });

builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "authgateway-poc.session";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
            ? CookieSecurePolicy.SameAsRequest
            : CookieSecurePolicy.Always;
        options.LoginPath = "/test/login";
        options.ReturnUrlParameter = "returnUrl";
        options.SlidingExpiration = false;
        options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
        options.Events.OnValidatePrincipal = async context =>
        {
            var sessionId = context.Principal?.FindFirst("sid")?.Value;
            if (string.IsNullOrWhiteSpace(sessionId))
            {
                context.RejectPrincipal();
                await context.HttpContext.SignOutAsync(
                    CookieAuthenticationDefaults.AuthenticationScheme);
                return;
            }

            var database = context.HttpContext.RequestServices
                .GetRequiredService<PocDbContext>();
            var session = await database.OpSessions
                .AsNoTracking()
                .SingleOrDefaultAsync(item => item.SessionId == sessionId);

            if (session is null || session.RevokedAt is not null)
            {
                context.RejectPrincipal();
                await context.HttpContext.SignOutAsync(
                    CookieAuthenticationDefaults.AuthenticationScheme);
            }
        };
    });

builder.Services.AddAuthorization();
builder.Services.AddAntiforgery(options =>
{
    options.FormFieldName = "__RequestVerificationToken";
    options.Cookie.Name = "authgateway-poc.antiforgery";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
        ? CookieSecurePolicy.SameAsRequest
        : CookieSecurePolicy.Always;
});

var app = builder.Build();

// Smoke-only fault injection: hold the successful issuer response after refresh-token rotation.
if (refreshResponseDelayMilliseconds > 0)
{
    app.UsePocRefreshResponseDelay(TimeSpan.FromMilliseconds(refreshResponseDelayMilliseconds));
}

app.UseAuthentication();
app.UseAuthorization();

await using (var scope = app.Services.CreateAsyncScope())
{
    var database = scope.ServiceProvider.GetRequiredService<PocDbContext>();
    await database.Database.EnsureCreatedAsync();

    var applications = scope.ServiceProvider.GetRequiredService<IOpenIddictApplicationManager>();
    if (await applications.FindByClientIdAsync("rockpedia-poc") is null)
    {
        await applications.CreateAsync(new OpenIddictApplicationDescriptor
        {
            ClientId = "rockpedia-poc",
            ClientType = ClientTypes.Public,
            ConsentType = ConsentTypes.Implicit,
            DisplayName = "Rockpedia POC",
            RedirectUris =
            {
                new Uri("http://localhost:7002/signin-oidc")
            },
            Permissions =
            {
                Permissions.Endpoints.Authorization,
                Permissions.Endpoints.Token,
                Permissions.Endpoints.EndSession,
                Permissions.GrantTypes.AuthorizationCode,
                Permissions.ResponseTypes.Code,
                Permissions.Scopes.Profile
            },
            Requirements =
            {
                Requirements.Features.ProofKeyForCodeExchange
            }
        });
    }

    if (await applications.FindByClientIdAsync("rockpedia-bff-poc") is null)
    {
        await applications.CreateAsync(new OpenIddictApplicationDescriptor
        {
            ClientId = "rockpedia-bff-poc",
            ClientSecret = "poc-bff-secret",
            ClientType = ClientTypes.Confidential,
            ConsentType = ConsentTypes.Implicit,
            DisplayName = "Rockpedia BFF POC",
            RedirectUris =
            {
                new Uri("https://localhost:7002/signin-oidc"),
                new Uri("http://localhost:7002/signin-oidc"),
                new Uri("http://localhost:7004/signin-oidc"),
                new Uri("http://localhost:7006/signin-oidc")
            },
            PostLogoutRedirectUris =
            {
                new Uri("https://localhost:7002/signout-callback-oidc"),
                new Uri("http://localhost:7002/signout-callback-oidc"),
                new Uri("http://localhost:7006/signout-callback-oidc")
            },
            Permissions =
            {
                Permissions.Endpoints.Authorization,
                Permissions.Endpoints.Token,
                Permissions.Endpoints.EndSession,
                Permissions.GrantTypes.AuthorizationCode,
                Permissions.GrantTypes.RefreshToken,
                Permissions.ResponseTypes.Code,
                Permissions.Scopes.Profile
            },
            Requirements =
            {
                Requirements.Features.ProofKeyForCodeExchange
            }
        });
    }
}

app.MapPocHealthEndpoints();
app.MapPocAuthorizationEndpoints();
if (builder.Environment.IsDevelopment())
{
    app.MapPocSessionDiagnostics();
}

if (refreshResponseDelayMilliseconds > 0)
{
    app.MapPocRefreshResponseDiagnostics();
}

if (backchannelLogoutAckDelayMilliseconds > 0)
{
    app.MapPocBackchannelLogoutDiagnostics();
}

app.Run();

public partial class ApiProgram { }
