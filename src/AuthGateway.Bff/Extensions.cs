using System.Security.Claims;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace AuthGateway.Bff;

public static class AuthGatewayBffExtensions
{
    internal const string LinkTransactionItem = "authgateway.bff.link-transaction";

    /// <summary>Explicitly registers the consumer provisioning hook.</summary>
    public static IServiceCollection AddLocalIdentityProvisioner<TProvisioner>(
        this IServiceCollection services,
        ServiceLifetime lifetime = ServiceLifetime.Scoped)
        where TProvisioner : class, ILocalIdentityProvisioner
    {
        ArgumentNullException.ThrowIfNull(services);
        services.Add(new ServiceDescriptor(
            typeof(ILocalIdentityProvisioner), typeof(TProvisioner), lifetime));
        return services;
    }

    /// <summary>Explicitly registers the consumer account-linking hook.</summary>
    public static IServiceCollection AddAccountLinkingService<TLinkingService>(
        this IServiceCollection services,
        ServiceLifetime lifetime = ServiceLifetime.Scoped)
        where TLinkingService : class, IAccountLinkingService
    {
        ArgumentNullException.ThrowIfNull(services);
        services.Add(new ServiceDescriptor(
            typeof(IAccountLinkingService), typeof(TLinkingService), lifetime));
        return services;
    }

    /// <summary>
    /// Explicitly registers one consumer class implementing both hooks,
    /// sharing a single instance between them.
    /// </summary>
    public static IServiceCollection AddAuthGatewayBffHooks<THooks>(
        this IServiceCollection services,
        ServiceLifetime lifetime = ServiceLifetime.Scoped)
        where THooks : class, ILocalIdentityProvisioner, IAccountLinkingService
    {
        ArgumentNullException.ThrowIfNull(services);
        services.Add(new ServiceDescriptor(typeof(THooks), typeof(THooks), lifetime));
        services.Add(new ServiceDescriptor(
            typeof(ILocalIdentityProvisioner),
            provider => provider.GetRequiredService<THooks>(),
            lifetime));
        services.Add(new ServiceDescriptor(
            typeof(IAccountLinkingService),
            provider => provider.GetRequiredService<THooks>(),
            lifetime));
        return services;
    }

    /// <summary>
    /// Registers the in-memory session store. Tests/Development only:
    /// startup outside Development fails closed (durable store mandatory).
    /// </summary>
    public static IServiceCollection AddAuthGatewayBffInMemoryStore(
        this IServiceCollection services)
    {
        services.AddSingleton<InMemoryBffSessionStore>();
        services.AddSingleton<IBffSessionStore>(provider =>
            provider.GetRequiredService<InMemoryBffSessionStore>());
        services.AddSingleton<IBffSessionStoreHealthProbe>(provider =>
            provider.GetRequiredService<InMemoryBffSessionStore>());
        services.AddSingleton(new BffStoreMarker(IsDurable: false));
        return services;
    }

    internal static HttpMessageHandler CreateBackchannelHandler(HttpMessageHandler? configuredHandler)
    {
        var handler = configuredHandler ?? new HttpClientHandler();
        switch (handler)
        {
            case HttpClientHandler httpClientHandler:
                httpClientHandler.AllowAutoRedirect = false;
                break;
            case SocketsHttpHandler socketsHttpHandler:
                socketsHttpHandler.AllowAutoRedirect = false;
                break;
        }

        return handler;
    }

    internal sealed record BffStoreMarker(bool IsDurable);

    /// <summary>
    /// Registers the BFF: cookie session with durable ticket custody, OIDC
    /// Authorization Code + PKCE against Auth-Gateway, antiforgery and the
    /// server-side token service. Hooks and a session store must be
    /// registered explicitly (AddLocalIdentityProvisioner /
    /// AddAccountLinkingService / AddAuthGatewayBffHooks, plus the EF
    /// adapter or the in-memory store). Protocol security switches are not
    /// exposed (principle 10D).
    /// </summary>
    public static IServiceCollection AddAuthGatewayBff(
        this WebApplicationBuilder builder,
        AuthGatewayBffOptions options)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(options);

