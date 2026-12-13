# Auth-Gateway — Persistent Project Memory

**Last updated:** 2026-12-12  
**Purpose:** Durable handoff and working-state memory for all development branches.  
**Canonical location:** repository root, `PROJECT_MEMORY.md`.


## Compiled consumer sample — 2026-12-12

- Owner-authorized isolated POC on branch `poc/consumer-sample` (from `poc/openiddict-dotnet11` head `5838d9b2`), delivered as a draft PR against `poc/openiddict-dotnet11`, not master. It adds `poc/openiddict-dotnet11/src/AuthGateway.Poc.ConsumerSample`, a disposable consumer host reusing the POC issuer via configuration, plus `ConsumerSampleHookTests` in the existing protocol-test project.
- Candidate BFF API shape (namespace `AuthGateway.Bff.Sample`, NOT frozen until owner approval), with the owner's 2026-12-12 signature-adjustment package applied: `builder.AddAuthGatewayBff(options)` (environment derived from `IHostEnvironment`, never a consumer-supplied flag) + `MapAuthGatewayBffEndpoints()`, `AuthGatewayBffOptions` fail-closed validation (`ClientSecret` kept for now; a credential-provider abstraction is a recorded evolution), `ILocalIdentityProvisioner.ResolveOrProvisionAsync` invoked after OIDC validation and before ticket/cookie with denial producing no local session, opaque string `LocalUserId`, closed `LocalIdentityDenial` enum plus optional detail, external identity without email (email can never link accounts; unknown identities provision their own local user), `IAccountLinkingService.BeginAsync/CompleteAsync` with one-time expiring hash-stored transactions bound to the current local user + OP session, completion intercepted before cookie sign-in preserving the original session with no new cookie, replay/mismatch/expiry failing closed, and a minimal session DTO without tokens, raw claims, roles or permissions. Second owner-approved signature package applied 2026-12-12: `ProviderSessionId` renamed to `SessionId` (the Auth-Gateway `sid`); `AccountLinkTransaction` exposes expiry only, its token internal to the BFF flow; no `EnableRefreshTokens` consumer option (refresh is contract behavior, offline access decided by issuer-side client credentialing); session DTO is `Authenticated` + `LocalUserId` only (no display name); hooks registered explicitly via `AddLocalIdentityProvisioner<T>()`/`AddAccountLinkingService<T>()`/`AddAuthGatewayBffHooks<T>()`.
- This does not publish a package, create production schema, accept/freeze the public API contract, or authorize merging into master. Remaining gates: owner decision on merging this sample into `poc/openiddict-dotnet11` for exact-SHA CI evidence and final approval/freezing of candidate signatures, browser-level proof of the linking callback, durable BFF session store integration, and exact-SHA CI evidence (the POC workflow triggers only on pushes to `poc/openiddict-dotnet11`, so the sample branch alone produces no CI run).

## Security audit "fix now" hardening — 2026-12-12

- Owner-authorized hardening from the 2026-12-12 public-repository security audit: the POC issuer now refuses to start outside Development (test login, seeded clients and development certificates are Development-only in effect), the `.local` mDNS redirect/post-logout URIs were removed from the client seed (tests use `https://localhost:7002`), the BFF sends baseline security headers plus `Cache-Control: no-store` on `/bff/session` and `/bff/csrf`, the POC workflow uses `persist-credentials: false`, job timeouts and 7-day artifact retention and no longer dumps Aspire/container logs or login headers into the public CI log, browser-test diagnostics no longer print page body/DOM/BFF response bodies and redact query/credential-like values, and Microsoft packages/SDK were bumped to the 11.0.1 servicing line (SDK 11.0.101; Npgsql EF provider stays 11.0.0, no 11.0.1 published).
- AppHost loopback: Aspire does not guarantee loopback-only binding for the fixed published ports 7001-7006, so the POC README now carries an explicit localhost-only warning; diagnostics endpoints remain Development-only (session diagnostics mapped only in Development; refresh/BCL diagnostics require Development-only fault-injection delays).
- This hardening does not accept ADRs/contracts or claim production readiness. Remaining production gates include logout CSRF/consent policy, BCL destination (SSRF) validation, production key protection/rotation, rate limiting, retention/operations and the compiled consumer contract sample.

## Gate B cookie assertion correction — 2026-12-12

