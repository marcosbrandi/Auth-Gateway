# Auth-Gateway Local Branch Cleanup

This document records the repository's local implementation of the shared [Repo-Governance Branch Lifecycle](https://github.com/marcosbrandi/Repo-Governance/blob/v1.5.0/docs/governance/BRANCH-LIFECYCLE.md). It is a repository-specific configuration record and does not replace the shared normative requirements.

## Workflow

- **Workflow:** `.github/workflows/cleanup-merged-branches.yml`
- **Name:** `Cleanup merged source branches`
- **Required validation:** `Validate master`
- **Automatic triggers:** successful `workflow_run` after `Validate master` on `master`, plus an hourly scheduled backfill.
- **Controlled manual trigger:** `workflow_dispatch` with required `validation_run_id`; the workflow fetches and validates the referenced run before processing it.
- **Backfill scope:** the schedule inspects up to the 100 most recent successful `push` runs of `Validate master` on the default branch.
- **Implementation:** `actions/github-script@v7`; the workflow resolves and verifies the exact `Validate master` workflow ID/path before processing any run.
- **PR association:** the validated commit is resolved to associated PRs; deletion proceeds only when exactly one merged same-repository PR matches that exact merge SHA and targets the default branch.
- **Evidence location:** GitHub Actions run logs identify the validation run, exact merge SHA, merged PR, source branch and deletion/skip outcome.

## Eligibility and safety checks

The workflow requires all of the following before deleting a source branch:

- The validation run belongs to this repository and is the `Validate master` workflow.
- The validation run completed successfully, was triggered by a `push` to the default branch, and tested the exact full merge SHA.
- The associated PR is closed as merged into the default branch, and its head repository is this repository.
- The PR's merge SHA equals the validated SHA.
- The source branch is not the default branch or a configured long-lived branch (`main`, `develop`, `development`, `production`, `staging`, `integration/consolidated`, `release/*`, `support/*`, `maintenance/*`).
- GitHub reports the source branch as unprotected; if protection state cannot be read or is unknown, the workflow preserves the branch.
- The source branch still exists and its current tip equals the PR head SHA recorded at merge.

A concurrency group serializes cleanup runs. The workflow does not force-push, rewrite history or modify the target branch. If any condition cannot be established, the branch is preserved and the reason is logged.

## Permissions

The workflow uses only:

- `actions: read` — inspect and verify validation runs.
- `pull-requests: read` — identify merged PRs and source refs.
- `contents: write` — delete only the verified source branch.

## Inventory boundary and known historical branches

The 2026-12-29 live inventory found 55 remote refs: 1 default branch, 24 open-PR source branches, 18 source branches from merged PRs targeting `master`, 3 source branches from merged PRs targeting `poc/openiddict-dotnet11`, 3 closed-unmerged PR branches and 6 refs without a matching source PR. Of the 18 remaining merged-to-master source branches, PR #27's exact-SHA validation run was cancelled and the other 17 have no matching successful `Validate master` run. None is eligible for cleanup on the evidence inspected. The three POC-target branches are outside this master-only workflow. See [Remote Branch Inventory — 2026-12-29](../branch-inventory-2026-12-29.md) for branch names, SHAs and PR mapping.

Closed-unmerged PR branches and standalone references are not part of automatic post-merge cleanup. They require separate assessment and owner authorization; age or naming alone is never sufficient reason to delete.

## Adoption and maintenance

The workflow on `master` has not yet adopted this complete configuration. PR #82 contains the proposed implementation. Its pre-audit head `b5e37c174793466e57e5211e64d0438ee1dcfc02` passed [run #52520501547](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52520501547), but subsequent audit corrections changed the PR head and require fresh exact-head validation. It remains open/unmerged. CI does not execute the destructive cleanup path. Until PR #82 is merged and its merge SHA passes post-merge validation, the master workflow retains the gaps described above. Update this document and the workflow together through a pull request whenever the required validation workflow, default branch, retained-branch policy or permissions change.