        // The environment is derived from the host, never supplied by the
        // consumer as a flag it could misstate.
        var isDevelopment = builder.Environment.IsDevelopment();
        var services = builder.Services;
        options.Validate(isDevelopment);
        services.AddSingleton(options);
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IAuthGatewayBffTokenService, BffTokenService>();
        services.AddHostedService<BffStartupValidator>();

        var dataProtection = services.AddDataProtection()
            .SetApplicationName($"AuthGateway.Bff.{options.ClientId}");
        if (!string.IsNullOrWhiteSpace(options.DataProtectionKeyRingPath))
        {
            dataProtection.PersistKeysToFileSystem(
                new DirectoryInfo(options.DataProtectionKeyRingPath));
        }

        if (options.DataProtectionKeyEncryptionCertificate is not null)
        {
            dataProtection.ProtectKeysWithCertificate(
                options.DataProtectionKeyEncryptionCertificate);
        }

        var decryptionCertificates = options.DataProtectionKeyDecryptionCertificates
            .Append(options.DataProtectionKeyEncryptionCertificate)
            .Where(certificate => certificate is not null)
            .Cast<X509Certificate2>()
            .DistinctBy(certificate => certificate.Thumbprint, StringComparer.OrdinalIgnoreCase)
            .ToArray();
        if (decryptionCertificates.Length > 0)
        {
            dataProtection.UnprotectKeysWithAnyCertificate(decryptionCertificates);
        }

        services.AddAntiforgery(antiforgery =>
        {
            antiforgery.HeaderName = "X-CSRF-TOKEN";
            antiforgery.Cookie.Name = "authgateway.bff.antiforgery";
            antiforgery.Cookie.HttpOnly = true;
            antiforgery.Cookie.SameSite = SameSiteMode.Strict;
            antiforgery.Cookie.SecurePolicy = isDevelopment
                ? CookieSecurePolicy.SameAsRequest
                : CookieSecurePolicy.Always;
        });

