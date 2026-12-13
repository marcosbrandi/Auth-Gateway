using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.IdentityModel.Tokens;

namespace AuthGateway.Bff.Sample;

// Candidate public API surface for the compiled consumer sample (item 10).
// These signatures are NOT frozen: they exist so the owner can approve or
// change the shape after seeing compiled consumer usage. Nothing here is a
// published package, and no hook can disable PKCE, state, nonce, issuer or
// audience validation, the secure cookie, or antiforgery (principle 10D).

/// <summary>
/// A validated external identity. The stable key is (Issuer, Subject).
/// Email is deliberately absent so it can never be used as an account key
/// or linking signal; consumers needing profile data request it separately.
/// </summary>
public sealed record AuthGatewayExternalIdentity(
    string Issuer,
    string Subject,
    string? SessionId);

/// <summary>Closed set of BFF-known local identity denial reasons.</summary>
public enum LocalIdentityDenial
{
    AccessDenied,
    ExplicitLinkRequired
}

/// <summary>
/// Result of resolving/provisioning the consumer-local user for a validated
/// external identity, before any ticket is persisted or cookie is issued.
/// LocalUserId is an opaque consumer-owned string: the BFF does not know or
/// impose the consumer's key type. A denial means no local session exists.
/// </summary>
public sealed record LocalIdentityResolution(
    bool IsAllowed,
    string? LocalUserId,
    LocalIdentityDenial? Denial,
    string? DenialDetail)
{
    public static LocalIdentityResolution Allow(string localUserId) =>
        new(true, localUserId, null, null);

    public static LocalIdentityResolution Deny(
        LocalIdentityDenial denial,
        string? denialDetail = null) =>
        new(false, null, denial, denialDetail);
}

/// <summary>
/// Consumer-owned hook invoked after OIDC validation and before the BFF
/// persists a ticket or issues the session cookie (invariant 10F).
/// </summary>
public interface ILocalIdentityProvisioner
{
    ValueTask<LocalIdentityResolution> ResolveOrProvisionAsync(
        AuthGatewayExternalIdentity identity,
        CancellationToken cancellationToken);
}

/// <summary>
/// The already-authenticated consumer-local user and OP session a linking
/// transaction is bound to. Completion must present the same binding.
/// </summary>
public sealed record AccountLinkBinding(string LocalUserId, string SessionId);

/// <summary>
/// A one-time linking transaction as seen by the consumer: expiry only.
/// The transaction token is internal to the BFF flow (only its hash is
/// stored) and is never exposed on the public candidate surface.
/// </summary>
public sealed record AccountLinkTransaction(DateTimeOffset ExpiresAt)
{
    internal string Token { get; init; } = string.Empty;
}

public enum AccountLinkOutcome
{
    Linked,
    UnknownOrReplayedTransaction,
    ExpiredTransaction,
    SessionMismatch,
    IdentityAlreadyLinked
}

/// <summary>
/// Consumer-owned explicit account linking. A transaction is one-time,
/// expiring, and bound to the current local user/session; completing it
/// preserves the original consumer-local session and issues no new cookie
/// for the newly linked identity (invariant 10F).
/// </summary>
public interface IAccountLinkingService
{
    ValueTask<AccountLinkTransaction> BeginAsync(
        AccountLinkBinding binding,
        CancellationToken cancellationToken);

    ValueTask<AccountLinkOutcome> CompleteAsync(
        string token,
        AccountLinkBinding currentBinding,
        AuthGatewayExternalIdentity identity,
        CancellationToken cancellationToken);
}

/// <summary>
/// Minimal browser session DTO (principle 10B): no tokens, no raw claims,
/// no roles or permissions. Display projection beyond this is consumer-owned.
/// </summary>
public sealed record AuthGatewayBffSessionDto(
    bool Authenticated,
    string? LocalUserId);

/// <summary>
/// Candidate BFF options (principle 10C: fail-closed configuration).
/// The client secret stays server-side only. A credential-provider
/// abstraction (rotation/private_key_jwt) is a recorded evolution; the
/// sample keeps ClientSecret so the hook shape is not blocked on it.
/// </summary>
public sealed class AuthGatewayBffOptions
{
    public string Authority { get; set; } = string.Empty;
    public string ClientId { get; set; } = string.Empty;
    public string ClientSecret { get; set; } = string.Empty;
    public string CallbackPath { get; set; } = "/signin-oidc";
    public string SignedOutCallbackPath { get; set; } = "/signout-callback-oidc";
    public string CookieName { get; set; } = "authgateway-bff.session";

    internal void Validate(bool isDevelopment)
    {
        if (!Uri.TryCreate(Authority, UriKind.Absolute, out var authority) ||
            (authority.Scheme != Uri.UriSchemeHttps && !isDevelopment))
        {
            throw new InvalidOperationException(
                "AuthGatewayBffOptions.Authority must be an absolute HTTPS URI outside Development.");
        }

        if (string.IsNullOrWhiteSpace(ClientId))
        {
            throw new InvalidOperationException("AuthGatewayBffOptions.ClientId is required.");
        }

        if (string.IsNullOrWhiteSpace(ClientSecret))
        {
            throw new InvalidOperationException(
                "AuthGatewayBffOptions.ClientSecret is required; production does not start without a credential.");
        }

        if (!CallbackPath.StartsWith('/') || !SignedOutCallbackPath.StartsWith('/'))
        {
            throw new InvalidOperationException("AuthGatewayBffOptions callback paths must be absolute paths.");
        }
    }
}

public static class AuthGatewayBffCandidateExtensions
{
    internal const string LinkTransactionItem = "authgateway.link-transaction";
    internal const string LocalUserIdClaim = "local_user_id";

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
    /// Candidate registration shape. The consumer supplies its provisioner
    /// and linking service; protocol security switches are not exposed.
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

