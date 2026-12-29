# Auth-Gateway Local Branch Cleanup

This document records the repository's current implementation of the shared [Repo-Governance Branch Lifecycle](https://github.com/marcosbrandi/Repo-Governance/blob/v1.5.0/docs/governance/BRANCH-LIFECYCLE.md). It is a local configuration record and does not replace the normative lifecycle requirements.

## Current workflow

- **Workflow:** `.github/workflows/cleanup-merged-branches.yml`
- **Name:** `Cleanup merged source branches`
- **Required validation:** `Validate master`
- **Current automatic trigger:** `workflow_run` after `Validate master` completes for `master`.
- **Current manual trigger:** `workflow_dispatch` without inputs.
- **Current branch scope:** closed PRs merged into `master`, with the source repository matching this repository.
- **Current exclusions:** `master` and `integration/consolidated`.
- **Current evidence:** the workflow requires a successful `Validate master` run for the exact PR merge SHA, and verifies that the source branch tip still equals the PR head SHA recorded at merge.

## Conformance gaps found — 2026-12-29

The current workflow is only a partial implementation of the v1.5.0 local cleanup configuration and shared Branch Lifecycle:

1. **Manual dispatch cannot select validation evidence.** The workflow has no `validation_run_id` input. On `workflow_dispatch`, `MERGE_SHA` is empty; the script skips every branch because no merge SHA is supplied. A manual dispatch is therefore a no-op, not a controlled retroactive cleanup path.
2. **No scheduled backfill exists.** The workflow does not periodically inspect recent successful `Validate master` runs. It therefore cannot automatically process eligible historical merges whose validation completed before the cleanup workflow was installed.
3. **Protected-branch state is not explicitly checked.** The script excludes two configured names but does not query GitHub's branch-protection state before attempting deletion. The shared lifecycle requires protected and retained branches to be positively excluded.
4. **The local adoption record was missing.** This document establishes the current trigger, evidence, exclusions and gaps so future changes can be reviewed against the shared baseline.

## Required remediation

A separate workflow change must:

- Accept a `validation_run_id` for controlled manual backfill and independently verify that the referenced run belongs to this repository, is the required `Validate master` workflow, completed successfully, was triggered by a push to `master`, and validated its exact full SHA.
- Add a scheduled backfill over a bounded set of recent successful `Validate master` runs on `master`, applying the same checks to each run.
- Query and skip protected source branches and retain configured long-lived branches.
- Preserve all existing guards: merged PR only, base `master`, same-repository source, exact merge-SHA validation, unchanged source head, and no deletion of the default/target branch.
- Record the validation run, merge SHA, PR, source ref and deletion/skip outcome.

Until that remediation is merged and validated, do not use manual dispatch as a cleanup mechanism. Do not manually delete branches to compensate for this gap. Branches that fail any lifecycle condition remain preserved.

## Verified current state

The 2026-12-29 inventory found 19 source branches from merged PRs targeting `master` still present. None had a successful `Validate master` run for its exact merge SHA in the queried workflow history (PR #27's matching run was cancelled). Those branches are not eligible for deletion under the exact-SHA rule, independent of the missing backfill feature. Two other merged source branches target `poc/openiddict-dotnet11` and are outside this master-only workflow.