- Workflow [#235](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/49013079812) attempt 1 never started jobs (account billing/spending limit while the repository was private). Attempt 2, rerun after the repository became public on exact head `62b449200d0f01593ca964dfae918e42972e1d12`, started normally: `build` passed, `protocol-tests` passed, and `aspire-smoke` passed its networked checks plus browser login, missing-CSRF rejection and refresh completion. It failed only the browser test assertion comparing the renewed session cookie value with the original.
- Root cause: the assertion was invalid, not the refresh. `EfTicketStore` reuses the same server-side handle (`bff.session-handle`), but the ASP.NET Core cookie handler Data-Protection-protects the session key with a random IV per issuance, so cookie bytes differ even for the same session.
- Correction in this commit: the browser test now asserts the renewed cookie remains HttpOnly/Secure/SameSite=Lax and opaque (not a JWT), and proves the ORIGINAL cookie still authenticates against `/bff/browser/session` after refresh — i.e. the same server-side session was renewed, not replaced. Authenticated state after reload remains asserted as before.
- Correction commit `4a17dbc61191e7a61f7674a1b7751e01a1cb0d1d` on `poc/openiddict-dotnet11`. Workflow [#236](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/49025284278) on that exact head completed with **success** (all jobs: build, protocol-tests, aspire-smoke including the real Chromium Blazor/BFF test). **Gate B is closed** for the isolated POC: real-browser login, HttpOnly/Secure host-only opaque cookie, antiforgery/CSRF rejection, refresh renewing the same server-side session, reload persistence and local logout are validated. This does not accept ADRs/contracts, authorize merge/package extraction, or claim production readiness; production key protection, registration/SSRF governance, retention/operations and the compiled consumer contract sample remain open.

## Cross-repository working rule

Before work in either Auth-Gateway or RockPedia, consult the latest `PROJECT_MEMORY.md` from both repositories. Auth-Gateway is actively evolving and its current memory must be checked before any RockPedia authentication/identity/OIDC/BFF/session/logout integration work. Auth-Gateway work affecting consumer contracts must also consult RockPedia's memory. Verify live branches, PRs and exact-SHA CI rather than treating memory statements as proof of current implementation. For shared-contract changes, update both repository memories and relevant docs on their owning branches; reconcile cross-project status at closeout. The root `AGENTS.md` makes this mandatory.

## AI-Gateway live PR/CI snapshot — 2026-12-12

- AI-Gateway PR #30 remains open/Draft at `feature/auth-gateway-integration`, latest head `ddd8190021aaa4c9716629e9203de4710f16e1b9`, based on PR #29 head `30fc3b43f8bdc36dbcf87cdd9c6e02a7b6ece84a`. On this exact head Build #1687 is pending and Documentation Governance #230 is in progress; do not claim either passed yet.
- AI-Gateway PR #31 remains open/unmerged against main `332b89356cd1169b2783c5e9251a345f4ce3c76c`, latest head `fb9a6a3d9276921002c1301b20d1af0ab660f025`; Global Governance #31 is in progress. Previous run #30 passed only on its previous head `2a545ab3c5602c5badc38e72339c65c2cfdc5286`.
- AI-Gateway PR #29 remains open/Draft at `30fc3b43f8bdc36dbcf87cdd9c6e02a7b6ece84a`.

## Cross-repository snapshot — 2026-12-12

- AI-Gateway PR #29 remains open/Draft at `30fc3b43f8bdc36dbcf87cdd9c6e02a7b6ece84a`.
- AI-Gateway PR #30 remains open/Draft on `feature/auth-gateway-integration`, latest HEAD `680cf9b9d435065a511410007f89302d666b2cf7`, stacked on PR #29. Documentation Governance #229 passed on this exact SHA; Build #1686 is still in progress. Build #1685 on the preceding docs head was cancelled by the newer push.
- AI-Gateway PR #31 remains open and unmerged against main HEAD `332b89356cd1169b2783c5e9251a345f4ce3c76c`, latest head `2a545ab3c5602c5badc38e72339c65c2cfdc5286`. Global Governance #30 passed on this exact SHA. Do not treat PR #31 as merged into main.
- Auth-Gateway architecture PR #1 remains open/Draft on `foundation/identity-architecture`, HEAD `93a2aa3211c68e656fedeea4d1aa5af2c388a77c`; GitHub currently reports `mergeable=false`. The revised BFF contract is still Proposed.
- Auth-Gateway POC branch HEAD is `83206081c24fdb86a305521855d4d2b4b1638547`; code fix `f934fe252198211d2f6a0844500e930f8fcc5336` is not validated because CI #234 failed before any job steps started. Gate B remains open.

## Browser refresh root cause and fix attempt — 2026-12-12

The CI #233 browser failure was traced to a test-topology conflict, not to the missing-CSRF rejection:
- The primary issuer AppHost resource has `Poc__RefreshResponseDelayMilliseconds=50000` for a separate crash-recovery smoke scenario. The middleware intentionally holds the successful refresh-token response after rotation.
- `BffRefreshService` uses the OIDC backchannel with a 30-second timeout.
- The dedicated browser-test BFF was also using the primary issuer as its server-to-server backchannel. Its browser refresh therefore hit the deliberate 50-second delay and could not complete within the BFF timeout / Playwright's 30-second wait.
- The HTTP 400 on `/bff/logout` in CI #233 is the expected missing-CSRF rejection exercised immediately before refresh; it is not the identified cause of the refresh timeout.

### Fix attempt

- Commit [`f934fe252198211d2f6a0844500e930f8fcc5336`](https://github.com/marcosbrandi/Auth-Gateway/commit/f934fe252198211d2f6a0844500e930f8fcc5336) changes only the dedicated browser-test BFF's `Oidc:BackchannelAuthority` to the issuer replica, which shares the issuer database/signing state but has no injected 50-second refresh delay.
- The browser-facing `Oidc:Authority` remains `http://localhost:7001/`; browser authorization redirects still target the primary issuer. Only server-to-server discovery/token calls use the replica. Cross-instance authorization-code and refresh-token operations are covered by earlier POC smoke evidence.
- Workflow [#234](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/49002301541) on this exact code SHA failed in runner startup: the build and protocol jobs were marked failed with no steps created, Aspire smoke was skipped, and no logs/tests were produced. One failed-job rerun produced the same no-step failure. This is **not** evidence for or against the code fix; do not report CI as passed.
- Current code branch HEAD is `f934fe252198211d2f6a0844500e930f8fcc5336`; this memory/status follow-up is documentation-only. The browser fix remains unvalidated until a workflow run actually starts its jobs and the Chromium test passes.

## Live status reconciliation — 2026-12-12

This update supersedes the 2026-12-06 browser-gate status below where the two conflict. Live branch and CI evidence was checked on 2026-12-12.

### Active POC branch and exact validation

- Active executable branch: `poc/openiddict-dotnet11`.
- Current branch HEAD: [`f3c0fc9860ea2f965d189ea1a1a81042eb6797c6`](https://github.com/marcosbrandi/Auth-Gateway/commit/f3c0fc9860ea2f965d189ea1a1a81042eb6797c6), commit date 2026-12-09, message: `Align development antiforgery cookie with HTTP localhost`.
- The commit changes only the antiforgery cookie's Development SecurePolicy to `SameAsRequest`; non-Development remains `Always`. The BFF authentication/session cookie keeps its stricter policy.
- Workflow [#233](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/48303164794) is the latest run found for this exact HEAD and **failed overall**:
  - `build`: passed (AppHost, API and BFF container builds).
  - `protocol-tests`: passed (26 PostgreSQL-backed protocol/security tests).
  - `aspire-smoke`: failed in the real Chromium Blazor WebAssembly/BFF test.
- The browser flow reached successful OIDC login, rendered the authenticated user, and confirmed the opaque browser session. The test then timed out waiting for the UI text `Refresh completed successfully.`. Diagnostics also recorded an HTTP 400 for `/bff/logout`; the log does not establish that this 400 caused the refresh assertion failure. The refresh failure's exact request/response cause remains to be isolated.
- **Gate B remains open.** Do not describe the real-browser Blazor/CSRF/refresh proof as passed. The earlier HTTP-based multi-replica protocol/failover evidence remains valid for the exact SHAs/workflows recorded below, but does not substitute for this browser test.

### Consumer contract dependency

- AI-Gateway PR [#30](https://github.com/marcosbrandi/AI-Gateway/pull/30) remains open and Draft on `feature/auth-gateway-integration`, HEAD `05171ae53d779410ccdfa050faf047d731ba1e6c`, based on PR #29 branch head `30fc3b43f8bdc36dbcf87cdd9c6e02a7b6ece84a`.
- Its consumer plan requires a supported BFF extension point that runs local identity provisioning **after OIDC validation but before the BFF persists/issues the consumer session**. Provisioning failure, inactive local user, or explicit-link-required result must prevent session issuance.
- The same consumer plan requires a separate explicit account-linking flow: a one-time server-side transaction bound to the already-authenticated local user and session, with callback validation and replay/session-change rejection. Email equality must never link accounts.
- The current `docs/architecture/bff-public-api-contract.md` is still Proposed and does not yet specify these two consumer integration capabilities as public contracts. Add them to the proposal and required contract tests before API freeze or package extraction. Keep AI-Gateway's local user, role and account-linking rules consumer-owned; the generic BFF must not own them.
- Auth-Gateway architecture PR [#1](https://github.com/marcosbrandi/Auth-Gateway/pull/1) remains open and Draft on `foundation/identity-architecture`; its last verified head is `edde9c80504be59bd9d319828f33803e74995ce0`. Proposed contracts remain unapproved.

### Next gates

1. Diagnose and fix the Chromium refresh test failure on `poc/openiddict-dotnet11`; rerun the full workflow and record exact-SHA evidence.
2. Revise the Proposed BFF public API contract to specify pre-session consumer provisioning and explicit one-time account-linking transaction support, including fail-closed ordering and tests.
3. Reconcile the contract against the AI-Gateway consumer plan and update both repository memories on their owning branches.
4. Do not freeze public signatures, extract/publish packages, merge PRs, or treat the POC as production-ready without the relevant review and authorization.

## Latest active work — Blazor WebAssembly browser proof (2026-12-06)

Initial browser implementation: [`2c28bb62e2977534cfa48ec11cb3d723484957d7`](https://github.com/marcosbrandi/Auth-Gateway/commit/2c28bb62e2977534cfa48ec11cb3d723484957d7). Follow-up compile-isolation correction: [`345ed250c384c712c1402aab67be07e7caa30e3a`](https://github.com/marcosbrandi/Auth-Gateway/commit/345ed250c384c712c1402aab67be07e7caa30e3a). Playwright enum fix: [`617317f8551bb1a3ae35aa15fa684771de4fddd6`](https://github.com/marcosbrandi/Auth-Gateway/commit/617317f8551bb1a3ae35aa15fa684771de4fddd6). Cookie-isolation fix: [`8184b37b1b2e46e7ef0b466c04d1bf5d95008774`](https://github.com/marcosbrandi/Auth-Gateway/commit/8184b37b1b2e46e7ef0b466c04d1bf5d95008774). Follow-up [`878548488a870ca08034655ef0121fb76680c799`](https://github.com/marcosbrandi/Auth-Gateway/commit/878548488a870ca08034655ef0121fb76680c799) registers the browser host callback URI; this is the current POC code head; subsequent commits `baa2e21`, `0d34553`, `f923478`, `4a4fde9`, `8a12a8b` and `6626e91` only synchronized project memory/status/POC documentation.

- Added a disposable .NET 11 Blazor WebAssembly client under `poc/openiddict-dotnet11/src/AuthGateway.Poc.Bff/Client/`, served as static assets by the same BFF host/origin. The BFF Docker build context remains the BFF project directory; its Dockerfile now restores the referenced client project too.
- The client uses the supported `BrowserRequestCredentials.Include` API for same-origin BFF calls. Application code is C#/.NET; the only JavaScript loaded is the framework-owned Blazor WebAssembly bootstrap, not custom application JavaScript.
- Added anonymous-safe, cache-disabled `GET /bff/browser/session` returning only authentication state and display name. The existing diagnostic `GET /bff/session` remains protected and unchanged for protocol tests.
- `GET /bff/login` now accepts only a local return path; the default remains `/bff/session` for existing tests, while the Blazor client returns to `/`.
- The BFF session cookie is now always marked Secure, including the disposable Development host. The browser test runs against `http://localhost:7004`; Chromium's localhost secure-context exception must be verified by the real-browser test.
- Added `AuthGateway.Poc.BrowserTests` using MSTest and Playwright .NET 1.65.2. The Chromium scenario checks the issuer-replica authorization redirect, opaque HttpOnly/Secure/SameSite=Lax host-only cookie, no token endpoint request or token material in BFF responses, empty local/session storage, server-side refresh with the same opaque session handle, reload continuity, missing-CSRF rejection and local logout.
- Workflow [#211](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47685867315) failed its protocol-test build on exact commit `2c28bb62e2977534cfa48ec11cb3d723484957d7`: the BFF Web SDK glob also compiled the nested Blazor client's top-level `Program.cs`, producing CS8802. The build job was cancelled by the next push before its BFF container build completed; no browser test ran. Commit `345ed250c384c712c1402aab67be07e7caa30e3a` excludes `Client/**/*.cs` and `Client/**/*.razor` from BFF compilation and adds an explicit Release build of the Playwright test project before browser installation. Workflow [#212](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47685998462) passed the 26 protocol/security tests, AppHost build and both Docker image builds, but failed before Aspire because the browser harness compared a string with Playwright's `SameSiteAttribute` enum (CS0411). Commit `617317f8551bb1a3ae35aa15fa684771de4fddd6` corrected the assertion. Workflow [#213](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47686348813) then passed the 26 tests, AppHost/BFF/API builds, browser harness build and Chromium installation, but the existing Python HTTP smoke failed after the BFF session cookie was marked Secure in Development: urllib does not send Secure cookies over HTTP localhost, causing a repeated OIDC challenge. No browser test ran. Commit `8184b37b1b2e46e7ef0b466c04d1bf5d95008774` restores SameAsRequest for ordinary Development hosts, keeps Always for non-Development, adds `Bff:ForceSecureCookies` for a dedicated third browser-test BFF on port 7006, and moves the Chromium test to that host (issuer primary 7001). The browser BFF uses a distinct Aspire resource name so the Python primary-container crash test still finds exactly one primary BFF. Workflow [#214](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47686997795) is running on the pre-registration commit and may fail at OIDC callback validation. Commit `878548488a870ca08034655ef0121fb76680c799` registers `http://localhost:7006/signin-oidc` and starts workflow [#215](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47687111851). Until #215's full smoke and Chromium test pass, **Gate B remains open**.
- This is a disposable POC client, not `AuthGateway.Bff`, `AuthGateway.Templates`, a reusable Blazor package, or an approved production hosting/domain decision. No merge, deployment, package publication or ADR acceptance is implied.

## Live cross-branch snapshot — 2026-12-06

This snapshot was reconciled against live GitHub refs immediately before this memory synchronization. The SHAs below are the branch heads before the documentation-only memory synchronization commit; re-fetch refs before a later handoff.

| Branch | Head before this memory sync | Scope / status |
|---|---|---|
| `master` | `9c024a3079b063d61faa6a465aa2703a6407c33d` | Default branch; legacy baseline. It does not yet contain `PROJECT_MEMORY.md` or `AGENTS.md`. |
| `foundation/identity-architecture` | `d64c3d0525a5d95e89d655f1d2da98c59784baee` | Architecture/docs branch; PR [#1](https://github.com/marcosbrandi/Auth-Gateway/pull/1) remains Draft/open against `master`. Proposed contracts and ADRs remain proposals. |
| `poc/openiddict-dotnet11` | `6626e911b9d12458e4672fb7d1ef2c7ee25846a3` | Active executable .NET 11 POC; #204 validates the multi-replica protocol/failover baseline. Blazor WebAssembly/Playwright Gate B proof is implemented; latest code commit `8785484` adds the dedicated Secure-cookie browser BFF and registered 7006 callback. Workflow #215 passed build, 26 protocol/security tests, Playwright harness build and Chromium installation; Aspire smoke remains in progress. |
| `poc/openiddict-dotnet10` | `fa1a2ddefe979c9453bdb2b7ee101b95bbb4647a` | Historical POC retained as reference; not the active implementation target. |

### Latest verified POC evidence

Workflow [#204](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47681246550) passed all three jobs on exact commit `fd5ba08f6afb13059ff3cbd0206d175878c53153`: .NET 11 build, all 26 PostgreSQL-backed protocol/security tests and Aspire Docker smoke. #204 validates the complete BFF-initiated browser redirect/login through the issuer replica: the BFF replica directs the browser to `localhost:7005`, the sign-in form and credentials POST are served by the replica, the authorization endpoint issues the code there, and the BFF replica redeems it through its Docker backchannel. The primary BFF then reads the shared session. The protocol suite includes concurrent outbox single-claim validation and deterministic ambiguous-ack dispatcher recovery. The Aspire smoke runs two issuer API processes and two BFF containers over Docker with shared PostgreSQL-backed stores and Development-only signing/encryption PFX and Data Protection arrangements.

The smoke validates networked OIDC login and Back-Channel Logout revocation across both BFF containers. It starts interactive login through the BFF replica; that BFF redirect still uses the primary issuer. Separately, the smoke sends an authenticated authorization request directly to the issuer replica using the browser's shared OP session cookie, verifies the replica returns an authorization code, and redeems that code at the primary. Thus the replica authorization endpoint and shared issuer-cookie decryption are tested, while a full BFF redirect/challenge chain configured to direct the browser to the replica is not. The primary BFF can then read the session created by the replica. Both issuer instances redeem and rotate refresh tokens issued by the other. The smoke kills the primary issuer after the BFF accepts a Logout Token but before outbox acknowledgement persistence; after lease expiry, the replica retries the same token, receives idempotent success and marks the shared outbox Delivered. It also kills the primary BFF during an ambiguous refresh response; while it remains down, the surviving replica waits for lease expiry, does not replay the consumed refresh token, invalidates the shared session and requires reauthentication. After restart, the primary observes that invalidation.

Earlier validations remain relevant: #175 networked issuer-to-BFF delivery; #179/#183 two-BFF session continuity/revocation; #188/#200 BFF process-kill recovery; #189 deterministic dispatcher ambiguous-ack retry; #192 concurrent outbox single-claim; #199 issuer-replica BCL failover and first cross-instance token direction. Workflow #203 failed in the Aspire smoke because its helper compared the expected issuer authority without `/connect/authorize` and posted credentials to the primary; both test-harness issues were corrected in #204. #204 is the latest full CI evidence and supersedes earlier claims that reverse-direction refresh or BFF replica failover were untested.

Important boundary: the BFF-driven replica login is validated by an HTTP-based browser-flow smoke, not a real browser/Blazor application. Browser cookie behavior, same-origin deployment, antiforgery and the no-JavaScript Blazor integration still require real-browser validation. The issuer and BFF process-kill scenarios cover the specific tested refresh and BCL acknowledgement windows, not every crash point or arbitrary active-request failover. The PFX and PostgreSQL Data Protection setup is Development-only, not production key management. These are POC validations, not production-readiness evidence. Production gates include real-browser Blazor integration, broader grant-family isolation, remaining crash boundaries, signing-key rollover, client callback governance/SSRF controls, production key protection, retention/operations and full security review.

RockPedia's `foundation/architecture` memory was consulted earlier; this POC work does not change a shared consumer contract. Reconcile cross-repository snapshots before the next RockPedia integration task.

These are POC validations, not production-readiness evidence. The current branch may advance with documentation-only commits; always re-check exact SHA and latest CI.

### Cross-branch synchronization rule

This file is the repository-level memory, not a branch-local diary. Every active development branch must carry and update it when work changes project state. The branch owning a change updates its copy; other active branch copies are reconciled when their scope or handoff depends on that change. The default branch receives the reconciled global snapshot through the normal reviewable consolidation path, never by silently redirecting a write to `master`. See root `AGENTS.md` for mandatory preflight and closeout steps.

## Governing rule — memory follows the work, not the default branch

This file is the repository's persistent working memory. It must be maintained from **every branch that is actively being developed**, not only from `master` or a future consolidated branch.

1. Every substantive implementation, architecture, test, CI, security or documentation change must update this file on the **same development branch**. Include the update in the same commit where practical, or in an immediate follow-up commit before handing work off.
2. The update must record what changed, the exact branch, relevant commit(s), verified test/CI evidence, known failures, limitations, decisions and next gates. Distinguish implemented, tested, proposed, accepted and production-ready; these are not interchangeable.
3. If multiple branches are active, each branch must carry a current copy of this memory. Record branch-specific work explicitly; do not overwrite another branch's still-relevant work.
4. When cherry-picking, merging or consolidating branches, reconcile the memory from **all participating branches**. Preserve the newest verified evidence and unresolved work; resolve conflicts deliberately rather than choosing one file wholesale.
5. Do not make a memory-only commit to `master` merely to make the memory visible there. Update the branch where the work is happening. The consolidated/default branch receives the reconciled memory when that branch is legitimately updated.
6. Before reporting status or ending a work session, inspect the current branch head and latest relevant CI run. Record exact outcomes and commit SHAs. Never report a running, skipped, cancelled or failed job as passed.
7. Keep this file concise enough to serve as a handoff. Put detailed contracts, rationale and implementation evidence in their specialized documents and link them here.
8. Never store secrets, credentials, private keys, tokens or personal data in this file.

The root `README.md` points to this rule. `docs/project-status.md` is the high-level project status; this file is the durable cross-branch working memory.

## Project identity and boundaries

- Auth-Gateway is the central OIDC identity authority for RockPedia and other consuming applications.
- Auth-Gateway owns central identity and authentication. Each consumer owns its local profile, roles, permissions, BFF, session database, cookies, ticket store and local authorization.
- Consumer BFFs must not share runtime session state or database ownership with the issuer or other consumers.
- Stable external identity is the pair `(iss, sub)`; never automatically link accounts by matching email.
- Keep architecture decisions explicitly classified as Accepted, Proposed, Open, Deferred or Implemented. A working POC does not accept an ADR or finalize a public API.
- HML/PRD hosting and deployment decisions remain deferred to the joint architecture across AI-Gateway, Auth-Gateway and RockPedia.

## Development baseline

- Target runtime: .NET 11 / C# 15.
- Local DEV: Docker is mandatory for application/infrastructure workloads; Aspire is mandatory for orchestration.
- PostgreSQL is the initial relational persistence target.
- Prefer free/open-source dependencies and avoid paid subscriptions unless explicitly approved.
- Keep startup files small, use focused extension classes, vertical slices and lightweight CQRS; avoid unnecessary generic abstractions and custom JavaScript.
- Do not modify AI-Gateway as part of Auth-Gateway work.
- Do not merge, deploy, publish packages, create production migrations, delete branches or accept Proposed ADRs without explicit authorization.

## Branch map and ownership

| Branch | Purpose | Current state |
|---|---|---|
| `master` | Existing baseline/default branch | Not the active development target for the current BFF/BCL work |
| `foundation/identity-architecture` | Architecture, public contracts, ADRs, project status and evidence | Active documentation/architecture branch; ADRs remain Proposed unless explicitly accepted |
| `poc/openiddict-dotnet11` | Executable OpenIddict/.NET 11 spike, BFF and protocol/security tests | Active isolated POC; CI validates the POC, not production readiness |
| `poc/openiddict-dotnet10` | Historical .NET 10 POC | Preserved reference; do not replace or delete without authorization |

The architecture branch and executable POC branch are intentionally separate. Do not describe the POC as merged product code.

## Current verified implementation — isolated .NET 11 POC

The `poc/openiddict-dotnet11` branch contains an executable issuer/BFF spike using .NET 11, OpenIddict 7.10.1, PostgreSQL, Aspire and Docker.

Implemented in the POC:

- OIDC Authorization Code + PKCE issuer and independent server-side BFF.
- Consumer-owned BFF session/ticket persistence and protected server-side ticket storage.
- Durable refresh coordination using database leases/fencing and ambiguity handling.
- RP-Initiated Logout with local-first BFF revocation and validated post-logout redirect.
- OP session identifiers (`sid`) and OP session/client associations.
- OIDC discovery metadata for `backchannel_logout_supported` and `backchannel_logout_session_supported`.
- Signed Back-Channel Logout Tokens with required event, issuer, single-client audience, `iat`, `exp`, `jti`, `sub`, `sid`, `typ=logout+jwt` and RS256.
- Durable issuer outbox with leases/fencing, bounded retry, token/JTI stability across retries and expiry handling.
- BFF Back-Channel Logout receiver with issuer/audience/signature/algorithm/type/time/event/nonce validation, replay protection, client/session isolation and idempotent revocation.
- Networked Aspire smoke proving a separate issuer/API container delivers its persisted Logout Token over the Docker network to the BFF container, which revokes the still-present browser session.
- HTTP delivery does not automatically follow redirects. Unknown signing key is treated as potentially transient: the BFF requests discovery refresh and returns 503 so the issuer can retry.

### CI evidence

| Workflow | Commit | Result | Meaning |
|---|---|---|---|
| [#167](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47648556427) | `9d898a7d248db6136f0fd2e7afb8fcf6a31e9c6b` | Passed all jobs | Baseline BCL implementation and tests |
| [#168](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47648960672) | `51437453ddcb3991a34d1c3d2f6101f864778d7b` | Passed all jobs | RS256 alignment, no-redirect delivery and retryable unknown-key handling |
| [#169](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47649388024) | `9df8a79bdcc3dbef22790981d8840676e9b4858b` | Failed protocol test | Test assertion counted unrelated replay rows in a shared database; not evidence of a product regression |
| [#170](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47649548747) | `7d3136274e8b4dba9fc23efd554a8816c247c3e4` | Passed all jobs, including Aspire smoke | Test assertion scoped to its own JTI/session; unknown-key retry behavior verified without unrelated shared test data |
| [#175](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47651259951) | `73f2ed60ed5ffe6b347ad0adc23cf6c7493d04ab` | Passed all jobs, including networked Aspire BCL smoke | Separate API/BFF containers completed OIDC login, direct OP logout, HTTP Logout Token delivery and persisted BFF session revocation |
| [#179](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47652267159) | `877e75f3ed9f79c3f07d788e3d6e3d0f3ab91372` | Passed all jobs | Two BFF containers shared opaque-cookie/ticket continuity and observed Back-Channel Logout revocation |
| [#182](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47652939231) | `3d4aab053a5dc5a2d215947dec5e33bae9360614` | Passed all jobs | Full workflow rerun on a documentation revision |
| [#183](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47653469520) | `3347932c0f9ccc20a4db003d22fc644da5dcd15e` | Passed all jobs | Full workflow rerun; revalidated two-BFF-container session/logout smoke |
| [#185](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47654317222) | `ef83dc39324d25f1d77f387c658d552a4ebfc5b0` | Failed | Smoke harness used a fixed Docker published-port assumption; corrected in follow-up commits |
| [#186](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47654941325) | `fcf60440753756c8e33d32144e7fe5da269d60ae` | Failed | Container selection/parser issue in smoke harness; corrected afterward |
| [#187](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47659303628) | `afadfebea70f7608460eb0abcafdecbc0148c450` | Failed | Transient Docker port-proxy reset during restart health polling; fixed by retrying OSError |
| [#188](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47661738499) | `1f69aa4522d607a77e6a461d2145371b3e743dfc` | Passed all jobs | BFF container kill/restart during ambiguous refresh response; no replay of consumed refresh token |
| [#189](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47662455456) | `1d302509c5e69659e1092ddd7f514bb27d3dec29` | Passed all jobs | 25 protocol/security tests; deterministic BCL outbox ambiguous-ack retry and Aspire smoke |
| [#190](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47665441570) | `e86f9c1ae6de3b795b7ba282453f5b4d53664832` | Cancelled | Superseded by the follow-up commit wiring the new dispatcher constructor into the test harness |
| [#191](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47665517265) | `8136f495028910b860d0d4860de643e1e58fc1c0` | Passed all jobs | 25 protocol/security tests; real issuer kill after BFF BCL acceptance and same-token retry; real BFF kill during ambiguous refresh |
| [#192](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47666653426) | `bdd9dad28a0b69a31085c9e2511c9de8c319c6d2` | Passed all jobs | 26 protocol/security tests; concurrent dispatchers cannot claim/deliver the same outbox record twice; issuer and BFF crash-recovery smoke rerun |
| [#193](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47667905030) | `b49dcec18f82cd3860181fe2a7f255ada30fcd76` | Cancelled | Superseded while wiring the issuer replica smoke and readiness checks |
| [#194](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47667976633) | `27187942330b4322ea01f50af421d4bf338926bd` | Cancelled | Superseded by the follow-up readiness-check correction |
| [#195](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47668040250) | `c85cdef896af2b2ff5ced97265bef03f156a28ef` | Failed build | Data Protection registration extension namespace was missing; fixed in #196 |
| [#196](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47668196674) | `dfded4cccd6a48c7fd2a47cee12d62b94ec34bc1` | Passed all jobs | 26 protocol/security tests; two issuer processes share DB, certificates and Data Protection keys; primary killover to replica and shared session-cookie validation; BFF crash recovery |
| [#197](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47669133583) | `09de91f9e8e3bcd4c3d45d03c28cbaad37e8c0d2` | Cancelled | Superseded by smoke helper cleanup |
| [#198](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47669160932) | `12c6f772bc7f2a6b1c3d2c7c0e8a6a0c3b8b4d21` | Failed smoke | Direct cross-replica test hit the intentional 50-second primary refresh-response fault injection; test was narrowed to exercise primary-issued refresh redemption on replica |
| [#199](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47669642905) | `e44177f62367a501f56261d59e15734fd363bf7e` | Passed all jobs | 26 protocol/security tests; replica-issued authorization code redeemed by primary; primary-issued refresh token redeemed/rotated by replica; two-issuer BCL failover and BFF crash recovery |
| [#200](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47670502009) | `bf072f830fa40aa1fcc6aa4322d6d18475f356cc` | Passed all jobs | 26 protocol/security tests; primary BFF killed during ambiguous refresh; surviving replica invalidates shared session after lease expiry without replay; restarted primary observes invalidation |
| [#201](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47677350606) | `326b1213c2a8891d120617ca35b06501e5b535b7` | Passed all jobs | 26 protocol/security tests; interactive OIDC login initiated through BFF replica, token exchange sent to issuer replica, primary BFF reads shared session; multi-BFF BCL revocation, issuer failover and BFF refresh failover all passed |
| [#202](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47679101680) | `db9d666edae6a0c8700bc519cdd0449fbc6bd623` | Passed all jobs | 26 protocol/security tests; both issuers redeem and rotate refresh tokens issued by the other; BFF replica login/session continuity, issuer BCL failover and BFF refresh failover passed |

The latest verified successful full run is **#202** on exact commit `db9d666edae6a0c8700bc519cdd0449fbc6bd623`. Build, all 26 PostgreSQL-backed protocol/security tests and Aspire smoke passed. Two issuer API processes share the issuer database, AppHost-generated signing/encryption PFXs and a PostgreSQL-backed Data Protection key ring with the same application name; both decrypt the same issuer session cookie. OIDC interoperability is validated across both issuer directions: the replica issues an authorization code redeemed by the primary, and both instances successfully redeem and rotate refresh tokens issued by the other. An interactive login initiated through the BFF replica redirects the browser to the primary issuer; the BFF replica handles the callback and redeems the code through its own issuer-replica backchannel, then the primary BFF reads the shared session created by the replica. Issuer BCL failover is proven by killing the primary after consumer acceptance but before outbox acknowledgement; the replica retries the same token and marks the shared outbox Delivered. BFF failover is also proven: the primary BFF is terminated during an ambiguous refresh, the surviving replica waits for lease expiry, refuses to replay the consumed refresh token, invalidates the shared session, and the restarted primary observes that invalidation. Both BFFs observe Back-Channel Logout revocation. Browser-facing issuer authorization still uses the primary; remaining crash boundaries and production operational gates are open. These are POC validations, not production key-management evidence. The branch head may advance with documentation-only commits; always re-check exact SHA and later runs.

### Explicit production gates still open

- Process-crash/failover coverage: #200 proves primary BFF termination during ambiguous refresh, lease expiry, recovery by the surviving replica, shared session invalidation and visibility after primary restart. #196/#199/#200 prove issuer primary killover to a second API process after BCL consumer acceptance. Other crash points and BFF process-kill recovery during arbitrary active requests remain open.
- CI #201 additionally proves interactive OIDC login initiated through the BFF replica: the browser-facing authorization flow goes to the primary issuer, the callback is handled by the BFF replica, and its backchannel redeems the code at the issuer replica; the primary BFF then reads the shared session. The issuer browser-facing authorization endpoint is still primary-only, and reverse-direction refresh-token redemption remains open. BFF refresh failover and issuer BCL dispatcher failover across two processes are proven in #196/#199/#200/#201. The AppHost-generated PFXs and PostgreSQL Data Protection key ring are Development-only and not a production key-management design.
- Real-browser integration and broader issuer grant-family isolation.
- Signing-key rollover with overlapping JWKS keys, refresh timing and token expiry.
- Governed client registration for `backchannel_logout_uri`, including HTTPS, redirect, DNS/IP and SSRF/private-network protections.
- Production schema/migration ownership, outbox/replay retention, dead-letter operations, metrics, alerts and replay procedures.
- Production signing-key and Data Protection key storage, rotation, encryption at rest, backup and restore. The POC's AppHost-generated PFX files are unencrypted Development credentials; the issuer Data Protection key ring is persisted in PostgreSQL without production key encryption.
- Rate limiting/resource controls and full OIDC BCL conformance/security review.

No package extraction, production migration, deployment or production-readiness claim is authorized by these POC results.

## Architecture branch status

The `foundation/identity-architecture` branch contains proposed BFF public API, durable session/ticket store, refresh coordination, OIDC lifecycle, RP/BCL logout and Blazor WASM integration contracts, plus ADRs and project status.

- BFF packages remain proposed, not extracted/published.
- The BFF public API contract is a design proposal, not a finalized public API.
- Durable session/refresh ADR remains Proposed.
- Production schema/migrations are not created.
- BCL POC evidence is documented in `docs/architecture/bff-backchannel-logout-poc-evidence.md`.
- Keep production gates visible; do not convert POC completion into production acceptance.

## Working protocol for future sessions

At the start of work:
1. Identify the repository and exact active branch; never assume `master`.
2. Fetch the latest branch head and read this file plus the relevant project/architecture status.
3. Check the latest CI runs for the branch before making claims.
4. Preserve branch separation and existing user constraints.

During work:
1. Make every GitHub write explicitly target the intended branch and use an expected-head/fast-forward update.
2. Do not use force-push or silently write to the default branch.
3. Keep tests and docs aligned with the implementation; capture failures honestly.
4. Update this memory on the branch being changed.

At handoff:
1. Re-fetch the branch head after all commits.
2. Verify the relevant CI outcome for that exact commit.
3. Update `PROJECT_MEMORY.md` and `docs/project-status.md` where appropriate.
4. State what passed, what failed or remains unverified, and what is still prohibited/pending.


## Supplemental live reconciliation — 2026-12-12 (runner retry and consumer-contract alignment)

This section supersedes earlier cross-project snapshots and next-gate wording in this file where they conflict. Live refs, the latest workflow attempt, and both consumer/contract documents were rechecked.

### Current branch and browser validation

- Active POC branch: `poc/openiddict-dotnet11`. Current branch HEAD before this documentation update: `837321c18e75e1839e38de611f392e167a9de17b`; the latest executable change remains `f934fe252198211d2f6a0844500e930f8fcc5336`. The newer branch commits are documentation-only.
- CI [#233](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/48303164794) passed the build and all 26 PostgreSQL-backed protocol/security tests, but failed in the real Chromium refresh assertion. The browser had completed OIDC login and rendered the authenticated session.
- Root cause: the browser-test BFF called the primary issuer's intentionally delayed 50-second successful refresh response while its backchannel timeout was 30 seconds. The preceding HTTP 400 from `/bff/logout` was the expected missing-CSRF rejection, not the refresh cause.
- Fix commit [`f934fe2`](https://github.com/marcosbrandi/Auth-Gateway/commit/f934fe252198211d2f6a0844500e930f8fcc5336) changes only the browser-test BFF server-to-server backchannel to the no-delay issuer replica. The browser-facing authority remains the primary issuer.
- CI [#234](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/49002301541) was retried through attempt 3. Attempts 1–3 failed before job steps: build and protocol jobs have no steps; Aspire smoke was skipped; no test or build evidence was produced. The logs endpoint was unavailable. This is runner/workflow startup failure, not evidence for or against the code fix.
- **Gate B remains open.** The backchannel fix has not been validated. Do not claim the real-browser refresh/CSRF proof passed.

### Cross-project BFF contract alignment

- Auth-Gateway architecture PR [#1](https://github.com/marcosbrandi/Auth-Gateway/pull/1) is open and Draft on `foundation/identity-architecture`, current HEAD `cdc0619744c646a3d87220ce276e075999cbb7ae`, base `master` at `1c66d9541596971a9bde700d3bfea9b2a1682830`; GitHub reports it non-mergeable. Its [Proposed BFF public contract](https://github.com/marcosbrandi/Auth-Gateway/blob/foundation/identity-architecture/docs/architecture/bff-public-api-contract.md) now includes section 12: consumer identity resolution after OIDC validation and before ticket/session issuance, plus a protected one-time linking transaction bound to the existing local user and session. The contract remains Proposed; exact public signatures are open.
- AI-Gateway PR [#29](https://github.com/marcosbrandi/AI-Gateway/pull/29) remains open/Draft at `30fc3b43f8bdc36dbcf87cdd9c6e02a7b6ece84a`.
- AI-Gateway PR [#30](https://github.com/marcosbrandi/AI-Gateway/pull/30) remains open/Draft at `ddd8190021aaa4c9716629e9203de4710f16e1b9`, stacked on PR #29. Build #1687 and Documentation Governance #230 passed on this exact HEAD.
- The AI-Gateway consumer plan has been reconciled with the revised BFF proposal. Its local account mapping remains consumer-owned and one-to-one; it uses exact validated issuer + subject, never email matching; provisioning must succeed before session issuance; linking must be explicit, one-time, bound to the original local user/session, and preserve the original consumer-local session. The generic BFF owns callback ordering and secure extension mechanics, not local account, role or permission policy.
- The two documents are aligned at the requirements level. They do not establish a compiled public API, implementation, approval, package extraction or login cutover.

### Next gates

1. Obtain a workflow run in which GitHub Actions runners actually start, then validate the `f934fe2` backchannel change with the full build, protocol suite and real Chromium test. Do not keep repeating no-step reruns as if they were code validation.
2. Build a compiled consumer contract sample and tests for pre-session provisioning order, fail-closed outcomes, trusted validated identity context, one-time/session-bound linking, replay rejection and preservation of the original local session.
3. Only after the compiled sample and security review should exact public signatures be considered for approval. Keep PR #1 and PR #30 open; do not merge, freeze, publish or cut over without authorization.


## Cross-repository documentation closeout — 2026-12-12

- AI-Gateway PR #30's current head is `c0114b7f4d9ca9f7c2e187c8692e9294aaf9bafb`, still open/Draft and stacked on PR #29 at `30fc3b43f8bdc36dbcf87cdd9c6e02a7b6ece84a`. Documentation Governance #231 passed on the current head; Build #1688 was still running when checked. The preceding head `ddd8190021aaa4c9716629e9203de4710f16e1b9` passed Build #1687 and Governance #230.
- AI-Gateway PR #31 remains open/non-Draft against main. Its documentation refresh head is `310a0afa12fe3d3c425d578112cb542f10f13b81`; Global Governance #32 passed on that exact head.
- Auth-Gateway architecture PR #1 remains open/Draft at `cdc0619744c646a3d87220ce276e075999cbb7ae`; the revised BFF contract remains Proposed and uncompiled.
- The requirements-level reconciliation is complete in both repositories. Remaining technical gates are the successful real-browser validation of the `f934fe2` POC fix and a compiled consumer sample proving the public extension contract. No package API freeze, extraction, publication, merge or AI-Gateway login cutover has occurred.
