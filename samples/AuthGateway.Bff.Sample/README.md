# AuthGateway.Bff.Sample

This sample uses PostgreSQL for durable BFF session persistence. The database is consumer-owned; the sample does not use SQLite or a local file database.

## Start PostgreSQL

From this directory:

```powershell
docker compose up -d
```

The Compose file starts PostgreSQL 17 and persists its data in a named Docker volume. The development connection string is in `appsettings.Development.json`; override it with `ConnectionStrings__BffSessions` when needed.

## Liveness and readiness

The sample exposes:
- `/health/live`: process-only liveness; it does not depend on PostgreSQL.
- `/health/ready`: the opt-in BFF session-store readiness check, which verifies database connectivity and the required session table without returning session data or provider exceptions.

The readiness response is deliberately limited to the generic status and uses `Cache-Control: no-store`. Restrict readiness to the orchestrator/internal probe network; do not expose operational health endpoints publicly by default. Keep liveness separate so a temporary database outage does not trigger unnecessary process restarts.

## Back-Channel Logout rate limiting

The sample applies a per-source-IP fixed-window policy to the anonymous `/bff/backchannel-logout` endpoint (30 requests per minute, no queue). The BFF package exposes a `configureBackchannelLogout` endpoint convention callback so each consumer can attach its own host-specific rate-limit policy without imposing a package-wide default.

In production behind a reverse proxy, configure forwarded headers with an explicit trusted-proxy/network allowlist before rate limiting. Do not trust arbitrary forwarded-for headers. The sample policy is illustrative; tune limits and network restrictions to the issuer's delivery behavior and deployment topology.

## Run the sample

Configure the issuer settings and the required `AuthGateway:ClientSecret`, then run (the sample's Development settings contain the local Docker PostgreSQL connection):

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Development"
dotnet run
```

In Development only, the sample uses `EnsureCreatedAsync` to create the BFF tables for this demonstration. Production consumers must provision and evolve the BFF schema through their own reviewed migrations; automatic schema creation/migration is not enabled outside Development.

## Stop PostgreSQL

```powershell
docker compose down
```

Add `-v` only when you intentionally want to delete the sample database volume.

## Run the BFF EF integration tests

The BFF EF tests use the same PostgreSQL provider as the sample. Start the sample PostgreSQL service, then from the repository root set the test connection string and run the suite:

```powershell
docker compose -f samples/AuthGateway.Bff.Sample/docker-compose.yml up -d
$env:AUTHGATEWAY_POSTGRES_TEST_CONNECTION = "Host=localhost;Port=5432;Database=authgateway_bff_sample;Username=postgres;Password=postgres"
dotnet test tests/AuthGateway.Bff.Tests/AuthGateway.Bff.Tests.csproj --configuration Release
```


## Data Protection certificate rollover

The current certificate configured by `AuthGateway:DataProtectionCertificatePath` encrypts newly generated Data Protection keys. During rollover, keep the previous certificates' private keys available through `AuthGateway:DataProtectionKeyDecryptionCertificatePaths` while all replicas move to the new encryption certificate.

Configure the previous certificate paths as an array and provide `AuthGateway:DataProtectionKeyDecryptionCertificatePassword` for their PFX files. The BFF automatically includes the current encryption certificate in the decryption set.

Do not remove an old private certificate until no retained key-ring entry depends on it. Removing it too early makes tickets protected by those keys unreadable and requires affected sessions to authenticate again. All replicas must use the same BFF application name, shared key ring, current encryption certificate and overlapping decryption-certificate set during the transition.
