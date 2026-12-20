using System.Security.Claims;
using AuthGateway.Domain;
using AuthGateway.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;
using OpenIddict.Abstractions;
using OpenIddict.Server;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace AuthGateway.Issuer;

public static class TokenResourceContext
{
    public static string? FromPrincipal(ClaimsPrincipal principal)
    {
        ArgumentNullException.ThrowIfNull(principal);
        var resources = principal.GetResources()
            .Where(resource => !string.IsNullOrWhiteSpace(resource))
            .Distinct(StringComparer.Ordinal)
            .OrderBy(resource => resource, StringComparer.Ordinal)
            .ToArray();

        if (resources.Length == 0)
        {
            return null;
        }

        var value = string.Join("\n", resources);
        return value.Length <= 512 ? value : null;
    }
}

/// <summary>
/// Persists the internal session/grant relationship immediately after
/// OpenIddict creates a token entry. The caller's request transaction makes
/// the association atomic with the protocol token entry.
/// </summary>
public sealed class TokenEntryAssociationHandler : IOpenIddictServerHandler<OpenIddictServerEvents.GenerateTokenContext>
{
    private readonly AuthGatewayDbContext _db;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public TokenEntryAssociationHandler(
        AuthGatewayDbContext db,
        IHttpContextAccessor httpContextAccessor)
    {
        _db = db ?? throw new ArgumentNullException(nameof(db));
        _httpContextAccessor = httpContextAccessor ??
            throw new ArgumentNullException(nameof(httpContextAccessor));
    }

    public const string OpSessionIdItemKey = "AuthGateway.TokenAssociation.OpSessionId";
    public const string ClientGrantIdItemKey = "AuthGateway.TokenAssociation.ClientGrantId";

    public async ValueTask HandleAsync(OpenIddictServerEvents.GenerateTokenContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var principal = context.Principal;
        var tokenEntryId = principal.GetTokenId();
        var subject = principal.FindFirstValue(Claims.Subject);
        var clientId = context.ClientId;
        var httpContext = _httpContextAccessor.HttpContext;

        if (string.IsNullOrWhiteSpace(tokenEntryId) ||
            string.IsNullOrWhiteSpace(subject) ||
            string.IsNullOrWhiteSpace(clientId) ||
            httpContext is null ||
            !httpContext.Items.TryGetValue(OpSessionIdItemKey, out var sessionValue) ||
            sessionValue is not Guid sessionId ||
            !httpContext.Items.TryGetValue(ClientGrantIdItemKey, out var grantValue) ||
            grantValue is not Guid grantId)
        {
            throw new InvalidOperationException(
                $"Cannot associate OpenIddict token type '{context.TokenType}'; token ID, subject, client and request-scoped session/grant context are required.");
        }

        var cancellationToken = httpContext.RequestAborted;
        var session = await _db.OpSessions.SingleOrDefaultAsync(
            item => item.Id == sessionId, cancellationToken);
        var grant = await _db.ClientGrants.SingleOrDefaultAsync(
            item => item.Id == grantId, cancellationToken);

        if (session is null || grant is null ||
            session.AccountId != grant.AccountId)
        {
            throw new InvalidOperationException(
                "Cannot associate an OpenIddict token entry with the request's OP session and client grant.");
        }

        var account = await _db.Accounts.SingleOrDefaultAsync(
            item => item.Id == session.AccountId, cancellationToken);
        var client = await _db.OidcClients.SingleOrDefaultAsync(
            item => item.Id == grant.OidcClientId, cancellationToken);

        if (account is null || client is null ||
            !string.Equals(account.Subject, subject, StringComparison.Ordinal) ||
            !string.Equals(client.ClientId, clientId, StringComparison.Ordinal) ||
            grant.State is not (GrantState.Active or GrantState.Narrowed) ||
            grant.ExpiresAt is { } grantExpiry && grantExpiry <= DateTimeOffset.UtcNow)
        {
            throw new InvalidOperationException(
                "Cannot associate an OpenIddict token entry with a matching active account/client grant.");
        }

        Guid? familyId = null;
        if (string.Equals(context.TokenType, TokenTypeIdentifiers.RefreshToken, StringComparison.Ordinal))
        {
            var resource = TokenResourceContext.FromPrincipal(principal);
            if (resource is null)
            {
                throw new InvalidOperationException(
                    "A refresh token cannot be issued without a canonical resource context.");
            }

            var family = await _db.RefreshTokenFamilies.SingleOrDefaultAsync(
                item => item.ClientGrantId == grant.Id &&
                        item.OpSessionId == session.Id &&
                        item.Resource == resource &&
                        item.State == RefreshFamilyState.Active,
                cancellationToken);

            if (family is null || family.AbsoluteExpiresAt <= DateTimeOffset.UtcNow)
            {
                throw new InvalidOperationException(
                    "A refresh token cannot be issued without its active resource-specific family.");
            }

            familyId = family.Id;
        }

        var existing = await _db.TokenEntryAssociations.SingleOrDefaultAsync(
            item => item.OpenIddictTokenEntryId == tokenEntryId,
            cancellationToken);
        if (existing is not null)
        {
            if (existing.OpSessionId != session.Id ||
                existing.ClientGrantId != grant.Id ||
                existing.RefreshTokenFamilyId != familyId)
            {
                throw new InvalidOperationException(
                    "An OpenIddict token entry is already associated with a different session, grant or family.");
            }

            return;
        }

        _db.TokenEntryAssociations.Add(new TokenEntryAssociation
        {
            OpenIddictTokenEntryId = tokenEntryId,
            OpSessionId = session.Id,
            ClientGrantId = grant.Id,
            RefreshTokenFamilyId = familyId,
            TokenType = context.TokenType,
            ExpiresAt = principal.GetExpirationDate()
        });

        await _db.SaveChangesAsync(cancellationToken);
    }
}
