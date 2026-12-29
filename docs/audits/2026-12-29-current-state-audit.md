# Auth-Gateway — Consolidated Current-State Audit

**Audit date:** 2026-12-29  
**Repository:** `marcosbrandi/Auth-Gateway`  
**Authoritative implementation ref:** `master`  
**Exact implementation SHA:** `aead010f0797fc9750229ea8a6c3970a0564f342`  
**Adopted shared governance:** Repo-Governance `v1.5.0`, exact SHA `40defd73fb4fbb11e5aa0f53969fd5989dab745b`  
**Tracking issue:** [#57 — Project roadmap and progress tracking](https://github.com/marcosbrandi/Auth-Gateway/issues/57)  
**Audit state:** Evidence-based review in progress; this record distinguishes verified findings from remaining work. It is not a production-readiness or independent security certification.

## 1. Executive assessment

The current `master` contains an integrated .NET 11/OpenIddict issuer, dynamic OIDC provider federation and credentialing portal, token-entry/session/grant association lifecycle, and reusable BFF implementation with EF Core persistence adapter. The main code paths have automated tests, including PostgreSQL-backed BFF and migration suites. The issuer/BFF are not declared production-ready; the BFF package is not published and its public API is not frozen.

The immediate issue is documentation drift. The latest validated `master` is `aead010f...`, but several canonical documents still describe `7f502ac...` or older repository snapshots. The README and issue #57 still present the old 51-branch inventory as current, while the live GitHub branch API returned 33 refs and 23 open PRs on the audit date. The architecture overview still labels itself as a target foundation with no production implementation, contradicting integrated issuer and BFF code.

No product code change is proposed by this audit. The required alignment is primarily documentary, but the technical inventory must remain traceable to source, tests, exact-SHA CI and explicit operational limitations.

## 2. Method, evidence rules and scope

The audit follows the adopted [Roadmap-to-Codebase Reconciliation](https://github.com/marcosbrandi/Repo-Governance/blob/40defd73fb4fbb11e5aa0f53969fd5989dab745b/docs/governance/ROADMAP-CODEBASE-RECONCILIATION.md), [Roadmap Maintenance](https://github.com/marcosbrandi/Repo-Governance/blob/40defd73fb4fbb11e5aa0f53969fd5989dab745b/docs/governance/ROADMAP-MAINTENANCE.md), and [Project Documentation Standard](https://github.com/marcosbrandi/Repo-Governance/blob/40defd73fb4fbb11e5aa0f53969fd5989dab745b/docs/governance/PROJECT-DOCUMENTATION-STANDARD.md).

Evidence inspected:
- Live GitHub repository, default branch, exact branch refs, open/closed PR collections, tracking issue and Actions runs.
- Source and tests at exact `master` SHA `aead010f0797fc9750229ea8a6c3970a0564f342`.
- Project README, roadmap, status, memory, history, architecture overview, shared-governance adoption record, ADRs, security review and operational retention guides.
- Exact-SHA validation runs `52196594283`, `52335286160` and current-master documentation validation `52625586895`.

Status vocabulary in this report:
- **Implemented:** relevant source/configuration exists and the behavior is represented in the codebase.
- **Integrated:** merged into the authoritative `master`.
- **Validated:** appropriate automated validation passed on the exact relevant SHA. This does not imply production operations.
- **Proposed / in progress:** open PR, draft, branch-only work or incomplete acceptance criteria.
- **Operationally gated:** implementation exists but required deployment, key-management, recovery, monitoring or independent review evidence is outstanding.

A green PR check is not integration evidence. A successful build is not a runtime, external-provider or production drill. Open PR work is not counted as integrated delivery.

## 3. Authoritative repository snapshot

| Item | Verified state |
|---|---|
| Default/integration branch | `master` |
| Exact HEAD | `aead010f0797fc9750229ea8a6c3970a0564f342` |
| Latest change | PR #91, `docs/ci: reconcile validated branch cleanup lifecycle` |
| PR #91 merge commit | `aead010f0797fc9750229ea8a6c3970a0564f342` |
| Post-merge validation | [Run #52625586895](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52625586895), success |
| Validation scope | Markdown links and docs-only validation; .NET build/tests and Docker image build were skipped because the change was documentation/workflow-only |
| Open PRs | 23 |
| Remote branches | 33 |
| Protected branches reported by branch API | `master`, `poc/openiddict-dotnet11` |
| Adopted governance | v1.5.0, exact SHA `40defd73fb4fbb11e5aa0f53969fd5989dab745b` |

PR #91 changed `.github/workflows/cleanup-merged-branches.yml`, `PROJECT_MEMORY.md`, `docs/governance/LOCAL-BRANCH-CLEANUP.md`, `docs/project-roadmap.md` and `docs/project-status.md`. It did not reconcile the README, architecture overview, adoption mapping, issue #57 or all branch inventory references. Its exact-master validation is documentation-only and must not be presented as a fresh product build/test.

## 4. Subsystem audit

### 4.1 OIDC issuer and central session

**Status:** Implemented, integrated and validated by the existing issuer test suite and exact-merge validation evidence.

Evidence inspected:
- `src/AuthGateway.Issuer/Program.cs`, `IssuerEndpoints.cs`, `CentralSession.cs`.
- `src/AuthGateway.Domain/Entities.cs` and `src/AuthGateway.Infrastructure/AuthGatewayDbContext.cs`.
- `tests/AuthGateway.Issuer.Tests/IssuerTests.cs`, `TokenFlowTests.cs` and `AdminTests.cs`.
- PR #63 merge commit `6356905643825dbff99f86ee20627ac1506be0d0`; exact post-merge [Validate master #52196594283](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52196594283) passed Markdown links, .NET build/tests and Issuer Docker image build.

Verified behavior includes OIDC Authorization Code + PKCE, discovery/JWKS, hosted login, central OP session persistence, session idle/absolute lifetime checks, authorization/token flows, refresh rotation/replay handling, userinfo and RP-initiated logout. Central session identifiers are stored hashed in the database; session creation records authentication events and provider/identity dependencies.

**Remaining gates:** independent protocol/security review, deployment-specific configuration, production key-ring provisioning/rotation and operational drills. Do not equate test-host coverage with production readiness.

### 4.2 Upstream OIDC provider federation and SSRF controls

**Status:** Generic OIDC provider adapter and provider lifecycle are integrated; production provider selection and operational validation remain.

Evidence inspected:
- `src/AuthGateway.Issuer/ProviderEndpoints.cs`, `ProviderAdapter.cs` and `Program.cs`.
- `tests/AuthGateway.Issuer.Tests/ProviderTests.cs`.
- Open PR #50 adds connect-time DNS/SSRF boundary tests and remains unmerged.

The current implementation validates issuer/discovery metadata and advertised endpoints, disables redirects, uses bounded HTTP timeouts, revalidates resolved addresses at connect time, and binds external identity to exact issuer/subject rather than email. Provider availability is intersected across global state, client policy and linked user identity. Secrets are protected at rest and are not returned by read paths.

**Remaining gates:** review current DNS/connect-time test coverage on PR #50 after integration; validate real upstream providers and their operational configuration; verify key-ring recovery for encrypted provider secrets. Do not describe the open PR #50 tests as integrated.

### 4.3 Client registry, credentialing and administration

**Status:** Implemented and integrated; operational validation remains.

Evidence inspected:
- `src/AuthGateway.Issuer/AdminEndpoints.cs`, `IssuerEndpoints.cs`, domain entities and persistence mappings.
- `tests/AuthGateway.Issuer.Tests/AdminTests.cs`.

The administration portal includes administrator bootstrap, client registration request/approval/rejection/block/unblock, secret rotation, client provider policy and provider test-before-enable flow. Critical operations require recent authentication, antiforgery validation and audit recording. Client types and environment boundaries are represented in the domain model.

**Remaining gates:** operational bootstrap-secret handling, production secret rotation and recovery procedures, migration execution planning, and broader independent security review.

### 4.4 Account and external identity lifecycle

**Status:** Implemented and integrated; validate the complete acceptance map during the final test/ADR pass.

Evidence inspected:
- `Entities.cs`, `AuthGatewayDbContext.cs`, `ProviderEndpoints.cs`, `CentralSession.cs`.
- `ProviderTests.cs`, `AdminTests.cs` and identity-related architecture/decision records.

The model separates local accounts, provider instances, exact external identity namespace/subject, link events and authentication dependencies. The provider callback uses exact `(iss, sub)` identity and does not merge accounts by email. Disabled/unlinked identity states and tombstone expiry are represented.

**Remaining verification:** finish mapping every lifecycle transition and concurrency/integrity invariant to a focused test and the applicable architecture/ADR contract. This audit has not yet completed a line-by-line review of every identity-link endpoint and persistence constraint.

### 4.5 Token entries, sessions, grants and refresh families

**Status:** ADR-006 implemented, integrated and validated.

Evidence inspected:
- `TokenEntryAssociationHandler.cs`, `TokenEntryAssociationCleanupService.cs`, `TokenEntryAssociationCleanupWorker.cs`, `CentralSession.cs`, `IssuerEndpoints.cs`.
- `ADR-006-token-entry-session-association.md`.
- PR #63 exact merge-SHA run [#52196594283](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52196594283), success.

The implementation associates OpenIddict token-entry IDs with internal OP sessions and client grants, scopes refresh families to session/resource context, revokes the implicated family on replay, scopes app-only logout, checks persisted session liveness on refresh, and fails closed on missing/mismatched association context. The current issuer sets one resource per client; multi-resource issuance is not implemented.

The daily token-entry cleanup worker defaults to 02:00 UTC, uses a PostgreSQL advisory lock, a 90-day token-creation-age cutoff and a maximum batch of 500 orphan associations. The 90-day cutoff is based on token creation, not 90 days after late revocation.

**Not implemented:** separate 180-day refresh-history purge and 365-day security-audit purge jobs. Their approved retention policy is not evidence of executable purge behavior.

### 4.6 Reusable BFF and EF Core persistence adapter

**Status:** Implementation integrated; automated validation exists; package release and consumer adoption remain open.

Evidence inspected:
- `src/AuthGateway.Bff/Extensions.cs`, `TokenService.cs`, `SessionStore.cs`, `BackchannelLogout.cs`, `HealthChecks.cs`.
- `src/AuthGateway.Bff.EntityFrameworkCore/EfBffSessionStore.cs`.
- `tests/AuthGateway.Bff.Tests/BffTests.cs`, `BffReadinessTests.cs`, `tests/AuthGateway.Bff.PostgreSql.Tests/PostgreSqlSessionStoreTests.cs` and `PostgreSqlCoordinatedBackupTests.cs`.
- PR #62 migration-chain fix exact merge-SHA [run #52335286160](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52335286160), success; PR #63 validation [run #52196594283](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52196594283), success.

The BFF uses Authorization Code + PKCE, an opaque browser handle, protected ticket payloads, durable consumer-owned persistence, refresh lease/fencing, fail-closed handling of ambiguous refresh dispatch, client/issuer/session-scoped Back-Channel Logout reception, bounded cleanup APIs and opt-in readiness checks. The EF adapter uses a dedicated context/schema and leaves schema migration ownership with the consumer.

**Not delivered:** published NuGet package, frozen public API, `AuthGateway.Templates`, reusable Blazor component, consumer cutover. Consumer-owned rate limiting/network exposure, secret/certificate lifecycle, schema migration, backup/restore drills, telemetry and alerts remain operational responsibilities.

### 4.7 Retention and background processing

**Status:** Bounded BFF cleanup APIs and issuer token-entry cleanup worker are implemented; retention purge scope is incomplete.

Evidence:
- `TokenEntryAssociationCleanupWorker.cs` and `TokenEntryAssociationCleanupService.cs`.
- `docs/operations/issuer-token-entry-retention.md`.
- `docs/operations/bff-session-retention.md`.

The issuer worker is PostgreSQL-only and uses an advisory lock. BFF cleanup is an explicit consumer-invoked bounded operation; the library does not create a scheduler or hosted worker for consumer session cleanup. Do not conflate these two cleanup responsibilities.

**Open:** 180-day refresh history and 365-day security audit purges; consumer-owned cadence/alerting for BFF cleanup; operational evidence for execution and recovery.

### 4.8 Back-Channel Logout delivery

**Status:** BFF receiver integrated; issuer-side durable delivery/outbox not implemented.

Evidence:
- `src/AuthGateway.Bff/BackchannelLogout.cs` validates the Logout Token and applies scoped replay/session revocation.
- `src/AuthGateway.Domain/Entities.cs` includes delivery/outbox-related domain entities; their presence alone does not establish a complete delivery worker.
- Open PR #45 is a design proposal; Draft PR #56 is stacked on #45 and proposes operational recovery. Both are unmerged. PR #56's current head does not have exact-head validation evidence recorded in the current status snapshot.

**Required before implementation:** owner decision on the outstanding payload-retention boundary and delivery contract, idempotency/retry/dead-letter semantics, bounded retention, operational recovery and exact-head tests. Do not treat the design PRs as implementation.

### 4.9 Other Providers direction

**Status:** Proposed, not integrated as a generic multi-category provider contract.

Open PR #42 and Draft PR #44 describe an extensible/multi-category provider direction and future Other Providers requirement. These are open proposals. The current source adapter is generic OIDC upstream identity federation; it is not a completed generic integration framework for arbitrary provider categories.

### 4.10 Live UI updates

**Status:** SSE decision accepted; no SSE endpoint is required or claimed implemented.

`docs/decisions/ADR-008-live-ui-updates-sse.md` adopts SSE exclusively for future one-way server-to-browser updates and rejects SignalR as fallback. Current UI and OIDC request/response paths remain HTTP. This is an architectural constraint, not a delivered live-update feature.

## 5. CI and validation evidence

| Evidence | Exact SHA / scope | Result | Interpretation |
|---|---|---|---|
| PR #63 post-merge [#52196594283](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52196594283) | `6356905643825dbff99f86ee20627ac1506be0d0` | Success | Markdown links, .NET build/tests, Issuer Docker build |
| PR #62 post-merge [#52335286160](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52335286160) | `a98049fbfecf934fd778b9f2f1c6fe0299c712d1` | Success | Migration correction and product validation |
| PR #91 post-merge [#52625586895](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52625586895) | `aead010f0797fc9750229ea8a6c3970a0564f342` | Success | Docs-only: Markdown links/docs checks; .NET and Docker skipped |
| Scheduled reviewed cleanup [#52629028664](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52629028664) | `aead010f0797fc9750229ea8a6c3970a0564f342` | Success | Cleanup workflow execution; not product validation |

The latest exact-master run is intentionally docs-only. It does not refresh product build/test evidence. The most recent cited product build/test evidence remains tied to the earlier code merge SHAs above. No production migration, deployment, package publication, consumer cutover or independent penetration test is evidenced by these runs.

## 6. Pull-request and branch inventory

### 6.1 Open pull requests — 23

All listed PRs remain proposed/in review and are excluded from integrated delivery:

| PR | Branch | Scope |
|---:|---|---|
| #68 | `chore/record-batch-query-rule` | Batch-query/N+1 documentation rule |
| #59 (Draft) | `test/issuer-openiddict-postgres-atomicity` | PostgreSQL/OpenIddict atomicity characterization |
| #56 (Draft; stacked on #45) | `docs/bcl-operational-recovery` | BCL operational recovery design |
| #55 | `dependabot/nuget/src/AuthGateway.Issuer/Microsoft.IdentityModel.JsonWebTokens-8.25.0` | Dependency update |
| #54 | `dependabot/nuget/src/AuthGateway.Infrastructure/multi-2bc1b6e7e3` | Dependency update |
| #53 | `dependabot/nuget/src/AuthGateway.Infrastructure/Microsoft.Bcl.Cryptography-11.0.1` | Dependency update |
| #52 | `dependabot/nuget/src/AuthGateway.AppHost/Aspire.Hosting.PostgreSQL-17.0.2` | Dependency update |
| #51 | `dependabot/nuget/src/AuthGateway.AppHost/Aspire.Hosting.AppHost-17.0.2` | Dependency update |
| #50 | `test/provider-uri-policy-connect-boundary` | Connect-time SSRF tests |
| #49 | `test/assert-oidc-sid-session-correlation` | ID-token sid/session correlation tests |
| #45 | `docs/backchannel-logout-delivery-design` | Durable issuer BCL delivery design |
| #44 (Draft) | `docs/other-providers-future-requirement` | Future Other Providers requirement |
| #42 (Draft) | `docs/multi-category-provider-platform` | Multi-category provider direction |
| #41 | `test/isolate-bff-ef-store-postgres-schema` | PostgreSQL test schema isolation |
| #40 | `docs/bff-threat-model-code-reconciliation` | BFF threat-model/code reconciliation |
| #39 | `docs/bff-threat-model-and-key-requirements` | BFF threat model and key requirements |
| #38 | `docs/reconcile-project-status-2026-12-16` | Older project-status reconciliation |
| #37 | `docs/security-review-pr32-merged-status` | Security review status correction |
| #36 | `test/bff-container-coordinated-backup-restore` | Coordinated PostgreSQL/Data Protection restore |
| #35 (Draft) | `test/bff-container-validation-harness` | Multi-container validation harness |
| #34 | `docs/record-pr33-merge-2026-12-16` | Historical merge/validation record |
| #30 | `ops/bff-postgresql-validation-plan-2026-12-15` | BFF PostgreSQL validation plan |
| #29 | `docs/record-pr28-merge-2026-12-15` | Historical merge record |

### 6.2 Remaining live refs outside open PRs — 10

The live branch API returned 33 refs total. The remaining ten after the 23 open-PR branches are:

| Ref | Classification | Treatment |
|---|---|---|
| `master` | Default/protected integration branch | Retain |
| `poc/openiddict-dotnet11` | Protected POC integration branch | Retain |
| `docs/roadmap-2026-12-19` | Closed-unmerged PR #58 branch; owner-retained | Retain |
| `fix/poc-security-hardening` | Historical POC branch associated with PR #4 merged into POC target | Retain pending explicit POC disposition |
| `fix/consumer-sample-ci` | Standalone/unmatched branch in current open-PR set | Retain pending ownership and usage review |
| `poc/consumer-sample` | POC reference | Retain |
| `poc/openiddict-dotnet10` | POC reference | Retain |
| `test/bff-container-certificate-rollover` | Standalone test reference | Retain pending test disposition |
| `test/bff-container-crash-recovery` | Standalone test reference | Retain pending test disposition |
| `test/bff-container-refresh-concurrency` | Standalone test reference | Retain pending test disposition |

Branches for closed-unmerged PRs #31 and #64 are not present in the live branch API; their removal was previously recorded through the reviewed automated cleanup workflow. PR #58 remains open as a remote ref despite being closed without merge. The branch API marks `master` and `poc/openiddict-dotnet11` protected.

**No branch is authorized for deletion by this audit.** Age, naming or a historical merge alone is not sufficient. Any later cleanup must use the adopted automated lifecycle and exact-SHA eligibility checks.

## 7. Documentation conformance findings

| Artifact | Finding | Required correction |
|---|---|---|
| `README.md` | Current delivery table says 51 refs; baseline prose and branch lifecycle snapshot do not match live 33 refs. README is ~35 KB and contains excessive implementation/history detail for the front door. | Rewrite as concise current overview; remove stale counts and chronology; link to canonical roadmap/history/status/audit. |
| `docs/project-status.md` | Baseline remains `7f502ac...`; it includes long historical snapshots, so it is not a replaceable current snapshot. | Replace opening/current body with current `aead010...` snapshot; move dated historical events to project history; preserve evidence. |
| `docs/project-roadmap.md` | Authoritative ref remains `7f502ac...`; phases and workstreams are not yet fully decomposed into atomic acceptance criteria; old activity records remain embedded. | Reconcile ref and phase states; make criteria atomic; keep active/planned work only; link history and audit. Percentages remain omitted. |
| `PROJECT_MEMORY.md` | Current baseline is stale at `7f502ac...`; older historical narrative is mixed into the handoff memory. | Update current handoff and baseline; retain only durable current engineering context and links; move event history to history. |
| `docs/architecture/overview.md` | Header says target architecture foundation and “No production implementation is implied”; multiple components remain described as proposed despite integrated issuer, provider admin and BFF code. | Reframe as current architecture; explicitly separate implemented components, planned Blazor/templates and future delivery. |
| `docs/governance/SHARED-GOVERNANCE.md` | Adoption is correctly v1.5.0, but artifact mapping still labels roadmap as proposed by open PR #58. | Point to `docs/project-roadmap.md` on master; identify issue #57 and this audit/plan. |
| `docs/decisions/README.md` | Missing from current `master` tree. | Add canonical decision index covering all ADRs and status/supersession. |
| `docs/project-history.md` | Exists, but history evidence is duplicated across README, status, roadmap and memory. | Make history the chronological milestone record; remove duplicate narrative from current-state docs. |
| `docs/branch-inventory-2026-12-29.md` | 51-ref snapshot is valid historical evidence, not current. | Preserve the 51-ref record as dated history and append/replace current snapshot with the verified 33-ref inventory, clearly dated. |
| `docs/security/bff-security-review-2026-12-15.md` | Properly labels itself partial static review and lists residual findings; must not be treated as independent assessment. | Preserve qualification; cross-link threat model PRs and operational gates after their status is verified. |
| Retention guides | Correctly distinguish issuer token-entry worker from consumer-owned BFF cleanup; explicitly say 180/365-day purge jobs are not implemented. | Keep this distinction and ensure roadmap/status reflect it. |

The current `docs/decisions` tree contains ADR-001 through ADR-008, including two ADR-006-named files with different topics: responsibility boundary and token-entry/session association. The index must disambiguate them by full filename/title rather than renumbering or renaming accepted records.

## 8. Security and operational limitations

The static BFF review explicitly states that it is not a penetration test, independent assessment or production-readiness approval. Remaining areas include consumer-owned custom backchannel no-redirect behavior, rate limiting and network exposure, reverse-proxy trust, secret/certificate provisioning and rotation, database/schema migration, backup/restore drills, telemetry exporters/retention/alerts, deployment/TLS/security headers, threat modeling, dependency/vulnerability review and independent penetration testing.

Issuer-side durable Back-Channel Logout delivery/outbox is not implemented. Separate refresh-history and security-audit purge jobs are not implemented. BFF package publication, API freeze, templates, Blazor component and consumer adoption are not complete. No production migration execution, deployment, package publication or consumer cutover is evidenced.

## 9. Progress measurement

Phase and overall percentages remain **omitted**. The roadmap does not yet provide a fully audited set of atomic, comparable active acceptance criteria with an evidence-backed Completed/Partial/Pending score. Apply the adopted equal-weight rule only after that decomposition:
- Completed = 1
- Partial = 0.5
- Pending = 0
- Parked, deferred, cancelled and exploratory items excluded
- Overall calculated directly over all active criteria, not by averaging phase percentages
- Record numerator/denominator and round to one decimal place

Do not restore earlier provisional 70%/75% estimates.

## 10. Audit limitations and remaining verification

This is a source-and-document audit, not a full independent code review or production assessment. The following work remains before declaring the repository-wide reconciliation complete:
1. Complete line-by-line review of every endpoint and state transition in account/external identity linking, client consent/assignment and logout/revocation paths.
2. Map every roadmap acceptance item to source, tests, migration/configuration and exact-SHA CI evidence.
3. Inspect all 23 open PR heads and exact-head CI to classify their readiness, dependencies and whether any branch has become stale or superseded. Do not treat open PR evidence as integrated.
4. Confirm the current issue #57 body and README/status/roadmap after the final branch inventory capture; update them only through the alignment PR.
5. Validate all local Markdown links and ensure no historical SHA/count is presented as current.
6. Recalculate progress only after atomic criteria decomposition; otherwise keep percentages absent.

## 11. Required outcome

The audit is complete only when the above remaining verification is closed or explicitly documented as a scoped limitation, the canonical documents agree with the exact implementation ref, issue #57 reflects the same execution queue, and a focused documentation PR passes exact-head and post-merge validation. Merge remains subject to explicit owner authorization.


## 12. Targeted batch-query and repeated persistence-operation review

A targeted code search for database access inside loops found no clear EF Core N+1 query pattern in the reviewed administration listing and provider-policy loops: the relevant redirect, policy, provider, client and audit collections are loaded before in-memory filtering/iteration. This is a limited search, not proof that the entire codebase is free of N+1 behavior.

Two token-revocation paths do perform per-token persistence operations and require a deliberate performance/semantics review:

- `src/AuthGateway.Issuer/IssuerEndpoints.cs`, `RevokeAssociatedTokensAsync`: materializes associated token-entry IDs, then calls `FindByIdAsync` and `TryRevokeAsync` separately for each ID.
- `src/AuthGateway.Issuer/IssuerEndpoints.cs`, broad sign-out-everywhere path: streams `FindBySubjectAsync` results and calls `TryRevokeAsync` once per token.
- `src/AuthGateway.Issuer/AdminEndpoints.cs`, client block path: streams `FindByApplicationIdAsync` results and calls `TryRevokeAsync` once per token.

These are confirmed per-token manager calls, but the audit has not measured their database round-trip count or proven a defect under realistic volumes. They must not be “optimized” by bypassing OpenIddict's supported token-manager semantics without a separate design and tests. The next technical pass should establish the manager/store query behavior, realistic token cardinalities, transaction/consistency requirements and whether a supported set-based revocation path exists. If no safe bulk API exists, document the boundedness/operational limit and retain correctness over an unsafe bulk update.

Open PR #68 records the batch-query/N+1 rule but remains open and unintegrated. Treat it as proposed until merged and validated. This audit finding does not authorize a runtime change.


## 13. Exact live branch-head register

The following table records the branch API snapshot used for the 33-ref classification. Head SHAs are included so the snapshot can be reproduced and compared; a branch's presence does not itself establish integration or cleanup eligibility.

| Branch | Head SHA | Classification |
|---|---|---|
| `chore/record-batch-query-rule` | `287ee4a18de136ce732c3137994c53c4b7de25f4` | Open PR #68 |
| `dependabot/nuget/src/AuthGateway.AppHost/Aspire.Hosting.AppHost-17.0.2` | `1cf769a4be9e1f1a237d5e2858e3f85337da3081` | Open PR #51 |
| `dependabot/nuget/src/AuthGateway.AppHost/Aspire.Hosting.PostgreSQL-17.0.2` | `f81f8f457b9f27f2f95f8fc3c74476b6fa810a92` | Open PR #52 |
| `dependabot/nuget/src/AuthGateway.Infrastructure/Microsoft.Bcl.Cryptography-11.0.1` | `df7b3b530533cc968faa9fc9846661deb095d4b8` | Open PR #53 |
| `dependabot/nuget/src/AuthGateway.Infrastructure/multi-2bc1b6e7e3` | `0fb93fcc4042b29679b55ec66de3fb768865f969` | Open PR #54 |
| `dependabot/nuget/src/AuthGateway.Issuer/Microsoft.IdentityModel.JsonWebTokens-8.25.0` | `ef5cc270b2843f4c9629d9589b57a2dc10cd8dd0` | Open PR #55 |
| `docs/backchannel-logout-delivery-design` | `6d642ca9e02cfd2c59c4dc3cce35fa2aaa56d61d` | Open PR #45 |
| `docs/bcl-operational-recovery` | `b1f127d2c6f5c9364df58430599d092cb856a896` | Draft PR #56, stacked on #45 |
| `docs/bff-threat-model-and-key-requirements` | `1b07d9b082f72a548da4126f085940a9dd408e5f` | Open PR #39 |
| `docs/bff-threat-model-code-reconciliation` | `c507dfd7dc67ac59a7c9c4361828b03b736ca374` | Open PR #40 |
| `docs/multi-category-provider-platform` | `647ea9328b5d7a448634582cfbb5cdf4732dfec3` | Draft PR #42 |
| `docs/other-providers-future-requirement` | `94be08989959c8c3141768bd87e29735592e33ff` | Draft PR #44 |
| `docs/reconcile-project-status-2026-12-16` | `c54cd32409b745ad442d97bf69455428a65bdd10` | Open PR #38 |
| `docs/record-pr28-merge-2026-12-15` | `8a49dacb59e73b5ceb3d9aea2f5904ae153ec5ba` | Open PR #29 |
| `docs/record-pr33-merge-2026-12-16` | `83ed03865481ddeccaf3aed53f42f1153df34edf` | Open PR #34 |
| `docs/roadmap-2026-12-19` | `2dd523618d8ac9097958d1fc2cdcc639fe157af3` | Closed-unmerged PR #58; retained |
| `docs/security-review-pr32-merged-status` | `c77ec487b646e9d0221a07d8e11119ae7f6ed286` | Open PR #37 |
| `fix/consumer-sample-ci` | `5ac700f653fb4bc1af223a29a266d39e6c7823c5` | Standalone/unmatched ref; retain pending review |
| `fix/poc-security-hardening` | `eb731880d5b31163e1dd6d582538a0946a472a14` | Historical POC branch; retain |
| `master` | `aead010f0797fc9750229ea8a6c3970a0564f342` | Default/protected |
| `ops/bff-postgresql-validation-plan-2026-12-15` | `a3419195026e9ac03e5dc0ac5bdba7f333ee46d1` | Open PR #30 |
| `poc/consumer-sample` | `3efa8ed3ce9f47ef8a978fd4fedbb894a3fac586` | POC reference; retain |
| `poc/openiddict-dotnet10` | `fa1a2ddefe979c9453bdb2b7ee101b95bbb4647a` | POC reference; retain |
| `poc/openiddict-dotnet11` | `3210693aee0ec605f98853a91955e4efb0f9eb9b` | Protected POC integration branch; retain |
| `test/assert-oidc-sid-session-correlation` | `b381fcf10a1538107eed714c4a4bafe6f0ba7e40` | Open PR #49 |
| `test/bff-container-certificate-rollover` | `2a1976491eb94851f2745ff1cdd050ad660593cc` | Standalone test ref; retain pending disposition |
| `test/bff-container-coordinated-backup-restore` | `a0eaf89f20eec03fd868234c5d9b1ff9c739786c` | Open PR #36 |
| `test/bff-container-crash-recovery` | `49c36a095178900f29601a7bf3ae2df629875bf2` | Standalone test ref; retain pending disposition |
| `test/bff-container-refresh-concurrency` | `9680f0183767226f0da150eb6142a6d8aa2477d0` | Standalone test ref; retain pending disposition |
| `test/bff-container-validation-harness` | `eee93907ee0ae2423ed7df69b1c8c931910a721b` | Draft PR #35 |
| `test/isolate-bff-ef-store-postgres-schema` | `29db4215f1b100d24cdaa59aeb8663099e3647e7` | Open PR #41 |
| `test/issuer-openiddict-postgres-atomicity` | `d4e6e0a05e2ed5b453fd15acc4802d362db0103a` | Draft PR #59 |
| `test/provider-uri-policy-connect-boundary` | `e14b7c5a928464975ef264a2c07cfc7d2a06cc23` | Open PR #50 |

**Snapshot arithmetic:** 23 open-PR source branches + 10 other refs = 33 live refs. The 10 other refs are the default branch, protected POC branch, retained closed-unmerged PR #58 branch, one historical POC branch and six standalone/POC/test references. This is a dated snapshot, not a promise that refs remain unchanged after the audit capture.


## 14. Snapshot boundary after opening this audit PR

The 33-branch / 23-open-PR register above was captured from `master` before this audit's own PR was opened. PR [#92](https://github.com/marcosbrandi/Auth-Gateway/pull/92) subsequently added branch `docs/consolidated-audit-alignment-plan-2026-12-29`. A fresh live API lookup after opening PR #92 returned **34 branches and 24 open PRs**. The audit PR is the one additional branch/PR; it is not part of the 33-ref baseline table above.

This distinction is intentional: the audit describes the repository state it examined, while the current live count includes the audit work itself. Refresh the inventory again during the final alignment PR before any current-state count is published into README/status/issue #57.
