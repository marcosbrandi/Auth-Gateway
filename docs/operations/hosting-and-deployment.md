# Hosting and Deployment Reference

**Status:** Proposed reference architecture. It is intended to be reproducible, but has not been implemented or validated for Auth-Gateway.

This document records a future deployment reference only. It does not define the current DEV environment, which is Docker-first and documented separately in [Development Environment](development-environment.md). HML and PRD topology, hosting and deployment decisions are deferred until AI-Gateway, Auth-Gateway and Rockpedia are designed as one shared infrastructure. The VPS/GHCR/GitHub Actions material below is a proposal, not an approved target. Owner decision (2026-12-12, item 12): ADR-005 stays **Proposed until the joint final phase** (Auth-Gateway, Rockpedia, AI-Gateway); the VPS + Docker Compose + Nginx + GHCR reference is **non-binding** and authorizes no HML/PRD choice or deployment.

## 1. Hosting goals

- Keep the public Auth-Gateway issuer URL stable for the lifetime of the identity system.
- Make the deployment reproducible from versioned Docker/Compose configuration.
- Keep application, database and reverse-proxy responsibilities separate.
- Keep PostgreSQL private and persistent.
- Keep signing and data-protection keys stable across container replacement and deployment.
- Make configuration and secrets external to the image.
- Support controlled upgrades and rollback to a previous immutable image.
- Avoid Kubernetes and unnecessary infrastructure for the initial single-service deployment.
- Allow the VPS provider or database location to change without changing application code.

## 2. Proposed production topology

The initial reference deployment is a single Linux VPS running Docker Engine and Docker Compose.

~~~text
                         Internet
                            |
                    DNS: auth-gateway.example.com
                            |
                         HTTPS :443
                            |
                  +----------------------+
                  | Nginx reverse proxy  |
                  | TLS termination      |
                  +----------------------+
                            |
                   private Docker network
                            |
                  +----------------------+
                  | Auth-Gateway Host     |
                  | ASP.NET Core          |
                  |                       |
                  | - OIDC endpoints      |
                  | - hosted login UI     |
                  | - provider callbacks  |
                  | - health endpoints    |
                  +----------------------+
                      |              |
              private network   persistent volumes
                      |              |
             +----------------+  +----------------------+
             | PostgreSQL     |  | Auth-Gateway keys     |
             | private        |  | Data Protection      |
             | persistent DB  |  | OIDC signing keys    |
             +----------------+  +----------------------+
~~~

The Blazor login component is a client-side NuGet/Razor Class Library consumed by other applications. It is not a separately hosted server in this topology. The central hosted login page is served by the Auth-Gateway host.

### Public and private network boundaries

| Component | Publicly reachable? | Responsibility |
|---|---:|---|
| DNS hostname | Yes | Stable issuer address |
| Nginx | Yes, ports 80/443 | HTTPS entry point and reverse proxy |
| Auth-Gateway host | No direct public port | OIDC protocol, hosted login and provider callbacks |
| PostgreSQL | No | Auth-Gateway persistence |
| Data Protection/signing-key storage | No | Persistent cryptographic material |
| SSH administration | Restricted | Deployment and server maintenance |

Only the reverse proxy should accept public web traffic. PostgreSQL must not be exposed to the Internet. The application container should be reachable only from the reverse-proxy and required internal Docker networks.

## 3. Stable issuer and DNS

The public issuer is a permanent identity boundary, not merely a deployment URL.

Example placeholder:

~~~text
https://auth-gateway.example.com
~~~

The same exact issuer value must be used consistently in:

- OIDC discovery metadata;
- tokens' iss claim;
- consumer OIDC authority configuration;
- signing-key/JWKS metadata;
- monitoring and operational documentation.

Changing the issuer after consumers have trusted it is a coordinated identity migration, not a routine DNS or hosting change. Do not use a server IP, temporary tunnel URL or environment-specific hostname as the production issuer.