        // Hooks are registered explicitly via AddLocalIdentityProvisioner,
        // AddAccountLinkingService or AddAuthGatewayBffHooks before this.
        services.AddSingleton(options);
        services.AddAntiforgery(antiforgery =>
        {
            antiforgery.HeaderName = "X-CSRF-TOKEN";
            antiforgery.Cookie.Name = "authgateway-bff.antiforgery";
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
                cookie.SlidingExpiration = true;
                cookie.ExpireTimeSpan = TimeSpan.FromMinutes(30);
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
                oidc.Scope.Add("openid");
                oidc.Scope.Add("profile");
                // Session refresh does not request offline access by
                // default. Offline access is a sensitive scope: only a
                // client credentialed for it on the issuer side may use
                // it, with explicit consent (item 4). It is therefore
                // deliberately absent from the default scope set.

                oidc.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = options.Authority,
                    ValidateAudience = true,
                    ValidAudience = options.ClientId,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ClockSkew = TimeSpan.FromSeconds(30)
                };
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
                        context.Fail("The validated ID Token lacks a stable subject or OP session id.");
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
                        claimsIdentity.AddClaim(new Claim(LocalUserIdClaim, resolution.LocalUserId));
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
                    var identity = ReadIdentity(context.Principal, options.Authority);
                    var current = await context.HttpContext.AuthenticateAsync(
                        CookieAuthenticationDefaults.AuthenticationScheme);
                    var binding = ReadBinding(current.Principal);

                    var outcome = AccountLinkOutcome.SessionMismatch;
                    if (identity is not null && binding is not null)
                    {
                        var linking = context.HttpContext.RequestServices
                            .GetRequiredService<IAccountLinkingService>();
                        outcome = await linking.CompleteAsync(
                            token, binding, identity, context.HttpContext.RequestAborted);
                    }

                    context.Response.Redirect($"/bff/link/result?outcome={outcome}");
                };
            });

        services.AddAuthorization();
        return services;
    }

    /// <summary>Candidate endpoint surface: login/session/csrf/logout/link.</summary>
    public static IEndpointRouteBuilder MapAuthGatewayBffEndpoints(
        this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/bff/login", (string? returnUrl) =>
            Results.Challenge(
                new AuthenticationProperties
                {
                    RedirectUri = IsLocalReturnUrl(returnUrl) ? returnUrl! : "/bff/browser/session"
                },
                [OpenIdConnectDefaults.AuthenticationScheme]));

        endpoints.MapGet("/bff/browser/session", (HttpContext context) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            var authenticated = context.User.Identity?.IsAuthenticated == true;
            return Results.Json(new AuthGatewayBffSessionDto(
                authenticated,
                authenticated ? context.User.FindFirst(LocalUserIdClaim)?.Value : null));
        });

        endpoints.MapGet("/bff/csrf", (HttpContext context, IAntiforgery antiforgery) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            var tokens = antiforgery.GetAndStoreTokens(context);
            return Results.Json(new { requestToken = tokens.RequestToken });
        }).RequireAuthorization();

        endpoints.MapPost("/bff/logout", async (HttpContext context, IAntiforgery antiforgery) =>
        {
            try
            {
                await antiforgery.ValidateRequestAsync(context);
            }
            catch (AntiforgeryValidationException)
            {
                return Results.BadRequest();
            }

            await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return Results.NoContent();
        }).RequireAuthorization();

        endpoints.MapPost("/bff/link/start", async (
            HttpContext context,
            IAntiforgery antiforgery,
            IAccountLinkingService linking) =>
        {
            try
            {
                await antiforgery.ValidateRequestAsync(context);
            }
            catch (AntiforgeryValidationException)
            {
                return Results.BadRequest();
            }

            var binding = ReadBinding(context.User);
            if (binding is null)
            {
                return Results.Unauthorized();
            }

            var transaction = await linking.BeginAsync(binding, context.RequestAborted);
            var properties = new AuthenticationProperties { RedirectUri = "/bff/browser/session" };
            properties.Items[LinkTransactionItem] = transaction.Token;
            return Results.Challenge(properties, [OpenIdConnectDefaults.AuthenticationScheme]);
        }).RequireAuthorization();

        endpoints.MapGet("/bff/link/result", (string? outcome) =>
            Results.Json(new { outcome = outcome ?? "unknown" })).RequireAuthorization();

        return endpoints;
    }

    internal static AuthGatewayExternalIdentity? ReadIdentity(ClaimsPrincipal? principal, string issuer)
    {
        var subject = principal?.FindFirst("sub")?.Value;
        var sessionId = principal?.FindFirst("sid")?.Value;
        if (string.IsNullOrWhiteSpace(subject) || string.IsNullOrWhiteSpace(sessionId))
        {
            return null;
        }

        return new AuthGatewayExternalIdentity(
            principal?.FindFirst("iss")?.Value ?? issuer,
            subject,
            sessionId);
    }

    internal static AccountLinkBinding? ReadBinding(ClaimsPrincipal? principal)
    {
        var localUserId = principal?.FindFirst(LocalUserIdClaim)?.Value;
        var sessionId = principal?.FindFirst("sid")?.Value;
        return string.IsNullOrWhiteSpace(localUserId) || string.IsNullOrWhiteSpace(sessionId)
            ? null
            : new AccountLinkBinding(localUserId, sessionId);
    }

    private static bool IsLocalReturnUrl(string? value) =>
        !string.IsNullOrWhiteSpace(value) &&
        value.StartsWith('/', StringComparison.Ordinal) &&
        !value.StartsWith("//", StringComparison.Ordinal) &&
        !value.StartsWith("/\\", StringComparison.Ordinal);
}
