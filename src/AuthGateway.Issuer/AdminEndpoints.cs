using System.Net;
using System.Security.Cryptography;
using System.Text;
using AuthGateway.Domain;
using AuthGateway.Infrastructure;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using OpenIddict.Abstractions;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace AuthGateway.Issuer;

/// <summary>
/// Credentialing / administration portal (items 3, 5, 6, 7, 8): restrictive
/// and outside open registration — only designated administrators enter.
/// Clients are requested, approved or rejected by an administrator, secrets
/// are generated here, shown once and stored only as verifiers, and an
/// administrator can block a credentialed client (SPA included), revoking
/// its grants and refresh families. Provider instances are created, tested
/// and only then enabled; secrets are write-only. Critical actions require
/// authentication at most 5 minutes old (item 8A) and everything is audited.
/// All UI text is English; no custom JavaScript.
/// </summary>
public static class AdminEndpoints
{
    private static readonly TimeSpan CriticalAuthenticationAge = TimeSpan.FromMinutes(5);

    public static void MapAdminEndpoints(
        this WebApplication app, IssuerOptions options, bool isDevelopment)
    {
        app.MapGet("/admin", (HttpContext context, AuthGatewayDbContext db,
                CancellationToken cancellationToken) =>
            PortalAsync(context, db, options, cancellationToken));
        app.MapPost("/admin/bootstrap", (HttpContext context, AuthGatewayDbContext db,
                IAntiforgery antiforgery, AttemptLimiter limiter,
                CancellationToken cancellationToken) =>
            BootstrapAsync(context, db, antiforgery, limiter, options, cancellationToken));
        app.MapPost("/admin/clients/request", (HttpContext context, AuthGatewayDbContext db,
                IAntiforgery antiforgery, CancellationToken cancellationToken) =>
            RequestClientAsync(context, db, antiforgery, isDevelopment, cancellationToken));
        app.MapPost("/admin/clients/{clientId}/approve", (HttpContext context,
                AuthGatewayDbContext db, IAntiforgery antiforgery,
                IOpenIddictApplicationManager applications, string clientId,
                CancellationToken cancellationToken) =>
            ApproveClientAsync(context, db, antiforgery, applications, clientId, cancellationToken));
        app.MapPost("/admin/clients/{clientId}/reject", (HttpContext context,
                AuthGatewayDbContext db, IAntiforgery antiforgery, string clientId,
                CancellationToken cancellationToken) =>
            ClientStatusAsync(context, db, antiforgery, null, clientId,
                OidcClientStatus.Rejected, cancellationToken));
        app.MapPost("/admin/clients/{clientId}/block", (HttpContext context,
                AuthGatewayDbContext db, IAntiforgery antiforgery,
                IOpenIddictApplicationManager applications,
                IOpenIddictTokenManager tokens, string clientId,
                CancellationToken cancellationToken) =>
            BlockClientAsync(context, db, antiforgery, applications, tokens, clientId, cancellationToken));
        app.MapPost("/admin/clients/{clientId}/unblock", (HttpContext context,
                AuthGatewayDbContext db, IAntiforgery antiforgery,
                IOpenIddictApplicationManager applications, string clientId,
                CancellationToken cancellationToken) =>
            ClientStatusAsync(context, db, antiforgery, applications, clientId,
                OidcClientStatus.Active, cancellationToken));
        app.MapPost("/admin/clients/{clientId}/rotate-secret", (HttpContext context,
                AuthGatewayDbContext db, IAntiforgery antiforgery,
                IOpenIddictApplicationManager applications, string clientId,
                CancellationToken cancellationToken) =>
            RotateSecretAsync(context, db, antiforgery, applications, clientId, cancellationToken));
        app.MapPost("/admin/clients/{clientId}/offline-access", (HttpContext context,
                AuthGatewayDbContext db, IAntiforgery antiforgery,
                IOpenIddictApplicationManager applications, string clientId,
                CancellationToken cancellationToken) =>
            OfflineAccessAsync(context, db, antiforgery, applications, clientId, cancellationToken));
        app.MapPost("/admin/clients/{clientId}/providers", (HttpContext context,
                AuthGatewayDbContext db, IAntiforgery antiforgery, string clientId,
                CancellationToken cancellationToken) =>
            ClientProvidersAsync(context, db, antiforgery, clientId, cancellationToken));
        app.MapPost("/admin/clients/{clientId}/assignments", (HttpContext context,
                AuthGatewayDbContext db, IAntiforgery antiforgery, string clientId,
                CancellationToken cancellationToken) =>
            AssignmentAsync(context, db, antiforgery, clientId, cancellationToken));
        app.MapPost("/admin/providers", (HttpContext context, AuthGatewayDbContext db,
                IAntiforgery antiforgery, ProviderSecretProtector secrets,
                CancellationToken cancellationToken) =>
            CreateProviderAsync(context, db, antiforgery, secrets, isDevelopment, cancellationToken));
        app.MapPost("/admin/providers/{providerKey}/test", (HttpContext context,
                AuthGatewayDbContext db, IAntiforgery antiforgery,
                OidcProviderAdapter adapter, string providerKey,
                CancellationToken cancellationToken) =>
            TestProviderAsync(context, db, antiforgery, adapter, providerKey, cancellationToken));
        app.MapPost("/admin/providers/{providerKey}/enable", (HttpContext context,
                AuthGatewayDbContext db, IAntiforgery antiforgery, string providerKey,
                CancellationToken cancellationToken) =>
            ProviderStateAsync(context, db, antiforgery, providerKey, true, cancellationToken));
        app.MapPost("/admin/providers/{providerKey}/disable", (HttpContext context,
                AuthGatewayDbContext db, IAntiforgery antiforgery, string providerKey,
                CancellationToken cancellationToken) =>
            ProviderStateAsync(context, db, antiforgery, providerKey, false, cancellationToken));
        app.MapPost("/admin/providers/{providerKey}/secret", (HttpContext context,
                AuthGatewayDbContext db, IAntiforgery antiforgery,
                ProviderSecretProtector secrets, string providerKey,
                CancellationToken cancellationToken) =>
            ProviderSecretAsync(context, db, antiforgery, secrets, providerKey, cancellationToken));
        app.MapPost("/admin/administrators", (HttpContext context, AuthGatewayDbContext db,
                IAntiforgery antiforgery, CancellationToken cancellationToken) =>
            AdministratorAsync(context, db, antiforgery, cancellationToken));
    }

