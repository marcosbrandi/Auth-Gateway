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

The 2026-12-29 branch inventory is a snapshot taken before this cleanup-workflow remediation. It found 19 source branches from merged PRs targeting `master` still present; none had a successful `Validate master` run for its exact merge SHA in the queried history (PR #27's matching run was cancelled). These branches remain ineligible even with the scheduled backfill because the required validation evidence does not exist. The two source branches merged into `poc/openiddict-dotnet11` are outside this master-only workflow.

Closed-unmerged PR branches and standalone references are not part of automatic post-merge cleanup. They require separate assessment and owner authorization; age or naming alone is never sufficient reason to delete.

## Adoption and maintenance

This workflow implements the shared v1.5.0 lifecycle sequence: exact post-merge validation first, then merged-PR/source-ref verification, protected/retained-branch exclusions, deletion of only the verified source ref, and traceable evidence. Update this document and the workflow together through a pull request whenever the required validation workflow, default branch, retained-branch policy or permissions change.
