# Auth-Gateway consolidated current-state audit

- Latest audit/reconciliation: **2026-12-31**
- Repository: `marcosbrandi/Auth-Gateway`
- Authoritative implementation branch: `master` (protected)
- Current master documentation head: `25793ff1381c7bad9dd8188593ccb90bf133a77a` (PR #111; documentation-only)
- Canonical implementation/documentation baseline: `933777a1af401d76bc7cb84f0112df279f8f9870`
- Code-bearing implementation SHA: `61ea5f14af2a70511f75a8a32e5eeb463b6b862e`; full `Validate master` run #912 passed 120/120 tests and built the Issuer Docker image
- Adopted governance: Repo-Governance v1.5.0, exact SHA `40defd73fb4fbb11e5aa0f53969fd5989dab745b`
- Current live inventory at master SHA above: **41 refs / 28 open-PR heads / 12 unmatched refs**; all 12 unmatched refs are preserved
- Current roadmap proposal: **120 unique criteria — 54 Completed / 11 Partial / 55 Pending**; percentages remain omitted
- Status: **In progress — complete criterion-to-source/test mapping is recorded, but final documentation integration and exact-master validation remain pending. This is not a production-readiness assessment.**

## 1. Executive summary — current snapshot (2026-12-31)

The audited `master` branch contains the integrated .NET 11/OpenIddict OIDC issuer, upstream OIDC Identity Provider federation, provider/client administration, central account/session/token lifecycle, PostgreSQL persistence and the `AuthGateway.Bff` runtime with its EF Core session-store adapter. The product suite passed on the code-bearing SHA `61ea5f14af2a70511f75a8a32e5eeb463b6b862e` in run #912 (BFF 32/32, BFF PostgreSQL 24/24, Issuer 64/64; 120 passed, zero failed/skipped; Issuer Docker image build succeeded). This result is not represented as a fresh product run on later documentation-only master commits.

The latest master documentation head is `25793ff1381c7bad9dd8188593ccb90bf133a77a`. PR #111 merged at that SHA and exact post-merge documentation validation #946 passed. The corrected 41/28/12 branch inventory, 120-criterion roadmap, project-memory/decision crosswalk and current documentation synchronization are proposed in the open stacked audit PRs; they are not yet integrated into master.

### Current criterion status

The roadmap contains **120 unique IDs**, classified provisionally as **54 Completed / 11 Partial / 55 Pending**:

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

The audit now contains criterion-to-source/test traceability for all 120 roadmap IDs: P0 (9), P1 (21), P2 (15), P3 (15), P4 (15), P5 (18), P6 (15) and P7 (12). This confirms mapping coverage, not that every criterion is completed or independently security-reviewed. Status classifications remain provisional pending final consistency review; percentages remain omitted.

### Material residuals

- **P0-01 — Partial:** issuer endpoint handlers still combine application validation/authorization and EF persistence operations, contrary to ADR-004's logical Application boundary.
- **P0-07 — Partial:** the 41/28/12 inventory and synchronized README, roadmap, status and tracker are present in the open PR #115 stack; they are not yet integrated into master or validated on the resulting exact master SHA.
- **P0-08 — Partial:** the accepted Aspire/Docker DEV AppHost configuration exists, but actual AppHost container execution is not evidenced.
- **P1-09 — Partial:** durable issuer logout intents exist, but protected Logout Token materialization, sender, acknowledgement, retry/dead-letter and complete sign-out-everywhere fan-out remain incomplete.
- **P1-18/P7-08a — Pending:** independent qualified OIDC protocol/security review and finding disposition.
- **P2-08 — Pending:** deterministic mixed-answer, DNS-rebinding and localhost/private callback regression tests are not integrated; open PR #50 is not counted.
- **P2-11a–P2-11e:** accepted central identity lifecycle requirements are tracked; P2-11b is Partial because tombstone persistence/denial exists but the full unlink/re-link lifecycle is absent.
- **P3-13a — Pending; P3-13b/P3-13c — Partial:** account suspension/reactivation and complete session/grant revocation after suspension or Administrator-role removal are incomplete.
- **P5 — 0/3/15:** the 180-day refresh-history purge, two-year security/administration audit purge and one-year access-log retention/purge are separate missing processes. The 90-day OpenIddict token-entry cleanup does not implement them. Issuer Back-Channel Logout delivery and operational validation remain incomplete.
- **P6 — 1/1/13:** the generic non-identity Other Providers platform is not implemented; OIDC Identity Provider federation remains distinct. Draft PRs #42/#44 are proposals.
- **P7 — 0/0/12:** no approved release policy, package publication, production topology/rehearsal, independent security review, consumer-owned adoption or production-readiness authorization is evidenced.

### Current audit PR stack and validation

| PR | Scope | State | Evidence |
|---|---|---|---|
| [#110](https://github.com/marcosbrandi/Auth-Gateway/pull/110) | Phase 5 source mapping | Open; targets `master`; head `3ff82147ab96cd3a33c912da2f050d9a2959fe20` | Exact-head docs validation #948 passed |
| [#114](https://github.com/marcosbrandi/Auth-Gateway/pull/114) | Phase 6 source mapping and architecture/memory reconciliation | Open; stacked on #110; head `8c57fcc9947b6887e2f7d3d143883e8a9a4e18c4` | No PR workflow run/status |
| [#115](https://github.com/marcosbrandi/Auth-Gateway/pull/115) | Phase 7, memory/decision crosswalk, 120 criteria, Phase B traceability and inventory correction | Open; stacked on #114; exact head is tracked in live PR metadata | Manual scan checked 52 relative Markdown links with zero broken; no PR workflow run/status |

The audit stack is documentation-only and has not been merged. PR #114 and #115 remain stacked; no merge is requested or implied. PR #110's #948 validation was a documentation-only check. The current PR #115 head has no official workflow run/status; its manual link scan is not official CI.

### Current branch inventory

At master SHA `25793ff1381c7bad9dd8188593ccb90bf133a77a`, GitHub reports **41 refs**: 1 default branch, 28 branches associated with open PRs and 12 refs without an open PR. All 28 open-PR heads have matching remote refs. All 12 unmatched refs were individually compared with that exact master SHA and remain preserved. Protected refs reported by GitHub: `master` and `poc/openiddict-dotnet11`.

No unmatched branch is approved for deletion. No branch was deleted as part of this audit. Merged working branches may be removed only by the adopted cleanup workflow after successful post-merge validation on the exact merge SHA and all branch-lifecycle eligibility checks. Closed-unmerged and unmatched refs require separate reviewed disposition.

### Scope and limitations

This audit is limited to Auth-Gateway. It does not import Rockpedia/MusicHub feature scope, execute product or production operations, authorize a merge, authorize branch deletion, or claim deployment, production migration, package publication, consumer cutover, independent security review or production readiness. A source file or test definition is not a passing test result; a PR-head documentation check is not post-merge validation.

The following Sections 2–7 preserve the original 2026-12-29 audit snapshot for traceability. Their baseline-specific branch counts, PR states, document discrepancies and conclusions are historical and superseded by this current snapshot and the later dated evidence sections. Use the current roadmap, project status, Issue #57 and Sections 79–83/Phase B mappings for current state.

## 2. Initial audit baseline and evidence — 2026-12-29 (historical)

### 2.1 Git baseline

| Item | Verified value |
|---|---|
| Default branch | `master` |
| Audited commit | `aead010f0797fc9750229ea8a6c3970a0564f342` |
| PR #91 merge commit | `aead010f0797fc9750229ea8a6c3970a0564f342` |
| Remote branches at audit snapshot | 33 |
| Open pull requests at audit snapshot | 23 |
| Branch protection | `master` protected; `poc/openiddict-dotnet11` also reported protected |

Counts are a time-bound snapshot, not permanent facts. The prior 51-ref inventory is historical and must not be described as the current branch count.

### 2.2 CI evidence examined

| Run | Purpose | Result |
|---|---|---|
| `52196594283` | Post-merge validation for PR #63 exact merge SHA | Success; Markdown links, .NET build/tests and issuer Docker image build |
| `52335286160` | Post-merge validation for PR #62 | Success; Markdown links, .NET build/tests and issuer Docker image build |
| `52625586895` | Post-merge validation for PR #91 exact merge SHA | Success; Markdown links and docs-only validation; .NET and Docker correctly skipped for documentation-only changes |
| `52625702746` | Automated merged-branch cleanup after PR #91 | Success |
| `52625702796` | Automated cleanup of authorized abandoned branches after PR #91 | Success |
| `52629028664` | Subsequent scheduled cleanup | Success |
| `52853103779` | Full current-master validation on `aead010f0797fc9750229ea8a6c3970a0564f342` | Success; PostgreSQL 17, 266 Markdown links/63 files, Release restore/build, 120/120 tests, Issuer Docker build |

A successful workflow proves only the checks it actually ran. The PR #91 validation was docs-only and does not establish product build/test health independently of prior code-validation runs.

### 2.3 Pull request state

The GitHub API snapshot returned 23 open PRs. They include documentation, architecture, security and test work, including:
- PR #68: batch queries and N+1 prevention guidance;
- PRs #59, #50, #49, #41, #40, #39 and #36: issuer/BFF security, PostgreSQL and identity/session validation work;
- PR #45: durable issuer-side Back-Channel Logout delivery;
- PRs #42 and #44: extensible provider platform and generic “Other Providers” direction;
- PRs #56 and #30: operational recovery and PostgreSQL validation gates;
- PR #35: draft private multi-container validation harness;
- dependency update PRs.

These are **open work**, not evidence of merged implementation. Each PR must be checked for its current head, base, draft state, CI and dependency relationships before execution planning.

## 3. Initial findings by subsystem — historical

### 3.1 OIDC issuer and client registry

**Observed state:** The repository documents and implements an OpenIddict-based OIDC issuer using Authorization Code + PKCE, registered clients, issuer metadata and administration surfaces. The domain and persistence tree contains account, external identity, provider, client, OP session, client grant and refresh-family concepts.

**Evidence reviewed:** issuer entry points, domain entity declarations, EF Core context and issuer test file inventory at the audited SHA.

**Assessment:** The issuer foundation is integrated. The current audit has not yet completed a full endpoint-by-endpoint protocol review, authorization matrix, migration compatibility review or exhaustive test-to-requirement mapping. Do not infer production readiness from the presence of these components.

### 3.2 External provider federation and SSRF boundary

**Observed state:** Provider administration and provider adapter code exist in the audited tree. Open PR #50 concerns connect-time DNS/SSRF validation, so its proposed coverage must not be reported as integrated until merged and verified.

**Assessment:** Provider configuration and adapter paths require a complete security review of discovery, DNS resolution, redirect handling, callback binding, secret protection, outbound connection pinning and administrative authorization. Record unresolved behavior as open until proven by code and tests.

### 3.3 Accounts and external identity linking

**Observed state:** Account and external identity domain/persistence concepts are present. The open PR set includes account/session identity consistency tests.

**Assessment:** A complete audit must trace the entire sign-in, identity lookup, account creation and explicit linking flow, including uniqueness constraints, concurrency and audit events. Do not describe all identity-link edge cases as validated based solely on entity presence.

### 3.4 Sessions, token entries and refresh families

**Observed state:** PR #63 integrated token-entry associations among OpenIddict token entries, OP sessions, client grants and refresh families. ADR-006 records the accepted behavior and explicitly states that integration was separately authorized and merged.

Verified behavior documented in the ADR and implementation includes:
- association by opaque OpenIddict token-entry ID;
- exact session/client-grant/family scoping;
- fail-closed issuance on missing or mismatched association context;
- refresh rotation without a grace window;
- replay revocation scoped to the exact refresh family;
- app-only logout scoped to the selected client grant and OP session;
- one PostgreSQL transaction for the exercised token-entry and domain association boundaries.

**Validation evidence:** PR #63 exact merge validation run `52196594283` succeeded, including product .NET build/tests and issuer Docker image build.

**Residuals:** Self-contained access JWTs retain the accepted five-minute residual validity after central revocation. No introspection or online validation was introduced by ADR-006. Retention purge jobs for refresh history and security audit events remain unimplemented, as described in the retention documentation.

### 3.5 Issuer token-entry cleanup

**Observed state:** A daily issuer cleanup worker is documented and implemented for OpenIddict token entries and orphaned domain associations. It defaults to 02:00 UTC, uses a PostgreSQL session advisory lock, a 90-day token-creation cutoff and bounded association batches.

**Important limitation:** The 90-day cutoff is based on token creation date, not revocation/expiration date. It does not guarantee 90 days after a late revocation. The approved 180-day refresh-history and two-year security/administration audit retention purges are separate work and are not automated by this worker.

### 3.6 Reusable BFF and EF Core persistence

**Observed state:** BFF source and EF Core adapter projects are integrated. The static security review documents OIDC refresh, opaque ticket custody, Data Protection, durable refresh lease/fencing, logout validation, session cleanup, readiness and telemetry controls.

**Operational ownership:** Consumer applications own schema migrations, cleanup scheduling, retention policy, rate limiting, network exposure, secret/certificate provisioning and rotation, telemetry exporters/retention/alerts, reverse-proxy/TLS configuration and backup/restore drills.

**Validation:** Existing PostgreSQL BFF test projects include session-store and coordinated backup/restore coverage. Exact current-master run #52853103779 passed BFF 32/32 and BFF PostgreSQL 24/24 as part of 120/120 total tests. The test-to-requirement mapping remains representative rather than exhaustive.

**Security status:** `docs/security/bff-security-review-2026-12-15.md` explicitly describes a partial static review, not a penetration test, independent security assessment, production-readiness approval or deployment authorization. That qualification must remain visible.

### 3.7 BFF cleanup and retention

**Observed state:** The BFF adapter exposes bounded cleanup operations but does not start a worker, timer or scheduler. Consumers own cadence and retention policy. Expired session cleanup preserves live leases and ambiguous dispatched refresh state. Auxiliary account-link and logout-replay cleanup is bounded.

**Open retention work:** issuer refresh history (180 days) and security/administration audit events (two years) still need separate FK-safe, bounded purge implementations with replay/audit semantics and validation.

### 3.8 Readiness, diagnostics and telemetry

**Observed state:** The BFF security review records generic readiness descriptions, avoidance of attached provider exceptions, low-cardinality metrics/activities without session/token/user tags and metadata-only refresh warnings.

**Assessment:** These are documented controls in reviewed paths, but a full operational observability audit remains open: exporters, retention, dashboards, alert rules, sampling, cardinality under load and production configuration have not been independently verified.

### 3.9 Live UI updates

**Observed state:** ADR-008 adopts SSE exclusively for future one-way server-to-browser live updates and rejects SignalR as an approved fallback. The ADR does not require an SSE endpoint in the absence of a feature requirement.

**Assessment:** This is an adopted architectural constraint, not a claim that an SSE feature is implemented. HTTP remains the command and authoritative-read channel.

### 3.10 Architecture and reusable templates

**Observed discrepancy:** `docs/architecture/overview.md` opens with “target architecture foundation. No production implementation is implied,” which no longer accurately describes the entire repository because issuer and BFF capabilities are integrated. Some components remain conceptual or planned, including reusable Blazor components and consumer templates.

**Required correction:** Split the architecture description into current implemented components, adopted contracts, consumer-owned responsibilities and future target components. Preserve genuinely planned elements as planned.

## 4. Initial documentation consistency findings — historical

| Document | Confirmed issue | Required action |
|---|---|---|
| `README.md` | Refers to old baseline and historical 51-branch count as current governance context | Update audited SHA, current status and links to audit/plan; keep historical inventory explicitly historical |
| `PROJECT_MEMORY.md` | Baseline remains older than audited master | Update handoff to the verified SHA and link canonical status/roadmap/audit |
| `docs/project-status.md` | Baseline and branch snapshot are stale | Rebuild status from code, tests, merged PRs and CI at one exact SHA |
| `docs/project-roadmap.md` | Baseline/status references require reconciliation | Recalculate phase/activity status only after atomic acceptance criteria are verified |
| `docs/branch-inventory-2026-12-29.md` | 51 refs are not the current 33-branch snapshot | Preserve as historical snapshot; add a separately dated current inventory after per-branch classification |
| `docs/architecture/overview.md` | Global target-only disclaimer conflicts with implemented issuer/BFF | Split implemented vs target architecture |
| `docs/project-history.md` | Needs explicit PR #91 merge and validation event | Add dated factual event with commit and run evidence |
| `docs/decisions/README.md` | Canonical index was not found at the audited path | Verify ADR tree and add a decisions index if no equivalent exists |
| Tracking issue #57 | Retains an older branch-count/status snapshot | Update only after the current branch inventory is complete |

No document should be updated by copying another document's claims without checking the underlying code and CI.

## 5. Initial branch and PR inventory — historical

- The live branch API returned 33 branches at the snapshot time.
- The live open-PR API returned 23 open pull requests.
- The old 51-ref inventory is historical.
- PR #91's branch was confirmed removed after automated cleanup.
- A complete row-by-row classification of all 33 branches has **not yet been completed**.

The remaining inventory must identify for each branch: current head SHA, protection state, associated PR(s), PR state/draft status, base branch, merge status, whether its commits are ancestors of current master, whether it is a POC or active work, and the allowed cleanup path. A branch must not be called eligible for deletion merely because it is old or has a similarly named merged PR. No manual branch deletion is authorized by this audit.

## 6. Initial security and operational residuals — historical

The following remain open or consumer-owned and must not be obscured by a successful build:
1. Connect-time SSRF/DNS validation and provider-specific outbound transport behavior require final code/test verification; PR #50 is open in the observed snapshot.
2. Consumer custom HTTP backchannel handlers must honor the no-redirect contract.
3. Consumer BFF deployments must configure rate limiting and restrict Back-Channel Logout endpoint exposure.
4. Secret/certificate provisioning and rotation, DB migrations, backup/restore drills and objectives, reverse proxy/TLS/security headers, telemetry exporters/retention/dashboards/alerts are consumer operational responsibilities.
5. Threat modeling, dependency/vulnerability review and independent penetration testing remain outstanding.
6. Issuer-side durable Back-Channel Logout delivery remains an open architectural/implementation track (PR #45).
7. Refresh-history and security-audit retention purge jobs are not implemented.
8. Production rollout, migration execution and production readiness are not established by this audit.

## 7. Initial audit coverage and limitations — historical

### Verified in this pass
- Exact default-branch baseline and PR #91 merge commit.
- Selected PR and post-merge CI runs and their executed/skipped steps.
- Live branch and open-PR counts.
- Selected issuer, BFF, EF persistence, retention, architecture and ADR source files.
- Selected test project/file inventory.
- Key current documentation discrepancies.

### Not yet exhaustively verified
- Individual classification of all 33 branches and all closed-unmerged PRs.
- Every source file, endpoint, handler, authorization policy and DI registration.
- Every migration, schema/index constraint and upgrade/downgrade path.
- Full test suite results at the exact audited SHA, including PostgreSQL integration tests.
- Full coverage traceability from every requirement/ADR to tests.
- All CI workflows, security scanners, dependency alerts and deployment configuration.
- Complete current documentation link/heading inventory and exact roadmap percentage calculations.

**Conclusion:** This is a useful, evidence-backed partial audit, not the final audit sign-off. The alignment plan must close the above gaps before the repository can claim a fully reconciled current-state baseline.


## 8. Governance baseline and shared cleanup-engine change — verified 2026-12-29

The initial audit recorded Auth-Gateway's adopted Repo-Governance v1.5.0 baseline at `40defd73fb4fbb11e5aa0f53969fd5989dab745b`. Rechecking the live governance repository identified a newer, merged but not yet released change:

- Repo-Governance PR [#32](https://github.com/marcosbrandi/Repo-Governance/pull/32), **centralize reusable branch cleanup workflow**, was merged on 2026-12-29 at `be5c3b3281e59415a7b74813dc87e1d6032b28d8`.
- The current Repo-Governance `master` contains the shared engine at `.github/workflows/reusable-branch-cleanup.yml` (blob `55d4f58dd60d81119265d8e6475cb3b431742bf6`) and the updated normative `docs/governance/BRANCH-LIFECYCLE.md`.
- The merged design centralizes merged and allowlist-based abandoned-branch cleanup, exact-SHA validation, full open-PR head/base protection, protected/retained-branch and unchanged-tip checks, bounded historical backfill, dry-run contract validation, and owner-only live manual cleanup.
- The latest published release remains v1.5.0, and Auth-Gateway's adoption record still pins v1.5.0 at `40defd73fb4fbb11e5aa0f53969fd5989dab745b`. PR #32 explicitly states that no release was published and ecosystem consumers were not migrated.
- Auth-Gateway's current `cleanup-merged-branches.yml` and `cleanup-reviewed-branches.yml` still contain repository-local cleanup implementation. `docs/governance/LOCAL-BRANCH-CLEANUP.md` records that current local lifecycle. The new shared engine is therefore **merged in Repo-Governance master, but not yet released/adopted by Auth-Gateway**.
- This audit does not migrate or redesign those workflows. Consumer migration belongs to the separate Repo-Governance standardization/adoption workstream and must use a released immutable tag or full commit SHA, followed by an explicit Auth-Gateway adoption PR and exact-SHA validation.

### PR #93 documentation validation

PR #93 head `c202a0f0f9202fcfce667f5b223dc8787f5abf1b` passed Validate master run [#52635372077](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52635372077). The executed checks were relative Markdown-link verification and docs-only validation. Product .NET build/tests and the issuer Docker image build were correctly skipped for this documentation-only change. This result validates the documentation change set only; it is not new product-code validation or audit sign-off.


## 9. Updated live repository inventory and duplicate audit PR — 2026-12-29

A subsequent live API query after PR #93's update returned **35 remote branches and 25 open pull requests**, superseding the earlier 33/23 snapshot in Section 2. These are time-bound counts.

- PR #93 head `af1de4f4165045f99d3c242f4f0ef897c6e368e1` passed exact-head validation run [#52635834564](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52635834564) (success).
- The live branch list confirms `master` at `aead010f0797fc9750229ea8a6c3970a0564f342` is protected and `poc/openiddict-dotnet11` at `3210693aee0ec605f98853a91955e4efb0f9eb9b` is also protected. The other 33 listed refs were reported unprotected by the branch API.
- The live open-PR list includes **both PR #92 and PR #93**, each a Draft targeting `master` and each presenting the same two consolidated audit/plan paths. PR #92 predates PR #93 and is a duplicate audit-documentation proposal. PR #93 contains the subsequent governance-baseline correction and is the branch being extended in this work. This creates competing PRs for the same intended deliverable.
- No PR was closed and no branch was deleted. The duplicate requires an explicit disposition before merge; do not merge both or silently delete/close either.
- PR #68 remains open, with base `dd891e2599a21835eaf94a52b6d6a30098186430`, not current `master` `aead010...`. Its N+1 rule is therefore not integrated into the audited baseline and the PR's base is stale relative to the current master. Rebase/retarget and code-level adoption are not assumed; handle through its own review.
- The live branch set includes the 25 open-PR head refs, protected `master` and protected POC branch, plus other non-PR refs including `docs/roadmap-2026-12-19`, `poc/openiddict-dotnet10`, `poc/consumer-sample`, `fix/poc-security-hardening`, `ops/bff-postgresql-validation-plan-2026-12-15` and `test/bff-container-* ` branches. This list is a locator, not a final eligibility decision. The per-branch inventory still requires exact PR association, ancestry, retained/allowlist status and lifecycle evidence before any automated cleanup candidate can be proposed.

### Governance source distinction

The current Repo-Governance `master` contains PR #32's reusable cleanup engine at merge commit `be5c3b3281e59415a7b74813dc87e1d6032b28d8`. The latest published release and Auth-Gateway's explicit adoption record remain v1.5.0 at `40defd73fb4fbb11e5aa0f53969fd5989dab745b`. The new engine is therefore merged in governance master but is not part of the currently adopted immutable release. The applicable Auth-Gateway cleanup lifecycle remains the v1.5.0-pinned local implementation described in `docs/governance/LOCAL-BRANCH-CLEANUP.md`.


## 10. Exact-head validation, inventory reconciliation and source-level checks

### PR #93 validation

The current PR #93 head at the time of this check is `cc009c2a353411b39b1828c28bbb93e81e9ec6e8`. Exact-head Validate master run [#52636557878](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52636557878) completed successfully. The associated branch-cleanup workflow runs [#52636635303](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52636635303) and [#52636635401](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52636635401) completed as **skipped**, as expected for a pull-request validation rather than a successful post-merge push. No cleanup was authorized or performed.

### Correcting the historical inventory baseline

The committed `docs/branch-inventory-2026-12-29.md` in current master contains a historical 51-ref snapshot (and detailed pre-cleanup 55-ref tables), while a fresh live GitHub API query now returns 35 branches and 25 open PRs. Its header explicitly scopes the 51-ref capture to an earlier point after PR #84 cleanup; it must not be described as the current inventory. The previous 35/25 count is itself only a time-bound API snapshot. Refresh the exact list and classify each ref at final inventory time.

The 89-PR all-state API response shows 25 open PRs, 64 closed PRs (including merged and unmerged). The open PR set includes #92 and #93, both Drafts with the same two deliverable paths and the same base SHA; #93 has later audit updates and is the working copy. This is a duplicate-deliverable conflict, not a reason to close either PR without explicit disposition.

### Source-level verification — sampled, not exhaustive

The exact `master` tree at `aead010f0797fc9750229ea8a6c3970a0564f342` is 181 entries and includes issuer, BFF, EF Core persistence, PostgreSQL test projects, operational docs and ADRs. Source inspection confirms the following implementation exists on that baseline:

- Issuer protocol endpoints and hosted provider sign-in are implemented in `IssuerEndpoints.cs` and `ProviderEndpoints.cs`; provider selection is intersected across globally enabled instances and client allowlist, with identity based on exact (issuer, subject), state/nonce/PKCE flow material and callback rechecks.
- Token-entry/session/grant association has a dedicated OpenIddict event handler and database cleanup service/worker.
- BFF runtime includes session/token services, back-channel logout handling and a dedicated EF Core store with conditional updates/lease fencing; PostgreSQL tests include session store, cleanup, readiness and coordinated backup coverage.
- ADR-008 accepts SSE as the exclusive future one-way server-to-browser transport and rejects SignalR; it explicitly does not require an SSE endpoint absent a feature requirement.

These observations are source-presence checks, not a complete line-by-line security review, test execution, or proof that every failure boundary is covered. Several related PRs remain open, including #35/#36/#41/#49/#50/#59; their work must not be represented as integrated in this baseline.

### Confirmed architecture documentation inconsistency

`docs/architecture/overview.md` still begins with “target architecture foundation. No production implementation is implied” and describes BFF libraries, reusable Blazor components and several provider capabilities as proposed, while current master contains an implemented issuer, hosted provider flow, BFF runtime and EF Core store. This document needs a split between implemented current architecture and target/consumer-owned capabilities; it should not be wholesale relabeled as production-ready. Consumer ownership, public API stability and production-readiness gates remain explicit limitations.

### Decision index

The current `docs/decisions/` directory exists and contains ADR-001 through ADR-008, including both ADR-006 token-entry association and dynamic provider registry documents. The earlier audit note that the decisions index was not found was a path-level observation only; an actual `docs/decisions/README.md` index still needs explicit existence verification before deciding whether to create one.


## 11. Test-project inventory and live branch classification

### Test projects present on audited master

The recursive Git tree at audited master `aead010f0797fc9750229ea8a6c3970a0564f342` contains four test projects:

- `tests/AuthGateway.Issuer.Tests`: issuer discovery/JWKS, hosted login, OIDC code/refresh flows, provider federation, administration, PostgreSQL migration behavior and PostgreSQL/OpenIddict token/session scoping.
- `tests/AuthGateway.Bff.Tests`: BFF end-to-end behavior and readiness checks.
- `tests/AuthGateway.Bff.PostgreSql.Tests`: PostgreSQL durable session store, refresh lease/fencing, bounded session cleanup, readiness and coordinated database/Data Protection key-ring backup/restore.
- `tests/AuthGateway.Bff.PostgreSql.Worker`: PostgreSQL worker host used by the integration/operational test harness; it is not itself a test project.

Representative test files inspected include `IssuerTests.cs`, `TokenFlowTests.cs`, `ProviderTests.cs`, `AdminTests.cs`, `OpenIddictPostgreSqlTokenScopeTests.cs`, `PostgreSqlMigrationTests.cs`, `BffTests.cs`, `BffReadinessTests.cs`, `PostgreSqlSessionStoreTests.cs`, `PostgreSqlSessionCleanupTests.cs` and `PostgreSqlCoordinatedBackupTests.cs`.

The PostgreSQL integration tests require `AUTHGATEWAY_POSTGRES_TEST_CONNECTION`; some also impose local-host/Docker reachability requirements and create isolated databases. Their source presence does not establish that they ran in the current PR #93 validation. CI evidence must be tied to the specific workflow run and job/test output.

### Live branch inventory — 2026-12-29 API snapshot

A fresh paired API query returned **35 branches** and **25 open PRs**. Every open PR head branch is present in the branch list. All open PR branches are preserved as active work, including PR #56 whose base is the still-open PR #45 branch.

The ten branches without an open PR are individually classified below; “no open PR” is not equivalent to cleanup eligibility:

| Branch | Exact tip | Observed relationship | Classification |
|---|---|---|---|
| `master` | `aead010f0797fc9750229ea8a6c3970a0564f342` | Default branch; protected | Protected; preserve |
| `poc/openiddict-dotnet11` | `3210693aee0ec605f98853a91955e4efb0f9eb9b` | Protected POC target for merged PRs #4, #16 and #17 | Protected; preserve |
| `poc/openiddict-dotnet10` | `fa1a2ddefe979c9453bdb2b7ee101b95bbb4647a` | Standalone earlier OpenIddict evaluation branch; no open PR found | Purpose/retention owner review required; preserve pending review |
| `poc/consumer-sample` | `3efa8ed3ce9f47ef8a978fd4fedbb894a3fac586` | Head of merged PR #16 targeting protected `poc/openiddict-dotnet11` | Integrated into POC target, not master; preserve pending explicit lifecycle policy |
| `fix/consumer-sample-ci` | `5ac700f653fb4bc1af223a29a266d39e6c7823c5` | Head of merged PR #17 targeting protected `poc/openiddict-dotnet11` | Integrated into POC target, not master; preserve pending explicit lifecycle policy |
| `fix/poc-security-hardening` | `eb731880d5b31163e1dd6d582538a0946a472a14` | Head of merged PR #4 targeting protected `poc/openiddict-dotnet11` | Integrated into POC target, not master; preserve pending explicit lifecycle policy |
| `docs/roadmap-2026-12-19` | `2dd523618d8ac9097958d1fc2cdcc639fe157af3` | PR #58 closed without merge; no open replacement PR found | Unmerged/abandoned candidate only; no deletion evidence or allowlist approval |
| `test/bff-container-certificate-rollover` | `2a1976491eb94851f2745ff1cdd050ad660593cc` | Standalone status/evidence commit dated 2026-12-16; no open PR found | Test evidence branch; purpose and replacement evidence require review |
| `test/bff-container-crash-recovery` | `49c36a095178900f29601a7bf3ae2df629875bf2` | Standalone status/evidence commit dated 2026-12-16; no open PR found | Test evidence branch; purpose and replacement evidence require review |
| `test/bff-container-refresh-concurrency` | `9680f0183767226f0da150eb6142a6d8aa2477d0` | Standalone status/evidence commit dated 2026-12-16; no open PR found | Test evidence branch; purpose and replacement evidence require review |

The branch API marked only `master` and `poc/openiddict-dotnet11` protected. The three branches merged into the protected POC target are not merged into `master`; they must not be described as master-integrated. The three standalone test branches may contain evidence not represented on master. No branch is approved for deletion by this inventory.

The shared v1.5.0 branch-lifecycle rule requires a finite owner-approved allowlist with exact branch/SHA, closed-unmerged source PR, merged replacement PR, exact replacement merge SHA, successful post-merge validation and all current safety checks for abandoned-branch deletion. The current evidence does not satisfy that record for `docs/roadmap-2026-12-19`; it also does not establish that any of the POC/test branches are candidates. No manual deletion is permitted.

### ADR index correction

The actual `docs/decisions/` listing contains nine ADR files: ADR-001 through ADR-008, with two distinct files both numbered ADR-006 (dynamic provider registry and token-entry/session association). No `docs/decisions/README.md` exists in the directory listing. The duplicate ADR number is a documentation integrity issue requiring reconciliation; do not silently renumber either decision without checking references and history. `docs/README.md` is present as the general documentation index.


## 12. Documentation-index and disclaimer reconciliation

The current `docs/README.md` is present and lists ADR-001 through ADR-008, but it lists only `ADR-006-dynamic-provider-registry.md`; it omits the second file `ADR-006-token-entry-session-association.md`. The directory therefore has nine ADR files, while the index exposes eight numbered slots and fails to link the token/session association decision.

The final paragraph of `docs/README.md` says the index and linked architecture documents “do not imply that the service is implemented.” That blanket disclaimer is now inaccurate for implemented issuer and BFF capabilities. The index needs to distinguish implemented current behavior from proposed/target documents rather than removing caution indiscriminately.

The root README, `docs/project-status.md`, `docs/project-roadmap.md`, `docs/project-history.md`, and `docs/architecture/overview.md` remain in the reconciliation scope. No edits to those master documents have been made in this audit PR.


## 13. Latest PR validation and test-source traceability

### PR #93 current exact head

The branch currently points to `173a39ccd11a4a225367299b39f85ed1d99ee0c4`. Exact-head PR validation [#52637358958](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52637358958) completed successfully. The two post-validation cleanup workflow runs [#52637438592](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52637438592) and [#52637438789](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52637438789) were skipped, as expected before merge. PR #93 remains open and Draft. Its base remains `aead010f0797fc9750229ea8a6c3970a0564f342`; it has not been merged.

### Test-source mapping — presence verified on current master

The repository tree at baseline `aead010f0797fc9750229ea8a6c3970a0564f342` is complete (181 tree entries; API reports `truncated=false`). It contains three relevant test projects and these sampled test files:

| Area | Test evidence present in source tree | What this proves / limitation |
|---|---|---|
| OIDC discovery and issuer endpoints | `AuthGateway.Issuer.Tests/IssuerTests.cs` | Includes discovery, JWKS, login-page and health assertions; not a complete protocol conformance assessment. |
| Upstream provider federation | `AuthGateway.Issuer.Tests/ProviderTests.cs` | Includes an in-process fake OIDC provider with discovery/authorize/token/JWKS and deterministic callback-flow test infrastructure. Full test-case inventory and execution status still need review. |
| Authorization, PKCE, refresh and logout | `AuthGateway.Issuer.Tests/TokenFlowTests.cs` | Contains end-to-end test harness for authorization and token flows; individual assertions and edge-case coverage remain to be mapped. |
| PostgreSQL/OpenIddict token scope | `AuthGateway.Issuer.Tests/OpenIddictPostgreSqlTokenScopeTests.cs` | Includes a PostgreSQL-backed test for distinct `sid` values and cross-session refresh/revocation scope. It requires the configured isolated PostgreSQL test connection. |
| BFF functional/security behavior | `AuthGateway.Bff.Tests/BffTests.cs` | Large integration-test suite; requires deeper method-level mapping and its PostgreSQL test connection. |
| Durable BFF multi-instance coordination | `AuthGateway.Bff.PostgreSql.Tests/PostgreSqlSessionStoreTests.cs` | Explicitly tests two independent service providers sharing durable sessions and fenced refresh state. |
| BFF cleanup | `AuthGateway.Bff.PostgreSql.Tests/PostgreSqlSessionCleanupTests.cs` | Tests bounded expired-session deletion and preservation of live/ambiguous leases. |
| Coordinated restore | `AuthGateway.Bff.PostgreSql.Tests/PostgreSqlCoordinatedBackupTests.cs` | Tests restoration of an existing BFF ticket using coordinated database and Data Protection key-ring backup. |

This is test-file and selected-test-method presence evidence only. It is not a claim that all tests passed in this audit session. The current audit still needs a complete mapping of every important implementation invariant to named test methods and the workflow matrix that executes them. The exact-master full-suite run is now recorded; it does not prove every criterion's acceptance conditions or replace independent review.

### Cleanup implementation facts

The issuer worker runs bounded token-entry cleanup under a PostgreSQL session advisory lock. The cleanup service invokes OpenIddict's pruning API first, then selects orphan association IDs with an anti-existence query, deterministic ordering and a bounded `Take`, followed by set-based `ExecuteDeleteAsync`. Maximum association batch size is 500. This is not the separate refresh-history or security-audit retention purge, which remains unimplemented.

### Verified documentation index state

The current `docs/decisions/` directory contains ADR-001 through ADR-008 (with two ADR-006 files). Its directory listing contains no `README.md`. A canonical ADR index is therefore absent at the audited baseline; adding one belongs in the documentation reconciliation phase.

### Current repository documentation drift

At the audited master SHA, the README, `docs/project-status.md` and `docs/project-roadmap.md` still identify `7f502ac030016a69d1bc0a2f6c3d2f60d4974fb1` as current master. Actual master is `aead010f0797fc9750229ea8a6c3970a0564f342`. The README also presents the 51-ref branch inventory as current in its governance summary, although its own inventory document and local cleanup record explain that it is historical. Correct these references only after the live branch classification is complete.


## 14. Branch inventory classification — live snapshot

A single live API snapshot returned 35 remote branches and 25 open PRs. All 25 open PR head branches exist; no open PR head is missing. The remaining ten refs were cross-checked against all 89 PR records:

| Branch | Evidence / classification | Cleanup disposition |
|---|---|---|
| `master` | Default branch; protected | Retain |
| `poc/openiddict-dotnet11` | Protected POC integration target; closed PRs #4/#16/#17 target this branch | Retain |
| `poc/openiddict-dotnet10` | Standalone historical POC; no PR head association in the all-PR query | Preserve pending owner/project decision |
| `poc/consumer-sample` | Source of merged PR #16, targeting `poc/openiddict-dotnet11`, not master | Preserve; master cleanup does not apply |
| `fix/consumer-sample-ci` | Source of merged PR #17, targeting `poc/openiddict-dotnet11`, not master | Preserve; master cleanup does not apply |
| `fix/poc-security-hardening` | Source of merged PR #4, targeting `poc/openiddict-dotnet11`, not master | Preserve; master cleanup does not apply |
| `docs/roadmap-2026-12-19` | Source of PR #58, closed without merge; LOCAL-BRANCH-CLEANUP.md explicitly says this branch is intentionally retained and not allowlisted | Retain; do not add to allowlist |
| `test/bff-container-certificate-rollover` | Standalone test branch; no PR head association in the all-PR query | Preserve pending ownership/retention review |
| `test/bff-container-crash-recovery` | Standalone test branch; no PR head association in the all-PR query | Preserve pending ownership/retention review |
| `test/bff-container-refresh-concurrency` | Standalone test branch; no PR head association in the all-PR query | Preserve pending ownership/retention review |

The six non-default branches with no open-PR association and no explicit retained/POC purpose are not automatically deletion candidates: three have no PR provenance and need owner intent/validation evidence; the three merged POC-target branches are outside the master-only merged cleanup path. The PR #58 branch is expressly retained. No branch is authorized for deletion by this audit, and none was deleted.

The current branch count and classification are point-in-time evidence, not a durable guarantee. Refresh before any future cleanup decision. The ten non-open-PR refs include the protected default branch and protected POC target; protection alone is not inferred from naming.


## 15. Validation workflow execution model and exact evidence

### Exact-head documentation validation

The latest PR #93 head `6ee9460f18881641903211a699ee8d598fbd075e` passed [Validate master run #52637720231](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52637720231), triggered by `pull_request` against `master`. This is a documentation-only change: the workflow's changed-file detector therefore skipped product .NET build/tests and Docker image build, while the relative Markdown-link validation ran. This validates the audit artifacts and their relative links, not the issuer/BFF test suites.

### Master validation workflow contract

The current `.github/workflows/validate-master.yml` is a single Ubuntu job with PostgreSQL 17 service. For changes under `src/`, `tests/`, solution/project/build/dependency files, it restores locked dependencies, builds Release and runs `dotnet test` on the solution. For source or Docker-affecting changes, it also builds the issuer Docker image. Documentation-only changes run Markdown-link validation and do not build/test .NET or Docker. The workflow supports manual validation of an explicit full 40-character SHA.

The solution `AuthGateway.slnx` contains the issuer tests, BFF integration tests, BFF PostgreSQL integration tests and a PostgreSQL worker project, alongside product and sample projects. The full current-master `workflow_dispatch` run #52853103779 executed the solution test projects with PostgreSQL 17 on exact SHA `aead010f0797fc9750229ea8a6c3970a0564f342`: BFF 32/32, BFF PostgreSQL 24/24 and Issuer 64/64. Documentation-only PR runs remain docs-only and must not be substituted for this source validation.

### Scheduled abandoned-branch cleanup check

Scheduled run [#52638508132](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52638508132) completed successfully. Its job completed the allowlist/branch-identity verification step. This is evidence that the scheduled reviewed-abandoned workflow executed successfully; it does not by itself establish that a branch was deleted. Cleanup outcomes must be read from the job log and independently checked against live refs before reporting a deletion.

### Governance release boundary reaffirmed

Repo-Governance's latest published release remains `v1.5.0` (published 2026-12-25), and Auth-Gateway's adoption record pins the exact v1.5.0 commit `40defd73fb4fbb11e5aa0f53969fd5989dab745b`. Current Repo-Governance `master` contains the newer reusable branch-cleanup engine, but that newer content is not in the published release currently adopted by Auth-Gateway. Auth-Gateway's local workflows and local governance record remain the operative implementation until a future published release and separately validated adoption PR.


## 16. Current-master validation coverage and roadmap baseline

### Exact current-master validation

Current master remains `aead010f0797fc9750229ea8a6c3970a0564f342`. Documentation push validation #52625586895 skipped product build/tests and Docker because its changed-file scope was documentation/workflow-only. This gap was subsequently closed by [Validate master run #52853103779](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52853103779), which ran full locked restore, Release build, all three test suites (120/120), PostgreSQL 17 and Issuer Docker build on the exact current master SHA. The earlier PR #63 run #52196594283 remains historical evidence for its own merge SHA.

### PR #93 latest validation

After the preceding audit update, PR #93 head advanced to `f970a6d3c9564501811981178378480a7c6caac2`. Its exact-head validation run [#52638874893](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52638874893) was in progress at the latest poll. PR #93 remains open and Draft, based on `aead010...`.

### Roadmap and status drift

The current `docs/project-roadmap.md` and `docs/project-status.md` still declare `7f502ac...` as the authoritative/current master SHA. Both must be reconciled to `aead010...`. Their historical detail remains useful and should be preserved; update only the current baseline claims and add the new PR #91 / #93 audit context. The roadmap already correctly labels its 51-ref inventory historical and omits unsupported progress percentages; preserve those corrections.


## 17. Test-to-workflow traceability — verified against master SHA `aead010f0797fc9750229ea8a6c3970a0564f342`

The following is a representative source-to-test map from the exact audited master tree. It identifies test coverage present in the repository. The exact current-master full-suite execution is independently established by run #52853103779; the map remains representative rather than exhaustive.

| Area / invariant | Test project and representative test methods | Execution class and required environment | Current evidence / limitation |
|---|---|---|---|
| OIDC discovery, JWKS, protocol headers, client rejection, issuer configuration and migration/model invariants | `tests/AuthGateway.Issuer.Tests/IssuerTests.cs`: `Discovery_AdvertisesCodeFlowPkceAndJwks`, `Jwks_PublishesSigningKey`, `ProtocolEndpoints_RejectUnauthenticatedWithSecurityHeaders`, `UnknownClient_AuthorizeIsRejectedByValidation`, migration/model tests | Issuer integration tests plus model/configuration tests; suite is part of `AuthGateway.slnx` | Test source exists on audited master; the exact current-master full suite passed in run #52853103779. This proves execution of the suite, not complete OIDC conformance or independent security assurance. |
| Admin bootstrap, client approval, provider administration and redirect/secret policy | `AdminTests.cs`: `Bootstrap_WrongSecretDenied_RightSecretGrantsOnce`, `Client_ApproveShowsSecretOnce_AndTokenFlowWorks_BlockStopsIt`, `Provider_EnableRequiresSuccessfulTest_SecretWriteOnly`, `ClientRequest_WildcardOrHttpRedirectRejected` | Issuer integration tests using the test host and configured test services | Test source exists. No separate production/admin operational exercise is implied. |
| External provider federation, issuer+subject identity, allowlists, disabled/tombstoned identities, auth_time, discovery and URI policy | `ProviderTests.cs`: `ProviderSignIn_CreatesQuarantinedAccountAndIssuesTokens`, `SameEmailDifferentSubject_CreatesDistinctAccounts`, `ProviderNotInClientAllowlist_IsNotOfferedAndStartIsRejected`, `TombstonedIdentity_DeniesSilentReregistration`, `ProviderUriPolicy_RejectsMetadataAndPrivateEndpoints` | Issuer integration tests with fake upstream OIDC provider; not a real external-provider penetration test | Existing tests cover selected flows. Connect-time DNS rebinding/SSRF behavior still requires separate source/test verification; open PR #50 is not integrated evidence. |
| Authorization Code + PKCE, replay/verifier rejection, consent, refresh rotation, logout and idle session expiry | `TokenFlowTests.cs`: `FullFlow_CodeTokensUserInfoAndSingleGrant`, `CodeReplay_AndWrongVerifier_AreRejected`, `OfflineAccess_RequiresConsent_ThenRefreshRotatesWithoutGrace`, `Logout_ConfirmationAntiforgery_AppOnlyThenEverywhere`, `IdleExpiredSession_RequiresSignInAgain` | Issuer TestServer/integration flow tests | Test source exists. The exact current-master full suite passed in run #52853103779; individual protocol/security edge-case coverage remains subject to criterion-level review. |
| Token-entry/session/grant association, exact refresh-family isolation, fail-closed refresh and bounded orphan-association cleanup | `OpenIddictPostgreSqlTokenScopeTests.cs`: `TokenAssociationFailure_RollsBackTokenEntryAndKeepsAuthorizationCodeRedeemable`, `Refresh_RequiresLiveCentralSession_EvenWithOfflineAccess`, `ConcurrentRefreshReuse_RevokesOnlyTheExactSessionFamily`, `TokenAssociationCleanup_PrunesOnlyOrphanedAssociationsAndIsIdempotent` | PostgreSQL integration tests; require `AUTHGATEWAY_POSTGRES_TEST_CONNECTION` and PostgreSQL schema/migrations | Tests are in the issuer test project and solution. They ran in the PostgreSQL-backed portion of full current-master run #52853103779. |
| BFF login, CSRF, durable session, refresh leases/fencing, logout, linking, redirect and fail-closed production configuration | `tests/AuthGateway.Bff.Tests/BffTests.cs`: `FullLoginSessionCsrfLogoutAgainstRealIssuer`, `RefreshRotatesUnderLeaseAgainstRealIssuer`, `ExpiredRefreshLeaseCannotCommitWithoutTakeover`, `BackchannelLogoutIsScopedAndDuplicateDeliveryIsIdempotent`, `DefaultBackchannelHandlerDoesNotFollowRedirects`, production key-ring/certificate tests | BFF integration tests using TestServer/test issuer and in-memory test doubles where configured | Test source exists. PostgreSQL durability and cross-process behavior are covered separately below. |
| Durable BFF sessions, cross-process refresh coordination, fencing, crash recovery and Data Protection key-ring rollover/restore | `tests/AuthGateway.Bff.PostgreSql.Tests/PostgreSqlSessionStoreTests.cs`: `Two_independent_service_providers_share_durable_sessions_and_fenced_refresh_state`, `Two_os_processes_share_postgresql_sessions_leases_and_logout_state_across_restart`, `Crash_after_refresh_dispatch_retires_session_without_redeeming_the_token_again`, `DataProtectionKeyRingSupportsCrossProcessCertificateRollover` | PostgreSQL integration and child-process tests; require `AUTHGATEWAY_POSTGRES_TEST_CONNECTION`, PostgreSQL, and process execution | Test source exists. These scenarios ran in the solution test step of full current-master run #52853103779, not in the separate docs-only PR validation. |
| Bounded session/link/replay cleanup and lease-safe expiry | `PostgreSqlSessionCleanupTests.cs`: `Cleanup_deletes_expired_sessions_in_bounded_batches_and_preserves_live_or_ambiguous_leases`, `Cleanup_rechecks_expiry_after_a_concurrent_renewal_commits`, bounded auxiliary cleanup tests | PostgreSQL integration tests; require PostgreSQL connection | Test source exists. Does not prove consumer scheduling is configured in a deployed application. |
| Coordinated database + key-ring backup/restore and readiness | `PostgreSqlCoordinatedBackupTests.cs`: `Coordinated_database_and_key_ring_backup_restores_existing_bff_ticket`; `PostgreSqlReadinessTests.cs` and `PostgreSqlReadinessHealthCheckTests.cs` | PostgreSQL integration tests; require PostgreSQL connection and schema | Test source exists. Not a recurring production backup/restore drill or operational SLA. |

### CI execution rules verified

The current `.github/workflows/validate-master.yml`:
- provisions PostgreSQL 17 for the validation job;
- for source/test/project/configuration changes, restores locked dependencies, builds Release and runs `dotnet test` on `AuthGateway.slnx`;
- builds the issuer Docker image when the changed-file classifier marks Docker-affecting scope;
- for documentation-only changes, runs relative Markdown-link validation and skips .NET build/tests and Docker image build;
- supports a manual full-suite validation of a specified 40-character SHA through `workflow_dispatch`.

PR #93 head `2bec1665b03afa03ba4acefe068656abc22472fe` passed run [#52638974540](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52638974540). Its job log confirms Markdown-link verification and docs-only validation succeeded; .NET setup, product build/tests and Docker build were skipped. Intermediate run [#52638962619](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52638962619) was cancelled during the update and is superseded by the successful exact-head run.

**Historical validation gap (superseded):** at the time this section was first written, no full suite had run on `aead010...`. This gap was closed later by exact-current-master run #52853103779, recorded in Sections 48 and 58. The historical docs-only runs below remain docs-only evidence.

### Coverage limits

This matrix is representative, not exhaustive. It does not map every requirement, ADR, source method, authorization branch, migration, query-count invariant or operational drill to a test. It also does not establish that test cases cover every negative, concurrency, fault-injection or security boundary. Continue with a full invariant-to-test inventory and exact-master suite evidence before sign-off.


## 18. Refreshed branch and pull-request inventory — 2026-12-29 21:22 BRT

A fresh GitHub API snapshot returned **35 remote branches and 25 open pull requests**. All 25 open PR head refs map to existing branches. The ten refs without an open-PR head association are listed below with their exact tips and current branch-protection state.

| Branch | Current tip SHA | Protection | Verified association / disposition |
|---|---|---|---|
| `master` | `aead010f0797fc9750229ea8a6c3970a0564f342` | Protected | Default branch; retain. |
| `poc/openiddict-dotnet11` | `3210693aee0ec605f98853a91955e4efb0f9eb9b` | Protected | POC integration target; retain. PRs #4, #16 and #17 targeted this branch, not master. |
| `poc/openiddict-dotnet10` | `fa1a2ddefe979c9453bdb2b7ee101b95bbb4647a` | Unprotected | Standalone historical .NET 10 POC with no open-PR head association; preserve pending owner/retention review. |
| `poc/consumer-sample` | `3efa8ed3ce9f47ef8a978fd4fedbb894a3fac586` | Unprotected | Source of merged PR #16, whose base was `poc/openiddict-dotnet11`; preserve as POC evidence. |
| `fix/consumer-sample-ci` | `5ac700f653fb4bc1af223a29a266d39e6c7823c5` | Unprotected | Source of merged PR #17, whose base was `poc/openiddict-dotnet11`; preserve as POC evidence. |
| `fix/poc-security-hardening` | `eb731880d5b31163e1dd6d582538a0946a472a14` | Unprotected | Source of merged PR #4, whose base was `poc/openiddict-dotnet11`; preserve as POC evidence. |
| `docs/roadmap-2026-12-19` | `2dd523618d8ac9097958d1fc2cdcc639fe157af3` | Unprotected | Source of PR #58, closed without merge; local branch-cleanup policy explicitly records owner-directed retention. Preserve. |
| `test/bff-container-certificate-rollover` | `2a1976491eb94851f2745ff1cdd050ad660593cc` | Unprotected | Standalone BFF test branch without an open-PR head association; preserve pending owner/retention review. |
| `test/bff-container-crash-recovery` | `49c36a095178900f29601a7bf3ae2df629875bf2` | Unprotected | Standalone BFF test branch without an open-PR head association; preserve pending owner/retention review. |
| `test/bff-container-refresh-concurrency` | `9680f0183767226f0da150eb6142a6d8aa2477d0` | Unprotected | Standalone BFF test branch without an open-PR head association; preserve pending owner/retention review. |

The merged-into-POC associations were rechecked against PR metadata: #4 merged to `poc/openiddict-dotnet11` at `5838d9b2d3bb4568eb6c692c65e1d795b1c332e7`; #16 merged to that POC branch at `590e47f3522915a1c078d6ea854e2bb942d1d777`; #17 merged to that POC branch at `3210693aee0ec605f98853a91955e4efb0f9eb9b`. PR #58 is closed without merge. The local cleanup policy explicitly says its branch is intentionally retained and is not allowlisted.

**Disposition:** no branch is approved for deletion by this inventory. The 25 open-PR head branches remain protected by active-work association, while the ten unmatched refs above are retained for the stated reasons. This is a time-bound inventory; re-fetch refs and PR metadata before any later lifecycle decision. No manual deletion has been performed.


## 19. Open pull-request register — refreshed 2026-12-29 21:22 BRT

The same live API snapshot returned 25 open PRs. The table records their current head, base and Draft state at the snapshot; open PRs are proposals/in-review and are not integrated capabilities.

| PR | Current purpose / title | Head branch | Head SHA (12 chars) | Base | Draft |
|---:|---|---|---|---|---|
| #93 | Consolidated audit and alignment plan | `docs/consolidated-audit-alignment-plan` | `f1841d9c07cd` | `master` | Yes |
| #92 | Duplicate consolidated audit and alignment plan | `docs/consolidated-audit-alignment-plan-2026-12-29` | `3b24824d6159` | `master` | Yes |
| #68 | Batch-query / N+1 prevention guidance | `chore/record-batch-query-rule` | `287ee4a18de1` | `master` | No |
| #59 | Issuer/PostgreSQL atomicity tests | `test/issuer-openiddict-postgres-atomicity` | `d4e6e0a05e2e` | `master` | Yes |
| #56 | BCL operational recovery | `docs/bcl-operational-recovery` | `b1f127d2c6f5` | `docs/backchannel-logout-delivery-design` | Yes |
| #55 | Microsoft.IdentityModel.JsonWebTokens 8.25.0 | `dependabot/nuget/src/AuthGateway.Issuer/Microsoft.IdentityModel.JsonWebTokens-8.25.0` | `ef5cc270b284` | `master` | No |
| #54 | Microsoft.Bcl.Cryptography 11.0.1 (multi-package update) | `dependabot/nuget/src/AuthGateway.Infrastructure/multi-2bc1b6e7e3` | `0fb93fcc4042` | `master` | No |
| #53 | Microsoft.Bcl.Cryptography 11.0.1 | `dependabot/nuget/src/AuthGateway.Infrastructure/Microsoft.Bcl.Cryptography-11.0.1` | `df7b3b530533` | `master` | No |
| #52 | Aspire.Hosting.PostgreSQL 17.0.2 | `dependabot/nuget/src/AuthGateway.AppHost/Aspire.Hosting.PostgreSQL-17.0.2` | `f81f8f457b9f` | `master` | No |
| #51 | Aspire.Hosting.AppHost 17.0.2 | `dependabot/nuget/src/AuthGateway.AppHost/Aspire.Hosting.AppHost-17.0.2` | `1cf769a4be9e` | `master` | No |
| #50 | Provider DNS/connect-time SSRF checks | `test/provider-uri-policy-connect-boundary` | `e14b7c5a9284` | `master` | No |
| #49 | OIDC ID-token sid / central-session correlation | `test/assert-oidc-sid-session-correlation` | `b381fcf10a15` | `master` | No |
| #45 | Durable issuer Back-Channel Logout delivery proposal | `docs/backchannel-logout-delivery-design` | `6d642ca9e02c` | `master` | No |
| #44 | Generic “Other Providers” future requirement | `docs/other-providers-future-requirement` | `94be08989959` | `master` | Yes |
| #42 | Extensible provider-platform direction | `docs/multi-category-provider-platform` | `647ea9328b5d` | `master` | Yes |
| #41 | Isolate BFF EF-store PostgreSQL test schema | `test/isolate-bff-ef-store-postgres-schema` | `29db4215f1b1` | `master` | No |
| #40 | BFF threat-model/code reconciliation | `docs/bff-threat-model-code-reconciliation` | `c507dfd7dc67` | `master` | No |
| #39 | BFF threat model and key requirements | `docs/bff-threat-model-and-key-requirements` | `1b07d9b082f7` | `master` | No |
| #38 | Project-status reconciliation after PR #32 | `docs/reconcile-project-status-2026-12-16` | `c54cd32409b7` | `master` | No |
| #37 | Security-review status correction after PR #32 | `docs/security-review-pr32-merged-status` | `c77ec487b646` | `master` | No |
| #36 | Coordinated PostgreSQL + Data Protection restore tests | `test/bff-container-coordinated-backup-restore` | `a0eaf89f20ee` | `master` | No |
| #35 | Private multi-container validation harness | `test/bff-container-validation-harness` | `eee93907ee0a` | `master` | Yes |
| #34 | Record PR #33 merge and BFF validation | `docs/record-pr33-merge-2026-12-16` | `83ed03865481` | `master` | No |
| #30 | BFF PostgreSQL validation gate | `ops/bff-postgresql-validation-plan-2026-12-15` | `a3419195026e` | `master` | No |
| #29 | Record PR #28 merge | `docs/record-pr28-merge-2026-12-15` | `8a49dacb59e7` | `master` | No |

### Register observations

- PR #56 is based on the open design branch from PR #45, not directly on `master`; its dependency chain must be respected.
- PRs #92 and #93 duplicate the same two audit deliverables and both target the same master baseline. PR #93 is the updated candidate; explicit owner disposition is still required before either merge/closure decision.
- PR #68 remains a proposal until rebased/updated to the current base, merged and validated; its N+1 rule is not yet an integrated master constraint.
- The Dependabot PRs are separate proposed dependency updates; do not infer that any package update has been adopted.
- Every head branch exists in the live branch list. The other ten branches are classified in Section 18.
- This register records metadata only. Review state, CI status and exact mergeability should be refreshed immediately before any PR-specific decision.


## 20. Latest PR #93 validation and source-to-test continuation — 2026-12-29 21:24 BRT

A fresh pull-request API read confirms PR #93 remains **open and Draft**, targeting `master` at base SHA `aead010f0797fc9750229ea8a6c3970a0564f342`. Its current head is `e795b129a5cde9c5ad905a2617daf8c86fb2ad10`.

- Exact-head validation: [Validate master run #52645410825](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52645410825) completed successfully against head `e795b129a5cde9c5ad905a2617daf8c86fb2ad10`.
- Job `validate`: success. Relative Markdown-link verification and docs-only validation succeeded. The scope detector, project discovery and setup steps completed; .NET setup, solution build/tests and issuer Docker build were skipped because the PR changes are documentation-only.
- The previously successful run #52638974540 validated the earlier head `2bec1665b03afa03ba4acefe068656abc22472fe`, not the current head. Run #52638962619 for intermediate commit `90d5faddb38135cb95f5791b395fece21034c0cf` was cancelled after the branch advanced. These earlier outcomes are historical and are superseded for current-head validation by #52645410825.
- The latest successful PR check in this historical snapshot still did **not** validate product code, the full solution test suite, PostgreSQL-backed tests or Docker. This limitation was subsequently addressed by current-master run #52853103779 (Section 58).

This update corrects the current-head references in the earlier test-to-workflow discussion; it does not change the audit's partial status, approve a merge, or authorize branch cleanup.


## 21. Latest PR head validation and historical full-suite log inspection — 2026-12-29 21:27 BRT

### Current PR #93 head

The two audit artifacts were updated in commits `d1812747e428844eefc917dfae8498eb7e2b1f04` and `023ac942294c6ffea4ed2719844f26fc1a19cadf`. The live PR API now reports PR #93 **open / Draft**, base `aead010f0797fc9750229ea8a6c3970a0564f342`, current head `023ac942294c6ffea4ed2719844f26fc1a19cadf`.

Exact-head Validate master run [#52645867571](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52645867571) completed successfully against `023ac942294c6ffea4ed2719844f26fc1a19cadf`. Its `validate` job passed relative Markdown-link verification and docs-only validation. .NET setup, solution build/tests and issuer Docker build were skipped by the changed-file scope. This is the current PR-head documentation check; earlier PR-head runs #52645410825 and #52638974540 validated earlier commits only.

### Historical source-affecting suite — exact scope and warnings

The latest source-affecting exact-merge-SHA run inspected in this pass is [#52196594283](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52196594283), on historical master commit `6356905643825dbff99f86ee20627ac1506be0d0` (PR #63 merge). The workflow job succeeded, and its decoded log shows:

- Release build succeeded with 0 errors and 3 warnings.
- `AuthGateway.Bff.Tests`: 32 passed, 0 failed, 0 skipped.
- `AuthGateway.Issuer.Tests`: 62 passed, 0 failed, 0 skipped.
- `AuthGateway.Bff.PostgreSql.Tests`: 24 passed, 0 failed, 0 skipped.
- Total evidenced in those three test assemblies: **118 passed, 0 failed, 0 skipped**.
- Issuer Docker image build step succeeded.

The three build warnings were: NU1903 for `YamlDotNet` 18.1.0 (high-severity advisory GHSA-r5w3-c3gf-w53h); obsolete `FromSqlInterpolated` use in `IssuerEndpoints.cs`; and a possible null argument in `OpenIddictPostgreSqlTokenScopeTests.cs`. These are findings from that historical SHA; verify current package/source state before treating them as still present or resolved.

`AuthGateway.slnx` includes all three test projects above and the PostgreSQL worker executable used by process-level scenarios. The workflow's full-suite path restores locked dependencies, builds Release and runs `dotnet test` on the solution with PostgreSQL 17 provisioned. This confirms what a full validation run should execute, but the 118-test result is **not** current-master evidence because its SHA is `635690...`, not audited master `aead010...`.

### Remaining validation boundary

No connected GitHub action for dispatching a workflow was available in this historical pass. The current-master full-suite gap was subsequently closed by run #52853103779. Do not promote the historical 118-test result or docs-only PR checks into evidence for `aead010...`; no production-readiness or security-audit conclusion is implied.


## 22. Additional subsystem and documentation-structure findings — 2026-12-29 21:31 BRT

### Provider federation and connect-time SSRF

The current master source contains connect-time protections; it would be inaccurate to describe them as wholly unimplemented:

- `ProviderUriPolicy.ValidateIssuerUri` and `ValidateEndpointUri` enforce absolute URI and scheme rules, reject user-info/fragments, restrict HTTP to Development loopback, and reject private/reserved/metadata address ranges.
- `ProviderUriPolicy.IsPublicAddress` covers IPv4 private/link-local/CGNAT/multicast/reserved ranges and IPv6 unique-local, link-local, mapped, NAT64, Teredo and 6to4 categories.
- `ProviderUriPolicy.CreateHandler` disables redirects and proxies, applies a five-second connect timeout, resolves DNS in `ConnectCallback`, rejects the complete answer set if any address is non-public (except Development loopback), and connects directly to a validated address.
- `OidcProviderAdapter.DiscoverAsync` validates the discovered issuer against the configured issuer and validates advertised authorization, token and JWKS endpoints. `Program.cs` configures the provider HTTP client with a ten-second request timeout and the dedicated handler.
- Master tests include fake-provider flow coverage and `ProviderTests.ProviderUriPolicy_RejectsMetadataAndPrivateEndpoints`, but do not include deterministic connect-time mixed-answer/rebinding regression tests.
- Open PR [#50](https://github.com/marcosbrandi/Auth-Gateway/pull/50) extracts an injectable `ConnectAsync` seam and adds four deterministic tests: mixed public/private DNS answers are rejected before connect; a later DNS answer rebinding to metadata is rejected; Development `localhost` accepts only loopback answers; and the handler disables proxy/redirects with the configured connect timeout. This is proposed test coverage, not integrated master evidence. The implementation exists on master; the regression-test enhancement remains open.

### Issuer Back-Channel Logout — queue intent exists; delivery engine does not

The previous broad statement that issuer-side durable delivery remains open needs this more precise boundary:

- `LogoutAsync` records `RevocationEvent` and calls `AddLogoutDelivery` for app-only and sign-out-everywhere flows. The `LogoutDelivery` entity, `LogoutDeliveryAttempt` entity, `DeliveryState` enum, EF DbSets, foreign keys, unique deduplication index and database migration/model snapshot exist on master. Pending delivery intent is therefore partially implemented.
- There is no issuer dispatcher/worker, no code that materializes or persists `EncryptedLogoutToken`, no attempt writer, no HTTP sender, no acknowledgement processing, no retry scheduler and no dead-letter processing. `LogoutDeliveryAttempt` is currently schema/model only; code search found no product writes to it.
- `AddLogoutDelivery` stores the internal `OpSession.Id` in `TargetSessionId`; `CentralSession` persists only `SessionIdHash`. The original OIDC `sid` cannot be reconstructed from that hash for asynchronous delivery. The proposed design calls for a protected recoverable sid representation before the sender can be implemented safely.
- **Fan-out defect in current sign-out-everywhere enqueue:** `CentralSession.TerminateAllAsync` returns all affected sessions, but the enqueue loop iterates client grants and passes only the initiating browser's `session` object to `AddLogoutDelivery`. It does not create one delivery for every affected `(client, terminated OP session)` pair. This must be corrected and tested before treating account-wide delivery intent as complete.
- Open PR [#45](https://github.com/marcosbrandi/Auth-Gateway/pull/45) contains a design proposal, not the missing worker. It explicitly documents the queue/worker gap, missing recoverable `sid`, incomplete fan-out, stable encrypted token requirements, leases/fencing, HTTP classification, retry/dead-letter, endpoint eligibility and operational requirements. These remain proposed; no implementation authorization is inferred from the design PR.

### Canonical documentation structure and decision index

A fresh structural review of the exact master tree found:

- `README.md`: 474 lines. It contains a stale 51-branch count as current, a large practical-example section, a source-material section, and a 2026 development-policy/memory instruction section. The shared documentation standard says README is a concise front door and must not contain chronological PR/CI narratives, one-off history or copied agent instructions. Preserve useful examples by moving/linking them to topic guides; reduce README to current identity, capabilities, approved direction, concise progress and navigation.
- `docs/project-status.md`: 743 lines. Its first current-status block is followed by many historical slice/PR/CI handoffs from 2026-12-12 through 2026-12-28. This is a replaceable current-state snapshot mixed with history; retain dated evidence but move it to `docs/project-history.md` or focused topic records.
- `docs/project-roadmap.md`: 273 lines. It contains active phases and queue plus multiple dated reconciliation/history sections. The canonical roadmap should retain active/planned work, acceptance criteria, dependencies, statuses and latest exact implementation ref; historical snapshots belong in project history.
- `docs/project-history.md`: 59 lines and currently ends with PR #84-era milestones; it lacks later PR #91 and the subsequent audit/branch inventory events. It should become the chronological home for preserved dated events moved out of status/roadmap.
- `PROJECT_MEMORY.md`: 972 lines and contains extensive chronological implementation/CI history. The adopted standard defines it as a concise branch-aware handoff, not a substitute for project history or roadmap. Reduce it only after preserving the useful historical evidence in the canonical records.
- `docs/decisions/` contains ADR-001 through ADR-008, but two different files are both numbered ADR-006 (`ADR-006-dynamic-provider-registry.md` and `ADR-006-token-entry-session-association.md`). No `docs/decisions/README.md` exists. Add a canonical index that lists exact filenames/titles/status and flags the duplicate identifier; do not silently renumber either durable decision without owner review.

These are structure and synchronization findings, not permission to discard history. The reconciliation must preserve evidence and links while separating current state, active roadmap, history, durable decisions and handoff memory.


## 23. Roadmap-to-codebase and canonical-document reconciliation — 2026-12-29 21:38 BRT

### Current authoritative ref and PR validation

- The implementation baseline remains `master` at `aead010f0797fc9750229ea8a6c3970a0564f342`, the merge commit of PR #91. PR #91 is merged; it reconciles the branch-cleanup lifecycle and is not product feature delivery.
- The detailed audit/plan candidate is PR #93, open and Draft, based on that master SHA. Its latest head is `9251b00aa4058e3bc7de7c8b6251d350e26d8905`; exact-head documentation validation [#52646805592](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52646805592) succeeded. The latest commit only normalized execution-plan section numbering; the full audit additions and current validation evidence are present in the branch files.
- Live inventory recheck: **35 remote branches and 25 open PRs**; every open PR head ref exists in the branch list. This supersedes older 51/55-ref snapshots in current-state documents. PR #93 and duplicate PR #92 are both open Draft; #93 remains the updated working candidate. Neither has been merged or closed.

### Roadmap phase-by-phase reconciliation against current master

| Roadmap phase | Codebase/test evidence found | Reconciliation and remaining acceptance work |
|---|---|---|
| 0 — Governance and architecture foundation | .NET 11 solution, Clean Architecture/vertical-slice projects, PostgreSQL/OpenIddict, CI, adopted v1.5.0 governance, local cleanup workflows; PRs #82–#91 integration history. | Broad phase label is plausible, but the checkboxes combine multiple outcomes. Current branch inventory and exact baseline need refresh. Workflow standardization in Repo-Governance is outside this Auth-Gateway task; retain local v1.5.0 conformance until an explicit later adoption. |
| 1 — OIDC issuer and central session lifecycle | Issuer endpoints, discovery/JWKS, Authorization Code + PKCE, sessions, refresh rotation/replay handling, grant/token associations, logout/revocation and daily bounded token-entry cleanup; issuer and PostgreSQL test projects exist. Current-master run #52853103779 passed 64 Issuer tests plus 24 BFF PostgreSQL and 32 BFF tests. | Core implementation is integrated and the full suite passed on current master. Independent protocol/security review remains. Distinguish already-issued self-contained JWT residual validity from online revocation. The daily 90-day token-creation-age worker is not either approved retention purge. |
| 2 — Upstream Identity Providers | OIDC adapter/provider instance model, issuer/endpoint validation, ID-token validation, exact `(issuer, subject)` identity mapping, client/provider/user eligibility intersection. `ProviderUriPolicy` already implements connect-time DNS validation/pinning, rejects mixed private/public answers, disables proxy/redirect and bounds connection/request timeouts. | Roadmap's SSRF implementation claim is supported. Deterministic connect-time mixed-answer/rebinding/localhost regression tests are proposed by open PR #50, not integrated. Complete remaining provider lifecycle/security review and production provider selection/validation. |
| 3 — Client credentialing and administration | Client registration/approval, client categories, redirect/provider allowlists, one-time secret/verifier handling, provider registration, write-only secret handling and connection-test path are present in issuer code/tests. | Core portal integrated; administrator recovery, bootstrap/production operations and migration/bootstrap procedure remain operational acceptance work. Keep these separate from implemented UI/API behavior. |
| 4 — Consumer BFF implementation | `AuthGateway.Bff`, EF adapter, session/token services, back-channel logout reception, PostgreSQL session persistence, lease/fencing, cleanup/readiness and sample projects; test assemblies include BFF integration and PostgreSQL scenarios. | Implementation is integrated; package is unpublished, public API not frozen and `AuthGateway.Templates` absent. Consumer adoption and production recovery/operations are separate. Do not use the old architecture overview's proposed-only BFF language as current truth. |
| 5 — Security, resilience and operations | Provider SSRF controls, issuer/BFF rate-limiting code, audit events, session/replay protections, token-entry cleanup worker, BFF cleanup/readiness and coordinated backup test. | Partial. 180-day refresh-history and two-year security/administration audit purge jobs remain absent. Logout queue intent exists, but no issuer dispatcher/worker, encrypted token materialization, attempt persistence, HTTP sender, acknowledgement, retry or dead-letter engine. Sign-out-everywhere enqueue fan-out is incomplete. Operational recovery, telemetry/alerts, deployment/key controls, drills and independent review remain open. |
| 6 — Other Providers | No generic non-identity provider model/adapter/capability/credential platform in current master. | Direction only. Draft PRs #42/#44 are proposals; keep all generic provider acceptance criteria Pending until contracts and a first adapter are integrated and validated. |
| 7 — Release and ecosystem adoption | BFF and issuer code exist; no published package or production release/deployment evidence was found. | Planned. Versioning/publication, production topology/key/migration procedures, operational readiness and independent consumer PR validation remain future gates. |

The table is a phase-level reconciliation, not yet a reproducible progress calculation. Several existing checkboxes are compound and must be split into atomic, comparable criteria before any percentage is published. Open PRs are not integrated completion.

### Canonical-document drift confirmed on exact master

- **README.md (474 lines):** the current summary still reports a 51-ref branch inventory and describes four eligible refs as removed, even though the live snapshot is 35 refs/25 open PRs. It repeats implementation status and has a long practical-example section that should move to topic guides. It has no decision-index link and should remain a concise project front door. Do not add progress percentages until the roadmap criteria are repaired.
- **docs/project-roadmap.md (273 lines):** the header still identifies `master` at stale SHA `7f502ac...`; the phase overview and acceptance list omit later PR #89–#91 reconciliation context. The active phases are broadly aligned but contain broad/compound criteria. Phase 5's “durable Back-Channel Logout delivery/outbox” wording overstates what exists unless explicitly labelled queue intent partially implemented and delivery engine not implemented. The roadmap contains several dated reconciliation narratives that belong in project history; retain active criteria/queue and concise evidence references.
- **docs/project-status.md (743 lines):** the baseline still cites `7f502ac...`, old branch count and old open-work snapshots. It is a current-state snapshot followed by extensive dated handoffs and repeated CI narratives. Replace its snapshot section with current facts and move significant history to `docs/project-history.md`; avoid deleting evidence.
- **docs/architecture/overview.md:** the opening “target architecture foundation. No production implementation is implied” is globally false for the repository's implemented issuer, provider administration and BFF. Several sections still describe already-integrated BFF/issuer features as proposed. Split current implementation from target/planned capabilities and retain the explicit no-production-readiness boundary. Do not replace the disclaimer with an unqualified production-ready claim.
- **docs/project-history.md (59 lines):** contains significant PR #82–#84 history and earlier milestones, but lacks PR #89, #90 and #91 events and the subsequent current 35-branch audit snapshot. Add concise dated milestones with exact PR/merge/validation/cleanup evidence; old branch counts remain historical.
- **PROJECT_MEMORY.md (972 lines):** includes a large chronological history and repeated handoffs. The adopted standard defines it as concise branch-aware engineering memory, not the roadmap/history. Preserve useful evidence in canonical history/status/topic records before reducing it.
- **docs/decisions/:** ADR-001 through ADR-008 exist, but two distinct records both use ADR-006 in their filenames/titles (`ADR-006-dynamic-provider-registry.md` and `ADR-006-token-entry-session-association.md`). No `docs/decisions/README.md` exists. Add an index that lists exact filenames/titles/status and flags the identifier collision for owner decision; do not silently renumber either record.
- **ADR-008:** the accepted SSE-only decision is correctly bounded: no SSE endpoint is implied, and SignalR is explicitly rejected, not a fallback. Preserve this wording when reconciling README and architecture docs.
- **Tracking issue #57:** its current-state block has been refreshed with the 35-branch/25-PR inventory, current PR #93 head and latest exact-head docs validation. It must be updated again after roadmap/documentation reconciliation changes.

### Scope and evidence limits

The current branch inventory has no branch approved for deletion. Keep the ten non-open-PR refs individually classified as preserved/retained pending their relevant policies; do not manually delete or invoke cleanup as part of this documentation audit. The full current-master .NET/PostgreSQL suite was subsequently validated by run #52853103779 on exact SHA `aead010f0797fc9750229ea8a6c3970a0564f342`; the historical 118-test run remains evidence only for its earlier SHA. No production readiness, independent security audit, deployment, package publication or consumer adoption is claimed.


## 24. ADR inventory and latest exact-head verification — 2026-12-29 21:42 BRT

### Decision-record inventory

The exact master directory listing contains nine ADR files across eight numeric identifiers. Current metadata from each file:

| Identifier / file | Title | Status/date | Index/reconciliation note |
|---|---|---|---|
| ADR-001 `ADR-001-responsibility-boundary.md` | Auth-Gateway Responsibility Boundary | Accepted, 2026-12-04 | Include in canonical index. |
| ADR-002 `ADR-002-external-identity-linking.md` | Stable External Identity Linking | Accepted, 2026-12-04; updated 2026-12-04 | Include in canonical index. |
| ADR-003 `ADR-003-oidc-protocol-and-client-flow.md` | OIDC Protocol and Client Flow | Accepted (core), owner accepted 2026-12-12 | Include core status and later decision date. |
| ADR-004 `ADR-004-application-architecture.md` | Application architecture — Clean Architecture and Vertical Slices | Accepted, 2026-12-04 | Include in canonical index. |
| ADR-005 `ADR-005-hosting-and-deployment.md` | Hosting and Deployment Reference | Proposed; owner explicitly keeps proposed until joint final phase | Must not be represented as approved deployment architecture. |
| ADR-006 `ADR-006-dynamic-provider-registry.md` | Dynamic External Authentication Provider Registry | Accepted, 2026-12-12 | Duplicate numeric identifier; preserve filename pending owner decision. |
| ADR-006 `ADR-006-token-entry-session-association.md` | Token-entry, OP-session and refresh-family association | Accepted 2026-12-20; implementation integrated/validated 2026-12-27 | Duplicate numeric identifier; preserve filename pending owner decision. |
| ADR-007 `ADR-007-docker-first-development.md` | Aspire + Docker Development Environment | Accepted, 2026-12-04; DEV-only scope | Index scope as DEV, not production hosting. |
| ADR-008 `ADR-008-live-ui-updates-sse.md` | Server-to-browser live updates with Server-Sent Events | Accepted, 2026-12-25 | SSE exclusive for future one-way updates; no endpoint implied; SignalR rejected. |

The general `docs/README.md` links ADR-001–ADR-008 but omits the token-entry/session ADR-006, and no `docs/decisions/README.md` exists. The decision-index work must link both ADR-006 files and clearly flag the duplicate number without renumbering or changing historical links absent owner direction.

### Latest PR #93 exact-head check

After the roadmap and document reconciliation update, PR #93 remains open/Draft and targets master `aead010f0797fc9750229ea8a6c3970a0564f342`. Its latest head is `b329c35c404d3cbd12378d1ccb647bf36859d68c`. Exact-head Validate master run [#52647397945](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52647397945) completed successfully. The job passed relative Markdown-link verification and docs-only validation; .NET setup, solution build/tests and issuer Docker build were skipped because only audit/plan Markdown changed. This does not validate product code or the current-master .NET/PostgreSQL suite.

No merge, closure of duplicate PR #92, branch deletion, production readiness approval, package publication or deployment is authorized by this audit.


## 25. Roadmap checkbox baseline and progress-calculation boundary — 2026-12-29 21:44 BRT

A parser over the exact `master` roadmap at `aead010f0797fc9750229ea8a6c3970a0564f342` identified **66 existing checkbox rows**: 40 checked and 26 unchecked. This is a source-document inventory, not a defensible progress metric; several checked and unchecked rows combine multiple independent deliverables, validation levels or operational outcomes.

| Phase | Existing checkbox rows | Checked | Unchecked | Audit observation |
|---|---:|---:|---:|---|
| 0 — Governance and architecture foundation | 9 | 9 | 0 | Includes foundational architecture and multiple separate cleanup PR/validation events; split product foundation from individual governance lifecycle evidence. |
| 1 — OIDC issuer and central session lifecycle | 10 | 10 | 0 | Broad criteria combine distinct protocol, session, token, logout, diagnostics and cleanup invariants; map each to implementation and named tests. |
| 2 — Upstream Identity Providers | 6 | 4 | 2 | SSRF implementation is present; deterministic connect-time regression tests remain proposed in PR #50. Separate implementation from test assurance and provider operations. |
| 3 — Client credentialing and administration | 7 | 5 | 2 | Core admin behaviors exist; administrator recovery and production migration/bootstrap procedures remain pending. |
| 4 — Consumer BFF implementation | 9 | 5 | 4 | Split BFF behavior, persistence adapter, PostgreSQL/process tests, public API freeze, package publication, template and consumer adoption. |
| 5 — Security, resilience and operations | 11 | 5 | 6 | Split the daily OpenIddict cleanup, refresh-history purge, security-audit purge, BCL pending intent, BCL delivery engine/fan-out, BFF recovery, telemetry and production drills. |
| 6 — Other Providers | 8 | 2 | 6 | Two direction/terminology criteria are checked; all generic provider model/contracts/adapter delivery remains pending. |
| 7 — Release and ecosystem adoption | 6 | 0 | 6 | Release, deployment, disaster recovery, monitoring, consumer adoption and production-readiness gates remain pending. |
| **Total** | **66** | **40** | **26** | Raw checkbox totals must not be converted to percentages. |

The equal-weight method requires one objectively verifiable, comparable active acceptance unit per criterion. Before calculating progress, split compound rows, remove repeated historical PR milestones from active criteria, define acceptance tests/evidence and dependencies, and reclassify each unit against the exact master SHA. Do not simply calculate `40/66`; that would overweight broad rows and conflate implementation, validation, publication and operational readiness.


## 26. Final source-search sweep and latest verified audit revision — 2026-12-29 21:46 BRT

A repository code-search sweep for the old current-master SHA `7f502ac030016a69d1bc0a2f6c3d2f60d4974fb1` found four references: `docs/project-roadmap.md` and `docs/project-status.md` use it as the current baseline (stale); `PROJECT_MEMORY.md` line 10 uses it as current HEAD (stale); `PROJECT_MEMORY.md` line 12 records PR #90's historical merge SHA (correct historical evidence). `docs/governance/LOCAL-BRANCH-CLEANUP.md` also records the PR #90 merge SHA as a dated historical event (correct). No change should rewrite the historical PR #90 merge evidence.

A search for the old 51-ref count found only the root README current summary; its branch inventory statement is stale. The 55-branch count appears in dated project-history records and is historical. The architecture overview's blanket “No production implementation is implied” is the sole occurrence found by the corresponding search and needs correction in context, not deletion of the production-readiness caveat.

The roadmap contains 66 checkbox rows (40 checked/26 unchecked); these are not atomic/comparable and must not be used to calculate 40/66 progress. The ADR inventory and canonical index gap are recorded in Section 24.

At the time of this record, PR #93 head `76e57581590e3f8fa20ca4b02a14b8ab65742bc4` passed exact-head docs validation in [#52647548527](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52647548527). It ran relative Markdown-link verification and docs-only validation successfully; .NET and Docker steps were skipped. PR #93 remains open/Draft against master `aead010...`. This evidence validates the prior audit/plan revision only; later changes require their own exact-head check.


## 27. Latest consolidated audit revision and acceptance-criteria decomposition — 2026-12-29 21:52 BRT

### Current audit branch and validation

- Authoritative implementation baseline remains `master` at `aead010f0797fc9750229ea8a6c3970a0564f342`.
- PR [#93](https://github.com/marcosbrandi/Auth-Gateway/pull/93) remains open and Draft on `docs/consolidated-audit-alignment-plan`, current head `0654f14cdd35ad488f72e475f9f1d26e242527c0`, based on the master SHA above.
- Exact-head validation [#52649312990](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52649312990) completed successfully. Relative Markdown-link verification and docs-only validation passed. .NET setup/build/tests and Issuer Docker image build were skipped because the changed files are Markdown-only. This does not validate product code or satisfy the current-master full-suite gate.
- The execution plan now contains 108 uniquely identified candidate acceptance criteria across Phases 0–7, replacing the 66 compound checkbox rows as the proposed measurement inventory. This is an initial decomposition for review, not a published progress calculation. No percentages are calculated.

### Governance baseline verification

- The published Repo-Governance [v1.5.0 release](https://github.com/marcosbrandi/Repo-Governance/releases/tag/v1.5.0) is verified. Annotated tag object `9254ba7fcadc0098cf410cd0ff8074d58c81cb0f` peels to exact commit `40defd73fb4fbb11e5aa0f53969fd5989dab745b`.
- Auth-Gateway's `docs/governance/SHARED-GOVERNANCE.md` records the same exact commit, adoption PR merge `507883e1094d5251f457bf1b6db11d5fa3c5c657`, and successful exact-merge validation [#51717012444](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/51717012444). The v1.5.0 adoption is therefore verified.
- The Repo-Governance README and VERSIONING.md at the v1.5.0 tag still describe v1.4.0 as latest and Decision 0007 as not yet published. These are stale summaries inside the tagged source; they do not override the immutable release/tag identity or Auth-Gateway's exact-SHA adoption record. Correcting Repo-Governance itself is outside this Auth-Gateway workstream.

### Remaining evidence boundary

- The live branch/PR inventory in the audit remains the 35-branch / 25-open-PR snapshot captured at 2026-12-29 21:22 BRT and summarized in issue #57 at 21:46 BRT. It has not been refreshed in this revision; refresh before final sign-off or any cleanup decision.
- Current-master full .NET/PostgreSQL test execution against `aead010...` remains unverified. Historical exact-merge run #52196594283 is not current-master evidence.
- PR #92 remains open as a duplicate proposal; no closure is authorized. No merge, branch deletion, product-code change or workflow-standardization change occurred in this revision.


## 28. Roadmap criterion-to-source/test traceability — source inspection pass — 2026-12-29 21:54 BRT

This section maps the 108 candidate criteria in execution-plan Section 26 to representative source and test artifacts on `master` SHA `aead010f0797fc9750229ea8a6c3970a0564f342`. It is a **source inspection map**, not a claim that every criterion has exhaustive focused-test coverage. The full current-master .NET/PostgreSQL suite did run successfully in #52853103779; independent security review and criterion-by-criterion mapping remain open.

### Phase 1 — OIDC issuer and central session lifecycle

| Criteria | Source artifacts inspected | Test methods present on master | Evidence boundary |
|---|---|---|---|
| P1-01a/b | `src/AuthGateway.Issuer/IssuerEndpoints.cs` | `IssuerTests.Discovery_AdvertisesCodeFlowPkceAndJwks`; `IssuerTests.Jwks_PublishesSigningKey` | Source and test definitions present; current-master full suite not executed in this audit. |
| P1-02–P1-05 | `IssuerEndpoints.cs`, `CentralSession.cs` | `TokenFlowTests.FullFlow_CodeTokensUserInfoAndSingleGrant`; `TokenFlowTests.CodeReplay_AndWrongVerifier_AreRejected`; `TokenFlowTests.OfflineAccess_RequiresConsent_ThenRefreshRotatesWithoutGrace`; `TokenFlowTests.ConsentDenied_RedirectsAccessDenied` | Representative protocol-flow coverage is present. Separate consent, token, and UserInfo assertions should be retained as distinct criterion evidence. |
| P1-06–P1-09 | `CentralSession.cs`, `IssuerEndpoints.cs` | `TokenFlowTests.Logout_ConfirmationAntiforgery_AppOnlyThenEverywhere`; `TokenFlowTests.IdleExpiredSession_RequiresSignInAgain`; `OpenIddictPostgreSqlTokenScopeTests.AppOnlyLogout_RevokesOnlyTargetRefreshFamilyButLeavesDefaultJwtEntriesUsable` | App-only behavior is explicitly characterized; sign-out-everywhere remains Partial because issuer-side delivery/fan-out is incomplete (Phase 5). |
| P1-10 | `SecurityAudit.cs`, `IssuerEndpoints.cs` | `ProviderTests.MalformedDiscovery_ShowsErrorAndAudits`; `OpenIddictPostgreSqlTokenScopeTests.Refresh_MissingTokenAssociation_FailsClosedAndWritesSafeAudit` | Audit write paths have representative tests; retention purge is separate and absent. |
| P1-11 | `IssuerEndpoints.cs` and issuer host configuration | No dedicated rate-limit test was identified in the inspected test files | Implementation presence is not a complete abuse-control/production tuning validation. Search remaining test and host configuration before final status. |
| P1-12–P1-16 | `TokenEntryAssociationHandler.cs`, `TokenEntryAssociationCleanupService.cs`, `TokenEntryAssociationCleanupWorker.cs`, migration `20261220230000_AddTokenEntryAssociations.cs` | `OpenIddictPostgreSqlTokenScopeTests.Refresh_RequiresLiveCentralSession_EvenWithOfflineAccess`; `Refresh_MissingTokenAssociation_FailsClosedAndWritesSafeAudit`; `TokenAssociationCleanup_PrunesOnlyOrphanedAssociationsAndIsIdempotent`; `ConcurrentRefreshReuse_RevokesOnlyTheExactSessionFamily`; `RefreshFamilies_AreIsolatedByResourceAndUniqueWhileActive`; `AddTokenEntryAssociationsMigration_BackfillsExistingFamilyResource` | Strong source-to-test mapping exists. The exact merge-SHA test run #52196594283 is historical evidence on `635690...`, not current-master execution. |

### Phase 2 — Upstream Identity Providers

| Criteria | Source artifacts inspected | Test methods present on master | Evidence boundary |
|---|---|---|---|
| P2-01–P2-02 | `src/AuthGateway.Issuer/ProviderAdapter.cs`, `ProviderEndpoints.cs`, provider model in `AuthGateway.Domain/Entities.cs` | `ProviderTests.ProviderSignIn_CreatesQuarantinedAccountAndIssuesTokens`; `SameIssuerDifferentInstance_CreatesDistinctAccounts` | Generic OIDC adapter and provider-instance behavior have representative test definitions. |
| P2-03–P2-04 | `ProviderAdapter.cs` (including URI/DNS policy) | `ProviderTests.ProviderUriPolicy_RejectsMetadataAndPrivateEndpoints` | Basic unsafe URI/private endpoint test exists; mixed-answer/rebinding/localhost deterministic regression tests remain proposed in open PR #50 and are not integrated. |
| P2-05 | `ProviderAdapter.cs`, `ProviderEndpoints.cs` | `ProviderTests.ProviderSignIn_CreatesQuarantinedAccountAndIssuesTokens`; `StaleUpstreamAuthTime_FailsMaxAgeAndIsForwarded`; `PromptLogin_IsForwardedUpstreamAndFreshAuthTimePasses` | Representative upstream token and authentication-time behavior is covered in test source. |
| P2-06 | Provider identity resolution in `ProviderAdapter.cs` and provider persistence | `ProviderTests.SameEmailDifferentSubject_CreatesDistinctAccounts`; `SameIssuerDifferentInstance_CreatesDistinctAccounts`; `TombstonedIdentity_DeniesSilentReregistration` | Exact subject/issuer and identity lifecycle cases are represented. |
| P2-07 | `ProviderEndpoints.cs`, client/provider policy in `AdminEndpoints.cs` | `ProviderTests.ProviderNotInClientAllowlist_IsNotOfferedAndStartIsRejected`; `DisabledIdentity_IsHiddenAndCallbackDenied`; `ProviderDisabledAfterSignIn_BlocksAuthorize`; `DirectLoginSession_CannotAuthorizeClientThatRejectsProvider` | Eligibility intersection has focused test definitions. |
| P2-08–P2-10 | No integrated implementation/test artifact for the pending acceptance items | No integrated test methods for the proposed DNS adversarial matrix; no production provider selection evidence | PR #50 remains proposed; provider lifecycle/security review and production provider selection remain pending. |

### Phase 3 — Client credentialing and administration

| Criteria | Source artifacts inspected | Test methods present on master | Evidence boundary |
|---|---|---|---|
| P3-01–P3-03 | `src/AuthGateway.Issuer/AdminEndpoints.cs`, client model/persistence | `AdminTests.Client_ApproveShowsSecretOnce_AndTokenFlowWorks_BlockStopsIt`; `AdminTests.Spa_ApprovedWithoutSecret_OfflineAccessRefused`; `AdminTests.Bootstrap_WrongSecretDenied_RightSecretGrantsOnce` | Registration/approval, SPA credential behavior and bootstrap paths have representative tests; map client categories separately before final acceptance. |
| P3-04 | `AdminEndpoints.cs`, redirect validation in issuer/client policy | `AdminTests.ClientRequest_WildcardOrHttpRedirectRejected` | Negative redirect validation is present. |
| P3-05 | `AdminEndpoints.cs`, `ProviderEndpoints.cs` | `ProviderTests.ProviderNotInClientAllowlist_IsNotOfferedAndStartIsRejected` | Client/provider allowlist behavior has a focused test. |
| P3-06–P3-07 | `AdminEndpoints.cs`, credential verifier persistence | `AdminTests.Client_ApproveShowsSecretOnce_AndTokenFlowWorks_BlockStopsIt` | One-time display is explicit in the test name; add direct storage-verifier assertions to the evidence map if the implementation criterion requires them. |
| P3-08–P3-10 | `AdminEndpoints.cs`, `ProviderEndpoints.cs` | `AdminTests.Provider_EnableRequiresSuccessfulTest_SecretWriteOnly` | Provider registration/activation and write-only secret behavior are represented by a focused test. |
| P3-11–P3-12 | No completed recovery or production bootstrap/migration procedure artifact was identified | No operational recovery or production migration drill is claimed | Pending; source/test presence cannot replace operator validation. |

### Phase 4 — Consumer BFF implementation

| Criteria | Source artifacts inspected | Test methods present on master | Evidence boundary |
|---|---|---|---|
| P4-01–P4-03 | `src/AuthGateway.Bff` and BFF endpoint/identity services | `BffTests.FullLoginSessionCsrfLogoutAgainstRealIssuer`; `BffTests.DeniedProvisioningIssuesNoSession`; `BffTests.LinkingPreservesOriginalSession`; `ExpiredAndOverlongLinkTransactionsAreRejected` | Login, fail-closed provisioning and explicit account-link transaction behavior have representative tests. |
| P4-04 | `src/AuthGateway.Bff.EntityFrameworkCore/EfBffSessionStore.cs` | `BffTests.DurableSessionSurvivesConsumerRestart`; `PostgreSqlSessionStoreTests.Two_independent_service_providers_share_durable_sessions_and_fenced_refresh_state` | Durable session behavior is represented in integration and PostgreSQL test source. |
| P4-05 | `EfBffSessionStore.cs`, BFF refresh service | `PostgreSqlSessionStoreTests.Expired_lease_takeover_fences_a_stale_worker_commit`; `Two_os_processes_share_postgresql_sessions_leases_and_logout_state_across_restart`; `Two_bff_processes_redeem_one_refresh_token_and_share_the_committed_ticket` | Lease/fencing and cross-process coordination have dedicated test definitions. |
| P4-06–P4-07 | BFF logout/antiforgery middleware and endpoints | `BffTests.FullLoginSessionCsrfLogoutAgainstRealIssuer`; `EfStoreEnforcesExpiredLeaseAndAtomicClientScopedLogout` | Local logout and CSRF are exercised in integration test source. |
| P4-08–P4-09 | `src/AuthGateway.Bff/BackchannelLogout.cs` | `BffTests.BackchannelLogoutIsScopedAndDuplicateDeliveryIsIdempotent`; `BackchannelLogoutRevokesAndRejectsReplay`; `BackchannelLogoutRejectsOversizedDuplicateAndMalformedTokenInputs`; `DefaultBackchannelHandlerDoesNotFollowRedirects` | Consumer-side receipt/validation/replay behavior is represented. It does not prove issuer-side delivery. |
| P4-10–P4-11 | Consumer sample, `AuthGateway.Bff.EntityFrameworkCore`, PostgreSQL test project | `PostgreSqlSessionStoreTests` scenarios listed above; `PostgreSqlSessionCleanupTests.Cleanup_deletes_expired_sessions_in_bounded_batches_and_preserves_live_or_ambiguous_leases` | Test projects and sample artifacts exist; full exact-current-master execution remains P1-17. |
| P4-12–P4-16 | No frozen public package API, published package, reusable Blazor component, `AuthGateway.Templates` project or consumer adoption record in master | No integrated tests for those planned deliverables | Pending; open PRs/design documents do not count as integrated implementation. |

### Phase 5 — Security, resilience and operations

| Criteria | Source artifacts inspected | Test methods present on master | Evidence boundary |
|---|---|---|---|
| P5-01–P5-04 | No separate refresh-history or security-audit purge worker/service was found in the audited source tree | No purge-specific PostgreSQL tests identified | Both approved retention purge jobs and their boundary/idempotency tests remain absent. |
| P5-05–P5-10 | Issuer logout queue/persistence artifacts and current fan-out code; BFF receiver is separate | BFF receiver tests do not validate issuer delivery; no integrated issuer sender/retry/dead-letter test suite was identified | Pending-intent persistence is Partial. Recoverable `sid`, sender, attempt persistence, retries, acknowledgement, dead-letter and complete fan-out remain gaps. |
| P5-11 | BFF refresh/recovery implementation | `BffTests.AmbiguousRefreshResponsesRetireTheLocalSession`; `CancellationAfterRefreshDispatchRetiresTheLocalSession`; `PostgreSqlSessionStoreTests.Crash_after_refresh_dispatch_retires_session_without_redeeming_the_token_again`; `Crash_after_issuer_response_before_refresh_commit_retires_session_without_replay` | Important recovery scenarios are tested; remaining review and operational recovery acceptance are not complete. |
| P5-12 | No complete telemetry exporter/alerting/retention configuration was identified | No telemetry/alert integration tests identified | Pending. |
| P5-13a | PostgreSQL coordinated backup/restore test and key-ring implementation | `PostgreSqlCoordinatedBackupTests.Coordinated_database_and_key_ring_backup_restores_existing_bff_ticket`; `PostgreSqlSessionStoreTests.DataProtectionKeyRingBackupRestoreRecoversTicketsAndMissingKeyRingFailsClosed` | Automated test evidence exists; production backup/restore and incident-response drills remain unverified. |
| P5-14a/b | Host security/configuration and Data Protection key requirements | `BffTests.ProductionWithoutKeyEncryptionCertificateFailsClosed`; `ProductionWithoutKeyRingFailsClosed`; `InMemoryStoreOutsideDevelopmentFailsClosed` | Fail-closed configuration tests exist; production endpoint/network and key lifecycle drills remain pending. |

### Phase 6 and Phase 7

- **Phase 6 (P6-01–P6-11 (including the split P6-02a/b, P6-06a/b/c and P6-09a/b criteria)):** current master contains the OIDC-specific adapter/model boundary and project direction, but no generic non-identity provider lifecycle, adapter/capability platform, credential custody, delegated-token lifecycle or end-to-end non-identity provider. The current test inventory does not demonstrate those pending capabilities. PRs #42 and #44 remain proposals.
- **Phase 7 (P7-01–P7-10 (including the split P7-08a/b and P7-09a/b criteria)):** no production release, package publication, deployment approval, RPO/RTO drill, consumer cutover or production-readiness authorization is claimed. Existing coordinated backup tests and current CI do not satisfy these operational/release gates.

### Evidence classification and next review

1. A test method's presence is **test-source coverage**, not a passing result. The historical exact-merge run #52196594283 on `635690...` is the latest source-affecting full-suite evidence identified in this audit; it does not prove the same tests passed against `aead010...`.
2. The test inventory above is representative. Before marking the 108 criteria final, inspect all relevant source and test methods, confirm each criterion's positive and negative cases, identify missing tests, and tie executed results to the exact commit that contains the implementation.
3. The BFF coordinated backup test proves an automated test scenario, not a production backup/restore drill. Likewise, BFF Back-Channel Logout receiver tests do not prove issuer delivery.
4. The absence statements in this section are scoped to the current master tree and the test files inspected. They are not a claim that no proposal, branch or external operational process exists.
5. The full current-master .NET/PostgreSQL validation gate remains open. Documentation-only PR #93 runs must not be represented as product-code test evidence.


## 29. Acceptance-criteria atomicity refinement — 2026-12-29

The initial 97-row candidate inventory in execution-plan Section 26 was reviewed against the adopted Repo-Governance acceptance-criterion quality rule. Ten criteria that bundled distinct endpoints, policy outputs, operational procedures, or consumer deliverables were split into independently verifiable criteria. The revised inventory contains **108 uniquely identified criteria**.

The following ID families were split; suffixes preserve traceability to the original criterion family:

- `P0-06a/b`: open-PR branch protection versus abandoned-branch review.
- `P1-01a/b`: OIDC discovery metadata versus JWKS publication.
- `P1-04a/b`: access-token claims/scopes versus ID-token claims/scopes.
- `P5-13a/b`: documented backup/restore procedures versus executed operational drills.
- `P5-14a/b`: endpoint/network exposure validation versus secret/certificate/Data Protection key lifecycle validation.
- `P6-02a/b`: distinct product-model categories versus administration UX distinction.
- `P6-06a/b/c`: credential custody, rotation, and audit as separate controls.
- `P6-09a/b`: consumer grant/authorization boundary versus audit/diagnostics.
- `P7-08a/b`: independent security review versus production runbooks.
- `P7-09a/b`: consumer contract validation versus staged consumer adoption.

This refinement changes the candidate denominator, not the project's implementation status. New split criteria inherit the prior family status only where the specific outcome is supported; otherwise they are Pending (for example, the generic Other Providers model remains Pending while its UX direction is only Partial). No progress percentages are authorized yet. Remaining families must still be reviewed for criterion size, comparability, dependencies, and exact-SHA evidence before roadmap adoption.


## 30. Architecture overview and decision-index reconciliation — 2026-12-29

The target-only disclaimer in `docs/architecture/overview.md` and the final disclaimer in `docs/README.md` were confirmed inconsistent with the audited implementation. They have been corrected on the audit/alignment branch:

- `docs/architecture/overview.md` now identifies the audited implementation baseline and separates integrated issuer, OIDC provider, account/session, administration, BFF and PostgreSQL capabilities from the explicitly planned BCL delivery, retention, reusable package/template, Other Providers and production-readiness work.
- The architecture component table now assigns an implementation state and names the remaining boundary for each major component.
- Consumer-side BFF Back-Channel Logout reception is explicitly distinguished from the incomplete issuer-side delivery engine.
- The document records ADR-007 as DEV-only, ADR-005 as Proposed, and ADR-008 as SSE-only without implying an SSE endpoint exists.
- A canonical `docs/decisions/README.md` now indexes all nine ADR files. Both distinct ADR-006 records remain under their existing filenames; the duplicate identifier is visible and awaits an explicit owner decision rather than silent renumbering.
- `docs/README.md` links the new decision index, includes the token-entry/session ADR-006 entry and describes the architecture overview as a mixture of current implementation and explicitly labelled proposals.

These are documentation corrections only. They do not change product implementation, approve ADR-005, freeze/publish BFF packages, close the duplicate ADR identifier, or imply production readiness.


## 31. Documentation baseline review — 2026-12-30

The proposed README, project status, roadmap, project memory and issue #57 identify the same audited implementation baseline (`aead010f0797fc9750229ea8a6c3970a0564f342`) and adopted governance version (v1.5.0). This is a documentation consistency check, not a new product validation.

- P0-07 remains Pending until the proposed canonical documents are integrated and the tracking issue is reconciled against the resulting master.
- The proposed documentation describes the current-master full-suite validation as unverified. The successful docs-only PR validation does not close P1-17.
- P6-11 was reclassified from Completed to Partial in the proposed roadmap and execution plan. The integrated OIDC adapter/model boundary demonstrates the existing identity-federation category; the generic Other Providers platform is not implemented, so coexistence is not yet demonstrated.
- This changes the candidate inventory to **53 Completed, 5 Partial and 50 Pending (108 total)**. The inventory remains provisional; no percentage is published because the criterion-by-criterion evidence review is incomplete.


## 32. P6-11 evidence reclassification — 2026-12-30

The roadmap's P6-11 acceptance condition is explicitly conditional on the introduction of the generic Other Providers platform. The current master baseline demonstrates an existing OIDC-specific adapter/model boundary, but it does not demonstrate that this category remains distinct alongside an implemented generic Other Providers platform. The earlier Completed status therefore overstated the available evidence.

- Reclassified P6-11 from **Completed** to **Partial** in the proposed detailed roadmap and execution plan.
- Evidence achieved: the existing OIDC adapter/model boundary demonstrates the identity-federation category.
- Remaining acceptance condition: implement the generic Other Providers platform and verify that OIDC identity federation remains a distinct protocol category within the resulting model.
- Revised candidate inventory: **53 Completed, 5 Partial, 50 Pending (108 total)**. This is a status-count correction, not a progress percentage or approval of the full inventory.
- The change is documentation-only on PR #93. The authoritative implementation baseline remains `master` at `aead010f0797fc9750229ea8a6c3970a0564f342`; no product implementation or validation claim changes.


## 33. Current master and branch inventory recheck — 2026-12-30

The live `master` ref resolves to `aead010f0797fc9750229ea8a6c3970a0564f342`, the merge commit of PR #91. PR #90's merge `7f502ac030016a69d1bc0a2f6c3d2f60d4974fb1` is the parent/intermediate commit, not current master. The comparison from PR #90 to PR #91 is one commit ahead and changes the cleanup workflow plus `PROJECT_MEMORY.md`, `docs/governance/LOCAL-BRANCH-CLEANUP.md`, `docs/project-roadmap.md` and `docs/project-status.md`. The original product/source mapping in Section 28 is already anchored to current master `aead010...`.

- Exact-current-master push validation [#52625586895](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52625586895) succeeded on `aead010...`. Markdown-link and docs-only checks passed; .NET setup, solution build/tests and Docker image build were skipped. P1-17 remains Pending; the full .NET/PostgreSQL suite is not validated on this SHA.
- The live branch API was refreshed: 35 refs (1 default, 25 associated with open PRs, 9 without an open PR). All nine no-open-PR refs were compared against `aead010...`; the recorded ahead/behind counts in the branch inventory were reproduced. The API reports `master` and `poc/openiddict-dotnet11` as protected; the other 33 refs were reported unprotected. No branch is approved for deletion.
- PR #93 remains open and Draft at head `98eb8f399f0eb1c0fae89c5aa459956d0c4d2513`, based on current master `aead010...`. The compare confirms `aead010...` as merge base and reports no commits behind master. The diff against current master is documentation-only; exact-head validation [#52812891015](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52812891015) passed Markdown-link and docs-only checks.
- P0-05/P0-06 remain provisional candidate classifications based on the recorded PR #82/#89/#90 exact-SHA validation and automated-cleanup evidence, and PR #91's merged local cleanup-policy reconciliation. This audit does not claim an independent implementation/security review of the cleanup workflows.
- The candidate roadmap inventory remains 53 Completed, 5 Partial and 50 Pending (108 total); criterion-by-criterion evidence review is incomplete and no progress percentages are published. P0-07 remains Pending until PR #93 is integrated and the resulting master is rechecked.

## 34. Solution structure evidence — 2026-12-30

At master `aead010f0797fc9750229ea8a6c3970a0564f342`, `global.json` specifies SDK 11.0.101 with latestFeature roll-forward; `Directory.Build.props` targets net11.0 and enables package lock files. `AuthGateway.slnx` lists six source projects, one sample and four test projects (including the PostgreSQL worker). This confirms the declared solution structure, not a successful build. P0-01 remains a provisional candidate classification; P1-17 remains Pending until the full exact-SHA build and test evidence is obtained. No status or progress percentage is changed by this check.

## 35. Documentation validation outcome — 2026-12-30

The documentation-only revision at `0079413adf18be5364f3832a809846c4ea3c7357` completed validation successfully in [run #52833494184](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52833494184). This is PR-branch evidence, not a full-suite validation of the implementation baseline. P1-17 remains Pending. The candidate counts remain provisional and no progress percentage is asserted.


## 36. Latest PR-head documentation validation — 2026-12-30

The current PR #93 head is `ce9becdf6a83d5df76b5be634493c7a7eb279089`, based on master `aead010f0797fc9750229ea8a6c3970a0564f342`. The pull-request validation [run #52836601103](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52836601103) completed successfully.

The run executed and passed relative Markdown-link verification and docs-only validation. It skipped requested-commit-SHA validation, .NET SDK setup, product build/tests and issuer Docker image build. This is evidence of documentation/link integrity for the PR revision only; it does not validate the product solution or close P1-17.

The latest roadmap edit clarifies P0-01 as a criterion about the integrated solution's architectural structure. It no longer conflates architecture conformance with successful build/test execution at the audited SHA. The latter remains independently tracked by P1-17. This refinement does not change the provisional 53 Completed / 5 Partial / 50 Pending inventory or authorize progress percentages.


## 37. Current PR-head validation outcome — 2026-12-30

PR #93 is open and Draft at head `eee6e04c7ca72537f56e7ed30f94acd9ab6dbfbf`, based on current master `aead010f0797fc9750229ea8a6c3970a0564f342`. Exact-head pull-request validation [run #52837039808](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52837039808) completed successfully. Relative Markdown-link verification and docs-only validation passed; .NET setup, product build/tests and issuer Docker image build were skipped because the changes are documentation-only. This does not close P1-17 or validate product code. The 108 candidate criteria remain provisional (53 Completed, 5 Partial, 50 Pending); no percentages are published.


## 38. Final exact-head documentation check for this revision — 2026-12-30

PR #93 head `d43268ea525e7085b75b93187afa1bea353ec69a` passed exact-head validation [run #52837199139](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52837199139). Relative Markdown-link verification and docs-only validation succeeded. .NET setup, product build/tests and issuer Docker image build were skipped because the PR changes documentation only. This result does not validate product code or close P1-17. PR #93 remains Draft/open against master `aead010f0797fc9750229ea8a6c3970a0564f342`; the 108 candidate statuses remain provisional (53 Completed, 5 Partial, 50 Pending), and no progress percentages are published.


## 39. Roadmap inventory integrity check — 2026-12-30

A deterministic structural check of the proposed `docs/project-roadmap.md` acceptance-criteria table found 108 rows and 108 unique IDs, with no duplicate identifiers. The phase distribution is P0: 8, P1: 20, P2: 10, P3: 12, P4: 15, P5: 16, P6: 15 and P7: 12. Status totals reproduce the documented provisional inventory: 53 Completed, 5 Partial and 50 Pending.

The identifier sequence contains a gap at `P4-13` (the active Phase 4 rows include P4-12 and P4-14 through P4-16), and no `P4-13` reference exists on the current default branch. Comparing the prior master Phase 4 checklist with the new inventory shows that the old “publish supported NuGet packages” item is now represented as P7-02, after the public API freeze gate P4-12; this is a plausible explanation for the skipped identifier, but no explicit crosswalk says that P4-13 was retired/moved. Treat it as a likely intentional numbering gap pending a one-line crosswalk confirmation, not as evidence of missing active work. Preserve existing IDs; do not add or renumber a criterion.

This is a structural/documentation check only. It does not independently validate implementation, tests, security properties or the candidate statuses. Percentages remain omitted pending the required evidence review.

## 40. Latest exact-head validation and tracker reconciliation — 2026-12-30

- PR #93 current head: `9bbb1f3c90a2ba38f172617faced557724a31811`; base/current master: `aead010f0797fc9750229ea8a6c3970a0564f342`. PR remains open and Draft.
- Exact-head validation [run #52837356602](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52837356602) completed successfully. Relative Markdown-link verification and docs-only validation passed; .NET setup, product build/tests and issuer Docker build were skipped because the PR changes are documentation-only.
- The exact-head result does not validate product code and does not close P1-17 (current-master full .NET/PostgreSQL suite).
- Issue #57's current-state block still referenced a superseded PR #93 head and validation run. Refresh it to the current head/run; retain older entries only as dated historical records.
- The 108 criteria remain provisional (53 Completed, 5 Partial, 50 Pending), with no percentages. Structural inventory check found no duplicate IDs and flagged the unresolved P4-13 numbering gap for traceability review.


## 41. Latest audit candidate validation refresh — 2026-12-30

- PR #93 head `1f68815e62fafa0ba2ef85305d198f29e9809169` passed exact-head validation [run #52837751347](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52837751347). Relative Markdown-link verification and docs-only validation passed; .NET setup/build/tests and issuer Docker build were skipped because the PR changes are documentation-only.
- This is validation of the proposed documentation branch only. It does not validate product code or close P1-17 on current master `aead010f0797fc9750229ea8a6c3970a0564f342`.
- Issue #57's current-state block has been refreshed to the current PR head and validation run. The 108-criterion inventory remains provisional (53 Completed, 5 Partial, 50 Pending); the P4-13 traceability gap remains unresolved; no percentages are published.


## 42. Latest exact-head validation and inventory state — 2026-12-30

- PR #93 head `07c10b8d9ca3b5622e7b6fcc00b6347ea1c33b3f` passed exact-head validation [run #52837947893](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52837947893). Relative Markdown-link verification and docs-only validation passed; .NET setup, product build/tests and issuer Docker build were skipped because the change set is documentation-only.
- Current master remains `aead010f0797fc9750229ea8a6c3970a0564f342`; P1-17 full .NET/PostgreSQL validation is still Pending.
- Issue #57 and the PR description have been refreshed to identify this exact PR head/run and the evidence boundary. The 108 candidate criteria remain provisional (53 Completed, 5 Partial, 50 Pending); the P4-13 identifier gap remains unresolved; no progress percentages are published.


## 43. README canonical-section alignment — 2026-12-30

A review against the adopted Repo-Governance v1.5.0 documentation standard found that the proposed root README already covered current capabilities, planned direction, architecture, progress, documentation navigation and contribution/security guidance, but did not make purpose/scope a separate section, label the development entry point as Getting started, or link the repository license. PR #93 now adds an explicit Purpose and scope section, renames Development to Getting started with setup-oriented wording, and links the existing MIT License. The change is documentation-only and remains proposed until PR integration; the current PR-head CI result must be checked separately.


## 44. Repo-Governance release and adopted-baseline recheck — 2026-12-30

The public Repo-Governance repository was rechecked against its release and Git references:

- Latest published release remains **v1.5.0**, published 2026-12-25, not draft and not prerelease: [release](https://github.com/marcosbrandi/Repo-Governance/releases/tag/v1.5.0).
- Annotated tag `v1.5.0` dereferences to exact commit `40defd73fb4fbb11e5aa0f53969fd5989dab745b`, matching Auth-Gateway's locally recorded adopted baseline.
- Repo-Governance current `master` is newer at `be5c3b3281e59415a7b74813dc87e1d6032b28d8`, containing merged PR #32 after the v1.5.0 release. This newer master content is not a published release and is not part of Auth-Gateway's adopted v1.5.0 baseline. Do not silently adopt it; wait for a published release and a project adoption PR.
- Auth-Gateway's existing `docs/governance/SHARED-GOVERNANCE.md` remains the authority for its exact local adoption. This recheck found no newer published Repo-Governance release to adopt.


## 45. Final live branch and PR inventory refresh — 2026-12-30

A fresh read-only GitHub API snapshot was taken against current Auth-Gateway master `aead010f0797fc9750229ea8a6c3970a0564f342` and audit PR #93 head `0caf896c97a23271884706d788d7b1ffac852aa1`:

- Remote branch refs: 35 total. Open PRs: 25; all 25 open PRs have a matching remote head branch. The remaining nine refs have no open PR, matching the previously reviewed nine-branch inventory. The ref names and heads match the recorded inventory; the audit branch head is the current PR #93 head.
- Branch listing reports `master` and `poc/openiddict-dotnet11` protected; the other 33 refs unprotected. No branch is approved for deletion. All nine no-open-PR refs remain preserved.
- The legacy branch-protection detail endpoint returned HTTP 403, but the repository rulesets API was readable and supplied the exact active rules. `master protection` (ruleset 29376446) targets only `refs/heads/master`, is Active, blocks deletion and non-fast-forward updates, requires PRs with **0 required approvals**, and requires status check `validate` (integration 15368) with strict mode disabled. It has no bypass actors and `current_user_can_bypass=never`; code-owner review, last-push approval and review-thread resolution are not required. Allowed merge methods are merge, squash and rebase. `poc protection` (ruleset 29384330) targets only `refs/heads/poc/openiddict-dotnet11`, is Active, blocks deletion and non-fast-forward updates, and has no bypass actors; no PR or required-status-check rule is configured on that ruleset. Do not confuse branch protection with review approval: master currently has a PR requirement but a zero-approval threshold. This is consistent with the adopted Repo-Governance v1.5.0 `BRANCH-STRATEGY.md` and `PULL-REQUESTS.md`, which require PR-based integration and protection but do not mandate a fixed number of human approvals.
- Exact-head documentation validation [run #52838697811](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52838697811) passed Markdown-link verification and docs-only validation. .NET setup/build/tests and Docker were skipped.

This refresh completes the live PR/ref association snapshot for Phase A3/C. Ownership/retention decisions for the nine no-open-PR refs remain unresolved, so no cleanup action is eligible or performed. Detailed branch-protection configuration remains an evidence limitation.


## 46. Closed pull-request and source-ref reconciliation — 2026-12-30

A fresh GitHub API query returned 64 closed pull requests: 61 merged and 3 closed without merge. The three closed-unmerged PRs are #31, #58 and #64. Their source-ref state matches the live 35-branch inventory: #31 and #64 source refs are absent following the reviewed abandoned-branch automation previously recorded under PR #84; #58's `docs/roadmap-2026-12-19` branch remains present and preserved. The other 61 closed PRs have merge commits; POC-target merges remain distinct from master integration. This reconciles closed PR history with the nine current refs that have no open PR. No manual deletion or new cleanup action was performed.


## 47. P4-13 identifier crosswalk resolved — 2026-12-30

The historical Phase 4 checklist contained a package-publication item after the public BFF API freeze gate. In the atomic roadmap, package publication is explicitly tracked as `P7-02` (supported NuGet packages published after API freeze and explicit owner authorization), while the following Phase 4 deliverables retain their identifiers `P4-14` through `P4-16` for reusable Blazor components, templates and consumer adoption. The roadmap now states that `P4-13` is intentionally unused because package publication moved to P7-02. This resolves the numbering traceability question; it does not add or remove an active criterion and does not change the 108-row denominator or provisional status counts.


## 48. Remaining completion gates and authority boundaries — 2026-12-30 (refreshed)

- **P1-17:** Completed on exact current master SHA `aead010f0797fc9750229ea8a6c3970a0564f342` by [Validate master run #52853103779](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52853103779). PostgreSQL 17, Release restore/build, BFF 32/32, BFF PostgreSQL 24/24, Issuer 64/64 and Issuer Docker build passed.
- **P1-18 / P7-08a:** independent protocol/security review remains required from a qualified reviewer. No security code review or independent assurance is claimed in this audit.
- **Phase B/E:** criterion-by-criterion source/test evidence review is incomplete; the 108 statuses remain provisional and percentages remain omitted.
- **Phase C:** the refreshed live inventory after PR #95 is 37 refs (1 default, 27 open-PR heads and 9 without an open PR). The nine no-open-PR refs remain preserved; owner/retention decisions are still follow-up.
- **P0-07 / Phase F:** PR #93 is still Draft and unmerged. Documentation validation is not integration. P0-07 remains Pending until the owner authorizes merge and exact post-merge validation/reconciliation completes. Duplicate PR #92 remains open pending explicit owner authorization to close.
- **Maintenance PRs:** PR #94's YamlDotNet 18.1.2 remediation passed full CI run #52856701970 with no NU1903 warning; PR #95's compiler-warning cleanup passed full CI run #52857333808 with the targeted CS0618/CS8604 warnings absent. Both remain Draft/unmerged; master remains affected by NU1903 until PR #94 is integrated.

No merge, closure, branch deletion, ruleset change or production action is inferred from autonomous audit continuation.


## 49. Roadmap criterion inventory structural verification — 2026-12-30

A fresh structured recount of the acceptance-criteria table in `docs/project-roadmap.md`, against the audited documentation branch and implementation baseline `master` at `aead010f0797fc9750229ea8a6c3970a0564f342`, confirms:

- Exactly **108 acceptance-criteria rows** are present, with **108 unique IDs** and no duplicate table IDs.
- Every row is assigned to one of Phases 0–7, and each ID's phase prefix matches its containing phase.
- The status totals reproduce exactly: **53 Completed, 5 Partial and 50 Pending**.
- The per-phase counts are:

| Phase | Criteria | Completed | Partial | Pending |
|---|---:|---:|---:|---:|
| 0 — Governance and architecture foundation | 8 | 7 | 0 | 1 |
| 1 — OIDC issuer and central session lifecycle | 20 | 17 | 1 | 2 |
| 2 — Upstream Identity Providers | 10 | 7 | 0 | 3 |
| 3 — Client credentialing and administration | 12 | 10 | 0 | 2 |
| 4 — Consumer BFF implementation | 15 | 11 | 0 | 4 |
| 5 — Security, resilience and operations | 16 | 0 | 2 | 14 |
| 6 — Other Providers platform | 15 | 1 | 2 | 12 |
| 7 — Release and ecosystem adoption | 12 | 0 | 0 | 12 |
| **Total** | **108** | **53** | **5** | **50** |

The README phase summary was also compared with the roadmap's eight phase names and order; they match. Both documents intentionally omit percentages while criterion-level evidence review remains incomplete.

**Evidence boundary:** this is a structural/integrity check of the roadmap table and its README projection. It does not independently validate the implementation or test evidence behind each Completed/Partial label, does not satisfy P1-17, and does not authorize progress percentages. All 108 statuses remain provisional until the remaining evidence review is complete.


## 50. Additional criterion evidence correction and governance source cross-check — 2026-12-30

### P6-02b — administration UX category distinction

A focused review found that the prior Partial classification credited recorded product direction rather than the criterion's required integrated administration UX. On authoritative implementation `master` SHA `aead010f0797fc9750229ea8a6c3970a0564f342`:

- `src/AuthGateway.Issuer/AdminEndpoints.cs` is the integrated provider-administration surface. It contains an OIDC provider-management section and a client-type selector, but no distinct Identity Providers / Other Providers category presentation.
- `src/AuthGateway.Issuer/ProviderEndpoints.cs`, `src/AuthGateway.Domain/Entities.cs` and `src/AuthGateway.Issuer/IssuerEndpoints.cs` likewise contain no “Identity Providers” or “Other Providers” category labels. The model and endpoints inspected remain OIDC-specific; no generic Other Providers product model or administration UI is present in the audited tree.
- The criterion is specifically about administration UX. Roadmap/ADR wording that records future scope does not count as partial UI implementation.

**Correction:** P6-02b changes from Partial to Pending. The candidate inventory is now **53 Completed, 4 Partial and 51 Pending** (108 total); Phase 6 is 1 Completed, 1 Partial and 13 Pending. The 108 IDs and phase assignment are unchanged. This is one evidence-based status correction only; the remaining statuses are still provisional pending the complete criterion-by-criterion review. No percentages are published.

### Current validation boundary

- PR #93 remains open/Draft at head `7bc3e2a10549b3aa5dd4ddf0dfb2888323afb4d2`. Exact-head run [#52843038603](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52843038603) passed relative Markdown-link and docs-only checks; .NET setup/build/tests and Docker were skipped.
- Current-master push run [#52625586895](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52625586895) passed documentation checks but skipped .NET build/tests and Docker. The most recent full product suite evidence remains run [#52196594283](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52196594283) on historical merge SHA `6356905643825dbff99f86ee20627ac1506be0d0`; the subsequent diff to current master includes a migration change and a new migration test. P1-17 therefore remains Pending.

### Shared-governance metadata discrepancy

The Auth-Gateway adoption record `docs/governance/SHARED-GOVERNANCE.md` pins Repo-Governance v1.5.0 to exact commit `40defd73fb4fbb11e5aa0f53969fd5989dab745b`, and the `v1.5.0` annotated tag dereferences to that same commit. However, the Repo-Governance README at that exact commit still describes v1.4.0 as the latest published baseline and lists ecosystem consumers at v1.3.0, while the tag/adoption records state v1.5.0. The project-local adoption record and exact SHA establish Auth-Gateway's pinned normative documents; the README/registry inconsistency is recorded as an upstream governance-documentation issue and is not silently resolved or modified in this Auth-Gateway audit.

No product code, workflows, branch refs, PR state, rulesets or production configuration were changed by this evidence correction.


## 51. Credential criterion evidence correction — 2026-12-30

A complete search of the 16 C# test files in current master `aead010f0797fc9750229ea8a6c3970a0564f342` found no test referencing the client-secret rotation route and no test asserting the persisted `SecretVerifier` representation or proving that recoverable plaintext is not stored.

- **P3-06 — Partial:** `AdminTests.Client_ApproveShowsSecretOnce_AndTokenFlowWorks_BlockStopsIt` covers initial approval/display and a successful client-secret token flow. The integrated admin source exposes a rotation route, but no test exercises rotation or its one-time disclosure. The complete criterion covers both creation and rotation.
- **P3-07 — Partial:** the domain model contains the verifier field and the client-secret authentication flow is present. However, no test asserts the persisted verifier representation or absence of recoverable plaintext. A successful token flow alone does not prove the storage property.

These are conservative evidence classifications, not findings of a security defect. No security code review or assurance is claimed. The roadmap, project status and execution plan now classify both criteria as Partial. Provisional totals are **51 Completed, 6 Partial and 51 Pending** (108 total); Phase 3 is 8 Completed, 2 Partial and 2 Pending. The IDs and phase assignment are unchanged, and percentages remain omitted.

The earlier P6-02b correction remains in force: it is Pending because the integrated administration UI does not present separate Identity Providers and Other Providers categories. P1-11's test evidence was also rechecked: `Program.cs` configures the issuer rate limiter and `PackageTests.LoginAttempts_RateLimitedPerAccount_AndAudited` asserts HTTP 429 and audit events. This test method is present in the current master test source; the historical full-suite run is #52196594283 on SHA `6356905643825dbff99f86ee20627ac1506be0d0`.

No product code, workflow, branch ref, PR state, ruleset or production configuration was changed.


## 52. Consumer backup/restore and incident-response documentation — 2026-12-30

A recheck of the current-master operations documentation found a substantive backup/restore procedure that was not represented in the earlier P5-13a evidence row:

- `docs/operations/bff-backup-restore.md` is integrated on master and documents the BFF database/Data Protection key-ring recovery unit, quiesced capture, PostgreSQL dump, key-ring copy, checksums, restore order, protected-ticket recovery validation and operational limits.
- `docs/operations/bff-health-observability.md` and `docs/operations/bff-session-retention.md` document readiness/diagnostics and consumer-owned cleanup responsibilities, respectively.
- The checked `docs/operations/` inventory contains no distinct consumer incident-response procedure/runbook. The proposed hosting/deployment reference is not an approved operational runbook. A coordinated backup/restore integration test does not replace an incident-response procedure or a production drill.

**Correction:** P5-13a changes from Pending to Partial. Backup/restore procedures are documented; incident-response procedures remain missing. The revised provisional inventory is **51 Completed, 7 Partial and 50 Pending** (108 total). Phase 5 is 0 Completed, 3 Partial and 13 Pending. All statuses remain provisional; no percentages are published.

No product code, workflow, branch, PR state, ruleset or production configuration changed.


## 53. Account-administration design status reconciled — 2026-12-30

The master version of `docs/architecture/credentials-account-administration.md` stated “No implementation exists,” which no longer matched the integrated source tree. The document now accurately identifies itself as an accepted target design with partial implementation: the issuer contains bootstrap, OIDC client-administration and provider-administration flows, while the full account/recovery/operational contract is not complete. The architecture overview now also records the P3-06/P3-07 focused evidence gaps.

This is a documentation-status correction based on source presence only. It does not claim that the security behavior of the implementation has been independently reviewed. P3-11 administrator recovery/break-glass procedures and P3-12 production bootstrap/migration procedures remain Pending. No product code or workflow was changed.


## 54. Hosted-login design status reconciled — 2026-12-30

The current-master `docs/architecture/hosted-login-experience.md` stated that the hosted login experience was “Not implemented,” which contradicted the integrated issuer login page and client-specific provider policy. Its status now distinguishes the integrated core hosted login/provider-selection flow from the optional reusable Blazor RCL, which remains planned and unimplemented. Branding and auto-redirect details remain open. This is documentation/source-presence reconciliation only; it does not claim a complete UX review or production readiness.


## 55. BFF refresh-coordination ADR status reconciled — 2026-12-30

The accepted BFF durable-session/refresh-coordination ADR still described the ambiguous-refresh fail-closed behavior as “not yet implemented.” Current master contains the integrated behavior in `src/AuthGateway.Bff/TokenService.cs`, and `tests/AuthGateway.Bff.Tests/BffTests.cs` contains `AmbiguousRefreshResponsesRetireTheLocalSession` and `CancellationAfterRefreshDispatchRetiresTheLocalSession`. The ADR now distinguishes its original decision-only authorization boundary from the subsequent implementation integrated by PR #63 and records the implementation/test evidence. The full current-master .NET/PostgreSQL suite remains Pending under P1-17; this correction does not claim production readiness or independent security assurance.


## 56. Dynamic provider-administration design status reconciled — 2026-12-30

The current-master `docs/architecture/dynamic-provider-administration.md` stated that no provider-management UI, persistence model or dynamic runtime registration existed. That statement contradicted the integrated OIDC provider implementation: `Provider` persistence, `AdminEndpoints.cs` registration/test/enable/disable and write-only secret surfaces, per-client provider allowlists, and the OIDC adapter/runtime are present. The document now identifies the accepted design as partially implemented for OIDC provider instances. Full edit/delete/decommission lifecycle details and the distinct generic non-identity Other Providers platform remain incomplete. This is source-presence/documentation reconciliation only; no security code review or production-readiness claim is made.


## 57. Identity and persistence design-document status reconciliation — 2026-12-30

A cross-check of the accepted identity/account design documents against current master found several blanket status statements that no longer reflected integrated persistence:

- The README and architecture overview previously described the central issuer's multi-identity linking as an integrated capability. They now distinguish integrated account provisioning, stable external-identity mapping and link-event persistence from the issuer-owned authenticated Account/ExternalIdentity link/unlink and recovery lifecycle, which remains unimplemented.
- Separately, `AuthGateway.Bff` has an integrated consumer-local one-time linking flow: `Extensions.cs` maps the authenticated `/link/start` route, forces reauthentication for the new identity, binds the transaction to the current local user/session, consumes the transaction once and delegates local persistence to `IAccountLinkingService`; `BffTests.LinkingPreservesOriginalSession` verifies that the original cookie is preserved. This is the BFF contract, not central issuer identity mutation.
- `account-linking-lifecycle.md` now explicitly distinguishes the central issuer-owned flow (not integrated) from the consumer-local BFF link transaction (integrated). The core central Account/ExternalIdentity schema and link-event records are present; recovery remains incomplete.
- `account-security-lifecycle-policy.md` now distinguishes supporting slices present in master (bootstrap, core identity persistence and security-audit events) from the incomplete full linking/unlinking/recovery/retention lifecycle.
- `identity-model.md` and `logical-persistence-model.md` now acknowledge that core entities, EF mappings and physical migrations exist for implemented slices, without implying that every conceptual/logical record or lifecycle operation is complete.

These are documentation-status corrections based on source/schema presence and focused BFF test evidence; no security code review or correctness assurance is claimed. The issuer-owned central account-link/unlink and recovery lifecycle remains unimplemented, while the consumer-local BFF link transaction is implemented. Operational recovery/retention gaps remain tracked in the roadmap. No product code or workflow was changed.


## 58. Current-master full-suite validation — 2026-12-30

P1-17 is now validated on exact current `master` SHA `aead010f0797fc9750229ea8a6c3970a0564f342`. `Validate master` run [#52853103779](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52853103779), job `validate` (ID `163615478717`), completed successfully. PostgreSQL 17 was healthy; 266 Markdown links across 63 files passed; .NET setup resolved SDK from `global.json`; Release restore/build/tests passed; and the Issuer Docker image built locally. Test totals: BFF 32/32, BFF PostgreSQL 24/24, Issuer 64/64 — 120 passed, zero failed or skipped. Migration tests are part of the PostgreSQL-backed Issuer suite; there is no separate migration step in this workflow. No image push/publication occurred.

The workflow reported non-blocking warnings for obsolete `FromSqlInterpolated` in `IssuerEndpoints.cs:934`, a possible null reference in a test at line 739, and `NU1903` for YamlDotNet 18.1.0 (`GHSA-r5w3-c3gf-w53h`). The run succeeded; dependency advisory triage remains open. This closes P1-17, not P1-18/P7-08a independent protocol/security review, operational readiness, or the criterion-by-criterion audit.


**Current inventory after P1-17 validation (2026-12-30):** the 108 provisional statuses now total **52 Completed, 7 Partial and 49 Pending**. Phase 1 is **18 Completed, 1 Partial and 1 Pending**. This is a one-criterion status transition only; it does not complete the remaining criterion-level evidence review or authorize percentages.


## 59. Consumer-local BFF linking versus central issuer identity linking — 2026-12-30

A focused source/test trace resolved an ambiguity across the roadmap and identity documentation:

- **Consumer-local BFF linking is implemented.** `src/AuthGateway.Bff/Extensions.cs` maps the authenticated `/link/start` route, validates antiforgery, binds a one-time transaction to the current local user and OP session, reauthenticates the new upstream identity, consumes the transaction once, and delegates local persistence to `IAccountLinkingService`. `src/AuthGateway.Bff/Hooks.cs` defines the consumer-owned contract. `tests/AuthGateway.Bff.Tests/BffTests.cs` includes `LinkingPreservesOriginalSession`, which verifies successful completion and that the original session cookie is unchanged. This is the basis for P4-03 Completed; the exact-master full suite #52853103779 executed the BFF suite 32/32 successfully.
- **Central issuer-owned Account/ExternalIdentity linking and unlinking are not implemented.** The BFF flow does not mutate Auth-Gateway's central account/identity records; the consumer hook owns its own local mapping. The central schema and link-event persistence exist, but the issuer-level authenticated linking/unlinking/recovery lifecycle remains open.
- Documentation now states this distinction in roadmap P4-03, project status, README, architecture overview and account-linking lifecycle note. No product code changed in this clarification.

This is focused source-presence and test-execution evidence, not an independent security review of the link flow or its consumer implementations.


## 60. YamlDotNet advisory remediation validated in PR #94 — 2026-12-30

The current master snapshot's AppHost lock file resolved YamlDotNet 18.1.0 and emitted `NU1903` for [GHSA-r5w3-c3gf-w53h](https://github.com/advisories/GHSA-r5w3-c3gf-w53h). The patched 18.1.2 package was pinned directly in AppHost because Aspire 17.0.3 was not yet published to NuGet when checked (both Aspire.Hosting.AppHost and Aspire.Hosting.PostgreSQL 17.0.3 registration URLs returned HTTP 404).

Draft PR [#94](https://github.com/marcosbrandi/Auth-Gateway/pull/94) changes only `src/AuthGateway.AppHost/AuthGateway.AppHost.csproj` and its `packages.lock.json`. Corrected exact-head run [#52856701970](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52856701970), run #889, passed locked restore, Release build, BFF 32/32, Issuer 64/64, BFF PostgreSQL 24/24 and Issuer Docker build. Its restore/build log contains no `NU1903` or YamlDotNet advisory warning. The first attempt #888 failed because the initial lock content hash was incorrect; the lock hash was corrected to the independently corroborated NuGet SHA-512 value before the successful run.

**Disposition:** the proposed remediation is CI-validated but not integrated. The vulnerability remains on `master` until PR #94 is reviewed and merged; no merge was performed. Reassess removal of the direct pin after an Aspire servicing package that includes the fix is published. The obsolete `FromSqlInterpolated` and possible nullable-test warning from current master remain separate follow-ups.


## 61. Live branch inventory addendum after PR #94 — 2026-12-30

Opening dependency-remediation PR #94 added one branch to the previously recorded live snapshot. The refreshed count is **36 remote refs and 26 open PRs**: 1 default `master`, 26 open-PR head refs, and the same 9 refs without an open PR. The new ref is `fix/yamldotnet-18.1.2-apphost-advisory` at `9d8caf990f93589d67fba140a8562b11cc6d6ce6`, associated with open/Draft PR #94 targeting master `aead010f0797fc9750229ea8a6c3970a0564f342`. Retain it while the PR is open. This addendum does not repeat every branch's ahead/behind/protection inspection; the prior full classification remains the 35/25 snapshot. No branch was deleted or added to a cleanup allowlist.


## 62. Live branch inventory addendum after PR #95 — 2026-12-30

Opening compiler-warning cleanup PR #95 added a second new branch after PR #94. The refreshed live count is **37 remote refs and 27 open PRs**: 1 `master`, 27 open-PR head refs, and 9 refs without an open PR. The new ref `fix/efcore-obsolete-api-and-test-nullability` is at `53c3f9344f6ea45284d698fb6a2842ca7974085c`, associated with open/Draft PR #95 targeting `master` at `aead010f0797fc9750229ea8a6c3970a0564f342`. Retain it while the PR is open. Its full validation run #52857333808 is still in progress at this snapshot. No branch was deleted or added to a cleanup allowlist.


## 63. Compiler-warning cleanup validated in PR #95 — 2026-12-30

Draft PR [#95](https://github.com/marcosbrandi/Auth-Gateway/pull/95) changes `IssuerEndpoints.cs` to use EF Core's supported `FromSql` interpolated API instead of obsolete `FromSqlInterpolated`, preserving the parameterized query and PostgreSQL row lock. It also asserts that the nullable OpenIddict token status is non-null before adding it to the test collection.

Exact-head full validation [#52857333808](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52857333808), run #898, succeeded: locked restore, Release build, BFF 32/32, Issuer 64/64, BFF PostgreSQL 24/24, Issuer Docker build and container cleanup. The build log contains neither targeted compiler warning (CS0618 for `FromSqlInterpolated` nor CS8604 for nullable test status). It still reports `NU1903` for YamlDotNet 18.1.0 because PR #95 is based on master; the independent fix is validated in PR #94. No warning suppression or nullable disable was added. PR #95 remains open/Draft and unmerged.


## 64. Final roadmap structural recount — 2026-12-30

A fresh parse of the latest roadmap branch revision confirms **108 criterion rows, 108 unique IDs and zero duplicates**. Every row maps to one of the eight phase prefixes. Status totals are **51 Completed, 8 Partial and 49 Pending**. Per-phase distribution (Completed / Partial / Pending): P0 **7/0/1** (8 total); P1 **18/1/1** (20); P2 **6/1/3** (10); P3 **8/2/2** (12); P4 **11/0/4** (15); P5 **0/3/13** (16); P6 **1/1/13** (15); P7 **0/0/12** (12). The README's eight phase names and order exactly match the roadmap.

This verifies the structure, identifiers, counts and README crosswalk only. It does not complete the criterion-by-criterion source/test review, justify progress percentages, or satisfy independent protocol/security review or operational readiness.


## 65. Provider connect-time DNS criterion reclassified — 2026-12-30

A focused check of `ProviderAdapter.cs` and the complete current `ProviderTests.cs` test-method inventory found that `ProviderUriPolicy.CreateHandler` implements connect-time DNS resolution/pinning, rejects non-public answers, disables proxy and redirects, and applies a localhost development-only exception. However, the integrated `ProviderTests` suite contains only `ProviderUriPolicy_RejectsMetadataAndPrivateEndpoints` for URI policy; that test validates preflight URI rejection and does not exercise the connect callback with mixed DNS answers, rebinding or localhost resolution. The deterministic tests proposed in open PR #50 are not integrated.

**Correction:** P2-04 changes from Completed to **Partial** until the connect-time behavior has direct deterministic regression coverage. P2-08 remains Pending for the broader adversarial regression suite. This is a conservative evidence/validation classification, not a finding that the source implementation is absent and not a security code review. The provisional inventory becomes **51 Completed, 8 Partial and 49 Pending** (108 total); Phase 2 becomes **6 Completed, 1 Partial and 3 Pending**. Percentages remain omitted.


## 66. Dependency and compiler-warning maintenance integrated — 2026-12-31

The two focused maintenance PRs proposed after the audit baseline are now integrated into `master`:

- **PR #94 — YamlDotNet advisory:** merged at `6d3fa6cfa62e5fb0beace3256390a5c97d881b2f`; the AppHost package reference and lock file pin YamlDotNet 18.1.2. Exact post-merge `Validate master` [run #911](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52877647304) succeeded. Automated cleanup [run #203](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52877891976) removed the source branch after exact-SHA validation.
- **PR #95 — compiler/test warnings:** merged at `61ea5f14af2a70511f75a8a32e5eeb463b6b862e`; the Issuer uses EF Core `FromSql` rather than obsolete `FromSqlInterpolated`, and the test asserts the token status is non-null before collection insertion. Exact post-merge `Validate master` [run #912](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52877995301) succeeded on this exact SHA: PostgreSQL 17, Release restore/build, BFF 32/32, Issuer 64/64, BFF PostgreSQL 24/24 (120 passed, zero failed/skipped), and Issuer Docker build. Automated cleanup [run #204](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52878243929) removed the source branch after exact-SHA validation.
- The combined master build log no longer contains the YamlDotNet `NU1903`, EF Core `CS0618` or test nullability `CS8604` warnings. No warning suppression was introduced.

The audit's source baseline remains `aead010...`; this addendum records the subsequent narrow maintenance changes and exact evidence, not a re-audit of the full codebase. The roadmap inventory remains **51 Completed / 8 Partial / 49 Pending** (108 criteria); criterion-level evidence review and independent qualified protocol/security review remain incomplete. No deployment, production migration, package publication or production operation occurred.


## 67. Canonical audit/alignment integration and P0-07 closure — 2026-12-31

PR #93 merged the canonical audit/alignment documentation into `master` at `933777a1af401d76bc7cb84f0112df279f8f9870`. Exact post-merge `Validate master` [run #914](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52878843540) succeeded on that exact SHA: Markdown-link verification and docs-only validation passed; .NET and Docker were correctly skipped for the documentation-only change. Automated cleanup [run #206](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52878905139) succeeded and the PR #93 source branch was confirmed absent. Issue #57 was reconciled to the same SHA and current live inventory.

PR #93 integrated the audit/alignment deliverable and passed exact post-merge docs validation, but the canonical README/status/roadmap and Issue #57 still require a final reconciliation to the post-cleanup master snapshot. PR #96 proposes that final synchronization at current master `933777a1af401d76bc7cb84f0112df279f8f9870`: 34 refs (1 default, 24 open-PR heads and 9 unmatched refs), with all nine unmatched refs compared and preserved. **P0-07 is Completed** after PR #96 merged at `17cb3a613f61d9e7cc5586f3b93b02498faab776`, exact post-merge docs validation [#918](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52879648114) passed and automated cleanup [#210](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52879716594) removed the source branch. Current roadmap totals are **52 Completed / 8 Partial / 48 Pending**; Phase 0 is **8/0/0**. Percentages remain omitted pending criterion-level evidence review. Independent protocol/security review and operational readiness remain separate gates.


## 69. Current status and branch inventory refreshed after PR #97 — 2026-12-31

The latest current master HEAD is `5c931fb1d81aa8c4042a50618fbcad6f1635a0d5`; the canonical implementation/documentation baseline is `933777a1af401d76bc7cb84f0112df279f8f9870`, and the latest full product validation remains run #912 on code-bearing SHA `61ea5f14af2a70511f75a8a32e5eeb463b6b862e` (120/120 tests and Docker). PRs #93/#96/#97 are documentation-only commits and exact post-merge docs validations #914/#918/#920 passed. The live branch snapshot after cleanup #212 is 34 refs (1 default, 24 open-PR heads and 9 unmatched refs); all nine unmatched refs were compared against exact master `5c931fb1d81aa8c4042a50618fbcad6f1635a0d5` and preserved. Protected refs are `master` and `poc/openiddict-dotnet11`. P0-07 is Completed; roadmap totals are 52 Completed / 8 Partial / 48 Pending, Phase 0 is 8/0/0. PRs #45/#50/#56/#68/#92 remain open and are not integrated capabilities.


## 70. Current-status baseline stabilized after PR #98 — 2026-12-31

PR #98 reconciled the current project status and live branch inventory; it merged at `c03aac153f558a8de2b2642012f46985ea5eacd1`. Exact post-merge docs-only validation [#922](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52881556751) passed, and automated cleanup [#214](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52881618892) removed the source branch. The canonical implementation/documentation baseline remains `933777a1af401d76bc7cb84f0112df279f8f9870`; the full product suite passed on code-bearing SHA `61ea5f14af2a70511f75a8a32e5eeb463b6b862e` in run #912. The live inventory snapshot after cleanup is 34 refs, 24 open-PR heads and 9 unmatched refs; all nine unmatched refs were compared against master snapshot `c03aac153f558a8de2b2642012f46985ea5eacd1` and preserved. P0-07 remains Completed; roadmap totals are 52 Completed / 8 Partial / 48 Pending. This does not close criterion-level evidence review, independent protocol/security review or remaining operational gates.


## 71. Baseline wording stabilized and PR #99 validated — 2026-12-31

PR #99 removed the unstable wording that treated each documentation-only merge as a new product-code baseline. It merged at `6d2c5b431fe80081b144a28d75955daee7996dc4`; exact post-merge docs-only validation [#924](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52882219959) passed, and cleanup [#216](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52882283072) removed the source branch. The canonical implementation/documentation baseline remains `933777a1af401d76bc7cb84f0112df279f8f9870`; full product validation remains run #912 on code-bearing SHA `61ea5f14af2a70511f75a8a32e5eeb463b6b862e` (120/120 tests and Docker). Current live inventory membership/counts after cleanup are 34 refs, 24 open-PR heads and 9 unmatched refs; all unmatched refs remain preserved. P0-07 remains Completed; remaining independent review, criterion-level evidence and operational gates remain open.


## 72. Criterion evidence review — P0-01 and P0-02 — 2026-12-31

**Authoritative ref:** `master` at `3d1e209bd533d4d43b24e7cdc4be6097def9569d`. **Canonical implementation baseline:** `933777a1af401d76bc7cb84f0112df279f8f9870`. GitHub compare reports six commits ahead, zero behind; all changed paths are documentation/project records (`PROJECT_MEMORY.md`, `README.md`, audit/plan, branch inventory, project history, roadmap and project status). No source, project, configuration or migration path changed. The product-source baseline therefore remains the canonical implementation baseline.

### P0-01 — .NET 11, Clean Architecture and Vertical Slices

- **Confirmed:** `global.json` pins SDK 11.0.101 with `latestFeature` roll-forward; `Directory.Build.props` sets `TargetFramework=net11.0`. `AuthGateway.slnx` contains six source projects, one sample and four test/worker projects.
- **Confirmed coarse boundaries:** `AuthGateway.Domain.csproj` has no package/project dependencies; `AuthGateway.Infrastructure.csproj` references Domain and EF Core/Npgsql/OpenIddict.EntityFrameworkCore; `AuthGateway.Issuer.csproj` references Infrastructure; BFF and its EF Core adapter are separate projects.
- **Discrepancy against ADR-004:** the accepted ADR assigns use cases, orchestration, validation, authorization requirements, security policies and ports to the Application layer. The current source tree has no Application project or separately identifiable equivalent application boundary. More importantly, `AdminEndpoints.cs` endpoint handlers directly receive `AuthGatewayDbContext`; `RequestClientAsync` (source line 352 at this SHA) parses and validates the request, invokes administrator authorization, and continues the use case; `ApproveClientAsync` (line 435) queries and mutates EF entities, records the security audit event, saves changes and synchronizes the OpenIddict application. This places application use-case and persistence responsibilities in the host endpoint layer. Endpoint code is grouped into large issuer/admin/provider files rather than demonstrated per-operation vertical slices.
- **Classification:** **Partial**, not Completed. This is not a requirement to create a separate project per conceptual layer: ADR-004 explicitly leaves the precise project split flexible. The unresolved point is whether a logical Application boundary exists in the current implementation; the inspected endpoint handlers show direct host-to-persistence coupling and no such boundary for these use cases. Follow-up: inspect the remaining issuer/provider/BFF use cases and determine whether the existing design intentionally accepts this deviation or whether the roadmap/ADR implementation claim must remain Partial pending reconciliation.

### P0-02 — PostgreSQL/EF Core persistence and OpenIddict issuer foundation

- `AuthGateway.Infrastructure/AuthGatewayDbContext.cs` defines the domain DbSets and calls `modelBuilder.UseOpenIddict()`.
- `AuthGateway.Issuer/Program.cs` configures `UseNpgsql(connectionString)`, registers `AddOpenIddict().AddCore(...UseEntityFrameworkCore().UseDbContext<AuthGatewayDbContext>())` and configures the server integration.
- Infrastructure references EF Core 11.0.1, Npgsql EF Core 11.0.0 and OpenIddict.EntityFrameworkCore 7.10.1. The migration directory contains the initial schema, subsequent provider/credentialing/token-association migrations and the current EF model snapshot.
- **Classification:** Completed for the stated integration criterion. This classification records the presence and wiring of the persistence/issuer foundation; it does not assert a production migration or operational database deployment.

### P0-03 — Validation workflow scope selection

- `.github/workflows/validate-master.yml` detects the changed-file set from the PR base/head or push before/current SHA. It sets the .NET build/test flag for source, tests, solution/project/build props, SDK, NuGet configuration and lock-file changes; it sets the Docker-build flag for source and image/build-affecting paths.
- Documentation-only changes retain Markdown-link verification and execute the docs-only validation step while product build/test and Docker steps are skipped.
- **Classification:** Completed for the stated changed-file-scope selection criterion. This is a workflow implementation mapping, not a separate review of product behavior.

### P0-04 — Exact shared governance adoption

- `docs/governance/SHARED-GOVERNANCE.md` records adopted Repo-Governance v1.5.0 at exact commit `40defd73fb4fbb11e5aa0f53969fd5989dab745b`, adoption PR #74 and the exact merge validation record.
- The project record pins the normative document set to that immutable SHA; the currently merged but unreleased governance-master changes are not silently treated as adopted.
- **Classification:** Completed.

### P0-05 and P0-06a — Validated merged-branch cleanup and open-PR protection

- `.github/workflows/cleanup-merged-branches.yml` accepts automatic execution only after a successful `Validate master` push event; it checks the repository default branch, exact workflow identity, successful completed run, full tested SHA, unique merged same-repository PR whose merge SHA equals that tested SHA, retained-branch patterns, open-PR references, protected status and unchanged source-branch head SHA.
- It retrieves the complete open-PR set before considering deletion and fails closed if that lookup fails. It preserves branches referenced as either an open PR head or base.
- `docs/governance/LOCAL-BRANCH-CLEANUP.md` documents the same boundaries and exact validation/cleanup evidence for the integrated workflow.
- **Classification:** P0-05 Completed; P0-06a Completed. This records the workflow's implementation and documented safeguards, not an instruction to delete any branch.

### P0-06b — Reviewed abandoned-branch process

- `.github/workflows/cleanup-reviewed-branches.yml` reads the owner-reviewed `.github/branch-cleanup-candidates.json` exact-ref allowlist from master. It verifies source-PR state/head when applicable, replacement PR merge into master, exact successful `Validate master` run on the replacement merge SHA, no open-PR references, branch protection and unchanged branch tip. Manual execution is owner-only and requires the exact confirmation phrase.
- The current registry contains three explicitly described historical candidates; it is not a broad age/name-based branch scanner.
- **Classification:** Completed. No new branch is authorized for deletion by this review.

### P0-07 — Canonical records and live branch inventory

- The canonical implementation baseline remains `933777a1af401d76bc7cb84f0112df279f8f9870` across the README, roadmap, project status and tracking issue. Current master documentation head is `3d1e209bd533d4d43b24e7cdc4be6097def9569d`; six commits after the canonical implementation baseline changed documentation only.
- The live GitHub snapshot now returns **36 refs**, **25 open PRs** (all 25 have matching head refs) and **10 refs without an open PR**. This differs from the currently documented 34 / 24 / 9 snapshot. The unmatched refs are: `docs/close-out-pr100-and-execution-plan-state-2026-12-31`, `docs/roadmap-2026-12-19`, `fix/consumer-sample-ci`, `fix/poc-security-hardening`, `poc/consumer-sample`, `poc/openiddict-dotnet10`, `poc/openiddict-dotnet11`, `test/bff-container-certificate-rollover`, `test/bff-container-crash-recovery`, and `test/bff-container-refresh-concurrency`. Each was compared against exact current master SHA `3d1e209bd533d4d43b24e7cdc4be6097def9569d`; all remain preserved. The new unmatched documentation branch is 12 commits ahead / 1 behind and is not associated with an open PR; no deletion is inferred or authorized.
- **Classification:** Partial until the canonical branch inventory, README, status and Issue #57 are synchronized to a post-merge snapshot. The live snapshot above includes the current PR #102 head and must be refreshed after its disposition.

### Result of this review increment

- P0-01: Completed → **Partial**.
- P0-02: remains **Completed**, with concrete implementation paths recorded.
- P0-03: **Completed**.
- P0-04: **Completed**.
- P0-05: **Completed**.
- P0-06a: **Completed**.
- P0-06b: **Completed**.
- P0-07: Completed → **Partial** pending branch-inventory synchronization.
- Provisional totals: **50 Completed / 10 Partial / 48 Pending** (108 total); Phase 0: **6 Completed / 2 Partial / 0 Pending**.
- No product code, configuration, migration or workflow was changed. The remaining 101 criteria have not been reviewed by this increment; no progress percentage is asserted.


## 73. Branch inventory refresh after PR #102 — 2026-12-31

- PR #102 merged at `9de4816cee1b26bd78d313a4ef0ddcd3dfe6077d`. Exact post-merge `Validate master` run [#931](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52999336031) succeeded; automated merged-branch cleanup [#223](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52999384117) succeeded and the PR source branch was confirmed absent. No manual branch deletion occurred.
- Live branch query after cleanup: **35 refs**, **24 open PRs** with matching head refs, and **10 refs without an open PR**. Protected refs are `master` and `poc/openiddict-dotnet11`.
- All ten unmatched refs were compared against exact master SHA `9de4816cee1b26bd78d313a4ef0ddcd3dfe6077d`. Their ahead/behind values and dispositions are recorded in `docs/branch-inventory-2026-12-29.md`. All remain preserved; no deletion is approved. The newly surfaced `docs/close-out-pr100-and-execution-plan-state-2026-12-31` branch is 12 ahead / 2 behind, has no open PR and is retained pending owner disposition.
- The branch inventory, README and project status now agree on 35 / 24 / 10. Issue #57 still contains the previous 34 / 24 / 9 snapshot, so P0-07 remains Partial until the tracker is synchronized. P0-01 remains Partial for the ADR-004 application-boundary discrepancy.


## 74. P0-07 closed after tracker synchronization — 2026-12-31

- PR #103 merged at `da81d5fc6c077e6734d8d9bbe9f1adf3806bba8b`; exact post-merge docs-only validation [#933](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/53000662621) succeeded and automated cleanup [#225](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/53000715753) succeeded. The PR source branch is absent.
- Live membership was rechecked after cleanup: **35 refs**, **24 open PRs**, **10 unmatched refs**. All ten unmatched refs remain preserved; the detailed ancestry table is anchored to the post-PR #102 snapshot master `9de4816cee1b26bd78d313a4ef0ddcd3dfe6077d`, and PR #103's documentation-only merge did not change membership.
- Issue #57 was updated at 2026-12-31 16:36 UTC with the same canonical implementation baseline `933777a1af401d76bc7cb84f0112df279f8f9870`, current documentation head `da81d5fc6c077e6734d8d9bbe9f1adf3806bba8b`, 35 / 24 / 10 inventory and 108-criterion totals.
- README, roadmap, project status, branch inventory and Issue #57 now agree. **P0-07 is Completed.** Updated provisional totals are **51 Completed / 9 Partial / 48 Pending**; Phase 0 is **7 Completed / 1 Partial / 0 Pending**. P0-01 remains Partial; criterion-level evidence review and independent review remain open.


## 75. Phase 1 code-to-roadmap evidence review — 2026-12-31

**Source snapshot:** current master `b274010fd6619a1d8956d5455711f7d96e9a5d87`. Comparison from canonical documentation baseline `933777a1af401d76bc7cb84f0112df279f8f9870` shows nine commits ahead, zero behind; all changed paths are documentation/project records. No source, project, configuration, migration or workflow path changed, so the code-bearing validation baseline remains `61ea5f14af2a70511f75a8a32e5eeb463b6b862e`.

### Criterion-level source mapping

| Criterion | Status | Implementation evidence | Boundary / remaining note |
|---|---|---|---|
| P1-01a | Completed | `Program.cs:96-159` configures issuer URI, authorization/token/UserInfo/logout endpoints, flows and scopes through OpenIddict. | Discovery metadata is OpenIddict middleware output; there is no custom discovery handler in `IssuerEndpoints.cs`. Roadmap evidence reference corrected accordingly. |
| P1-01b | Completed | `Program.cs:137-159` configures issuer signing credentials and OpenIddict server. | JWKS is published by OpenIddict from signing credentials; no custom JWKS handler in `IssuerEndpoints.cs`. Roadmap evidence reference corrected accordingly. |
| P1-02 | Completed | `Program.cs:101-120` enables Authorization Code/Refresh and requires proof key for code exchange; `IssuerEndpoints.cs:193-310` handles authorization. | The PKCE requirement is explicit in server configuration. |
| P1-03 | Completed | `IssuerEndpoints.cs:193-407`; `AdminEndpoints.cs:352-475`. | Registered-client state, allowed scopes/provider access, account/session and consent/grant decisions are enforced in the issuer/admin paths. |
| P1-04a / P1-04b | Completed | `IssuerEndpoints.cs:1088-1112`. | Principal construction assigns `sub`, `sid`, `auth_time`, optional `name`, scopes, client resource and access/ID-token destinations. |
| P1-05 | Completed | `IssuerEndpoints.cs:603-636`. | UserInfo authenticates the OpenIddict access-token principal, resolves the account and limits claims by granted scope. |
| P1-06 | Completed | `CentralSession.cs:13-30,32-80,108-195,209-221`. | Session IDs are hashed in persistence; 8-hour idle and 7-day absolute limits are enforced; refresh liveness and account-wide termination are explicit. |
| P1-07 | Completed | `Program.cs:240-276`; `IssuerEndpoints.cs:414-600,892-1073`. | Authorization/token/POST logout requests use an EF relational transaction; refresh families rotate and replay revocation targets the exact family; reuse leeway is zero. |
| P1-08 | Completed | `IssuerEndpoints.cs:724-768`. | App-only logout revokes only the target client grant/current OP session association and leaves the central session active. |
| P1-09 | Partial | `IssuerEndpoints.cs:693-722,784-802`. | Durable enqueue exists, but there is no dispatcher/worker, sender, retry, acknowledgement or dead-letter implementation. Sign-out-everywhere currently passes only the initiating session to each grant's delivery record, not every terminated session/client pair. This remains the specific partial boundary. |
| P1-10 | Completed | `SecurityAudit.cs:6-30` and issuer call sites. | Minimized security events are written through the DbContext; retention/purge is a separate P5 requirement. |
| P1-11 | Completed | `Program.cs:160-172,221`; `SecurityAudit.cs:33-69`; issuer/provider/admin call sites. | Global 120/min per-IP limit plus endpoint attempt limits: login 10/min, token 60/min, provider login/callback 20/min, bootstrap 5/min. The attempt limiter is per-instance; shared/distributed storage is explicitly an operations-phase concern, not a claim made by this criterion. |
| P1-12 | Completed | `Program.cs:240-276`; `TokenEntryAssociationHandler.cs:33-159`; migration `20261220230000_AddTokenEntryAssociations.cs`. | The request transaction wraps authorize/token/POST logout, commits normal protocol responses and rolls back exceptions; the association handler persists against the same request-scoped DbContext. The atomicity boundary is present in source, not inferred from the unmerged test-only PR #59. |
| P1-13 | Completed | `TokenEntryAssociationHandler.cs:12-30,106-130`; `IssuerEndpoints.cs:892-1073`. | Canonical resource context is persisted with the refresh family and used for exact-family rotation/replay revocation. |
| P1-14 | Completed | `IssuerEndpoints.cs:563-574`; `CentralSession.cs:167-195`. | Refresh is rejected when the persisted OP session is not Active or is past idle/absolute expiry. |
| P1-15 | Completed | `TokenEntryAssociationHandler.cs:65-103`; `IssuerEndpoints.cs:478-534,1320-1338`. | Missing/mismatched association context fails closed; diagnostics use fixed reason codes and internal identifiers, not bearer tokens or raw `sid`. |
| P1-16 | Completed | `IssuerOptions.cs:155-187`; `TokenEntryAssociationCleanupWorker.cs:13-127`; `TokenEntryAssociationCleanupService.cs:22-60`. | Daily 02:00 UTC, 90-day token-creation cutoff, batch up to 500, PostgreSQL advisory lock. Scope is token entries/associations; refresh-history and audit retention remain separate P5 work. |
| P1-17 | Completed | Code-bearing SHA `61ea5f14af2a70511f75a8a32e5eeb463b6b862e`, full `Validate master` run #912. | Nine documentation-only descendants through current master did not change product code. This criterion is limited to the full-suite evidence on the code-bearing baseline. |
| P1-18 | Pending | No independent qualified protocol/security review artifact or disposition record is present. | Remains an external review gate; source mapping and CI do not substitute for independent review. |

### Phase 1 reconciliation result

- Existing classifications remain unchanged: **18 Completed / 1 Partial / 1 Pending**.
- P1-09 remains Partial for the precise BCL delivery/fan-out gap; P1-18 remains Pending for independent qualified review.
- P1-11's in-memory per-instance boundary and P1-16's limited retention scope are explicitly recorded; they are not silently expanded into claims of distributed throttling or complete retention coverage.
- P1-12 atomicity is supported by the explicit request transaction middleware in `Program.cs:240-276`; the open PR #59 is not used as integrated evidence.
- No product code, tests, configuration, migration or workflow was changed by this review increment.


## 76. Phase 2 source-to-roadmap evidence review — 2026-12-31

**Source snapshot:** current master `557f35cc3ddc9f03489de5249974a932797e03a3`. The code-bearing implementation baseline remains `61ea5f14af2a70511f75a8a32e5eeb463b6b862e`; intervening commits after canonical documentation baseline `933777a1af401d76bc7cb84f0112df279f8f9870` are documentation-only.

### Criterion-level source mapping

| Criterion | Status | Implementation evidence | Boundary / remaining note |
|---|---|---|---|
| P2-01 | Completed | `ProviderAdapter.cs:24-190,372-678`; `ProviderEndpoints.cs:80-225`. | Generic OIDC adapter owns discovery, authorization, PKCE, code exchange and ID-token validation; registry persists provider configuration and protects client secrets. |
| P2-02 | Completed | `ProviderAdapter.cs:24-190`; `Entities.cs:35-63`; `ProviderEndpoints.cs:415-459`. | Persisted provider configuration and exact global/client/user eligibility intersection are present. |
| P2-03 | Completed | `ProviderAdapter.cs:193-304,393-455`. | Issuer and endpoint URI classes are validated before discovery results are used. |
| P2-04 | Completed | `ProviderAdapter.cs:305-369`. | The source resolves DNS inside ConnectCallback, rejects any non-public address in the answer set, enforces localhost loopback, disables proxy/redirect and connects to the validated IP. This is implementation evidence; test coverage is not required to claim the code exists. |
| P2-05 | Completed | `ProviderAdapter.cs:612-660`; `ProviderEndpoints.cs:28-35,80-225`. | ID-token signature, issuer, audience, lifetime and nonce are validated; state/nonce/PKCE bind the authorization transaction. |
| P2-06 | Completed | `ProviderEndpoints.cs:318-400`; `Entities.cs:53-63`. | External identity resolution uses exact provider ID, issuer namespace and opaque subject; unlinked identity tombstones prevent silent re-link. |
| P2-07 | Completed | `ProviderEndpoints.cs:39-46,96-110,198-215,415-459`. | Global provider enablement, client allowlist and user identity state are intersected at start and callback. |
| P2-08 | Pending | `ProviderTests.cs:671-692`; open PR #50 head `e14b7c5a928464975ef264a2c07cfc7d2a06cc23`. | Integrated tests cover URI preflight only; they do not execute deterministic mixed-answer, rebinding or localhost DNS scenarios through ConnectCallback. PR #50 is 3 ahead / 237 behind master `557f35cc3ddc9f03489de5249974a932797e03a3`, is not integrated and is not counted. |
| P2-09 | Pending | No completed provider lifecycle/security review disposition was found in the current project records. | Remains pending; do not infer completion from code paths or the absence of a reported issue. |
| P2-10 | Pending | No selected and operationally validated initial provider set is recorded. | Remains pending; no production provider enablement or operational validation is claimed. |

### Reclassification and result

The previous P2-04 Partial classification was based on missing direct DNS callback tests. That conflated implementation evidence with test coverage even though P2-08 is a separate roadmap criterion. The source implementation satisfies P2-04, so the correct classification is **P2-04 Completed**; **P2-08 remains Pending** until deterministic connect-callback regression tests are integrated. This changes no source code.

- Phase 2: **7 Completed / 0 Partial / 3 Pending**.
- Overall provisional inventory: **52 Completed / 8 Partial / 48 Pending** (108 total).
- P2-09 and P2-10 remain Pending; no provider review or production-provider validation is inferred.


## 77. Phase 3 credential criteria source review — 2026-12-31

**Source snapshot:** current master `d380460885a1e0d5d0550e5af2704e23574bac9b`. Code-bearing implementation baseline remains `61ea5f14af2a70511f75a8a32e5eeb463b6b862e`; PR #106 and prior descendants are documentation-only.

### P3-01 through P3-10 source mapping

| Criterion | Status | Implementation evidence | Boundary / remaining note |
|---|---|---|---|
| P3-01 | Completed | `AdminEndpoints.cs:352-434`. | Client registration request persists the OIDC client and exact redirect entries. |
| P3-02 | Completed | `AdminEndpoints.cs:435-467`. | Approval requires PendingApproval, transitions to Active, records an audit event and syncs the OpenIddict application. |
| P3-03 | Completed | `AdminEndpoints.cs:259-263,957-963`. | Supported client categories map to public/confidential OpenIddict client types. |
| P3-04 | Completed | `AdminEndpoints.cs:352-434,1024-1038,983-990`. | Exact redirect allowlist entries are validated, persisted and registered with OpenIddict. |
| P3-05 | Completed | `AdminEndpoints.cs:629-674`; `ProviderEndpoints.cs:415-459`. | Per-client provider assignment is persisted and enforced with global/user eligibility. |
| P3-06 | Completed | `AdminEndpoints.cs:452-466,559-588`; `PortalAsync:243-249`. | Approval and rotation pass the generated secret only to the immediate response; no plaintext retrieval path exists. Rotation replaces the current OpenIddict secret immediately. The previous-verifier fields are written with a 10-minute expiry but have no read/validation call site, so they do not implement a grace period. This does not block the one-time-display criterion. |
| P3-07 | Completed | `AdminEndpoints.cs:991-1005,1013-1022`; OpenIddict 7.10.1 manager and server handlers. | The domain stores a salted PBKDF2 verifier; the actual confidential-client authentication path calls OpenIddict's `ValidateClientSecretAsync`. OpenIddict 7.10.1 hashes secrets before persistence and validates against the stored hash (version-pinned upstream links are in the roadmap row). No recoverable plaintext is persisted. The domain `OidcClient.SecretVerifier` is an additional verifier with no authentication read call site; it is redundant and should be considered separately. |
| P3-08 | Completed | `AdminEndpoints.cs:719-770`; `Entities.cs:35-50`. | Provider instances and their configuration are persisted through the management flow. |
| P3-09 | Completed | `AdminEndpoints.cs:837-862`; `Entities.cs:35-50`. | Provider secret replacement stores Data Protection ciphertext only; the management read path does not reveal it. |
| P3-10 | Completed | `AdminEndpoints.cs:771-836`; `ProviderAdapter.cs:393-455`. | A successful discovery test after the last configuration change is required before enabling a provider. |
| P3-11 | Pending | No complete, operationally validated administrator recovery procedure was found. | Remains Pending. |
| P3-12 | Pending | No completed review record for production bootstrap/database migration procedures was found. | Remains Pending; no production migration execution is inferred. |

### Reclassification

The prior Partial classifications for P3-06 and P3-07 were based on missing dedicated tests, although the roadmap criteria describe implementation properties rather than test deliverables. Source inspection confirms the one-time disclosure flow and the OpenIddict 7.10.1 verifier-based storage/validation path. Therefore **P3-06 and P3-07 change from Partial to Completed**. Test coverage gaps remain visible as evidence notes but are not used to misclassify implemented code. The unused `PreviousSecretVerifier` and custom `SecretVerifier` fields are recorded as code observations, not silently treated as missing criterion behavior.

- Phase 3: **10 Completed / 0 Partial / 2 Pending**.
- Overall provisional inventory: **54 Completed / 6 Partial / 48 Pending** (108 total).
- No product code or tests changed in this review increment.


## 78. Phase 4 BFF source-to-roadmap evidence review — 2026-12-31

**Source snapshot:** current master `d00f4ae5477b8aeda91f7e29d68e9cb04f5c5b33`. Code-bearing implementation baseline remains `61ea5f14af2a70511f75a8a32e5eeb463b6b862e`; later commits through PR #107 are documentation-only.

| Criterion | Status | Implementation evidence | Boundary / remaining note |
|---|---|---|---|
| P4-01 | Completed | `Extensions.cs:189-225`. | OIDC Authorization Code, PKCE, authority/client validation and backchannel configuration. |
| P4-02 | Completed | `Extensions.cs:244-332`; `Hooks.cs:15-58`. | Consumer hook provisions/resolves local identity from validated issuer subject. |
| P4-03 | Completed | `Extensions.cs:233-332,429-470`; `Hooks.cs:62-103`. | Explicit reauthentication and one-time transaction bound to current local user/session. This is consumer-local linking, distinct from issuer account linking. |
| P4-04 | Completed | `TicketStore.cs:18-119`; `EfBffSessionStore.cs:15-74,114-131,168-217`. | Protected ticket payload and durable EF store exist. Default registration is in-memory; consumer must opt into EF and provision its own schema/migrations. |
| P4-05 | Completed | `TokenService.cs:95-236`; `EfBffSessionStore.cs:266-370`. | Database lease, dispatch marker and fencing-token commit are implemented. In-memory store is single-process only. |
| P4-06 | Completed | `Extensions.cs:379-425`. | Local cookie/session termination and RP-Initiated Logout path. |
| P4-07 | Completed | `Extensions.cs:157-162,372-425,546-554`. | Antiforgery header and validation on state-changing browser endpoints. |
| P4-08 | Completed | `BackchannelLogout.cs:20-179`. | Consumer receiver validates issuer signature, audience, lifetime, logout event and session/subject claims. |
| P4-09 | Completed | `BackchannelLogout.cs:134-164`; `SessionStore.cs:229-267`; `EfBffSessionStore.cs:462-504`. | Replay key persistence and matching session termination are atomic in the EF store. |
| P4-10 | Completed | `samples/AuthGateway.Bff.Sample/`. | Consumer sample exists and was included in code-bearing full-solution validation. |
| P4-11 | Completed | `tests/AuthGateway.Bff.PostgreSql.Tests/`. | PostgreSQL store tests exist; code-bearing run #912 passed the 24 BFF PostgreSQL tests. |
| P4-12 | Pending | No frozen/reviewed public API contract is recorded. | Remains Pending. |
| P4-14 | Pending | No reusable Blazor integration package exists in the source tree. | Remains Pending. |
| P4-15 | Pending | No `AuthGateway.Templates` project/package exists on master. | Remains Pending. |
| P4-16 | Pending | No separately owned consumer repository adoption PR is recorded. | The sample does not count as consumer adoption. |

No P4-13 row exists in the current 108-criterion roadmap; no criterion was inferred or added. No Phase 4 status changed: **11 Completed / 0 Partial / 4 Pending**. The default in-memory store and consumer opt-in for EF durability are recorded as configuration boundaries, not concealed as universal distributed persistence.


## 79. Live branch inventory refresh — 2026-12-31

After PR #108 merged at `c0741cba0ba3d4180a8f35db19d2124607a21bc9`, exact post-merge docs validation #943 and automated cleanup #235 succeeded. The PR #108 source branch was confirmed absent. A fresh GitHub snapshot then returned **36 refs: 1 master, 24 open-PR heads and 11 unmatched refs**.

The new unmatched ref is `audit/p4-bff-source-mapping-2026-12-31` at `1b4047784ce1e212a9c7ce5e2a3008cb300b4d10`, 6 commits ahead / 1 behind exact master. Its content is a parallel P4 mapping that overlaps merged PR #108 and contains superseded P2/P3 status notes. It has no open PR. It is preserved pending owner disposition; no manual or automated deletion is authorized by this inventory. The other ten unmatched refs were also re-compared to exact master `c0741cba0ba3d4180a8f35db19d2124607a21bc9` and preserved. Full table is in `docs/branch-inventory-2026-12-29.md`.

**P0-07 is Partial** until Issue #57 is synchronized from its prior 35 / 24 / 10 snapshot to the current 36 / 24 / 11 inventory. Current provisional totals are **53 Completed / 7 Partial / 48 Pending**; Phase 0 is **6 Completed / 2 Partial / 0 Pending**. No branch was deleted manually.


## 80. Phase 5 resilience and operations source-to-roadmap evidence review — 2026-12-31

**Source snapshot:** current master documentation head `25793ff1381c7bad9dd8188593ccb90bf133a77a`. The current code-bearing implementation baseline remains `61ea5f14af2a70511f75a8a32e5eeb463b6b862e`; the intervening master commits are documentation-only. This review maps existing repository artifacts to roadmap criteria. It does not execute deployment, production, network, backup/restore or incident-response operations.

### Criterion-level source mapping

| P5-01 | The separate 180-day refresh-history retention purge is implemented with bounded, FK-safe deletion. | Pending | `RefreshTokenRecord` and `RefreshTokenFamily` persistence exist, but no separate 180-day purge worker/service or bounded FK-safe deletion path is present. `TokenEntryAssociationCleanupWorker` only prunes eligible OpenIddict token entries and orphan associations; the retention guide explicitly says refresh-history cleanup is not automated. |
| P5-02 | The 180-day refresh-history purge has PostgreSQL-backed boundary/idempotency tests. | Pending | No PostgreSQL boundary, foreign-key ordering or idempotency tests for a 180-day refresh-history purge are present; the purge implementation itself is absent. |
| P5-03 | The separate two-year security/administration event retention purge is implemented with bounded, FK-safe deletion and purge/anonymization. | Pending | `SecurityAuditEvent` persistence exists; the owner-approved Account Security Lifecycle Policy (SEC-12) sets two years for security/administration events. No separate purge worker/service or bounded FK-safe deletion path is present. The 90-day token-entry worker does not purge audit events. |
| P5-04 | The two-year security/administration event purge has PostgreSQL-backed boundary/idempotency tests. | Pending | No PostgreSQL boundary/idempotency tests for the two-year security/administration event purge are present; the purge implementation itself is absent. |
| P5-05 | Issuer Back-Channel Logout persists durable pending delivery intents for affected sessions/clients. | Partial | `IssuerEndpoints.LogoutAsync` records a `RevocationEvent` and `AddLogoutDelivery` persists deduplicated Pending rows for active client grants; the entity, EF mapping, FK and migration exist. The intent is not dispatched, and the sign-out-everywhere path currently associates each grant with only the initiating session; full affected-session fan-out is separately P5-10. |
| P5-06 | Issuer can materialize a stable Logout Token with recoverable OIDC `sid` and protected token material. | Pending | `LogoutDelivery.EncryptedLogoutToken` exists in the model/schema but `AddLogoutDelivery` does not populate it. `OpSession` persists only `SessionIdHash`; the original OIDC `sid` cannot be reconstructed for asynchronous delivery. No token materialization/protection path is integrated. |
| P5-07 | Issuer records delivery attempts and outcomes durably. | Pending | `LogoutDeliveryAttempt`, its DbSet, FK and schema exist, but source search found no product write path/attempt writer. Model/schema presence is not delivery-attempt behavior. |
| P5-08 | Issuer sends Back-Channel Logout HTTP requests with redirects disabled and bounded transport behavior. | Pending | No issuer dispatcher or HTTP sender is present. The BFF's separate Back-Channel Logout receiver and its own OIDC backchannel handler do not implement issuer-side outbound delivery. |
| P5-09 | Issuer retries transient failures and dead-letters exhausted deliveries. | Pending | Delivery state fields exist, but no issuer retry scheduler, transient/permanent response classifier or dead-letter processor is integrated. |
| P5-10 | Sign-out-everywhere enqueues every affected client/session pair rather than only the initiating session. | Pending | `CentralSession.TerminateAllAsync` returns the affected sessions, but the enqueue loop iterates grants and passes only the initiating `session` to `AddLogoutDelivery`; it does not create every affected client/session pair. |
| P5-11 | BFF operational recovery behavior is complete for documented crash/ambiguous-outcome scenarios. | Partial | `TokenService.cs` persists refresh lease ownership, dispatch-start ambiguity and fencing before commit; ambiguous outcomes retire the local session rather than replaying a one-time refresh token. Tests include `AmbiguousRefreshResponsesRetireTheLocalSession`, `CancellationAfterRefreshDispatchRetiresTheLocalSession`, `Crash_after_refresh_dispatch_retires_session_without_redeeming_the_token_again` and `Crash_after_issuer_response_before_refresh_commit_retires_session_without_replay`. The roadmap remains Partial because broader recovery/security review and operational acceptance are not complete. |
| P5-12 | Telemetry exporters, actionable alerts and retention settings are implemented and validated. | Pending | `AuthGateway.Bff.Diagnostics` exposes a low-cardinality `ActivitySource`, `Meter` and access-token request counter. The observability guide assigns exporters, sampling, retention, dashboards and alerts to consumers; no integrated exporter/alert/retention configuration or corresponding tests were identified. |
| P5-13a | Consumer backup/restore and incident-response procedures are documented. | Partial | `docs/operations/bff-backup-restore.md` documents the coordinated database/key-ring/certificate recovery unit and restore sequence. No separate consumer incident-response procedure/runbook was found in the checked operations documentation. |
| P5-13b | Consumer backup/restore and incident-response drills are executed and recorded. | Pending | `PostgreSqlCoordinatedBackupTests.Coordinated_database_and_key_ring_backup_restores_existing_bff_ticket` and related PostgreSQL tests are automated test fixtures, not recorded consumer/production operational drills. |
| P5-14a | Production endpoint exposure and network policy are validated through operational checks. | Pending | Endpoint mapping and exposure policy are consumer-owned; no operational validation record for deployed network boundaries was found. Source configuration/tests do not establish that an environment's exposure policy was checked. |
| P5-14b | Production secret, certificate and Data Protection key lifecycle is validated through operational checks. | Pending | Source/options and fail-closed tests cover required key-ring/certificate configuration, but no operational provisioning, rotation, rollover or recovery check record is present. |
| P5-15 | Access logs are retained for one year and then purged or anonymized under the approved operational ownership and privacy controls. | Pending | SEC-12 sets one year for access logs; no integrated access-log retention configuration or purge/anonymization path is present. |
| P5-16 | One-year access-log retention and purge/anonymization behavior is validated at the retention boundary. | Pending | No exact-boundary automated or operational validation evidence is recorded. |

### Reconciliation findings

- The 90-day OpenIddict token-entry cleanup is a separate implemented worker with a PostgreSQL advisory lock and bounded orphan-association deletion. It does **not** implement the 180-day refresh-history purge, two-year security/administration audit purge or one-year access-log purge.
- The issuer logout model is ahead of the executable lifecycle: pending intent and attempt schemas exist, but only pending intent writes are integrated. The attempt model has no writer; encrypted Logout Token material is not generated; there is no issuer sender, acknowledgement, retry or dead-letter processor.
- A separate end-to-end Back-Channel Logout implementation and multi-instance/crash-recovery evidence exists on the unmatched `poc/openiddict-dotnet11` branch (including workflow #204), but that branch is not integrated into `master`. It is preserved as POC evidence only and does not satisfy the master-integrated P5-06–P5-10 acceptance criteria. The POC must not be conflated with the current issuer implementation.
- The current sign-out-everywhere enqueue loop is concretely incomplete: it terminates all OP sessions but passes only the initiating session to each grant's delivery record. P5-10 remains Pending; P5-05 remains Partial for the persisted intent slice.
- BFF refresh recovery code and selected crash/ambiguous-outcome tests exist, but they do not complete the broader operational recovery acceptance criterion. P5-11 remains Partial.
- BFF diagnostics primitives and a backup/restore procedure exist. Consumer exporter/alert configuration and incident-response procedures/drills are separate and remain incomplete.
- No production operational checks were performed or inferred from source/tests. P5-13b, P5-14a and P5-14b remain Pending.
- Phase 5 classifications remain **0 Completed / 3 Partial / 15 Pending**. Overall provisional inventory remains **54 Completed / 11 Partial / 55 Pending** (120 total). No percentages are calculated.
- No product code, tests, configuration, migrations or workflows changed in this review increment.


## 81. Phase 6 Other Providers source-to-roadmap evidence review — 2026-12-31

**Source snapshot:** current master documentation head `25793ff1381c7bad9dd8188593ccb90bf133a77a`. The code-bearing implementation baseline remains `61ea5f14af2a70511f75a8a32e5eeb463b6b862e`; the master descendants are documentation-only. This review is limited to the current Auth-Gateway repository and does not modify or audit consumer repositories.

### Criterion-level source mapping

| P6-01 | Auth-Gateway's approved future scope distinguishes identity federation from broader external-service integration. | Completed | `docs/architecture/dynamic-provider-administration.md` and `docs/architecture/overview.md` explicitly distinguish upstream OIDC Identity Provider federation from the future non-identity Other Providers platform. This is scope direction, not generic-platform implementation. |
| P6-02a | The product model represents Identity Providers and Other Providers as distinct categories. | Pending | The current `Provider` entity has OIDC-oriented issuer/client/secret fields and a `ProtocolType` string, but no separate category or generic Other Provider model. `ProviderEndpoints` offers only rows where `ProtocolType == "oidc"`. |
| P6-02b | The administration UX labels and presents Identity Providers separately from Other Providers. | Pending | `AdminEndpoints.CreateProviderAsync` hardcodes `ProtocolType = "oidc"`; the integrated provider-management UI registers/tests/enables OIDC identity providers and does not present separate Identity Providers and Other Providers categories. |
| P6-03 | Generic provider lifecycle and category/capability model are defined and accepted. | Pending | No generic lifecycle/category/capability model is accepted or integrated on master. Draft PRs #42 and #44 are documentation proposals only; `docs/architecture/provider-platform.md` is not present on master (it is proposed in PR #42). |
| P6-04 | Generic adapter contracts are defined and accepted. | Pending | `src/AuthGateway.Issuer/ProviderAdapter.cs` is an OIDC Identity Provider adapter; no integrated protocol-neutral/non-identity adapter interface or contract is present. A string `ProtocolType` field is not an adapter contract. |
| P6-05 | Application-level credentials and scoped retrieval are defined and implemented. | Pending | No generic application-level provider credential model or scoped retrieval API is present. `Provider.EncryptedSecret` and `ProviderSecretProtector` are for upstream OIDC client secrets only. |
| P6-06a | Other Providers credentials are stored under a defined secret-custody boundary. | Pending | The existing Data Protection ciphertext boundary applies to OIDC Identity Provider client secrets; no generic Other Providers credential custody model exists. |
| P6-06b | Other Providers credentials support controlled rotation. | Pending | OIDC provider client-secret replacement exists and forces re-test/re-enable, but that protocol-specific flow does not implement generic Other Providers credential rotation. |
| P6-06c | Other Providers credential access and lifecycle changes are audited. | Pending | OIDC provider registration/secret-rotation audit events exist; no generic Other Providers credential access/lifecycle model or audit path exists. |
| P6-07 | User-delegated OAuth/token custody is defined and implemented. | Pending | No user-delegated third-party connection or token-custody model exists. `RefreshTokenRecord` represents Auth-Gateway-issued refresh-token history, not delegated tokens for external services. |
| P6-08 | Delegated token refresh and revocation lifecycle is implemented and tested. | Pending | No generic delegated-token refresh, revocation or lifecycle tests are present. The existing issuer refresh-family lifecycle belongs to Auth-Gateway's OIDC identity service. |
| P6-09a | Other Providers consumer grants and authorization boundaries are implemented. | Pending | No generic consumer-grant model or authorization boundary for non-identity providers exists. `ClientGrant` is an OIDC grant to an Auth-Gateway client, not an Other Providers grant. |
| P6-09b | Other Providers grant activity is auditable and diagnosable. | Pending | No generic Other Providers grant lifecycle exists to emit corresponding audit/diagnostic events. Existing issuer security audit events cover current identity/client/provider operations only. |
| P6-10 | A first non-identity provider is integrated end-to-end with a consumer contract. | Pending | No non-identity provider adapter or consumer contract is integrated in Auth-Gateway master. MusicHub is recorded as a candidate, not as delivered integration evidence. |
| P6-11 | OIDC identity federation remains a distinct protocol category when Other Providers is introduced. | Partial | The current OIDC adapter, identity-specific provider fields and external-identity normalization establish the existing Identity Provider federation boundary. Coexistence with a distinct generic Other Providers category is not demonstrated because that platform/model is not implemented. |

### Cross-document reconciliation finding

At the audited master snapshot, `docs/architecture/overview.md` still contains stale statements that conflict with the roadmap and source review: it identifies `aead010...` as its implementation baseline, says P3-06/P3-07 remain Partial, says the full current-master suite is still an open gate, and describes an explicit implemented Application project/boundary even though P0-01 is Partial because no separate Application project or equivalent boundary is present and issuer endpoint handlers retain application responsibilities. The proposed overview update carried by the stacked Phase 6/7 audit branch synchronizes it to the code-bearing SHA/run #912 and current P0/P3 classifications, and describes the actual partial boundary rather than asserting a complete Application layer.

At the audited master snapshot, `PROJECT_MEMORY.md` also retains stale current-state text from the pre-PR #93 audit (e.g. current master `aead010...`, P1-17 Pending, PR #93 open, and outdated Phase 2/3 counts). The current top-level handoff in the Phase 7 audit branch replaces that stale summary and explicitly marks dated legacy handoffs as historical.

### Phase 6 reconciliation result

- Phase 6 remains **1 Completed / 1 Partial / 13 Pending**. P6-01 is scope direction only; P6-11 is Partial because the existing OIDC identity-provider boundary is present but generic Other Providers coexistence is not implemented.
- PRs #42 and #44 remain open/Draft documentation proposals and are not integrated implementation. The generic provider-platform design file proposed by PR #42 is not on master.
- The current OIDC provider's encrypted client secret, secret rotation and audit event are not reclassified as generic Other Providers credential custody, rotation or grant auditing.
- No non-identity provider, generic adapter contract, delegated-token lifecycle or generic consumer-grant platform was found in the integrated source tree.
- Overall provisional inventory remains **54 Completed / 11 Partial / 55 Pending** (120 total). No percentages are calculated.
- No product code, tests, configuration, migrations or workflows changed in this review increment.


## 82. Phase 7 release and ecosystem adoption source-to-roadmap evidence review — 2026-12-31

**Source snapshot:** current master documentation head `25793ff1381c7bad9dd8188593ccb90bf133a77a`. The code-bearing implementation baseline remains `61ea5f14af2a70511f75a8a32e5eeb463b6b862e`; master changes after the canonical implementation baseline are documentation/status-only. This review inventories repository release/configuration/docs artifacts; it does not perform deployment, production operations, publication or consumer cutover.

### Criterion-level source mapping

| P7-01 | Project release/versioning policy is finalized and approved. | Pending | `Directory.Build.props` defines framework/compiler settings but no release/version policy or central package version. The checked workflow set contains validation and branch-cleanup workflows, not a release workflow; the repository has no GitHub Releases. No approved release policy was found. |
| P7-02 | Supported BFF NuGet packages are published after public API freeze and explicit owner authorization. | Pending | The BFF and EF Core adapter project files declare `PackageId`, but the public API gate P4-12 is Pending, no package-publish workflow or GitHub Release is present, and no publication authorization is recorded. |
| P7-03 | Deployment topology and public issuer/network boundaries are approved. | Pending | ADR-005 (`docs/decisions/ADR-005-hosting-and-deployment.md`) remains Proposed. `docs/operations/hosting-and-deployment.md` does not constitute production topology approval. |
| P7-04 | Production secrets and Data Protection key management are implemented and validated. | Pending | Data Protection and certificate/key-ring configuration exist in the BFF, but production provisioning, rotation, rollover, recovery and operational validation are not recorded; P5-14b remains Pending. |
| P7-05 | A production-like migration/bootstrap rehearsal validates the reviewed procedure and recovery path. | Pending | No production-like migration/bootstrap rehearsal record was found. Consumer-owned EF migrations and repository procedures are not evidence that a rehearsal occurred; P3-12 remains Pending. |
| P7-06 | Coordinated backup/restore and disaster-recovery drills demonstrate explicit RPO/RTO. | Pending | `docs/operations/bff-backup-restore.md` and `PostgreSqlCoordinatedBackupTests` provide procedure/test evidence, but no recorded operational drill or explicit RPO/RTO result exists. P5-13b remains Pending. |
| P7-07 | Monitoring and alerting are operationally validated. | Pending | BFF diagnostics primitives and `bff-health-observability.md`/`bff-readiness-observability.md` exist, but exporters, actionable alerts, retention settings and operational validation are not integrated; P5-12 remains Pending. |
| P7-08a | An independent security review is completed and findings are dispositioned. | Pending | No independent qualified protocol/security review report or finding-disposition record is present. CI and source inspection are not independent review. |
| P7-08b | Production operations and incident-response runbooks are completed and reviewed. | Pending | Operations docs cover health/readiness, retention, backup/restore and hosting/development, but no complete production incident-response runbook and review record was found; P5-13a remains Partial. |
| P7-09a | Consumer integration contracts are agreed and validated through consumer-owned PRs. | Pending | The BFF public API contract is not frozen (P4-12 Pending); no consumer-owned PR validating the integration contract is recorded. |
| P7-09b | At least one consumer completes staged adoption through its own validated PR. | Pending | No consumer-repository adoption/cutover PR is recorded. The in-repository sample is not a consumer adoption. |
| P7-10 | Production-readiness review is completed and explicit owner authorization is recorded. | Pending | No formal production-readiness review or explicit production authorization is recorded. |

### Reconciliation result

- Phase 7 remains **0 Completed / 0 Partial / 12 Pending**. No release, package publication, production topology approval, production rehearsal/drill, independent security review, consumer adoption or production-readiness approval is evidenced.
- The two BFF project files declare package IDs, but that alone is not a versioning/release policy or publication. The public API freeze prerequisite P4-12 remains Pending.
- Existing backup/restore and health/readiness documentation, and automated PostgreSQL backup/restore test fixtures, are recorded as supporting artifacts only; they do not satisfy operational drills, incident-response runbooks or RPO/RTO evidence.
- The current execution queue's full-suite reference is updated to code-bearing SHA `61ea5f14af2a70511f75a8a32e5eeb463b6b862e` and run #912; the older `aead010...` / #52853103779 statement is historical and must not be presented as the latest full-suite evidence.
- Overall provisional inventory remains **53 Completed / 7 Partial / 48 Pending** (108 total); no percentages are calculated. P0-07 remains Partial until Issue #57 and canonical docs are synchronized to the latest live branch inventory.
- No product code, tests, configuration, migrations or workflows changed in this review increment.


## 83. Live branch inventory correction — 2026-12-31

A fresh GitHub API read at master `25793ff1381c7bad9dd8188593ccb90bf133a77a` returned **41 refs**, comprising 1 default branch, **28 open-PR head refs**, and **12 refs without an open PR**. All 28 open PRs have distinct matching remote head refs. Protected refs reported: `master` and `poc/openiddict-dotnet11`. The 12 unmatched refs are the same twelve individually compared against this exact master SHA in Section 81 and remain preserved. No branch deletion was performed. The earlier 40/27/12 count was stale and is superseded. The branch inventory, README, roadmap, project status and Issue #57 have been synchronized to 41/28/12 in the Phase 7 audit branch; exact-head docs validation remains pending until the stacked PRs are retargeted to master.

The provisional roadmap classification is **54 Completed / 11 Partial / 55 Pending** (120 unique criteria), with Phase 0 **6/3/0**. Percentages remain omitted pending completion of criterion-level evidence reconciliation.


## Project-memory and accepted-decision reconciliation — 2026-12-31

The persistent project memory was reconciled against all eight ADR records (including both distinct ADR-006 files), the Account Security Lifecycle Policy SEC-01–SEC-14, account-linking/provider-preference documents, the detailed roadmap and the source tree. The full decision crosswalk and evidence references are maintained in [the 2026-12-31 project-memory decision reconciliation](2026-12-31-project-memory-decision-reconciliation.md).

Findings and corrections:
- The existing roadmap criterion P2-06 covered exact external identity resolution but did not represent the accepted issuer-owned multi-identity lifecycle. Added P2-11a–P2-11e for authenticated link, unlink/re-link/tombstone safeguards, user enable/disable preferences, account recovery and allowlisted profile refresh. P2-11b is Partial: tombstone fields and sign-in denial exist, but the full unlink/re-link flow does not.
- P1-19 records the owner-decided five-minute JWT access-token lifetime; Program.cs configures it directly.
- P3-13a–P3-13c now represent Account suspension/reactivation and Administrator-role revocation. P3-13a is Pending because no account status-management flow exists; P3-13b/P3-13c are Partial because current status/role checks deny access but do not revoke all existing sessions/grants.
- ADR-007's accepted Auth-Gateway DEV environment now has explicit P0-08. AppHost source defines a Dockerfile-backed issuer and PostgreSQL with persistent volume; actual AppHost container execution remains unverified, so P0-08 is Partial.
- SEC-12 specifies two years for security/administration events and one year for access logs. The former 365-day wording in P5-03/P5-04 and the issuer token-entry retention guide was inconsistent; active documentation now uses two years for security/administration audit events and tracks one-year access logs separately as P5-15/P5-16. The 180-day refresh-history and 90-day OpenIddict token-entry policies remain distinct.
- ADR-008 is trigger-based: SSE is the exclusive approved one-way transport, but no endpoint is required until a live-update feature exists. SignalR remains rejected.
- The N+1 memory note is explicitly tied to open, unintegrated PR #68 and remains a proposal, not an adopted Auth-Gateway requirement.
- Memory's dated historical snapshots contain stale counts and statuses; only the current top-level handoff plus canonical ADR/policy/roadmap sources define current state.

Updated provisional roadmap: 120 criteria — 54 Completed / 11 Partial / 55 Pending. Phase 0: 6/3/0; Phase 1: 19/1/1; Phase 2: 7/1/7; Phase 3: 10/2/3; Phase 4: 11/0/4; Phase 5: 0/3/15; Phase 6: 1/1/13; Phase 7: 0/0/12. Percentages remain omitted. This is documentary reconciliation only; no product code, production operation, merge or branch deletion was performed.


## Phase B source/test traceability — OIDC issuer and central sessions — 2026-12-31

**Evidence baseline:** code-bearing master SHA 61ea5f14af2a70511f75a8a32e5eeb463b6b862e; full Validate master run #912 passed 120/120 tests and Issuer Docker build. Current documentation head reviewed: 25793ff1381c7bad9dd8188593ccb90bf133a77a. The test names below are test-source mappings; run #912 is the exact-SHA execution evidence. This review does not claim production behavior or an independent protocol assessment.

| Roadmap ID | Source mapping | Focused test-source mapping | Reconciliation |
|---|---|---|---|
| P1-01a | Program.cs OpenIddict server/discovery configuration; issuer endpoint registration. | IssuerTests.Discovery_AdvertisesCodeFlowPkceAndJwks. | Completed. Discovery metadata and supported endpoints are generated by OpenIddict configuration, not a custom discovery handler. |
| P1-01b | Program.cs signing credentials and OpenIddict JWKS publication. | IssuerTests.Jwks_PublishesSigningKey; discovery test also checks JWKS URI. | Completed. |
| P1-02 | Program.cs enables Authorization Code and RequireProofKeyForCodeExchange; IssuerEndpoints authorization path. | TokenFlowTests.CodeReplay_AndWrongVerifier_AreRejected. | Completed. The test rejects a wrong verifier and code replay; it is not a substitute for a full external-client interoperability review. |
| P1-03 | IssuerEndpoints registered-client, scope, provider allowlist and consent checks; AdminEndpoints client registration/approval. | IssuerTests.UnknownClient_AuthorizeIsRejectedByValidation; TokenFlowTests.ConsentDenied_RedirectsAccessDenied and OfflineAccess_NotCredentialedClient_IsRejected; ProviderTests.ProviderNotInClientAllowlist_IsNotOfferedAndStartIsRejected. | Completed. The test sources cover unknown client, consent denial, offline-access eligibility and provider allowlist rejection. |
| P1-04a | IssuerEndpoints principal construction, claim destinations, scopes and client resource. | TokenFlowTests.FullFlow_CodeTokensUserInfoAndSingleGrant checks JWT format and token response. | Completed. The test asserts token issuance and format; it does not enumerate every access-token claim destination. |
| P1-04b | IssuerEndpoints ID-token claim destinations for sub, sid, auth_time and optional name. | TokenFlowTests.FullFlow_CodeTokensUserInfoAndSingleGrant checks sub, sid and nonce. | Completed. |
| P1-05 | IssuerEndpoints UserInfo authentication and profile-scope projection. | TokenFlowTests.FullFlow_CodeTokensUserInfoAndSingleGrant asserts UserInfo sub/name and HTTP 200. | Completed. |
| P1-06 | CentralSession session creation/resolution, 8-hour idle and 7-day absolute limits, account status check and session termination. | TokenFlowTests.FullFlow_CodeTokensUserInfoAndSingleGrant asserts session ceilings; TokenFlowTests.IdleExpiredSession_RequiresSignInAgain; OpenIddictPostgreSqlTokenScopeTests.Refresh_RequiresLiveCentralSession_EvenWithOfflineAccess. | Completed. |
| P1-07 | IssuerEndpoints refresh-family validation/rotation/revocation; relational transaction around protocol requests; zero reuse leeway. | TokenFlowTests.OfflineAccess_RequiresConsent_ThenRefreshRotatesWithoutGrace; OpenIddictPostgreSqlTokenScopeTests.PostgreSqlTokenPayloadsAndRefreshReplay_ExposeSidAndCrossSessionRevocationScope; ConcurrentRefreshReuse_RevokesOnlyTheExactSessionFamily. | Completed. Tests cover no-grace refresh rotation, replay revocation and concurrency isolation. |
| P1-08 | IssuerEndpoints app-only logout selects exact client grant/current session and revokes its refresh family while preserving OP session. | TokenFlowTests.Logout_ConfirmationAntiforgery_AppOnlyThenEverywhere; OpenIddictPostgreSqlTokenScopeTests.AppOnlyLogout_RevokesOnlyTargetRefreshFamilyButLeavesDefaultJwtEntriesUsable. | Completed. The PostgreSQL test explicitly checks the unrelated session remains usable. |
| P1-09 | IssuerEndpoints terminates sessions, revokes refresh families and persists LogoutDelivery intents. No dispatcher/sender/attempt/ack/retry/dead-letter implementation exists; the sign-out-everywhere enqueue loop does not fan out each affected client/session pair correctly. | TokenFlowTests.Logout_ConfirmationAntiforgery_AppOnlyThenEverywhere checks local session termination and anti-forgery; it does not prove outbound Back-Channel Logout delivery. | Partial. This is a durable-intent/local-session test, not a delivery test. The remaining sender, complete fan-out, attempt persistence, acknowledgement and retry/dead-letter behavior stay Pending within the criterion. |
| P1-10 | SecurityAudit records minimized events through the issuer DbContext at relevant call sites. | OpenIddictPostgreSqlTokenScopeTests.Refresh_MissingTokenAssociation_FailsClosedAndWritesSafeAudit; ProviderTests.MalformedDiscovery_ShowsErrorAndAudits; ProviderTests.ProviderSignIn_CreatesQuarantinedAccountAndIssuesTokens checks an audit event. | Completed. Audit retention/purge is separate P5 work and is not implied by event recording. |
| P1-11 | Program.cs global fixed-window limiter; SecurityAudit per-instance limiters for login, token, provider login/callback and bootstrap. | No focused rate-limit behavior test was found in the reviewed Issuer test files. | Completed from direct configuration/call-site evidence; focused limit-boundary/concurrency coverage remains a test-source gap and is not claimed as separately validated. |
| P1-12 | Protocol request transaction in Program.cs; TokenEntryAssociationHandler durable token/session/grant/family associations; migration. | OpenIddictPostgreSqlTokenScopeTests.PostgreSqlTokenPayloadsAndRefreshReplay_ExposeSidAndCrossSessionRevocationScope; TokenAssociationFailure_RollsBackTokenEntryAndKeepsAuthorizationCodeRedeemable; PostgreSqlMigrationTests.FreshDatabase_AppliesCompleteMigrationChain_AndCreatesExpectedIndex. | Completed. PostgreSQL-backed tests cover durable association, rollback and migration application. |
| P1-13 | TokenEntryAssociationHandler resource canonicalization and IssuerEndpoints resource/family-scoped rotation/revocation. | OpenIddictPostgreSqlTokenScopeTests.RefreshFamilies_AreIsolatedByResourceAndUniqueWhileActive; ConcurrentRefreshReuse_RevokesOnlyTheExactSessionFamily. | Completed. |
| P1-14 | IssuerEndpoints refresh path calls CentralSession.IsLiveAsync before rotation. | OpenIddictPostgreSqlTokenScopeTests.Refresh_RequiresLiveCentralSession_EvenWithOfflineAccess. | Completed. The test covers both idle-expired and explicitly revoked sessions. |
| P1-15 | TokenEntryAssociationHandler rejects missing/mismatched association context; IssuerEndpoints returns safe invalid-grant diagnostics. | OpenIddictPostgreSqlTokenScopeTests.Refresh_MissingTokenAssociation_FailsClosedAndWritesSafeAudit; TokenAssociationFailure_RollsBackTokenEntryAndKeepsAuthorizationCodeRedeemable. | Completed. The test asserts safe reason metadata and no actor/bearer material in the audit record. |
| P1-16 | IssuerOptions and TokenEntryAssociationCleanupWorker/Service define daily 02:00 UTC schedule, 90-day creation cutoff, bounded batches and PostgreSQL advisory lock. | IssuerTests.TokenEntryCleanupOptions_DefaultToApprovedRetentionAndDailyBatch; TokenEntryCleanupOptions_RejectRetentionBelowApprovedMinimum; TokenEntryCleanupWorker_SchedulesNextUtcOccurrence; OpenIddictPostgreSqlTokenScopeTests.TokenAssociationCleanup_PrunesOnlyOrphanedAssociationsAndIsIdempotent. | Completed. This worker is limited to token entries/associations; refresh-history and security/access-log retention are separate P5 criteria. |
| P1-17 | Full solution code-bearing validation on exact SHA 61ea5f14af2a70511f75a8a32e5eeb463b6b862e. | Validate master run #912: 120/120 tests, zero failures/skips, Issuer Docker build. | Completed on that code SHA. Later documentation-only commits do not constitute new product-code validation. |
| P1-18 | Independent qualified OIDC protocol/security assessment and finding disposition. | No independent reviewer report or finding-disposition evidence is recorded. | Pending. CI and this source/test mapping do not satisfy independent review. |
| P1-19 | Program.cs sets JWT access-token lifetime to five minutes; policy documents residual validity after refresh-grant revocation. | TokenFlowTests.FullFlow_CodeTokensUserInfoAndSingleGrant asserts expires_in <= 300. | Completed. |

## Phase B result and remaining evidence gaps

- The P1 issuer/session source-to-test mapping is now explicit for all 19 criteria.
- P1-09 remains Partial for the issuer-side Back-Channel Logout delivery/fan-out gap; the current test proves local session termination only.
- P1-11 has direct configuration/call-site evidence, but no focused rate-limit test was found in the reviewed test files. This is recorded as a test-source gap without changing the implementation status.
- P1-18 remains Pending for independent qualified review; no code/CI result substitutes for it.
- P1-17 is tied to exact code SHA 61ea5f14af2a70511f75a8a32e5eeb463b6b862e and run #912 only. Do not describe it as a fresh run on later documentation SHAs.
- No feature was implemented and no production or external-provider operation was performed.


## Phase B source/test traceability — upstream Identity Providers and account lifecycle — 2026-12-31

**Evidence baseline:** code-bearing master SHA 61ea5f14af2a70511f75a8a32e5eeb463b6b862e; Validate master run #912 passed 120/120 tests and Issuer Docker build. Current documentation head reviewed: 25793ff1381c7bad9dd8188593ccb90bf133a77a. Test-source names below identify coverage; the run #912 result is the exact-SHA execution evidence.

| Roadmap ID | Source mapping | Focused test-source mapping | Reconciliation |
|---|---|---|---|
| P2-01 | ProviderAdapter generic OIDC adapter and ProviderEndpoints start/callback flow; discovery, authorization, PKCE, code exchange and ID-token validation. | ProviderTests.ProviderSignIn_CreatesQuarantinedAccountAndIssuesTokens; ProviderTests.MalformedDiscovery_ShowsErrorAndAudits. | Completed. Tests cover end-to-end provider sign-in and malformed discovery handling; no custom provider-specific protocol implementation is implied. |
| P2-02 | ProviderAdapter persisted provider configuration/secret protection; Entities provider and external identity states; ProviderEndpoints global/client/user eligibility intersection. | AdminTests.Provider_EnableRequiresSuccessfulTest_SecretWriteOnly; ProviderTests.ProviderNotInClientAllowlist_IsNotOfferedAndStartIsRejected; ProviderTests.ProviderDisabledAfterSignIn_BlocksAuthorize. | Completed. Tests cover enablement gate, client allowlist and disable-after-login enforcement. |
| P2-03 | ProviderAdapter URI class validation and OidcProviderAdapter discovery endpoint validation. | ProviderTests.ProviderUriPolicy_RejectsMetadataAndPrivateEndpoints; ProviderTests.MalformedDiscovery_ShowsErrorAndAudits. | Completed. The tests cover preflight URI rejection and malformed discovery; connect-callback DNS behavior is a separate P2-04/P2-08 concern. |
| P2-04 | ProviderAdapter connect callback resolves DNS at connection time, rejects mixed/private answer sets, disables proxy/redirect behavior and connects to the validated address. | ProviderTests.ProviderUriPolicy_RejectsMetadataAndPrivateEndpoints covers URI preflight/private-address classification, not deterministic ConnectCallback mixed-answer/rebinding behavior. | Completed from integrated source implementation. Deterministic callback regression coverage is deliberately separate and remains Pending under P2-08; open PR #50 is not counted. |
| P2-05 | ProviderAdapter validates ID-token signature, issuer, audience, lifetime and nonce; ProviderEndpoints binds state, nonce, PKCE verifier and callback transaction. | ProviderTests.ProviderSignIn_CreatesQuarantinedAccountAndIssuesTokens; ProviderTests.StaleUpstreamAuthTime_FailsMaxAgeAndIsForwarded; ProviderTests.PromptLogin_IsForwardedUpstreamAndFreshAuthTimePasses. | Completed. Test sources cover the provider sign-in transaction and upstream authentication-time behavior. |
| P2-06 | ProviderEndpoints resolves by exact ProviderId, IssuerNamespace and ExactSubject; no email-only match. | ProviderTests.SameEmailDifferentSubject_CreatesDistinctAccounts; ProviderTests.SameIssuerDifferentInstance_CreatesDistinctAccounts. | Completed. The tests explicitly demonstrate that matching email does not merge subjects and provider-instance namespace remains distinct. |
| P2-07 | ProviderEndpoints intersects global provider state, client allowlist and user identity state at login start and callback. | ProviderTests.ProviderNotInClientAllowlist_IsNotOfferedAndStartIsRejected; DisabledIdentity_IsHiddenAndCallbackDenied; ProviderDisabledAfterSignIn_BlocksAuthorize; DirectLoginSession_CannotAuthorizeClientThatRejectsProvider. | Completed. The tests cover both initial selection and post-login authorization enforcement. |
| P2-08 | Deterministic mixed-answer, rebinding and localhost/private resolution tests for the ConnectCallback. | No such deterministic callback tests are integrated. ProviderUriPolicy_RejectsMetadataAndPrivateEndpoints is preflight-only. | Pending. PR #50 is open/unmerged and is not treated as evidence. |
| P2-09 | Remaining provider lifecycle/security review findings. | Provider tests cover enable/disable, client allowlist, discovery, token validation and URI preflight; they do not constitute a complete independent provider security review. | Pending. The review gate remains open; do not infer closure from existing tests. |
| P2-10 | Selection and operational validation of the initial production provider set. | No production provider enablement/operational validation is recorded. | Pending. No production provider choice or external-provider operation is claimed. |
| P2-11a | Authenticated central Account linking of a newly proven external identity, provider-bound transaction, five-minute step-up and atomic exact-key uniqueness. | No integrated issuer-owned linking endpoint or focused test exists. | Pending. First-time provider sign-in/account creation is not a multi-identity link flow. |
| P2-11b | Central unlink/re-link, last-usable-method protection, event-proportional revocation and one-year tombstone/controlled re-link. | ProviderTests.TombstonedIdentity_DeniesSilentReregistration verifies the tombstone denial only. | Partial. Tombstone persistence/denial is integrated; authenticated unlink/re-link and the remaining safeguards are not. |
| P2-11c | Account-owned enable/disable preferences for linked sign-in identities. | No account-owned preference API/UI or focused test exists. Global provider disable tests do not prove user preference management. | Pending. |
| P2-11d | Recovery ladder, single-use hashed recovery codes, dual-control support recovery and last-administrator break-glass. | No integrated recovery-code/support/break-glass flow or focused test exists. | Pending. |
| P2-11e | Allowlisted provider profile refresh and configured-provider-only assurance claims, preserving identity keys and internal role boundaries. | No complete profile-refresh workflow or focused test exists. | Pending. |

## Phase B result and residuals

- P2-01 through P2-07 have integrated source and named test-source evidence; the exact code-bearing suite passed in run #912.
- P2-04 implementation and P2-08 deterministic test coverage are deliberately separate: source pinning is integrated, but the callback adversarial tests remain Pending.
- P2-09 is a review gate, not a proxy for the presence of selected tests. P2-10 is a production provider-selection/validation gate and remains Pending.
- P2-11a–P2-11e represent accepted central identity lifecycle decisions that were previously absent as distinct roadmap work items. P2-11b has only partial tombstone behavior; consumer-local BFF linking is not evidence for issuer-owned linking.
- No new provider integration was implemented and no production/external-provider operation was performed.


## Phase B source/test traceability — client credentialing and administration — 2026-12-31

**Evidence baseline:** code-bearing master SHA 61ea5f14af2a70511f75a8a32e5eeb463b6b862e; Validate master run #912 passed 120/120 tests and Issuer Docker build. Current documentation head reviewed: 25793ff1381c7bad9dd8188593ccb90bf133a77a. The table distinguishes implemented source behavior, focused test-source coverage and operational/documentation gates.

| Roadmap ID | Source mapping | Focused test-source mapping | Reconciliation |
|---|---|---|---|
| P3-01 | AdminEndpoints client request/registration flow persists client and exact redirect URI records. | AdminTests.Client_ApproveShowsSecretOnce_AndTokenFlowWorks_BlockStopsIt; AdminTests.ClientRequest_WildcardOrHttpRedirectRejected. | Completed. Client registration and redirect validation are represented in source and focused test paths. |
| P3-02 | AdminEndpoints approval state transition requires PendingApproval, activates client, records audit event and syncs OpenIddict application. | AdminTests.Client_ApproveShowsSecretOnce_AndTokenFlowWorks_BlockStopsIt. | Completed. |
| P3-03 | AdminEndpoints exposes supported client categories; SyncApplicationAsync maps public/confidential protocol types. | AdminTests.Spa_ApprovedWithoutSecret_OfflineAccessRefused exercises the SPA/public-client behavior. | Completed from source/config mapping. Test coverage is narrower than the full category matrix; BFF and service category combinations are not separately enumerated in this test file. |
| P3-04 | AdminEndpoints validates exact redirect URI allowlist and SyncApplicationAsync registers only those values with OpenIddict. | AdminTests.ClientRequest_WildcardOrHttpRedirectRejected. | Completed. |
| P3-05 | AdminEndpoints persists per-client provider assignments; ProviderEndpoints intersects assignment with global provider and user identity state. | ProviderTests.ProviderNotInClientAllowlist_IsNotOfferedAndStartIsRejected; ProviderTests.DirectLoginSession_CannotAuthorizeClientThatRejectsProvider. | Completed. |
| P3-06 | AdminEndpoints generates client secret during approval/rotation and renders only the transient response value. | AdminTests.Client_ApproveShowsSecretOnce_AndTokenFlowWorks_BlockStopsIt checks the creation response and successful client flow. | Completed from source and creation-path test. A dedicated secret-rotation one-time-display test was not found in AdminTests.cs; record as a focused test gap, not as a reason to infer that rotation is implemented differently. |
| P3-07 | AdminEndpoints derives a salted PBKDF2 verifier and passes plaintext transiently to OpenIddict 7.10.1 manager, which hashes before persistence and validates stored hash. | No focused test asserting the persisted verifier/hash representation was found in AdminTests.cs. The client token-flow test proves client authentication, not the exact storage representation. | Completed from source/library-version evidence; focused persisted-verifier test coverage remains a gap. |
| P3-08 | AdminEndpoints creates provider instances and persists issuer/client/scopes/state; domain model carries test-before-enable state. | AdminTests.Provider_EnableRequiresSuccessfulTest_SecretWriteOnly. | Completed. |
| P3-09 | AdminEndpoints stores protected provider secret and does not return/decrypt it in management read paths. | AdminTests.Provider_EnableRequiresSuccessfulTest_SecretWriteOnly asserts the plaintext secret is not present in persisted protected value. | Completed. |
| P3-10 | AdminEndpoints records provider discovery test result and refuses enablement unless configuration has a successful current test. | AdminTests.Provider_EnableRequiresSuccessfulTest_SecretWriteOnly. | Completed. |
| P3-11 | Administrator recovery procedures and operational validation. | AdminTests.Bootstrap_WrongSecretDenied_RightSecretGrantsOnce covers one-time bootstrap-secret consumption, not recovery runbooks or operator recovery drills. | Pending. Documented procedures do not prove operational validation. |
| P3-12 | Production bootstrap and database migration procedures are documented and reviewed for correctness. | PostgreSqlMigrationTests.FreshDatabase_AppliesCompleteMigrationChain_AndCreatesExpectedIndex and UpgradeFromInitialMigration_PreservesIdentityRows_AndAppliesProviderScopedUniqueness cover migration code/schema, not production procedure review or a production rehearsal. | Pending. Do not convert migration test success into production migration readiness. |
| P3-13a | Audited administrator flow to suspend, disable and reactivate central Accounts. | AdminEndpoints.MapAdminEndpoints has no account status route; AdminTests.cs has no suspension/reactivation test. | Pending. |
| P3-13b | Suspension/closure revokes all sessions/grants and blocks new authorization/token issuance. | CentralSession.ResolveAsync rejects Suspended/Closed account status; no focused test asserts that suspension revokes existing sessions/grants. | Partial. Existing request-time denial does not prove event-boundary revocation. |
| P3-13c | Administrator-role removal revokes administrative sessions/grants and prevents stale privileges. | AdministratorAsync writes role changes; RequireAdministratorAsync rechecks current role each request; AdminTests.cs has no role grant/revocation or session-revocation test. | Partial. Current authorization recheck is useful but does not implement the full revocation policy. |

## Phase B result and residuals

- P3-01 through P3-10 have integrated source mappings and named test-source evidence; test breadth varies by criterion as stated above.
- P3-06 has a creation-path test but no dedicated rotation-display test. P3-07 has source/library evidence but no focused persisted-verifier test. These are explicit coverage gaps and do not change the recorded implementation status.
- P3-11 and P3-12 remain Pending: bootstrap unit coverage and PostgreSQL migration tests do not substitute for recovery drills or production procedure review.
- P3-13a–P3-13c are newly explicit decision-derived roadmap criteria. Existing account-status and administrator-role checks are only partial evidence; no complete lifecycle/revocation tests exist.
- No account-administration feature or production operation was implemented or executed during this audit.


## Phase B source/test traceability — architecture, governance and DEV environment — 2026-12-31

**Evidence baseline:** current source/documentation at master 25793ff1381c7bad9dd8188593ccb90bf133a77a; code-bearing validation SHA 61ea5f14af2a70511f75a8a32e5eeb463b6b862e and run #912. Governance adoption is pinned to Repo-Governance v1.5.0 SHA 40defd73fb4fbb11e5aa0f53969fd5989dab745b.

| Roadmap ID | Source/document mapping | Validation/test/workflow evidence | Reconciliation |
|---|---|---|---|
| P0-01 | global.json and Directory.Build.props establish .NET 11; Domain/Infrastructure/Issuer/BFF boundaries exist. AdminEndpoints and IssuerEndpoints still contain use-case validation/authorization and EF persistence directly in endpoint handlers, with no logical Application boundary. | Full solution build/test run #912 proves current solution builds/tests, not that ADR-004 boundaries are satisfied. | Partial. Architectural placement/coupling remains a source-level discrepancy. |
| P0-02 | AuthGatewayDbContext, Npgsql/OpenIddict registration, migrations and model snapshot. | PostgreSqlMigrationTests.FreshDatabase_AppliesCompleteMigrationChain_AndCreatesExpectedIndex; UpgradeFromInitialMigration_PreservesIdentityRows_AndAppliesProviderScopedUniqueness; IssuerTests.Migrations_InitialCreateExistsAndModelHasNoPendingChanges; run #912. | Completed. |
| P0-03 | .github/workflows/validate-master.yml detects changed-file scope; docs-only changes run Markdown/docs checks, source/config changes select .NET restore/build/tests, and Docker image build runs when image-affecting files change. | Exact docs-only post-merge runs #914/#918/#920/#922/#924/#926/#928/#931/#933/#935/#937/#939/#941/#943/#946; full code-bearing run #912. | Completed. The current workflow selects checks based on changed-file scope; docs-only validation does not claim product build/test/Docker execution. |
| P0-04 | docs/governance/SHARED-GOVERNANCE.md pins Repo-Governance v1.5.0 exact SHA 40defd73fb4fbb11e5aa0f53969fd5989dab745b and adoption merge 507883e1094d5251f457bf1b6db11d5fa3c5c657. | Exact-merge validation #51717012444 and cleanup #51717244327. | Completed. The adopted baseline is exact-version/exact-SHA; later unpublished governance master content is not implicitly adopted. |
| P0-05 | .github/workflows/cleanup-merged-branches.yml triggers from successful post-merge Validate master push runs, resolves exact merge SHA, checks merged PR identity, open PR head/base references, protected status and eligibility before deleting. | PR #82 merge be9626e...; exact-merge validation #52529624869; cleanup run #52529760029. | Completed. The workflow, not manual operator deletion, is the authorized merged-source cleanup mechanism. |
| P0-06a | cleanup-merged-branches.yml loads all open PRs and preserves source branches referenced as any open PR head or base. | PR #89 exact-SHA validation and cleanup evidence recorded in roadmap/history. | Completed. |
| P0-06b | cleanup-reviewed-branches.yml requires a reviewed abandoned-branch registry entry/replacement relationship, exact successful validation, no open PR references and unprotected source branch before deletion; manual dispatch requires owner and confirmation. | PR #84 review/cleanup evidence recorded in roadmap/history. | Completed. The separate reviewed-abandoned process is not a manual deletion workaround. |
| P0-07 | README, roadmap, status, branch inventory and Issue #57 now carry 41 refs / 28 open PR heads / 12 unmatched refs against master 25793ff1381c7bad9dd8188593ccb90bf133a77a. | Live GitHub snapshot and PR #115/Issue #57 documentation update; no exact post-merge docs validation because PR #115 remains stacked/open. | Partial until integration on master and exact-master validation. All 12 unmatched refs remain preserved. |
| P0-08 | src/AuthGateway.AppHost/Program.cs configures Dockerfile-backed issuer and PostgreSQL with persistent volume; docs/operations/development-environment.md defines the DEV-only Aspire/Docker requirement and says actual container execution must be verified. | Run #912 built the Issuer Docker image but did not launch/verify the AppHost and both resources as containers. | Partial. AppHost configuration exists; actual container execution evidence remains absent. |

## Phase B result

- P0-01 through P0-08 now have explicit source/document and exact validation evidence mappings.
- P0-01 remains Partial due the ADR-004 application-boundary discrepancy.
- P0-07 remains Partial until the refreshed inventory/document set is integrated into master and exact-master docs validation passes.
- P0-08 remains Partial because AppHost configuration and an Issuer image build are not evidence that Aspire launched the issuer and PostgreSQL resources inside Docker containers.
- P0-02 through P0-06b are supported by source/workflow/adoption records and the cited exact validation/cleanup runs.
- No product code, workflow, governance configuration or production environment was changed in this audit.
