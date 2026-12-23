# Shared Governance Adoption

**Status:** Proposed upgrade to v1.3.0; effective only after merge and required post-merge validation.  
**Proposed adoption date:** 2026-12-23  
**Governance repository:** https://github.com/marcosbrandi/Repo-Governance  
**Published release alias:** `v1.3.0`  
**Authoritative governance commit:** `6658389af2e8bab1068c8750d64e3de2bc73277e`

## Applicable shared documents

All references below are pinned to the exact adopted governance commit:

- [Repository adoption policy](https://github.com/marcosbrandi/Repo-Governance/blob/6658389af2e8bab1068c8750d64e3de2bc73277e/docs/adoption/REPOSITORY-ADOPTION.md)
- [Shared roadmap-maintenance process](https://github.com/marcosbrandi/Repo-Governance/blob/6658389af2e8bab1068c8750d64e3de2bc73277e/docs/governance/ROADMAP-MAINTENANCE.md)
- [Branch lifecycle](https://github.com/marcosbrandi/Repo-Governance/blob/6658389af2e8bab1068c8750d64e3de2bc73277e/docs/governance/BRANCH-LIFECYCLE.md)
- [Normative process verification](https://github.com/marcosbrandi/Repo-Governance/blob/6658389af2e8bab1068c8750d64e3de2bc73277e/docs/governance/PROCESS-VERIFICATION.md)
- [Versioning and publication policy](https://github.com/marcosbrandi/Repo-Governance/blob/6658389af2e8bab1068c8750d64e3de2bc73277e/docs/governance/VERSIONING.md)

- [Roadmap-to-codebase reconciliation](https://github.com/marcosbrandi/Repo-Governance/blob/6658389af2e8bab1068c8750d64e3de2bc73277e/docs/governance/ROADMAP-CODEBASE-RECONCILIATION.md)
- [Project documentation standard](https://github.com/marcosbrandi/Repo-Governance/blob/6658389af2e8bab1068c8750d64e3de2bc73277e/docs/governance/PROJECT-DOCUMENTATION-STANDARD.md)
- [Documentation synchronization](https://github.com/marcosbrandi/Repo-Governance/blob/6658389af2e8bab1068c8750d64e3de2bc73277e/docs/governance/DOCUMENTATION-SYNC.md)
- [Documentation validation](https://github.com/marcosbrandi/Repo-Governance/blob/6658389af2e8bab1068c8750d64e3de2bc73277e/docs/governance/DOCUMENTATION-VALIDATION.md)

## Project-owned artifact mapping

- **README summary:** `README.md`
- **Detailed roadmap:** `docs/project-roadmap.md (proposed by open PR #58)`
- **Tracking issue:** the tracking issue defined by the roadmap PR

PR #58 is open against master. This adoption reference does not retarget, modify, or supersede it.

## Adoption boundaries

This proposed upgrade adopts the roadmap-maintenance, publication, branch lifecycle and normative process verification processes described by the pinned documents. The new baseline becomes effective only after this PR is merged and required post-merge validation succeeds. This repository retains ownership of its product scope, architecture, technical standards, priorities, estimates, acceptance criteria, issues, release decisions and delivery history.

The shared process requires the project to keep its own detailed roadmap, concise README summary and tracking issue synchronized; distinguish proposed, in-progress, integrated and validated work; and record exact branch/SHA, PR, exact-SHA CI and validation evidence for completed activities.

No other repository is made a dependency or authority by this adoption. Local naming and workflow details may differ as long as the shared minimum evidence and state distinctions are preserved.

## Documentation mapping

The shared documentation standard applies to project history and decision records as well as the roadmap and README. Preserve project-owned content and use the existing canonical locations; reconcile any gaps through project-owned follow-up work. This proposal does not claim implementation or validation of those requirements.

## Previous adoption validation evidence

The evidence below applies to the v1.0.0 adoption, not to this proposed upgrade.

- Adoption PR: #70 (squash-merged)
- Merge commit: `47839fb13df924b33650e209ab91058fa300e888`
- Post-merge CI: successful on the exact merge commit SHA

## Deviations

No intentional deviation from the shared process is recorded by this reference. Project-specific mappings and branch ownership above are not deviations; they preserve this repository's existing structure.