DNS should point the hostname to the reverse-proxy public IP. TLS certificates must cover the issuer hostname and renew automatically. The exact certificate automation mechanism is an implementation choice, but HTTP-to-HTTPS redirection and HTTPS-only production metadata are required.

## 4. Container and service responsibilities

### Auth-Gateway host

One ASP.NET Core host initially serves:

- OIDC discovery and protocol endpoints;
- hosted login and account-related browser flows;
- upstream Google/GitHub authentication callbacks;
- health/readiness endpoints;
- any first-party management endpoints approved for the initial release.

The host is built as an immutable Docker image and listens on an internal container port. It must correctly handle reverse-proxy forwarded headers and know its externally visible HTTPS issuer URL. Do not infer the public issuer from an untrusted Host or forwarded header.

The optional AuthGateway.Blazor package is distributed separately as a NuGet package. Its consumers communicate with Auth-Gateway through OIDC; it does not connect directly to Auth-Gateway' database.

### PostgreSQL

Auth-Gateway owns a dedicated PostgreSQL database and a dedicated least-privilege database user.

- The database may run as a separate Compose service on the same VPS for the initial low-cost deployment, or on a separate managed/hosted PostgreSQL server.
- The application must connect through a private Docker network or private network connection.
- Do not publish PostgreSQL's port on a public interface.
- Use persistent storage; container replacement must not erase the database.
- Backups must be encrypted, stored outside the VPS and periodically restore-tested.
- Auth-Gateway must not share application tables with Rockpedia, AI-Gateway or any other consumer.

A database server may be shared at the infrastructure level, but database, database user, auth-gateway and backup/restore lifecycle remain isolated.

### Persistent cryptographic material

Container filesystems are ephemeral. The following material must survive container recreation and deployment:

- ASP.NET Core Data Protection key ring, used to protect authentication cookies and other protected state;
- OIDC signing keys/certificates and their rollover metadata;
- any other long-lived key material required by the selected OIDC implementation.

Use a protected persistent volume or an external secret/key-management service. Restrict filesystem permissions and backups. Never bake keys into the Docker image, commit them to Git, or generate a new unrelated key set on every container start. Key rotation and rollover must be an explicit tested operational procedure.

The final storage mechanism depends on the selected OIDC server library and security review; this document defines the persistence requirement, not a final key-management implementation.

## 5. Repository deployment assets

The implementation should keep deployment assets versioned alongside application code. Proposed structure:

~~~text
/
  src/
    Auth-Gateway.Domain/
    Auth-Gateway.Application/
    Auth-Gateway.Infrastructure/
    Auth-Gateway.Contracts/
    Auth-Gateway.Api/
  tests/
    ...
  deploy/
    docker/
      Dockerfile
    nginx/
      auth-gateway.conf
    compose/
      compose.yml
      compose.production.yml
    scripts/
      deploy.sh
      backup-database.sh
      restore-database.sh
  .github/
    workflows/
      ci.yml
      publish-image.yml
      deploy-production.yml
  .dockerignore
  .env.example
~~~

The final project names and deployment filenames may change when the solution is scaffolded, but the separation of application, tests and deployment assets should remain clear. Do not commit the real .env, private keys, certificates or provider secrets.

## 6. Docker Compose shape

The following is a topology sketch, not a ready-to-run Compose file. Image names, ports, health-check paths, volumes, secrets and environment variables must be aligned with the implemented host and selected OIDC library.

