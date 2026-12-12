using AuthGateway.Poc.Bff;
using AuthGateway.Poc.Bff.Data;
using AuthGateway.Poc.Bff.Endpoints;
using AuthGateway.Poc.Bff.Persistence;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// Development defaults are disposable POC values only; non-development hosts must provide explicit configuration.
var authority = builder.Configuration["Oidc:Authority"]
    ?? (builder.Environment.IsDevelopment()
        ? "https://localhost/"
        : throw new InvalidOperationException("The OIDC authority is required."));
var clientId = builder.Configuration["Oidc:ClientId"]
    ?? (builder.Environment.IsDevelopment()
        ? "rockpedia-bff-poc"
        : throw new InvalidOperationException("The confidential OIDC client ID is required."));
var clientSecret = builder.Configuration["Oidc:ClientSecret"]
    ?? (builder.Environment.IsDevelopment()
        ? "poc-bff-secret"
        : throw new InvalidOperationException("The confidential OIDC client secret is required."));
var backchannelAuthority = builder.Configuration["Oidc:BackchannelAuthority"];
var publicOrigin = builder.Configuration["Oidc:PublicOrigin"];
Uri? publicOriginUri = null;
if (!string.IsNullOrWhiteSpace(publicOrigin))
{
    if (!Uri.TryCreate(publicOrigin, UriKind.Absolute, out publicOriginUri) ||
        (publicOriginUri.Scheme != Uri.UriSchemeHttp && publicOriginUri.Scheme != Uri.UriSchemeHttps) ||
        publicOriginUri.AbsolutePath != "/" ||
        !string.IsNullOrEmpty(publicOriginUri.Query) ||
        !string.IsNullOrEmpty(publicOriginUri.Fragment))
    {
        throw new InvalidOperationException(
            "Oidc:PublicOrigin must be an absolute HTTP(S) origin without a path, query or fragment.");
    }
}
var forceSecureCookies = builder.Configuration.GetValue<bool>("Bff:ForceSecureCookies");
var cookieSecurePolicy = !builder.Environment.IsDevelopment() || forceSecureCookies
    ? CookieSecurePolicy.Always
    : CookieSecurePolicy.SameAsRequest;
var authorizationEndpointOverride = builder.Configuration["Oidc:AuthorizationEndpointOverride"];
if (!string.IsNullOrWhiteSpace(authorizationEndpointOverride) && !builder.Environment.IsDevelopment())
{
    throw new InvalidOperationException(
        "The OIDC authorization endpoint override is restricted to the Development environment.");
}
var sessionConnectionString = builder.Configuration.GetConnectionString("bff-poc")
    ?? Environment.GetEnvironmentVariable("AUTHGATEWAY_BFF_TEST_CONNECTION")
    ?? (builder.Environment.IsDevelopment()
        ? "Host=localhost;Port=5432;Database=authgateway_bff_poc;Username=postgres;Password=postgres"
        : throw new InvalidOperationException("The BFF session database connection string is required."));

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddDbContextFactory<BffSessionDbContext>(options =>
    options.UseNpgsql(sessionConnectionString));
builder.Services.AddDataProtection()
    .SetApplicationName("AuthGateway.Poc.Bff")
    .PersistKeysToDbContext<BffSessionDbContext>();

builder.Services.AddSingleton<BffRefreshCoordinator>();
builder.Services.AddSingleton<BffRefreshService>();
builder.Services.AddSingleton<EfTicketStore>();
builder.Services.AddSingleton<ITicketStore>(services =>
    services.GetRequiredService<EfTicketStore>());

