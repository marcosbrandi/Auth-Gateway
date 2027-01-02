# Documentation

**Current state:** [Project Status](project-status.md) is the single current-state entry point; historical snapshots are sealed and superseded where labelled.

<!-- project-state:begin summary -->
**Audit:** closed. **Current priority:** Backlog disposition, one item at a time.
**Next step:** Give individual disposition to each open pull request and branch without an open pull request, with full review and fresh CI on the exact head. No feature work is authorized by this state.
**Progress:** 90/190 = **47.4%** (57 Completed / 66 Partial / 67 Pending; Completed = 1, Partial = 0.5, Pending = 0).
**Canonical register:** `docs/state/project-state.json`. **Single current-state entry point:** `docs/project-status.md`.
<!-- project-state:end summary -->

<!-- project-state:begin progress -->
| Phase | Completed | Partial | Pending | Total | Progress |
|---|---:|---:|---:|---:|---:|
| P0 — Governance and architecture | 9 | 3 | 1 | 13 | 80.8% |
| P1 — Issuer OIDC and central session | 17 | 19 | 1 | 37 | 71.6% |
| P2 — Identity Providers and central identities | 7 | 13 | 9 | 29 | 46.6% |
| P3 — Credentialing, registration and administration | 12 | 22 | 13 | 47 | 48.9% |
| P4 — Consumer BFF | 12 | 5 | 3 | 20 | 72.5% |
| P5 — Security, resilience and operations | 0 | 4 | 16 | 20 | 10.0% |
| P6 — Other Providers | 0 | 0 | 13 | 13 | 0.0% |
| P7 — Release and adoption | 0 | 0 | 11 | 11 | 0.0% |
| **Total** | **57** | **66** | **67** | **190** | **47.4%** |
<!-- project-state:end progress -->

