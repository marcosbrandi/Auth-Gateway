# ADR: Durable BFF Session Persistence and Refresh Coordination

**Status:** Accepted — Owner decisions (2026-12-12, item 9 of the Proposed-contracts review queue, decided one by one): dedicated BFF persistence in the consumer-owned database/schema with its own context and session/lease/replay tables, consumer owns provisioning/migrations, no automatic production `Database.Migrate()` (9A); opaque handle stored hash-only, token payloads protected with Data Protection, durable consumer key ring shared only by that consumer's replicas, key loss/replacement fails closed with reauthentication including database restore without compatible keys (9B); distributed database lease with fencing and conditional commit where revocation/expiry win, expired lease never authorizes refresh-token reuse, ambiguous outcome requires reauthentication, no custom idempotency extension (9C); local idle/absolute lifetimes within the central ceiling, bounded batch cleanup, short retention of revoked/expired and logout-replay records then purge (9D). Logout/revocation consolidation (9E/9F) is recorded in the logout documents. This ADR records design acceptance; it did not itself authorize implementation at the time of acceptance. Subsequent BFF durable-session and refresh-coordination implementation was integrated by PR #63. Consumer-specific key-management configuration, operational scheduling, production rollout and recovery drills remain separate responsibilities/gates. See the roadmap and current-state audit for implementation and validation evidence.
**Date:** 2026-12-05; accepted 2026-12-12
**Scope:** Reusable consumer-side BFF; .NET 11 / ASP.NET Core.
**Related:** [BFF Public API Contract](bff-public-api-contract.md), [BFF Durable Session Store](bff-durable-session-store.md), [BFF POC Technical Review](bff-poc-extraction-review.md).

## Context

A browser BFF stores authentication tickets and upstream tokens on the server. The browser receives only an opaque protected session cookie. A reusable implementation must support process restarts, multiple replicas, session expiry/revocation and refresh-token rotation without coupling a consumer to Auth-Gateway's identity database.

ASP.NET Core's `ITicketStore` is a useful integration seam for server-side cookie tickets. Its Store/Retrieve/Renew/Remove operations do not constitute a distributed transaction spanning ticket persistence and an upstream refresh-token request. In particular, two concurrent requests can retrieve the same ticket and attempt to redeem the same rotating refresh token.

The design must also account for an ambiguous network outcome: the authorization server may consume a refresh token and issue its successor, while the BFF loses the response before persisting it. Retrying the old token may be interpreted as token reuse and may revoke a token family.

## Decision drivers

- Consumer isolation: each app owns its sessions, database boundary, Data Protection keys and client credentials.
- Safe behavior across multiple BFF replicas.
- No plaintext tokens or raw session handles in the database or logs.
- Revocation and expiry must win over concurrent renewal.
- No database transaction held open during network calls.
- No dependency from the reusable package to RockPedia or Auth-Gateway persistence models.
- Keep provider selection and connection configuration under consumer control.
- No automatic production schema migration at application startup.

## Decisions

### 1. Persistence boundary

Use a dedicated BFF persistence context (for example, `AuthGatewayBffDbContext`) supplied by the optional EF Core adapter.

- The adapter owns BFF entity mappings and persistence behavior.
- The consuming host registers the EF Core provider and connection, and owns database provisioning and migration execution.
- The first validated provider target may be PostgreSQL, but the core BFF package must not reference a provider-specific package.
- The BFF tables live in a consumer-owned database or explicitly isolated schema/tables and use a consumer-scoped database principal.
- Do not reuse Auth-Gateway identity tables or require the consumer's business DbContext.
- Do not automatically call `Database.Migrate()` during production startup. Provide explicit migration artifacts/instructions and a controlled deployment step.

A consumer-provided business DbContext integration is not the selected boundary (9A). It may be reconsidered only by a new owner decision if a real consumer demonstrates a material operational need that outweighs coupling and migration complexity.

### 2. Ticket persistence and session lifecycle

Implement the ASP.NET Core `ITicketStore` integration over a durable session record, but keep the internal persistence contract richer than `ITicketStore`.

The persisted record must include client ownership, issuer/subject correlation, protected ticket payload, idle and absolute expiry, revocation state and a concurrency marker. The browser-facing ticket-store key must be a cryptographically random opaque value; persist only its one-way hash for lookup.

Ticket payloads containing access/refresh tokens must be protected using ASP.NET Core Data Protection before storage. Data Protection keys must persist across restarts and be shared only by replicas of the same consumer deployment. The key ring requires a separate access-control and backup/restore policy. Database encryption is defense in depth, not a replacement for payload protection.

### 3. Refresh coordination

Introduce a server-side refresh coordinator separate from `ITicketStore`. The coordinator serializes refresh attempts per session using a database-backed lease and a monotonically increasing fencing generation (or an equivalently proven atomic compare-and-swap design).

Lifecycle:

1. Read the current active session and ticket version.
2. If no refresh is required, continue without acquiring a lease.
3. Acquire a per-session lease with one atomic conditional database operation. Acquisition must fail if the session is expired or revoked.
4. The lease owner performs the upstream token request outside any database transaction.
5. Persist the new protected ticket only if the session is still active and the lease identifier/generation still matches. Update the ticket and refresh generation atomically.
6. Release the lease conditionally. A worker that lost its lease must never overwrite a newer ticket.
7. Other requests encountering an active lease wait only for a bounded period, then re-read the session/ticket or fail safely; they must not independently redeem the same refresh token.