builder.Services
    .AddAuthentication(options =>
    {
        options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = OpenIdConnectDefaults.AuthenticationScheme;
    })
    .AddCookie(CookieAuthenticationDefaults.AuthenticationScheme, options =>
    {
        options.Cookie.Name = "rockpedia-bff.session";
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = cookieSecurePolicy;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.Path = "/";
        options.Cookie.IsEssential = true;
        options.SlidingExpiration = true;
        options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
    })
    .AddOpenIdConnect(OpenIdConnectDefaults.AuthenticationScheme, options =>
    {
        options.Authority = authority;
        options.ClientId = clientId;
        options.ClientSecret = clientSecret;
        options.ResponseType = "code";
        options.ResponseMode = "query";
        options.UsePkce = true;
        options.SaveTokens = true;
        options.GetClaimsFromUserInfoEndpoint = false;
        options.CallbackPath = "/signin-oidc";
        options.SignedOutCallbackPath = "/signout-callback-oidc";
        options.RequireHttpsMetadata = !builder.Environment.IsDevelopment();
        options.MapInboundClaims = false;
        options.Scope.Clear();
        options.Scope.Add("openid");
        options.Scope.Add("profile");
        if (builder.Configuration.GetValue<bool>("Oidc:EnableRefreshTokens"))
        {
            options.Scope.Add("offline_access");
        }
        options.BackchannelTimeout = TimeSpan.FromSeconds(30);
        if (!string.IsNullOrWhiteSpace(backchannelAuthority))
        {
            if (!builder.Environment.IsDevelopment())
            {
                throw new InvalidOperationException(
                    "The OIDC backchannel authority rewrite is restricted to the Development environment.");
            }

            options.Backchannel = new HttpClient(
                new IssuerAuthorityRewriteHandler(authority, backchannelAuthority)
                {
                    InnerHandler = new SocketsHttpHandler()
                },
                disposeHandler: true)
            {
                Timeout = TimeSpan.FromSeconds(30)
            };
        }

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = authority,
            ValidateAudience = true,
            ValidAudience = clientId,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ClockSkew = TimeSpan.FromSeconds(30)
        };
        options.CorrelationCookie.HttpOnly = true;
        options.CorrelationCookie.SameSite = SameSiteMode.Lax;
        options.CorrelationCookie.SecurePolicy = cookieSecurePolicy;
        options.NonceCookie.HttpOnly = true;
        options.NonceCookie.SameSite = SameSiteMode.Lax;
        options.NonceCookie.SecurePolicy = cookieSecurePolicy;
        options.Events.OnRedirectToIdentityProvider = context =>
        {
            if (!string.IsNullOrWhiteSpace(authorizationEndpointOverride))
            {
                context.ProtocolMessage.IssuerAddress = authorizationEndpointOverride;
            }

            if (publicOriginUri is not null)
            {
                context.ProtocolMessage.RedirectUri =
                    new Uri(publicOriginUri, options.CallbackPath.ToUriComponent()).AbsoluteUri;
            }

            return Task.CompletedTask;
        };
        options.Events.OnRedirectToIdentityProviderForSignOut = context =>
        {
            if (publicOriginUri is not null)
            {
                context.ProtocolMessage.PostLogoutRedirectUri =
                    new Uri(publicOriginUri, options.SignedOutCallbackPath.ToUriComponent()).AbsoluteUri;
            }

            return Task.CompletedTask;
        };
        options.Events.OnTokenValidated = context =>
        {
            if (string.IsNullOrWhiteSpace(context.Principal?.FindFirst("sub")?.Value))
            {
                context.Fail("The validated ID Token does not contain a stable subject.");
            }
            else if (string.IsNullOrWhiteSpace(context.Principal.FindFirst("sid")?.Value))
            {
                context.Fail("The validated ID Token does not contain the OP session identifier required by this BCL POC.");
            }

            return Task.CompletedTask;
        };
    });

builder.Services.AddOptions<CookieAuthenticationOptions>(
        CookieAuthenticationDefaults.AuthenticationScheme)
    .Configure<ITicketStore>((options, ticketStore) =>
    {
        options.SessionStore = ticketStore;
    });

builder.Services.AddAuthorization();
builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "X-CSRF-TOKEN";
    options.Cookie.Name = "rockpedia-bff.antiforgery";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Strict;
    // The local browser POC runs on HTTP localhost. ASP.NET Core rejects
    // SecurePolicy.Always for antiforgery cookies on non-HTTPS requests,
    // even though Chromium treats localhost as a secure context.
    // Production always uses Secure; the session/authentication cookie
    // keeps the stricter cookieSecurePolicy above.
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
        ? CookieSecurePolicy.SameAsRequest
        : CookieSecurePolicy.Always;
});

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var databaseFactory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<BffSessionDbContext>>();
    await using var database = await databaseFactory.CreateDbContextAsync();
    await database.Database.EnsureCreatedAsync();
}

// Baseline browser hardening for every BFF response. HSTS is production-only;
// the local POC intentionally runs on HTTP localhost.
if (!builder.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.Use(async (context, next) =>
{
    context.Response.Headers.XContentTypeOptions = "nosniff";
    context.Response.Headers.XFrameOptions = "DENY";
    context.Response.Headers["Referrer-Policy"] = "no-referrer";
    context.Response.Headers.ContentSecurityPolicy = "frame-ancestors 'none'";
    await next();
});

app.UseBlazorFrameworkFiles();
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health/live", () => Results.Ok(new { status = "Healthy" }));
app.MapPocBffEndpoints();
app.MapPocBackchannelLogoutEndpoint();
app.MapBffRefreshEndpoints();
app.MapFallbackToFile("index.html");

app.Run();

public partial class BffProgram { }
