# BFF PostgreSQL and Multi-Instance Operational Validation

**Status:** Validation plan prepared; no PostgreSQL/two-process execution has been performed.  
**Date:** 2026-12-15  
**Scope:** The integrated `AuthGateway.Bff` EF Core adapter and its consumer-owned persistence boundary.  
**Related:** [Durable BFF Session Persistence ADR](../architecture/adr-bff-durable-session-and-refresh-coordination.md), [Durable Session Store](../architecture/bff-durable-session-store.md), [Hosting and Deployment](hosting-and-deployment.md).

## 1. Purpose and current evidence boundary

The existing CI validates compilation, the issuer Docker image, issuer tests and BFF tests using the current test setup. The BFF persistence tests use SQLite. That evidence does **not** establish PostgreSQL compatibility, cross-process coordination, production key management, backup/restore correctness, or operational retention and monitoring.

This validation must close those gaps before any production-readiness claim. It does not publish a package, deploy a service, freeze the public API, create a production migration, or authorize a RockPedia integration.

## 2. Required test topology

Use an isolated, disposable Docker-based environment:

- One PostgreSQL instance with a dedicated test database and least-privilege test principal.
- Two independently started BFF consumer processes (A and B), each with its own process, DI container, in-memory state and HTTP endpoint.
- Both processes use the same consumer-owned BFF database and the same mounted Data Protection key-ring directory.
- The test driver and fake OIDC/issuer endpoints are separate from both BFF processes.
- No process-local lock, singleton, cache or shared test object may be used to coordinate A and B.
- All test data, credentials, certificates and key material are ephemeral. Never use production data or credentials.

The test host must exercise the real ASP.NET Core cookie `ITicketStore` integration and the actual EF adapter. A test that merely creates two service providers in one process is useful as a unit/integration test, but is not a substitute for the required two-process acceptance run.

The test database may be provisioned with test-only schema creation or test migrations. This must remain separate from production startup: production consumers own schema provisioning and must not run `Database.Migrate()` automatically.

## 3. Acceptance matrix

| ID | Scenario | Required evidence / pass condition |
|---|---|---|
| PG-01 | PostgreSQL mapping and lifecycle | Create, retrieve, touch, renew, revoke and remove BFF sessions through the real EF adapter; verify all timestamp and nullable-field round trips in PostgreSQL. |
| PG-02 | Durable restart | Authenticate through process A, stop A, and retrieve/use the same session through B with the shared database and key ring. No token or ticket plaintext is present in database rows. |
| PG-03 | Shared session visibility | A creates/renews/revokes a session; B observes the committed state without restart or process-local coordination. |
| PG-04 | Concurrent refresh | Drive simultaneous protected requests through A and B for one expiring session. The fake issuer records exactly one refresh-token redemption; both requests either use the committed successor or fail closed. |
| PG-05 | Worker crash after lease | Terminate the lease owner after lease acquisition. After expiry, a new worker may acquire a new fencing generation, but must not redeem the old refresh token when dispatch may have occurred. Reauthentication is the safe outcome. |
| PG-06 | Stale worker fencing | Pause worker A after it obtains a lease; let B acquire a later generation and commit; resume A. A's stale commit must affect zero rows and must not replace B's ticket. |
| PG-07 | Revocation/expiry race | Race logout/revocation or expiry against renewal and refresh commit. Revoked/expired state always wins; no ticket resurrection. |
| PG-08 | Client isolation and replay | Verify cross-client session lookup/logout cannot affect another client. Duplicate valid Back-Channel Logout delivery is idempotent and revokes only the matching client/session scope. |
| DP-01 | Key-ring sharing | A writes a protected ticket; B can read it using the shared key ring. A different consumer key ring cannot decrypt it. |
| DP-02 | Certificate rollover | Introduce a new key-encryption certificate while retaining the previous certificate for decryption. New keys are protected with the new certificate; existing tickets remain readable by both instances. Remove the old certificate only after a successful compatibility window test. |
| DP-03 | Missing/lost keys | Start with a missing or incompatible key ring. Ticket retrieval fails closed and requires reauthentication; no plaintext or bypass fallback is allowed. |
| BK-01 | Backup and restore | Back up the database and key ring as a coordinated set, restore both into a clean environment, and prove sessions remain readable. Restore the database without compatible keys separately and prove fail-closed reauthentication. |
| CL-01 | Bounded cleanup | Run cleanup repeatedly in bounded batches while active sessions are renewed. Active sessions survive; expired/revoked and replay records are removed only after the configured retention boundary. |
| OB-01 | Diagnostics and monitoring | Demonstrate useful health/readiness and operational counters for DB availability, refresh contention/failure, cleanup outcomes and Data Protection errors. Verify logs/traces contain no tokens, cookies, authorization codes, raw handles, secrets or protected ticket contents. |

Each run must retain the commit SHA, container image digests, PostgreSQL version, test command, scenario result and sanitized logs. Test output must not include secret values or raw session identifiers.

## 4. Execution sequence

1. **Provider compatibility:** run PG-01 against the exact PostgreSQL version selected for the first supported deployment.
2. **Two-process persistence:** run PG-02 and PG-03 with independent process lifecycles.
3. **Concurrency and failure injection:** run PG-04 through PG-07 repeatedly, including deterministic barriers around lease acquisition, upstream dispatch, response receipt and conditional commit.
4. **Logout isolation:** run PG-08 with at least two distinct client identities and duplicate delivery.
5. **Data Protection operations:** run DP-01 through DP-03, including certificate rollover and deliberate key loss.
6. **Recovery:** run BK-01 with database and key-ring backups captured at a documented consistency point.
7. **Lifecycle and observability:** run CL-01 and OB-01 under concurrent activity.

A scenario is not accepted based only on a happy-path test or on SQLite behavior. Failure injection must demonstrate the expected safe state after each interrupted boundary.

## 5. Required artifacts before execution

- A repeatable Docker Compose or equivalent container orchestration definition for PostgreSQL, two BFF processes, fake issuer and test driver.
- A test-only host configuration that can select PostgreSQL without adding a PostgreSQL dependency to the reusable BFF EF adapter.
- Deterministic synchronization hooks in the test harness (not production backdoors) for crash and race scenarios.
- Ephemeral test certificate/key-ring generation and a documented rollover/restore procedure.
- A sanitized result report tied to the exact source SHA.

The implementation should prefer a dedicated PostgreSQL integration-test project and keep fast SQLite/unit tests in the existing suite. Do not change the public BFF API solely to facilitate tests. Any production-code seam introduced for deterministic testing must be narrow, internal where possible, and justified by a real lifecycle boundary.

## 6. Exit criteria

The BFF operational gate is complete only when every applicable scenario above passes on the same reviewed source revision and the test evidence is retained. A skipped scenario, a test-only in-process substitute for the two-process topology, or a green build without PostgreSQL execution leaves the gate open.

This plan is a test specification, not evidence that any scenario has already run. Production deployment, package publication, and consumer adoption remain separate decisions.
