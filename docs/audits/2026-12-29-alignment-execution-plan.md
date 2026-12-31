# Auth-Gateway codebase, roadmap and documentation alignment plan

- Original plan date: 2026-12-29
- Latest reconciliation: **2026-12-31**
- Repository: `marcosbrandi/Auth-Gateway`
- Original starting baseline: `aead010f0797fc9750229ea8a6c3970a0564f342` (historical)
- Current master documentation head: `25793ff1381c7bad9dd8188593ccb90bf133a77a`
- Canonical implementation/documentation baseline: `933777a1af401d76bc7cb84f0112df279f8f9870`
- Code-bearing full-suite SHA: `61ea5f14af2a70511f75a8a32e5eeb463b6b862e` (run #912; 120/120 tests and Issuer Docker build)
- Adopted Repo-Governance: v1.5.0, exact SHA `40defd73fb4fbb11e5aa0f53969fd5989dab745b`
- Current live inventory: **41 refs / 28 open-PR heads / 12 unmatched refs** at master SHA above; all 12 unmatched refs are preserved
- Current roadmap classification: **120 criteria — 54 Completed / 11 Partial / 55 Pending**; percentages remain omitted
- Companion audit: [2026-12-29 current-state audit](2026-12-29-current-state-audit.md)
- Status: **Source/test mapping covers all 120 unique criteria. P0-07 remains Partial until the corrected documents are integrated into master and exact-master documentation validation passes. Independent protocol/security review and operational gates remain open.**

> **Current-state precedence:** The dated progress notes below are retained as an audit trail. Later entries supersede earlier counts and classifications. For current status, use this header, the detailed roadmap, project status, Issue #57 and the latest current-state audit sections.

## 1. Objective

Establish one evidence-backed and internally consistent representation of Auth-Gateway by reconciling:
1. implemented code and persistence behavior;
2. automated tests and CI evidence;
3. accepted ADRs and operational/security contracts;
4. project status and detailed roadmap;
5. README, project memory, architecture, history and branch inventory.

The plan does not authorize product-code changes, deployment, production migration, branch deletion or pull-request merge. Workflow-engine standardization is explicitly out of scope here and remains the responsibility of the Repo-Governance project.

## 2. Governing principles

1. Repo-Governance v1.5.0 is the shared governance baseline recorded by this project. Re-check the current normative release and consumer adoption before final sign-off.
2. Audit a single exact `master` SHA at a time. Record the SHA, date and source for every snapshot.
3. Code and tests are the source evidence for implementation status; CI proves only the checks it actually executed.
4. A decision is not implementation. A planned capability or open PR is not integrated.
5. Use distinct status terms: **Defined**, **Adopted**, **Implemented**, **Validated**, **Consumer-owned**, **Planned**, **Blocked** and **Not verified**.
6. Do not calculate completion percentages from vague phase labels. Decompose work into atomic acceptance criteria and use the Repo-Governance calculation method.
7. Preserve historical snapshots; do not rewrite history as if old counts were current.
8. No direct commits to `master`; changes go through a reviewable branch and PR.
9. No manual branch deletion. Any eligible cleanup must use the centrally governed automated workflow and its validation evidence.
10. Documentation and repository artifacts remain in English.

## 3. Execution phases

### Phase A — Freeze and verify the audit baseline

**Priority:** P0  
**Status:** Completed

Completion evidence (2026-12-30): current master `aead010f0797fc9750229ea8a6c3970a0564f342`; latest published/adopted Repo-Governance v1.5.0 exact SHA `40defd73fb4fbb11e5aa0f53969fd5989dab745b`; Repo-Governance master/release divergence documented; active master/POC rulesets inspected; live snapshot refreshed to 35 refs, 25 open PRs (all matched), 64 closed PRs (61 merged, 3 closed-unmerged); exact PR-head documentation validation [#52840451350](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52840451350) passed with checks executed/skipped recorded. The audit baseline is frozen; repeat the live refresh if the authoritative master or PR/ref inventory changes before final sign-off.

Tasks:
- A1. Record the current `master` SHA, branch protection and repository state.
- A2. Reconfirm Repo-Governance current `master`, latest published release, and Auth-Gateway's exact adopted baseline; distinguish merged normative changes from released/adopted changes.
- A3. Re-query open/closed PRs, branch refs and workflow runs immediately before finalizing the audit.
- A4. Record the exact CI checks executed and skipped for each evidence run.

Acceptance:
- One dated baseline is named consistently in the audit, plan and final status.
- Historical counts are clearly labelled historical.
- No PR or workflow result is represented without an exact URL/run identifier and conclusion.

### Phase B — Complete subsystem code and test traceability

**Priority:** P0  
**Status:** In progress

Progress note (2026-12-31): the criterion-level review has started against current `master` documentation head `3d1e209bd533d4d43b24e7cdc4be6097def9569d`. The six commits after canonical implementation baseline `933777a1af401d76bc7cb84f0112df279f8f9870` are documentation-only and do not alter the source baseline. P0-01 was reclassified to Partial because endpoint handlers directly own application validation/authorization and EF persistence operations contrary to the logical Application boundary in ADR-004; P0-02 was mapped to current EF Core/Npgsql/OpenIddict registration, migrations and model snapshot. P0-03 through P0-06b were checked against the current validation and cleanup workflows plus the adopted governance record. At the pre-PR #102 snapshot, P0-07 was reclassified to Partial because the live branch inventory (36 refs / 25 open PRs / 10 unmatched refs) no longer matched the 34 / 24 / 9 snapshot in canonical records. After PR #102 cleanup, the branch inventory, README and project status were refreshed to 35 / 24 / 10; Issue #57 remains the final synchronization step. The remaining 101 criteria have not been re-reviewed by this update.

For each subsystem, create a matrix with columns:
`Requirement/ADR | Implementation path | Persistence/schema | Test path | CI run | Status | Gap/Risk | Follow-up`.

Workstreams:
- B1. OIDC protocol: discovery, authorization, PKCE, token exchange, signing keys, issuer/audience/lifetime validation, scopes and logout.
- B2. Client registry and administration: redirect URI validation, client policy, scopes, roles/permissions, audit events and concurrency.
- B3. Provider federation: OIDC adapter, discovery validation, callback/issuer binding, secrets, outbound HTTP, DNS/connect-time SSRF, redirects and administrative controls.
- B4. Accounts and external identities: stable provider namespace/subject, creation, explicit linking, uniqueness, concurrency and audit.
- B5. Sessions and token lifecycle: OP sessions, client grants, refresh families, rotation, replay, revocation, app-only logout and sign-out everywhere.
- B6. BFF: OIDC handler, token custody, cookies, antiforgery, refresh leases/fencing, logout, Back-Channel Logout, Data Protection and consumer extension points.
- B7. Persistence: EF mappings, constraints, indexes, transactions, PostgreSQL-specific behavior and migration compatibility.
- B8. Cleanup/retention: issuer token-entry cleanup, association cleanup, BFF session/auxiliary cleanup, and missing 180-day refresh-history / two-year security/administration audit purges.
- B9. Readiness/diagnostics/telemetry: health semantics, failure disclosure, metrics cardinality, exporters, alerts and operational ownership.
- B10. UI and architecture constraints: hosted login/admin surfaces, Blazor integration, SSE adoption and no SignalR fallback.
- B11. Build/release/security automation: workflows, dependency scanning, container build, artifact provenance and validation gates. This is an audit of existing checks only; do not redesign workflows in this project.

Acceptance:
- Every capability claimed as implemented has a code path and relevant test evidence, or is downgraded to partially verified/not verified.
- Every important accepted ADR is mapped to code and tests or explicitly labelled adopted/defined only.
- No open PR is counted as integrated.
- The exact full validation suite is run or existing exact-SHA CI evidence is cited; skipped tests are called out.

### Phase C — Complete branch and PR inventory

**Priority:** P0  
**Status:** Completed (inventory and classification)

Completion evidence (2026-12-30): the live snapshot against master `aead010f0797fc9750229ea8a6c3970a0564f342` contains 35 refs: 25 associated with open PRs and 9 without an open PR. All 25 open PRs have matching remote head branches; all nine no-open-PR refs were individually compared and their ahead/behind values reproduced. A fresh closed-PR query returned 64 closed PRs (61 merged, 3 closed-unmerged: #31, #58 and #64); #31/#64 source refs are absent after reviewed automation, while #58 remains preserved. Active master/POC rulesets were read and recorded. All refs have an explicit retain/preserve disposition; no branch is approved for deletion. Ownership/retention decisions for the nine no-open-PR refs remain follow-up actions, not an inventory/classification defect. Refresh the live snapshot before any future lifecycle decision.

For each of the 33 branches in the initial snapshot (re-query before use), record:
- branch name and head SHA;
- protected/unprotected status;
- associated open, merged or closed-unmerged PR;
- PR base and head SHA;
- whether branch commits are contained in current `master`;
- purpose: active feature, documentation, POC, dependency, abandoned candidate or unknown;
- current owner/action and whether cleanup is allowed.

Also classify all relevant closed-unmerged PRs and orphan branches. Treat branches targeting `poc/openiddict-dotnet11` separately from branches targeting `master`.

Acceptance:
- Every branch has an explicit classification and evidence.
- No branch is deleted manually or inferred safe to delete from age/name alone.
- Cleanup candidates are only passed to the Repo-Governance-approved automation after all required checks and policy conditions are satisfied.
- The inventory states its snapshot timestamp and SHA.

### Phase D — Reconcile architecture and security statements

**Priority:** P1  
**Status:** Partially complete

Progress note (2026-12-30): non-security architecture documentation has been reconciled to distinguish integrated components, adopted contracts and planned capabilities. Security-specific implementation validation and independent review remain unverified; no security assurance is claimed by this documentation pass.

Tasks:
- D1. Rewrite the architecture overview structure to distinguish implemented components, adopted contracts, consumer-owned responsibilities and future target components.
- D2. Reconcile the BFF security review with current code and tests while preserving the explicit limitation that it is not a pentest or independent assessment.
- D3. Verify provider SSRF and redirect protections against implementation and the status of PR #50.
- D4. Verify issuer-side durable Back-Channel Logout delivery status and dependencies; do not mark complete while only proposed/open.
- D5. Verify retention statements against workers, services, tests and migrations.
- D6. Verify SSE decision is consistently represented as adopted architecture, not implemented feature; ensure SignalR is not described as a fallback.
- D7. Verify consumer-owned BFF operational responsibilities remain clear.

Acceptance:
- No target-only disclaimer incorrectly describes the entire integrated codebase.
- Security claims are scoped to the paths and evidence actually reviewed.
- Consumer-owned duties are not presented as package-provided automation.
- No production-ready claim is made without the required operational and independent security evidence.

### Phase E — Reconcile roadmap and project status

**Priority:** P1  
**Status:** Partially complete

Progress note (2026-12-30): the 108-criterion candidate inventory has been decomposed and assigned provisional statuses; P6-11 was corrected to Partial. Representative source/test traceability is recorded in audit Section 28, and README/status/roadmap now share the audited master baseline. Criterion-by-criterion evidence review is incomplete; P0-07 remains Pending until the proposed docs are integrated; percentages remain omitted.

Tasks:
- E1. Decompose each roadmap phase into atomic, testable deliverables.
- E2. Assign each deliverable one status: completed, in progress, planned, blocked or not verified.
- E3. Link completed items to merged PR, merge SHA, exact CI run and relevant acceptance evidence.
- E4. Link in-progress items to open PR/issue and identify blockers/dependencies.
- E5. Recalculate activity, phase and overall percentages using the normative Repo-Governance formula only after the work-item inventory is complete.
- E6. Ensure project status is a concise current snapshot and detailed roadmap is the execution source.
- E7. Record residual security/operational gaps separately from code-completion percentages.

Acceptance:
- Every completed roadmap item has evidence.
- No open PR or accepted design is counted as completed implementation.
- Percentage denominators and calculations are reproducible.
- README summary and status page match the detailed roadmap.

### Phase F — Reconcile canonical documentation

**Priority:** P1  
**Status:** Partially complete

Progress note (2026-12-30): PR #93 proposes synchronized README, project status, roadmap, project history, architecture overview, ADR index, docs index, branch inventory and project memory; issue #57 is synchronized. The README was additionally aligned with the adopted documentation standard by making purpose/scope explicit, labelling the development entry point as Getting started, and linking the MIT license. The audit executive summary distinguishes historical findings from the proposed current reconciliation. P0-07 remains Pending until merge and post-merge verification; final consistency review remains open.

Update only after Phases B–E provide verified facts:
- `README.md`: purpose, implemented capabilities, important limitations, current baseline and links to status/roadmap/audit.
- `PROJECT_MEMORY.md`: concise next-session handoff, current SHA, active work and canonical document pointers.
- `docs/project-status.md`: current verified state, risks, open work and evidence.
- `docs/project-roadmap.md`: phases, percentages and detailed work items.
- `docs/architecture/overview.md`: current architecture vs target direction.
- `docs/project-history.md`: factual merge/decision milestones including PR #91.
- `docs/decisions/README.md`: create a canonical ADR index if the repository tree has no equivalent.
- Branch inventory: preserve old snapshot and add a separately dated, fully classified snapshot.
- Tracking issue #57: update its branch/status summary only after inventory completion.

Acceptance:
- All relative Markdown links resolve.
- No stale SHA/count is labelled current.
- No contradictory implementation status across documents.
- Historical material remains traceable.

### Phase G — Validate and submit a documentation PR

**Priority:** P0  
**Status:** Partially complete

Progress note (2026-12-30): Draft PR #93 is open and reviewable. Exact-head docs-only validation [#52810483994](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52810483994) passed on `94298f97c577bb6a13cbf156b1ed65cc1ebd2161`, including relative Markdown-link verification and docs-only checks. .NET build/tests and Docker build were skipped because the change set is documentation-only. Final review remains open; merge requires explicit owner authorization.

Tasks:
- G1. Review the diff for factual claims, scope, dates, SHAs and links.
- G2. Run documentation checks and all validation checks required by the changed files.
- G3. Verify docs-only changes skip product/container builds only when the governing workflow's conditions say they should; code/config/image-impacting changes must run relevant product checks.
- G4. Confirm no unintended workflow or product-code changes.
- G5. Open a PR with the audit, execution plan and reconciled documents.
- G6. Report PR URL, head SHA, CI run URLs and remaining uncertainties.

Acceptance:
- PR is open and reviewable; no merge is performed without explicit owner authorization.
- No claim of completion is made until all audit and alignment criteria are met.

## 4. Proposed priority and dependency order

| Priority | Work | Dependency |
|---|---|---|
| P0 | Baseline and evidence freeze | None |
| P0 | Code/test traceability by subsystem | Baseline |
| P0 | Branch and PR inventory | Baseline |
| P1 | Architecture/security reconciliation | Subsystem traceability |
| P1 | Roadmap/status reconciliation | Subsystem + PR inventory |
| P1 | Canonical documentation updates | Architecture/security + roadmap |
| P0 | Final validation and PR | All preceding phases |

## 5. Initial confirmed work items

| ID | Finding | Action | Priority |
|---|---|---|---|
| DOC-01 | README baseline/branch count stale | Update from verified snapshot; label 51-ref list historical | P0 |
| DOC-02 | PROJECT_MEMORY baseline stale | Update handoff SHA and canonical pointers | P1 |
| DOC-03 | Project status baseline stale | Rebuild from verified implementation/CI | P0 |
| DOC-04 | Roadmap status/evidence stale | Reconcile after atomic work breakdown | P0 |
| DOC-05 | Architecture overview target-only disclaimer conflicts with implemented issuer/BFF | Split current vs target architecture | P1 |
| DOC-06 | Project history omits PR #91 milestone | Add merge and validation evidence | P1 |
| DOC-07 | ADR index path absent in audited tree | Verify and create canonical index if needed | P2 |
| BR-01 | Current inventory has 33 branches vs historical 51 | Classify every live branch | P0 |
| PR-01 | 23 PRs open in initial snapshot | Map open PRs to roadmap and dependencies | P0 |
| SEC-01 | Partial BFF static review only | Preserve limitation; identify next independent review requirements | P1 |
| SEC-02 | Provider SSRF/connect-time checks under open PR #50 | Verify current implementation and PR coverage | P0 |
| OPS-01 | 180-day refresh-history purge not automated | Track implementation and tests | P1 |
| OPS-02 | two-year security/administration audit purge not automated | Track implementation and tests | P1 |
| OPS-03 | One-year access-log retention/purge not evidenced | Identify operational owner and implement purge/anonymization plus boundary validation | P1 |
| ARCH-01 | Durable issuer Back-Channel Logout delivery remains open | Track design, implementation, delivery semantics and tests | P1 |
| PERF-01 | N+1/batch query policy tracked by open PR #68 | Verify code paths and query-count tests; do not mark implemented based on docs PR | P1 |

## 6. Definition of done

The alignment effort is complete only when:
- [ ] The exact audit baseline and all scope limitations are recorded.
- [ ] Every relevant subsystem has a code/test/CI traceability matrix.
- [ ] All branches and relevant PRs have an evidence-backed classification.
- [ ] Accepted ADRs are mapped to implementation/tests or clearly labelled non-implemented.
- [ ] Security and operational residuals are explicit and correctly owned.
- [ ] Roadmap work items are atomic, status-bearing and evidence-linked.
- [ ] Percentages follow the normative governance formula and are reproducible.
- [ ] README, status, roadmap, memory, architecture, history, ADR index and branch inventory agree.
- [ ] Documentation and required product checks pass on the PR head.
- [ ] The PR is opened and reviewed; merge remains subject to explicit authorization.

## 7. Out of scope

- Repo-Governance reusable workflow/branch-cleanup engine standardization or consumer migration.
- Direct changes to product behavior or architecture implementation.
- Production deployment, production database migration or readiness approval.
- Manual deletion of any branch.
- Merge of this or any other PR without explicit authorization.


## 8. Governance dependency discovered during execution

Repo-Governance PR #32 was merged at `be5c3b3281e59415a7b74813dc87e1d6032b28d8`, adding the shared reusable branch-cleanup engine to the current governance `master`. The latest published release remains v1.5.0, and Auth-Gateway still explicitly adopts v1.5.0 at `40defd73fb4fbb11e5aa0f53969fd5989dab745b`. Its current cleanup workflows remain local implementations.

This is a cross-repository dependency, not an instruction to migrate workflows in this Auth-Gateway audit. Keep workflow-engine implementation and standardization in the Repo-Governance project. Once that work is released, consumer adoption must be handled as a separate Auth-Gateway PR pinned to an immutable release tag or full commit SHA, with exact-SHA post-merge validation. Until then, report the shared engine as **merged in governance master / unreleased / not adopted by Auth-Gateway**.


## 9. Live inventory correction and duplicate-PR disposition

The live API snapshot now reports 35 branches and 25 open PRs, rather than the initial 33/23 snapshot. Refresh branch and PR data immediately before finalizing the inventory. PR #93's exact-head validation run `52635834564` completed successfully.

PR #92 is an earlier Draft containing the same consolidated audit/plan deliverable and targeting the same `master` baseline. PR #93 is the updated working PR with the later governance distinction and live inventory correction. Do not merge both. No close/delete action has been taken; resolve the duplicate explicitly before final merge authorization.

PR #68 remains open against an older base SHA (`dd891e2599a21835eaf94a52b6d6a30098186430`), so its batch-query/N+1 guidance is not integrated in the audited master baseline. Treat it as proposed until rebased/retargeted, merged and validated.

The branch inventory work must classify all 35 current refs individually. Branch names associated with open PRs are preserved; protected refs and POC refs are not cleanup candidates by default. For unmatched refs, verify exact tip, ancestry, closed-PR/replacement evidence, retention/allowlist status and applicable automated cleanup path. Never perform manual deletion.


## 10. Next execution work packages — source and inventory

1. **Reconcile the branch inventory against live refs.** The committed inventory's 51-ref snapshot is historical; a later API query returned 35 branches and 25 open PRs. Re-fetch the live branch list and all open/closed PR metadata together, map each extant branch to its PR or standalone purpose, and record exact SHA, protection, base, merge/closure state, validation and retention evidence. No cleanup decisions based solely on counts or names.
2. **Resolve duplicate audit deliverables.** PR #92 and #93 are both open Drafts for the same paths and same base. #93 is the updated working branch; obtain an explicit disposition before merge. Do not close/delete automatically.
3. **Complete source/test traceability.** Inspect each issuer, provider, identity, token/session, BFF, EF persistence, cleanup, readiness and diagnostics path alongside its tests and exact workflow evidence. Mark source-presence separately from executed tests and production readiness.
4. **Reconcile architecture overview.** Split implemented current architecture from target, proposed, and consumer-owned capabilities. Preserve explicit limits on package/API stability and production readiness.
5. **Verify the decisions index.** The directory contains ADR-001..ADR-008; confirm whether a README index exists before creating or changing it.
6. **Re-run exact-head documentation validation after each update.** Current head `cc009c2...` passed Validate master run `52636557878`; the corresponding cleanup workflows were skipped on PR validation, correctly.


## 11. Test traceability and branch inventory work

1. Map each of the four test projects to source slices, database dependencies, CI jobs and exact successful run evidence. The current audit has confirmed test source files and test responsibilities, but not execution of all PostgreSQL-backed scenarios on the PR #93 validation run.
2. Distinguish PostgreSQL tests requiring `AUTHGATEWAY_POSTGRES_TEST_CONNECTION` from fast in-memory/TestServer tests. Record which tests run in hosted CI and which require a dedicated service/worker harness.
3. Maintain the 35-branch/25-open-PR inventory as a timestamped snapshot, not a permanent current-state assertion. Re-fetch branch and PR sets before any lifecycle conclusion.
4. Preserve the 25 open PR head branches. Explicitly preserve `master` and protected `poc/openiddict-dotnet11`.
5. Review the ten no-open-PR branches individually. Three are merged only into the protected POC branch, not master; one is a closed-unmerged roadmap PR head; one is a standalone earlier .NET 10 POC; three are standalone test evidence branches. None is currently approved for deletion.
6. Resolve the duplicate ADR-006 numbering by tracing inbound links, PR history and decision ownership before proposing any renumbering. No decisions index exists at `docs/decisions/README.md`; the general `docs/README.md` is present.
7. Keep all branch cleanup within the Repo-Governance v1.5.0 adopted lifecycle; do not perform manual deletion or introduce a local duplicate cleanup engine.


## 12. Documentation-index reconciliation

- Add the token-entry/session-association ADR to `docs/README.md` and resolve the duplicate ADR-006 identifier only after inbound-link/history analysis. Preserve the decision content and history.
- Replace the blanket “does not imply service is implemented” disclaimer with document-level status labels (implemented, accepted, proposed, target, consumer-owned), aligned with the actual source and test evidence.
- Reconcile root README, project status, roadmap, project history and architecture overview only after the subsystem traceability matrix is complete.


## 13. Test traceability and documentation reconciliation

1. Build a complete invariant-to-test matrix for issuer discovery/JWKS, authorization/PKCE, consent, refresh rotation/replay, session lifecycle, provider federation, account linking, admin/client policy, BFF cookie/session/refresh/logout, EF persistence, cleanup, readiness and recovery.
2. For every test, record whether it is unit, in-memory integration, TestServer, PostgreSQL integration, container/process test, or external operational drill; identify required environment and whether the test is included in PR validation, post-merge validation, or a separate opt-in workflow.
3. Obtain exact-master workflow evidence. Test-file presence and passing PR-head documentation validation are not proof that the full issuer/BFF/PostgreSQL suites ran against master.
4. Reconcile stale exact-master SHA in README, project-status and detailed roadmap from `7f502ac...` to the verified master SHA only after rechecking the baseline. Correct the README's 51-ref current-state wording.
5. Add a concise `docs/decisions/README.md` ADR index (none exists in the audited directory listing), including the two ADR-006 documents without renaming history.
6. Keep the branch inventory classification open until every current ref is matched to an open/closed PR or explicitly identified standalone/protected/retained purpose. No deletion action is part of this documentation phase.
7. Re-run exact-head validation after this update. Current preceding PR #93 head `173a39c...` passed run `52637358958`; this new commit requires its own run.


## 14. Branch inventory disposition

The latest live snapshot contains 35 branches and 25 open PRs; all open PR heads map to existing refs. The ten remaining refs are classified in the audit. Preserve the protected default branch and POC target, the PR #58 branch explicitly retained by the owner, the three merged POC-target source branches, the standalone .NET 10 POC and three standalone BFF test branches pending explicit purpose/retention review. No branch is currently authorized for cleanup by this audit. The six standalone/unmerged/POC cases must not be swept into a cleanup allowlist based on age or naming. Refresh the inventory immediately before any later cleanup review.


## 15. Validation workflow and governance evidence

1. Preserve the distinction between documentation-only PR validation and product validation. PR #93 head `6ee9460...` passed run `52637720231`; Markdown links ran, while .NET tests and Docker were correctly skipped.
2. For code/test changes, the current master workflow is configured to provision PostgreSQL 17, restore locked dependencies, build Release, test the `AuthGateway.slnx` solution and build the issuer Docker image when relevant source/configuration changes are present.
3. Identify the latest successful `push` validation run whose tested SHA exactly equals current `master`. Do not substitute PR-head validation or a successful run against another SHA.
4. For scheduled reviewed-abandoned cleanup, inspect run logs and live refs before asserting any deletion. Run `52638508132` succeeded at job level, but its success summary alone is not proof that any branch was deleted.
5. Keep Auth-Gateway's shared-governance adoption pinned to published Repo-Governance v1.5.0 commit `40defd73...`. The reusable cleanup engine on Repo-Governance master is not yet a published adopted baseline; wait for release and a separate consumer adoption PR.


## 16. Exact-master test validation gap

The current master SHA `aead010...` has a successful exact-SHA push validation, run `52625586895`, but that run followed documentation/governance-only changes and is not proof that the complete .NET/PostgreSQL suite executed. PR #63's source-affecting exact merge-SHA validation `52196594283` is the latest code-suite evidence identified here, but it validates its historical merge SHA. If a current full-suite baseline is required, dispatch `Validate master` with the exact current master SHA and verify that the solution restore/build/test and PostgreSQL-backed tests actually ran.

The current roadmap and project-status files still point to `7f502ac...`; reconcile both to `aead010...` while preserving their historical entries and the already-correct removal of unsupported progress percentages.


## 17. Test traceability — next evidence package

**Status:** Partially completed; representative source-to-test mapping added to the consolidated audit. Full traceability and current-master execution remain open.

### Verified test-project map

| Test project | Scope evidenced by test source | Environment / execution requirements |
|---|---|---|
| `AuthGateway.Issuer.Tests` | Discovery/JWKS, protocol headers, authorization and PKCE, admin/client policy, provider federation, token/session association, migrations and cleanup | TestServer/fake provider tests plus PostgreSQL-backed token-scope tests; PostgreSQL tests require `AUTHGATEWAY_POSTGRES_TEST_CONNECTION` |
| `AuthGateway.Bff.Tests` | BFF login/CSRF, refresh lifecycle, lease/fencing behavior, logout/backchannel validation, account linking, fail-closed configuration | Integration/TestServer harness with test issuer and test doubles; individual tests define their dependencies |
| `AuthGateway.Bff.PostgreSql.Tests` | Durable sessions, multi-provider/process coordination, crash recovery, fencing, cleanup, readiness, coordinated backup/restore and key-ring rollover | PostgreSQL service/connection; selected scenarios launch independent OS processes |
| `AuthGateway.Bff.PostgreSql.Worker` | Dedicated worker executable used by PostgreSQL/process-level scenarios | Built/invoked by the integration harness; not a separate test project by itself |

### Execution evidence rule

The PR #93 exact-head run `52638974540` was a documentation-only validation. It did not run the .NET solution or PostgreSQL integration tests. The earlier intermediate run `52638962619` was cancelled. The master SHA `aead010f0797fc9750229ea8a6c3970a0564f342` still lacks a verified full-suite run in this audit.

**Next action:** obtain an exact-SHA `Validate master` workflow-dispatch run for `aead010...`, then inspect job steps and test output to confirm restore, Release build, all solution tests and PostgreSQL-backed test execution. If the current GitHub connection cannot dispatch a workflow, record that as an access limitation and do not substitute the PR docs-only check or a historical source-code run.

After that run, expand the matrix from representative methods to every roadmap/ADR invariant, including authorization outcomes, identity linking, token/session association, BFF refresh and logout invariants, migration compatibility, cleanup, readiness, recovery and security controls. Mark test source presence, executed test result and operational validation as separate states.


## 18. Refreshed branch inventory evidence

**Status:** Snapshot refreshed; unmatched-ref classification verified; no deletion candidates approved.

At 2026-12-29 21:22 BRT, the live API returned 35 remote branches and 25 open PRs. All 25 open PR head refs existed in the branch list. The ten unmatched refs are classified in Section 18 of the consolidated audit, with exact tip SHA, protection status, PR association and disposition. The three POC-source branches are confirmed as merged to `poc/openiddict-dotnet11`, not to `master`; PR #58 is closed unmerged and its branch is explicitly retained by local owner-authored policy. The standalone .NET 10 POC and three standalone BFF test branches remain preserved pending owner/retention review.

**Acceptance outcome:** branch count and PR count are current to this snapshot; each unmatched ref has an evidence-backed disposition; no branch is authorized for deletion. Refresh before any future cleanup review. Do not use manual deletion.


## 19. Latest PR #93 exact-head validation — 2026-12-29 21:24 BRT

The live PR API confirms PR #93 remains open and Draft, with base `aead010f0797fc9750229ea8a6c3970a0564f342` and current head `e795b129a5cde9c5ad905a2617daf8c86fb2ad10`. Exact-head Validate master run [#52645410825](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52645410825) completed successfully. The job ran relative Markdown-link verification and docs-only validation; .NET setup, Release build/tests and Docker image build were skipped by the documented change-scope rules.

This supersedes the earlier PR-head validation reference to run #52638974540 (which covered the prior head `2bec1665b03afa03ba4acefe068656abc22472fe`). Run #52638962619 for intermediate head `90d5faddb38135cb95f5791b395fece21034c0cf` was cancelled. Do not describe either earlier run as validation of the current PR head.

The current-master full-suite gap remains open: the successful PR check is documentation-only and does not establish execution of the .NET/PostgreSQL test suite against master SHA `aead010...`. PR #93 remains Draft; no merge, closure or branch deletion is authorized by this update.


## 20. Current PR head and historical full-suite evidence — 2026-12-29 21:27 BRT

The latest audit-document commits are `d1812747e428844eefc917dfae8498eb7e2b1f04` and `023ac942294c6ffea4ed2719844f26fc1a19cadf`. PR #93 remains open/Draft at current head `023ac942294c6ffea4ed2719844f26fc1a19cadf`, based on master `aead010f0797fc9750229ea8a6c3970a0564f342`. Exact-head documentation validation [#52645867571](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52645867571) succeeded: Markdown-link and docs-only checks passed; .NET build/tests and Docker build were skipped.

Inspection of the latest source-affecting exact-merge run identified here, [#52196594283](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52196594283), confirms historical commit `6356905643825dbff99f86ee20627ac1506be0d0` passed Release build, 118 tests (BFF 32, issuer 62, BFF PostgreSQL 24; no failures/skips) and issuer Docker build. Build emitted three warnings: vulnerable `YamlDotNet` 18.1.0 (NU1903 / GHSA-r5w3-c3gf-w53h), obsolete `FromSqlInterpolated`, and a possible null test argument. Verify current package/source state before classifying those warnings as open or resolved.

This historical full-suite result is not evidence for current master `aead010...`. The exact-current-master full-suite run remains required; no workflow-dispatch action was available through the connected GitHub tools in this pass. Keep Phase B in progress and do not mark the full test matrix validated.


## 21. Provider, Back-Channel Logout and documentation-structure work packages — 2026-12-29 21:31 BRT

### Phase B additions — source/test traceability

- **Provider SSRF:** current master already implements URI validation, broad non-public address rejection, connect-time DNS resolution/pinning, no proxy/redirect and bounded timeouts. The remaining gap is deterministic regression coverage for mixed DNS answers, rebinding and localhost resolution. Open PR #50 proposes the test seam and four focused tests; do not count it as integrated.
- **Issuer Back-Channel Logout:** current master persists `LogoutDelivery` pending intents and revocation records, but no dispatcher/worker, stable encrypted Logout Token materialization, attempt recording, HTTP sender, acknowledgement, retry or dead-letter engine exists. `TargetSessionId` currently stores an internal session GUID while the original OIDC sid is not recoverable from the stored hash. The sign-out-everywhere enqueue loop also uses only the initiating session instead of every affected client/session pair. Open PR #45 is a design proposal. Treat queue intent as partially implemented and delivery as not implemented; require a corrected fan-out and recoverable protected sid design before sender implementation.

### Phase D additions — architecture/security reconciliation

- Split current implemented issuer/provider/BFF/EF components from adopted contracts, consumer-owned operational responsibilities and target/planned components. The architecture overview's global “No production implementation is implied” disclaimer is inaccurate for the whole repository; do not replace it with an unqualified production-ready claim.
- Preserve the 180-day refresh-history and two-year security/administration audit purge gap; the daily 90-day OpenIddict token-entry cleanup worker does not implement either purge.
- Keep ADR-008's SSE-only future transport decision distinct from implementation: no SSE endpoint is implied, and SignalR is not a fallback.

### Phase F additions — canonical-document restructuring

The master snapshot shows README 474 lines, project-status 743 lines, detailed roadmap 273 lines, project history 59 lines and PROJECT_MEMORY 972 lines. The README/status/roadmap/memory contain historical and handoff material that conflicts with the shared document responsibilities. Reorganize without losing evidence: concise README; current-state-only project status; active/planned roadmap; chronological project history; concise branch-aware memory. The project history must include PR #91 and later verified milestones. Create `docs/decisions/README.md` because no index exists; list both ADR-006 files as currently named and flag the duplicate identifier for owner decision rather than silently renumbering.

Phase B remains in progress, Phase D/E remain pending, and no completion percentages should be calculated until the full active acceptance-criteria inventory is complete and the adopted equal-weight formula is reproducible.


## 22. Phase-by-phase reconciliation and canonical-document execution — 2026-12-29 21:38 BRT

### Phase A — Baseline and evidence inventory (updated)

- Current implementation baseline: `master` SHA `aead010f0797fc9750229ea8a6c3970a0564f342` (PR #91 merge).
- Live snapshot: 35 branches, 25 open PRs, all open PR head refs present. The older 51/55-ref snapshots are historical. PR #93 remains Draft/open; current head `9251b00aa4058e3bc7de7c8b6251d350e26d8905`; exact-head docs check [#52646805592](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52646805592) passed. PR #92 remains an unresolved duplicate; do not close without authorization.
- The phase-level evidence map is now in audit Section 21. It is not a percentage calculation; atomic criteria decomposition is still required.

### Phase B — Implementation, test and workflow traceability (updated)

- Phase 1 core issuer/session behavior and Phase 4 BFF runtime are integrated; historical exact-merge SHA `635690...` has 118 passing tests across the three test assemblies, but current master `aead010...` has no verified full-suite result in the evidence reviewed.
- Phase 2 connect-time SSRF controls are implemented; PR #50 proposes deterministic regression coverage, not an integrated feature.
- Phase 5 has a bounded daily token-entry cleanup worker and separate queue-intent persistence for issuer BCL, but not refresh-history/security-audit purge jobs or an actual BCL delivery engine. The current sign-out-everywhere fan-out defect is a required acceptance item.
- Phase 6 generic Other Providers remains planned only; open design PRs do not count as integrated delivery.

### Phase C — Roadmap repair

1. Update roadmap baseline to exact `aead010...` and identify the PR #91 merge evidence.
2. Preserve the seven project-owned phases, but split compound checkboxes into atomic, comparable acceptance criteria. Each criterion must have a unique ID, one phase, explicit acceptance evidence, dependencies and status.
3. Correct Phase 5 BCL status to “pending delivery engine; durable pending intent partially implemented”; explicitly track the incomplete sign-out-everywhere fan-out and recoverable OIDC `sid` prerequisite.
4. Keep the 180-day refresh-history and two-year security/administration audit purges distinct from the daily OpenIddict token-entry cleanup worker.
5. Refresh current queue and open-PR links/head SHAs only after rechecking each referenced PR. Keep open/Draft work Proposed/In progress; never label it integrated.
6. Preserve historical reconciliation records by moving dated one-off narratives to project history and retaining concise evidence links in the roadmap.
7. Do not publish phase/overall percentages until all active criteria are atomic, statuses are evidence-backed, and numerator/denominator are reproducible under the equal-weight standard.

### Phase D — Architecture and decision reconciliation

1. Rewrite `docs/architecture/overview.md` to distinguish integrated issuer/provider/BFF behavior, accepted architectural decisions, consumer-owned responsibilities, and target/planned components. Remove the global target-only disclaimer while retaining a clear statement that production readiness is not approved.
2. Preserve ADR-008 as accepted SSE-only transport, feature-driven, with no endpoint implied and no SignalR fallback.
3. Create `docs/decisions/README.md` indexing ADR-001–ADR-008 by exact filename, title, status, date and supersession; flag the two ADR-006 identifiers for explicit owner resolution. Do not rename records without authorization.
4. Reconcile BCL queue-intent, delivery-worker and fan-out statements with source; retain provider SSRF controls as implemented and the open PR #50 deterministic test proposal as non-integrated.

### Phase E — Current status, history and memory

1. Replace the stale `docs/project-status.md` current snapshot (old `7f502ac...`, old branch inventory, old PR queue) with exact master `aead010...`, current 35/25 inventory, implementation/validation distinctions and operational gates. Move dated handoff narratives to project history, preserving links and exact evidence.
2. Extend `docs/project-history.md` with PR #89, #90 and #91 plus the verified audit/inventory event. Keep the historical 51/55 counts only in their dated entries.
3. Reduce `PROJECT_MEMORY.md` to a concise branch-aware handoff after preserving significant past events in history and topic docs.
4. Refresh issue #57 after each material reconciliation and at closeout.

### Phase F — README and validation

1. Rewrite README's status summary to remove the stale 51-ref count and replace it with concise verified capability/phase summaries and links to canonical docs. Move long practical examples to focused topic guides without losing content.
2. Add links to the roadmap, project history, decision index, architecture and status snapshot.
3. Keep README progress table omitted until roadmap criteria and percentages are reproducible; README and roadmap must match exactly once available.
4. Validate all relative Markdown links and semantic consistency on the exact PR head. Documentation-only changes should continue to skip .NET and Docker builds as configured; separately obtain a full current-master .NET/PostgreSQL validation if required, without conflating it with docs validation.

### Completion gates

The audit is not complete until the full acceptance-criteria inventory is decomposed and mapped, current-master validation boundary is explicitly resolved or accepted as an outstanding gate, all canonical documents are reconciled, issue #57 and README/roadmap/status agree, relative links pass on exact PR head, and all remaining uncertainty is reported. PR #93 remains Draft until those conditions are satisfied. No merge/closure/deletion is authorized by this plan.


## 23. ADR index preparation and latest PR validation — 2026-12-29 21:42 BRT

- The decision inventory is nine ADR files: ADR-001 through ADR-008 with two ADR-006 files. ADR-005 remains Proposed; ADR-007 is accepted for DEV only; ADR-008 is accepted SSE-only and does not imply an endpoint. The general docs index omits the token-entry ADR-006, and the canonical `docs/decisions/README.md` is absent. Phase D must create the index with exact filenames, title, status/date and duplicate-ID warning, without renumbering either ADR.
- PR #93 current head `b329c35c404d3cbd12378d1ccb647bf36859d68c` passed exact-head validation [#52647397945](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52647397945). Markdown links and docs-only validation passed; .NET and Docker were skipped as expected.
- PR #93 remains Draft/open against master `aead010...`; current-master full-suite validation remains a separate open gate. Do not merge or close PR #92 without explicit authorization.


## 24. Roadmap acceptance-criteria decomposition — baseline inventory

The exact current roadmap contains 66 checkbox rows (40 checked, 26 unchecked): Phase 0 9/9, Phase 1 10/10, Phase 2 4/6, Phase 3 5/7, Phase 4 5/9, Phase 5 5/11, Phase 6 2/8, Phase 7 0/6. These are only raw source counts; they are **not** a progress percentage because many rows combine several outcomes and validation levels.

Next decomposition requirements:
- Split every compound checkbox into atomic, objectively testable criteria assigned to exactly one phase.
- Remove completed one-off PR/cleanup events from active delivery criteria; preserve them as history/evidence. Keep Phase 0 only for enduring architecture/governance acceptance, not repeated historical milestones.
- Separate implementation from tests/validation, package publication, consumer adoption, operational drills and production approval.
- In Phase 2 separate SSRF source implementation (already present) from deterministic connect-time regression tests (PR #50 open, not integrated) and provider operational selection.
- In Phase 4 separate BFF runtime, EF adapter, PostgreSQL/process resilience tests, API contract freeze, package publication, template and consumer adoption.
- In Phase 5 separate token-entry cleanup, 180-day refresh-history purge, two-year security/administration audit purge, BCL pending queue intent, BCL sender/retry/ack/dead-letter, sign-out-everywhere fan-out and recoverable `sid`, BFF recovery, telemetry and drills.
- In Phase 6 keep generic Other Providers contract/model/credentials/adapter requirements Pending until integrated.
- Assign Completed only to criteria integrated on master and validated to their acceptance level; Partial only where a measurable part is demonstrated. Open PRs alone do not count.
- Recalculate numerator/denominator only after the full criterion inventory and evidence map are reviewed; until then omit all percentages in README and roadmap.


## 25. Stale-reference sweep and exact-head validation evidence

The old current-master SHA `7f502ac...` is stale as a current baseline in `docs/project-roadmap.md`, `docs/project-status.md` and `PROJECT_MEMORY.md` line 10. Its use in dated PR #90 history (including `PROJECT_MEMORY.md` PR #90 evidence and `docs/governance/LOCAL-BRANCH-CLEANUP.md`) is correct and must remain historical. The stale 51-ref claim is in the README current summary; 55-ref mentions in project history are dated history and should remain historical. The architecture overview's blanket target-only disclaimer requires contextual rewrite.

The current roadmap has 66 raw checkbox rows (40 checked/26 unchecked); do not calculate 40/66 because rows are compound and mix delivery/validation/operations. Split them into atomic criteria first.

PR #93 head `76e57581590e3f8fa20ca4b02a14b8ab65742bc4` passed exact-head docs validation [#52647548527](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52647548527). The check ran Markdown-link and docs-only validation, skipped .NET and Docker. PR #93 remains Draft/open against `aead010...`; any later revision must be validated on its exact head.


## 26. Atomic roadmap acceptance-criteria inventory — initial decomposition — 2026-12-29

### Baseline and governance identity

- Authoritative implementation baseline remains `master` at `aead010f0797fc9750229ea8a6c3970a0564f342`; this supersedes the stale current-baseline header in the existing roadmap that still names `7f502ac030016a69d1bc0a2f6c3d2f60d4974fb1`. Historical references to the latter remain valid in dated PR #90 records.
- PR #93 remains open/Draft on `docs/consolidated-audit-alignment-plan`; the earlier head `f59371033841ef9f5ca79117b91d11c54eb23de2` is a historical snapshot only. Re-fetch the live PR metadata before further edits.
- The v1.5.0 governance identity is verified: published GitHub Release [v1.5.0](https://github.com/marcosbrandi/Repo-Governance/releases/tag/v1.5.0), annotated tag object `9254ba7fcadc0098cf410cd0ff8074d58c81cb0f`, peeled commit `40defd73fb4fbb11e5aa0f53969fd5989dab745b). Auth-Gateway's `docs/governance/SHARED-GOVERNANCE.md` records that exact SHA, adoption PR merge `507883e1094d5251f457bf1b6db11d5fa3c5c657`, and successful exact-merge validation #51717012444. Therefore v1.5.0 is adopted; the governance README and VERSIONING.md at the tag contain stale publication summaries that still call v1.4.0 latest. This documentation inconsistency does not change the exact adopted SHA or release/tag identity. Do not silently rewrite Repo-Governance from this project.
- The decomposition below is an initial project-owned inventory of 108 candidate criteria across eight phases. It replaces the raw 66 checkbox rows as the candidate measurement units; it does not yet authorize percentages. Statuses are evidence classifications from the current audit, not a substitute for the final criterion-by-criterion evidence review. `Completed` means integrated with the evidence level currently mapped; `Partial` means a measurable implementation exists but a named acceptance gap remains; `Pending` means no demonstrable integrated result. Current-master full-suite validation and independent security review remain separate gates.

### Phase 0 — Governance and architecture foundation

| ID | Atomic acceptance criterion | Initial status | Evidence / remaining condition |
|---|---|---|---|
| P0-01 | Buildable .NET 11 solution follows the adopted Clean Architecture and Vertical Slices structure. | Completed | Current master solution/project tree; exact current-master run #52853103779 passed Release restore/build and all 120 tests under P1-17. This criterion remains specifically about architectural structure. |
| P0-02 | PostgreSQL/EF Core persistence and OpenIddict issuer foundation are integrated. | Completed | Current master persistence, migration chain and issuer projects; PR #62 exact-merge validation #52335286160. |
| P0-03 | CI selects documentation checks versus source build/test/Docker validation according to changed-file scope. | Completed | Current master `.github/workflows/validate-master.yml`; docs-only exact-head validation evidence is recorded in audit Section 25. |
| P0-04 | Auth-Gateway explicitly adopts the exact Repo-Governance v1.5.0 commit. | Completed | `docs/governance/SHARED-GOVERNANCE.md`; merge `507883e...`; exact-merge run #51717012444. |
| P0-05 | Merged-branch cleanup verifies exact successful validation evidence and protects unsafe/unmatched refs before deletion. | Completed | PR #82 merge `be9626e...`; exact-merge validation #52529624869; cleanup run #52529760029. |
| P0-06a | The merged-branch cleanup workflow preserves source branches associated with open pull requests. | Completed | PR #89, exact-SHA validations and cleanup evidence in roadmap/history. |
| P0-06b | The separate abandoned-branch process requires reviewed classification before any deletion. | Completed | PR #84 and its review/cleanup evidence in roadmap/history; no manual deletion. |
| P0-07 | Current README, roadmap, status and tracking issue identify one current implementation baseline and consistent live inventory. | Pending | Current roadmap/status/README contain stale current-state references; reconcile after the live inventory refresh. |

### Phase 1 — OIDC issuer and central session lifecycle

| ID | Atomic acceptance criterion | Initial status | Evidence / remaining condition |
|---|---|---|---|
| P1-01a | The OIDC discovery endpoint publishes the issuer's supported metadata and endpoints. | Completed | `IssuerEndpoints.cs` and issuer discovery tests. |
| P1-01b | The JWKS endpoint publishes the issuer's signing-key metadata. | Completed | `IssuerEndpoints.cs` and JWKS tests. |
| P1-02 | Authorization Code flow enforces PKCE for supported public-client authorization requests. | Completed | Issuer endpoint/token-flow implementation and `TokenFlowTests.cs`. |
| P1-03 | Authorization and consent decisions enforce registered-client policy. | Completed | Issuer authorization flow and admin/client policy tests. |
| P1-04a | Access tokens are issued with the configured protocol claims and scopes. | Completed | Issuer token flow and token-flow tests. |
| P1-04b | ID tokens are issued with the configured protocol claims and scopes. | Completed | Issuer token flow and token-flow tests. |
| P1-05 | UserInfo returns the authorized subject claims for a valid access token. | Completed | Issuer endpoint and protocol tests. |
| P1-06 | Central OP sessions support the implemented SSO/session lifecycle. | Completed | `CentralSession.cs`, issuer session tests and PostgreSQL token-scope tests. |
| P1-07 | Refresh rotation and revocation enforce the current token-family rules. | Completed | Token flow and PostgreSQL-backed token-scope tests. |
| P1-08 | App-only logout revokes the intended client/session scope. | Completed | Issuer logout flow and token/session tests. |
| P1-09 | Sign-out-everywhere revokes all intended client/session scopes. | Partial | Current issuer BCL enqueue fan-out is incomplete; see P5-08/P5-09. Do not equate revocation intent with delivery completion. |
| P1-10 | Security-relevant issuer events are recorded through the audit implementation. | Completed | `SecurityAudit.cs` and issuer tests; retention remains P5 work. |
| P1-11 | Critical issuer flows apply configured rate limits. | Completed | Issuer endpoint/middleware configuration and tests; production exposure tuning remains an operational gate. |
| P1-12 | OpenIddict token entries are durably associated with the internal OP session and client grant. | Completed | Handler, migration and PostgreSQL token-scope tests; PR #63 exact-merge validation #52196594283. |
| P1-13 | Refresh-family operations are resource-scoped and replay revocation affects the exact family. | Completed | Token association handler and PostgreSQL-backed tests at PR #63 merge SHA. |
| P1-14 | Refresh grants fail closed when the persisted OP session is no longer live. | Completed | Handler/token-flow and PostgreSQL tests at PR #63 merge SHA. |
| P1-15 | Missing or mismatched association/session/grant/family/resource context fails closed with safe diagnostics. | Completed | Handler and issuer test coverage at PR #63 merge SHA. |
| P1-16 | Daily token-entry cleanup uses the bounded association cleanup policy and PostgreSQL advisory lock. | Completed | Cleanup service/worker and tests; 90-day token-entry creation cutoff, max 500 orphan associations per invocation. |
| P1-17 | The complete solution test suite, including PostgreSQL-backed tests, passes against the current master SHA. | Completed | Exact current-master SHA `aead010f0797fc9750229ea8a6c3970a0564f342` passed `Validate master` run [#52853103779](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52853103779): Release restore/build, PostgreSQL-backed tests 120/120, Issuer Docker build. |
| P1-18 | Independent OIDC protocol and security review is completed and findings are dispositioned. | Pending | No independent review evidence is recorded. |

### Phase 2 — Upstream Identity Providers

| ID | Atomic acceptance criterion | Initial status | Evidence / remaining condition |
|---|---|---|---|
| P2-01 | A generic OIDC upstream adapter is integrated. | Completed | `ProviderAdapter.cs` and provider tests. |
| P2-02 | Provider instances have persisted configuration and client/user eligibility policy. | Completed | Provider endpoints/model and issuer tests. |
| P2-03 | Discovery metadata and provider endpoint URIs are validated before use. | Completed | `ProviderUriPolicy` and provider adapter implementation. |
| P2-04 | Connect-time DNS validation/pinning rejects unsafe or mixed private/public resolution and avoids proxy/redirect behavior. | Partial | `ProviderAdapter.ProviderUriPolicy.CreateHandler` implements connect-time DNS resolution/pinning, rejects non-public answers and disables proxy/redirect. Current master tests cover URI preflight only; no direct deterministic test exercises mixed DNS answers, rebinding or localhost resolution at the connect callback. Proposed regression coverage is P2-08 / PR #50. |
| P2-05 | Upstream ID tokens are validated against issuer, signature, audience and transaction binding. | Completed | Provider adapter and provider-flow tests. |
| P2-06 | External identity resolution uses exact issuer/provider namespace plus opaque subject, never email-only identity matching. | Completed | Provider identity resolution and tests. |
| P2-07 | Provider eligibility intersects global availability, client allowlist and user/session constraints. | Completed | Provider endpoints and provider tests. |
| P2-08 | Deterministic regression tests cover mixed DNS answers, rebinding and localhost/private resolution. | Pending | Proposed by open PR #50; not integrated. |
| P2-09 | Remaining provider lifecycle and security review findings are closed or explicitly accepted. | Pending | Operational/security review remains. |
| P2-10 | Initial production provider set is selected and operationally validated. | Pending | No production provider enablement/validation is claimed. |

### Phase 3 — Client credentialing and administration

| ID | Atomic acceptance criterion | Initial status | Evidence / remaining condition |
|---|---|---|---|
| P3-01 | Administrators can register OIDC clients through the implemented management flow. | Completed | `AdminEndpoints.cs` and admin tests. |
| P3-02 | New client registrations require the implemented administrator approval state transition. | Completed | Admin endpoint and tests. |
| P3-03 | Client categories distinguish confidential BFF, credentialed SPA and service clients. | Completed | Client model and admin tests. |
| P3-04 | Redirect URIs are restricted to the registered allowlist. | Completed | Client policy and issuer tests. |
| P3-05 | Client assignment and per-client upstream-provider allowlists are enforced. | Completed | Admin/provider policy and tests. |
| P3-06 | Client secrets are displayed only once at creation/rotation. | Partial | AdminTests covers one-time display at initial approval; the rotation route is integrated, but no test exercises rotation or its one-time disclosure. |
| P3-07 | Client secret verification uses stored verifiers rather than recoverable plaintext. | Partial | The verifier field and client-secret authentication flow are present, but no test asserts the persisted verifier representation or proves that recoverable plaintext is not stored. |
| P3-08 | Provider instances can be registered and configured through the management flow. | Completed | Admin/provider endpoints and tests. |
| P3-09 | Provider client secrets are write-only in the management interface. | Completed | Provider administration implementation and tests. |
| P3-10 | Provider connection testing is required by the configured provider activation gate. | Completed | Provider administration flow and tests. |
| P3-11 | Administrator recovery procedures are documented and operationally validated. | Pending | Recovery and operator validation remain. |
| P3-12 | Production bootstrap and database migration procedures are documented and reviewed for correctness. | Pending | Procedure review remains; no production migration execution is implied. |

### Phase 4 — Consumer BFF implementation

| ID | Atomic acceptance criterion | Initial status | Evidence / remaining condition |
|---|---|---|---|
| P4-01 | BFF login uses OIDC Authorization Code + PKCE. | Completed | `AuthGateway.Bff` implementation and BFF integration tests. |
| P4-02 | BFF provisions/resolves consumer-owned local identities from the validated issuer subject. | Completed | BFF identity provisioning implementation and tests. |
| P4-03 | BFF account linking requires the explicit authenticated flow. | Completed | Account-linking implementation and BFF tests. |
| P4-04 | BFF sessions are stored durably using protected ticket/session data. | Completed | EF Core store and PostgreSQL session tests. |
| P4-05 | Concurrent refresh is coordinated with database-backed leases/fencing. | Completed | EF store and PostgreSQL multi-provider/process tests. |
| P4-06 | BFF logout performs the implemented local session termination behavior. | Completed | BFF logout flow and integration tests. |
| P4-07 | BFF state-changing browser requests enforce CSRF protection. | Completed | BFF middleware/endpoints and integration tests. |
| P4-08 | BFF receives and validates issuer Back-Channel Logout tokens. | Completed | Receiver/replay implementation and BFF tests; this is consumer-side reception only. |
| P4-09 | BFF Back-Channel Logout replay protection rejects duplicate/replayed tokens. | Completed | BFF tests and replay store implementation. |
| P4-10 | A consumer sample compiles against the current BFF implementation. | Completed | Consumer sample and exact source-affecting validation evidence recorded in the audit. |
| P4-11 | PostgreSQL-backed BFF persistence tests cover durable sessions and coordination. | Completed | `AuthGateway.Bff.PostgreSql.Tests`; exact current-master run #52853103779 passed all 24 PostgreSQL BFF tests under P1-17. |
| P4-12 | Public BFF API names, signatures and security defaults are frozen and reviewed. | Pending | Package API is not frozen; contract remains proposed. |
| P4-14 | Reusable Blazor integration components are implemented and validated. | Pending | Not present as an integrated package/component. |
| P4-15 | `AuthGateway.Templates` is implemented and validated. | Pending | Project is not present on master. |
| P4-16 | At least one consumer adopts the supported package/API through its own validated PR. | Pending | Consumer adoption is independently owned and not evidenced. |

### Phase 5 — Security, resilience and operations

| ID | Atomic acceptance criterion | Initial status | Evidence / remaining condition |
|---|---|---|---|
| P5-01 | The separate 180-day refresh-history retention purge is implemented with bounded, FK-safe deletion. | Pending | Approved policy exists; purge job and tests do not. |
| P5-02 | The 180-day refresh-history purge has PostgreSQL-backed boundary/idempotency tests. | Pending | Depends on P5-01. |
| P5-03 | The separate 365-day security-audit retention purge is implemented with bounded, FK-safe deletion. | Pending | Approved policy exists; purge job and tests do not. |
| P5-04 | The two-year security/administration audit purge has PostgreSQL-backed boundary/idempotency tests. | Pending | Depends on P5-03. |
| P5-05 | Issuer Back-Channel Logout persists durable pending delivery intents for affected sessions/clients. | Partial | Pending-intent persistence exists; this is not a delivery engine. |
| P5-06 | Issuer can materialize a stable Logout Token with recoverable OIDC `sid` and protected token material. | Pending | Current stored hash does not recover original OIDC sid; design prerequisite remains. |
| P5-07 | Issuer records delivery attempts and outcomes durably. | Pending | Attempt persistence is absent. |
| P5-08 | Issuer sends Back-Channel Logout HTTP requests with redirects disabled and bounded transport behavior. | Pending | Sender/dispatcher is absent. |
| P5-09 | Issuer retries transient failures and dead-letters exhausted deliveries. | Pending | Retry/dead-letter engine is absent. |
| P5-10 | Sign-out-everywhere enqueues every affected client/session pair rather than only the initiating session. | Pending | Current fan-out loop is incomplete and must be corrected before delivery acceptance. |
| P5-11 | BFF operational recovery behavior is complete for documented crash/ambiguous-outcome scenarios. | Partial | Runtime and tests exist, but remaining recovery/security review items are open. |
| P5-12 | Telemetry exporters, actionable alerts and retention settings are implemented and validated. | Pending | Operational telemetry/alerting remains. |
| P5-13a | Consumer backup/restore and incident-response procedures are documented. | Partial | `docs/operations/bff-backup-restore.md` documents coordinated database/key-ring backup and restore procedures; a distinct consumer incident-response procedure/runbook is not present in the checked operations documentation. |
| P5-13b | Consumer backup/restore and incident-response drills are executed and recorded. | Pending | Production/consumer operational drills remain; automated test is not a drill. |
| P5-14a | Production endpoint exposure and network policy are validated through operational checks. | Pending | Consumer-owned network responsibilities and production drills remain. |
| P5-14b | Production secret, certificate and Data Protection key lifecycle is validated through operational checks. | Pending | Consumer-owned key lifecycle responsibilities and production drills remain. |

### Phase 6 — Other Providers platform

| ID | Atomic acceptance criterion | Initial status | Evidence / remaining condition |
|---|---|---|---|
| P6-01 | Auth-Gateway's approved future scope distinguishes identity federation from broader external-service integration. | Completed | Project direction and roadmap record. |
| P6-02a | The product model represents Identity Providers and Other Providers as distinct categories. | Pending | Generic product model is not implemented. |
| P6-02b | The administration UX labels and presents Identity Providers separately from Other Providers. | Pending | The current OIDC provider-management UI does not label or present separate Identity Providers and Other Providers categories; the generic administration UX is not implemented. |
| P6-03 | Generic provider lifecycle and category/capability model are defined and accepted. | Pending | Design PRs #42/#44 are proposals. |
| P6-04 | Generic adapter contracts are defined and accepted. | Pending | No integrated non-identity adapter contract. |
| P6-05 | Application-level credentials and scoped retrieval are defined and implemented. | Pending | No generic credential platform. |
| P6-06a | Other Providers credentials are stored under a defined secret-custody boundary. | Pending | No generic credential platform. |
| P6-06b | Other Providers credentials support controlled rotation. | Pending | No generic credential platform. |
| P6-06c | Other Providers credential access and lifecycle changes are audited. | Pending | No generic credential platform. |
| P6-07 | User-delegated OAuth/token custody is defined and implemented. | Pending | No generic delegated-token lifecycle. |
| P6-08 | Delegated token refresh and revocation lifecycle is implemented and tested. | Pending | Depends on P6-07. |
| P6-09a | Other Providers consumer grants and authorization boundaries are implemented. | Pending | No generic consumer-grant platform. |
| P6-09b | Other Providers grant activity is auditable and diagnosable. | Pending | No generic consumer-grant platform. |
| P6-10 | A first non-identity provider is integrated end-to-end with a consumer contract. | Pending | MusicHub is an initial candidate; no end-to-end integration is claimed. |
| P6-11 | OIDC identity federation remains a distinct protocol category when Other Providers is introduced. | Partial | The integrated OIDC adapter/model boundary demonstrates the existing identity-federation category. The generic Other Providers platform is not implemented, so coexistence with that platform is not yet demonstrated. |

### Phase 7 — Release and ecosystem adoption

| ID | Atomic acceptance criterion | Initial status | Evidence / remaining condition |
|---|---|---|---|
| P7-01 | Project release/versioning policy is finalized and approved. | Pending | No final project release policy is claimed. |
| P7-02 | Supported BFF NuGet packages are published after public API freeze and explicit owner authorization. | Pending | Depends on P4-12; no package publication is claimed. |
| P7-03 | Deployment topology and public issuer/network boundaries are approved. | Pending | No production topology approval is claimed. |
| P7-04 | Production secrets and Data Protection key management are implemented and validated. | Pending | Operational design and validation remain. |
| P7-05 | A production-like migration/bootstrap rehearsal validates the reviewed procedure and recovery path. | Pending | Depends on P3-12; no production migration execution is implied. |
| P7-06 | Coordinated backup/restore and disaster-recovery drills demonstrate explicit RPO/RTO. | Pending | Test coverage is not a production drill. |
| P7-07 | Monitoring and alerting are operationally validated. | Pending | Depends on P5-12. |
| P7-08a | An independent security review is completed and findings are dispositioned. | Pending | No independent security review evidence is recorded. |
| P7-08b | Production operations and incident-response runbooks are completed and reviewed. | Pending | Operational documentation remains. |
| P7-09a | Consumer integration contracts are agreed and validated through consumer-owned PRs. | Pending | No consumer contract validation evidence. |
| P7-09b | At least one consumer completes staged adoption through its own validated PR. | Pending | No consumer cutover/adoption evidence. |
| P7-10 | Production-readiness review is completed and explicit owner authorization is recorded. | Pending | No production-readiness approval is claimed. |

### Decomposition review notes and next actions

1. The inventory now separates implementation from validation, package publication, consumer adoption and operational drills. During the atomicity review, ten compound criteria were split into independently verifiable model, endpoint, procedure, control and adoption outcomes; suffixes `a`/`b`/`c` preserve traceability to the original criterion family. It also prevents duplicate counting: provider SSRF implementation belongs to Phase 2; BFF Back-Channel Logout reception belongs to Phase 4; issuer-side delivery belongs to Phase 5; current-master full-suite validation is P1-17.
2. The original Phase 0 checklist contained historical one-off PR/cleanup events. P0-05/P0-06 retain only the enduring automated lifecycle capabilities; dated PR outcomes remain historical evidence. P0-07 captures the still-open canonical-document synchronization defect.
3. Phase 1's original global logout checkbox is Partial because issuer-side fan-out/delivery is incomplete; the issuer-side delivery subcriteria are separately represented in Phase 5. The 90-day OpenIddict token-entry cleanup is not conflated with the separate 180-day refresh-history or two-year security/administration audit purges.
4. P5-05 is Partial only for durable pending intent. It does not imply a sender, retry, acknowledgement, attempt persistence or dead-letter behavior.
5. The criterion count is intentionally not converted into percentages in this pass. Before calculation, verify each Completed criterion against current master source plus criterion-appropriate exact-SHA tests; split or combine only where the criterion fails the governance atomicity/equal-comparability test; document any scope exclusions and dependencies; then compute phase and overall values directly from criterion scores.
6. Representative source/test mapping is recorded in audit Section 28. The architecture overview has now been rewritten to distinguish integrated implementation, planned capabilities and operational gates; `docs/decisions/README.md` has been created with the two existing ADR-006 records retained and the duplicate identifier explicitly flagged; `docs/README.md` now links the decision index and no longer states that no implementation is implied. Next execution: complete criterion-by-criterion source/test mapping, resolve coverage gaps, update the detailed roadmap from the reviewed 108-criterion inventory, then reconcile project-status, project-history, PROJECT_MEMORY and root README. Refresh issue #57 after material updates.
7. P6-11 has been reclassified from Completed to Partial. The existing OIDC adapter/model boundary demonstrates the identity-federation category, but the criterion explicitly requires preserving that distinction when the generic Other Providers platform is introduced; that coexistence has not yet been demonstrated. The revised candidate inventory is 53 Completed, 5 Partial and 50 Pending (108 total). Percentages remain omitted because the criterion-by-criterion evidence review is incomplete.
8. This is a planning/audit document update only. It does not change product code, workflows, production configuration, PR state, branch lifecycle or governance adoption. PR #93 remains Draft; no merge, PR #92 closure or branch deletion is authorized.


## Current baseline and branch inventory recheck — 2026-12-30

- The live `master` ref is `aead010f0797fc9750229ea8a6c3970a0564f342`, PR #91's merge commit. PR #90's `7f502ac...` merge is its parent/intermediate commit, not current master. The product/source audit baseline in audit Section 28 therefore matches current master.
- Exact-SHA push validation [#52625586895](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52625586895) passed Markdown-link and docs-only checks. .NET setup, solution build/tests and Docker were skipped; the full current-master .NET/PostgreSQL suite remains unverified and P1-17 remains Pending.
- Live branch inventory recheck: 35 refs (1 default, 25 associated with open PRs, 9 without an open PR). All nine no-open-PR branches were compared against `aead010...`; their recorded ahead/behind values were reproduced. The branch API reports `master` and `poc/openiddict-dotnet11` protected and the other 33 refs unprotected. All refs remain preserved; none is approved for deletion.
- PR #93 remains Draft/open at head `98eb8f399f0eb1c0fae89c5aa459956d0c4d2513`, based on `aead010...`; current master is the merge base and the branch is not behind. Exact-head docs-only validation [#52812891015](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52812891015) passed. No product code or workflow definition is changed by PR #93.
- Phase C can record the live ref/PR/ancestry snapshot as refreshed; ownership/retention disposition for unmatched refs and any lifecycle eligibility remain open. No deletion is authorized or performed.
- P0-05/P0-06 remain provisional candidate statuses based on existing exact-SHA validation/cleanup evidence and PR #91's merged local policy reconciliation; no independent workflow implementation/security review is claimed here.
- The 108 criteria remain provisional (53 Completed, 5 Partial, 50 Pending); no percentages are published. P0-07 remains Pending until integration and post-merge recheck.


## Exact-head validation refresh — 2026-12-30

- Current PR #93 head: `ce9becdf6a83d5df76b5be634493c7a7eb279089`; base: current `master` at `aead010f0797fc9750229ea8a6c3970a0564f342`. PR remains open and Draft.
- Pull-request validation [run #52836601103](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52836601103) completed successfully against the PR revision. Relative Markdown-link verification and docs-only validation passed.
- The run skipped requested-commit-SHA validation, .NET setup, product build/tests and issuer Docker image build. Therefore it validates documentation/link integrity only; it does not close P1-17 or provide product-code validation.
- The latest change to the roadmap clarifies P0-01 as an architectural-structure criterion, separating that property from current-SHA build/test validation, which remains tracked independently. This avoids treating the same unexecuted full-suite gate as a failure of the architecture criterion or double-counting it as validated.
- The criterion inventory remains provisional (53 Completed, 5 Partial, 50 Pending); no phase or overall percentages are published. Criterion-level evidence review remains in progress.


## Current PR-head validation outcome — 2026-12-30

- PR #93 current head: `eee6e04c7ca72537f56e7ed30f94acd9ab6dbfbf`; base: `master` at `aead010f0797fc9750229ea8a6c3970a0564f342`. The PR remains open and Draft.
- Exact-head pull-request validation [run #52837039808](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52837039808) completed successfully. Relative Markdown-link verification and docs-only validation passed.
- The run skipped .NET setup, product build/tests and issuer Docker image build because the changes are documentation-only. It therefore does not close the independent current-master full .NET/PostgreSQL validation gate P1-17.
- The 108 candidate criteria remain provisional (53 Completed, 5 Partial, 50 Pending); no percentages are published. Criterion-level evidence review and final reconciliation remain open.


## Final exact-head check for this revision — 2026-12-30

- PR #93 head at this check: `d43268ea525e7085b75b93187afa1bea353ec69a`; base remains `master` at `aead010f0797fc9750229ea8a6c3970a0564f342`. The PR remains open and Draft.
- Exact-head validation [run #52837199139](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52837199139) completed successfully. Relative Markdown-link verification and docs-only validation passed. .NET setup, product build/tests and issuer Docker image build were skipped because the change set is documentation-only.
- This successful documentation validation does not close P1-17: the full .NET/PostgreSQL suite against current master remains unverified. The 108 candidate criteria remain provisional (53 Completed, 5 Partial, 50 Pending), with no percentages.


## Roadmap inventory integrity and latest validation — 2026-12-30

- A deterministic check of the proposed roadmap found 108 rows and 108 unique criterion IDs, with no duplicates. Phase distribution: P0 8, P1 20, P2 10, P3 12, P4 15, P5 16, P6 15, P7 12. Provisional status totals reproduce 53 Completed, 5 Partial and 50 Pending.
- The ID sequence skips `P4-13`: Phase 4 moves from P4-12 to P4-14. A current-default-branch search found no P4-13 reference. The former Phase 4 checklist's package-publication item now appears as P7-02, after P4-12's API-freeze gate, which plausibly explains the numbering gap; however, no explicit crosswalk confirms this. Treat the gap as likely intentional and add a concise crosswalk note if verified. Do not invent or renumber a criterion.
- PR #93 current head `9bbb1f3c90a2ba38f172617faced557724a31811`, based on master `aead010f0797fc9750229ea8a6c3970a0564f342`, passed exact-head documentation validation [#52837356602](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52837356602). Relative Markdown-link and docs-only checks passed; .NET setup/build/tests and Docker were skipped. This does not close P1-17.
- The criterion inventory and statuses remain provisional. Criterion-level implementation/test evidence review and resolution of the P4-13 traceability gap remain open. No percentages are published.


## Latest tracker and exact-head synchronization — 2026-12-30

- PR #93 head `1f68815e62fafa0ba2ef85305d198f29e9809169` passed exact-head documentation validation [#52837751347](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52837751347). Relative Markdown-link and docs-only checks passed; .NET setup/build/tests and Docker were skipped.
- Issue #57 has been refreshed to identify the current PR head, base SHA, exact validation run, current-master P1-17 boundary, provisional criterion counts and P4-13 traceability gap. Earlier snapshots remain below as historical tracker records.
- The proposed 108-criterion inventory remains provisional. P4-13's missing identifier must be resolved by traceability evidence, not guessed or renumbered. Current-master product validation and criterion-level evidence review remain open; no progress percentages are published.


## Exact-head documentation validation — 2026-12-30 (run 846)

PR #93 head `07c10b8d9ca3b5622e7b6fcc00b6347ea1c33b3f` passed [exact-head validation #52837947893](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52837947893). Relative Markdown-link and docs-only checks passed. .NET setup, product build/tests and Docker were skipped; this is not product-code validation and does not close P1-17. Issue #57 and the PR description were refreshed with this exact evidence. The 108-criterion inventory remains provisional; P4-13 traceability is unresolved; percentages remain omitted.


## Governance release recheck — 2026-12-30

Phase A2 was refreshed against the live public Repo-Governance release and tag endpoints. Latest published release remains v1.5.0; annotated tag `v1.5.0` dereferences to `40defd73fb4fbb11e5aa0f53969fd5989dab745b`, exactly matching Auth-Gateway's adopted baseline. Repo-Governance `master` is newer at `be5c3b3281e59415a7b74813dc87e1d6032b28d8` due to merged PR #32, but that content is unreleased and not adopted here. No governance upgrade is made. Phase A remains partially complete pending live Auth-Gateway PR/ref/protection refresh and final pre-sign-off checks.


## Final live ref/PR refresh — 2026-12-30

Phase A3/C inventory refresh: current master remains `aead010f0797fc9750229ea8a6c3970a0564f342`; audit PR #93 head at this snapshot was `0caf896c97a23271884706d788d7b1ffac852aa1`. The live API returned 35 remote refs and 25 open PRs, with all 25 PR heads represented by remote branches; the same nine refs have no open PR and remain preserved. Branch listing reports `master` and `poc/openiddict-dotnet11` protected and 33 other refs unprotected. A direct master branch-protection detail read returned 403, so exact ruleset/protection conditions could not be independently inspected. No deletion is approved. Exact-head docs-only validation [#52838697811](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52838697811) passed Markdown-link and docs-only checks; .NET and Docker were skipped. Phase C remains partially complete until ownership/retention decisions are resolved for unmatched refs.


## Branch ruleset detail verification — 2026-12-30

Although the legacy branch-protection detail endpoint returned 403, the GitHub repository rulesets API was readable. It confirms active ruleset `master protection` (ID 29376446) targets only `refs/heads/master`, blocks deletion and non-fast-forward updates, requires a PR but requires **zero approvals**, and requires status check `validate` with strict mode disabled. No bypass actors are configured and the current user cannot bypass. Code-owner review, last-push approval and review-thread resolution are not required. The active `poc protection` ruleset (ID 29384330) targets only `refs/heads/poc/openiddict-dotnet11`, blocks deletion and non-fast-forward updates, and has no bypass actors; it does not define PR or required-status-check rules. The live protection configuration is therefore now documented rather than inferred from the branch-list boolean. Whether the zero-approval master threshold should be changed is not altered by this audit and requires governance/owner direction.


## Branch ruleset conformance to adopted minimum — 2026-12-30

The live `master protection` ruleset satisfies the adopted v1.5.0 minimum branch strategy: default branch protected from deletion and force-push, changes submitted through PRs, and exact validation status check required. The ruleset's zero-approval threshold is not a deviation from the shared standard; `PULL-REQUESTS.md` explicitly avoids mandating a fixed number of human approvals. No ruleset modification is proposed by this audit.


## Closed-PR lifecycle reconciliation — 2026-12-30

Phase C closed-PR refresh: the live API returned 64 closed PRs, of which 61 are merged and three are closed without merge (#31, #58 and #64). Source branches for #31 and #64 are absent following the reviewed PR #84 automation; PR #58's source branch remains present and preserved. This matches the nine-ref no-open-PR inventory. All 35 remote refs remain preserved as classified; no deletion is inferred from closure or age.


## P4-13 identifier crosswalk resolved — 2026-12-30

The original Phase 4 checklist's package-publication item is represented in the atomic roadmap as `P7-02`, after the P4-12 public API freeze gate. The roadmap now explicitly records `P4-13` as intentionally unused and preserves P4-14 through P4-16 for the following BFF component/template/adoption work. The numbering gap is resolved; no criterion is added, removed or renumbered. Criterion-level evidence review and P1-17 remain open.


## Remaining gates and owner-dependent actions — 2026-12-30

The following items are the actual remaining completion gates; none is silently treated as complete:

1. **P1-17 — Completed.** Full current-master .NET/PostgreSQL validation passed on `aead010f0797fc9750229ea8a6c3970a0564f342` in [run #52853103779](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52853103779). The owner-dispatch blocker is closed; see the latest validation record below.
2. **P1-18 / P7-08a — independent protocol/security review.** This audit does not perform security code review or claim independent security assurance. A qualified independent reviewer must assess the relevant protocol/security scope and disposition findings.
3. **Phase B / E — criterion-level evidence review.** The 108-row inventory is structurally unique and the status totals reproduce, but criterion-by-criterion source/test evidence review is incomplete. Keep statuses provisional and do not publish percentages until the review is complete.
4. **Phase C follow-up — nine no-open-PR refs.** Inventory and classification are complete; owner/retention decisions remain follow-up. Preserve all nine until the owner confirms retention or authorizes the adopted lifecycle path.
5. **Phase F / P0-07 — integration and post-merge reconciliation.** PR #93 remains Draft/open. Its documentation validation passes, but proposed docs are not integrated. P0-07 remains Pending until authorized merge and exact post-merge validation/reconciliation. PR #92 is a duplicate Draft PR and remains open; closure requires explicit owner authorization.

No merge, PR closure, branch deletion, ruleset modification or production change is performed by this plan. These are separate owner-authorized actions, not inferred from the instruction to continue the audit autonomously.


## Additional criterion evidence correction — 2026-12-30

A focused review of P6-02b found that its prior Partial classification credited project direction/documentation rather than the stated administration-UX acceptance condition. On authoritative implementation `master` SHA `aead010f0797fc9750229ea8a6c3970a0564f342`, the only integrated provider administration surface is the OIDC provider-management UI in `src/AuthGateway.Issuer/AdminEndpoints.cs`. It presents a generic “Providers” section and client types, but does not present separate Identity Providers and Other Providers categories. The inspected `AdminEndpoints.cs`, `ProviderEndpoints.cs`, `AuthGateway.Domain/Entities.cs` and `IssuerEndpoints.cs` contain no “Identity Providers” or “Other Providers” category labels. The generic Other Providers model/UX is not integrated. P6-02b is therefore corrected to **Pending**; documentation of future direction does not satisfy a UI implementation criterion.

The revised provisional inventory is **53 Completed, 4 Partial and 51 Pending** (108 total). Phase 6 is now 1 Completed, 1 Partial and 13 Pending. This is a targeted evidence correction, not completion of the criterion-by-criterion review; all statuses remain provisional and percentages remain omitted.

The current PR #93 head `7bc3e2a10549b3aa5dd4ddf0dfb2888323afb4d2` still passes only docs-only validation [#52843038603](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52843038603). Current-master run [#52625586895](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52625586895) likewise skipped .NET build/tests and Docker. P1-17 remains Pending.


## Additional credential-evidence review — 2026-12-30

A full test-source search across the 16 C# test files on current master `aead010f0797fc9750229ea8a6c3970a0564f342` found no test referencing the client-secret rotation route and no test asserting the persisted `SecretVerifier` representation or absence of recoverable plaintext. `AdminTests.Client_ApproveShowsSecretOnce_AndTokenFlowWorks_BlockStopsIt` covers initial approval/display and a successful client-secret token flow, but it does not exercise rotation or inspect persisted secret representation. The integrated admin source exposes the rotation route and the domain model contains a verifier field; source presence alone does not validate both acceptance conditions.

**Corrections:** P3-06 changes from Completed to Partial (initial display covered; rotation disclosure untested). P3-07 changes from Completed to Partial (verifier-oriented source field/flow present; persisted representation not asserted by tests). These are evidence/validation classifications only; no security code review or security assurance is claimed. The provisional inventory becomes **51 Completed, 6 Partial and 51 Pending** (108 total). Phase 3 becomes 8 Completed, 2 Partial and 2 Pending. All statuses remain provisional; no percentages are published.


## Additional operational-documentation evidence correction — 2026-12-30

The current-master operations documentation includes `docs/operations/bff-backup-restore.md`, which specifies a coordinated database/Data Protection key-ring backup and restore procedure, required certificate dependencies, validation steps and operational limits. The checked operations-document set does not contain a distinct consumer incident-response procedure/runbook. Because P5-13a explicitly requires both backup/restore and incident-response procedures, its status changes from Pending to **Partial**. The automated PostgreSQL backup/restore test is separate evidence and does not constitute an operational drill. Revised provisional totals: **51 Completed, 7 Partial and 50 Pending** (108 total); Phase 5 is 0 Completed, 3 Partial and 13 Pending. Percentages remain omitted.


## Account-administration documentation reconciliation — 2026-12-30

The current-master account-administration design document contained the stale statement “No implementation exists.” The document has been corrected to describe an accepted target design with partial implementation: bootstrap, OIDC client administration and provider administration flows are integrated, but the full account/recovery/operational contract is not complete. The architecture overview now also surfaces the P3-06/P3-07 focused evidence gaps. This is source-presence/documentation reconciliation only, not a security code review. P3-11 recovery/break-glass and P3-12 production bootstrap/migration procedures remain Pending.


## Hosted-login design documentation reconciliation — 2026-12-30

The hosted-login architecture note's blanket “Not implemented” status was stale: the core hosted login page and client-specific provider selection are integrated. The status now distinguishes those capabilities from the optional reusable Blazor RCL, which remains planned, and preserves open branding/auto-redirect details. No product code or workflow was changed.


## BFF refresh-coordination decision/implementation status reconciliation — 2026-12-30

The accepted BFF durable-session/refresh-coordination ADR contained a stale statement that ambiguous-refresh fail-closed behavior was not yet implemented. The behavior is integrated in `TokenService.cs` and exercised by `AmbiguousRefreshResponsesRetireTheLocalSession` and `CancellationAfterRefreshDispatchRetiresTheLocalSession`. The ADR now records that PR #63 subsequently integrated the implementation. Current-master full-suite validation has since passed under P1-17; production rollout/recovery drills remain separate gates.


## Dynamic provider-administration documentation reconciliation — 2026-12-30

The provider-administration design note's blanket “no UI/persistence/runtime implementation” statement was stale. Current master contains OIDC provider persistence, admin registration/test/enable/disable flows, write-only provider-secret handling, client allowlists and OIDC runtime integration. The note now records partial implementation for OIDC provider instances and keeps edit/delete/decommission details plus the separate generic Other Providers platform open. This is source-presence reconciliation, not a security review.


## Identity/persistence documentation status reconciliation — 2026-12-30

The README, architecture overview and identity/persistence design notes were reconciled with the current source/schema boundary. Core Account/ExternalIdentity persistence and link-event records exist, but the explicit authenticated multi-identity link/unlink application flow is not integrated. The policy and logical-model documents now distinguish accepted decisions from implemented slices and do not imply that the full lifecycle or all logical records are implemented. No security code review is claimed; the roadmap remains the status source.


## Current-master validation outcome — 2026-12-30

The owner supplied the successful `Validate master` result [#52853103779](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52853103779), independently checked through the GitHub job record. It validates exact `master` SHA `aead010f0797fc9750229ea8a6c3970a0564f342` with blank `validation_sha`. PostgreSQL 17, 266 Markdown links/63 files, .NET Release restore/build/tests and Issuer Docker build all passed. BFF 32/32, BFF PostgreSQL 24/24 and Issuer 64/64: 120/120 passed, no failed or skipped tests. Migration tests are included in the Issuer PostgreSQL test suite; the workflow has no separate migration step. The Docker image was built locally without publication. Non-blocking warnings are recorded in roadmap/history: obsolete `FromSqlInterpolated`, a possible nullable test reference, and `NU1903` for YamlDotNet 18.1.0 / `GHSA-r5w3-c3gf-w53h`.

**Plan update:** the P1-17 owner-dispatch blocker is closed. Remaining independent gates are P1-18/P7-08a qualified protocol/security review, criterion-level evidence review and operational readiness. The successful workflow does not close those items or authorize production activity.


## Roadmap status-count adjustment after P1-17 validation — 2026-12-30

P1-17 changed from Pending to Completed after exact-current-master run [#52853103779](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52853103779). The provisional 108-criterion totals therefore change from 51 Completed / 7 Partial / 50 Pending to **52 Completed / 7 Partial / 49 Pending**. Phase 1 changes from 17 Completed / 1 Partial / 2 Pending to **18 Completed / 1 Partial / 1 Pending**. These are status counts, not a completion percentage; criterion-level evidence review remains in progress.


## Current-master validation gate closure — 2026-12-30

P1-17 is **Completed**. The full `Validate master` run [#52853103779](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52853103779) passed against exact current `master` SHA `aead010f0797fc9750229ea8a6c3970a0564f342`, including PostgreSQL 17, Release restore/build, BFF 32/32, BFF PostgreSQL 24/24, Issuer 64/64 and the Issuer Docker build. Historical statements earlier in this plan that P1-17 was Pending describe the state at their dated snapshots and are superseded by this section and the current roadmap row.

The 108-criterion provisional inventory is now 51 Completed / 8 Partial / 49 Pending. Phase 1 is 18 Completed / 1 Partial / 1 Pending; Phase 2 is 6 Completed / 1 Partial / 3 Pending. Percentages remain omitted until the criterion-by-criterion evidence review is complete. Independent protocol/security review (P1-18/P7-08a) remains an external qualified-review gate.


## Maintenance PRs integrated and exact-master validation completed — 2026-12-31

The two narrow maintenance changes raised by the initial current-master validation are now integrated:

1. PR #94 pins AppHost YamlDotNet 18.1.2 and updates the lock file. It merged at `6d3fa6cfa62e5fb0beace3256390a5c97d881b2f`; exact post-merge validation run #911 succeeded; cleanup run #203 removed its source branch.
2. PR #95 replaces obsolete EF Core `FromSqlInterpolated` with `FromSql` and fixes the nullable token-status test assertion. It merged at `61ea5f14af2a70511f75a8a32e5eeb463b6b862e`; exact post-merge validation run #912 succeeded, including all 120 tests and Issuer Docker build; cleanup run #204 removed its source branch.

The current master no longer reports the targeted NU1903, CS0618 or CS8604 warnings. The live branch inventory was refreshed to 35 refs, 25 open PR heads and 9 unmatched refs; the nine unmatched branches were compared against exact master SHA `61ea5f14af2a70511f75a8a32e5eeb463b6b862e` and preserved. These maintenance integrations do not close the remaining criterion-level evidence review, P1-18/P7-08a independent qualified protocol/security review, operational readiness, or the PR #93 documentation integration gate. No deployment or production operation occurred.


## P0-07 completed after merge and exact post-merge validation — 2026-12-31

PR #93 integrated the canonical README, roadmap, status, tracker, audit, execution plan, project history, branch inventory and memory at master SHA `933777a1af401d76bc7cb84f0112df279f8f9870`. Exact post-merge docs-only validation [run #914](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52878843540) passed; automated cleanup [run #206](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52878905139) removed the source branch. Issue #57 was updated to the same SHA and the current 34-ref inventory. **P0-07 is Completed** after PR #96 merged at `17cb3a613f61d9e7cc5586f3b93b02498faab776`, exact post-merge docs validation [#918](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52879648114) passed and cleanup [#210](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52879716594) removed its source branch. The README, roadmap, status and Issue #57 share the same implementation baseline and 34-ref inventory. Roadmap totals are 52 Completed / 8 Partial / 48 Pending; Phase 0 is 8/0/0. Percentages remain omitted until criterion-level evidence review is complete. Independent qualified protocol/security review and operational/product gates remain open.


## Final status refresh after PR #97 — 2026-12-31

Current master HEAD is `5c931fb1d81aa8c4042a50618fbcad6f1635a0d5`; canonical implementation/documentation baseline is `933777a1af401d76bc7cb84f0112df279f8f9870`; full product validation remains run #912 on code-bearing SHA `61ea5f14af2a70511f75a8a32e5eeb463b6b862e`, with 120/120 tests and Issuer Docker build. Documentation-only PRs #93/#96/#97 passed exact post-merge docs validations #914/#918/#920. The live inventory after cleanup #212 is 34 refs, 24 open-PR heads and 9 unmatched refs; all nine unmatched refs were compared against exact master `5c931fb1d81aa8c4042a50618fbcad6f1635a0d5` and preserved. P0-07 is Completed; roadmap totals are 52 Completed / 8 Partial / 48 Pending, Phase 0 is 8/0/0. Remaining open PRs #45/#50/#56/#68/#92 and independent security/operational gates remain outside integrated scope.


## Current status and inventory baseline stabilized after PR #98 — 2026-12-31

PR #98 merged the current-status and branch-inventory reconciliation at `c03aac153f558a8de2b2642012f46985ea5eacd1`; exact post-merge docs-only validation [#922](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52881556751) passed and cleanup [#214](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52881618892) removed its source branch. The canonical implementation/documentation baseline remains `933777a1af401d76bc7cb84f0112df279f8f9870`; full product validation remains run #912 on code-bearing SHA `61ea5f14af2a70511f75a8a32e5eeb463b6b862e`. The post-cleanup inventory snapshot is 34 refs, 24 open-PR heads and 9 unmatched refs, all preserved after comparison against master snapshot `c03aac153f558a8de2b2642012f46985ea5eacd1`. P0-07 is Completed; criterion-level evidence review and independent qualified protocol/security review remain open.


## Stable implementation baseline and PR #99 validation — 2026-12-31

PR #99 stabilized the distinction between the canonical implementation baseline and documentation-only master commits. It merged at `6d2c5b431fe80081b144a28d75955daee7996dc4`; exact post-merge docs-only validation [#924](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52882219959) passed, and cleanup [#216](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52882283072) removed its source branch. The canonical implementation/documentation baseline remains `933777a1af401d76bc7cb84f0112df279f8f9870`; full product validation remains run #912 on code-bearing SHA `61ea5f14af2a70511f75a8a32e5eeb463b6b862e`. Live inventory membership/counts after cleanup are 34 refs, 24 open-PR heads and 9 unmatched refs; all nine remain preserved. P0-07 is Completed; independent qualified protocol/security review and criterion-level evidence review remain open.


## Phase C inventory refresh — 2026-12-31

After PR #102 merged at `9de4816cee1b26bd78d313a4ef0ddcd3dfe6077d` and cleanup #223 succeeded, the live inventory was 35 refs: 24 open-PR heads and 10 unmatched refs. PR #103 then merged at `da81d5fc6c077e6734d8d9bbe9f1adf3806bba8b`; exact docs-only validation #933 and cleanup #225 succeeded, and membership remained 35 / 24 / 10. All ten unmatched refs remain preserved. Issue #57 was synchronized at 2026-12-31 16:36 UTC, so README, roadmap, status, branch inventory and tracker now agree and P0-07 is Completed. P0-01 remains Partial; criterion-level evidence review remains open.


## Phase B progress — Phase 1 source mapping — 2026-12-31

The P1-01a through P1-18 roadmap rows have now been checked against their implementation paths on current master `b274010fd6619a1d8956d5455711f7d96e9a5d87`. Evidence references were corrected from generic endpoint/test references to the actual OpenIddict configuration, endpoint handlers, central-session implementation, token-family/association pipeline, rate-limit middleware and cleanup worker. Statuses remain 18 Completed / 1 Partial / 1 Pending: P1-09 remains Partial for the incomplete Back-Channel Logout delivery/fan-out slice; P1-18 remains Pending for independent qualified review. The current source baseline is unchanged from code-bearing SHA `61ea5f14af2a70511f75a8a32e5eeb463b6b862e`; documentation-only commits after `933777a1af401d76bc7cb84f0112df279f8f9870` do not alter it. No product code changed.


## Phase B progress — Phase 2 source mapping — 2026-12-31

P2-01 through P2-10 have been checked against the provider registry, OIDC adapter, URI policy, connect callback, identity resolution and eligibility code. P2-04 was corrected from Partial to Completed because `ProviderUriPolicy.CreateHandler` implements DNS resolution/pinning, mixed/private-answer rejection, localhost loopback validation, proxy disable and redirect disable. Missing deterministic callback tests are tracked separately by P2-08, which remains Pending; open PR #50 is not integrated. Phase 2 is 7 Completed / 0 Partial / 3 Pending. P2-09 provider review and P2-10 provider-set selection/operational validation remain Pending.


## Phase B progress — Phase 3 source mapping — 2026-12-31

P3-01 through P3-10 have been mapped to the admin endpoints, client/provider entities, redirect policy, provider assignment, one-time secret disclosure, provider secret protection and provider test-before-enable gate. P3-06/P3-07 were corrected from Partial to Completed because their source behavior is implemented; the prior classification used missing tests as a blocker even though those criteria do not define test deliverables. OpenIddict 7.10.1 source confirms hashing before persistence and verifier-based client authentication. P3-11/P3-12 remain Pending. Phase 3 is 10 Completed / 0 Partial / 2 Pending; overall provisional counts are 54 Completed / 6 Partial / 48 Pending.


## Phase B progress — Phase 4 BFF source mapping — 2026-12-31

P4-01 through P4-12 and P4-14 through P4-16 were checked against BFF OIDC configuration, identity hooks, explicit local account linking, protected ticket storage, EF session persistence, refresh leases/fencing, logout, antiforgery and Back-Channel Logout receiver/replay paths. No status changes: 11 Completed / 0 Partial / 4 Pending. Durable EF persistence and database-backed refresh coordination require the consumer to register `AddAuthGatewayBffEntityFrameworkCore`; the default BFF registration is in-memory. P4-12 public API freeze, P4-14 Blazor components, P4-15 templates and P4-16 consumer adoption remain Pending. The roadmap contains no P4-13 row.


## Phase C progress — live branch inventory refresh — 2026-12-31

After PR #108 post-merge validation #943 and automated cleanup #235, a new live inventory returned 36 refs / 24 open PRs / 11 unmatched refs. All 11 unmatched refs were compared against exact master SHA `c0741cba0ba3d4180a8f35db19d2124607a21bc9` and preserved. The new unmatched `audit/p4-bff-source-mapping-2026-12-31` branch is a parallel P4 mapping with superseded P2/P3 notes; no open PR exists and no deletion is authorized. P0-07 is Partial until Issue #57 is synchronized to 36/24/11. Current provisional totals are 53/7/48; Phase 0 is 6/2/0.


## Phase B progress — Phase 5 resilience/operations source mapping — 2026-12-31

At this review increment, P5-01 through P5-14b were checked against refresh-history/audit persistence, the token-entry cleanup worker, issuer logout intent/schema/fan-out code, BFF refresh recovery, diagnostics, backup/restore documentation and corresponding test definitions. The detailed criterion map is recorded in current-state audit Section 80 and reflected in the roadmap. The later SEC-12 reconciliation added P5-15/P5-16 for one-year access-log retention and boundary validation; the current Phase 5 inventory is 0 Completed / 3 Partial / 15 Pending. The 90-day token-entry cleanup is distinct from the 180-day refresh-history purge, two-year security/administration audit purge and one-year access-log retention/purge. Logout attempt schema exists without a writer; no issuer sender/retry/dead-letter path exists; sign-out-everywhere currently enqueues only the initiating session for each grant. No production or operational drill was performed. No product code changed.


## Phase B progress — Phase 6 Other Providers source mapping — 2026-12-31

P6-01 through P6-11 were checked against the current provider entity, OIDC adapter, provider login/admin paths, credential protection/audit paths and accepted architecture documents. The source map is recorded in current-state audit Section 81 and reflected in the roadmap. Phase 6 remains 1 Completed / 1 Partial / 13 Pending: P6-01 records the approved scope distinction; P6-11 remains Partial because the existing OIDC Identity Provider boundary is present but no generic Other Providers category/platform exists; all other Phase 6 criteria remain Pending. Draft PRs #42/#44 are proposals, not integrated design or implementation. The review also found stale current-state statements in `docs/architecture/overview.md` and `PROJECT_MEMORY.md`; those documents are synchronized in this increment. No product code changed.


## Phase B progress — Phase 7 release/adoption source mapping — 2026-12-31

P7-01 through P7-10 were checked against package project properties, repository workflows/releases, ADR-005, deployment and operations documentation, backup/restore tests, the BFF public API contract and consumer adoption evidence. The detailed mapping is recorded in audit Section 82 and reflected in the roadmap. Phase 7 remains 0 Completed / 0 Partial / 12 Pending. Package IDs do not establish a finalized versioning policy or package publication; the public API freeze prerequisite remains Pending. Documentation/test fixtures do not establish production rehearsals, operational drills, independent review or consumer adoption. The execution queue's full-suite evidence was corrected to code-bearing SHA `61ea5f14af2a70511f75a8a32e5eeb463b6b862e`, run #912. No product code changed.


## Final inventory synchronization — 2026-12-31

The live GitHub inventory was refreshed at exact master `25793ff1381c7bad9dd8188593ccb90bf133a77a`: 41 refs = 1 default + 28 open-PR heads + 12 unmatched refs. The 12 unmatched refs were compared against that exact master and preserved. Protected refs: `master` and `poc/openiddict-dotnet11`. README, roadmap, project status, branch-inventory document and Issue #57 were synchronized in the Phase 7 audit branch. P0-07 remains Partial until this branch is integrated and exact-master documentation validation passes. At this inventory-only checkpoint, before the later Phase E memory/decision reconciliation, provisional totals were 53 Completed / 7 Partial / 48 Pending. The Phase E addendum below supersedes these with 120 criteria — 54 Completed / 11 Partial / 55 Pending; percentages remain omitted.


## Correction to prior inventory notes — 2026-12-31

The latest live GitHub snapshot is **41 refs / 28 open-PR head refs / 12 unmatched refs** at master `25793ff1381c7bad9dd8188593ccb90bf133a77a`, superseding prior 40/27/12 and 36/24/11 snapshots. All 12 unmatched refs were compared against the exact master SHA and preserved. P0-07 remains Partial until canonical inventory synchronization is merged and exact-master documentation validation passes. At this inventory-only checkpoint, before the later Phase E memory/decision reconciliation, provisional counts were 53 Completed / 7 Partial / 48 Pending (Phase 0 6/2/0). The Phase E addendum below supersedes these with 120 criteria — 54 Completed / 11 Partial / 55 Pending (Phase 0 6/3/0).


## Phase E addendum — project-memory and accepted-decision reconciliation — 2026-12-31

The persistent project memory was reconciled against all eight ADR records (including both distinct ADR-006 files), the Account Security Lifecycle Policy SEC-01–SEC-14, account-linking/provider-preference documents, the detailed roadmap and the source tree. The full decision crosswalk and evidence references are maintained in [the 2026-12-31 project-memory decision reconciliation](2026-12-31-project-memory-decision-reconciliation.md).

Findings and corrections:
- The existing roadmap criterion P2-06 covered exact external identity resolution but did not represent the accepted issuer-owned multi-identity lifecycle. Added P2-11a–P2-11e for authenticated link, unlink/re-link/tombstone safeguards, user enable/disable preferences, account recovery and allowlisted profile refresh. P2-11b is Partial: tombstone fields and sign-in denial exist, but the full unlink/re-link flow does not.
- P1-19 records the owner-decided five-minute JWT access-token lifetime; Program.cs configures it directly.
- P3-13a–P3-13c now represent Account suspension/reactivation and Administrator-role revocation. P3-13a is Pending because no account status-management flow exists; P3-13b/P3-13c are Partial because current status/role checks deny access but do not revoke all existing sessions/grants.
- ADR-007's accepted Auth-Gateway DEV environment now has explicit P0-08. AppHost source defines a Dockerfile-backed issuer and PostgreSQL with persistent volume; actual AppHost container execution remains unverified, so P0-08 is Partial.
- SEC-12 specifies two years for security/administration events and one year for access logs. The former 365-day wording in P5-03/P5-04 and the issuer token-entry retention guide was inconsistent; active documentation now uses two years for security/administration audit events and tracks one-year access logs separately as P5-15/P5-16. The 180-day refresh-history and 90-day OpenIddict token-entry policies remain distinct.
- ADR-008 is trigger-based: SSE is the exclusive approved one-way transport, but no endpoint is required until a live-update feature exists. SignalR remains rejected.
- The N+1 memory note is explicitly tied to open, unintegrated PR #68 and remains a proposal, not an adopted Auth-Gateway requirement.
- Memory's dated historical snapshots contain stale counts and statuses; only the current top-level handoff plus canonical ADR/policy/roadmap sources define current state.

Updated provisional roadmap: 120 criteria — 54 Completed / 11 Partial / 55 Pending. Phase 0: 6/3/0; Phase 1: 19/1/1; Phase 2: 7/1/7; Phase 3: 10/2/3; Phase 4: 11/0/4; Phase 5: 0/3/15; Phase 6: 1/1/13; Phase 7: 0/0/12. Percentages remain omitted. This is documentary reconciliation only; no product code, production operation, merge or branch deletion was performed.