    // ----- portal page -------------------------------------------------

    private static async Task<IResult> PortalAsync(
        HttpContext context, AuthGatewayDbContext db, IssuerOptions options,
        CancellationToken cancellationToken, string? notice = null, string? shownSecret = null)
    {
        var resolved = await CentralSession.ResolveAsync(context, db, cancellationToken);
        if (resolved is null)
        {
            return Results.Redirect("/login?returnUrl=" + Uri.EscapeDataString("/admin"));
        }
        var (account, _, _) = resolved.Value;
        var anyAdministrator = await db.Accounts.AnyAsync(a => a.IsAdministrator, cancellationToken);
        if (!account.IsAdministrator)
        {
            if (!anyAdministrator && BootstrapAvailable(options) &&
                !await db.AdministratorBootstraps.AnyAsync(cancellationToken))
            {
                return Page(context, "Bootstrap", $"""
                    <h1>First administrator</h1>
                    <p>No administrator exists yet. Enter the one-time installation
                    secret to become the first administrator. The secret dies
                    after this use.</p>
                    <form method="post" action="/admin/bootstrap">
                      {AntiforgeryField(context)}
                      <label>Bootstrap secret
                        <input name="secret" type="password" autocomplete="off" required></label>
                      <button type="submit">Become administrator</button>
                    </form>
                    """);
            }
            SecurityAudit.Record(db, "admin-portal", "denied",
                accountId: account.Id, actor: account.Subject);
            await db.SaveChangesAsync(cancellationToken);
            return Results.StatusCode(StatusCodes.Status403Forbidden);
        }
        if (account.Status != AccountStatus.Active)
        {
            return Results.StatusCode(StatusCodes.Status403Forbidden);
        }

        var clients = await db.OidcClients.AsNoTracking()
            .OrderBy(c => c.ClientId).ToListAsync(cancellationToken);
        var redirects = await db.ClientRedirectUris.AsNoTracking().ToListAsync(cancellationToken);
        var policies = await db.ClientProviderPolicies.AsNoTracking().ToListAsync(cancellationToken);
        var providers = await db.Providers.AsNoTracking()
            .OrderBy(p => p.ProviderKey).ToListAsync(cancellationToken);
        var administrators = await db.Accounts.AsNoTracking()
            .Where(a => a.IsAdministrator).OrderBy(a => a.Subject).ToListAsync(cancellationToken);
        var audit = await db.SecurityAuditEvents.AsNoTracking()
            .OrderByDescending(e => e.OccurredAt).Take(20).ToListAsync(cancellationToken);

        string Form(string action, string label) => $"""
            <form method="post" action="{action}">{AntiforgeryField(context)}
              <button type="submit">{Enc(label)}</button></form>
            """;
        var clientRows = string.Join("", clients.Select(client =>
        {
            var uris = string.Join(", ", redirects.Where(r => r.OidcClientId == client.Id)
                .Select(r => Enc($"{r.Kind}: {r.ExactUri}")));
            var allowedProviders = string.Join(", ", policies
                .Where(p => p.OidcClientId == client.Id && p.Allowed)
                .Select(p => Enc(providers.FirstOrDefault(x => x.Id == p.ProviderId)?.ProviderKey ?? "?")));
            var actions = client.Status switch
            {
                OidcClientStatus.PendingApproval =>
                    Form($"/admin/clients/{Enc(client.ClientId)}/approve", "Approve") +
                    Form($"/admin/clients/{Enc(client.ClientId)}/reject", "Reject"),
                OidcClientStatus.Active =>
                    Form($"/admin/clients/{Enc(client.ClientId)}/block", "Block") +
                    (client.ClientType == OidcClientType.CredentialedSpa
                        ? string.Empty
                        : Form($"/admin/clients/{Enc(client.ClientId)}/rotate-secret", "Rotate secret")),
                OidcClientStatus.Blocked or OidcClientStatus.Suspended =>
                    Form($"/admin/clients/{Enc(client.ClientId)}/unblock", "Unblock"),
                _ => string.Empty
            };
            var providerChecks = string.Join("", providers.Select(provider => $"""
                <label><input type="checkbox" name="provider" value="{Enc(provider.ProviderKey)}"
                  {(policies.Any(p => p.OidcClientId == client.Id && p.ProviderId == provider.Id && p.Allowed) ? "checked" : string.Empty)}>
                  {Enc(provider.DisplayName)}</label>
                """));
            return $"""
                <li><strong>{Enc(client.DisplayName)}</strong> ({Enc(client.ClientId)})
                  — {Enc(client.ClientType.ToString())}, {Enc(client.Status.ToString())},
                  environment {Enc(client.Environment)}, access {Enc(client.AccessPolicy.ToString())},
                  offline {(client.OfflineAccessCredentialed ? "credentialed" : "off")}<br>
                  Redirects: {uris}<br>Providers: {allowedProviders}
                  {actions}
                  <form method="post" action="/admin/clients/{Enc(client.ClientId)}/offline-access">
                    {AntiforgeryField(context)}
                    <input type="hidden" name="credentialed" value="{(client.OfflineAccessCredentialed ? "false" : "true")}">
                    <button type="submit">{(client.OfflineAccessCredentialed ? "Revoke offline access" : "Credential offline access")}</button>
                  </form>
                  <form method="post" action="/admin/clients/{Enc(client.ClientId)}/providers">
                    {AntiforgeryField(context)}{providerChecks}
                    <button type="submit">Save provider allowlist</button>
                  </form>
                  <form method="post" action="/admin/clients/{Enc(client.ClientId)}/assignments">
                    {AntiforgeryField(context)}
                    <label>Account subject <input name="subject" required></label>
                    <button type="submit" name="action" value="assign">Assign</button>
                    <button type="submit" name="action" value="revoke">Revoke assignment</button>
                  </form>
                </li>
                """;
        }));
        var providerRows = string.Join("", providers.Select(provider => $"""
            <li><strong>{Enc(provider.DisplayName)}</strong> ({Enc(provider.ProviderKey)})
              — {Enc(provider.State.ToString())}, issuer {Enc(provider.Issuer)},
              last test {(provider.LastTestedAt is null ? "never" : Enc(provider.LastTestOutcome ?? ""))}
              {Form($"/admin/providers/{Enc(provider.ProviderKey)}/test", "Test discovery")}
              {(provider.State == ProviderState.Enabled
                  ? Form($"/admin/providers/{Enc(provider.ProviderKey)}/disable", "Disable")
                  : Form($"/admin/providers/{Enc(provider.ProviderKey)}/enable", "Enable"))}
              <form method="post" action="/admin/providers/{Enc(provider.ProviderKey)}/secret">
                {AntiforgeryField(context)}
                <label>New secret (write-only)
                  <input name="secret" type="password" autocomplete="off" required></label>
                <button type="submit">Replace secret</button>
              </form>
            </li>
            """));
        var adminRows = string.Join("", administrators.Select(admin => $"""
            <li>{Enc(admin.Subject)}
              <form method="post" action="/admin/administrators">{AntiforgeryField(context)}
                <input type="hidden" name="subject" value="{Enc(admin.Subject)}">
                <button type="submit" name="action" value="revoke">Revoke administrator</button>
              </form></li>
            """));
        var auditRows = string.Join("", audit.Select(entry =>
            $"<li>{Enc(entry.OccurredAt.ToString("u"))} {Enc(entry.EventType)} " +
            $"{Enc(entry.Outcome)} {Enc(entry.TargetType ?? "")} {Enc(entry.TargetId ?? "")}</li>"));
        var noticeHtml = notice is null ? string.Empty : $"<p role=\"status\">{Enc(notice)}</p>";
        var secretHtml = shownSecret is null ? string.Empty : $"""
            <p role="alert">Client secret (shown once, store it now):
            <code>{Enc(shownSecret)}</code></p>
            """;
        return Page(context, "Administration", $"""
            <h1>Administration</h1>
            {noticeHtml}{secretHtml}
            <h2>Clients</h2>
            <ul>{clientRows}</ul>
            <h3>Request a client</h3>
            <form method="post" action="/admin/clients/request">
              {AntiforgeryField(context)}
              <label>Client id <input name="clientId" required></label>
              <label>Display name <input name="displayName" required></label>
              <label>Type <select name="clientType">
                <option value="ConfidentialBff">Confidential BFF</option>
                <option value="CredentialedSpa">Credentialed SPA</option>
                <option value="Service">Service</option></select></label>
              <label>Environment <input name="environment" value="production" required></label>
              <label>Access <select name="accessPolicy">
                <option value="Open">Open</option>
                <option value="AssignedOnly">Assigned only</option></select></label>
              <label>Redirect URIs (one per line, exact HTTPS)
                <textarea name="redirectUris" rows="3"></textarea></label>
              <label>Post-logout redirect URIs (one per line)
                <textarea name="postLogoutRedirectUris" rows="2"></textarea></label>
              <label>Back-channel logout URI <input name="backchannelLogoutUri"></label>
              <button type="submit">Request client</button>
            </form>
            <h2>Providers</h2>
            <ul>{providerRows}</ul>
            <h3>Register a provider instance</h3>
            <form method="post" action="/admin/providers">
              {AntiforgeryField(context)}
              <label>Key <input name="key" required></label>
              <label>Display name <input name="displayName" required></label>
              <label>Issuer <input name="issuer" required></label>
              <label>Client id <input name="clientId" required></label>
              <label>Client secret (write-only)
                <input name="secret" type="password" autocomplete="off" required></label>
              <label>Scopes <input name="scopes" value="openid profile"></label>
              <button type="submit">Register provider (disabled)</button>
            </form>
            <h2>Administrators</h2>
            <ul>{adminRows}</ul>
            <form method="post" action="/admin/administrators">
              {AntiforgeryField(context)}
              <label>Account subject <input name="subject" required></label>
              <button type="submit" name="action" value="grant">Grant administrator</button>
            </form>
            <h2>Recent audit</h2>
            <ul>{auditRows}</ul>
            """);
    }

