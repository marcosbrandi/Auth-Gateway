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

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("authgateway-poc")
    ?? throw new InvalidOperationException(
        "The Aspire authgateway-poc PostgreSQL connection string is required.");

var issuer = builder.Configuration["OpenIddict:Issuer"]
    ?? "http://localhost:7001/";
var refreshResponseDelayMilliseconds =
    builder.Configuration.GetValue<int>("Poc:RefreshResponseDelayMilliseconds");

if (refreshResponseDelayMilliseconds < 0 ||
    (refreshResponseDelayMilliseconds > 0 && !builder.Environment.IsDevelopment()))
{
    throw new InvalidOperationException(
        "Refresh response fault injection is restricted to a non-negative Development-only delay.");
}

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<PocRefreshResponseDelayState>();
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

        options.AddDevelopmentEncryptionCertificate()
            .AddDevelopmentSigningCertificate();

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

// Smoke-only fault injection: OpenIddict processes and rotates the refresh token,
// but its successful HTTP response is held back before it reaches the BFF. This
// creates the ambiguous outcome needed to exercise BFF process-kill recovery.
if (refreshResponseDelayMilliseconds > 0)
{
    app.Use(async (context, next) =>
    {
        if (!HttpMethods.IsPost(context.Request.Method) ||
            !string.Equals(context.Request.Path, "/connect/token", StringComparison.Ordinal))
        {
            await next();
            return;
        }

        context.Request.EnableBuffering();
        var form = await context.Request.ReadFormAsync(context.RequestAborted);
        context.Request.Body.Position = 0;
        if (!string.Equals(form["grant_type"], "refresh_token", StringComparison.Ordinal))
        {
            await next();
            return;
        }

        var originalBody = context.Response.Body;
        await using var responseBuffer = new MemoryStream();
        context.Response.Body = responseBuffer;
        try
        {
            await next();

            if (context.Response.StatusCode is >= 200 and < 300)
            {
                var state = context.RequestServices.GetRequiredService<PocRefreshResponseDelayState>();
                state.MarkResponsePending();
                try
                {
                    // Ignore RequestAborted during the delay: the issuer has already
                    // rotated the token and must retain that state after BFF termination.
                    await Task.Delay(
                        TimeSpan.FromMilliseconds(refreshResponseDelayMilliseconds),
                        CancellationToken.None);
                }
                finally
                {
                    state.MarkResponseCompleted();
                }
            }

            responseBuffer.Position = 0;
            try
            {
                await responseBuffer.CopyToAsync(originalBody, context.RequestAborted);
            }
            catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
            {
                // Expected when the BFF is killed while the issuer holds the response.
            }
            catch (IOException) when (context.RequestAborted.IsCancellationRequested)
            {
                // The client socket may already be gone after the simulated process crash.
            }
        }
        finally
        {
            context.Response.Body = originalBody;
        }
    });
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
                new Uri("https://rockpedia-bff.local/signin-oidc"),
                new Uri("http://localhost:7002/signin-oidc")
            },
            PostLogoutRedirectUris =
            {
                new Uri("https://rockpedia-bff.local/signout-callback-oidc"),
                new Uri("http://localhost:7002/signout-callback-oidc")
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

if (refreshResponseDelayMilliseconds > 0)
{
    app.MapGet("/test/refresh-response-state", (PocRefreshResponseDelayState state) =>
        Results.Json(new
        {
            refreshResponses = state.RefreshResponses,
            pendingResponses = state.PendingResponses
        }));
}

app.Run();

public partial class ApiProgram { }