~~~yaml
services:
  reverse-proxy:
    image: nginx:<pinned-version>
    ports:
      - "80:80"
      - "443:443"
    depends_on:
      auth-gateway:
        condition: service_healthy
    networks:
      - edge
      - application
    volumes:
      - ./nginx/auth-gateway.conf:/etc/nginx/conf.d/default.conf:ro
      - ./certificates:/etc/nginx/certificates:ro

  auth-gateway:
    image: ghcr.io/marcosbrandi/auth-gateway:${IMAGE_TAG}
    restart: unless-stopped
    env_file:
      - .env
    expose:
      - "8080"
    depends_on:
      postgres:
        condition: service_healthy
    networks:
      - application
      - data
      - outbound
    volumes:
      - auth-gateway-data-protection:/var/lib/auth-gateway/data-protection
      - auth-gateway-signing-keys:/var/lib/auth-gateway/signing-keys
    healthcheck:
      # Replace with the implemented readiness endpoint.
      test: ["CMD", "dotnet", "Auth-Gateway.Api.dll", "--health-check"]
      interval: 30s
      timeout: 5s
      retries: 3

  postgres:
    image: postgres:<pinned-major-version>
    restart: unless-stopped
    environment:
      POSTGRES_DB: auth-gateway
      POSTGRES_USER: auth-gateway_app
      POSTGRES_PASSWORD: ${AUTH_GATEWAY_DB_PASSWORD}
    volumes:
      - auth-gateway-postgres:/var/lib/postgresql/data
    networks:
      - data
    healthcheck:
      test: ["CMD-SHELL", "pg_isready -U auth-gateway_app -d auth-gateway"]
      interval: 10s
      timeout: 5s
      retries: 5

networks:
  edge:
  application:
    internal: true
  data:
    internal: true
  outbound:
    # Outbound access is required for Google/GitHub federation and external services.

volumes:
  auth-gateway-postgres:
  auth-gateway-data-protection:
  auth-gateway-signing-keys:
~~~

**Important:** the sketch deliberately marks the health-check command as a placeholder. A real image should expose a purpose-built readiness endpoint and use an appropriate health-check utility. Pin image versions/digests rather than deploying floating tags. Compose network design must allow Nginx to reach the host while keeping PostgreSQL inaccessible from the public edge. The Auth-Gateway host also needs controlled outbound Internet access for upstream Google/GitHub federation; give only the application the required egress path and do not expose its listening port publicly.

If PostgreSQL is external, remove the Compose database service and configure a private/TLS database connection. The application deployment must not depend on a specific database hosting vendor.

## 7. Configuration and secret management

Configuration is supplied at runtime, not compiled into the image.

Expected configuration categories include:

| Category | Examples | Handling |
|---|---|---|
| Public issuer | https://auth-gateway.example.com | Non-secret environment/configuration |
| Database | Host, database, username | Runtime configuration; password as secret |
| Upstream providers | Google/GitHub client IDs and callback settings | Runtime configuration |
| Provider secrets | OAuth client secrets | Secret store or protected server-side environment |
| OIDC signing | Signing certificates/keys and rollover settings | Persistent protected key storage |
| Data Protection | Key-ring location and protection configuration | Persistent protected storage |
| Client policy | Registered client IDs, redirect URIs, provider allowlists | Database/configuration with controlled administration |
| Operations | Logging level, health/metrics settings | Runtime configuration |

Use an .env.example containing names and safe placeholders only. The real .env must be excluded from source control and Docker build context. Production secrets must be injected by the deployment environment or a secret manager and must never appear in workflow logs.

The Auth-Gateway host must fail safely when required secrets or cryptographic material are missing or invalid. Do not silently generate an ephemeral production signing key.

## 8. CI/CD and release flow

The intended pipeline follows the AI-Gateway deployment pattern while keeping Auth-Gateway independently releasable:

~~~text
Pull request
    |
    v
Restore -> Build -> Unit/Integration/Security tests
    |
    v
Merge approved change to deployment branch
    |
    v
Build immutable Docker image
    |
    v
Push image to GitHub Container Registry (GHCR)
    |
    v
Tag image with commit SHA
    |
    v
Deploy workflow connects to VPS
    |
    v
Pull exact IMAGE_TAG
    |
    v
Run database migration as a controlled release step
    |
    v
