# Auth-Gateway — Persistent Project Memory

**Last updated:** 2026-12-31  
**Purpose:** Current, branch-aware handoff. The canonical roadmap owns planned work; ADRs and owner-approved policy documents own decisions; project status and audit records own current evidence. Dated legacy notes below are historical snapshots only.

## Repository and technical baseline

- Repository: github.com/marcosbrandi/Auth-Gateway; implementation branch: master.
- Scope boundary: Auth-Gateway only. Do not import Rockpedia, MusicHub or other-project feature scope into this repository without an explicit Auth-Gateway decision.
- Current master documentation head: 25793ff1381c7bad9dd8188593ccb90bf133a77a.
- Canonical implementation/documentation baseline: 933777a1af401d76bc7cb84f0112df279f8f9870.
- Code-bearing full-suite SHA: 61ea5f14af2a70511f75a8a32e5eeb463b6b862e; Validate master run #912 passed 120/120 tests and built the Issuer Docker image.
- Adopted Repo-Governance baseline: v1.5.0, exact SHA 40defd73fb4fbb11e5aa0f53969fd5989dab745b. Do not silently apply later unpublished governance changes.
- Stack: .NET 11, Clean Architecture, Vertical Slices, lightweight CQRS, OpenIddict 7.10.1, OIDC Authorization Code + PKCE, PostgreSQL and EF Core.
- Integrated issuer, generic OIDC Identity Provider adapter, client/provider administration, central accounts/sessions/token associations and scoped refresh/revocation.
- Integrated AuthGateway.Bff runtime and EF Core adapter. Public BFF API is not frozen; packages are unpublished. Future template namespace/project name is AuthGateway.Templates; reusable Blazor components/templates are not implemented.
- SSE is the exclusive approved one-way server-to-browser transport; HTTP remains authoritative. SignalR is rejected and must not be used as fallback. ADR-008 does not require an endpoint without a live-update feature.
- ADR-005 production hosting/deployment remains Proposed. ADR-007 is DEV-only.

## Working rules

- Never commit directly to master; use focused branches and PRs.
- Do not merge/close PRs or delete branches without required authorization. Never delete branches manually; use only the adopted cleanup workflow after exact merge-SHA validation and eligibility checks.
- Open/Draft PRs are proposals, not integrated delivery. PR-head checks are not post-merge validation.
- Keep repository artifacts in English.
- Distinguish Defined, Adopted, Implemented, Executable, Validated and Completed. Test-source presence is not a passing test result.
- Do not claim production readiness, deployment, production migration, package publication or consumer cutover without separate evidence and approval.
- PR #68's N+1/batch-query note remains a proposed cross-ecosystem rule, not an adopted Auth-Gateway-specific requirement.

## Current implementation boundaries and open gaps

