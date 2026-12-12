# Auth-Gateway — Project Status

**Last updated:** 2026-12-12

## Token/session lifecycle decided (item 4) — 2026-12-12

Owner decisions (2026-12-12, item 4 of the Proposed-contracts review queue): SSO reuse with independent access/provider checks and fresh authentication when the provider is not accepted by the requesting client; consent only for sensitive scopes, remembered and revocable; single grant per user+client; central session 8h idle / 7d absolute; local session consumer-defined up to the central ceiling; JWT access token of 5 minutes (residual validity until expiry); code 2 minutes single-use; atomic refresh rotation, single-flight, no grace window, lost response means reauthentication; `offline_access` off by default (credentialed client only, sensitive scope with consent); "sign out" leaves only that app, sign-out-everywhere is an explicit option (Back-Channel Logout, confirmation/antiforgery); unlink/disable revokes dependent sessions; step-up preserves `sid` with an immutable event ([lifecycle](architecture/oidc-authentication-authorization-lifecycle.md), [token/session contract](architecture/oidc-token-session-contract.md)). No implementation is authorized. ~8 decision blocks remain, next client registration (item 5).

## SPA client credentialing decided — 2026-12-12

Owner decision (2026-12-12, item 3 of the Proposed-contracts review queue): the confidential consumer-owned BFF remains the standard browser pattern; a browser SPA (public) client may exist only if registered and credentialed through the Auth-Gateway's own client registration/credentialing UI, an administrator can block a credentialed SPA client (revoking its access), and an SPA without credentialing does not authenticate ([browser client integration](architecture/browser-client-integration.md), [client registration policy](architecture/oidc-client-registration-policy.md)). Minimum derived requirements: active/blocked client state, issuer-side enforcement, audit trail of credentialing/blocking. Building the UI is future implementation, not authorized now; fine-grained SPA conditions remain Proposed/gated for following items (notably item 5). ~9 decision blocks remain, next token/session lifecycle (item 4).

## Issuer library selected: OpenIddict — 2026-12-12

Owner decision (2026-12-12, item 2 of the Proposed-contracts review queue): **OpenIddict (7.x line, minimum 7.10.1, Apache-2.0) is the selected issuer library** ([evaluation](architecture/dotnet-oidc-library-evaluation.md)). OP session, Back-Channel Logout and lifecycle are Auth-Gateway responsibilities (own extension, as proven in the POC). Duende IdentityServer is discarded; reopening it requires explicit owner approval of cost. The selection authorizes no production package, schema, implementation or deployment; ~10 decision blocks remained after item 2 (item 3 was decided on 2026-12-12: SPA credentialing, see above).

## ADR-003 core accepted — 2026-12-12

