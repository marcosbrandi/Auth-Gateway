# Auth-Gateway — Persistent Project Memory

**Last updated:** 2026-12-20  
**Purpose:** Durable handoff and working-state memory for all development branches.  
**Canonical location:** repository root, `PROJECT_MEMORY.md`.


## Correction — OpenIddict 7.10.1 default token payload persistence — 2026-12-20

- OpenIddict 7.10.1 sets access-token payload persistence from `UseReferenceAccessTokens`, identity-token persistence to false, and refresh-token persistence from `UseReferenceRefreshTokens`. The current Issuer does not enable reference access or refresh tokens.
- Therefore token-entry metadata exists, but `GetPayloadAsync` is null for ordinary access, ID and refresh token entries. Returned access/ID JWTs contain `sid`, but the token store does not persist those JWT payloads; opaque refresh tokens do not expose raw `sid`.
- The current session-specific helper's `GetPayloadAsync(...).Contains(sid)` filter consequently skips those default token entries. Durable token-entry-to-OP-session association is unresolved and tracked in issue #61.
- The refresh-replay path uses subject+client scope without session ID. The two-session PostgreSQL test in PR #59 passed exact-head CI #522 on `950a3e7871d9f8265c750808c0bb957193084f9b`: session two's domain refresh family remains Active while its refresh request fails and its access token is rejected by UserInfo after session one's refresh replay. App-only logout two-session test passed PR #59 exact-head CI #527: both OP sessions remain Active; only the target domain refresh family is revoked; default access/identity/refresh token entries for both sessions remain Valid; target refresh fails through domain family, other refresh succeeds, and both access tokens remain accepted by UserInfo. This confirms session-specific token-entry under-revocation. Section 6.12.14 proposes (not approves) a token-entry-ID to OpSession association created by a custom GenerateTokenContext handler after OpenIddict CreateTokenEntry, with an outer transaction required to cover the manager's immediate SaveChanges.
- PR #56 section 6.12.13 records this as a source/test finding, not an approved policy or implementation. No runtime, token-format, validation, schema or key-management changes.

## Correction — OpenIddict 7.10.1 token-cache lifetime — 2026-12-20

- The earlier section 6.12 wording that described the OpenIddict token cache as process-local/cross-replica persistent was too broad.
- Exact 7.10.1 source shows `IOpenIddictTokenCache<T>` is registered with `TryAddScoped` in `OpenIddictCoreExtensions.cs`. Each DI request scope gets its own cache; it is not a process-wide singleton.
- The scoped cache can retain a subject enumeration and token entity during one long-lived request. A concurrent remote insert/revocation cannot invalidate that already-running scope's cache. A new scope receives a fresh cache and observes committed PostgreSQL state.
- Test-only branch `test/issuer-openiddict-postgres-atomicity`, current head `0a7c9862b080007cc3d4ae71af4e79ffc580b0e0`, explicitly tests same-scope cached reads versus fresh-scope reads. Exact-head CI #503 is queued; no result is claimed.
- PR #56 design section 6.12.3/6.12.6 and source references have been corrected on `docs/bcl-operational-recovery` (commit `cfab748752a91030fc53d719e2210c0354261d5a`). No runtime cache configuration or product behavior is changed.

## Cross-repository working rule

Before work in either Auth-Gateway or RockPedia, consult the latest `PROJECT_MEMORY.md` from both repositories. Auth-Gateway is actively evolving and its current memory must be checked before any RockPedia authentication/identity/OIDC/BFF/session/logout integration work. Auth-Gateway work affecting consumer contracts must also consult RockPedia's memory. Verify live branches, PRs and exact-SHA CI rather than treating memory statements as proof of current implementation. For shared-contract changes, update both repository memories and relevant docs on their owning branches; reconcile cross-project status at closeout. The root `AGENTS.md` makes this mandatory.

## Slice 5 (BFF package) candidate on feat/bff-slice5 — 2026-12-14