| Document | Purpose |
|---|---|
| [Canonical state register](state/project-state.json) | Decisions, criteria, evidence, parked items, contradictions and document classification |
| [Current-state synchronization process](governance/current-state-synchronization.md) | Local synchronization process and CI/drift gates |
| [Project status](project-status.md) | Single current-state entry point |
| [Remote branch inventory (2026-12-31 snapshot)](branch-inventory-2026-12-29.md) | Live remote refs, open-PR ownership and branches pending ancestry/retention reconciliation |
| [Branch retirement manifest (2027-01-02)](governance/branch-retirement-manifest-2027-01-02.md) | Owner-approved disposition of all 38 branches: 4 kept, 34 exact-head retirement candidates; dry-run and separate live approval still required (DEC-155) |
| [Consolidated current-state audit](audits/2026-12-29-current-state-audit.md) | Evidence-based audit baseline, implementation limits and unresolved verification scope |
| [Alignment execution plan](audits/2026-12-29-alignment-execution-plan.md) | Ordered reconciliation activities, acceptance gates and remaining work |
| [Denominator and synchronization rules](audits/2026-12-31-denominator-and-synchronization-rules.md) | Atomic-criterion, parked/deferred, freeze and percentage rules for the clean audit rebuild |
| [Decision crosswalk](audits/2026-12-31-decision-crosswalk.md) | Every owner decision mapped to an existing, new, constraint, parked or contradiction disposition |
| [Atomic denominator](audits/2026-12-31-atomic-denominator-proposal.md) | Owner-approved 190-criterion denominator across P0–P7 |
| [Status and evidence review](audits/2026-12-31-status-and-evidence-review.md) | Step D evidenced statuses for all 190 criteria; Step E synchronized percentages |
| [Detailed project roadmap](project-roadmap.md) | 190 owner-approved atomic criteria, synchronized phase progress and dependencies |
| [Project status](project-status.md) | Current implementation, validation evidence and open gates |
| [Architecture overview](architecture/overview.md) | System responsibilities, trust boundaries and target runtime flow |
| [Aspire + Docker development environment](operations/development-environment.md) | Accepted DEV policy: Aspire orchestration, Docker execution, independent project workflows and shared PostgreSQL with isolated databases/users |
| [Hosting and deployment reference](operations/hosting-and-deployment.md) | Deferred HML/PRD deployment reference; not the current DEV setup |
| [Dynamic provider administration](architecture/dynamic-provider-administration.md) | Admin-managed external provider instances, OIDC configuration, Microsoft example and endpoint/secret security |
| [Consumer provider setup wizard](architecture/consumer-provider-setup-wizard.md) | Consumer-client provider selection, server-side allowlist and generated JSON configuration |
| [User-level provider preferences](architecture/user-provider-preferences.md) | User-owned linking and enable/disable preferences, distinct from global and per-client provider policy |
| [Auth-Gateway account administration](architecture/credentials-account-administration.md) | First-party portal authentication, bootstrap administrator, internal roles and administrator management |
| [Identity model](architecture/identity-model.md) | Central account, external identities, issuer/subject and consumer mapping |
| [Account linking lifecycle](architecture/account-linking-lifecycle.md) | Options and accepted core rules for linking/unlinking multiple external identities |
| [Account linking security policy proposal](architecture/account-linking-security-policy.md) | Proposed step-up, session revocation, retention, recovery, audit and profile-refresh policies |
| [Browser client integration analysis](architecture/browser-client-integration.md) | BFF, token-mediating backend and SPA trade-offs for Blazor WebAssembly consumers |
| [Hosted login experience](architecture/hosted-login-experience.md) | Central login page, public OIDC entry point and per-client upstream provider allowlists |
| [Reusable Blazor login component](architecture/reusable-blazor-login-component.md) | Auth-Gateway-provided MudBlazor login component consumers only use (DEC-145); distribution/API contract still Proposed |
| [Decision index](decisions/README.md) | Canonical index of all decision records and status, including the ADR-009 renumbering note |
| [ADR-001 — Responsibility boundary](decisions/ADR-001-responsibility-boundary.md) | Auth-Gateway versus consuming application responsibilities |
| [ADR-002 — External identity linking](decisions/ADR-002-external-identity-linking.md) | Stable identity keys and prohibition on email-only linking |
| [ADR-003 — OIDC protocol and client flow](decisions/ADR-003-oidc-protocol-and-client-flow.md) | Accepted core (2026-12-12): OIDC provider, hosted login, PKCE, confidential BFF standard; OpenIddict selected as issuer library (2026-12-12), remaining details still open |
| [ADR-004 — Application architecture](decisions/ADR-004-application-architecture.md) | Shared Clean Architecture, Vertical Slices and lightweight CQRS conventions |
| [ADR-005 — Hosting and deployment](decisions/ADR-005-hosting-and-deployment.md) | Proposed VPS, reverse proxy, containers, PostgreSQL, persistent keys and release pipeline |
| [ADR-006 — Dynamic provider registry](decisions/ADR-006-dynamic-provider-registry.md) | Accepted (2026-12-12): data-driven provider instances over code-defined protocol adapters; enabled providers are a usage decision |
| [ADR-007 — Aspire + Docker development](decisions/ADR-007-docker-first-development.md) | Accepted DEV orchestration/runtime baseline shared by AI-Gateway, Auth-Gateway and Rockpedia |
| [ADR-008 — Live UI updates with SSE](decisions/ADR-008-live-ui-updates-sse.md) | Accepted exclusive transport for one-way server-to-browser updates; HTTP remains authoritative |
| [ADR-009 — Token-entry/session association](decisions/ADR-009-token-entry-session-association.md) | Accepted (2026-12-20); implementation integrated/validated on 2026-12-27: durable token-entry/session/grant/family association; renumbered from ADR-006 on 2027-01-01 (DEC-150) |
| [Vertical slice example](architecture/vertical-slice-example.md) | Worked example for explicit external-identity linking |
| [AI-Gateway extraction](research/ai-gateway-extraction.md) | Source evidence, reusable lessons and explicit exclusions |
| [OIDC server library evaluation](research/oidc-server-library-evaluation.md) | OpenIddict, Duende and alternative server options; recommendation for a proof of concept |
| [Account security lifecycle policy](architecture/account-security-lifecycle-policy.md) | See document (status header inside) |
| [BFF durable session/refresh ADR (Proposed)](architecture/adr-bff-durable-session-and-refresh-coordination.md) | See document (status header inside) |
| [Back-Channel Logout POC evidence](architecture/bff-backchannel-logout-poc-evidence.md) | See document (status header inside) |
| [Blazor WASM BFF integration](architecture/bff-blazor-wasm-integration.md) | See document (status header inside) |
| [BFF durable session store](architecture/bff-durable-session-store.md) | See document (status header inside) |
| [BFF logout protocol integration](architecture/bff-logout-protocol-integration.md) | See document (status header inside) |
| [BFF POC extraction review](architecture/bff-poc-extraction-review.md) | See document (status header inside) |
| [BFF public API contract (Proposed)](architecture/bff-public-api-contract.md) | See document (status header inside) |
| [BFF refresh protocol integration](architecture/bff-refresh-protocol-integration.md) | See document (status header inside) |
| [Consumer logout/revocation contract](architecture/consumer-logout-and-revocation-contract.md) | See document (status header inside) |
| [Back-Channel Logout delivery design (Proposed)](architecture/backchannel-logout-delivery-design.md) | Issuer sender design proposal; criteria P5-05..P5-10 |
| [Extensible provider platform (Proposed)](architecture/provider-platform.md) | Identity vs Other Providers; issue #43, criteria P6 |
| [BFF threat model (draft)](security/bff-threat-model.md) | Draft for independent review; dated code reconciliation |
| [BFF key-management requirements (draft)](security/bff-key-management-requirements.md) | Criteria P5-14b/P7-04 |
| [.NET OIDC library evaluation](architecture/dotnet-oidc-library-evaluation.md) | See document (status header inside) |
| [Logical persistence model](architecture/logical-persistence-model.md) | See document (status header inside) |
| [OIDC authentication/authorization lifecycle](architecture/oidc-authentication-authorization-lifecycle.md) | See document (status header inside) |
| [OIDC client registration policy](architecture/oidc-client-registration-policy.md) | See document (status header inside) |
| [OIDC token/session/logout contract](architecture/oidc-token-session-contract.md) | See document (status header inside) |
| [Registration and consumer client access policy](architecture/registration-and-client-access-policy.md) | See document (status header inside) |
| [Reusable consumer integration (BFF libraries/templates)](architecture/reusable-consumer-integration.md) | See document (status header inside) |

The root [README](../README.md) is the project entry point. This index links to both current implementation guidance and explicitly labelled proposals. See [Architecture Overview](architecture/overview.md) for the distinction between integrated capabilities, planned work and production-readiness gates.
