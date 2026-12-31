# Auth-Gateway — Project Status

**Last reconciled:** 2026-12-31  
**Authoritative implementation branch:** `master` (protected)  
**Adopted shared governance:** Repo-Governance v1.5.0, exact commit `40defd73fb4fbb11e5aa0f53969fd5989dab745b`  
**Code-bearing full-suite validation SHA:** `61ea5f14af2a70511f75a8a32e5eeb463b6b862e` (run #912).  
**Canonical implementation/documentation baseline:** `933777a1af401d76bc7cb84f0112df279f8f9870`.  
**Current master documentation head:** `25793ff1381c7bad9dd8188593ccb90bf133a77a` (PR #111; documentation-only relative to the canonical implementation baseline).  
**Code-bearing full-suite validation SHA:** `61ea5f14af2a70511f75a8a32e5eeb463b6b862e` (run #912); subsequent documentation-only master changes were individually validated and are recorded in project history.  
**Canonical tracker:** [Issue #57](https://github.com/marcosbrandi/Auth-Gateway/issues/57)

## Latest verified master maintenance — 2026-12-31

- [PR #94](https://github.com/marcosbrandi/Auth-Gateway/pull/94) was squash-merged at `6d3fa6cfa62e5fb0beace3256390a5c97d881b2f`. Exact post-merge `Validate master` [run #911](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52877647304) succeeded on that SHA. Automated merged-branch cleanup [run #203](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52877891976) succeeded and the source branch `fix/yamldotnet-18.1.2-apphost-advisory` was confirmed absent.
- [PR #95](https://github.com/marcosbrandi/Auth-Gateway/pull/95) was squash-merged at `61ea5f14af2a70511f75a8a32e5eeb463b6b862e`. Exact post-merge `Validate master` [run #912](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52877995301) succeeded: PostgreSQL 17, Release restore/build, BFF 32/32, Issuer 64/64, BFF PostgreSQL 24/24 (120 passed, zero failed/skipped) and Issuer Docker build. Automated cleanup [run #204](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52878243929) succeeded; `fix/efcore-obsolete-api-and-test-nullability` was confirmed absent.
- The successful combined master build no longer reports the YamlDotNet `NU1903`, EF Core `CS0618` or test nullability `CS8604` warnings. No warning suppression was introduced.
- PR #93 merged at `933777a1af401d76bc7cb84f0112df279f8f9870`; exact post-merge docs-only validation #914 passed and cleanup #206 removed its source branch.
- PR #96 merged at `17cb3a613f61d9e7cc5586f3b93b02498faab776`; exact post-merge docs-only validation #918 passed and cleanup #210 removed its source branch.
- PR #97 merged at `5c931fb1d81aa8c4042a50618fbcad6f1635a0d5`; exact post-merge docs-only validation #920 passed and cleanup #212 removed its source branch. P0-07 is Completed.
- PR #98 merged at `c03aac153f558a8de2b2642012f46985ea5eacd1`; exact post-merge docs-only validation #922 passed and cleanup #214 removed its source branch.
- PR #99 merged at `6d2c5b431fe80081b144a28d75955daee7996dc4`; exact post-merge docs-only validation #924 passed and cleanup #216 removed its source branch.
- Live inventory membership/counts were rechecked at master `25793ff1381c7bad9dd8188593ccb90bf133a77a`: 41 refs, 28 open PRs and 12 refs without an open PR. All twelve unmatched refs remain preserved; their ahead/behind values are anchored to this exact master SHA. `master` and `poc/openiddict-dotnet11` are the protected refs reported by GitHub.
- PR #92 remains open/Draft as a duplicate proposal; no closure was performed.

## Canonical audit/alignment integration — 2026-12-31

- PR #93 merged at `933777a1af401d76bc7cb84f0112df279f8f9870`; exact post-merge `Validate master` run #914 passed Markdown-link and docs-only validation. .NET and Docker were correctly skipped for this documentation-only merge.
- Automated merged-branch cleanup run #206 succeeded; `docs/consolidated-audit-alignment-plan` was confirmed absent.
- Issue #57 was last updated at 2026-12-31 16:36 UTC with the prior 35-ref / 24-open-PR / 10-unmatched-branch snapshot. The live inventory is now 36 / 24 / 11; P0-07 is Partial until Issue #57 is synchronized.
- P0-07 was previously marked Completed for an earlier synchronized inventory snapshot. The refreshed 41 / 28 / 12 inventory is recorded in PR #115 and Issue #57, but this new correction remains Partial until the updated canonical documents are integrated into master and exact-master validation passes. The current provisional inventory is 120 criteria: 54 Completed / 11 Partial / 55 Pending; Phase 0 is 6/3/0. Percentages remain omitted.
- The latest full product suite remains run #912 on code-bearing SHA `61ea5f14af2a70511f75a8a32e5eeb463b6b862e` (120/120 tests and Docker). Subsequent master commits after canonical baseline `933777a1af401d76bc7cb84f0112df279f8f9870` are documentation-only; exact post-merge docs-only validations #914, #918, #920, #922 and #924 passed.

## Latest criterion evidence review — 2026-12-31

The first criterion-level review reclassified P0-01 from Completed to Partial. The .NET 11 target and coarse project boundaries are present, but current issuer endpoint handlers directly perform application validation/authorization and EF persistence operations, while ADR-004 assigns those use cases to the Application layer. P0-02 remains Completed based on the current EF Core/Npgsql/OpenIddict registration, migration chain and model snapshot. P0-03 through P0-06b were also checked against the current validation/cleanup workflows and exact governance adoption record. P0-07 was Completed at the earlier 35 / 24 / 10 snapshot after PR #103 cleanup; the later 41 / 28 / 12 refresh is a separate update tracked in PR #115 and remains Partial until integration/validation. The new unmatched `docs/close-out-pr100-and-execution-plan-state-2026-12-31` branch is classified and preserved. The review is anchored to current master documentation head `25793ff1381c7bad9dd8188593ccb90bf133a77a`; the source baseline remains unchanged.

## Current implementation

The audited `master` branch contains an integrated .NET 11/OpenIddict OIDC issuer, generic upstream OIDC Identity Provider adapter, provider/client administration flows, central account/session/token lifecycle, PostgreSQL persistence and the `AuthGateway.Bff` runtime with an EF Core session-store adapter.

The BFF runtime includes Authorization Code + PKCE, consumer-owned identity provisioning, an explicit authenticated one-time consumer-local identity-linking transaction (through `IAccountLinkingService`), durable protected sessions, database-backed refresh coordination, CSRF protection, local logout and consumer-side Back-Channel Logout reception/replay protection. This is distinct from the central Auth-Gateway Account/ExternalIdentity link/unlink and recovery lifecycle, which remains unimplemented.

These are implementation statements, not production-readiness claims. The full product suite was executed successfully on code-bearing master SHA `61ea5f14af2a70511f75a8a32e5eeb463b6b862e` in run #912 (120/120 tests and Issuer Docker build). Subsequent master commits after code-bearing SHA `61ea5f14af2a70511f75a8a32e5eeb463b6b862e` were documentation/status only; the latest recorded docs-only master merge `c03aac153f558a8de2b2642012f46985ea5eacd1` passed exact post-merge validation #922. This is not independent protocol/security assurance or production approval.

## Validation evidence and limits

- Full product validation [#912](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52877995301) passed on exact code-bearing SHA `61ea5f14af2a70511f75a8a32e5eeb463b6b862e`: PostgreSQL 17, Release restore/build, and Issuer Docker image build succeeded.
- Test results: BFF 32/32, BFF PostgreSQL 24/24, Issuer 64/64 — **120 passed, 0 failed, 0 skipped**. Migration tests are included in the PostgreSQL-backed Issuer suite; the workflow has no separate migration step. The Docker image was built locally without push/publication.
- The prior YamlDotNet `NU1903`, EF Core `CS0618` and test nullability `CS8604` warnings were resolved by PRs #94 and #95. The successful combined master build #912 contains none of those targeted warnings; no warning suppression was introduced.
- Documentation-only post-merge validations #914, #918 and #920 passed on their exact master merge SHAs. .NET build/tests and Docker were correctly skipped by the changed-file policy for those documentation-only merges. The workflow also supports `workflow_dispatch` with optional `validation_sha` and provisions PostgreSQL 17 for the full solution test path.

## Current limitations and open gates

### Issuer and upstream Identity Providers

- Deterministic provider URI/DNS regression tests for mixed answers, rebinding and localhost/private resolution remain proposed in [PR #50](https://github.com/marcosbrandi/Auth-Gateway/pull/50); they are not integrated.
- Independent OIDC protocol/security review has not been completed.
- The initial production provider set has not been selected and operationally validated.
- Issuer-side Back-Channel Logout delivery is incomplete: durable pending intents exist, but protected Logout Token materialization with recoverable `sid`, durable attempt/outcome tracking, HTTP sender, acknowledgement, retry/dead-letter and complete sign-out-everywhere fan-out are not implemented.

### Retention and operations

- The daily OpenIddict token-entry cleanup worker is integrated: 02:00 UTC default schedule, PostgreSQL advisory lock, 90-day token-creation-age cutoff and maximum 500 orphan associations per invocation.
- The separate 180-day refresh-history purge, two-year security/administration audit purge and one-year access-log retention/purge are not implemented; their criterion-specific boundary/operational validation remains absent.
- Telemetry exporters, actionable alerts, production endpoint/network validation, secret/certificate/Data Protection key lifecycle validation and consumer/production operational drills remain open.

### Consumer BFF distribution

- The BFF implementation and EF Core adapter are integrated, but the public API is not frozen and no supported NuGet package is published.
- Reusable Blazor components and `AuthGateway.Templates` are not implemented.
- Consumer adoption must be validated through consumer-owned PRs; no consumer cutover is claimed.

### Other Providers and release

- The broader non-identity **Other Providers** platform is not implemented. It remains distinct from OIDC Identity Provider federation.
- P2-04 is now Completed based on the actual source implementation in `ProviderUriPolicy.CreateHandler`; P2-08 remains Pending because deterministic mixed-answer/rebinding/localhost connect-callback tests are not integrated (open PR #50 is not counted). P3-06 and P3-07 are Completed from source evidence: creation/rotation display the secret only in the one-time response, and OpenIddict 7.10.1 hashes and validates client secrets before persistence. Missing dedicated tests are recorded as coverage gaps, not implementation-status blockers. P5-13a is Partial: backup/restore procedures are documented, but an incident-response procedure is not present in the checked operations documentation. P6-11 is Partial and P6-02b Pending because the integrated administration UI does not present separate Identity Providers and Other Providers categories. Current counts are 54 Completed, 11 Partial and 55 Pending (120 total); Phase 0 is 6/3/0, Phase 1 is 19/1/1, Phase 2 is 7/1/7, Phase 3 is 10/2/3, Phase 4 is 11/0/4, Phase 5 is 0/3/15, Phase 6 is 1/1/13 and Phase 7 is 0/0/12. Percentages remain omitted pending criterion-level evidence review.
- ADR-005 remains Proposed; no production deployment topology or production-readiness approval is claimed.
- No production migration execution, package publication, deployment or production consumer cutover is claimed.

## Current audit and documentation alignment

- [PR #93](https://github.com/marcosbrandi/Auth-Gateway/pull/93) merged the consolidated audit/alignment package at `933777a1af401d76bc7cb84f0112df279f8f9870`; exact post-merge docs-only validation #914 passed and cleanup #206 removed its source branch.
- [PR #96](https://github.com/marcosbrandi/Auth-Gateway/pull/96) synchronized canonical README/status/roadmap and inventory; merged at `17cb3a613f61d9e7cc5586f3b93b02498faab776`, exact docs-only validation #918 passed and cleanup #210 removed its source branch.
- [PR #97](https://github.com/marcosbrandi/Auth-Gateway/pull/97) recorded P0-07 completion; merged at `5c931fb1d81aa8c4042a50618fbcad6f1635a0d5`, exact docs-only validation #920 passed and cleanup #212 removed its source branch.
- [PR #92](https://github.com/marcosbrandi/Auth-Gateway/pull/92) remains open/Draft as a duplicate audit proposal; no closure action was taken.
- [PR #45](https://github.com/marcosbrandi/Auth-Gateway/pull/45) remains an open design proposal for issuer-side Back-Channel Logout delivery. Stacked [PR #56](https://github.com/marcosbrandi/Auth-Gateway/pull/56) remains open/Draft for operational recovery; neither is integrated implementation.
- [PR #50](https://github.com/marcosbrandi/Auth-Gateway/pull/50) remains open with deterministic provider DNS/connect-boundary tests. Its prior exact-head validation #467 passed on its historical base; the branch is substantially behind current master and requires current-base reconciliation and fresh exact-head validation before integration. It is not a penetration test or independent security review.
- [PR #68](https://github.com/marcosbrandi/Auth-Gateway/pull/68) remains open with the batch-query/N+1 documentation rule. Its prior docs-only validation #611 applies to its historical head; the branch is stale and not integrated. The repository-wide N+1 requirement remains a project rule, not a claim of completed implementation audit.
- Independent qualified protocol/security review P1-18/P7-08a, criterion-level evidence review, operational readiness and release/adoption remain open.

## Branch lifecycle

Repo-Governance v1.5.0 is adopted by exact SHA. Auth-Gateway's local cleanup workflows are the operative implementation for that pinned baseline. The live branch membership/counts were rechecked after PR #99 cleanup: **34 refs** (1 default branch, 24 associated with open PRs, 9 without an open PR). The detailed ahead/behind comparison remains anchored to the dated master snapshot `c03aac153f558a8de2b2642012f46985ea5eacd1`. All nine unmatched branches remain preserved; none is approved for deletion. The branch API reports `master` and `poc/openiddict-dotnet11` as protected, with the other 32 refs reported unprotected. The active `master protection` ruleset blocks deletion and force-push, requires a PR and status check `validate` (strict mode disabled), but its approval threshold is zero; code-owner review, last-push approval and review-thread resolution are not required. No bypass actors are configured. The active POC ruleset blocks deletion and force-push with no bypass actors. See the [remote branch inventory](branch-inventory-2026-12-29.md) for the exact 2026-12-31 snapshot and per-branch comparisons. Source branches for merged PRs #93/#94/#95/#96/#97/#98/#99 were removed only by the validated cleanup workflow. No unmatched branch is approved for deletion. Never delete branches manually; cleanup is workflow-driven and requires exact validated merge SHA.

## Canonical navigation

- [Detailed roadmap](project-roadmap.md) — provisional candidate acceptance criteria and execution queue.
- [Project history](project-history.md) — completed milestones and one-off actions.
- [Decision index](decisions/README.md) — all ADRs and their status.
- [Architecture overview](architecture/overview.md) — implemented architecture and planned boundaries.
- [Consolidated current-state audit](audits/2026-12-29-current-state-audit.md).
- [Alignment execution plan](audits/2026-12-29-alignment-execution-plan.md).
- [Tracking issue #57](https://github.com/marcosbrandi/Auth-Gateway/issues/57).



## Historical audit/alignment candidate refresh — 2026-12-30 (superseded by PRs #93, #96 and #97)

- At this 2026-12-30 historical snapshot, PR #93 was the Draft documentation/audit candidate. It was subsequently merged at `933777a1af401d76bc7cb84f0112df279f8f9870`; post-merge docs validation #914 passed and cleanup #206 removed its source branch. PR #96/#97 then synchronized current status and closed P0-07.
- Historical snapshot superseded by the current roadmap: the initial 108-criterion classification was 53 Completed / 5 Partial / 50 Pending. That historical interim classification was superseded by the 2026-12-31 source review: P2-04 is Completed because the connect-time DNS pinning implementation exists; the missing deterministic callback tests remain P2-08 Pending. Current provisional counts are 52 Completed / 8 Partial / 48 Pending. Criterion-level evidence review remains incomplete and percentages remain omitted.
- The roadmap documents `P4-13` as intentionally unused: the former Phase 4 package-publication item is tracked as `P7-02` after the public API freeze gate. P4-14 through P4-16 retain their original identifiers; no active criterion is missing.
- At that historical point, the current-master full .NET/PostgreSQL validation was still open; it was subsequently completed by run #912 on code-bearing SHA `61ea5f14af2a70511f75a8a32e5eeb463b6b862e`. Criterion-by-criterion evidence review, independent protocol/security review and operational readiness remain separate open gates. Documentation-only CI does not close them.


## Historical audit candidate evidence — 2026-12-30 (superseded by PR #93 and post-merge runs #914/#918/#920)

- PR #93 head `07c10b8d9ca3b5622e7b6fcc00b6347ea1c33b3f` passed exact-head documentation validation [#52837947893](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52837947893). Markdown-link and docs-only checks passed; .NET build/tests and Docker were skipped.
- This validated only the proposed documentation revision at that historical point. P1-17 was subsequently completed by full product validation #912 on code-bearing SHA `61ea5f14af2a70511f75a8a32e5eeb463b6b862e`; later documentation-only master commits passed #914, #918 and #920.
- Issue #57 and PR #93 description contain the current evidence boundary. The 108 candidate criteria remain provisional; P4-13 is documented as intentionally unused with package publication tracked under P7-02. No progress percentages are published.


## Historical current-master full-suite validation — 2026-12-30 (superseded by runs #911 and #912)

- P1-17 is **Completed** for authoritative `master` SHA `aead010f0797fc9750229ea8a6c3970a0564f342`.
- `Validate master` workflow run [#52853103779](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52853103779) completed successfully on 2026-12-30. The exact checkout was the current master SHA above; `validation_sha` was left blank so the workflow resolved the live `master` ref.
- Job `validate` (job ID `163615478717`) succeeded. PostgreSQL 17 initialized and became healthy; Markdown-link verification checked 266 links across 63 files; .NET SDK setup used `global.json`; Release restore/build/tests passed; and the Issuer Docker image built successfully. Containers shut down successfully.
- Test results: `AuthGateway.Bff.Tests` 32/32, `AuthGateway.Bff.PostgreSql.Tests` 24/24, and `AuthGateway.Issuer.Tests` 64/64 — **120 passed, 0 failed, 0 skipped**. PostgreSQL integration coverage includes the migration tests; the workflow has no separate migration step. Docker was built locally on the runner; no image push/publication occurred.
- Expected skips: explicit SHA-input validation (blank input), alternate .NET setup (SDK resolved from `global.json`) and docs-only validation (full source scope selected). No required step failed.
- Non-blocking warnings: obsolete `FromSqlInterpolated` usage in `IssuerEndpoints.cs:934`; possible null reference in a test at line 739; and `NU1903` for YamlDotNet 18.1.0 referenced by AppHost, reporting `GHSA-r5w3-c3gf-w53h`. The workflow succeeded, but the dependency advisory remains a separate triage item; this record does not claim it is fixed.
- This closes the current-master full-suite gate only. It does not complete the independent protocol/security review (P1-18/P7-08a), production operational gates, criterion-by-criterion evidence review, or overall audit/alignment work.


- PR #102 merged at `9de4816cee1b26bd78d313a4ef0ddcd3dfe6077d`; exact post-merge validation #931 and automated cleanup #223 succeeded. The audit branch was confirmed absent.


- PR #106 merged at `d380460885a1e0d5d0550e5af2704e23574bac9b`; exact post-merge docs-only validation #939 and automated cleanup #231 succeeded. The source branch was confirmed absent.


- PR #107 merged at `d00f4ae5477b8aeda91f7e29d68e9cb04f5c5b33`; exact post-merge docs-only validation #941 and automated cleanup #233 succeeded. The source branch was confirmed absent.


- PR #108 merged at `c0741cba0ba3d4180a8f35db19d2124607a21bc9`; exact post-merge docs-only validation #943 and automated cleanup #235 succeeded. The source branch was confirmed absent.


## Latest criterion evidence review — Phase 5

P5-01 through P5-16 have been mapped to current source, persistence/schema, operational documentation and named tests. Phase 5 remains 0 Completed / 3 Partial / 15 Pending. The existing 90-day token-entry cleanup does not implement the separate 180-day refresh-history purge, two-year security/administration audit purge or one-year access-log purge. Logout attempt schema exists without a writer; issuer delivery/retry/dead-letter and complete sign-out-everywhere fan-out remain incomplete. BFF recovery and backup/restore evidence is not treated as an operational drill. See audit Section 79 and the roadmap.

## Latest criterion evidence review — Phase 6

P6-01 through P6-11 have been mapped to the integrated OIDC provider model, adapter, login/admin paths and architecture documents. Phase 6 remains 1 Completed / 1 Partial / 13 Pending. The current provider registry, encrypted client secret and audit flow are OIDC Identity Provider-specific; they do not satisfy generic Other Providers categories, credentials, delegated tokens or consumer grants. Draft PRs #42/#44 are proposals, not integrated delivery. See audit Section 80 and the roadmap.

## Latest criterion evidence review — Phase 7

P7-01 through P7-10 have been mapped to package properties, repository workflows/releases, ADR-005, operations documentation, backup/restore tests, the BFF public API contract and consumer adoption records. Phase 7 remains 0 Completed / 0 Partial / 12 Pending. No approved release policy, package publication, production topology/rehearsal/drills, independent security review, consumer-owned contract/adoption PR or production-readiness authorization is evidenced. See audit Section 82 and roadmap.

## Live inventory and criterion reconciliation — 2026-12-31 (latest)

The latest GitHub API snapshot at master `25793ff1381c7bad9dd8188593ccb90bf133a77a` is **41 refs / 28 open-PR head refs / 12 unmatched refs**. All 28 open PRs have matching remote head refs. The 12 unmatched refs were individually compared against that exact master SHA and remain preserved. Protected refs: `master` and `poc/openiddict-dotnet11`. The previous 40/27/12 snapshot is superseded. README, roadmap, status, branch inventory and Issue #57 are synchronized in stacked PR #115; P0-07 remains Partial until the changes reach master and exact-master docs validation passes.

The 120-criterion provisional classification is **54 Completed / 11 Partial / 55 Pending**; Phase 0 is **6/3/0**. No percentages are published. The earlier 54/6/48 and Phase 0 7/1/0 counts are superseded; P0-07's inventory synchronization is not yet integrated on master.


## Project-memory and accepted-decision reconciliation — 2026-12-31

The audit compared PROJECT_MEMORY.md with ADR-001 through ADR-008, the Account Security Lifecycle Policy (SEC-01–SEC-14), account-linking/provider-preference policy documents, roadmap criteria and current source. The resulting crosswalk is in [the decision reconciliation](audits/2026-12-31-project-memory-decision-reconciliation.md).

Phase B source/test traceability for P0-01–P0-08, P1-01a–P1-19, P2-01–P2-11e and P3-01–P3-13c is recorded in the [current-state audit](audits/2026-12-29-current-state-audit.md). The mapping distinguishes source presence from focused test coverage and ties the executed suite evidence to exact code SHA 61ea5f14af2a70511f75a8a32e5eeb463b6b862e / run #912.

- Added P0-08 (Partial) for the accepted Aspire/Docker DEV environment; AppHost configuration exists, but actual AppHost container execution is not evidenced by run #912.
- Added P1-19 (Completed) for the five-minute JWT access-token lifetime configured in Program.cs. Added P2-11a–P2-11e for central issuer-owned identity linking, unlink/re-link, user sign-in preferences, recovery and profile-claim refresh. P2-11b is Partial because tombstone persistence/denial exists but the full user-facing lifecycle does not. The BFF consumer-local link flow remains a separate P4 capability.
- Added P3-13a–P3-13c for Account suspension/reactivation, session/grant revocation on suspension and Administrator-role revocation. P3-13a is Pending; P3-13b/P3-13c are Partial because current request-time status/role checks exist but full session/grant revocation does not.
- Corrected P5-03/P5-04 to the owner-decided two-year security/administration audit retention. Added P5-15/P5-16 for one-year access-log retention and its validation. The 180-day refresh-history and 90-day token-entry cleanup policies remain distinct.
- The memory's N+1 note remains a proposal associated with open PR #68, not an adopted Auth-Gateway-specific requirement.
- New provisional totals: 120 criteria — 54 Completed / 11 Partial / 55 Pending. Phase 0 6/3/0; Phase 1 19/1/1; Phase 2 7/1/7; Phase 3 10/2/3; Phase 5 0/3/15. No percentages.

P0-07 remains Partial until the corrected 41/28/12 inventory snapshot is integrated into master and validated on the exact post-merge SHA. No product implementation or production operation is part of this documentation reconciliation.