    // ----- bootstrap ---------------------------------------------------

    private static bool BootstrapAvailable(IssuerOptions options) =>
        !string.IsNullOrWhiteSpace(options.BootstrapSecret) &&
        options.BootstrapSecretExpiresAt is { } expiry && expiry > DateTimeOffset.UtcNow;

    private static async Task<IResult> BootstrapAsync(
        HttpContext context, AuthGatewayDbContext db, IAntiforgery antiforgery,
        AttemptLimiter limiter, IssuerOptions options, CancellationToken cancellationToken)
    {
        if (!await IsAntiforgeryValidAsync(context, antiforgery))
        {
            return Results.BadRequest();
        }
        var resolved = await CentralSession.ResolveAsync(context, db, cancellationToken);
        if (resolved is null)
        {
            return Results.Redirect("/login?returnUrl=" + Uri.EscapeDataString("/admin"));
        }
        var (account, session, _) = resolved.Value;
        if (!limiter.TryAcquire($"bootstrap:{ClientIp(context)}:{account.Subject}",
                limit: 5, TimeSpan.FromMinutes(1)))
        {
            return Results.StatusCode(StatusCodes.Status429TooManyRequests);
        }
        var form = await context.Request.ReadFormAsync(cancellationToken);
        var presented = form["secret"].FirstOrDefault() ?? string.Empty;
        var secretOk = BootstrapAvailable(options) &&
            CryptographicOperations.FixedTimeEquals(
                SHA256.HashData(Encoding.UTF8.GetBytes(presented)),
                SHA256.HashData(Encoding.UTF8.GetBytes(options.BootstrapSecret!)));
        var alreadyConsumed = await db.AdministratorBootstraps.AnyAsync(cancellationToken);
        var anyAdministrator = await db.Accounts.AnyAsync(a => a.IsAdministrator, cancellationToken);
        if (!secretOk || alreadyConsumed || anyAdministrator ||
            account.Status != AccountStatus.Active ||
            DateTimeOffset.UtcNow - session.AuthenticatedAt > CriticalAuthenticationAge)
        {
            SecurityAudit.Record(db, "administrator-bootstrap", "denied",
                accountId: account.Id, actor: account.Subject);
            await db.SaveChangesAsync(cancellationToken);
            return Results.StatusCode(StatusCodes.Status403Forbidden);
        }
        account.IsAdministrator = true;
        account.AdministratorGrantedAt = DateTimeOffset.UtcNow;
        db.AdministratorBootstraps.Add(new AdministratorBootstrap { AccountId = account.Id });
        SecurityAudit.Record(db, "administrator-bootstrap", "consumed",
            accountId: account.Id, actor: account.Subject,
            targetType: "account", targetId: account.Subject);
        await db.SaveChangesAsync(cancellationToken);
        return Results.Redirect("/admin");
    }

