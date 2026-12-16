# BFF PostgreSQL Multi-Process Validation

**Status:** The core two-process validation is implemented in the repository and executed by the PostgreSQL CI suite. This document records the actual evidence and the remaining operational boundary; it is not a production approval.

**CI environment:** GitHub Actions Ubuntu runner, PostgreSQL `postgres:17-alpine` service, .NET 11 Release build/test. The test driver and fake OIDC issuer run in the test process. Two BFF workers are separate operating-system processes, each bound to its own loopback HTTP port. They share the same PostgreSQL database; scenarios that exercise cookies/Data Protection share a temporary key-ring directory.

## Implemented and CI-exercised scenarios

The following tests live in `tests/AuthGateway.Bff.PostgreSql.Tests/PostgreSqlSessionStoreTests.cs` unless noted otherwise.

| Area | Test evidence | What is demonstrated |
|---|---|---|
| PostgreSQL persistence | `Session_lifecycle_round_trips_timestamps_and_nullable_refresh_fields` | PostgreSQL timestamp, nullable lease fields and payload round-trip. |
| Cross-process visibility/restart | `Two_os_processes_share_postgresql_sessions_leases_and_logout_state_across_restart` | Two separately launched worker processes observe the same committed session, lease/fencing state and logout revocation; one process is restarted and reads durable state. |
| Real BFF cookie/session sharing | `Two_bff_processes_redeem_one_refresh_token_and_share_the_committed_ticket` | Two BFF OS processes receive the same cookie and race for refresh; the fake issuer observes exactly one refresh-token redemption; both processes subsequently use the committed successor ticket. |
| Refresh crash after dispatch | `Crash_after_refresh_dispatch_retires_session_without_redeeming_the_token_again` | Process termination while the issuer request is in flight leaves a durable dispatch marker; a second process fails closed and does not redeem the refresh token again. |
| Crash after issuer response | `Crash_after_issuer_response_before_refresh_commit_retires_session_without_replay` | A process is killed while its PostgreSQL commit is blocked; the replacement token is not replayed and the ambiguous session is retired. |
| Stale fencing / lease takeover | `Expired_pre_dispatch_lease_can_be_taken_over_and_fences_the_stale_owner`, `Expired_lease_takeover_fences_a_stale_worker_commit` | A later fencing generation wins; stale owner dispatch/commit cannot overwrite it. These specific takeover tests use independent service providers, while the OS-process tests exercise the real BFF workers. |
| Data Protection rollover | `DataProtectionKeyRingSupportsCrossProcessCertificateRollover` | Separate worker processes can read tickets protected before and after encryption-certificate rollover while the previous certificate remains available for decryption. |
| Key loss / restore | `DataProtectionKeyRingBackupRestoreRecoversTicketsAndMissingKeyRingFailsClosed` | A copied key ring restores ticket readability; replacing it with an empty key ring fails closed. |
| Coordinated DB + key-ring backup | `PostgreSqlCoordinatedBackupTests.Coordinated_database_and_key_ring_backup_restores_existing_bff_ticket` | Database dump plus key-ring copy restore a protected session; database-only restore without matching keys cannot unprotect the ticket. |
| Logout isolation/replay | `Backchannel_logout_is_atomic_idempotent_and_client_session_scoped` and the cross-process logout test above | Duplicate logout is idempotent and revocation is scoped to matching issuer/client/session/subject. |
| Expiry/revocation | `Renewal_rejects_revoked_and_expired_sessions` | Expired and revoked sessions cannot be renewed. A fully concurrent expiry/revocation-vs-refresh-commit race is not separately claimed by this test. |
| Bounded cleanup | `PostgreSqlSessionCleanupTests` | PostgreSQL cleanup runs in bounded batches and revalidates eligibility so renewed/live-lease/ambiguous-dispatch rows are preserved. |
| Readiness/health | `PostgreSqlReadinessTests`, `PostgreSqlReadinessHealthCheckTests` | Opt-in persistence readiness and health behavior against PostgreSQL. |

The solution CI workflow provisions PostgreSQL 17, restores/builds the full solution in Release and runs the test projects. PR #32 exact-head CI #332 passed on `46fd11e0ed74e4a0fd5133139c389ef1a68c3de6` (run [49691047284](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/49691047284)); PR #33 exact-head CI #336 also passed (run [49695493059](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/49695493059)). CI success is evidence for the checked-in test suite, not a deployment exercise.

## Remaining operational validation

The current evidence is intentionally narrower than a production-like multi-container deployment:

- BFF workers are separate OS processes launched by the test driver, not separate BFF containers behind a reverse proxy or load balancer.
- Shared Data Protection storage is a temporary shared filesystem directory in the test runner; production volume semantics, permissions, backup consistency and cross-host availability still need deployment-specific validation.
- The fake issuer is deterministic and local. External identity-provider behavior, real network timeouts, TLS termination, proxy headers and production authority configuration are not exercised.
- The backup/restore test validates database and key-ring recovery in an isolated test environment; an operator-run recovery drill with documented RPO/RTO and production-like storage is still required.
- Concurrent revocation/expiry races, certificate/private-key lifecycle in the target secret store, telemetry exporters/alerts, network policy, resource limits and rolling deployment behavior need explicit environment-level acceptance tests.
- Schema/index migrations and cleanup scheduling remain consumer-owned. Production startup must not implicitly apply migrations.

## Reproducible CI command

From the repository root, with an isolated PostgreSQL 17 instance available and the worker project built as part of the Release solution build:

```powershell
$env:AUTHGATEWAY_POSTGRES_TEST_CONNECTION = "Host=localhost;Port=5432;Database=authgateway_bff_test;Username=postgres;Password=postgres"
dotnet restore .\AuthGateway.slnx --locked-mode
dotnet build .\AuthGateway.slnx --configuration Release --no-restore
dotnet test .\AuthGateway.slnx --configuration Release --no-build
```

The process tests launch only loopback-bound test workers and use generated test-only data, keys and certificates. Do not point this variable at a production or shared database.

## Relationship to the earlier validation plan

The earlier proposal in PR #30 described this work as not yet implemented. That statement became stale when the PostgreSQL worker and multi-process scenarios were added with PR #32. This document supersedes that evidence-status statement; it does not imply that PR #30 was merged or closed.


## Container-level follow-up

The existing evidence above runs two real BFF OS processes on the CI host. It is not container-topology evidence. The next layer is specified separately in [BFF Container-Level Validation Plan](bff-container-validation-plan.md). Repository inspection confirmed that the current Aspire AppHost has no BFF worker resources, the BFF sample Compose file starts only PostgreSQL, and the test worker is intentionally loopback-only. The container harness must therefore be an explicit test-only entry point and must preserve the existing worker's loopback safety guard.
