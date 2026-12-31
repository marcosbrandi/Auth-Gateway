# Auth-Gateway — Project Status

**Last reconciled:** 2026-12-31  
**Authoritative implementation branch:** `master` at `933777a1af401d76bc7cb84f0112df279f8f9870`  
**Adopted shared governance:** Repo-Governance v1.5.0, exact commit `40defd73fb4fbb11e5aa0f53969fd5989dab745b`  
**Canonical tracker:** [Issue #57](https://github.com/marcosbrandi/Auth-Gateway/issues/57)

## Latest verified master maintenance — 2026-12-31

- [PR #94](https://github.com/marcosbrandi/Auth-Gateway/pull/94) was squash-merged at `6d3fa6cfa62e5fb0beace3256390a5c97d881b2f`. Exact post-merge `Validate master` [run #911](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52877647304) succeeded on that SHA. Automated merged-branch cleanup [run #203](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52877891976) succeeded and the source branch `fix/yamldotnet-18.1.2-apphost-advisory` was confirmed absent.
- [PR #95](https://github.com/marcosbrandi/Auth-Gateway/pull/95) was squash-merged at `61ea5f14af2a70511f75a8a32e5eeb463b6b862e`. Exact post-merge `Validate master` [run #912](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52877995301) succeeded: PostgreSQL 17, Release restore/build, BFF 32/32, Issuer 64/64, BFF PostgreSQL 24/24 (120 passed, zero failed/skipped) and Issuer Docker build. Automated cleanup [run #204](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52878243929) succeeded; `fix/efcore-obsolete-api-and-test-nullability` was confirmed absent.
- The successful combined master build no longer reports the YamlDotNet `NU1903`, EF Core `CS0618` or test nullability `CS8604` warnings. No warning suppression was introduced.
- Live inventory after PR #93 cleanup: 34 refs, 24 open PRs and 9 refs without an open PR. All nine unmatched refs were compared against `933777a1af401d76bc7cb84f0112df279f8f9870` and remain preserved. `master` and `poc/openiddict-dotnet11` are the protected refs reported by GitHub.
- PR #93 merged at `933777a1af401d76bc7cb84f0112df279f8f9870`; exact post-merge docs-only validation [#914](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52878843540) passed, and automated cleanup [#206](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52878905139) removed its source branch. Issue #57 now records the current master SHA and live inventory. **P0-07 remains Pending** until the final synchronization in PR #96 is merged and its exact post-merge validation succeeds. PR #92 remains open/Draft as a duplicate proposal; no closure was performed.

## Canonical audit/alignment integration — 2026-12-31

- PR #93 merged at `933777a1af401d76bc7cb84f0112df279f8f9870`; exact post-merge `Validate master` run #914 passed Markdown-link and docs-only validation. .NET and Docker were correctly skipped for this documentation-only merge.
- Automated merged-branch cleanup run #206 succeeded; `docs/consolidated-audit-alignment-plan` was confirmed absent.
- Issue #57 now identifies the same current master SHA, P0-07 completion, and the live 34-ref / 24-open-PR / 9-unmatched-branch inventory.
- P0-07 remains Pending on current master. The 108-criterion inventory is 51 Completed / 8 Partial / 49 Pending; Phase 0 is 7 Completed / 0 Partial / 1 Pending. PR #96 proposes the final transition to 52/8/48 after merge and exact post-merge validation. Percentages remain omitted pending criterion-level evidence review.
- The latest full product suite remains run #912 on code-bearing SHA `61ea5f14af2a70511f75a8a32e5eeb463b6b862e` (120/120 tests and Docker); current SHA `933777a1af401d76bc7cb84f0112df279f8f9870` adds documentation only and passed docs-only validation #914.

## Current implementation

The audited `master` branch contains an integrated .NET 11/OpenIddict OIDC issuer, generic upstream OIDC Identity Provider adapter, provider/client administration flows, central account/session/token lifecycle, PostgreSQL persistence and the `AuthGateway.Bff` runtime with an EF Core session-store adapter.

The BFF runtime includes Authorization Code + PKCE, consumer-owned identity provisioning, an explicit authenticated one-time consumer-local identity-linking transaction (through `IAccountLinkingService`), durable protected sessions, database-backed refresh coordination, CSRF protection, local logout and consumer-side Back-Channel Logout reception/replay protection. This is distinct from the central Auth-Gateway Account/ExternalIdentity link/unlink and recovery lifecycle, which remains unimplemented.

These are implementation statements, not production-readiness claims. The full solution suite was executed successfully against the exact current master SHA in run #52853103779, as recorded below; this validates the workflow's 120 tests, not independent protocol/security assurance or production operations.

## Validation evidence and limits

- Full current-master validation [#52853103779](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52853103779) passed on exact `master` SHA `aead010f0797fc9750229ea8a6c3970a0564f342`. Job `validate` succeeded; PostgreSQL 17 was healthy; 266 Markdown links across 63 files passed; .NET SDK was selected from `global.json`; Release restore/build/tests and Issuer Docker image build passed.
- Test results: BFF 32/32, BFF PostgreSQL 24/24, Issuer 64/64 — 120 passed, 0 failed, 0 skipped. Migration tests are included in the PostgreSQL-backed Issuer suite; the workflow has no separate migration step. The Docker image was built locally without push/publication.
- Non-blocking warnings from the successful master run: obsolete `FromSqlInterpolated` in `IssuerEndpoints.cs:934`, possible nullable test reference in a test at line 739, and `NU1903` for YamlDotNet 18.1.0 (`GHSA-r5w3-c3gf-w53h`). Draft remediation PR [#94](https://github.com/marcosbrandi/Auth-Gateway/pull/94) pins patched YamlDotNet 18.1.2; exact-head run [#52856701970](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52856701970) passed locked restore, Release build, 120/120 tests and Docker build with no `NU1903`/YamlDotNet warning. The advisory remains present on `master` until PR #94 is reviewed and merged; obsolete `FromSqlInterpolated` and possible nullable-test warnings remain open.
- Documentation-only exact-head checks on the audit/alignment PR validate Markdown links and documentation scope only; .NET build/tests and Docker are skipped by the changed-file policy. The workflow also supports `workflow_dispatch` with optional `validation_sha` and provisions PostgreSQL 17 for the full solution test path.

## Current limitations and open gates

### Issuer and upstream Identity Providers

- Deterministic provider URI/DNS regression tests for mixed answers, rebinding and localhost/private resolution remain proposed in [PR #50](https://github.com/marcosbrandi/Auth-Gateway/pull/50); they are not integrated.
- Independent OIDC protocol/security review has not been completed.
- The initial production provider set has not been selected and operationally validated.
- Issuer-side Back-Channel Logout delivery is incomplete: durable pending intents exist, but protected Logout Token materialization with recoverable `sid`, durable attempt/outcome tracking, HTTP sender, acknowledgement, retry/dead-letter and complete sign-out-everywhere fan-out are not implemented.

### Retention and operations

- The daily OpenIddict token-entry cleanup worker is integrated: 02:00 UTC default schedule, PostgreSQL advisory lock, 90-day token-creation-age cutoff and maximum 500 orphan associations per invocation.
- The separate 180-day refresh-history and 365-day security-audit purge jobs and their PostgreSQL boundary/idempotency tests are absent.
- Telemetry exporters, actionable alerts, production endpoint/network validation, secret/certificate/Data Protection key lifecycle validation and consumer/production operational drills remain open.

### Consumer BFF distribution

- The BFF implementation and EF Core adapter are integrated, but the public API is not frozen and no supported NuGet package is published.
- Reusable Blazor components and `AuthGateway.Templates` are not implemented.
- Consumer adoption must be validated through consumer-owned PRs; no consumer cutover is claimed.

### Other Providers and release

- The broader non-identity **Other Providers** platform is not implemented. It remains distinct from OIDC Identity Provider federation.
- The provisional roadmap inventory classifies P2-04 as Partial because connect-time DNS pinning is implemented but direct deterministic connect-callback tests are not integrated (P2-08 / PR #50 remains Pending). P3-06 and P3-07 are Partial pending criterion-specific tests for secret rotation disclosure and verifier-only persistence. P5-13a is Partial: backup/restore procedures are documented, but an incident-response procedure is not present in the checked operations documentation. P6-11 is Partial and P6-02b Pending because the integrated administration UI does not present separate Identity Providers and Other Providers categories. Candidate counts are 51 Completed, 8 Partial and 49 Pending (108 total); Phase 1 is 18 Completed, 1 Partial and 1 Pending; Phase 2 is 6 Completed, 1 Partial and 3 Pending. Percentages remain omitted pending criterion-level evidence review.
- ADR-005 remains Proposed; no production deployment topology or production-readiness approval is claimed.
- No production migration execution, package publication, deployment or production consumer cutover is claimed.

## Current audit and documentation alignment

- Draft [PR #93](https://github.com/marcosbrandi/Auth-Gateway/pull/93) is the current audit/alignment candidate. It contains the consolidated current-state audit, a 108-criterion roadmap inventory, architecture overview correction, canonical ADR index and synchronized project documents. Its exact-head documentation validation and current PR revision are tracked in [issue #57](https://github.com/marcosbrandi/Auth-Gateway/issues/57). It remains unmerged and Draft pending final evidence review.
- Draft [PR #92](https://github.com/marcosbrandi/Auth-Gateway/pull/92) remains a duplicate proposal with overlapping audit paths. It has not been closed.
- [PR #45](https://github.com/marcosbrandi/Auth-Gateway/pull/45) and stacked Draft [PR #56](https://github.com/marcosbrandi/Auth-Gateway/pull/56) are documentation/design proposals for issuer-side Back-Channel Logout delivery and recovery, not integrated implementation.
- [PR #50](https://github.com/marcosbrandi/Auth-Gateway/pull/50) proposes provider URI/DNS adversarial regression tests and remains unmerged.
- [PR #94](https://github.com/marcosbrandi/Auth-Gateway/pull/94) is a separate Draft dependency remediation for YamlDotNet 18.1.2. Exact-head full CI run #52856701970 passed with no NU1903 warning, but the fix is not on master until the PR is reviewed and merged.
- [PR #95](https://github.com/marcosbrandi/Auth-Gateway/pull/95) separately removes the obsolete EF Core raw-SQL API and nullable test warning. Exact-head full CI [#52857333808](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52857333808) passed 120/120 tests and Docker; both targeted compiler warnings are absent. The separate YamlDotNet NU1903 warning remains until PR #94 is integrated.
- PR #68's batch-query/N+1 rule remains proposed and is not part of the audited master baseline.

## Branch lifecycle

Repo-Governance v1.5.0 is adopted by exact SHA. Auth-Gateway's local cleanup workflows are the operative implementation for that pinned baseline. The live branch list was rechecked on 2026-12-30 after PR #94 opened, against current master `aead010...`: 37 refs (1 `master`, 27 associated with open PRs and 9 without an open PR). All nine no-open-PR branches were individually compared with current master and remain preserved; none is approved for deletion. The branch API reports `master` and `poc/openiddict-dotnet11` as protected, with the other 33 refs reported unprotected. The active `master protection` ruleset blocks deletion and force-push, requires a PR and status check `validate` (strict mode disabled), but its approval threshold is zero; code-owner review, last-push approval and review-thread resolution are not required. No bypass actors are configured. The active POC ruleset blocks deletion and force-push with no bypass actors. See the [remote branch inventory](branch-inventory-2026-12-29.md) for the prior full classification and the PR #94 addendum; the newly added PR branch is retained while the PR is open. Recheck exact heads, ahead/behind values and protection before any future lifecycle decision. Recheck PR associations, protection and exact post-merge validation before any future lifecycle decision. Never delete branches manually; cleanup is workflow-driven and requires the exact validated merge SHA.

## Canonical navigation

- [Detailed roadmap](project-roadmap.md) — provisional candidate acceptance criteria and execution queue.
- [Project history](project-history.md) — completed milestones and one-off actions.
- [Decision index](decisions/README.md) — all ADRs and their status.
- [Architecture overview](architecture/overview.md) — implemented architecture and planned boundaries.
- [Consolidated current-state audit](audits/2026-12-29-current-state-audit.md).
- [Alignment execution plan](audits/2026-12-29-alignment-execution-plan.md).
- [Tracking issue #57](https://github.com/marcosbrandi/Auth-Gateway/issues/57).



## Audit/alignment candidate refresh — 2026-12-30

- Draft PR #93 is the current documentation/audit candidate. Its current branch head and exact-head documentation validation are tracked in [issue #57](https://github.com/marcosbrandi/Auth-Gateway/issues/57); the PR remains unmerged and Draft pending completion of the evidence review.
- Historical snapshot superseded by the current roadmap: the initial 108-criterion classification was 53 Completed / 5 Partial / 50 Pending. After P1-17 passed run #52853103779 and P2-04 was conservatively reclassified to Partial for missing direct DNS connect-callback tests, the current provisional counts are 51 Completed / 8 Partial / 49 Pending. Criterion-level evidence review remains incomplete and percentages remain omitted.
- The roadmap documents `P4-13` as intentionally unused: the former Phase 4 package-publication item is tracked as `P7-02` after the public API freeze gate. P4-14 through P4-16 retain their original identifiers; no active criterion is missing.
- Current-master full .NET/PostgreSQL validation, criterion-by-criterion evidence review, independent protocol/security review and operational readiness remain separate open gates. Documentation-only CI does not close them.


## Latest audit candidate evidence — 2026-12-30

- PR #93 head `07c10b8d9ca3b5622e7b6fcc00b6347ea1c33b3f` passed exact-head documentation validation [#52837947893](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52837947893). Markdown-link and docs-only checks passed; .NET build/tests and Docker were skipped.
- This validates only the proposed documentation revision. Current-master full .NET/PostgreSQL validation remains Pending (P1-17).
- Issue #57 and PR #93 description contain the current evidence boundary. The 108 candidate criteria remain provisional; P4-13 is documented as intentionally unused with package publication tracked under P7-02. No progress percentages are published.


## Current-master full-suite validation — 2026-12-30

- P1-17 is **Completed** for authoritative `master` SHA `aead010f0797fc9750229ea8a6c3970a0564f342`.
- `Validate master` workflow run [#52853103779](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52853103779) completed successfully on 2026-12-30. The exact checkout was the current master SHA above; `validation_sha` was left blank so the workflow resolved the live `master` ref.
- Job `validate` (job ID `163615478717`) succeeded. PostgreSQL 17 initialized and became healthy; Markdown-link verification checked 266 links across 63 files; .NET SDK setup used `global.json`; Release restore/build/tests passed; and the Issuer Docker image built successfully. Containers shut down successfully.
- Test results: `AuthGateway.Bff.Tests` 32/32, `AuthGateway.Bff.PostgreSql.Tests` 24/24, and `AuthGateway.Issuer.Tests` 64/64 — **120 passed, 0 failed, 0 skipped**. PostgreSQL integration coverage includes the migration tests; the workflow has no separate migration step. Docker was built locally on the runner; no image push/publication occurred.
- Expected skips: explicit SHA-input validation (blank input), alternate .NET setup (SDK resolved from `global.json`) and docs-only validation (full source scope selected). No required step failed.
- Non-blocking warnings: obsolete `FromSqlInterpolated` usage in `IssuerEndpoints.cs:934`; possible null reference in a test at line 739; and `NU1903` for YamlDotNet 18.1.0 referenced by AppHost, reporting `GHSA-r5w3-c3gf-w53h`. The workflow succeeded, but the dependency advisory remains a separate triage item; this record does not claim it is fixed.
- This closes the current-master full-suite gate only. It does not complete the independent protocol/security review (P1-18/P7-08a), production operational gates, criterion-by-criterion evidence review, or overall audit/alignment work.
