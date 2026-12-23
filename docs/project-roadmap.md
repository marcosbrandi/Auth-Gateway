# Auth-Gateway — Project Roadmap

**Baseline date:** 2026-12-23  
**Canonical branch for this roadmap:** `master`  
**Tracking issue:** [#57](https://github.com/marcosbrandi/Auth-Gateway/issues/57)  
**Status:** Initial evidence-based baseline; percentages are provisional estimates, not automated metrics.

## Project autonomy and README synchronization

This project owns its scope, architecture, priorities, roadmap, acceptance criteria and releases independently. Other projects are integration partners, not governance authorities. Record cross-project dependencies as versioned contracts, risks and integration status; each owner validates its own deliverables with repository evidence. Contract changes require coordination, not unilateral changes to another project's priorities.

After each completed activity, update this roadmap and its tracking issue. Keep the master README's compact phase/percentage table and roadmap link synchronized with this document; do not duplicate task details there. Update the README through a PR, respecting branch protection. Percentages remain estimates, not production-readiness claims.

## Purpose and measurement rules

Auth-Gateway is the shared identity and external-provider platform for ecosystem applications. Its current implemented core is the OIDC issuer, upstream identity federation, client/provider credentialing and the reusable consumer BFF package. The broader **Other Providers** capability is an agreed strategic direction, but its generic contracts and runtime are not yet implemented.

- This roadmap tracks Auth-Gateway only; consumer integration work remains owned by each consumer repository.
- A task is complete only when its owning PR is merged into the canonical branch for that workstream and required checks pass on the exact merged SHA. Draft/open PR work is reported separately as in progress.
- Distinguish designed, implemented, tested, merged, operationally validated and production-ready.
- Update this file and the tracking issue after every completed activity, including percentages, evidence, queue and decision history.
- Percentages are estimates weighted by acceptance criteria. Recalibrate them when the scope or evidence changes; do not treat them as test coverage.
- Never merge, publish packages, deploy, apply production migrations or enable providers without explicit owner authorization.

## Executive baseline

| Workstream | Initial estimate | State |
|---|---:|---|
| Repository and architecture foundation | 100% | Established |
| OIDC issuer and token lifecycle | 90% | Core slices integrated; operational gates remain |
| Upstream Identity Providers | 85% | OIDC federation and credentialing implemented; further review/operations remain |
| Client credentialing and administration | 85% | Portal implemented; production operation remains |
| Consumer BFF package | 80% | Package and sample implemented; publication/consumer rollout remain |
| Security, audit and resilience | 75% | Strong controls implemented; open hardening and independent review remain |
| Other Providers platform | 10% | Direction agreed; generic model/contracts not implemented |
| Operations and production readiness | 25% | CI and test evidence exist; deployment/operational gates remain |

**Provisional overall progress: 70%.** This is a planning estimate across the workstreams above, not a claim that Auth-Gateway is production-ready.

**Synchronization warning (2026-12-23):** this PR #58 roadmap/README branch reports 70%, while current `master` README reports 75%. No task-level recalculation has reconciled the difference. Preserve both values until the roadmap and master README are reviewed together; do not silently overwrite either estimate. PR #58 is behind `master` and currently not mergeable.

## Phases and activities

### Phase 0 — Governance and architecture foundation
**Estimate: 100% — complete**

- [x] .NET 11, Clean Architecture, Vertical Slices and repository governance.
- [x] PostgreSQL/EF Core and OpenIddict foundation.
- [x] CI, security rules and persistent project memory.
- [x] OIDC issuer architecture and core threat boundaries.

### Phase 1 — OIDC issuer and central session lifecycle
**Estimate: 90% — core implemented**

- [x] Discovery/JWKS and Authorization Code + PKCE.
- [x] Authorization, consent, access/ID token issuance and UserInfo.
- [x] Central sessions, SSO, refresh rotation and replay handling.
- [x] Local and global logout/revocation semantics.
- [x] Security audit and rate limiting for critical flows.
- [x] Characterize domain/OpenIddict EF transaction commit/rollback, stale concurrent revocation, scoped-cache behavior and two-session token/revocation scope in isolated PostgreSQL tests (Draft PR #59; exact head `1db79e1bab2dbca804865b1a3a6178b7c2c6a9e7` passed CI #537: 57/57 Issuer, 32/32 BFF, 24/24 BFF PostgreSQL, Markdown validation, Release build and issuer Docker build; private token-id claims in returned access/ID JWTs resolve to persisted OpenIddict entries). This is validated test evidence only; PR #59 remains open/Draft and is not integrated. Next: test-only GenerateTokenContext/CreateTokenEntry capture for access, ID, authorization-code and opaque refresh tokens, plus outer-transaction association commit/rollback and fail-closed failure injection.
- [ ] Close remaining operational recovery, retention and observability requirements.
- [ ] Complete and integrate ADR-006 token-entry/session association work. Draft PR #63 now has exact-head CI passing on its feature branch, including refresh liveness, exact-family replay/logout, safe association-failure audit and bounded orphan-association cleanup. It remains open/unmerged, so no progress credit is counted. Remaining: choose cleanup cadence/retention thresholds, decide refresh replay-record retention, reconcile branch with master and complete owner review.
- [ ] Independent protocol/security review and production runbook validation.

### Phase 2 — Upstream Identity Providers
**Estimate: 85% — implemented, operational hardening ongoing**

- [x] Generic OIDC upstream adapter and provider-instance model.
- [x] Discovery, SSRF/DNS protections and ID-token validation.
- [x] Identity keyed by exact issuer + subject; no email-only account linking.
- [x] Provider/client/user availability intersection and session dependency checks.
- [ ] Complete remaining review items and verify provider lifecycle under production-like conditions.
- [ ] Define and approve the initial production provider set; do not infer provider enablement from implementation.

### Phase 3 — Client credentialing and administration portal
**Estimate: 85% — implemented**

- [x] Client registration and administrator approval.
- [x] Confidential BFF, credentialed SPA and service client categories.
- [x] Redirect allowlists, client assignment and provider allowlists.
- [x] One-time secret display, secure verifier storage and rotation.
- [x] Provider registration, write-only secret handling and connection test gate.
- [ ] Resolve documented limitations and validate administrator recovery/operational procedures.
- [ ] Production migration and bootstrap procedure review.

### Phase 4 — Reusable consumer BFF package
**Estimate: 80% — implementation integrated, release not complete**

- [x] OIDC Authorization Code + PKCE consumer BFF.
- [x] Consumer-owned local identity provisioning and explicit account linking.
- [x] Durable protected session storage and refresh lease/fencing behavior.
- [x] Logout, CSRF, back-channel logout validation and sample application.
- [ ] Finish remaining package/recovery documentation and supported-version policy.
- [ ] Publish package only after explicit authorization.
- [ ] Validate adoption in consumer applications (RockPedia and Sentinel) through their own roadmaps.

### Phase 5 — Security, resilience and operations
**Estimate: 75% — partially complete**

- [x] SSRF-resistant provider discovery and endpoint validation.
- [x] Audit events, rate limits, session revocation and replay protections.
- [x] CI build/test/container validation on documented exact SHAs.
- [ ] Complete BCL operational recovery design and implementation (open Draft PR #56 is not integrated).
- [ ] Finish remaining threat-model, security-review and operational-recovery items.
- [ ] Define telemetry, alerting, backup/restore, retention and incident response.
- [ ] Validate production migration, key-ring persistence, TLS/proxy and endpoint policy.

### Phase 6 — Other Providers (generic external services)
**Estimate: 10% — architecture direction only**

- [x] Agree that Auth-Gateway is broader than an OIDC identity-provider aggregator.
- [x] Establish the distinction between Identity Providers and Other Providers.
- [ ] Define generic provider lifecycle, category/capability model and adapter contracts.
- [ ] Define application-level credentials, scoped retrieval, secret custody and rotation.
- [ ] Define user-delegated OAuth/token custody, refresh and revocation.
- [ ] Define consumer grants, authorization boundaries, audit and diagnostics.
- [ ] Implement the first non-identity provider end-to-end with MusicHub as the initial consumer candidate.
- [ ] Preserve OIDC identity federation as a distinct category and protocol.

### Phase 7 — Release and ecosystem adoption
**Estimate: 15% — not production-ready**

- [ ] Finalize versioning and package publication policy.
- [ ] Production deployment topology, secrets, Data Protection key management and migrations.
- [ ] Backup/restore and disaster-recovery drills with explicit RPO/RTO.
- [ ] Monitoring, alerts, security review and operational runbooks.
- [ ] Consumer contract tests and staged rollout with RockPedia, AI-Gateway (where applicable) and Sentinel.
- [ ] Production readiness review and owner authorization.

## Blockers and owner decisions

- [Issue #60](https://github.com/marcosbrandi/Auth-Gateway/issues/60): fresh PostgreSQL migration chain failed because a quoted index identifier differed by `IX_` case. Draft fix/test PR [#62](https://github.com/marcosbrandi/Auth-Gateway/pull/62) corrects both Up and Down identifiers and adds fresh/upgrade PostgreSQL migration tests; latest known branch head `b90d74004d770070cd50b3c9ea3407dcf3c03e1b` passed exact-head CI #547. PR remains open/Draft/unmerged; no production migration was executed.
- [Issue #61](https://github.com/marcosbrandi/Auth-Gateway/issues/61): ADR-006 was accepted by the owner on 2026-12-20. Draft PR [#63](https://github.com/marcosbrandi/Auth-Gateway/pull/63) implements the token-entry-to-OP-session/client-grant association, resource-specific refresh families, exact-family replay/logout, refresh liveness, safe failure audit and explicit orphan-association cleanup. Exact-head CI passed on `3a1f209d253d61994d6c9d1090c83869ed0112fe` (workflow #51464353068). PR #63 remains Draft/open/unmerged. Remaining owner decisions: cleanup schedule/retention threshold and refresh replay-record retention; no production migration or rollout has been executed.

## Current queue

| Order | Activity | Priority | Status |
|---:|---|---|---|
| 1 | PostgreSQL/OpenIddict 7.10.1 token-entry association feasibility (PR #59 / issue #61) | Critical | Current PR #59 head `1db79e1bab2dbca804865b1a3a6178b7c2c6a9e7` passed exact-head CI #537. Existing probes confirm shared-context transaction behavior, scope defects and access/ID JWT token-id lookup. Next test-only spike: capture token ID/sid/client/type/expiry in GenerateTokenContext after CreateTokenEntry, including opaque refresh, and prove outer transaction commit/rollback and failure fail-closed. Draft/open/unmerged; not integrated |
| 2 | Fix fresh PostgreSQL migration chain (issue #60; PR #62) | Critical | Draft PR; fresh and upgrade migration tests added; exact-head CI pending |
| 3 | Complete BCL operational recovery and remaining BFF/security review items | High | Partially implemented; PR #56 is Draft |
| 4 | Consolidate remaining issuer/provider operational gaps into acceptance criteria | High | Planned |
| 5 | Design generic Other Providers model and contracts jointly with MusicHub | High | Not started |
| 6 | Production operations and release readiness | Later | Deferred pending owner gates |

## Open PRs and boundaries observed at baseline

- PR #56 — BCL operational recovery: open Draft; not integrated.
- PR #62 — PostgreSQL external-identity index migration fix: open Draft; exact test-code head `4d41796e1e8b908102e22d4dff1bd0398197e557` passed workflow #50678480044 (Issuer 52/52, BFF 32/32, BFF PostgreSQL 24/24, Markdown validation, Release build and issuer Docker image); current PR head includes subsequent memory/status-only commits; not merged.
- PR #59 — PostgreSQL/OpenIddict 7.10.1 atomicity and token-scope probes: open Draft; revalidate its live head/checks before assigning integration credit. Prior head `0a7c9862b080007cc3d4ae71af4e79ffc580b0e0` passed workflow [#50675321752](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/50675321752): 242 Markdown links/55 files, Release build, 55/55 Issuer tests, 32/32 BFF tests, 24/24 BFF PostgreSQL tests and issuer Docker build. The real token-flow probe now inventories token metadata and default payload persistence. OpenIddict 7.10.1 source shows access/identity token payload persistence is disabled by default and refresh-token payload persistence is disabled unless reference refresh tokens are enabled. This means the current `GetPayloadAsync(...).Contains(sid)` approach cannot identify standard access/identity/refresh token entries by session. Design issue [#61](https://github.com/marcosbrandi/Auth-Gateway/issues/61) tracks the required token-entry-to-OP-session association and validation decision. Fresh-database migration defect [#60](https://github.com/marcosbrandi/Auth-Gateway/issues/60) is separately tracked; the current test harness bypasses migrations only to isolate runtime behavior.
- Other open Auth-Gateway PRs exist in the security/BFF/provider workstreams. Revalidate their live head/base/checks before assigning roadmap completion.
- No package publication, production deployment or consumer cutover is implied by merged implementation work.

## Change history

- **2026-12-19:** Initial roadmap and governance baseline created. Percentages are provisional and require task-level evidence reconciliation.
- **2026-12-20:** Added the issuer/OpenIddict PostgreSQL atomicity feasibility activity to the critical queue. Exact-head run #503 passed on `0a7c9862b080007cc3d4ae71af4e79ffc580b0e0`: 242 Markdown links/55 files, Release build, 55/55 Issuer tests, 32/32 BFF tests, 24/24 BFF PostgreSQL tests and issuer Docker build. Same-scope cache staleness versus fresh-scope reads was confirmed. The next real-token test exposed a fresh-DB migration index-name mismatch (issue #60) and default OpenIddict access/identity/refresh payloads not being persisted (issue #61). The current token-flow test harness isolates runtime behavior from migrations; no migration or runtime implementation is included. No percentage increase is counted before integration.

- **2026-12-20 — OpenIddict two-session behavior probes:** Draft PR #59 head `6f869ac3dd7293e5d8fafc6619ce3931b716688e` passed exact-head CI #527: 242 Markdown links/55 files, Release build, 57/57 Issuer tests, 32/32 BFF tests, 24/24 BFF PostgreSQL tests and issuer Docker build. PostgreSQL tests confirmed (a) refresh replay for session one revokes OpenIddict token entries across both sessions even though session two's domain refresh family remains Active, causing session two refresh and UserInfo access to fail; and (b) app-only logout revokes only the target domain refresh family while leaving both sessions Active and all default OpenIddict access/identity/refresh entries Valid, so the target refresh is rejected but its access JWT remains accepted by UserInfo. These are current-behavior findings, not approved semantics or a fix. Issue #61 now records both directions of scope mismatch. PR #59 remains Draft/open/unmerged; no product code, token format, schema, migration, cache configuration or production behavior changed. Percentages remain unchanged; no integration credit is counted.


- **2026-12-20 — Fresh PostgreSQL migration defect isolated and fix proposed:** issue #60's exact mismatch was confirmed between the uppercase quoted index created by `InitialCreate` and lowercase name dropped by `AddProviderInstanceFields`. Draft PR #62 (`fix/postgres-external-identity-index-migration`) corrects the Up/Down identifiers and adds real-PostgreSQL fresh-chain and upgrade-from-initial tests, including existing-row preservation and provider-scoped uniqueness. Test code head `50afa661999c07c7baa51c49ae91556e7c76e121`; exact-head CI pending. No migration was executed against production; no new schema or model change. Percentages unchanged.

- **2026-12-20 — Exact-head PostgreSQL/OpenIddict token-id assertion validation:** PR #59 current head `1db79e1bab2dbca804865b1a3a6178b7c2c6a9e7` completed workflow [#50678130375](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/50678130375) successfully (run #537). This validates the test branch's new assertions that private token-id claims in returned access/ID JWTs resolve to their persisted OpenIddict token entries. PR #59 remains Draft/open/unmerged; test evidence only, no integration credit or product behavior change. The previously queued validation is now complete; next activity remains investigation of the OpenIddict token-generation hook and outer-transaction feasibility, alongside issue #61.
- **2026-12-20 — Roadmap documentation validation status:** PR #58 branch `docs/roadmap-2026-12-19` exact known head `7d38bef6e60157cdaab6c6bb7650bc1ff2a0af22` had workflow #50677668770 cancelled; no passing exact-head validation is claimed. PR #58 remains open/unmerged, so `docs/project-roadmap.md` and the README progress summary are not yet present on `master`. Revalidate the current branch head and obtain a successful exact-head run before treating the roadmap documentation as validated/integrated.
- **2026-12-20 — PostgreSQL migration fix validation in progress:** PR #62 head `c6577a87864250eec41f506e5e3d2fd9d13d0382` has workflow #50678308551 (run #541) in progress at the latest check. The Up/Down index-identifier correction and fresh/upgrade PostgreSQL migration tests remain unvalidated until that exact-head run completes. PR #62 remains Draft/open/unmerged; no production migration was run.
- **2026-12-20 — Roadmap PR exact-head CI recheck:** PR #58 exact head `07ea7f48b2b77ea3405a4201e104b74f5e074408` ran workflow [#50678407518](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/50678407518), run #543, which was cancelled during container initialization before checkout or validation steps. This is not a failure of roadmap content, but it is also not a successful validation. PR #58 remains open/unmerged; roadmap content is not integrated into master.
- **2026-12-20 — Migration fix current branch validation:** PR #62's tested code commit `4d41796e1e8b908102e22d4dff1bd0398197e557` passed exact-head workflow [#50678480044](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/50678480044), including Release build, Issuer 52/52, BFF 32/32, BFF PostgreSQL 24/24 and issuer Docker image build. Latest branch head `b90d74004d770070cd50b3c9ea3407dcf3c03e1b` adds only project memory/status documentation; its exact-head workflow #50678694500 was still running at the latest check (build/tests and Markdown links passed; Docker image build in progress). No production migration was run; PR #62 remains Draft/open/unmerged.
- **2026-12-20 — Migration PR latest branch head validated:** PR #62 latest known branch head `b90d74004d770070cd50b3c9ea3407dcf3c03e1b` passed exact-head workflow [#50678694500](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/50678694500), run #547. Markdown links, Release build/tests and issuer Docker image build all passed. This validates the migration correction and PostgreSQL fresh-chain/upgrade tests at the earlier test-code commit plus documentation-only synchronization at the latest head. PR #62 remains Draft/open/unmerged; no production migration executed.
- **2026-12-20 — Roadmap PR branch synchronization:** roadmap branch advanced to `3b380cfba763a53cf53bb02b1a56ba4945fe7871` to record run #543 cancellation and migration PR #62's latest exact-head success. No workflow run is currently associated with this new documentation commit; successful exact-head validation for PR #58 remains outstanding. PR #58 remains open/unmerged and no roadmap content is integrated into master.


- **2026-12-20 — GenerateTokenContext feasibility queued:** PR #59 exact-head CI #537 passed for `1db79e1bab2dbca804865b1a3a6178b7c2c6a9e7`; issue #61 updated with the next test-only spike. The next test must prove handler ordering after `CreateTokenEntry`, capture token metadata for opaque refresh tokens, verify refresh `sid`, and exercise association commit/rollback and injected persistence failure under one outer PostgreSQL transaction. No production association implementation is approved. Percentages remain Phase 1 90%, overall 70%; open Draft work is not integrated.


- **2026-12-20 — Token-entry/session association pipeline probe implemented (test-only):** PR #59 branch head `723fdfd19f6a403e4689c5c990faf83e2ac5c7d7` adds a scoped `GenerateTokenContext` observer at `CreateTokenEntry.Descriptor.Order + 500`, capturing token ID, `sid`, client ID, token type and expiry for authorization-code, access, ID and opaque refresh tokens. A test-only PostgreSQL association table and request middleware wrap `/connect/authorize` and `/connect/token` in one outer EF transaction. A failure-injection test verifies rollback of token-entry creation and authorization-code redemption, then retries the same code. Exact-head workflow #553 is running; no test result is claimed yet. No production model/schema/migration/runtime behavior changed. Phase 1 remains 90%, overall 70%; no progress credit until test evidence and integration gates are met.


- **2026-12-20 — CI compile correction for token association probe:**

  - First probe head `723fdfd19f6a403e4689c5c990faf83e2ac5c7d7` failed during compilation only because the test observer lacked `using Microsoft.AspNetCore.Http` for `IHttpContextAccessor`; no tests executed.
  - Added the missing namespace import in commit `b505d276eadb6cac56941c8aa9c0654d8cc08b64`.
  - Exact-head workflow #555 is queued on the corrected commit. No runtime or transaction behavior result is claimed yet.


- **2026-12-20 — Second CI compile correction for token association probe:**

  - Corrected head `b505d276eadb6cac56941c8aa9c0654d8cc08b64` compiled far enough to identify two test-only errors: ambiguous `StringValues == string` overload and missing `Microsoft.Extensions.DependencyInjection` import for `GetRequiredService`. It also reported the EF11 replacement API for `ExecuteSqlInterpolatedAsync`.
  - Fixed by comparing the header's `ToString()`, adding the DI namespace and using `ExecuteSqlAsync` in commit `e9ae8f5b603d4170eedf01682d8ff0ee07c87cef`.
  - A new exact-head CI run is pending; no tests executed on the prior failing head.


- **2026-12-20 — Corrected token association probe head under validation:** PR #59 current head `e9ae8f5b603d4170eedf01682d8ff0ee07c87cef`; exact-head workflow #557 is running. Earlier heads #553 and #555 failed at compilation only and were corrected; no tests have passed yet on the current head. Roadmap/README branch current head `4b6989eb9e3a683c5ff7635a285118726dae5bc7`; exact-head workflow #558 queued. Previous documentation head `d46b79...` run #556 was cancelled after supersession; earlier `7bc87cf...` passed #551. Estimates unchanged (Phase 1 90%, overall 70%).


- **2026-12-20 — Token association probe DI correction:**

  - Exact-head workflow #557 on `e9ae8f5b603d4170eedf01682d8ff0ee07c87cef` compiled successfully but failed 3 of 58 Issuer tests because the test-only `TestTokenEntryAssociationProbe` descriptor was added through `PostConfigure<OpenIddictServerOptions>` without registering its scoped implementation in DI. The handler could not be resolved during authorization-code generation. No transaction behavior was validated; other Issuer tests passed 55/58 and BFF PostgreSQL tests passed 24/24.
  - Added `services.AddScoped<TestTokenEntryAssociationProbe>()` to the test host in commit `90997d1bffcfeac8a6624df39e4c759982b8d767`.
  - Exact-head CI for this correction is pending. No production code, model, migration or runtime behavior changed.


- **2026-12-20 — OpenIddict token-entry/session association feasibility spike passed (test-only):** PR #59 exact head `c194557e4540b717562ee507e0187c363a3fca1a` passed exact-head workflow [#50682579247](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/50682579247). Validation: Markdown links, Release build, Issuer 58/58, BFF 32/32, BFF PostgreSQL 24/24 and Issuer Docker build. The `GenerateTokenContext` probe ordered immediately after `CreateTokenEntry` captured token ID, `sid`, client ID, token type and expiry for authorization-code, access, ID and opaque refresh token entries across two independent sessions. The injected association-write failure test passed: the token response did not succeed, newly created access/ID/refresh entries rolled back, the authorization code remained Valid and could be redeemed successfully on retry; the association table then contained all four token types. This is evidence that the test-only outer PostgreSQL transaction covers the exercised OpenIddict token-entry and association writes and authorization-code redemption. It is not production implementation or approval. The middleware was corrected to commit security side effects on ordinary protocol errors and roll back only the explicit association-failure injection; unexpected exceptions still roll back. No production entity, migration, handler, token format, validation setting or runtime behavior changed. PR #59 remains Draft/open/unmerged. PR #58 roadmap/README documentation branch head `8f8aa80894a23442fd3a542f2e313f93538a0d0b` passed workflow #561; this new roadmap update is being synchronized on the docs branch and requires its own exact-head validation. Percentages remain Phase 1 90%, overall 70%; no integration credit for open PRs.


- **2026-12-20 — Exact-head CI reconciliation for the association spike and roadmap:** PR #59 current head `d4e6e0a05e2ed5b453fd15acc4802d362db0103a` passed exact-head workflow [#50683719173](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/50683719173), run #563. PR #58 current head `2fe2e3325e54a57e8cade2354f6e2f591e475ec1` passed exact-head workflow [#50683680693](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/50683680693), run #564. Both validate jobs completed successfully, including relative Markdown-link verification, Release build/tests and Issuer Docker image build. Issue #57, Issue #61 and the PR #58/#59 conversation threads were synchronized with the exact-head results. PRs #58 and #59 remain open/unmerged; the README and roadmap are still on the PR #58 branch, not master. No production code/schema/migration/runtime behavior, merge or deployment changed. Progress remains provisional: Phase 1 90%, overall 70%; no integration credit is counted for open PRs. Next activity remains owner review of the production token-entry/session association model and its validation, family scope, concurrency, cleanup, audit and retention semantics.


- **2026-12-20 — Roadmap branch exact-head validation completed:** Documentation branch head `ea82e1526be14bebee34dbec9e9fc1d2c79b1102` passed exact-head workflow [#50686251595](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/50686251595), run #565. The validate job succeeded, including relative Markdown-link verification, .NET Release build/tests and Issuer Docker image build. PR #58 remains open/unmerged against `master`; README and roadmap remain on this branch, not `master`. PR #59 remains Draft/open/unmerged. Phase 1 estimate remains 90%, overall 70%; no integration credit is counted for open PRs. No merge, deployment, package publication or production behavior change was performed.


- **2026-12-20 — Owner-approved production token association implementation started:** Owner accepted ADR-006. The accepted design preserves one ClientGrant per Account + Client, adds refresh-family cardinality by OP session + canonical resource context, associates OpenIddict token-entry IDs with internal OP sessions and grants, removes `sid` from Access Token while retaining it in ID Token, keeps the five-minute JWT lifetime, scopes replay to the exact refresh family, and scopes app-only logout to the selected client/session without ending the central OP session. The implementation is on Draft PR [#63](https://github.com/marcosbrandi/Auth-Gateway/pull/63), branch `feature/session-token-entry-associations`, current head at this note `e2d7401e2609290d23972e1dccefd7d141f6dead`. Exact-head CI #575 is running; no success is claimed yet. The PR includes a resource backfill migration, active-family uniqueness, production association handler/transaction, and PostgreSQL integration tests. Existing pre-rollout refresh-token entries cannot be safely associated from payloads and will fail closed, requiring reauthentication after rollout. Issue #61 records the approval and implementation status. PR #63 remains Draft/open/unmerged; no production migration execution, merge or deployment. Progress estimates remain Phase 1 90%, overall 70%; open PR work is not counted as integrated.


- **2026-12-23 — ADR-006 implementation and exact-head validation:** PR #63 head `3a1f209d253d61994d6c9d1090c83869ed0112fe` passed workflow [#51464353068](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/51464353068): Issuer 59/59, BFF 32/32, BFF PostgreSQL 24/24, relative Markdown-link validation, Release build and Issuer Docker image build. The branch now enforces live OP-session checks for every refresh grant (including `offline_access`), exact-family refresh replay and app-only logout scoping, and safe warning/audit diagnostics for association failures. It includes an explicit cleanup service that invokes OpenIddict pruning with a caller-supplied creation threshold and deletes up to 500 orphaned associations only after token entries are gone. Cleanup scheduling, retention thresholds and `RefreshTokenRecords` retention remain undecided. PR #63 remains Draft/open/unmerged; no progress credit, merge, production migration or deployment is counted. The current master README remains 75% while this roadmap/README branch remains 70%; reconcile before integrating PR #58.
