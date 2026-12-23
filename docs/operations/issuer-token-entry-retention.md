# Issuer token-entry retention and cleanup

## Ownership

OpenIddict owns protocol token entries. Auth-Gateway owns the domain associations between token-entry IDs, OP sessions, client grants and refresh families.

The issuer exposes an explicit cleanup operation through the scoped `TokenEntryAssociationCleanupService`. No hosted scheduler or default retention period is configured.

## Operation

Call:

```csharp
await cleanup.PruneAndDeleteOrphanedAsync(
    tokenCreationThreshold,
    associationBatchSize,
    cancellationToken);
```

- `tokenCreationThreshold` is a caller-supplied creation-date cutoff passed to OpenIddict's `IOpenIddictTokenManager.PruneAsync`. It is not a duration. The caller must derive it from an approved retention policy.
- OpenIddict prunes only entries eligible under its own status, authorization and expiry rules and created before the supplied threshold.
- After OpenIddict pruning completes, Auth-Gateway selects associations whose token-entry ID no longer exists and deletes at most `associationBatchSize` rows.
- Association batch size must be between 1 and 500.
- Associations are never deleted while their OpenIddict token entries still exist. If token pruning succeeds but association deletion fails, orphan rows remain harmlessly and a later invocation can remove them.
- Repeated invocations are idempotent. The service logs counts and the supplied threshold only; it does not log bearer tokens, raw `sid` or `sub`.

## Deliberate limits

- No automatic schedule or default retention duration is selected. Do not call the operation with an arbitrary threshold.
- This operation does not purge `RefreshTokenRecords` or historical `RefreshTokenFamilies`; their retention and replay-detection window require a separate owner decision.
- This operation does not execute migrations or perform production rollout.
- The caller is responsible for choosing a cadence and threshold that preserve the required audit/revocation window.

## Implementation references

- [ADR-006](../decisions/ADR-006-token-entry-session-association.md)
- [OpenIddict 7.10.1 token manager contract](https://github.com/openiddict/openiddict-core/blob/7.10.1/src/OpenIddict.Abstractions/Managers/IOpenIddictTokenManager.cs)
- [OpenIddict 7.10.1 EF Core token store](https://github.com/openiddict/openiddict-core/blob/7.10.1/src/OpenIddict.EntityFrameworkCore/Stores/OpenIddictEntityFrameworkCoreTokenStore.cs)
