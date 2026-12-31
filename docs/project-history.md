# Auth-Gateway — Project History

This document records significant completed milestones and one-off actions. Current state and future work belong in the [detailed roadmap](project-roadmap.md) and [project status](project-status.md).

## 2026-12-30 — current baseline and branch inventory synchronized in proposed docs

- The proposed root README now states the audited `master` baseline `aead010f0797fc9750229ea8a6c3970a0564f342` and links the 2026-12-30 branch inventory.
- Project status and the roadmap's P0-07 evidence note now use the same dated snapshot: 35 remote refs (1 default, 25 associated with open PRs, 9 without open PRs); all nine no-open-PR branches were compared with master and none is approved for deletion.
- The consolidated audit executive summary now distinguishes the historical discrepancies found at the audit baseline from the proposed reconciliation on PR #93. P0-07 remains Pending until the changes are integrated into master and rechecked post-merge.
- This is documentation-only work; PR #93 remains Draft/unmerged and no branch lifecycle action is authorized.

## 2026-12-30 — exact-head documentation validation and index correction

- The branch inventory refresh, project-memory synchronization and issue #57 update are present on PR #93 head `e5a0579a285b319cc6f7302b875b010948a48db1`.
- Exact-head validation [#52809312162](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52809312162) completed successfully. The job passed relative Markdown-link verification and docs-only validation; .NET setup/build/tests and issuer Docker image build were skipped because the changed scope was documentation-only.
- The full current-master .NET/PostgreSQL suite on `aead010f0797fc9750229ea8a6c3970a0564f342` remains a separate, unverified gate. PR #93 remains Draft/open/unmerged.
- The documentation index was corrected so its Markdown table has a valid header separator and directly exposes the consolidated audit and execution plan. No product code, workflow, PR state or branch lifecycle changed.

## 2026-12-30 — P6-11 roadmap evidence classification corrected

- The consolidated audit found that P6-11's Completed status overstated the evidence: the integrated OIDC adapter/model boundary exists, but the generic Other Providers platform is not implemented, so coexistence cannot yet be demonstrated.
- The proposed roadmap and alignment plan reclassified P6-11 as Partial and now record 53 Completed, 5 Partial and 50 Pending criteria (108 total). Progress percentages remain omitted pending the full criterion-by-criterion evidence review.
- Documentation correction is included in [PR #93](https://github.com/marcosbrandi/Auth-Gateway/pull/93), head `7edbb3ecd6de04c5dd319a1db31bf66fbd36ac1f`; exact-head docs-only validation [#52767361242](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52767361242) passed. No product code or workflow definition changed, and the PR remains Draft/unmerged.

## 2026-12-29 — PR #82 integrated, validated and automatically cleaned up

- PR [#82](https://github.com/marcosbrandi/Auth-Gateway/pull/82) merged into `master` using a merge commit. Final PR head: `e97f2dab32d420b1070e2cff48944fcb444079d7`; merge commit/current master HEAD: [`be9626e67257ea0f0e05c5e67c3816e836c5f590`](https://github.com/marcosbrandi/Auth-Gateway/commit/be9626e67257ea0f0e05c5e67c3816e836c5f590).
- Exact PR-head validation passed in [Validate master #52529298570](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52529298570).
- Exact post-merge validation passed in [Validate master #52529624869](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52529624869) on the full merge SHA. The docs-only validation path ran Markdown-link checks and skipped .NET and Docker builds as intended.
- The adopted cleanup workflow ran successfully in [#52529760029](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52529760029). A subsequent branch lookup confirmed that source branch `docs/reconcile-pr81-master-2026-12-29` was absent. No manual branch deletion was performed.
- The current inventory, refreshed after PR #83 opened, is 55 refs: 1 default, 24 open-PR branches, 18 remaining source branches for merged PRs targeting `master`, 3 POC-target merged source branches, 3 closed-unmerged PR branches and 6 unmatched refs. The 18 remaining master-target source branches were preserved because exact merge-SHA validation evidence is still absent or cancelled.
- The local workflow now has controlled manual validation-run input, hourly backfill, exact-SHA and merged-PR checks, protected/retained-branch exclusions, source-head immutability verification, least-privilege permissions and serialized execution under Repo-Governance v1.5.0.
- No runtime product feature, production migration, deployment, package publication or consumer cutover was part of PR #82.


## 2026-12-27 — ADR-006 implementation integrated and validated

- PR [#63](https://github.com/marcosbrandi/Auth-Gateway/pull/63) merged into `master` using a merge commit. Final PR head: `79de13bef6356fe232a5e0b6397e12e994111927`; 74 commits preserved.
- Merge commit: [`6356905643825dbff99f86ee20627ac1506be0d0`](https://github.com/marcosbrandi/Auth-Gateway/commit/6356905643825dbff99f86ee20627ac1506be0d0).
- Exact PR-head CI passed in [workflow #52193960490](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52193960490).
- Exact merge-SHA post-merge validation passed in [Validate master workflow #52196594283](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52196594283): relative Markdown links, product .NET build/tests and Issuer Docker image build.
- Automated source-branch cleanup passed in [workflow #52196795267](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52196795267); a subsequent branch lookup confirmed the branch was absent.
- Integrated behavior includes token-entry/session/grant associations, resource-scoped refresh-family rotation/replay, persisted session liveness on refresh, scoped logout, safe diagnostics and bounded association cleanup.
- The daily cleanup worker uses a 02:00 UTC default schedule, PostgreSQL advisory lock, 90-day token-creation-age cutoff and maximum 500 orphan associations per invocation. The separate 180-day refresh-history and 365-day security-audit purge jobs remain unimplemented.
- No production migration was executed, no deployment occurred and no package was published. Static review was not an independent security audit or production-readiness approval.

## Reconciliation record — PR #81 and branch audit — 2026-12-29

- Authoritative repository/ref: `marcosbrandi/Auth-Gateway`, `master` at `2691b2e3259532fd563a954472c85be0b5e64856`.
- PR #81 merged at this exact HEAD. [Validate master #52340065084](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52340065084) passed; automated cleanup [#52340419551](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52340419551) passed and the PR #81 source branch is absent.
- PR #62 merged at `a98049fbfecf934fd778b9f2f1c6fe0299c712d1`; exact post-merge validation [#52335286160](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52335286160) passed. PR #80 merged at `473835bf1ab83c725d24a7e1d12f1f068fe6995b`; exact post-merge validation [#52198096663](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52198096663) passed. PR #63 remains integrated at `6356905643825dbff99f86ee20627ac1506be0d0`.
- The live inventory contains **55 remote branches**; the complete branch-by-branch classification and exact refs are recorded in [Remote Branch Inventory — 2026-12-29](branch-inventory-2026-12-29.md). The current split is 1 default branch; 24 branches belonging to open PRs; 18 remaining source branches for merged PRs targeting `master`; 3 source branches merged into `poc/openiddict-dotnet11`; 3 branches belonging to closed-without-merge PRs (#64, #58 and #31); and 6 refs without a matching source PR.
- Correction to the initial inventory draft: PR #4 (`fix/poc-security-hardening`) was merged into `poc/openiddict-dotnet11`, not `master`. The correct merged-source split is 18 master-target and 3 POC-target branches (21 in total), not 19 and 2.
- None of the 18 remaining merged-to-`master` source branches has successful `Validate master` validation on its exact merge SHA: PR #27's run was cancelled and the other 17 have no matching run. They do **not** satisfy cleanup eligibility. The three POC-target merges are outside the master-only cleanup workflow. The three closed-unmerged branches and six unassociated refs remain preserved; age or naming is not sufficient reason to delete.
- The audit also found that the master cleanup workflow lacked a required validation-run-ID manual backfill, scheduled backfill and explicit protected-branch check. The local conformance record is [Local Branch Cleanup](governance/LOCAL-BRANCH-CLEANUP.md); PR #82 proposes the v1.5.0-aligned correction. Its inventory-capture head `b5e37c174793466e57e5211e64d0438ee1dcfc02` passed exact-head CI in [#52520501547](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52520501547); subsequent audit corrections advanced the branch and require a fresh exact-head run. PR #82 remains open/unmerged; master has not adopted the proposed workflow and CI did not exercise destructive cleanup.
- No branch was deleted manually or by this audit. Only PR #81's source branch removal is confirmed by its successful automated cleanup run. Do not manually delete any of the remaining branches; any future cleanup must use the adopted workflow after exact-SHA validation and eligibility checks.
- No phase/overall progress percentage is added; the acceptance-criteria audit and equal-weight calculation remain pending.



## 2026-12-29 — PR #83 integrated and its source branch automatically removed

- PR [#83](https://github.com/marcosbrandi/Auth-Gateway/pull/83) merged using a merge commit. Final PR head: `bc01e15d02f1803b4fe92cae10c02bd622f08ea7`; merge commit/current `master`: [`00f3dfc9de9dd9d16ff81c7915a1270b32326ce1`](https://github.com/marcosbrandi/Auth-Gateway/commit/00f3dfc9de9dd9d16ff81c7915a1270b32326ce1).
- Exact PR-head CI [#52532311852](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52532311852) and exact merge-SHA `Validate master` [#52533034742](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52533034742) succeeded. The docs-only path validated Markdown links and skipped .NET and Docker builds.
- Automated merged-branch cleanup [#52533160549](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52533160549) succeeded. A subsequent live branch lookup confirmed `docs/record-pr82-post-merge-validation-2026-12-29` is absent. No manual branch deletion occurred.
- The live inventory after cleanup contained 54 refs: 1 default, 23 open-PR branches, 18 merged-to-master source refs lacking exact-SHA validation, 3 POC-target merged source refs, 3 closed-unmerged PR branches and 6 unmatched refs.
- A separate owner-reviewed cleanup workflow and exact-ref allowlist are proposed in PR #84 for three candidates only: PR #31's superseded PostgreSQL test branch (replacement PR #32 and exact validation #49694803944), PR #64's duplicate implementation branch (replacement PR #63 and exact validation #52196594283), and the pre-rebase backup for PR #63. This is a separate abandoned-branch assessment, not a relaxation of the post-merge cleanup gate. PR #58's roadmap branch remains intentionally preserved; other unvalidated or reference branches remain preserved.


## 2026-12-29 — PR #84 integrated; reviewed branch cleanup completed

- PR [#84](https://github.com/marcosbrandi/Auth-Gateway/pull/84) merged into `master` at [`2d7a36aa505abcd57d24f86f9eb1ff1bd6dc52aa`](https://github.com/marcosbrandi/Auth-Gateway/commit/2d7a36aa505abcd57d24f86f9eb1ff1bd6dc52aa); final PR head `060c6d4603154db54bcf5576136a8559322cbb23`.
- Exact merge-SHA `Validate master` [#52537711412](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52537711412) succeeded.
- The separate reviewed-abandoned cleanup [#52537853758](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52537853758) succeeded and logs explicitly confirm deletion of exactly three allowlisted refs: `test/bff-postgresql-provider-validation-2026-12-15`, `feat/issuer-token-session-association`, and `backup/pr63-before-rebase-aeb19238`.
- The normal merged-source cleanup [#52537853881](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52537853881) succeeded and deleted `chore/cleanup-reviewed-branches-2026-12-29`, the PR #84 source branch, after verifying the exact merge SHA.
- Live GitHub API branch lookup confirms **51 remote branches** and confirms all four deleted branch names are absent. Current classification: 1 default; 23 open-PR; 18 master-merged refs without exact-SHA validation; 3 POC-target merged refs; 1 closed-unmerged PR #58 branch; 5 unmatched POC/standalone-test refs.
- PR #58's roadmap branch, the 18 unvalidated merged refs, and all POC/standalone-test references remain preserved. No manual deletion occurred. See [current branch inventory](branch-inventory-2026-12-29.md).
- This was a governance/documentation lifecycle change only; no product runtime behavior, production migration, deployment or package publication changed.


## 2026-12-29 — PRs #89 and #90 integrated; cleanup lifecycle reconciled by PR #91

- PR [#89](https://github.com/marcosbrandi/Auth-Gateway/pull/89) merged at `6095e0015ebc879fe1900a9f8b29835b3ed26e1b`. Exact post-merge validation [#52619985183](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52619985183) and automated cleanup [#52620059222](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52620059222) succeeded; its source branch was confirmed absent.
- PR [#90](https://github.com/marcosbrandi/Auth-Gateway/pull/90) merged at `7f502ac030016a69d1bc0a2f6c3d2f60d4974fb1`. Exact PR validation [#52620139200](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52620139200), post-merge validation [#52620650350](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52620650350), and automated cleanup [#52620764402](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52620764402) succeeded; its source branch was confirmed absent.
- PR [#91](https://github.com/marcosbrandi/Auth-Gateway/pull/91) merged at `aead010f0797fc9750229ea8a6c3970a0564f342`, which is the current implementation baseline at the time of this reconciliation. It corrected local cleanup governance, restricted manual merged-branch cleanup dispatch to the repository owner, removed stale 51-ref current-state wording, and reconciled branch lifecycle evidence. It did not change product runtime behavior.
- The 51-ref inventory in earlier records is historical. A later audit snapshot recorded 35 remote refs and 25 open PRs; refresh live refs before using any inventory for current decisions.
- These changes implement the adopted Repo-Governance v1.5.0 branch lifecycle locally. No manual branch deletion occurred; cleanup outcomes above were produced by the automated workflows.



## 2026-12-30 — Current-master full .NET/PostgreSQL validation passed

- `Validate master` [run #52853103779](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52853103779) succeeded on exact `master` SHA `aead010f0797fc9750229ea8a6c3970a0564f342` with blank `validation_sha` (current master).
- PostgreSQL 17 initialized successfully; Markdown validation checked 266 links in 63 files; .NET SDK was selected from `global.json`; Release restore/build/tests and Issuer Docker image build passed.
- Test suites: BFF 32/32, BFF PostgreSQL 24/24, Issuer 64/64 — 120 passed, zero failed or skipped. Migration coverage ran within the PostgreSQL-backed Issuer test suite; there was no separate workflow migration step. Docker image was built locally without push/publication.
- Non-blocking warnings: obsolete `FromSqlInterpolated` use in `IssuerEndpoints.cs:934`, a possible null reference in a test at line 739, and `NU1903` for YamlDotNet 18.1.0 (`GHSA-r5w3-c3gf-w53h`). Dependency triage remains open.
- P1-17 is now validated; independent protocol/security review and production/operational gates remain open. No deployment, migration against production data, package publication or image push occurred.


## 2026-12-31 — dependency and compiler-warning maintenance integrated

- PR [#94](https://github.com/marcosbrandi/Auth-Gateway/pull/94) was squash-merged at `6d3fa6cfa62e5fb0beace3256390a5c97d881b2f`, updating AppHost to YamlDotNet 18.1.2 and its lock file. Exact post-merge validation [#911](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52877647304) succeeded. Automated cleanup [#203](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52877891976) succeeded and the source branch was confirmed absent.
- PR [#95](https://github.com/marcosbrandi/Auth-Gateway/pull/95) was squash-merged at `61ea5f14af2a70511f75a8a32e5eeb463b6b862e`, replacing obsolete EF Core `FromSqlInterpolated` with `FromSql` and adding a non-null assertion in the PostgreSQL token-scope test. Exact post-merge validation [#912](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52877995301) succeeded: PostgreSQL 17, Release restore/build, BFF 32/32, Issuer 64/64, BFF PostgreSQL 24/24, Issuer Docker build; 120 tests passed, zero failed/skipped. Automated cleanup [#204](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52878243929) succeeded and the source branch was confirmed absent.
- The combined build no longer reports `NU1903` for YamlDotNet, `CS0618` for `FromSqlInterpolated` or `CS8604` for the nullable token status. No warning suppression was added.
- No deployment, production migration, package publication, image push or production operation occurred.


## 2026-12-31 — canonical audit/alignment documentation integrated; P0-07 completed

- PR [#93](https://github.com/marcosbrandi/Auth-Gateway/pull/93) was squash-merged at `933777a1af401d76bc7cb84f0112df279f8f9870`. Exact post-merge `Validate master` [run #914](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52878843540) succeeded: Markdown links and docs-only validation passed; .NET and Docker were correctly skipped for the documentation-only change.
- Automated merged-source cleanup [run #206](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52878905139) succeeded and deleted `docs/consolidated-audit-alignment-plan`; a subsequent live branch lookup confirmed it absent.
- Issue #57 and canonical README, status and roadmap now identify the same current master SHA and live inventory: 34 refs, 24 open PRs, 9 unmatched refs. The nine unmatched branches were compared against exact master and preserved.
- PR #96 merged at `17cb3a613f61d9e7cc5586f3b93b02498faab776`; exact post-merge docs validation #918 passed and cleanup #210 removed its source branch. The canonical README/status/roadmap now share the implementation baseline and 34-ref inventory with Issue #57. P0-07 is Completed; roadmap totals are 52 Completed / 8 Partial / 48 Pending, with Phase 0 at 8/0/0.


## 2026-12-31 — current status and branch inventory refreshed after PR #97

- Current master HEAD is `5c931fb1d81aa8c4042a50618fbcad6f1635a0d5`; the canonical implementation/documentation baseline remains `933777a1af401d76bc7cb84f0112df279f8f9870`, and the full product suite passed on code-bearing SHA `61ea5f14af2a70511f75a8a32e5eeb463b6b862e` in run #912. Subsequent PRs #93/#96/#97 were docs-only and passed exact post-merge validations #914/#918/#920.
- Current live inventory after PR #97 cleanup: 34 refs, 24 open PR heads and 9 unmatched refs. The nine unmatched refs were compared against exact master `5c931fb1d81aa8c4042a50618fbcad6f1635a0d5` and preserved. `master` and `poc/openiddict-dotnet11` are protected.
- PR #45, #50, #56, #68 and #92 remain open; they are not integrated capabilities. Their validation/base limitations are recorded in current project status.


## 2026-12-31 — current status baseline stabilized after PR #98

- PR #98 reconciled current-status claims and refreshed the live branch inventory; it merged at `c03aac153f558a8de2b2642012f46985ea5eacd1`. Exact post-merge docs-only validation [#922](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52881556751) passed. Automated cleanup [#214](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52881618892) succeeded and removed the source branch.
- The canonical implementation/documentation baseline remains `933777a1af401d76bc7cb84f0112df279f8f9870`; the full product suite passed on code-bearing SHA `61ea5f14af2a70511f75a8a32e5eeb463b6b862e` in run #912. PR #93/#96/#97/#98 were documentation-only after the product-code validation.
- The post-cleanup branch inventory remains 34 refs, 24 open PR heads and 9 unmatched refs; all nine unmatched refs were compared against master snapshot `c03aac153f558a8de2b2642012f46985ea5eacd1` and preserved. P0-07 remains Completed.


## 2026-12-31 — baseline stabilization and post-PR #99 validation

- PR #99 removed unstable wording that treated each documentation-only merge as a new product-code baseline; it merged at `6d2c5b431fe80081b144a28d75955daee7996dc4`. Exact post-merge docs-only validation [#924](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52882219959) passed, and automated cleanup [#216](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52882283072) removed the source branch.
- The canonical implementation/documentation baseline remains `933777a1af401d76bc7cb84f0112df279f8f9870`; the full product suite passed on code-bearing SHA `61ea5f14af2a70511f75a8a32e5eeb463b6b862e` in run #912. Subsequent documentation/status commits do not alter the product implementation.
- Live inventory membership/counts after cleanup #216 remain 34 refs, 24 open PR heads and 9 unmatched refs. The detailed ahead/behind table is anchored to the dated master snapshot `c03aac153f558a8de2b2642012f46985ea5eacd1`; all nine unmatched refs remain preserved.


## 2026-12-31 — criterion evidence review and live branch inventory refresh

- PR [#102](https://github.com/marcosbrandi/Auth-Gateway/pull/102) merged at `9de4816cee1b26bd78d313a4ef0ddcd3dfe6077d`; exact post-merge validation [#931](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52999336031) and automated cleanup [#223](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52999384117) succeeded. Its source branch was confirmed absent.
- Criterion-level review reclassified P0-01 to Partial: the current issuer endpoint layer directly owns application validation/authorization and EF persistence operations contrary to the logical Application boundary in ADR-004. P0-02 remains Completed; P0-03 through P0-06b were checked against current workflow/governance sources.
- The live branch inventory was refreshed to 35 refs, 24 open-PR heads and 10 unmatched refs. All ten unmatched refs were compared against exact master SHA `9de4816cee1b26bd78d313a4ef0ddcd3dfe6077d` and preserved. The unmatched `docs/close-out-pr100-and-execution-plan-state-2026-12-31` branch remains pending owner disposition.
- P0-07 remains Partial until Issue #57 is synchronized to the refreshed 35 / 24 / 10 inventory. No product code or workflow changed.


## 2026-12-31 — P0-07 closed after tracker synchronization

- PR [#103](https://github.com/marcosbrandi/Auth-Gateway/pull/103) merged at `da81d5fc6c077e6734d8d9bbe9f1adf3806bba8b`; exact docs-only validation [#933](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/53000662621) and automated cleanup [#225](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/53000715753) succeeded. The source branch was confirmed absent.
- Issue #57 was synchronized at 2026-12-31 16:36 UTC to the canonical implementation baseline, current documentation head and 35 / 24 / 10 live inventory. README, roadmap, status, branch inventory and tracker now agree. **P0-07 is Completed**; the 108-criterion provisional totals are 51 Completed / 9 Partial / 48 Pending, with Phase 0 at 7/1/0.
- P0-01 remains Partial because endpoint handlers still combine application validation/authorization and EF persistence responsibilities contrary to ADR-004. No product code changed in this documentation reconciliation.


## 2026-12-31 — Phase 2 evidence correction

The source-to-roadmap review corrected P2-04 from Partial to Completed: `ProviderUriPolicy.CreateHandler` implements the required connect-time DNS pinning and endpoint safeguards. The absence of deterministic connect-callback tests belongs to the separate P2-08 criterion, which remains Pending; open PR #50 is not integrated. Phase 2 is 7 Completed / 0 Partial / 3 Pending; overall provisional totals are 52 Completed / 8 Partial / 48 Pending. No product code changed.


## 2026-12-31 — Phase 3 credential evidence correction

P3-06 and P3-07 were reclassified from Partial to Completed after source inspection. Admin endpoints generate and display client secrets only in the creation/rotation response; OpenIddict 7.10.1 hashes client secrets before persistence and validates against the stored verifier. Missing dedicated tests are recorded as a coverage gap, not an implementation-status blocker. Unused previous/custom verifier fields remain documented for future cleanup. Phase 3 is 10 Completed / 0 Partial / 2 Pending; overall totals are 54 Completed / 6 Partial / 48 Pending.


## 2026-12-31 — Phase 4 BFF source mapping

Mapped the BFF OIDC, local identity hooks, explicit local linking, protected ticket store, EF persistence, refresh leases/fencing, logout, CSRF, Back-Channel Logout receiver and replay paths to P4 criteria. No status changes: 11 Completed / 0 Partial / 4 Pending. Recorded that EF durability is opt-in and consumer-owned migrations are required; the default registration is in-memory. No P4-13 criterion exists in the 108-row roadmap.


## 2026-12-31 — Live branch inventory refresh

After PR #108 cleanup, a fresh inventory found 36 refs / 24 open PRs / 11 unmatched refs. All 11 were compared against exact master `c0741cba0ba3d4180a8f35db19d2124607a21bc9` and preserved. The new unmatched `audit/p4-bff-source-mapping-2026-12-31` branch is parallel P4 audit work with superseded P2/P3 notes and no open PR; owner disposition is required. P0-07 is temporarily Partial until Issue #57 is updated to 36/24/11. No branch was deleted manually.


## 2026-12-31 — Phase 5 resilience and operations evidence mapping

Mapped Phase 5 criteria to the current refresh/audit entities, token-entry cleanup worker, issuer Back-Channel Logout intent model and fan-out path, BFF refresh-recovery code/tests, diagnostics and backup/restore documentation. No status changes: 0 Completed / 3 Partial / 13 Pending. Confirmed that the 90-day token-entry worker does not implement the separate 180-day refresh-history or 365-day audit purges; LogoutDeliveryAttempt has schema but no writer; issuer delivery/retry/dead-letter and complete session fan-out are not implemented. No production or operational drills were performed. See audit Section 79 and roadmap.


## 2026-12-31 — Phase 6 Other Providers evidence mapping

Mapped Phase 6 to the current OIDC provider model, adapter, login/admin paths and architecture documents. The existing provider registry is OIDC-specific; generic Other Providers categories, adapter contracts, application credentials, delegated-token custody, consumer grants and a first non-identity integration are not present in master. PRs #42/#44 remain Draft proposals. Phase 6 remains 1 Completed / 1 Partial / 13 Pending. Also corrected stale current-state claims in the architecture overview and persistent project memory. No product code changed.


## 2026-12-31 — Phase 7 release and adoption evidence mapping

Mapped P7-01 through P7-10 to project/package properties, repository workflows/releases, ADR-005, operations docs, backup/restore test fixtures, the BFF public API contract and consumer-adoption records. Phase 7 remains 0 Completed / 0 Partial / 12 Pending. No approved release policy, package publication, production topology/rehearsal/drills, independent security review, consumer-owned contract/adoption PR or production-readiness authorization is evidenced. Corrected the current execution queue's full-suite reference to code-bearing SHA `61ea5f14af2a70511f75a8a32e5eeb463b6b862e` / run #912. No product code changed.

## 2026-12-31 — Live inventory correction

A fresh GitHub API read corrected the previous stale 40/27/12 snapshot to 41 refs / 28 open-PR head refs / 12 unmatched refs at master `25793ff1381c7bad9dd8188593ccb90bf133a77a`. All 12 unmatched refs remain preserved; protected refs are `master` and `poc/openiddict-dotnet11`. Updated the branch-inventory document, README, roadmap, project status and Issue #57 in the Phase 7 audit branch. Restored the correct provisional criterion totals to 53 Completed / 7 Partial / 48 Pending (Phase 0 6/2/0). No branch was deleted.


## Project-memory and accepted-decision reconciliation — 2026-12-31

- Reconciled PROJECT_MEMORY.md with ADR-001 through ADR-008, the Account Security Lifecycle Policy SEC-01–SEC-14, account-linking/provider-preference decisions and current source.
- Added P0-08 for the accepted Aspire/Docker DEV environment; marked Partial because AppHost container execution is not evidenced.
- Added P1-19 for the five-minute JWT access-token lifetime configured in Program.cs.
- Added P2-11a–P2-11e for central identity linking, unlink/re-link, user sign-in preferences, account recovery and allowlisted profile refresh.
- Added P3-13a–P3-13c for Account suspension/reactivation and Administrator-role revocation; existing status/role checks are partial evidence, not complete session/grant revocation.
- Corrected the active security/administration audit retention requirement to two years and added separate one-year access-log criteria P5-15/P5-16, following SEC-12. The 180-day refresh-history and 90-day token-entry policies remain separate.
- Updated the provisional roadmap inventory to 120 unique criteria: 54 Completed / 11 Partial / 55 Pending. No progress percentages are published.
- Recorded the decision crosswalk in docs/audits/2026-12-31-project-memory-decision-reconciliation.md and # Auth-Gateway — Project History

This document records significant completed milestones and one-off actions. Current state and future work belong in the [detailed roadmap](project-roadmap.md) and [project status](project-status.md).

## 2026-12-30 — current baseline and branch inventory synchronized in proposed docs

- The proposed root README now states the audited `master` baseline `aead010f0797fc9750229ea8a6c3970a0564f342` and links the 2026-12-30 branch inventory.
- Project status and the roadmap's P0-07 evidence note now use the same dated snapshot: 35 remote refs (1 default, 25 associated with open PRs, 9 without open PRs); all nine no-open-PR branches were compared with master and none is approved for deletion.
- The consolidated audit executive summary now distinguishes the historical discrepancies found at the audit baseline from the proposed reconciliation on PR #93. P0-07 remains Pending until the changes are integrated into master and rechecked post-merge.
- This is documentation-only work; PR #93 remains Draft/unmerged and no branch lifecycle action is authorized.

## 2026-12-30 — exact-head documentation validation and index correction

- The branch inventory refresh, project-memory synchronization and issue #57 update are present on PR #93 head `e5a0579a285b319cc6f7302b875b010948a48db1`.
- Exact-head validation [#52809312162](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52809312162) completed successfully. The job passed relative Markdown-link verification and docs-only validation; .NET setup/build/tests and issuer Docker image build were skipped because the changed scope was documentation-only.
- The full current-master .NET/PostgreSQL suite on `aead010f0797fc9750229ea8a6c3970a0564f342` remains a separate, unverified gate. PR #93 remains Draft/open/unmerged.
- The documentation index was corrected so its Markdown table has a valid header separator and directly exposes the consolidated audit and execution plan. No product code, workflow, PR state or branch lifecycle changed.

## 2026-12-30 — P6-11 roadmap evidence classification corrected

- The consolidated audit found that P6-11's Completed status overstated the evidence: the integrated OIDC adapter/model boundary exists, but the generic Other Providers platform is not implemented, so coexistence cannot yet be demonstrated.
- The proposed roadmap and alignment plan reclassified P6-11 as Partial and now record 53 Completed, 5 Partial and 50 Pending criteria (108 total). Progress percentages remain omitted pending the full criterion-by-criterion evidence review.
- Documentation correction is included in [PR #93](https://github.com/marcosbrandi/Auth-Gateway/pull/93), head `7edbb3ecd6de04c5dd319a1db31bf66fbd36ac1f`; exact-head docs-only validation [#52767361242](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52767361242) passed. No product code or workflow definition changed, and the PR remains Draft/unmerged.

## 2026-12-29 — PR #82 integrated, validated and automatically cleaned up

- PR [#82](https://github.com/marcosbrandi/Auth-Gateway/pull/82) merged into `master` using a merge commit. Final PR head: `e97f2dab32d420b1070e2cff48944fcb444079d7`; merge commit/current master HEAD: [`be9626e67257ea0f0e05c5e67c3816e836c5f590`](https://github.com/marcosbrandi/Auth-Gateway/commit/be9626e67257ea0f0e05c5e67c3816e836c5f590).
- Exact PR-head validation passed in [Validate master #52529298570](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52529298570).
- Exact post-merge validation passed in [Validate master #52529624869](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52529624869) on the full merge SHA. The docs-only validation path ran Markdown-link checks and skipped .NET and Docker builds as intended.
- The adopted cleanup workflow ran successfully in [#52529760029](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52529760029). A subsequent branch lookup confirmed that source branch `docs/reconcile-pr81-master-2026-12-29` was absent. No manual branch deletion was performed.
- The current inventory, refreshed after PR #83 opened, is 55 refs: 1 default, 24 open-PR branches, 18 remaining source branches for merged PRs targeting `master`, 3 POC-target merged source branches, 3 closed-unmerged PR branches and 6 unmatched refs. The 18 remaining master-target source branches were preserved because exact merge-SHA validation evidence is still absent or cancelled.
- The local workflow now has controlled manual validation-run input, hourly backfill, exact-SHA and merged-PR checks, protected/retained-branch exclusions, source-head immutability verification, least-privilege permissions and serialized execution under Repo-Governance v1.5.0.
- No runtime product feature, production migration, deployment, package publication or consumer cutover was part of PR #82.


## 2026-12-27 — ADR-006 implementation integrated and validated

- PR [#63](https://github.com/marcosbrandi/Auth-Gateway/pull/63) merged into `master` using a merge commit. Final PR head: `79de13bef6356fe232a5e0b6397e12e994111927`; 74 commits preserved.
- Merge commit: [`6356905643825dbff99f86ee20627ac1506be0d0`](https://github.com/marcosbrandi/Auth-Gateway/commit/6356905643825dbff99f86ee20627ac1506be0d0).
- Exact PR-head CI passed in [workflow #52193960490](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52193960490).
- Exact merge-SHA post-merge validation passed in [Validate master workflow #52196594283](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52196594283): relative Markdown links, product .NET build/tests and Issuer Docker image build.
- Automated source-branch cleanup passed in [workflow #52196795267](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52196795267); a subsequent branch lookup confirmed the branch was absent.
- Integrated behavior includes token-entry/session/grant associations, resource-scoped refresh-family rotation/replay, persisted session liveness on refresh, scoped logout, safe diagnostics and bounded association cleanup.
- The daily cleanup worker uses a 02:00 UTC default schedule, PostgreSQL advisory lock, 90-day token-creation-age cutoff and maximum 500 orphan associations per invocation. The separate 180-day refresh-history and 365-day security-audit purge jobs remain unimplemented.
- No production migration was executed, no deployment occurred and no package was published. Static review was not an independent security audit or production-readiness approval.

## Reconciliation record — PR #81 and branch audit — 2026-12-29

- Authoritative repository/ref: `marcosbrandi/Auth-Gateway`, `master` at `2691b2e3259532fd563a954472c85be0b5e64856`.
- PR #81 merged at this exact HEAD. [Validate master #52340065084](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52340065084) passed; automated cleanup [#52340419551](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52340419551) passed and the PR #81 source branch is absent.
- PR #62 merged at `a98049fbfecf934fd778b9f2f1c6fe0299c712d1`; exact post-merge validation [#52335286160](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52335286160) passed. PR #80 merged at `473835bf1ab83c725d24a7e1d12f1f068fe6995b`; exact post-merge validation [#52198096663](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52198096663) passed. PR #63 remains integrated at `6356905643825dbff99f86ee20627ac1506be0d0`.
- The live inventory contains **55 remote branches**; the complete branch-by-branch classification and exact refs are recorded in [Remote Branch Inventory — 2026-12-29](branch-inventory-2026-12-29.md). The current split is 1 default branch; 24 branches belonging to open PRs; 18 remaining source branches for merged PRs targeting `master`; 3 source branches merged into `poc/openiddict-dotnet11`; 3 branches belonging to closed-without-merge PRs (#64, #58 and #31); and 6 refs without a matching source PR.
- Correction to the initial inventory draft: PR #4 (`fix/poc-security-hardening`) was merged into `poc/openiddict-dotnet11`, not `master`. The correct merged-source split is 18 master-target and 3 POC-target branches (21 in total), not 19 and 2.
- None of the 18 remaining merged-to-`master` source branches has successful `Validate master` validation on its exact merge SHA: PR #27's run was cancelled and the other 17 have no matching run. They do **not** satisfy cleanup eligibility. The three POC-target merges are outside the master-only cleanup workflow. The three closed-unmerged branches and six unassociated refs remain preserved; age or naming is not sufficient reason to delete.
- The audit also found that the master cleanup workflow lacked a required validation-run-ID manual backfill, scheduled backfill and explicit protected-branch check. The local conformance record is [Local Branch Cleanup](governance/LOCAL-BRANCH-CLEANUP.md); PR #82 proposes the v1.5.0-aligned correction. Its inventory-capture head `b5e37c174793466e57e5211e64d0438ee1dcfc02` passed exact-head CI in [#52520501547](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52520501547); subsequent audit corrections advanced the branch and require a fresh exact-head run. PR #82 remains open/unmerged; master has not adopted the proposed workflow and CI did not exercise destructive cleanup.
- No branch was deleted manually or by this audit. Only PR #81's source branch removal is confirmed by its successful automated cleanup run. Do not manually delete any of the remaining branches; any future cleanup must use the adopted workflow after exact-SHA validation and eligibility checks.
- No phase/overall progress percentage is added; the acceptance-criteria audit and equal-weight calculation remain pending.



## 2026-12-29 — PR #83 integrated and its source branch automatically removed

- PR [#83](https://github.com/marcosbrandi/Auth-Gateway/pull/83) merged using a merge commit. Final PR head: `bc01e15d02f1803b4fe92cae10c02bd622f08ea7`; merge commit/current `master`: [`00f3dfc9de9dd9d16ff81c7915a1270b32326ce1`](https://github.com/marcosbrandi/Auth-Gateway/commit/00f3dfc9de9dd9d16ff81c7915a1270b32326ce1).
- Exact PR-head CI [#52532311852](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52532311852) and exact merge-SHA `Validate master` [#52533034742](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52533034742) succeeded. The docs-only path validated Markdown links and skipped .NET and Docker builds.
- Automated merged-branch cleanup [#52533160549](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52533160549) succeeded. A subsequent live branch lookup confirmed `docs/record-pr82-post-merge-validation-2026-12-29` is absent. No manual branch deletion occurred.
- The live inventory after cleanup contained 54 refs: 1 default, 23 open-PR branches, 18 merged-to-master source refs lacking exact-SHA validation, 3 POC-target merged source refs, 3 closed-unmerged PR branches and 6 unmatched refs.
- A separate owner-reviewed cleanup workflow and exact-ref allowlist are proposed in PR #84 for three candidates only: PR #31's superseded PostgreSQL test branch (replacement PR #32 and exact validation #49694803944), PR #64's duplicate implementation branch (replacement PR #63 and exact validation #52196594283), and the pre-rebase backup for PR #63. This is a separate abandoned-branch assessment, not a relaxation of the post-merge cleanup gate. PR #58's roadmap branch remains intentionally preserved; other unvalidated or reference branches remain preserved.


## 2026-12-29 — PR #84 integrated; reviewed branch cleanup completed

- PR [#84](https://github.com/marcosbrandi/Auth-Gateway/pull/84) merged into `master` at [`2d7a36aa505abcd57d24f86f9eb1ff1bd6dc52aa`](https://github.com/marcosbrandi/Auth-Gateway/commit/2d7a36aa505abcd57d24f86f9eb1ff1bd6dc52aa); final PR head `060c6d4603154db54bcf5576136a8559322cbb23`.
- Exact merge-SHA `Validate master` [#52537711412](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52537711412) succeeded.
- The separate reviewed-abandoned cleanup [#52537853758](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52537853758) succeeded and logs explicitly confirm deletion of exactly three allowlisted refs: `test/bff-postgresql-provider-validation-2026-12-15`, `feat/issuer-token-session-association`, and `backup/pr63-before-rebase-aeb19238`.
- The normal merged-source cleanup [#52537853881](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52537853881) succeeded and deleted `chore/cleanup-reviewed-branches-2026-12-29`, the PR #84 source branch, after verifying the exact merge SHA.
- Live GitHub API branch lookup confirms **51 remote branches** and confirms all four deleted branch names are absent. Current classification: 1 default; 23 open-PR; 18 master-merged refs without exact-SHA validation; 3 POC-target merged refs; 1 closed-unmerged PR #58 branch; 5 unmatched POC/standalone-test refs.
- PR #58's roadmap branch, the 18 unvalidated merged refs, and all POC/standalone-test references remain preserved. No manual deletion occurred. See [current branch inventory](branch-inventory-2026-12-29.md).
- This was a governance/documentation lifecycle change only; no product runtime behavior, production migration, deployment or package publication changed.


## 2026-12-29 — PRs #89 and #90 integrated; cleanup lifecycle reconciled by PR #91

- PR [#89](https://github.com/marcosbrandi/Auth-Gateway/pull/89) merged at `6095e0015ebc879fe1900a9f8b29835b3ed26e1b`. Exact post-merge validation [#52619985183](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52619985183) and automated cleanup [#52620059222](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52620059222) succeeded; its source branch was confirmed absent.
- PR [#90](https://github.com/marcosbrandi/Auth-Gateway/pull/90) merged at `7f502ac030016a69d1bc0a2f6c3d2f60d4974fb1`. Exact PR validation [#52620139200](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52620139200), post-merge validation [#52620650350](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52620650350), and automated cleanup [#52620764402](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52620764402) succeeded; its source branch was confirmed absent.
- PR [#91](https://github.com/marcosbrandi/Auth-Gateway/pull/91) merged at `aead010f0797fc9750229ea8a6c3970a0564f342`, which is the current implementation baseline at the time of this reconciliation. It corrected local cleanup governance, restricted manual merged-branch cleanup dispatch to the repository owner, removed stale 51-ref current-state wording, and reconciled branch lifecycle evidence. It did not change product runtime behavior.
- The 51-ref inventory in earlier records is historical. A later audit snapshot recorded 35 remote refs and 25 open PRs; refresh live refs before using any inventory for current decisions.
- These changes implement the adopted Repo-Governance v1.5.0 branch lifecycle locally. No manual branch deletion occurred; cleanup outcomes above were produced by the automated workflows.



## 2026-12-30 — Current-master full .NET/PostgreSQL validation passed

- `Validate master` [run #52853103779](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52853103779) succeeded on exact `master` SHA `aead010f0797fc9750229ea8a6c3970a0564f342` with blank `validation_sha` (current master).
- PostgreSQL 17 initialized successfully; Markdown validation checked 266 links in 63 files; .NET SDK was selected from `global.json`; Release restore/build/tests and Issuer Docker image build passed.
- Test suites: BFF 32/32, BFF PostgreSQL 24/24, Issuer 64/64 — 120 passed, zero failed or skipped. Migration coverage ran within the PostgreSQL-backed Issuer test suite; there was no separate workflow migration step. Docker image was built locally without push/publication.
- Non-blocking warnings: obsolete `FromSqlInterpolated` use in `IssuerEndpoints.cs:934`, a possible null reference in a test at line 739, and `NU1903` for YamlDotNet 18.1.0 (`GHSA-r5w3-c3gf-w53h`). Dependency triage remains open.
- P1-17 is now validated; independent protocol/security review and production/operational gates remain open. No deployment, migration against production data, package publication or image push occurred.


## 2026-12-31 — dependency and compiler-warning maintenance integrated

- PR [#94](https://github.com/marcosbrandi/Auth-Gateway/pull/94) was squash-merged at `6d3fa6cfa62e5fb0beace3256390a5c97d881b2f`, updating AppHost to YamlDotNet 18.1.2 and its lock file. Exact post-merge validation [#911](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52877647304) succeeded. Automated cleanup [#203](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52877891976) succeeded and the source branch was confirmed absent.
- PR [#95](https://github.com/marcosbrandi/Auth-Gateway/pull/95) was squash-merged at `61ea5f14af2a70511f75a8a32e5eeb463b6b862e`, replacing obsolete EF Core `FromSqlInterpolated` with `FromSql` and adding a non-null assertion in the PostgreSQL token-scope test. Exact post-merge validation [#912](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52877995301) succeeded: PostgreSQL 17, Release restore/build, BFF 32/32, Issuer 64/64, BFF PostgreSQL 24/24, Issuer Docker build; 120 tests passed, zero failed/skipped. Automated cleanup [#204](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52878243929) succeeded and the source branch was confirmed absent.
- The combined build no longer reports `NU1903` for YamlDotNet, `CS0618` for `FromSqlInterpolated` or `CS8604` for the nullable token status. No warning suppression was added.
- No deployment, production migration, package publication, image push or production operation occurred.


## 2026-12-31 — canonical audit/alignment documentation integrated; P0-07 completed

- PR [#93](https://github.com/marcosbrandi/Auth-Gateway/pull/93) was squash-merged at `933777a1af401d76bc7cb84f0112df279f8f9870`. Exact post-merge `Validate master` [run #914](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52878843540) succeeded: Markdown links and docs-only validation passed; .NET and Docker were correctly skipped for the documentation-only change.
- Automated merged-source cleanup [run #206](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52878905139) succeeded and deleted `docs/consolidated-audit-alignment-plan`; a subsequent live branch lookup confirmed it absent.
- Issue #57 and canonical README, status and roadmap now identify the same current master SHA and live inventory: 34 refs, 24 open PRs, 9 unmatched refs. The nine unmatched branches were compared against exact master and preserved.
- PR #96 merged at `17cb3a613f61d9e7cc5586f3b93b02498faab776`; exact post-merge docs validation #918 passed and cleanup #210 removed its source branch. The canonical README/status/roadmap now share the implementation baseline and 34-ref inventory with Issue #57. P0-07 is Completed; roadmap totals are 52 Completed / 8 Partial / 48 Pending, with Phase 0 at 8/0/0.


## 2026-12-31 — current status and branch inventory refreshed after PR #97

- Current master HEAD is `5c931fb1d81aa8c4042a50618fbcad6f1635a0d5`; the canonical implementation/documentation baseline remains `933777a1af401d76bc7cb84f0112df279f8f9870`, and the full product suite passed on code-bearing SHA `61ea5f14af2a70511f75a8a32e5eeb463b6b862e` in run #912. Subsequent PRs #93/#96/#97 were docs-only and passed exact post-merge validations #914/#918/#920.
- Current live inventory after PR #97 cleanup: 34 refs, 24 open PR heads and 9 unmatched refs. The nine unmatched refs were compared against exact master `5c931fb1d81aa8c4042a50618fbcad6f1635a0d5` and preserved. `master` and `poc/openiddict-dotnet11` are protected.
- PR #45, #50, #56, #68 and #92 remain open; they are not integrated capabilities. Their validation/base limitations are recorded in current project status.


## 2026-12-31 — current status baseline stabilized after PR #98

- PR #98 reconciled current-status claims and refreshed the live branch inventory; it merged at `c03aac153f558a8de2b2642012f46985ea5eacd1`. Exact post-merge docs-only validation [#922](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52881556751) passed. Automated cleanup [#214](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52881618892) succeeded and removed the source branch.
- The canonical implementation/documentation baseline remains `933777a1af401d76bc7cb84f0112df279f8f9870`; the full product suite passed on code-bearing SHA `61ea5f14af2a70511f75a8a32e5eeb463b6b862e` in run #912. PR #93/#96/#97/#98 were documentation-only after the product-code validation.
- The post-cleanup branch inventory remains 34 refs, 24 open PR heads and 9 unmatched refs; all nine unmatched refs were compared against master snapshot `c03aac153f558a8de2b2642012f46985ea5eacd1` and preserved. P0-07 remains Completed.


## 2026-12-31 — baseline stabilization and post-PR #99 validation

- PR #99 removed unstable wording that treated each documentation-only merge as a new product-code baseline; it merged at `6d2c5b431fe80081b144a28d75955daee7996dc4`. Exact post-merge docs-only validation [#924](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52882219959) passed, and automated cleanup [#216](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52882283072) removed the source branch.
- The canonical implementation/documentation baseline remains `933777a1af401d76bc7cb84f0112df279f8f9870`; the full product suite passed on code-bearing SHA `61ea5f14af2a70511f75a8a32e5eeb463b6b862e` in run #912. Subsequent documentation/status commits do not alter the product implementation.
- Live inventory membership/counts after cleanup #216 remain 34 refs, 24 open PR heads and 9 unmatched refs. The detailed ahead/behind table is anchored to the dated master snapshot `c03aac153f558a8de2b2642012f46985ea5eacd1`; all nine unmatched refs remain preserved.


## 2026-12-31 — criterion evidence review and live branch inventory refresh

- PR [#102](https://github.com/marcosbrandi/Auth-Gateway/pull/102) merged at `9de4816cee1b26bd78d313a4ef0ddcd3dfe6077d`; exact post-merge validation [#931](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52999336031) and automated cleanup [#223](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52999384117) succeeded. Its source branch was confirmed absent.
- Criterion-level review reclassified P0-01 to Partial: the current issuer endpoint layer directly owns application validation/authorization and EF persistence operations contrary to the logical Application boundary in ADR-004. P0-02 remains Completed; P0-03 through P0-06b were checked against current workflow/governance sources.
- The live branch inventory was refreshed to 35 refs, 24 open-PR heads and 10 unmatched refs. All ten unmatched refs were compared against exact master SHA `9de4816cee1b26bd78d313a4ef0ddcd3dfe6077d` and preserved. The unmatched `docs/close-out-pr100-and-execution-plan-state-2026-12-31` branch remains pending owner disposition.
- P0-07 remains Partial until Issue #57 is synchronized to the refreshed 35 / 24 / 10 inventory. No product code or workflow changed.


## 2026-12-31 — P0-07 closed after tracker synchronization

- PR [#103](https://github.com/marcosbrandi/Auth-Gateway/pull/103) merged at `da81d5fc6c077e6734d8d9bbe9f1adf3806bba8b`; exact docs-only validation [#933](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/53000662621) and automated cleanup [#225](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/53000715753) succeeded. The source branch was confirmed absent.
- Issue #57 was synchronized at 2026-12-31 16:36 UTC to the canonical implementation baseline, current documentation head and 35 / 24 / 10 live inventory. README, roadmap, status, branch inventory and tracker now agree. **P0-07 is Completed**; the 108-criterion provisional totals are 51 Completed / 9 Partial / 48 Pending, with Phase 0 at 7/1/0.
- P0-01 remains Partial because endpoint handlers still combine application validation/authorization and EF persistence responsibilities contrary to ADR-004. No product code changed in this documentation reconciliation.


## 2026-12-31 — Phase 2 evidence correction

The source-to-roadmap review corrected P2-04 from Partial to Completed: `ProviderUriPolicy.CreateHandler` implements the required connect-time DNS pinning and endpoint safeguards. The absence of deterministic connect-callback tests belongs to the separate P2-08 criterion, which remains Pending; open PR #50 is not integrated. Phase 2 is 7 Completed / 0 Partial / 3 Pending; overall provisional totals are 52 Completed / 8 Partial / 48 Pending. No product code changed.


## 2026-12-31 — Phase 3 credential evidence correction

P3-06 and P3-07 were reclassified from Partial to Completed after source inspection. Admin endpoints generate and display client secrets only in the creation/rotation response; OpenIddict 7.10.1 hashes client secrets before persistence and validates against the stored verifier. Missing dedicated tests are recorded as a coverage gap, not an implementation-status blocker. Unused previous/custom verifier fields remain documented for future cleanup. Phase 3 is 10 Completed / 0 Partial / 2 Pending; overall totals are 54 Completed / 6 Partial / 48 Pending.


## 2026-12-31 — Phase 4 BFF source mapping

Mapped the BFF OIDC, local identity hooks, explicit local linking, protected ticket store, EF persistence, refresh leases/fencing, logout, CSRF, Back-Channel Logout receiver and replay paths to P4 criteria. No status changes: 11 Completed / 0 Partial / 4 Pending. Recorded that EF durability is opt-in and consumer-owned migrations are required; the default registration is in-memory. No P4-13 criterion exists in the 108-row roadmap.


## 2026-12-31 — Live branch inventory refresh

After PR #108 cleanup, a fresh inventory found 36 refs / 24 open PRs / 11 unmatched refs. All 11 were compared against exact master `c0741cba0ba3d4180a8f35db19d2124607a21bc9` and preserved. The new unmatched `audit/p4-bff-source-mapping-2026-12-31` branch is parallel P4 audit work with superseded P2/P3 notes and no open PR; owner disposition is required. P0-07 is temporarily Partial until Issue #57 is updated to 36/24/11. No branch was deleted manually.


## 2026-12-31 — Phase 5 resilience and operations evidence mapping

Mapped Phase 5 criteria to the current refresh/audit entities, token-entry cleanup worker, issuer Back-Channel Logout intent model and fan-out path, BFF refresh-recovery code/tests, diagnostics and backup/restore documentation. No status changes: 0 Completed / 3 Partial / 13 Pending. Confirmed that the 90-day token-entry worker does not implement the separate 180-day refresh-history or 365-day audit purges; LogoutDeliveryAttempt has schema but no writer; issuer delivery/retry/dead-letter and complete session fan-out are not implemented. No production or operational drills were performed. See audit Section 79 and roadmap.


## 2026-12-31 — Phase 6 Other Providers evidence mapping

Mapped Phase 6 to the current OIDC provider model, adapter, login/admin paths and architecture documents. The existing provider registry is OIDC-specific; generic Other Providers categories, adapter contracts, application credentials, delegated-token custody, consumer grants and a first non-identity integration are not present in master. PRs #42/#44 remain Draft proposals. Phase 6 remains 1 Completed / 1 Partial / 13 Pending. Also corrected stale current-state claims in the architecture overview and persistent project memory. No product code changed.


## 2026-12-31 — Phase 7 release and adoption evidence mapping

Mapped P7-01 through P7-10 to project/package properties, repository workflows/releases, ADR-005, operations docs, backup/restore test fixtures, the BFF public API contract and consumer-adoption records. Phase 7 remains 0 Completed / 0 Partial / 12 Pending. No approved release policy, package publication, production topology/rehearsal/drills, independent security review, consumer-owned contract/adoption PR or production-readiness authorization is evidenced. Corrected the current execution queue's full-suite reference to code-bearing SHA `61ea5f14af2a70511f75a8a32e5eeb463b6b862e` / run #912. No product code changed.

## 2026-12-31 — Live inventory correction

A fresh GitHub API read corrected the previous stale 40/27/12 snapshot to 41 refs / 28 open-PR head refs / 12 unmatched refs at master `25793ff1381c7bad9dd8188593ccb90bf133a77a`. All 12 unmatched refs remain preserved; protected refs are `master` and `poc/openiddict-dotnet11`. Updated the branch-inventory document, README, roadmap, project status and Issue #57 in the Phase 7 audit branch. Restored the correct provisional criterion totals to 53 Completed / 7 Partial / 48 Pending (Phase 0 6/2/0). No branch was deleted.


## Project-memory and accepted-decision reconciliation — 2026-12-31

- Reconciled PROJECT_MEMORY.md with ADR-001 through ADR-008, the Account Security Lifecycle Policy SEC-01–SEC-14, account-linking/provider-preference decisions and current source.
- Added P0-08 for the accepted Aspire/Docker DEV environment; marked Partial because AppHost container execution is not evidenced.
- Added P1-19 for the five-minute JWT access-token lifetime configured in Program.cs.
- Added P2-11a–P2-11e for central identity linking, unlink/re-link, user sign-in preferences, account recovery and allowlisted profile refresh.
- Added P3-13a–P3-13c for Account suspension/reactivation and Administrator-role revocation; existing status/role checks are partial evidence, not complete session/grant revocation.
- Corrected the active security/administration audit retention requirement to two years and added separate one-year access-log criteria P5-15/P5-16, following SEC-12. The 180-day refresh-history and 90-day token-entry policies remain separate.
- Updated the provisional roadmap inventory to 120 unique criteria: 54 Completed / 11 Partial / 55 Pending. No progress percentages are published.
- Recorded the decision crosswalk in docs/audits/2026-12-31-project-memory-decision-reconciliation.md and Phase B P0/P1/P2/P3 source/test traceability in docs/audits/2026-12-29-current-state-audit.md. The work is documentation-only in stacked PR #115; no product code or production operation changed.
