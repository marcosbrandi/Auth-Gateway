# BFF Durable Session Store — Conceptual Data Model

**Status:** Decided direction — Owner decisions (2026-12-12, item 9 of the Proposed-contracts review queue, decided one by one) (9A–9D, see the ADR); exact schema/mappings remain Proposed and no schema or migration is approved or authorized.
**Related:** [BFF POC Technical Review](bff-poc-extraction-review.md) and [BFF Public API Contract](bff-public-api-contract.md).

## 1. Scope and ownership

This model describes storage owned by one consuming application deployment. It is not part of the Auth-Gateway central identity database and must not reuse Auth-Gateway's Account, ExternalIdentity, OIDC client, grant or OP-session tables.

Each consumer has an isolated persistence boundary:
- its own database/schema or explicitly isolated tables and database principal;
- its own Data Protection key ring and access policy;
- its own OIDC client registration and client credential;
- its own BFF session records and token-bearing tickets.

Sharing a PostgreSQL server/container is an infrastructure choice, not permission to share tables, credentials or application-level records.

## 2. Logical records (decided direction; exact mappings Proposed)

### 2.1 BffSession

One row represents one authenticated browser session in one consumer.

| Field | Purpose |
|---|---|
| `Id` | Internal database identifier |
| `SessionHandleHash` | SHA-256 hash of the random opaque `ITicketStore` key; unique |
| `ClientId` | Auth-Gateway client registration that owns this session |
| `Issuer` | Exact validated OIDC issuer |
| `Subject` | Opaque validated `sub`, for session correlation only |
| `ProviderSessionId` | Optional validated OIDC `sid`, if supplied and required for logout correlation |
| `ProtectedTicket` | Data Protection-protected serialized authentication ticket, including server-side token values |
| `CreatedAt` | Session creation timestamp |
| `LastSeenAt` | Last successful session access/renewal |
| `IdleExpiresAt` | Idle expiration boundary |
| `AbsoluteExpiresAt` | Non-sliding maximum session lifetime |
| `RevokedAt` | Null until explicitly revoked |
| `RevocationReason` | Controlled reason code, never a token or secret |
| `ConcurrencyVersion` | Row version/optimistic concurrency marker |

The browser cookie middleware receives the high-entropy random session handle and protects it with ASP.NET Core Data Protection. The database stores only a hash of that handle for lookup, not the raw handle. Hashing a uniformly random 256-bit handle is not a password-hashing use case; a fast cryptographic hash is appropriate because the input has high entropy.

The ticket payload must be protected before persistence. The Data Protection key ring must be durable, shared only by replicas of this consumer and separately protected. Database-at-rest encryption remains defense in depth.

### 2.2 BffRefreshLease (candidate)

A separate lease record may coordinate refresh-token rotation for a session:

| Field | Purpose |
|---|---|
| `SessionId` | Owning BFF session |
| `LeaseId` | Random identifier for the current refresh owner |
| `LeaseExpiresAt` | Lease expiry for crashed workers |
| `Generation` | Monotonic refresh generation |
| `UpdatedAt` | Last lease transition |

Acquisition must be atomic and conditional on the session remaining active. Only the lease owner may persist the refreshed ticket. A worker that loses the lease must not overwrite a newer ticket. A lease alone cannot solve an upstream lost-response ambiguity; the Auth-Gateway refresh-token replay policy and the BFF's recovery behavior must be defined together.

This record may instead be represented by lease/version columns on `BffSession` if that yields a simpler, correct transaction model. Do not create a separate table without a demonstrated need.

### 2.3 Optional audit/outbox records

Logout/revocation delivery is decided (9E): Auth-Gateway owns a durable at-least-once outbox on the issuer side; the consumer owns its replay/idempotency records in this dedicated BFF persistence boundary. Exact outbox/replay schemas remain Proposed.

If Back-Channel Logout is delivered to a consumer, the consumer needs durable idempotency/replay state for received Logout Tokens, scoped to its own client/audience. That data is consumer-owned and separate from Auth-Gateway's OP-side delivery outbox.

