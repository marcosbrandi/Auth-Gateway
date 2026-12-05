# Development Environment — Aspire + Docker

**Status:** Accepted development baseline  
**Scope:** Local development only  
**Date:** 2026-12-04

## 1. Scope and boundary

The immediate engineering priority is local DEV for AI-Gateway, Auth-Gateway and Rockpedia.

.NET Aspire is mandatory for orchestration. Docker is mandatory for application and infrastructure execution. The developer may use an IDE, terminal and browser on the host, but application workloads, databases, supporting services and reproducible build/test/migration workloads must execute in containers.

This document does not decide HML or PRD. Their topology, hosting, domains, deployment pipelines and shared infrastructure must be designed together across the three projects. VPS/GHCR deployment material is future reference only and must not drive current DEV implementation.

## 2. Accepted principles

1. **Aspire is mandatory.** The Aspire AppHost defines and orchestrates the local application model, dependencies, service references, startup ordering and health-aware execution.
2. **Docker is mandatory.** Application and infrastructure workloads run in containers; do not run application services or databases directly on the host.
3. **Containerize Aspire application resources.** Aspire's default project-resource behavior can launch .NET applications as host processes. That is not acceptable for application workloads here. Use Docker/container resources (for example, Dockerfile-backed resources) and verify actual container execution.
4. **Projects remain independently runnable.** A developer can work on AI-Gateway, Auth-Gateway or Rockpedia without starting the other application containers.
5. **Integrated development shares infrastructure.** When multiple projects run together, they use one shared local PostgreSQL container rather than redundant PostgreSQL instances.
6. **Database isolation remains mandatory.** PostgreSQL contains a separate database and least-privilege user for each application: AI-Gateway, Auth-Gateway and Rockpedia.
7. **No shared application tables or cross-database joins.** Sharing a PostgreSQL server is an infrastructure decision, not shared data ownership.
8. **Container-to-container communication uses Docker networking.** Applications use Aspire service references/configuration and Docker-internal networking, not host-published addresses.
9. **Persistent local data uses Docker volumes.** Container replacement must not erase developer databases.
10. **Configuration and secrets stay outside images and source control.** Commit safe .env.example templates; ignore real .env files and local secret material.
11. **Build, test and migration workloads run in containers.** The host IDE may edit source and attach a debugger, but the reproducible execution path must not depend on host-installed .NET or PostgreSQL runtimes.

## 3. Two supported development modes

### Individual project mode

A developer starts the shared DEV infrastructure and only the application container(s) required for the project being worked on. The other two application stacks remain stopped.

For example, Auth-Gateway development does not require Rockpedia or AI-Gateway application containers to be running. Auth-Gateway still uses its own database and credentials within the shared PostgreSQL service.

### Integrated ecosystem mode

AI-Gateway, Auth-Gateway and Rockpedia application containers can run simultaneously on the local Docker network. They share one PostgreSQL server process, but each application connects only to its own database and user.

The intended logical topology is:

~~~text
Developer workstation
  IDE / terminal / browser
           |
       Docker Engine
           |
     Aspire AppHost
           |
   Shared DEV Docker network
      |          |          |
  AI-Gateway  Auth-Gateway  Rockpedia
      |          |          |
      +----------+----------+
                 |
       Shared PostgreSQL container
          |         |         |
       ai_gateway auth_gateway rockpedia
       own DB/user own DB/user own DB/user
~~~

The diagram describes the intended DEV topology, not an implemented AppHost.

## 4. Aspire AppHost and cross-repository orchestration

Aspire AppHost is the mandatory entry point for starting and observing DEV resources. It models application containers, shared infrastructure, dependencies, service discovery, configuration, startup ordering and health checks.

Each project must remain independently runnable through its own development workflow. The integrated ecosystem must also support running AI-Gateway, Auth-Gateway and Rockpedia together without duplicating shared infrastructure.

The final ownership of the integrated AppHost is a cross-repository decision. Options include a dedicated ecosystem orchestration repository or a clearly designated existing repository. Do not assume that one project's AppHost should become the permanent owner of all three projects without reviewing repository boundaries and developer workflow.

