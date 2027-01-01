# Denominator and synchronization rules

> **sealed-closed-snapshot** — historical snapshot, superseded for current state by [Project Status](../project-status.md). Do not use counts, baselines, inventories or status claims below as current state.

**Status:** Owner-authorized clean-rebuild rule for the Auth-Gateway audit/inventory synchronization (2026-12-31).  
**Scope:** Documentation and measurement rules only. This document does not implement a feature, close or supersede any pull request, change a criterion status, or publish a percentage.

## Synchronization freeze

Until the owner decisions, roadmap, documentation, code, project memory and tracking issue are synchronized:

- no new roadmap feature activity starts;
- work stays within inventory, crosswalk, decomposition, evidence review, proposals and synchronization records;
- a code correction enters only when it is separately authorized to evidence or repair a divergence found by the audit;
- every pull request receives a full review before it is marked ready or merged;
- merging, closing a pull request, deleting a branch, live cleanup, package publication, deployment and production migration remain separate explicit decisions.

Open or Draft pull requests are proposed work, not integrated delivery. In particular, PRs #110, #114 and #115 remain open as evidence until a reviewed clean replacement is authorized; this rule does not close them.

## Atomic criterion

An atomic criterion is one separately verifiable result. It must state the decided condition in testable terms, not merely that something is "implemented", "current" or "configured".

- Split a compound statement when its parts can pass or fail independently.
- Do not split one result merely to inflate the denominator.
- Assign each criterion to exactly one phase: the most specific phase that owns the result.
- Count a transversal result once, under its most specific criterion. Other phases may reference it without receiving another point.
- Implementation and its proof are normally one criterion; a separate test criterion is justified only when the test coverage itself is the decided, separately verifiable result.
- A forgotten owner decision becomes a criterion. It is never silently omitted because the roadmap lacked a row for it.
- A constraint that cannot earn a point is recorded as a constraint or gate, not disguised as a completed criterion.

## Status and evidence

- **Completed:** the full decided condition is integrated into `master` and validated by evidence tied to the exact integrated state. A design document, open PR, test-file presence or check on another commit is not completion.
- **Partial:** a demonstrable part of the decided condition is integrated, and the missing part is named. Work existing only on an open branch is not Partial.
- **Pending:** no demonstrable integrated part satisfies the criterion, or the criterion is a future condition that cannot yet be demonstrated.
- A Completed criterion that diverges from the owner decision is downgraded or rewritten; the divergence is recorded rather than absorbed into the wording.
- Evidence names the integrated code/document and, where applicable, the named test and exact validation run. CI evidence applies only to the exact SHA tested.
- Defined, Adopted, Implemented, Executable, Validated and Completed remain distinct states.

## Denominator and percentages

The denominator is closed only after:

1. every owner decision has been crosswalked to a criterion, constraint, gate or explicit parked/deferred record;
2. compound criteria have been decomposed and duplicates merged;
3. every phase is represented, with no phase excluded to improve the result;
4. Completed and Partial statuses have been evidence-reviewed against integrated code and tests; and
5. roadmap, README, project status, project memory, contracts and the tracking issue agree, with historical snapshots clearly superseded.

No phase or overall percentage is published before that denominator is closed and evidenced. When percentages are eventually published, numerator, denominator and the equal-weight calculation must be reproducible. A percentage is not a code-completion, security-assurance or production-readiness metric.

Existing criterion counts in older documents are provisional historical classifications until the clean crosswalk replaces them. They must not be combined with counts from an open stack to manufacture a denominator.

## Proposed, parked and deferred register

Proposed, parked or deferred work is outside the active denominator only when it is explicitly registered here or in the successor register produced by the crosswalk, with its gate named. Silence, absence from the roadmap or an old status label is not exclusion.

| Item | Registered state | Gate to enter the active denominator |
|---|---|---|
| ADR-005 HML/PRD hosting and deployment | Proposed | Joint final-phase owner decision across the coupled projects; the reference topology is non-binding |
| LOGIN-05 consumer SDK / redirect helper | Deferred | Protocol integration stable and a separate owner decision to build it |
| CLI-12 Client Manager domain verification | Deferred | Initial release exists and the owner decides to consider delegated domain verification |
| TOK-12 machine-to-machine / service flow | Deferred | Separate service-principal, credential, audience, scope and audit contract approved by the owner |
| Fine-grained SPA conditions beyond credentialing and admin block | Proposed | Owner decision on token storage, refresh persistence, scopes and topology |
| BFF package freeze and publication | Gated | Public API freeze decision, then a separate publication decision |
| Production migration, deployment and consumer cutover | Gated | Separate evidence and explicit owner approval for each action |
| Unreleased Repo-Governance changes after v1.5.0 | Not adopted | Published release plus an explicit Auth-Gateway adoption pull request |

This register is the starting record for the clean rebuild, not proof that the crosswalk is complete. The crosswalk must add every other Proposed, parked, deferred, cancelled or gated item it finds, or convert it into an active criterion.

## Prior decisions preserved by this rule

- Repository artifacts remain in English.
- Work uses a focused branch and pull request; nothing is committed directly to `master`.
- Repo-Governance v1.5.0 at exact commit `40defd73fb4fbb11e5aa0f53969fd5989dab745b` remains the adopted baseline.
- The two ADR-006 records remain distinct and unrenumbered pending an owner decision.
- Criterion ID P4-13 remains intentionally unused; package publication is tracked under P7-02 after the P4-12 freeze gate. IDs are not renumbered to hide history.
- PR #68's proposed N+1 rule is not integrated into `master`; it must not be treated as an adopted criterion until its own disposition is decided.
- ADR-007 is DEV-only and ADR-008 does not require an SSE endpoint where no live-update feature exists.

## Contradictions to resolve in the crosswalk

The full read of `PROJECT_MEMORY.md` found duplicated snapshots and dated statements that cannot all describe the current state. The clean rebuild must supersede them explicitly instead of copying them forward:

- the file contains two copies of the persistent-memory heading and repeated handoffs with different master SHAs, inventories and criterion totals;
- P0-07 appears as Pending, Partial and Completed in different snapshots;
- criterion totals vary across snapshots, so none is a closed denominator;
- older snapshots say current-master full-suite validation was unverified or P1-17 was Pending, while later snapshots record exact-SHA validation;
- retention wording records a 365-day security-audit purge, while the decided SEC-12 policy is two years for security/administration audit and one year for access logs; the crosswalk must record the decided retention and the unimplemented purge separately;
- branch and pull-request inventories in the memory are dated snapshots, not live state.

This document records those contradictions without resolving criterion statuses. Resolution belongs to the decision crosswalk, decomposition, evidence review and documentary synchronization steps that follow.
