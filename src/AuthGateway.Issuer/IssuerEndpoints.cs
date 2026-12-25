using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using AuthGateway.Domain;
using AuthGateway.Infrastructure;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OpenIddict.Abstractions;
using OpenIddict.Server.AspNetCore;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace AuthGateway.Issuer;

/// <summary>
/// Token issuance slice: hosted sign-in (Development account until real
/// providers land), authorize with central session + single grant + consent
/// for sensitive scopes, token (code + refresh rotation), userinfo and
/// RP-initiated logout with confirmation. Decisions: items 4, 5, 8, 9, 11.
///
/// Refresh tokens are issued only with offline_access (credentialed client
/// + consent, item 4). Offline access removes the browser-cookie requirement;
/// every refresh remains bound to a live central OP session and its resource family.
/// </summary>
public static class IssuerEndpoints
{
    private static readonly string[] SensitiveScopes = [Scopes.OfflineAccess];
    private static readonly TimeSpan RefreshAbsoluteLifetime = TimeSpan.FromDays(7);

    /// <summary>
    /// Refresh-token replay detection. OpenIddict rejects a redeemed refresh
    /// token during request validation, before the passthrough token handler
    /// runs, so family revocation on replay must happen in middleware ahead
    /// of authentication/OpenIddict. The request then continues and
    /// OpenIddict answers invalid_grant; the successor already issued from
    /// the consumed token dies with the family (item 4, no grace window).
    /// </summary>
    public static async Task DetectRefreshReplayAsync(HttpContext context)
    {
        if (!HttpMethods.IsPost(context.Request.Method) ||
            !context.Request.Path.Equals("/connect/token", StringComparison.OrdinalIgnoreCase) ||
            !context.Request.HasFormContentType)
        {
            return;
        }
        context.Request.EnableBuffering();
        var form = await context.Request.ReadFormAsync(context.RequestAborted);
        context.Request.Body.Position = 0;
        if (form["grant_type"].FirstOrDefault() != GrantTypes.RefreshToken ||
            string.IsNullOrEmpty(form["refresh_token"].FirstOrDefault()))
        {
            return;
        }
        var db = context.RequestServices.GetRequiredService<AuthGatewayDbContext>();
        var tokens = context.RequestServices.GetRequiredService<IOpenIddictTokenManager>();
        await RevokeFamilyOnReplayAsync(
            db, tokens, form["refresh_token"].FirstOrDefault()!,
            context.RequestAborted);
    }

