# Atomic Denominator Proposal — Clean Audit Rebuild Step C

> **sealed-closed-snapshot** — historical snapshot, superseded for current state by [Project Status](../project-status.md). Do not use counts, baselines, inventories or status claims below as current state.

> **Step E synchronization (2026-12-31):** statuses are 53 Completed / 69 Partial / 68 Pending. Progress method: Completed = 1 point, Partial = 0.5 point, Pending = 0; parked/deferred items with explicit gates are outside the denominator. Overall progress is 87.5/190 = **46.1%**. Percentages measure evidenced criterion completion only, not security assurance or production readiness. See [Project Status](../project-status.md).

**Date:** 2026-12-31  
**Base:** `master` `9cdda04c13fbd282e332176dde56083a2195e73a` (PR #117 merged).  
**Inputs:** [Denominator rules](2026-12-31-denominator-and-synchronization-rules.md), [Decision crosswalk](2026-12-31-decision-crosswalk.md), the full `PROJECT_MEMORY.md`, and the provisional 108-criterion roadmap.

This is a **proposal for owner approval**. It decomposes composites, adds forgotten decisions exactly once, merges duplicates, rewrites tautological wording, and completes the parked/deferred register. It assigns **no final status** and publishes **no percentage**; Step D evidences Completed/Partial/Pending against integrated code and tests, and Step E synchronizes roadmap, README, status, memory, contracts and issue #57.

## Proposed denominator

| Phase | Proposed criteria |
|---|---:|
| Phase 0 — Governance and architecture foundation | 13 |
| Phase 1 — OIDC issuer and central session lifecycle | 37 |
| Phase 2 — Upstream Identity Providers and central identities | 29 |
| Phase 3 — Client credentialing, registration and administration | 47 |
| Phase 4 — Consumer BFF implementation | 20 |
| Phase 5 — Security, resilience and operations | 20 |
| Phase 6 — Other Providers platform | 13 |
| Phase 7 — Release and ecosystem adoption | 11 |
| **Total** | **190** |

Every phase P0–P7 is represented; no phase is excluded. Each criterion belongs to exactly one phase. Transversal results are counted once under the most specific criterion and referenced elsewhere without another point.

## Deduplication and removals from the provisional 108

- `P7-08a` is merged into `P1-18` (one independent protocol/security review, one point).
- `P4-16` is merged into `P7-09b` (one consumer adoption, one point).
- `P6-01` becomes a scope constraint, not a point: recording a direction is not a separately verifiable product result.
- `P6-11` is merged into `P6-02a`; a future coexistence claim is not Partial evidence today.
- `P4-13` remains intentionally unused. IDs are not renumbered to hide history.
- Implementation-plus-proof pairs remain separate only where the test coverage itself is the decided result (for example P2-08 and retention boundary tests); otherwise proof is Step D evidence for the same criterion.


## Phase 0 — Governance and architecture foundation (13)

| ID | Proposed atomic criterion | Origin / disposition |
|---|---|---|
| P0-01a | The .NET 11 solution has the adopted coarse Domain/Infrastructure/Issuer/BFF boundaries. | Split of P0-01 |
| P0-01b | Application use cases, validation, authorization and security policies sit in the Application boundary required by ADR-004, not in host endpoint handlers. | Split of P0-01 |
| P0-02 | PostgreSQL/EF Core persistence and the OpenIddict issuer foundation are integrated. | Existing, rewritten |
| P0-03a | CI runs documentation/link validation for documentation-only changes. | Split of P0-03 |
| P0-03b | CI runs source build, tests and Docker validation for source/configuration changes, without classifying them as documentation-only. | Split of P0-03 |
| P0-04 | Auth-Gateway explicitly adopts the exact Repo-Governance v1.5.0 commit. | Existing |
| P0-05 | Merged-branch cleanup deletes only after exact successful validation and preserves unsafe or unmatched refs. | Existing |
| P0-06a | Merged-branch cleanup preserves branches used as head or base of an open pull request. | Existing, widened |
| P0-06b | Abandoned-branch cleanup requires reviewed classification before any deletion. | Existing |
| P0-07 | README, roadmap, status, project memory and tracking issue identify one current baseline and consistent live inventory. | Existing |
| P0-08 | Independent Auth-Gateway DEV runs issuer and PostgreSQL in containers with a persistent volume through Aspire. | New: ADR-007 |
| P0-09 | Integrated ecosystem DEV shares one PostgreSQL server with a separate database and user per application. | New: ADR-007 |
| P0-10 | Containerized build, test and Development migration commands are documented and reproducible without a host .NET runtime or secrets in image/Git. | New: ADR-007 |

## Phase 1 — OIDC issuer and central session lifecycle (37)

| ID | Proposed atomic criterion | Origin / disposition |
|---|---|---|
| P1-01a | Discovery publishes issuer metadata and endpoints. | Existing |
| P1-01b | JWKS publishes signing-key metadata. | Existing |
| P1-02 | Authorization Code flow enforces PKCE S256 for confidential BFF and credentialed public SPA clients, with no downgrade. | Existing, widened |
| P1-03a | Authorization rejects an unregistered, unapproved, suspended or blocked client. | Split of P1-03 |
| P1-03b | Authorization enforces the client registered scopes and explicit resource audience. | Split of P1-03 |
| P1-04a | Access tokens carry only the decided claims, scopes and explicit audience; consumer roles are absent. | Existing, rewritten |
| P1-04b | ID tokens carry stable iss/sub, sid and auth_time under the decided claims profile. | Existing, rewritten |
| P1-05 | UserInfo returns only authorized subject claims for a valid access token. | Existing |
| P1-06a | Central OP sessions expire after 8 hours idle. | Split of P1-06 |
| P1-06b | Central OP sessions expire after 7 days absolute. | Split of P1-06 |
| P1-07a | Refresh rotation is atomic and single-flight with no grace window. | Split of P1-07 |
| P1-07b | Refresh replay revokes the exact family and its successor. | Split of P1-07 |
| P1-07c | An ambiguous or lost refresh response requires reauthentication and never reuses the consumed token. | Split of P1-07 |
| P1-08 | App-only logout revokes only the intended client/session scope and leaves the central session active. | Existing |
| P1-09 | Sign-out-everywhere terminates central sessions and revokes all intended grants/refresh families; delivery is counted in Phase 5. | Existing, narrowed |
| P1-10a | Security-relevant issuer events are recorded with minimized, secret-free metadata. | Split of P1-10 |
| P1-10b | Audit records are append-only, integrity-protected and exportable under audited access. | Split of P1-10 |
| P1-11 | Login, token, provider, registration and bootstrap flows enforce their configured rate limits. | Existing, widened |
| P1-12 | OpenIddict token entries are durably associated with OP session and client grant. | Existing |
| P1-13 | Refresh families are scoped by grant, session and resource. | Existing |
| P1-14 | Refresh fails closed when the persisted OP session is no longer live. | Existing |
| P1-15 | Missing or mismatched association context fails closed with safe diagnostics. | Existing |
| P1-16 | Token-entry cleanup is bounded, scheduled and advisory-locked. | Existing |
| P1-17 | The complete solution suite, including PostgreSQL tests and Docker build, passes on the exact integrated code state. | Existing |
| P1-18 | Independent OIDC protocol and security review is completed and findings are dispositioned; Phase 7 references this criterion without a second point. | Existing; absorbs P7-08a |
| P1-19 | Central hosted login is the standard sign-in surface; consumers never embed upstream provider login. | New: LOGIN-01 |
| P1-20 | SSO reuse repeats client access, provider, scope, audience and consent checks at every authorization. | New: FLOW-01 |
| P1-21 | A session authenticated through a provider the client does not allow requires fresh authentication through an allowed provider or denial. | New: FLOW-02 |
| P1-22 | Explicit consent is requested only for sensitive scopes; ordinary login shows no consent screen. | New: FLOW-03 |
| P1-23 | Granted consent is remembered, expandable only with new consent, and revocable with immediate access effect. | New: FLOW-03/04 |
| P1-24 | Exactly one grant exists per account and client and is reused across logins. | New: FLOW-04 |
| P1-25 | Authorization codes live 2 minutes, are single-use, and are bound to client, redirect, PKCE and session. | New: FLOW-05 |
| P1-26 | offline_access is off by default and issued only to a credentialed client after sensitive-scope consent. | New: FLOW-08 |
| P1-27 | Access tokens are 5-minute JWTs; residual validity until expiry is the documented revocation bound. | New: FLOW-12 |
| P1-28 | Step-up authentication preserves sid and appends an immutable authentication event bound to identity/provider evidence. | New: FLOW-11 |
| P1-29 | Sign-out-everywhere requires explicit confirmation and antiforgery protection. | New: FLOW-09 |
| P1-30 | Scope-set representation and consent lookup are canonical across resource and policy version; material policy change invalidates prior consent. | New: DATA-04 |

## Phase 2 — Upstream Identity Providers and central identities (29)

| ID | Proposed atomic criterion | Origin / disposition |
|---|---|---|
| P2-01 | A generic OIDC upstream adapter performs discovery, authorization, PKCE, code exchange and ID-token validation. | Existing |
| P2-02a | Provider instances have persisted configuration and protected secret references. | Split of P2-02 |
| P2-02b | Provider eligibility policy data distinguishes global, client and user layers. | Split of P2-02 |
| P2-03 | Discovery metadata and provider endpoint URIs are validated before use. | Existing |
| P2-04 | Connect-time DNS validation/pinning rejects unsafe or mixed answers and avoids proxy/redirect behavior. | Existing |
| P2-05 | Upstream ID tokens are validated for issuer, signature, audience, lifetime and transaction binding. | Existing |
| P2-06a | External identity resolution uses exact provider namespace plus exact opaque subject. | Split of P2-06 |
| P2-06b | Email or display-name matching never resolves, links or merges an identity. | Split of P2-06 |
| P2-07a | Login eligibility enforces global provider enablement server-side. | Split of P2-07 |
| P2-07b | Login eligibility enforces the client provider allowlist server-side. | Split of P2-07 |
| P2-07c | Login eligibility enforces user-linked and user-enabled methods server-side. | Split of P2-07 |
| P2-08 | Deterministic tests cover mixed DNS answers, rebinding and localhost/private resolution at connect time. | Existing |
| P2-09 | Provider lifecycle and security review findings are closed or explicitly accepted. | Existing |
| P2-10 | The selected production provider set is operationally validated; provider selection itself is usage, not construction. | Existing, narrowed |
| P2-11 | One account may hold multiple external identities, and one external identity belongs to at most one account under concurrency. | New: ADR-002 |
| P2-12 | Central linking requires an authenticated account and fresh proof of control of the new identity. | New: ADR-002 |
| P2-13 | Linking an identity owned by another account is rejected without moving or merging accounts. | New: ADR-002 |
| P2-14 | Central unlink preserves the account and consumer local profiles. | New: ADR-002 |
| P2-15 | The last usable sign-in method cannot be unlinked or disabled without approved recovery. | New: ADR-002 |
| P2-16 | Central sub remains stable across link and unlink. | New: ADR-002 |
| P2-17 | Account plus first external identity creation is atomic and idempotent under concurrency. | New: ADR-002/REG |
| P2-18 | Adding a linked identity is atomic and concurrency-safe. | New: ADR-002 |
| P2-19 | Users can connect, enable, disable and unlink their own methods; disable is distinct from unlink and never overrides global/client policy. | New: LOGIN-02 |
| P2-20 | Unlink creates a one-year non-authenticating tombstone with the identifier protected at rest and controlled re-link rules. | New: SEC-08/09 |
| P2-21 | Profile refresh updates only allowlisted claims without re-keying identity or granting roles; trusted auth_time/amr/acr rules are enforced. | New: SEC-13/14 |
| P2-22 | Disabling a provider blocks new sign-ins without deleting linked identities. | New: provider lifecycle |
| P2-23 | Provider deletion is allowed only with no linked identities; otherwise decommission/tombstone preserves identity history. | New: provider lifecycle |
| P2-24 | Provider edit, namespace change, enable/disable and decommission are admin-authorized and audited. | New: provider lifecycle |
| P2-25 | Provider secrets are encrypted at rest under an external key and rotatable without returning the old secret. | New: provider lifecycle |

## Phase 3 — Client credentialing, registration and administration (47)

| ID | Proposed atomic criterion | Origin / disposition |
|---|---|---|
| P3-01a | A non-admin requester can request a new client in the UI; no authentication is possible before approval. | Split of P3-01 |
| P3-01b | Client IDs are unique and immutable. | Split of P3-01 |
| P3-02a | An administrator can approve a pending client request, activating it with audit. | Split of P3-02 |
| P3-02b | An administrator can reject a pending client request with audit and no credential issuance. | Split of P3-02 |
| P3-03 | Closed client categories distinguish confidential BFF, credentialed SPA and service; category alone does not claim a service flow. | Existing, narrowed |
| P3-04 | Redirect URIs are exact HTTPS allowlist entries with no wildcard or open redirector. | Existing, rewritten |
| P3-05 | Per-client provider allowlist and assignment data are persisted and administered; enforcement is counted in P2-07b and P3-33. | Existing, narrowed |
| P3-06 | Generated client secrets are shown only once at creation or rotation. | Existing |
| P3-07 | Client secret verification uses stored verifiers, never recoverable plaintext. | Existing |
| P3-08 | Administrators can register and configure provider instances through the management flow. | Existing |
| P3-09 | Provider client secrets are write-only in management reads and responses. | Existing |
| P3-10 | A successful provider connection test after the last configuration change is required before enabling. | Existing |
| P3-11 | Administrator recovery procedures are documented and operationally validated. | Existing |
| P3-12 | Production bootstrap and database migration procedures are documented and reviewed; execution remains gated. | Existing |
| P3-13 | Admin block of a credentialed SPA revokes grants/refresh and prevents authorize and refresh use, with audit. | New: CLI-05 |
| P3-14 | Post-logout URIs are a separate exact HTTPS allowlist. | New: CLI-09 |
| P3-15 | Origin/CORS entries are a separate exact HTTPS allowlist with no wildcard. | New: CLI-09 |
| P3-16 | Back-Channel Logout destinations block private/metadata IPs, resist DNS rebinding and never follow redirects. | New: CLI-09 |
| P3-17 | Client and redirect are validated before the hosted login page is shown. | New: CLI-09 |
| P3-18 | Client Manager delegation permits only metadata view, own-client provider selection, safe JSON generation, redirect view/change request, docs/status and authorized audit history. | New: CLI-02 |
| P3-19 | Redirect, scope, credential, suspension and block changes remain admin-only against Client Manager attempts. | New: CLI-02/03 |
| P3-20 | Secret rotation provides the decided short overlap, then the old secret dies; compromise effect and audit are recorded. | New: CLI-07; contradiction reserved |
| P3-21 | private_key_jwt client authentication is supported as the decided optional method. | New: CLI-07 |
| P3-22 | One registration per environment enforces separate IDs, redirects, credentials, audiences and provider policy; dev holds no production scopes. | New: CLI-10 |
| P3-23 | Client suspension/block stops new flows, revokes grants/refresh, enqueues Back-Channel Logout and notifies the Client Manager. | New: CLI-11 |
| P3-24 | Client decommission is a separate terminal state preserving audit history. | New: CLI-11 |
| P3-25 | Client creation, approval, change, rotation and block emit the mandatory secret-free audit catalog. | New: CLI audit |
| P3-26 | Per-client access policy supports open, invitation-only and assigned-only modes. | New: REG-01 |
| P3-27 | A new consumer client defaults to open through enabled providers. | New: REG-02 |
| P3-28 | The first-party admin portal is restrictive with no public signup; only designated or invited administrators enter. | New: REG-04 |
| P3-29 | Invites are client-bound, single-use, expiring, hash-only, revocable and audited. | New: REG-05 |
| P3-30 | Administrators and the responsible Client Manager can issue invites; others cannot. | New: REG-07 |
| P3-31 | Emergency switch stops new registrations without disabling existing accounts. | New: REG-09 |
| P3-32 | Registration anti-abuse applies rate limits and generic non-enumerating errors without closing open registration. | New: REG anti-abuse |
| P3-33 | Closed-client access is re-evaluated at every authorization, including SSO; an existing account gains no automatic access. | New: REG-06 |
| P3-34 | New accounts are quarantined from closed clients and sensitive actions until verification passes. | New: REG quarantine |
| P3-35 | Approved verification activates a Pending account to Active with audit. | New: activation |
| P3-36 | Critical actions require reauthentication no more than 5 minutes old, bound to session and operation. | New: SEC-01/02 |
| P3-37 | Account suspension revokes all sessions/grants/refresh and denies new tokens. | New: SEC-05 |
| P3-38 | Removing the administrator role revokes admin sessions/grants and re-evaluates immediately. | New: SEC-06 |
| P3-39 | Single-use recovery codes provide the second recovery rung without email shortcuts. | New: SEC-10 |
| P3-40 | Controlled support recovery requires dual control, delay/notification and audit, with no impersonation or silent merge. | New: SEC-10 |
| P3-41 | Last-admin break-glass recovery is separate, audited and cannot reopen ordinary bootstrap. | New: SEC-10 |
| P3-42 | First-admin bootstrap uses a one-time expiring out-of-band secret, explicit identity linking, idempotency, concurrency safety and audit, then dies forever. | New: bootstrap |
| P3-43 | Portal roles are exactly User and Administrator, enforced server-side, and never become consumer roles. | New: roles |
| P3-44 | Promotion/demotion is admin-only with step-up, no self-change, audit and last-admin protection. | New: roles |
| P3-45 | Consumer provider wizard saves the allowlist server-side and generates secret-free JSON with stable keys, stale-entry revalidation and audit. | New: wizard |

## Phase 4 — Consumer BFF implementation (20)

| ID | Proposed atomic criterion | Origin / disposition |
|---|---|---|
| P4-01 | BFF login uses Authorization Code + PKCE with tokens and verifier server-side. | Existing, rewritten |
| P4-02 | BFF resolves/provisions consumer-owned local identity only from validated iss+sub. | Existing |
| P4-03 | Consumer-local account linking uses the explicit authenticated one-time transaction and preserves the original session. | Existing, narrowed |
| P4-04 | BFF durable sessions use opaque hash-only cookie handles and Data Protection-protected payloads in the consumer store. | Existing, rewritten |
| P4-05 | Concurrent refresh uses database lease, fencing and conditional commit; expired lease never authorizes reuse. | Existing, rewritten |
| P4-06a | BFF local logout terminates the local session before any OP redirect. | Split of P4-06 |
| P4-06b | RP-Initiated logout failure never undoes completed local logout. | Split of P4-06 |
| P4-06c | Logout revokes the refresh token, including local-only logout and OP unavailability handling. | Split of P4-06 |
| P4-07 | State-changing browser requests enforce CSRF protection with the token held only in memory. | Existing, rewritten |
| P4-08 | BFF validates issuer Back-Channel Logout tokens and durably invalidates matching local sessions before acknowledgement. | Existing, rewritten |
| P4-09 | Back-Channel Logout replay protection rejects duplicate tokens within the retained window. | Existing |
| P4-10 | A consumer sample compiles against the current BFF implementation. | Existing |
| P4-11 | PostgreSQL-backed tests cover durable BFF sessions, coordination and consumer-owned migration boundary. | Existing, rewritten |
| P4-12a | Frozen provisioning and account-linking hook signatures match the owner-approved contract. | Split of P4-12 |
| P4-12b | Remaining public options, session DTO, routes, registration, DI lifetimes, credential provider, templates and versioning are frozen and reviewed. | Split of P4-12 |
| P4-14a | Same-origin Blazor WASM integration is proven in a real browser with no custom JavaScript. | Split of P4-14 |
| P4-14b | Optional login component only presents/starts the flow, discovers providers dynamically and receives no per-provider parameters. | Split of P4-14 |
| P4-15 | AuthGateway.Templates is implemented and validated. | Existing |
| P4-17 | Consumer validation contract checks issuer, audience, signature, expiry and required claims. | New: ADR-001/003 |
| P4-18 | Consumer local session lifetime never exceeds the central ceiling and does not survive central-session loss without reauthentication. | New: FLOW-13 |

## Phase 5 — Security, resilience and operations (20)

| ID | Proposed atomic criterion | Origin / disposition |
|---|---|---|
| P5-01 | 180-day refresh-history purge is bounded and FK-safe. | Existing |
| P5-02 | Refresh-history purge has PostgreSQL boundary and idempotency tests. | Existing |
| P5-03 | Security/administration audit purge enforces the decided two-year retention with bounded FK-safe deletion. | Rewritten: SEC-12; contradiction reserved |
| P5-04 | Two-year audit purge has PostgreSQL boundary and idempotency tests. | Rewritten: SEC-12 |
| P5-05 | Issuer persists durable Back-Channel Logout delivery intents for affected sessions/clients. | Existing |
| P5-06 | Issuer materializes a stable encrypted Logout Token with recoverable sid for retries. | Existing, rewritten |
| P5-07 | Issuer records delivery attempts and outcomes durably. | Existing |
| P5-08 | Issuer sends Back-Channel Logout with redirects disabled and bounded transport behavior. | Existing |
| P5-09 | Issuer retries transient failures and dead-letters exhausted deliveries. | Existing |
| P5-10 | Sign-out-everywhere enqueues every affected client/session pair. | Existing |
| P5-11 | BFF crash and ambiguous-outcome recovery behavior is complete for documented scenarios. | Existing |
| P5-12 | Telemetry exporters, actionable alerts and retention settings are implemented. | Existing, narrowed |
| P5-13a | Consumer backup/restore and incident-response procedures are documented. | Existing |
| P5-13b | Consumer backup/restore and incident-response drills are executed and recorded. | Existing |
| P5-14a | Consumer endpoint exposure and network policy are operationally validated. | Existing, narrowed |
| P5-14b | Consumer secret, certificate and Data Protection key lifecycle is operationally validated. | Existing, narrowed |
| P5-15 | Access-log purge enforces the decided one-year retention with bounded deletion. | New: SEC-12 |
| P5-16 | One-year access-log purge has boundary and idempotency tests. | New: SEC-12 |
| P5-17 | Central account/provider deactivation propagates revocation to dependent sessions, grants and consumers. | New: lifecycle propagation |
| P5-18 | Unlink/disable revokes only dependent sessions/grants using immutable provenance and enqueues notice atomically. | New: SEC-04 |

## Phase 6 — Other Providers platform (13)

| ID | Proposed atomic criterion | Origin / disposition |
|---|---|---|
| P6-02a | Product model represents Identity Providers and Other Providers as distinct categories and preserves OIDC federation as its own category. | Existing; absorbs P6-11 |
| P6-02b | Administration UX labels and presents Identity Providers separately from Other Providers. | Existing |
| P6-03 | Generic provider lifecycle and capability model are defined and accepted. | Existing |
| P6-04 | Generic adapter contracts are defined and accepted. | Existing |
| P6-05 | Application-level credentials and scoped retrieval are defined and implemented. | Existing |
| P6-06a | Other Providers credentials use a defined secret-custody boundary. | Existing |
| P6-06b | Other Providers credentials support controlled rotation. | Existing |
| P6-06c | Other Providers credential access and lifecycle changes are audited. | Existing |
| P6-07 | User-delegated OAuth/token custody is defined and implemented. | Existing |
| P6-08 | Delegated token refresh and revocation lifecycle is implemented and tested. | Existing |
| P6-09a | Other Providers consumer grants and authorization boundaries are implemented. | Existing |
| P6-09b | Other Providers grant activity is auditable and diagnosable. | Existing |
| P6-10 | A first non-identity provider is integrated end-to-end with a consumer contract. | Existing |

## Phase 7 — Release and ecosystem adoption (11)

| ID | Proposed atomic criterion | Origin / disposition |
|---|---|---|
| P7-01 | Project release and versioning policy is finalized and approved. | Existing |
| P7-02 | Supported BFF packages are published only after API freeze and explicit owner authorization. | Existing |
| P7-03 | Deployment topology and public issuer/network boundaries are approved in the joint final phase. | Existing, narrowed |
| P7-04 | Production secrets, signing keys and Data Protection key management are implemented and validated. | Existing, rewritten |
| P7-05 | Production-like migration/bootstrap rehearsal validates procedure and recovery path. | Existing |
| P7-06 | Coordinated backup/restore and disaster-recovery drills demonstrate explicit RPO/RTO. | Existing |
| P7-07 | Monitoring and alerting are operationally validated in the production environment. | Existing, narrowed |
| P7-08b | Production operations and incident-response runbooks are completed and reviewed. | Existing |
| P7-09a | Consumer integration contracts are agreed and validated through consumer-owned PRs. | Existing |
| P7-09b | At least one consumer completes staged adoption through its own validated PR; Phase 4 references this without a second point. | Existing; absorbs P4-16 |
| P7-10 | Production-readiness review is completed and explicit owner authorization is recorded. | Existing |

## Constraints with no point

- Auth-Gateway owns central account/federation/session/policy; consumers own local profile, roles, permissions and business authorization.
- Identity is validated `(iss, sub)` only; email/domain never proves identity, linking, recovery, administration, invite or authorization.
- Separate database/user per application; no shared tables or cross-database joins.
- Confidential consumer-owned BFF is the browser standard; no shared Auth-Gateway BFF, tokens never reach the browser.
- Enabled upstream providers are a usage/configuration decision; no fixed initial set is construction work.
- Legacy code is not carried into new versions; repository artifacts and UI text are English.
- ADR-008 requires no SSE endpoint without an approved live-update feature; SignalR is rejected.
- A database dump must yield no usable credential.
- No production migration, deployment, package publication or consumer cutover is implied by any criterion above.

## Parked / deferred register (outside the proposed denominator)

Each item enters the active denominator only through its named gate and an owner-approved denominator change.

| Item | State | Gate |
|---|---|---|
| ADR-005 HML/PRD hosting/deployment | Proposed | Joint final-phase owner decision; reference topology is non-binding |
| LOGIN-05 consumer SDK/redirect helper | Deferred | Stable protocol integration plus owner decision |
| CLI-12 Client Manager domain verification | Deferred | Initial release plus owner decision |
| TOK-12 machine-to-machine/service flow | Deferred | Approved service-principal, credential, audience, scope and audit contract |
| Fine SPA conditions | Proposed | Owner decision on storage, refresh persistence, scopes, lifetimes and topology |
| CLI-06 grant types beyond Authorization Code + PKCE | Proposed | Owner-approved grant contract |
| CLI-08 detailed scope/audience model | Proposed | Owner-approved scope/audience contract |
| LOGIN-06 client branding/logo | Open | Owner decision |
| LOGIN-07 single-provider auto-redirect | Open | Owner decision |
| Login hint representation | Open | Contract decision without granting access by hint |
| REG operational values/mechanics | Proposed | Owner-approved limits, verification mechanics, invite lifetime and emergency procedure |
| Dynamic-provider open items | Open | Adapter capability, health/test, second-admin, Microsoft account-type and non-OIDC decisions |
| Wizard open items | Open | Location, permission, save/review, snippet, framework and download decisions |
| Preference open items | Open | Account-wide versus per-client enablement and persistence decisions |
| Blazor distribution/compatibility/styling/versioning | Proposed/Open | Package decision before publication counting |
| Native clients | Parked | Closed client-type set changed by owner decision |
| mTLS client authentication | Parked | Owner decision superseding “out for now” |
| Account merge | Parked | Separate controlled process outside first release |
| Personal API keys | Parked | Separate scoped-key contract; never replaces OIDC |
| Account deletion/legal retention | Parked | Legal/retention decision |
| Exact SEC-03 provenance model | Proposed | Model decision; outcome criteria remain active |
| SEC-13 profile fields/precedence/trigger | Open | Profile contract decision |
| ADR-006 renumbering | Parked | Owner decision; cite both records by title/file until then |
| Joint integrated-DEV AppHost ownership | Gated | Ecosystem ownership decision; P0-09 outcome remains active |
| Future SSE live-update features | Trigger-based | Approved feature creates its own criterion |
| DATA-07 tamper-evidence mechanics | Open | Mechanics decision; P1-10b outcome remains active |
| Online token checking/introspection | Parked | Future operation requiring immediate revocation |
| Sibling-subdomain BFF topology | Parked | Exact CORS and browser-test gate |
| N+1 rule from PR #68 | Proposed | Own disposition; not integrated into master |
| Unreleased Repo-Governance changes | Not adopted | Published release plus Auth-Gateway adoption PR |

## Reserved contradictions — not decided here

1. **MudBlazor scope:** whether the ecosystem MudBlazor/dashboard standard governs hosted login/admin literally, or consumer/future Blazor UI with explicit exceptions for framework-neutral login component and server-side hosted surfaces. No dashboard criterion is added or discarded until the owner decides.
2. **Secret-rotation overlap:** CLI-07 decided short overlap; integrated rotation replaces immediately. P3-20 records the decided outcome; Step D evidences divergence unless the owner changes the decision.
3. **SEC-12 retention:** decided two years security/administration audit and one year access logs versus 365-day wording in older documents. P5-03–P5-04/P5-15–P5-16 record the decided outcome; documentary correction belongs to Step E.
4. **Duplicate ADR-006:** both records remain distinct and unrenumbered pending owner decision.
5. **Additional parked items:** the register above is proposed for owner approval; silence does not exclude an item.

## Next step

Owner approval of this denominator (including any additions, removals or phase moves) opens Step D: evidence review of every criterion against integrated code, named tests and exact-SHA validation, downgrading divergent Completed claims. No percentage is calculated in Step C.

