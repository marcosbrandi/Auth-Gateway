# Auth-Gateway — Project Status

<!-- project-state:begin summary -->
**Audit:** closed. **Current priority:** Current-state synchronization closeout and reserved contradictions.
**Next step:** Owner review and merge decision for the baseline-closeout pull request; then reserved contradictions one at a time. No feature work is authorized by this state.
**Progress:** 88.5/190 = **46.6%** (55 Completed / 67 Partial / 68 Pending; Completed = 1, Partial = 0.5, Pending = 0).
**Canonical register:** `docs/state/project-state.json`. **Single current-state entry point:** `docs/project-status.md`.
<!-- project-state:end summary -->

<!-- project-state:begin snapshot -->
**Snapshot date:** 2026-12-31.
**Documented baseline:** `master` at `a02ffa621668f5f80c019f1acd05e5a7b891ee43`.
Baseline semantics: dated snapshot baseline, not the current master tip; never treat this baseline as the current tip.
The documented baseline must be a real ancestor of `HEAD`; in a pull request it must equal the base `master` tip.
<!-- project-state:end snapshot -->

**Authoritative branch:** `master` (protected).
**Code-bearing validation:** `61ea5f14af2a70511f75a8a32e5eeb463b6b862e`, run 52877995301, PostgreSQL 17, 120/120 tests and Issuer Docker build.
**Governance:** Repo-Governance v1.5.0, exact commit `40defd73fb4fbb11e5aa0f53969fd5989dab745b`. Decision 0008 remains a Repo-Governance proposal and is not adopted here.
**Tracker:** [Issue #57](https://github.com/marcosbrandi/Auth-Gateway/issues/57), derived from the canonical register; live inventory is reported by drift.

## Progress

<!-- project-state:begin progress -->
| Phase | Completed | Partial | Pending | Total | Progress |
|---|---:|---:|---:|---:|---:|
| P0 — Governance and architecture | 9 | 3 | 1 | 13 | 80.8% |
| P1 — Issuer OIDC and central session | 17 | 19 | 1 | 37 | 71.6% |
| P2 — Identity Providers and central identities | 5 | 14 | 10 | 29 | 41.4% |
| P3 — Credentialing, registration and administration | 12 | 22 | 13 | 47 | 48.9% |
| P4 — Consumer BFF | 12 | 5 | 3 | 20 | 72.5% |
| P5 — Security, resilience and operations | 0 | 4 | 16 | 20 | 10.0% |
| P6 — Other Providers | 0 | 0 | 13 | 13 | 0.0% |
| P7 — Release and adoption | 0 | 0 | 11 | 11 | 0.0% |
| **Total** | **55** | **67** | **68** | **190** | **46.6%** |
<!-- project-state:end progress -->

Definitions, statuses, evidence, decisions, parked items, contradictions and document classification are canonical in [`docs/state/project-state.json`](state/project-state.json). The 2026-12-31 crosswalk, denominator and evidence review are sealed historical snapshots.

## Integrated implementation

.NET 11/OpenIddict issuer with discovery/JWKS, Authorization Code + PKCE, token/UserInfo, generic upstream OIDC provider federation, central accounts/sessions/refresh families, client/provider administration, PostgreSQL persistence, and `AuthGateway.Bff` with EF Core durable session adapter, refresh coordination, CSRF and consumer-side Back-Channel Logout reception. Implementation does not imply production readiness.

## Volatile inventory

<!-- project-state:begin inventory -->
**Volatile inventory — dated observation (2026-12-31 after PR #122 merge, required-check enforcement and drift run 53072951184):** 41 remote branches, 24 open pull requests, 16 branches without an open pull request; open issues #57, #43.
Volatile inventory semantics: dated observation, not current state; re-check live.
<!-- project-state:end inventory -->

## Open gates and reserved contradictions

<!-- project-state:begin reserved -->
Reserved owner contradictions — not decided by synchronization:
- CONTRA-01: MudBlazor scope versus server-side issuer UI and framework-neutral login component.
- CONTRA-02: Secret-rotation short overlap decided versus immediate replacement integrated.
- CONTRA-03: SEC-12 retention two years/one year versus older 365-day wording.
- CONTRA-04: Duplicate ADR-006 numbering.
- CONTRA-05: Approval of additional parked items and gates.
- CONTRA-06: ADR-004 Application boundary versus endpoint handlers owning validation, authorization, EF access and audit.
<!-- project-state:end reserved -->

- Account activation after quarantine, central link/unlink/recovery, invites/access policy/emergency switch, Client Manager/block, provider lifecycle/wizard, issuer BCL delivery, independent security review, operations, Other Providers, BFF freeze/publication/adoption and release remain Partial/Pending as evidenced in the canonical register.
- ADR-005 remains Proposed; no production deploy/migration/package publication/cutover is claimed.
- No new roadmap feature starts until the owner lifts the synchronization freeze.

## Synchronization process

<!-- project-state:begin process -->
Synchronization process: `docs/governance/current-state-synchronization.md`.
Every pull request declares a structured `Sync-Impact` block; code, decision, document and status changes fail closed when their synchronization impact is missing.
Percentages and current-state tables are rendered from `docs/state/project-state.json`; do not edit rendered blocks by hand.
<!-- project-state:end process -->

## Historical snapshots

Pre-Step-E 108/120-criterion counts, dated inventories and percentage-omission statements are sealed superseded snapshots in labelled audit/history documents and Git history.