docker compose up -d
    |
    v
Readiness checks + OIDC discovery smoke test
    |
    v
Release accepted or rollback to previous image
~~~

Recommended image convention:

~~~text
ghcr.io/marcosbrandi/auth-gateway:sha-<commit>
~~~

Deployment should select an immutable IMAGE_TAG; do not deploy latest. CI should build and test without production secrets. Production deployment secrets should be limited to the deployment workflow and protected environment. Database migrations must be backward-compatible where practical and run as an explicit controlled step, not independently by every application replica at startup.

A deployment is not successful merely because the container starts. The release check must verify:

- container health/readiness;
- HTTPS issuer reachability;
- valid OIDC discovery metadata and expected issuer;
- JWKS endpoint availability;
- database connectivity;
- hosted login page availability;
- an agreed smoke test that does not require a real user/provider unless the test environment is explicitly configured for it.

Real Google/GitHub federation and browser round-trip tests remain a separate validation gate.

## 9. Backup, recovery and rollback

Auth-Gateway is an identity authority; losing its database or cryptographic keys can lock out every consumer. Backup and recovery are production-critical requirements.

At minimum, define and test:

- automated encrypted PostgreSQL backups;
- off-VPS backup storage and retention;
- restore procedure to a clean host;
- backup and recovery of Data Protection and OIDC signing material;
- key rotation and signing-key rollover;
- recovery of the previous application image;
- recovery-point and recovery-time objectives;
- a documented incident procedure for suspected key compromise.

A database backup without the corresponding required cryptographic material is not a complete Auth-Gateway recovery plan. Conversely, restoring old signing keys without the matching database/session state may invalidate or weaken expected session behavior. The complete restore procedure must be tested together.

## 10. Environments

| Environment | Purpose | Hosting expectation |
|---|---|---|
| Local development | Developer feedback and automated tests | .NET tooling; local PostgreSQL via Docker/Aspire or Compose |
| CI | Build and automated validation | Ephemeral runners and test dependencies |
| Staging | Validate deployment, TLS, OIDC and provider callbacks | Separate hostname, database, secrets and client registrations |
| Production | Real identity authority | Stable issuer hostname, persistent database and keys, encrypted off-host backups |

Staging must not share production database auth-gateway, signing keys, provider secrets or OIDC client registrations. Production issuer identity must never be used for local development.

## 11. Operational checklist

Before production launch:

- [ ] Stable issuer DNS configured and documented.
- [ ] HTTPS certificate issuance and renewal tested.
- [ ] Only reverse-proxy ports exposed publicly.
- [ ] PostgreSQL private, persistent and least-privilege.
- [ ] Data Protection and OIDC signing keys persist across deployments.
- [ ] Secrets are external to source, image and workflow logs.
- [ ] CI build/test and immutable GHCR publishing work.
- [ ] Deployment selects an explicit immutable image tag.
- [ ] Migration and rollback procedures documented.
- [ ] Encrypted off-host backups configured and restore-tested.
- [ ] Health/readiness and OIDC discovery smoke tests pass.
- [ ] Monitoring, alerting, log retention and security-event handling defined.
- [ ] Google/GitHub callbacks and consumer redirect URIs validated in staging.
- [ ] Incident and key-compromise recovery procedure rehearsed.

## 12. Decisions still open

This reference deliberately does not claim that the following have been selected:

- VPS vendor, instance size, region and production hostname;
- whether PostgreSQL runs on the same VPS or on a separate database host/service;
- TLS certificate automation and secret manager;
- exact Nginx configuration and deployment scripts;
- OIDC signing-key storage and rotation mechanism;
- backup provider, retention, RPO and RTO;
- monitoring/alerting stack;
- final Docker image ports, health endpoints and Compose configuration;
- deployment branch, approval gates and rollback automation.

These are implementation decisions to close before production. The architecture should remain portable across VPS providers and should not require Kubernetes for the first release.
