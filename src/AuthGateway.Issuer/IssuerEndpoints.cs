using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using AuthGateway.Domain;
using AuthGateway.Infrastructure;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using OpenIddict.Abstractions;
using OpenIddict.Server.AspNetCore;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace AuthGateway.Issuer;

/// <summary>
/// Token issuance slice: hosted sign-in (Development account until real
/// providers land), authorize with central session + single grant + consent
/// for sensitive scopes, token (code + refresh rotation), userinfo and
/// RP-initiated logout with confirmation. Decisions: items 4, 5, 8, 9, 11.
/// </summary>
public static class IssuerEndpoints
{
    private static readonly string[] SensitiveScopes = [Scopes.OfflineAccess];

    public static void MapIssuerEndpoints(
        this WebApplication app, IssuerOptions options, bool isDevelopment)
    {
        app.MapGet("/login", (HttpContext context, string? returnUrl) =>
            HtmlPages.SignIn(context, SafeReturnUrl(returnUrl),
                isDevelopment && options.DevelopmentAccountConfigured));

        app.MapPost("/login", async (HttpContext context, AuthGatewayDbContext db,
            IAntiforgery antiforgery, CancellationToken cancellationToken) =>
        {
            if (!isDevelopment || !options.DevelopmentAccountConfigured)
            {
                return Results.NotFound();
            }
            if (!await IsAntiforgeryValidAsync(context, antiforgery))
            {
                return Results.BadRequest();
            }
            var form = await context.Request.ReadFormAsync(cancellationToken);
            var returnUrl = SafeReturnUrl(form["returnUrl"].FirstOrDefault());
            var username = form["username"].FirstOrDefault() ?? string.Empty;
            var password = form["password"].FirstOrDefault() ?? string.Empty;
            var expectedUsername = string.IsNullOrWhiteSpace(options.DevelopmentAccountUsername)
                ? "developer"
                : options.DevelopmentAccountUsername;
            var usernameOk = CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(username), Encoding.UTF8.GetBytes(expectedUsername));
            var passwordOk = CryptographicOperations.FixedTimeEquals(
                SHA256.HashData(Encoding.UTF8.GetBytes(password)),
                SHA256.HashData(Encoding.UTF8.GetBytes(options.DevelopmentAccountPassword!)));
            if (!usernameOk || !passwordOk)
            {
                return HtmlPages.SignIn(context, returnUrl, true, "Invalid username or password.");
            }

            var subject = $"development:{expectedUsername}";
            var account = await db.Accounts.SingleOrDefaultAsync(a => a.Subject == subject, cancellationToken);
            if (account is null)
            {
                account = new Account { Subject = subject, Status = AccountStatus.Active };
                db.Accounts.Add(account);
                await db.SaveChangesAsync(cancellationToken);
            }
            if (account.Status != AccountStatus.Active)
            {
                return HtmlPages.SignIn(context, returnUrl, true, "This account is not active.");
            }
            var (_, session, sessionId) = await CentralSession.CreateAsync(db, account, cancellationToken);
            await context.SignInAsync(
                CentralSession.Scheme,
                CentralSession.PrincipalFor(account, session, sessionId, expectedUsername),
                CentralSession.PropertiesFor(session));
            return Results.Redirect(returnUrl);
        });