## 3. Required invariants

1. Every session is owned by exactly one registered consumer client.
2. Session lookup is by hash of a cryptographically random opaque handle.
3. Unknown, expired, revoked or client-mismatched sessions fail closed.
4. Ticket payloads containing tokens are protected at rest.
5. Session idle and absolute expiry are independently enforced.
6. Revocation cannot be undone by a concurrent ticket renewal.
7. A stale worker cannot overwrite a ticket written by a newer refresh generation.
8. Back-Channel Logout invalidates only sessions matching the receiving client's audience and the validated event's `sid` and/or `sub` semantics.
9. Duplicate logout events are idempotent.
10. Cleanup of expired sessions is safe and does not remove active sessions.
11. No plaintext token, raw session handle, cookie, authorization code or secret is written to logs.
12. A database/key-ring restore procedure must preserve or intentionally invalidate sessions; restoring only the database without the corresponding protected key ring can make tickets unreadable.

## 4. Refresh-token coordination caveat

ASP.NET Core's `ITicketStore` exposes store, retrieve, renew and remove operations. It does not by itself provide an atomic distributed refresh-token rotation protocol.

A naive sequence can race:
1. Two requests retrieve the same ticket containing refresh token R1.
2. Both attempt to redeem R1.
3. One succeeds and receives R2.
4. The other may be rejected as replay, or the provider may revoke the token family.
5. A stale ticket write may overwrite the newer ticket unless the store/coordinator prevents it.

The BFF must serialize refresh per session (or use a proven equivalent), persist the new ticket atomically and define behavior for a consumed token whose response is lost. The Auth-Gateway must define replay detection and revocation scope. Do not claim safe refresh rotation until tests cover concurrency, replay, revocation races and lost responses.

## 5. EF Core adapter implications

The optional `AuthGateway.Bff.EntityFrameworkCore` package should:
- provide entity mappings/configuration and a store implementation;
- let the consumer choose its database provider and connection;
- support PostgreSQL initially only if that is the validated first implementation, without hard-wiring PostgreSQL into the core BFF package;
- use database transactions/conditional updates for concurrency-sensitive transitions;
- avoid automatically running production migrations at application startup;
- provide explicit migration guidance and cleanup execution;
- never create or modify Auth-Gateway central identity tables.

The DbContext strategy is decided (9A): a dedicated BFF context owned by the adapter, registered by the consumer, with its own session/lease/replay tables in the consumer-owned database/schema; the consumer owns provisioning and migration execution and production startup never runs `Database.Migrate()` automatically. Do not make the BFF adapter depend on a consumer business DbContext.

## 6. Required persistence tests

- Store/retrieve/renew/remove through the actual `ITicketStore` integration.
- Only a hash of the opaque session handle is persisted.
- Ticket payload cannot be read without the correct Data Protection keys.
- Ticket remains readable after process restart when the correct key ring is restored.
- Ticket becomes unreadable/fails closed if keys are lost or replaced.
- Idle and absolute expiry.
- Revocation racing with renewal; revoked state must win.
- Two BFF instances sharing the same store and key ring.
- Two simultaneous refresh attempts for one session.
- Refresh lease expiry after worker crash.
- Stale refresh result cannot overwrite a newer ticket.
- Cross-client lookup and logout isolation.
- Safe cleanup concurrent with active session renewal.

## 7. Decisions still open

Decided 2026-12-12 (item 9): dedicated DbContext (9A); hash-only opaque handle and Data Protection payload protection with fail-closed key loss, including restore without compatible keys (9B); lease/fencing with conditional commit, revocation wins, no reuse after lease expiry, ambiguous outcome means reauthentication (9C); local idle/absolute within the central ceiling, bounded batch cleanup, short retention then purge (9D); issuer outbox at-least-once and consumer replay/idempotency (9E).

