# Auth-Gateway — Persistent Project Memory

**Last updated:** 2026-12-06  
**Purpose:** Durable handoff and working-state memory for all development branches.  
**Canonical location:** repository root, `PROJECT_MEMORY.md`.


## Cross-repository working rule

Before work in either Auth-Gateway or RockPedia, consult the latest `PROJECT_MEMORY.md` from both repositories. Auth-Gateway is actively evolving and its current memory must be checked before any RockPedia authentication/identity/OIDC/BFF/session/logout integration work. Auth-Gateway work affecting consumer contracts must also consult RockPedia's memory. Verify live branches, PRs and exact-SHA CI rather than treating memory statements as proof of current implementation. For shared-contract changes, update both repository memories and relevant docs on their owning branches; reconcile cross-project status at closeout. The root `AGENTS.md` makes this mandatory.

## Live cross-branch snapshot — 2026-12-06

This snapshot was reconciled against live GitHub refs immediately before this memory synchronization. The SHAs below are the branch heads before the documentation-only commits that refresh this snapshot; re-fetch refs before a later handoff.

| Branch | Head before this memory sync | Scope / status |
|---|---|---|
| `master` | `9c024a3079b063d61faa6a465aa2703a6407c33d` | Default branch; legacy baseline. It does not yet contain `PROJECT_MEMORY.md` or `AGENTS.md`. |
| `foundation/identity-architecture` | `969aae64150bc41f8e2065507092936061a35bd7` | Architecture/docs branch; PR [#1](https://github.com/marcosbrandi/Auth-Gateway/pull/1) is Draft/open against `master`. Proposed contracts and ADRs remain proposals. |
| `poc/openiddict-dotnet11` | `ef83dc39324d25f1d77f387c658d552a4ebfc5b0` | Active executable POC; #179 multi-BFF continuity/logout passed, #183 full rerun passed; process-kill/ambiguous-refresh recovery smoke added and #185 pending. |
| `poc/openiddict-dotnet10` | `fa1a2ddefe979c9453bdb2b7ee101b95bbb4647a` | Historical POC retained as reference; not the active implementation target. |

### Latest verified POC evidence

Workflow [#179](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47652267159) **passed all jobs** on exact implementation commit `877e75f3ed9f79c3f07d788e3d6e3d0f3ab91372`: .NET 11 AppHost/API/BFF builds, all 24 PostgreSQL-backed protocol/security tests and Aspire Docker smoke. In addition to networked issuer-to-BFF logout, two independent BFF containers shared the consumer-owned session database and Data Protection key ring. A session created by BFF instance 1 was read by instance 2 using the same opaque browser cookie; after OP Back-Channel Logout, both BFF instances rejected the session.

Workflow [#182](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47652939231) and [#183](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47653469520) also passed all jobs on their exact documentation-revision SHAs. #183 revalidated the same multi-container implementation. The current implementation commit `ef83dc39324d25f1d77f387c658d552a4ebfc5b0` adds a real BFF container kill/restart during the post-rotation/pre-response refresh window; workflow [#185](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47654317222) is pending. It is not yet evidence of process-crash recovery.

RockPedia's `foundation/architecture` `PROJECT_MEMORY.md` at `d96cfda48e06de3837684ebb0934d583dce471e8` was consulted. Its Auth-Gateway dependency snapshot references older branch SHAs; this POC work does not change a shared consumer contract or make integration assumptions. Reconcile the cross-repository snapshot before the next RockPedia integration task.

Workflow #175 established the real networked OP-to-BFF delivery path; #179 adds cross-container BFF session continuity and revocation; #182 confirms the full workflow remains green on the later revision. These are POC validations, not process-crash/failover or production-readiness evidence. The current branch head may advance with documentation/memory commits; always re-check exact SHA and latest CI.

Production gates remain: process-crash recovery, multi-instance failover, real-browser integration, broader issuer grant-family isolation, signing-key rollover, client endpoint/SSRF governance, production key protection, retention/operations and full security review.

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
| [#185](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47654317222) | `ef83dc39324d25f1d77f387c658d552a4ebfc5b0` | Pending | New process-kill/ambiguous-refresh recovery smoke; no result claimed yet |

The latest verified successful full run recorded here is **#183** on exact commit `3347932c0f9ccc20a4db003d22fc644da5dcd15e`. It passed the .NET 11 AppHost/API/BFF builds, all 24 PostgreSQL-backed protocol/security tests and Aspire Docker smoke, revalidating the two-BFF-container shared-session and Back-Channel Logout scenario first introduced in #179. The new process-kill/ambiguous-refresh smoke is in commit `ef83dc39324d25f1d77f387c658d552a4ebfc5b0`; workflow #185 is pending. This is POC evidence, not production readiness. The branch head may advance with documentation-only commits; always re-check exact SHA and later runs.

### Explicit production gates still open

- Process-crash recovery at every delivery/acknowledgement boundary; the first issuer-rotated/BFF-killed refresh-response scenario is implemented in the Aspire smoke and awaits workflow #185.
- Multiple independently running issuer replicas sharing the issuer database; BFF process-kill recovery during active requests. Two BFF containers have passed shared session/ticket continuity and revocation validation in CI #179.
- Real-browser integration and broader issuer grant-family isolation.
- Signing-key rollover with overlapping JWKS keys, refresh timing and token expiry.
- Governed client registration for `backchannel_logout_uri`, including HTTPS, redirect, DNS/IP and SSRF/private-network protections.
- Production schema/migration ownership, outbox/replay retention, dead-letter operations, metrics, alerts and replay procedures.
- Production signing-key and Data Protection key storage, rotation, backup and restore.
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
