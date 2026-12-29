# Auth-Gateway — Detailed Project Roadmap

**Last reconciled:** 2026-12-29 (local project date)  
**Authoritative implementation ref:** `master` at `7f502ac030016a69d1bc0a2f6c3d2f60d4974fb1`  
**Tracking issue:** [#57](https://github.com/marcosbrandi/Auth-Gateway/issues/57)  
**Shared governance:** Repo-Governance v1.5.0, commit `40defd73fb4fbb11e5aa0f53969fd5989dab745b`.

## Purpose and measurement

This roadmap tracks Auth-Gateway only. Consumer repositories retain ownership of their own integration work, priorities and acceptance criteria.

Statuses distinguish **Integrated and validated**, **Integrated; validation/operations remain**, **In progress**, **Planned**, and **Deferred**. A merged change is not automatically validated; a passing PR-head check is not integration evidence.

**Progress percentages are temporarily omitted.** The earlier 70% and 75% values were provisional estimates, not reproducible equal-weight calculations. The existing phase descriptions were not decomposed into sufficiently atomic, comparable acceptance criteria. Percentages will return only after that audit, with Completed = 1, Partial = 0.5, Pending = 0, equal weighting, and explicit numerator/denominator under the adopted governance standard.

## Current delivery overview

| Phase | Current state | Main remaining work |
|---|---|---|
| 0. Governance and architecture foundation | Integrated and validated | Continue periodic verification of the automated branch lifecycle and keep the inventory current |
| 1. OIDC issuer and central session lifecycle | Integrated and validated | Independent protocol/security review |
| 2. Upstream Identity Providers | Integrated; operational validation remains | Provider lifecycle review and production provider selection |
| 3. Client credentialing and administration | Integrated; operational validation remains | Recovery and production procedure validation |
| 4. Consumer BFF implementation | Integrated and validated | Public contract, package publication and consumer adoption |
| 5. Security, resilience and operations | Partially integrated | BCL delivery, retention purges, telemetry and operational drills |
| 6. Other Providers platform | Direction agreed; not implemented | Generic model/contracts and first adapter |
| 7. Release and ecosystem adoption | Planned | Release, deployment and staged consumer adoption |

## Phase 0 — Governance and architecture foundation

**State: Integrated and validated.**

- [x] .NET 11 solution baseline, Clean Architecture and Vertical Slices.
- [x] PostgreSQL/EF Core and OpenIddict issuer foundation.
- [x] CI, Repo-Governance v1.5.0 adoption and persistent project memory.
- [x] OIDC issuer boundaries and core identity/security decisions.
- [x] Integrate the Repo-Governance v1.5.0-aligned merged-branch cleanup workflow through [PR #82](https://github.com/marcosbrandi/Auth-Gateway/pull/82). Final PR head `e97f2dab32d420b1070e2cff48944fcb444079d7` passed [PR validation #52529298570](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52529298570). Merge commit `be9626e67257ea0f0e05c5e67c3816e836c5f590` passed exact-SHA [Validate master #52529624869](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52529624869). Cleanup [#52529760029](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52529760029) succeeded and the source branch was confirmed absent.
- [x] Integrate PR #83's post-merge reconciliation. Final PR head `bc01e15d02f1803b4fe92cae10c02bd622f08ea7` passed exact PR-head CI [#52532311852](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52532311852); merge commit/current master `00f3dfc9de9dd9d16ff81c7915a1270b32326ce1` passed exact-SHA [Validate master #52533034742](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52533034742). Automated cleanup [#52533160549](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52533160549) succeeded and the PR #83 source branch was confirmed absent.
- [x] Add open-pull-request reference protection to both cleanup workflows through [PR #89](https://github.com/marcosbrandi/Auth-Gateway/pull/89). Merge commit `6095e0015ebc879fe1900a9f8b29835b3ed26e1b`; exact PR-head CI [#52614511686](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52614511686), exact post-merge validation [#52619985183](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52619985183), and automated cleanup [#52620059222](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52620059222) succeeded. The source branch was confirmed absent.
- [x] Remove the merged-branch cleanup schedule and historical backfill through [PR #90](https://github.com/marcosbrandi/Auth-Gateway/pull/90). Merge/current master SHA `7f502ac030016a69d1bc0a2f6c3d2f60d4974fb1`; exact PR validation [#52620139200](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52620139200), exact post-merge validation [#52620650350](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52620650350), and automated cleanup [#52620764402](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52620764402) succeeded. The source branch was confirmed absent. Manual cleanup remains owner-only and available with `dry_run: true` by default.

- [x] Integrate and execute the separately allowlisted abandoned-branch cleanup workflow in [PR #84](https://github.com/marcosbrandi/Auth-Gateway/pull/84). Exact merge-SHA validation [#52537711412](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52537711412), reviewed cleanup [#52537853758](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52537853758), and normal merged-branch cleanup [#52537853881](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52537853881) all succeeded. The three reviewed candidates and PR #84's own source branch are confirmed absent. PR #58's branch remains explicitly retained; unvalidated merged branches and POC/test references remained preserved at that inventory checkpoint. The 51-ref inventory is historical and predates PRs #89 and #90; do not treat it as a current live count.

## Phase 1 — OIDC issuer and central session lifecycle

**State: Core behavior and fresh PostgreSQL migration chain integrated and validated; independent review remains.**

- [x] OIDC discovery/JWKS and Authorization Code + PKCE.
- [x] Authorization, consent, access/ID token issuance and UserInfo.
- [x] Central OP sessions, SSO, refresh rotation and revocation.
- [x] App-only and global logout semantics.
- [x] Security audit and rate limiting for critical flows.
- [x] Durable OpenIddict token-entry association with internal OP session and client grant.
- [x] Resource-scoped refresh-family isolation and exact-family replay revocation.
- [x] Persisted OP-session liveness enforcement for every refresh grant, including `offline_access`.
- [x] Safe fail-closed diagnostics for missing/mismatched association/session/grant/family/resource context.
- [x] Daily token-entry cleanup worker with PostgreSQL advisory lock and bounded orphan-association cleanup.

**Remaining:** independent protocol/security review and any follow-up findings accepted by the owner. The five-minute self-contained JWT access-token residual-validity window remains an explicit ADR-006 boundary; this roadmap does not claim immediate online revocation of already-issued access JWTs.

## Phase 2 — Upstream Identity Providers

**State: Core OIDC federation integrated; operational validation remains.**

- [x] Generic OIDC upstream adapter and provider-instance model.
- [x] Discovery validation, SSRF protections and ID-token validation.
- [x] External identity keyed by exact issuer + subject; no email-only account linking.
- [x] Provider/client/user eligibility intersection and session dependency checks.
- [ ] Complete remaining provider lifecycle/security review items.
- [ ] Select and validate the initial production provider set; implementation availability does not imply provider enablement.

## Phase 3 — Client credentialing and administration

**State: Core administration portal integrated; operational validation remains.**

- [x] Client registration and administrator approval.
- [x] Confidential BFF, credentialed SPA and service client categories.
- [x] Redirect allowlists, client assignment and per-client provider allowlists.
- [x] One-time secret display and verifier-based secret storage.
- [x] Provider registration, write-only secret handling and connection-test gate.
- [ ] Validate administrator recovery and operational procedures.
- [ ] Complete production migration/bootstrap procedure review. No production migration execution is implied by this roadmap.

## Phase 4 — Consumer BFF implementation

**State: Implementation integrated and validated; publication and adoption remain.**

- [x] OIDC Authorization Code + PKCE consumer BFF.
- [x] Consumer-owned identity provisioning and explicit account linking.
- [x] Durable protected session storage and distributed refresh lease/fencing.
- [x] Logout, CSRF protections and Back-Channel Logout token reception/replay protection.
- [x] Compiled consumer sample and PostgreSQL-backed persistence tests.
- [ ] Finalize and freeze the public BFF API contract.
- [ ] Publish supported NuGet packages only after explicit owner authorization.
- [ ] Implement reusable Blazor component and `AuthGateway.Templates`.
- [ ] Validate consumer adoption through each consumer's own roadmap and PRs.

## Phase 5 — Security, resilience and operations

**State: Partially integrated; substantial operational gates remain.**

- [x] SSRF-resistant provider discovery and endpoint validation.
- [x] Security audit events, rate limits, session revocation and replay protections.
- [x] Exact-merge-SHA CI validation for PR #63 and post-merge `master`.
- [x] Daily OpenIddict token-entry pruning using a 90-day token-creation-age cutoff, subject to OpenIddict's own eligibility rules.
- [x] Bounded orphan-association deletion (maximum 500 rows per invocation) under a PostgreSQL session advisory lock.
- [ ] Implement the separately approved 180-day refresh-history retention purge with bounded, FK-safe cleanup and tests.
- [ ] Implement the separately approved 365-day security-audit retention purge with bounded, FK-safe cleanup and tests.
- [ ] Complete issuer-side durable Back-Channel Logout delivery/outbox.
- [ ] Complete remaining BFF operational recovery and security-review items.
- [ ] Define and validate telemetry, alerting, backup/restore and incident-response procedures.
- [ ] Complete production endpoint/network policy, key lifecycle and operational recovery drills.

**Retention semantics:** OpenIddict 7.10.1 pruning compares token `CreationDate` with the supplied cutoff and applies its own eligibility rules. A 90-day creation-age cutoff is not a 90-day retention grace period after a late revocation. The 180-day refresh-history and 365-day audit purge jobs are not implemented by the daily worker.

## Phase 6 — Other Providers (generic external services)

**State: Direction agreed; generic platform not implemented.**

- [x] Agree that Auth-Gateway's future scope is broader than an OIDC identity-provider aggregator.
- [x] Preserve the distinction between Identity Providers and Other Providers.
- [ ] Define provider lifecycle, category/capability model and adapter contracts.
- [ ] Define application-level credentials, scoped retrieval, secret custody and rotation.
- [ ] Define user-delegated OAuth/token custody, refresh and revocation.
- [ ] Define consumer grants, authorization boundaries, audit and diagnostics.
- [ ] Implement the first non-identity provider end-to-end, with MusicHub as an initial consumer candidate.
- [ ] Keep OIDC identity federation as a distinct provider category and protocol.

## Phase 7 — Release and ecosystem adoption

**State: Planned; no production release is claimed.**

- [ ] Finalize versioning and package publication policy.
- [ ] Define production deployment topology, secrets, Data Protection key management and migration procedures.
- [ ] Complete coordinated backup/restore and disaster-recovery drills with explicit RPO/RTO.
- [ ] Complete monitoring, alerting, security review and operational runbooks.
- [ ] Validate consumer contracts and staged adoption through independently governed consumer PRs.
- [ ] Complete production-readiness review and obtain explicit owner authorization.

## Current queue

| Order | Activity | Priority | Status / evidence |
|---:|---|---|---|
| — | Fresh PostgreSQL migration-chain correction | Completed | PR #62 merged; issue #60 closed; [master CI #52335286160](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52335286160) passed. |

| 1 | Complete issuer-side durable Back-Channel Logout delivery and BCL operational recovery | High | Open [PR #45](https://github.com/marcosbrandi/Auth-Gateway/pull/45) contains the BCL delivery design proposal; its current head passed PR validation in [#50492614101](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/50492614101). Draft [PR #56](https://github.com/marcosbrandi/Auth-Gateway/pull/56) adds operational recovery on a branch stacked on PR #45; its current head has no exact-head validation (the prior #50493641744 run tested an older head). Neither is integrated into `master`. |
| 2 | Implement separate 180-day refresh-history and 365-day security-audit purge jobs | High | Approved policy; jobs and FK-safe tests remain unimplemented. |
| 3 | Complete independent protocol/security review and operational recovery gates | High | Static review of PR #63 was limited and is not an independent security audit. |
| 4 | Define the generic Other Providers model and contracts | High | Planned; coordinate contracts with consumers without transferring project ownership. |
| 5 | Complete package release and staged consumer adoption | Later | Requires owner-approved publication/deployment and separate consumer validation. |

## Related open work and evidence boundaries

- [PR #63](https://github.com/marcosbrandi/Auth-Gateway/pull/63) is merged and validated; its implementation and evidence are recorded below and in [project history](project-history.md).
- [PR #59](https://github.com/marcosbrandi/Auth-Gateway/pull/59) remains Draft/open as a test-only PostgreSQL/OpenIddict characterization branch. Its evidence is not a separate production implementation.
- [PR #62](https://github.com/marcosbrandi/Auth-Gateway/pull/62) is merged and post-merge validated; issue #60 is closed.
- [PR #45](https://github.com/marcosbrandi/Auth-Gateway/pull/45) remains an open BCL delivery design proposal; its current head passed PR validation in [#50492614101](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/50492614101). [PR #56](https://github.com/marcosbrandi/Auth-Gateway/pull/56) remains Draft/open and stacked on it; the current head lacks exact-head validation. Neither is integrated into `master`.
- [PR #68](https://github.com/marcosbrandi/Auth-Gateway/pull/68) proposes the batch-query/N+1 rule but remains open; it is not yet integrated into `master`.
- Open BFF security/recovery and validation work includes PRs #35, #36, #39, #40 and #41. Provider/security test work includes PRs #49 and #50. The Other Providers direction is tracked by Draft PRs #42 and #44. Dependency updates are open in PRs #51–#55. Older documentation/operations branches #29, #30, #34, #37 and #38 also remain open; they are not counted as integrated work. See the [complete remote branch inventory](branch-inventory-2026-12-29.md) for exact heads and targets.
- No package publication, production deployment, production migration execution or consumer cutover is implied by the merged PR #63.

## Reconciliation record — 2026-12-27

- Repository/ref: `marcosbrandi/Auth-Gateway`, `master` at `6356905643825dbff99f86ee20627ac1506be0d0`.
- Integrated activity: PR #63, final PR head `79de13bef6356fe232a5e0b6397e12e994111927`, merged with a merge commit preserving 74 commits.
- Exact PR-head validation: [workflow #52193960490](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52193960490), successful.
- Exact merge-SHA validation: [Validate master workflow #52196594283](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52196594283), successful. Relative Markdown links, product .NET build/tests and Issuer Docker image build succeeded.
- Automated branch cleanup: [workflow #52196795267](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52196795267), successful; subsequent branch lookup confirmed the source branch is absent.
- Material correction: earlier project memory/status/ADR statements that PR #63 remained Draft/open/unmerged are superseded. The old roadmap PR #58 branch was 74 commits ahead and 90 behind current `master`; this roadmap is being re-established from the exact current master SHA.
- Progress percentages were withdrawn because the old 70%/75% estimates were not reproducible from atomic, equal-weight acceptance criteria. They will be restored only after criteria audit and explicit numerator/denominator calculation.
- Remaining gaps: separate 180-day refresh-history and 365-day security-audit purge jobs, issuer-side durable Back-Channel Logout delivery, operational/security review, generic Other Providers contracts, package release and consumer adoption.
- No production migration, deployment, package publication or consumer cutover was performed.

## Authority and navigation

- [Project Status](project-status.md) — current implementation snapshot and operational gates.
- [Project History](project-history.md) — significant completed milestones and one-off actions.
- [ADR-006](decisions/ADR-006-token-entry-session-association.md) — accepted token-entry/session association decision and implementation evidence.
- [Repo-Governance v1.5.0](https://github.com/marcosbrandi/Repo-Governance/tree/40defd73fb4fbb11e5aa0f53969fd5989dab745b) — adopted shared process baseline.
- Revalidate live refs and exact-SHA CI before treating any status as current.


## Reconciliation record — PR #62 rebase and validation — 2026-12-27

- Base remains `master` at `473835bf1ab83c725d24a7e1d12f1f068fe6995b`; the PR branch is not an authoritative implementation ref.
- PR #62 was rebased from `b90d74004d770070cd50b3c9ea3407dcf3c03e1b` to `64e5c169e45fb04c319b0c177772ae261a91f582`, preserving all 15 original commits. The branch is 15 commits ahead and zero behind the base.
- Exact-head CI [#52200197183](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52200197183) passed. Branch-run validation: locked restore, Release build (0 errors), PostgreSQL 17 suites 120/120 (Issuer 64, BFF 32, BFF PostgreSQL 24), and Issuer Docker image build.
- Issue #60's acceptance criteria are met on the PR branch. Phase 1's migration validation remains **not integrated** until PR #62 is merged and the resulting master SHA passes post-merge validation.
- PR #62 remains Draft/open/unmerged. No production migration, data operation, deployment or package publication was performed.


- Latest exact-head CI for the documentation-synchronized branch head `a8d473db03cedbfaef7b65edf15efb035308f110` passed in workflow [#52203097752](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52203097752) on 2026-12-28. This validates the current PR head's Markdown links, .NET build/tests, and Issuer Docker image. The migration correction remains unintegrated until PR #62 is merged and its resulting master SHA passes post-merge validation.


## PR #62 — integrated and post-merge validated — 2026-12-28

- [PR #62](https://github.com/marcosbrandi/Auth-Gateway/pull/62) merged into `master` at `a98049fbfecf934fd778b9f2f1c6fe0299c712d1`; [issue #60](https://github.com/marcosbrandi/Auth-Gateway/issues/60) is closed as completed.
- Final PR head `34b862b1c037b3b8479098542e09ae0f98c87605` passed [CI #52334573024](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52334573024). Exact merge SHA passed [Validate master #52335286160](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52335286160): Markdown links, .NET build/tests and Issuer Docker image.
- The fresh PostgreSQL migration-chain correction is integrated and validated in CI. No production migration, deployment or package publication is implied. Independent protocol/security review remains separate.
- Earlier PR #62 draft, unmerged and pending-validation statements are historical snapshots, superseded by this record.

## Historical reconciliation record — pre-PR #82 master and branch inventory — 2026-12-29 (superseded by the latest record)

- Exact authoritative implementation ref: `master` at `2691b2e3259532fd563a954472c85be0b5e64856`.
- PR #81 merged at this SHA; [Validate master #52340065084](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52340065084) and automated cleanup [#52340419551](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52340419551) succeeded.
- PR #62's merge SHA `a98049fbfecf934fd778b9f2f1c6fe0299c712d1` passed [Validate master #52335286160](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52335286160). PR #80's merge SHA `473835bf1ab83c725d24a7e1d12f1f068fe6995b` passed [Validate master #52198096663](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52198096663).
- The live inventory contains 55 remote refs: 1 default, 24 open-PR branches, 18 remaining source branches for merged PRs targeting `master`, 3 source branches merged into the POC branch, 3 closed-unmerged PR branches and 6 refs without a matching source PR. The corrected branch-by-branch list is in [Remote Branch Inventory — 2026-12-29](branch-inventory-2026-12-29.md).
- Correction to the earlier draft inventory: PR #4 was merged into `poc/openiddict-dotnet11`, not `master`. The accurate remaining-source split is 18 master-target branches and 3 POC-target branches, not 19 and 2. All 18 master-target source branches lack successful exact-merge-SHA validation; PR #27's matching run was cancelled and 17 have no matching run.
- The master cleanup workflow lacks a required `validation_run_id`, scheduled backfill and explicit protected-branch check. PR #82 contains the proposed v1.5.0-aligned correction and passed exact-head CI on `b5e37c174793466e57e5211e64d0438ee1dcfc02` in [#52520501547](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52520501547). PR #82 remains open/unmerged, so the deployed master workflow remains unchanged. CI does not exercise the destructive cleanup path.
- No branch was deleted by this audit. Merged branches without exact-SHA evidence, closed-unmerged branches and standalone refs remain preserved. Never delete branches manually; cleanup remains workflow-driven.
- No progress percentage is published; the atomic acceptance-criteria audit and equal-weight calculation remain outstanding.


## Historical reconciliation record — pre-PR #82 master, codebase, roadmap and branches — 2026-12-29 (superseded by the latest record)

### Authoritative ref and validation boundary

- Repository: `marcosbrandi/Auth-Gateway`; implementation branch: `master`; exact HEAD: `2691b2e3259532fd563a954472c85be0b5e64856`.
- Latest exact-master validation: [Validate master #52340065084](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52340065084) passed on that exact SHA, including relative Markdown-link validation, product .NET build/tests and Issuer Docker image build. This proves CI/build/test coverage, not production readiness, deployment or external-provider operation.
- The detailed remote-ref/PR mapping is in [Remote Branch Inventory — 2026-12-29](branch-inventory-2026-12-29.md). The live snapshot is 55 refs: 1 default, 24 open-PR branches, 18 remaining source branches for merged PRs targeting `master`, 3 source branches merged into the protected POC branch, 3 closed-unmerged PR branches and 6 refs without a matching source PR. No branch was deleted.
- The inventory draft's earlier split of 19 master-target and 2 POC-target merged source refs was corrected: PR #4 merged into `poc/openiddict-dotnet11`, so the actual split is 18 and 3. PR #12's source-head SHA was also corrected against the live PR/branch record.
- All 18 remaining master-target merged source branches lack successful `Validate master` evidence for their exact merge SHA. PR #27's matching run was cancelled; the other 17 have no matching run. None is eligible for cleanup on the evidence inspected.

### Roadmap-to-code evidence map

| Phase | Master evidence inspected | Reconciliation result |
|---|---|---|
| 0 — Governance | `.github/workflows/validate-master.yml`, `.github/workflows/cleanup-merged-branches.yml`, shared adoption record and live protected-branch flags | Repo-Governance v1.5.0 is adopted. The cleanup workflow currently on `master` still lacks a required validation-run ID, scheduled backfill and explicit protected-branch check. PR #82 proposes the correction; its previous head passed CI, but the latest amended head `8de4ca7a882bfa48302896e2a9b778a9aa0e416c` is awaiting exact-head CI [#52528108317](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52528108317). Phase 0 remains in progress. |
| 1 — OIDC issuer/session | `IssuerEndpoints.cs`, `CentralSession.cs`, `TokenEntryAssociationHandler.cs`, `TokenEntryAssociationCleanupWorker.cs`, migration `20261220230000_AddTokenEntryAssociations.cs`, issuer flow/PostgreSQL tests | Core OIDC, session/token association, scoped refresh-family behavior and daily token-entry cleanup are present in master and covered by exact-master CI. Separate 180-day refresh-history and 365-day audit purges remain absent. Independent protocol/security review remains open. |
| 2 — Upstream IdPs | `ProviderAdapter.cs`, `ProviderEndpoints.cs`, `ProviderTests.cs` | Generic OIDC federation and provider-instance handling are integrated. Provider lifecycle/security review and production provider selection remain operational gates. |
| 3 — Client administration | `AdminEndpoints.cs`, `AdminTests.cs`, issuer persistence/migrations | Client/provider administration and credentialing are integrated. Administrator recovery and production bootstrap/migration procedure validation remain. |
| 4 — Consumer BFF | `AuthGateway.Bff`, `AuthGateway.Bff.EntityFrameworkCore/EfBffSessionStore.cs`, BFF and PostgreSQL test projects | Reusable BFF implementation, durable consumer-owned session persistence and Back-Channel Logout reception are integrated and CI-validated. The package is not published; public API freeze, templates and consumer adoption remain. |
| 5 — Security/operations | `SecurityAudit.cs`, token-entry cleanup worker/service, `docs/operations/*retention*.md`, BFF recovery tests | Daily OpenIddict token-entry cleanup exists. Separate refresh-history/audit purge jobs, issuer-side durable BCL sender/outbox, telemetry exporters/alerts, independent security review and production drills are not implemented/completed. The BFF Logout Token receiver is not evidence of issuer-side delivery. |
| 6 — Other Providers | Master contains the OIDC-specific `ProviderAdapter.cs`; no generic non-identity provider adapter/capability/credential platform is present | Direction is recorded, but the generic platform is not implemented. Draft PRs #42 and #44 are proposals, not integrated delivery. |
| 7 — Release/adoption | Master source tree contains BFF libraries but no `AuthGateway.Templates` project or published package evidence | No package publication, production deployment or consumer cutover is claimed. Production readiness remains unapproved. |

### Branch and open-PR reconciliation

- Open work is not integrated progress. BCL delivery is represented by open PR #45 (its current head passed PR validation #50492614101) and stacked Draft PR #56 (current head lacks exact-head validation). Neither is in master.
- PR #68 proposes the batch-query/N+1 rule but remains open and is not yet part of master.
- Other active work is grouped in the branch inventory: BFF security/recovery/container validation (#35, #36, #39–#41), provider/security tests (#49–#50), Other Providers design (#42, #44), dependency updates (#51–#55), and older documentation/operations PRs (#29, #30, #34, #37–#38).
- PR #82 is a documentation/governance PR, not a runtime feature. It is open and mergeable, but required checks are still running. Its proposed cleanup workflow has not been exercised against real deletion candidates. The master cleanup workflow remains in force until PR #82 is explicitly merged and the resulting master SHA passes post-merge validation.
- Branches from merged PRs with missing exact-SHA evidence, branches from closed-unmerged PRs, POC refs and standalone validation refs are preserved. Never delete branches manually.

### Corrections and remaining uncertainty

- Corrected the master/POC merge classification for PR #4 and the source-head SHA for PR #12 in the branch inventory.
- Updated README, persistent project memory, project status, roadmap, project history, local cleanup adoption record, PR #82 and tracking issue #57 to use the same 55-ref inventory and exact current master baseline.
- Phase/overall percentages remain omitted because active roadmap criteria have not yet been decomposed into objectively comparable equal-weight units. No completion percentage is inferred from file counts, PR counts or CI alone.
- CI for PR #82 validates Markdown links, .NET build/tests and the Issuer Docker image; it does not execute the destructive cleanup path. A successful exact-head run is still required for the amended PR head, followed by merge authorization and exact merge-SHA post-merge validation.


## Reconciliation record — PR #82 integration and automated branch cleanup — 2026-12-29

### Authoritative ref and exact validation evidence

- Repository: `marcosbrandi/Auth-Gateway`; authoritative implementation branch: `master`; exact HEAD: `be9626e67257ea0f0e05c5e67c3816e836c5f590`.
- PR [#82](https://github.com/marcosbrandi/Auth-Gateway/pull/82) merged with merge commit `be9626e67257ea0f0e05c5e67c3816e836c5f590`; final PR head: `e97f2dab32d420b1070e2cff48944fcb444079d7`.
- Exact PR-head validation: [Validate master #52529298570](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52529298570), successful.
- Exact merge-SHA post-merge validation: [Validate master #52529624869](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52529624869), successful on `be9626e67257ea0f0e05c5e67c3816e836c5f590`. The documentation-only path ran Markdown-link validation and skipped product .NET and Issuer Docker builds by design.
- Automated cleanup: [Cleanup merged source branches #52529760029](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52529760029), successful. Live branch enumeration returned 54 refs and confirmed source branch `docs/reconcile-pr81-master-2026-12-29` is absent. No manual deletion was performed.

### Governance and inventory result

- The local cleanup workflow on `master` now implements the adopted Repo-Governance v1.5.0 lifecycle: required `validation_run_id` for controlled manual backfill, hourly scheduled backfill, exact workflow/repository/default-branch/SHA verification, unique merged-PR association, protected/retained-branch exclusions, unchanged source-head verification, least-privilege permissions and serialized execution.
- Current remote refs at the PR #84 inventory capture: 55 — 1 default branch, 24 open-PR source branches, 18 remaining source branches for merged PRs targeting `master`, 3 source branches merged into `poc/openiddict-dotnet11`, 3 closed-unmerged PR branches and 6 refs without a matching source PR.
- PR #82 is no longer an open PR. Its source branch is the one newly confirmed automated deletion. The 18 other merged-to-master source branches remain preserved: PR #27's exact-SHA run was cancelled and the other 17 have no matching successful validation. POC-target, closed-unmerged and unmatched refs remain outside this cleanup result.
- No progress percentages are published; the active acceptance criteria still need decomposition and reproducible equal-weight calculation.

### Next queue

The immediate prerequisite before any new product work is to complete the reviewed abandoned-branch cleanup proposed in PR #84. Only after its allowlisted candidates are removed or explicitly retained should the next active workstream resume: issuer-side durable Back-Channel Logout delivery and operational recovery review in open PR #45 and stacked Draft PR #56. Neither is integrated; do not infer implementation authorization from their design documentation. The remaining retention purges, independent security review, Other Providers contracts and release/adoption gates remain in the current queue.
