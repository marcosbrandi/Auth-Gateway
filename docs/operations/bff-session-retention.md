# BFF expired-session retention and cleanup

## Ownership and scheduling

The BFF persistence adapter exposes an explicit bounded cleanup operation. It does not start a hosted service, timer, background worker or scheduler. Each consumer owns the execution schedule, operational alerting, and the retention policy approved for its deployment.

Run cleanup from a consumer-controlled maintenance job or scheduled task using the consumer's normal application identity and database connection. Do not run it as part of request handling or application startup.

## Eligibility

A session is eligible when either `IdleExpiresAt` or `AbsoluteExpiresAt` is at or before the supplied UTC cutoff.

The adapter preserves:
- sessions whose refresh lease is still live;
- sessions with a refresh dispatch marker, because the issuer may have consumed a one-time refresh token and the outcome may be ambiguous;
- malformed/incomplete lease state where an owner exists but no lease expiry is recorded;
- any session whose expiry boundaries are still in the future.

A stale pre-dispatch lease whose lease expiry is already at/before the cutoff may be cleaned because the durable dispatch marker proves the one-time token was not sent. Revoked sessions remain until their normal idle/absolute expiry; once expired, they may be purged if no ambiguous dispatch marker remains.

Account-link transactions and Back-Channel Logout replay records have a separate bounded cleanup operation. It deletes at most the requested batch size from each table per call and rechecks expiry in the DELETE statement. Account-link transaction consumption independently checks the expiry boundary and atomically deletes only a still-valid transaction; an expired transaction is rejected even if the maintenance cleanup has not run yet. Expired replay-key reuse during a new Back-Channel Logout delivery removes only the expired row for that exact replay key; the request path no longer sweeps the entire replay table.

```csharp
var auxiliary = await sessionStore.DeleteExpiredAuxiliaryRecordsAsync(
    timeProvider.GetUtcNow(), batchSize: 100, cancellationToken);

while (auxiliary.TotalDeleted > 0)
{
    // Apply consumer-specific pacing/metrics between bounded passes.
    auxiliary = await sessionStore.DeleteExpiredAuxiliaryRecordsAsync(
        timeProvider.GetUtcNow(), batchSize: 100, cancellationToken);
}
```

Each call returns separate link-transaction and logout-replay deletion counts. Consumers own cadence, retention policy, pacing and alerting. The package does not start a worker or scheduler.

## Bounded execution

Each call accepts a batch size from 1 through 500 and returns the number of rows actually deleted. Use a modest batch size (for example, 100) and repeat until a call returns zero, with a delay/operational budget between calls as appropriate for the consumer's database.

Example:

```csharp
var now = timeProvider.GetUtcNow();
var deleted = await sessionStore.DeleteExpiredSessionsAsync(
    now, batchSize: 100, cancellationToken);

while (deleted > 0)
{
    // Apply consumer-specific pacing/metrics between batches.
    deleted = await sessionStore.DeleteExpiredSessionsAsync(
        timeProvider.GetUtcNow(), batchSize: 100, cancellationToken);
}
```

The adapter selects a stable, ordered batch and repeats the eligibility predicates in the DELETE statement. If a concurrent request renews a candidate or acquires a live lease after selection, the row is re-evaluated and is not deleted. Multiple cleanup callers may safely compete; each call is bounded, and the database determines which caller deletes a row. PostgreSQL integration coverage holds a row lock after candidate selection, commits a concurrent session renewal, then verifies the waiting DELETE rechecks the new expiry and preserves the renewed session.

The EF adapter has indexes on session idle/absolute expiry, account-link transaction expiry and logout replay expiry. Consumers own their schema and migrations: apply all corresponding index changes through the consumer's migration process before relying on the cleanup queries at scale. The library does not run migrations automatically.

## Validation and limitations

The PostgreSQL integration suite verifies:
- idle expiry and absolute expiry;
- bounded batch counts and repeat-until-empty behavior;
- expired pre-dispatch lease cleanup;
- retention of a live refresh lease;
- retention of an expired dispatched/ambiguous lease;
- retention of incomplete future lease metadata;
- retention of unexpired sessions;
- eventual purge of expired revoked sessions;
- invalid batch-size rejection;
- bounded cleanup of expired account-link transactions and logout replay records, preserving unexpired records.

The adapter does not choose retention durations, schedule execution, expose metrics, or claim a production cleanup SLA. Consumers must choose those operational policies and validate them against their legal, security and recovery requirements.