    public static void MapIssuerEndpoints(
        this WebApplication app, IssuerOptions options, bool isDevelopment, Uri issuerUri)
    {
        app.MapGet("/login", (HttpContext context, AuthGatewayDbContext db,
                OidcProviderAdapter adapter, string? returnUrl,
                CancellationToken cancellationToken) =>
            ProviderEndpoints.LoginPageAsync(
                context, db, adapter, options, isDevelopment, returnUrl, cancellationToken));
        app.MapPost("/login/provider", (HttpContext context, AuthGatewayDbContext db,
                IAntiforgery antiforgery, OidcProviderAdapter adapter,
                AttemptLimiter limiter, CancellationToken cancellationToken) =>
            ProviderEndpoints.StartAsync(context, db, antiforgery, adapter, options,
                issuerUri, isDevelopment, limiter, cancellationToken));
        app.MapGet("/login/callback/{providerKey}", (HttpContext context,
                AuthGatewayDbContext db, OidcProviderAdapter adapter,
                AttemptLimiter limiter, string providerKey,
                CancellationToken cancellationToken) =>
            ProviderEndpoints.CallbackAsync(context, db, adapter, options,
                issuerUri, isDevelopment, limiter, providerKey, cancellationToken));

        app.MapPost("/login", async (HttpContext context, AuthGatewayDbContext db,
            IAntiforgery antiforgery, AttemptLimiter limiter, CancellationToken cancellationToken) =>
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
            // Credential attempts are limited per account + IP, not just per
            // IP, so one account cannot be sprayed from a shared address.
            if (!limiter.TryAcquire(
                    $"login:{ClientIp(context)}:{username.ToLowerInvariant()}",
                    limit: 10, TimeSpan.FromMinutes(1)))
            {
                SecurityAudit.Record(db, "sign-in", "rate-limited", actor: username);
                await db.SaveChangesAsync(cancellationToken);
                return Results.StatusCode(StatusCodes.Status429TooManyRequests);
            }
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
                SecurityAudit.Record(db, "sign-in", "failed", actor: username);
                await db.SaveChangesAsync(cancellationToken);
                return HtmlPages.SignIn(context, returnUrl, true, "Invalid username or password.");
            }

            var subject = $"development:{expectedUsername}";
            var account = await db.Accounts.SingleOrDefaultAsync(a => a.Subject == subject, cancellationToken);
            if (account is null)
            {
                account = new Account { Subject = subject, Status = AccountStatus.Active };
                db.Accounts.Add(account);
                try
                {
                    await db.SaveChangesAsync(cancellationToken);
                }
                catch (DbUpdateException)
                {
                    // Concurrent first sign-in created the account (item 11E).
                    db.ChangeTracker.Clear();
                    account = await db.Accounts.SingleAsync(a => a.Subject == subject, cancellationToken);
                }
            }
            if (account.Status != AccountStatus.Active)
            {
                SecurityAudit.Record(db, "sign-in", "account-not-active",
                    accountId: account.Id, actor: subject);
                await db.SaveChangesAsync(cancellationToken);
                return HtmlPages.SignIn(context, returnUrl, true, "This account is not active.");
            }
            // A fresh sign-in in this browser replaces its previous central
            // session (fixation hygiene); other browsers keep theirs.
            var previous = await context.AuthenticateAsync(CentralSession.Scheme);
            var previousSessionId = previous.Principal?.FindFirstValue("sid");
            if (!string.IsNullOrEmpty(previousSessionId))
            {
                var previousHash = CentralSession.Hash(previousSessionId);
                var previousSession = await db.OpSessions.SingleOrDefaultAsync(
                    s => s.SessionIdHash == previousHash && s.State == OpSessionState.Active,
                    cancellationToken);
                if (previousSession is not null)
                {
                    // Any previous account: signing in as someone else must
                    // not leave the old central session alive in the database.
                    previousSession.State = OpSessionState.Revoked;
                    previousSession.TerminatedAt = DateTimeOffset.UtcNow;
                }
            }
            var (_, session, sessionId) = await CentralSession.CreateAsync(db, account, cancellationToken);
            SecurityAudit.Record(db, "sign-in", "success",
                accountId: account.Id, actor: subject, targetType: "op-session",
                targetId: session.Id.ToString());
            await db.SaveChangesAsync(cancellationToken);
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
        var prompt = request.Prompt?.Split(' ', StringSplitOptions.RemoveEmptyEntries) ?? [];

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
        var maxAgeExceeded = resolved is not null && request.MaxAge is { } maxAge &&
            (DateTimeOffset.UtcNow - resolved.Value.Session.AuthenticatedAt).TotalSeconds > maxAge;
        // Intersection re-checked at authorize (item 4): a session created
        // through a provider this client does not accept — direct /login
        // visit, another client's SSO, provider/identity disabled since
        // sign-in — must reauthenticate through an accepted provider.
        var providerAccepted = resolved is null ||
            await SessionProviderAcceptedAsync(db, resolved.Value.Session, client.Id, cancellationToken);
        if (resolved is null || prompt.Contains("login") || maxAgeExceeded || !providerAccepted)
        {
            if (prompt.Contains("none"))
            {
                return AuthorizeError(request, Errors.LoginRequired, "Sign-in is required.");
            }
            if (resolved is not null && !providerAccepted)
            {
                SecurityAudit.Record(db, "authorize", "provider-not-accepted",
                    accountId: resolved.Value.Account.Id,
                    actor: resolved.Value.Account.Subject,
                    targetType: "oidc-client", targetId: client.ClientId);
                await db.SaveChangesAsync(cancellationToken);
            }
            // prompt=login is consumed by the fresh sign-in and carried to
            // the login page as a marker the provider start forwards
            // upstream; max_age stays in the return URL so the callback can
            // verify auth_time freshness and authorize can re-check it.
            var returnUrl = await CurrentAuthorizeUrlAsync(context,
                stripPromptLogin: prompt.Contains("login"), stripMaxAge: false);
            return Results.Redirect("/login?returnUrl=" + Uri.EscapeDataString(returnUrl));
        }
        var (account, session, sessionId) = resolved.Value;

        if (account.Status == AccountStatus.Pending && scopes.Intersect(SensitiveScopes).Any())
        {
            // Quarantine (item 6): no sensitive scope until verification.
            return AuthorizeError(request, Errors.AccessDenied,
                "This account is still being verified.");
        }
        if (!await HasClientAccessAsync(db, account, client, cancellationToken))
        {
            SecurityAudit.Record(db, "authorize", "access-denied",
                accountId: account.Id, actor: account.Subject,
                targetType: "oidc-client", targetId: client.ClientId);
            await db.SaveChangesAsync(cancellationToken);
            return AuthorizeError(request, Errors.AccessDenied,
                "This account does not have access to this client.");
        }

        var sensitive = scopes.Intersect(SensitiveScopes).ToArray();
        if (sensitive.Length > 0 &&
            (prompt.Contains("consent") ||
             !await HasConsentAsync(db, account.Id, client.Id, sensitive, cancellationToken)))
        {
            if (prompt.Contains("none"))
            {
                return AuthorizeError(request, "interaction_required", "Consent is required.");
            }
            var returnUrl = await CurrentAuthorizeUrlAsync(context,
                stripPromptLogin: false, stripMaxAge: false);
            return Results.Redirect("/consent?returnUrl=" + Uri.EscapeDataString(returnUrl));
        }

        var grant = await EnsureGrantAsync(db, account, client, scopes, cancellationToken);
        if (grant is null)
        {
            SecurityAudit.Record(db, "authorize", "grant-revoked",
                accountId: account.Id, actor: account.Subject,
                targetType: "oidc-client", targetId: client.ClientId);
            await db.SaveChangesAsync(cancellationToken);
            return AuthorizeError(request, Errors.AccessDenied, "The grant for this client was revoked.");
        }

        context.Items[TokenEntryAssociationHandler.OpSessionIdItemKey] = session.Id;
        context.Items[TokenEntryAssociationHandler.ClientGrantIdItemKey] = grant.Id;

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
        var validated = await ValidateConsentRequestAsync(
            db, resolved.Value.Account.Id, resolved.Value.Session, safe, cancellationToken);
        if (validated is null)
        {
            return Results.BadRequest();
        }
        var (client, sensitive) = validated.Value;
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
        // The return URL is attacker-controllable: revalidate the whole
        // authorize request (active client, offline credentialing, client
        // access, exact redirect URI, PKCE) before recording any consent.
        var validated = await ValidateConsentRequestAsync(
            db, account.Id, resolved.Value.Session, returnUrl, cancellationToken);
        if (validated is null)
        {
            SecurityAudit.Record(db, "consent", "invalid-request",
                accountId: account.Id, actor: account.Subject);
            await db.SaveChangesAsync(cancellationToken);
            return Results.BadRequest();
        }
        var (client, sensitive) = validated.Value;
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
        // Consent, its event and the audit record commit atomically.
        db.UserConsentEvents.Add(new UserConsentEvent
        {
            UserConsentId = consent.Id,
            EventType = approved ? "granted" : "refused",
            Actor = account.Subject
        });
        SecurityAudit.Record(db, "consent", approved ? "granted" : "refused",
            accountId: account.Id, actor: account.Subject,
            targetType: "oidc-client", targetId: client.ClientId,
            safeMetadata: string.Join(' ', sensitive));
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // Concurrent consent decision won the unique race; the recorded
            // state stands and this request simply resumes the flow.
            db.ChangeTracker.Clear();
        }

