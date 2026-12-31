# Auth-Gateway

**Central identity and authentication service for the Rockpedia ecosystem and other applications.**

## Purpose and scope

Auth-Gateway is the central identity authority for registered applications. It federates sign-in with configured upstream Identity Providers and issues OpenID Connect (OIDC) tokens to downstream clients. It owns central identity, authentication, provider federation and the reusable BFF runtime. Each consuming application owns its local profile, roles, permissions, business authorization, BFF instance configuration and data.

## Current capabilities

The authoritative implementation branch, `master`, currently contains:

- .NET 11 issuer based on OpenIddict, with OIDC discovery/JWKS, Authorization Code + PKCE, token and UserInfo flows.
- Configurable upstream OIDC Identity Provider instances, client/provider eligibility policy and outbound URI/DNS protections.
- Central account provisioning, upstream external-identity federation, OP sessions, refresh-family association and scoped revocation. The consumer BFF includes an explicit, authenticated, one-time external-identity linking transaction delegated to the consumer's `IAccountLinkingService`. The separate central Auth-Gateway Account/ExternalIdentity link/unlink lifecycle and recovery workflow remain unimplemented.
- Client registration/approval, redirect allowlists, client categories and provider administration.
- `AuthGateway.Bff` runtime and EF Core session-store adapter, including durable sessions, refresh coordination, CSRF protection and consumer-side Back-Channel Logout reception.
- PostgreSQL persistence, migrations and dedicated issuer/BFF/PostgreSQL test projects.

