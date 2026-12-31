# Auth-Gateway

**Central identity and authentication service for the Rockpedia ecosystem and other applications.**

**Current state:** [Project Status](docs/project-status.md) is the single current-state entry point.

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

Implementation does not imply production readiness. The full .NET/PostgreSQL suite passed on code-bearing master SHA `61ea5f14af2a70511f75a8a32e5eeb463b6b862e` in [Validate master run #912](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52877995301): PostgreSQL 17, Release restore/build, 120/120 tests and Issuer Docker build. The canonical implementation/documentation baseline is `933777a1af401d76bc7cb84f0112df279f8f9870` (PR #93). Subsequent documentation-only changes passed exact post-merge validation, most recently PR #120 in the dated 2026-12-31 synchronization snapshot at baseline `5954ac301ca8dc626bce34f3f0b9f161d98a1249`, with exact post-merge validation [run 53050795297](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/53050795297). The integrated YamlDotNet 18.1.2 and EF Core/test-nullability fixes remove the previously observed NU1903, CS0618 and CS8604 warnings. Independent protocol/security review, operational drills and production approval remain separate gates. See [Project Status](docs/project-status.md).

## Planned and incomplete capabilities

- Issuer-side Back-Channel Logout delivery, including sender, retry/acknowledgement and dead-letter handling.
- Retention purge jobs; the owner-decided SEC-12 periods (two years for security/administration audit, one year for access logs) conflict with older 365-day wording and remain a reserved contradiction to resolve before implementation.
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

- Implementation branch: `master` (protected). **Dated synchronization snapshot (2026-12-31):** baseline `5954ac301ca8dc626bce34f3f0b9f161d98a1249` (PR #120); inventory: 41 remote branches, 28 open PRs, 12 branches without an open PR. This is a dated snapshot, not a claim that the baseline is the current `master` head; verify live refs before relying on it. Code-bearing full product validation remains run #912 on `61ea5f14af2a70511f75a8a32e5eeb463b6b862e` (120/120 tests and Docker); later merges through the snapshot were documentation/status only.
- Snapshot inventory detail: 28 open PRs (22 ready, 6 Draft), 28 branches are open-PR heads, `master` is protected, and 12 branches have no open PR. Open/Draft PR work is not integrated delivery. See [Project Status](docs/project-status.md) and the [branch inventory](docs/branch-inventory-2026-12-29.md).
- Preserve every unmatched ref; cleanup requires fresh PR/ref/protection checks and the adopted validated process. No branch deletion is authorized by this synchronization.

## Project progress overview

The owner-approved atomic denominator contains 190 criteria across P0–P7, with no phase excluded. Progress method: Completed = 1 point, Partial = 0.5 point, Pending = 0; parked/deferred items with explicit gates are outside the denominator. Overall progress is 87.5/190 = **46.1%**. Percentages measure evidenced criterion completion only, not security assurance or production readiness. Criterion definitions are in the [atomic denominator](docs/audits/2026-12-31-atomic-denominator-proposal.md); evidenced statuses are in the [status and evidence review](docs/audits/2026-12-31-status-and-evidence-review.md); the [roadmap](docs/project-roadmap.md) is the synchronized summary.

| Phase | Completed | Partial | Pending | Total | Progress |
|---|---:|---:|---:|---:|---:|
| P0 — Governance and architecture | 7 | 5 | 1 | 13 | 73.1% |
| P1 — Issuer OIDC and central session | 17 | 19 | 1 | 37 | 71.6% |
| P2 — Identity Providers and central identities | 5 | 14 | 10 | 29 | 41.4% |
| P3 — Credentialing, registration and administration | 12 | 22 | 13 | 47 | 48.9% |
| P4 — Consumer BFF | 12 | 5 | 3 | 20 | 72.5% |
| P5 — Security, resilience and operations | 0 | 4 | 16 | 20 | 10.0% |
| P6 — Other Providers | 0 | 0 | 13 | 13 | 0.0% |
| P7 — Release and adoption | 0 | 0 | 11 | 11 | 0.0% |
| **Total** | **53** | **69** | **68** | **190** | **46.1%** |

## Getting started

See [Development Environment](docs/operations/development-environment.md) for prerequisites, local DEV setup and commands. The project uses .NET 11, Clean Architecture, Vertical Slices, PostgreSQL, Docker and .NET Aspire according to its accepted development decision.

## Project status and governance

| Record | Purpose |
|---|---|
| [Detailed roadmap](docs/project-roadmap.md) | 190 owner-approved atomic criteria, phase progress and next work, phase status, dependencies and next work |
| [Project status](docs/project-status.md) | Current implementation, validation boundaries and open gates |
| [Project history](docs/project-history.md) | Significant completed milestones and evidence |
| [Decision index](docs/decisions/README.md) | Accepted, proposed and scoped architecture decisions |
| [Architecture overview](docs/architecture/overview.md) | Current implementation versus planned capabilities |
| [Consolidated audit](docs/audits/2026-12-29-current-state-audit.md) | Current-state evidence and identified discrepancies |
| [Alignment execution plan](docs/audits/2026-12-29-alignment-execution-plan.md) | Reconciliation tasks and acceptance gates |
| [Denominator and synchronization rules](docs/audits/2026-12-31-denominator-and-synchronization-rules.md) | Atomic-criterion, parked/deferred, freeze and percentage rules for the clean audit rebuild |
| [Decision crosswalk](docs/audits/2026-12-31-decision-crosswalk.md) | Every owner decision mapped to an existing, new, constraint, parked or contradiction disposition |
| [Atomic denominator](docs/audits/2026-12-31-atomic-denominator-proposal.md) | Owner-approved 190-criterion denominator across P0–P7 |
| [Status and evidence review](docs/audits/2026-12-31-status-and-evidence-review.md) | Step D evidenced statuses for all 190 criteria; Step E publishes synchronized percentages |
| [Tracking issue #57](https://github.com/marcosbrandi/Auth-Gateway/issues/57) | Current execution queue and blockers |
| [Repo-Governance v1.5.0](https://github.com/marcosbrandi/Repo-Governance/tree/40defd73fb4fbb11e5aa0f53969fd5989dab745b) | Exact adopted shared governance baseline |

Progress method: Completed = 1 point, Partial = 0.5 point, Pending = 0; parked/deferred items with explicit gates are outside the denominator. Overall progress is 87.5/190 = **46.1%**. Percentages measure evidenced criterion completion only, not security assurance or production readiness.

## Contribution and security

Repository documentation and code artifacts are maintained in English. Changes follow the adopted Repo-Governance pull-request and validation process. Do not report a feature as complete based solely on a design document, open PR, test-file presence or a check against a different commit.

For security concerns, use the repository's GitHub security reporting facilities and avoid publishing credentials, tokens or exploitable details in public issues.

The project is distributed under the [MIT License](LICENSE).
