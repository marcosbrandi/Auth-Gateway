# ADR-005 — Hosting and Deployment Reference

- **Status:** Proposed
- **Date:** 2026-12-05
- **Owner decision (2026-12-12, item 12 of the Proposed-contracts review queue):** this ADR **stays Proposed until the joint final phase** across Auth-Gateway, Rockpedia and AI-Gateway, when HML/PRD hosting, domains, budget, proxy/TLS/registry and CI/CD are decided together after application construction. The VPS + Docker Compose + Nginx + GHCR reference below is a **non-binding working reference**, not an accepted target; it selects no vendor, region, size, hostname, database placement, key/secret/TLS mechanism, backup/RPO/RTO, monitoring or availability architecture, and authorizes no deployment.

## Context

Auth-Gateway is a central identity authority. Its public issuer URL must remain stable, its database and cryptographic material must survive application redeployments, and any future production deployment must be reproducible. The current work is focused on local DEV; this proposal does not select HML or PRD topology. The repository should contain enough operational guidance for another engineer to recreate the hosting environment without relying on undocumented manual steps.

The AI-Gateway deployment approach provides an existing reference: Docker images, GHCR, GitHub Actions and Docker Compose on a VPS. Auth-Gateway is independently deployed and owns its own database and secrets.

## Decision proposal

Use a portable VPS-based Docker Compose deployment as the initial reference:

1. Stable public HTTPS issuer hostname.
2. Nginx reverse proxy as the only public web entry point.
3. One ASP.NET Core Auth-Gateway host serving OIDC endpoints, hosted login and provider callbacks.
4. PostgreSQL in a private network with persistent storage, dedicated database and database user.
5. Persistent protected storage for ASP.NET Core Data Protection keys and OIDC signing material.
6. Runtime configuration and secrets outside the image and repository.
7. GitHub Actions for CI, image publication and controlled deployment.
8. GHCR immutable image tags based on commit SHA.
9. Docker Compose on the VPS, with explicit health checks, migration step, smoke tests and rollback procedure.
10. Encrypted off-host database and cryptographic-material backups with restore testing.

The database may initially run on the same VPS for cost simplicity or on a separate database service. This must not alter application-level isolation or expose PostgreSQL publicly.

The optional AuthGateway.Blazor NuGet package is consumed by client applications; it is not another production server in this topology. The hosted login page is part of the Auth-Gateway host.

## Consequences

### Positive

- Reproducible deployment with familiar Docker/GHCR/GitHub Actions tooling.
- Clear public/private network boundaries.
- Independent Auth-Gateway release lifecycle.
- Portable across VPS vendors and external PostgreSQL providers.
- No Kubernetes requirement for the initial scale.
- Explicit preservation of identity-critical keys and data.

### Costs and risks

- A single VPS is a single point of failure unless redundancy is added.
- Auth-Gateway becomes a critical shared dependency for all consumers.
- Backups, key management, monitoring, patching and incident response require operational discipline.
- Reverse-proxy and forwarded-header configuration must be secured.
- A container deployment alone does not provide high availability.

## Not decided by this ADR

- VPS vendor, region, instance size and production hostname.
- Same-host versus separate-host PostgreSQL.
- Exact TLS automation and secret manager.
- Final OIDC signing-key management implementation.
- Backup retention, RPO/RTO and monitoring stack.
- Exact Compose/Dockerfile/Nginx implementation.
- High-availability architecture.

## Validation required

Before production, demonstrate a clean deployment from repository instructions, stable issuer/discovery/JWKS, database persistence across container replacement, signing/Data Protection key persistence, TLS renewal, backup restore, and rollback to a previous image.
