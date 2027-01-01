# Current-State Synchronization Process — Auth-Gateway Instance

**Status:** Local Auth-Gateway instance, implemented independently of when the
ecosystem standard becomes available in Repo-Governance. Repo-Governance
Decision 0008 is still a proposal in PR #33 and is **not** adopted by this
document. The adopted governance baseline remains Repo-Governance v1.5.0 at
`40defd73fb4fbb11e5aa0f53969fd5989dab745b`. When the ecosystem standard is
published, reconcile this instance through an Auth-Gateway adoption pull
request; do not silently treat the proposal as adopted.

This process is not a product feature. Its purpose is to guarantee that owner
decisions, roadmap, project memory, documentation, code, tests and the live
GitHub inventory cannot silently diverge.

## Sources of truth

| Concern | Source of truth |
|---|---|
| Decision content | ADRs and architecture contracts |
| Synchronization index | `docs/state/project-state.json` |
| Current-state entry point | `docs/project-status.md`, linked first from README |
| Criterion status | Canonical register, evidenced by integrated code/tests/documents |
| Percentages | Derived from canonical criteria; never typed by hand |
| Volatile branches/PRs/issues | Live GitHub, reported by drift; documents carry only a dated observation |
| Historical audits/inventories | Sealed snapshots pointing to project status |

The canonical register records decisions and their disposition, the approved
190 atomic criteria with status/evidence/gap, constraints, parked items with
gates, reserved contradictions and classification of every Markdown document.
It is an index, not a copy of ADR/contract text.

## Rendered surfaces

`scripts/render-project-state.py` renders marked blocks in README, project
status, roadmap, the current section at the top of `PROJECT_MEMORY.md`,
architecture overview and the documentation index. Rendered blocks must not be
edited manually. The guard recomputes them from the register and fails on any
divergence.

The documented baseline is a dated snapshot, not the current `master` tip. It
must resolve to a real ancestor of `HEAD`; in a pull request it must equal the
base `master` tip, so a stale baseline fails CI and is refreshed in the same
pull request. Recovery always fetches the live SHA separately.

Volatile inventory changes without a commit. It may appear in versioned
documents only as a dated observation that must be re-checked live. The drift
workflow reports the live inventory and never deletes, closes or edits
repository files.

## Decision and criterion rules

- Every durable owner decision has exactly one recorded disposition:
  criterion, constraint, parked item with gate, contradiction or explicit
  exclusion.
- A forgotten decision becomes an atomic criterion. It is never omitted
  because the roadmap lacked a row.
- Approved but undecided scope counts as a Pending decision criterion;
  exploratory work stays outside the denominator.
- Completed requires the full decided condition integrated in `master` with
  resolvable evidence. An open PR, design document, test-file presence or CI
  on another SHA is not completion.
- Partial requires a demonstrable integrated part and a named gap.
- A Completed criterion that diverges from the decision is downgraded to
  Partial with the divergence named, or rewritten only through an owner
  decision.
- Denominator changes require explicit owner approval recorded in
  `Sync-Impact`.
- Reserved contradictions remain reserved. Synchronization never decides
  them by inference.

## Pull-request impact

Every pull request body contains a structured block:

```text
Sync-Impact:
  criteria: [P1-09]
  decisions: [DEC-001]
  documents: [docs/architecture/example.md]
  status-change: P1-09 Partial -> Completed
  evidence: [tests/AuthGateway.Issuer.Tests/TokenFlowTests.cs::Example]
  owner-approval: required only for denominator changes
```

Or, only with a concrete reason:

```text
Sync-Impact: none
Reason: why no criterion, decision, document or status is affected
```

CI compares the declaration with the diff and with the canonical register at
the base:

- code/configuration changes require affected criteria, or a reason why
  status/evidence did not change;
- decision/contract/governance changes require affected decisions;
- new Markdown documents must be classified and listed;
- status promotion requires integrated code/test change and evidence, or a
  closeout reconciliation whose evidence was already integrated in the exact
  base commit, declared as `integrated-at:<base-sha>` in `Sync-Impact`
  evidence with every evidence path resolving at that base;
- denominator changes require owner approval;
- dependency lockfile-only changes are the sole automatic no-impact case and
  still enter full validation and drift.

## CI and merge gates

- `consistency` runs on pull requests to any base, pushes to `master`,
  manual dispatch and the weekly drift schedule.
- `validate` classification is fail-closed: unknown paths receive full
  validation; documentation-only scope is an explicit allowlist. Samples,
  scripts, workflows, configuration, Docker files, migrations and lockfiles
  are never silently classified as documentation-only.
- Negative tests mutate percentages, decisions, evidence, gaps, document
  classification, historical seals, baseline and memory, and require the
  guard to fail.
- Required checks and ruleset settings are verified live before claiming a
  merge guarantee. A workflow job that exists but is not required does not
  block merge.
- Full review before ready/merge remains mandatory. CI does not replace
  semantic review or an owner decision.

## Drift and issue #57

The weekly/manual drift workflow lists live branches, open PRs and issues,
stacked bases, branches without an open PR head and PRs missing
`Sync-Impact`. It checks that issue #57's body matches the canonical register
digest and publishes one deduplicated drift comment on issue #57. It is
non-destructive.

Issue #57's body is derived with:

```bash
python3 scripts/drift-report.py --render-issue-body
```

## Historical snapshots

Closed audit, inventory and history documents carry the
`sealed-closed-snapshot` seal and point to `docs/project-status.md`. Their
counts, baselines and inventories are evidence of their date, never current
state. `PROJECT_MEMORY.md` keeps the current section first and all older
handoffs behind the historical-status marker.
