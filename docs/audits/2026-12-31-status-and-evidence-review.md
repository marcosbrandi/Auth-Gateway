# Status and Evidence Review — Clean Audit Rebuild Step D

> **sealed-closed-snapshot** — historical snapshot, superseded for current state by [Project Status](../project-status.md). Do not use counts, baselines, inventories or status claims below as current state.

> **Step E synchronization (2026-12-31):** this sealed snapshot was synchronized at Step E; current statuses and percentages are derived in [Project Status](../project-status.md) from the canonical register.
**Date:** 2026-12-31  
**Base:** `master` `18cfca6495ddb44a72e09153eec043f3e6b232bb` (PR #118 merged; exact post-merge `validate` run 53048148062 succeeded).  
**Owner approval:** the 190-criterion denominator was approved on 2026-12-31 and PR #118 was authorized and merged.  
**Code evidence baseline:** code-bearing `61ea5f14af2a70511f75a8a32e5eeb463b6b862e`, full validation run #912 (52877995301), 120/120 tests and Issuer Docker build. The diff from that SHA to the base above is documentation only.
Inputs were the full `PROJECT_MEMORY.md`, the approved [atomic denominator](2026-12-31-atomic-denominator-proposal.md), integrated source, tests, workflows, samples and operations documents. **Completed** requires the complete condition integrated and demonstrated by a named test or exact workflow run. **Partial** requires a demonstrable integrated part with the missing part named. Schema, fields, instrumentation or prerequisites without the outcome are **Pending**. No percentage is published in Step D; Step E synchronizes roadmap, README, status, memory, contracts and issue #57 before any percentage is calculated.
## Counts

| Phase | Completed | Partial | Pending | Total |
|---|---:|---:|---:|---:|
| Phase 0 — Governance and architecture foundation | 7 | 5 | 1 | 13 |
| Phase 1 — OIDC issuer and central session lifecycle | 17 | 19 | 1 | 37 |
| Phase 2 — Upstream Identity Providers and central identities | 5 | 14 | 10 | 29 |
| Phase 3 — Client credentialing, registration and administration | 12 | 22 | 13 | 47 |
| Phase 4 — Consumer BFF implementation | 12 | 5 | 3 | 20 |
| Phase 5 — Security, resilience and operations | 0 | 4 | 16 | 20 |
| Phase 6 — Other Providers platform | 0 | 0 | 13 | 13 |
| Phase 7 — Release and ecosystem adoption | 0 | 0 | 11 | 11 |
| **Total** | **53** | **69** | **68** | **190** |

## Downgrades and divergent claims

- P0-03b, P1-09, P2-04, P3-03, P3-06 and P3-07 are Partial, not Completed: CI scope misclassifies sample/workflow source, sign-out-everywhere fan-out is incomplete, deterministic DNS tests are absent, Service is not isolated, and secret disclosure/verifier evidence is incomplete.
- P3-20 records the decided short overlap as Partial because integrated rotation replaces the secret immediately.
- P5-17 is Partial only for passive deactivation denial; active propagation and consumer notice remain missing.
- P6-02a is Pending; future coexistence does not earn Partial credit.

## Phase 0 — Governance and architecture foundation (13)

| ID | Criterion | Status | Evidence / gap |
|---|---|---|---|
| P0-01a | The .NET 11 solution has the adopted coarse Domain/Infrastructure/Issuer/BFF boundaries. | Completed | Solution projects and net11.0 build in run #912. |
| P0-01b | Application use cases, validation, authorization and security policies sit in the Application boundary required by ADR-004, not in host endpoint handlers. | Partial | No Application boundary; endpoint handlers use DbContext for validation/authorization/EF/audit. Extracted services remain in Issuer host. |
| P0-02 | PostgreSQL/EF Core persistence and the OpenIddict issuer foundation are integrated. | Completed | Npgsql/OpenIddict/EF migrations; PostgreSqlMigrationTests in run #912. |
| P0-03a | CI runs documentation/link validation for documentation-only changes. | Completed | Markdown-link validation and exact docs-only runs recorded. |
| P0-03b | CI runs source build, tests and Docker validation for source/configuration changes, without classifying them as documentation-only. | Partial | Downgraded: samples/**/*.cs and workflow YAML are classified docs-only, skipping build/tests/Docker. |
| P0-04 | Auth-Gateway explicitly adopts the exact Repo-Governance v1.5.0 commit. | Completed | SHARED-GOVERNANCE pins v1.5.0 exact commit; adoption validation recorded. |
| P0-05 | Merged-branch cleanup deletes only after exact successful validation and preserves unsafe or unmatched refs. | Completed | Cleanup workflow requires exact successful merge-SHA validation; real cleanup runs recorded. |
| P0-06a | Merged-branch cleanup preserves branches used as head or base of an open pull request. | Completed | Both cleanup workflows preserve open-PR head/base, fail-closed. |
| P0-06b | Abandoned-branch cleanup requires reviewed classification before any deletion. | Completed | Reviewed allowlist cleanup with expected SHA/validation/reason; reviewed execution recorded. |
| P0-07 | README, roadmap, status, project memory and tracking issue identify one current baseline and consistent live inventory. | Partial | README/roadmap/status/issue/memory still identify different baselines/inventories; Step E synchronization remains. |
| P0-08 | Independent Auth-Gateway DEV runs issuer and PostgreSQL in containers with a persistent volume through Aspire. | Partial | AppHost declares PostgreSQL volume and issuer container; Aspire orchestration runtime not validated. |
| P0-09 | Integrated ecosystem DEV shares one PostgreSQL server with a separate database and user per application. | Pending | Only one auth-gateway-db; no shared server with per-app database/user. |
| P0-10 | Containerized build, test and Development migration commands are documented and reproducible without a host .NET runtime or secrets in image/Git. | Partial | Issuer Dockerfile builds; documented reproducible container build/test/migration commands without host .NET are missing. |

## Phase 1 — OIDC issuer and central session lifecycle (37)

| ID | Criterion | Status | Evidence / gap |
|---|---|---|---|
| P1-01a | Discovery publishes issuer metadata and endpoints. | Completed | Discovery_AdvertisesCodeFlowPkceAndJwks. |
| P1-01b | JWKS publishes signing-key metadata. | Completed | Jwks_PublishesSigningKey. |
| P1-02 | Authorization Code flow enforces PKCE S256 for confidential BFF and credentialed public SPA clients, with no downgrade. | Partial | PKCE S256 enforced and wrong verifier rejected; no plain/missing downgrade test. |
| P1-03a | Authorization rejects an unregistered, unapproved, suspended or blocked client. | Partial | Unknown/blocked client tested; PendingApproval/Suspended/Rejected states only in code. |
| P1-03b | Authorization enforces the client registered scopes and explicit resource audience. | Partial | Scopes/audience forced in code; no explicit resource registration or unregistered-scope test. |
| P1-04a | Access tokens carry only the decided claims, scopes and explicit audience; consumer roles are absent. | Partial | TokenPrincipal claims/scopes/resource in code; payload aud/scopes/no-roles not asserted. |
| P1-04b | ID tokens carry stable iss/sub, sid and auth_time under the decided claims profile. | Partial | sub/sid asserted; auth_time payload/stability not asserted. |
| P1-05 | UserInfo returns only authorized subject claims for a valid access token. | Partial | UserInfo profile and 401 tested; omission without profile/sid not asserted. |
| P1-06a | Central OP sessions expire after 8 hours idle. | Completed | IdleExpiredSession_RequiresSignInAgain; 8h idle in CentralSession. |
| P1-06b | Central OP sessions expire after 7 days absolute. | Partial | 7d ceiling in code/cookie; absolute-expiry session test missing. |
| P1-07a | Refresh rotation is atomic and single-flight with no grace window. | Completed | ConcurrentRefreshReuse single winner; zero leeway; rotation without grace. |
| P1-07b | Refresh replay revokes the exact family and its successor. | Completed | RefreshReplay_RevokesSuccessorAndFamily. |
| P1-07c | An ambiguous or lost refresh response requires reauthentication and never reuses the consumed token. | Partial | Consumed token dies/replay revokes; issuer-side lost-response reauthentication not simulated. |
| P1-08 | App-only logout revokes only the intended client/session scope and leaves the central session active. | Completed | AppOnlyLogout tests; central session survives. |
| P1-09 | Sign-out-everywhere terminates central sessions and revokes all intended grants/refresh families; delivery is counted in Phase 5. | Partial | Downgraded: sessions/families revoked, but ClientGrant records remain and delivery enqueue covers only initiating session per grant. |
| P1-10a | Security-relevant issuer events are recorded with minimized, secret-free metadata. | Completed | SecurityAudit minimized events with audit assertions. |
| P1-10b | Audit records are append-only, integrity-protected and exportable under audited access. | Partial | Persisted audit/admin view; no integrity protection, export, or audited audit access. |
| P1-11 | Login, token, provider, registration and bootstrap flows enforce their configured rate limits. | Partial | Global and flow limiters in code; only login limit tested; per-instance storage. |
| P1-12 | OpenIddict token entries are durably associated with OP session and client grant. | Completed | TokenEntryAssociationHandler, request transaction, migration, PostgreSQL assertions. |
| P1-13 | Refresh families are scoped by grant, session and resource. | Completed | RefreshFamilies_AreIsolatedByResourceAndUniqueWhileActive. |
| P1-14 | Refresh fails closed when the persisted OP session is no longer live. | Completed | Refresh_RequiresLiveCentralSession_EvenWithOfflineAccess. |
| P1-15 | Missing or mismatched association context fails closed with safe diagnostics. | Partial | Missing association fails closed with safe audit; mismatch variants only in code. |
| P1-16 | Token-entry cleanup is bounded, scheduled and advisory-locked. | Partial | Bounded idempotent cleanup/options/schedule tested; advisory lock untested. |
| P1-17 | The complete solution suite, including PostgreSQL tests and Docker build, passes on the exact integrated code state. | Completed | Run #912 on code-bearing 61ea5f1: 120/120 + Docker; later diff docs-only. |
| P1-18 | Independent OIDC protocol and security review is completed and findings are dispositioned; Phase 7 references this criterion without a second point. | Pending | No independent protocol/security review recorded. |
| P1-19 | Central hosted login is the standard sign-in surface; consumers never embed upstream provider login. | Partial | Central hosted login integrated; consumer non-embedding not demonstrable here; Development password login exists. |
| P1-20 | SSO reuse repeats client access, provider, scope, audience and consent checks at every authorization. | Partial | SSO reuse and provider/access/consent rechecks; scope/audience recheck not fully demonstrated. |
| P1-21 | A session authenticated through a provider the client does not allow requires fresh authentication through an allowed provider or denial. | Completed | DirectLoginSession_CannotAuthorizeClientThatRejectsProvider. |
| P1-22 | Explicit consent is requested only for sensitive scopes; ordinary login shows no consent screen. | Completed | Ordinary flow has no consent page; offline_access requires consent. |
| P1-23 | Granted consent is remembered, expandable only with new consent, and revocable with immediate access effect. | Partial | Consent remembered and refresh revocation tested via DB change; no user revoke endpoint or immediate authorize effect proof. |
| P1-24 | Exactly one grant exists per account and client and is reused across logins. | Completed | Unique account+client index and count assertions. |
| P1-25 | Authorization codes live 2 minutes, are single-use, and are bound to client, redirect, PKCE and session. | Partial | Single-use/PKCE tested; code expiry and client/redirect binding negative tests missing. |
| P1-26 | offline_access is off by default and issued only to a credentialed client after sensitive-scope consent. | Completed | Uncredentialed/SPA offline_access rejected; consent required; no refresh without offline_access. |
| P1-27 | Access tokens are 5-minute JWTs; residual validity until expiry is the documented revocation bound. | Completed | JWT expires_in <=300; 5-minute lifetime; residual validity documented. |
| P1-28 | Step-up authentication preserves sid and appends an immutable authentication event bound to identity/provider evidence. | Partial | AuthenticationEvent/freshness exist; step-up does not preserve sid, amr/acr unset, immutability conventional. |
| P1-29 | Sign-out-everywhere requires explicit confirmation and antiforgery protection. | Completed | Logout confirmation/antiforgery test. |
| P1-30 | Scope-set representation and consent lookup are canonical across resource and policy version; material policy change invalidates prior consent. | Partial | Canonical ScopeSet in code; consent lookup ignores Resource/PolicyVersion, no unique consent index or policy invalidation. |

## Phase 2 — Upstream Identity Providers and central identities (29)

| ID | Criterion | Status | Evidence / gap |
|---|---|---|---|
| P2-01 | A generic OIDC upstream adapter performs discovery, authorization, PKCE, code exchange and ID-token validation. | Completed | Generic adapter exercised against in-process fake IdP. |
| P2-02a | Provider instances have persisted configuration and protected secret references. | Completed | Persisted provider config; secret ciphertext/write-only asserted. |
| P2-02b | Provider eligibility policy data distinguishes global, client and user layers. | Partial | Global/client policy data exists; user layer is identity state only, no user-enabled preference. |
| P2-03 | Discovery metadata and provider endpoint URIs are validated before use. | Partial | URI/discovery rejection tested; advertised endpoint validation only in code. |
| P2-04 | Connect-time DNS validation/pinning rejects unsafe or mixed answers and avoids proxy/redirect behavior. | Partial | Downgraded: connect-time DNS pinning/mixed-answer rejection in code, no deterministic connect-callback test. |
| P2-05 | Upstream ID tokens are validated for issuer, signature, audience, lifetime and transaction binding. | Partial | Valid flow/auth_time tested; invalid signature/issuer/audience/lifetime/nonce negative tests missing. |
| P2-06a | External identity resolution uses exact provider namespace plus exact opaque subject. | Completed | Exact provider/namespace/subject resolution; distinct-instance accounts tested. |
| P2-06b | Email or display-name matching never resolves, links or merges an identity. | Completed | Same email different subject creates distinct accounts; email not used in resolution. |
| P2-07a | Login eligibility enforces global provider enablement server-side. | Partial | Disabled provider blocks authorize; disabled start/sign-in not directly tested. |
| P2-07b | Login eligibility enforces the client provider allowlist server-side. | Completed | ProviderNotInClientAllowlist_IsNotOfferedAndStartIsRejected. |
| P2-07c | Login eligibility enforces user-linked and user-enabled methods server-side. | Partial | DisabledIdentity hidden/callback denied; no user-enabled method preference. |
| P2-08 | Deterministic tests cover mixed DNS answers, rebinding and localhost/private resolution at connect time. | Pending | Only URI preflight tests integrated; deterministic DNS matrix not integrated. |
| P2-09 | Provider lifecycle and security review findings are closed or explicitly accepted. | Pending | No provider lifecycle/security review disposition. |
| P2-10 | The selected production provider set is operationally validated; provider selection itself is usage, not construction. | Pending | No production provider set selected/operationally validated. |
| P2-11 | One account may hold multiple external identities, and one external identity belongs to at most one account under concurrency. | Partial | Model/index allow multiple identities; no multi-identity or concurrency test. |
| P2-12 | Central linking requires an authenticated account and fresh proof of control of the new identity. | Pending | No central linking flow. |
| P2-13 | Linking an identity owned by another account is rejected without moving or merging accounts. | Pending | No linking surface to reject another account identity. |
| P2-14 | Central unlink preserves the account and consumer local profiles. | Pending | No central unlink. |
| P2-15 | The last usable sign-in method cannot be unlinked or disabled without approved recovery. | Pending | No user unlink/disable or last-method protection. |
| P2-16 | Central sub remains stable across link and unlink. | Partial | Opaque sub stable by construction; link/unlink stability not demonstrable. |
| P2-17 | Account plus first external identity creation is atomic and idempotent under concurrency. | Partial | Transaction/index/race catch in code; concurrency atomicity untested. |
| P2-18 | Adding a linked identity is atomic and concurrency-safe. | Pending | Adding linked identity not implemented. |
| P2-19 | Users can connect, enable, disable and unlink their own methods; disable is distinct from unlink and never overrides global/client policy. | Pending | Users cannot connect/enable/disable/unlink methods. |
| P2-20 | Unlink creates a one-year non-authenticating tombstone with the identifier protected at rest and controlled re-link rules. | Partial | Seeded tombstone denial tested; unlink does not create it, ExactSubject plaintext indexed, controlled re-link absent. |
| P2-21 | Profile refresh updates only allowlisted claims without re-keying identity or granting roles; trusted auth_time/amr/acr rules are enforced. | Partial | No persisted profile refresh; auth_time freshness tested, amr/acr ignored. |
| P2-22 | Disabling a provider blocks new sign-ins without deleting linked identities. | Partial | Disable blocks authorize/offer without deleting identities; admin disable/new sign-in untested. |
| P2-23 | Provider deletion is allowed only with no linked identities; otherwise decommission/tombstone preserves identity history. | Pending | No provider deletion/decommission flow. |
| P2-24 | Provider edit, namespace change, enable/disable and decommission are admin-authorized and audited. | Partial | Create/test/enable/disable/rotate admin-audited in code; edit/namespace/decommission absent. |
| P2-25 | Provider secrets are encrypted at rest under an external key and rotatable without returning the old secret. | Partial | Encrypted secret asserted and write-only rotation in code; rotation untested. |

## Phase 3 — Client credentialing, registration and administration (47)

| ID | Criterion | Status | Evidence / gap |
|---|---|---|---|
| P3-01a | A non-admin requester can request a new client in the UI; no authentication is possible before approval. | Partial | PendingApproval request exists but requires administrator, diverging from non-admin requester. |
| P3-01b | Client IDs are unique and immutable. | Completed | Unique immutable ClientId index; no edit route. |
| P3-02a | An administrator can approve a pending client request, activating it with audit. | Completed | ApproveClientAsync with audit/OpenIddict sync and test. |
| P3-02b | An administrator can reject a pending client request with audit and no credential issuance. | Partial | Reject audited without credential; no PendingApproval guard or active-client OpenIddict removal. |
| P3-03 | Closed client categories distinguish confidential BFF, credentialed SPA and service; category alone does not claim a service flow. | Partial | Downgraded: closed categories exist, but Service receives Authorization Code confidential-client behavior without isolation. |
| P3-04 | Redirect URIs are exact HTTPS allowlist entries with no wildcard or open redirector. | Completed | Exact HTTPS redirect validation/sync and wildcard/HTTP rejection test. |
| P3-05 | Per-client provider allowlist and assignment data are persisted and administered; enforcement is counted in P2-07b and P3-33. | Completed | Provider allowlist/assignment persisted and administered; enforcement counted in P2-07b/P3-33. |
| P3-06 | Generated client secrets are shown only once at creation or rotation. | Partial | Downgraded on evidence: shown once at approval tested; rotation disclosure untested. |
| P3-07 | Client secret verification uses stored verifiers, never recoverable plaintext. | Partial | Downgraded on evidence: PBKDF2/OpenIddict hashing in code; persisted verifier not directly proven. |
| P3-08 | Administrators can register and configure provider instances through the management flow. | Partial | Provider create/test/enable/disable/secret exist; no general edit. |
| P3-09 | Provider client secrets are write-only in management reads and responses. | Completed | Encrypted write-only provider secret tested. |
| P3-10 | A successful provider connection test after the last configuration change is required before enabling. | Completed | Enable requires successful test; secret change clears test/disables. |
| P3-11 | Administrator recovery procedures are documented and operationally validated. | Pending | Administrator recovery not documented/validated. |
| P3-12 | Production bootstrap and database migration procedures are documented and reviewed; execution remains gated. | Pending | Production bootstrap/migration procedure not reviewed. |
| P3-13 | Admin block of a credentialed SPA revokes grants/refresh and prevents authorize and refresh use, with audit. | Completed | Block revokes grants/families/tokens and stops authorize/token; test uses BFF client. |
| P3-14 | Post-logout URIs are a separate exact HTTPS allowlist. | Completed | Separate exact post-logout allowlist enforced. |
| P3-15 | Origin/CORS entries are a separate exact HTTPS allowlist with no wildcard. | Pending | No Origin/CORS allowlist. |
| P3-16 | Back-Channel Logout destinations block private/metadata IPs, resist DNS rebinding and never follow redirects. | Partial | BCL destination registration validation only; no sender connect-time revalidation. |
| P3-17 | Client and redirect are validated before the hosted login page is shown. | Partial | Authorize validates active client; direct login with invalid redirect still renders. |
| P3-18 | Client Manager delegation permits only metadata view, own-client provider selection, safe JSON generation, redirect view/change request, docs/status and authorized audit history. | Pending | No Client Manager delegation. |
| P3-19 | Redirect, scope, credential, suspension and block changes remain admin-only against Client Manager attempts. | Partial | Sensitive routes admin-only; no manager principal to exercise prohibition. |
| P3-20 | Secret rotation provides the decided short overlap, then the old secret dies; compromise effect and audit are recorded. | Partial | Rotation audited but replaces secret immediately; decided overlap absent, previous verifier never read. |
| P3-21 | private_key_jwt client authentication is supported as the decided optional method. | Pending | No private_key_jwt support. |
| P3-22 | One registration per environment enforces separate IDs, redirects, credentials, audiences and provider policy; dev holds no production scopes. | Partial | Environment field/separate registrations; separation not enforced. |
| P3-23 | Client suspension/block stops new flows, revokes grants/refresh, enqueues Back-Channel Logout and notifies the Client Manager. | Partial | Block stops/revokes/audits; no BCL enqueue, manager notification, or suspension route. |
| P3-24 | Client decommission is a separate terminal state preserving audit history. | Pending | No terminal decommission state. |
| P3-25 | Client creation, approval, change, rotation and block emit the mandatory secret-free audit catalog. | Partial | Secret-free client audit events exist; catalog incomplete. |
| P3-26 | Per-client access policy supports open, invitation-only and assigned-only modes. | Partial | Open/AssignedOnly only; invitation-only absent. |
| P3-27 | A new consumer client defaults to open through enabled providers. | Partial | Default Open, but provider allowlist starts empty and any assignment closes an open client. |
| P3-28 | The first-party admin portal is restrictive with no public signup; only designated or invited administrators enter. | Completed | Admin-only portal, no public signup, Pending excluded. |
| P3-29 | Invites are client-bound, single-use, expiring, hash-only, revocable and audited. | Pending | No invites. |
| P3-30 | Administrators and the responsible Client Manager can issue invites; others cannot. | Pending | Invite issuance absent. |
| P3-31 | Emergency switch stops new registrations without disabling existing accounts. | Pending | No emergency switch. |
| P3-32 | Registration anti-abuse applies rate limits and generic non-enumerating errors without closing open registration. | Partial | Provider/login rate limits and generic errors; no registration-specific limit/non-enumeration proof. |
| P3-33 | Closed-client access is re-evaluated at every authorization, including SSO; an existing account gains no automatic access. | Completed | Closed-client access re-evaluated at authorize/token including SSO/refresh. |
| P3-34 | New accounts are quarantined from closed clients and sensitive actions until verification passes. | Completed | New Pending account denied closed clients/sensitive scope. |
| P3-35 | Approved verification activates a Pending account to Active with audit. | Pending | No Pending to Active transition; activation absent. |
| P3-36 | Critical actions require reauthentication no more than 5 minutes old, bound to session and operation. | Partial | Critical actions require authentication <=5 minutes and antiforgery; not operation-bound step-up. |
| P3-37 | Account suspension revokes all sessions/grants/refresh and denies new tokens. | Partial | Suspended status denied; no suspension action/revocation cascade. |
| P3-38 | Removing the administrator role revokes admin sessions/grants and re-evaluates immediately. | Partial | Admin flag removal audited/re-evaluated; existing sessions/grants not revoked. |
| P3-39 | Single-use recovery codes provide the second recovery rung without email shortcuts. | Pending | No recovery codes. |
| P3-40 | Controlled support recovery requires dual control, delay/notification and audit, with no impersonation or silent merge. | Pending | No controlled support recovery. |
| P3-41 | Last-admin break-glass recovery is separate, audited and cannot reopen ordinary bootstrap. | Partial | Last-admin and consumed-bootstrap protections; no break-glass mechanism. |
| P3-42 | First-admin bootstrap uses a one-time expiring out-of-band secret, explicit identity linking, idempotency, concurrency safety and audit, then dies forever. | Partial | One-time expiring bootstrap tested; requires Active account, no explicit identity link/concurrency guarantee. |
| P3-43 | Portal roles are exactly User and Administrator, enforced server-side, and never become consumer roles. | Completed | Server-side administrator flag; no consumer role claims. |
| P3-44 | Promotion/demotion is admin-only with step-up, no self-change, audit and last-admin protection. | Partial | Admin-only promotion/demotion with audit/last-admin protection; self-change allowed. |
| P3-45 | Consumer provider wizard saves the allowlist server-side and generates secret-free JSON with stable keys, stale-entry revalidation and audit. | Pending | No consumer provider wizard or generated JSON. |

## Phase 4 — Consumer BFF implementation (20)

| ID | Criterion | Status | Evidence / gap |
|---|---|---|---|
| P4-01 | BFF login uses Authorization Code + PKCE with tokens and verifier server-side. | Completed | Code+PKCE, secret/verifier/tokens server-side. |
| P4-02 | BFF resolves/provisions consumer-owned local identity only from validated iss+sub. | Completed | Provisioner receives validated iss+sub; denial issues no session. |
| P4-03 | Consumer-local account linking uses the explicit authenticated one-time transaction and preserves the original session. | Completed | One-time consumer-local linking preserves original session. |
| P4-04 | BFF durable sessions use opaque hash-only cookie handles and Data Protection-protected payloads in the consumer store. | Completed | Opaque hash-only handle and protected payload; durable store requires EF opt-in. |
| P4-05 | Concurrent refresh uses database lease, fencing and conditional commit; expired lease never authorizes reuse. | Completed | Lease/fencing/conditional commit; cross-process coordination requires EF opt-in. |
| P4-06a | BFF local logout terminates the local session before any OP redirect. | Completed | Local sign-out before OP redirect. |
| P4-06b | RP-Initiated logout failure never undoes completed local logout. | Completed | Local-first order with no rollback; OP-failure test missing. |
| P4-06c | Logout revokes the refresh token, including local-only logout and OP unavailability handling. | Partial | RP-Initiated logout revokes at issuer; local-only/OP-down refresh remains until expiry. |
| P4-07 | State-changing browser requests enforce CSRF protection with the token held only in memory. | Partial | Antiforgery validated on state-changing endpoints; in-memory token use not demonstrated by a component. |
| P4-08 | BFF validates issuer Back-Channel Logout tokens and durably invalidates matching local sessions before acknowledgement. | Completed | BCL token validation and invalidation before acknowledgement; durability requires EF opt-in. |
| P4-09 | Back-Channel Logout replay protection rejects duplicate tokens within the retained window. | Completed | Persisted jti replay protection; duplicate acknowledged idempotently. |
| P4-10 | A consumer sample compiles against the current BFF implementation. | Completed | Sample compiles in run #912. |
| P4-11 | PostgreSQL-backed tests cover durable BFF sessions, coordination and consumer-owned migration boundary. | Completed | 24 PostgreSQL BFF tests in run #912; consumer owns migrations. |
| P4-12a | Frozen provisioning and account-linking hook signatures match the owner-approved contract. | Completed | Hooks match frozen signatures and compile in sample/tests. |
| P4-12b | Remaining public options, session DTO, routes, registration, DI lifetimes, credential provider, templates and versioning are frozen and reviewed. | Partial | Options/DTO/routes/DI work but are explicitly unfrozen; no credential provider/templates/versioning. |
| P4-14a | Same-origin Blazor WASM integration is proven in a real browser with no custom JavaScript. | Pending | No Blazor WASM/browser proof. |
| P4-14b | Optional login component only presents/starts the flow, discovers providers dynamically and receives no per-provider parameters. | Pending | No optional login component. |
| P4-15 | AuthGateway.Templates is implemented and validated. | Pending | No AuthGateway.Templates project. |
| P4-17 | Consumer validation contract checks issuer, audience, signature, expiry and required claims. | Partial | OIDC/BCL/refresh ID-token validation; no general consumer access-token validator. |
| P4-18 | Consumer local session lifetime never exceeds the central ceiling and does not survive central-session loss without reauthentication. | Partial | Local lifetime capped; local session can survive central loss until BCL delivery/expiry. |

## Phase 5 — Security, resilience and operations (20)

| ID | Criterion | Status | Evidence / gap |
|---|---|---|---|
| P5-01 | 180-day refresh-history purge is bounded and FK-safe. | Pending | 180-day refresh-history purge absent; token-entry cleanup is separate. |
| P5-02 | Refresh-history purge has PostgreSQL boundary and idempotency tests. | Pending | No purge boundary/idempotency tests. |
| P5-03 | Security/administration audit purge enforces the decided two-year retention with bounded FK-safe deletion. | Pending | Two-year audit purge absent; ops wording still 365 days. |
| P5-04 | Two-year audit purge has PostgreSQL boundary and idempotency tests. | Pending | No audit purge tests. |
| P5-05 | Issuer persists durable Back-Channel Logout delivery intents for affected sessions/clients. | Partial | Durable LogoutDelivery intents tested; everywhere covers initiating session only per grant. |
| P5-06 | Issuer materializes a stable encrypted Logout Token with recoverable sid for retries. | Pending | EncryptedLogoutToken never populated; OIDC sid not recoverable. |
| P5-07 | Issuer records delivery attempts and outcomes durably. | Pending | Attempt schema only; no attempt recording. |
| P5-08 | Issuer sends Back-Channel Logout with redirects disabled and bounded transport behavior. | Pending | No issuer BCL sender. |
| P5-09 | Issuer retries transient failures and dead-letters exhausted deliveries. | Pending | Retry/dead-letter fields only; no engine. |
| P5-10 | Sign-out-everywhere enqueues every affected client/session pair. | Pending | Fan-out incomplete; partial enqueue credited in P5-05. |
| P5-11 | BFF crash and ambiguous-outcome recovery behavior is complete for documented scenarios. | Partial | Crash/ambiguous refresh recovery tested; residual handler/rate-limit/log scenarios and independent review open. |
| P5-12 | Telemetry exporters, actionable alerts and retention settings are implemented. | Pending | Instrumentation/readiness only; exporters/alerts/retention consumer-owned unconfigured. |
| P5-13a | Consumer backup/restore and incident-response procedures are documented. | Partial | Backup/restore documented/tested; incident-response procedure absent. |
| P5-13b | Consumer backup/restore and incident-response drills are executed and recorded. | Pending | No executed drill recorded. |
| P5-14a | Consumer endpoint exposure and network policy are operationally validated. | Pending | No operational endpoint/network validation. |
| P5-14b | Consumer secret, certificate and Data Protection key lifecycle is operationally validated. | Pending | Fail-closed key configuration tested; operational key lifecycle unvalidated. |
| P5-15 | Access-log purge enforces the decided one-year retention with bounded deletion. | Pending | No access-log pipeline or one-year purge. |
| P5-16 | One-year access-log purge has boundary and idempotency tests. | Pending | No access-log purge tests. |
| P5-17 | Central account/provider deactivation propagates revocation to dependent sessions, grants and consumers. | Partial | Passive deactivation denial integrated; no active revocation cascade or consumer notice. |
| P5-18 | Unlink/disable revokes only dependent sessions/grants using immutable provenance and enqueues notice atomically. | Pending | Provenance recorded; no unlink/disable selective revocation or atomic notice. |

## Phase 6 — Other Providers platform (13)

| ID | Criterion | Status | Evidence / gap |
|---|---|---|---|
| P6-02a | Product model represents Identity Providers and Other Providers as distinct categories and preserves OIDC federation as its own category. | Pending | Only OIDC provider category; future coexistence is not Partial. |
| P6-02b | Administration UX labels and presents Identity Providers separately from Other Providers. | Pending | Admin UX does not label Identity versus Other Providers. |
| P6-03 | Generic provider lifecycle and capability model are defined and accepted. | Pending | Generic lifecycle/capability model not accepted in master. |
| P6-04 | Generic adapter contracts are defined and accepted. | Pending | No non-identity adapter contract. |
| P6-05 | Application-level credentials and scoped retrieval are defined and implemented. | Pending | No generic application credential platform. |
| P6-06a | Other Providers credentials use a defined secret-custody boundary. | Pending | No Other Providers secret custody. |
| P6-06b | Other Providers credentials support controlled rotation. | Pending | No Other Providers credential rotation. |
| P6-06c | Other Providers credential access and lifecycle changes are audited. | Pending | No Other Providers credential lifecycle to audit. |
| P6-07 | User-delegated OAuth/token custody is defined and implemented. | Pending | No delegated OAuth custody. |
| P6-08 | Delegated token refresh and revocation lifecycle is implemented and tested. | Pending | No delegated token lifecycle. |
| P6-09a | Other Providers consumer grants and authorization boundaries are implemented. | Pending | No Other Providers consumer grants. |
| P6-09b | Other Providers grant activity is auditable and diagnosable. | Pending | No Other Providers grant activity. |
| P6-10 | A first non-identity provider is integrated end-to-end with a consumer contract. | Pending | No first non-identity provider integration. |

## Phase 7 — Release and ecosystem adoption (11)

| ID | Criterion | Status | Evidence / gap |
|---|---|---|---|
| P7-01 | Project release and versioning policy is finalized and approved. | Pending | No finalized release/versioning policy. |
| P7-02 | Supported BFF packages are published only after API freeze and explicit owner authorization. | Pending | API unfrozen and packages unpublished. |
| P7-03 | Deployment topology and public issuer/network boundaries are approved in the joint final phase. | Pending | ADR-005 Proposed; topology unapproved. |
| P7-04 | Production secrets, signing keys and Data Protection key management are implemented and validated. | Pending | Production secret/signing/Data Protection management unimplemented/unvalidated. |
| P7-05 | Production-like migration/bootstrap rehearsal validates procedure and recovery path. | Pending | No production-like migration/bootstrap rehearsal. |
| P7-06 | Coordinated backup/restore and disaster-recovery drills demonstrate explicit RPO/RTO. | Pending | No DR drill or explicit RPO/RTO demonstration. |
| P7-07 | Monitoring and alerting are operationally validated in the production environment. | Pending | Monitoring/alerting not production-validated. |
| P7-08b | Production operations and incident-response runbooks are completed and reviewed. | Pending | Production operations/incident runbooks incomplete/unreviewed. |
| P7-09a | Consumer integration contracts are agreed and validated through consumer-owned PRs. | Pending | No consumer-validated integration contract PR. |
| P7-09b | At least one consumer completes staged adoption through its own validated PR; Phase 4 references this without a second point. | Pending | No staged consumer adoption. |
| P7-10 | Production-readiness review is completed and explicit owner authorization is recorded. | Pending | No production-readiness review or owner authorization. |

## Reserved contradictions — not decided here

1. MudBlazor/dashboard scope versus server-side hosted UI and the framework-neutral login component.
2. Secret-rotation short overlap versus immediate replacement (P3-20).
3. SEC-12 two-year audit and one-year access-log retention versus 365-day wording (P5-03/P5-15); documentary correction belongs to Step E.
4. Duplicate ADR-006 records remain distinct and unrenumbered pending owner decision.
5. Additional parked items and gates remain as registered in the approved denominator; silence does not exclude an item.

## Next step

Step E synchronizes roadmap, README, status, project memory, contracts and issue #57 to this evidenced baseline, seals superseded snapshots, and only then calculates and publishes percentages from the approved denominator.