The shared PostgreSQL resource must be represented once in the integrated Aspire application model. Individual project workflows may attach to that shared infrastructure rather than creating competing PostgreSQL instances. The exact Aspire composition mechanism, repository location, resource names and Docker network names remain open until the three repositories are reviewed together.

Aspire project resources that run directly on the host do not satisfy this policy. Application workloads must be represented as Docker/container resources, using Dockerfiles or another supported container resource mechanism. A successful AppHost launch alone is not proof: acceptance requires verifying that application processes are running inside Docker containers.

Docker Compose is not the primary developer workflow or a parallel source of truth. It may be generated or used as an auxiliary interoperability artifact where useful, while Aspire remains the entry point and source of truth.

## 5. Database isolation and initialization

The shared PostgreSQL container is an infrastructure convenience only.

- Provision one database and one login role per application.
- Grant each role access only to its own database and required schema objects.
- Do not give application containers the PostgreSQL superuser.
- Keep migrations owned and executed by the corresponding application.
- Do not run migrations for all three applications from one project's startup process.
- Initialization must be repeatable and must not overwrite existing persistent developer data.
- Test database reset and seed operations must target only the selected application's database.

## 6. Ports, persistence and secrets

- Publish host ports only when a developer-facing tool needs host access, and bind them to loopback where practical.
- Application containers should communicate over Docker networks using service names and Aspire-provided configuration.
- Use named volumes for PostgreSQL and any stateful supporting service.
- Never bake secrets, .env files, OAuth client secrets or signing keys into images.
- Keep per-project credentials distinct even though the PostgreSQL server is shared.
- Document safe local bootstrap values separately from real upstream OAuth credentials.
- Do not use production credentials or production data in DEV.

## 7. Build, test and debugging

The repository must provide documented Aspire/Docker-based commands and workflows for:

- restoring and building the solution;
- running unit and integration tests;
- starting the application and its required local dependencies;
- applying that application's EF Core migrations;
- inspecting logs and health status through Aspire and Docker;
- stopping containers without deleting persistent volumes;
- deliberately resetting only that application's local database when needed.

The exact Windows workflow, SDK/tooling invocation, Dockerfile strategy, image caching, bind mounts and container debugging experience will be selected during solution scaffolding. These implementation details must preserve the requirement that application workloads execute in Docker.

## 8. Aspire tooling boundary

Aspire is mandatory, not optional. Its AppHost defines and orchestrates the DEV application model. Docker is the execution environment for application and infrastructure workloads.

The AppHost/IDE/CLI control-plane process is developer tooling. Its exact execution location (host tooling versus a containerized toolchain) remains an implementation detail to validate. This must not result in APIs, web applications, databases or other application services running outside Docker, nor require a host-installed PostgreSQL or application runtime.

## 9. Explicitly out of scope

- HML topology and hosting.
- PRD topology, VPS layout, domains, reverse proxy and public TLS.
- GHCR publication and production deployment workflows.
- Shared production PostgreSQL placement, backups, monitoring and high availability.
- Final ownership/repository location of the integrated Aspire AppHost.
- Final Aspire composition mechanism, Docker network/service names and exact resource names.

These topics must be decided together across AI-Gateway, Auth-Gateway and Rockpedia rather than independently in this repository.

## 10. Acceptance criteria for the DEV foundation

The DEV setup is ready when:

1. A clean Windows developer workstation with Docker Desktop can follow the repository instructions.
2. Aspire is the supported entry point for starting and observing the development application model.
3. Each project can start its application containers independently.
4. The three application containers can run together.
5. Integrated mode uses exactly one shared PostgreSQL container.
6. Each application can connect only with its own database credentials.
7. Stopping/recreating application containers preserves database contents.
8. Build, test and migration workloads are reproducible in containers.
9. No real secret or local database file is tracked by Git.
10. The workflow does not require HML or PRD infrastructure.
