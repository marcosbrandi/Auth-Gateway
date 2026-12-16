# BFF container-level validation harness

This is a test-only Docker Compose harness for validating two independent BFF worker containers against one consumer-owned PostgreSQL session store and one shared Data Protection key ring.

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
- One deterministic fake OIDC issuer, hosted by the same test-only worker image in a dedicated mode.
- One curl-based test runner on the same Docker network.
- The Docker network is marked `internal: true`; no service ports are published to the host.
- Worker and fake issuer containers run as the non-root .NET container user.
- Worker containers explicitly use ASP.NET Core Development because this ephemeral test topology does not provision a consumer-managed Data Protection encryption certificate. This is confined to the isolated harness and is not a production configuration example.
- The worker's default listener guard remains loopback-only. Container mode requires the explicit `AUTHGATEWAY_TEST_ALLOW_PRIVATE_CONTAINER_BINDING=true` opt-in and exact internal listener `http://0.0.0.0:8080`.
- The fake issuer mode is test-only and exposes its synchronization and state endpoints only on the internal Compose network.

## Assertions

1. All three service containers become reachable from the private test network.
2. Worker A initializes the isolated BFF schema and writes a session; worker B reads that same session from PostgreSQL.
3. Worker A protects a value and worker B unprotects it using the shared key ring.
4. Worker A creates a BFF cookie backed by the durable ticket store; the same cookie is accepted by worker B.
5. Worker A starts a refresh and the fake issuer deliberately holds its response open.
6. While worker A owns the refresh lease, worker B's concurrent request is deferred and the fake issuer's redemption count remains exactly one.
7. After the fake issuer is released, worker A receives the refreshed access token and worker B independently reads the committed refreshed ticket from PostgreSQL.
8. A final issuer count assertion confirms worker B did not redeem the refresh token again.

The smoke runner uses a test-only identity and tokens. It does not publish ports, and it does not log cookies, tokens or connection strings.

## Validation evidence and remaining scope

The first container slice passed exact-head CI #351 (run [49793119263](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/49793119263)) on PR #35 head `58ce55396edb3d3c379baa9f3168c21945a6fb2f`, validating PostgreSQL session visibility and cross-worker Data Protection.

The refresh-concurrency extension is being developed separately on `test/bff-container-refresh-concurrency`. Its new fake-issuer and runner assertions must pass exact-head CI before they are considered validated.

This harness does not yet cover container crash/restart recovery, certificate rollover or coordinated backup/restore. Existing OS-process tests remain separate evidence for the behaviors they cover. Passing these container tests is not production approval.