    // ----- clients -----------------------------------------------------

    private static async Task<IResult> RequestClientAsync(
        HttpContext context, AuthGatewayDbContext db, IAntiforgery antiforgery,
        bool isDevelopment, CancellationToken cancellationToken)
    {
        var admin = await RequireAdministratorAsync(context, db, antiforgery,
            critical: false, cancellationToken);
        if (admin.Error is not null)
        {
            return admin.Error;
        }
        var form = await context.Request.ReadFormAsync(cancellationToken);
        var clientId = (form["clientId"].FirstOrDefault() ?? string.Empty).Trim();
        var displayName = (form["displayName"].FirstOrDefault() ?? string.Empty).Trim();
        var environment = (form["environment"].FirstOrDefault() ?? string.Empty).Trim();
        if (!IsValidClientId(clientId) || displayName.Length is 0 or > 200 ||
            environment.Length is 0 or > 64 ||
            !Enum.TryParse<OidcClientType>(form["clientType"].FirstOrDefault(), out var clientType) ||
            !Enum.TryParse<ClientAccessPolicy>(form["accessPolicy"].FirstOrDefault(), out var accessPolicy))
        {
            return Results.BadRequest("Invalid client request.");
        }
        var redirects = ParseUris(form["redirectUris"].FirstOrDefault());
        var postLogout = ParseUris(form["postLogoutRedirectUris"].FirstOrDefault());
        var backchannel = (form["backchannelLogoutUri"].FirstOrDefault() ?? string.Empty).Trim();
        try
        {
            foreach (var uri in redirects.Concat(postLogout))
            {
                ValidateClientUri(uri, isDevelopment);
            }
            if (backchannel.Length > 0)
            {
                // Destination governance (item 5): HTTPS, no private or
                // metadata destination; delivery revalidates at send time.
                ProviderUriPolicy.ValidateEndpointUri(new Uri(backchannel), isDevelopment);
            }
        }
        catch (Exception exception) when (exception is InvalidOperationException or UriFormatException)
        {
            return Results.BadRequest(exception.Message);
        }
        if (clientType != OidcClientType.Service && redirects.Count == 0)
        {
            return Results.BadRequest("A redirect URI is required.");
        }
        if (await db.OidcClients.AnyAsync(c => c.ClientId == clientId, cancellationToken))
        {
            return Results.Conflict("Client id already exists.");
        }
        var client = new OidcClient
        {
            ClientId = clientId,
            DisplayName = displayName,
            ClientType = clientType,
            Status = OidcClientStatus.PendingApproval,
            Environment = environment,
            AccessPolicy = accessPolicy,
            RequestedByAccountId = admin.Account!.Id,
            ResponsibleAccountId = admin.Account.Id,
            BackchannelLogoutUri = backchannel.Length == 0 ? null : backchannel
        };
        db.OidcClients.Add(client);
        foreach (var uri in redirects)
        {
            db.ClientRedirectUris.Add(new ClientRedirectUri
            {
                OidcClientId = client.Id, Kind = "redirect", ExactUri = uri
            });
        }
        foreach (var uri in postLogout)
        {
            db.ClientRedirectUris.Add(new ClientRedirectUri
            {
                OidcClientId = client.Id, Kind = "post_logout", ExactUri = uri
            });
        }
        SecurityAudit.Record(db, "client-registration", "requested",
            accountId: admin.Account.Id, actor: admin.Account.Subject,
            targetType: "oidc-client", targetId: clientId);
        await db.SaveChangesAsync(cancellationToken);
        return Results.Redirect("/admin");
    }

    private static async Task<IResult> ApproveClientAsync(
        HttpContext context, AuthGatewayDbContext db, IAntiforgery antiforgery,
        IOpenIddictApplicationManager applications, string clientId,
        CancellationToken cancellationToken)
    {
        var admin = await RequireAdministratorAsync(context, db, antiforgery,
            critical: true, cancellationToken);
        if (admin.Error is not null)
        {
            return admin.Error;
        }
        var client = await db.OidcClients.SingleOrDefaultAsync(
            c => c.ClientId == clientId, cancellationToken);
        if (client is null || client.Status != OidcClientStatus.PendingApproval)
        {
            return Results.NotFound();
        }
        string? secret = null;
        if (client.ClientType != OidcClientType.CredentialedSpa)
        {
            secret = NewClientSecret();
            client.SecretVerifier = SecretVerifier(secret);
        }
        client.Status = OidcClientStatus.Active;
        SecurityAudit.Record(db, "client-registration", "approved",
            accountId: admin.Account!.Id, actor: admin.Account.Subject,
            targetType: "oidc-client", targetId: client.ClientId);
        await db.SaveChangesAsync(cancellationToken);
        await SyncApplicationAsync(db, applications, client, secret, cancellationToken);
        // The secret is shown exactly once, in this response only.
        return await PortalAsync(context, db, new IssuerOptions(), cancellationToken,
            notice: $"Client {client.ClientId} approved.", shownSecret: secret);
    }

