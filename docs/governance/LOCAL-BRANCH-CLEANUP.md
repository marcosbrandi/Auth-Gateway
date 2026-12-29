# Auth-Gateway Local Branch Cleanup

This document records the repository's local implementation of the shared [Repo-Governance Branch Lifecycle](https://github.com/marcosbrandi/Repo-Governance/blob/40defd73fb4fbb11e5aa0f53969fd5989dab745b/docs/governance/BRANCH-LIFECYCLE.md). It is a repository-specific configuration record and does not replace the shared normative requirements.

## Workflow

- **Workflow:** `.github/workflows/cleanup-merged-branches.yml`
- **Name:** `Cleanup merged source branches`
- **Required validation:** `Validate master` from `.github/workflows/validate-master.yml`
- **Automatic triggers:** successful `workflow_run` after `Validate master` on `master`, plus an hourly scheduled backfill.
- **Controlled manual trigger:** `workflow_dispatch` requires `validation_run_id`; the workflow fetches and independently verifies the referenced run before processing it.
- **Backfill scope:** the schedule inspects up to the 100 most recent successful `push` runs of `Validate master` on the default branch.
- **Implementation:** `actions/github-script@v7`; the workflow resolves and verifies the exact validation workflow ID/path and confirms `master` is the repository default branch.
- **PR association:** the validated commit is resolved to associated PRs; deletion proceeds only when exactly one merged same-repository PR matches the exact merge SHA and targets the default branch.
- **Evidence location:** GitHub Actions run logs identify the validation run, exact merge SHA, merged PR, source branch and deletion/skip outcome.

## Eligibility and safety checks

The workflow requires all of the following before deleting a source branch:

- The validation run belongs to this repository and is the configured `Validate master` workflow.
- The validation run completed successfully, was triggered by a `push` to the default branch and tested the exact full merge SHA.
- The associated PR is confirmed merged into the default branch and its head repository is this repository.
- The PR merge SHA equals the validated SHA, with exactly one matching merged PR.
- The source branch is not the default branch or a configured long-lived branch (`main`, `develop`, `development`, `production`, `staging`, `integration/consolidated`, `release/*`, `support/*`, `maintenance/*`).
- GitHub reports the source branch as unprotected; unknown protection state preserves the branch.
- The source branch still exists and its current tip equals the PR head SHA recorded at merge.

A concurrency group serializes cleanup runs. The workflow does not force-push, rewrite history or modify the target branch. If any condition cannot be established, the branch is preserved and the reason is logged.

## Permissions

The workflow uses only:

- `actions: read` — inspect and verify validation runs.
- `pull-requests: read` — identify merged PRs and source refs.
- `contents: write` — delete only the verified source branch.

## Current inventory and cleanup evidence — 2026-12-29

The post-PR #84 live inventory contains 51 remote refs: 1 default branch, 23 open-PR source branches, 18 source branches from merged PRs targeting `master` without exact-SHA validation, 3 source branches from merged PRs targeting `poc/openiddict-dotnet11`, 1 closed-unmerged PR #58 branch and 5 unmatched POC/standalone-test refs. The current live list and cleanup evidence are in [Remote Branch Inventory — 2026-12-29](../branch-inventory-2026-12-29.md).

- PR [#82](https://github.com/marcosbrandi/Auth-Gateway/pull/82) merged at `be9626e67257ea0f0e05c5e67c3816e836c5f590` from PR head `e97f2dab32d420b1070e2cff48944fcb444079d7`.
- Exact post-merge validation [Validate master #52529624869](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52529624869) succeeded on the exact merge SHA.
- Automated cleanup [#52529760029](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52529760029) succeeded; `docs/reconcile-pr81-master-2026-12-29` is absent.
- PR #83 merged at `00f3dfc9de9dd9d16ff81c7915a1270b32326ce1`; exact post-merge validation [#52533034742](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52533034742) and automated cleanup [#52533160549](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52533160549) succeeded. Its source branch `docs/record-pr82-post-merge-validation-2026-12-29` is absent.
- No manual branch deletion was performed.
- The 18 other merged-to-master source branches remain preserved: PR #27's matching exact-SHA validation was cancelled and the other 17 have no matching successful validation run. The three POC-target branches are outside this master-only workflow.

## Reviewed abandoned-branch cleanup (separate from merged-branch lifecycle)

- **Proposed workflow:** `.github/workflows/cleanup-reviewed-branches.yml`.
- **Exact-ref allowlist:** `.github/branch-cleanup-candidates.json`.
- **Proposed in:** [PR #84](https://github.com/marcosbrandi/Auth-Gateway/pull/84); not integrated.
- **Candidates:** PR #31's closed/superseded test branch (replacement PR #32, exact merge validation #49694803944); PR #64's closed/duplicate implementation branch (replacement PR #63, exact merge validation #52196594283); and the pre-rebase backup branch for PR #63 (same validated replacement).
- **Safeguards:** owner-only manual dispatch; versioned allowlist read from `master`; source PR closed-unmerged verification when applicable; replacement PR merged into `master`; successful `Validate master` on the exact replacement merge SHA; no open PR using the branch; protected/retained branch exclusions; exact current branch-tip SHA; serialized runs.
- **Authorization:** merging the allowlist PR approves only those exact branch names, SHAs and rationales. No direct/manual ref deletion is used.

PR #58's `docs/roadmap-2026-12-19` branch is intentionally retained by the prior owner-authored decision and is not allowlisted. The 18 merged-to-master source branches lacking successful exact-SHA validation, the three POC-target branches and the remaining standalone references are preserved. Age or naming alone is never sufficient reason to delete.

## Adoption and maintenance

The merged-branch cleanup configuration is integrated into `master` by PR #82 and its post-merge operation was confirmed again by PR #83. The separate reviewed-abandoned cleanup workflow is only proposed in PR #84; do not claim it is active or that its candidates have been deleted until the PR is merged, exact-SHA validation succeeds and the workflow confirms deletion. Update this document and the workflows together through pull requests whenever the required validation workflow, default branch, retained-branch policy or permissions change.