Owner decision (2026-12-12, item 1 of the Proposed-contracts review queue): the [ADR-003](decisions/ADR-003-oidc-protocol-and-client-flow.md) core is **Accepted** — OIDC provider, central hosted login, Authorization Code + PKCE (S256) including confidential BFF clients, confidential consumer-owned BFF as the standard browser pattern, per-client provider allowlist enforced server-side, exact redirect/post-logout URIs, public discovery/JWKS, ID Token for the client, Access Token with explicit audience, local consumer roles/permissions. Enabled upstream providers are a usage decision; no initial provider set is fixed. The ADR "Not decided" list (token format/lifetimes, refresh, sessions, logout, cookies/CSRF/CORS, consent, client authentication; library selection was decided on 2026-12-12, see above) and the remaining decision blocks stay open; no implementation, schema, packages or deployment is authorized. The audit "fix now" block was completed on 2026-12-12 (PR #4 merged, CI #237 green; PR #5 merged; `poc protection` ruleset; private vulnerability reporting enabled), superseding the stale section below.

## Security audit "fix now" block — execution status 2026-12-12 (superseded by the section above)

- Owner authorized executing the audit "fix now" block on 2026-12-12. POC hardening is in PR [#4](https://github.com/marcosbrandi/Auth-Gateway/pull/4) (`fix/poc-security-hardening` -> `poc/openiddict-dotnet11`, head `58d2d98a`): issuer fail-fast outside Development, `.local` redirect/post-logout URIs removed from the client seed, BFF security headers and `no-store` on `/bff/session`/`/bff/csrf`, redacted browser-test diagnostics, Microsoft packages/SDK on the 11.0.1 servicing line (SDK 11.0.101; Npgsql EF provider remains 11.0.0, no 11.0.1 published), and an explicit localhost-only AppHost warning in the POC README (Aspire does not guarantee loopback-only binding for fixed ports 7001-7006; diagnostics remain Development-only). Exact-head CI and merge of PR #4 are still pending: the POC workflow triggers only on push to `poc/openiddict-dotnet11` or manual `workflow_dispatch`, so a dispatch on the PR branch (or the post-merge push run) must be green before this is claimed validated.
- Repository hygiene in this change: `SECURITY.md`, issue/PR templates, `.github/dependabot.yml` (github-actions; NuGet entry deferred because Dependabot reads the default branch and the POC manifests do not exist on `master` yet), and `.gitignore` rules for `*.pfx`/`*.pem`/`*.key`/`.env.*`.
- Still pending settings/interface steps (not claimed done): POC workflow hygiene (`persist-credentials: false`, job timeouts, 7-day artifact retention, no container-log dumps) because the GitHub App lacks `workflows` permission; a ruleset protecting `poc/openiddict-dotnet11` against force-push/deletion; and enabling/verifying private vulnerability reporting. Merged branches (`foundation/identity-architecture`, `docs/add-mit-license`, `docs/post-merge-reconciliation`) were not deleted; that remains a separate owner decision.
- Remaining production gates, unchanged: master PR CI/required checks/CODEOWNERS (proposed, not imposed), logout CSRF/consent policy, BCL destination (SSRF) validation before dynamic client registration, production key protection/rotation, rate limiting, retention/operations, NuGet lockfiles, and approval of the Proposed ADRs/contracts. Confirming POC credentials were never reused outside the POC is the owner's item.

## PR #1 merged; security audit recorded — 2026-12-12

PR [#1](https://github.com/marcosbrandi/Auth-Gateway/pull/1) was merged into `master` on 2026-12-12 with the owner's explicit authorization (merge commit `ca0b31d1`); `foundation/identity-architecture` was kept as retained history and `master` is now the canonical architecture/documentation foundation (documentation only, no product code). The merge registered the proposed architecture; it did not approve ADRs 003/005/006 or the Proposed contracts, and it authorizes no production schema/migrations, package extraction/publication, deployment or HML/PRD decision. The POC remains isolated on `poc/openiddict-dotnet11` (Gate B closed, CI #236). Sections below describing PR #1 as open/Draft or awaiting a merge decision are historical and superseded.

A read-only security audit of the public repository (2026-12-12) found no real secret in the full Git history (682 commits, 872 blobs; only 3 distinct trivial POC/local-test credential values) and no critical/high vulnerability exploitable by an external party today. Conditional findings if the POC leaves localhost: the POC issuer lacks the BFF's environment fail-fast, and the AppHost exposes fixed ports with unauthenticated diagnostics probably beyond loopback. Medium hardening items: no CI/required checks/CODEOWNERS on `master` PRs, non-master branches apparently unprotected, Dependabot/CodeQL without POC-branch coverage, no `SECURITY.md`, POC logout CSRF/implicit consent, BCL destination (SSRF) validation to govern, and .NET 11.0.0 vs servicing 11.0.1. The audit's "fix now" block awaits the owner's separate authorization; no correction is claimed as applied.

## PR #1 conflict resolved; Gate B closed — 2026-12-12 (historical; PR #1 since merged)

The add/add conflict in `docs/architecture/credentials-account-administration.md` was resolved on `foundation/identity-architecture` by merging `master` (`1d0af52d`, merge commit `a713edc3`) and restoring this branch's evolved document version in full; the MIT `LICENSE` came in with the merge. PR #1 was then open/Draft and unmerged; it was merged later on 2026-12-12 (`ca0b31d1`). Proposed ADRs/contracts remain unapproved. Gate B is closed: POC CI [#236](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/49025284278) passed all jobs on exact head `4a17dbc6` (`poc/openiddict-dotnet11`, current head `508f8e18`). Sections below describing the conflict or an open Gate B are superseded.

## Pre-merge review corrections — 2026-12-12 (historical; PR #1 since merged)

A read-only pre-merge review of PR #1 found no technical blocker (documentation-only diff, coherent Accepted/Proposed statuses, explicit governance) and recommended punctual documentary corrections, applied in this update: the owner's open-registration decision (2026-12-12) is now registered, README/status/memory reflect Gate B closure on CI #236, volatile cross-repository snapshots were pruned (verify AI-Gateway/Rockpedia heads and CI live before any handoff instead of trusting dated snapshots), and the documentation indexes/link were fixed. PR #1 was then open/Draft awaiting the owner's merge decision; the owner authorized the merge on 2026-12-12 and the `foundation/identity-architecture` branch was kept. Gates that remain closed: ADRs 003/005/006 and the Proposed contracts are not accepted; no production schema/migrations, package extraction/publication, deployment or HML/PRD decision is authorized.

## Account-linking session preservation — 2026-12-12

The Proposed BFF contract now makes an additional security invariant explicit: successful account linking must preserve the original consumer-local session and must not replace its ticket or issue a new authenticated cookie for the newly linked central identity. Reauthentication as that identity is a separate user-initiated login. This is a contract requirement only; no implementation is claimed.

## Cross-repository snapshots pruned — 2026-12-12

Dated AI-Gateway PR/CI snapshots that previously lived here were removed because they go stale within hours and diverged between documents. Verify live branch heads, PR state and exact-SHA CI in each repository before any cross-repository handoff.

## POC browser gate — historical snapshot 2026-12-12 (superseded: Gate B closed on CI #236, see top)

The POC fix commit [f934fe2](https://github.com/marcosbrandi/Auth-Gateway/commit/f934fe252198211d2f6a0844500e930f8fcc5336) routes the dedicated browser BFF's server-to-server OIDC backchannel to the no-delay issuer replica while retaining the primary public authority for browser redirects. It addresses the CI #233 topology conflict: the primary issuer intentionally delays refresh responses by 50 seconds, while the BFF backchannel timeout is 30 seconds. The HTTP 400 on `/bff/logout` was the expected missing-CSRF rejection.

CI #234 on the fix commit failed before job steps were created; build and protocol jobs did not execute, Aspire smoke was skipped, and one failed-job rerun repeated the startup failure. No code or browser validation was obtained at that time. This was later resolved: after the repository became public, CI #236 passed all jobs including the real-browser test (Gate B closed).

## Handoff snapshot — 2026-12-12 (historical; Gate B statements superseded by CI #236)

The public `AuthGateway.Bff` contract remains **Proposed**. Review against AI-Gateway PR #30 identified two mandatory generic extension capabilities now documented in [BFF Public API Contract](architecture/bff-public-api-contract.md): (1) consumer-owned local identity resolution/provisioning after OIDC validation but before the BFF persists a ticket or issues a session cookie; and (2) explicit one-time account linking, bound to the existing consumer-local user and session, with protected challenge/callback handling. The BFF must not own consumer-local accounts, roles, permissions or account-linking policy. Exact signatures are intentionally open pending a compiled consumer sample.

The isolated POC's current code HEAD is [`f3c0fc9`](https://github.com/marcosbrandi/Auth-Gateway/commit/f3c0fc9860ea2f965d189ea1a1a81042eb6797c6). Workflow [#233](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/48303164794) passed the build and 26 protocol/security tests but failed the Aspire smoke in the real Chromium Blazor/BFF refresh scenario. Login/session rendering succeeded; the browser test timed out waiting for refresh completion. Gate B has since closed on CI #236; the 400 `/bff/logout` was the expected missing-CSRF rejection.

## Current state

`master` is the canonical documentation and architecture foundation since PR #1 merged on 2026-12-12 (`ca0b31d1`); `foundation/identity-architecture` is retained history. No application code, OIDC server, database schema, migrations, client registrations or deployment have been delivered. The current implementation priority is DEV using .NET Aspire for mandatory orchestration and Docker for all application/infrastructure workloads. HML and PRD hosting decisions are deferred to a joint architecture across AI-Gateway, Auth-Gateway and Rockpedia.

The first architecture extraction from AI-Gateway is recorded in [AI-Gateway Extraction](research/ai-gateway-extraction.md). The source PR #15 remains open and Draft; its implementation evidence must not be reported as merged or production-ready. Separately, an isolated OpenIddict/.NET 11 executable spike now exists on `poc/openiddict-dotnet11`; it is not merged into `master` and does not change the statement that the product implementation is not yet delivered.

## Completed

- [x] Accepted DEV baseline: .NET Aspire is mandatory for orchestration and Docker for application/infrastructure execution; integrated mode uses one PostgreSQL container with separate databases/users. Implementation and integrated AppHost ownership remain pending. See [ADR-007](decisions/ADR-007-docker-first-development.md).
- [x] Repository purpose and initial README.
- [x] Auth-Gateway versus consuming-application responsibility boundary.
- [x] Initial Google/GitHub provider direction.
- [x] Stable external identity principle (issuer + exact subject).
- [x] Consumer-owned local profiles and authorization.
- [x] Initial architecture and conceptual identity model.
- [x] AI-Gateway source extraction and reuse/exclusion assessment.
- [x] One-to-many Account–ExternalIdentity cardinality accepted: multiple external identities may be explicitly linked to one Account; no email-based auto-linking.
- [x] Account-linking lifecycle, accepted security invariants and open operational policies documented.
- [x] [Proposed Account Security Lifecycle Policy](architecture/account-security-lifecycle-policy.md) covering step-up, session/refresh-grant revocation, tombstones/re-linking, recovery, audit and provider profile refresh; all detailed decisions remain unapproved.
- [x] [Registration and Consumer Client Access Policy](architecture/registration-and-client-access-policy.md), separating central Account creation from per-client authorization; open registration via upstream providers decided by the owner on 2026-12-12 (enabled providers are a usage decision), while per-client access, anti-abuse and invitation details remain Proposed.
- [x] Browser client integration analysis: BFF, token-mediating backend and SPA options, informed by RFC 10017; same-origin, same-site sibling-subdomain and cross-site GitHub Pages hosting topologies compared.
- [x] [Proposed OIDC Token, Session and Logout Contract](architecture/oidc-token-session-contract.md), separating ID/access/refresh tokens, issuer and consumer sessions, client types, logout, revocation, claims, cookies and CSRF; all protocol choices remain unapproved.
- [x] [Proposed OIDC Client Registration and Delegated Management Policy](architecture/oidc-client-registration-policy.md), defining client types, redirect/origin controls, Client Manager delegation, scopes/audiences, credential rotation and suspension; all decisions remain unapproved.
- [x] Hosted login experience and per-client upstream provider policy proposal, using the standard OIDC authorization endpoint.
- [x] Reusable Blazor login component proposal, including a NuGet Razor Class Library, runtime provider discovery, consumer-selected per-client provider policy and no provider-specific component parameters.
- [x] Proposed reusable consumer integration architecture: `AuthGateway.Bff`, optional `AuthGateway.Bff.EntityFrameworkCore`, and consumer-oriented `AuthGateway.Templates`; each consumer owns its own BFF/session boundary. Package APIs, persistence contract and templates remain unimplemented and unapproved.
- [x] Reviewed the initial disposable BFF POC for extraction readiness; documented blockers, security gaps, reusable boundaries and staged extraction plan in [BFF POC Technical Review](architecture/bff-poc-extraction-review.md). A later implementation review of the isolated persistence/refresh POC is recorded at [BFF POC Implementation Review](https://github.com/marcosbrandi/Auth-Gateway/blob/poc/openiddict-dotnet11/poc/openiddict-dotnet11/docs/bff-poc-code-review.md). These are review/evidence records, not production-readiness approvals.
- [x] Drafted a proposed `AuthGateway.Bff` public API/configuration contract, endpoint DTOs, persistence boundaries and required test gates in [BFF Public API Contract](architecture/bff-public-api-contract.md); it is not implemented or approved.
- [x] Drafted a consumer-owned durable BFF session/ticket persistence model, including opaque handle hashing, protected ticket payloads, lifecycle metadata and refresh concurrency caveats in [BFF Durable Session Store](architecture/bff-durable-session-store.md); no schema or migration is approved.
- [x] Documented the proposed no-custom-JavaScript Blazor WebAssembly BFF integration, using the .NET 11 browser credential API, same-origin cookie flow, in-memory antiforgery token and full browser navigation in [Blazor WebAssembly BFF Integration](architecture/bff-blazor-wasm-integration.md); real-browser automation validated in the isolated POC (Gate B closed, CI #236).
- [x] Documented the proposed RP-Initiated Logout and OIDC Back-Channel Logout integration, including local-first revocation, client-scoped `sid`/`sub` matching and replay protection in [BFF Logout Protocol Integration](architecture/bff-logout-protocol-integration.md); RP-Initiated Logout has isolated POC evidence in CI #125. Back-Channel Logout is implemented and CI-validated in the isolated .NET 11 POC (CI #167, #168, #170 and networked multi-container CI #175); the separate API/issuer and BFF containers completed login, direct OP logout, HTTP Logout Token delivery and persisted session revocation. CI #179 additionally verifies session continuity and revocation across two separate BFF containers sharing the consumer-owned database and Data Protection key ring. Process-crash/failover across two issuer API processes and two BFF containers is now CI-validated; issuer browser authorization on a replica, remaining crash boundaries and other production gates remain open as detailed in [Back-Channel Logout POC Evidence](architecture/bff-backchannel-logout-poc-evidence.md).
- [x] Shared Clean Architecture + Vertical Slices + lightweight CQRS architecture decision and worked example.
- [x] Documentation-based OIDC server library evaluation; OpenIddict exercised in the POC and selected by the owner on 2026-12-12 (7.x, minimum 7.10.1).
- [x] Initial ADRs for responsibility, identity linking, OIDC direction and application architecture.
- [x] Future hosting/deployment reference documented (VPS, Docker, Nginx, private PostgreSQL, persistent cryptographic keys, GHCR/GitHub Actions, backup and rollback); explicitly deferred and not an HML/PRD decision.
- [x] Proposed dynamic external provider administration: data-driven provider instances, generic OIDC adapter, Microsoft tenant example, secret handling and SSRF controls.
- [x] Proposed consumer provider setup wizard: live provider-instance list, per-client selection, server-side allowlist persistence and generated consumer JSON configuration.
- [x] User-level provider responsibility split accepted: administrators configure global providers and upstream OAuth ClientIds/ClientSecrets; authenticated users manage enable/disable preferences for their own linked identities. Detailed lifecycle and UI remain proposed.
- [x] Auth-Gateway first-party account administration proposal: same federated sign-in after setup, initial administrator located by configured email without requiring a provider during bootstrap, explicit first federated identity linking, internal User/Administrator roles and administrator-managed role assignment. Bootstrap protection beyond email comparison remains an open security decision.
- [x] Ordinary user onboarding direction: federated sign-in creates a normal User account and first linked identity when registration policy permits; no local password and no personal API key required for OIDC consumer access.

## In progress / next

1. Review and approve or revise the proposed account security lifecycle and the remaining per-client access/anti-abuse registration details (open registration itself was decided 2026-12-12).
2. Finalize hosted login experience, reusable Blazor component/RCL and consumer provider setup wizard; define client-owner permissions, generated configuration contract and client display name/branding policy.
3. Review the proposed [BFF public API contract](architecture/bff-public-api-contract.md), [durable session-store model](architecture/bff-durable-session-store.md), [persistence/refresh coordination ADR](architecture/adr-bff-durable-session-and-refresh-coordination.md) and [BFF refresh protocol integration](architecture/bff-refresh-protocol-integration.md) against the isolated .NET 11 POC evidence and the proposed [BFF Logout Protocol Integration](architecture/bff-logout-protocol-integration.md). Use the [Blazor WebAssembly BFF Integration](architecture/bff-blazor-wasm-integration.md), [BFF Logout Protocol Integration](architecture/bff-logout-protocol-integration.md) and [Back-Channel Logout POC Evidence](architecture/bff-backchannel-logout-poc-evidence.md) to guide the outstanding issuer browser-authorization failover, remaining OS-process crash boundaries, issuer grant-family isolation, registration/SSRF governance and key-protection gates (real-browser Gate B closed on CI #236). Networked multi-container OP-to-BFF delivery passed POC CI #175 and was rerun successfully in full POC CI #178. RP-Initiated Logout has passed the isolated POC end-to-end CI flow (#125), but still requires review against the proposed durable state/callback requirements before any production API decision. Then decide whether to accept or revise the dedicated EF context, distributed single-flight, fencing and ambiguous-outcome reauthentication proposals. Do not publish packages, create production migrations or treat the API sketch as final.
4. Decide whether first release includes a central account-management UI.
5. Approve the browser client pattern and choose/test the frontend/API/BFF domain topology.
6. Approve the token/session contract: token format, audiences, scopes, claims, lifetimes, refresh rotation, client authentication and logout/revocation.
7. Approve OIDC client registration fields, Client Manager permissions, redirect URI governance, scopes/audiences and credential rotation.
8. Define MFA/step-up and security-event audit scope.
9. Review the isolated OpenIddict/.NET 11 POC evidence and close remaining gates. Latest full CI #236 passed all jobs including the real Chromium Blazor/BFF test (Gate B closed); earlier full CI #204 passed all 26 PostgreSQL-backed protocol/security tests and Aspire smoke. It validates two issuer API processes and two BFF containers sharing their respective durable stores and keys, cross-instance OIDC token interoperability, refresh-token redemption/rotation in both issuer directions, the complete BFF-initiated login redirect and authorization flow through the issuer replica, issuer BCL failover after process kill, and BFF failover to the surviving replica during ambiguous refresh. The surviving replica does not replay the consumed token, invalidates the shared session after lease expiry, and the restarted primary observes the invalidation. Other crash points, production key protection and operational lifecycle remain open (real-browser Blazor integration validated, Gate B closed on CI #236). Before a multi-issuer test, all instances must share signing and encryption credentials because OpenIddict development certificates are not shared across instances; do not confuse the spike with delivered product code.
10. Define the integrated Aspire AppHost ownership and container-based DEV workflows across AI-Gateway, Auth-Gateway and Rockpedia; verify application workloads run inside Docker containers.
11. Implement a minimal end-to-end vertical slice with automated protocol/security tests.
12. Validate Google/GitHub browser federation and a first consuming application.
13. Defer HML and PRD topology, hosting, domains and deployment decisions until the shared infrastructure architecture is reviewed across all three projects.

## Validation status

| Area | Status |
|---|---|
| Documentation consistency | Initial review pending |
| Aspire + Docker DEV architecture | Documented and accepted; AppHost/container implementation pending |
| .NET solution/project structure | Not created |
| OIDC library evaluation | OpenIddict selected by the owner on 2026-12-12 (7.x, minimum 7.10.1); Duende discarded absent explicit cost approval |
| OIDC discovery/JWKS | Not implemented |
| Authorization Code + PKCE | Not implemented |
| Google federation | Not implemented/validated in Auth-Gateway |
| GitHub federation | Not implemented/validated in Auth-Gateway |
| Multi-identity account linking | Domain cardinality accepted; application flow not implemented |
| Hosted login page | Proposed; not implemented |
| Reusable Blazor component / NuGet package | Proposed: `<AuthGateway />`, runtime discovery of providers selected for the consumer OIDC client; no provider-specific parameters; not implemented |
| Reusable consumer BFF packages and `AuthGateway.Templates` | Proposed; no package API, persistence adapter or template implemented |
| Per-client provider allowlist and generated JSON setup wizard | Proposed; not implemented |
| User-level provider linking and enable/disable preferences | Proposed; not implemented |
| Browser client pattern | BFF recommended; hosting topology and protocol contract proposed, not approved or implemented |
| Blazor WASM to BFF | .NET 11 no-JavaScript integration contract documented; real-browser automation validated in isolated POC (Gate B closed, CI #236) |
| BFF RP-Initiated / Back-Channel Logout | RP-Initiated Logout validated in isolated POC CI #125; networked OP-to-BFF delivery and two-BFF session continuity/revocation passed #175/#179/#183; two issuer API processes sharing the issuer database, signing/encryption PFXs and Data Protection keys passed the BCL dispatcher failover smoke in #196/#199/#202/#204; primary killover, same-token retry by the replica and primary restart were verified. #202 proves refresh-token redemption/rotation in both issuer directions. [CI #204](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47681246550) proves the complete BFF-initiated login redirect and authorization flow through the issuer replica, shared session visibility from the primary BFF, and BFF failover to the surviving replica during ambiguous refresh. Concurrent outbox single-claim also passed (#192). Real-browser Blazor integration validated (Gate B closed, CI #236); other crash points, registration governance and production key/retention gates remain open |
| PostgreSQL persistence | Not implemented |
| Automated security tests | Product tests not implemented; isolated POC CI #236 passed all jobs (latest full validation; #204 passed all 26 PostgreSQL-backed protocol/security tests and Aspire smoke). Additional issuer grant-family isolation and other crash/failover points remain open |
| Aspire + Docker DEV runtime | Architecture documented; isolated POC AppHost with two issuer API processes, two BFF containers and PostgreSQL passed CI #204 and, with the real-browser test, CI #236. Integrated shared AppHost ownership across all three projects remains pending |
| HML/PRD hosting/deployment reference | Proposed and deferred; not implemented or validated |
| Production deployment | Not started |

## Source evidence

- AI-Gateway source branch: feature/models-dev-catalog-persistence
- Source SHA: 1c9864a8555d97b2a3554209488b93a0e1a94b25
- Source PR: [#15](https://github.com/marcosbrandi/AI-Gateway/pull/15), open and Draft at extraction time.
- See [AI-Gateway Extraction](research/ai-gateway-extraction.md) for exact reuse boundaries and test scenarios.
