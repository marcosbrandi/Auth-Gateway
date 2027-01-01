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

- The default threshold is `now - 90 days`, passed to OpenIddict's `IOpenIddictTokenManager.PruneAsync`. The cutoff is based on token **creation date**, not the date of revocation or expiration. This is a limitation of the OpenIddict 7.10.1 pruning contract; the separate security audit event is retained for one year.
- OpenIddict prunes only entries created before the threshold that have a status other than `inactive` or `valid`, are attached to an authorization that is no longer valid, or are expired. The threshold alone does not delete a valid, unexpired token entry.
- After OpenIddict pruning completes, Auth-Gateway selects associations whose token-entry ID no longer exists and deletes at most `associationBatchSize` rows.
- Association batch size must be between 1 and 500.
- Associations are never deleted while their OpenIddict token entries still exist. If token pruning succeeds but association deletion fails, orphan rows remain harmlessly and a later invocation can remove them.
- Repeated invocations are idempotent. The service logs counts and the supplied threshold only; it does not log bearer tokens, raw `sid` or `sub`.

## Deliberate limits

- Configuration is under `Issuer:TokenEntryCleanup`: `Enabled` (default `true`), `RetentionDays` (default/minimum `90`, maximum `3650`), `AssociationBatchSize` (default `500`, maximum `500`) and `RunAtUtc` (default `02:00:00`). Environment-variable examples use `Issuer__TokenEntryCleanup__RetentionDays`, etc. The worker is PostgreSQL-only; it skips non-PostgreSQL stores.
- The approved 180-day retention for `RefreshTokenRecords`/historical `RefreshTokenFamilies` is not automated by this worker yet. A separate FK-safe cleanup must preserve replay detection for the full window and use the family terminal timestamp.
- The approved 365-day `SecurityAuditEvents` retention is not automated by this worker yet. Audit cleanup must be implemented separately with bounded batches and exact evidence.
- This operation does not execute migrations or perform production rollout.
- The 90-day OpenIddict token-entry cutoff is an age-from-creation policy, not a guarantee of 90 days after a late revocation. The one-year audit trail is the longer-lived record of security decisions.

## Implementation references

- [ADR-009](../decisions/ADR-009-token-entry-session-association.md) (formerly cited as ADR-006 token-entry; renumbered by DEC-150)
- [OpenIddict 7.10.1 token manager contract](https://github.com/openiddict/openiddict-core/blob/7.10.1/src/OpenIddict.Abstractions/Managers/IOpenIddictTokenManager.cs)
- [OpenIddict 7.10.1 EF Core token store](https://github.com/openiddict/openiddict-core/blob/7.10.1/src/OpenIddict.EntityFrameworkCore/Stores/OpenIddictEntityFrameworkCoreTokenStore.cs)
