# Issuer token-entry retention and cleanup

## Ownership

OpenIddict owns protocol token entries. Auth-Gateway owns the domain associations between token-entry IDs, OP sessions, client grants and refresh families.

The issuer runs a daily cleanup worker at 02:00 UTC by default. The worker uses a PostgreSQL session advisory lock so only one issuer replica performs cleanup at a time. It calls the scoped `TokenEntryAssociationCleanupService` with the configured retention threshold and association batch size.

## Operation

Call:

```csharp
await cleanup.PruneAndDeleteOrphanedAsync(
    tokenCreationThreshold,
    associationBatchSize,
    cancellationToken);
```

- The default threshold is `now - 90 days`, passed to OpenIddict's `IOpenIddictTokenManager.PruneAsync`. The cutoff is based on token **creation date**, not the date of revocation or expiration. This is a limitation of the OpenIddict 7.10.1 pruning contract; security/administration audit events are retained for two years; access logs are retained for one year under their separate operational policy.
- OpenIddict prunes only entries created before the threshold that have a status other than `inactive` or `valid`, are attached to an authorization that is no longer valid, or are expired. The threshold alone does not delete a valid, unexpired token entry.
- After OpenIddict pruning completes, Auth-Gateway selects associations whose token-entry ID no longer exists and deletes at most `associationBatchSize` rows.
- Association batch size must be between 1 and 500.
- Associations are never deleted while their OpenIddict token entries still exist. If token pruning succeeds but association deletion fails, orphan rows remain harmlessly and a later invocation can remove them.
- Repeated invocations are idempotent. The service logs counts and the supplied threshold only; it does not log bearer tokens, raw `sid` or `sub`.

## Deliberate limits

- Configuration is under `Issuer:TokenEntryCleanup`: `Enabled` (default `true`), `RetentionDays` (default/minimum `90`, maximum `3650`), `AssociationBatchSize` (default `500`, maximum `500`) and `RunAtUtc` (default `02:00:00`). Environment-variable examples use `Issuer__TokenEntryCleanup__RetentionDays`, etc. The worker is PostgreSQL-only; it skips non-PostgreSQL stores.
- The approved 180-day retention for `RefreshTokenRecords`/historical `RefreshTokenFamilies` is not automated by this worker yet. A separate FK-safe cleanup must preserve replay detection for the full window and use the family terminal timestamp.
- The owner-approved two-year retention for security/administration `SecurityAuditEvents` is not automated by this worker yet. A separate FK-safe purge/anonymization path must be implemented with bounded batches and exact evidence. Access logs have a separate one-year retention requirement; their storage/retention owner and purge evidence are tracked independently.
- This operation does not execute migrations or perform production rollout.
- The 90-day OpenIddict token-entry cutoff is an age-from-creation policy, not a guarantee of 90 days after a late revocation. The security/administration audit trail is retained for two years; access logs are retained for one year. Neither policy is implemented by this token-entry cleanup worker.

## Implementation references

- [ADR-006](../decisions/ADR-006-token-entry-session-association.md)
- [OpenIddict 7.10.1 token manager contract](https://github.com/openiddict/openiddict-core/blob/7.10.1/src/OpenIddict.Abstractions/Managers/IOpenIddictTokenManager.cs)
- [OpenIddict 7.10.1 EF Core token store](https://github.com/openiddict/openiddict-core/blob/7.10.1/src/OpenIddict.EntityFrameworkCore/Stores/OpenIddictEntityFrameworkCoreTokenStore.cs)
