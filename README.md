# Auth-Gateway

**Central identity and authentication service for the Rockpedia ecosystem and other applications.**

**Current state:** [Project Status](docs/project-status.md) is the single current-state entry point.

<!-- project-state:begin summary -->
**Audit:** closed. **Current priority:** Backlog disposition, one item at a time.
**Next step:** Give individual disposition to each open pull request and branch without an open pull request, with full review and fresh CI on the exact head. No feature work is authorized by this state.
**Progress:** 88.5/190 = **46.6%** (55 Completed / 67 Partial / 68 Pending; Completed = 1, Partial = 0.5, Pending = 0).
**Canonical register:** `docs/state/project-state.json`. **Single current-state entry point:** `docs/project-status.md`.
<!-- project-state:end summary -->

<!-- project-state:begin snapshot -->
**Snapshot date:** 2027-01-01.
**Documented baseline:** `master` at `cbb33b275d7e409022c4e8f3aedf5f15225d8439`.
Baseline semantics: dated snapshot baseline, not the current master tip; never treat this baseline as the current tip.
The documented baseline must be a real ancestor of `HEAD`; in a pull request it must equal the base `master` tip.
<!-- project-state:end snapshot -->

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

Implementation does not imply production readiness. The full .NET/PostgreSQL suite passed on code-bearing master SHA `61ea5f14af2a70511f75a8a32e5eeb463b6b862e` in [Validate master run #912](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52877995301): PostgreSQL 17, Release restore/build, 120/120 tests and Issuer Docker build. See [Project Status](docs/project-status.md).

## Planned and incomplete capabilities

- Issuer-side Back-Channel Logout delivery, including sender, retry/acknowledgement and dead-letter handling.
- Retention purge jobs; SEC-12 as amended by the owner on 2027-01-01 (DEC-149) retains security/administration audit for 365 days and access logs for one year, then purge or anonymize. The purge jobs are not implemented yet.
- Deterministic adversarial DNS regression tests for provider URI protections.
- Frozen and published BFF package API, the Auth-Gateway-provided MudBlazor Blazor login component (consumers only use it; hosted login remains the default) and `AuthGateway.Templates`.
- Generic non-identity **Other Providers** platform.
- Complete telemetry/alerting, production operational validation and staged consumer adoption.

An open or Draft pull request is proposed work, not integrated delivery. The detailed status and dependencies are maintained in the [roadmap](docs/project-roadmap.md).

## Architecture and integration boundaries

Auth-Gateway is the identity authority for consuming applications. Upstream Identity Providers authenticate users to Auth-Gateway; downstream OIDC clients consume Auth-Gateway-issued identities and tokens. Consumers identify the central account by the exact `(iss, sub)` pair and apply their own local authorization.

For browser applications, the BFF runtime is implemented, but its public API is not frozen or published. Each consumer runs and owns its own BFF instance, session store, cryptographic keys and local authorization. Consumer adoption requires a separate validated change in the consumer repository.

SSE is the exclusive approved transport for future one-way server-to-browser live updates; HTTP remains authoritative for commands and reads. This does not imply an SSE endpoint is currently required. SignalR is not an approved fallback.

## Audited implementation baseline and branch inventory

<!-- project-state:begin inventory -->
**Volatile inventory — dated observation (2026-12-31 after PR #122 merge, required-check enforcement and drift run 53072951184):** 41 remote branches, 24 open pull requests, 16 branches without an open pull request; open issues #57, #43.
Volatile inventory semantics: dated observation, not current state; re-check live.
<!-- project-state:end inventory -->

Open or Draft pull request work is not integrated delivery. Preserve every unmatched ref; cleanup requires fresh PR/ref/protection checks and the adopted validated process. No branch deletion is authorized by synchronization.

## Project progress overview

The owner-approved atomic denominator contains 190 criteria across P0–P7, with no phase excluded. Parked/deferred items with explicit gates are outside the denominator. Percentages measure evidenced criterion completion only, not security assurance or production readiness. Criterion definitions, statuses and evidence are canonical in `docs/state/project-state.json`; the 2026-12-31 audit documents are sealed historical snapshots.

<!-- project-state:begin progress -->
| Phase | Completed | Partial | Pending | Total | Progress |
|---|---:|---:|---:|---:|---:|
| P0 — Governance and architecture | 9 | 3 | 1 | 13 | 80.8% |
| P1 — Issuer OIDC and central session | 17 | 19 | 1 | 37 | 71.6% |
| P2 — Identity Providers and central identities | 5 | 14 | 10 | 29 | 41.4% |
| P3 — Credentialing, registration and administration | 12 | 22 | 13 | 47 | 48.9% |
| P4 — Consumer BFF | 12 | 5 | 3 | 20 | 72.5% |
| P5 — Security, resilience and operations | 0 | 4 | 16 | 20 | 10.0% |
| P6 — Other Providers | 0 | 0 | 13 | 13 | 0.0% |
| P7 — Release and adoption | 0 | 0 | 11 | 11 | 0.0% |
| **Total** | **55** | **67** | **68** | **190** | **46.6%** |
<!-- project-state:end progress -->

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
| [Canonical state register](docs/state/project-state.json) | Decisions, 190 criteria, evidence, parked items, contradictions and document classification |
| [Current-state synchronization process](docs/governance/current-state-synchronization.md) | Local process guaranteeing roadmap/memory/documentation/code synchronization |
| [Consolidated audit](docs/audits/2026-12-29-current-state-audit.md) | Sealed historical snapshot |
| [Alignment execution plan](docs/audits/2026-12-29-alignment-execution-plan.md) | Reconciliation tasks and acceptance gates |
| [Denominator and synchronization rules](docs/audits/2026-12-31-denominator-and-synchronization-rules.md) | Atomic-criterion, parked/deferred, freeze and percentage rules for the clean audit rebuild |
| [Decision crosswalk](docs/audits/2026-12-31-decision-crosswalk.md) | Every owner decision mapped to an existing, new, constraint, parked or contradiction disposition |
| [Atomic denominator](docs/audits/2026-12-31-atomic-denominator-proposal.md) | Owner-approved 190-criterion denominator across P0–P7 |
| [Status and evidence review](docs/audits/2026-12-31-status-and-evidence-review.md) | Step D evidenced statuses for all 190 criteria; Step E publishes synchronized percentages |
| [Tracking issue #57](https://github.com/marcosbrandi/Auth-Gateway/issues/57) | Derived tracking body and live drift comments |
| [Repo-Governance v1.5.0](https://github.com/marcosbrandi/Repo-Governance/tree/40defd73fb4fbb11e5aa0f53969fd5989dab745b) | Exact adopted shared governance baseline |


## Contribution and security

Repository documentation and code artifacts are maintained in English. Changes follow the adopted Repo-Governance pull-request and validation process. Do not report a feature as complete based solely on a design document, open PR, test-file presence or a check against a different commit.

For security concerns, use the repository's GitHub security reporting facilities and avoid publishing credentials, tokens or exploitable details in public issues.

The project is distributed under the [MIT License](LICENSE).
