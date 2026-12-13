# Auth-Gateway — Project Status

**Last updated:** 2026-12-12

## Compiled consumer sample — 2026-12-12

- Owner-authorized isolated POC on branch `poc/consumer-sample` (from `poc/openiddict-dotnet11` head `5838d9b2`), delivered as a draft PR against `poc/openiddict-dotnet11`, not master. It adds `poc/openiddict-dotnet11/src/AuthGateway.Poc.ConsumerSample`, a disposable consumer host reusing the POC issuer via configuration, plus `ConsumerSampleHookTests` in the existing protocol-test project.
- Candidate BFF API shape (namespace `AuthGateway.Bff.Sample`, NOT frozen until owner approval), with the owner's 2026-12-12 signature-adjustment package applied: `builder.AddAuthGatewayBff(options)` (environment derived from `IHostEnvironment`, never a consumer-supplied flag) + `MapAuthGatewayBffEndpoints()`, `AuthGatewayBffOptions` fail-closed validation (`ClientSecret` kept for now; a credential-provider abstraction is a recorded evolution), `ILocalIdentityProvisioner.ResolveOrProvisionAsync` invoked after OIDC validation and before ticket/cookie with denial producing no local session, opaque string `LocalUserId`, closed `LocalIdentityDenial` enum plus optional detail, external identity without email (email can never link accounts; unknown identities provision their own local user), `IAccountLinkingService.BeginAsync/CompleteAsync` with one-time expiring hash-stored transactions bound to the current local user + OP session, completion intercepted before cookie sign-in preserving the original session with no new cookie, replay/mismatch/expiry failing closed, and a minimal session DTO without tokens, raw claims, roles or permissions. Second owner-approved signature package applied 2026-12-12: `ProviderSessionId` renamed to `SessionId` (the Auth-Gateway `sid`); `AccountLinkTransaction` exposes expiry only, its token internal to the BFF flow; no `EnableRefreshTokens` consumer option (refresh is contract behavior, offline access decided by issuer-side client credentialing); session DTO is `Authenticated` + `LocalUserId` only (no display name); hooks registered explicitly via `AddLocalIdentityProvisioner<T>()`/`AddAccountLinkingService<T>()`/`AddAuthGatewayBffHooks<T>()`.
- This does not publish a package, create production schema, accept/freeze the public API contract, or authorize merging into master. Remaining gates: owner decision on merging this sample into `poc/openiddict-dotnet11` for exact-SHA CI evidence and final approval/freezing of candidate signatures, browser-level proof of the linking callback, durable BFF session store integration, and exact-SHA CI evidence (the POC workflow triggers only on pushes to `poc/openiddict-dotnet11`, so the sample branch alone produces no CI run).

## Security audit "fix now" hardening — 2026-12-12

- Owner-authorized hardening from the 2026-12-12 public-repository security audit: the POC issuer now refuses to start outside Development (test login, seeded clients and development certificates are Development-only in effect), the `.local` mDNS redirect/post-logout URIs were removed from the client seed (tests use `https://localhost:7002`), the BFF sends baseline security headers plus `Cache-Control: no-store` on `/bff/session` and `/bff/csrf`, the POC workflow uses `persist-credentials: false`, job timeouts and 7-day artifact retention and no longer dumps Aspire/container logs or login headers into the public CI log, browser-test diagnostics no longer print page body/DOM/BFF response bodies and redact query/credential-like values, and Microsoft packages/SDK were bumped to the 11.0.1 servicing line (SDK 11.0.101; Npgsql EF provider stays 11.0.0, no 11.0.1 published).
- AppHost loopback: Aspire does not guarantee loopback-only binding for the fixed published ports 7001-7006, so the POC README now carries an explicit localhost-only warning; diagnostics endpoints remain Development-only (session diagnostics mapped only in Development; refresh/BCL diagnostics require Development-only fault-injection delays).
- This hardening does not accept ADRs/contracts or claim production readiness. Remaining production gates include logout CSRF/consent policy, BCL destination (SSRF) validation, production key protection/rotation, rate limiting, retention/operations and the compiled consumer contract sample.

## Gate B cookie assertion correction — 2026-12-12