Still Proposed/Open (implementation detail):
- Hash algorithm and handle encoding details (SHA-256/Base64Url is the current proposal).
- Exact PostgreSQL mapping and concurrency mechanism.
- Ticket payload serialization/protection versioning and key rotation behavior/provider.
- Exact refresh lease representation and lease timeout values.
- Exact local idle/absolute values per consumer (bounded by the central 8h idle / 7d absolute ceiling).
- Exact retention durations and cleanup schedule.
- Exact consumer-side Back-Channel Logout replay/idempotency schema.

This model is a design input only. It authorizes no schema creation, migration, production data change or package implementation.


## 8. Architecture decision

The dedicated BFF persistence context and database-backed refresh lease/fencing approach are captured in [ADR: Durable BFF Session Persistence and Refresh Coordination](adr-bff-durable-session-and-refresh-coordination.md).

The ADR is **Accepted** (2026-12-12, item 9). It clarifies that:
- the EF adapter owns BFF mappings while the consumer owns provider registration, database provisioning and migration execution;
- `ITicketStore` is the ticket-storage integration, not the refresh concurrency protocol;
- refresh coordination occurs outside long-running database transactions and uses conditional lease acquisition plus fencing;
- ambiguous upstream refresh outcomes require an explicit Auth-Gateway recovery contract and must not trigger blind reuse of the previous refresh token;
- revocation and expiry must win over concurrent refresh commits.

No schema, migration, production key-management provider or implementation is approved by this documentation.


## 9. Data Protection key-encryption certificate rollover

The BFF uses `DataProtectionKeyEncryptionCertificate` to encrypt newly generated key-ring entries. `DataProtectionKeyDecryptionCertificates` supplies previous certificates that remain necessary to decrypt older entries during rollover. The current encryption certificate is automatically included in the decryption set.

A safe rollover is an overlap, not an instantaneous replacement:

1. Distribute the new certificate to every replica while retaining the old private certificate.
2. Configure the new certificate for encryption and both old/new certificates for decryption on every replica.
3. Verify cross-replica protection/unprotection with the shared key ring.
4. Keep the old private certificate available until no retained key-ring entry requires it (including any backup/restore retention window).
5. Only then remove the old certificate from the decryption set and retire its private key according to the consumer's certificate lifecycle policy.

The BFF does not silently re-encrypt every historical key-ring entry during rollover. Removing a required old private key makes tickets protected by those keys unreadable; fail closed and require reauthentication rather than accepting a partially readable key ring. All replicas must use the same BFF client/application name, shared key ring, and overlapping certificate set during the transition.

The PostgreSQL integration worker validates this with independent processes: process A creates a key protected by the old certificate; a later process configured with old+new certificates decrypts the existing payload, creates a new key using the new encryption certificate, and then decrypts payloads protected by both key generations. Every replica must retain the old decryption certificate while any key-ring entry still depends on it; a new-certificate-only replica cannot load a key ring that still contains entries encrypted with the old certificate.


## 10. Cross-process refresh single-flight validation

The PostgreSQL integration suite now exercises the BFF token service end to end rather than testing only the lease store. Two independent worker processes share one PostgreSQL database and one Data Protection key ring. A separate fake OIDC issuer exposes discovery/JWKS and a refresh-token endpoint whose response is held while both workers request an access token for the same expired session.

The test verifies that the non-owner cannot redeem the refresh token while the winning process is in flight, exactly one request reaches the fake issuer token endpoint, and both workers can read the committed access token on retry. The fake issuer is a test harness, not a production dependency. Token-response diagnostics log only safe metadata (failure type, HTTP status, content type/length and JSON position); token values, cookies and protected ticket contents are never logged.

## 11. Implemented bounded expired-session cleanup — 2026-12-15

The current BFF store contract now exposes an explicit `DeleteExpiredSessionsAsync(now, batchSize, cancellationToken)` operation. It deletes no more than 500 rows per call and treats a session as expired when either idle or absolute expiry is at/before the supplied cutoff.