- Daily OpenIddict token-entry cleanup: 02:00 UTC, PostgreSQL advisory lock, 90-day token-creation-age cutoff, bounded batches up to 500 orphan associations. It does not implement the separate 180-day refresh-history purge, two-year security/administration audit purge or one-year access-log purge.
- Consumer-side BFF Back-Channel Logout receiver/replay protection is integrated. Issuer-side delivery/fan-out remains incomplete: recoverable sid, protected Logout Token materialization, durable attempts, sender, acknowledgement, retries/dead-letter and complete sign-out-everywhere fan-out.
- A complete issuer/BFF Back-Channel Logout POC with multi-instance and crash-recovery evidence exists on the unmatched `poc/openiddict-dotnet11` branch (workflow #204). It is not integrated into `master`; preserve it as POC evidence and do not count it as completed Phase 5 delivery.
- Central issuer-owned identity linking/unlinking, user sign-in preferences, account recovery and allowlisted profile refresh remain incomplete; tombstone fields/denial are present. This is distinct from integrated consumer-local BFF linking.
- Account suspension/reactivation and full session/grant revocation after suspension or Administrator-role removal remain incomplete. Current status/role checks provide partial enforcement only.
- Provider connect-time DNS/URI protections are integrated. Deterministic mixed-answer/rebinding/localhost callback tests remain proposed in PR #50.
- No production deployment, production migration, independent qualified protocol/security review, package publication or consumer cutover is claimed.

## Current audit and roadmap reconciliation — 2026-12-31

- PR #110 (Phase 5) is open on its source-mapping branch and exact-head docs validation #948 passed. PR #114 (Phase 6) is stacked on #110. PR #115 is open on audit/p7-release-adoption-source-mapping-2026-12-31, stacked on #114; it contains Phase 7 mapping, the memory/decision crosswalk, corrected inventory and Phase B source/test traceability. No merge or branch deletion is requested.
- PR #110 current head 3ff82147ab96cd3a33c912da2f050d9a2959fe20 passed docs-only validation run #948. PR #114 current head 8c57fcc9947b6887e2f7d3d143883e8a9a4e18c4 has no pull_request workflow run/status. PR #115 also has no pull_request workflow run/status for its current head; read its exact head from live PR metadata rather than copying a mutable SHA into this file. A manual source-level relative-Markdown-link scan of the current audit branch checked 52 relative links with zero broken links. This is not official CI and does not replace exact-head documentation workflow validation; repeat it if the Markdown files change. Retarget and run exact-head docs validation after #110 and #114 are integrated; no success is claimed before then.
- Current roadmap inventory: **120 unique criteria — 54 Completed / 11 Partial / 55 Pending**. Phase counts: P0 6/3/0; P1 19/1/1; P2 7/1/7; P3 10/2/3; P4 11/0/4; P5 0/3/15; P6 1/1/13; P7 0/0/12. Percentages remain omitted pending complete criterion-level evidence reconciliation.
- Live branch inventory: **41 refs / 28 open-PR heads / 12 unmatched refs** at master 25793ff1381c7bad9dd8188593ccb90bf133a77a. All 12 unmatched refs are preserved. P0-07 remains Partial until the corrected inventory/docs are integrated into master and exact-master validation passes.
- P0-01 remains Partial because issuer endpoint handlers still combine application validation/authorization and EF persistence, contrary to ADR-004's logical Application boundary.
- P0-08 is Partial: Aspire AppHost defines a Dockerfile-backed issuer and PostgreSQL with a persistent volume, but actual AppHost container execution is not evidenced.
- P1-09 is Partial because issuer Back-Channel Logout delivery/fan-out/retry/acknowledgement is incomplete. P1-18/P7-08a independent qualified protocol/security review remains Pending.
- Accepted-decision criteria added during memory reconciliation: P1-19 (five-minute JWT access-token lifetime, Completed); P2-11a–P2-11e (central identity lifecycle; P2-11b Partial); P3-13a–P3-13c (Account suspension/reactivation and Administrator-role revocation; P3-13a Pending, P3-13b/c Partial); P5-15/P5-16 (one-year access-log retention and validation). P5-03/P5-04 now use the owner-decided two-year security/administration audit retention. The 90-day token-entry, 180-day refresh-history, two-year audit and one-year access-log policies are distinct.
- P1-17 full suite evidence is run #912 on exact code SHA 61ea5f14af2a70511f75a8a32e5eeb463b6b862e; later master commits are documentation-only. Do not represent #912 as a fresh test run on a later docs SHA.
- Decision crosswalk: docs/audits/2026-12-31-project-memory-decision-reconciliation.md.
- Phase B P0–P3 source/test traceability: docs/audits/2026-12-29-current-state-audit.md. P1-09 delivery, P1-11 rate-limit test coverage, P2-08 deterministic DNS callback tests, P3-06 rotation-display tests, P3-07 persisted-verifier tests, P3-11/12 operational gates and P3-13 account lifecycle tests remain explicitly identified as residuals.
- The memory is an index, not a normative source of scope. Accepted ADRs and owner-approved policies govern decisions; roadmap criteria govern delivery; current source and exact-SHA evidence govern implementation status.


---

> Legacy dated memory and handoff snapshots follow. They are retained for historical traceability only; where they differ from the current summary above, canonical ADR/policy documents, current roadmap and project status take precedence.

# Auth-Gateway — Persistent Project Memory

**Last updated:** 2026-12-31  
**Purpose:** Concise, branch-aware engineering handoff. Detailed history belongs in `docs/project-history.md`; current status belongs in `docs/project-status.md`; planned work belongs in `docs/project-roadmap.md`.

## Authoritative repository baseline

- Repository: `github.com/marcosbrandi/Auth-Gateway`.
- Implementation branch: `master`.
- Canonical implementation/documentation baseline: `933777a1af401d76bc7cb84f0112df279f8f9870`; code-bearing SHA `61ea5f14af2a70511f75a8a32e5eeb463b6b862e` passed full product validation #912 (120/120 tests and Docker). Subsequent master commits are documentation/status-only and passed their exact post-merge documentation validations.
- Shared governance adopted: Repo-Governance v1.5.0, exact SHA `40defd73fb4fbb11e5aa0f53969fd5989dab745b`.
- Local adoption evidence: `docs/governance/SHARED-GOVERNANCE.md`, adoption merge `507883e1094d5251f457bf1b6db11d5fa3c5c657`, exact-merge validation #51717012444.
- Governance PR #32 is newer content merged in Repo-Governance master but is not part of the published v1.5.0 baseline adopted here. Do not apply it without a published release and explicit project adoption PR.

## Working rules

- Never commit directly to `master`; use a focused branch and PR.
- Do not merge, close PRs or delete branches without explicit authorization where required.
- Never delete branches manually. Use the adopted cleanup workflow only after successful exact merge-SHA post-merge validation and all eligibility checks.
- A PR-head check is not a substitute for post-merge validation. An open/Draft PR is proposed work, not integrated delivery.
- Keep repository artifacts in English.
- Distinguish Defined, Adopted, Implemented, Executable, Validated and Completed. Test-source presence is not a passing test result.
- For source changes, avoid N+1 queries/requests: prefer batch APIs, collection loading, set-based joins/projections; inspect UI/API calls and Application/Infrastructure/repository/ORM loops. PR #68 proposing this cross-ecosystem rule remains open and is not integrated into Auth-Gateway master.
- Do not change shared workflow standards in this repository; workflow standardization belongs to Repo-Governance.
- Do not claim production readiness, deployment, production migration, package publication or consumer cutover without separate evidence and approval.

## Technical baseline

- .NET 11; Clean Architecture, Vertical Slices and lightweight CQRS.
- OpenIddict 7.10.1; OIDC Authorization Code + PKCE.
- PostgreSQL/EF Core persistence and migrations.
- Integrated issuer, upstream generic OIDC Identity Provider adapter, client/provider administration, central accounts/sessions/token associations and scoped refresh/revocation.
- Integrated `AuthGateway.Bff` runtime and EF Core adapter. Required future template namespace/name is `AuthGateway.Templates`; reusable Blazor components and templates are not implemented.
- BFF public API is not frozen and packages are unpublished.
- SSE is the exclusive approved future one-way server-to-browser transport; HTTP remains authoritative. SignalR is rejected and must not be used as a fallback. ADR-008 does not require an endpoint where no feature needs one.
- ADR-005 remains Proposed for production hosting/deployment. ADR-007 is DEV-only.

## Important implementation boundaries

- Daily OpenIddict token-entry cleanup: default 02:00 UTC, PostgreSQL advisory lock, 90-day token-creation-age cutoff, max 500 orphan associations per invocation. This is not the separate 180-day refresh-history purge or two-year security/administration audit purge; both remain unimplemented. Access logs have a separate one-year retention requirement and are not handled by this worker.

# Auth-Gateway — Persistent Project Memory

**Last updated:** 2026-12-31  
**Purpose:** Concise, branch-aware engineering handoff. Detailed history belongs in `docs/project-history.md`; current status belongs in `docs/project-status.md`; planned work belongs in `docs/project-roadmap.md`.

## Authoritative repository baseline

- Repository: `github.com/marcosbrandi/Auth-Gateway`.
- Implementation branch: `master`.
- Canonical implementation/documentation baseline: `933777a1af401d76bc7cb84f0112df279f8f9870`; code-bearing SHA `61ea5f14af2a70511f75a8a32e5eeb463b6b862e` passed full product validation #912 (120/120 tests and Docker). Subsequent master commits are documentation/status-only and passed their exact post-merge documentation validations.
- Shared governance adopted: Repo-Governance v1.5.0, exact SHA `40defd73fb4fbb11e5aa0f53969fd5989dab745b`.
- Local adoption evidence: `docs/governance/SHARED-GOVERNANCE.md`, adoption merge `507883e1094d5251f457bf1b6db11d5fa3c5c657`, exact-merge validation #51717012444.
- Governance PR #32 is newer content merged in Repo-Governance master but is not part of the published v1.5.0 baseline adopted here. Do not apply it without a published release and explicit project adoption PR.

## Working rules

- Never commit directly to `master`; use a focused branch and PR.
- Do not merge, close PRs or delete branches without explicit authorization where required.
- Never delete branches manually. Use the adopted cleanup workflow only after successful exact merge-SHA post-merge validation and all eligibility checks.
- A PR-head check is not a substitute for post-merge validation. An open/Draft PR is proposed work, not integrated delivery.
- Keep repository artifacts in English.
- Distinguish Defined, Adopted, Implemented, Executable, Validated and Completed. Test-source presence is not a passing test result.
- For source changes, avoid N+1 queries/requests: prefer batch APIs, collection loading, set-based joins/projections; inspect UI/API calls and Application/Infrastructure/repository/ORM loops. PR #68 proposing this cross-ecosystem rule remains open and is not integrated into Auth-Gateway master.
- Do not change shared workflow standards in this repository; workflow standardization belongs to Repo-Governance.
- Do not claim production readiness, deployment, production migration, package publication or consumer cutover without separate evidence and approval.

## Technical baseline

- .NET 11; Clean Architecture, Vertical Slices and lightweight CQRS.
- OpenIddict 7.10.1; OIDC Authorization Code + PKCE.
- PostgreSQL/EF Core persistence and migrations.
- Integrated issuer, upstream generic OIDC Identity Provider adapter, client/provider administration, central accounts/sessions/token associations and scoped refresh/revocation.
- Integrated `AuthGateway.Bff` runtime and EF Core adapter. Required future template namespace/name is `AuthGateway.Templates`; reusable Blazor components and templates are not implemented.
- BFF public API is not frozen and packages are unpublished.
- SSE is the exclusive approved future one-way server-to-browser transport; HTTP remains authoritative. SignalR is rejected and must not be used as a fallback. ADR-008 does not require an endpoint where no feature needs one.
- ADR-005 remains Proposed for production hosting/deployment. ADR-007 is DEV-only.

## Important implementation boundaries

- Daily OpenIddict token-entry cleanup: default 02:00 UTC, PostgreSQL advisory lock, 90-day token-creation-age cutoff, max 500 orphan associations per invocation. This is not the separate 180-day refresh-history purge or two-year security/administration audit purge; both remain unimplemented. Access logs have a separate one-year retention requirement and are not handled by this worker.
- Provider connect-time DNS/URI protections are integrated. Deterministic mixed-answer/rebinding/localhost regression tests remain proposed in PR #50.

- Full solution validation passed on code-bearing SHA `61ea5f14af2a70511f75a8a32e5eeb463b6b862e` in run #912 (120/120 tests and Issuer Docker build). Subsequent master commits through `c0741cba0ba3d4180a8f35db19d2124607a21bc9` changed documentation only. This is not independent protocol/security review or production readiness.

## Current audit/alignment work

- Current master documentation head: `25793ff1381c7bad9dd8188593ccb90bf133a77a`; canonical implementation/documentation baseline: `933777a1af401d76bc7cb84f0112df279f8f9870`; code-bearing full-suite SHA: `61ea5f14af2a70511f75a8a32e5eeb463b6b862e` (run #912).
- The 120-criterion inventory remains provisional: **54 Completed / 11 Partial / 55 Pending**; no percentages until criterion-level evidence review is complete. Current phase counts: Phase 0 6/3/0; Phase 1 19/1/1; Phase 2 7/1/7; Phase 3 10/2/3; Phase 4 11/0/4; Phase 5 0/3/15; Phase 6 1/1/13; Phase 7 0/0/12.
- PR #108 integrated the Phase 4 BFF source map at `c0741cba0ba3d4180a8f35db19d2124607a21bc9`; exact docs validation #943 passed. PR #110 contains the Phase 5 evidence map, is open on branch `audit/p5-resilience-ops-source-mapping-2026-12-31`, and has been rebased onto master `25793ff1381c7bad9dd8188593ccb90bf133a77a`; exact-head documentation validation [#948](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/53006689147) passed. It has not been merged.
- PR #111 refreshed the branch inventory to 36/24/11 at master `c0741cba0ba3d4180a8f35db19d2124607a21bc9`; exact post-merge documentation validation #946 passed. The current live inventory has since been refreshed again to 41/28/12 at master `25793ff1381c7bad9dd8188593ccb90bf133a77a`; the correction is recorded in PR #115 and Issue #57, but P0-07 remains Partial until integration and exact-master validation.
- # Auth-Gateway — Persistent Project Memory

**Last updated:** 2026-12-31  
**Purpose:** Concise, branch-aware engineering handoff. Detailed history belongs in `docs/project-history.md`; current status belongs in `docs/project-status.md`; planned work belongs in `docs/project-roadmap.md`.

## Authoritative repository baseline

- Repository: `github.com/marcosbrandi/Auth-Gateway`.
- Implementation branch: `master`.
- Canonical implementation/documentation baseline: `933777a1af401d76bc7cb84f0112df279f8f9870`; code-bearing SHA `61ea5f14af2a70511f75a8a32e5eeb463b6b862e` passed full product validation #912 (120/120 tests and Docker). Subsequent master commits are documentation/status-only and passed their exact post-merge documentation validations.
- Shared governance adopted: Repo-Governance v1.5.0, exact SHA `40defd73fb4fbb11e5aa0f53969fd5989dab745b`.
- Local adoption evidence: `docs/governance/SHARED-GOVERNANCE.md`, adoption merge `507883e1094d5251f457bf1b6db11d5fa3c5c657`, exact-merge validation #51717012444.
- Governance PR #32 is newer content merged in Repo-Governance master but is not part of the published v1.5.0 baseline adopted here. Do not apply it without a published release and explicit project adoption PR.

## Working rules

- Never commit directly to `master`; use a focused branch and PR.
- Do not merge, close PRs or delete branches without explicit authorization where required.
- Never delete branches manually. Use the adopted cleanup workflow only after successful exact merge-SHA post-merge validation and all eligibility checks.
- A PR-head check is not a substitute for post-merge validation. An open/Draft PR is proposed work, not integrated delivery.
- Keep repository artifacts in English.
- Distinguish Defined, Adopted, Implemented, Executable, Validated and Completed. Test-source presence is not a passing test result.
- For source changes, avoid N+1 queries/requests: prefer batch APIs, collection loading, set-based joins/projections; inspect UI/API calls and Application/Infrastructure/repository/ORM loops. PR #68 proposing this cross-ecosystem rule remains open and is not integrated into Auth-Gateway master.
- Do not change shared workflow standards in this repository; workflow standardization belongs to Repo-Governance.
- Do not claim production readiness, deployment, production migration, package publication or consumer cutover without separate evidence and approval.

## Technical baseline

- .NET 11; Clean Architecture, Vertical Slices and lightweight CQRS.
- OpenIddict 7.10.1; OIDC Authorization Code + PKCE.
- PostgreSQL/EF Core persistence and migrations.
- Integrated issuer, upstream generic OIDC Identity Provider adapter, client/provider administration, central accounts/sessions/token associations and scoped refresh/revocation.
- Integrated `AuthGateway.Bff` runtime and EF Core adapter. Required future template namespace/name is `AuthGateway.Templates`; reusable Blazor components and templates are not implemented.
- BFF public API is not frozen and packages are unpublished.
- SSE is the exclusive approved future one-way server-to-browser transport; HTTP remains authoritative. SignalR is rejected and must not be used as a fallback. ADR-008 does not require an endpoint where no feature needs one.
- ADR-005 remains Proposed for production hosting/deployment. ADR-007 is DEV-only.

## Important implementation boundaries

- Daily OpenIddict token-entry cleanup: default 02:00 UTC, PostgreSQL advisory lock, 90-day token-creation-age cutoff, max 500 orphan associations per invocation. This is not the separate 180-day refresh-history purge or two-year security/administration audit purge; both remain unimplemented. Access logs have a separate one-year retention requirement and are not handled by this worker.
- Provider connect-time DNS/URI protections are integrated. Deterministic mixed-answer/rebinding/localhost regression tests remain proposed in PR #50.
# Auth-Gateway — Persistent Project Memory

**Last updated:** 2026-12-31  
**Purpose:** Concise, branch-aware engineering handoff. Detailed history belongs in `docs/project-history.md`; current status belongs in `docs/project-status.md`; planned work belongs in `docs/project-roadmap.md`.

## Authoritative repository baseline

- Repository: `github.com/marcosbrandi/Auth-Gateway`.
- Implementation branch: `master`.
- Canonical implementation/documentation baseline: `933777a1af401d76bc7cb84f0112df279f8f9870`; code-bearing SHA `61ea5f14af2a70511f75a8a32e5eeb463b6b862e` passed full product validation #912 (120/120 tests and Docker). Subsequent master commits are documentation/status-only and passed their exact post-merge documentation validations.
- Shared governance adopted: Repo-Governance v1.5.0, exact SHA `40defd73fb4fbb11e5aa0f53969fd5989dab745b`.
- Local adoption evidence: `docs/governance/SHARED-GOVERNANCE.md`, adoption merge `507883e1094d5251f457bf1b6db11d5fa3c5c657`, exact-merge validation #51717012444.
- Governance PR #32 is newer content merged in Repo-Governance master but is not part of the published v1.5.0 baseline adopted here. Do not apply it without a published release and explicit project adoption PR.

## Working rules

- Never commit directly to `master`; use a focused branch and PR.
- Do not merge, close PRs or delete branches without explicit authorization where required.
- Never delete branches manually. Use the adopted cleanup workflow only after successful exact merge-SHA post-merge validation and all eligibility checks.
- A PR-head check is not a substitute for post-merge validation. An open/Draft PR is proposed work, not integrated delivery.
- Keep repository artifacts in English.
- Distinguish Defined, Adopted, Implemented, Executable, Validated and Completed. Test-source presence is not a passing test result.
- For source changes, avoid N+1 queries/requests: prefer batch APIs, collection loading, set-based joins/projections; inspect UI/API calls and Application/Infrastructure/repository/ORM loops. PR #68 proposing this cross-ecosystem rule remains open and is not integrated into Auth-Gateway master.
- Do not change shared workflow standards in this repository; workflow standardization belongs to Repo-Governance.
- Do not claim production readiness, deployment, production migration, package publication or consumer cutover without separate evidence and approval.

## Technical baseline

- .NET 11; Clean Architecture, Vertical Slices and lightweight CQRS.
- OpenIddict 7.10.1; OIDC Authorization Code + PKCE.
- PostgreSQL/EF Core persistence and migrations.
- Integrated issuer, upstream generic OIDC Identity Provider adapter, client/provider administration, central accounts/sessions/token associations and scoped refresh/revocation.
- Integrated `AuthGateway.Bff` runtime and EF Core adapter. Required future template namespace/name is `AuthGateway.Templates`; reusable Blazor components and templates are not implemented.
- BFF public API is not frozen and packages are unpublished.
- SSE is the exclusive approved future one-way server-to-browser transport; HTTP remains authoritative. SignalR is rejected and must not be used as a fallback. ADR-008 does not require an endpoint where no feature needs one.
- ADR-005 remains Proposed for production hosting/deployment. ADR-007 is DEV-only.

## Important implementation boundaries

- Daily OpenIddict token-entry cleanup: default 02:00 UTC, PostgreSQL advisory lock, 90-day token-creation-age cutoff, max 500 orphan associations per invocation. This is not the separate 180-day refresh-history purge or two-year security/administration audit purge; both remain unimplemented. Access logs have a separate one-year retention requirement and are not handled by this worker.
- Provider connect-time DNS/URI protections are integrated. Deterministic mixed-answer/rebinding/localhost regression tests remain proposed in PR #50.

- Full solution validation passed on code-bearing SHA `61ea5f14af2a70511f75a8a32e5eeb463b6b862e` in run #912 (120/120 tests and Issuer Docker build). Subsequent master commits through `c0741cba0ba3d4180a8f35db19d2124607a21bc9` changed documentation only. This is not independent protocol/security review or production readiness.

## Current audit/alignment work

- Current master documentation head: `25793ff1381c7bad9dd8188593ccb90bf133a77a`; canonical implementation/documentation baseline: `933777a1af401d76bc7cb84f0112df279f8f9870`; code-bearing full-suite SHA: `61ea5f14af2a70511f75a8a32e5eeb463b6b862e` (run #912).
- The 120-criterion inventory remains provisional: **54 Completed / 11 Partial / 55 Pending**; no percentages until criterion-level evidence review is complete. Current phase counts: Phase 0 6/3/0; Phase 1 19/1/1; Phase 2 7/1/7; Phase 3 10/2/3; Phase 4 11/0/4; Phase 5 0/3/15; Phase 6 1/1/13; Phase 7 0/0/12.
- PR #108 integrated the Phase 4 BFF source map at `c0741cba0ba3d4180a8f35db19d2124607a21bc9`; exact docs validation #943 passed. PR #110 contains the Phase 5 evidence map, is open on branch `audit/p5-resilience-ops-source-mapping-2026-12-31`, and has been rebased onto master `25793ff1381c7bad9dd8188593ccb90bf133a77a`; exact-head documentation validation [#948](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/53006689147) passed. It has not been merged.
- PR #111 refreshed the branch inventory to 36/24/11 at master `c0741cba0ba3d4180a8f35db19d2124607a21bc9`; exact post-merge documentation validation #946 passed. The current live inventory has since been refreshed again to 41/28/12 at master `25793ff1381c7bad9dd8188593ccb90bf133a77a`; the correction is recorded in PR #115 and Issue #57, but P0-07 remains Partial until integration and exact-master validation.
-  on branch `audit/p7-release-adoption-source-mapping-2026-12-31`, stacked on PR #114 and PR #110; exact-head validation is pending retargeting to master.
# Auth-Gateway — Persistent Project Memory

**Last updated:** 2026-12-31  
**Purpose:** Concise, branch-aware engineering handoff. Detailed history belongs in `docs/project-history.md`; current status belongs in `docs/project-status.md`; planned work belongs in `docs/project-roadmap.md`.

## Authoritative repository baseline

- Repository: `github.com/marcosbrandi/Auth-Gateway`.
- Implementation branch: `master`.
- Canonical implementation/documentation baseline: `933777a1af401d76bc7cb84f0112df279f8f9870`; code-bearing SHA `61ea5f14af2a70511f75a8a32e5eeb463b6b862e` passed full product validation #912 (120/120 tests and Docker). Subsequent master commits are documentation/status-only and passed their exact post-merge documentation validations.
- Shared governance adopted: Repo-Governance v1.5.0, exact SHA `40defd73fb4fbb11e5aa0f53969fd5989dab745b`.
- Local adoption evidence: `docs/governance/SHARED-GOVERNANCE.md`, adoption merge `507883e1094d5251f457bf1b6db11d5fa3c5c657`, exact-merge validation #51717012444.
- Governance PR #32 is newer content merged in Repo-Governance master but is not part of the published v1.5.0 baseline adopted here. Do not apply it without a published release and explicit project adoption PR.

## Working rules

- Never commit directly to `master`; use a focused branch and PR.
- Do not merge, close PRs or delete branches without explicit authorization where required.
- Never delete branches manually. Use the adopted cleanup workflow only after successful exact merge-SHA post-merge validation and all eligibility checks.
- A PR-head check is not a substitute for post-merge validation. An open/Draft PR is proposed work, not integrated delivery.
- Keep repository artifacts in English.
- Distinguish Defined, Adopted, Implemented, Executable, Validated and Completed. Test-source presence is not a passing test result.
- For source changes, avoid N+1 queries/requests: prefer batch APIs, collection loading, set-based joins/projections; inspect UI/API calls and Application/Infrastructure/repository/ORM loops. PR #68 proposing this cross-ecosystem rule remains open and is not integrated into Auth-Gateway master.
- Do not change shared workflow standards in this repository; workflow standardization belongs to Repo-Governance.
- Do not claim production readiness, deployment, production migration, package publication or consumer cutover without separate evidence and approval.

## Technical baseline

- .NET 11; Clean Architecture, Vertical Slices and lightweight CQRS.
- OpenIddict 7.10.1; OIDC Authorization Code + PKCE.
- PostgreSQL/EF Core persistence and migrations.
- Integrated issuer, upstream generic OIDC Identity Provider adapter, client/provider administration, central accounts/sessions/token associations and scoped refresh/revocation.
- Integrated `AuthGateway.Bff` runtime and EF Core adapter. Required future template namespace/name is `AuthGateway.Templates`; reusable Blazor components and templates are not implemented.
- BFF public API is not frozen and packages are unpublished.
- SSE is the exclusive approved future one-way server-to-browser transport; HTTP remains authoritative. SignalR is rejected and must not be used as a fallback. ADR-008 does not require an endpoint where no feature needs one.
- ADR-005 remains Proposed for production hosting/deployment. ADR-007 is DEV-only.

## Important implementation boundaries

- Daily OpenIddict token-entry cleanup: default 02:00 UTC, PostgreSQL advisory lock, 90-day token-creation-age cutoff, max 500 orphan associations per invocation. This is not the separate 180-day refresh-history purge or two-year security/administration audit purge; both remain unimplemented. Access logs have a separate one-year retention requirement and are not handled by this worker.
- Provider connect-time DNS/URI protections are integrated. Deterministic mixed-answer/rebinding/localhost regression tests remain proposed in PR #50.
# Auth-Gateway — Persistent Project Memory

**Last updated:** 2026-12-31  
**Purpose:** Concise, branch-aware engineering handoff. Detailed history belongs in `docs/project-history.md`; current status belongs in `docs/project-status.md`; planned work belongs in `docs/project-roadmap.md`.

## Authoritative repository baseline

- Repository: `github.com/marcosbrandi/Auth-Gateway`.
- Implementation branch: `master`.
- Canonical implementation/documentation baseline: `933777a1af401d76bc7cb84f0112df279f8f9870`; code-bearing SHA `61ea5f14af2a70511f75a8a32e5eeb463b6b862e` passed full product validation #912 (120/120 tests and Docker). Subsequent master commits are documentation/status-only and passed their exact post-merge documentation validations.
- Shared governance adopted: Repo-Governance v1.5.0, exact SHA `40defd73fb4fbb11e5aa0f53969fd5989dab745b`.
- Local adoption evidence: `docs/governance/SHARED-GOVERNANCE.md`, adoption merge `507883e1094d5251f457bf1b6db11d5fa3c5c657`, exact-merge validation #51717012444.
- Governance PR #32 is newer content merged in Repo-Governance master but is not part of the published v1.5.0 baseline adopted here. Do not apply it without a published release and explicit project adoption PR.

## Working rules

- Never commit directly to `master`; use a focused branch and PR.
- Do not merge, close PRs or delete branches without explicit authorization where required.
- Never delete branches manually. Use the adopted cleanup workflow only after successful exact merge-SHA post-merge validation and all eligibility checks.
- A PR-head check is not a substitute for post-merge validation. An open/Draft PR is proposed work, not integrated delivery.
- Keep repository artifacts in English.
- Distinguish Defined, Adopted, Implemented, Executable, Validated and Completed. Test-source presence is not a passing test result.
- For source changes, avoid N+1 queries/requests: prefer batch APIs, collection loading, set-based joins/projections; inspect UI/API calls and Application/Infrastructure/repository/ORM loops. PR #68 proposing this cross-ecosystem rule remains open and is not integrated into Auth-Gateway master.
- Do not change shared workflow standards in this repository; workflow standardization belongs to Repo-Governance.
- Do not claim production readiness, deployment, production migration, package publication or consumer cutover without separate evidence and approval.

## Technical baseline

- .NET 11; Clean Architecture, Vertical Slices and lightweight CQRS.
- OpenIddict 7.10.1; OIDC Authorization Code + PKCE.
- PostgreSQL/EF Core persistence and migrations.
- Integrated issuer, upstream generic OIDC Identity Provider adapter, client/provider administration, central accounts/sessions/token associations and scoped refresh/revocation.
- Integrated `AuthGateway.Bff` runtime and EF Core adapter. Required future template namespace/name is `AuthGateway.Templates`; reusable Blazor components and templates are not implemented.
- BFF public API is not frozen and packages are unpublished.
- SSE is the exclusive approved future one-way server-to-browser transport; HTTP remains authoritative. SignalR is rejected and must not be used as a fallback. ADR-008 does not require an endpoint where no feature needs one.
- ADR-005 remains Proposed for production hosting/deployment. ADR-007 is DEV-only.

## Important implementation boundaries

- Daily OpenIddict token-entry cleanup: default 02:00 UTC, PostgreSQL advisory lock, 90-day token-creation-age cutoff, max 500 orphan associations per invocation. This is not the separate 180-day refresh-history purge or two-year security/administration audit purge; both remain unimplemented. Access logs have a separate one-year retention requirement and are not handled by this worker.
- Provider connect-time DNS/URI protections are integrated. Deterministic mixed-answer/rebinding/localhost regression tests remain proposed in PR #50.

- Full solution validation passed on code-bearing SHA `61ea5f14af2a70511f75a8a32e5eeb463b6b862e` in run #912 (120/120 tests and Issuer Docker build). Subsequent master commits through `c0741cba0ba3d4180a8f35db19d2124607a21bc9` changed documentation only. This is not independent protocol/security review or production readiness.

## Current audit/alignment work

- Current master documentation head: `25793ff1381c7bad9dd8188593ccb90bf133a77a`; canonical implementation/documentation baseline: `933777a1af401d76bc7cb84f0112df279f8f9870`; code-bearing full-suite SHA: `61ea5f14af2a70511f75a8a32e5eeb463b6b862e` (run #912).
- The 120-criterion inventory remains provisional: **54 Completed / 11 Partial / 55 Pending**; no percentages until criterion-level evidence review is complete. Current phase counts: Phase 0 6/3/0; Phase 1 19/1/1; Phase 2 7/1/7; Phase 3 10/2/3; Phase 4 11/0/4; Phase 5 0/3/15; Phase 6 1/1/13; Phase 7 0/0/12.
- PR #108 integrated the Phase 4 BFF source map at `c0741cba0ba3d4180a8f35db19d2124607a21bc9`; exact docs validation #943 passed. PR #110 contains the Phase 5 evidence map, is open on branch `audit/p5-resilience-ops-source-mapping-2026-12-31`, and has been rebased onto master `25793ff1381c7bad9dd8188593ccb90bf133a77a`; exact-head documentation validation [#948](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/53006689147) passed. It has not been merged.
- PR #111 refreshed the branch inventory to 36/24/11 at master `c0741cba0ba3d4180a8f35db19d2124607a21bc9`; exact post-merge documentation validation #946 passed. The current live inventory has since been refreshed again to 41/28/12 at master `25793ff1381c7bad9dd8188593ccb90bf133a77a`; the correction is recorded in PR #115 and Issue #57, but P0-07 remains Partial until integration and exact-master validation.
- PR #115 contains Phase 7 source mapping, the 41/28/12 inventory and the project-memory/decision reconciliation on branch `audit/p7-release-adoption-source-mapping-2026-12-31`, stacked on PR #114 and PR #110; exact-head validation is pending retargeting to master.
 # Auth-Gateway — Persistent Project Memory

**Last updated:** 2026-12-31  
**Purpose:** Concise, branch-aware engineering handoff. Detailed history belongs in `docs/project-history.md`; current status belongs in `docs/project-status.md`; planned work belongs in `docs/project-roadmap.md`.

## Authoritative repository baseline

- Repository: `github.com/marcosbrandi/Auth-Gateway`.
- Implementation branch: `master`.
- Canonical implementation/documentation baseline: `933777a1af401d76bc7cb84f0112df279f8f9870`; code-bearing SHA `61ea5f14af2a70511f75a8a32e5eeb463b6b862e` passed full product validation #912 (120/120 tests and Docker). Subsequent master commits are documentation/status-only and passed their exact post-merge documentation validations.
- Shared governance adopted: Repo-Governance v1.5.0, exact SHA `40defd73fb4fbb11e5aa0f53969fd5989dab745b`.
- Local adoption evidence: `docs/governance/SHARED-GOVERNANCE.md`, adoption merge `507883e1094d5251f457bf1b6db11d5fa3c5c657`, exact-merge validation #51717012444.
- Governance PR #32 is newer content merged in Repo-Governance master but is not part of the published v1.5.0 baseline adopted here. Do not apply it without a published release and explicit project adoption PR.

## Working rules

- Never commit directly to `master`; use a focused branch and PR.
- Do not merge, close PRs or delete branches without explicit authorization where required.
- Never delete branches manually. Use the adopted cleanup workflow only after successful exact merge-SHA post-merge validation and all eligibility checks.
- A PR-head check is not a substitute for post-merge validation. An open/Draft PR is proposed work, not integrated delivery.
- Keep repository artifacts in English.
- Distinguish Defined, Adopted, Implemented, Executable, Validated and Completed. Test-source presence is not a passing test result.
- For source changes, avoid N+1 queries/requests: prefer batch APIs, collection loading, set-based joins/projections; inspect UI/API calls and Application/Infrastructure/repository/ORM loops. PR #68 proposing this cross-ecosystem rule remains open and is not integrated into Auth-Gateway master.
- Do not change shared workflow standards in this repository; workflow standardization belongs to Repo-Governance.
- Do not claim production readiness, deployment, production migration, package publication or consumer cutover without separate evidence and approval.

## Technical baseline

- .NET 11; Clean Architecture, Vertical Slices and lightweight CQRS.
- OpenIddict 7.10.1; OIDC Authorization Code + PKCE.
- PostgreSQL/EF Core persistence and migrations.
- Integrated issuer, upstream generic OIDC Identity Provider adapter, client/provider administration, central accounts/sessions/token associations and scoped refresh/revocation.
- Integrated `AuthGateway.Bff` runtime and EF Core adapter. Required future template namespace/name is `AuthGateway.Templates`; reusable Blazor components and templates are not implemented.
- BFF public API is not frozen and packages are unpublished.
- SSE is the exclusive approved future one-way server-to-browser transport; HTTP remains authoritative. SignalR is rejected and must not be used as a fallback. ADR-008 does not require an endpoint where no feature needs one.
- ADR-005 remains Proposed for production hosting/deployment. ADR-007 is DEV-only.

## Important implementation boundaries

- Daily OpenIddict token-entry cleanup: default 02:00 UTC, PostgreSQL advisory lock, 90-day token-creation-age cutoff, max 500 orphan associations per invocation. This is not the separate 180-day refresh-history purge or two-year security/administration audit purge; both remain unimplemented. Access logs have a separate one-year retention requirement and are not handled by this worker.
- Provider connect-time DNS/URI protections are integrated. Deterministic mixed-answer/rebinding/localhost regression tests remain proposed in PR #50.
- Consumer-side BFF Back-Channel Logout receiver/replay protection is integrated. Issuer-side delivery remains incomplete: recoverable `sid`, protected Logout Token materialization, durable attempt writer, sender, acknowledgement, retries/dead-letter and complete sign-out-everywhere fan-out remain open.
- Full solution validation passed on code-bearing SHA `61ea5f14af2a70511f75a8a32e5eeb463b6b862e` in run #912 (120/120 tests and Issuer Docker build). Subsequent master commits through `c0741cba0ba3d4180a8f35db19d2124607a21bc9` changed documentation only. This is not independent protocol/security review or production readiness.

## Current audit/alignment work

- Current master documentation head: `25793ff1381c7bad9dd8188593ccb90bf133a77a`; canonical implementation/documentation baseline: `933777a1af401d76bc7cb84f0112df279f8f9870`; code-bearing full-suite SHA: `61ea5f14af2a70511f75a8a32e5eeb463b6b862e` (run #912).
- The 116-criterion inventory remains provisional: **53 Completed / 9 Partial / 54 Pending**; no percentages until criterion-level evidence review is complete. Current phase counts: Phase 0 6/3/0; Phase 1 18/1/1; Phase 2 7/1/7; Phase 3 10/0/2; Phase 4 11/0/4; Phase 5 0/3/15; Phase 6 1/1/13; Phase 7 0/0/12.
- PR #108 integrated the Phase 4 BFF source map at `c0741cba0ba3d4180a8f35db19d2124607a21bc9`; exact docs validation #943 passed. PR #110 contains the Phase 5 evidence map, is open on branch `audit/p5-resilience-ops-source-mapping-2026-12-31`, and has been rebased onto master `25793ff1381c7bad9dd8188593ccb90bf133a77a`; exact-head documentation validation [#948](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/53006689147) passed. It has not been merged.
- PR #111 refreshed the branch inventory to 36/24/11 at master `c0741cba0ba3d4180a8f35db19d2124607a21bc9`; exact post-merge documentation validation #946 passed. The current live inventory has since been refreshed again to 41/28/12 at master `25793ff1381c7bad9dd8188593ccb90bf133a77a`; the correction is recorded in PR #115 and Issue #57, but P0-07 remains Partial until integration and exact-master validation.
- PR #115 contains Phase 7 source mapping plus corrected 41/28/12 inventory on branch `audit/p7-release-adoption-source-mapping-2026-12-31`, stacked on PR #114 and PR #110; exact-head validation is pending retargeting to master. 
- PR #109 was closed as a duplicate of #108; its source branch remains preserved. No branch was manually deleted.
- Phase 6 source mapping is in stacked PR #113 on branch `audit/p6-other-providers-source-mapping-2026-12-31-v2`, based on PR #110; generic Other Providers categories, contracts, credentials, delegated-token custody and consumer grants are not integrated. Draft PRs #42/#44 remain proposals.
- `docs/architecture/overview.md` was synchronized in the Phase 6 audit branch to P0-01, P1-17 and P3-06/P3-07 evidence. Older dated handoff entries below are historical snapshots, not current status.
- A fresh live inventory at master `25793ff1381c7bad9dd8188593ccb90bf133a77a` returned 41 refs / 28 open PR heads / 12 unmatched refs. All 12 unmatched refs were compared against that exact master SHA and preserved; `master` and `poc/openiddict-dotnet11` are the only protected refs reported. Issue #57 and the branch-inventory document carry the latest 41/28/12 snapshot in PR #115; P0-07 remains Partial until that documentation is integrated and exact-master validation passes. Preserve all refs; use only the adopted automated cleanup process.

## Canonical documents

- `README.md` — concise project overview.
- `docs/project-roadmap.md` — active criteria, phase states and next queue.
- `docs/project-status.md` — replaceable current implementation/validation snapshot.
- `docs/project-history.md` — significant completed milestones and one-off evidence.
- `docs/decisions/README.md` — ADR index; two ADR-006 records remain distinct and unrenumbered pending owner decision.
- `docs/architecture/overview.md` — integrated architecture versus planned capabilities.
- `docs/audits/2026-12-29-current-state-audit.md` — consolidated audit and evidence limits.
# Auth-Gateway — Persistent Project Memory

**Last updated:** 2026-12-31  
**Purpose:** Concise, branch-aware engineering handoff. Detailed history belongs in `docs/project-history.md`; current status belongs in `docs/project-status.md`; planned work belongs in `docs/project-roadmap.md`.

## Authoritative repository baseline

- Repository: `github.com/marcosbrandi/Auth-Gateway`.
- Implementation branch: `master`.
- Canonical implementation/documentation baseline: `933777a1af401d76bc7cb84f0112df279f8f9870`; code-bearing SHA `61ea5f14af2a70511f75a8a32e5eeb463b6b862e` passed full product validation #912 (120/120 tests and Docker). Subsequent master commits are documentation/status-only and passed their exact post-merge documentation validations.
- Shared governance adopted: Repo-Governance v1.5.0, exact SHA `40defd73fb4fbb11e5aa0f53969fd5989dab745b`.
- Local adoption evidence: `docs/governance/SHARED-GOVERNANCE.md`, adoption merge `507883e1094d5251f457bf1b6db11d5fa3c5c657`, exact-merge validation #51717012444.
- Governance PR #32 is newer content merged in Repo-Governance master but is not part of the published v1.5.0 baseline adopted here. Do not apply it without a published release and explicit project adoption PR.

## Working rules

- Never commit directly to `master`; use a focused branch and PR.
- Do not merge, close PRs or delete branches without explicit authorization where required.
- Never delete branches manually. Use the adopted cleanup workflow only after successful exact merge-SHA post-merge validation and all eligibility checks.
- A PR-head check is not a substitute for post-merge validation. An open/Draft PR is proposed work, not integrated delivery.
- Keep repository artifacts in English.
- Distinguish Defined, Adopted, Implemented, Executable, Validated and Completed. Test-source presence is not a passing test result.
- For source changes, avoid N+1 queries/requests: prefer batch APIs, collection loading, set-based joins/projections; inspect UI/API calls and Application/Infrastructure/repository/ORM loops. PR #68 proposing this cross-ecosystem rule remains open and is not integrated into Auth-Gateway master.
- Do not change shared workflow standards in this repository; workflow standardization belongs to Repo-Governance.
- Do not claim production readiness, deployment, production migration, package publication or consumer cutover without separate evidence and approval.

## Technical baseline

- .NET 11; Clean Architecture, Vertical Slices and lightweight CQRS.
- OpenIddict 7.10.1; OIDC Authorization Code + PKCE.
- PostgreSQL/EF Core persistence and migrations.
- Integrated issuer, upstream generic OIDC Identity Provider adapter, client/provider administration, central accounts/sessions/token associations and scoped refresh/revocation.
- Integrated `AuthGateway.Bff` runtime and EF Core adapter. Required future template namespace/name is `AuthGateway.Templates`; reusable Blazor components and templates are not implemented.
- BFF public API is not frozen and packages are unpublished.
- SSE is the exclusive approved future one-way server-to-browser transport; HTTP remains authoritative. SignalR is rejected and must not be used as a fallback. ADR-008 does not require an endpoint where no feature needs one.
- ADR-005 remains Proposed for production hosting/deployment. ADR-007 is DEV-only.

## Important implementation boundaries

- Daily OpenIddict token-entry cleanup: default 02:00 UTC, PostgreSQL advisory lock, 90-day token-creation-age cutoff, max 500 orphan associations per invocation. This is not the separate 180-day refresh-history purge or two-year security/administration audit purge; both remain unimplemented. Access logs have a separate one-year retention requirement and are not handled by this worker.
- Provider connect-time DNS/URI protections are integrated. Deterministic mixed-answer/rebinding/localhost regression tests remain proposed in PR #50.
- Consumer-side BFF Back-Channel Logout receiver/replay protection is integrated. Issuer-side delivery remains incomplete: recoverable `sid`, protected Logout Token materialization, durable attempt writer, sender, acknowledgement, retries/dead-letter and complete sign-out-everywhere fan-out remain open.
- Full solution validation passed on code-bearing SHA `61ea5f14af2a70511f75a8a32e5eeb463b6b862e` in run #912 (120/120 tests and Issuer Docker build). Subsequent master commits through `c0741cba0ba3d4180a8f35db19d2124607a21bc9` changed documentation only. This is not independent protocol/security review or production readiness.

## Current audit/alignment work

- Current master documentation head: `25793ff1381c7bad9dd8188593ccb90bf133a77a`; canonical implementation/documentation baseline: `933777a1af401d76bc7cb84f0112df279f8f9870`; code-bearing full-suite SHA: `61ea5f14af2a70511f75a8a32e5eeb463b6b862e` (run #912).
- The 116-criterion inventory remains provisional: **53 Completed / 9 Partial / 54 Pending**; no percentages until criterion-level evidence review is complete. Current phase counts: Phase 0 6/3/0; Phase 1 18/1/1; Phase 2 7/1/7; Phase 3 10/0/2; Phase 4 11/0/4; Phase 5 0/3/15; Phase 6 1/1/13; Phase 7 0/0/12.
- PR #108 integrated the Phase 4 BFF source map at `c0741cba0ba3d4180a8f35db19d2124607a21bc9`; exact docs validation #943 passed. PR #110 contains the Phase 5 evidence map, is open on branch `audit/p5-resilience-ops-source-mapping-2026-12-31`, and has been rebased onto master `25793ff1381c7bad9dd8188593ccb90bf133a77a`; exact-head documentation validation [#948](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/53006689147) passed. It has not been merged.
- PR #111 refreshed the branch inventory to 36/24/11 at master `c0741cba0ba3d4180a8f35db19d2124607a21bc9`; exact post-merge documentation validation #946 passed. The current live inventory has since been refreshed again to 41/28/12 at master `25793ff1381c7bad9dd8188593ccb90bf133a77a`; the correction is recorded in PR #115 and Issue #57, but P0-07 remains Partial until integration and exact-master validation.
- PR #115 contains Phase 7 source mapping plus corrected 41/28/12 inventory on branch `audit/p7-release-adoption-source-mapping-2026-12-31`, stacked on PR #114 and PR #110; exact-head validation is pending retargeting to master. Current PR #115 head SHA before this decision-reconciliation update was `6234a4ef143d226024dee87647f43689c80cbed6`; re-fetch the live PR head after each branch update.
- PR #109 was closed as a duplicate of #108; its source branch remains preserved. No branch was manually deleted.
- Phase 6 source mapping is in stacked PR #113 on branch `audit/p6-other-providers-source-mapping-2026-12-31-v2`, based on PR #110; generic Other Providers categories, contracts, credentials, delegated-token custody and consumer grants are not integrated. Draft PRs #42/#44 remain proposals.
- `docs/architecture/overview.md` was synchronized in the Phase 6 audit branch to P0-01, P1-17 and P3-06/P3-07 evidence. Older dated handoff entries below are historical snapshots, not current status.
- A fresh live inventory at master `25793ff1381c7bad9dd8188593ccb90bf133a77a` returned 41 refs / 28 open PR heads / 12 unmatched refs. All 12 unmatched refs were compared against that exact master SHA and preserved; `master` and `poc/openiddict-dotnet11` are the only protected refs reported. Issue #57 and the branch-inventory document carry the latest 41/28/12 snapshot in PR #115; P0-07 remains Partial until that documentation is integrated and exact-master validation passes. Preserve all refs; use only the adopted automated cleanup process.

## Canonical documents

- `README.md` — concise project overview.
- `docs/project-roadmap.md` — active criteria, phase states and next queue.
- `docs/project-status.md` — replaceable current implementation/validation snapshot.
- `docs/project-history.md` — significant completed milestones and one-off evidence.
- `docs/decisions/README.md` — ADR index; two ADR-006 records remain distinct and unrenumbered pending owner decision.
- `docs/architecture/overview.md` — integrated architecture versus planned capabilities.
- `docs/audits/2026-12-29-current-state-audit.md` — consolidated audit and evidence limits.

- Tracking issue: https://github.com/marcosbrandi/Auth-Gateway/issues/57.


## Historical handoff records (superseded snapshots; do not treat as current status)

## Latest handoff — 2026-12-30

- PR #93 remains open/Draft; current branch head is `d2e0ed7bb2ee23b7a4c4247a307e1b652ae4f328`, based on master `aead010f0797fc9750229ea8a6c3970a0564f342`. PR #92 remains open/Draft and is still a duplicate; no closure is authorized.
- Documentation validation [run #52836601103](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52836601103) passed on the preceding PR revision; it ran relative Markdown links and docs-only validation only. The current head's PR validation [run #52836911633](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52836911633) was queued at the latest check; verify its final conclusion before reporting current-head validation.
- Audit Sections 36 and execution-plan “Exact-head validation refresh” record the latest evidence and P0-01 clarification. The 108 criteria remain provisional (53 Completed, 5 Partial, 50 Pending); no percentages are published. Criterion-level evidence review, final canonical-document synchronization, and current-master full .NET/PostgreSQL validation remain open.
- The available GitHub actions in this session do not expose a workflow-dispatch operation. Do not imply the full-suite workflow was triggered; P1-17 remains Pending until an exact-master run is independently available.


## Latest handoff — 2026-12-30 (validation refreshed)

- PR #93 current head: `eee6e04c7ca72537f56e7ed30f94acd9ab6dbfbf`, based on master `aead010f0797fc9750229ea8a6c3970a0564f342`; PR remains open/Draft. Exact-head docs-only validation [#52837039808](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52837039808) passed relative Markdown-link and docs-only checks. .NET setup/build/tests and Docker were skipped; P1-17 remains Pending.
- PR #92 remains open/Draft as a duplicate; no closure is authorized. No merge, manual branch deletion, product-code change or workflow change occurred.
- The 108 criteria remain provisional (53 Completed, 5 Partial, 50 Pending), with no percentages. Criterion-level evidence review and canonical-document reconciliation remain in progress.


## Latest validated handoff — 2026-12-30

- PR #93 current validated head: `d43268ea525e7085b75b93187afa1bea353ec69a`, based on master `aead010f0797fc9750229ea8a6c3970a0564f342`. Exact-head docs validation [#52837199139](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52837199139) passed Markdown-link and docs-only checks; .NET setup/build/tests and Docker were skipped. P1-17 remains Pending.
- PR #93 remains open/Draft; PR #92 remains open/Draft as a duplicate. No merge, PR closure, branch deletion, product-code change or workflow change occurred.
- The 108 criteria remain provisional (53 Completed, 5 Partial, 50 Pending), with no percentages. Criterion-level evidence review and final canonical-document reconciliation remain open.


## Latest handoff — 2026-12-30 (inventory check)

- PR #93 current head `9bbb1f3c90a2ba38f172617faced557724a31811`, based on master `aead010f0797fc9750229ea8a6c3970a0564f342`, passed exact-head docs-only validation [#52837356602](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52837356602). Markdown-link and docs-only checks passed; .NET build/tests and Docker were skipped.
- Structural roadmap check: 108 unique IDs, no duplicates; phase counts P0 8 / P1 20 / P2 10 / P3 12 / P4 15 / P5 16 / P6 15 / P7 12; provisional statuses 53 Completed / 5 Partial / 50 Pending.
- P4-13 is intentionally unused; the former Phase 4 package-publication item is explicitly tracked as P7-02 after the P4-12 public API freeze gate. P4-14 through P4-16 retain their identifiers. No active criterion is omitted; do not renumber.
- Issue #57's current-state block was stale and must be refreshed to current PR head/run. P1-17 (full current-master .NET/PostgreSQL suite) remains Pending. PR #93 remains Draft; PR #92 remains open/Draft; no merge, PR closure or branch deletion is authorized.


## Latest handoff — 2026-12-30 (tracker refreshed)

- PR #93 head `1f68815e62fafa0ba2ef85305d198f29e9809169` passed exact-head docs-only validation [#52837751347](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52837751347). Relative Markdown links and docs-only checks passed; .NET setup/build/tests and Docker were skipped.
- Issue #57 current-state section is refreshed to the exact PR head/run and current master baseline. The 108 candidate criteria remain provisional (53 Completed, 5 Partial, 50 Pending); no percentages.
- P4-13 is intentionally unused; package publication is tracked under P7-02. P1-17 current-master full .NET/PostgreSQL validation remains Pending. PR #93 remains Draft; PR #92 remains open/Draft; no merge or branch deletion.


## Latest handoff — 2026-12-30 (run 846)

- PR #93 head `07c10b8d9ca3b5622e7b6fcc00b6347ea1c33b3f` passed exact-head docs-only validation [#52837947893](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52837947893). Relative Markdown links and docs-only checks passed; .NET setup/build/tests and Docker were skipped.
- Issue #57 and PR #93 description were refreshed with the exact current head/run and explicit evidence boundary.
- Inventory remains 108 unique IDs; provisional statuses 53 Completed / 5 Partial / 50 Pending; no percentages. P4-13 is documented as intentionally unused with its package-publication crosswalk to P7-02. P1-17 remains Pending. PR #93 is Draft; PR #92 remains open/Draft; no merge/closure/deletion authorized.


## Governance release recheck — 2026-12-30

- Latest Repo-Governance published release is still v1.5.0 (published 2026-12-25). Its annotated tag dereferences to adopted exact commit `40defd73fb4fbb11e5aa0f53969fd5989dab745b`.
- Repo-Governance current master is newer at `be5c3b3281e59415a7b74813dc87e1d6032b28d8` after merged PR #32, but no newer release is published. Do not adopt this unreleased master content; wait for a release and explicit Auth-Gateway adoption PR.


## Live branch inventory refresh — 2026-12-30

- Fresh API snapshot at audit PR #93 head `0caf896c97a23271884706d788d7b1ffac852aa1`: 35 remote refs, 25 open PRs, all open PRs have matching branches; 9 refs have no open PR. Current master remains `aead010f0797fc9750229ea8a6c3970a0564f342`.
- Branch listing reports `master` and `poc/openiddict-dotnet11` protected, 33 other refs unprotected. Repository rulesets API confirms active `master protection` (ID 29376446): PR required, zero approvals, `validate` required status check (strict=false), deletion/force-push blocked, no bypass actors; code-owner review, last-push approval and thread resolution are not required. Active `poc protection` (ID 29384330) blocks deletion/force-push and has no bypass actors. The legacy branch-protection detail endpoint returned 403, but ruleset detail was readable. Master ruleset conforms to the adopted minimum: PR required, deletion/force-push blocked, `validate` check required; zero approvals is permitted because shared PULL-REQUESTS.md sets no fixed approval threshold.
- No branch is approved for deletion; all nine no-open-PR refs remain preserved pending ownership/retention review. Exact-head docs-only validation #52838697811 passed; product .NET/PostgreSQL tests and Docker were skipped.


## Closed-PR snapshot — 2026-12-30

- Fresh GitHub API snapshot: 64 closed PRs, 61 merged, 3 closed without merge (#31, #58, #64).
- Source branches for #31 and #64 are absent after the reviewed automated cleanup recorded in PR #84; PR #58's `docs/roadmap-2026-12-19` remains present and preserved. No manual deletion.
- This reconciles closed PR history with the 9 remote refs that have no open PR; current total remains 35 refs and 25 open PRs.


## Latest handoff — 2026-12-30 (Phase A/C completed)

- PR #93 current head `d795957b8a58329fbdae2e42a021c3a8926ada64`, based on master `aead010f0797fc9750229ea8a6c3970a0564f342`, passed exact-head docs-only validation [#52840978540](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52840978540). Markdown links and docs-only checks passed; .NET build/tests and Docker were skipped.
- Execution plan Phase A (baseline/governance/CI evidence) and Phase C (branch/PR inventory classification) are Completed. Live snapshot: 35 refs, 25 open PRs, 9 refs without open PRs; 64 closed PRs, 61 merged and 3 closed-unmerged (#31/#58/#64). All refs are retained/preserved; nine owner/retention decisions remain follow-up.
- Active master ruleset: PR required, `validate` status check, deletion/force-push blocked, no bypass, zero approvals (consistent with Repo-Governance v1.5.0). POC ruleset blocks deletion/force-push and has no bypass.
- Repo-Governance latest published/adopted release remains v1.5.0 at exact SHA `40defd73fb4fbb11e5aa0f53969fd5989dab745b`; newer master `be5c3b3281e59415a7b74813dc87e1d6032b28d8` is unreleased and not adopted.
- Roadmap inventory: 108 unique IDs, provisional 52 Completed / 7 Partial / 49 Pending, no percentages; Phase 1 is 18 Completed / 1 Partial / 1 Pending. P4-13 is intentionally unused because package publication is tracked as P7-02. P1-17 current-master full .NET/PostgreSQL validation is now Completed by run #52853103779.
- PR #93 remains Draft/open; PR #92 remains open/Draft. No merge, closure or branch deletion authorized.


## Remaining gates — 2026-12-30

- P1-17 full .NET/PostgreSQL validation against current master `aead010f0797fc9750229ea8a6c3970a0564f342` passed in `Validate master` run #52853103779; the workflow-dispatch blocker is closed.
- P1-18/P7-08a independent protocol/security review remains required; no security code review or assurance is claimed here.
- Criterion-by-criterion evidence review is incomplete; 108 statuses provisional and no percentages.
- Phase C inventory is complete; owner/retention decisions for nine no-open-PR refs remain follow-up, all refs preserved.
- PR #93 remains Draft; P0-07 awaits authorized merge and post-merge validation. PR #92 remains open/Draft pending explicit closure authorization. No merge/closure/deletion/ruleset/production change authorized.


## Latest audit continuation — 2026-12-30 (roadmap inventory structure)

- Current audit PR #93 head: `c2b0accdc2d37e098e2469d3df804867abb912c9`, based on master `aead010f0797fc9750229ea8a6c3970a0564f342`. The PR remains Draft/open; the newest documentation-only commit is awaiting its own exact-head validation.
- The consolidated audit now records a structural recount of the roadmap: 108 criterion rows, 108 unique IDs, no duplicate IDs, all assigned to the matching one of eight phases. Status totals reproduce as 53 Completed, 5 Partial and 50 Pending. The per-phase distribution is recorded in audit Section 49.
- The README phase names/order match the detailed roadmap. Percentages remain omitted because criterion-level implementation/test evidence review is incomplete.
- Phase B/E remain in progress: the structural inventory subtask is verified, but the evidence behind Completed/Partial classifications is not yet exhaustively reviewed. P1-17 is now Completed by exact-current-master run #52853103779; P1-18/P7-08a still requires an independent qualified reviewer.
- Nine no-open-PR refs remain preserved pending owner retention decisions. PR #92 remains open/Draft. No merge, PR closure, branch deletion, ruleset change or production action was performed.


## Exact-head documentation validation — 2026-12-30 (run 52842853767)

- PR #93 head `d83133ff605bd0d3603e08575a016032b2eca3ba` passed exact-head documentation validation [run #52842853767](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52842853767).
- Relative Markdown-link verification and docs-only validation passed. .NET setup/build/tests and Issuer Docker build were skipped because the PR changes are documentation-only.
- Audit Section 49 records the structural integrity check of the 108-criterion roadmap inventory. This validation does not close P1-17, complete criterion-level evidence review, or authorize percentages.


## Latest audit evidence correction — 2026-12-30

- P6-02b was corrected from Partial to Pending: the integrated OIDC provider-management UI does not present distinct Identity Providers and Other Providers categories. The roadmap, project status, execution plan and audit now reflect this evidence.
- Revised provisional inventory after credential and operational-documentation evidence reviews: 108 criteria — 51 Completed, 7 Partial, 50 Pending. Phase 3: 8 Completed, 2 Partial, 2 Pending; Phase 5: 0 Completed, 3 Partial, 13 Pending; Phase 6: 1 Completed, 1 Partial, 13 Pending. P3-06 is Partial pending a rotation-disclosure test; P3-07 is Partial pending direct persisted-verifier evidence. P6-02b remains Pending because the integrated administration UX does not distinguish Identity Providers from Other Providers. P5-13a is Partial because backup/restore procedures are documented but a consumer incident-response procedure is not. All statuses remain provisional; no percentages.
- The current audit records the P6-02b evidence and a governance metadata discrepancy: Auth-Gateway's local adoption record pins v1.5.0 at `40defd73fb4fbb11e5aa0f53969fd5989dab745b`, while the Repo-Governance README at that commit still says v1.4.0 is latest and lists consumers at v1.3.0. Apply the exact locally adopted documents; do not silently reconcile the upstream README in this repository.
- Current master remains `aead010f0797fc9750229ea8a6c3970a0564f342`. The latest full product-suite run remains historical #52196594283 on `6356905643825dbff99f86ee20627ac1506be0d0`; subsequent changes include a migration edit and new migration test. Current-master run #52625586895 and PR docs-only runs skipped .NET tests/Docker; P1-17 remains Pending.
- PR #93 remains Draft/open; no merge, PR #92 closure, branch deletion, ruleset change or production action is authorized.


## Current-master full-suite validation — 2026-12-30

- P1-17 completed on `master` SHA `aead010f0797fc9750229ea8a6c3970a0564f342` by `Validate master` run [#52853103779](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52853103779), job `validate` / ID `163615478717`, Success.
- Blank `validation_sha` selected current master. PostgreSQL 17 healthy; 266 Markdown links / 63 files checked; .NET SDK selected via `global.json`; Release restore/build/tests passed; Issuer Docker image built locally. Suites: BFF 32/32, BFF PostgreSQL 24/24, Issuer 64/64 (120/120, zero failures/skips). Migration tests are included in PostgreSQL-backed Issuer tests; no separate migration workflow step exists. No image push.
- Non-blocking warnings remain: obsolete `FromSqlInterpolated` (`IssuerEndpoints.cs:934`), possible nullable test reference (line 739), and `NU1903` YamlDotNet 18.1.0 / `GHSA-r5w3-c3gf-w53h`; triage separately.
- This closes P1-17 only. P1-18/P7-08a independent protocol/security review, remaining criterion-level evidence review and operational gates remain open. PR #93 stays Draft/open; no merge/close/deletion/production action is implied.


## Roadmap count adjustment — 2026-12-30

P1-17 moved from Pending to Completed after current-master `Validate master` run #52853103779. The provisional inventory is now 52 Completed / 7 Partial / 49 Pending (108 total); Phase 1 is 18 Completed / 1 Partial / 1 Pending. Percentages remain omitted until criterion-level evidence review is complete.


## Latest verified handoff — 2026-12-30

- Repository scope: Auth-Gateway only. Authoritative implementation baseline remains `master` SHA `aead010f0797fc9750229ea8a6c3970a0564f342`. Adopted Repo-Governance baseline is v1.5.0 exact commit `40defd73fb4fbb11e5aa0f53969fd5989dab745b`; do not apply later unadopted governance-master changes.
- P1-17 is Completed: `Validate master` run #52853103779 passed exact master SHA with PostgreSQL 17, Release restore/build, 120/120 tests and Issuer Docker build. The old Pending statements earlier in this file are dated historical snapshots and are superseded.
- Current provisional roadmap inventory: 108 criteria — 52 Completed, 7 Partial, 49 Pending; Phase 1 — 18 Completed, 1 Partial, 1 Pending. Percentages remain omitted until criterion-level evidence review is complete.
- PR #93 is the consolidated audit/documentation branch `docs/consolidated-audit-alignment-plan`; current head at this handoff `142db7800f3107a7bf14af91052cd6a198440512`. It remains open/Draft and unmerged. The latest exact-head docs validation is pending; earlier successful exact-head docs run #52855320429 applies only to its then-current head.
- PR #94 is the separate dependency-remediation branch `fix/yamldotnet-18.1.2-apphost-advisory` at `9d8caf990f93589d67fba140a8562b11cc6d6ce6`. Exact-head run #52856701970 succeeded: locked restore, Release build, 120/120 tests, Issuer Docker build, and no `NU1903`/YamlDotNet advisory warning. PR #94 remains open/Draft; the advisory remains on master until merge. Aspire 17.0.3 was not yet published to NuGet when checked.
- Latest branch count after PR #94: 36 refs, 26 open PR head refs, 9 without an open PR. New PR branch is retained while open; no branch cleanup performed.
- BFF consumer-local one-time identity linking is implemented via `/link/start` and consumer `IAccountLinkingService`; central issuer-owned Account/ExternalIdentity link/unlink/recovery remains unimplemented. Keep these scopes distinct in docs and status.
- Remaining gates: criterion-by-criterion evidence review; independent qualified protocol/security review P1-18/P7-08a; provider adversarial regression PR #50; issuer Back-Channel Logout delivery; retention purges; admin recovery/bootstrap procedures; operational readiness and release/adoption. P0-07 remains pending until PR #93 is merged and post-merge reconciliation is validated.
- PR #92 remains open/Draft as duplicate proposal. No PR merge/closure, branch deletion, ruleset change, package publication or production action has been performed or authorized.


## Live inventory and maintenance PR refresh — 2026-12-30

- After opening PR #95, live branch count is 37 refs, 27 open-PR head refs, and 9 without an open PR. PR #94 and #95 branches are retained while their PRs are open.
- PR #93 current head is `39155f0b80434e1f05035be34c842edfdd584ac4`; exact-head docs-only run #52857268683 (run #897) succeeded. This is documentation validation only. PR #93 remains open/Draft and P0-07 remains pending until merge/post-merge reconciliation.
- PR #94 full CI run #52856701970 passed all 120 tests, locked restore, Release build and Issuer Docker build; no NU1903/YamlDotNet warning was present. PR remains Draft/unmerged, so master still has the advisory.
- PR #95 is open/Draft at head `53c3f9344f6ea45284d698fb6a2842ca7974085c`; it changes the EF Core FromSql API and adds a non-null assertion in the PostgreSQL token-scope test. Full CI run #52857333808 was in progress at the latest check; do not claim success until it completes.
- Roadmap remains 52 Completed / 7 Partial / 49 Pending (108 total); P1-17 complete. Independent P1-18/P7-08a, criterion-level evidence review and operational gates remain open.


## Maintenance PR validation completion — 2026-12-30

- PR #94 exact-head run #52856701970 passed locked restore, Release build, all 120 tests and Issuer Docker build; successful log has no NU1903/YamlDotNet warning. The fix is not integrated; master remains affected until merge.
- PR #95 exact-head run #52857333808 passed locked restore, Release build, all 120 tests and Issuer Docker build. CS0618 FromSqlInterpolated and CS8604 nullable-status warnings are absent. NU1903 remains in PR #95 because its base is master and is separately addressed by PR #94.
- Both PRs #94 and #95 remain open/Draft; no merge was performed. Current branch inventory remains 37 refs, 27 open-PR heads and 9 refs without open PRs.
# Auth-Gateway — Persistent Project Memory

**Last updated:** 2026-12-30  
**Purpose:** Concise, branch-aware engineering handoff. Detailed history belongs in `docs/project-history.md`; current status belongs in `docs/project-status.md`; planned work belongs in `docs/project-roadmap.md`.

## Authoritative repository baseline

- Repository: `github.com/marcosbrandi/Auth-Gateway`.
- Implementation branch: `master`.
- Current master SHA verified 2026-12-30: `aead010f0797fc9750229ea8a6c3970a0564f342` (PR #91 merge). PR #90's merge `7f502ac...` is its parent/intermediate commit; PR #91 subsequently changed the cleanup workflow and project documentation.
- Shared governance adopted: Repo-Governance v1.5.0, exact SHA `40defd73fb4fbb11e5aa0f53969fd5989dab745b`.
- Local adoption evidence: `docs/governance/SHARED-GOVERNANCE.md`, adoption merge `507883e1094d5251f457bf1b6db11d5fa3c5c657`, exact-merge validation #51717012444.
- Governance PR #32 is newer content merged in Repo-Governance master but is not part of the published v1.5.0 baseline adopted here. Do not apply it without a published release and explicit project adoption PR.

## Working rules

- Never commit directly to `master`; use a focused branch and PR.
- Do not merge, close PRs or delete branches without explicit authorization where required.
- Never delete branches manually. Use the adopted cleanup workflow only after successful exact merge-SHA post-merge validation and all eligibility checks.
- A PR-head check is not a substitute for post-merge validation. An open/Draft PR is proposed work, not integrated delivery.
- Keep repository artifacts in English.
- Distinguish Defined, Adopted, Implemented, Executable, Validated and Completed. Test-source presence is not a passing test result.
- For source changes, avoid N+1 queries/requests: prefer batch APIs, collection loading, set-based joins/projections; inspect UI/API calls and Application/Infrastructure/repository/ORM loops. PR #68 proposing this cross-ecosystem rule remains open and is not integrated into Auth-Gateway master.
- Do not change shared workflow standards in this repository; workflow standardization belongs to Repo-Governance.
- Do not claim production readiness, deployment, production migration, package publication or consumer cutover without separate evidence and approval.

## Technical baseline

- .NET 11; Clean Architecture, Vertical Slices and lightweight CQRS.
- OpenIddict 7.10.1; OIDC Authorization Code + PKCE.
- PostgreSQL/EF Core persistence and migrations.
- Integrated issuer, upstream generic OIDC Identity Provider adapter, client/provider administration, central accounts/sessions/token associations and scoped refresh/revocation.
- Integrated `AuthGateway.Bff` runtime and EF Core adapter. Required future template namespace/name is `AuthGateway.Templates`; reusable Blazor components and templates are not implemented.
- BFF public API is not frozen and packages are unpublished.
- SSE is the exclusive approved future one-way server-to-browser transport; HTTP remains authoritative. SignalR is rejected and must not be used as a fallback. ADR-008 does not require an endpoint where no feature needs one.
- ADR-005 remains Proposed for production hosting/deployment. ADR-007 is DEV-only.

## Important implementation boundaries

- Daily OpenIddict token-entry cleanup: default 02:00 UTC, PostgreSQL advisory lock, 90-day token-creation-age cutoff, max 500 orphan associations per invocation.
- This worker is not the separate 180-day refresh-history purge or 365-day security-audit purge; both purge jobs remain unimplemented.
- Provider connect-time DNS/URI protections are integrated. Deterministic mixed-answer/rebinding/localhost regression tests remain proposed in PR #50.
- Consumer-side BFF Back-Channel Logout receiver/replay protection is integrated. Issuer-side delivery is incomplete: recoverable `sid`, protected Logout Token materialization, durable attempts, sender, acknowledgement, retries/dead-letter and complete sign-out-everywhere fan-out remain open.
- Current-master full .NET/PostgreSQL suite execution against `aead010...` remains unverified. Exact push validation #52625586895 passed Markdown-link/docs-only checks but skipped .NET setup/build/tests and Docker. Historical exact-merge run #52196594283 passed 118 tests on `635690...`; do not represent it as a current-master run.

## Current audit/alignment work

- Current working branch: `docs/consolidated-audit-alignment-plan`.
- PR #93 is the current Draft candidate and its branch includes current master `aead010...` as the merge base (current master is the merge base; the branch is not behind master). It contains the consolidated audit, alignment plan, revised 108-criterion roadmap inventory, corrected architecture overview, ADR index, README, project-status, project-history and this concise memory.
- PR #92 remains open as a duplicate audit proposal. Do not close it without explicit owner authorization.
- The 108 criteria are not yet approved for percentage calculation. On the proposed PR #93 branch, the root README, project status, roadmap and consolidated audit identify current master `aead010...` and the rechecked branch inventory; P0-07 remains Pending until integration into master and post-merge reconciliation. Complete criterion-by-criterion source/test/evidence review, resolve any remaining compound/overlapping units and validate statuses before calculating equal-weight progress.
- Exact-head docs-only validation for PR #93 head `e5a0579a285b319cc6f7302b875b010948a48db1` passed in workflow #52809312162. Markdown-link verification and docs-only checks passed; .NET setup/build/tests and Docker image build were skipped as expected for documentation-only changes. This does not validate product code; the current-master full-suite gate remains separate.
- Live branch API refresh on 2026-12-30 returned 35 remote branches (25 with open PRs and 9 without); all nine no-open-PR branches were compared with current master `aead010...` and the recorded ahead/behind values were reproduced. The API reports `master` and `poc/openiddict-dotnet11` protected. All refs remain preserved; none is approved for deletion. Refresh again before any later lifecycle decision.

## Open workstreams

1. Finish Phase 6 source mapping validation and reconcile the architecture overview/persistent memory.
2. Continue criterion-level evidence review for Phase 7 and remaining cross-phase requirements; reconcile current-state documents.
3. Complete issuer-side Back-Channel Logout delivery/fan-out and the separate 180-day refresh-history and 365-day security-audit purges.
4. Complete independent OIDC protocol/security review, administrator recovery and documented operational/consumer gates.
5. Define and implement the generic Other Providers model/contracts, credentials, delegated-token lifecycle and first non-identity integration only after accepted design.
6. Freeze the public BFF API, then obtain explicit authorization for package publication, templates/components and consumer adoption.
7. Refresh the live branch/PR inventory and synchronize README, roadmap, status, issue #57 and branch inventory before final closeout.

## Canonical documents

- `README.md` — concise project overview.
- `docs/project-roadmap.md` — active criteria, phase states and next queue.
- `docs/project-status.md` — replaceable current implementation/validation snapshot.
- `docs/project-history.md` — significant completed milestones and one-off evidence.
- `docs/decisions/README.md` — ADR index; two ADR-006 records remain distinct and unrenumbered pending owner decision.
- `docs/architecture/overview.md` — integrated architecture versus planned capabilities.
- `docs/audits/2026-12-29-current-state-audit.md` — consolidated audit and evidence limits.
- `docs/audits/2026-12-29-alignment-execution-plan.md` — reconciliation phases and acceptance gates.
- Tracking issue: https://github.com/marcosbrandi/Auth-Gateway/issues/57.


## Latest handoff — 2026-12-30

- PR #93 remains open/Draft; current branch head is `d2e0ed7bb2ee23b7a4c4247a307e1b652ae4f328`, based on master `aead010f0797fc9750229ea8a6c3970a0564f342`. PR #92 remains open/Draft and is still a duplicate; no closure is authorized.
- Documentation validation [run #52836601103](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52836601103) passed on the preceding PR revision; it ran relative Markdown links and docs-only validation only. The current head's PR validation [run #52836911633](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52836911633) was queued at the latest check; verify its final conclusion before reporting current-head validation.
- Audit Sections 36 and execution-plan “Exact-head validation refresh” record the latest evidence and P0-01 clarification. The 108 criteria remain provisional (53 Completed, 5 Partial, 50 Pending); no percentages are published. Criterion-level evidence review, final canonical-document synchronization, and current-master full .NET/PostgreSQL validation remain open.
- The available GitHub actions in this session do not expose a workflow-dispatch operation. Do not imply the full-suite workflow was triggered; P1-17 remains Pending until an exact-master run is independently available.


## Latest handoff — 2026-12-30 (validation refreshed)

- PR #93 current head: `eee6e04c7ca72537f56e7ed30f94acd9ab6dbfbf`, based on master `aead010f0797fc9750229ea8a6c3970a0564f342`; PR remains open/Draft. Exact-head docs-only validation [#52837039808](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52837039808) passed relative Markdown-link and docs-only checks. .NET setup/build/tests and Docker were skipped; P1-17 remains Pending.
- PR #92 remains open/Draft as a duplicate; no closure is authorized. No merge, manual branch deletion, product-code change or workflow change occurred.
- The 108 criteria remain provisional (53 Completed, 5 Partial, 50 Pending), with no percentages. Criterion-level evidence review and canonical-document reconciliation remain in progress.


## Latest validated handoff — 2026-12-30

- PR #93 current validated head: `d43268ea525e7085b75b93187afa1bea353ec69a`, based on master `aead010f0797fc9750229ea8a6c3970a0564f342`. Exact-head docs validation [#52837199139](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52837199139) passed Markdown-link and docs-only checks; .NET setup/build/tests and Docker were skipped. P1-17 remains Pending.
- PR #93 remains open/Draft; PR #92 remains open/Draft as a duplicate. No merge, PR closure, branch deletion, product-code change or workflow change occurred.
- The 108 criteria remain provisional (53 Completed, 5 Partial, 50 Pending), with no percentages. Criterion-level evidence review and final canonical-document reconciliation remain open.


## Latest handoff — 2026-12-30 (inventory check)

- PR #93 current head `9bbb1f3c90a2ba38f172617faced557724a31811`, based on master `aead010f0797fc9750229ea8a6c3970a0564f342`, passed exact-head docs-only validation [#52837356602](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52837356602). Markdown-link and docs-only checks passed; .NET build/tests and Docker were skipped.
- Structural roadmap check: 108 unique IDs, no duplicates; phase counts P0 8 / P1 20 / P2 10 / P3 12 / P4 15 / P5 16 / P6 15 / P7 12; provisional statuses 53 Completed / 5 Partial / 50 Pending.
- P4-13 is intentionally unused; the former Phase 4 package-publication item is explicitly tracked as P7-02 after the P4-12 public API freeze gate. P4-14 through P4-16 retain their identifiers. No active criterion is omitted; do not renumber.
- Issue #57's current-state block was stale and must be refreshed to current PR head/run. P1-17 (full current-master .NET/PostgreSQL suite) remains Pending. PR #93 remains Draft; PR #92 remains open/Draft; no merge, PR closure or branch deletion is authorized.


## Latest handoff — 2026-12-30 (tracker refreshed)

- PR #93 head `1f68815e62fafa0ba2ef85305d198f29e9809169` passed exact-head docs-only validation [#52837751347](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52837751347). Relative Markdown links and docs-only checks passed; .NET setup/build/tests and Docker were skipped.
- Issue #57 current-state section is refreshed to the exact PR head/run and current master baseline. The 108 candidate criteria remain provisional (53 Completed, 5 Partial, 50 Pending); no percentages.
- P4-13 is intentionally unused; package publication is tracked under P7-02. P1-17 current-master full .NET/PostgreSQL validation remains Pending. PR #93 remains Draft; PR #92 remains open/Draft; no merge or branch deletion.


## Latest handoff — 2026-12-30 (run 846)

- PR #93 head `07c10b8d9ca3b5622e7b6fcc00b6347ea1c33b3f` passed exact-head docs-only validation [#52837947893](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52837947893). Relative Markdown links and docs-only checks passed; .NET setup/build/tests and Docker were skipped.
- Issue #57 and PR #93 description were refreshed with the exact current head/run and explicit evidence boundary.
- Inventory remains 108 unique IDs; provisional statuses 53 Completed / 5 Partial / 50 Pending; no percentages. P4-13 is documented as intentionally unused with its package-publication crosswalk to P7-02. P1-17 remains Pending. PR #93 is Draft; PR #92 remains open/Draft; no merge/closure/deletion authorized.


## Governance release recheck — 2026-12-30

- Latest Repo-Governance published release is still v1.5.0 (published 2026-12-25). Its annotated tag dereferences to adopted exact commit `40defd73fb4fbb11e5aa0f53969fd5989dab745b`.
- Repo-Governance current master is newer at `be5c3b3281e59415a7b74813dc87e1d6032b28d8` after merged PR #32, but no newer release is published. Do not adopt this unreleased master content; wait for a release and explicit Auth-Gateway adoption PR.


## Live branch inventory refresh — 2026-12-30

- Fresh API snapshot at audit PR #93 head `0caf896c97a23271884706d788d7b1ffac852aa1`: 35 remote refs, 25 open PRs, all open PRs have matching branches; 9 refs have no open PR. Current master remains `aead010f0797fc9750229ea8a6c3970a0564f342`.
- Branch listing reports `master` and `poc/openiddict-dotnet11` protected, 33 other refs unprotected. Repository rulesets API confirms active `master protection` (ID 29376446): PR required, zero approvals, `validate` required status check (strict=false), deletion/force-push blocked, no bypass actors; code-owner review, last-push approval and thread resolution are not required. Active `poc protection` (ID 29384330) blocks deletion/force-push and has no bypass actors. The legacy branch-protection detail endpoint returned 403, but ruleset detail was readable. Master ruleset conforms to the adopted minimum: PR required, deletion/force-push blocked, `validate` check required; zero approvals is permitted because shared PULL-REQUESTS.md sets no fixed approval threshold.
- No branch is approved for deletion; all nine no-open-PR refs remain preserved pending ownership/retention review. Exact-head docs-only validation #52838697811 passed; product .NET/PostgreSQL tests and Docker were skipped.


## Closed-PR snapshot — 2026-12-30

- Fresh GitHub API snapshot: 64 closed PRs, 61 merged, 3 closed without merge (#31, #58, #64).
- Source branches for #31 and #64 are absent after the reviewed automated cleanup recorded in PR #84; PR #58's `docs/roadmap-2026-12-19` remains present and preserved. No manual deletion.
- This reconciles closed PR history with the 9 remote refs that have no open PR; current total remains 35 refs and 25 open PRs.


## Latest handoff — 2026-12-30 (Phase A/C completed)

- PR #93 current head `d795957b8a58329fbdae2e42a021c3a8926ada64`, based on master `aead010f0797fc9750229ea8a6c3970a0564f342`, passed exact-head docs-only validation [#52840978540](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52840978540). Markdown links and docs-only checks passed; .NET build/tests and Docker were skipped.
- Execution plan Phase A (baseline/governance/CI evidence) and Phase C (branch/PR inventory classification) are Completed. Live snapshot: 35 refs, 25 open PRs, 9 refs without open PRs; 64 closed PRs, 61 merged and 3 closed-unmerged (#31/#58/#64). All refs are retained/preserved; nine owner/retention decisions remain follow-up.
- Active master ruleset: PR required, `validate` status check, deletion/force-push blocked, no bypass, zero approvals (consistent with Repo-Governance v1.5.0). POC ruleset blocks deletion/force-push and has no bypass.
- Repo-Governance latest published/adopted release remains v1.5.0 at exact SHA `40defd73fb4fbb11e5aa0f53969fd5989dab745b`; newer master `be5c3b3281e59415a7b74813dc87e1d6032b28d8` is unreleased and not adopted.
- Roadmap inventory: 108 unique IDs, provisional 52 Completed / 7 Partial / 49 Pending, no percentages; Phase 1 is 18 Completed / 1 Partial / 1 Pending. P4-13 is intentionally unused because package publication is tracked as P7-02. P1-17 current-master full .NET/PostgreSQL validation is now Completed by run #52853103779.
- PR #93 remains Draft/open; PR #92 remains open/Draft. No merge, closure or branch deletion authorized.


## Remaining gates — 2026-12-30

- P1-17 full .NET/PostgreSQL validation against current master `aead010f0797fc9750229ea8a6c3970a0564f342` passed in `Validate master` run #52853103779; the workflow-dispatch blocker is closed.
- P1-18/P7-08a independent protocol/security review remains required; no security code review or assurance is claimed here.
- Criterion-by-criterion evidence review is incomplete; 108 statuses provisional and no percentages.
- Phase C inventory is complete; owner/retention decisions for nine no-open-PR refs remain follow-up, all refs preserved.
- PR #93 remains Draft; P0-07 awaits authorized merge and post-merge validation. PR #92 remains open/Draft pending explicit closure authorization. No merge/closure/deletion/ruleset/production change authorized.


## Latest audit continuation — 2026-12-30 (roadmap inventory structure)

- Current audit PR #93 head: `c2b0accdc2d37e098e2469d3df804867abb912c9`, based on master `aead010f0797fc9750229ea8a6c3970a0564f342`. The PR remains Draft/open; the newest documentation-only commit is awaiting its own exact-head validation.
- The consolidated audit now records a structural recount of the roadmap: 108 criterion rows, 108 unique IDs, no duplicate IDs, all assigned to the matching one of eight phases. Status totals reproduce as 53 Completed, 5 Partial and 50 Pending. The per-phase distribution is recorded in audit Section 49.
- The README phase names/order match the detailed roadmap. Percentages remain omitted because criterion-level implementation/test evidence review is incomplete.
- Phase B/E remain in progress: the structural inventory subtask is verified, but the evidence behind Completed/Partial classifications is not yet exhaustively reviewed. P1-17 is now Completed by exact-current-master run #52853103779; P1-18/P7-08a still requires an independent qualified reviewer.
- Nine no-open-PR refs remain preserved pending owner retention decisions. PR #92 remains open/Draft. No merge, PR closure, branch deletion, ruleset change or production action was performed.


## Exact-head documentation validation — 2026-12-30 (run 52842853767)

- PR #93 head `d83133ff605bd0d3603e08575a016032b2eca3ba` passed exact-head documentation validation [run #52842853767](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52842853767).
- Relative Markdown-link verification and docs-only validation passed. .NET setup/build/tests and Issuer Docker build were skipped because the PR changes are documentation-only.
- Audit Section 49 records the structural integrity check of the 108-criterion roadmap inventory. This validation does not close P1-17, complete criterion-level evidence review, or authorize percentages.


## Latest audit evidence correction — 2026-12-30

- P6-02b was corrected from Partial to Pending: the integrated OIDC provider-management UI does not present distinct Identity Providers and Other Providers categories. The roadmap, project status, execution plan and audit now reflect this evidence.
- Revised provisional inventory after credential and operational-documentation evidence reviews: 108 criteria — 51 Completed, 7 Partial, 50 Pending. Phase 3: 8 Completed, 2 Partial, 2 Pending; Phase 5: 0 Completed, 3 Partial, 13 Pending; Phase 6: 1 Completed, 1 Partial, 13 Pending. P3-06 is Partial pending a rotation-disclosure test; P3-07 is Partial pending direct persisted-verifier evidence. P6-02b remains Pending because the integrated administration UX does not distinguish Identity Providers from Other Providers. P5-13a is Partial because backup/restore procedures are documented but a consumer incident-response procedure is not. All statuses remain provisional; no percentages.
- The current audit records the P6-02b evidence and a governance metadata discrepancy: Auth-Gateway's local adoption record pins v1.5.0 at `40defd73fb4fbb11e5aa0f53969fd5989dab745b`, while the Repo-Governance README at that commit still says v1.4.0 is latest and lists consumers at v1.3.0. Apply the exact locally adopted documents; do not silently reconcile the upstream README in this repository.
- Current master remains `aead010f0797fc9750229ea8a6c3970a0564f342`. The latest full product-suite run remains historical #52196594283 on `6356905643825dbff99f86ee20627ac1506be0d0`; subsequent changes include a migration edit and new migration test. Current-master run #52625586895 and PR docs-only runs skipped .NET tests/Docker; P1-17 remains Pending.
- PR #93 remains Draft/open; no merge, PR #92 closure, branch deletion, ruleset change or production action is authorized.


## Current-master full-suite validation — 2026-12-30

- P1-17 completed on `master` SHA `aead010f0797fc9750229ea8a6c3970a0564f342` by `Validate master` run [#52853103779](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52853103779), job `validate` / ID `163615478717`, Success.
- Blank `validation_sha` selected current master. PostgreSQL 17 healthy; 266 Markdown links / 63 files checked; .NET SDK selected via `global.json`; Release restore/build/tests passed; Issuer Docker image built locally. Suites: BFF 32/32, BFF PostgreSQL 24/24, Issuer 64/64 (120/120, zero failures/skips). Migration tests are included in PostgreSQL-backed Issuer tests; no separate migration workflow step exists. No image push.
- Non-blocking warnings remain: obsolete `FromSqlInterpolated` (`IssuerEndpoints.cs:934`), possible nullable test reference (line 739), and `NU1903` YamlDotNet 18.1.0 / `GHSA-r5w3-c3gf-w53h`; triage separately.
- This closes P1-17 only. P1-18/P7-08a independent protocol/security review, remaining criterion-level evidence review and operational gates remain open. PR #93 stays Draft/open; no merge/close/deletion/production action is implied.


## Roadmap count adjustment — 2026-12-30

P1-17 moved from Pending to Completed after current-master `Validate master` run #52853103779. The provisional inventory is now 52 Completed / 7 Partial / 49 Pending (108 total); Phase 1 is 18 Completed / 1 Partial / 1 Pending. Percentages remain omitted until criterion-level evidence review is complete.


## Latest verified handoff — 2026-12-30

- Repository scope: Auth-Gateway only. Authoritative implementation baseline remains `master` SHA `aead010f0797fc9750229ea8a6c3970a0564f342`. Adopted Repo-Governance baseline is v1.5.0 exact commit `40defd73fb4fbb11e5aa0f53969fd5989dab745b`; do not apply later unadopted governance-master changes.
- P1-17 is Completed: `Validate master` run #52853103779 passed exact master SHA with PostgreSQL 17, Release restore/build, 120/120 tests and Issuer Docker build. The old Pending statements earlier in this file are dated historical snapshots and are superseded.
- Current provisional roadmap inventory: 108 criteria — 52 Completed, 7 Partial, 49 Pending; Phase 1 — 18 Completed, 1 Partial, 1 Pending. Percentages remain omitted until criterion-level evidence review is complete.
- PR #93 is the consolidated audit/documentation branch `docs/consolidated-audit-alignment-plan`; current head at this handoff `142db7800f3107a7bf14af91052cd6a198440512`. It remains open/Draft and unmerged. The latest exact-head docs validation is pending; earlier successful exact-head docs run #52855320429 applies only to its then-current head.
- PR #94 is the separate dependency-remediation branch `fix/yamldotnet-18.1.2-apphost-advisory` at `9d8caf990f93589d67fba140a8562b11cc6d6ce6`. Exact-head run #52856701970 succeeded: locked restore, Release build, 120/120 tests, Issuer Docker build, and no `NU1903`/YamlDotNet advisory warning. PR #94 remains open/Draft; the advisory remains on master until merge. Aspire 17.0.3 was not yet published to NuGet when checked.
- Latest branch count after PR #94: 36 refs, 26 open PR head refs, 9 without an open PR. New PR branch is retained while open; no branch cleanup performed.
- BFF consumer-local one-time identity linking is implemented via `/link/start` and consumer `IAccountLinkingService`; central issuer-owned Account/ExternalIdentity link/unlink/recovery remains unimplemented. Keep these scopes distinct in docs and status.
- Remaining gates: criterion-by-criterion evidence review; independent qualified protocol/security review P1-18/P7-08a; provider adversarial regression PR #50; issuer Back-Channel Logout delivery; retention purges; admin recovery/bootstrap procedures; operational readiness and release/adoption. P0-07 remains pending until PR #93 is merged and post-merge reconciliation is validated.
- PR #92 remains open/Draft as duplicate proposal. No PR merge/closure, branch deletion, ruleset change, package publication or production action has been performed or authorized.


## Live inventory and maintenance PR refresh — 2026-12-30

- After opening PR #95, live branch count is 37 refs, 27 open-PR head refs, and 9 without an open PR. PR #94 and #95 branches are retained while their PRs are open.
- PR #93 current head is `39155f0b80434e1f05035be34c842edfdd584ac4`; exact-head docs-only run #52857268683 (run #897) succeeded. This is documentation validation only. PR #93 remains open/Draft and P0-07 remains pending until merge/post-merge reconciliation.
- PR #94 full CI run #52856701970 passed all 120 tests, locked restore, Release build and Issuer Docker build; no NU1903/YamlDotNet warning was present. PR remains Draft/unmerged, so master still has the advisory.
- PR #95 is open/Draft at head `53c3f9344f6ea45284d698fb6a2842ca7974085c`; it changes the EF Core FromSql API and adds a non-null assertion in the PostgreSQL token-scope test. Full CI run #52857333808 was in progress at the latest check; do not claim success until it completes.
- Roadmap remains 52 Completed / 7 Partial / 49 Pending (108 total); P1-17 complete. Independent P1-18/P7-08a, criterion-level evidence review and operational gates remain open.


## Maintenance PR validation completion — 2026-12-30

- PR #94 exact-head run #52856701970 passed locked restore, Release build, all 120 tests and Issuer Docker build; successful log has no NU1903/YamlDotNet warning. The fix is not integrated; master remains affected until merge.
- PR #95 exact-head run #52857333808 passed locked restore, Release build, all 120 tests and Issuer Docker build. CS0618 FromSqlInterpolated and CS8604 nullable-status warnings are absent. NU1903 remains in PR #95 because its base is master and is separately addressed by PR #94.
- Both PRs #94 and #95 remain open/Draft; no merge was performed. Current branch inventory remains 37 refs, 27 open-PR heads and 9 refs without open PRs.


## Latest roadmap structural check — 2026-12-30

- Latest roadmap parse: 108 rows, 108 unique IDs, zero duplicates, one phase per criterion; status totals 52 Completed / 7 Partial / 49 Pending. Phase distributions: P0 7/0/1; P1 18/1/1; P2 7/0/3; P3 8/2/2; P4 11/0/4; P5 0/3/13; P6 1/1/13; P7 0/0/12 (Completed/Partial/Pending). README phase names/order exactly match the roadmap.
- This closes structural integrity only. Criterion-by-criterion evidence review remains incomplete; no percentages.
- PR #93 current head before this note: `20d49235b37073edf2c165d902c60574131f0262`; latest docs-only run #900 is queued. PR #94/#95 full CI runs #889/#898 passed; both remain Draft/unmerged.
- P1-17 completed by master run #883 (#52853103779). Remaining external/owner gates: independent P1-18/P7-08a review, PR approvals/merges, P0-07 post-merge reconciliation, operational and release/adoption work. No merge/closure/deletion/production action.


## Final verified continuation handoff — 2026-12-30

- PR #93 consolidated documentation branch is `docs/consolidated-audit-alignment-plan`. Its pre-handoff documentation revision `b127925d72a0f38751ddf5e95e8ec0c77d6c9857` passed exact-head docs-only validation [run #52857989672](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52857989672), run #904. This memory update is itself a docs-only commit; re-fetch the current PR head and validate that exact revision before describing it as validated.
- P1-17 completed on master `aead010f0797fc9750229ea8a6c3970a0564f342` in run #52853103779: PostgreSQL 17, Release restore/build, 120/120 tests, Issuer Docker build.
- PR #94 exact-head run #52856701970 passed all 120 tests and Docker; no NU1903/YamlDotNet warning. It pins YamlDotNet 18.1.2. The fix is not on master until merge.
- PR #95 exact-head run #52857333808 passed all 120 tests and Docker; targeted CS0618 and CS8604 warnings are absent. NU1903 remains in its build because it is based on master and PR #94 is separate.
- PRs #93, #94 and #95 remain open/Draft. PR #92 remains open/Draft as a duplicate. No merge/closure or branch deletion has been performed.
- Latest branch inventory: 37 refs, 27 open-PR heads, 9 refs without an open PR. All preserved.
- Roadmap structure verified: 108 rows/unique IDs, no duplicates, totals 52 Completed / 7 Partial / 49 Pending; README phase names/order match. Percentages omitted pending criterion-level evidence review.
- BFF consumer-local identity linking is implemented; central issuer-owned Account/ExternalIdentity link/unlink/recovery is not.
- Remaining external/owner gates: criterion-level evidence review; independent qualified protocol/security review P1-18/P7-08a; P0-07 post-merge reconciliation; provider adversarial tests; issuer Back-Channel Logout delivery; retention, admin recovery/bootstrap, operations and release/adoption.


## Provider DNS evidence reclassification — 2026-12-30

- P2-04 is now Partial, not Completed: `ProviderUriPolicy.CreateHandler` implements connect-time DNS pinning, private/mixed answer rejection, proxy disable and redirect disable, but integrated ProviderTests only test URI preflight. No direct deterministic connect-callback test for mixed answers, rebinding or localhost exists on master. PR #50's proposed tests are not integrated; P2-08 remains Pending.
- Updated provisional roadmap totals: 108 criteria — 51 Completed / 8 Partial / 49 Pending. Phase 2: 6 Completed / 1 Partial / 3 Pending. Other phase counts unchanged. Percentages remain omitted.
- This is a conservative evidence classification, not a claim of security review. P1-17 remains Completed; PR #94/#95 full CI passed; PR #93 docs branch requires a new exact-head validation after this update.


## Latest exact-head validation and conservative evidence status — 2026-12-30

- PR #93 pre-memory head `50e8ae30ede5df87b1180a33bb37c20b9120de04` passed exact-head docs-only validation [#52858404115](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52858404115), run #909. This memory update is itself a documentation commit; re-fetch the new head and validate it before claiming exact-head status.
- Final structural recount after evidence reclassification: 108 rows/unique IDs, zero duplicates; 51 Completed / 8 Partial / 49 Pending. Phase counts C/P/P: P0 7/0/1, P1 18/1/1, P2 6/1/3, P3 8/2/2, P4 11/0/4, P5 0/3/13, P6 1/1/13, P7 0/0/12. README phase names/order match.
- P2-04 is Partial pending direct deterministic connect-callback tests for mixed DNS, rebinding and localhost; implementation exists, but current tests cover only URI preflight. PR #50/P2-08 remains Pending.
- P1-17 completed on master run #52853103779. PR #94 full CI #52856701970 and PR #95 full CI #52857333808 passed; both remain Draft/unmerged. PR #94 fixes YamlDotNet 18.1.2/NU1903; PR #95 removes CS0618/CS8604 warnings but still inherits NU1903 from master.
- PR #93 remains Draft; PR #92 remains open/Draft. P0-07 awaits PR #93 merge and post-merge reconciliation. P1-18/P7-08a independent qualified review, remaining criterion evidence and operational gates remain open. No merge, closure, branch deletion or production action.


## Latest verified maintenance handoff — 2026-12-31

- PR #94 merged at `6d3fa6cfa62e5fb0beace3256390a5c97d881b2f`; exact `Validate master` run #911 (`52877647304`) passed. Automated cleanup run #203 (`52877891976`) succeeded and its source branch is absent.
- PR #95 merged at `61ea5f14af2a70511f75a8a32e5eeb463b6b862e`; exact `Validate master` run #912 (`52877995301`) passed: PostgreSQL 17, Release restore/build, BFF 32/32, Issuer 64/64, BFF PostgreSQL 24/24, Issuer Docker build; 120 passed, zero failed/skipped. Automated cleanup run #204 (`52878243929`) succeeded and its source branch is absent.
- The integrated fixes remove the prior YamlDotNet `NU1903`, EF Core `CS0618` and test nullability `CS8604` warnings. No suppressions were introduced.
- Current live inventory: 35 refs, 25 open PRs, 9 refs without an open PR; all nine compared against master `61ea5f14af2a70511f75a8a32e5eeb463b6b862e` and preserved. Protected refs: `master`, `poc/openiddict-dotnet11`.
- PR #93 remains open/Ready for review at the previously validated head `73f05ca36245c13dad197e59f24af78054337f9a`; its docs branch is being updated with this evidence and requires fresh exact-head docs-only validation. PR #92 remains open/Draft as a duplicate. No merge of #93 yet; P0-07 remains Pending.
- Roadmap structure/status unchanged: 108 criteria, 51 Completed / 8 Partial / 49 Pending. Criterion-level evidence review, P1-18/P7-08a independent qualified protocol/security review, operational and release gates remain open.
- No deployment, production migration, package publication, image push, ruleset change or production operation occurred.


## Canonical audit/alignment integration and P0-07 closure — 2026-12-31

- PR #93 merged at `933777a1af401d76bc7cb84f0112df279f8f9870`; exact post-merge docs-only validation run #914 succeeded. Automated cleanup run #206 succeeded and the source branch is absent.
- Issue #57, README, project status, roadmap, audit, execution plan, history, branch inventory and project memory identify the same current master and evidence state.
- P0-07 is Completed after PR #96 merged at `17cb3a613f61d9e7cc5586f3b93b02498faab776`, exact post-merge docs validation #918 passed and cleanup #210 removed its source branch. Roadmap totals: 52 Completed / 8 Partial / 48 Pending; Phase 0 is 8/0/0.
- Current live inventory: 34 refs, 24 open PRs, 9 refs without an open PR. All 24 open PR heads are present; all nine unmatched refs were compared against master `933777a1af401d76bc7cb84f0112df279f8f9870` and preserved. Protected refs: `master`, `poc/openiddict-dotnet11`.
- PR #92 remains open/Draft as a duplicate. No closure was performed. P1-18/P7-08a independent qualified protocol/security review and remaining operational/product criteria remain open.
- Latest full product validation remains run #912 on code-bearing master `61ea5f14af2a70511f75a8a32e5eeb463b6b862e` (120/120 tests and Docker); current master `933777a1af401d76bc7cb84f0112df279f8f9870` adds documentation only and passed docs-only validation #914.
- No deployment, production migration, package publication, image push, ruleset change or production operation occurred.


## Latest verified handoff — 2026-12-31 after PR #97

- At the time of this historical handoff, master was at `5c931fb1d81aa8c4042a50618fbcad6f1635a0d5`. Canonical implementation/documentation baseline: `933777a1af401d76bc7cb84f0112df279f8f9870`; full product validation remains run #912 on code-bearing SHA `61ea5f14af2a70511f75a8a32e5eeb463b6b862e` (120/120 passed). Subsequent PRs #98/#99 were documentation-only and passed exact post-merge docs validations #922/#924.
- PRs #93/#96/#97 merged at `933777a1af401d76bc7cb84f0112df279f8f9870`, `17cb3a613f61d9e7cc5586f3b93b02498faab776` and `5c931fb1d81aa8c4042a50618fbcad6f1635a0d5`; exact post-merge docs-only validations #914/#918/#920 passed and automated cleanup runs #206/#210/#212 removed their source branches.
- PRs #94/#95 remain integrated; exact master validations #911/#912 passed and cleanups #203/#204 removed their branches. Targeted NU1903, CS0618 and CS8604 warnings are absent; no suppressions were introduced.
- P0-07 is Completed. Roadmap: 108 unique criteria, 52 Completed / 8 Partial / 48 Pending; Phase 0 is 8/0/0. Percentages remain omitted pending criterion-level evidence review.
- Live inventory after PR #97 cleanup: 34 refs, 24 open PRs, 9 refs without an open PR; all nine were compared against current master `5c931fb1d81aa8c4042a50618fbcad6f1635a0d5` and preserved. Protected refs: `master`, `poc/openiddict-dotnet11`.
- PR #92 remains open/Draft as a duplicate. PR #45 remains open design work; PR #56 remains open/Draft and stacked; PR #50 remains open with prior CI on a historical base and needs current-base reconciliation; PR #68 remains open with prior docs CI on a stale branch. None is represented as integrated.
- Independent qualified protocol/security review P1-18/P7-08a, criterion-level evidence review, remaining product/operational gates and release/adoption remain open. No deployment, production migration, package publication, image push or production operation occurred.


## Historical handoff snapshot — 2026-12-31 after PR #98 (superseded by PR #99)

- Implementation branch: `master` (protected). Canonical implementation/documentation baseline: `933777a1af401d76bc7cb84f0112df279f8f9870`; code-bearing full-suite validation SHA: `61ea5f14af2a70511f75a8a32e5eeb463b6b862e` (run #912, 120/120 tests and Docker). Subsequent master commits after the canonical implementation baseline are documentation/status-only and were individually validated; see project history and current project status. Do not describe docs-only merge SHAs as product-code changes.
- PR #98 merged and cleanup #214 succeeded. PR #99 then merged at `6d2c5b431fe80081b144a28d75955daee7996dc4`; exact docs-only validation #924 passed and cleanup #216 removed its source branch. Current live inventory membership/counts after PR #99 cleanup: 34 refs, 24 open PRs, 9 unmatched refs; all nine remain preserved. Detailed ahead/behind values are anchored to the dated master snapshot `c03aac153f558a8de2b2642012f46985ea5eacd1`. Protected refs: `master`, `poc/openiddict-dotnet11`.
- P0-07 is Completed; roadmap totals are 52 Completed / 8 Partial / 48 Pending, Phase 0 is 8/0/0. Percentages remain omitted pending criterion-level evidence review.
- PR #92 remains open/Draft duplicate. PR #45 open design; PR #56 open/Draft stacked; PR #50 open and needs current-base reconciliation/fresh validation; PR #68 open with stale docs-only validation. None is integrated.
- Independent qualified protocol/security review P1-18/P7-08a, criterion-level evidence review and remaining operational/product gates remain open. No deployment, production migration, package publication, image push, ruleset change or production operation occurred.


## Latest stable handoff — 2026-12-31 after PR #99

- Implementation branch: `master` (protected). Canonical implementation/documentation baseline: `933777a1af401d76bc7cb84f0112df279f8f9870`; code-bearing full-suite validation SHA: `61ea5f14af2a70511f75a8a32e5eeb463b6b862e` (run #912, 120/120 tests and Docker). Subsequent master commits are documentation/status-only and passed their exact post-merge documentation validations.
- PR #99 merged at `6d2c5b431fe80081b144a28d75955daee7996dc4`; exact docs-only post-merge validation #924 passed and cleanup #216 succeeded; its source branch is absent.
- P0-07 is Completed; roadmap totals are 52 Completed / 8 Partial / 48 Pending, Phase 0 is 8/0/0. Percentages remain omitted pending criterion-level evidence review.
- Current live inventory membership/counts after PR #99 cleanup: 34 refs, 24 open PRs, 9 unmatched refs; all nine remain preserved. Detailed ahead/behind values are the dated snapshot against master `c03aac153f558a8de2b2642012f46985ea5eacd1`.
- PR #92 remains open/Draft duplicate. PR #45 open design; PR #56 open/Draft stacked; PR #50 open and needs current-base reconciliation/fresh validation; PR #68 open with stale docs-only validation. None is integrated.
- Independent qualified protocol/security review P1-18/P7-08a, criterion-level evidence review and remaining operational/product gates remain open. No deployment, production migration, package publication, image push, ruleset change or production operation occurred.
