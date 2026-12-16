# BFF container-level validation harness

This is a test-only Docker Compose harness for validating that two independent BFF worker containers share the consumer-owned PostgreSQL session store and the Data Protection key ring.

## Run locally

From the repository root:

```bash
docker compose -f tests/AuthGateway.Bff.PostgreSql.Worker/docker-compose.container-validation.yml up --build --abort-on-container-exit --exit-code-from test-runner
docker compose -f tests/AuthGateway.Bff.PostgreSql.Worker/docker-compose.container-validation.yml down --volumes --remove-orphans
```

The GitHub Actions workflow runs the same Compose topology and installs an exit trap to remove containers and volumes after success or failure.

## Topology and safety boundaries

- Two independent instances of the test-only PostgreSQL worker.
- One ephemeral PostgreSQL 17 database shared by both instances.
- One named Data Protection key-ring volume mounted by both workers.
- One curl-based test runner on the same Docker network.
- The Docker network is marked `internal: true`; no service ports are published to the host.
- The worker image runs as the non-root .NET container user. Both worker containers explicitly use the ASP.NET Core Development environment because this ephemeral test topology does not provision a consumer-managed Data Protection encryption certificate; this setting is confined to the isolated harness and is not a production configuration example.
- The worker's default listener guard remains loopback-only. Container mode requires the explicit `AUTHGATEWAY_TEST_ALLOW_PRIVATE_CONTAINER_BINDING=true` opt-in and the exact internal listener `http://0.0.0.0:8080`.
- The opt-in `/test/initialize` endpoint exists only in that explicit container mode and creates tables only when the BFF session table is absent from the active schema.

## Assertions

1. Both worker containers become reachable from the private test network.
2. Worker A initializes the isolated BFF schema and writes a session.
3. Worker B reads that same session from PostgreSQL.
4. Worker A protects a value and worker B unprotects it using the shared key ring.

The smoke runner emits no session cookies, tokens or connection strings.

## Scope not covered by this first slice

Exact-head CI #351 (run [49793119263](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/49793119263)) passed on PR #35 head `58ce55396edb3d3c379baa9f3168c21945a6fb2f`. Its logs confirm the runner completed the PostgreSQL session-sharing and shared Data Protection assertions and exited with code 0. Compose removed the containers, volume and network.

This first container slice does not yet validate OIDC refresh-token concurrency, fake issuer behavior, crash windows, container restart recovery, certificate rollover or coordinated backup/restore. The existing OS-process tests remain separate evidence for the behaviors they cover. Passing this smoke test is not production approval.