    private static async Task<IResult> ClientStatusAsync(
        HttpContext context, AuthGatewayDbContext db, IAntiforgery antiforgery,
        IOpenIddictApplicationManager? applications, string clientId,
        OidcClientStatus status, CancellationToken cancellationToken)
    {
        var admin = await RequireAdministratorAsync(context, db, antiforgery,
            critical: true, cancellationToken);
        if (admin.Error is not null)
        {
            return admin.Error;
        }
        var client = await db.OidcClients.SingleOrDefaultAsync(
            c => c.ClientId == clientId, cancellationToken);
        if (client is null)
        {
            return Results.NotFound();
        }
        client.Status = status;
        SecurityAudit.Record(db, "client-registration",
            status.ToString().ToLowerInvariant(),
            accountId: admin.Account!.Id, actor: admin.Account.Subject,
            targetType: "oidc-client", targetId: client.ClientId);
        await db.SaveChangesAsync(cancellationToken);
        if (applications is not null && status == OidcClientStatus.Active)
        {
            await SyncApplicationAsync(db, applications, client, null, cancellationToken);
        }
        return Results.Redirect("/admin");
    }

    private static async Task<IResult> BlockClientAsync(
        HttpContext context, AuthGatewayDbContext db, IAntiforgery antiforgery,
        IOpenIddictApplicationManager applications, IOpenIddictTokenManager tokens,
        string clientId, CancellationToken cancellationToken)
    {
        var admin = await RequireAdministratorAsync(context, db, antiforgery,
            critical: true, cancellationToken);
        if (admin.Error is not null)
        {
            return admin.Error;
        }
        var client = await db.OidcClients.SingleOrDefaultAsync(
            c => c.ClientId == clientId, cancellationToken);
        if (client is null)
        {
            return Results.NotFound();
        }
        // Block revokes access (items 3 and 5): grants and refresh families
        // die now; the domain status also stops authorize and token.
        var now = DateTimeOffset.UtcNow;
        var grants = await db.ClientGrants
            .Where(g => g.OidcClientId == client.Id && g.State != GrantState.Revoked)
            .ToListAsync(cancellationToken);
        foreach (var grant in grants)
        {
            grant.State = GrantState.Revoked;
            grant.RevokedAt = now;
        }
        var grantIds = grants.Select(g => g.Id).ToList();
        var families = await db.RefreshTokenFamilies
            .Where(f => grantIds.Contains(f.ClientGrantId) && f.State == RefreshFamilyState.Active)
            .ToListAsync(cancellationToken);
        foreach (var family in families)
        {
            family.State = RefreshFamilyState.Revoked;
            family.RevokedAt = now;
        }
        client.Status = OidcClientStatus.Blocked;
        db.RevocationEvents.Add(new RevocationEvent
        {
            EventType = "client-blocked", Scope = "client",
            Actor = admin.Account!.Subject, AffectedRecordIds = client.ClientId
        });
        SecurityAudit.Record(db, "client-registration", "blocked",
            accountId: admin.Account.Id, actor: admin.Account.Subject,
            targetType: "oidc-client", targetId: client.ClientId);
        await db.SaveChangesAsync(cancellationToken);
        var application = await applications.FindByClientIdAsync(client.ClientId, cancellationToken);
        if (application is not null)
        {
            await foreach (var token in tokens.FindByApplicationIdAsync(
                               await applications.GetIdAsync(application, cancellationToken) ?? string.Empty,
                               cancellationToken))
            {
                await tokens.TryRevokeAsync(token, cancellationToken);
            }
        }
        return Results.Redirect("/admin");
    }

    private static async Task<IResult> RotateSecretAsync(
        HttpContext context, AuthGatewayDbContext db, IAntiforgery antiforgery,
        IOpenIddictApplicationManager applications, string clientId,
        CancellationToken cancellationToken)
    {
        var admin = await RequireAdministratorAsync(context, db, antiforgery,
            critical: true, cancellationToken);
        if (admin.Error is not null)
        {
            return admin.Error;
        }
        var client = await db.OidcClients.SingleOrDefaultAsync(
            c => c.ClientId == clientId, cancellationToken);
        if (client is null || client.ClientType == OidcClientType.CredentialedSpa ||
            client.Status != OidcClientStatus.Active)
        {
            return Results.NotFound();
        }
        var secret = NewClientSecret();
        client.PreviousSecretVerifier = client.SecretVerifier;
        client.PreviousSecretExpiresAt = DateTimeOffset.UtcNow.AddMinutes(10);
        client.SecretVerifier = SecretVerifier(secret);
        SecurityAudit.Record(db, "client-secret", "rotated",
            accountId: admin.Account!.Id, actor: admin.Account.Subject,
            targetType: "oidc-client", targetId: client.ClientId);
        await db.SaveChangesAsync(cancellationToken);
        await SyncApplicationAsync(db, applications, client, secret, cancellationToken);
        return await PortalAsync(context, db, new IssuerOptions(), cancellationToken,
            notice: $"Secret rotated for {client.ClientId}. The previous secret stops working now.",
            shownSecret: secret);
    }

    private static async Task<IResult> OfflineAccessAsync(
        HttpContext context, AuthGatewayDbContext db, IAntiforgery antiforgery,
        IOpenIddictApplicationManager applications, string clientId,
        CancellationToken cancellationToken)
    {
        var admin = await RequireAdministratorAsync(context, db, antiforgery,
            critical: true, cancellationToken);
        if (admin.Error is not null)
        {
            return admin.Error;
        }
        var form = await context.Request.ReadFormAsync(cancellationToken);
        var credentialed = form["credentialed"].FirstOrDefault() == "true";
        var client = await db.OidcClients.SingleOrDefaultAsync(
            c => c.ClientId == clientId, cancellationToken);
        if (client is null)
        {
            return Results.NotFound();
        }
        if (credentialed && client.ClientType == OidcClientType.CredentialedSpa)
        {
            // SPA fine conditions are undecided (item 3): no offline access
            // for a browser client until they are decided.
            return Results.BadRequest("Offline access is not available for SPA clients.");
        }
        client.OfflineAccessCredentialed = credentialed;
        SecurityAudit.Record(db, "client-offline-access",
            credentialed ? "credentialed" : "revoked",
            accountId: admin.Account!.Id, actor: admin.Account.Subject,
            targetType: "oidc-client", targetId: client.ClientId);
        await db.SaveChangesAsync(cancellationToken);
        if (client.Status == OidcClientStatus.Active)
        {
            await SyncApplicationAsync(db, applications, client, null, cancellationToken);
        }
        return Results.Redirect("/admin");
    }

