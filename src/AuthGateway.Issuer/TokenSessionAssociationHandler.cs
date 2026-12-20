using AuthGateway.Domain;
using AuthGateway.Infrastructure;
using Microsoft.EntityFrameworkCore;
using OpenIddict.Abstractions;
using OpenIddict.Server;

namespace AuthGateway.Issuer;

public sealed class TokenSessionAssociationHandler(AuthGatewayDbContext db) :
    IOpenIddictServerHandler<OpenIddictServerEvents.GenerateTokenContext>
{
    public async ValueTask HandleAsync(OpenIddictServerEvents.GenerateTokenContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var principal = context.Principal ?? throw new InvalidOperationException("Missing token principal.");
        var tokenEntryId = principal.GetTokenId();
        var sessionId = principal.FindFirst("sid")?.Value;
        var subject = principal.GetClaim(OpenIddictConstants.Claims.Subject);
        var clientId = context.ClientId;
        var expiration = principal.GetExpirationDate();
        var resources = principal.GetResources().Distinct(StringComparer.Ordinal).ToArray();
        if (string.IsNullOrWhiteSpace(tokenEntryId) || string.IsNullOrWhiteSpace(sessionId) ||
            string.IsNullOrWhiteSpace(subject) || string.IsNullOrWhiteSpace(clientId) ||
            expiration is null || resources.Length != 1)
            throw new InvalidOperationException("Token issuance requires exact token, session, subject, client, resource and expiry.");

        var resource = resources[0];
        var now = DateTimeOffset.UtcNow;
        var session = await db.OpSessions.SingleOrDefaultAsync(
            s => s.SessionIdHash == CentralSession.Hash(sessionId) &&
                 s.State == OpSessionState.Active && now < s.IdleExpiresAt && now < s.AbsoluteExpiresAt);
        if (session is null) throw new InvalidOperationException("The OP session is not active or cannot be resolved.");

        var account = await db.Accounts.SingleOrDefaultAsync(
            a => a.Id == session.AccountId && a.Subject == subject &&
                 (a.Status == AccountStatus.Active || a.Status == AccountStatus.Pending));
        var client = await db.OidcClients.SingleOrDefaultAsync(
            c => c.ClientId == clientId && c.Status == OidcClientStatus.Active);
        if (account is null || client is null || resource != client.ClientId)
            throw new InvalidOperationException("The account, client or canonical resource context is inconsistent.");

        var grant = await db.ClientGrants.SingleOrDefaultAsync(
            g => g.AccountId == account.Id && g.OidcClientId == client.Id &&
                 (g.State == GrantState.Active || g.State == GrantState.Narrowed));
        if (grant is null) throw new InvalidOperationException("The client grant could not be resolved.");

        Guid? familyId = null;
        if (context.TokenType == OpenIddictConstants.TokenTypeIdentifiers.RefreshToken)
        {
            var family = await db.RefreshTokenFamilies.SingleOrDefaultAsync(
                f => f.ClientGrantId == grant.Id && f.OpSessionId == session.Id &&
                     f.Resource == resource && f.State == RefreshFamilyState.Active &&
                     now < f.AbsoluteExpiresAt);
            if (family is null) throw new InvalidOperationException("The exact active refresh family could not be resolved.");
            familyId = family.Id;
        }
        else if (context.TokenType is not (
            OpenIddictConstants.TokenTypeIdentifiers.Private.AuthorizationCode or
            OpenIddictConstants.TokenTypeIdentifiers.AccessToken or
            OpenIddictConstants.TokenTypeIdentifiers.IdentityToken))
            throw new InvalidOperationException($"Unsupported token type '{context.TokenType}'.");

        var existing = await db.TokenSessionAssociations.SingleOrDefaultAsync(a => a.TokenEntryId == tokenEntryId);
        if (existing is not null)
        {
            if (existing.OpSessionId == session.Id && existing.OidcClientId == client.Id &&
                existing.ClientGrantId == grant.Id && existing.RefreshTokenFamilyId == familyId &&
                existing.Resource == resource && existing.TokenType == context.TokenType &&
                existing.ExpiresAt == expiration.Value) return;
            throw new InvalidOperationException("The token entry is already associated with a different session or family.");
        }

        db.TokenSessionAssociations.Add(new TokenSessionAssociation
        {
            TokenEntryId = tokenEntryId, OpSessionId = session.Id, OidcClientId = client.Id,
            ClientGrantId = grant.Id, RefreshTokenFamilyId = familyId, Resource = resource,
            TokenType = context.TokenType, ExpiresAt = expiration.Value
        });
        await db.SaveChangesAsync();
    }
}