The EF adapter:
- selects a stable ordered candidate batch;
- repeats every expiry/lease predicate in the DELETE statement so a concurrent renewal or live lease acquisition is re-evaluated before deletion;
- preserves active refresh leases, dispatched/ambiguous refreshes and incomplete owner-without-expiry lease state;
- allows cleanup of stale pre-dispatch leases only after their lease expiry;
- retains revoked sessions until their ordinary expiry, then permits purge;
- adds indexes on idle and absolute expiry.

The in-memory store implements the same eligibility rules. Cleanup is explicit: the package does not start a hosted worker, timer or scheduler. Consumers own cadence, retention durations, pacing, alerting and database migrations. The [session retention and cleanup runbook](../operations/bff-session-retention.md) documents the operational contract.

PostgreSQL integration coverage validates bounded batches, idle/absolute expiry, stale pre-dispatch cleanup, active lease and ambiguous dispatch preservation, unexpired session preservation and invalid batch-size rejection. It also deterministically blocks the cleanup DELETE on a row lock, commits a concurrent renewal, and proves the DELETE re-evaluates expiry rather than removing the renewed session. This is implementation/test evidence, not a production cleanup SLA or an approved retention duration.

## 12. Readiness and safe observability — 2026-12-15

The core BFF package exposes an opt-in `AddAuthGatewayBffReadinessChecks()` registration. It adds the `authgateway-bff-session-store` health check tagged `ready`; it does not map an HTTP endpoint. Exactly one `IBffSessionStoreHealthProbe` must be registered or the check fails closed. The in-memory implementation reports ready; the EF adapter verifies database connectivity and executes a minimal query against `bff_sessions` without reading ticket payloads.

The health result contains only fixed generic descriptions and does not attach provider exceptions. Consumers own endpoint mapping, exposure policy, liveness separation, probe cadence and schema provisioning. The probe does not validate issuer availability, every optional BFF table, certificate/key-ring health or end-to-end authentication.

The BFF also exposes ActivitySource and Meter names `AuthGateway.Bff`, and counter `authgateway.bff.access_token.requests`. Access-token retrieval activities and metrics contain no tags/labels. Existing refresh warnings remain metadata-only; do not log tokens, cookies, session handles/hashes, identifiers, authorization codes, request/response bodies, protected ticket data or connection details. See [BFF readiness and safe observability](../operations/bff-readiness-observability.md).

The new readiness and diagnostics implementation requires exact-head CI validation; this section documents the intended contract, not production monitoring or an availability SLO.

## 12. Readiness and low-cardinality diagnostics — 2026-12-15

- Added opt-in `AddAuthGatewayBffReadinessChecks()` registration. It requires exactly one session-store health probe and returns generic healthy/unhealthy descriptions without attaching provider exceptions.
- The in-memory store reports healthy when registered. The EF Core probe verifies database connectivity and executes a bounded query against `bff_sessions`; it reads at most one hash, does not expose it, and treats an empty table as healthy. A missing table/provider failure is unhealthy.
- No HTTP endpoint is mapped by the package. Consumers own route mapping, access controls, network exposure, timeout and orchestration policy. The sample separates process-only `/health/live` from dependency-aware `/health/ready`, uses a generic response and `Cache-Control: no-store`.
- Added `AuthGateway.Bff` ActivitySource/Meter, activity `bff.get_access_token`, and counter `authgateway.bff.access_token.requests`. They intentionally carry no tags/attributes or baggage. Consumers own exporters, sampling, retention, dashboards and alerts.
- Added PostgreSQL readiness integration coverage using a unique schema: empty session table healthy; missing required table unhealthy with no provider exception exposed. The schema is dropped in test cleanup.
- See [BFF readiness and observability runbook](../operations/bff-health-observability.md).
- This is not production monitoring certification. Endpoint isolation, telemetry pipeline protection, alert thresholds, and full dependency graph remain consumer responsibilities.
