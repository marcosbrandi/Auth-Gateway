# Auth-Gateway — Project Status

**Last reconciled:** 2026-12-31
**Single current-state entry point** for implementation, progress, inventory and gates.
**Authoritative branch:** `master` (protected).
**Dated synchronization snapshot (2026-12-31):** baseline `5954ac301ca8dc626bce34f3f0b9f161d98a1249` (PR #120); inventory: 41 remote branches, 28 open PRs, 12 branches without an open PR. This is a dated snapshot, not a claim that the baseline is the current `master` head; verify live refs before relying on it. Exact post-merge validation for PR #120, [run 53050795297](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/53050795297), succeeded on the snapshot baseline.
**Code-bearing validation:** `61ea5f14af2a70511f75a8a32e5eeb463b6b862e`, run #912, PostgreSQL 17, 120/120 tests and Issuer Docker build. Later merges through the dated snapshot were documentation/status only.
**Governance:** Repo-Governance v1.5.0, exact commit `40defd73fb4fbb11e5aa0f53969fd5989dab745b`.
**Tracker:** [Issue #57](https://github.com/marcosbrandi/Auth-Gateway/issues/57).

## Progress

Progress method: Completed = 1 point, Partial = 0.5 point, Pending = 0; parked/deferred items with explicit gates are outside the denominator. Overall progress is 87.5/190 = **46.1%**. Percentages measure evidenced criterion completion only, not security assurance or production readiness.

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

Definitions: [atomic denominator](audits/2026-12-31-atomic-denominator-proposal.md). Evidence: [status and evidence review](audits/2026-12-31-status-and-evidence-review.md). Decision coverage: [decision crosswalk](audits/2026-12-31-decision-crosswalk.md). Rules: [denominator and synchronization rules](audits/2026-12-31-denominator-and-synchronization-rules.md).

## Integrated implementation

.NET 11/OpenIddict issuer with discovery/JWKS, Authorization Code + PKCE, token/UserInfo, generic upstream OIDC provider federation, central accounts/sessions/refresh families, client/provider administration, PostgreSQL persistence, and `AuthGateway.Bff` with EF Core durable session adapter, refresh coordination, CSRF and consumer-side Back-Channel Logout reception. Implementation does not imply production readiness.

## Dated inventory snapshot

Dated snapshot checked 2026-12-31 after PR #120 merge: **41 remote branches, 28 open PRs (22 ready, 6 Draft), 2 open issues (#57, #43)**. Twenty-eight branches are open-PR heads; `master` is protected; 12 branches have no open PR and remain preserved pending individual disposition. Open PRs: #29, #30, #34–#42, #44, #45, #49–#56, #59, #68, #92, #110, #112, #114 and #115. The superseded audit stack #110/#114/#115 and duplicate #92 are not integrated delivery and await owner disposition; no closure/deletion is authorized here. See [branch inventory](branch-inventory-2026-12-29.md).

## Open gates and reserved contradictions

- Account activation after quarantine, central link/unlink/recovery, invites/access policy/emergency switch, Client Manager/block, provider lifecycle/wizard, issuer BCL delivery, independent security review, operations, Other Providers, BFF freeze/publication/adoption and release remain Partial/Pending as evidenced.
- Reserved for owner decision, not decided by synchronization: MudBlazor scope versus server-side issuer UI/framework-neutral component; secret-rotation overlap versus immediate replacement; SEC-12 retention (two years/one year) versus 365-day wording; duplicate ADR-006 numbering; additional parked items/gates.
- ADR-005 remains Proposed; no production deploy/migration/package publication/cutover is claimed.

## Historical snapshots

Pre-Step-E 108/120-criterion counts, dated inventories and percentage-omission statements are sealed superseded snapshots in labelled audit/history documents and Git history. This file, the roadmap and README agree on the 190-criterion current state above.

## Consistency guard

`python3 scripts/check-current-state-consistency.py` validates that this file, the README and the roadmap agree on the dated snapshot, inventory, 190-criterion denominator, 53/69/68 statuses and percentages. CI runs the same dependency-free check on every validation.
