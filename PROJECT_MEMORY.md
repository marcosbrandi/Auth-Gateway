# Auth-Gateway — Persistent Project Memory

**Last updated:** 2026-12-12  
**Purpose:** Durable handoff and working-state memory for all development branches.  
**Canonical location:** repository root, `PROJECT_MEMORY.md`.


## Cross-repository working rule

Before work in either Auth-Gateway or RockPedia, consult the latest `PROJECT_MEMORY.md` from both repositories. Auth-Gateway is actively evolving and its current memory must be checked before any RockPedia authentication/identity/OIDC/BFF/session/logout integration work. Auth-Gateway work affecting consumer contracts must also consult RockPedia's memory. Verify live branches, PRs and exact-SHA CI rather than treating memory statements as proof of current implementation. For shared-contract changes, update both repository memories and relevant docs on their owning branches; reconcile cross-project status at closeout. The root `AGENTS.md` makes this mandatory.

## PR #1 conflict resolution and Gate B closure — 2026-12-12

- The add/add merge conflict in PR [#1](https://github.com/marcosbrandi/Auth-Gateway/pull/1) (`docs/architecture/credentials-account-administration.md`) was resolved on `foundation/identity-architecture` by merging `master` (`1d0af52d`) into the branch (merge commit `a713edc328c8737030130854a7542da4e8a22df6`, after temporary removal commit `6529cc95`) and restoring this branch's evolved document version in full (130 lines, "# Auth-Gateway Account Registration and Administration"); the older master "Credentials" text was not kept. The merge also brought the MIT `LICENSE` from master. PR #1 remains open and Draft and was NOT merged; the merge decision remains the owner's. Proposed ADRs/contracts remain unapproved.
- Gate B (real Chromium Blazor/BFF) is closed: CI [#236](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/49025284278) passed all jobs on exact POC head `4a17dbc61191e7a61f7674a1b7751e01a1cb0d1d` on `poc/openiddict-dotnet11` (current POC head `508f8e18042c25a237e81c98ed33fb732b28d288`, docs-only closure record). Earlier snapshots below that say Gate B remains open are superseded by this section.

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

## Account-linking session preservation clarification — 2026-12-12

The BFF public contract now explicitly requires a successful account-linking callback to preserve the original consumer-local session. It must not replace the current ticket or issue a new authenticated cookie for the newly linked central identity. The callback consumes a one-time transaction bound to the original local user/session, performs the consumer-owned link, and returns to the application under the original session. A new login as the linked identity remains a separate user-initiated authentication flow. This remains a Proposed contract requirement, not implemented behavior.

## POC validation follow-up — 2026-12-12

The POC branch's browser-refresh fix is now recorded on its owning branch:
- POC code commit: `f934fe252198211d2f6a0844500e930f8fcc5336`. The dedicated browser BFF keeps the public issuer at `localhost:7001` but uses the no-delay issuer replica for server-to-server discovery/token calls. This isolates the browser proof from the primary issuer's deliberate 50-second refresh-response delay.
- POC branch HEAD after its memory/status update: `83206081c24fdb86a305521855d4d2b4b1638547`.
- CI [#234](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/49002301541) failed before any job steps were created; build and protocol jobs had no steps, Aspire smoke was skipped, and no validation executed. One failed-job rerun produced the same startup failure. The fix remains unvalidated; Gate B stays open.
- CI #233 remains the last executed browser evidence: OIDC login/session succeeded, then refresh timed out because the browser BFF shared the primary issuer's 50-second injected delay against its 30-second backchannel timeout. The `/bff/logout` HTTP 400 was the expected missing-CSRF test response.
- The architecture branch contract proposal still includes the consumer pre-session provisioning hook and explicit one-time linking transaction. The contract remains Proposed and no package API is frozen.

Next: obtain a workflow run where jobs actually start, validate the browser backchannel change, then continue the compiled consumer contract sample and security review.

## Live reconciliation — 2026-12-12

### Current branch and review state

- `foundation/identity-architecture` is the architecture/contract branch for PR [#1](https://github.com/marcosbrandi/Auth-Gateway/pull/1), still open and Draft. Its pre-update HEAD was `edde9c80504be59bd9d319828f33803e74995ce0`; the documentation update in this handoff advances that branch. Proposed contracts and ADRs remain unapproved.
- `poc/openiddict-dotnet11` current HEAD after its memory/status reconciliation is `3bdb8e5ee6598487803b1358ef5211bdea41a5e4`; latest code commit remains `f3c0fc9860ea2f965d189ea1a1a81042eb6797c6`.
- Workflow [#233](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/48303164794) on the POC code SHA failed overall: build and 26 protocol/security tests passed; Aspire smoke failed in the Chromium Blazor/BFF test after OIDC login, while waiting for the refresh-completed UI state. The logs include a 400 response from `/bff/logout`, but do not establish that as the cause of the refresh timeout. Gate B remains open.
- AI-Gateway PR [#30](https://github.com/marcosbrandi/AI-Gateway/pull/30) is open/Draft at `05171ae53d779410ccdfa050faf047d731ba1e6c`, stacked on PR #29 head `30fc3b43f8bdc36dbcf87cdd9c6e02a7b6ece84a`. Its consumer plan requires pre-session local identity provisioning and explicit one-time account linking. AI-Gateway PR #31 is open, non-Draft, and carries the governance/memory reconciliation; it is not merged into main.
- The public BFF proposal now records both required consumer lifecycle capabilities: a validated-identity hook before ticket/session issuance and a protected, one-time linking challenge/callback flow bound to the existing local user/session. The exact API signatures remain open; no package implementation or API freeze is implied.

### Next gates

1. Diagnose and fix the POC Chromium refresh test failure; rerun the full workflow and record exact-SHA results.
2. Review the revised BFF public contract against AI-Gateway PR #30's integration plan and a second generic consumer scenario.
3. Design a compiled sample for the pre-session hook and linking transaction before selecting public interface/method names.
4. Keep all proposals unapproved until review; no package extraction/publication, production migration or deployment is implied.

## Live cross-branch snapshot — 2026-12-06

Reconciled against live GitHub refs before this memory update. The branch heads below are pre-update snapshots; re-fetch refs before the next handoff.

| Branch | Head before this memory sync | Scope / status |
|---|---|---|
| `master` | `9c024a3079b063d61faa6a465aa2703a6407c33d` | Default legacy baseline; no root memory or AGENTS yet. |
| `foundation/identity-architecture` | `d64c3d0525a5d95e89d655f1d2da98c59784baee` | Architecture/docs branch; PR [#1](https://github.com/marcosbrandi/Auth-Gateway/pull/1) remains Draft/open against master. Contracts and ADRs remain proposals. |
| `poc/openiddict-dotnet11` | `4bfd79dd0f632cda392952d94f04392c10c83c29` | Active .NET 11 POC; CI #202 validates two issuer/two BFF processes, bidirectional refresh-token rotation, BFF-replica initiated login, issuer BCL failover and BFF failover. |
| `poc/openiddict-dotnet10` | `fa1a2ddefe979c9453bdb2b7ee101b95bbb4647a` | Historical reference; not active target. |

### Latest verified POC evidence

Workflow [#204](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47681246550) passed all jobs on exact commit `fd5ba08f6afb13059ff3cbd0206d175878c53153`: .NET 11 build, all 26 PostgreSQL-backed protocol/security tests and Aspire Docker smoke. #204 validates the complete BFF-initiated login through the issuer replica: the BFF replica directs the browser to `localhost:7005`, the replica serves the sign-in form and receives the credential POST, the replica authorization endpoint issues the code, and the BFF replica redeems it through its issuer-replica backchannel. The primary BFF reads the shared session. The smoke runs two issuer API processes and two BFF containers with shared PostgreSQL-backed stores and Development-only signing/encryption PFX and Data Protection arrangements.

#202 validated a direct authenticated authorization request to the issuer replica and bidirectional refresh-token rotation. #204 extends this to the complete BFF-driven browser redirect/login through the issuer replica. The smoke also validates networked OIDC login and Back-Channel Logout revocation across BFF containers. The primary BFF reads the replica-created session. Both issuer instances redeem and rotate refresh tokens issued by the other. The smoke kills the primary issuer after BFF acceptance of a Logout Token but before outbox acknowledgement persistence; after lease expiry, the replica retries the same token and marks the shared outbox Delivered. It also kills the primary BFF during ambiguous refresh; the surviving replica waits for lease expiry, avoids replaying the consumed token, invalidates the shared session and requires reauthentication. The restarted primary observes that invalidation.

Earlier validations: #175 networked issuer-to-BFF delivery; #179/#183 multi-BFF continuity/revocation; #188/#200 BFF process-kill recovery; #189 deterministic ambiguous-ack retry; #192 concurrent outbox single-claim; #199 first cross-instance issuer token direction; #202 bidirectional refresh and BFF-replica failover. #203 failed only because its smoke helper compared the expected authorization URL incorrectly and posted credentials to the primary; #204 corrected both test-harness issues and passed.

Boundary: the full BFF challenge/redirect/login chain through the issuer replica is now validated with an HTTP-based browser-flow smoke. Real-browser Blazor integration, cookie behavior in an actual browser and same-origin production hosting remain untested. The process-kill scenarios prove the specific BCL acknowledgement and BFF ambiguous-refresh windows, not every crash point or arbitrary active-request failover. PFX and PostgreSQL Data Protection setup is Development-only. Real-browser Blazor integration, issuer authorization on a replica, broader grant-family isolation, remaining crash boundaries, signing-key rollover, callback governance/SSRF, production key protection, retention/operations and full security review remain open. These are POC validations, not production-readiness evidence.

RockPedia memory was consulted earlier; this POC work does not change a shared consumer contract. Reconcile cross-repository snapshots before the next RockPedia integration task.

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
- HTTP delivery does not automatically follow redirects. Unknown signing key is treated as potentially transient: the BFF requests discovery refresh and returns 503 so the issuer can retry.

### CI evidence

| Workflow | Commit | Result | Meaning |
|---|---|---|---|
| [#167](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47648556427) | `9d898a7d248db6136f0fd2e7afb8fcf6a31e9c6b` | Passed all jobs | Baseline BCL implementation and tests |
| [#168](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47648960672) | `51437453ddcb3991a34d1c3d2f6101f864778d7b` | Passed all jobs | RS256 alignment, no-redirect delivery and retryable unknown-key handling |
| [#169](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47649388024) | `9df8a79bdcc3dbef22790981d8840676e9b4858b` | Failed protocol test | Test assertion counted unrelated replay rows in a shared test database |
| [#170](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47649548747) | `7d3136274e8b4dba9fc23efd554a8816c247c3e4` | Passed all jobs | Corrected assertion; BCL protocol tests and Aspire smoke passed |
| [#175](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47651259951) | `73f2ed60ed5ffe6b347ad0adc23cf6c7493d04ab` | Passed all jobs | Networked issuer-to-BFF BCL delivery |
| [#179](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47652267159) | `877e75f3ed9f79c3f07d788e3d6e3d0f3ab91372` | Passed all jobs | Two-BFF-container session continuity and revocation |
| [#182](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47652939231) | `3d4aab053a5dc5a2d215947dec5e33bae9360614` | Passed all jobs | Full workflow rerun on documentation revision |
| [#183](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47653469520) | `3347932c0f9ccc20a4db003d22fc644da5dcd15e` | Passed all jobs | Revalidated multi-BFF session/logout smoke |
| [#185](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47654317222) | `ef83dc39324d25f1d77f387c658d552a4ebfc5b0` | Failed | Initial smoke harness assumed a fixed Docker published port |
| [#186](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47654941325) | `fcf60440753756c8e33d32144e7fe5da269d60ae` | Failed | Container selection/parser issue in smoke harness |
| [#187](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47659303628) | `afadfebea70f7608460eb0abcafdecbc0148c450` | Failed | Transient Docker port-proxy reset during restart health polling |
| [#188](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47661738499) | `1f69aa4522d607a77e6a461d2145371b3e743dfc` | Passed all jobs | BFF container kill/restart during ambiguous refresh response |
| [#189](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47662455456) | `1d302509c5e69659e1092ddd7f514bb27d3dec29` | Passed all jobs | 25 protocol/security tests and deterministic BCL outbox ambiguous-ack retry |
| [#190](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47665441570) | `e86f9c1ae6de3b795b7ba282453f5b4d53664832` | Cancelled | Superseded by test-harness constructor update |
| [#191](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47665517265) | `8136f495028910b860d0d4860de643e1e58fc1c0` | Passed all jobs | 25 protocol/security tests; issuer kill after BCL consumer acceptance and same-token retry; BFF kill during ambiguous refresh |
| [#200](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47670502009) | `bf072f830fa40aa1fcc6aa4322d6d18475f356cc` | Passed all jobs | 26 protocol/security tests; primary BFF killed during ambiguous refresh; surviving replica invalidates shared session after lease expiry without replay; restarted primary observes invalidation; cross-instance OIDC and issuer BCL failover rerun |
| [#201](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47677350606) | `326b1213c2a8891d120617ca35b06501e5b535b7` | Passed all jobs | 26 protocol/security tests; interactive OIDC login initiated through BFF replica, token exchange sent to issuer replica, primary BFF reads shared session; multi-BFF BCL revocation, issuer failover and BFF refresh failover passed |
| [#202](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47679101680) | `db9d666edae6a0c8700bc519cdd0449fbc6bd623` | Passed all jobs | 26 protocol/security tests; both issuers redeem and rotate refresh tokens issued by the other; BFF replica login/session continuity, issuer BCL failover and BFF refresh failover passed |
| [#203](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47680753510) | `4f8e30da0e2ef0f330d61138d9f1b0b4b624486f` | Failed smoke | Expected authorization URL assertion compared the base authority with the full endpoint path; helper also posted credentials to the primary; corrected in #204 |
| [#204](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47681246550) | `fd5ba08f6afb13059ff3cbd0206d175878c53153` | Passed all jobs | 26 protocol/security tests; complete BFF-initiated login through issuer replica, bidirectional refresh rotation, issuer BCL failover and BFF replica failover during ambiguous refresh |

Workflow #204 is the latest verified successful full run on exact commit `fd5ba08f6afb13059ff3cbd0206d175878c53153`. It passed .NET 11 build, all 26 PostgreSQL-backed protocol/security tests and Aspire smoke. Two issuer API processes share the issuer database, AppHost-generated signing/encryption PFX files and a PostgreSQL-backed Data Protection key ring with the same application name; both decrypt the same issuer session cookie. The smoke validates cross-instance OIDC interoperability in both directions and the complete BFF-initiated browser redirect/login through the issuer replica: the BFF replica directs the browser to the replica, the replica serves the sign-in form and credential POST, issues the authorization code, and the BFF replica redeems it through its issuer-replica backchannel. The primary BFF reads the shared session. The primary issuer is killed after BCL consumer acceptance but before acknowledgement persistence; the replica retries the same token and marks the shared outbox Delivered. The primary BFF is killed during ambiguous refresh; after lease expiry, the surviving replica refuses to replay the consumed token, invalidates the shared session, and the restarted primary observes the invalidation. Both BFFs observe Back-Channel Logout revocation. Workflow #203 failed only in the test helper's URL comparison and credential-post target; #204 corrected both and passed. Real-browser Blazor integration and remaining crash boundaries remain open.
### Explicit production gates still open

- Process-crash/failover: #200 proves primary BFF termination during ambiguous refresh, lease expiry, recovery by the surviving replica, shared session invalidation and visibility after primary restart. #196/#199/#200 prove issuer primary killover to a second API process after BCL consumer acceptance. Other delivery/commit boundaries and BFF process-kill recovery during arbitrary active requests remain untested.
- CI #204 proves the complete BFF-initiated login redirect and authorization flow through the issuer replica, while #202/#204 prove refresh-token redemption/rotation in both issuer directions. Real-browser Blazor integration and arbitrary active-request failover remain open. BFF refresh failover and issuer BCL dispatcher failover across two processes are proven in #196/#199/#200/#201/#202. Two BFF instances sharing their own durable session database and Data Protection key ring are validated by #179/#196/#200.
- Real-browser integration and broader issuer grant-family isolation.
- Signing-key rollover with overlapping JWKS keys, refresh timing and token expiry.
- Governed client registration for `backchannel_logout_uri`, including HTTPS, redirect, DNS/IP and SSRF/private-network protections.
- Production schema/migration ownership, outbox/replay retention, dead-letter operations, metrics, alerts and replay procedures.
- Production signing-key and Data Protection key storage, rotation, encryption at rest, backup and restore. POC PFX files are unencrypted Development credentials; issuer Data Protection keys are persisted in PostgreSQL without production key encryption.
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


## RockPedia consumer decision — BFF selected from project start (2026-12-06)

RockPedia's owner has explicitly selected a RockPedia-owned confidential BFF as the required browser integration from the beginning of that application. This is a consumer-side architecture decision, not a change to Auth-Gateway's generic public package/API contract.

- RockPedia Blazor WebAssembly is not to be registered as a public OIDC client and must not receive OAuth tokens.
- RockPedia owns its BFF, local browser session, session persistence, cookies, local user profile, roles, permissions and business authorization. Auth-Gateway remains the central identity/OIDC authority and owns central Accounts, issuer sessions, grants, refresh and central revocation.
- The consumer maps validated `(iss, sub)` to its local user; email is not an identity key.
- RockPedia will expose Sign in/Register entry actions through the BFF and Auth-Gateway hosted login. Its per-client public-registration versus invitation/approval policy remains undecided.
- The existing `AuthGateway.Bff` package/public API contract remains Proposed and is not frozen or published. Real-browser Blazor integration, cookie/CSRF behavior, consumer client registration, exact token/session settings and production security gates remain open.

This decision does not accept Auth-Gateway ADRs, change its generic contracts, authorize package extraction/publication or change the isolated POC's status. The consumer selection is recorded in RockPedia's `docs/architecture/auth-gateway-integration-contract.md`; no Auth-Gateway implementation change is implied.