Workflow [#235](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/49013079812) attempt 2 (rerun after the repository became public, exact head `62b44920`) started normally: build and protocol-tests passed; aspire-smoke passed its networked checks and browser login/CSRF/refresh, failing only the assertion that the renewed session cookie value equals the original. That comparison is invalid: the ASP.NET Core cookie handler Data-Protection-protects the server-side session key with a random IV per issuance, so the same handle yields different cookie bytes. The browser test now asserts the renewed cookie's secure attributes/opacity and that the original cookie still authenticates after refresh. Workflow [#236](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/49025284278) on exact correction head `4a17dbc6` completed with success across build, protocol-tests and aspire-smoke (including the Chromium test): **Gate B is closed** for the isolated POC. Production gates (key protection, registration/SSRF governance, retention/operations, compiled consumer sample, ADR/contract approval) remain open.

## Browser refresh root cause and fix attempt — 2026-12-12

CI #233's refresh timeout was traced to the test topology: the primary issuer deliberately delays successful refresh-token responses by 50 seconds for a crash-recovery scenario, while the BFF backchannel timeout is 30 seconds. The browser-test BFF was using that primary backchannel. The 400 from `/bff/logout` was the expected missing-CSRF rejection, not the refresh cause.

Commit [`f934fe2`](https://github.com/marcosbrandi/Auth-Gateway/commit/f934fe252198211d2f6a0844500e930f8fcc5336) routes only the browser-test BFF's server-to-server OIDC backchannel to the shared-state issuer replica, which has no injected refresh delay. The browser-facing authority remains the primary issuer. Workflow [#234](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/49002301541) failed before any job steps were created; one failed-job rerun had the same startup failure. No build, tests or browser validation ran for the fix. The fix is therefore **unvalidated** and Gate B remains open.

## Latest browser validation — 2026-12-12

The current POC branch head is [`f3c0fc9860ea2f965d189ea1a1a81042eb6797c6`](https://github.com/marcosbrandi/Auth-Gateway/commit/f3c0fc9860ea2f965d189ea1a1a81042eb6797c6). Workflow [#233](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/48303164794) failed overall: build and the 26-test protocol/security job passed; the Aspire smoke failed in `Chromium_BlazorWasmUsesHttpOnlyCookieAndAntiforgeryWithoutCustomJavaScript`. The browser completed OIDC login and showed the authenticated session, then timed out waiting for `Refresh completed successfully.`. The diagnostics include an HTTP 400 from `/bff/logout`, but do not prove that response caused the refresh failure. The next action is to isolate the failing refresh request/response and rerun the full workflow. Gate B is not complete.

The AI-Gateway consumer integration also exposes two requirements missing from the current Proposed public BFF contract: a consumer provisioning hook after OIDC validation but before session issuance, and a secure one-time server-side linking transaction bound to an existing local user/session. See AI-Gateway PR #30 and its `docs/plans/auth-gateway-integration.md`. The public contract must be revised and tested before API freeze or package extraction.

## Current state

The repository contains the architecture/documentation foundation and an isolated executable .NET 11/OpenIddict proof of concept on `poc/openiddict-dotnet11`. The POC includes an OIDC issuer, PostgreSQL persistence for disposable test environments, separate Dockerized BFF instances, refresh coordination, RP-Initiated Logout, Back-Channel Logout and automated protocol/security tests. This is not production application code: production schema/migrations, reusable consumer packages, federation, deployment and final architecture acceptance remain outstanding. The current implementation priority is DEV using .NET Aspire for mandatory orchestration and Docker for all application/infrastructure workloads. HML and PRD hosting decisions are deferred to a joint architecture across AI-Gateway, Auth-Gateway and Rockpedia.

The first architecture extraction from AI-Gateway is recorded in [AI-Gateway Extraction](research/ai-gateway-extraction.md). The source PR #15 remains open and Draft; its implementation evidence must not be reported as merged or production-ready.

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
- [x] [Proposed Registration and Consumer Client Access Policy](architecture/registration-and-client-access-policy.md), separating central Account creation from per-client authorization; default registration and invitation rules remain unapproved.
- [x] Browser client integration analysis: BFF, token-mediating backend and SPA options, informed by RFC 10017; same-origin, same-site sibling-subdomain and cross-site GitHub Pages hosting topologies compared.
- [x] [Proposed OIDC Token, Session and Logout Contract](architecture/oidc-token-session-contract.md), separating ID/access/refresh tokens, issuer and consumer sessions, client types, logout, revocation, claims, cookies and CSRF; all protocol choices remain unapproved.
- [x] [Proposed OIDC Client Registration and Delegated Management Policy](architecture/oidc-client-registration-policy.md), defining client types, redirect/origin controls, Client Manager delegation, scopes/audiences, credential rotation and suspension; all decisions remain unapproved.
- [x] Hosted login experience and per-client upstream provider policy proposal, using the standard OIDC authorization endpoint.
- [x] Reusable Blazor login component proposal, including a NuGet Razor Class Library, runtime provider discovery, consumer-selected per-client provider policy and no provider-specific component parameters.
- [x] Shared Clean Architecture + Vertical Slices + lightweight CQRS architecture decision and worked example.
- [x] Documentation-based OIDC server library evaluation; OpenIddict recommended for a proof of concept, not yet selected.
- [x] Initial ADRs for responsibility, identity linking, OIDC direction and application architecture.
- [x] Future hosting/deployment reference documented (VPS, Docker, Nginx, private PostgreSQL, persistent cryptographic keys, GHCR/GitHub Actions, backup and rollback); explicitly deferred and not an HML/PRD decision.
- [x] Proposed dynamic external provider administration: data-driven provider instances, generic OIDC adapter, Microsoft tenant example, secret handling and SSRF controls.
- [x] Proposed consumer provider setup wizard: live provider-instance list, per-client selection, server-side allowlist persistence and generated consumer JSON configuration.
- [x] User-level provider responsibility split accepted: administrators configure global providers and upstream OAuth ClientIds/ClientSecrets; authenticated users manage enable/disable preferences for their own linked identities. Detailed lifecycle and UI remain proposed.
- [x] Auth-Gateway first-party account administration proposal: same federated sign-in after setup, initial administrator located by configured email without requiring a provider during bootstrap, explicit first federated identity linking, internal User/Administrator roles and administrator-managed role assignment. Bootstrap protection beyond email comparison remains an open security decision.
- [x] Ordinary user onboarding direction: federated sign-in creates a normal User account and first linked identity when registration policy permits; no local password and no personal API key required for OIDC consumer access.

## In progress / next

1. Review and approve or revise the proposed account security lifecycle and per-client registration/access policies.
2. Finalize hosted login experience, reusable Blazor component/RCL and consumer provider setup wizard; define client-owner permissions, generated configuration contract and client display name/branding policy.
3. Decide whether first release includes a central account-management UI.
4. Approve the browser client pattern and choose/test the frontend/API/BFF domain topology.
5. Approve the token/session contract: token format, audiences, scopes, claims, lifetimes, refresh rotation, client authentication and logout/revocation.
6. Approve OIDC client registration fields, Client Manager permissions, redirect URI governance, scopes/audiences and credential rotation.
7. Define MFA/step-up and security-event audit scope.
8. Review the isolated OpenIddict .NET 11 POC evidence, close remaining protocol/security gaps and decide which proposed architecture contracts can be accepted; provider federation and production operational lifecycle remain unimplemented.
9. Define the integrated Aspire AppHost ownership and container-based DEV workflows across AI-Gateway, Auth-Gateway and Rockpedia; verify application workloads run inside Docker containers.
10. After architecture review, implement the first production vertical slice with automated protocol/security tests; the existing executable POC is disposable and must not be treated as production code.
11. Validate Google/GitHub browser federation and a first consuming application.
12. Defer HML and PRD topology, hosting, domains and deployment decisions until the shared infrastructure architecture is reviewed across all three projects.

## Validation status

| Area | Status |
|---|---|
| Documentation consistency | Initial review pending |
| Aspire + Docker DEV architecture | Documented and accepted; isolated POC AppHost/container runtime validated, integrated AppHost ownership across all three projects pending |
| .NET solution/project structure | Isolated .NET 11 POC solution exists; production solution structure not finalized |
| OIDC library evaluation | Documentation review completed; OpenIddict 7.10.1 implemented in the isolated POC; production library decision remains subject to architecture review |
| OIDC discovery/JWKS | Implemented and CI-validated in the isolated POC |
| Authorization Code + PKCE | Implemented and CI-validated in the isolated POC |
| Google federation | Not implemented/validated in Auth-Gateway |
| GitHub federation | Not implemented/validated in Auth-Gateway |
| Multi-identity account linking | Domain cardinality accepted; application flow not implemented |
| Hosted login page | POC has deterministic local test login only; federated hosted sign-in remains proposed |
| Reusable Blazor component / NuGet package | Proposed: `<AuthGateway />`, runtime discovery of providers selected for the consumer OIDC client; not implemented |
| Per-client provider allowlist and generated JSON setup wizard | Proposed; not implemented |
| User-level provider linking and enable/disable preferences | Proposed; not implemented |
| Browser client pattern | BFF recommended; same-origin Blazor WebAssembly proof implemented in the isolated POC; real Chromium test in CI #233 exposed the injected 50s primary-issuer delay against the BFF's 30s backchannel timeout; commit f934fe2 routes the browser BFF backchannel to the no-delay replica, but CI #234 failed before any steps ran, so the fix is unvalidated and Gate B remains open |
| PostgreSQL persistence | Implemented in disposable POC databases using `EnsureCreated`; no production schema/migrations |
| BFF session/ticket persistence | Implemented and multi-container continuity/revocation CI-validated |
| Refresh-token coordination | Implemented with leases/fencing and ambiguous-outcome handling; BFF primary-kill and replica failover CI-validated |
| RP-Initiated Logout | Implemented and CI-validated in the POC |
| Back-Channel Logout | Implemented and networked issuer-to-BFF delivery CI-validated; issuer process-kill recovery after consumer acknowledgement CI-validated |
| Automated security tests | 26 PostgreSQL-backed protocol/security tests passed in CI #233; CI #234 did not execute tests because runner jobs failed to start |
| Aspire + Docker DEV runtime | Multi-replica HTTP protocol/failover smoke passed in CI #204; latest CI #233 build and protocol jobs passed, but the Aspire smoke failed in the real Chromium Blazor/BFF refresh test |
| HML/PRD hosting/deployment reference | Proposed and deferred; not implemented or validated |
| Production deployment | Not started |

## Source evidence

- AI-Gateway source branch: feature/models-dev-catalog-persistence
- Source SHA: 1c9864a8555d97b2a3554209488b93a0e1a94b25
- Source PR: [#15](https://github.com/marcosbrandi/AI-Gateway/pull/15), open and Draft at extraction time.
- See [AI-Gateway Extraction](research/ai-gateway-extraction.md) for exact reuse boundaries and test scenarios.


## Isolated .NET 11 POC — current verified state (2026-12-06)

The executable spike on `poc/openiddict-dotnet11` implements OIDC Authorization Code + PKCE, a consumer-owned server-side BFF, durable session/ticket storage, refresh coordination, RP-Initiated Logout and issuer/BFF Back-Channel Logout. BCL includes OP `sid` and client/session associations, discovery metadata, RS256 Logout Tokens, durable outbox/retry/fencing, a validated BFF receiver and replay/client/session isolation.

- Workflow [#204](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47681246550) passed all jobs on exact commit `fd5ba08f6afb13059ff3cbd0206d175878c53153`: .NET 11 build, all 26 PostgreSQL-backed protocol/security tests and Aspire Docker smoke.
- The protocol suite verifies that concurrent dispatchers cannot claim or deliver the same outbox record twice; the first worker holds the lease while the second polls, and the record completes with one HTTP request and one attempt.
- The smoke validates networked OIDC login, two-BFF-container session continuity, direct OP logout and Back-Channel Logout revocation across both BFF instances.
- The smoke runs two issuer API processes sharing the issuer database, signing/encryption PFXs and Data Protection key ring. It verifies both can decrypt the same issuer session cookie, then issues an authorization code at the replica and redeems it at the primary; the replica also redeems/rotates the primary-issued refresh token. It kills the primary after the BFF accepts the Logout Token but before the primary persists the outbox acknowledgement. After lease expiry, the replica retries the same token ID; the BFF accepts the duplicate idempotently and the shared outbox is marked Delivered on attempt 2. The primary restarts and both instances observe the same state.
- The #204 smoke completes interactive OIDC login through the BFF replica with the browser redirected to the issuer replica; the replica serves the sign-in form, receives the credentials POST, issues the code and redeems it through the BFF replica's issuer backchannel. The primary BFF reads the shared session. It also validates refresh-token redemption and rotation in both issuer directions. It then kills the primary BFF during an ambiguous refresh-token response, leaves it down until the shared session lease expires, and has the surviving BFF replica attempt refresh. The replica does not replay the consumed token; it invalidates the shared session and requires reauthentication. After restart, the primary observes that same invalidation.
- The #204 smoke validates bidirectional cross-instance refresh-token rotation, full BFF login through the issuer replica, issuer-replica BCL failover and BFF process-kill recovery through the surviving replica. Workflow #203 failed on a test-helper URL assertion and credential-post target; corrected in #204. Earlier full validations include [#188](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47661738499) for BFF process-kill recovery, [#189](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47662455456) for deterministic outbox ambiguous-ack recovery, [#179](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47652267159) for multi-BFF continuity/revocation and [#175](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47651259951) for networked OP-to-BFF delivery.
- This remains POC-only. Real-browser Blazor integration and other crash points, real-browser Blazor integration, production client endpoint governance/SSRF controls, key protection/rotation, retention/operations, production migrations and full security review remain open. The POC's AppHost-generated PFX files and PostgreSQL Data Protection key ring are Development-only and do not define production key management.

See the root [Persistent Project Memory](../PROJECT_MEMORY.md) for branch policy, detailed evidence and handoff requirements.


## Blazor WebAssembly browser proof — current state (2026-12-06)

Implementation commit [`2c28bb62e2977534cfa48ec11cb3d723484957d7`](https://github.com/marcosbrandi/Auth-Gateway/commit/2c28bb62e2977534cfa48ec11cb3d723484957d7) adds a disposable same-origin Blazor WebAssembly client hosted by the BFF, the anonymous-safe `GET /bff/browser/session` DTO, local-only login return-path handling, and a Playwright .NET Chromium test. The client uses supported .NET browser credential options and C# event handlers; no custom application JavaScript was introduced.

The browser test targets BFF replica `localhost:7004` and issuer replica `localhost:7005`. It checks OIDC login/callback, Secure/HttpOnly/SameSite=Lax host-only cookie semantics, opaque cookie value, no browser call to `/connect/token`, no token fields/JWTs in BFF responses, no local/session storage, server-side refresh, reload continuity, missing-CSRF rejection and local logout.

Workflow #211 failed on the nested-client compile collision; #212 fixed the Playwright enum assertion; #213 exposed the Python/Secure-cookie mismatch. Commit `8184b37b1b2e46e7ef0b466c04d1bf5d95008774` isolated a dedicated Secure-cookie browser BFF and commit `878548488a870ca08034655ef0121fb76680c799` registered its 7006 OIDC callback. Workflow [#215](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47687111851) has passed the AppHost/API/BFF builds, 26 protocol/security tests, Playwright harness build and Chromium installation; the Aspire smoke is still in progress. **Gate B is not passed yet.** The implementation is a POC browser harness only; it does not settle production origin/domain topology, reusable BFF packaging or architecture approval.


## Browser refresh retry and cross-project contract reconciliation — 2026-12-12

- Current POC branch HEAD before this documentation update: `837321c18e75e1839e38de611f392e167a9de17b`; current executable fix: `f934fe252198211d2f6a0844500e930f8fcc5336`.
- CI #233's Chromium refresh timeout was caused by the browser-test BFF using the primary issuer's injected 50-second refresh delay against a 30-second backchannel timeout. The missing-CSRF HTTP 400 from logout was expected and was not the refresh cause.
- The fix routes only the browser-test BFF's server-to-server OIDC backchannel to the no-delay issuer replica; the browser-facing authority remains the primary issuer.
- CI #234 attempt 3 (after two failed attempts) again failed before any job steps. Build and protocol jobs had no steps, Aspire smoke was skipped, and no test/build evidence was produced. This remains an infrastructure/runner-startup blocker; Gate B is open and the code fix is unvalidated.
- The Proposed BFF contract on Auth-Gateway PR #1 now contains the two AI-Gateway requirements: validated consumer identity resolution before session issuance, and a one-time linking transaction bound to the existing local user/session. It remains unapproved and exact signatures remain open.
- AI-Gateway PR #30 is open/Draft at `ddd8190021aaa4c9716629e9203de4710f16e1b9`, stacked on PR #29 at `30fc3b43f8bdc36dbcf87cdd9c6e02a7b6ece84a`; Build #1687 and Documentation Governance #230 passed on that exact PR #30 head. Its consumer plan aligns with the revised contract: local identity and authorization remain AI-Gateway-owned; email never links; linking preserves the original local session.
- Next: get a valid runner execution for the browser fix; then prove the proposed public contract with a compiled consumer sample and security tests before API approval or package extraction.

Gate B remains open. No public package API is frozen, no package has been extracted/published, and no AI-Gateway login cutover is authorized by this documentation update.


## Cross-repository documentation closeout — 2026-12-12

- AI-Gateway PR #30's current head is `c0114b7f4d9ca9f7c2e187c8692e9294aaf9bafb`, still open/Draft and stacked on PR #29 at `30fc3b43f8bdc36dbcf87cdd9c6e02a7b6ece84a`. Documentation Governance #231 passed on the current head; Build #1688 was still running when checked. The preceding head `ddd8190021aaa4c9716629e9203de4710f16e1b9` passed Build #1687 and Governance #230.
- AI-Gateway PR #31 remains open/non-Draft against main. Its documentation refresh head is `310a0afa12fe3d3c425d578112cb542f10f13b81`; Global Governance #32 passed on that exact head.
- Auth-Gateway architecture PR #1 remains open/Draft at `cdc0619744c646a3d87220ce276e075999cbb7ae`; the revised BFF contract remains Proposed and uncompiled.
- The requirements-level reconciliation is complete in both repositories. Remaining technical gates are the successful real-browser validation of the `f934fe2` POC fix and a compiled consumer sample proving the public extension contract. No package API freeze, extraction, publication, merge or AI-Gateway login cutover has occurred.