        app.MapMethods("/connect/authorize", ["GET", "POST"], AuthorizeAsync);
        app.MapGet("/consent", ConsentPageAsync);
        app.MapPost("/consent", ConsentDecisionAsync);
        app.MapPost("/connect/token", TokenAsync);
        app.MapMethods("/connect/userinfo", ["GET", "POST"], UserInfoAsync);
        app.MapGet("/connect/logout", (HttpContext context) =>
        {
            var request = context.GetOpenIddictServerRequest();
            // A GET never signs anyone out (logout CSRF, item 4): it only
            // renders the confirmation form.
            return HtmlPages.SignOutConfirmation(context,
                request?.ClientId, request?.PostLogoutRedirectUri, request?.State, request?.IdTokenHint);
        });
        app.MapPost("/connect/logout", LogoutAsync);
    }

    private static async Task<IResult> AuthorizeAsync(
        HttpContext context, AuthGatewayDbContext db, CancellationToken cancellationToken)
    {
        var request = context.GetOpenIddictServerRequest()
            ?? throw new InvalidOperationException("The OpenID Connect request cannot be retrieved.");
        var scopes = request.GetScopes().ToArray();

        var client = await db.OidcClients.AsNoTracking()
            .SingleOrDefaultAsync(c => c.ClientId == request.ClientId, cancellationToken);
        if (client is null || client.Status != OidcClientStatus.Active)
        {
            return AuthorizeError(request, Errors.AccessDenied, "The client is not active.");
        }
        if (scopes.Contains(Scopes.OfflineAccess) && !client.OfflineAccessCredentialed)
        {
            // offline_access is off by default and only for a credentialed
            // client (item 4), enforced here regardless of registration.
            return AuthorizeError(request, Errors.InvalidScope,
                "offline_access is not available for this client.");
        }

        var resolved = await CentralSession.ResolveAsync(context, db, cancellationToken);
        var prompt = request.Prompt?.Split(' ', StringSplitOptions.RemoveEmptyEntries) ?? [];
        if (resolved is null || prompt.Contains("login"))
        {
            if (prompt.Contains("none"))
            {
                return AuthorizeError(request, Errors.LoginRequired, "Sign-in is required.");
            }
            var returnUrl = await CurrentAuthorizeUrlAsync(context, stripPromptLogin: prompt.Contains("login"));
            return Results.Redirect("/login?returnUrl=" + Uri.EscapeDataString(returnUrl));
        }
        var (account, session, sessionId) = resolved.Value;

        // Per-client access (item 6): a client with assignments is closed;
        // an account without an active assignment gains nothing by signing in.
        var hasAssignments = await db.ClientAssignments.AnyAsync(
            a => a.OidcClientId == client.Id, cancellationToken);
        if (hasAssignments && !await db.ClientAssignments.AnyAsync(
                a => a.OidcClientId == client.Id && a.AccountId == account.Id &&
                     a.Status == AssignmentStatus.Active, cancellationToken))
        {
            return AuthorizeError(request, Errors.AccessDenied,
                "This account does not have access to this client.");
        }

        var sensitive = scopes.Intersect(SensitiveScopes).ToArray();
        if (sensitive.Length > 0 && !await HasConsentAsync(db, account.Id, client.Id, sensitive, cancellationToken))
        {
            var returnUrl = await CurrentAuthorizeUrlAsync(context, stripPromptLogin: false);
            return Results.Redirect("/consent?returnUrl=" + Uri.EscapeDataString(returnUrl));
        }

        var grant = await EnsureGrantAsync(db, account.Id, client.Id, scopes, cancellationToken);
        if (grant is null)
        {
            return AuthorizeError(request, Errors.AccessDenied, "The grant for this client was revoked.");
        }

        var displayName = context.User.FindFirstValue(Claims.Name) ?? account.Subject;
        var principal = TokenPrincipal(account, session, sessionId, displayName, scopes, client.ClientId);
        return Results.SignIn(principal, authenticationScheme: OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
    }

    private static async Task<IResult> ConsentPageAsync(
        HttpContext context, AuthGatewayDbContext db, string? returnUrl, CancellationToken cancellationToken)
    {
        var safe = SafeReturnUrl(returnUrl);
        var resolved = await CentralSession.ResolveAsync(context, db, cancellationToken);
        if (resolved is null)
        {
            return Results.Redirect("/login?returnUrl=" + Uri.EscapeDataString(safe));
        }
        var (clientId, scopes) = ParseAuthorizeUrl(safe);
        var client = await db.OidcClients.AsNoTracking()
            .SingleOrDefaultAsync(c => c.ClientId == clientId, cancellationToken);
        if (client is null)
        {
            return Results.BadRequest();
        }
        var sensitive = scopes.Intersect(SensitiveScopes).ToArray();
        return HtmlPages.Consent(context, client.DisplayName, sensitive, safe);
    }

    private static async Task<IResult> ConsentDecisionAsync(
        HttpContext context, AuthGatewayDbContext db, IAntiforgery antiforgery,
        CancellationToken cancellationToken)
    {
        if (!await IsAntiforgeryValidAsync(context, antiforgery))
        {
            return Results.BadRequest();
        }
        var form = await context.Request.ReadFormAsync(cancellationToken);
        var returnUrl = SafeReturnUrl(form["returnUrl"].FirstOrDefault());
        var resolved = await CentralSession.ResolveAsync(context, db, cancellationToken);
        if (resolved is null)
        {
            return Results.Redirect("/login?returnUrl=" + Uri.EscapeDataString(returnUrl));
        }
        var (account, _, _) = resolved.Value;
        var (clientId, scopes) = ParseAuthorizeUrl(returnUrl);
        var client = await db.OidcClients.SingleOrDefaultAsync(c => c.ClientId == clientId, cancellationToken);
        if (client is null)
        {
            return Results.BadRequest();
        }
        var sensitive = scopes.Intersect(SensitiveScopes).ToArray();
        var approved = form["decision"].FirstOrDefault() == "approve";
        var now = DateTimeOffset.UtcNow;
        var consent = await db.UserConsents.SingleOrDefaultAsync(
            c => c.AccountId == account.Id && c.OidcClientId == client.Id, cancellationToken);
        if (consent is null)
        {
            consent = new UserConsent
            {
                AccountId = account.Id,
                OidcClientId = client.Id,
                ScopeSet = string.Empty
            };
            db.UserConsents.Add(consent);
        }
        if (approved)
        {
            var granted = consent.ScopeSet.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Union(sensitive).OrderBy(s => s, StringComparer.Ordinal);
            consent.ScopeSet = string.Join(' ', granted);
            consent.Status = ConsentStatus.Granted;
            consent.GrantedAt = now;
            consent.RevokedAt = null;
        }
        else
        {
            consent.Status = ConsentStatus.Refused;
        }
        await db.SaveChangesAsync(cancellationToken);
        db.UserConsentEvents.Add(new UserConsentEvent
        {
            UserConsentId = consent.Id,
            EventType = approved ? "granted" : "refused",
            Actor = account.Subject
        });
        await db.SaveChangesAsync(cancellationToken);

        if (!approved)
        {
            var query = ParseQuery(returnUrl);
            var redirectUri = query.GetValueOrDefault("redirect_uri");
            if (!string.IsNullOrEmpty(redirectUri) &&
                await db.ClientRedirectUris.AnyAsync(
                    r => r.OidcClientId == client.Id && r.Kind == "redirect" && r.ExactUri == redirectUri,
                    cancellationToken))
            {
                var separator = redirectUri.Contains('?') ? '&' : '?';
                var state = query.GetValueOrDefault("state");
                return Results.Redirect(
                    $"{redirectUri}{separator}error={Errors.AccessDenied}" +
                    (string.IsNullOrEmpty(state) ? string.Empty : $"&state={Uri.EscapeDataString(state)}"));
            }
            return Results.BadRequest();
        }
        return Results.Redirect(returnUrl);
    }

    private static async Task<IResult> TokenAsync(
        HttpContext context, AuthGatewayDbContext db, CancellationToken cancellationToken)
    {
        var request = context.GetOpenIddictServerRequest()
            ?? throw new InvalidOperationException("The OpenID Connect request cannot be retrieved.");
        var result = await context.AuthenticateAsync(OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
        if (!result.Succeeded || result.Principal is null)
        {
            return TokenError(Errors.InvalidGrant, "The token is invalid or expired.");
        }
        var principal = result.Principal;
        var subject = principal.FindFirstValue(Claims.Subject);
        var scopes = principal.GetScopes().ToArray();

        var client = await db.OidcClients.AsNoTracking()
            .SingleOrDefaultAsync(c => c.ClientId == request.ClientId, cancellationToken);
        var account = subject is null
            ? null
            : await db.Accounts.AsNoTracking().SingleOrDefaultAsync(a => a.Subject == subject, cancellationToken);
        if (client is null || client.Status != OidcClientStatus.Active ||
            account is null || account.Status != AccountStatus.Active)
        {
            return TokenError(Errors.InvalidGrant, "The client or account is not active.");
        }
        if (scopes.Contains(Scopes.OfflineAccess) && !client.OfflineAccessCredentialed)
        {
            return TokenError(Errors.InvalidScope, "offline_access is not available for this client.");
        }
        var grant = await db.ClientGrants.AsNoTracking().SingleOrDefaultAsync(
            g => g.AccountId == account.Id && g.OidcClientId == client.Id, cancellationToken);
        if (grant is null || grant.State != GrantState.Active)
        {
            return TokenError(Errors.InvalidGrant, "The grant for this client was revoked.");
        }
        if (request.IsRefreshTokenGrantType() && !scopes.Contains(Scopes.OfflineAccess))
        {
            // Session-bound refresh dies with the central session; only
            // credentialed offline access outlives it (item 4).
            var sessionId = principal.FindFirstValue("sid");
            if (!await CentralSession.IsLiveAsync(db, sessionId, cancellationToken))
            {
                return TokenError(Errors.InvalidGrant, "The central session has ended.");
            }
        }

        var identity = new ClaimsIdentity(principal.Claims, OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
        var renewed = new ClaimsPrincipal(identity);
        renewed.SetScopes(scopes);
        renewed.SetResources(client.ClientId);
        return Results.SignIn(renewed, authenticationScheme: OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
    }

    private static async Task<IResult> UserInfoAsync(
        HttpContext context, AuthGatewayDbContext db, CancellationToken cancellationToken)
    {
        var result = await context.AuthenticateAsync(OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
        if (!result.Succeeded || result.Principal is null)
        {
            return Results.Challenge(authenticationSchemes: [OpenIddictServerAspNetCoreDefaults.AuthenticationScheme]);
        }
        var principal = result.Principal;
        var subject = principal.FindFirstValue(Claims.Subject);
        var account = subject is null
            ? null
            : await db.Accounts.AsNoTracking().SingleOrDefaultAsync(a => a.Subject == subject, cancellationToken);
        if (account is null || account.Status != AccountStatus.Active)
        {
            return Results.Challenge(authenticationSchemes: [OpenIddictServerAspNetCoreDefaults.AuthenticationScheme]);
        }
        var claims = new Dictionary<string, object?> { [Claims.Subject] = account.Subject };
        var sessionId = principal.FindFirstValue("sid");
        if (!string.IsNullOrEmpty(sessionId))
        {
            claims["sid"] = sessionId;
        }
        if (principal.HasScope(Scopes.Profile))
        {
            var name = principal.FindFirstValue(Claims.Name);
            if (!string.IsNullOrEmpty(name))
            {
                claims[Claims.Name] = name;
            }
        }
        return Results.Json(claims);
    }

    private static async Task<IResult> LogoutAsync(
        HttpContext context, AuthGatewayDbContext db, IAntiforgery antiforgery,
        IOpenIddictTokenManager tokens, IOpenIddictAuthorizationManager authorizations,
        IOpenIddictApplicationManager applications, CancellationToken cancellationToken)
    {
        if (!await IsAntiforgeryValidAsync(context, antiforgery))
        {
            return Results.BadRequest();
        }
        var request = context.GetOpenIddictServerRequest();
        var form = await context.Request.ReadFormAsync(cancellationToken);
        var everywhere = form["scope"].FirstOrDefault() == "everywhere";
        var resolved = await CentralSession.ResolveAsync(context, db, cancellationToken);

        var subject = resolved?.Account.Subject;
        if (subject is not null)
        {
            // App-only sign-out revokes this client's tokens/refresh and
            // keeps the central session; sign-out-everywhere revokes all
            // clients and terminates the central session (items 4 and 9).
            string? applicationId = null;
            if (!everywhere && !string.IsNullOrEmpty(request?.ClientId))
            {
                var application = await applications.FindByClientIdAsync(request.ClientId, cancellationToken);
                if (application is not null)
                {
                    applicationId = await applications.GetIdAsync(application, cancellationToken);
                }
            }
            await RevokeAsync(tokens, authorizations, subject, everywhere ? null : applicationId, cancellationToken);
            db.RevocationEvents.Add(new RevocationEvent
            {
                AccountId = resolved!.Value.Account.Id,
                EventType = everywhere ? "sign-out-everywhere" : "sign-out-app",
                Scope = everywhere ? "account" : request?.ClientId ?? "unknown",
                Actor = subject,
                OccurredAt = DateTimeOffset.UtcNow
            });
            await db.SaveChangesAsync(cancellationToken);
            if (everywhere)
            {
                await CentralSession.TerminateAsync(db, resolved.Value.Session, cancellationToken);
            }
        }

        var postLogoutRedirectUri = request?.PostLogoutRedirectUri;
        if (everywhere)
        {
            await context.SignOutAsync(CentralSession.Scheme);
            return Results.SignOut(
                new AuthenticationProperties { RedirectUri = postLogoutRedirectUri },
                [OpenIddictServerAspNetCoreDefaults.AuthenticationScheme]);
        }
        if (!string.IsNullOrEmpty(postLogoutRedirectUri))
        {
            var separator = postLogoutRedirectUri.Contains('?') ? '&' : '?';
            var state = request?.State;
            return Results.Redirect(postLogoutRedirectUri +
                (string.IsNullOrEmpty(state) ? string.Empty : $"{separator}state={Uri.EscapeDataString(state)}"));
        }
        return HtmlPages.SignedOut();
    }

    private static async Task RevokeAsync(
        IOpenIddictTokenManager tokens, IOpenIddictAuthorizationManager authorizations,
        string subject, string? applicationId, CancellationToken cancellationToken)
    {
        await foreach (var token in tokens.FindBySubjectAsync(subject, cancellationToken))
        {
            if (applicationId is null ||
                await tokens.GetApplicationIdAsync(token, cancellationToken) == applicationId)
            {
                await tokens.TryRevokeAsync(token, cancellationToken);
            }
        }
        await foreach (var authorization in authorizations.FindBySubjectAsync(subject, cancellationToken))
        {
            if (applicationId is null ||
                await authorizations.GetApplicationIdAsync(authorization, cancellationToken) == applicationId)
            {
                await authorizations.TryRevokeAsync(authorization, cancellationToken);
            }
        }
    }

    private static ClaimsPrincipal TokenPrincipal(
        Account account, OpSession session, string sessionId, string displayName,
        string[] scopes, string clientId)
    {
        var identity = new ClaimsIdentity(OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
        void Add(string type, string value, params string[] destinations)
        {
            var claim = type == Claims.AuthenticationTime
                ? new Claim(type, value, ClaimValueTypes.Integer64)
                : new Claim(type, value);
            claim.SetDestinations(destinations);
            identity.AddClaim(claim);
        }
        Add(Claims.Subject, account.Subject, Destinations.AccessToken, Destinations.IdentityToken);
        Add("sid", sessionId, Destinations.AccessToken, Destinations.IdentityToken);
        Add(Claims.AuthenticationTime, session.AuthenticatedAt.ToUnixTimeSeconds().ToString(),
            Destinations.IdentityToken);
        if (scopes.Contains(Scopes.Profile))
        {
            Add(Claims.Name, displayName, Destinations.AccessToken, Destinations.IdentityToken);
        }
        var principal = new ClaimsPrincipal(identity);
        principal.SetScopes(scopes);
        principal.SetResources(clientId);
        return principal;
    }

    private static async Task<bool> HasConsentAsync(
        AuthGatewayDbContext db, Guid accountId, Guid clientId, string[] sensitive,
        CancellationToken cancellationToken)
    {
        var consent = await db.UserConsents.AsNoTracking().SingleOrDefaultAsync(
            c => c.AccountId == accountId && c.OidcClientId == clientId, cancellationToken);
        if (consent is null || consent.Status != ConsentStatus.Granted ||
            (consent.ExpiresAt is not null && consent.ExpiresAt <= DateTimeOffset.UtcNow))
        {
            return false;
        }
        var granted = consent.ScopeSet.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToHashSet();
        return sensitive.All(granted.Contains);
    }

    private static async Task<ClientGrant?> EnsureGrantAsync(
        AuthGatewayDbContext db, Guid accountId, Guid clientId, string[] scopes,
        CancellationToken cancellationToken)
    {
        var grant = await db.ClientGrants.SingleOrDefaultAsync(
            g => g.AccountId == accountId && g.OidcClientId == clientId, cancellationToken);
        if (grant is null)
        {
            grant = new ClientGrant
            {
                AccountId = accountId,
                OidcClientId = clientId,
                ScopeCeiling = string.Join(' ', scopes.OrderBy(s => s, StringComparer.Ordinal)),
                State = GrantState.Active
            };
            db.ClientGrants.Add(grant);
            await db.SaveChangesAsync(cancellationToken);
            return grant;
        }
        if (grant.State != GrantState.Active)
        {
            return null;
        }
        var ceiling = grant.ScopeCeiling.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Union(scopes).OrderBy(s => s, StringComparer.Ordinal);
        grant.ScopeCeiling = string.Join(' ', ceiling);
        await db.SaveChangesAsync(cancellationToken);
        return grant;
    }

    private static IResult AuthorizeError(OpenIddictRequest request, string error, string description)
    {
        var properties = new AuthenticationProperties(new Dictionary<string, string?>
        {
            [OpenIddictServerAspNetCoreConstants.Properties.Error] = error,
            [OpenIddictServerAspNetCoreConstants.Properties.ErrorDescription] = description
        });
        return Results.Forbid(properties, [OpenIddictServerAspNetCoreDefaults.AuthenticationScheme]);
    }

    private static IResult TokenError(string error, string description)
    {
        var properties = new AuthenticationProperties(new Dictionary<string, string?>
        {
            [OpenIddictServerAspNetCoreConstants.Properties.Error] = error,
            [OpenIddictServerAspNetCoreConstants.Properties.ErrorDescription] = description
        });
        return Results.Forbid(properties, [OpenIddictServerAspNetCoreDefaults.AuthenticationScheme]);
    }

    private static async Task<bool> IsAntiforgeryValidAsync(HttpContext context, IAntiforgery antiforgery)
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

    private static string SafeReturnUrl(string? returnUrl) =>
        !string.IsNullOrEmpty(returnUrl) &&
        returnUrl.StartsWith("/connect/authorize", StringComparison.Ordinal) &&
        !returnUrl.StartsWith("//", StringComparison.Ordinal)
            ? returnUrl
            : "/";

    private static async Task<string> CurrentAuthorizeUrlAsync(HttpContext context, bool stripPromptLogin)
    {
        var pairs = new List<KeyValuePair<string, string>>();
        if (HttpMethods.IsPost(context.Request.Method) && context.Request.HasFormContentType)
        {
            var form = await context.Request.ReadFormAsync();
            pairs.AddRange(form.SelectMany(pair => pair.Value.Select(value =>
                new KeyValuePair<string, string>(pair.Key, value ?? string.Empty))));
        }
        else
        {
            pairs.AddRange(context.Request.Query.SelectMany(pair => pair.Value.Select(value =>
                new KeyValuePair<string, string>(pair.Key, value ?? string.Empty))));
        }
        if (stripPromptLogin)
        {
            pairs = pairs
                .Select(pair => pair.Key == "prompt"
                    ? new KeyValuePair<string, string>(pair.Key,
                        string.Join(' ', pair.Value.Split(' ').Where(p => p != "login")))
                    : pair)
                .Where(pair => pair.Key != "prompt" || pair.Value.Length > 0)
                .ToList();
        }
        var query = string.Join("&", pairs.Select(pair =>
            $"{Uri.EscapeDataString(pair.Key)}={Uri.EscapeDataString(pair.Value)}"));
        return "/connect/authorize?" + query;
    }

    private static Dictionary<string, string> ParseQuery(string url)
    {
        var result = new Dictionary<string, string>();
        var index = url.IndexOf('?');
        if (index < 0)
        {
            return result;
        }
        foreach (var pair in url[(index + 1)..].Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var parts = pair.Split('=', 2);
            result[Uri.UnescapeDataString(parts[0])] =
                parts.Length > 1 ? Uri.UnescapeDataString(parts[1].Replace('+', ' ')) : string.Empty;
        }
        return result;
    }

    private static (string? ClientId, string[] Scopes) ParseAuthorizeUrl(string url)
    {
        var query = ParseQuery(url);
        var scopes = query.GetValueOrDefault("scope")?
            .Split(' ', StringSplitOptions.RemoveEmptyEntries) ?? [];
        return (query.GetValueOrDefault("client_id"), scopes);
    }
}
