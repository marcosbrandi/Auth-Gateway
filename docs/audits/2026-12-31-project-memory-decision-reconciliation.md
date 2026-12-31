# Auth-Gateway project-memory and decision-to-roadmap reconciliation

- Audit date: 2026-12-31
- Repository: marcosbrandi/Auth-Gateway
- Implementation branch: master
- Canonical implementation/documentation baseline: 933777a1af401d76bc7cb84f0112df279f8f9870
- Code-bearing validation SHA: 61ea5f14af2a70511f75a8a32e5eeb463b6b862e (Validate master #912; 120/120 tests and Issuer Docker build)
- Current documentation baseline inspected: master 25793ff1381c7bad9dd8188593ccb90bf133a77a
- Audit working revision before this addendum: PR #115 head 6234a4ef143d226024dee87647f43689c80cbed6

## Purpose and authority

This reconciliation adds persistent project memory and previously recorded owner decisions to the roadmap-to-code audit. It checks whether accepted product/architecture decisions have an explicit roadmap destination, whether proposals have been incorrectly promoted to commitments, and whether memory summaries agree with decision records and implementation.

PROJECT_MEMORY.md is an assistant handoff/index, not a normative source of product scope. Accepted ADRs and owner-approved policy documents are the decision sources; the roadmap is the project-owned delivery queue; the source tree establishes implementation status. Dated handoff entries in memory are historical snapshots and must not override the current top-level summary or canonical decision documents.

This audit does not authorize implementation, deployment, production migration, package publication, PR merge, PR closure or branch deletion.

## Decision-to-roadmap crosswalk

| Decision source | Accepted decision / scope | Roadmap mapping | Reconciliation result |
|---|---|---|---|
| ADR-001 — Responsibility Boundary | Auth-Gateway owns central identity/authentication; consumers own local profiles, roles, permissions, business authorization and application data. No shared consumer tables or cross-database joins. | P0-01; P4-02/P4-03; Phase 4 consumer ownership boundary. | Represented as an architectural constraint; no separate feature criterion is needed for each ownership rule. |
| ADR-002 — Stable External Identity Linking | One Account may have multiple ExternalIdentity records; identity is exact trusted issuer/provider namespace + opaque subject; no email-based linking; explicit proof and authenticated linking; stable Account subject. | P2-06 covers identity resolution only. New P2-11a–P2-11e capture missing lifecycle scope. | Gap found: central issuer-owned link/unlink, user preferences, recovery and profile refresh were not separately tracked. BFF consumer-local linking at P4-03 is distinct and does not close this gap. |
| Account Security Lifecycle Policy (SEC-01–SEC-14) | Five-minute step-up for critical operations; event-proportional revocation; one-year non-authenticating tombstone and controlled re-link; Account suspension and Administrator-role revocation; five-minute JWT access-token lifetime; recovery ladder and single-use codes; append-only minimized audit; two-year security/administration event retention and one-year access-log retention; allowlisted profile claims and configured-provider-only assurance claims. | P1-06/P1-07/P1-09/P1-10/P1-19; P2-11a–P2-11e; P3-11/P3-12/P3-13a–P3-13c; P5-03/P5-04/P5-15/P5-16. | Scope now explicit. A retention conflict with old 365-day audit wording was corrected in active roadmap/operations docs; historical dated records remain historical. |
| ADR-003 — OIDC Protocol and Client Flow | OIDC Provider, hosted login, Authorization Code + PKCE, server-side client/provider policy, exact redirect allowlists, OpenIddict selection and agreed session/token/logout behavior. | P1-01a–P1-17/P1-19; P3-01–P3-07; P4-01/P4-06/P4-08/P4-09. | Accepted protocol scope is represented; P1-19 records the five-minute access-token lifetime. Items still marked open in ADR-003 (e.g. some ID-token claims and cookie/CORS details) remain undecided, not silently approved requirements. |
| ADR-004 — Application Architecture | Modular monolith; Clean Architecture dependency boundaries; Vertical Slices; lightweight CQRS; application use cases own validation/authorization; no mandatory mediator, bus, project-per-concept or custom OIDC/crypto implementation. | P0-01. | P0-01 remains Partial because issuer endpoint handlers still combine application policy and EF persistence. Rejected defaults are architecture constraints, not feature milestones. |
| ADR-005 — Hosting and Deployment | Production hosting/deployment reference remains Proposed; no target, provider or topology approved. | P7-03/P7-04/P7-05/P7-06/P7-10. | Represented as pending approval gates. The reference topology is not an implementation commitment or deployment authorization. |
| ADR-006 — Dynamic External Provider Registry | Data-driven OIDC provider instances over code-defined protocol adapters, protected credentials, provider test-before-enable and client allowlists. | P2-01–P2-07; P3-08–P3-10. | Represented. Generic non-identity providers remain separate Phase 6 scope. |
| ADR-006 — Token-entry, OP-session and refresh-family association | Durable token-entry association, resource/family-scoped refresh rotation/replay, scoped logout and bounded token-entry cleanup. | P1-12–P1-16; P5-01–P5-04. | Represented, with audit-retention duration corrected below. The two ADR-006 identifiers remain distinct and unrenumbered. |
| ADR-007 — Aspire + Docker Development Environment | DEV uses Aspire; application/infrastructure workloads run in Docker; PostgreSQL data is isolated by database/user; integrated cross-repository AppHost ownership remains open. | New P0-08. | Partial. src/AuthGateway.AppHost/Program.cs defines PostgreSQL with persistent volume and a Dockerfile-backed issuer. The development guide says cross-repository integrated topology is conceptual/not implemented; run #912 does not evidence actual AppHost container execution. |
| ADR-008 — SSE live updates | SSE is the only approved one-way server-to-browser transport; HTTP remains authoritative; SignalR is rejected; no SSE endpoint is required without a live-update feature. | Cross-cutting architecture constraint; no standalone criterion until a qualifying live-update feature is approved. | Correctly trigger-based. Absence of an SSE endpoint is not a roadmap gap by itself; SignalR must not be introduced as fallback. |
| BFF public contract and reusable artifacts | Public API freeze precedes package publication; reusable Blazor components and exact namespace/project name AuthGateway.Templates; consumer adoption independently validated. | P4-12/P4-14/P4-15/P4-16; P7-02/P7-09a/P7-09b. | Represented. The sample application is not independent consumer adoption. |
| Persistent memory N+1 note / PR #68 | Batch-oriented queries/requests are proposed as a cross-ecosystem engineering rule; PR #68 is open and not integrated into Auth-Gateway master. | No active Auth-Gateway criterion added. | Not an adopted Auth-Gateway-specific decision. Keep as proposal until explicitly adopted; an open PR is not an approved requirement. |
| Persistent memory working rules | No direct master commits; no manual branch deletion; no production readiness/deployment/migration/package publication/consumer cutover without evidence and approval. | P0-03–P0-07; P7-02–P7-10; shared governance adoption P0-04/P0-05/P0-06. | Represented as governance/release constraints, not product features. |

## Newly explicit roadmap criteria

| ID | Atomic acceptance criterion | Status | Evidence / remaining condition |
|---|---|---|---|
| P0-08 | Auth-Gateway's independent DEV environment is orchestrated by Aspire and runs issuer and PostgreSQL workloads as Docker containers with persistent database storage. | Partial | src/AuthGateway.AppHost/Program.cs configures PostgreSQL with WithDataVolume() and a Dockerfile-backed issuer. The AppHost is present and the Issuer Docker image was built in run #912, but that run does not prove the AppHost launched both resources as containers. Cross-repository integrated AppHost ownership/composition remains open under ADR-007. |
| P1-19 | Issued JWT access tokens use the owner-decided five-minute lifetime, with residual validity after revocation explicitly documented. | Completed | Program.cs:113 configures SetAccessTokenLifetime(TimeSpan.FromMinutes(5)); TokenFlowTests.FullFlow_CodeTokensUserInfoAndSingleGrant asserts expires_in <= 300 at line 159. The Account Security Lifecycle Policy documents immediate refresh-grant revocation and residual access-token validity until expiry. Full source validation is recorded in run #912. |
| P2-11a | An authenticated Account can explicitly link a newly proven external identity using a provider-bound transaction, five-minute step-up and atomic exact-issuer/subject uniqueness enforcement. | Pending | Current source creates an Account for an unknown identity; no issuer-owned flow links a second identity to an existing authenticated Account. Schema/link-event persistence alone does not satisfy the flow. |
| P2-11b | Central unlink/re-link preserves stable Account subject, blocks removal of the last usable sign-in method, applies event-proportional revocation, retains a one-year non-authenticating tombstone and permits controlled re-link only to the former Account. | Partial | ExternalIdentity includes Unlinked/Tombstone fields; ProviderEndpoints.ResolveAccountAsync denies sign-in for an unexpired tombstone (source lines 322–350), and ProviderTests.TombstonedIdentity_DeniesSilentReregistration covers this denial (lines 540–565). Authenticated unlink/re-link, last-method safeguard and complete revocation/audit lifecycle are absent. |
| P2-11c | Account owners can enable or disable already-linked sign-in identities, with five-minute step-up for critical changes and global/client policy taking precedence over user preference. | Pending | Global provider enable/disable and login-time identity-state checks exist; account-owned preference UI/API and complete lifecycle are not implemented. |
| P2-11d | Account recovery follows the approved ladder: another linked identity, single-use hashed recovery codes, controlled support recovery with dual control, and separate last-administrator break-glass process. | Pending | Policy is approved, but recovery-code lifecycle and controlled support/break-glass workflows are not integrated. Email equality or mailbox access alone must never prove account ownership. |
| P2-11e | Provider profile refresh uses allowlisted claims, trusts assurance claims only from configured providers, preserves exact identity keys and never grants internal roles from upstream claims. | Pending | Policy is explicit; a complete profile-refresh workflow and claim-source/precedence behavior are not evidenced in integrated source. |
| P3-13a | Administrators can suspend, disable and reactivate central Accounts through an audited lifecycle-management flow. | Pending | AccountStatus values exist, but AdminEndpoints.MapAdminEndpoints (lines 104–106) registers no account suspension/reactivation route or corresponding lifecycle workflow. AdminTests.cs has no account suspension/reactivation test. |
| P3-13b | Suspending or closing an Account revokes all its OP sessions and refresh grants and denies new authorization/token issuance. | Partial | CentralSession.ResolveAsync (lines 136–143) rejects Suspended/Closed Accounts, but no integrated status-transition flow revokes all persisted sessions and refresh grants at the event boundary. No focused test asserts account suspension revokes existing sessions/grants. |
| P3-13c | Removing the Auth-Gateway Administrator role revokes administrative sessions/grants and immediately prevents stale administrator privileges from authorizing operations. | Partial | AdminEndpoints.AdministratorAsync (lines 870–907) records role changes and RequireAdministratorAsync (lines 913–944) rechecks the current role on every admin request, but existing administrative sessions/grants are not explicitly revoked. AdminTests.cs has no administrator-role grant/revocation or session-revocation test. |

## Retention discrepancy and correction

The owner-decided Account Security Lifecycle Policy, Section 6/SEC-12, specifies:
- security and administration events: two years, then purge/anonymize;
- access logs: one year, then purge/anonymize.

The prior roadmap P5-03/P5-04 and docs/operations/issuer-token-entry-retention.md described a 365-day SecurityAuditEvents purge. That conflicts with the specific account/security policy. The active roadmap and operations guide now use two years for security/administration audit events. The one-year access-log stream is separate and tracked by P5-15/P5-16. The approved 180-day refresh-history retention and 90-day OpenIddict token-entry creation-age cleanup remain distinct policies.

| ID | Atomic acceptance criterion | Status | Evidence / remaining condition |
|---|---|---|---|
| P5-15 | Access logs are retained for one year and then purged or anonymized under approved operational ownership and privacy controls. | Pending | The duration is recorded in SEC-12; no integrated access-log retention configuration or purge/anonymization evidence is recorded. |
| P5-16 | One-year access-log retention and purge/anonymization behavior is validated at the retention boundary. | Pending | No exact-boundary operational or automated validation evidence is recorded. |

## Memory quality and stale-snapshot handling

- The current top-level memory summary is the handoff snapshot; dated historical sections below it are not current status.
- Historical memory entries contain superseded branch counts, roadmap totals, PR states and older retention wording. They are preserved as history but must not populate current roadmap/status.
- The current memory summary must point to this crosswalk and use the same active criterion totals as the roadmap.
- The memory's N+1 note explicitly identifies PR #68 as proposed/not integrated; it is not promoted to an accepted Auth-Gateway requirement by this audit.
- No decision was inferred solely from memory where the corresponding ADR/policy was absent.

## Adjacent or historical notes not promoted to Auth-Gateway scope

The broader conversation memory also contains items that must not be silently imported into this repository's roadmap:

- A 2026-12-15 Blazor/MudBlazor/no-JavaScript baseline was recorded as a cross-project context note, not as an Auth-Gateway-specific owner decision in the current ADR set. It is not promoted to a new Auth-Gateway acceptance criterion by this audit. If the repository has an explicit project-specific decision, that source should be added to its ADR/policy record.
- Spotify application-level and user-delegated authorization, plus dynamic provider addition through MusicHub administration, were recorded as MusicHub/consumer integration context and prior assistant proposals. They may inform Phase 6's generic Other Providers design, but they do not establish an approved Spotify adapter or a Spotify-specific Auth-Gateway delivery commitment.
- A 2026-12-25 90-day refresh-history/audit retention proposal was explicitly not approved at that time. It must not override the later approved policy: 90-day OpenIddict token-entry cleanup is a separate implemented process; refresh history is 180 days; security/administration events are two years; access logs are one year.

The repository boundary remains Auth-Gateway only. No Rockpedia or other-project roadmap work has been imported.

## Resulting provisional inventory

- 120 criteria: 54 Completed / 11 Partial / 55 Pending.
- Phase 0: 6/3/0; Phase 1: 19/1/1; Phase 2: 7/1/7; Phase 3: 10/2/3; Phase 4: 11/0/4; Phase 5: 0/3/15; Phase 6: 1/1/13; Phase 7: 0/0/12.
- Percentages remain omitted. New criteria are included in the denominator; no percentage is published until the full criterion-level review is reconciled and reproducible.
- This is a documentation reconciliation on PR #115 branch; it is not integrated into master or validated on the exact merge SHA.

## Sources inspected

- PROJECT_MEMORY.md (top-level current handoff and dated historical snapshots).
- ADR-001 through ADR-008 (including both distinct ADR-006 records).
- docs/architecture/account-security-lifecycle-policy.md (SEC-01–SEC-14).
- docs/architecture/account-linking-lifecycle.md; docs/architecture/user-provider-preferences.md.
- docs/architecture/credentials-account-administration.md.
- docs/architecture/oidc-authentication-authorization-lifecycle.md; docs/architecture/oidc-token-session-contract.md.
- docs/operations/development-environment.md; docs/operations/issuer-token-entry-retention.md.
- src/AuthGateway.Domain/Entities.cs; src/AuthGateway.Issuer/ProviderEndpoints.cs; src/AuthGateway.Issuer/Program.cs; src/AuthGateway.Issuer/CentralSession.cs; src/AuthGateway.Issuer/AdminEndpoints.cs; src/AuthGateway.AppHost/Program.cs; tests/AuthGateway.Issuer.Tests/TokenFlowTests.cs; tests/AuthGateway.Issuer.Tests/ProviderTests.cs; tests/AuthGateway.Issuer.Tests/AdminTests.cs.
