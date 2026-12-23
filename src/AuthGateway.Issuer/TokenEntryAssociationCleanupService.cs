using AuthGateway.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OpenIddict.Abstractions;
using OpenIddict.EntityFrameworkCore.Models;

namespace AuthGateway.Issuer;

public sealed record TokenEntryAssociationCleanupResult(
    long TokenEntriesPruned,
    int AssociationsPruned);

/// <summary>
/// Explicit, bounded cleanup for OpenIddict token entries and their domain associations.
/// The caller owns the retention threshold and scheduling policy.
/// </summary>
public sealed class TokenEntryAssociationCleanupService(
    AuthGatewayDbContext db,
    IOpenIddictTokenManager tokens,
    ILogger<TokenEntryAssociationCleanupService> logger)
{
    public const int MaximumAssociationBatchSize = 500;

    public async Task<TokenEntryAssociationCleanupResult> PruneAndDeleteOrphanedAsync(
        DateTimeOffset tokenCreationThreshold,
        int associationBatchSize,
        CancellationToken cancellationToken = default)
    {
        if (associationBatchSize is < 1 or > MaximumAssociationBatchSize)
        {
            throw new ArgumentOutOfRangeException(
                nameof(associationBatchSize),
                $"The association batch size must be between 1 and {MaximumAssociationBatchSize}.");
        }

        // OpenIddict remains the owner of protocol token entries. Its supported
        // pruning API runs before association cleanup so an association is never
        // removed while its token entry still exists for revocation/audit lookup.
        var tokensPruned = await tokens.PruneAsync(tokenCreationThreshold, cancellationToken);

        var orphanedAssociationIds = await db.TokenEntryAssociations
            .Where(association => !db.Set<OpenIddictEntityFrameworkCoreToken>()
                .Any(token => token.Id == association.OpenIddictTokenEntryId))
            .OrderBy(association => association.Id)
            .Select(association => association.Id)
            .Take(associationBatchSize)
            .ToListAsync(cancellationToken);

        var associationsPruned = orphanedAssociationIds.Count == 0
            ? 0
            : await db.TokenEntryAssociations
                .Where(association => orphanedAssociationIds.Contains(association.Id))
                .ExecuteDeleteAsync(cancellationToken);

        logger.LogInformation(
            "Token-entry cleanup completed. TokensPruned={TokensPruned}, AssociationsPruned={AssociationsPruned}, TokenCreationThreshold={TokenCreationThreshold}, AssociationBatchSize={AssociationBatchSize}.",
            tokensPruned,
            associationsPruned,
            tokenCreationThreshold,
            associationBatchSize);

        return new TokenEntryAssociationCleanupResult(tokensPruned, associationsPruned);
    }
}