Lease expiry permits recovery of database ownership, but it does **not** prove whether the upstream token request was processed and is not permission for another worker to redeem the same refresh token. If request dispatch may have occurred and the outcome is unknown, transition the session to reauthentication-required; do not retry the old token. Fencing prevents stale writes, not duplicate upstream redemption. See [BFF Refresh Protocol Integration](bff-refresh-protocol-integration.md) for the client-side state machine and failure matrix.

Do not hold a database transaction or row lock across the external HTTP request. Do not rely on process-local locks, semaphores or caches for correctness across replicas.

### 4. Ambiguous refresh outcomes and replay policy

The BFF must not blindly retry a refresh token after a timeout or connection loss where the authorization server may have consumed it.

The protocol contract between BFF and Auth-Gateway must define:
- refresh-token rotation and single-use behavior;
- replay detection and revocation scope;
- whether a narrowly bounded retry/grace mechanism exists;
- how the BFF can recover if the response is lost after token consumption;
- whether refresh operations support an idempotency/recovery mechanism.

The decided policy (items 4 and 9C) is fail-closed: an ambiguous outcome marks the session as requiring reauthentication, never reusing the old refresh token, and no custom idempotency extension is selected. This behavior is integrated in `src/AuthGateway.Bff/TokenService.cs`; `BffTests.AmbiguousRefreshResponsesRetireTheLocalSession` and `BffTests.CancellationAfterRefreshDispatchRetiresTheLocalSession` provide test-source evidence. The historical full-suite run #52196594283 on `6356905643825dbff99f86ee20627ac1506be0d0` predates only the later migration change/new migration test; current-master full-suite validation remains separately Pending under P1-17.

### 5. Revocation and concurrency precedence

Revocation, expiry and client ownership are checked during lease acquisition and again during ticket commit. A concurrent refresh must not resurrect a revoked/expired session.

The final ticket commit must be conditional on:
- session still active and not expired;
- expected concurrency version/generation;
- matching lease identifier and fencing generation;
- matching consumer client ownership.

A zero-row conditional update is a concurrency conflict, not success. The caller must reload state and never overwrite the winning update.

### 6. Data Protection and operational lifecycle

- Persist a dedicated Data Protection key ring for each consumer deployment.
- Share keys only across replicas of that same consumer.
- Protect keys at rest and restrict access to the consumer's BFF workload.
- Define key rotation, backup and restore together with the session database.
- Restoring the database without compatible keys must intentionally invalidate affected sessions; never attempt to bypass ticket protection.
- Losing or replacing keys must fail closed and require reauthentication.
- Expired-session cleanup must be bounded, repeatable and safe alongside active renewals.
- Logs and diagnostics must never contain tokens, cookie values, raw session handles, authorization codes or secrets.

## Consequences

Positive:
- Persistence and lifecycle are isolated from consumer business data and central identity data.
- The same store can serve multiple BFF replicas.
- Fencing prevents stale refresh workers from overwriting a newer ticket.
- Data Protection and database restore behavior become explicit operational responsibilities.

Costs and constraints:
- The EF adapter needs explicit migrations and a controlled migration process.
- Refresh coordination is more complex than implementing `ITicketStore` alone.
- A database lease does not solve an upstream lost-response ambiguity; the Auth-Gateway protocol must define recovery semantics.
- Consumers must operate and back up both their session database and Data Protection key ring.

## Alternatives considered

| Alternative | Assessment |
|---|---|
| In-memory ticket store and process-local lock | Rejected for durable/multi-instance use; lost on restart and not coordinated across replicas |
| Plain `ITicketStore` backed by EF Core | Insufficient by itself; does not serialize token redemption or resolve ambiguous refresh outcomes |
| Consumer's existing business DbContext | Not selected (9A); couples package mappings and migrations to each consumer's domain model |
| Dedicated BFF DbContext | **Accepted (9A)**; clear ownership and isolated migrations while leaving provider registration to the host |
| Distributed cache only | Not selected as the source of truth for refresh lifecycle; durability, conditional updates and revocation semantics need a separately proven design |
| Database transaction held across refresh HTTP call | Rejected; long-running transaction/locks across an unreliable network boundary |
| Process-local semaphore | Rejected for multi-replica correctness |

## Required validation before implementation is considered production-ready

- Actual `ITicketStore` middleware integration and durable restart test.
- Two independent BFF processes sharing the database and Data Protection key ring.
- Concurrent refresh requests for one session result in one upstream redemption.
- Lease expiry after worker crash and fencing of a resumed stale worker.
- Lost refresh response follows the explicitly agreed Auth-Gateway recovery policy.
- Revocation/expiry racing with refresh cannot resurrect a session.
- Cross-client session lookup and logout isolation.
- Key rotation, backup/restore and missing-key behavior.
- Cleanup concurrent with active session renewal.
- No secret/token/session-handle leakage in logs.

## Approval boundary

This ADR is Accepted as architecture direction (2026-12-12). It does not approve:
- a production schema or migration;
- a finalized public package API;
- any refresh-token grace window or custom idempotency extension (both rejected/not selected, 9C);
- a production Data Protection key-management provider;
- package publication or deployment.

The isolated POC already exercised much of this behavior (Gate B closed, CI #236; hardening CI #237). Any production implementation still requires separate owner authorization and the validation above; POC code must not be treated as production code.
