# Development Environment — Docker-First

**Status:** Accepted development baseline  
**Scope:** Local development only  
**Date:** 2026-12-05

## 1. Scope and boundary

The immediate engineering priority is the local development environment (DEV) for AI-Gateway, Auth-Gateway and Rockpedia.

Every application and infrastructure service that is part of DEV must run in Docker containers. The developer may use an IDE, terminal and browser on the host machine, but application runtimes, databases, supporting services, build/test SDKs and migration tooling must execute in containers.

This document does not decide HML or PRD. Their topology, hosting, domains, deployment pipelines and shared infrastructure must be designed together across the three projects. The VPS/GHCR deployment material is future reference only and must not drive current DEV implementation.

## 2. Accepted principles

1. **Docker is mandatory in DEV.** Do not require developers to install or run application runtimes or databases directly on the host.
2. **Docker Compose is the baseline orchestrator** for local containers until a concrete integrated workflow demonstrates a better fit.
3. **Projects remain independently runnable.** A developer can run only AI-Gateway, Auth-Gateway or Rockpedia, without starting the other application containers.
4. **Integrated development shares infrastructure.** When multiple projects run together, they use one shared local PostgreSQL service rather than starting redundant PostgreSQL containers.
5. **Database isolation remains mandatory.** The shared PostgreSQL server contains a separate database and least-privilege database user for each application:
   - AI-Gateway: database/user dedicated to AI-Gateway.
   - Auth-Gateway: database/user dedicated to Auth-Gateway.
   - Rockpedia: database/user dedicated to Rockpedia.
6. **No shared application tables or cross-database joins.** Sharing a PostgreSQL server is an infrastructure decision, not shared data ownership.
7. **Container-to-container communication uses Docker DNS and networks.** Applications connect to the PostgreSQL service by its Compose service name and internal port, not through a host-published address.
8. **Persistent local data uses Docker volumes.** Container replacement must not erase developer databases.
9. **Configuration and secrets stay outside images and source control.** Commit safe .env.example templates; ignore real .env files and local secret material.
10. **Build, test and migration commands run in containers.** The host IDE may edit source and attach a debugger, but the documented, reproducible execution path must not depend on host-installed .NET or PostgreSQL runtimes.

## 3. Two supported development modes

### Individual project mode

A developer starts the shared DEV infrastructure and only the application container(s) required for the project being worked on. The other two application stacks remain stopped.

For example, Auth-Gateway development does not require Rockpedia or AI-Gateway application containers to be running. Auth-Gateway still uses its own database and credentials within the shared PostgreSQL service.

### Integrated ecosystem mode

AI-Gateway, Auth-Gateway and Rockpedia application containers can run simultaneously and join the same local development network. They share the PostgreSQL server process, but each application connects only to its own database and user.

The intended logical topology is:

~~~text
Developer workstation
  IDE / terminal / browser
           |
       Docker Engine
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

The diagram describes the intended DEV topology, not an implemented Compose stack.

## 4. Compose and network responsibilities

The ecosystem needs one shared infrastructure Compose definition responsible for the PostgreSQL container, persistent volume, initialization and shared Docker network.

Each application repository remains responsible for its own application containers, build context, runtime configuration and health checks. Its Compose definition joins the pre-existing shared network rather than creating another PostgreSQL server in integrated mode.

The exact repository or folder that owns the shared infrastructure Compose definition is still open. Do not create three competing copies of the shared PostgreSQL service. Do not introduce a new repository solely by assumption; evaluate ownership and developer workflow across all three repositories first.

A stable Docker network name and PostgreSQL service name must be agreed before implementing the Compose files. Names shown in examples are placeholders until that cross-project review.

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
- Application containers should communicate over Docker networks using service names.
- Use named volumes for PostgreSQL and any stateful supporting service.
- Never bake secrets, .env files, OAuth client secrets or signing keys into images.
- Keep per-project credentials distinct even though the PostgreSQL server is shared.
- Document safe local bootstrap values separately from real upstream OAuth credentials.
- Do not use production credentials or production data in DEV.

## 7. Build, test and debugging

The repository must provide documented Docker-based commands for:

- restoring and building the solution;
- running unit and integration tests;
- starting the application and its required local dependencies;
- applying that application's EF Core migrations;
- inspecting logs and health status;
- stopping containers without deleting persistent volumes;
- deliberately resetting only that application's local database when needed.

A .NET SDK container or application build container should perform SDK-dependent commands. The exact image, SDK pinning, bind-mount layout, cache strategy and debugging workflow will be selected when the solution scaffolding is created.

## 8. Aspire

.NET Aspire may be evaluated as a developer-experience/orchestration layer, but it does not override the Docker-first rule. Any adopted Aspire workflow must demonstrably keep application and infrastructure processes containerized and must support both individual-project and integrated ecosystem workflows.

Until that is proven, Docker Compose remains the documented baseline. Do not add Aspire or replace Compose merely for architectural fashion.

## 9. Explicitly out of scope

- HML topology and hosting.
- PRD topology, VPS layout, domains, reverse proxy and public TLS.
- GHCR publication and production deployment workflows.
- Shared production PostgreSQL placement, backups, monitoring and high availability.
- Final ownership/repository location of the shared DEV infrastructure Compose definition.
- Final Docker network/service names and exact Compose filenames.

These topics must be decided together across AI-Gateway, Auth-Gateway and Rockpedia rather than independently in this repository.

## 10. Acceptance criteria for the DEV foundation

The DEV setup is ready when:

1. A clean Windows developer workstation with Docker Desktop can follow the repository instructions without installing .NET or PostgreSQL runtimes on the host.
2. Each project can start its application containers independently.
3. The three application containers can run together.
4. Integrated mode uses exactly one shared PostgreSQL container.
5. Each application can connect only with its own database credentials.
6. Stopping/recreating application containers preserves database contents.
7. Build, test and migration commands are reproducible in containers.
8. No real secret or local database file is tracked by Git.
9. The workflow does not require HML or PRD infrastructure.
