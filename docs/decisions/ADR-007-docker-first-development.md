# ADR-007 — Docker-First Development Environment

- **Status:** Accepted
- **Date:** 2026-12-05
- **Scope:** DEV only; applies consistently to AI-Gateway, Auth-Gateway and Rockpedia.

## Context

The three projects are converging on a shared ecosystem infrastructure while retaining independent repositories, application boundaries and data ownership. Development must be reproducible on the developer workstation and must not depend on locally installed application runtimes or database servers.

The user explicitly established that DEV always uses Docker and accepted the direction of sharing one local PostgreSQL instance when the projects run together, with separate databases and users.

## Decision

1. All application and infrastructure services used in DEV run in Docker containers.
2. Docker Compose is the baseline local orchestrator until an integrated workflow proves another tool provides a concrete advantage.
3. Each project remains independently runnable; running one project does not require the other application containers.
4. Integrated ecosystem development uses one shared local PostgreSQL container.
5. PostgreSQL contains a separate database and least-privilege user for AI-Gateway, Auth-Gateway and Rockpedia.
6. Projects do not share application tables, database credentials or migration ownership.
7. Build, test and migration commands execute in containers; host-installed .NET/PostgreSQL runtimes are not prerequisites.
8. The shared infrastructure Compose ownership and exact network/service names require a joint cross-repository decision.

## Consequences

- Developers need Docker Engine/Desktop but do not need host-installed application runtimes or PostgreSQL.
- Each repository owns its application container definitions and application-specific commands.
- A shared local infrastructure definition owns the single PostgreSQL service and its persistent volume.
- Individual development can run one application at a time while reusing shared infrastructure.
- Integrated development can run all three applications without redundant database containers.
- Database-level isolation remains intact even when the PostgreSQL server is shared.

## Out of scope

This ADR makes no decision about HML or PRD. VPS, domains, public reverse proxies, TLS, GHCR, CI/CD deployment, production database placement, backups and high availability must be designed together across all three projects. The existing production hosting proposal remains deferred and does not define the DEV setup.

## Related documentation

- [Docker-First Development Environment](../operations/development-environment.md)
- [Hosting and Deployment Reference](../operations/hosting-and-deployment.md) — future deployment reference only.