- Slice 4 (PR #25) was merged into `master` on 2026-12-13 with the owner's authorization (merge commit `8e43239d`). Slice 5 is the consumer BFF package on `feat/bff-slice5`, based on that master commit. PR #26 remains open and unmerged; do not merge without separate owner authorization.
- `AuthGateway.Bff` provides OIDC Authorization Code + PKCE, consumer-owned pre-session identity provisioning, explicit one-time account linking, login/session/CSRF/logout/link/backchannel-logout endpoints, local-first logout, and a minimal session DTO. The consumer retains ownership of local accounts, roles, permissions and linking policy.
- Durable session custody: the cookie carries only a high-entropy opaque handle (SHA-256 hash at rest); ticket payload is Data-Protection-protected in the consumer's own database through `AuthGateway.Bff.EntityFrameworkCore`. Consumer owns schema/migrations; no automatic production migration. Client/issuer/subject binding is rechecked. Activity slides idle expiry monotonically without rewriting ticket payload and never exceeds the absolute ceiling.
- Refresh uses distributed leases and fencing. Commit requires a live session and unexpired lease. Any ambiguous outcome after dispatch (including cancellation, transport uncertainty or malformed success JSON) retires the local session before the lease can be released. Refreshed ID Tokens are independently validated against issuer metadata/JWKS and client audience; prior validated ID Token and refresh token are retained when replacement tokens are omitted.
- EF timestamps are stored as UTC ticks to support portable relational comparisons for idle/absolute expiry, lease expiry, link expiry and replay retention.
- Back-Channel Logout requires `typ=logout+jwt`, `iat` with a five-minute maximum age and 30-second clock/future skew, `jti`, empty event object, no nonce and mandatory `sid` for this confidential-client package. Unknown signing keys request metadata refresh and return retryable 503. Replay insertion and issuer/client/sid/optional-subject revocation are atomic; duplicate deliveries are idempotent. The store API requires sid and no longer exposes unscoped revocation/replay operations.
- Account linking rejects expiry at/before now and expiry more than ten minutes ahead. Startup validates both consumer hooks without resolving scoped instances from the root provider.
- Compiled sample: `samples/AuthGateway.Bff.Sample`. BFF test suite: 19 tests. CI #85 passed on head `58f1504755935cbd66e6f04be5848b58c9bb69a8`; the subsequent documentation/memory sync commit `3df72755e35d74ab3e33ae816bc93549f93137cd` passed CI #86 ([run 49304044640](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/49304044640)): Release build, 19/19 BFF tests, 50/50 issuer tests and issuer Docker image build. No package publication or deployment.

## Issuer slice 4 (credentialing portal) implemented on feat/issuer-slice4-admin — 2026-12-13

- Slice 3 (PR #24) was merged into `master` on 2026-12-13 with the owner's authorization (merge commit `5e1cd532`, branch kept; the slice-3 section below saying merge requires authorization is superseded). Owner then chose slice 4 as proposed: the credentialing UI. Branch `feat/issuer-slice4-admin` from master `5e1cd532`, fresh code in English.
- Restrictive administration portal at `/admin` (item 6), outside open registration: only designated administrators (`Account.IsAdministrator`) enter; everyone else is denied and audited. First administrator via one-time bootstrap secret from installation configuration (`Issuer:BootstrapSecret` + mandatory expiry, item 8F): signed-in active account, fresh authentication, rate-limited, consumed forever (`AdministratorBootstrap` row), email never proof. Administrators grant/revoke the role by subject; the last administrator cannot be revoked through the portal.
- Clients (items 3 and 5): registration request with closed types (confidential BFF, credentialed SPA, service), one registration per environment, open vs assigned-only access policy, exact HTTPS redirect/post-logout allowlists (no wildcards/fragment/user-info; loopback HTTP Development-only) and SSRF-validated back-channel logout URI. Administrator approves or rejects; approval generates the secret, shows it exactly once and stores only a salted PBKDF2 verifier, mirroring the protocol registration into the OpenIddict application store. SPA clients are public, PKCE-required, secretless, and offline access is refused for them until the fine SPA conditions are decided. Block revokes grants, refresh families and OpenIddict tokens and stops authorize/token; unblock, secret rotation (shown once; previous secret stops at rotation — OpenIddict holds one secret, so overlap stays a known limitation), offline-access credentialing, per-client provider allowlist and assignments are administrator actions.
- Providers (item 7): instances are registered in the portal disabled, secret write-only encrypted, discovery test recorded, and enabling requires a successful test; replacing the secret disables the instance until retested. Configuration seeding remains as before and never overrides administrator state.
- Critical actions require authentication at most 5 minutes old (item 8A) and antiforgery; every action writes a security audit event in the same save. Migration `AddCredentialingPortal` (Development-applied; production application stays a separate gate). Tests: bootstrap wrong/right/once, approve-shows-secret-once with token flow and block, SPA without secret and offline refused, provider enable requires test with write-only secret, stale authentication redirected, wildcard redirect rejected. Back-Channel Logout delivery, BFF package and deployment remain out of scope. Merge requires separate owner authorization after exact-head CI evidence.

## Issuer slice 3 (real upstream provider) implemented on feat/issuer-slice3-provider — 2026-12-13

- Slice 2 (PR #23) was merged into `master` on 2026-12-13 with the owner's authorization (merge commit `4a866acd`, branch kept; the slice-2 section below saying PR #23 is not merged is superseded). Owner then chose slice 3 as proposed: a real upstream provider, without fixing which providers are enabled (usage decision, item 7). Branch `feat/issuer-slice3-provider` from master `4a866acd`, fresh code in English.
- Generic OIDC adapter in code, provider instance as data (item 7): `Provider` gained display name, client id and scopes (migration `AddProviderInstanceFields`, Development-applied; production application stays a separate gate). Instances are seeded from `Issuer:Providers` configuration until the administration UI lands; seeding never re-enables an administrator-disabled instance and can seed the per-client allowlist (`AllowedClientIds` -> `ClientProviderPolicy`). Secrets are write-only, stored only as Data Protection ciphertext, never returned.
- Discovery and every advertised endpoint are SSRF-validated (items 5/7): HTTPS only (loopback HTTP Development-only), private/loopback/link-local/metadata/CGNAT/documentation addresses rejected, DNS re-resolved and checked at connect time (rebinding-safe), no redirects, no environment proxy, bounded responses, discovery issuer must match the registered issuer exactly.
- Hosted login offers the intersection global (enabled instance) ∩ client (server-side allowlist; no allowlist entry means not offered) ∩ user (identity disabled/unlinked for the known account hides the provider). Start and callback re-check the intersection; flow state/nonce/PKCE verifier travel in a protected HttpOnly cookie (10 minutes). Code exchange uses PKCE S256 and `client_secret_basic`/`client_secret_post` per discovery; the ID token is fully validated (JWKS signature, issuer, audience, lifetime, nonce, azp).
- Identity is the exact `(iss, sub)` pair, never email: same email with a different subject creates a distinct account (proven by test). Disabled identity is denied; an unlinked tombstone inside its window denies silent re-registration (item 8). A first sign-in creates the account in quarantine (`Pending`, item 6) with an opaque local subject: open clients only — closed (assignment) clients and sensitive scopes (`offline_access`) are denied at authorize and token until verification passes. The central session records its provider/identity dependency.
- Tests: in-process fake OIDC provider (TestServer, RS256 ID tokens) end to end to token issuance, allowlist intersection, same-email/distinct-subject, disabled identity hidden and denied, quarantine closed-client/offline denial, SSRF policy unit checks. Credentialing/administration UI, Back-Channel Logout delivery, BFF package and deployment remain out of scope. Merge requires separate owner authorization after exact-head CI evidence.
- Pre-merge review package applied on the same branch (owner-approved): authorize/token/consent re-check the session's provider layer (enabled instance, active identity, client allowlist) so direct-login/SSO cannot bypass it and disabling a provider/identity stops existing sessions; honest freshness — session `auth_time` comes from the validated upstream claim, `prompt=login`/`max_age` are forwarded upstream and verified at callback (stale/future/missing auth_time denied); configuration seed is creation-only for allowlist policies, race-safe across replicas, duplicate provider keys fail startup, issuer change under linked identities is refused, unchanged seed writes no audit; Data Protection uses a named persistent key ring (`Issuer:DataProtectionKeyRingPath`, required outside Development) and decryption/discovery failures are audited friendly errors; SSRF edges closed (IPv6 unspecified/NAT64/Teredo/6to4, fragment/query rejection, localhost must resolve to loopback, connect tries all validated addresses), discovery/JWKS malformed handling with JWKS cache + one rotation refresh, asymmetric-only signing algorithms, `azp` required for multi-audience, identity bound to the provider instance (unique index gains `provider_id`, migration `BindExternalIdentityToProviderInstance`), previous browser session revoked for any account, per-flow state-named cookie with server-side single-use, callback rate limit, atomic account+session+audit on relational stores, login CSP allows the discovered authorization-endpoint origin including the error page. Tests added for each behavior; merge still requires separate owner authorization after exact-head CI evidence.

## Issuer slice 2 (token issuance) implemented on feat/issuer-slice2-tokens — 2026-12-13

- Slice 1 (PR #22) was merged into `master` on 2026-12-13 with the owner's authorization (merge commit `156d7aa`, branch kept, post-merge `validate` green including the Docker image build and locked restore). The slice-1 section below saying PR #22 awaits a merge decision is superseded.
- Owner authorized slice 2 as proposed: token issuance. Branch `feat/issuer-slice2-tokens` from master `156d7aa`, fresh code in English, nothing copied from the POC.
- Central OP session (item 4): HttpOnly host-only cookie, 8h idle enforced against the `OpSession` record (database stores only the SHA-256 hash of the session id), 7d absolute ceiling in ticket and record; SSO reuse across clients with independent per-client checks (active client, assignment-closed clients, offline credentialing) on every authorize; `prompt=none` without a session answers `login_required`, `prompt=login` forces fresh sign-in.
- Authorize: single grant per account+client created/reused with scope ceiling union (revoked grant denies); consent only for sensitive scopes (`offline_access`), remembered in `UserConsent` with events, denial redirects `access_denied` with state; `offline_access` for a non-credentialed client is rejected `invalid_scope` at authorize and token (off by default, item 4).
- Token: authorization code 2 minutes single-use with PKCE S256, access JWT 5 minutes (audience = client), identity token 5 minutes with `sub`/`sid`/`auth_time`/`nonce`; refresh flow registered with rolling rotation and **zero reuse leeway** (no grace window, item 4), 7-day refresh ceiling; session-bound refresh dies with the central session, only credentialed offline access outlives it. OpenIddict authorization storage is disabled — the domain `ClientGrant` is the authorization record (item 11C); token entries still back revocation.
- Userinfo: minimal (`sub`, `sid`, `name` only with `profile` scope), 401 without a valid access token.
- Logout (items 4 and 9): GET only renders the confirmation page (never signs out — logout CSRF closed); POST requires antiforgery and an explicit choice — app-only revokes that client's tokens/refresh and keeps the central session, sign-out-everywhere revokes all clients, terminates the central session and signs out the cookie; both record a `RevocationEvent`. Back-Channel Logout delivery is not in this slice.
- Development account and confidential client exist only through local configuration (`Issuer:DevelopmentAccountPassword`, `Issuer:DevelopmentClient:*`) and only in Development; their presence outside Development refuses startup (fail-closed). No real upstream provider, credentialing UI, BFF package or deployment in this slice. No schema change, so no new migration.
- Supply chain: `Microsoft.Bcl.Cryptography` pinned to the patched 10.0.16 (GHSA-jhxf-6qff-p2jg, NU1903 cleared) and `Microsoft.EntityFrameworkCore.Relational` pinned to 11.0.1 (the Npgsql 11.0.0 transitive 11.0.0 conflict broke issuer startup at runtime); lock files regenerated.
- Tests: end-to-end code flow with SSO + single grant, code replay and wrong PKCE verifier rejected, offline consent approve/deny/remembered, refresh rotation with consumed-token replay rejected, offline rejected for a non-credentialed client, logout confirmation/antiforgery/app-only/everywhere, idle-expired session, development configuration fail-closed. Merge requires separate owner authorization after exact-head CI evidence.
- PR #23 (`feat/issuer-slice2-tokens` -> `master`, not merged): code head `3fff0ba` with `validate` green on that exact SHA (run 49112334400, including locked restore, Release build/tests and the issuer Docker image build). Two CI fixes on the way: the Development in-memory database name is unique per host (captured once, so test hosts in one process do not share state) and tests do not parallelize; the idle-ceiling assertion measures from last activity, since resolving the session touches it. This memory/status update is a docs-only commit after `3fff0ba`; merge still requires separate owner authorization.
- Pre-merge review package applied 2026-12-13 (owner-authorized): sign-out-everywhere terminates **all** central sessions and revokes every grant's refresh families with a durable `LogoutDelivery` per client (grant records survive — signing out is not revoking future sign-in); app-only sign-out is limited to that client in the current central session, other devices keep working; post-logout redirects are honored only on exact allowlist match. Domain refresh families are now written under the single grant (item 11B) with a 7-day absolute ceiling rotation cannot extend, consumed-token records, and replay of a consumed refresh token revoking the family and its successor. Refresh issuance rechecks consent, client assignment access and the grant scope ceiling (a narrowed grant serves only its remaining ceiling). Refresh tokens are issued only with `offline_access`; session renewal inside the central ceiling is silent SSO (`prompt=none`), proven by test, with the non-offline refresh session check kept as defense in depth. Consent return URLs are revalidated as real authorize requests before recording consent (atomic consent + event + audit); `prompt=consent` and `max_age` are honored. Session touch is throttled and concurrency-safe; grant/consent/account creation races resolve to the single record. Security audit events are written for sign-in success/failure/rate-limit, grant creation, consent, authorize denial, token rejection, refresh replay/expiry and sign-out; login and token attempts are rate-limited per account/client + IP on top of the global per-IP limiter. Development seed no longer reactivates a blocked client, syncs the redirect allowlist exactly, and stores a salted PBKDF2 secret verifier. Back-Channel Logout delivery, real providers, credentialing UI, BFF package and deployment remain out of scope.
- CI fix after the package (2026-12-13): OpenIddict rejects a redeemed refresh token during request validation, before the passthrough token handler, so replay family revocation now runs in middleware ahead of authentication/OpenIddict (`DetectRefreshReplayAsync`); the successor dies with the family and the replay still answers `invalid_grant`. The tampered post-logout test accepts OpenIddict's fail-closed 400 rejection as well as the handler ignoring the URI, asserting no redirect to the tampered URI either way.

## Issuer slice 1 implemented on feat/issuer-slice1 — 2026-12-12

- Owner authorized master CI first (PR #21 merged, merge commit `f937d137`, required `validate` check and CODEOWNERS), then issuer slice 1 as proposed.
- Branch `feat/issuer-slice1` adds fresh product code (not copied from the POC): .NET 11 solution with Domain, Infrastructure, Issuer host, Aspire AppHost (PostgreSQL container + issuer Dockerfile container) and tests. All code and UI text is English.
- OpenIddict 7.10.1 server: discovery/JWKS, Authorization Code + PKCE S256 (refresh flow registration deferred to the token-issuance slice so discovery does not advertise offline_access/refresh_token this slice cannot issue), 2-minute code, 5-minute unencrypted JWT access token, 7-day refresh ceiling, openid/profile scopes (`offline_access` not registered globally; off by default per item 4). Token/userinfo/logout issuance is not implemented in this slice and returns 501 through passthrough endpoints; authorize redirects to the minimal English hosted login page preserving the original request in returnUrl for post-sign-in resume; the login page states no providers are enabled yet. Security headers (CSP, Referrer-Policy, HSTS outside Development), scoped no-store and a basic per-IP rate limiter are in place; Dependabot covers NuGet and committed lock files pin restore; the issuer Dockerfile runs non-root with a .dockerignore. AppHost is Development/localhost-only (explicit warning; loopback bind not guaranteed by Aspire).
- Initial EF Core schema model for the item-11 aggregates (accounts, providers, external identities/events, OIDC clients/policies/assignments, consents/events, OP sessions, authentication events/dependencies, authorization transactions, single grant per account+client, refresh families/records, revocation, logout deliveries/attempts, audit/outbox) plus OpenIddict EF stores, snake_case tables and columns, explicit restrictive foreign keys, length limits, enum checks, xmin concurrency and UpdatedAt maintenance. Development applies the initial EF migration (`InitialCreate`, scaffolded with the pinned dotnet-ef local tool) automatically via `Database.Migrate()`; outside Development nothing migrates automatically and applying migrations in production remains a separate, explicitly authorized operational step. NuGet lock files (`packages.lock.json`) are committed for every project and restore in locked mode is verified.
- Fail-closed outside Development: HTTPS issuer, database connection string and signing/encryption certificate files are required; development certificates and transport-security relaxation are Development-only. No real secret is committed.
- Out of scope: real upstream providers, client credentialing UI, BFF package, deployment/HML/PRD. Merge requires separate owner authorization after exact-head CI evidence.
- Pre-merge review package applied 2026-12-13 (owner-authorized resend after an expired approval): slice-boundary middleware runs before OpenIddict validation (explicit UseAuthentication placement, no authorization services in this slice), check constraints/partial index/xmin are relational-only model configuration, and `validate` CI run 49105110041 passed on exact head `fe3af85c`. PR #22 remains unmerged awaiting owner merge decision. Docker-image build in CI still requires a workflow edit through the web interface (patch prepared outside the repository).

## Proposed-contracts queue closed: items 1–11 decided, item 12 deferred — 2026-12-12

- Owner decision (2026-12-12, item 12, last of the Proposed-contracts review queue): **ADR-005 (hosting/deployment) stays Proposed until the joint final phase** across Auth-Gateway, Rockpedia and AI-Gateway — HML/PRD hosting, domains, budget, proxy/TLS/registry and CI/CD decided together after application construction. The VPS + Docker Compose + Nginx + GHCR reference in [ADR-005](docs/decisions/ADR-005-hosting-and-deployment.md) and the [operations reference](docs/operations/hosting-and-deployment.md) is **non-binding**; it decides no vendor/region/size/hostname, database placement, key/secret/TLS mechanism, backup/RPO/RTO, monitoring or availability architecture, and authorizes no deployment.
- **Queue closure:** items 1–11 decided and registered — ADR-003 OIDC core Accepted; OpenIddict selected (7.x, floor 7.10.1); SPA only credentialed in the Auth-Gateway UI with admin block; token/session lifecycle (SSO with independent checks, consent only for sensitive scopes, single grant per user+client, central session 8h idle/7d absolute, local session up to the central ceiling, 5-minute JWT, refresh rotation without grace, `offline_access` off by default, app-only logout vs sign-out-everywhere); client registration (request + admin approval, limited Client Manager delegation, anti-SSRF destination governance, secret with rotation); registration/access (restrictive admin portal, per-client access policy, invites, layered anti-abuse, emergency switch); dynamic providers (ADR-006 Accepted); account/linking security; BFF durable session/refresh/logout (ADR Accepted); BFF API principles with **hook signatures frozen** on compiled-sample evidence (CI #239 green on POC SHA `3210693a`); logical persistence model. Item 12 deferred as above.
- ADRs **Accepted**: 001, 002, 003, 004, 006, 007 and the BFF durable-session ADR. ADR-005 remains **Proposed**.
- **Gates still closed, none authorized by this closure:** product implementation (including any first slice), physical schema/migrations, BFF package implementation/publication, browser linking-callback proof, durable session store, master PR CI/required checks/CODEOWNERS, signing/Data Protection key protection and rotation, rate limiting, NuGet lockfiles, real-provider exercise, formal OIDC/BCL conformance and security review, joint HML/PRD. Next step is the owner's decision on whether/how to authorize a first implementation slice. The sections below saying item 12 is last/next are superseded by this section.

## Logical persistence model decided (item 11); item 12 last — 2026-12-12

- Owner decisions (2026-12-12, item 11 of the Proposed-contracts review queue, decided one by one): aggregate inventory and invariants approved as proposed — Account, ExternalIdentity (+events/tombstone), Provider, OidcClient/policies, ClientAssignment, UserConsent (+events), OpSession, AuthenticationEvent (+dependencies), AuthorizationTransaction/Code, ClientGrant, RefreshTokenFamily/Token, RevocationEvent, LogoutDelivery (+attempts), SecurityAuditEvent/Outbox, with their uniqueness rules and irreversible terminal states; approving which facts exist, not any table/column/migration (11A); **single logical grant per user+client with separate refresh families per OP session/resource**, reconciling and superseding the document's older grant-per-session/resource proposal (11B); OpenIddict owns only protocol artifacts, Auth-Gateway owns account/identity/session/grant/consent/revocation/audit aggregates, no duplicated state (11C); codes/refresh only as keyed hashes, client secret only as verifier, provider secrets write-only encrypted, signing keys outside the database, stable signed Logout Token persisted encrypted for delivery retries (11D); transaction invariants as proposed — concurrent first sign-in resolves to one Account, code redemption one winner, atomic refresh rotation, unlink revoking and enqueueing delivery in one transaction, revocation + outbox atomic (11E); append-only immutable audit (retention item 8E) and step-up assurance bound to its identity/provider evidence, failing closed if that evidence is revoked (11F).
- Registered in the [logical persistence model](docs/architecture/logical-persistence-model.md) (owner-decisions section, grant cardinality reconciled, DATA-02/03/06/08/09/10 decided, DATA-05/07 retention decided with representation/mechanics open, DATA-01/04 open for the physical-schema decision). **No physical schema, table/column names, ORM mappings, migrations or implementation are authorized.** Remaining queue: item 12 (ADR-005/hosting) last, joint HML/PRD deferred to the final phase. The section below saying "item 11 next" is superseded by this section.

## BFF hook signatures frozen; item 11 next — 2026-12-12

- The compiled consumer sample authorized by the owner was built as an isolated POC (branch `poc/consumer-sample`, PRs #16/#17 merged into `poc/openiddict-dotnet11`, master untouched): pre-session provisioning with denial issuing no session, and explicit one-time linking preserving the original session with no new cookie, email never linking, `offline_access` not requested by default. CI #239 passed on exact POC SHA `3210693a` (build, protocol-tests including the 15 sample hook tests, aspire-smoke).
- Owner decision (2026-12-12): **freeze only the hook signatures** — `ILocalIdentityProvisioner.ResolveOrProvisionAsync` with `LocalIdentityResolution`/`LocalIdentityDenial` (closed enum plus optional detail), `AuthGatewayExternalIdentity` without email and with `SessionId` as the Auth-Gateway `sid`, opaque string `LocalUserId`, and `IAccountLinkingService.BeginAsync`/`CompleteAsync` with typed `AccountLinkOutcome` and the transaction token never exposed to the consumer. Registered in the [BFF public API contract](docs/architecture/bff-public-api-contract.md) section 12.4 and [reusable consumer integration](docs/architecture/reusable-consumer-integration.md). Consumers may code against the hooks.
- **Not frozen:** options, session DTO, hook registration, endpoint routes, DI lifetimes, credential provider, templates, versioning/feed — those freeze only after the browser linking-callback proof and the durable session store. No package implementation/publication, schema or deployment is authorized. Remaining queue: item 11 (logical persistence model), then item 12 (ADR-005/hosting, joint HML/PRD). The item-10 principles section below saying signatures depend on the sample decision is superseded by this section.

## BFF public API + Blazor principles decided (item 10) — 2026-12-12

- Owner path (2026-12-12, item 10 of the Proposed-contracts review queue): **principles first, compiled sample later**. Decisions, one by one: package boundary `AuthGateway.Bff` + optional EF adapter + `AuthGateway.Templates`, no `.Core`/`.Abstractions`/`.AspNetCore` split in the first iteration (10A); login/session/csrf/logout endpoints with a minimal session DTO carrying no tokens, raw claims, roles or permissions, display projection owned by the consumer (10B); fail-closed configuration with strong authority/client/callback/cookie/session validation, production refusing to start without credential, durable store and persistent keys, secrets server-only (10C); narrow extensibility — raw `OpenIdConnectOptions`/`CookieAuthenticationOptions` are not the primary API and no hook may disable PKCE, state, nonce, issuer/audience validation, secure cookie or antiforgery (10D); Blazor same-origin baseline, no custom JavaScript, CSRF token in memory only, same-site sibling subdomains only later with exact CORS and browser tests, cross-site third-party cookies out (10E); hook invariants — pre-session local provisioning/resolution before ticket/cookie with denial issuing no session, explicit one-time linking bound to the current local user/session preserving the original session with no new cookie, email never links, names/types deliberately unfrozen (10F).
- Registered in the [BFF public API contract](docs/architecture/bff-public-api-contract.md) (section 0), [reusable consumer integration](docs/architecture/reusable-consumer-integration.md) and [Blazor WASM integration](docs/architecture/bff-blazor-wasm-integration.md). Item-10 principles are closed; exact signatures (names/types/results, DI lifetimes, route customization, projection API, credential provider, template options, versioning/feed) depend on the compiled consumer sample. This authorizes no sample, package, schema, migration or deployment. Remaining queue: ~2 decision blocks (logical persistence model, ADR-005/hosting) plus the compiled sample decision. The item-9 section below saying "next BFF public API + Blazor (item 10)" is superseded by this section.

## BFF durable session/refresh/logout decided (item 9) — 2026-12-12

- Owner decisions (2026-12-12, item 9 of the Proposed-contracts review queue, decided one by one): dedicated BFF persistence in the consumer-owned database/schema with its own context and session/lease/replay tables, consumer owns provisioning/migrations, no automatic production `Database.Migrate()` (9A); opaque session handle stored hash-only, token payloads protected with Data Protection, durable consumer key ring shared only by that consumer's replicas, key loss/replacement fails closed with reauthentication including database restore without compatible keys (9B); distributed database lease with fencing and conditional commit where revocation/expiry win, expired lease never authorizes refresh-token reuse, ambiguous outcome requires reauthentication, no custom idempotency extension (9C); local idle/absolute lifetimes within the central ceiling, bounded batch cleanup, short retention of revoked/expired and logout-replay records then purge (9D); one consolidated logout/revocation contract in two halves — Back-Channel Logout for confidential BFF clients with mandatory `sid`, durable at-least-once issuer outbox/retry, consumer acknowledgement only after durable local invalidation, central revocation proceeds while a consumer is unavailable (9E); RP-Initiated Logout local-first with OP failure never undoing local revocation, refresh token revoked on logout, short-lived Logout Token with restricted signing algorithms, replay retained only for the bounded window (9F).
- The [durable-session ADR](docs/architecture/adr-bff-durable-session-and-refresh-coordination.md) is **Accepted**; registered also in the durable session store, refresh protocol, BFF logout protocol (consumer half) and consumer logout/revocation (issuer half) documents, REV-01..09 decided (REV-06/07 by item 4, REV-10 retention by item 8E). Still Proposed/Open: exact schema/mappings, lease timeout and retention values, key-management provider, endpoint paths/DTOs, algorithm list/token-age values, alert thresholds/retry schedule. This authorizes no implementation, schema, migration, packages or deployment. Remaining queue: ~3 decision blocks, next BFF public API + Blazor (item 10), whose exact signatures depend on a compiled consumer sample. The item-8 section below saying "next BFF durable session/refresh/logout (item 9)" is superseded by this section.

## Account/linking security decided (item 8) — 2026-12-12

- Owner decisions (2026-12-12, item 8 of the Proposed-contracts review queue, decided one by one): step-up reauthentication at most 5 minutes old for critical actions — link/unlink identity, recovery, role change, critical client/provider configuration (8A); revocation proportional to the event — unlink revokes only dependent sessions/grants, account suspension revokes everything, Administrator-role removal revokes administrative sessions, compromised provider revokes sessions authenticated through it (8B); non-authenticating tombstone retained 1 year, re-link only to the same Account with fresh proof, a different Account only through a controlled process (8C); recovery ladder — another linked identity first, then single-use recovery codes, controlled support as last resort with dual control/delay/audit, separate last-administrator break-glass (8D); append-only minimized audit without secrets, security/administration events retained 2 years and access logs 1 year, then purge/anonymization (8E); first-administrator bootstrap by a one-time secret generated at installation and supplied out-of-band, single-use, expiring and permanently dead after completion, email only an account locator (8F); profile refresh of allowlisted claims only, never re-keying identity or granting a role, `auth_time`/`amr`/`acr` trusted only from a provider configured for that trust, multiple distinct subjects at one provider are distinct identities (8G).
- Consolidation: [account security lifecycle policy](docs/architecture/account-security-lifecycle-policy.md) is the single account/linking security policy (SEC-01..14 decided); the two account-linking documents became historical/invariant references pointing to it, and the superseded "initially Google and GitHub" wording was corrected (enabled providers are a usage decision). Bootstrap proof registered in credentials/account administration. Still Proposed/Open: implementation details (event catalog, purge mechanics, break-glass procedure, recovery-code delivery guidance, storage representation). This authorizes no implementation, schema, UI, packages or deployment. Remaining queue: ~4 decision blocks, next BFF durable session/refresh/logout (item 9). The item-7 section below saying "next account/linking security (item 8)" is superseded by this section.

## Dynamic providers decided (item 7) — 2026-12-12

- Owner decisions (2026-12-12, item 7 of the Proposed-contracts review queue, decided one by one): data-driven provider registration in the Auth-Gateway UI over code-defined protocol adapters — a genuinely new protocol requires reviewed adapter code (7A); only administrators create/test/enable/disable global provider instances, a client's responsible manager only manages that client's provider allowlist (7B); provider secrets write-only, encrypted at rest, rotatable, test before enabling, anti-SSRF validation of issuer/discovery destinations, disabling blocks new sign-ins without deleting linked identities, deletion only with no linked identities otherwise decommission/tombstone (7C); centrally hosted login is the default and an optional Blazor component only presents/initiates the flow with no provider parameters (7D); the user connects/enables/disables/unlinks their own methods and effective availability is the intersection global ∩ client ∩ user (7E); the consumer setup wizard saves the server-side allowlist and generates a JSON snippet that only narrows presentation and never grants access (7F).
- [ADR-006](docs/decisions/ADR-006-dynamic-provider-registry.md) is **Accepted** with these decisions; the line fixing Google/GitHub as initial providers was removed — which providers are enabled is a usage decision. Registered also in the dynamic-provider administration, hosted-login, user-provider-preferences, consumer wizard and reusable Blazor component documents, README and docs index. Still Proposed/Open: adapter capability set, key-management implementation, health/test semantics, second-administrator approval, branding/auto-redirect, account-wide vs per-client user enablement, wizard placement/details, Blazor package distribution/API. This authorizes no implementation, schema, UI, packages or deployment. Remaining queue: ~5 decision blocks, next account/linking security (item 8). The item-6 section below saying "next dynamic providers (item 7)" is superseded by this section.

## Registration/access decided (item 6) — 2026-12-12

- Owner decisions (2026-12-12, item 6 of the Proposed-contracts review queue, decided one by one): first-party administration portal restrictive, no public signup, only designated/invited administrators (REG-04); per-client access policy (open, invitation-only or assigned-only), existing Account gains no automatic access to a closed client (REG-01/06); invitations client-bound, single-use, expiring, hashed, issuable by an Administrator or the client's responsible Client Manager (REG-05/07); layered anti-abuse without closing open registration — per-IP/per-account rate limits, provider/email verification where applicable, new-account quarantine (no closed-client access or sensitive actions until verifications pass); global emergency switch approved — Administrator stops new registrations in an incident without disabling existing Accounts (REG-09); email-domain match never proves identity or authorization (REG-08).
- Registered in the registration/client-access policy and credentials/account administration documents. Still Proposed: remaining operational details (rate-limit values, verification/quarantine mechanics, invitation lifetimes, emergency-switch procedure), bootstrap protection mechanism, recovery/retention. This authorizes no implementation, schema, UI, packages or deployment. Remaining queue: ~6 decision blocks, next dynamic providers (item 7). The item-5 section below saying "next remaining registration/access (item 6)" is superseded by this section.

## Client registration decided (item 5) — 2026-12-12

- Owner decisions (2026-12-12, item 5 of the Proposed-contracts review queue, decided one by one): a new client is created by request plus administrator approval in the Auth-Gateway UI — neither free/self-service-active nor administrator-only creation (CLI-01); limited Client Manager delegation — metadata and the own client's provider allowlist, while redirect URIs, scopes, credentials and suspension/block are administrator-only (CLI-02/03); anti-SSRF destination governance — exact HTTPS allowlists without wildcard for redirect/post-logout/origins, and `backchannel_logout_uri` with mandatory HTTPS, private/metadata IP blocking, anti DNS-rebinding and no redirect following (CLI-09; closes the audit BCL SSRF finding as a requirement); confidential clients authenticate with a strong Auth-Gateway-generated secret shown once, stored hash-only, with assisted rotation and short overlap, `private_key_jwt` optional, mTLS out for now (CLI-07); confirmatory rules as proposed — closed client types (confidential BFF, credentialed SPA, service/machine), one registration per environment (dev/hml/prd) with separate credentials, suspension/block revoking grants and refresh and notifying the responsible Client Manager, and audit of creation/approval/change/rotation/block (CLI-04/05/10/11).
- Registered in the client registration policy and ADR-003's "Not decided" list (client authentication/registration removed). Still Proposed/Open/Deferred: grant-type set beyond interactive Authorization Code + PKCE (CLI-06), scope/audience model details (CLI-08), domain verification (CLI-12), fine-grained SPA conditions. This authorizes no implementation, schema, UI, packages or deployment. Remaining queue: ~7 decision blocks, next remaining registration/access (item 6). The item-4 section below saying "next client registration (item 5)" is superseded by this section.

## Token/session lifecycle decided (item 4) — 2026-12-12

- Owner decisions (2026-12-12, item 4 of the Proposed-contracts review queue, decided one by one): SSO reuse of the central session across clients with independent access/provider checks per authorization, fresh authentication when the session's provider is not accepted by the requesting client (FLOW-01+02); explicit consent only for sensitive scopes, remembered and revocable (FLOW-03); single grant per user+client, reused, revocation cuts all access, new sensitive scope consents and expands the same grant (FLOW-04); central session 8h idle / 7d absolute (FLOW-06); consumer local session defined by the consumer up to the central ceiling, never surviving the central session's end without reauthentication (FLOW-13); JWT access token of 5 minutes, residual validity until expiry (TOK-02/03, FLOW-12); authorization code 2 minutes, single-use (FLOW-05); refresh with atomic rotation, single-flight, no grace window, lost response means reauthentication (FLOW-07/TOK-04); `offline_access` off by default, only for a client credentialed for it as a sensitive scope with consent (FLOW-08); "sign out" leaves only that app, sign-out-everywhere (central + all clients via Back-Channel Logout, with confirmation/antiforgery) is a separate explicit option (FLOW-09; closes the audit logout-CSRF finding as a requirement); unlinking/disabling an identity revokes dependent sessions (FLOW-10, as proposed); step-up preserves the same central session (`sid`) with an immutable event (FLOW-11, as proposed).
- Registered in the lifecycle and token/session documents and in ADR-003's "Not decided" list (decided items removed; ID-token lifetime, claims/userinfo, fine-grained SPA conditions, cookies/CSRF/CORS, branding UX and client authentication/registration remain open). This authorizes no implementation, schema, packages or deployment. Remaining queue: ~8 decision blocks, next client registration (item 5). The item-3 section below saying "next token/session lifecycle (item 4)" is superseded by this section.

## SPA client credentialing decided — 2026-12-12

- Owner decision (2026-12-12, item 3 of the Proposed-contracts review queue), in the owner's words: "O cliente spa deve ser credenciado no site do auth-gateway, criar uma ui para cadastro e credenciamento, com opção admin de block". Confirmed interpretation: the confidential consumer-owned BFF remains the standard browser pattern; a browser SPA (public) client may exist only if registered and credentialed through the Auth-Gateway's own client registration/credentialing UI; an administrator can block a credentialed SPA client, revoking its access; an SPA without credentialing does not authenticate.
- Minimum derived requirements recorded (no schema/UI design approved): active/blocked client state, issuer-side enforcement on authorization and refresh, audit trail of credentialing and blocking. Building the UI is future implementation, not authorized now.
- Still not decided (proposal/gate for following items, notably item 5, client registration): fine-grained SPA conditions (in-memory-only tokens, no persisted refresh, strict scopes/lifetimes, same-site vs cross-site topology, token-mediating backend). Remaining queue: ~9 decision blocks, next token/session lifecycle (item 4).

## Issuer library selected: OpenIddict — 2026-12-12

- Owner decision (2026-12-12, item 2 of the Proposed-contracts review queue): **OpenIddict (7.x line, minimum 7.10.1, Apache-2.0) is the selected issuer library**. OP session, Back-Channel Logout and lifecycle are Auth-Gateway responsibilities (own extension, as proven in the POC, Gate B closed CI #236, hardening CI #237). Duende IdentityServer is discarded; reopening it requires explicit owner approval of cost.
- Selecting the library authorizes no production package, schema, implementation or deployment. Remaining queue after item 2: ~10 decision blocks (item 3, BFF vs. SPA, was decided on 2026-12-12: SPA credentialing — see section above).

## ADR-003 core accepted — 2026-12-12

- Owner decision (2026-12-12, item 1 of the Proposed-contracts review queue): the ADR-003 core is **Accepted** — Auth-Gateway as OIDC provider, central hosted login, Authorization Code + PKCE (S256) including confidential BFF clients, confidential consumer-owned BFF as the standard browser pattern, per-client upstream-provider allowlist with server-side enforcement, exact redirect/post-logout URIs, public discovery/JWKS, ID Token for the client and Access Token with explicit audience, consumer business roles/permissions local, and consumer validation duties.
- The line fixing Google/GitHub as initial providers was removed: which providers are enabled is a usage decision, not construction (owner decision 2026-12-12).
- Still open (the ADR "Not decided" list remains the queue): token format/lifetimes, refresh, sessions, logout, cookies/CSRF/CORS, consent, client authentication method, and the remaining decision blocks (library selection, item 2, was decided on 2026-12-12: OpenIddict — see section above). Accepting the core authorizes no implementation, schema, packages or deployment.
- Superseding the stale section below: the audit "fix now" block was completed on 2026-12-12 — PR #4 merged into `poc/openiddict-dotnet11` (merge commit `5838d9b2`, CI #237 green on that exact merge commit), PR #5 merged into `master` (`6ebdced3`), `poc protection` ruleset active (force-push/deletion blocked) and private vulnerability reporting enabled.

## Security audit "fix now" block — execution status 2026-12-12 (superseded by the section above)

- Owner authorized executing the audit "fix now" block on 2026-12-12. POC hardening is in PR [#4](https://github.com/marcosbrandi/Auth-Gateway/pull/4) (`fix/poc-security-hardening` -> `poc/openiddict-dotnet11`, head `58d2d98a`): issuer fail-fast outside Development, `.local` redirect/post-logout URIs removed from the client seed, BFF security headers and `no-store` on `/bff/session`/`/bff/csrf`, redacted browser-test diagnostics, Microsoft packages/SDK on the 11.0.1 servicing line (SDK 11.0.101; Npgsql EF provider remains 11.0.0, no 11.0.1 published), and an explicit localhost-only AppHost warning in the POC README (Aspire does not guarantee loopback-only binding for fixed ports 7001-7006; diagnostics remain Development-only). Exact-head CI and merge of PR #4 are still pending: the POC workflow triggers only on push to `poc/openiddict-dotnet11` or manual `workflow_dispatch`, so a dispatch on the PR branch (or the post-merge push run) must be green before this is claimed validated.
- Repository hygiene in this change: `SECURITY.md`, issue/PR templates, `.github/dependabot.yml` (github-actions; NuGet entry deferred because Dependabot reads the default branch and the POC manifests do not exist on `master` yet), and `.gitignore` rules for `*.pfx`/`*.pem`/`*.key`/`.env.*`.
- Still pending settings/interface steps (not claimed done): POC workflow hygiene (`persist-credentials: false`, job timeouts, 7-day artifact retention, no container-log dumps) because the GitHub App lacks `workflows` permission; a ruleset protecting `poc/openiddict-dotnet11` against force-push/deletion; and enabling/verifying private vulnerability reporting. Merged branches (`foundation/identity-architecture`, `docs/add-mit-license`, `docs/post-merge-reconciliation`) were not deleted; that remains a separate owner decision.
- Remaining production gates, unchanged: master PR CI/required checks/CODEOWNERS (proposed, not imposed), logout CSRF/consent policy, BCL destination (SSRF) validation before dynamic client registration, production key protection/rotation, rate limiting, retention/operations, NuGet lockfiles, and approval of the Proposed ADRs/contracts. Confirming POC credentials were never reused outside the POC is the owner's item.

## Post-merge reconciliation (A1) and security audit — 2026-12-12

- PR [#1](https://github.com/marcosbrandi/Auth-Gateway/pull/1) "Establish Auth-Gateway identity architecture" was merged into `master` on 2026-12-12 with the owner's explicit authorization, merge commit `ca0b31d120c8b69ac82fd6bd1a2e7c1e79eecdf9` (master head before this A1 reconciliation). The `foundation/identity-architecture` branch (head `08e27677`) was kept, not deleted, as retained history. `master` is now the canonical architecture/documentation foundation; it carries no product code. Sections below that describe PR #1 as open/Draft or the merge as awaiting the owner's decision are historical and superseded by this section.
- The merge registered the proposed architecture on `master`; it did not approve it. Gates that remain closed: ADRs 003/005/006 and the Proposed contracts are not accepted; no production schema/migrations, package extraction/publication (`AuthGateway.Bff`/`AuthGateway.Blazor`), final OpenIddict selection, deployment or HML/PRD decision is authorized. The POC remains isolated on `poc/openiddict-dotnet11` (head `508f8e18`, Gate B closed on CI #236); `poc/openiddict-dotnet10` is historical; `docs/add-mit-license` was already merged via PR #2 and is retained.
- A read-only security audit of the public repository was completed on 2026-12-12: no real secret exists in the full Git history (682 commits, 872 blobs; only 3 distinct trivial POC/local-test credential values, each with a single value since introduction) and no critical/high vulnerability exploitable by an external party today was found. Conditional findings (materialize only if the POC leaves localhost): the POC issuer lacks the BFF's environment fail-fast (test login, client seed and development certificates work in any environment) and the AppHost exposes fixed ports with unauthenticated diagnostics, probably beyond loopback. Medium hardening items: no CI/required checks/CODEOWNERS on `master` PRs (0 required approvals), non-master branches apparently unprotected, Dependabot/CodeQL do not cover the POC branch dependencies, no `SECURITY.md` (private vulnerability reporting unverified), POC logout CSRF/implicit consent, BCL destination (SSRF) validation still to govern before dynamic client registration, and .NET packages pinned at 11.0.0 with servicing 11.0.1 available. The audit's "fix now" block is pending the owner's separate authorization; no correction has been applied or is claimed here. POC credentials are public forever and must not be reused outside the POC; HML/PRD must generate fresh credentials.
- Next candidates, each requiring owner approval: the audit "fix now" block, a compiled consumer contract sample (pre-session provisioning hook and one-time account linking), and item-by-item approval/revision of the central Proposed contracts (OIDC token/session, BFF, registration).

## PR #1 conflict resolution and Gate B closure — 2026-12-12 (historical; PR #1 since merged, see A1 above)

- The add/add merge conflict in PR [#1](https://github.com/marcosbrandi/Auth-Gateway/pull/1) (`docs/architecture/credentials-account-administration.md`) was resolved on `foundation/identity-architecture` by merging `master` (`1d0af52d`) into the branch (merge commit `a713edc328c8737030130854a7542da4e8a22df6`, after temporary removal commit `6529cc95`) and restoring this branch's evolved document version in full (130 lines, "# Auth-Gateway Account Registration and Administration"); the older master "Credentials" text was not kept. The merge also brought the MIT `LICENSE` from master. At that time PR #1 remained open and Draft; it was merged later on 2026-12-12 (merge commit `ca0b31d1`, see A1 above). Proposed ADRs/contracts remain unapproved.
- Gate B (real Chromium Blazor/BFF) is closed: CI [#236](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/49025284278) passed all jobs on exact POC head `4a17dbc61191e7a61f7674a1b7751e01a1cb0d1d` on `poc/openiddict-dotnet11` (current POC head `508f8e18042c25a237e81c98ed33fb732b28d288`, docs-only closure record). Earlier snapshots below that say Gate B remains open are superseded by this section.

## Pre-merge review corrections — 2026-12-12 (historical; PR #1 since merged)

- A read-only pre-merge review of PR #1 found no technical blocker (documentation-only diff, coherent Accepted/Proposed statuses, explicit governance, no secrets) and recommended punctual documentary corrections, applied in this update. PR #1 was then open/Draft awaiting the owner's merge decision; the owner authorized the merge on 2026-12-12 and the `foundation/identity-architecture` branch was kept (as with Rockpedia). Gates that remain closed: ADRs 003/005/006 and the Proposed contracts are not accepted; no production schema/migrations, package extraction/publication, deployment or HML/PRD decision is authorized.
- Owner decision registered: registration is open via Auth-Gateway, which authenticates multiple upstream providers; which providers are enabled is a usage decision, not a construction decision. Per-client access rules, the restrictive first-party portal policy, anti-abuse controls and other operational details remain Proposed.
- Volatile cross-repository PR/CI snapshots were pruned from this memory and `docs/project-status.md`: verify live branch heads, PR state and exact-SHA CI in AI-Gateway/Rockpedia/Auth-Gateway before any handoff instead of trusting dated snapshots.

## Account-linking session preservation clarification — 2026-12-12

The BFF public contract now explicitly requires a successful account-linking callback to preserve the original consumer-local session. It must not replace the current ticket or issue a new authenticated cookie for the newly linked central identity. The callback consumes a one-time transaction bound to the original local user/session, performs the consumer-owned link, and returns to the application under the original session. A new login as the linked identity remains a separate user-initiated authentication flow. This remains a Proposed contract requirement, not implemented behavior.

## POC validation follow-up — 2026-12-12 (historical; superseded by Gate B closure on CI #236)

The POC branch's browser-refresh fix is now recorded on its owning branch:
- POC code commit: `f934fe252198211d2f6a0844500e930f8fcc5336`. The dedicated browser BFF keeps the public issuer at `localhost:7001` but uses the no-delay issuer replica for server-to-server discovery/token calls. This isolates the browser proof from the primary issuer's deliberate 50-second refresh-response delay.
- POC branch HEAD after its memory/status update: `83206081c24fdb86a305521855d4d2b4b1638547`.
- CI [#234](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/49002301541) failed before any job steps were created; build and protocol jobs had no steps, Aspire smoke was skipped, and no validation executed. One failed-job rerun produced the same startup failure. The fix was unvalidated at that time; Gate B later closed on CI #236.
- CI #233 was then the last executed browser evidence: OIDC login/session succeeded, then refresh timed out because the browser BFF shared the primary issuer's 50-second injected delay against its 30-second backchannel timeout. The `/bff/logout` HTTP 400 was the expected missing-CSRF test response.
- The architecture branch contract proposal still includes the consumer pre-session provisioning hook and explicit one-time linking transaction. The contract remains Proposed and no package API is frozen.

Next at that time: obtain a workflow run where jobs actually start and validate the browser backchannel change — done, CI #236 green (Gate B closed). Remaining: compiled consumer contract sample and security review.

## Reconciliation snapshot — 2026-12-12 (historical; heads/CI below superseded, verify live)

### Current branch and review state

- `foundation/identity-architecture` was the architecture/contract branch for PR [#1](https://github.com/marcosbrandi/Auth-Gateway/pull/1), then still open and Draft (merged 2026-12-12, `ca0b31d1`; branch retained). Its pre-update HEAD was `edde9c80504be59bd9d319828f33803e74995ce0`; the documentation update in this handoff advances that branch. Proposed contracts and ADRs remain unapproved.
- `poc/openiddict-dotnet11` current HEAD after its memory/status reconciliation is `3bdb8e5ee6598487803b1358ef5211bdea41a5e4`; latest code commit remains `f3c0fc9860ea2f965d189ea1a1a81042eb6797c6`.
- Workflow [#233](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/48303164794) on the POC code SHA failed overall: build and 26 protocol/security tests passed; Aspire smoke failed in the Chromium Blazor/BFF test after OIDC login, while waiting for the refresh-completed UI state. The logs include a 400 response from `/bff/logout`, but do not establish that as the cause of the refresh timeout. Gate B has since closed on CI #236.
- AI-Gateway PR [#30](https://github.com/marcosbrandi/AI-Gateway/pull/30) is open/Draft at `05171ae53d779410ccdfa050faf047d731ba1e6c`, stacked on PR #29 head `30fc3b43f8bdc36dbcf87cdd9c6e02a7b6ece84a`. Its consumer plan requires pre-session local identity provisioning and explicit one-time account linking. AI-Gateway PR #31 is open, non-Draft, and carries the governance/memory reconciliation; it is not merged into main.
- The public BFF proposal now records both required consumer lifecycle capabilities: a validated-identity hook before ticket/session issuance and a protected, one-time linking challenge/callback flow bound to the existing local user/session. The exact API signatures remain open; no package implementation or API freeze is implied.

### Next gates

1. ~~Diagnose and fix the POC Chromium refresh test failure~~ — done: invalid cookie-byte assertion corrected (`4a17dbc6`), CI #236 green, Gate B closed.
2. Review the revised BFF public contract against AI-Gateway PR #30's integration plan and a second generic consumer scenario.
3. Design a compiled sample for the pre-session hook and linking transaction before selecting public interface/method names.
4. Keep all proposals unapproved until review; no package extraction/publication, production migration or deployment is implied.

## Live cross-branch snapshot — 2026-12-06

Reconciled against live GitHub refs before this memory update. The branch heads below are pre-update snapshots; re-fetch refs before the next handoff.

| Branch | Head before this memory sync | Scope / status |
|---|---|---|
| `master` | `9c024a3079b063d61faa6a465aa2703a6407c33d` | Default legacy baseline; no root memory or AGENTS yet. |
| `foundation/identity-architecture` | `d64c3d0525a5d95e89d655f1d2da98c59784baee` | Architecture/docs branch; PR [#1](https://github.com/marcosbrandi/Auth-Gateway/pull/1) was then Draft/open against master (merged 2026-12-12). Contracts and ADRs remain proposals. |
| `poc/openiddict-dotnet11` | `4bfd79dd0f632cda392952d94f04392c10c83c29` | Active .NET 11 POC; CI #202 validates two issuer/two BFF processes, bidirectional refresh-token rotation, BFF-replica initiated login, issuer BCL failover and BFF failover. |
| `poc/openiddict-dotnet10` | `fa1a2ddefe979c9453bdb2b7ee101b95bbb4647a` | Historical reference; not active target. |

### Latest verified POC evidence

Workflow [#204](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47681246550) passed all jobs on exact commit `fd5ba08f6afb13059ff3cbd0206d175878c53153`: .NET 11 build, all 26 PostgreSQL-backed protocol/security tests and Aspire Docker smoke. #204 validates the complete BFF-initiated login through the issuer replica: the BFF replica directs the browser to `localhost:7005`, the replica serves the sign-in form and receives the credential POST, the replica authorization endpoint issues the code, and the BFF replica redeems it through its issuer-replica backchannel. The primary BFF reads the shared session. The smoke runs two issuer API processes and two BFF containers with shared PostgreSQL-backed stores and Development-only signing/encryption PFX and Data Protection arrangements.

#202 validated a direct authenticated authorization request to the issuer replica and bidirectional refresh-token rotation. #204 extends this to the complete BFF-driven browser redirect/login through the issuer replica. The smoke also validates networked OIDC login and Back-Channel Logout revocation across BFF containers. The primary BFF reads the replica-created session. Both issuer instances redeem and rotate refresh tokens issued by the other. The smoke kills the primary issuer after BFF acceptance of a Logout Token but before outbox acknowledgement persistence; after lease expiry, the replica retries the same token and marks the shared outbox Delivered. It also kills the primary BFF during ambiguous refresh; the surviving replica waits for lease expiry, avoids replaying the consumed token, invalidates the shared session and requires reauthentication. The restarted primary observes that invalidation.

Earlier validations: #175 networked issuer-to-BFF delivery; #179/#183 multi-BFF continuity/revocation; #188/#200 BFF process-kill recovery; #189 deterministic ambiguous-ack retry; #192 concurrent outbox single-claim; #199 first cross-instance issuer token direction; #202 bidirectional refresh and BFF-replica failover. #203 failed only because its smoke helper compared the expected authorization URL incorrectly and posted credentials to the primary; #204 corrected both test-harness issues and passed.

Boundary: the full BFF challenge/redirect/login chain through the issuer replica is validated with an HTTP-based browser-flow smoke, and real-browser Blazor integration/cookie behavior in an actual browser were later validated (Gate B closed, CI #236). Same-origin production hosting remains untested. The process-kill scenarios prove the specific BCL acknowledgement and BFF ambiguous-refresh windows, not every crash point or arbitrary active-request failover. PFX and PostgreSQL Data Protection setup is Development-only. Issuer authorization on a replica, broader grant-family isolation, remaining crash boundaries, signing-key rollover, callback governance/SSRF, production key protection, retention/operations and full security review remain open. These are POC validations, not production-readiness evidence.

RockPedia memory was consulted earlier; this POC work does not change a shared consumer contract. Reconcile cross-repository snapshots before the next RockPedia integration task.

### Cross-branch synchronization rule

This file is the repository-level memory, not a branch-local diary. Every active development branch must carry and update it when work changes project state. The branch owning a change updates its copy; other active branch copies are reconciled when their scope or handoff depends on that change. The default branch receives the reconciled global snapshot through the normal reviewable consolidation path, never by silently redirecting a write to `master`. See root `AGENTS.md` for mandatory preflight and closeout steps.

## Governing rule — memory follows the work, not the default branch

This file is the repository's persistent working memory. It must be maintained from **every branch that is actively being developed**, not only from `master` or a future consolidated branch.

1. Every substantive implementation, architecture, test, CI, security or documentation change must update this file on the **same development branch**. Include the update in the same commit where practical, or in an immediate follow-up commit before handing work off.
2. The update must record what changed, the exact branch, relevant commit(s), verified test/CI evidence, known failures, limitations, decisions and next gates. Distinguish implemented, tested, proposed, accepted and production-ready; these are not interchangeable.
3. If multiple branches are active, each branch must carry a current copy of this memory. Record branch-specific work explicitly; do not overwrite another branch's still-relevant work.
4. When cherry-picking, merging or consolidating branches, reconcile the memory from **all participating branches**. Preserve the newest verified evidence and unresolved work; resolve conflicts deliberately rather than choosing one file wholesale.
5. Do not make a memory-only commit to `master` merely to make the memory visible there. Update the branch where the work is happening. The consolidated/default branch receives the reconciled memory when that branch is legitimately updated.
6. Before reporting status or ending a work session, inspect the current branch head and latest relevant CI run. Record exact outcomes and commit SHAs. Never report a running, skipped, cancelled or failed job as passed.
7. Keep this file concise enough to serve as a handoff. Put detailed contracts, rationale and implementation evidence in their specialized documents and link them here.
8. Never store secrets, credentials, private keys, tokens or personal data in this file.

The root `README.md` points to this rule. `docs/project-status.md` is the high-level project status; this file is the durable cross-branch working memory.

## Project identity and boundaries

- Auth-Gateway is the central OIDC identity authority for RockPedia and other consuming applications.
- Auth-Gateway owns central identity and authentication. Each consumer owns its local profile, roles, permissions, BFF, session database, cookies, ticket store and local authorization.
- Consumer BFFs must not share runtime session state or database ownership with the issuer or other consumers.
- Stable external identity is the pair `(iss, sub)`; never automatically link accounts by matching email.
- Keep architecture decisions explicitly classified as Accepted, Proposed, Open, Deferred or Implemented. A working POC does not accept an ADR or finalize a public API.
- HML/PRD hosting and deployment decisions remain deferred to the joint architecture across AI-Gateway, Auth-Gateway and RockPedia.

## Development baseline

- Target runtime: .NET 11 / C# 15.
- Local DEV: Docker is mandatory for application/infrastructure workloads; Aspire is mandatory for orchestration.
- PostgreSQL is the initial relational persistence target.
- Prefer free/open-source dependencies and avoid paid subscriptions unless explicitly approved.
- Keep startup files small, use focused extension classes, vertical slices and lightweight CQRS; avoid unnecessary generic abstractions and custom JavaScript.
- Do not modify AI-Gateway as part of Auth-Gateway work.
- Do not merge, deploy, publish packages, create production migrations, delete branches or accept Proposed ADRs without explicit authorization.

## Branch map and ownership

| Branch | Purpose | Current state |
|---|---|---|
| `master` | Canonical architecture/documentation foundation (PR #1 merged 2026-12-12, `ca0b31d1`) | Default branch; documentation only, no product code; changes land via PR |
| `foundation/identity-architecture` | Architecture, public contracts, ADRs, project status and evidence | Merged into `master` via PR #1 on 2026-12-12 and retained as history; ADRs remain Proposed unless explicitly accepted |
| `docs/add-mit-license` | MIT license | Already merged via PR #2; retained |
| `poc/openiddict-dotnet11` | Executable OpenIddict/.NET 11 spike, BFF and protocol/security tests | Active isolated POC; CI validates the POC, not production readiness |
| `poc/openiddict-dotnet10` | Historical .NET 10 POC | Preserved reference; do not replace or delete without authorization |

The architecture foundation now lives on `master`; the executable POC branch remains intentionally separate. Do not describe the POC as merged product code.

## Current verified implementation — isolated .NET 11 POC

The `poc/openiddict-dotnet11` branch contains an executable issuer/BFF spike using .NET 11, OpenIddict 7.10.1, PostgreSQL, Aspire and Docker.

Implemented in the POC:

- OIDC Authorization Code + PKCE issuer and independent server-side BFF.
- Consumer-owned BFF session/ticket persistence and protected server-side ticket storage.
- Durable refresh coordination using database leases/fencing and ambiguity handling.
- RP-Initiated Logout with local-first BFF revocation and validated post-logout redirect.
- OP session identifiers (`sid`) and OP session/client associations.
- OIDC discovery metadata for `backchannel_logout_supported` and `backchannel_logout_session_supported`.
- Signed Back-Channel Logout Tokens with required event, issuer, single-client audience, `iat`, `exp`, `jti`, `sub`, `sid`, `typ=logout+jwt` and RS256.
- Durable issuer outbox with leases/fencing, bounded retry, token/JTI stability across retries and expiry handling.
- BFF Back-Channel Logout receiver with issuer/audience/signature/algorithm/type/time/event/nonce validation, replay protection, client/session isolation and idempotent revocation.
- HTTP delivery does not automatically follow redirects. Unknown signing key is treated as potentially transient: the BFF requests discovery refresh and returns 503 so the issuer can retry.

### CI evidence

| Workflow | Commit | Result | Meaning |
|---|---|---|---|
| [#167](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47648556427) | `9d898a7d248db6136f0fd2e7afb8fcf6a31e9c6b` | Passed all jobs | Baseline BCL implementation and tests |
| [#168](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47648960672) | `51437453ddcb3991a34d1c3d2f6101f864778d7b` | Passed all jobs | RS256 alignment, no-redirect delivery and retryable unknown-key handling |
| [#169](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47649388024) | `9df8a79bdcc3dbef22790981d8840676e9b4858b` | Failed protocol test | Test assertion counted unrelated replay rows in a shared test database |
| [#170](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47649548747) | `7d3136274e8b4dba9fc23efd554a8816c247c3e4` | Passed all jobs | Corrected assertion; BCL protocol tests and Aspire smoke passed |
| [#175](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47651259951) | `73f2ed60ed5ffe6b347ad0adc23cf6c7493d04ab` | Passed all jobs | Networked issuer-to-BFF BCL delivery |
| [#179](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47652267159) | `877e75f3ed9f79c3f07d788e3d6e3d0f3ab91372` | Passed all jobs | Two-BFF-container session continuity and revocation |
| [#182](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47652939231) | `3d4aab053a5dc5a2d215947dec5e33bae9360614` | Passed all jobs | Full workflow rerun on documentation revision |
| [#183](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47653469520) | `3347932c0f9ccc20a4db003d22fc644da5dcd15e` | Passed all jobs | Revalidated multi-BFF session/logout smoke |
| [#185](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47654317222) | `ef83dc39324d25f1d77f387c658d552a4ebfc5b0` | Failed | Initial smoke harness assumed a fixed Docker published port |
| [#186](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47654941325) | `fcf60440753756c8e33d32144e7fe5da269d60ae` | Failed | Container selection/parser issue in smoke harness |
| [#187](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47659303628) | `afadfebea70f7608460eb0abcafdecbc0148c450` | Failed | Transient Docker port-proxy reset during restart health polling |
| [#188](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47661738499) | `1f69aa4522d607a77e6a461d2145371b3e743dfc` | Passed all jobs | BFF container kill/restart during ambiguous refresh response |
| [#189](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47662455456) | `1d302509c5e69659e1092ddd7f514bb27d3dec29` | Passed all jobs | 25 protocol/security tests and deterministic BCL outbox ambiguous-ack retry |
| [#190](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47665441570) | `e86f9c1ae6de3b795b7ba282453f5b4d53664832` | Cancelled | Superseded by test-harness constructor update |
| [#191](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47665517265) | `8136f495028910b860d0d4860de643e1e58fc1c0` | Passed all jobs | 25 protocol/security tests; issuer kill after BCL consumer acceptance and same-token retry; BFF kill during ambiguous refresh |
| [#200](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47670502009) | `bf072f830fa40aa1fcc6aa4322d6d18475f356cc` | Passed all jobs | 26 protocol/security tests; primary BFF killed during ambiguous refresh; surviving replica invalidates shared session after lease expiry without replay; restarted primary observes invalidation; cross-instance OIDC and issuer BCL failover rerun |
| [#201](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47677350606) | `326b1213c2a8891d120617ca35b06501e5b535b7` | Passed all jobs | 26 protocol/security tests; interactive OIDC login initiated through BFF replica, token exchange sent to issuer replica, primary BFF reads shared session; multi-BFF BCL revocation, issuer failover and BFF refresh failover passed |
| [#202](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47679101680) | `db9d666edae6a0c8700bc519cdd0449fbc6bd623` | Passed all jobs | 26 protocol/security tests; both issuers redeem and rotate refresh tokens issued by the other; BFF replica login/session continuity, issuer BCL failover and BFF refresh failover passed |
| [#203](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47680753510) | `4f8e30da0e2ef0f330d61138d9f1b0b4b624486f` | Failed smoke | Expected authorization URL assertion compared the base authority with the full endpoint path; helper also posted credentials to the primary; corrected in #204 |
| [#204](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47681246550) | `fd5ba08f6afb13059ff3cbd0206d175878c53153` | Passed all jobs | 26 protocol/security tests; complete BFF-initiated login through issuer replica, bidirectional refresh rotation, issuer BCL failover and BFF replica failover during ambiguous refresh |

Workflow #204 was a verified successful full run on exact commit `fd5ba08f6afb13059ff3cbd0206d175878c53153`; the latest verified full run is #236 on POC head `4a17dbc6` (Gate B closed, real Chromium Blazor/BFF). It passed .NET 11 build, all 26 PostgreSQL-backed protocol/security tests and Aspire smoke. Two issuer API processes share the issuer database, AppHost-generated signing/encryption PFX files and a PostgreSQL-backed Data Protection key ring with the same application name; both decrypt the same issuer session cookie. The smoke validates cross-instance OIDC interoperability in both directions and the complete BFF-initiated browser redirect/login through the issuer replica: the BFF replica directs the browser to the replica, the replica serves the sign-in form and credential POST, issues the authorization code, and the BFF replica redeems it through its issuer-replica backchannel. The primary BFF reads the shared session. The primary issuer is killed after BCL consumer acceptance but before acknowledgement persistence; the replica retries the same token and marks the shared outbox Delivered. The primary BFF is killed during ambiguous refresh; after lease expiry, the surviving replica refuses to replay the consumed token, invalidates the shared session, and the restarted primary observes the invalidation. Both BFFs observe Back-Channel Logout revocation. Workflow #203 failed only in the test helper's URL comparison and credential-post target; #204 corrected both and passed. Remaining crash boundaries remain open (real-browser Blazor integration validated, Gate B closed on CI #236).
### Explicit production gates still open

- Process-crash/failover: #200 proves primary BFF termination during ambiguous refresh, lease expiry, recovery by the surviving replica, shared session invalidation and visibility after primary restart. #196/#199/#200 prove issuer primary killover to a second API process after BCL consumer acceptance. Other delivery/commit boundaries and BFF process-kill recovery during arbitrary active requests remain untested.
- CI #204 proves the complete BFF-initiated login redirect and authorization flow through the issuer replica, while #202/#204 prove refresh-token redemption/rotation in both issuer directions. Arbitrary active-request failover remains open (real-browser Blazor integration validated, Gate B closed on CI #236). BFF refresh failover and issuer BCL dispatcher failover across two processes are proven in #196/#199/#200/#201/#202. Two BFF instances sharing their own durable session database and Data Protection key ring are validated by #179/#196/#200.
- Broader issuer grant-family isolation. (Real-browser integration validated: Gate B closed on CI #236.)
- Signing-key rollover with overlapping JWKS keys, refresh timing and token expiry.
- Governed client registration for `backchannel_logout_uri`, including HTTPS, redirect, DNS/IP and SSRF/private-network protections.
- Production schema/migration ownership, outbox/replay retention, dead-letter operations, metrics, alerts and replay procedures.
- Production signing-key and Data Protection key storage, rotation, encryption at rest, backup and restore. POC PFX files are unencrypted Development credentials; issuer Data Protection keys are persisted in PostgreSQL without production key encryption.
- Rate limiting/resource controls and full OIDC BCL conformance/security review.

No package extraction, production migration, deployment or production-readiness claim is authorized by these POC results.

## Architecture foundation status (on `master` since PR #1 merge)

`master` (via the retained `foundation/identity-architecture` branch) contains proposed BFF public API, durable session/ticket store, refresh coordination, OIDC lifecycle, RP/BCL logout and Blazor WASM integration contracts, plus ADRs and project status.

- BFF packages remain proposed, not extracted/published.
- The BFF public API contract is a design proposal, not a finalized public API.
- Durable session/refresh ADR remains Proposed.
- Production schema/migrations are not created.
- BCL POC evidence is documented in `docs/architecture/bff-backchannel-logout-poc-evidence.md`.
- Keep production gates visible; do not convert POC completion into production acceptance.

## Working protocol for future sessions

At the start of work:
1. Identify the repository and exact active branch; never assume `master`.
2. Fetch the latest branch head and read this file plus the relevant project/architecture status.
3. Check the latest CI runs for the branch before making claims.
4. Preserve branch separation and existing user constraints.

During work:
1. Make every GitHub write explicitly target the intended branch and use an expected-head/fast-forward update.
2. Do not use force-push or silently write to the default branch.
3. Keep tests and docs aligned with the implementation; capture failures honestly.
4. Update this memory on the branch being changed.

At handoff:
1. Re-fetch the branch head after all commits.
2. Verify the relevant CI outcome for that exact commit.
3. Update `PROJECT_MEMORY.md` and `docs/project-status.md` where appropriate.
4. State what passed, what failed or remains unverified, and what is still prohibited/pending.


## RockPedia consumer decision — BFF selected from project start (2026-12-06)

RockPedia's owner has explicitly selected a RockPedia-owned confidential BFF as the required browser integration from the beginning of that application. This is a consumer-side architecture decision, not a change to Auth-Gateway's generic public package/API contract.

- RockPedia Blazor WebAssembly is not to be registered as a public OIDC client and must not receive OAuth tokens.
- RockPedia owns its BFF, local browser session, session persistence, cookies, local user profile, roles, permissions and business authorization. Auth-Gateway remains the central identity/OIDC authority and owns central Accounts, issuer sessions, grants, refresh and central revocation.
- The consumer maps validated `(iss, sub)` to its local user; email is not an identity key.
- RockPedia will expose Sign in/Register entry actions through the BFF and Auth-Gateway hosted login. Registration is open via Auth-Gateway upstream providers (owner decision 2026-12-12; enabled providers are a usage decision), without invitation/approval for consumers.
- The existing `AuthGateway.Bff` package/public API contract remains Proposed and is not frozen or published. Consumer client registration, exact token/session settings and production security gates remain open. (Real-browser Blazor integration and cookie/CSRF behavior were validated in the isolated POC, Gate B closed on CI #236.)

This decision does not accept Auth-Gateway ADRs, change its generic contracts, authorize package extraction/publication or change the isolated POC's status. The consumer selection is recorded in RockPedia's `docs/architecture/auth-gateway-integration-contract.md`; no Auth-Gateway implementation change is implied.

## PR #26 review and resolution status — 2026-12-14

- PR #26: https://github.com/marcosbrandi/Auth-Gateway/pull/26. PR #26 remains open and unmerged. CI #86 passed on the documentation/memory sync head `3df72755e35d74ab3e33ae816bc93549f93137cd`; this memory reconciliation is a subsequent documentation-only change. Inspect live PR metadata for the latest head and checks before any action.
- The original eleven findings (nine high, two medium) were recorded in PR comment [#7699357186](https://github.com/marcosbrandi/Auth-Gateway/pull/26#issuecomment-7699357186). All eleven have code changes and regression coverage on `feat/bff-slice5`: fail-closed ambiguous refresh; refreshed ID Token validation; monotonic idle sliding; lease-expiry/live-session commit predicates; strict BCL typ/iat/event/sid validation; issuer/client/sid/subject scoping; atomic replay+revocation; unknown-key refresh/503; bounded link expiry; required hook startup validation.
- Additional hardening: EF timestamp value converters store UTC ticks for portable relational conditional updates; obsolete unscoped BFF logout store methods were removed and `ProcessBackchannelLogoutAsync` requires a non-null sid.
- Tests added/updated: cancellation after refresh dispatch; malformed 200 refresh response; invalid refreshed ID Token; retain prior ID Token when omitted; idle sliding and absolute ceiling; expired lease commit in both stores; EF atomic client-scoped logout; malformed/missing-iat/subject-only logout token rejection; duplicate delivery idempotency; JWKS key-refresh retry; expired/overlong link rejection; missing hook startup rejection.
- CI #86 ([run 49304044640](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/49304044640)) passed on PR #26 head `3df72755e35d74ab3e33ae816bc93549f93137cd`: Release build succeeded, 19/19 BFF tests passed, 50/50 issuer tests passed, and issuer Docker image build passed. This memory-only reconciliation follows that validation; inspect live PR checks for the newest SHA.
- GitHub does not allow this account to submit a formal `REQUEST_CHANGES` review on its own PR (API 422); the findings were recorded as a PR conversation comment. PR #26 remains open/unmerged. Merge and package publication still require separate explicit owner authorization.

## Persistent-memory maintenance rule

Update this file on the same branch/changeset whenever project decisions, contracts, implementation, migrations, tests/CI, PR state, security findings or operational constraints change. On cross-repository contract changes, consult and update both Auth-Gateway and RockPedia memories. Always verify live branch/PR SHAs and exact-head CI; this memory is a handoff, not a substitute for live state. Do not merge without explicit owner authorization.
## Documentation-memory PR #27

PR #27 (`docs/update-project-memory-2026-12-14` -> `master`) remains open and unmerged. It carries the persistent-memory maintenance rule and the prior handoff snapshot. PR #26 also updates `PROJECT_MEMORY.md`; if either PR is merged first, reconcile/rebase the other PR to avoid conflicting or duplicative memory edits. Inspect live PR metadata for its exact head and checks. No merge is authorized.

## Cross-repository RockPedia contract sync — 2026-12-14

RockPedia's [PR #32](https://github.com/marcosbrandi/Rockpedia/pull/32) records the compatibility constraints of the current Auth-Gateway BFF package candidate: mandatory sid for the confidential RockPedia client, optional-subject consistency, strict Logout Token validation/atomic replay, required consumer hooks and a maximum ten-minute link transaction expiry. It updates only RockPedia integration documentation and repository memory; it does not authorize or start RockPedia BFF implementation. PR #32 remains open/unmerged. Its exact-head CI #436 ([run 49304790419](https://github.com/marcosbrandi/Rockpedia/actions/runs/49304790419)) passed: all 32 API tests, API/Web/Aspire builds and API/Web Docker builds succeeded. Auth-Gateway PR #26 remains the package source and must be merged/released separately before RockPedia adopts it.

## Final cross-repository validation snapshot — 2026-12-14

- Auth-Gateway PR #26 branch snapshot `1880c9b0afaa168f5e9958890e86167f1ae301cf` passed CI #90 ([run 49305247409](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/49305247409)): Release build, 19 BFF tests, 50 issuer tests and issuer Docker image build. The current BFF implementation findings are addressed; PR #26 remains open/unmerged.
- Auth-Gateway persistent-memory PR #27 branch snapshot `d04de7a1bd02389d01f760faac64703fdbc51793` passed CI #91 ([run 49305273846](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/49305273846)). PR #27 remains open/unmerged; reconcile it with PR #26 before merging either because both carry memory changes.
- RockPedia documentation PR #32 branch snapshot `e225c22adafa92dfd160ca7e93f431e9a91bbe35` passed CI #436 ([run 49304790419](https://github.com/marcosbrandi/Rockpedia/actions/runs/49304790419)): 32 API tests, API/Web/Aspire builds and API/Web Docker builds. PR #32 remains open/unmerged and does not authorize RockPedia BFF implementation.
- No PR was merged, no package was published, and no deployment was performed. Recheck live PR heads/checks before future actions; the following memory-only reconciliation does not change product code.

## PR #26 follow-up corrections — 2026-12-14

The earlier review summary in this file stating that the entire refresh/ID-token/logout/key-protection review was resolved was inaccurate for the live PR head `3a5af90e6f3e1cf4571b471f460558814d5959be`. Re-inspection of that exact source found additional defects; this section supersedes any earlier blanket statement that these areas were fully resolved.

- Refresh race: `BffTokenService` previously used the refresh token captured by `AuthenticateAsync` before acquiring the distributed lease. It now resolves discovery before the lease, acquires the lease, reloads the durable session/ticket, verifies client/issuer/subject binding, and uses the currently persisted refresh token. If another request already committed a usable access token, it releases the lease and returns that token rather than performing a second refresh. Discovery is outside the 30-second lease; the token HTTP request timeout is 10 seconds.
- Refreshed ID Token: after signature/issuer/audience/lifetime validation, the refreshed token's `sub` must equal the session-bound subject. For multiple audiences `azp` is mandatory and must equal the client ID; if `azp` is present for a single audience it must also match. Regression tests cover subject mismatch, missing `azp` with multiple audiences, wrong `azp`, and the valid multi-audience case.
- RP-Initiated Logout: `POST /bff/logout` now validates antiforgery, captures the validated ID Token hint, removes the local durable session first, then invokes the OIDC sign-out handler and configured `SignedOutCallbackPath`. The issuer confirmation flow terminates the current OP session/client grant and refresh-token family. `POST /bff/logout/local` is the explicit local-only operation. If the OP is unavailable or the user does not complete its confirmation, only local revocation is guaranteed; central revocation is not claimed.
- Data Protection: outside Development, options now require both a persistent key-ring path and a certificate with a private key. The BFF calls `ProtectKeysWithCertificate`; the compiled sample loads a PFX using consumer-supplied configuration values that must be provided through secret/certificate management. Certificate rotation, multi-certificate decryption, backup and restore remain operational gates.
- Tests added on the branch: `RefreshReloadsPersistedRotatedTokenAfterAcquiringLease`, `RefreshedIdTokenMustPreserveSubjectAndAuthorizedParty`, and `ProductionWithoutKeyEncryptionCertificateFailsClosed`; the existing full logout test now asserts local cookie/session removal before the RP redirect. Test count is 22, subject to exact-head CI.
- Related implementation/docs commits in this follow-up include `f57b81f`/`409c7c7` (refresh reload and issuer binding), `60b1e7d`/`c92d1dc`/`3b6867a`/`c05fb86` (regression tests), `379ccaf`/`3e319c2` (RP logout), `00f4d3b`/`a716bba`/`11e3146`/`e336109` (Data Protection certificate), `b2499aa` (logout contract), and `419b7df` (project status). The latest code/test head before this memory update is `419b7dfd83d8ea297838d8c6f9a9bdab6b9d7c40`; verify the live PR head and exact-SHA CI after this commit.
- PR #26 remains open and unmerged. No package was published and no RockPedia integration was started. The branch remains a candidate pending exact-head CI, independent review and separate merge authorization.

- CI follow-up: workflow #110 (`49451467012`) ran on PR merge ref `922715d76155f4b85ddc8b59189feb91e940d534` for PR head `b6be39b66f52cb8f617b32ec4dcc03b2d7b606b3`. Markdown-link validation passed, but the .NET build failed because `JsonWebToken.GetClaim("azp")` returns a `Claim`, not a string. Corrected the helper to read `.Value` in commit `c161aa21b3f994c2564c242a337df0217773b310`. Re-run CI on the new exact head; do not treat #110 as passed.

- CI follow-up: workflow #113 (`49451654044`) on PR merge ref for head `a7a061901063fefbbcb983894189592b1d86f462` compiled the BFF production projects and sample, but the test project failed to compile because the JSON string in the new unsigned-JWT helper was over-escaped. Corrected the test string in commit `d7848540413427689d32c1385fe6bbac76985b8e`. Markdown link validation passed in #113; all .NET tests and Docker validation remain pending a new exact-head run.

- CI follow-up: workflow #116 (`49451808274`) on PR head `e16f3882c622a053bb458e21b97b22810330cd9b` compiled successfully and ran 22 BFF tests plus 50 issuer tests; 20 BFF tests and all 50 issuer tests passed, while two new regression tests failed. `JsonWebToken.GetClaim("azp")` throws when the optional claim is absent, so the implementation now safely searches `token.Claims` in commit `8694ece040a8d77294863839a2b5083624e87942`. The refresh-race test's helper enumerated a concrete in-memory store and did not unwrap its decorator; the test helper now unwraps it in commit `339690e5fda8f10144d98893037267d24f0eb467`. Re-run exact-head CI; #116 is not a pass.


## PR #26 follow-up validation — 2026-12-15

- Live PR #26 remains open and unmerged on `feat/bff-slice5`. The validated branch head is `f12b1734bcbb699861bc2ee1d4b31f691f1f949a`.
- GitHub Actions workflow #119 (run `49452048950`) completed successfully for that exact PR head. Job `validate` succeeded: Markdown-link validation, Release build, **22/22 BFF tests**, **50/50 issuer tests**, and issuer Docker image build all passed. This supersedes the pending/failing CI notes for earlier intermediate heads (#110, #113 and #116); those historical failures remain recorded above.
- The follow-up implementation at this head includes the stale-ticket refresh reload after lease acquisition, refreshed ID Token `sub`/multi-audience `azp` binding, local-first RP-Initiated Logout plus explicit `/bff/logout/local`, and mandatory production Data Protection key-ring encryption certificate. The regression tests and sample are included in the successful #119 run.
- Logout semantics: the BFF removes its durable local session before redirecting to the OP. If the user completes the issuer confirmation, the issuer's app-only logout path revokes the refresh-token family for the matching client and OP session. If the OP is unavailable or confirmation is not completed, only local revocation is guaranteed. Do not describe this as unconditional central revocation.
- CI is not evidence of production readiness. Still open: remaining crash-boundary and real issuer refresh single-flight validation for the BFF store; certificate rollover/multiple decryption certificates and key-ring backup/restore; operational retention/cleanup and monitoring; issuer-side durable Back-Channel Logout delivery remains a later slice. The compiled sample and BFF EF tests now use PostgreSQL/Npgsql; the reusable EF adapter remains provider-agnostic.
- PR #27 (`docs/update-project-memory-2026-12-14`) remains open/unmerged and documentation-only. Its `PROJECT_MEMORY.md` has been synchronized byte-for-byte with this branch; the current branch/head and exact-head CI must always be read live because the two documentation snapshots are intentionally kept aligned. Both PRs remain separate and unmerged; do not merge either without separate authorization.
- No package was published, no deployment occurred, and RockPedia has not adopted the BFF package. The RockPedia consumer boundary remains unchanged.


### Documentation synchronization head after PR #26 follow-up — 2026-12-15

- After the implementation validation on `f12b1734bcbb699861bc2ee1d4b31f691f1f949a`, the branch received documentation-only commits: `4a5d1816c551887fa068730b9b784c3b07e09781` (this memory) and `3c9a5127491b4553914dd956c47b648a26f10458` (`docs/project-status.md`). The latter was the branch head at the start of this entry.
- CI #119 passed on the implementation SHA as detailed above. CI #121 (run `49526939634`) was triggered for documentation head `3c9a5127491b4553914dd956c47b648a26f10458` and was still in progress at this snapshot; do not describe it as passed. The memory commit containing this note will itself advance the branch and may trigger another PR validation run.
- Live PR #26 was rechecked: open, unmerged, targeting `master`; live mergeability reported true. PR description now distinguishes the implementation SHA with green CI from the subsequent documentation-only head awaiting CI.
- PR #27 remains open on `docs/update-project-memory-2026-12-14` at `b7017b4b27a4923d7c09b3a2d7b713ce02e706cc`; its memory snapshot predates this follow-up. Reconcile before merging either PR. No PR merge, package publication, deployment or RockPedia adoption occurred.


## PR #27 and PR #26 integrated — 2026-12-15

This section is the authoritative post-merge status and supersedes earlier statements in this file that PR #26 or PR #27 remained open/unmerged or still required merge authorization.

- PR #27 (documentation-memory reconciliation) was squash-merged first into `master`: merge commit `1c6e076ea7cc4e8721e355ac61cc9fd6bdf7471a`.
- PR #26 (BFF slice 5 implementation) was squash-merged second into `master`: merge commit `2df7218bb936cfa8009cbe4b6d9340c1a11bb902`. The `master` branch now points to this commit.
- Exact-head validation before merge: PR #26 head `31bc2b19cfd744e3ae6b332103e59e2e82b0ed93`, workflow #126 (run `49544968486`) succeeded, including Release build, 22/22 BFF tests, 50/50 issuer tests, Markdown-link validation and issuer Docker image build. PR #27 head `a5f2476c9db9affdee0dd5ffefc69b87819460fe`, workflow #127 (run `49544984672`) succeeded.
- A new push validation for the resulting `master` merge commit was created as workflow #129 (run `49577735868`) and was queued at the time of this update. Do not treat that post-merge run as passed until its exact result is checked.
- Both PRs are closed and merged. Their branches were not deleted. No package was published, no deployment occurred, and RockPedia has not adopted the BFF package.
- Remaining operational gates before production use: PostgreSQL validation with two independent application instances, concurrency and crash-boundary testing; Data Protection certificate rollover including multi-certificate decryption; key-ring backup/restore; retention/cleanup and monitoring. Issuer-side durable Back-Channel Logout delivery remains a later slice.
- RockPedia's existing consumer boundary remains unchanged. Do not begin RockPedia package adoption or publish a NuGet package without a separate explicit decision. The merged BFF implementation is available in Auth-Gateway `master`, but merge alone is not production-readiness evidence.



## Post-merge validation and documentation reconciliation — 2026-12-15

- Post-merge workflow #129 (run `49577735868`) completed successfully on `master` SHA `2df7218bb936cfa8009cbe4b6d9340c1a11bb902`: Markdown-link validation, .NET Release build/tests (22/22 BFF and 50/50 issuer) and issuer Docker image build all passed.
- Documentation PR #28 (`docs/post-merge-bff-status-2026-12-15` -> `master`) passed workflow #130 (run `49577893657`) on its original head `41c24ffcb74c3331b85332dbbb4563abc5f41e71`. PR #28 remains open and unmerged; no merge authorization has been given.
- PR #28 now also reconciles `README.md` and `docs/project-status.md`: the issuer and BFF implementation are integrated in `master`; the BFF package remains unpublished and its public API contract is not frozen; the Blazor component and `AuthGateway.Templates` remain planned. The docs explicitly preserve the distinction between merged code, package publication and production readiness.
- The resulting PR #28 head has advanced after workflow #130; check the new exact-head CI before treating the documentation PR as eligible for merge.
- No NuGet publication, deployment or RockPedia adoption occurred. Remaining production gates are PostgreSQL with two independent BFF instances, concurrency/crash-boundary testing, Data Protection certificate rollover and multi-certificate decryption, key-ring backup/restore, retention/cleanup and monitoring. Issuer-side durable Back-Channel Logout delivery remains a later slice.

## PostgreSQL BFF validation and provider alignment — 2026-12-15

- Work is on `test/bff-postgresql-integration-2026-12-15`, tracked by PR #32. PR #32 remains open and unmerged; no merge authorization was given.
- Added `tests/AuthGateway.Bff.PostgreSql.Tests` and a test-only `tests/AuthGateway.Bff.PostgreSql.Worker`. The PostgreSQL suite uses PostgreSQL 17/Npgsql 11 and the real BFF EF session store.
- The integration tests validate independent service providers, cross-process visibility, competing refresh lease acquisition, refresh commit, process termination/restart durability, Back-Channel Logout revocation visibility, and rejection of renewal after revocation.
- Removed SQLite from `samples/AuthGateway.Bff.Sample` and `tests/AuthGateway.Bff.Tests`. The sample and BFF EF tests now use Npgsql/PostgreSQL. Npgsql dependencies are confined to sample/test projects; `AuthGateway.Bff.EntityFrameworkCore` remains provider-agnostic.
- The sample provides `docker-compose.yml` for PostgreSQL 17 and a Development-only connection string. `EnsureCreatedAsync` remains Development-only; production consumers own schema provisioning/migrations and database configuration.
- CI #185, run `49599294324`, passed on exact head `d35ef3b1645709fc797b06cd9fad82f53d91be63`: locked restore, Release build, PostgreSQL integration tests 4/4 (including cross-process Data Protection certificate rollover and end-to-end refresh single-flight through two BFF processes and a fake OIDC issuer), BFF tests 22/22, issuer tests 50/50, and issuer Docker image build. This is the exact-head evidence for the refresh-flow test.
- CI #161 (`49593897322`) first confirmed locked restore and the PostgreSQL tests after lock files were committed; CI #162 (`49594408211`) revalidated the docs/memory synchronization; CI #172 (`49596515464`) validates Data Protection rollover; CI #185 (`49599294324`) validates cross-process BFF refresh single-flight.
- No public API, production migration, NuGet publication, deployment or RockPedia integration was included.
- Added `AuthGatewayBffOptions.DataProtectionKeyDecryptionCertificates`: the current encryption certificate is automatically included in the unprotect set, while prior private certificates remain available for key-ring rollover. The sample accepts previous certificate paths/passwords. The process-level test creates a key with the old certificate, reads it with old+new certificates, creates a new key with the new certificate, and verifies both payload generations remain readable by the overlap configuration.
- The PostgreSQL suite now drives the actual BFF token service in two independent worker processes against a separate fake OIDC issuer. It holds the token endpoint response while both workers request a token, verifies the non-owner does not redeem the refresh token, confirms exactly one issuer redemption, and verifies both workers read the committed access token on retry. Safe refresh diagnostics report failure type/status and malformed JSON metadata only; no token, cookie or protected payload is logged.
- Remaining production gates: deterministic crash/fencing boundaries beyond the process-restart and refresh-flow scenarios; key-ring backup/restore; retention/cleanup; monitoring/health readiness; broader production security review.

- Follow-up exact-head CI #172 (run `49596515464`) passed on `0f5a56f94ce67238ba024b43ee895688c4fe2486`: locked restore, Release build, PostgreSQL process/provider tests 3/3, BFF tests 22/22, issuer tests 50/50, and issuer Docker image build. The PostgreSQL suite now also verifies shared Data Protection key-ring behavior across independent worker processes and certificate rollover: old payload remains decryptable while the new certificate encrypts newly generated keys.
- GitHub code search was stale for the just-pushed revision; direct reads of the sample, test projects, lock files and BFF tests at the exact branch ref confirmed there are no `Microsoft.EntityFrameworkCore.Sqlite` or `UseSqlite` references in executable sample/test source or lock files. Remaining SQLite mentions are historical documentation explaining its removal.

- Latest exact-head validation after the documentation synchronization: CI #175 (run `49597114419`) passed on `af1013d636ff74c4d2bef09ac3436127539ba68b`: locked restore, Release build, PostgreSQL integration tests 3/3, BFF tests 22/22, issuer tests 50/50, and issuer Docker image build. This is the current branch validation evidence.

## BFF refresh dispatch crash-safety — 2026-12-15

- Added durable `RefreshLeaseDispatchStartedAt` to the BFF session record/EF mapping. The BFF persists this marker before sending the one-time refresh token to the issuer; `CommitRefreshAsync` now requires the matching live lease, fencing token and dispatch marker, and clears the marker on commit.
- An expired lease with no dispatch marker can be safely transferred to another worker. An expired lease with a dispatch marker is ambiguous (the issuer may already have redeemed the token): the session is retired and the old refresh token is never replayed. A dispatched lease cannot be released as if no request had been sent.
- The real two-process crash test starts a refresh against a blocking fake issuer, verifies the durable dispatch marker, kills the BFF process without graceful cleanup, expires the persisted lease, and confirms the surviving BFF retires the session without a second issuer redemption.
- Added PostgreSQL coverage for expired pre-dispatch lease takeover/fencing and expired post-dispatch lease retirement. Existing cross-process refresh single-flight, process restart, Data Protection rollover, key-ring backup/restore and key-loss fail-closed tests remain in the same suite.
- CI #205 (run `49602051701`) passed on exact head `fe8c7e671fbffeb7d99bfbbfb8c29b6c77945e30`: locked restore, Release build, PostgreSQL integration tests 8/8, BFF tests 22/22, issuer tests 50/50, and issuer Docker image build. This is the current exact-head evidence.
- The compiled BFF sample and BFF EF tests use PostgreSQL/Npgsql; SQLite has been removed from their executable source and lock files. Npgsql remains confined to sample/test projects; the reusable EF adapter remains provider-agnostic.
- PR #32 remains open and unmerged. No production schema migration, NuGet publication, deployment or RockPedia adoption is included. The new dispatch-marker column must be included in any consumer-owned schema migration before a future production use.
- Remaining production gates: coordinated database + key-ring backup/restore (the current test covers key-ring backup/restore only), session retention/cleanup, monitoring/readiness, broader production security review and any remaining crash boundaries. Issuer-side durable Back-Channel Logout delivery remains a later slice.

- Documentation follow-up exact-head CI #206 (run `49602625960`) passed on `f738e27479ad12f7470bfacbd328ea39942c82c3`: locked restore, Release build, PostgreSQL integration tests 8/8, BFF tests 22/22, issuer tests 50/50 and issuer Docker image build. This validates the refreshed memory/status documentation as well as the dispatch-marker implementation.


## PostgreSQL BFF integration — exact-head reconciliation — 2026-12-15

- PR #32 remains open and unmerged on `test/bff-postgresql-integration-2026-12-15`; exact head `be38bee8530d0140f1560140c6d401413876755e`. No merge authorization was given.
- Exact-head CI #207 (run `49603084898`) passed on that SHA: locked restore, Release build, PostgreSQL integration tests **8/8**, BFF tests **22/22**, issuer tests **50/50**, and issuer Docker image build. The `validate` job completed successfully, including PostgreSQL container initialization/teardown.
- The end-to-end refresh single-flight test now passes with the real BFF token service running in two independent OS processes against a fake OIDC issuer: exactly one worker redeems the shared one-time refresh token, and both workers observe the committed replacement access token. This resolves the earlier test-harness JSON response parsing failure without weakening production validation.
- SQLite has been removed from the compiled BFF sample and `AuthGateway.Bff.Tests` executable sources and lock files. Both use Npgsql/PostgreSQL. The sample provides PostgreSQL 17 through Docker Compose and Development-only configuration. Npgsql remains confined to sample/test projects; the reusable EF adapter remains provider-agnostic.
- The suite also covers PostgreSQL session-store behavior across independent service providers/processes, process termination/restart durability, lease arbitration/fencing, dispatch-marker crash safety, logout revocation, Data Protection shared key-ring behavior, certificate rollover, key-ring backup/restore and fail-closed key-loss behavior.
- The durable refresh-dispatch marker adds a session-store schema property. No production migration is included; each consumer owns schema provisioning and must include the new property before future production use.
- Remaining production gates: coordinated database + key-ring backup/restore (only key-ring backup/restore is currently tested), session retention/cleanup, monitoring/readiness, remaining deterministic crash/fencing boundaries and broader production security review. Issuer-side durable Back-Channel Logout delivery remains a later slice.
- No NuGet publication, deployment, production migration or RockPedia adoption is included. PR #31 remains an earlier, separate provider-validation PR; PRs #29 and #30 also remain open/unmerged. Do not merge or close any of them without explicit authorization.


## PR #31 PostgreSQL coverage reconciled into PR #32 — 2026-12-15

- Reconciled the five provider-focused PostgreSQL tests from PR #31 into the dedicated `tests/AuthGateway.Bff.PostgreSql.Tests` suite on PR #32. The added cases cover timestamp/nullable-field round-tripping, exclusive refresh lease and stale fencing rejection, renewal rejection for expired/revoked sessions, client/session-scoped idempotent Back-Channel Logout, and one-time account-link transaction consumption.
- Adapted the refresh test to the current dispatch-marker contract: a successful refresh commit requires `MarkRefreshDispatchStartedAsync` before `CommitRefreshAsync`. The stale owner remains unable to commit.
- PR #32 now has 13 PostgreSQL integration test methods (8 existing process/provider/Data Protection tests + 5 reconciled provider tests). This is source-level coverage only until exact-head CI completes.
- The reconciled test change is commit `c19569b5d029f306a49a83f0d53c564bf9494849` on `test/bff-postgresql-integration-2026-12-15`. Do not cite the earlier 8/8 CI as validation of this new commit; wait for exact-head CI.
- PR #31 remains open and unmerged for now; its five test cases have been ported to PR #32, but the PR lifecycle has not been changed. No merge or close action was taken. PRs #29, #30 and #32 remain open/unmerged.
- No production migration, package publication, deployment or RockPedia adoption is included. The production-readiness gates remain coordinated database + key-ring backup/restore, retention/cleanup, monitoring/readiness and broader security review.


## Coordinated PostgreSQL + Data Protection recovery — 2026-12-15

- Added `tests/AuthGateway.Bff.PostgreSql.Tests/PostgreSqlCoordinatedBackupTests.cs` to PR #32. The test creates an isolated uniquely named PostgreSQL database (never drops the CI-provided database), stores a Data-Protection-protected BFF session ticket, quiesces/disposes all writers, captures a custom-format `pg_dump` and a complete key-ring copy, destroys only its isolated database/key-ring, restores both artifacts, and verifies the session and ticket can be recovered.
- The test also restores the database without its matching key ring and verifies that unprotecting the persisted ticket throws `CryptographicException`; it then restores the matching key ring and verifies successful decryption. Test certificates and database names are ephemeral.
- Added `docs/operations/bff-backup-restore.md` defining the recovery invariant, explicit all-instance quiescence, paired backup/restore procedure, certificate private-key dependency, checksums, validation and operational limits. No distributed online snapshot coordinator is claimed or implemented.
- CI #212 (run `49642394786`) failed on commit `52ea3a04edf569edc4cc53bfbce10278d6fb7cf1` due to a compile-time static/instance API mismatch in the test's PostgreSQL identifier quoting. The helper was removed in the correction; the database name is now generated from a GUID and the test uses its own disposable database.
- Corrected test commit: `b6af392328f9109099b73e850de3b30956377f07`. CI #213 (run `49642723243`) was in progress when this note was written; do not treat it as passed until the exact result is checked. The operations-documentation commit `265feb17359d2f0e98148b179dc73c2ff9bf81c4` and subsequent memory/status reconciliation commits also require exact-head validation.
- PR #32 remains open and unmerged. No production deployment, schema migration, package publication or RockPedia adoption is included. Production backup/restore still requires a coordinated operational quiescence window, separately recoverable certificate private key, tested retention/monitoring and restore drills.


## Coordinated PostgreSQL + Data Protection recovery test and CI correction — 2026-12-15

- Added PostgreSqlCoordinatedBackupTests to PR #32's dedicated PostgreSQL integration project. It creates a uniquely named isolated database, writes a Data-Protection-protected BFF ticket, quiesces/disposes writers, takes a PostgreSQL custom-format dump and key-ring copy, destroys/recreates only its own test database and key ring, restores both artifacts, verifies the session row, proves a database-only/empty-key-ring restore fails closed, then verifies the ticket decrypts after restoring the matching key ring.
- The test does not drop or recreate the CI-provided database. It creates and cleans up only its generated database; the identifier is generated from a fixed alphanumeric prefix plus GUID. PostgreSQL tools run from the PostgreSQL 17 Docker image.
- Exact-head CI #212 (run 49642394786) failed at compile time in the initial coordinated-backup test because NpgsqlCommandBuilder.QuoteIdentifier was invoked as a static method. The failure occurred before tests executed; it was not caused by the five reconciled provider tests.
- Corrected and hardened the backup test in commit b6af392328f9109099b73e850de3b30956377f07: generated isolated DB instead of using/dropping the runner database, explicit database create/drop helpers, and per-test backup directory mounting. Current exact-head CI #213 (run 49642723243) is in progress; do not claim validation until it completes.
- The PostgreSQL test project now contains 14 test methods total: 13 in PostgreSqlSessionStoreTests (the original eight plus the five cases ported from PR #31) and one coordinated database/key-ring restore test.
- PR #31 remains open and unmerged but is superseded in implementation scope; its five tests are present in PR #32. No PR has been merged or closed. No NuGet publication, deployment, production migration or RockPedia adoption.
- The coordinated recovery test proves the technical restore path in CI; it does not replace an operational restore drill or production runbook. Remaining gates include session retention/cleanup, monitoring/readiness, broader production security review and any remaining deterministic crash/fencing boundaries.


## Coordinated recovery test — follow-up compile correction — 2026-12-15

- Supersedes the immediately preceding note that CI #213 was still in progress: CI #213 (run 49642723243) was cancelled when the branch advanced; CI #216 (run 49642916803) then failed at compile time because the installed MSTest Assert API did not expose ThrowsException. No tests executed in either attempt.
- The missing-key-ring assertion was rewritten as an explicit CryptographicException try/catch followed by Assert.IsTrue. Commit: 1b827b177f7ba9b2bc1d961b3d12990043d760dd.
- Current exact-head CI #217 (run 49643152894) is running against that correction. Wait for its result before claiming that the 14 PostgreSQL tests or the coordinated restore test pass.
- The PostgreSQL integration suite has 14 test methods: 13 session/provider/process tests (including all five tests ported from PR #31) and one coordinated database/key-ring recovery test. PR #31 remains open and unmerged; no PR has been merged or closed.


## Coordinated BFF database + Data Protection recovery — exact-head validation — 2026-12-15

- The coordinated recovery test is implemented in `tests/AuthGateway.Bff.PostgreSql.Tests/PostgreSqlCoordinatedBackupTests.cs`. It creates a uniquely named disposable database, stores a protected BFF session, disposes all writers, captures a PostgreSQL custom-format dump and complete Data Protection key-ring copy, recreates only that test database, restores both artifacts, and verifies the session and protected ticket can be recovered.
- The test also verifies database-only recovery fails closed when the matching key ring is absent. It uses an ephemeral self-signed certificate and no real credentials.
- The first compile issue (instance-only Npgsql identifier quoting) was corrected by using a GUID-generated database name. A subsequent restore run exposed an Npgsql pooled connection terminated by `DROP DATABASE ... WITH (FORCE)`; the test now clears Npgsql connection pools after disposing providers and before database replacement/cleanup.
- Exact-head CI #219 (run `49643657166`) passed on `b87b03917285e5d3eff8b425f272e1cd57839b4d`: locked restore, Release build, PostgreSQL integration tests **14/14**, BFF tests **22/22**, issuer tests **50/50**, Markdown-link validation and issuer Docker image build.
- Added `docs/operations/bff-backup-restore.md` as the operational runbook. It explicitly requires all BFF writers to be quiesced for the database/key-ring snapshot, treats them as one recovery unit, requires checksums and a separate backup of the certificate private key, and describes fail-closed restore validation.
- This is an offline/quiesced recovery baseline. There is no distributed online snapshot coordinator in the product. Consumer operators remain responsible for quiescing every BFF writer and separately recovering the certificate private key.
- PR #32 remains open and unmerged. No production migration, package publication, deployment or RockPedia adoption is included. Remaining production gates include retention/cleanup, monitoring/readiness, restore drills/recovery objectives and broader security review.
- CI #212 and #216 failed on earlier test drafts; #213, #214, #215 and #217 were cancelled by newer pushes. Do not treat those runs as current evidence. CI #219 is the exact-head passing evidence above.

## BFF bounded expired-session cleanup — 2026-12-15

- CI #220 (run `49644105887`) completed successfully on the exact prior PR #32 head `fa8092ce53a58e0a9d5d3a9785b48acee36fda13`. It validates the PostgreSQL integration implementation at that head: 14 PostgreSQL integration tests, 22 BFF tests, 50 issuer tests, locked restore/Release build and issuer Docker image build. This is distinct from the new cleanup work below, which requires its own exact-head CI.
- On `test/bff-postgresql-integration-2026-12-15`, PR #32 remains open and unmerged. Added `IBffSessionStore.DeleteExpiredSessionsAsync(now, batchSize, cancellationToken)`, implemented by both the in-memory and EF Core stores. Each call is bounded to 1–500 rows.
- A session is eligible when idle expiry OR absolute expiry is at/before the supplied cutoff. The EF adapter selects an ordered batch and repeats all eligibility predicates in the DELETE statement to protect against concurrent renewal/lease acquisition.
- Active refresh leases are preserved. Expired pre-dispatch leases may be cleaned only after lease expiry. Any non-null refresh dispatch marker is preserved because the issuer may have consumed the one-time token and the outcome is ambiguous. Incomplete owner-without-expiry lease state is preserved. Revoked sessions are retained until their regular expiry, then can be purged.
- Added PostgreSQL integration tests for bounded batches, idle/absolute expiry, stale pre-dispatch lease cleanup, active lease preservation, ambiguous dispatch preservation, unexpired sessions, expired revoked sessions and batch-size validation. Test fixture keys are unique per run.
- Added expiry indexes to the EF model. No production migration is included; consumers own schema/index migrations.
- Added `docs/operations/bff-session-retention.md` and updated `docs/architecture/bff-durable-session-store.md`. Cleanup is explicit; no hosted worker, timer or scheduler is added to the package. Consumers own cleanup cadence, retention duration, pacing, monitoring and alerting.
- The code/doc commits are on the PR #32 branch. Exact current head and CI must be re-fetched after all updates; do not infer validation from CI #220 because it predates this feature.
- No merge, production migration, NuGet publication, deployment or RockPedia adoption is included. RockPedia's current memory was consulted; its integration state and contracts are unchanged.

- Exact-head CI #227 (run `49645938432`) exposed a compile-time MSTest API mismatch in the new cleanup validation (`ThrowsExceptionAsync` is unavailable in the repository's MSTest version). Corrected both assertions to `ThrowsExactlyAsync` in commit `8b31522eb45ff46b5c16471aab47f30339007a2e`. A new exact-head CI run is required; the cleanup feature is not yet validated.

- **Exact-head cleanup validation:** CI #229 (run `49646224008`) passed on code+documentation head `1f8ac421d3d158ed966684978efbf34ffc60bcbb`. Locked restore and Release solution build succeeded; PostgreSQL integration tests **16/16**, BFF tests **22/22**, Issuer tests **50/50**, Markdown-link validation and issuer Docker image build all passed. This validates the bounded cleanup implementation and runbook on that exact SHA.
- The cleanup addition contributes two PostgreSQL integration tests; the suite now totals **16/16** on the validated head. The earlier #227 compile failure was limited to the unsupported MSTest assertion method; #228 was cancelled after the correction and #229 is the successful exact-head evidence.

## BFF readiness and safe observability — 2026-12-15

- On PR #32 branch `test/bff-postgresql-integration-2026-12-15`, added opt-in `AddAuthGatewayBffReadinessChecks()`. It registers `authgateway-bff-session-store` tagged `ready`; no HTTP endpoint is mapped automatically.
- Added `IBffSessionStoreHealthProbe`. In-memory store reports healthy; EF adapter verifies database connectivity and queries only the `bff_sessions` key column to confirm the required session table is queryable. Missing/duplicate probe registrations and provider failures return generic unhealthy results; exception details are not attached.
- Added unit tests for healthy, missing/ambiguous and exception-redaction behavior; added PostgreSQL integration tests for connected schema and unavailable database.
- Added low-cardinality `ActivitySource`/`Meter` names `AuthGateway.Bff` and counter `authgateway.bff.access_token.requests`. The access-token activity and counter have no tags/labels. No user/session/client/issuer identifiers, token values, cookies, handles, authorization codes, protected payloads or connection details are emitted.
- Added `docs/operations/bff-readiness-observability.md` and section 12 in `docs/architecture/bff-durable-session-store.md`.
- Prior exact-head cleanup CI #229 (run `49646224008`) passed on `1f8ac421d3d158ed966684978efbf34ffc60bcbb`: PostgreSQL 16/16, BFF 22/22, Issuer 50/50, Release build and issuer Docker image. Documentation-only follow-up CI #230 (run `49646692157`) passed on `b5512469502f3e8c8c7f47ca8e3e7be007619c02`. Neither run validates the new readiness/diagnostics implementation.
- Exact current PR head and its CI must be re-fetched after the readiness commits. No merge, package publication, deployment, production schema migration or RockPedia adoption.
- Consumer-owned work remains: mapping and securing readiness endpoints, liveness separation, OpenTelemetry exporters/retention, monitoring/alert thresholds, cleanup scheduling/retention duration, restore drills/recovery objectives, broader security review and remaining deterministic crash/fencing boundaries. The health check is a readiness signal, not production acceptance or an availability SLO.

### Readiness test CI correction — 2026-12-15

- First readiness exact-head run CI #240 (run `49647738180`) built the solution successfully, but five new readiness tests failed before assertions because isolated test ServiceCollections omitted logging required by `DefaultHealthCheckService`. This was a test-host registration omission, not a product health-check failure.
- Added `services.AddLogging()` to each readiness test host in commits `a6fb22ef6ee78922cd49bf5217d06f1d417c9c62` and `fd15415d6fb34dae573b6fc7ea24df6be8d40636`.
- CI #242 (run `49648123441`) passed BFF **25/25** and Issuer **50/50**, but one PostgreSQL readiness test raced another test on the shared CI database during `EnsureCreatedAsync`. The readiness test was isolated in a uniquely named disposable PostgreSQL database; cleanup drops only that generated DB. The unavailable-database test uses a unique database name and an unreachable endpoint.
- **Exact-head validation:** CI #245 (run `49648643540`) passed on `05424aca1c1718ad2e8b2598f42d3d47c0fcd561`: locked restore, Release solution build, BFF tests **25/25**, PostgreSQL integration tests **18/18**, Issuer tests **50/50**, Markdown-link validation and issuer Docker image build. This validates opt-in readiness and low-cardinality diagnostics on that exact head. CI #240 and #242 are failed historical attempts and are not success evidence.
- Consumer-owned work remains: map and secure readiness endpoints, keep liveness separate, configure OpenTelemetry exporters/retention/alerts, choose cleanup cadence and retention duration, perform restore drills/recovery objectives, complete broader security review and remaining deterministic crash/fencing boundaries. The health check is not an availability SLO or production-readiness approval.

## BFF readiness exact-head validation and cleanup race coverage — 2026-12-15

- Exact-head CI #245 (run `49648643540`) passed on `05424aca1c1718ad2e8b2598f42d3d47c0fcd561`: BFF tests **25/25**, PostgreSQL integration **18/18**, Issuer tests **50/50**, Release build, Markdown-link validation and issuer Docker image build. This validates opt-in readiness, generic error redaction, connected/unavailable PostgreSQL checks, and low-cardinality diagnostics.
- The EF readiness probe executes a minimal `bff_sessions` query but does not treat `AnyAsync()==false` on an empty table as unhealthy; the query's successful execution is the readiness signal.
- Added deterministic PostgreSQL cleanup-vs-renewal race test. It holds a row lock, starts cleanup so its ordered candidate selection completes and its DELETE waits, commits a concurrent renewal, then verifies the DELETE re-evaluates predicates and preserves the renewed session. Test database is shared but row keys and app names are unique; it does not drop or reset the shared database.
- Exact-head CI #249 (run `49649680174`) passed on `9f4430db3fee65aba1ebe90e46b174a962ccf322`: BFF tests **25/25**, PostgreSQL integration **19/19**, Issuer tests **50/50**, Release build and issuer Docker image build. This validates the race test and current cleanup/readiness code. The readiness test's dedicated database is uniquely named and dropped only by that test.
- Updated `docs/operations/bff-session-retention.md` and `docs/architecture/bff-durable-session-store.md` with the concurrency proof. Documentation updates require their own current-head Markdown-link/CI check.

### Pre-dispatch crash/fencing boundary — exact-head validation — 2026-12-15

- Added `Expired_pre_dispatch_lease_can_be_taken_over_and_fences_the_stale_owner` in PostgreSQL integration tests. It simulates a worker crash after lease acquisition but before the durable dispatch marker, expires the lease deterministically, proves a replacement owner receives a higher fencing token, and proves the stale owner cannot mark dispatch, commit or release the replacement lease. The replacement owner successfully marks dispatch and commits.
- Exact-head CI #252 (run `49650226331`) passed on `7ba00ad200ec0971862b01e4e975b0252d6f7554`: Release build, BFF tests **25/25**, PostgreSQL integration tests **20/20**, Issuer tests **50/50**, Markdown-link validation and issuer Docker image build.
- The PostgreSQL suite now validates both pre-dispatch expired-lease takeover and post-dispatch ambiguous crash retirement. Remaining work is to review further crash points and complete broader security review; this test does not establish general production readiness.

### Pre-dispatch crash takeover and stale-owner fencing — exact-head validation

- Added PostgreSQL integration test `Expired_pre_dispatch_lease_can_be_taken_over_and_fences_the_stale_owner`. It models a worker that acquired a lease but crashed before persisting the dispatch marker. Once that lease is expired, a second store can take over with a strictly newer fencing token.
- The test verifies the stale owner cannot subsequently mark dispatch, commit replacement ticket state, or release the new owner's lease; the replacement owner can mark dispatch and commit successfully.
- **Exact-head CI #252 (run `49650226331`) passed on `7ba00ad200ec0971862b01e4e975b0252d6f7554`:** Release build, BFF tests **25/25**, PostgreSQL integration tests **20/20**, Issuer tests **50/50**, Markdown-link validation and issuer Docker image build.
- Combined with the existing dispatched-crash test, this covers both sides of the dispatch ambiguity boundary: pre-dispatch expired lease takeover is safe; post-dispatch expired lease is retired and never replayed. This remains automated test evidence, not a claim of exhaustive crash-state coverage.

### Issuer-success / commit-crash test correction — 2026-12-15

- First attempt CI #258 (run `49650952391`) built successfully and passed BFF 25/25, Issuer 50/50, and 20/21 PostgreSQL tests. The new test correctly observed a blocked refresh-commit UPDATE and killed the BFF worker, but the subsequent retry returned the committed token. PostgreSQL may continue a blocked statement after the client process disappears until the server notices the disconnect; therefore process kill alone did not deterministically cancel the backend statement in this test.
- Hardened the test to capture the exact blocked PostgreSQL backend PID and explicitly terminate that backend with `pg_terminate_backend` while the row lock is still held, before releasing the lock. It now also asserts that the dispatch marker and lease remain persisted after the simulated crash. This makes the test's rollback boundary deterministic instead of relying on timing of TCP disconnect detection.
- Exact-head CI for the corrected test is pending. CI #258 is a failed historical attempt and must not be cited as validation.

### Issuer-success / database-commit crash boundary — exact-head validation — 2026-12-15

- The deterministic test now acquires a PostgreSQL row lock after the BFF's refresh request reaches the fake issuer. It releases a successful replacement-token response, waits until the BFF refresh-commit UPDATE is blocked on the lock, kills the BFF process, explicitly terminates the blocked PostgreSQL backend while the row lock is still held, and verifies the durable dispatch marker/lease remain. After expiring the lease, a second BFF process must retire the session and must not redeem the old refresh token again.
- Exact-head CI #261 (run `49651593631`) passed on `4d22dec7628050a1123f97b4d171ce2e573939e6`: Release build, BFF tests **25/25**, PostgreSQL integration tests **21/21**, Issuer tests **50/50**, Markdown-link validation and issuer Docker image build.
- CI #258 (run `49650952391`) is a failed earlier test draft: killing the client alone did not deterministically cancel PostgreSQL's blocked statement. The corrected test explicitly terminates the backend and passed on #261. Do not cite #258 as validation.
- Crash/fencing coverage now includes: pre-dispatch expired lease takeover with stale owner rejection; post-dispatch crash while issuer request is in flight; issuer-success/DB-commit blocked crash; stale fencing commit rejection; two-process single-flight and committed-ticket visibility. This is targeted test evidence, not proof of every possible crash/failover mode.

### Crash after issuer success, before durable refresh commit — exact-head validation

- Added a deterministic multi-process PostgreSQL test that blocks the BFF's conditional refresh-ticket UPDATE on a held row lock after the fake issuer has returned a replacement token.
- Killing the BFF process alone was insufficient as a deterministic test boundary: PostgreSQL may complete the blocked statement after detecting the client disconnect and after the lock is released. The test now captures the blocked PostgreSQL backend PID using a unique connection `ApplicationName`, kills the BFF process, explicitly terminates that backend with `pg_terminate_backend` while the row lock is still held, then releases the lock.
- The test verifies the dispatch marker and lease remain durable, the old protected payload remains unchanged, a replacement process does not redeem the refresh token again, and the ambiguous session is retired.
- **Exact-head CI #261 (run `49651593631`) passed on `4d22dec7628050a1123f97b4d171ce2e573939e6`:** Release build, BFF tests **25/25**, PostgreSQL integration tests **21/21**, Issuer tests **50/50**, Markdown-link validation and issuer Docker image build.
- CI #258 (run `49650952391`) exposed the initial test's nondeterministic process-disconnect assumption (20/21 PostgreSQL tests); CI #261 validates the corrected backend-termination boundary. This test covers the issuer-success/DB-commit ambiguity window, not every possible crash boundary.

### BFF security hardening — exact-head validation

- Refresh token endpoint: before sending a refresh token, the BFF now verifies the discovery-provided token endpoint is an absolute URI on the configured issuer's exact scheme/host/port origin, with no user-info or fragment. The OIDC backchannel client is reused instead of allocating a new HttpClient per refresh.
- Refresh response handling: uses `ResponseHeadersRead`, a 10-second linked timeout, a 64 KiB maximum response body enforced both by Content-Length and bounded streaming, and logs only generic size/endpoint rejection events.
- Issuer authority configuration now rejects user-info, query and fragment components, preventing ambiguous authority URLs.
- Back-channel logout input is bounded to a 32 KiB request and 16 KiB token, requires exactly one non-empty logout_token form field, converts malformed form/token input to a generic 400 response, and does not attach hostile input exceptions.
- Added tests for cross-origin/ambiguous token endpoints, ambiguous issuer authorities, and oversized/duplicate/malformed back-channel logout inputs.
- **Exact-head CI #270 (run `49652616282`) passed on `e50d02249281cbf6fe0660b54f5a18880899f2e5`:** Release build, BFF tests **28/28**, PostgreSQL integration tests **21/21**, Issuer tests **50/50**, Markdown-link validation and issuer Docker image build.
- Security review follow-ups remain: verify redirect behavior of the OIDC backchannel transport (a same-origin token endpoint may issue a cross-origin redirect unless the handler forbids it), complete broader endpoint/configuration review, and validate provider/custom-handler constraints. No production security certification is implied.

## Partial BFF static security review — 2026-12-15

- Added `docs/security/bff-security-review-2026-12-15.md`. This is a partial static review, not a penetration test or production approval.
- Refresh token endpoint is constrained to the configured issuer origin (same scheme, IDN host and port; no user-info or fragment), preventing discovery metadata from redirecting the BFF's refresh token/client secret to an unrelated origin. The refresh path reuses the OIDC managed Backchannel rather than allocating a new HttpClient/handler each time, applies a 10-second linked timeout and bounds the token response to 64 KiB even without Content-Length.
- AuthGatewayBffOptions now rejects authority user-info, query and fragment.
- Back-Channel Logout input now rejects declared bodies over 32 KiB, caps logout_token at 16 KiB, requires exactly one form value, applies IHttpMaxRequestBodySizeFeature when writable and maps malformed form/JWT exceptions to generic 400 responses.
- Added regression tests for same-origin token endpoint policy, ambiguous authority rejection, oversized/duplicate/malformed logout token input.
- Exact-head CI #270 (run `49652616282`) passed on `e50d02249281cbf6fe0660b54f5a18880899f2e5`: BFF **28/28**, PostgreSQL **21/21**, Issuer **50/50**, locked restore/Release build, Markdown-link validation and issuer Docker image.
- Residual findings from the static review: expired logout replay rows are deleted unbounded on every BCL request; expired account-link transaction rows have no cleanup path; anonymous BCL endpoint has no built-in rate-limit policy. Consumer-owned network exposure/rate limiting and broader production security review remain open.
- Next focused task: add bounded, explicit cleanup for expired link transactions and logout replay records, avoiding unbounded deletion inside the BCL request transaction. Do not remove active/replay-protection rows prematurely.

## Bounded auxiliary record cleanup — 2026-12-15

- Added explicit `IBffSessionStore.DeleteExpiredAuxiliaryRecordsAsync(now, batchSize, cancellationToken)`, returning separate counts for link transactions and logout replay rows. Each table is independently limited to 1–500 rows per call.
- Both EF and in-memory adapters select a stable ordered candidate batch and recheck expiry when deleting. EF already has expiry indexes for both auxiliary tables.
- Removed the global expired-replay sweep from the Back-Channel Logout request transaction. A new delivery only deletes a prior expired row for the exact replay key being processed, then inserts the new replay marker. Bulk retention is consumer-scheduled and bounded.
- PostgreSQL integration test `Cleanup_deletes_expired_link_transactions_and_logout_replays_in_bounded_batches` validates per-table batch limits, repeat-until-empty and preservation of unexpired records. The BFF unit-test store decorator forwards the new contract.
- Security review residual findings for unbounded replay purge and missing abandoned link-transaction cleanup are now addressed in code; rate limiting remains consumer-owned. Updated `docs/operations/bff-session-retention.md` and `docs/security/bff-security-review-2026-12-15.md`.
- This implementation and docs are newer than CI #270. Exact current PR #32 head and CI are pending; do not cite #270 as validation for auxiliary cleanup.

### Bounded cleanup of transient BFF records and redirect hardening — 2026-12-15

- Added `IBffSessionStore.DeleteExpiredAuxiliaryRecordsAsync(now, batchSize, cancellationToken)`, implemented by in-memory and EF Core stores. Each call removes up to 1–500 expired account-link transactions and up to 1–500 expired Back-Channel Logout replay records; the result reports per-table counts. Expiry predicates are repeated in the DELETE operations. Added an expiry index for `bff_link_transactions`; replay records already had one.
- Removed the unbounded table-wide replay-row sweep from the anonymous Back-Channel Logout request path. It now removes at most the single expired row for the exact replay key being processed. Bulk cleanup is caller-driven and bounded. No hosted worker/scheduler was added.
- Added PostgreSQL tests for bounded batches, preservation of unexpired link/replay records and invalid batch sizes; added in-memory parity coverage. PostgreSQL fixture assertions are scoped to their generated keys so unrelated shared CI rows do not affect the test.
- OIDC backchannel now disables automatic redirects for the default `HttpClientHandler` and for supplied `HttpClientHandler`/`SocketsHttpHandler` instances. Custom handlers of other types are documented as responsible for not following redirects. Refresh responses are also checked for a final URI on the configured issuer origin. This prevents the default HTTP stack from forwarding refresh-token POST bodies to a redirect target.
- **Exact-head CI #289 (run `49654167185`) passed on `0251cc3823559b41017c044f1380974fc5817703`:** locked restore, Release build, BFF tests **30/30**, PostgreSQL integration tests **22/22**, Issuer tests **50/50**, Markdown-link validation and issuer Docker image build.
- Remaining operational/security responsibilities: consumer-owned cleanup cadence and retention policy, rate limiting/network restrictions for anonymous Back-Channel Logout, secure endpoint mapping, custom-handler redirect behavior, telemetry exporters/retention/alerts, restore drills, dependency review and independent penetration testing. This is not a security certification.

### Consumer Back-Channel Logout rate-limit hook — exact-head validation

- `MapAuthGatewayBffEndpoints` now accepts an optional `Action<RouteHandlerBuilder>` convention callback that is applied only to the anonymous Back-Channel Logout endpoint. This lets consumers attach host-specific rate-limit metadata without imposing a package-wide policy.
- The BFF sample demonstrates a per-source-IP fixed-window policy of 30 requests/minute with no queue and HTTP 429 rejection. Sample documentation warns production deployments behind proxies to configure only trusted forwarded headers and tune the policy to the issuer's delivery behavior.
- Added BFF test coverage proving the endpoint convention callback is invoked. The package itself still does not impose a default rate limit or trust proxy headers.
- **Exact-head CI #296 (run `49655285842`) passed on `263cce9535dd8d3fcaa9d155f158832c34d64520`:** Release build, BFF tests **31/31**, PostgreSQL integration tests **22/22**, Issuer tests **50/50**, Markdown-link validation and issuer Docker image build.
- Consumer-owned follow-up remains: configure trusted proxy forwarding, network ACLs, production rate-limit policy/telemetry, and tune per issuer behavior. No default package-level policy is applied.

### Sample readiness/liveness mapping — exact-head validation

- The PostgreSQL BFF sample now registers `AddAuthGatewayBffReadinessChecks()`, exposes process-only `/health/live` separately from DB-dependent `/health/ready`, and returns only a generic status with `Cache-Control: no-store`.
- The README documents that readiness must be restricted to the orchestrator/internal probe network and that liveness should not depend on PostgreSQL, preventing unnecessary restarts during a database outage.
- **Exact-head CI #300 (run `49656188218`) passed on `fec4efbce5a624a5b47384b674d020c3fbadab4b`:** Release build, BFF tests **31/31**, PostgreSQL integration tests **22/22**, Issuer tests **50/50**, Markdown-link validation and issuer Docker image build.
- Consumers still own internal endpoint exposure, proxy/network restrictions and deployment-specific health-check thresholds.

## BFF readiness and observability — 2026-12-15

- Added opt-in `AddAuthGatewayBffReadinessChecks()`. It requires exactly one registered `IBffSessionStoreHealthProbe`, emits only generic healthy/unhealthy descriptions, and deliberately omits provider exception details.
- In-memory store reports healthy when registered. EF probe checks database connectivity and executes a bounded query against `bff_sessions`; empty session tables are healthy. Missing table/database/provider failures become generic unhealthy results.
- Package does not map HTTP health routes. Sample now separates process-only `/health/live` from DB-aware `/health/ready`; readiness emits only generic status and `Cache-Control: no-store`. Consumers own endpoint mapping, internal network exposure, authorization and orchestration policy.
- Added `AuthGateway.Bff` ActivitySource and Meter; activity `bff.get_access_token`; counter `authgateway.bff.access_token.requests`. No user/session/token/cookie/issuer/client tags, baggage or raw exception data are attached. Consumers own OpenTelemetry subscriptions/exporters, sampling, retention and alerts.
- Added PostgreSQL readiness integration test with unique schema: empty session table is healthy; missing `bff_sessions` is unhealthy; provider exception is not attached; test drops only its generated schema.
- Added `docs/operations/bff-health-observability.md` and architecture contract updates. This is not a production monitoring SLA or endpoint-isolation certification.
- Prior exact-head CI #300 (run `49656188218`) passed on `fec4efbce5a624a5b47384b674d020c3fbadab4b`: Release build, BFF **31/31**, PostgreSQL **22/22**, Issuer **50/50**, Markdown-link validation and issuer Docker image build. This validates readiness/diagnostics implementation and sample mapping before the additional dedicated PostgreSQL readiness test and runbook commits.
- New readiness test and docs are on PR #32 branch after that CI; a new exact-head CI is required before claiming they are validated.
- PR #32 remains open and unmerged. No production migration, NuGet publication, deployment or RockPedia integration is included.


## Account-link transaction expiry enforcement — 2026-12-15

PR #32 follow-up: account-link transaction consumption now rejects expired records at the persistence boundary, not only at the HTTP/OIDC flow. The in-memory store checks expiry while holding its lock and removes expired entries without returning them. The EF store filters the initial read by expiry, rechecks expiry in the atomic DELETE, and opportunistically removes only the exact expired token hash. This prevents consumption if the expiry boundary passes between lookup and deletion. Added BFF unit and PostgreSQL integration regression tests. The separate bounded auxiliary cleanup remains responsible for bulk retention of expired link transactions and logout replay records.

The initial implementation test used a nonexistent MutableTimeProvider.Advance method; corrected to set its UtcNow property directly before CI. Exact-head validation is pending for the resulting branch head. No merge, package publication, deployment, production migration or RockPedia adoption.


## PR #32 validation and account-link expiry follow-up — 2026-12-15

- Exact-head CI #300 (run `49656188218`) passed on `fec4efbce5a624a5b47384b674d020c3fbadab4b`: Release build, BFF **31/31**, PostgreSQL **22/22**, Issuer **50/50**, Markdown-link validation and issuer Docker image build. This validates the readiness, bounded auxiliary cleanup and static security-review changes on that exact head.
- Subsequent commits added persistence-boundary expiry enforcement for one-time account-link transactions, with in-memory and PostgreSQL regression tests. EF consumption now uses a fresh timestamp for the conditional DELETE, so a transaction expiring after the initial read is still rejected.
- CI #309 (run `49656851258`) was triggered on documentation/test head `11953dccc5d6b4472d762cce7ea5de75cb44d331`; it does not include the subsequent EF timestamp correction `093752fc1d3192d510ba182cf6e2fe69ef4e3900`. Exact-head validation of `093752f` is still required.
- PR #32 remains open and unmerged. PR #31 remains open; its provider tests are included in #32, but no lifecycle action has been taken. No NuGet publication, deployment, production migration or RockPedia adoption.


## PostgreSQL readiness test follow-up — 2026-12-15

- Exact-head CI #312 (run `49657366650`) failed on `9400f458b93b14aa850283d80c6eff8376c911a4`: Release build succeeded; BFF tests **32/32** and Issuer tests **50/50** passed; PostgreSQL tests **23/24** passed. The remaining readiness test failed while resolving `ILogger<DefaultHealthCheckService>` because its isolated ServiceCollection omitted logging registration.
- Added `services.AddLogging()` to the dedicated PostgreSQL readiness test in commit `55e1a8c6410586ff06295faef06aee08fbd1c55d`. This is a test-host dependency fix; production readiness implementation is unchanged.
- A new exact-head CI is required. Do not treat CI #312 as validation of the corrected test. PR #32 remains open/unmerged; no merge, package publication, deployment or RockPedia integration.


## Durable consumer-restart test isolation — 2026-12-15

- Exact-head CI #314 (run `49657774046`) failed on head `7c934bbc5fedb08f56bdfff9e350b97e8ac0c7c9`: Release build reached tests; BFF **31/32** failed in `DurableSessionSurvivesConsumerRestart`; PostgreSQL integration **24/24** and Issuer **50/50** passed. The test used `EnsureCreatedAsync()` against the shared CI database. EF's database-wide existence check saw tables from another test schema and skipped creation in this test's expected namespace; the subsequent CREATE then collided with an existing relation.
- Corrected the BFF restart test to create a unique per-test PostgreSQL schema, set Npgsql `SearchPath` to it, create mapped tables directly through `IRelationalDatabaseCreator.CreateTablesAsync()`, and drop only that generated schema in `finally`. This follows the isolation pattern already used by the PostgreSQL readiness test and avoids database-wide `EnsureCreatedAsync()` behavior.
- Commits: `1db4620b2675d6666ce4323c29a7c784cb3a863c` (schema isolation), `e718d0f2b130dc0472ea4bd43e7b8c49b078db08` (C# identifier quoting), `bb402b0873e33d518cead7ac32d65e7b6edae440` (EF relational API imports).
- Exact-head CI for `bb402b0` is required. Do not claim PR #32 validation until that run passes. PR #32 remains open/unmerged; no merge, NuGet publication, deployment, production migration or RockPedia integration.


## PR #32 — latest exact-head validation and review — 2026-12-15

- Revalidated live GitHub state: PR #32 remains open, unmerged, mergeable, based on `master`, at head `9d57a8634f664fdf32f1b60839f9b8f2715bf5e9`.
- Exact-head GitHub Actions run #318 (run `49659912368`) completed successfully for that exact commit. The `validate` job passed Markdown-link validation, .NET Release build and tests, and Issuer Docker image build. Test totals: BFF **32/32**, PostgreSQL integration **24/24**, Issuer **50/50**.
- This supersedes the earlier pending-validation notes above for PR #32's current head, including the CI #312 and #314 failure handoffs. Those failures remain as historical diagnostics; their fixes are validated by #318.
- Final review found no submitted PR reviews, inline review threads or PR comments on #32. The current patch includes bounded session/link/replay cleanup, expiry rechecks, refresh dispatch ambiguity/fencing, PostgreSQL two-process and crash-boundary tests, coordinated offline DB + Data Protection key-ring recovery, opt-in readiness, low-cardinality diagnostics, and the partial static security review.
- Documentation caveat: this CI validates implementation/build/test gates only. It does not establish production readiness, production schema migrations, online distributed backup coordination, restore objectives/drills, consumer cleanup scheduling, production telemetry/alerting, deployment security review or penetration testing.
- PR #31 remains open and unmerged, but its five provider-focused tests are already reconciled into #32. It is redundant in implementation scope; no close/merge action has been taken.
- PR #29 remains a documentation-only record of PR #28's merge. PR #30 remains the PostgreSQL/two-process operational validation plan; its scope is not replaced by #32's automated integration suite.
- No PR was merged or closed. No NuGet publication, deployment, production migration or RockPedia integration occurred.


## PR #31 lifecycle decision — 2026-12-15

- After exact-head CI #318 passed on PR #32 implementation head and exact-head CI #319 passed on the documentation-synchronized head, PR #31 was closed as superseded.
- PR #31 was not merged. Its five provider-focused tests are already present in PR #32 and passed as part of PostgreSQL suite 24/24 in CI #318.
- PR #32 remains open and unmerged. PRs #29 and #30 remain open; no lifecycle changes were made to them.


## PostgreSQL test-schema initialization correction — 2026-12-15

- CI #320 (run `49661508048`) failed in the PostgreSQL suite because EF Core `EnsureCreatedAsync()` checks database-wide table existence and can skip creating tables in the intended schema when another isolated schema already contains tables. The affected tests then failed with missing BFF tables; the multi-process case also surfaced a storage 500 caused by the missing schema tables.
- Replaced the affected shared-schema test setup with a test-only helper that opens the connection, checks `to_regclass('bff_sessions')` in the current search path, and creates mapped tables through `IRelationalDatabaseCreator.CreateTablesAsync()` only when absent. Seventeen setup calls across PostgreSQL cleanup/session-store tests now use this helper; tests with their own isolated database/schema retain their dedicated setup.
- CI #321 exposed a compile-time missing namespace for `IRelationalDatabaseCreator`. Added `using Microsoft.EntityFrameworkCore.Storage;` in commit `c3226149d7a2346522115214c471d7681c416cd6`, matching the EF Core API usage in the readiness tests.
- PR validation run #322 (run `49665420765`) passed for PR head `c3226149d7a2346522115214c471d7681c416cd6` (GitHub PR merge ref `2874c081586194344bd08a7f793c4cbd8791612d`): BFF **32/32**, PostgreSQL integration **24/24**, Issuer **50/50**, Release build, Markdown-link validation and Issuer Docker image build.
- This validates the test-schema initialization correction. It does not change production BFF behavior or establish production readiness. PR #32 remains open and unmerged; no NuGet publication, deployment, production migration or RockPedia integration occurred.


## BFF PostgreSQL test schema isolation follow-up — 2026-12-16

- Documentation-sync CI #323 (run `49679480259`, documentation head `896d30de621c37eb0cc5affa39ab48149ac6606a`) failed in the BFF unit/integration test project: `EfStoreEnforcesExpiredLeaseAndAtomicClientScopedLogout` used `EnsureCreatedAsync()` against the shared PostgreSQL database. The PostgreSQL integration suite had already created tables in another schema, so EF's database-wide existence check skipped creating `bff_sessions` in the active schema. BFF result: **31/32**; PostgreSQL integration: **24/24**; Issuer: **50/50**.
- Replaced that remaining BFF test setup call with a current-schema-aware helper: it checks `to_regclass('bff_sessions')` through the active connection/search path and calls `IRelationalDatabaseCreator.CreateTablesAsync()` only when the table is absent. This is test-only setup; production behavior is unchanged.
- Fix committed as `a0ef91355aaf75643d769dae86a08a1584de3e66`. Exact-head CI validation for this correction is still pending; do not treat CI #323 as validating it.
- PR #32 remains open and unmerged. No NuGet publication, deployment, production migration or RockPedia integration occurred.


## PR #32 — final schema-isolation correction validated — 2026-12-16

- Exact-head CI #325 (run `49688002433`) passed on `9bf44be7e55c7a32a989a1c1b6289c59f67158ea`, the current PR head. The run includes the BFF test-project schema initialization correction from `a0ef91355aaf75643d769dae86a08a1584de3e66` and the synchronized repository documentation.
- Validation job succeeded: Markdown relative-link verification, product .NET build/tests and Issuer Docker image build all passed. This confirms the residual `EnsureCreatedAsync()` shared-schema failure from CI #323 is corrected on the exact current head.
- PR #32 remains open, unmerged and mergeable, targeting `master`. Review metadata currently shows no submitted reviews, inline review threads or PR comments.
- CI success is not production approval. Consumer-owned migrations/index rollout, operational cleanup scheduling/retention, production restore drills/objectives, telemetry/exporters/alerts, endpoint/network policy and independent security testing remain open responsibilities. No merge, NuGet publication, deployment, production migration or RockPedia integration was performed.


## Documentation-synchronized head validation — 2026-12-16

- CI #326 (run `49688550943`) passed on exact current head `808b74c8dc7322a8ce4af9cfca63614fa7b5c70c`.
- All executed validation gates succeeded: Markdown relative-link verification, product .NET build/tests and Issuer Docker image build. The run is associated with PR #32 and targets `master`.
- This validates the repository memory/status documentation synchronization following CI #325. PR #32 remains open and unmerged; no merge, NuGet publication, deployment, production migration or RockPedia integration was performed.


## Latest exact-head validation — 2026-12-16 (CI #327)

- Exact-head GitHub Actions CI #327 (run `49689048545`) passed on `769b585b838090f654c50c5eb1ee229481cba8c0`.
- The workflow completed successfully: Markdown relative-link verification, product .NET build/tests and Issuer Docker image build all passed. This run is associated with PR #32 and targets `master`.
- This validates the documentation-synchronized head that records CI #326. PR #32 remains open and unmerged; no merge, NuGet publication, deployment, production migration or RockPedia integration was performed.
- CI success is not production approval. Consumer-owned migrations/index rollout, cleanup scheduling/retention, production backup/restore drills and objectives, telemetry/exporters/alerts, endpoint/network policy and independent security testing remain outstanding responsibilities.


## Exact-head validation — CI #328 — 2026-12-16

- CI #328 (run `49689474866`) passed on exact head `7c7fd980cff50dafde59d60f7d29658240fc6ce8`.
- Markdown relative-link verification, product .NET build/tests and Issuer Docker image build succeeded; PostgreSQL-backed test containers initialized and shut down successfully.
- This validates the documentation-synchronized head recording CI #327. PR #32 remains open and unmerged; no merge, NuGet publication, deployment, production migration or RockPedia integration was performed.
- CI success is not production approval. Consumer-owned migrations/index rollout, cleanup scheduling/retention, backup/restore drills and RPO/RTO, telemetry/exporters/alerts, endpoint/network policy and independent security testing remain outstanding.


## Latest exact-head validation — CI #329 — 2026-12-16

- CI #329 (run `49689921724`) passed on exact PR head `b46b45f24d91d1a7fe7a28cd8ee19d385bd8482b`.
- Markdown relative-link verification, product .NET build/tests and Issuer Docker image build all succeeded; PostgreSQL test containers initialized and shut down successfully.
- PR #32 remains open, unmerged and mergeable. CI success is not production approval; consumer-owned migrations/index rollout, cleanup scheduling/retention, backup/restore drills and RPO/RTO, telemetry/exporters/alerts, endpoint/network policy and independent security testing remain outstanding.
- No merge, NuGet publication, deployment, production migration or RockPedia integration was performed.


## Documentation-synchronized exact-head validation — CI #330 — 2026-12-16

- CI #330 (run `49690256709`) passed on exact head `8a0ae22381370f8afe0595a61c645c71e9d4c26c`.
- Markdown relative-link verification, product .NET build/tests and Issuer Docker image build succeeded; PostgreSQL test containers initialized and shut down successfully.
- This validates the synchronization recording CI #329. PR #32 remains open, unmerged and mergeable. No merge, NuGet publication, deployment, production migration or RockPedia integration was performed.
- CI success is not production approval. Consumer-owned migrations/index rollout, cleanup scheduling/retention, backup/restore drills and RPO/RTO, telemetry/exporters/alerts, endpoint/network policy and independent security testing remain outstanding.


## PR #32 — exact-head CI #331 passed — 2026-12-16

- CI #331 (run `49690668292`) passed on exact head `bc6ed9a0e0af458eee5f54d9e120967a29eed929`.
- Markdown relative-link verification, product .NET build/tests and Issuer Docker image build succeeded; PostgreSQL test containers initialized and shut down successfully.
- At the time of this CI #331 entry, PR #32 was still open; it was subsequently merged as recorded below. CI success is not production approval.
- Consumer-owned migrations/index rollout, cleanup scheduling/retention, backup/restore drills and RPO/RTO, telemetry/exporters/alerts, endpoint/network policy and independent security testing remain outstanding.
- No merge, NuGet publication, deployment, production migration or RockPedia integration was performed.


## PR #32 merged — 2026-12-16

- Owner explicitly authorized integration after exact-head CI #332 passed on PR head `46fd11e0ed74e4a0fd5133139c389ef1a68c3de6`.
- CI #332 (run [49691047284](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/49691047284)) completed successfully: PostgreSQL test containers initialized and shut down; Markdown relative-link verification, product .NET build/tests and Issuer Docker image build passed.
- PR #32 was merged into `master` using squash merge. Merge commit: `a357ea96de4f7c169f8fbc2b37f5e1f8b4ab0362`. GitHub confirms PR state closed and merged.
- Scope integrated: PostgreSQL-backed BFF EF sample/tests; multi-process refresh/session durability and crash/fencing coverage; bounded retention cleanup; readiness and safe observability; BFF operational runbooks and partial static security review.
- This merge does not constitute production approval. Consumer-owned schema/index migrations, cleanup scheduling/retention, production backup/restore drills and RPO/RTO, telemetry/exporters/alerts, endpoint/network policy, proxy/TLS/security-header review, dependency vulnerability review and independent security testing remain outstanding.
- No NuGet publication, deployment, production migration or RockPedia integration was performed. PR #29 and #30 were not changed by this merge; verify their live status before any lifecycle action.


## Issuer Back-Channel Logout delivery design proposal — 2026-12-17

- Added `docs/architecture/backchannel-logout-delivery-design.md` on branch `docs/backchannel-logout-delivery-design`. This is an engineering proposal only; it does not authorize schema, migrations, implementation, deployment or production operation.
- It refines owner-approved decisions 9E/9F and 11D/11E: atomic central revocation + durable delivery intent, at-least-once bounded retry, consumer durable acknowledgement/idempotency, mandatory OP `sid` for confidential BFF, one client audience per token, and one stable signed token encrypted for retries.
- Recommended flow: retain an authenticated-encrypted OP sid representation at session creation (current code stores only SessionIdHash); atomically fan out one delivery per affected client/OP-session pair; have a database-leased/fenced worker materialize and persist the exact encrypted signed Logout Token before the first send; reuse identical compact token/`jti` for every retry.
- The proposal explicitly separates protocol-specific `LogoutDelivery` from generic `SecurityOutboxEvent`, specifies delivery state invariants, safe HTTP/SSRF handling, response classification, dead-letter and operations gates, and multi-process/fan-out test scenarios.
- Open items remain open: physical model/migration, protected sid/key protector and recovery, retry/lease/retention/alert values, signing algorithm/token age/clock skew, HTTP classification details, subject-wide client eligibility and egress/DNS architecture. No constants or providers were silently selected.
- This proposal addresses the current implementation gaps recorded in PR #40 sections 4C/4D; PR #40 itself remains separate documentation reconciliation and unmerged.


- Follow-up refinement: automatic retry age must fit within the exact persisted Logout Token's accepted validity window. Do not mint a replacement `jti` for an already-sent token; expired deliveries require an explicit terminal/operator-reconciliation rule.


- Link correction: the BFF threat-model evidence is linked to its open PR #40 branch rather than a relative path that does not yet exist on master; the design PR remains independently reviewable before #40 merges.


- 2026-12-19 reconciliation on PR #45: `docs/architecture/backchannel-logout-delivery-design.md` now includes section 6.1 aligning its client eligibility gate with PR #40 section 12. Recommended default-deny, explicit administrator approval of the exact endpoint, receiver-contract verification, revalidation at enqueue/dispatch, initial confidential-BFF-only scope, and no subject-wide delivery in the initial scope. This remains a recommendation for owner decision; no schema, fields, migrations, UI, discovery flags or product code were added.


## PR #45 exact-head validation — 2026-12-19

- Workflow `Validate master`, run [#50490455499](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/50490455499), completed successfully on exact PR HEAD `5d08168befc939bf3c5fc9721e453df90ddc1500` (branch `docs/backchannel-logout-delivery-design`). Required `validate` job passed Markdown link validation, product .NET build/tests, Issuer Docker image build and container cleanup.
- This validates the current documentation proposal and existing product build/tests; it does not implement or validate a Back-Channel Logout sender, approve the proposed eligibility policy, authorize schema/migrations, or establish production readiness. PR #45 remains open and unmerged.


- 2026-12-19 PR #45 protocol refinement: aligned Logout Token and HTTP response/retry guidance with the current OpenID Connect Back-Channel Logout 1.0 incorporating errata set 1. `exp` is REQUIRED; short expiration is RECOMMENDED, preferably at most two minutes in the future. Only HTTP 200/204 count as success (not arbitrary 2xx/202); HTTP 400 is terminal for that request; network/timeouts/408/429/5xx are bounded retry candidates; redirects and other 4xx are terminal by default. Immutable-token retries must stop before `exp`, accounting for agreed clock skew. `typ=logout+jwt` is recommended, while mandatory enforcement remains a profile choice. These are documented recommendations; exact skew/retry constants and key decisions remain open. No product code/schema/migration changed.


- 2026-12-19 PR #45 signing-key rollover analysis: master currently configures one `SigningCertificatePath` and registers one signing certificate; no automatic rotation lifecycle is present. Current ID Token and access-token lifetimes are five minutes, so verification-key retention must account for all signed token types, not only the recommended Logout Token maximum expiry of two minutes. OpenIddict supports multiple signing certificates and prefers the X.509 certificate with furthest `NotAfter`, but this is not automatic rotation or proof of a publish-only pre-activation window. PR #45 now documents requirements for JWKS availability, overlap, cache propagation, old public-key retention, queued-token `kid` continuity and separate compromise handling. No algorithm, cadence, KMS/HSM, schema or implementation was selected.


- 2026-12-19 PR #45 association boundary: documented that eligible client-to-OP-`sid` association must be durably committed before the ID Token response can be sent; if that persistence fails, eligible token issuance fails closed. A commit-before-response crash may leave an association for a token the RP never received, so receiver handling must be idempotent for already-absent sessions. Repeated issuance in the same OP session preserves the same `sid`; a new OP session gets a distinct one. OpenIddict 7.10.1 `ProcessSignInContext` remains a candidate hook from PR #40 source investigation, not implemented/independently validated. No physical relationship or hook is selected.


## PR #45 — endpoint approval and queued-delivery lifecycle — 2026-12-19

- Added section 6.2 to docs/architecture/backchannel-logout-delivery-design.md on exact endpoint approval, receiver verification freshness, endpoint/capability change, approval revocation, queued/in-flight work, destination safety and operator reconciliation.
- Recommended policy: approval binds to the exact client + normalized endpoint + session semantics + verified receiver profile; endpoint or capability changes invalidate prior verification. Existing queued items are not automatically retargeted to a replacement URI.
- Pending/retry-scheduled work is suppressed when eligibility is withdrawn; claimed work rechecks a configuration revision immediately before dispatch; already initiated HTTP requests cannot be recalled, so their outcome may be ambiguous and later retries to the revoked endpoint must stop. Already acknowledged delivery remains acknowledged.
- Clarified that successful connectivity is not receiver-contract verification, verification evidence needs freshness, and approval never replaces per-attempt DNS/connect-time anti-SSRF checks.
- These are recommendations for owner review only. No physical schema/state values, migrations, product code, sender/worker, automatic replay or production behavior were selected or implemented.


## PR #45 — BCL retention, audit, telemetry and alerting — 2026-12-19

- Added section 6.3 to docs/architecture/backchannel-logout-delivery-design.md.
- Applies existing logical-model retention decisions: two years for security/administrative audit evidence and one year for access logs. BCL approval, verification, suppression, attempts, acknowledgements, retries, dead-letter and operator decisions are security/administrative audit events.
- Separates encrypted Logout Token delivery material from audit evidence. Retain protected payload only while delivery/recovery remains valid under owner decision 11D; remove after acknowledgement or explicit terminal closure/expired unrecoverable state, while retaining minimized audit evidence for the established period.
- Defines privacy-safe, low-cardinality aggregate telemetry and alert conditions for queue aging, dead-letter, expiry, ambiguous outcomes, retry spikes, worker/lease failure, endpoint eligibility, key/clock issues, SSRF rejection and audit persistence failure.
- Numeric SLOs, thresholds, paging, channels, reconciliation ownership, tamper-evidence and production exporter setup remain open owner/operator decisions. No schema, migrations, product code, sender/worker, retention-period change or production behavior was implemented.


## PR #45 follow-up — BCL operational recovery — 2026-12-19

- Documentation-only branch `docs/bcl-operational-recovery`, based on PR #45 exact-head CI-validated commit `6d642ca9e02cfd2c59c4dc3cce35fa2aaa56d61d`.
- Added proposed section 6.4 to the BCL delivery design: distinguish authoritative transactional audit from external telemetry/export; fail closed for administrative approval/configuration/recovery writes when authoritative audit cannot commit; preserve atomic central revocation + delivery-intent fan-out; require durable dispatch evidence before HTTP; treat post-send acknowledgement persistence failure as ambiguous.
- Prolonged outage: retry only within the immutable token validity window, while retry budget and endpoint eligibility remain valid; expired tokens and exhausted/terminal deliveries stop automatic processing. No silent expiry extension or replacement `jti`.
- Dead-letter/manual recovery classifies terminal protocol response, expiry/budget exhaustion, endpoint withdrawal/change, ambiguous in-flight outcome and audit persistence failure. Operator decisions require append-only evidence; no automatic endpoint retargeting.
- A new Logout Token generation is not authorized as a retry. Any future recovery generation needs a separate owner-approved policy for authority, ambiguous prior delivery, receiver idempotency across generations, endpoint approval, audit linkage and cleanup.
- No physical schema, mappings, migrations, product code, sender/worker, retry constants, production controls or deployment were changed. PR #45 remains open/unmerged; this is a separate documentation branch awaiting review.


- Consistency note added to PR #56 section 6.4: logical persistence decision 11D requires the stable signed Logout Token to remain encrypted until delivery completes, while proposed section 6.3 describes cleanup after acknowledgement/terminal closure/expiry. The meaning of "delivery completes" for dead-letter, closure and expiry is not yet decided. The document now blocks implementation of automatic payload cleanup until the owner reconciles this lifecycle; tests must guard against premature deletion. No implementation or retention decision changed.


- PR #56 section 6.5 records the remaining owner decisions before BCL implementation: what counts as durable/manual delivery success, ambiguous request reconciliation ownership, bounded retry/backoff/Retry-After, clock-skew and expiry margin, SLO/escalation, endpoint revocation race, acceptable manual acknowledgement evidence, reconciliation of decision 11D payload retention, authorization for a new token generation and key/certificate outage recovery. Safety constraints remain in force; no operational values, physical model or implementation are approved.

- PR #56 section 6.6 cross-checks owner-approved logical persistence decisions 11D–11F against the BCL delivery proposal. It clarifies that 11E requires central revocation, RevocationEvent and the complete delivery-intent set to commit atomically, while token signing/materialization may occur asynchronously only after durable intent and before first HTTP send. Network delivery and telemetry never gate or roll back central revocation.
- The same reconciliation confirms 11D's exact signed token and stable jti must be encrypted before first send and reused unchanged on retries. The logical phrase “until delivery completes” does not define cleanup after acknowledgement/dead-letter/expiry/operator closure; automatic payload deletion remains unauthorized pending owner decision. 11F audit history (2-year security/admin; 1-year access logs) is distinct from encrypted delivery payload and aggregate telemetry.
- PR #56 remains documentation-only and draft/open. No schema, ORM mapping, migration, product code, sender/worker, retry constants, cleanup behavior or production operation was authorized.

- PR #56 CI investigation (2026-12-19): current head `ae2a17f810388931aac1b872828abf96b146d1e9` has no pull_request or push workflow runs, no check-runs and no commit statuses. The branch's `.github/workflows/validate-master.yml` is filtered to pull requests targeting `master`, pushes to `master`, or manual `workflow_dispatch`; PR #56 targets `docs/backchannel-logout-delivery-design`, so the absence of CI is explained by the workflow filter, not a passing result. No workflow-dispatch action is exposed by the connected GitHub tools. Do not claim current-head CI passed; do not retarget the stacked PR or change workflow policy without a deliberate decision.


## PR #56 — receiver compatibility and issuer conformance — 2026-12-19

- Added section 6.7 to the BCL delivery proposal after source-checking the current BFF receiver and issuer implementation on master.
- Receiver contract: one form `logout_token`; issuer/audience/signature/algorithm/lifetime validation; required `typ=logout+jwt`, `jti`, `iat`, event, no nonce and mandatory `sid`; optional `sub` consistency; 30-second clock skew; five-minute maximum `iat` age; actual JWT `exp` also enforced; durable replay/session invalidation precedes HTTP 200.
- Sender must stop before the earliest of actual token expiry, receiver age horizon, endpoint eligibility/revocation or approved retry budget. OIDC's recommended short expiry (preferably <=2 minutes) is stricter than the receiver's five-minute maximum age. The receiver's maximum age is not a token-lifetime recommendation.
- Current issuer gaps are explicit: only sid hash is stored server-side; no durable session/client association; pending rows use internal OpSession GUID instead of OIDC sid; app-only enqueue lacks the proposed eligibility/approval gate; sign-out-everywhere enqueues per grant using only the initiating session instead of all affected session/client pairs; and OpenIddict token revocation occurs after the domain DbContext save, so cross-boundary atomicity must not be assumed.
- These are source conformance gaps, not changes to decisions 11D–11F. Documentation only; no schema, migration, product code, worker, retry policy, cleanup, discovery flag, deployment or production behavior changed. PR #56 remains open/draft/unmerged.


- Additional PR #56 source inventory: the current admin client-block path revokes domain grants/families and records a RevocationEvent/audit event but does not enqueue LogoutDelivery rows; the reviewed issuer AdminEndpoints/ProviderEndpoints do not implement ExternalIdentity unlink/disable operations with dependent-session notification or a provider-disable fan-out action. Existing user app/everywhere logout enqueue is therefore not a complete revocation-trigger-to-delivery mechanism. A complete trigger inventory and exact client/session fan-out/transaction proof remain pre-implementation gates. This is a source gap, not an approved new policy; no product code or schema changed.


- PR #56 section 6.8 adds a source-pinned revocation-trigger matrix against the decided consumer revocation contract and account security lifecycle policy. It distinguishes implemented app logout/everywhere, client block and provider disable from missing account suspend/close, identity unlink/disable, provider-dependent session revocation, session-expiry delivery and direct admin session revoke flows. It also records login replacement revoking a prior session without a corresponding delivery intent, refresh replay's family-only scope, and consumer-local logout correctly excluded from notification-to-self. Required next artifact is a command-by-command affected-set/provenance/transaction/idempotency inventory. Current Account identity links must not be used as a substitute for historical authentication-event dependencies. No new semantics or implementation approved.


- PR #56 section 6.9 adds command-level transaction/consistency analysis. It corrects the earlier inventory: the provider-disable endpoint does exist via `ProviderStateAsync`, but it does not revoke sessions authenticated through that provider or enqueue BCL intents. Account suspend/close and ExternalIdentity unlink/disable remain policy-defined but no command was found in reviewed issuer endpoints. The matrix covers app logout, sign-out-everywhere, client block, provider disable, identity/account revocation, admin-role removal, refresh replay, login session replacement and idle/absolute expiry. It distinguishes domain transaction from OpenIddict manager operations and requires immutable AuthenticationEventDependency provenance, exact affected sets, append-only evidence, idempotency and failure recovery. No new policy or implementation authorized.


- PR #56 section 6.10 records concurrency windows from current issuer source. PostgreSQL xmin optimistic concurrency detects stale updates to the same entity but does not serialize multi-row affected-set queries or prevent phantom sessions/grants. RP logout domain changes share one SaveChanges transaction, while reads and later OpenIddict manager revocation are outside that explicit boundary. Provider callback has a relational transaction, but provider eligibility is not re-read inside it after external exchange. Delivery dedup keys include a fresh RevocationEvent ID and therefore do not provide command-level idempotency. Race matrix covers duplicate logout, app logout vs global logout, sign-out-everywhere vs new sessions/grants, client block vs authorize/token issuance, provider disable vs callback, identity change vs callback, multi-replica callback replay, parallel same-browser sign-in, refresh rotation vs revocation, and sender vs endpoint approval withdrawal. Adds eight invariants and minimum PostgreSQL multi-process/barrier tests. No locking/isolation/schema/implementation choice is made.


- PR #56 section 6.11 (2026-12-19) adds a conceptual cross-store consistency/recovery model separating: (A) atomic authoritative domain revocation + RevocationEvent + append-only audit + complete BCL intent fan-out under logical decision 11E; (B) independently recoverable, idempotent OpenIddict protocol-artifact convergence under 11C; and (C) asynchronous at-least-once RP BCL delivery with immutable encrypted token/jti persisted before first send under 11D. It maps pre/post-domain-commit, partial OpenIddict mutation, incomplete intent detection, token materialization, dispatch ambiguity, lost acknowledgement and endpoint-withdrawal windows. Candidate pattern: durable OpenIddict reconciliation work, separate BCL worker, lease/fencing, append-only attempt evidence and a reconciliation view that reports the three outcomes separately. No physical schema, mechanism, retry/retention choice, product code or implementation is approved; 11D payload cleanup remains unresolved.


- PR #56 section 6.12 (2026-12-20) source review pinned OpenIddict EF Core 7.10.1 and corrected the interpretation of 6.11: OpenIddict and domain have separate logical ownership but share the same scoped AuthGatewayDbContext and relational database. OpenIddict's EF adapter receives that context and token-store updates call SaveChangesAsync on it, so an explicit transaction could potentially cover both domain and OpenIddict token revocation. Current handlers do not: they commit domain writes first, then enumerate/update token entries in later saves.
- Authorization storage is disabled while token storage remains enabled; ClientGrant/RefreshTokenFamily have no OpenIddict token IDs and OpSession stores only sid hash. OpenIddict 7.10.1 FindBySubjectAsync filters only subject, not status/type; GetPayloadAsync returns stored payload; current session matching uses unsafe substring Contains. The subject-list manager cache is in-process and not cross-replica invalidated. TryRevokeAsync returns false on concurrency/nonfatal errors, but current logout/client-block loops ignore the result.
- Current refresh-replay path revokes one domain RefreshTokenFamily but invokes OpenIddict revocation for all token entries for the same subject/client with no sid filter, potentially affecting other OP sessions. This scope discrepancy requires policy resolution.
- Section 6.12 recommends testing a single explicit domain + OpenIddict transaction first, with cache bypass/complete enumeration and strict handling of false TryRevoke results; durable event-scoped reconciliation remains fallback only if atomicity cannot be proven. No tests were run and no code/config/schema/migration/implementation was changed.

## PostgreSQL/OpenIddict two-session token-scope evidence — 2026-12-20

- Draft PR #59 (`test/issuer-openiddict-postgres-atomicity`) exact head `6f869ac3dd7293e5d8fafc6619ce3931b716688e` passed GitHub Actions workflow #527 (run `50677394659`): Markdown link validation, Release build/tests, Issuer **57/57**, BFF **32/32**, BFF PostgreSQL **24/24**, issuer Docker image build. PR #59 remains open/draft/unmerged; evidence is test-only and is not integrated into master.
- The real PostgreSQL two-browser test confirms refresh replay for session one revokes OpenIddict token entries across both sessions for the same subject/client. Session two's domain refresh family remains Active, but its refresh request fails and its access token is rejected by UserInfo. This is cross-session over-revocation by the current subject+client OpenIddict token revocation path.
- The app-only logout two-browser test confirms the opposite gap: only the target domain refresh family is revoked; both OP sessions remain Active; default OpenIddict access/identity/refresh token entries for both sessions remain Valid because persisted payload is null. The target refresh request is rejected by the domain family, the other session's refresh succeeds, but both access JWTs (including the target session's) remain accepted by UserInfo. This is session-specific under-revocation of the target access token.
- Both findings are recorded in issue #61 and in PR #56 design section 6.12.14. They characterize current behavior; they do not select token/session association, token format, resource-server validation, revocation policy, or implementation.
- The OpenIddict cache is scoped, not process-wide: stale entity/subject enumeration can persist within a long-lived DI scope, while a fresh scope observes committed PostgreSQL state. Do not describe this as a process-wide cache or cross-replica cache invalidation defect.
- Fresh PostgreSQL migration failure remains separately tracked by issue #60. PR #59's token-flow harness uses the current EF model and synthetic migration-history rows to isolate runtime behavior; it does not validate the migration chain.
- No Issuer runtime code, token/reference-token option, validation behavior, cache configuration, schema, migration, association, reconciler, worker, retry policy, deployment or production operation was changed.