Implementation does not imply production readiness. The full .NET/PostgreSQL suite passed on code-bearing master SHA `61ea5f14af2a70511f75a8a32e5eeb463b6b862e` in [Validate master run #912](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52877995301): PostgreSQL 17, Release restore/build, 120/120 tests and Issuer Docker build. The canonical implementation/documentation baseline is `933777a1af401d76bc7cb84f0112df279f8f9870` (PR #93). Subsequent documentation-only changes passed exact post-merge validation, most recently PR #111 in [run #946](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/53005504025). The integrated YamlDotNet 18.1.2 and EF Core/test-nullability fixes remove the previously observed NU1903, CS0618 and CS8604 warnings. Independent protocol/security review, operational drills and production approval remain separate gates. See [Project Status](docs/project-status.md).

## Planned and incomplete capabilities

- Issuer-side Back-Channel Logout delivery, including sender, retry/acknowledgement and dead-letter handling.
- Separate 180-day refresh-history, two-year security/administration audit and one-year access-log retention/purge jobs.
- Deterministic adversarial DNS regression tests for provider URI protections.
- Frozen and published BFF package API, reusable Blazor components and `AuthGateway.Templates`.
- Generic non-identity **Other Providers** platform.
- Complete telemetry/alerting, production operational validation and staged consumer adoption.

An open or Draft pull request is proposed work, not integrated delivery. The detailed status and dependencies are maintained in the [roadmap](docs/project-roadmap.md).

## Architecture and integration boundaries

Auth-Gateway is the identity authority for consuming applications. Upstream Identity Providers authenticate users to Auth-Gateway; downstream OIDC clients consume Auth-Gateway-issued identities and tokens. Consumers identify the central account by the exact `(iss, sub)` pair and apply their own local authorization.

For browser applications, the BFF runtime is implemented, but its public API is not frozen or published. Each consumer runs and owns its own BFF instance, session store, cryptographic keys and local authorization. Consumer adoption requires a separate validated change in the consumer repository.

SSE is the exclusive approved transport for future one-way server-to-browser live updates; HTTP remains authoritative for commands and reads. This does not imply an SSE endpoint is currently required. SignalR is not an approved fallback.

## Audited implementation baseline and branch inventory

- Implementation branch: `master` (protected). Canonical implementation/documentation baseline: `933777a1af401d76bc7cb84f0112df279f8f9870` (PR #93 audit merge). Code-bearing full product validation: run #912 on SHA `61ea5f14af2a70511f75a8a32e5eeb463b6b862e` (120/120 tests and Docker). Current master documentation head is `25793ff1381c7bad9dd8188593ccb90bf133a77a` (PR #111); this documentation-only merge does not change the canonical implementation baseline.
- Live branch membership/count snapshot at master `25793ff1381c7bad9dd8188593ccb90bf133a77a`: 41 refs (1 `master`, 28 branches associated with open PRs and 12 without an open PR). All twelve unmatched refs were compared against this exact master SHA and remain preserved. The branch API reports `master` and `poc/openiddict-dotnet11` as protected.
- See the [remote branch inventory](docs/branch-inventory-2026-12-29.md) for the 2026-12-31 live classification and historical snapshots; exact heads, ahead/behind counts and dispositions must be refreshed before any cleanup decision. Preserve every ref; any future lifecycle decision requires fresh PR/ref/protection checks and the adopted automated process.

## Project progress overview

The phase summary below reflects the detailed [roadmap](docs/project-roadmap.md). Percentages remain omitted until the 120 criteria and their evidence have completed review. The latest review keeps P0-01 Partial for the ADR-004 application-boundary discrepancy; P0-07 remains Partial until the corrected 41 refs / 28 open PRs / 12 unmatched snapshot is integrated into master and exact-master validation passes. P0-08 is Partial because the Aspire/Docker AppHost definition exists but actual container execution is not evidenced. The memory/decision crosswalk added five central identity lifecycle criteria, three account/administrator lifecycle criteria and the five-minute access-token lifetime criterion; it also corrected audit retention to two years for security/administration events and one year for access logs. See the decision reconciliation and roadmap.

| Phase | Current status |
|---|---|
| 0. Governance and architecture foundation | Partially integrated; P0-01, P0-07 and P0-08 remain partial |
| 1. OIDC issuer and central session lifecycle | Core behavior and five-minute access-token lifetime integrated; independent protocol/security review remains |
| 2. Upstream Identity Providers | Generic OIDC federation is implemented; central identity linking, preferences, recovery and profile refresh remain pending/partial |
| 3. Client credentialing and administration | Client management and one-time secret controls are integrated; account suspension/reactivation and administrator-role revocation remain partial/pending |
| 4. Consumer BFF implementation | BFF OIDC/session/CSRF/linking and Back-Channel Logout core implemented; public API freeze, Blazor components, templates and consumer adoption remain |
| 5. Security, resilience and operations | Partially integrated; 180-day refresh, two-year security/admin audit and one-year access-log retention, issuer logout delivery, telemetry and drills remain |
| 6. Other Providers platform | Scope direction recorded; generic platform not implemented |
| 7. Release and ecosystem adoption | Planned |

## Getting started

See [Development Environment](docs/operations/development-environment.md) for prerequisites, local DEV setup and commands. The project uses .NET 11, Clean Architecture, Vertical Slices, PostgreSQL, Docker and .NET Aspire according to its accepted development decision.

## Project status and governance

| Record | Purpose |
|---|---|
| [Detailed roadmap](docs/project-roadmap.md) | 120 provisional candidate acceptance criteria, phase status, dependencies and next work |
| [Project status](docs/project-status.md) | Current implementation, validation boundaries and open gates |
| [Project history](docs/project-history.md) | Significant completed milestones and evidence |
| [Decision index](docs/decisions/README.md) | Accepted, proposed and scoped architecture decisions |
| [Architecture overview](docs/architecture/overview.md) | Current implementation versus planned capabilities |
| [Consolidated audit](docs/audits/2026-12-29-current-state-audit.md) | Current-state evidence and identified discrepancies |
| [Alignment execution plan](docs/audits/2026-12-29-alignment-execution-plan.md) | Reconciliation tasks and acceptance gates |
| [Project-memory decision reconciliation](docs/audits/2026-12-31-project-memory-decision-reconciliation.md) | Accepted decisions, memory crosswalk, newly explicit criteria and retention correction |
| [Current-state audit](docs/audits/2026-12-29-current-state-audit.md) | Phase B source/test traceability for P0–P3, Phase 4 BFF mapping, branch inventory and residual gaps |
| [Tracking issue #57](https://github.com/marcosbrandi/Auth-Gateway/issues/57) | Current execution queue and blockers |
| [Repo-Governance v1.5.0](https://github.com/marcosbrandi/Repo-Governance/tree/40defd73fb4fbb11e5aa0f53969fd5989dab745b) | Exact adopted shared governance baseline |

Progress percentages are intentionally omitted until the 120 criteria have completed evidence review and the equal-weight calculation can be reproduced. They must not be interpreted as security assurance or production-readiness metrics.

## Contribution and security

Repository documentation and code artifacts are maintained in English. Changes follow the adopted Repo-Governance pull-request and validation process. Do not report a feature as complete based solely on a design document, open PR, test-file presence or a check against a different commit.

For security concerns, use the repository's GitHub security reporting facilities and avoid publishing credentials, tokens or exploitable details in public issues.

The project is distributed under the [MIT License](LICENSE).
