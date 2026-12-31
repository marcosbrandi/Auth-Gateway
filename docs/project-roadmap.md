# Auth-Gateway — Detailed Project Roadmap

**Last reconciled:** 2026-12-31  
**Authoritative implementation branch:** `master` (protected)  
**Canonical implementation/documentation baseline:** `933777a1af401d76bc7cb84f0112df279f8f9870`  
**Current master documentation head:** `c0741cba0ba3d4180a8f35db19d2124607a21bc9` (PR #108; documentation-only; source/configuration baseline unchanged).  
**Code-bearing full-suite validation SHA:** `61ea5f14af2a70511f75a8a32e5eeb463b6b862e` (run #912)  
Subsequent master changes after the canonical implementation baseline are documentation/status-only; each passed exact post-merge documentation validation. The full product suite remains validated on code-bearing SHA `61ea5f14af2a70511f75a8a32e5eeb463b6b862e` (run #912).
**Tracking issue:** [#57](https://github.com/marcosbrandi/Auth-Gateway/issues/57)  
**Shared governance adopted:** Repo-Governance v1.5.0, exact commit `40defd73fb4fbb11e5aa0f53969fd5989dab745b`.

## Purpose and scope

This roadmap tracks Auth-Gateway only. Consumer repositories retain ownership of their own integration work, priorities and acceptance criteria. Auth-Gateway owns central identity, upstream Identity Provider federation, downstream OIDC issuance and the reusable consumer BFF runtime; consumers own their local profiles, roles, business authorization, BFF instance configuration and operational environment.

The roadmap's 108 acceptance criteria are project-owned, assigned to exactly one phase and included in active scope. Their current statuses are an initial evidence classification and remain subject to the criterion-by-criterion review recorded in the [consolidated audit](audits/2026-12-29-current-state-audit.md). Open/Draft PRs are not integrated delivery.

## Status and progress calculation

- **Completed — 1 point:** integrated into the authoritative implementation branch and passed the validation required by the criterion.
- **Partial — 0.5 point:** an objectively demonstrable part is integrated, but the criterion's stated acceptance condition is not fully met.
- **Pending — 0 points:** no demonstrable integrated result.
- Parked/deferred/cancelled work is excluded from active progress and must be recorded separately if introduced.

**Phase and overall percentages remain omitted.** The 108 criteria are enumerated; the current provisional classification is 54 Completed / 6 Partial / 48 Pending. Criterion-level evidence review remains in progress. P1-17 is validated on code-bearing master SHA `61ea5f14af2a70511f75a8a32e5eeb463b6b862e` by full `Validate master` run [#912](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52877995301): 120/120 tests and Issuer Docker build. Subsequent PRs #93, #96, #97, #98, #99, #100, #101, #102, #103, #104 and #105 changed documentation/status only; exact post-merge docs-only validations #914/#918/#920/#922/#924/#926/#928/#931/#933/#935/#937 passed on their respective merge SHAs. These commits do not change the product implementation. Percentages will be published only after all criterion statuses are evidence-backed and the Repo-Governance equal-weight calculation is reproducible, including numerator and denominator. They must not be interpreted as code-completion, security assurance or production-readiness metrics.

## Current delivery overview

| Phase | Current state | Main remaining work |
|---|---|---|
| 0. Governance and architecture foundation | Partially integrated; P0-01 architecture conformance remains partial; P0-07 is complete | Reconcile application-use-case boundaries with ADR-004 |
| 1. OIDC issuer and central session lifecycle | Core behavior integrated and full suite validated; review gate remains | Independent protocol/security review and disposition of findings |
| 2. Upstream Identity Providers | OIDC federation integrated; adversarial regression and operational review remain | DNS regression tests, provider review and production provider selection |
| 3. Client credentialing and administration | Core management flows integrated | Administrator recovery and production bootstrap/migration procedure review |
| 4. Consumer BFF implementation | Runtime and persistence integrated; distribution/adoption remain | Public API freeze, Blazor components, templates, packages and consumer adoption |
| 5. Security, resilience and operations | Partially integrated | Retention purges, issuer Back-Channel Logout delivery, telemetry and operational drills |
| 6. Other Providers platform | Scope direction recorded; generic platform not implemented | Generic model/contracts, credentials, adapters and first non-identity provider |
| 7. Release and ecosystem adoption | Planned | Release policy, production approvals, operational validation and staged consumer adoption |

## Acceptance criteria and evidence

### Phase 0 — Governance and architecture foundation

| ID | Atomic acceptance criterion | Status | Evidence / remaining condition |
|---|---|---|---|
| P0-01 | The .NET 11 solution follows the adopted Clean Architecture and Vertical Slices structure. | Partial | .NET 11 is confirmed by `global.json` (SDK 11.0.101) and `Directory.Build.props` (`net11.0`). Coarse Domain/Infrastructure/Issuer/BFF boundaries exist. However, ADR-004 assigns use cases, validation, authorization and security policies to the Application layer; no separate Application project or equivalent boundary is present in the current source tree. `AdminEndpoints.cs` handlers such as `RequestClientAsync` and `ApproveClientAsync` receive `AuthGatewayDbContext` and perform request validation, administrator authorization, EF queries/updates and audit writes directly in the host endpoint layer. The current grouping is by large endpoint files, not demonstrated operation-level vertical slices. The ADR does not require a separate project per conceptual layer; the gap is the placement/coupling of application responsibilities in the host. Reconcile the logical boundary before marking this criterion Completed. |
| P0-02 | PostgreSQL/EF Core persistence and OpenIddict issuer foundation are integrated. | Completed | `AuthGateway.Infrastructure/AuthGatewayDbContext.cs` defines the EF model and OpenIddict model integration; issuer `Program.cs` configures PostgreSQL via Npgsql and `AddOpenIddict().AddCore().AddServer()`; the Infrastructure project references EF Core, Npgsql and OpenIddict.EntityFrameworkCore; migrations and `AuthGatewayDbContextModelSnapshot.cs` are present. |
| P0-03 | CI selects documentation checks versus source build/test/Docker validation according to changed-file scope. | Completed | Current master `.github/workflows/validate-master.yml`; docs-only exact-head validation evidence is recorded in audit Section 25. |
| P0-04 | Auth-Gateway explicitly adopts the exact Repo-Governance v1.5.0 commit. | Completed | `docs/governance/SHARED-GOVERNANCE.md`; merge `507883e...`; exact-merge run #51717012444. |
| P0-05 | Merged-branch cleanup verifies exact successful validation evidence and protects unsafe/unmatched refs before deletion. | Completed | PR #82 merge `be9626e...`; exact-merge validation #52529624869; cleanup run #52529760029. |
| P0-06a | The merged-branch cleanup workflow preserves source branches associated with open pull requests. | Completed | PR #89, exact-SHA validations and cleanup evidence in roadmap/history. |
| P0-06b | The separate abandoned-branch process requires reviewed classification before any deletion. | Completed | PR #84 and its review/cleanup evidence in roadmap/history; no manual deletion. |
| P0-07 | Current README, roadmap, status and tracking issue identify one current implementation baseline and consistent live inventory. | Completed | README, roadmap, project status, branch inventory and Issue #57 now identify canonical implementation baseline `933777a1af401d76bc7cb84f0112df279f8f9870` and the same 35-ref / 24-open-PR / 10-unmatched-ref snapshot. The inventory's detailed ancestry values are anchored to master `9de4816cee1b26bd78d313a4ef0ddcd3dfe6077d`; membership was rechecked after PR #103 cleanup at current master `da81d5fc6c077e6734d8d9bbe9f1adf3806bba8b` and remained 35 / 24 / 10. All ten unmatched refs are compared and preserved. Issue #57 was updated at 2026-12-31 16:36 UTC; PR #103 exact post-merge docs validation #933 and cleanup #225 succeeded. |

### Phase 1 — OIDC issuer and central session lifecycle

| ID | Atomic acceptance criterion | Status | Evidence / remaining condition |
|---|---|---|---|
| P1-01a | The OIDC discovery endpoint publishes the issuer's supported metadata and endpoints. | Completed | `Program.cs:96-159` configures the issuer URI, authorization/token/userinfo/logout endpoints, supported flows and scopes through OpenIddict. OpenIddict middleware emits discovery metadata; `IssuerEndpoints.cs` does not implement a separate discovery handler. |
| P1-01b | The JWKS endpoint publishes the issuer's signing-key metadata. | Completed | `Program.cs:137-159` configures the issuer signing/encryption credentials and OpenIddict server. OpenIddict publishes JWKS from the configured signing credentials; no custom JWKS handler exists in `IssuerEndpoints.cs`. |
| P1-02 | Authorization Code flow enforces PKCE for supported public-client authorization requests. | Completed | `Program.cs:101-120` enables Authorization Code/Refresh flows and calls `RequireProofKeyForCodeExchange()`; `IssuerEndpoints.cs:193-310` implements the authorization request path. |
| P1-03 | Authorization and consent decisions enforce registered-client policy. | Completed | `IssuerEndpoints.cs:193-407` checks the registered client, client state, allowed scopes/provider access, account/session policy and consent/grant decision; `AdminEndpoints.cs:352-475` implements the corresponding client-registration/approval policy. |
| P1-04a | Access tokens are issued with the configured protocol claims and scopes. | Completed | `IssuerEndpoints.cs:1088-1112` builds the principal, sets `sub`, access-token claim destinations, approved scopes and client resource; token generation is configured in `Program.cs`. |
| P1-04b | ID tokens are issued with the configured protocol claims and scopes. | Completed | `IssuerEndpoints.cs:1088-1112` assigns `sub`, `sid`, `auth_time` and optional `name` to the ID-token destination, then sets approved scopes and client resource. |
| P1-05 | UserInfo returns the authorized subject claims for a valid access token. | Completed | `IssuerEndpoints.cs:603-636` authenticates through the OpenIddict server scheme, resolves the active/pending account and returns `sub`, `sid` and `name` only when the `profile` scope is present. |
| P1-06 | Central OP sessions support the implemented SSO/session lifecycle. | Completed | `CentralSession.cs:13-30,32-80,108-195,209-221` creates hashed session identifiers, enforces 8-hour idle/7-day absolute expiry, resolves/touches live sessions, checks refresh-session liveness and terminates all account sessions. |
| P1-07 | Refresh rotation and revocation enforce the current token-family rules. | Completed | `Program.cs:240-276` wraps authorization/token/logout protocol requests in a relational transaction; `IssuerEndpoints.cs:414-600,892-1073` validates, rotates and revokes exact refresh families on replay. OpenIddict refresh-token reuse leeway is zero in server configuration. |
| P1-08 | App-only logout revokes the intended client/session scope. | Completed | `IssuerEndpoints.cs:724-768` selects refresh families by exact client grant and current OP session, revokes associated token entries for that same pair and leaves the central OP session active. |
| P1-09 | Sign-out-everywhere revokes all intended client/session scopes. | Partial | `IssuerEndpoints.cs:693-722,784-802` terminates sessions, revokes refresh families and writes durable `LogoutDelivery` intents. Delivery is not implemented: no dispatcher/worker, HTTP sender, attempt writer, acknowledgement, retry or dead-letter path exists. The enqueue loop iterates grants but passes only the initiating session to `AddLogoutDelivery`, so it does not create every affected client/session pair. See audit Section 28 and Section 73. |
| P1-10 | Security-relevant issuer events are recorded through the audit implementation. | Completed | `SecurityAudit.cs:6-30` records minimized event metadata through the issuer DbContext; the action call sites add audit events in the same save where applicable. Audit retention/purge is separate P5 work. |
| P1-11 | Critical issuer flows apply configured rate limits. | Completed | `Program.cs:160-172,221` applies a global fixed-window limit of 120 requests/minute per IP. `SecurityAudit.cs:33-69` provides the per-instance attempt limiter used by login (10/min per account+IP), token (60/min per client+IP), provider login/callback (20/min per provider+IP) and administrator bootstrap (5/min per account+IP). Shared/distributed storage is explicitly deferred to the operations phase. |
| P1-12 | OpenIddict token entries are durably associated with the internal OP session and client grant. | Completed | `Program.cs:240-276` opens one relational EF transaction for `/connect/authorize`, `/connect/token` and POST `/connect/logout`, committing normal responses and rolling back exceptions; `TokenEntryAssociationHandler.cs:33-159` persists and validates token-entry/session/grant/family associations in the same request DbContext; migration `20261220230000_AddTokenEntryAssociations.cs` creates the durable table/indexes. |
| P1-13 | Refresh-family operations are resource-scoped and replay revocation affects the exact family. | Completed | `TokenEntryAssociationHandler.cs:12-30,106-130` canonicalizes resource context and associates refresh entries with the exact family; `IssuerEndpoints.cs:892-1073` rotates/revokes only the matching grant/session/resource family. |
| P1-14 | Refresh grants fail closed when the persisted OP session is no longer live. | Completed | `IssuerEndpoints.cs:563-574` calls `CentralSession.IsLiveAsync` before refresh rotation; `CentralSession.cs:167-195` checks persisted state plus idle and absolute expiry. |
| P1-15 | Missing or mismatched association/session/grant/family/resource context fails closed with safe diagnostics. | Completed | `TokenEntryAssociationHandler.cs:65-103` rejects missing/mismatched token, subject, client, session, grant and family context; `IssuerEndpoints.cs:478-534,1320-1338` returns invalid-grant and records only fixed reason codes/internal IDs, never bearer tokens or raw `sid`. |
| P1-16 | Daily token-entry cleanup uses the bounded association cleanup policy and PostgreSQL advisory lock. | Completed | `IssuerOptions.cs:155-187`, `TokenEntryAssociationCleanupWorker.cs:13-127` and `TokenEntryAssociationCleanupService.cs:22-60` define the daily 02:00 UTC schedule, 90-day token-creation cutoff, batch size up to 500 and PostgreSQL advisory lock. This worker covers token entries/associations only; refresh-history and audit retention are separate P5 items. |
| P1-17 | The complete solution test suite, including PostgreSQL-backed tests, passes against the current master code state. | Completed | Code-bearing master SHA `61ea5f14af2a70511f75a8a32e5eeb463b6b862e` passed full `Validate master` run [#912](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52877995301). The thirteen commits from canonical docs baseline `933777a1af401d76bc7cb84f0112df279f8f9870` through current master `c0741cba0ba3d4180a8f35db19d2124607a21bc9` changed documentation only; exact docs validations #914/#918/#920/#922/#924/#926/#928/#931/#933/#935/#937/#939/#941/#943 passed. |
| P1-18 | Independent OIDC protocol and security review is completed and findings are dispositioned. | Pending | No independent review evidence is recorded. |

### Phase 2 — Upstream Identity Providers

| ID | Atomic acceptance criterion | Status | Evidence / remaining condition |
|---|---|---|---|
| P2-01 | A generic OIDC upstream adapter is integrated. | Completed | `ProviderAdapter.cs:24-190,372-678` implements provider registration/secret protection and a generic OIDC adapter for discovery, authorization, PKCE, code exchange and ID-token validation; `ProviderEndpoints.cs:80-225` owns the start/callback flow. |
| P2-02 | Provider instances have persisted configuration and client/user eligibility policy. | Completed | `ProviderAdapter.cs:24-190` persists provider configuration and protects client secrets; `Entities.cs:35-63` defines provider/external-identity state; `ProviderEndpoints.cs:415-459` intersects global enablement, client allowlist and user identity state. |
| P2-03 | Discovery metadata and provider endpoint URIs are validated before use. | Completed | `ProviderAdapter.cs:193-304` validates issuer/endpoint URI classes; `OidcProviderAdapter.DiscoverAsync` at `393-455` validates discovered issuer and advertised authorization/token/JWKS endpoints before use. |
| P2-04 | Connect-time DNS validation/pinning rejects unsafe or mixed private/public resolution and avoids proxy/redirect behavior. | Completed | `ProviderAdapter.cs:305-369` resolves DNS inside `SocketsHttpHandler.ConnectCallback`, rejects the entire answer set if any address is non-public (with the explicit Development loopback exception), requires localhost to resolve only to loopback, disables proxy and redirects, and connects directly to the validated IP address. This source implementation satisfies P2-04; missing deterministic callback tests are tracked separately under P2-08. |
| P2-05 | Upstream ID tokens are validated against issuer, signature, audience and transaction binding. | Completed | `ProviderAdapter.cs:612-660` validates signature, issuer, audience, lifetime and nonce; `ProviderEndpoints.cs:28-35,80-225` binds state, nonce, PKCE verifier and callback transaction. |
| P2-06 | External identity resolution uses exact issuer/provider namespace plus opaque subject, never email-only identity matching. | Completed | `ProviderEndpoints.cs:318-400` resolves by exact `ProviderId`, `IssuerNamespace` and `ExactSubject`; unlinked identities are tombstoned and cannot be silently rebound. |
| P2-07 | Provider eligibility intersects global availability, client allowlist and user/session constraints. | Completed | `ProviderEndpoints.cs:39-46,96-110,198-215,415-459` checks the offered-provider intersection at login start and callback time, including provider enabled state, client allowlist and user identity state. |
| P2-08 | Deterministic regression tests cover mixed DNS answers, rebinding and localhost/private resolution. | Pending | Current integrated `ProviderTests.cs:671-692` covers URI preflight/private-address classification but does not execute the connect callback with deterministic mixed answers, rebinding or localhost DNS. Open PR #50 proposes that coverage at head `e14b7c5a928464975ef264a2c07cfc7d2a06cc23` (3 commits ahead / 239 behind master `d00f4ae5477b8aeda91f7e29d68e9cb04f5c5b33`); it is not integrated and is not counted as evidence. |
| P2-09 | Remaining provider lifecycle and security review findings are closed or explicitly accepted. | Pending | Operational/security review remains. |
| P2-10 | Initial production provider set is selected and operationally validated. | Pending | No production provider enablement/validation is claimed. |

### Phase 3 — Client credentialing and administration

| ID | Atomic acceptance criterion | Status | Evidence / remaining condition |
|---|---|---|---|
| P3-01 | Administrators can register OIDC clients through the implemented management flow. | Completed | `AdminEndpoints.cs:352-434` implements the client request/registration flow and persists the client plus exact redirect URI records; `PortalAsync` renders the management view. |
| P3-02 | New client registrations require the implemented administrator approval state transition. | Completed | `AdminEndpoints.cs:435-467` requires PendingApproval, transitions the client to Active, records the approval audit event and synchronizes the OpenIddict application. |
| P3-03 | Client categories distinguish confidential BFF, credentialed SPA and service clients. | Completed | `AdminEndpoints.cs:259-263` exposes the supported client categories; `SyncApplicationAsync:957-963` maps CredentialedSpa to a public client and the other supported types to confidential clients. |
| P3-04 | Redirect URIs are restricted to the registered allowlist. | Completed | `AdminEndpoints.cs:352-434,1024-1038` validates and persists exact redirect URI entries; `SyncApplicationAsync:983-990` registers only those exact values with OpenIddict, which enforces the application redirect allowlist. |
| P3-05 | Client assignment and per-client upstream-provider allowlists are enforced. | Completed | `AdminEndpoints.cs:629-674` persists the per-client provider assignment; `ProviderEndpoints.cs:415-459` intersects that allowlist with global provider state and user identity state. |
| P3-06 | Client secrets are displayed only once at creation/rotation. | Completed | `AdminEndpoints.cs:452-466` generates a secret during approval and passes it only as `shownSecret`; `AdminEndpoints.cs:559-588` does the same for rotation; `PortalAsync:243-249` renders it only when that one response receives the transient value. No secret retrieval endpoint or plaintext field exists. Rotation immediately replaces the OpenIddict secret; the notice states the previous secret stops working immediately. `PreviousSecretVerifier`/expiry are written but have no read/validation call site. |
| P3-07 | Client secret verification uses stored verifiers rather than recoverable plaintext. | Completed | `AdminEndpoints.cs:1013-1022` derives a salted PBKDF2 verifier; `SyncApplicationAsync:991-1005` passes plaintext only transiently to OpenIddict's application manager. The repository pins OpenIddict 7.10.1; its `OpenIddictApplicationManager` hashes before persistence and validates against the stored hash ([create](https://github.com/openiddict/openiddict-core/blob/7.10.1/src/OpenIddict.Core/Managers/OpenIddictApplicationManager.cs#L173-L178), [update](https://github.com/openiddict/openiddict-core/blob/7.10.1/src/OpenIddict.Core/Managers/OpenIddictApplicationManager.cs#L1187-L1193), [validation](https://github.com/openiddict/openiddict-core/blob/7.10.1/src/OpenIddict.Core/Managers/OpenIddictApplicationManager.cs#L1363-L1386), [server use](https://github.com/openiddict/openiddict-core/blob/7.10.1/src/OpenIddict.Server/OpenIddictServerHandlers.cs#L1215-L1234)). No recoverable plaintext is persisted. The domain `OidcClient.SecretVerifier` is a second verifier field with no authentication read call site; it is redundant and should be considered separately. |
| P3-08 | Provider instances can be registered and configured through the management flow. | Completed | `AdminEndpoints.cs:719-770` creates provider instances and persists issuer/client/scopes/state; `Entities.cs:35-50` defines the provider configuration and test-before-enable state. |
| P3-09 | Provider client secrets are write-only in the management interface. | Completed | `AdminEndpoints.cs:837-862` accepts a replacement secret and stores only `ProviderSecretProtector.Protect(secret)` in `Provider.EncryptedSecret`; the portal/read paths do not decrypt or return the secret. |
| P3-10 | Provider connection testing is required by the configured provider activation gate. | Completed | `AdminEndpoints.cs:771-836` records the provider discovery test result and `ProviderStateAsync` requires a successful test after the last configuration change before enabling; the discovery implementation is `ProviderAdapter.cs:393-455`. |
| P3-11 | Administrator recovery procedures are documented and operationally validated. | Pending | Recovery and operator validation remain. |
| P3-12 | Production bootstrap and database migration procedures are documented and reviewed for correctness. | Pending | Procedure review remains; no production migration execution is implied. |

### Phase 4 — Consumer BFF implementation

| ID | Atomic acceptance criterion | Status | Evidence / remaining condition |
|---|---|---|---|
| P4-01 | BFF login uses OIDC Authorization Code + PKCE. | Completed | `src/AuthGateway.Bff/Extensions.cs:189-225` configures OpenID Connect `ResponseType = code`, `UsePkce = true`, authority/client validation and the backchannel handler. |
| P4-02 | BFF provisions/resolves consumer-owned local identities from the validated issuer subject. | Completed | `Extensions.cs:244-332` invokes `ILocalIdentityProvisioner` on token validation/ticket receipt; `Hooks.cs:15-58` defines the consumer-owned identity resolution/provisioning contract. |
| P4-03 | BFF account linking requires the explicit authenticated flow. | Completed | `Extensions.cs:233-332,429-470` reauthenticates the identity being linked, binds a one-time transaction to the current local user/session and consumes it once; `Hooks.cs:62-103` defines the consumer-owned linking contract. This is consumer-local linking, not central issuer Account/ExternalIdentity linking. |
| P4-04 | BFF sessions are stored durably using protected ticket/session data. | Completed | `TicketStore.cs:18-119` protects serialized tickets with Data Protection and persists hashed handles; `EfBffSessionStore.cs:15-74,168-217` persists protected payloads and session metadata. `AddAuthGatewayBffEntityFrameworkCore` at `EfBffSessionStore.cs:114-131` registers the durable adapter. Default `AddAuthGatewayBff` uses InMemory (`Extensions.cs:79-83`); consumers must opt into EF and own schema/migrations. |
| P4-05 | Concurrent refresh is coordinated with database-backed leases/fencing. | Completed | `TokenService.cs:95-236` acquires a lease, records ambiguous dispatch, validates fencing and commits refreshed tokens; `EfBffSessionStore.cs:266-370` implements atomic database lease/fencing updates. The in-memory store is single-process only; cross-process coordination requires the EF adapter. |
| P4-06 | BFF logout performs the implemented local session termination behavior. | Completed | `Extensions.cs:379-425` terminates the local cookie/session and performs RP-Initiated Logout through the OIDC handler where requested. |
| P4-07 | BFF state-changing browser requests enforce CSRF protection. | Completed | `Extensions.cs:157-162` configures antiforgery header `X-CSRF-TOKEN`; logout/local logout/link-start endpoints validate antiforgery through `IsAntiforgeryValidAsync` at `546-554`. |
| P4-08 | BFF receives and validates issuer Back-Channel Logout tokens. | Completed | `BackchannelLogout.cs:20-179` validates signature, issuer, audience, lifetime, logout event and session/subject claims using issuer signing keys, then invokes the consumer session store. This is consumer-side reception only. |
| P4-09 | BFF Back-Channel Logout replay protection rejects duplicate/replayed tokens. | Completed | `BackchannelLogout.cs:134-164` requires the logout event and persists replay/session processing; `SessionStore.cs:229-267` and `EfBffSessionStore.cs:462-504` atomically record replay keys and terminate matching sessions. |
| P4-10 | A consumer sample compiles against the current BFF implementation. | Completed | `samples/AuthGateway.Bff.Sample/` consumes the BFF package; the code-bearing full-solution validation on SHA `61ea5f14af2a70511f75a8a32e5eeb463b6b862e` included the sample build. |
| P4-11 | PostgreSQL-backed BFF persistence tests cover durable sessions and coordination. | Completed | `tests/AuthGateway.Bff.PostgreSql.Tests/` exercises the EF/PostgreSQL store; code-bearing validation run #912 on SHA `61ea5f14af2a70511f75a8a32e5eeb463b6b862e` passed the 24 PostgreSQL BFF tests. |
| P4-12 | Public BFF API names, signatures and security defaults are frozen and reviewed. | Pending | Public API/contract freeze and review are not recorded as completed; implementation existence does not close this design/review criterion. |
| P4-14 | Reusable Blazor integration components are implemented and validated. | Pending | No integrated reusable Blazor component package is present in the current source tree. |
| P4-15 | `AuthGateway.Templates` is implemented and validated. | Pending | The `AuthGateway.Templates` project/package is not present on master. |
| P4-16 | At least one consumer adopts the supported package/API through its own validated PR. | Pending | The sample is not an independently owned consumer adoption; no consumer repository PR evidence is recorded. |

**Identifier continuity:** `P4-13` is intentionally unused. The former Phase 4 package-publication item was moved to Phase 7 as `P7-02`, where publication is gated by API freeze and explicit owner authorization. The existing `P4-14`–`P4-16` identifiers are preserved for traceability; no active acceptance criterion is omitted by this numbering gap.

### Phase 5 — Security, resilience and operations

| ID | Atomic acceptance criterion | Status | Evidence / remaining condition |
|---|---|---|---|
| P5-01 | The separate 180-day refresh-history retention purge is implemented with bounded, FK-safe deletion. | Pending | `RefreshTokenRecord` and `RefreshTokenFamily` persistence exist, but no separate 180-day purge worker/service or bounded FK-safe deletion path is present. `TokenEntryAssociationCleanupWorker` only prunes eligible OpenIddict token entries and orphan associations; the retention guide explicitly says refresh-history cleanup is not automated. |
| P5-02 | The 180-day refresh-history purge has PostgreSQL-backed boundary/idempotency tests. | Pending | No PostgreSQL boundary, foreign-key ordering or idempotency tests for a 180-day refresh-history purge are present; the purge implementation itself is absent. |
| P5-03 | The separate 365-day security-audit retention purge is implemented with bounded, FK-safe deletion. | Pending | `SecurityAuditEvent` persistence and the approved 365-day retention policy are documented, but no separate audit purge worker/service or bounded FK-safe deletion path is present. The existing token-entry worker does not purge audit events. |
| P5-04 | The 365-day audit purge has PostgreSQL-backed boundary/idempotency tests. | Pending | No PostgreSQL boundary/idempotency tests for a 365-day audit purge are present; the purge implementation itself is absent. |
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

### Phase 6 — Other Providers platform

| ID | Atomic acceptance criterion | Status | Evidence / remaining condition |
|---|---|---|---|
| P6-01 | Auth-Gateway's approved future scope distinguishes identity federation from broader external-service integration. | Completed | Project direction and roadmap record. |
| P6-02a | The product model represents Identity Providers and Other Providers as distinct categories. | Pending | Generic product model is not implemented. |
| P6-02b | The administration UX labels and presents Identity Providers separately from Other Providers. | Pending | The current OIDC provider-management UI does not label or present separate Identity Providers and Other Providers categories; the generic administration UX is not implemented. |
| P6-03 | Generic provider lifecycle and category/capability model are defined and accepted. | Pending | Design PRs #42/#44 are proposals. |
| P6-04 | Generic adapter contracts are defined and accepted. | Pending | No integrated non-identity adapter contract. |
| P6-05 | Application-level credentials and scoped retrieval are defined and implemented. | Pending | No generic credential platform. |
| P6-06a | Other Providers credentials are stored under a defined secret-custody boundary. | Pending | No generic credential platform. |
| P6-06b | Other Providers credentials support controlled rotation. | Pending | No generic credential platform. |
| P6-06c | Other Providers credential access and lifecycle changes are audited. | Pending | No generic credential platform. |
| P6-07 | User-delegated OAuth/token custody is defined and implemented. | Pending | No generic delegated-token lifecycle. |
| P6-08 | Delegated token refresh and revocation lifecycle is implemented and tested. | Pending | Depends on P6-07. |
| P6-09a | Other Providers consumer grants and authorization boundaries are implemented. | Pending | No generic consumer-grant platform. |
| P6-09b | Other Providers grant activity is auditable and diagnosable. | Pending | No generic consumer-grant platform. |
| P6-10 | A first non-identity provider is integrated end-to-end with a consumer contract. | Pending | MusicHub is an initial candidate; no end-to-end integration is claimed. |
| P6-11 | OIDC identity federation remains a distinct protocol category when Other Providers is introduced. | Partial | The integrated OIDC adapter/model boundary demonstrates the existing identity-federation category. The generic Other Providers platform is not implemented, so coexistence with that platform is not yet demonstrated. |

### Phase 7 — Release and ecosystem adoption

| ID | Atomic acceptance criterion | Status | Evidence / remaining condition |
|---|---|---|---|
| P7-01 | Project release/versioning policy is finalized and approved. | Pending | No final project release policy is claimed. |
| P7-02 | Supported BFF NuGet packages are published after public API freeze and explicit owner authorization. | Pending | Depends on P4-12; no package publication is claimed. |
| P7-03 | Deployment topology and public issuer/network boundaries are approved. | Pending | No production topology approval is claimed. |
| P7-04 | Production secrets and Data Protection key management are implemented and validated. | Pending | Operational design and validation remain. |
| P7-05 | A production-like migration/bootstrap rehearsal validates the reviewed procedure and recovery path. | Pending | Depends on P3-12; no production migration execution is implied. |
| P7-06 | Coordinated backup/restore and disaster-recovery drills demonstrate explicit RPO/RTO. | Pending | Test coverage is not a production drill. |
| P7-07 | Monitoring and alerting are operationally validated. | Pending | Depends on P5-12. |
| P7-08a | An independent security review is completed and findings are dispositioned. | Pending | No independent security review evidence is recorded. |
| P7-08b | Production operations and incident-response runbooks are completed and reviewed. | Pending | Operational documentation remains. |
| P7-09a | Consumer integration contracts are agreed and validated through consumer-owned PRs. | Pending | No consumer contract validation evidence. |
| P7-09b | At least one consumer completes staged adoption through its own validated PR. | Pending | No consumer cutover/adoption evidence. |
| P7-10 | Production-readiness review is completed and explicit owner authorization is recorded. | Pending | No production-readiness approval is claimed. |

## Latest criterion evidence review — 2026-12-31

The P0-01/P0-02 source review was initially anchored to documentation head `3d1e209bd533d4d43b24e7cdc4be6097def9569d`; PR #102 then refreshed documentation-only records at current master `9de4816cee1b26bd78d313a4ef0ddcd3dfe6077d`. Comparing canonical implementation baseline `933777a1af401d76bc7cb84f0112df279f8f9870` with this head shows six documentation-only commits and no source/configuration changes; therefore the product-source baseline remains unchanged. P0-01 was reclassified from Completed to Partial after checking the accepted ADR against project references and endpoint implementation. P0-02 was mapped to the current EF Core/Npgsql/OpenIddict registration, migration chain and model snapshot. Phase 0 is now 7 Completed / 1 Partial / 0 Pending; overall provisional counts are 51 Completed / 9 Partial / 48 Pending. No progress percentage is published.

## Current execution queue

The following queue is ordered by prerequisite and risk, not by estimated completion date:

1. **Complete criterion-level evidence review.** Verify every Completed/Partial criterion against the current implementation tree, focused tests and exact-SHA workflow evidence. Resolve any remaining oversized or overlapping criteria before calculating progress.
2. **Complete independent protocol/security review (P1-18/P7-08a).** The current-master full suite passed on exact SHA `aead010f0797fc9750229ea8a6c3970a0564f342` in [Validate master #52853103779](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52853103779), including 120/120 tests and the Issuer Docker build. A qualified independent reviewer must assess the OIDC/protocol/security scope and disposition findings; CI is not a substitute.
3. **Complete provider URI adversarial regression coverage.** Open [PR #50](https://github.com/marcosbrandi/Auth-Gateway/pull/50) proposes mixed-answer, rebinding and localhost/private-resolution tests. It is not integrated; review and validate its current head before any merge decision.
4. **Complete issuer-side Back-Channel Logout delivery.** Open [PR #45](https://github.com/marcosbrandi/Auth-Gateway/pull/45) contains a design proposal; Draft [PR #56](https://github.com/marcosbrandi/Auth-Gateway/pull/56) adds operational-recovery design. Both remain unmerged. The implementation must cover recoverable `sid`, protected Logout Token material, durable attempts, sender, acknowledgement, retry/dead-letter and complete sign-out-everywhere fan-out.
5. **Implement the separate retention purges.** Deliver the 180-day refresh-history and 365-day security-audit purge workers with bounded FK-safe deletion and PostgreSQL boundary/idempotency tests. Do not conflate them with the existing 90-day OpenIddict token-entry cleanup.
6. **Complete administration, security and operational gates.** Review administrator recovery, production bootstrap/migration procedures, telemetry/alerts, endpoint/network policy, secret/certificate/key lifecycle, backup/restore and incident-response drills. Independent security review remains separate from CI.
7. **Define the Other Providers platform.** Keep generic non-identity providers distinct from OIDC Identity Providers. Review the open design proposals (#42 and #44) and agree the model/contracts before implementation.
8. **Freeze, publish and adopt reusable BFF artifacts.** Freeze the public API, obtain explicit publication authorization, publish supported packages, implement templates/components and validate adoption through consumer-owned PRs.
9. **Complete release and production-readiness review.** Production deployment, migration, RPO/RTO, consumer cutover and production approval remain separate gates; none is implied by current integrated code.

## Scope and evidence boundaries

- The 90-day OpenIddict token-entry cleanup is a distinct worker with its own token-entry creation-age cutoff and bounded orphan-association deletion. It does not implement the separate 180-day refresh-history or 365-day audit purge.
- Consumer-side BFF Back-Channel Logout reception/replay protection is implemented; issuer-side notification delivery is not complete.
- ADR-005 remains Proposed and does not approve production hosting/deployment. ADR-007 is DEV-only. ADR-008 selects SSE for one-way live updates and does not require an endpoint where no live-update feature exists.
- A successful documentation-only check validates documentation/link integrity only. It does not validate product code.
- No production migration, production deployment, package publication, consumer cutover or production-readiness authorization is claimed.

## Canonical records

- [Current project status](project-status.md) — replaceable implementation/validation snapshot.
- [Project history](project-history.md) — significant completed milestones and one-off actions.
- [Decision index](decisions/README.md) — current decision statuses and exact ADR filenames.
- [Architecture overview](architecture/overview.md) — integrated implementation versus planned capabilities.
- [Consolidated current-state audit](audits/2026-12-29-current-state-audit.md) and [alignment execution plan](audits/2026-12-29-alignment-execution-plan.md) — detailed evidence, gaps and reconciliation work.
- [Repo-Governance v1.5.0](https://github.com/marcosbrandi/Repo-Governance/tree/40defd73fb4fbb11e5aa0f53969fd5989dab745b) — exact adopted shared process baseline.

## Reconciliation record — 2026-12-29

- Implementation ref inspected for the product/source mapping and current authoritative baseline: `master` at `aead010f0797fc9750229ea8a6c3970a0564f342` (PR #91 merge). PR #90's `7f502ac...` merge is its parent/intermediate commit; PR #91 subsequently merged on `aead010...` and updated the cleanup workflow plus project documentation.
- The original 66 compound roadmap checkbox rows were decomposed into 108 candidate criteria across Phases 0–7. Ten criterion families were further split during atomicity review; suffix IDs preserve traceability to the original family. The inventory count is verified by a parser: 108 rows, 108 unique IDs.
- Architecture overview and decision index were reconciled on the audit branch. The two existing ADR-006 files remain unrenumbered and the duplicate identifier is explicitly flagged.
- PR #93 is the current Draft documentation/alignment candidate. Exact-head docs-only validation passed for head `d09012d37298e5c95bc8725b3d277d6d856aca23` in [workflow #52811501328](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52811501328). This validates documentation/link integrity only; it does not validate product code or close the current-master full-suite gate.
- Current-master full .NET/PostgreSQL test execution, criterion-by-criterion evidence review, live branch refresh and final README/status synchronization remain open. No progress percentages are published.

## Historical baseline refresh — 2026-12-30 (superseded by PRs #93/#96/#97)

- The live `master` ref is `aead010f0797fc9750229ea8a6c3970a0564f342`, the PR #91 merge commit. PR #90's merge `7f502ac030016a69d1bc0a2f6c3d2f60d4974fb1` is its parent, not the current baseline. The compare `7f502ac...` → `aead010...` is one commit ahead and changes the cleanup workflow plus four project documentation/memory files.
- Exact-current-master push validation [#52625586895](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52625586895) was documentation-only and skipped product validation. This gap was subsequently closed by full `Validate master` run [#52853103779](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52853103779), which passed Release restore/build, 120/120 tests including PostgreSQL-backed suites, and the Issuer Docker image build on the same SHA.
- The live branch list was rechecked: 35 refs total, comprising 1 default branch, 25 branches associated with open PRs and 9 without an open PR. All nine no-open-PR refs were compared against exact master SHA `aead010...`; the ahead/behind values in the branch inventory were reproduced. The branch API reports `master` and `poc/openiddict-dotnet11` as protected; all other 33 refs were reported unprotected. All refs remain preserved; none is approved for deletion.
- PR #93 remains open and Draft at head `98eb8f399f0eb1c0fae89c5aa459956d0c4d2513`, based on current master `aead010...`. The branch compare confirms `aead010...` as its merge base and reports no commits behind master. Its diff against current master is documentation-only; exact-head docs validation [#52812891015](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52812891015) passed.
- P0-05/P0-06 remain provisional candidate classifications supported by the recorded PR #82/#89/#90 exact-SHA validation and automated-cleanup evidence, plus PR #91's local cleanup-policy reconciliation. This recheck does not claim a new independent workflow implementation audit or security assurance. Keep the criterion-level review open until its required evidence is reviewed.
- Historical snapshot as of 2026-12-29: the 108 criteria were then provisional (51 Completed, 8 Partial, 49 Pending); P1 was 18/1/1 and P2 was 6/1/3. P0-07 was Pending before the subsequent PR #96/#97/#98 integration and was later completed as recorded below. This snapshot is superseded by the current 52 Completed / 8 Partial / 48 Pending inventory; no progress percentages are published.


## Historical current-master full-suite validation — 2026-12-30 (superseded by PRs #94/#95 and run #912)

- P1-17 is **Completed** for authoritative `master` SHA `aead010f0797fc9750229ea8a6c3970a0564f342`.
- `Validate master` workflow run [#52853103779](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52853103779) completed successfully on 2026-12-30. The exact checkout was the current master SHA above; `validation_sha` was left blank so the workflow resolved the live `master` ref.
- Job `validate` (job ID `163615478717`) succeeded. PostgreSQL 17 initialized and became healthy; Markdown-link verification checked 266 links across 63 files; .NET SDK setup used `global.json`; Release restore/build/tests passed; and the Issuer Docker image built successfully. Containers shut down successfully.
- Test results: `AuthGateway.Bff.Tests` 32/32, `AuthGateway.Bff.PostgreSql.Tests` 24/24, and `AuthGateway.Issuer.Tests` 64/64 — **120 passed, 0 failed, 0 skipped**. PostgreSQL integration coverage includes the migration tests; the workflow has no separate migration step. Docker was built locally on the runner; no image push/publication occurred.
- Expected skips: explicit SHA-input validation (blank input), alternate .NET setup (SDK resolved from `global.json`) and docs-only validation (full source scope selected). No required step failed.
- Non-blocking warnings: obsolete `FromSqlInterpolated` usage in `IssuerEndpoints.cs:934`; possible null reference in a test at line 739; and `NU1903` for YamlDotNet 18.1.0 referenced by AppHost, reporting `GHSA-r5w3-c3gf-w53h`. The workflow succeeded, but the dependency advisory remains a separate triage item; this record does not claim it is fixed.
- The provisional inventory now totals 54 Completed, 6 Partial and 48 Pending (108 total); Phase 1 is 18 Completed, 1 Partial and 1 Pending; Phase 2 is 7 Completed, 0 Partial and 3 Pending; Phase 3 is 10 Completed, 0 Partial and 2 Pending. P2-04 is Completed based on source; P2-08 remains Pending for deterministic callback tests. P3-06/P3-07 are Completed based on source implementation; test gaps are not implementation blockers. Percentages remain omitted pending criterion-level evidence review.
- This closes the current-master full-suite gate only. It does not complete the independent protocol/security review (P1-18/P7-08a), production operational gates, criterion-by-criterion evidence review, or overall audit/alignment work.


## Maintenance integrations — 2026-12-31

- PR #94 integrated the AppHost YamlDotNet 18.1.2 pin at master SHA `6d3fa6cfa62e5fb0beace3256390a5c97d881b2f`; exact post-merge validation run #911 succeeded, and automated cleanup run #203 removed its source branch.
- PR #95 integrated the EF Core `FromSql` API update and explicit nullable token-status assertion at master SHA `61ea5f14af2a70511f75a8a32e5eeb463b6b862e`; exact post-merge validation run #912 succeeded with 120/120 tests and Docker build, and automated cleanup run #204 removed its source branch.
- These maintenance changes clear the previously recorded NU1903, CS0618 and CS8604 warnings. The 108-criterion inventory at that point was 51 Completed / 8 Partial / 49 Pending. P0-07 was still Pending before PR #93 integration; its subsequent closure is recorded below. Percentages remain omitted pending criterion-level evidence review.


## P0-07 completed after canonical documentation integration — 2026-12-31

PR #93 integrated the consolidated audit/alignment documentation at exact master SHA `933777a1af401d76bc7cb84f0112df279f8f9870`. Post-merge `Validate master` run [#914](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52878843540) succeeded on that exact SHA: Markdown-link verification and docs-only validation passed; product build/tests and Docker were correctly skipped because the merge changed documentation only. Automated cleanup [#206](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/52878905139) succeeded and the PR #93 source branch was confirmed absent. Issue #57 was updated to the same master SHA and current branch inventory.

**Historical P0-07 closure at PR #96:** the inventory at that point was 52 Completed / 8 Partial / 48 Pending and Phase 0 was 8/0/0. Subsequent criterion review reclassified P0-01 to Partial; the current Phase 0 classification is 7 Completed / 1 Partial / 0 Pending. PR #96's exact validation/cleanup evidence remains in the historical record; current P0-07 closure is recorded in Section 74 of the audit. Percentages remain omitted pending criterion-by-criterion evidence review.
