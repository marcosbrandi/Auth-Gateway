# Auth-Gateway — Detailed Project Roadmap

**Last reconciled:** 2026-12-31
**Current-state entry point:** [Project Status](project-status.md)
**Authoritative branch:** `master` (protected)
**Dated synchronization snapshot (2026-12-31):** baseline `5954ac301ca8dc626bce34f3f0b9f161d98a1249` (PR #120); inventory: 41 remote branches, 28 open PRs, 12 branches without an open PR. This is a dated snapshot, not a claim that the baseline is the current `master` head; verify live refs before relying on it.
**Code-bearing validation:** `61ea5f14af2a70511f75a8a32e5eeb463b6b862e`, run #912, 120/120 tests and Issuer Docker build
**Tracking issue:** [#57](https://github.com/marcosbrandi/Auth-Gateway/issues/57)
**Governance:** Repo-Governance v1.5.0, exact commit `40defd73fb4fbb11e5aa0f53969fd5989dab745b`

## Measurement

The owner approved a 190-criterion atomic denominator across P0–P7 on 2026-12-31; no phase is excluded. Every owner decision was mapped in the [decision crosswalk](audits/2026-12-31-decision-crosswalk.md), criteria are defined in the [atomic denominator](audits/2026-12-31-atomic-denominator-proposal.md), and each status is evidenced in the [status and evidence review](audits/2026-12-31-status-and-evidence-review.md). Progress method: Completed = 1 point, Partial = 0.5 point, Pending = 0; parked/deferred items with explicit gates are outside the denominator. Overall progress is 87.5/190 = **46.1%**. Percentages measure evidenced criterion completion only, not security assurance or production readiness.

| Phase | Completed | Partial | Pending | Total | Progress |
|---|---:|---:|---:|---:|---:|
| P0 — Governance and architecture | 7 | 5 | 1 | 13 | 73.1% |
| P1 — Issuer OIDC and central session | 17 | 19 | 1 | 37 | 71.6% |
| P2 — Identity Providers and central identities | 5 | 14 | 10 | 29 | 41.4% |
| P3 — Credentialing, registration and administration | 12 | 22 | 13 | 47 | 48.9% |
| P4 — Consumer BFF | 12 | 5 | 3 | 20 | 72.5% |
| P5 — Security, resilience and operations | 0 | 4 | 16 | 20 | 10.0% |
| P6 — Other Providers | 0 | 0 | 13 | 13 | 0.0% |
| P7 — Release and adoption | 0 | 0 | 11 | 11 | 0.0% |
| **Total** | **53** | **69** | **68** | **190** | **46.1%** |

## Current queue

1. Resolve reserved owner contradictions one at a time: MudBlazor scope versus server-side issuer UI/framework-neutral login component; secret-rotation overlap versus immediate replacement; SEC-12 retention versus 365-day wording; duplicate ADR-006 numbering; additional parked items/gates.
2. Give every open PR and unmatched branch an individual disposition with full review and fresh exact-head CI before ready/merge/closure. Open/Draft work is not delivered.
3. Close Partial criteria in dependency order, beginning with account activation after quarantine, central identity lifecycle, registration/invites/access policy, Client Manager/block, provider lifecycle and issuer Back-Channel Logout delivery.
4. Complete independent protocol/security review and operational/security gates (P5).
5. Define and implement Other Providers (P6) only after its design decisions; freeze/publish/adopt BFF artifacts and release gates (P7) remain separate authorizations.

## Boundaries

- ADR-005 hosting remains Proposed until the joint final phase; no deploy, production migration, package publication or consumer cutover is claimed.
- Consumer repositories own local profile, roles, permissions, BFF instance/session store and adoption validation; central identity is keyed by validated `(iss, sub)`, never email.
- Historical 108- and 120-criterion inventories, dated branch counts and pre-Step-E percentage omissions are sealed superseded snapshots. They remain in Git history and labelled audit documents, not current state.
- The synchronization freeze on new roadmap features remains until the owner lifts it after Step E review.
