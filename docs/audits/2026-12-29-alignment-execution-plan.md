# Auth-Gateway — Codebase, Roadmap and Documentation Alignment Plan

**Plan date:** 2026-12-29  
**Base implementation:** `master` at `aead010f0797fc9750229ea8a6c3970a0564f342`  
**Shared governance:** Repo-Governance v1.5.0, `40defd73fb4fbb11e5aa0f53969fd5989dab745b`  
**Tracking issue:** [#57](https://github.com/marcosbrandi/Auth-Gateway/issues/57)  
**Companion audit:** [Consolidated Current-State Audit](2026-12-29-current-state-audit.md)  
**Execution state:** Proposed sequence; no product-code changes or merges are authorized by this plan.

## 1. Objective

Establish one consistent, evidence-backed account of Auth-Gateway by aligning:
1. The implementation and tests on the authoritative branch.
2. The detailed project roadmap and its atomic acceptance criteria.
3. The concise README summary.
4. The current status snapshot, decision index, architecture/security/operations documentation and project memory.
5. The tracking issue and historical evidence.

The codebase and exact-SHA validation are the source of evidence for implementation claims. The roadmap owns project scope, priorities and acceptance criteria. The README is only a concise projection of the roadmap and current implementation. Historical events belong in project history. Shared process rules remain in Repo-Governance; do not copy or redefine them locally.

## 2. Execution principles

- Work only on a dedicated branch and submit a focused PR; never commit directly to `master`.
- No merge without explicit owner authorization.
- Do not modify product/runtime behavior as part of this documentation-alignment plan.
- Do not delete branches manually. Any future branch cleanup remains exclusively workflow-driven under exact-SHA eligibility.
- Keep open PRs and draft work classified as proposed/in review, not integrated.
- Preserve historical evidence when moving or summarizing content.
- Keep documentation in English.
- Do not claim production readiness, external integration, deployment, package publication or consumer adoption without the relevant evidence.
- Do not add progress percentages until the active acceptance criteria are atomic, comparable and reproducibly scored.

## 3. Work packages and order

| ID | Priority | Work package | Dependencies | Expected result |
|---|---|---|---|---|
| A-01 | P0 | Freeze authoritative baseline and evidence register | None | Exact SHA, PR/CI evidence, live branch/PR snapshot |
| A-02 | P0 | Complete technical acceptance-criteria audit by subsystem | A-01 | Source/test/CI map and unresolved gaps |
| A-03 | P0 | Complete live branch and open-PR classification | A-01 | 33-ref inventory, 23 open PRs, preserved refs and explicit dispositions |
| A-04 | P1 | Rebuild detailed roadmap as atomic criteria | A-02, A-03 | Canonical roadmap with status, evidence, dependencies and next work |
| A-05 | P1 | Reconcile README | A-04 | Concise current overview, no stale claims or activity log |
| A-06 | P1 | Reconcile project-status snapshot and project memory | A-01, A-02, A-03 | Current replaceable status and concise handoff memory |
| A-07 | P1 | Reconcile architecture, security, operations and decisions index | A-02 | Accurate topic docs and complete decision navigation |
| A-08 | P1 | Reconcile project history | A-01, A-03, A-04 | Historical milestones retained once, without duplicating current state |
| A-09 | P1 | Synchronize issue #57 | A-04 through A-08 | Actionable queue and links matching repo docs |
| A-10 | P0 | Validate and open documentation PR | A-04 through A-09 | Exact-head documentation validation and reviewable PR |

### A-01 — Freeze baseline and evidence register

**Tasks**
- Record `master` exact SHA `aead010f0797fc9750229ea8a6c3970a0564f342`.
- Record adopted Repo-Governance v1.5.0 exact SHA.
- Preserve PR #91 merge and post-merge evidence.
- Separate product code/test validation runs (#52196594283 and #52335286160) from the docs-only current-master run (#52625586895).
- Capture live branch and PR counts with a timestamp.

**Acceptance**
- All references point to exact SHAs and actual runs.
- Documentation-only CI is not represented as a product build/test.
- Branch counts are dated and reproducible.

### A-02 — Complete technical acceptance audit

Review each roadmap criterion against:
- domain model and invariants;
- endpoint/handler and authorization behavior;
- persistence mapping, constraints, indexes and migrations;
- configuration and deployment/runtime definitions;
- focused unit, integration and PostgreSQL tests;
- exact-SHA CI and any required manual/external validation.

Subsystems:
1. OIDC issuer, discovery, signing and client flows.
2. Central session lifecycle, authentication events and logout.
3. External identity linking, unlinking, tombstones and account status.
4. Client registration, consent, assignment, credentialing and administration.
5. Upstream OIDC provider discovery, SSRF/DNS/connect-time policy and secret handling.
6. Token-entry/session/grant association, refresh-family rotation, replay and revocation.
7. BFF ticket custody, refresh coordination, logout receiver and EF adapter.
8. Retention, bounded cleanup, background worker and concurrency.
9. Readiness, diagnostics, telemetry and operational recovery.
10. Packaging, templates, consumer integration and release/adoption gates.

**Acceptance**
- Every active roadmap criterion has an evidence row or is explicitly pending.
- Open PR evidence is clearly labeled proposed and not integrated.
- Missing tests, unvalidated runtime behavior and production gates are visible.
- No claim is upgraded solely because source files or entity types exist.

### A-03 — Complete branch and PR classification

**Current verified baseline:** 33 remote branches and 23 open PRs.

- Associate each open PR with its source branch, base branch, head SHA, draft status and current CI result.
- Classify the remaining ten refs: default/protected branches, closed-unmerged PR #58, POC branches and standalone test/consumer-sample refs.
- Record the absence of already-cleaned branches #31/#64 only as historical evidence.
- Identify stale/superseded branches, but do not delete them in this work package.
- Do not infer cleanup eligibility from age, naming or historical merge.

**Acceptance**
- Each live ref has exactly one documented classification and disposition.
- No branch deletion or branch rewrite occurs.
- Any future cleanup recommendation points to the shared lifecycle and exact-SHA checks.

### A-04 — Rebuild detailed roadmap

**Target:** `docs/project-roadmap.md`

- Correct the authoritative implementation SHA.
- Retain project-owned phases/workstreams, but decompose them into atomic acceptance criteria.
- Use explicit states: Proposed, In progress, Integrated, Validated, Partially complete, Blocked, Deferred/Parked, as locally defined.
- Add evidence links to exact source paths, PRs, commits and CI runs for completed criteria.
- Add remaining acceptance steps for partial criteria.
- Keep exploratory work separate from the active progress denominator.
- Record the reconciliation date, exact implementation ref and audit link.

**Acceptance**
- Every completed criterion is independently supported by source and validation evidence.
- Dependencies and next actions are actionable.
- Percentages remain omitted unless a complete equal-weight calculation is reproducible.

### A-05 — Reconcile README

**Target:** `README.md`

- Reduce it to the project front door: summary, scope, current capabilities, approved planned direction, architecture/integrations, concise progress state, getting started and documentation map.
- Remove stale 51-branch statement and historical PR/CI narrative.
- Describe the BFF as implemented/integrated but unpublished and not API-frozen.
- Keep `AuthGateway.Templates` and reusable Blazor component clearly planned.
- Distinguish BFF logout receiver from issuer-side durable delivery.
- Link to roadmap, history, decision index, current status, audit and relevant operations/security guides.

**Acceptance**
- README is concise and contains no implementation claim that conflicts with source, roadmap or status.
- No chronological event log or one-off cleanup record remains in the README.

### A-06 — Reconcile status and project memory

**Targets:** `docs/project-status.md`, `PROJECT_MEMORY.md`

- Set current baseline to `aead010f0797fc9750229ea8a6c3970a0564f342`.
- Replace historical transcript sections in status with a current snapshot.
- Move material historical events into `docs/project-history.md`, retaining exact evidence.
- Keep project memory as a concise engineering handoff: current branch/SHA, adopted governance, key constraints, open blockers and canonical links.
- Remove outdated branch counts and obsolete PR states from current-state paragraphs.

**Acceptance**
- Current status is replaceable and internally consistent.
- Memory does not compete with roadmap, history, ADRs or governance.

### A-07 — Reconcile architecture, security, operations and decision index

**Targets:** `docs/architecture/overview.md`, `docs/security/*`, `docs/operations/*`, `docs/decisions/README.md`

- Rewrite architecture overview header and component states to describe current implementation and planned elements separately.
- Preserve partial-static-review limitations and residual security findings.
- Keep issuer token-entry cleanup distinct from consumer-owned BFF cleanup.
- Keep 180-day refresh-history and 365-day security-audit purges marked unimplemented until code/tests exist.
- Create a decision index that lists every current ADR by exact filename/title/status; disambiguate the two ADR-006-prefixed files without renaming accepted records.
- Ensure SSE is documented as an accepted architectural choice, not an implemented feature; do not reintroduce SignalR.

**Acceptance**
- Architecture and security statements agree with code and roadmap.
- Decision index covers all ADR files and clearly identifies accepted/proposed/superseded status.
- No production-readiness claim is introduced.

### A-08 — Reconcile history

**Target:** `docs/project-history.md`

- Preserve meaningful merged milestones, scope decisions, corrections and operational outcomes.
- Add PR #91 with exact merge SHA and validation/cleanup evidence.
- Add a correction note for the stale 51-ref snapshot and current 33-ref capture.
- Avoid duplicating the entire roadmap or current status.
- Keep links to the detailed historical branch inventory and relevant PRs.

**Acceptance**
- Significant past outcomes are discoverable in one chronological source.
- Historical records are not presented as current state.

### A-09 — Synchronize tracking issue

**Target:** issue #57.

- Replace the stale current-state paragraph with the current master SHA, 33 refs, 23 open PRs and this plan's execution sequence.
- Keep next actionable work and blockers concise.
- Link to the audit, roadmap, current status and PR.
- Retain older snapshots under clearly marked historical headings.

**Acceptance**
- Issue #57 and repository docs report the same baseline and next actions.

### A-10 — Validate and open PR

- Validate all local Markdown links and paths.
- Check terminology, dates, SHA references, PR/CI links, status distinctions and duplicate history.
- Confirm no product/runtime files changed.
- Run the repository's documentation validation workflow and any other applicable checks.
- Open a focused PR from the audit branch to `master`; report exact PR head and validation result.
- Do not merge without explicit authorization.

**Acceptance**
- PR contains only documentation changes.
- Exact-head validation succeeds.
- Remaining uncertainties are stated, not hidden.

## 4. Cross-document traceability matrix

| Claim / capability | Canonical implementation evidence | Test / validation evidence | Canonical documentation target |
|---|---|---|---|
| OIDC issuer and core flows | `src/AuthGateway.Issuer/IssuerEndpoints.cs`, `Program.cs` | Issuer tests; PR #63 merge validation | README, roadmap, status, architecture |
| Provider federation and SSRF | `ProviderEndpoints.cs`, `ProviderAdapter.cs` | `ProviderTests.cs`; PR #50 is proposed | Roadmap, status, architecture, security |
| Client credentialing/admin | `AdminEndpoints.cs`, domain entities | `AdminTests.cs` | Roadmap, status, architecture |
| Token/session association | `TokenEntryAssociationHandler.cs`, ADR-006 | PR #63 exact merge validation | Roadmap, status, ADR index, operations |
| BFF runtime and EF adapter | `src/AuthGateway.Bff/*`, `EfBffSessionStore.cs` | BFF tests and PostgreSQL tests; PR #63 validation | README, roadmap, status, architecture, security |
| BFF cleanup | `SessionStore.cs`, EF adapter | PostgreSQL session-store tests | Roadmap, operations |
| Issuer token cleanup | `TokenEntryAssociationCleanupWorker.cs` | Issuer tests and exact merge validation | Roadmap, status, operations |
| Issuer BCL delivery | No completed delivery worker verified | PR #45/#56 are unmerged designs | Roadmap, status, architecture |
| Retention purges | No separate 180/365-day purge jobs verified | No completion evidence | Roadmap, status, operations |
| Other Providers generic contracts | No completed generic multi-category contract verified | PR #42/#44 are open proposals | Planned direction, roadmap |
| SSE | No endpoint required by ADR | ADR-008 accepted; no feature implementation claimed | ADR index, README, architecture |

## 5. Priority and sequencing rationale

P0 establishes the facts and closes technical/branch inventory uncertainty before documentation is rewritten. P1 synchronizes canonical project artifacts using those facts. The README must not be rewritten before the roadmap, and the tracking issue must not be updated before the roadmap/status have a stable baseline.

No product implementation work should be scheduled from a documentation mismatch alone. If the audit identifies a real code defect or missing acceptance criterion, record it as a separate project decision/work item and obtain the required owner direction before implementation.

## 6. Definition of done

The alignment is complete when:
- The authoritative implementation branch/ref and exact SHA are recorded.
- All active roadmap criteria map to code, tests and appropriate validation or are explicitly incomplete.
- Every open PR and live branch is classified; no unverified cleanup is performed.
- README, roadmap, status, memory, architecture, history, ADR index and issue #57 agree.
- Historical evidence is preserved without current-state contamination.
- Percentages are reproducible or omitted.
- The documentation PR passes exact-head validation and is submitted for review.
- Merge is separately authorized by the owner.

## 7. Known constraints at plan creation

- Current live snapshot: 33 remote branches, 23 open PRs.
- PR #91 current-master validation is docs-only; .NET build/tests and Docker build were skipped.
- Product validation evidence is tied to earlier exact merge SHAs #52196594283 and #52335286160.
- BFF package is not published and public API is not frozen.
- Issuer-side durable Back-Channel Logout delivery/outbox is not implemented.
- Separate 180-day refresh-history and 365-day security-audit purge jobs are not implemented.
- Independent security assessment, production deployment drills and consumer adoption are not evidenced.
- No progress percentages are currently supportable.


### Additional A-02 check — batch operations and per-token manager calls

- Inspect all database/network/service calls inside loops, distinguishing in-memory iteration from repeated persistence operations.
- Specifically review the per-token `FindByIdAsync` / `TryRevokeAsync` path in `RevokeAssociatedTokensAsync`, sign-out-everywhere token enumeration, and client-block token enumeration.
- Determine whether OpenIddict provides a supported bulk operation for the required revocation semantics; do not replace manager calls with direct set-based SQL without proving consistency, event, transaction and protocol behavior.
- Record query/round-trip evidence and realistic cardinality limits. If a safe bulk path does not exist, preserve correctness and document the operational bound rather than introducing an unsafe optimization.

**Acceptance:** repeated per-record persistence work is either eliminated through a supported, tested batch operation or explicitly justified and bounded; no unmeasured N+1 risk is silently classified as resolved.
