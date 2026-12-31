# Auth-Gateway — Project Status

**Last reconciled:** 2026-12-31  
**Authoritative implementation branch:** `master` (protected)  
**Current master documentation head:** `25793ff1381c7bad9dd8188593ccb90bf133a77a` (PR #111; documentation-only). Exact post-merge documentation validation [#946](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/53005504025) passed on this SHA.  
**Canonical implementation/documentation baseline:** `933777a1af401d76bc7cb84f0112df279f8f9870`.  
**Code-bearing full-suite validation:** `61ea5f14af2a70511f75a8a32e5eeb463b6b862e`, [Validate master #912](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52877995301): 120/120 tests passed and the Issuer Docker image built.  
**Adopted shared governance:** Repo-Governance v1.5.0, exact commit `40defd73fb4fbb11e5aa0f53969fd5989dab745b`.  
**Canonical tracker:** [Issue #57](https://github.com/marcosbrandi/Auth-Gateway/issues/57).

## Current implementation

The audited `master` branch contains the .NET 11/OpenIddict OIDC issuer, generic upstream OIDC Identity Provider adapter, provider/client administration, central account/session/token lifecycle, PostgreSQL persistence, and the `AuthGateway.Bff` runtime with its EF Core session-store adapter.

The BFF includes Authorization Code + PKCE, consumer-owned identity provisioning, authenticated one-time consumer-local identity linking through `IAccountLinkingService`, durable protected sessions, database-backed refresh coordination, CSRF protection, local logout and consumer-side Back-Channel Logout reception/replay protection. This consumer-local linking flow is distinct from the central Auth-Gateway Account/ExternalIdentity link/unlink and recovery lifecycle, which remains incomplete.

The code-bearing full suite result is tied to SHA `61ea5f14...`, not to later documentation-only commits. PR #111's exact master documentation validation #946 passed on `25793ff...`; PR #110's exact PR-head documentation validation #948 passed on `3ff82147...`. Neither documentation check re-ran the full product suite.

## Roadmap status

The detailed roadmap contains **120 unique active acceptance criteria**: **54 Completed / 11 Partial / 55 Pending**. Percentages remain omitted until criterion-level evidence reconciliation is complete and reproducible.

| Phase | Completed | Partial | Pending |
|---|---:|---:|---:|
| P0 — Governance and architecture foundation | 6 | 3 | 0 |
| P1 — OIDC issuer and central session lifecycle | 19 | 1 | 1 |
| P2 — Upstream Identity Providers | 7 | 1 | 7 |
| P3 — Client credentialing and administration | 10 | 2 | 3 |
| P4 — Consumer BFF implementation | 11 | 0 | 4 |
| P5 — Security, resilience and operations | 0 | 3 | 15 |
| P6 — Other Providers platform | 1 | 1 | 13 |
| P7 — Release and ecosystem adoption | 0 | 0 | 12 |
| **Total** | **54** | **11** | **55** |

### Material incomplete criteria

- **P0-01 — Partial:** issuer endpoint handlers still combine application validation/authorization and EF persistence operations, contrary to ADR-004's logical Application boundary.
- **P0-07 — Partial:** the corrected live inventory and synchronized README/roadmap/status/tracker are proposed in PR #115; integration into master and exact post-merge documentation validation remain pending.
- **P0-08 — Partial:** the accepted Aspire/Docker DEV AppHost configuration exists, but actual AppHost container execution is not evidenced.
- **P1-09 — Partial:** durable logout intents exist, but issuer Back-Channel Logout token materialization, sender, acknowledgement, retry/dead-letter and complete session/client fan-out are incomplete.
- **P1-18 / P7-08a — Pending:** independent qualified OIDC protocol/security review and finding disposition.
- **P2-08 — Pending:** deterministic mixed-answer, DNS-rebinding and localhost/private callback regression tests are not integrated; open PR #50 is not counted.
- **P2-11a–P2-11e:** accepted central identity lifecycle requirements are tracked; P2-11b is Partial because tombstone persistence/denial exists but the full unlink/re-link lifecycle is absent.
- **P3-13a — Pending; P3-13b/P3-13c — Partial:** account suspension/reactivation and complete session/grant revocation after suspension or Administrator-role removal are incomplete.
- **P5 — 0/3/15:** 180-day refresh-history purge, two-year security/administration audit purge, one-year access-log retention/purge, issuer logout delivery and operational validation remain incomplete. The existing 90-day OpenIddict token-entry cleanup is a separate process.
- **P6 — 1/1/13:** the generic non-identity Other Providers platform is not implemented; OIDC Identity Provider federation remains a distinct existing capability. Draft PRs #42/#44 are proposals.
- **P7 — 0/0/12:** no approved release policy, package publication, production topology/rehearsal, independent security review, consumer-owned adoption or production-readiness authorization is evidenced.

## Validation boundaries

- Full .NET/PostgreSQL validation [#912](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52877995301) passed on code-bearing SHA `61ea5f14af2a70511f75a8a32e5eeb463b6b862e`: BFF 32/32, BFF PostgreSQL 24/24, Issuer 64/64; 120 passed, zero failed/skipped; Issuer Docker image build succeeded.
- Exact master documentation validation [#946](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/53005504025) passed on master SHA `25793ff1381c7bad9dd8188593ccb90bf133a77a` after PR #111.
- Exact PR-head documentation validation [#948](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/53006689147) passed on PR #110 head `3ff82147ab96cd3a33c912da2f050d9a2959fe20`. It validated documentation only; product build/tests and Docker were skipped as expected.
- No production deployment, production migration, backup/restore drill, incident-response drill, package publication, consumer cutover or independent security review is claimed.

## Current audit PR stack

| PR | Scope | Current state | Validation |
|---|---|---|---|
| [#110](https://github.com/marcosbrandi/Auth-Gateway/pull/110) | Phase 5 source-to-roadmap mapping | Open; targets `master`; head `3ff82147ab96cd3a33c912da2f050d9a2959fe20` | Exact-head docs validation #948 passed |
| [#114](https://github.com/marcosbrandi/Auth-Gateway/pull/114) | Phase 6 mapping and architecture/memory reconciliation | Open; stacked on #110; head `8c57fcc9947b6887e2f7d3d143883e8a9a4e18c4` | No PR workflow run/status |
| [#115](https://github.com/marcosbrandi/Auth-Gateway/pull/115) | Phase 7 mapping, memory/decision crosswalk, 120-criterion roadmap, Phase B traceability and inventory correction | Open; stacked on #114 | No PR workflow run/status for its current head |

The three PRs are documentation-only. They have not been merged. PR #114 and #115 require retargeting to `master` and exact-head documentation validation after the preceding stack is integrated. A manual Markdown-link scan is not official CI and does not replace that validation.

## Live branch inventory

At master SHA `25793ff1381c7bad9dd8188593ccb90bf133a77a`, the GitHub inventory is **41 refs**: 1 default branch, 28 branches associated with open PRs and 12 refs without an open PR. All 28 open-PR heads have matching remote refs. All 12 unmatched refs were compared against the exact master SHA and remain preserved. GitHub reports `master` and `poc/openiddict-dotnet11` as protected.

The detailed [remote branch inventory](branch-inventory-2026-12-29.md) records exact heads, ahead/behind metadata and dispositions. Ahead/behind counts do not authorize deletion. No unmatched branch is approved for deletion.

## Branch lifecycle

Repo-Governance v1.5.0 is the adopted normative baseline. Merged working branches may be removed only by the repository's configured cleanup workflow after successful post-merge validation on the exact merge SHA and all lifecycle eligibility checks. Closed-unmerged and unmatched branches require separate reviewed disposition. Never delete branches manually.

## Canonical navigation

- [Detailed roadmap](project-roadmap.md)
- [Project history](project-history.md)
- [Decision index](decisions/README.md)
- [Architecture overview](architecture/overview.md)
- [Consolidated current-state audit](audits/2026-12-29-current-state-audit.md)
- [Project-memory and accepted-decision reconciliation](audits/2026-12-31-project-memory-decision-reconciliation.md)
- [Remote branch inventory](branch-inventory-2026-12-29.md)
- [Tracking issue #57](https://github.com/marcosbrandi/Auth-Gateway/issues/57)