        if (!approved)
        {
            var query = ParseQuery(returnUrl);
            var redirectUri = query["redirect_uri"];
            var separator = redirectUri.Contains('?') ? '&' : '?';
            var state = query.GetValueOrDefault("state");
            return Results.Redirect(
                $"{redirectUri}{separator}error={Errors.AccessDenied}" +
                (string.IsNullOrEmpty(state) ? string.Empty : $"&state={Uri.EscapeDataString(state)}"));
        }
        // prompt=consent was satisfied by this decision; strip it so the
        // resumed authorize does not bounce back to the consent page.
        return Results.Redirect(StripPromptValue(returnUrl, "consent"));
    }

    private static async Task<IResult> TokenAsync(
        HttpContext context, AuthGatewayDbContext db, AttemptLimiter limiter,
        IOpenIddictTokenManager tokens, ILoggerFactory loggerFactory,
        CancellationToken cancellationToken)
    {
        var logger = loggerFactory.CreateLogger("AuthGateway.Issuer.TokenEndpoint");
        var request = context.GetOpenIddictServerRequest()
            ?? throw new InvalidOperationException("The OpenID Connect request cannot be retrieved.");
        if (!limiter.TryAcquire(
                $"token:{ClientIp(context)}:{request.ClientId}",
                limit: 60, TimeSpan.FromMinutes(1)))
        {
            return Results.StatusCode(StatusCodes.Status429TooManyRequests);
        }
        var result = await context.AuthenticateAsync(OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
        if (!result.Succeeded || result.Principal is null)
        {
            // A redeemed refresh token presented again is replay: kill the
            // whole family, including the successor already issued (item 4).
            if (request.IsRefreshTokenGrantType() && !string.IsNullOrEmpty(request.RefreshToken) &&
                await RevokeFamilyOnReplayAsync(db, tokens, request.RefreshToken, cancellationToken))
            {
                return TokenError(Errors.InvalidGrant, "The refresh token was already used.");
            }
            SecurityAudit.Record(db, "token", "rejected",
                targetType: "oidc-client", targetId: request.ClientId,
                safeMetadata: request.GrantType);
            await db.SaveChangesAsync(cancellationToken);
            return TokenError(Errors.InvalidGrant, "The token is invalid or expired.");
        }
        var principal = result.Principal;
        var subject = principal.FindFirstValue(Claims.Subject);
        var scopes = principal.GetScopes().ToArray();
        var tokenEntryId = principal.GetTokenId();
        var resourceContext = TokenResourceContext.FromPrincipal(principal);

        var client = await db.OidcClients.AsNoTracking()
            .SingleOrDefaultAsync(c => c.ClientId == request.ClientId, cancellationToken);
        var account = subject is null
            ? null
            : await db.Accounts.AsNoTracking().SingleOrDefaultAsync(a => a.Subject == subject, cancellationToken);
        if (client is null || client.Status != OidcClientStatus.Active ||
            account is null ||
            account.Status is not (AccountStatus.Active or AccountStatus.Pending))
        {
            return TokenError(Errors.InvalidGrant, "The client or account is not active.");
        }
        if (account.Status == AccountStatus.Pending && scopes.Intersect(SensitiveScopes).Any())
        {
            return TokenError(Errors.InvalidGrant,
                "This account is still being verified.");
        }
        if (scopes.Contains(Scopes.OfflineAccess) && !client.OfflineAccessCredentialed)
        {
            return TokenError(Errors.InvalidScope, "offline_access is not available for this client.");
        }
        var grant = await db.ClientGrants.SingleOrDefaultAsync(
            g => g.AccountId == account.Id && g.OidcClientId == client.Id, cancellationToken);
        if (grant is null || grant.State is not (GrantState.Active or GrantState.Narrowed) ||
            (grant.ExpiresAt is not null && grant.ExpiresAt <= DateTimeOffset.UtcNow))
        {
            return TokenError(Errors.InvalidGrant, "The grant for this client was revoked.");
        }

        // The presented authorization-code/refresh-token entry is the
        // authoritative link to its internal OP session and client grant.
        // This avoids relying on sid being present in a filtered access-token principal.
        var expectedTokenType = request.IsRefreshTokenGrantType()
            ? TokenTypeIdentifiers.RefreshToken
            : TokenTypeIdentifiers.Private.AuthorizationCode;
        var tokenAssociation = string.IsNullOrWhiteSpace(tokenEntryId)
            ? null
            : await db.TokenEntryAssociations.SingleOrDefaultAsync(
                item => item.OpenIddictTokenEntryId == tokenEntryId &&
                        item.TokenType == expectedTokenType,
                cancellationToken);
        if (tokenAssociation is null || tokenAssociation.ClientGrantId != grant.Id)
        {
            return await TokenAssociationErrorAsync(
                db, logger,
                tokenAssociation is null ? "missing-association" : "client-grant-mismatch",
                "The presented token has no valid OP-session/client-grant association.",
                tokenEntryId, request.ClientId, account.Id,
                tokenAssociation?.OpSessionId, tokenAssociation?.ClientGrantId ?? grant.Id,
                cancellationToken);
        }

        var session = await db.OpSessions.AsNoTracking().SingleOrDefaultAsync(
            item => item.Id == tokenAssociation.OpSessionId,
            cancellationToken);
        if (session is null || session.AccountId != account.Id)
        {
            return await TokenAssociationErrorAsync(
                db, logger, "missing-or-mismatched-op-session",
                "The presented token is not associated with a valid OP session.",
                tokenEntryId, request.ClientId, account.Id,
                tokenAssociation.OpSessionId, grant.Id, cancellationToken);
        }

        context.Items[TokenEntryAssociationHandler.OpSessionIdItemKey] = session.Id;
        context.Items[TokenEntryAssociationHandler.ClientGrantIdItemKey] = grant.Id;

        if (request.IsRefreshTokenGrantType())
        {
            if (tokenAssociation.RefreshTokenFamilyId is not { } familyId)
            {
                return await TokenAssociationErrorAsync(
                    db, logger, "missing-refresh-family-association",
                    "The refresh token has no resource-specific family association.",
                    tokenEntryId, request.ClientId, account.Id,
                    session.Id, grant.Id, cancellationToken);
            }

            var familyResource = await db.RefreshTokenFamilies.AsNoTracking()
                .Where(item => item.Id == familyId)
                .Select(item => item.Resource)
                .SingleOrDefaultAsync(cancellationToken);
            if (familyResource is null ||
                resourceContext is not null && resourceContext != familyResource)
            {
                return await TokenAssociationErrorAsync(
                    db, logger, "refresh-resource-context-mismatch",
                    "The refresh token resource context does not match its family.",
                    tokenEntryId, request.ClientId, account.Id,
                    session.Id, grant.Id, cancellationToken);
            }

            resourceContext ??= familyResource;
        }
        // Rechecks at issuance/refresh (items 4 and 6): revoking consent,
        // removing client access or narrowing the grant scope ceiling stops
        // future issuance, including offline refresh already in the wild.
        var ceiling = grant.ScopeCeiling.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToHashSet();
        if (!scopes.All(ceiling.Contains))
        {
            return TokenError(Errors.InvalidScope, "The requested scopes exceed the grant.");
        }
        if (!await HasClientAccessAsync(db, account, client, cancellationToken))
        {
            return TokenError(Errors.InvalidGrant, "This account does not have access to this client.");
        }
        var sensitive = scopes.Intersect(SensitiveScopes).ToArray();
        if (sensitive.Length > 0 &&
            !await HasConsentAsync(db, account.Id, client.Id, sensitive, cancellationToken))
        {
            return TokenError(Errors.InvalidGrant, "Consent for offline access was revoked.");
        }

        if (!await SessionProviderAcceptedAsync(db, session, client.Id, cancellationToken))
        {
            // Provider/identity disabled or allowlist removed since sign-in
            // stops issuance and refresh too, not only authorize.
            return TokenError(Errors.InvalidGrant,
                "The sign-in provider is no longer accepted for this client.");
        }
        if (request.IsRefreshTokenGrantType())
        {
            // offline_access permits refresh without a browser cookie, not
            // beyond the central OP session's state or idle/absolute ceiling.
            if (!await CentralSession.IsLiveAsync(db, session.Id, cancellationToken))
            {
                return await TokenAssociationErrorAsync(
                    db, logger, "central-session-not-live",
                    "The central session has ended.",
                    tokenEntryId, request.ClientId, account.Id,
                    session.Id, grant.Id, cancellationToken);
            }

            var familyError = await RotateFamilyAsync(
                db, tokens, grant, session, tokenEntryId, resourceContext, request.RefreshToken, cancellationToken);
            if (familyError is not null)
            {
                return TokenError(Errors.InvalidGrant, familyError);
            }
        }
        else if (scopes.Contains(Scopes.OfflineAccess))
        {
            // Refresh-token issuance requires a resolvable OP session and
            // explicit validated resource context; never issue an untracked family.
            if (session is null || resourceContext is null)
            {
                return TokenError(Errors.InvalidGrant,
                    "A refresh-token family requires an active session and resource context.");
            }

            await EnsureFamilyAsync(db, grant, session, resourceContext, cancellationToken);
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
        if (account is null ||
            account.Status is not (AccountStatus.Active or AccountStatus.Pending))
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
        IOpenIddictTokenManager tokens, CancellationToken cancellationToken)
    {
        if (!await IsAntiforgeryValidAsync(context, antiforgery))
        {
            return Results.BadRequest();
        }
        var request = context.GetOpenIddictServerRequest();
        var form = await context.Request.ReadFormAsync(cancellationToken);
        var everywhere = form["scope"].FirstOrDefault() == "everywhere";
        var clientId = request?.ClientId ?? form["client_id"].FirstOrDefault();
        var postLogoutRedirectUri = request?.PostLogoutRedirectUri
            ?? form["post_logout_redirect_uri"].FirstOrDefault();
        var state = request?.State ?? form["state"].FirstOrDefault();
        var resolved = await CentralSession.ResolveAsync(context, db, cancellationToken);

        // The post-logout redirect is only honored when it exactly matches
        // the client's registered allowlist (item 5); form fields are
        // attacker-controllable, so OpenIddict's request validation of the
        // original GET is not enough for this POST.
        string? validatedRedirect = null;
        OidcClient? client = null;
        if (!string.IsNullOrEmpty(clientId))
        {
            client = await db.OidcClients.AsNoTracking()
                .SingleOrDefaultAsync(c => c.ClientId == clientId, cancellationToken);
            if (client is not null && !string.IsNullOrEmpty(postLogoutRedirectUri) &&
                await db.ClientRedirectUris.AnyAsync(
                    r => r.OidcClientId == client.Id && r.Kind == "post_logout" &&
                         r.ExactUri == postLogoutRedirectUri, cancellationToken))
            {
                validatedRedirect = postLogoutRedirectUri;
            }
        }

        if (resolved is null)
        {
            SecurityAudit.Record(db, "sign-out", "no-session",
                targetType: "oidc-client", targetId: clientId);
            await db.SaveChangesAsync(cancellationToken);
            return LogoutResponse(validatedRedirect, state);
        }
        var (account, session, sessionId) = resolved.Value;
        var now = DateTimeOffset.UtcNow;
        var revocation = new RevocationEvent
        {
            AccountId = account.Id,
            EventType = everywhere ? "sign-out-everywhere" : "sign-out-app",
            Scope = everywhere ? "account" : clientId ?? "unknown",
            Actor = account.Subject,
            OccurredAt = now
        };
        db.RevocationEvents.Add(revocation);

        if (everywhere)
        {
            // Every central session and every grant's refresh families die,
            // with a durable LogoutDelivery per client for Back-Channel
            // Logout (items 4 and 9). The grant records themselves survive:
            // signing out everywhere is not revoking future sign-in.
            var sessions = await CentralSession.TerminateAllAsync(db, account.Id, cancellationToken);
            var grants = await db.ClientGrants
                .Where(g => g.AccountId == account.Id &&
                            (g.State == GrantState.Active || g.State == GrantState.Narrowed))
                .ToListAsync(cancellationToken);
            var grantIds = grants.Select(g => g.Id).ToList();
            var families = await db.RefreshTokenFamilies
                .Where(f => grantIds.Contains(f.ClientGrantId) && f.State == RefreshFamilyState.Active)
                .ToListAsync(cancellationToken);
            foreach (var family in families)
            {
                family.State = RefreshFamilyState.Revoked;
                family.RevokedAt = now;
            }
            foreach (var grant in grants)
            {
                AddLogoutDelivery(db, revocation, grant.OidcClientId, session, account.Subject);
            }
            SecurityAudit.Record(db, "sign-out-everywhere", "success",
                accountId: account.Id, actor: account.Subject,
                safeMetadata: $"sessions={sessions.Count};clients={grants.Count}");
            await db.SaveChangesAsync(cancellationToken);
            await RevokeOpenIddictTokensAsync(tokens, account.Subject, cancellationToken);
            await context.SignOutAsync(CentralSession.Scheme);
        }
        else
        {
            // App-only: only this client in this central session. Other
            // devices keep their tokens for the same client, and the
            // central session survives (item 4).
            if (client is not null)
            {
                var grant = await db.ClientGrants.AsNoTracking().SingleOrDefaultAsync(
                    g => g.AccountId == account.Id && g.OidcClientId == client.Id, cancellationToken);
                if (grant is not null)
                {
                    var families = await db.RefreshTokenFamilies
                        .Where(f => f.ClientGrantId == grant.Id && f.OpSessionId == session.Id &&
                                    f.State == RefreshFamilyState.Active)
                        .ToListAsync(cancellationToken);
                    foreach (var family in families)
                    {
                        family.State = RefreshFamilyState.Revoked;
                        family.RevokedAt = now;
                    }
                }
                AddLogoutDelivery(db, revocation, client.Id, session, account.Subject);
            }
            SecurityAudit.Record(db, "sign-out-app", "success",
                accountId: account.Id, actor: account.Subject,
                targetType: "oidc-client", targetId: clientId);
            await db.SaveChangesAsync(cancellationToken);
            // Token-entry associations provide an exact client-grant + OP-session
            // selector. Never inspect raw token payloads or broaden to subject/client.
            // The current OP session itself remains active (FLOW-09).
            if (client is not null)
            {
                var grantId = await db.ClientGrants.AsNoTracking()
                    .Where(g => g.AccountId == account.Id && g.OidcClientId == client.Id)
                    .Select(g => (Guid?)g.Id)
                    .SingleOrDefaultAsync(cancellationToken);
                if (grantId is not null)
                {
                    await RevokeAssociatedTokensAsync(
                        tokens,
                        db.TokenEntryAssociations.Where(a =>
                            a.ClientGrantId == grantId.Value && a.OpSessionId == session.Id),
                        cancellationToken);
                }
            }
        }
        return LogoutResponse(validatedRedirect, state);
    }

    private static IResult LogoutResponse(string? validatedRedirect, string? state)
    {
        if (string.IsNullOrEmpty(validatedRedirect))
        {
            return HtmlPages.SignedOut();
        }
        var separator = validatedRedirect.Contains('?') ? '&' : '?';
        return Results.Redirect(validatedRedirect +
            (string.IsNullOrEmpty(state) ? string.Empty : $"{separator}state={Uri.EscapeDataString(state)}"));
    }

    private static void AddLogoutDelivery(
        AuthGatewayDbContext db, RevocationEvent revocation, Guid clientId,
        OpSession session, string subject)
    {
        // Durable delivery record for Back-Channel Logout (item 9): the
        // revocation is recorded now even though delivery itself is a later
        // slice. TargetSessionId carries the domain session id, never the
        // raw sid; the stable encrypted Logout Token is generated at
        // delivery time.
        db.LogoutDeliveries.Add(new LogoutDelivery
        {
            RevocationEventId = revocation.Id,
            OidcClientId = clientId,
            TargetSessionId = session.Id.ToString(),
            TargetSubject = subject,
            DeduplicationKey = $"{revocation.Id:N}:{clientId:N}:{session.Id:N}",
            State = DeliveryState.Pending
        });
    }

    private static async Task RevokeOpenIddictTokensAsync(
        IOpenIddictTokenManager tokens, string subject,
        CancellationToken cancellationToken)
    {
        // This broad selector is reserved for explicit sign-out-everywhere,
        // where every session and client token for the subject is in scope.
        await foreach (var token in tokens.FindBySubjectAsync(subject, cancellationToken))
        {
            await tokens.TryRevokeAsync(token, cancellationToken);
        }
    }

    private static async Task RevokeAssociatedTokensAsync(
        IOpenIddictTokenManager tokens,
        IQueryable<TokenEntryAssociation> associations,
        CancellationToken cancellationToken)
    {
        var tokenEntryIds = await associations
            .Select(association => association.OpenIddictTokenEntryId)
            .ToListAsync(cancellationToken);

        foreach (var tokenEntryId in tokenEntryIds)
        {
            var token = await tokens.FindByIdAsync(tokenEntryId, cancellationToken);
            if (token is not null)
            {
                await tokens.TryRevokeAsync(token, cancellationToken);
            }
        }
    }

    private static async Task<RefreshTokenFamily> EnsureFamilyAsync(
        AuthGatewayDbContext db, ClientGrant grant, OpSession session, string resource,
        CancellationToken cancellationToken)
    {
        var family = await db.RefreshTokenFamilies.SingleOrDefaultAsync(
            item => item.ClientGrantId == grant.Id &&
                    item.OpSessionId == session.Id &&
                    item.Resource == resource &&
                    item.State == RefreshFamilyState.Active,
            cancellationToken);
        if (family is not null)
        {
            return family;
        }

        family = new RefreshTokenFamily
        {
            ClientGrantId = grant.Id,
            OpSessionId = session.Id,
            Resource = resource,
            State = RefreshFamilyState.Active
        };
        // Absolute ceiling: exactly the refresh lifetime from family
        // creation; rotation never extends past this instant.
        family.AbsoluteExpiresAt = family.CreatedAt + RefreshAbsoluteLifetime;
        db.RefreshTokenFamilies.Add(family);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return family;
        }
        catch (DbUpdateException)
        {
            // A concurrent first issuance may have won the partial unique
            // active-family key. EF rolls back its savepoint; use that winner.
            db.Entry(family).State = EntityState.Detached;
            var winner = await db.RefreshTokenFamilies.SingleOrDefaultAsync(
                item => item.ClientGrantId == grant.Id &&
                        item.OpSessionId == session.Id &&
                        item.Resource == resource &&
                        item.State == RefreshFamilyState.Active,
                cancellationToken);
            if (winner is not null)
            {
                return winner;
            }

            throw;
        }
    }

    /// <summary>
    /// Records the presented refresh token as consumed under its domain
    /// family and enforces the family state and absolute ceiling. Returns an
    /// error description when refresh must be rejected.
    /// </summary>
    private static async Task<string?> RotateFamilyAsync(
        AuthGatewayDbContext db, IOpenIddictTokenManager tokens,
        ClientGrant grant, OpSession? session,
        string? tokenEntryId, string? resource, string? presentedToken,
        CancellationToken cancellationToken)
    {
        if (session is null || string.IsNullOrEmpty(tokenEntryId) ||
            string.IsNullOrEmpty(resource) || string.IsNullOrEmpty(presentedToken))
        {
            return "The refresh token is invalid or is missing its session/resource association.";
        }

        var association = await db.TokenEntryAssociations.SingleOrDefaultAsync(
            item => item.OpenIddictTokenEntryId == tokenEntryId &&
                    item.TokenType == TokenTypeIdentifiers.RefreshToken,
            cancellationToken);
        if (association is null ||
            association.ClientGrantId != grant.Id ||
            association.OpSessionId != session.Id ||
            association.RefreshTokenFamilyId is null)
        {
            return "The refresh token has no valid family association.";
        }

        var family = await db.RefreshTokenFamilies.SingleOrDefaultAsync(
            item => item.Id == association.RefreshTokenFamilyId.Value &&
                    item.ClientGrantId == grant.Id &&
                    item.OpSessionId == session.Id &&
                    item.Resource == resource,
            cancellationToken);
        if (family is null)
        {
            return "The refresh token family does not match this session and resource.";
        }

        // Serialize rotations for this family on PostgreSQL. The in-memory
        // test provider does not support relational raw SQL or row locks.
        if (string.Equals(
            db.Database.ProviderName,
            "Npgsql.EntityFrameworkCore.PostgreSQL",
            StringComparison.Ordinal))
        {
            var lockedFamilies = await db.RefreshTokenFamilies
                .FromSqlInterpolated($"SELECT *, xmin FROM refresh_token_families WHERE id = {family.Id} FOR UPDATE")
                .AsNoTracking()
                .ToListAsync(cancellationToken);
            if (lockedFamilies.Count == 0)
            {
                return "The refresh token family no longer exists.";
            }
            await db.Entry(family).ReloadAsync(cancellationToken);
        }

        var now = DateTimeOffset.UtcNow;
        if (family.State != RefreshFamilyState.Active)
        {
            await RevokeAssociatedTokensAsync(
                tokens,
                db.TokenEntryAssociations.Where(item => item.RefreshTokenFamilyId == family.Id),
                cancellationToken);
            return "The refresh token family was revoked or expired.";
        }

        if (now >= family.AbsoluteExpiresAt)
        {
            family.State = RefreshFamilyState.Expired;
            SecurityAudit.Record(db, "refresh", "family-expired",
                accountId: grant.AccountId, targetType: "refresh-family",
                targetId: family.Id.ToString());
            await db.SaveChangesAsync(cancellationToken);
            await RevokeAssociatedTokensAsync(
                tokens,
                db.TokenEntryAssociations.Where(item => item.RefreshTokenFamilyId == family.Id),
                cancellationToken);
            return "The refresh token family has expired.";
        }

        var keyedHash = CentralSession.Hash(presentedToken);
        var existing = await db.RefreshTokenRecords
            .SingleOrDefaultAsync(record => record.KeyedHash == keyedHash, cancellationToken);
        if (existing is not null)
        {
            // Already consumed: replay. Revoke only this family and its
            // associated refresh-token entries, never every token for the subject/client.
            family.State = RefreshFamilyState.Revoked;
            family.RevokedAt = now;
            SecurityAudit.Record(db, "refresh-replay", "family-revoked",
                accountId: grant.AccountId, targetType: "refresh-family",
                targetId: family.Id.ToString());
            await db.SaveChangesAsync(cancellationToken);
            await RevokeAssociatedTokensAsync(
                tokens,
                db.TokenEntryAssociations.Where(item => item.RefreshTokenFamilyId == family.Id),
                cancellationToken);
            return "The refresh token was already used.";
        }

        var consumedRecord = new RefreshTokenRecord
        {
            RefreshTokenFamilyId = family.Id,
            KeyedHash = keyedHash,
            ExpiresAt = family.AbsoluteExpiresAt,
            ConsumedAt = now
        };
        db.RefreshTokenRecords.Add(consumedRecord);
        family.RotationVersion++;
        family.LastRotatedAt = now;

        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return null;
        }
        catch (DbUpdateException)
        {
            // Two requests can pass the replay pre-check concurrently. The
            // unique keyed-hash constraint elects one winner. EF rolls back
            // this SaveChanges to its transaction savepoint; if the winner's
            // record now exists, treat the loser as replay and revoke the family.
            db.Entry(consumedRecord).State = EntityState.Detached;
            var concurrentUse = await db.RefreshTokenRecords.AsNoTracking()
                .AnyAsync(record => record.KeyedHash == keyedHash, cancellationToken);
            if (!concurrentUse)
            {
                throw;
            }

            await db.Entry(family).ReloadAsync(cancellationToken);
            if (family.State == RefreshFamilyState.Active)
            {
                family.State = RefreshFamilyState.Revoked;
                family.RevokedAt = DateTimeOffset.UtcNow;
                SecurityAudit.Record(db, "refresh-replay", "concurrent-reuse-family-revoked",
                    accountId: grant.AccountId, targetType: "refresh-family",
                    targetId: family.Id.ToString());
                await db.SaveChangesAsync(cancellationToken);
            }
            await RevokeAssociatedTokensAsync(
                tokens,
                db.TokenEntryAssociations.Where(item => item.RefreshTokenFamilyId == family.Id),
                cancellationToken);
            return "The refresh token was already used by a concurrent request.";
        }
    }

    private static async Task<bool> RevokeFamilyOnReplayAsync(
        AuthGatewayDbContext db, IOpenIddictTokenManager tokens,
        string presentedToken, CancellationToken cancellationToken)
    {
        var keyedHash = CentralSession.Hash(presentedToken);
        var record = await db.RefreshTokenRecords
            .SingleOrDefaultAsync(r => r.KeyedHash == keyedHash && r.ConsumedAt != null, cancellationToken);
        if (record is null)
        {
            return false;
        }
        var family = await db.RefreshTokenFamilies
            .SingleOrDefaultAsync(f => f.Id == record.RefreshTokenFamilyId, cancellationToken);
        if (family is null)
        {
            return false;
        }
        var now = DateTimeOffset.UtcNow;
        if (family.State == RefreshFamilyState.Active)
        {
            family.State = RefreshFamilyState.Revoked;
            family.RevokedAt = now;
            var grant = await db.ClientGrants.AsNoTracking()
                .SingleOrDefaultAsync(g => g.Id == family.ClientGrantId, cancellationToken);
            SecurityAudit.Record(db, "refresh-replay", "family-revoked",
                accountId: grant?.AccountId, targetType: "refresh-family",
                targetId: family.Id.ToString());
            await db.SaveChangesAsync(cancellationToken);
        }

        // The association is the exact family boundary. Never revoke every
        // token belonging to the account/client as a replay side effect.
        await RevokeAssociatedTokensAsync(
            tokens,
            db.TokenEntryAssociations.Where(item => item.RefreshTokenFamilyId == family.Id),
            cancellationToken);
        return true;
    }

    private static async Task<OpSession?> FindSessionAsync(
        AuthGatewayDbContext db, string? sessionId, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(sessionId))
        {
            return null;
        }
        var hash = CentralSession.Hash(sessionId);
        return await db.OpSessions.AsNoTracking()
            .SingleOrDefaultAsync(s => s.SessionIdHash == hash, cancellationToken);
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
        Add("sid", sessionId, Destinations.IdentityToken);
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

    /// <summary>
    /// The provider layer of the intersection for an existing central
    /// session: the provider/identity that authenticated it must still be
    /// enabled/active and allowed for this client. A session with no
    /// provider dependency (Development account) has no provider layer.
    /// </summary>
    private static async Task<bool> SessionProviderAcceptedAsync(
        AuthGatewayDbContext db, OpSession session, Guid clientId,
        CancellationToken cancellationToken)
    {
        var authentication = await db.AuthenticationEvents.AsNoTracking()
            .Where(e => e.OpSessionId == session.Id && e.ProviderId != null)
            .OrderByDescending(e => e.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);
        if (authentication?.ProviderId is not { } providerId)
        {
            return true;
        }
        var provider = await db.Providers.AsNoTracking()
            .SingleOrDefaultAsync(p => p.Id == providerId, cancellationToken);
        if (provider is null || provider.State != ProviderState.Enabled)
        {
            return false;
        }
        if (authentication.ExternalIdentityId is { } identityId)
        {
            var identity = await db.ExternalIdentities.AsNoTracking()
                .SingleOrDefaultAsync(i => i.Id == identityId, cancellationToken);
            if (identity is null || identity.State != ExternalIdentityState.Active ||
                identity.ProviderId != providerId || identity.AccountId != session.AccountId)
            {
                return false;
            }
        }
        return await db.ClientProviderPolicies.AsNoTracking().AnyAsync(
            p => p.OidcClientId == clientId && p.ProviderId == providerId && p.Allowed,
            cancellationToken);
    }

    private static async Task<bool> HasClientAccessAsync(
        AuthGatewayDbContext db, Account account, OidcClient client, CancellationToken cancellationToken)
    {
        // Per-client access (item 6): an assigned-only client is closed,
        // and so is a client with assignments; an account without an
        // active assignment gains nothing. A quarantined (Pending) account
        // reaches open clients only, even if an assignment somehow exists.
        var closed = client.AccessPolicy == ClientAccessPolicy.AssignedOnly ||
            await db.ClientAssignments.AnyAsync(
                a => a.OidcClientId == client.Id, cancellationToken);
        if (!closed)
        {
            return true;
        }
        if (account.Status == AccountStatus.Pending)
        {
            return false;
        }
        return await db.ClientAssignments.AnyAsync(
            a => a.OidcClientId == client.Id && a.AccountId == account.Id &&
                 a.Status == AssignmentStatus.Active, cancellationToken);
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
        AuthGatewayDbContext db, Account account, OidcClient client, string[] scopes,
        CancellationToken cancellationToken)
    {
        var grant = await db.ClientGrants.SingleOrDefaultAsync(
            g => g.AccountId == account.Id && g.OidcClientId == client.Id, cancellationToken);
        if (grant is null)
        {
            grant = new ClientGrant
            {
                AccountId = account.Id,
                OidcClientId = client.Id,
                ScopeCeiling = string.Join(' ', scopes.OrderBy(s => s, StringComparer.Ordinal)),
                State = GrantState.Active
            };
            db.ClientGrants.Add(grant);
            SecurityAudit.Record(db, "grant", "created",
                accountId: account.Id, actor: account.Subject,
                targetType: "oidc-client", targetId: client.ClientId);
            try
            {
                await db.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException)
            {
                // Concurrent authorize created the single grant first.
                db.ChangeTracker.Clear();
                grant = await db.ClientGrants.SingleAsync(
                    g => g.AccountId == account.Id && g.OidcClientId == client.Id, cancellationToken);
            }
            return grant.State == GrantState.Active ? grant : null;
        }
        if (grant.State == GrantState.Narrowed)
        {
            // A narrowed grant serves only its remaining ceiling; widening it
            // again is a new consent/grant decision, not an authorize side
            // effect.
            var ceiling = grant.ScopeCeiling.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToHashSet();
            return scopes.All(ceiling.Contains) ? grant : null;
        }
        if (grant.State != GrantState.Active ||
            (grant.ExpiresAt is not null && grant.ExpiresAt <= DateTimeOffset.UtcNow))
        {
            return null;
        }
        var expanded = grant.ScopeCeiling.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Union(scopes).OrderBy(s => s, StringComparer.Ordinal);
        grant.ScopeCeiling = string.Join(' ', expanded);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            db.Entry(grant).State = EntityState.Detached;
        }
        return grant;
    }

    /// <summary>
    /// Validates a consent return URL as a real authorize request: active
    /// client, offline credentialing, client access, exact redirect URI and
    /// PKCE S256. Anything else records no consent.
    /// </summary>
    private static async Task<(OidcClient Client, string[] Sensitive)?> ValidateConsentRequestAsync(
        AuthGatewayDbContext db, Guid accountId, OpSession session, string returnUrl,
        CancellationToken cancellationToken)
    {
        var query = ParseQuery(returnUrl);
        var clientId = query.GetValueOrDefault("client_id");
        var redirectUri = query.GetValueOrDefault("redirect_uri");
        var scopes = query.GetValueOrDefault("scope")?
            .Split(' ', StringSplitOptions.RemoveEmptyEntries) ?? [];
        if (string.IsNullOrEmpty(clientId) || string.IsNullOrEmpty(redirectUri) ||
            query.GetValueOrDefault("response_type") != "code" ||
            string.IsNullOrEmpty(query.GetValueOrDefault("code_challenge")) ||
            query.GetValueOrDefault("code_challenge_method") != "S256")
        {
            return null;
        }
        var client = await db.OidcClients.AsNoTracking()
            .SingleOrDefaultAsync(c => c.ClientId == clientId, cancellationToken);
        if (client is null || client.Status != OidcClientStatus.Active)
        {
            return null;
        }
        var sensitive = scopes.Intersect(SensitiveScopes).ToArray();
        if (sensitive.Length > 0 && !client.OfflineAccessCredentialed)
        {
            return null;
        }
        if (!await db.ClientRedirectUris.AnyAsync(
                r => r.OidcClientId == client.Id && r.Kind == "redirect" && r.ExactUri == redirectUri,
                cancellationToken))
        {
            return null;
        }
        var account = await db.Accounts.AsNoTracking()
            .SingleOrDefaultAsync(a => a.Id == accountId, cancellationToken);
        if (account is null || account.Status == AccountStatus.Pending ||
            !await HasClientAccessAsync(db, account, client, cancellationToken) ||
            !await SessionProviderAcceptedAsync(db, session, client.Id, cancellationToken))
        {
            return null;
        }
        return (client, sensitive);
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

    private static async Task<IResult> TokenAssociationErrorAsync(
        AuthGatewayDbContext db, ILogger logger, string reasonCode, string description,
        string? tokenEntryId, string? clientId, Guid? accountId,
        Guid? sessionId, Guid? grantId, CancellationToken cancellationToken)
    {
        // Only internal identifiers and a fixed reason code are recorded.
        // Never include bearer tokens, raw sid values or subject claims.
        logger.LogWarning(
            "OIDC token association validation failed. ReasonCode={ReasonCode}, TokenEntryId={TokenEntryId}, ClientId={ClientId}, AccountId={AccountId}, OpSessionId={OpSessionId}, ClientGrantId={ClientGrantId}.",
            reasonCode, tokenEntryId, clientId, accountId, sessionId, grantId);

        SecurityAudit.Record(db, "token-association", "rejected",
            accountId: accountId,
            targetType: "oidc-token-entry",
            targetId: tokenEntryId,
            safeMetadata: reasonCode);
        await db.SaveChangesAsync(cancellationToken);
        return TokenError(Errors.InvalidGrant, description);
    }

    public static async Task<bool> IsAntiforgeryValidAsync(HttpContext context, IAntiforgery antiforgery)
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

    public static string ClientIp(HttpContext context) =>
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown";

    public static string SafeReturnUrl(string? returnUrl) =>
        !string.IsNullOrEmpty(returnUrl) &&
        returnUrl.StartsWith("/connect/authorize", StringComparison.Ordinal) &&
        !returnUrl.StartsWith("//", StringComparison.Ordinal)
            ? returnUrl
            : "/";

    private static async Task<string> CurrentAuthorizeUrlAsync(
        HttpContext context, bool stripPromptLogin, bool stripMaxAge)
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
            // Marker read by the provider start to forward prompt=login
            // upstream; authorize itself ignores it, so no loop.
            pairs.Add(new KeyValuePair<string, string>("auth_gateway_prompt", "login"));
        }
        if (stripMaxAge)
        {
            pairs = pairs.Where(pair => pair.Key != "max_age").ToList();
        }
        var query = string.Join("&", pairs.Select(pair =>
            $"{Uri.EscapeDataString(pair.Key)}={Uri.EscapeDataString(pair.Value)}"));
        return "/connect/authorize?" + query;
    }

    private static string StripPromptValue(string url, string value)
    {
        var query = ParseQuery(url);
        if (!query.TryGetValue("prompt", out var prompt))
        {
            return url;
        }
        var remaining = prompt.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(p => p != value).ToArray();
        if (remaining.Length == 0)
        {
            query.Remove("prompt");
        }
        else
        {
            query["prompt"] = string.Join(' ', remaining);
        }
        return "/connect/authorize?" + string.Join("&", query.Select(pair =>
            $"{Uri.EscapeDataString(pair.Key)}={Uri.EscapeDataString(pair.Value)}"));
    }

    public static Dictionary<string, string> ParseQuery(string url)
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
}