    private static async Task<IResult> ClientProvidersAsync(
        HttpContext context, AuthGatewayDbContext db, IAntiforgery antiforgery,
        string clientId, CancellationToken cancellationToken)
    {
        var admin = await RequireAdministratorAsync(context, db, antiforgery,
            critical: true, cancellationToken);
        if (admin.Error is not null)
        {
            return admin.Error;
        }
        var form = await context.Request.ReadFormAsync(cancellationToken);
        var selected = form["provider"].Where(v => v is not null)
            .Select(v => v!).ToHashSet(StringComparer.Ordinal);
        var client = await db.OidcClients.SingleOrDefaultAsync(
            c => c.ClientId == clientId, cancellationToken);
        if (client is null)
        {
            return Results.NotFound();
        }
        var providers = await db.Providers.ToListAsync(cancellationToken);
        var policies = await db.ClientProviderPolicies
            .Where(p => p.OidcClientId == client.Id).ToListAsync(cancellationToken);
        foreach (var provider in providers)
        {
            var allowed = selected.Contains(provider.ProviderKey);
            var policy = policies.FirstOrDefault(p => p.ProviderId == provider.Id);
            if (policy is null)
            {
                db.ClientProviderPolicies.Add(new ClientProviderPolicy
                {
                    OidcClientId = client.Id, ProviderId = provider.Id, Allowed = allowed
                });
            }
            else if (policy.Allowed != allowed)
            {
                policy.Allowed = allowed;
                policy.PolicyVersion++;
            }
        }
        SecurityAudit.Record(db, "client-provider-allowlist", "updated",
            accountId: admin.Account!.Id, actor: admin.Account.Subject,
            targetType: "oidc-client", targetId: client.ClientId,
            safeMetadata: string.Join(' ', selected.OrderBy(k => k, StringComparer.Ordinal)));
        await db.SaveChangesAsync(cancellationToken);
        return Results.Redirect("/admin");
    }

    private static async Task<IResult> AssignmentAsync(
        HttpContext context, AuthGatewayDbContext db, IAntiforgery antiforgery,
        string clientId, CancellationToken cancellationToken)
    {
        var admin = await RequireAdministratorAsync(context, db, antiforgery,
            critical: true, cancellationToken);
        if (admin.Error is not null)
        {
            return admin.Error;
        }
        var form = await context.Request.ReadFormAsync(cancellationToken);
        var subject = (form["subject"].FirstOrDefault() ?? string.Empty).Trim();
        var assign = form["action"].FirstOrDefault() == "assign";
        var client = await db.OidcClients.SingleOrDefaultAsync(
            c => c.ClientId == clientId, cancellationToken);
        var account = await db.Accounts.SingleOrDefaultAsync(
            a => a.Subject == subject, cancellationToken);
        if (client is null || account is null)
        {
            return Results.NotFound();
        }
        var assignment = await db.ClientAssignments.SingleOrDefaultAsync(
            a => a.AccountId == account.Id && a.OidcClientId == client.Id, cancellationToken);
        if (assignment is null)
        {
            assignment = new ClientAssignment
            {
                AccountId = account.Id, OidcClientId = client.Id, Source = "admin-portal"
            };
            db.ClientAssignments.Add(assignment);
        }
        assignment.Status = assign ? AssignmentStatus.Active : AssignmentStatus.Revoked;
        assignment.RevokedAt = assign ? null : DateTimeOffset.UtcNow;
        SecurityAudit.Record(db, "client-assignment", assign ? "assigned" : "revoked",
            accountId: admin.Account!.Id, actor: admin.Account.Subject,
            targetType: "oidc-client", targetId: client.ClientId,
            safeMetadata: subject);
        await db.SaveChangesAsync(cancellationToken);
        return Results.Redirect("/admin");
    }

    // ----- providers ---------------------------------------------------

    private static async Task<IResult> CreateProviderAsync(
        HttpContext context, AuthGatewayDbContext db, IAntiforgery antiforgery,
        ProviderSecretProtector secrets, bool isDevelopment, CancellationToken cancellationToken)
    {
        var admin = await RequireAdministratorAsync(context, db, antiforgery,
            critical: true, cancellationToken);
        if (admin.Error is not null)
        {
            return admin.Error;
        }
        var form = await context.Request.ReadFormAsync(cancellationToken);
        var key = (form["key"].FirstOrDefault() ?? string.Empty).Trim();
        var displayName = (form["displayName"].FirstOrDefault() ?? string.Empty).Trim();
        var issuer = (form["issuer"].FirstOrDefault() ?? string.Empty).Trim();
        var providerClientId = (form["clientId"].FirstOrDefault() ?? string.Empty).Trim();
        var secret = form["secret"].FirstOrDefault() ?? string.Empty;
        if (!ProviderUriPolicy.IsValidProviderKey(key) || displayName.Length is 0 or > 200 ||
            providerClientId.Length is 0 or > 512 || secret.Length is 0 or > 4096)
        {
            return Results.BadRequest("Invalid provider instance.");
        }
        string normalizedIssuer;
        try
        {
            normalizedIssuer = ProviderUriPolicy.ValidateIssuerUri(issuer, isDevelopment);
        }
        catch (InvalidOperationException exception)
        {
            return Results.BadRequest(exception.Message);
        }
        if (await db.Providers.AnyAsync(p => p.ProviderKey == key, cancellationToken))
        {
            return Results.Conflict("Provider key already exists.");
        }
        db.Providers.Add(new Provider
        {
            ProviderKey = key,
            DisplayName = displayName,
            Issuer = normalizedIssuer,
            ProtocolType = "oidc",
            ClientId = providerClientId,
            Scopes = ProviderRegistry.NormalizeScopes(form["scopes"].FirstOrDefault()),
            State = ProviderState.Disabled,
            EncryptedSecret = secrets.Protect(secret)
        });
        SecurityAudit.Record(db, "provider", "registered",
            accountId: admin.Account!.Id, actor: admin.Account.Subject,
            targetType: "provider", targetId: key);
        await db.SaveChangesAsync(cancellationToken);
        return Results.Redirect("/admin");
    }

