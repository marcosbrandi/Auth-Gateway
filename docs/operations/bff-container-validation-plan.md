# BFF Container-Level Validation Plan

**Status:** Proposed next engineering slice; not implemented or executed yet.  
**Scope:** DEV/CI validation only. This is not a production deployment design or approval.

## Why a second validation layer is needed

The PostgreSQL suite already starts two independent BFF worker OS processes and proves shared database state, refresh coordination, process-crash handling and Data Protection behavior. That closes the application-process coordination question.

It does not prove container-specific behavior: container DNS/networking, bind/volume semantics, filesystem ownership and permissions, container health/restart behavior, or the target Aspire orchestration path.

Repository inspection found:

- `src/AuthGateway.AppHost/Program.cs` currently orchestrates PostgreSQL and the Issuer container only.
- `samples/AuthGateway.Bff.Sample/docker-compose.yml` currently starts PostgreSQL only; it does not start a BFF container.
- The BFF sample has no Dockerfile.
- `tests/AuthGateway.Bff.PostgreSql.Worker` is a test-only HTTP worker and deliberately rejects non-loopback binding. It must not simply have that guard removed to make it container-reachable.
- The compiled BFF sample uses an in-memory `SampleIdentityStore`. It is suitable for demonstrating BFF package wiring, but it is not a sound multi-replica account-linking identity store. Container tests must either avoid identity-linking behavior or use a dedicated deterministic test host/store.

## Recommended implementation boundary

Create a dedicated container-validation harness rather than treating the consumer sample as a production-ready horizontally scaled application.

1. Preserve the existing loopback-only PostgreSQL worker and its OS-process tests unchanged.
2. Add a dedicated test container entry point (or a container mode with a separate explicit opt-in guard) that binds only inside the private test Docker network. Do not publish worker endpoints on a public interface.
3. Build the test worker image from the repository's pinned .NET 11 SDK/runtime images. Keep it test-only and do not publish it to a registry.
4. Orchestrate the topology through Aspire, consistent with ADR-007. Add two separately named worker container resources, one PostgreSQL resource/database, and one shared Data Protection volume. Docker Compose may be used only as a test interoperability artifact if Aspire's test-host integration cannot express a required behavior; document that exception.
5. Use a deterministic fake OIDC issuer for refresh tests. Its authority and discovery/token endpoints must be reachable from the worker containers using one consistent origin. Do not use `localhost` inside a container to refer to the test driver or another container.
6. Keep the shared key-ring volume mounted at the same container path in both workers. Verify non-root UID/GID write/read permissions rather than relying on a root container.
7. Keep database and key-ring data ephemeral and uniquely scoped to each CI run. Do not reuse the developer's sample database or persistent local volumes.
8. Exercise the topology with the existing behavioral assertions: one refresh-token redemption under concurrency; both workers read the committed ticket; crash after dispatch fails closed; process/container restart preserves PostgreSQL session state; both workers can unprotect the same ticket; missing keys fail closed.
9. Add explicit cleanup and diagnostics: remove test containers, network and volume even after failure; capture container logs and exit codes; bound startup, request and shutdown timeouts.
10. Keep the harness independent of consumer deployment secrets and real identity-provider credentials.

## Acceptance matrix

| Acceptance | Required evidence |
|---|---|
| Two BFF containers start independently | Two distinct container IDs, health checks pass, neither runs as root. |
| Shared PostgreSQL | Both containers connect using the same isolated database; a session written through A is read through B. |
| Shared refresh coordination | Concurrent requests through A and B cause exactly one fake-issuer refresh-token redemption. |
| Durable refresh commit | After one worker commits, both workers return the successor access token without a second redemption. |
| Crash/restart | Kill a worker after dispatch; restart/replacement must not replay the one-time refresh token and must fail closed. |
| Shared Data Protection | Ticket protected by A is unprotected by B using the same named volume and application name. |
| Volume permissions | Non-root worker processes can read/write the shared key ring; no broad world-writable workaround. |
| Container replacement | Replacing one worker preserves the session and key-ring state visible to the other. |
| Network isolation | Worker test endpoints are reachable only on the private test network or loopback-published ephemeral ports; no public binding. |
| Failure diagnostics | Failed acceptance reports container logs, health status and the exact scenario without dumping tokens, cookies, secrets or protected payloads. |
| Cleanup | Containers/network/volumes are removed on success and failure; no persistent CI residue. |

## Suggested implementation sequence

1. Add a container-specific worker image and secure binding/configuration guard.
2. Add the Aspire test topology with PostgreSQL, fake issuer, worker A, worker B and shared key-ring volume.
3. Reuse/refactor existing multi-process test scenarios so behavioral assertions are not copied into a second independent test suite.
4. Add CI execution on the Docker-enabled Ubuntu runner and retain the existing PostgreSQL service tests.
5. Run the suite repeatedly to detect port, startup, shutdown and volume race conditions.
6. Update this document with exact CI run IDs and test names only after successful execution.

## Out of scope

- Production deployment manifests, public ingress, TLS certificates, secrets management or load-balancer configuration.
- NuGet publication, GHCR publication or deployment.
- RockPedia integration.
- Declaring the BFF sample's in-memory identity store production-suitable.
- Treating a green CI run as a production security assessment.

## Related decisions and evidence

- [ADR-007 — Aspire + Docker Development Environment](../decisions/ADR-007-docker-first-development.md)
- [BFF PostgreSQL Multi-Process Validation](bff-postgresql-multi-process-validation.md) — existing OS-process and PostgreSQL evidence.
- [BFF Backup and Restore](bff-backup-restore.md)
- [BFF Health and Observability](bff-health-observability.md)
