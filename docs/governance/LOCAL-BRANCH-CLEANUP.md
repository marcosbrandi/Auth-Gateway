# Auth-Gateway Local Branch Cleanup

This document records the repository's local implementation of the shared [Repo-Governance Branch Lifecycle](https://github.com/marcosbrandi/Repo-Governance/blob/40defd73fb4fbb11e5aa0f53969fd5989dab745b/docs/governance/BRANCH-LIFECYCLE.md). It is a repository-specific configuration record and does not replace the shared normative requirements.

## Workflow

- **Workflow:** `.github/workflows/cleanup-merged-branches.yml`
- **Name:** `Cleanup merged source branches`
- **Required validation:** `Validate master` from `.github/workflows/validate-master.yml`
- **Automatic trigger:** `workflow_run` after `Validate master` completes. The job runs only when the validation conclusion is `success` and its originating event is `push` to `master`.
- **No schedule or historical backfill:** PR #90 removed the hourly schedule and the historical 17-SHA backfill. Each successful post-merge push validation is handled as one event; older runs are not automatically enumerated or replayed.
- **Controlled manual trigger:** `workflow_dispatch` requires a specific `validation_run_id` and provides `dry_run`, defaulting to `true`. The referenced run must independently satisfy the same validation and merge-identity checks. Manual dispatch is restricted to the repository owner; a live deletion requires the owner to explicitly dispatch with `dry_run: false`.
- **Open-PR protection:** PR #89 added a complete open-PR lookup to both merged and reviewed cleanup workflows. A source branch referenced as the head of an open PR in this repository or as the base of any open PR is preserved. If the lookup fails, cleanup fails closed before deletion.
- **Evidence location:** GitHub Actions run logs identify the validation run, exact merge SHA, merged PR, number of open PRs examined, source branch, and deletion/skip outcome.

## Eligibility and safety checks

The merged-branch workflow requires all of the following before deleting a source branch:

- The repository default branch is `master` and the configured validation workflow resolves to `.github/workflows/validate-master.yml`.
- The validation run belongs to this repository and workflow, completed successfully, was triggered by a `push` to the default branch, and contains a full exact commit SHA.
- The associated PR is confirmed merged into the default branch; its head repository is this repository; and its merge SHA equals the validated SHA. Exactly one matching merged PR must be found.
- The source branch is not the default branch or a configured retained branch (`main`, `develop`, `development`, `production`, `staging`, `integration/consolidated`, `release/*`, `support/*`, `maintenance/*`).
- The complete set of open PRs is retrieved. A branch referenced as the head of an open PR in this repository or as the base of any open PR is preserved. Failure to retrieve the complete list stops cleanup before deletion.
- GitHub reports the source branch as unprotected.
- The source branch still exists and its current tip equals the PR head SHA recorded at merge.

A concurrency group serializes cleanup runs. The workflow does not force-push, rewrite history or modify the target branch. If any condition cannot be established, the branch is preserved and the reason is logged.

## Permissions

The workflow uses only:

- `actions: read` — inspect the designated validation workflow and supplied validation run.
- `pull-requests: read` — identify merged PRs and inspect all open PR references.
- `contents: write` — delete only the verified source branch.

## Current verified cleanup evidence — 2026-12-29

- **PR #89 — open-PR reference protection:** merged at `6095e0015ebc879fe1900a9f8b29835b3ed26e1b`. Exact PR-head CI [#52614511686](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52614511686) succeeded. Exact post-merge validation [#52619985183](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52619985183) succeeded, followed by automated cleanup [#52620059222](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52620059222). The source branch `fix/cleanup-preserve-open-pr-references` was deleted by the workflow.
- **PR #90 — remove scheduled backfill:** merged at `7f502ac030016a69d1bc0a2f6c3d2f60d4974fb1`. Exact PR-head validation [#52620139200](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52620139200) succeeded. Exact post-merge validation [#52620650350](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52620650350) succeeded, followed by automated cleanup [#52620764402](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52620764402). The source branch `fix/cleanup-merged-workflow-event-scope` was deleted by the workflow.
- No manual branch deletion was performed. Both source branches were removed only after exact-SHA post-merge validation and successful cleanup workflow execution.