    private static async Task<IResult> TestProviderAsync(
        HttpContext context, AuthGatewayDbContext db, IAntiforgery antiforgery,
        OidcProviderAdapter adapter, string providerKey, CancellationToken cancellationToken)
    {
        var admin = await RequireAdministratorAsync(context, db, antiforgery,
            critical: true, cancellationToken);
        if (admin.Error is not null)
        {
            return admin.Error;
        }
        var provider = await db.Providers.SingleOrDefaultAsync(
            p => p.ProviderKey == providerKey, cancellationToken);
        if (provider is null)
        {
            return Results.NotFound();
        }
        string outcome;
        try
        {
            await adapter.DiscoverAsync(provider, cancellationToken);
            outcome = "success";
        }
        catch (Exception exception) when (exception is InvalidOperationException
                                              or HttpRequestException or TaskCanceledException)
        {
            outcome = "failed";
        }
        provider.LastTestedAt = DateTimeOffset.UtcNow;
        provider.LastTestOutcome = outcome;
        SecurityAudit.Record(db, "provider-test", outcome,
            accountId: admin.Account!.Id, actor: admin.Account.Subject,
            targetType: "provider", targetId: providerKey);
        await db.SaveChangesAsync(cancellationToken);
        return await PortalAsync(context, db, new IssuerOptions(), cancellationToken,
            notice: $"Provider {providerKey} discovery test: {outcome}.");
    }

    private static async Task<IResult> ProviderStateAsync(
        HttpContext context, AuthGatewayDbContext db, IAntiforgery antiforgery,
        string providerKey, bool enable, CancellationToken cancellationToken)
    {
        var admin = await RequireAdministratorAsync(context, db, antiforgery,
            critical: true, cancellationToken);
        if (admin.Error is not null)
        {
            return admin.Error;
        }
        var provider = await db.Providers.SingleOrDefaultAsync(
            p => p.ProviderKey == providerKey, cancellationToken);
        if (provider is null)
        {
            return Results.NotFound();
        }
        if (enable && provider.LastTestOutcome != "success")
        {
            // Test before enabling (item 7).
            return Results.BadRequest("Test the provider discovery successfully before enabling it.");
        }
        provider.State = enable ? ProviderState.Enabled : ProviderState.Disabled;
        SecurityAudit.Record(db, "provider", enable ? "enabled" : "disabled",
            accountId: admin.Account!.Id, actor: admin.Account.Subject,
            targetType: "provider", targetId: providerKey);
        await db.SaveChangesAsync(cancellationToken);
        return Results.Redirect("/admin");
    }

    private static async Task<IResult> ProviderSecretAsync(
        HttpContext context, AuthGatewayDbContext db, IAntiforgery antiforgery,
        ProviderSecretProtector secrets, string providerKey, CancellationToken cancellationToken)
    {
        var admin = await RequireAdministratorAsync(context, db, antiforgery,
            critical: true, cancellationToken);
        if (admin.Error is not null)
        {
            return admin.Error;
        }
        var form = await context.Request.ReadFormAsync(cancellationToken);
        var secret = form["secret"].FirstOrDefault() ?? string.Empty;
        var provider = await db.Providers.SingleOrDefaultAsync(
            p => p.ProviderKey == providerKey, cancellationToken);
        if (provider is null || secret.Length is 0 or > 4096)
        {
            return Results.BadRequest();
        }
        provider.EncryptedSecret = secrets.Protect(secret);
        // A replaced secret must be tested again before the instance can be
        // (re-)enabled; disabling until then fails closed.
        provider.State = ProviderState.Disabled;
        provider.LastTestedAt = null;
        provider.LastTestOutcome = null;
        SecurityAudit.Record(db, "provider-secret", "rotated",
            accountId: admin.Account!.Id, actor: admin.Account.Subject,
            targetType: "provider", targetId: providerKey);
        await db.SaveChangesAsync(cancellationToken);
        return Results.Redirect("/admin");
    }

    // ----- administrators ----------------------------------------------

    private static async Task<IResult> AdministratorAsync(
        HttpContext context, AuthGatewayDbContext db, IAntiforgery antiforgery,
        CancellationToken cancellationToken)
    {
        var admin = await RequireAdministratorAsync(context, db, antiforgery,
            critical: true, cancellationToken);
        if (admin.Error is not null)
        {
            return admin.Error;
        }
        var form = await context.Request.ReadFormAsync(cancellationToken);
        var subject = (form["subject"].FirstOrDefault() ?? string.Empty).Trim();
        var grant = form["action"].FirstOrDefault() == "grant";
        var account = await db.Accounts.SingleOrDefaultAsync(
            a => a.Subject == subject, cancellationToken);
        if (account is null)
        {
            return Results.NotFound();
        }
        if (grant && account.Status != AccountStatus.Active)
        {
            return Results.BadRequest("Only an active account can be administrator.");
        }
        if (!grant && account.IsAdministrator &&
            await db.Accounts.CountAsync(a => a.IsAdministrator, cancellationToken) <= 1)
        {
            // The last administrator is never removed through the portal;
            // break-glass is a separate controlled procedure (item 8D).
            return Results.BadRequest("The last administrator cannot be revoked.");
        }
        account.IsAdministrator = grant;
        account.AdministratorGrantedAt = grant ? DateTimeOffset.UtcNow : null;
        SecurityAudit.Record(db, "administrator-role", grant ? "granted" : "revoked",
            accountId: admin.Account!.Id, actor: admin.Account.Subject,
            targetType: "account", targetId: subject);
        await db.SaveChangesAsync(cancellationToken);
        return Results.Redirect("/admin");
    }

    // ----- helpers -----------------------------------------------------

    private sealed record AdminCheck(Account? Account, IResult? Error);