        services
            .AddAuthentication(authentication =>
            {
                authentication.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
                authentication.DefaultChallengeScheme = OpenIdConnectDefaults.AuthenticationScheme;
            })
            .AddCookie(CookieAuthenticationDefaults.AuthenticationScheme, cookie =>
            {
                cookie.Cookie.Name = options.CookieName;
                cookie.Cookie.HttpOnly = true;
                cookie.Cookie.SameSite = SameSiteMode.Lax;
                cookie.Cookie.Path = "/";
                cookie.Cookie.IsEssential = true;
                cookie.Cookie.SecurePolicy = isDevelopment
                    ? CookieSecurePolicy.SameAsRequest
                    : CookieSecurePolicy.Always;
                // Idle/absolute ceilings live in the durable store; the
                // cookie ticket itself does not slide.
                cookie.SlidingExpiration = false;
                cookie.ExpireTimeSpan = options.SessionAbsoluteLifetime;
            })
            .AddOpenIdConnect(OpenIdConnectDefaults.AuthenticationScheme, oidc =>
            {
                oidc.Authority = options.Authority;
                oidc.ClientId = options.ClientId;
                oidc.ClientSecret = options.ClientSecret;
                oidc.ResponseType = "code";
                oidc.ResponseMode = "query";
                oidc.UsePkce = true;
                oidc.SaveTokens = true;
                oidc.GetClaimsFromUserInfoEndpoint = false;
                oidc.CallbackPath = options.CallbackPath;
                oidc.SignedOutCallbackPath = options.SignedOutCallbackPath;
                oidc.RequireHttpsMetadata = !isDevelopment;
                oidc.MapInboundClaims = false;
                oidc.Scope.Clear();
                foreach (var scope in options.Scopes)
                {
                    oidc.Scope.Add(scope);
                }

                oidc.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = options.Authority.TrimEnd('/'),
                    ValidateAudience = true,
                    ValidAudience = options.ClientId,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    NameClaimType = "name",
                    ClockSkew = TimeSpan.FromSeconds(30)
                };
                // A refresh request carries both a one-time refresh token and
                // the confidential-client secret. Never let the default HTTP
                // handler forward that POST body through an automatic redirect.
                var backchannelHandler = CreateBackchannelHandler(options.BackchannelHttpHandler);
                oidc.BackchannelHttpHandler = backchannelHandler;
                oidc.Backchannel = new HttpClient(
                    backchannelHandler, disposeHandler: false);

                oidc.CorrelationCookie.HttpOnly = true;
                oidc.CorrelationCookie.SameSite = SameSiteMode.Lax;
                oidc.NonceCookie.HttpOnly = true;
                oidc.NonceCookie.SameSite = SameSiteMode.Lax;

                oidc.Events.OnRedirectToIdentityProvider = context =>
                {
                    // Linking always re-authenticates the identity being linked.
                    if (context.Properties?.Items.ContainsKey(LinkTransactionItem) == true)
                    {
                        context.ProtocolMessage.Prompt = "login";
                    }

                    return Task.CompletedTask;
                };

                oidc.Events.OnTokenValidated = async context =>
                {
                    var identity = ReadIdentity(context.Principal, options.Authority);
                    if (identity is null)
                    {
                        context.Fail("The validated ID Token lacks a stable subject.");
                        return;
                    }

                    // A linking callback must not provision or replace the
                    // original local session; completion happens in
                    // OnTicketReceived without issuing a new cookie.
                    if (context.Properties?.Items.ContainsKey(LinkTransactionItem) == true)
                    {
                        return;
                    }

                    var provisioner = context.HttpContext.RequestServices
                        .GetRequiredService<ILocalIdentityProvisioner>();
                    var resolution = await provisioner.ResolveOrProvisionAsync(
                        identity, context.HttpContext.RequestAborted);
                    if (!resolution.IsAllowed || string.IsNullOrWhiteSpace(resolution.LocalUserId))
                    {
                        // Denial before ticket/cookie: no local session exists.
                        context.Fail($"Local identity resolution denied: {resolution.Denial}");
                        return;
                    }

                    if (context.Principal?.Identity is ClaimsIdentity claimsIdentity)
                    {
                        claimsIdentity.AddClaim(
                            new Claim(BffTicketStore.LocalUserIdClaim, resolution.LocalUserId));
                    }
                };

                oidc.Events.OnTicketReceived = async context =>
                {
                    if (context.Properties is null ||
                        !context.Properties.Items.TryGetValue(LinkTransactionItem, out var token) ||
                        string.IsNullOrWhiteSpace(token))
                    {
                        return;
                    }

                    // Intercept before cookie sign-in: the original session
                    // cookie in this request stays untouched either way.
                    context.HandleResponse();
                    var store = context.HttpContext.RequestServices
                        .GetRequiredService<IBffSessionStore>();
                    var transaction = await store.ConsumeLinkTransactionAsync(
                        HashToken(token), context.HttpContext.RequestAborted);
                    var identity = ReadIdentity(context.Principal, options.Authority);
                    var current = await context.HttpContext.AuthenticateAsync(
                        CookieAuthenticationDefaults.AuthenticationScheme);
                    var binding = ReadBinding(current.Principal);

                    var outcome = AccountLinkOutcome.UnknownOrReplayedTransaction;
                    if (transaction is not null)
                    {
                        var time = context.HttpContext.RequestServices
                            .GetRequiredService<TimeProvider>();
                        if (transaction.ExpiresAt <= time.GetUtcNow())
                        {
                            outcome = AccountLinkOutcome.ExpiredTransaction;
                        }
                        else if (identity is null || binding is null ||
                                 transaction.LocalUserId != binding.LocalUserId ||
                                 transaction.SessionId != binding.SessionId)
                        {
                            outcome = AccountLinkOutcome.SessionMismatch;
                        }
                        else
                        {
                            var linking = context.HttpContext.RequestServices
                                .GetRequiredService<IAccountLinkingService>();
                            outcome = await linking.CompleteAsync(
                                token, binding, identity, context.HttpContext.RequestAborted);
                        }
                    }

                    context.Response.Redirect(
                        $"{options.RoutePrefix}/link/result?outcome={outcome}");
                };
            });

        // Durable ticket custody: cookie = opaque handle, ticket in store.
        services.AddOptions<CookieAuthenticationOptions>(
                CookieAuthenticationDefaults.AuthenticationScheme)
            .Configure<IBffSessionStore, IDataProtectionProvider, TimeProvider>(
                (cookie, store, dataProtection, time) =>
                    cookie.SessionStore = new BffTicketStore(store, dataProtection, options, time));

        services.AddAuthorization();
        return services;
    }

    /// <summary>
    /// Maps login/session/csrf/logout/link/backchannel-logout endpoints
    /// under the configured route prefix (principle 10B).
    /// </summary>
    public static IEndpointRouteBuilder MapAuthGatewayBffEndpoints(
        this IEndpointRouteBuilder endpoints,
        Action<RouteHandlerBuilder>? configureBackchannelLogout = null)
    {
        var options = endpoints.ServiceProvider.GetRequiredService<AuthGatewayBffOptions>();
        var prefix = options.RoutePrefix.TrimEnd('/');

        endpoints.MapGet($"{prefix}/login", (string? returnUrl) =>
            Results.Challenge(
                new AuthenticationProperties
                {
                    RedirectUri = IsLocalReturnUrl(returnUrl)
                        ? returnUrl!
                        : $"{prefix}/session"
                },
                [OpenIdConnectDefaults.AuthenticationScheme]));

        endpoints.MapGet($"{prefix}/session", (HttpContext context) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            var authenticated = context.User.Identity?.IsAuthenticated == true;
            return Results.Json(new AuthGatewayBffSessionDto(
                authenticated,
                authenticated
                    ? context.User.FindFirst(BffTicketStore.LocalUserIdClaim)?.Value
                    : null));
        });

        endpoints.MapGet($"{prefix}/csrf", (HttpContext context, IAntiforgery antiforgery) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            var tokens = antiforgery.GetAndStoreTokens(context);
            return Results.Json(new { requestToken = tokens.RequestToken });
        }).RequireAuthorization();

        endpoints.MapPost($"{prefix}/logout", async (
            HttpContext context, IAntiforgery antiforgery) =>
        {
            if (!await IsAntiforgeryValidAsync(context, antiforgery))
            {
                return Results.BadRequest();
            }

            // Capture only the validated ID Token hint before removing the
            // durable local session. Cookie removal happens first: if the OP
            // is unavailable or its confirmation flow fails, local logout
            // remains effective and cannot be rolled back.
            var authenticated = await context.AuthenticateAsync(
                CookieAuthenticationDefaults.AuthenticationScheme);
            var idToken = authenticated.Properties?.GetTokenValue("id_token");
            await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);

            var properties = new AuthenticationProperties
            {
                RedirectUri = $"{prefix}/session"
            };
            if (!string.IsNullOrWhiteSpace(idToken))
            {
                properties.StoreTokens(
                [
                    new AuthenticationToken { Name = "id_token", Value = idToken }
                ]);
            }

            // The OIDC handler performs RP-Initiated Logout using the
            // configured SignedOutCallbackPath and registered post-logout
            // redirect. The issuer revokes this client/session's refresh
            // family when the user confirms central sign-out.
            await context.SignOutAsync(
                OpenIdConnectDefaults.AuthenticationScheme, properties);
            return Results.Empty;
        }).RequireAuthorization();

        endpoints.MapPost($"{prefix}/logout/local", async (
            HttpContext context, IAntiforgery antiforgery) =>
        {
            if (!await IsAntiforgeryValidAsync(context, antiforgery))
            {
                return Results.BadRequest();
            }

            await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return Results.NoContent();
        }).RequireAuthorization();

        endpoints.MapPost($"{prefix}/link/start", async (
            HttpContext context,
            IAntiforgery antiforgery,
            IAccountLinkingService linking,
            IBffSessionStore store,
            TimeProvider time) =>
        {
            if (!await IsAntiforgeryValidAsync(context, antiforgery))
            {
                return Results.BadRequest();
            }

            var binding = ReadBinding(context.User);
            if (binding is null)
            {
                return Results.Unauthorized();
            }

            var transaction = await linking.BeginAsync(binding, context.RequestAborted);
            var now = time.GetUtcNow();
            if (transaction.ExpiresAt <= now ||
                transaction.ExpiresAt > now + TimeSpan.FromMinutes(10))
            {
                return Results.BadRequest();
            }

            var token = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
            var expiresAt = transaction.ExpiresAt;
            await store.StoreLinkTransactionAsync(new BffLinkTransactionRecord
            {
                TokenHash = HashToken(token),
                LocalUserId = binding.LocalUserId,
                SessionId = binding.SessionId,
                ExpiresAt = expiresAt
            }, context.RequestAborted);

            var properties = new AuthenticationProperties
            {
                RedirectUri = $"{prefix}/session"
            };
            properties.Items[LinkTransactionItem] = token;
            return Results.Challenge(properties, [OpenIdConnectDefaults.AuthenticationScheme]);
        }).RequireAuthorization();

        endpoints.MapGet($"{prefix}/link/result", (string? outcome) =>
            Results.Json(new { outcome = outcome ?? "unknown" })).RequireAuthorization();

        var backchannelLogout = endpoints
            .MapPost($"{prefix}/backchannel-logout", BackchannelLogout.HandleAsync)
            .AllowAnonymous();
        configureBackchannelLogout?.Invoke(backchannelLogout);

        return endpoints;
    }

    private sealed class BffStartupValidator(
        IServiceProvider services,
        IServiceProviderIsService serviceChecker,
        IWebHostEnvironment environment) : IHostedService
    {
        public Task StartAsync(CancellationToken cancellationToken)
        {
            var marker = services.GetService<BffStoreMarker>();
            if (marker is null)
            {
                throw new InvalidOperationException(
                    "No BFF session store registered. Register the EF Core adapter (AddAuthGatewayBffEntityFrameworkCore) or, for tests/Development, AddAuthGatewayBffInMemoryStore.");
            }

            if (!marker.IsDurable && !environment.IsDevelopment())
            {
                throw new InvalidOperationException(
                    "The in-memory BFF session store is Development/test only; production requires the durable EF Core store.");
            }

            if (!serviceChecker.IsService(typeof(ILocalIdentityProvisioner)))
            {
                throw new InvalidOperationException(
                    "No ILocalIdentityProvisioner registered. Register the consumer hook explicitly.");
            }

            if (!serviceChecker.IsService(typeof(IAccountLinkingService)))
            {
                throw new InvalidOperationException(
                    "No IAccountLinkingService registered. Register the consumer linking hook explicitly.");
            }

            return Task.CompletedTask;
        }

        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    internal static AuthGatewayExternalIdentity? ReadIdentity(
        ClaimsPrincipal? principal, string issuer)
    {
        var subject = principal?.FindFirst("sub")?.Value;
        if (string.IsNullOrWhiteSpace(subject))
        {
            return null;
        }

        return new AuthGatewayExternalIdentity(
            principal?.FindFirst("iss")?.Value ?? issuer.TrimEnd('/'),
            subject,
            principal?.FindFirst("sid")?.Value);
    }

    internal static AccountLinkBinding? ReadBinding(ClaimsPrincipal? principal)
    {
        var localUserId = principal?.FindFirst(BffTicketStore.LocalUserIdClaim)?.Value;
        var sessionId = principal?.FindFirst("sid")?.Value;
        return string.IsNullOrWhiteSpace(localUserId) || string.IsNullOrWhiteSpace(sessionId)
            ? null
            : new AccountLinkBinding(localUserId, sessionId);
    }

    private static async Task<bool> IsAntiforgeryValidAsync(
        HttpContext context, IAntiforgery antiforgery)
    {
        try
        {
            await antiforgery.ValidateRequestAsync(context);
            return true;
        }
        catch (AntiforgeryValidationException)
        {
            return false;
        }
    }

    private static string HashToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    private static bool IsLocalReturnUrl(string? value) =>
        !string.IsNullOrWhiteSpace(value) &&
        value.StartsWith('/', StringComparison.Ordinal) &&
        !value.StartsWith("//", StringComparison.Ordinal) &&
        !value.StartsWith("/\\", StringComparison.Ordinal);
}