## Historical branch inventory and earlier cleanup evidence — captured before PRs #89 and #90

The historical post-PR #84 inventory captured 51 remote refs (this count predates the PR #89 and #90 source-branch deletions and is not a current live count): 1 default branch, 23 open-PR source branches, 18 source branches from merged PRs targeting `master` without exact-SHA validation, 3 source branches from merged PRs targeting `poc/openiddict-dotnet11`, 1 closed-unmerged PR #58 branch and 5 unmatched POC/standalone-test refs. The current live list and cleanup evidence are in [Remote Branch Inventory — 2026-12-29](../branch-inventory-2026-12-29.md).

- PR [#82](https://github.com/marcosbrandi/Auth-Gateway/pull/82) merged at `be9626e67257ea0f0e05c5e67c3816e836c5f590` from PR head `e97f2dab32d420b1070e2cff48944fcb444079d7`.
- Exact post-merge validation [Validate master #52529624869](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52529624869) succeeded on the exact merge SHA.
- Automated cleanup [#52529760029](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52529760029) succeeded; `docs/reconcile-pr81-master-2026-12-29` is absent.
- PR #83 merged at `00f3dfc9de9dd9d16ff81c7915a1270b32326ce1`; exact post-merge validation [#52533034742](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52533034742) and automated cleanup [#52533160549](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52533160549) succeeded. Its source branch `docs/record-pr82-post-merge-validation-2026-12-29` is absent.
- No manual branch deletion was performed.
- The 18 other merged-to-master source branches remain preserved: PR #27's matching exact-SHA validation was cancelled and the other 17 have no matching successful validation run. The three POC-target branches are outside this master-only workflow.

## Reviewed abandoned-branch cleanup (separate from merged-branch lifecycle)

- **Workflow:** `.github/workflows/cleanup-reviewed-branches.yml`.
- **Exact-ref allowlist:** `.github/branch-cleanup-candidates.json`, read from `master`.
- **Integration:** [PR #84](https://github.com/marcosbrandi/Auth-Gateway/pull/84) merged at `2d7a36aa505abcd57d24f86f9eb1ff1bd6dc52aa`.
- **Execution evidence:** exact merge-SHA validation [#52537711412](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52537711412) succeeded. Reviewed allowlist cleanup [#52537853758](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52537853758) removed the three explicitly approved candidates. The normal merged-branch cleanup [#52537853881](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52537853881) removed PR #84's own source branch.
- **Candidates authorized by PR #84:** PR #31's closed/superseded test branch (replacement PR #32, exact merge validation #49694803944); PR #64's closed/duplicate implementation branch (replacement PR #63, exact merge validation #52196594283); and the pre-rebase backup branch for PR #63 (same validated replacement). All three candidate refs were confirmed absent after the reviewed cleanup run.
- **Safeguards:** owner-only manual dispatch with an exact confirmation phrase; versioned exact-ref allowlist; source PR closed-unmerged verification when applicable; replacement PR merged into `master`; successful `Validate master` on the exact replacement merge SHA; no open PR using the branch as head or base; protected/retained branch exclusions; exact current branch-tip SHA; serialized runs. The schedule re-evaluates only the finite allowlist; it does not scan arbitrary historical branches.
- **Authorization:** merging PR #84 approved only those exact branch names, SHAs and rationales. No direct/manual ref deletion was used.

PR #58's `docs/roadmap-2026-12-19` branch is intentionally retained by the prior owner-authored decision and is not allowlisted. The historical 18 merged-to-master source branches lacking successful exact-SHA validation, the three POC-target branches and unmatched standalone references were preserved at the inventory checkpoint. Age or naming alone is never sufficient reason to delete.

## Adoption and maintenance

The merged-branch cleanup workflow and its open-PR reference protection are integrated into `master` by PRs #82, #83 and #89; PR #90 removed its schedule and historical backfill. The separate reviewed-abandoned cleanup workflow remains an independent allowlist-based process and is not the historical backfill path removed by PR #90. Update this document and the workflows together through pull requests whenever the required validation workflow, default branch, retained-branch policy, permissions or safety checks change.