    private static async Task<AdminCheck> RequireAdministratorAsync(
        HttpContext context, AuthGatewayDbContext db, IAntiforgery antiforgery,
        bool critical, CancellationToken cancellationToken)
    {
        if (!await IsAntiforgeryValidAsync(context, antiforgery))
        {
            return new AdminCheck(null, Results.BadRequest());
        }
        var resolved = await CentralSession.ResolveAsync(context, db, cancellationToken);
        if (resolved is null)
        {
            return new AdminCheck(null,
                Results.Redirect("/login?returnUrl=" + Uri.EscapeDataString("/admin")));
        }
        var (account, session, _) = resolved.Value;
        if (!account.IsAdministrator || account.Status != AccountStatus.Active)
        {
            SecurityAudit.Record(db, "admin-portal", "denied",
                accountId: account.Id, actor: account.Subject);
            await db.SaveChangesAsync(cancellationToken);
            return new AdminCheck(null, Results.StatusCode(StatusCodes.Status403Forbidden));
        }
        if (critical &&
            DateTimeOffset.UtcNow - session.AuthenticatedAt > CriticalAuthenticationAge)
        {
            // Step-up (item 8A): critical configuration needs authentication
            // at most 5 minutes old; signing in again replaces the session.
            return new AdminCheck(null,
                Results.Redirect("/login?returnUrl=" + Uri.EscapeDataString("/admin")));
        }
        return new AdminCheck(account, null);
    }

    /// <summary>
    /// Mirrors the domain client into the OpenIddict application store (the
    /// protocol registration; the domain record stays source of truth for
    /// status and credentialing, item 11C).
    /// </summary>
    private static async Task SyncApplicationAsync(
        AuthGatewayDbContext db, IOpenIddictApplicationManager applications,
        OidcClient client, string? plainSecret, CancellationToken cancellationToken)
    {
        var redirects = await db.ClientRedirectUris.AsNoTracking()
            .Where(r => r.OidcClientId == client.Id).ToListAsync(cancellationToken);
        var descriptor = new OpenIddictApplicationDescriptor
        {
            ClientId = client.ClientId,
            DisplayName = client.DisplayName,
            ClientType = client.ClientType == OidcClientType.CredentialedSpa
                ? ClientTypes.Public
                : ClientTypes.Confidential,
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
        };
        if (client.OfflineAccessCredentialed)
        {
            descriptor.Permissions.Add(Permissions.GrantTypes.RefreshToken);
            descriptor.Permissions.Add(Permissions.Prefixes.Scope + Scopes.OfflineAccess);
        }
        foreach (var redirect in redirects.Where(r => r.Kind == "redirect"))
        {
            descriptor.RedirectUris.Add(new Uri(redirect.ExactUri));
        }
        foreach (var redirect in redirects.Where(r => r.Kind == "post_logout"))
        {
            descriptor.PostLogoutRedirectUris.Add(new Uri(redirect.ExactUri));
        }
        var application = await applications.FindByClientIdAsync(client.ClientId, cancellationToken);
        if (plainSecret is not null)
        {
            descriptor.ClientSecret = plainSecret;
        }
        else if (application is not null)
        {
            // Preserve the stored (hashed) secret when only metadata changes.
            var existing = new OpenIddictApplicationDescriptor();
            await applications.PopulateAsync(existing, application, cancellationToken);
            descriptor.ClientSecret = existing.ClientSecret;
        }
        if (application is null)
        {
            await applications.CreateAsync(descriptor, cancellationToken);
        }
        else
        {
            await applications.UpdateAsync(application, descriptor, cancellationToken);
        }
    }

    private static string NewClientSecret() =>
        Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(32));

    private static string SecretVerifier(string secret)
    {
        var salt = RandomNumberGenerator.GetBytes(16);
        var hash = Rfc2898DeriveBytes.Pbkdf2(
            secret, salt, iterations: 100_000, HashAlgorithmName.SHA256, outputLength: 32);
        return $"pbkdf2-sha256$100000${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
    }

    private static bool IsValidClientId(string clientId) =>
        clientId.Length is >= 3 and <= 128 &&
        clientId.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_' or '.');

    private static List<string> ParseUris(string? value) =>
        (value ?? string.Empty)
            .Split(['\n', '\r', ','], StringSplitOptions.RemoveEmptyEntries)
            .Select(uri => uri.Trim()).Where(uri => uri.Length > 0)
            .Distinct(StringComparer.Ordinal).ToList();

    private static void ValidateClientUri(string value, bool isDevelopment)
    {
        // Exact allowlist entries only (item 5): HTTPS, no wildcards, no
        // fragment, no user info. Loopback HTTP is Development-only.
        if (value.Contains('*') ||
            !Uri.TryCreate(value, UriKind.Absolute, out var uri) ||
            !string.IsNullOrEmpty(uri.Fragment) || !string.IsNullOrEmpty(uri.UserInfo))
        {
            throw new InvalidOperationException($"Redirect URI '{value}' is not an exact absolute URI.");
        }
        var loopback = ProviderUriPolicy.IsLoopbackHost(uri.Host);
        if (uri.Scheme != Uri.UriSchemeHttps &&
            !(isDevelopment && uri.Scheme == Uri.UriSchemeHttp && loopback))
        {
            throw new InvalidOperationException(
                $"Redirect URI '{value}' must use HTTPS (loopback HTTP is Development-only).");
        }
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

    private static string ClientIp(HttpContext context) =>
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown";

    private static string Enc(string value) => WebUtility.HtmlEncode(value);

    private static string AntiforgeryField(HttpContext context)
    {
        var antiforgery = context.RequestServices.GetRequiredService<IAntiforgery>();
        var tokens = antiforgery.GetAndStoreTokens(context);
        return $"<input type=\"hidden\" name=\"{tokens.FormFieldName}\" " +
               $"value=\"{Enc(tokens.RequestToken ?? string.Empty)}\">";
    }

    private static IResult Page(HttpContext context, string title, string body) =>
        Results.Content($"""
            <!doctype html>
            <html lang="en">
            <head><meta charset="utf-8"><title>{Enc(title)} - Auth-Gateway</title></head>
            <body><main>{body}</main></body>
            </html>
            """, "text/html; charset=utf-8");
}
