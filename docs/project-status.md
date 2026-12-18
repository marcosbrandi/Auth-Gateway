# Auth-Gateway — Project Status

**Last updated:** 2026-12-16

## Slice 5 (BFF package) implemented and merged into master — 2026-12-15

- Slice 4 (PR #25) was merged into `master` on 2026-12-13 with the owner's authorization (merge commit `8e43239d`, branch kept; the slice-4 section below saying merge requires authorization is superseded). Owner then chose slice 5 as proposed: the BFF package. Branch `feat/bff-slice5` from master `8e43239d`, fresh code in English, nothing copied from the POC.
- Merge state: PR #27 was squash-merged first (`1c6e076ea7cc4e8721e355ac61cc9fd6bdf7471a`), followed by PR #26 (`2df7218bb936cfa8009cbe4b6d9340c1a11bb902`); `master` now contains the BFF implementation. The post-merge workflow #129 (run `49577735868`) passed on that exact `master` SHA, including Release build, 22/22 BFF tests, 50/50 issuer tests and issuer Docker image build. PR #28 is a documentation reconciliation PR; its exact-head workflow #130 (run `49577893657`) also passed, but PR #28 remains open pending explicit merge authorization.
- `AuthGateway.Bff` (item 10A boundary, no `.Core`/`.Abstractions` split): OIDC Authorization Code + PKCE against the real issuer, frozen hook signatures exactly as section 12.4 of the BFF public API contract, pre-session provisioning with denial issuing no ticket/cookie, explicit session-bound one-time linking preserving the original local session (BFF generates/holds the transaction token, hash-only, consumed once; consumer completes by binding+identity), endpoints login/session/csrf/logout/link/backchannel-logout under a configurable prefix, minimal session DTO (authenticated + local user id only), local-first logout, fail-closed configuration (HTTPS authority, credential, persistent Data Protection key ring and durable store mandatory outside Development; in-memory store Development/test only and refused at startup elsewhere).
- Durable session custody (item 9): cookie carries only a high-entropy opaque handle (SHA-256 hash at rest); ticket payload (claims + saved tokens) Data-Protection-protected in the consumer's own database via `AuthGateway.Bff.EntityFrameworkCore` (dedicated context/tables, consumer provisions schema/migrations, no automatic production migration); client/issuer/subject binding rechecked on retrieve/renew; idle/absolute ceilings enforced at persistence; refresh only with granted `offline_access`, coordinated by distributed lease + fencing with conditional commit, ambiguous/rejected refresh revokes the local session instead of replaying the consumed token; no offline grant means silent-SSO re-challenge, never a refresh replay.
- Back-Channel Logout receiver: Logout Token validated against discovery/JWKS (issuer, audience = client, lifetime, asymmetric algorithms), required `typ=logout+jwt`, required `iat` with bounded age/future skew, empty backchannel-logout event object, nonce rejected, `jti` replay protection, and mandatory `sid` for this confidential-client package. Replay recording and issuer/client/sid/optional-subject revocation are atomic; duplicate valid deliveries are idempotent. Unknown signing keys request metadata refresh and return retryable 503. Issuer-side delivery/outbox remains the next slice.
- Compiled consumer example in `samples/AuthGateway.Bff.Sample`; tests in `tests/AuthGateway.Bff.Tests` cover the real issuer flow (login/session/csrf/logout, durable session across consumer restart on shared EF store + key ring with no JWT plaintext at rest, refresh rotation under lease, linking preserving the original cookie, denied provisioning issuing no session, BCL revoke + replay rejection, production fail-closed). The integrated code is not yet a published NuGet package; no `AuthGateway.Templates` package or deployment exists. RockPedia has not adopted this package. CI is green, but production readiness is not established: PostgreSQL/two-instance concurrency and crash-boundary validation, Data Protection certificate rollover/multiple-certificate decryption, key-ring backup/restore, retention/cleanup and monitoring remain open. Issuer-side durable Back-Channel Logout delivery remains a later slice.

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
- Tests: issuer slice tests cover end-to-end OIDC flows and security boundaries. BFF Slice 5 currently adds a compiled consumer sample and 19 BFF tests covering durable sessions, refresh, linking, strict Back-Channel Logout, replay/idempotency, key rollover, idle expiry, lease fencing and EF persistence. The candidate remains under PR review; no package publication or production deployment. Merge requires separate owner authorization.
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

Owner decision (2026-12-12, item 12, last of the Proposed-contracts review queue): **ADR-005 (hosting/deployment) stays Proposed until the joint final phase** across Auth-Gateway, Rockpedia and AI-Gateway, when HML/PRD hosting, domains, budget, proxy/TLS/registry and CI/CD are decided together after application construction. The VPS + Docker Compose + Nginx + GHCR material ([ADR-005](decisions/ADR-005-hosting-and-deployment.md), [operations reference](operations/hosting-and-deployment.md)) is a **non-binding working reference** only — no vendor/region/size/hostname, database placement, key/secret/TLS mechanism, backup/RPO/RTO, monitoring or availability decision, and no deployment authorized.

Queue closure summary: items 1–11 decided and registered (ADR-003 OIDC core, OpenIddict selected, SPA credentialing, token/session lifecycle, client registration, registration/access, dynamic providers with ADR-006 Accepted, account/linking security, BFF durable session/refresh/logout with its ADR Accepted, BFF API principles + hook signatures frozen on compiled-sample CI #239 evidence, logical persistence model); item 12 deferred as above. ADRs **Accepted**: 001, 002, 003, 004, 006, 007 and the BFF durable-session ADR; ADR-005 **Proposed**. Remaining gates, none authorized by this closure: product implementation and its first slice, physical schema/migrations, BFF package, browser linking-callback proof, durable session store, master PR CI/required checks/CODEOWNERS, key protection/rotation, rate limiting, NuGet lockfiles, real-provider exercise, conformance/security review, and joint HML/PRD. Next decision is the owner's: whether and how to authorize a first implementation slice.

## Logical persistence model decided (item 11); item 12 last — 2026-12-12

Owner decisions (2026-12-12, item 11 of the Proposed-contracts review queue): aggregate inventory/invariants approved as proposed (which facts exist, not tables/migrations) (11A); single logical grant per user+client with separate refresh families per OP session/resource, superseding the older grant-per-session/resource proposal (11B); OpenIddict owns protocol artifacts only, Auth-Gateway owns account/identity/session/grant/consent/revocation/audit aggregates, no duplicated state (11C); codes/refresh as keyed hashes only, client secret as verifier only, provider secrets write-only encrypted, signing keys outside the database, stable signed Logout Token persisted encrypted for retries (11D); transaction invariants as proposed (one Account on concurrent first sign-in, one code-redemption winner, atomic refresh rotation, unlink revoking + enqueueing atomically, revocation + outbox atomic) (11E); append-only immutable audit and step-up assurance bound to its identity/provider evidence, failing closed on revocation (11F) ([logical persistence model](architecture/logical-persistence-model.md)). No physical schema/migration/implementation authorized. Remaining queue: item 12 (ADR-005/hosting) last; joint HML/PRD deferred to the final phase.

## BFF hook signatures frozen; item 11 next — 2026-12-12

The owner-authorized compiled consumer sample ran as an isolated POC (PRs #16/#17 into `poc/openiddict-dotnet11`, master untouched; CI #239 green on exact SHA `3210693a`, including the 15 sample hook tests). Owner decision (2026-12-12): **freeze only the hook signatures** — `ILocalIdentityProvisioner.ResolveOrProvisionAsync` (`LocalIdentityResolution`, closed `LocalIdentityDenial` enum plus optional detail), `AuthGatewayExternalIdentity` without email, `SessionId` as the Auth-Gateway `sid`, opaque string `LocalUserId`, `IAccountLinkingService.BeginAsync`/`CompleteAsync` with typed outcomes and the linking token never exposed ([public API contract](architecture/bff-public-api-contract.md) section 12.4, [reusable consumer integration](architecture/reusable-consumer-integration.md)). Options, DTO, registration and routes stay unfrozen until the browser linking-callback proof and the durable session store. No package/schema/deployment authorized. Remaining queue: item 11 (logical persistence model), then item 12 (ADR-005/hosting).

## BFF public API + Blazor principles decided (item 10) — 2026-12-12

Owner path (2026-12-12, item 10 of the Proposed-contracts review queue): **principles first, compiled sample later**. `AuthGateway.Bff` + optional EF adapter + `AuthGateway.Templates`, no `.Core`/`.Abstractions`/`.AspNetCore` split in the first iteration (10A); login/session/csrf/logout endpoints, minimal session DTO with no tokens, raw claims, roles or permissions, consumer-owned display projection (10B); fail-closed configuration, production refusing to start without credential, durable store and persistent keys, secrets server-only (10C); narrow extensibility, raw framework options not the primary API, no hook disabling PKCE/state/nonce/issuer-audience validation/secure cookie/antiforgery (10D); Blazor same-origin baseline, no custom JavaScript, CSRF token in memory only, same-site only later with exact CORS and tests, cross-site third-party cookies out (10E); hook invariants — pre-session provisioning before ticket/cookie with denial issuing no session, one-time linking bound to current local user/session preserving the original session with no new cookie, email never links, names/types unfrozen (10F) ([public API contract](architecture/bff-public-api-contract.md), [reusable consumer integration](architecture/reusable-consumer-integration.md), [Blazor WASM integration](architecture/bff-blazor-wasm-integration.md)). Principles closed; exact signatures depend on the compiled consumer sample. No sample, package or implementation is authorized. ~2 decision blocks remain (logical persistence model, ADR-005/hosting) plus the sample decision.

## BFF durable session/refresh/logout decided (item 9) — 2026-12-12

Owner decisions (2026-12-12, item 9 of the Proposed-contracts review queue): dedicated BFF persistence in the consumer-owned database/schema (own context, session/lease/replay tables; consumer owns provisioning/migrations; no automatic production migration); opaque handle hash-only, Data Protection payload protection, durable consumer key ring shared only by its replicas, key loss fails closed with reauthentication including restore without compatible keys; distributed lease/fencing with conditional commit, revocation/expiry win, expired lease never authorizes token reuse, ambiguous refresh means reauthentication, no custom idempotency extension; local idle/absolute within the central ceiling, bounded batch cleanup, short retention then purge; one consolidated logout/revocation contract (consumer + issuer halves) — Back-Channel Logout with mandatory `sid` for confidential BFF clients, durable at-least-once outbox/retry, acknowledgement only after durable local invalidation, central revocation proceeds during consumer outage; local-first RP-Initiated Logout, refresh token revoked on logout, short-lived Logout Token with restricted algorithms, bounded replay retention. The [durable-session ADR](architecture/adr-bff-durable-session-and-refresh-coordination.md) is **Accepted** ([store](architecture/bff-durable-session-store.md), [refresh](architecture/bff-refresh-protocol-integration.md), [logout consumer half](architecture/bff-logout-protocol-integration.md), [revocation issuer half](architecture/consumer-logout-and-revocation-contract.md)). Exact schema/values/providers remain Proposed. No implementation is authorized. ~3 decision blocks remain, next BFF public API + Blazor (item 10).

## Account/linking security decided (item 8) — 2026-12-12

Owner decisions (2026-12-12, item 8 of the Proposed-contracts review queue): step-up reauthentication at most 5 minutes old for critical actions (link/unlink, recovery, role change, critical configuration); revocation proportional to the event (unlink: only dependent sessions/grants; suspension: everything; Administrator-role removal: administrative sessions; compromised provider: its sessions); 1-year non-authenticating tombstone, re-link only to the same Account with fresh proof, different Account only via controlled process; recovery ladder (another linked identity, single-use recovery codes, controlled support with dual control/delay/audit as last resort, last-administrator break-glass); append-only minimized audit without secrets, security/administration events 2 years and access logs 1 year then purge/anonymization; first-administrator bootstrap by one-time out-of-band installation secret (single-use, expiring, dead after completion; email only a locator); allowlisted profile claims without re-keying identity or granting roles, `auth_time`/`amr`/`acr` only from a configured-trust provider, distinct subjects at one provider are distinct identities. The [account security lifecycle policy](architecture/account-security-lifecycle-policy.md) is the single policy; the account-linking documents are historical/invariant references. Remaining implementation details stay Proposed. No implementation is authorized. ~4 decision blocks remain, next BFF durable session/refresh/logout (item 9).

## Dynamic providers decided (item 7) — 2026-12-12

Owner decisions (2026-12-12, item 7 of the Proposed-contracts review queue): [ADR-006](decisions/ADR-006-dynamic-provider-registry.md) **Accepted** — data-driven provider registration in the Auth-Gateway UI over code-defined protocol adapters (new protocol = reviewed adapter code), no fixed initial provider set (enabled providers are a usage decision); only administrators create/test/enable/disable global provider instances, client managers only manage their client's allowlist; provider secrets write-only, encrypted at rest, rotatable, test before enabling, anti-SSRF issuer/discovery validation, disabling blocks new sign-ins without deleting linked identities, deletion only without linked identities otherwise tombstone; hosted login default, optional Blazor component only presents/initiates with no provider parameters; user manages own methods, effective availability = global ∩ client ∩ user; consumer wizard saves the server-side allowlist and generates a JSON snippet that only narrows presentation, never grants access ([dynamic provider administration](architecture/dynamic-provider-administration.md), [hosted login](architecture/hosted-login-experience.md), [user preferences](architecture/user-provider-preferences.md), [wizard](architecture/consumer-provider-setup-wizard.md)). Remaining operational/package details stay Proposed. No implementation is authorized. ~5 decision blocks remain, next account/linking security (item 8).

## Registration/access decided (item 6) — 2026-12-12

Owner decisions (2026-12-12, item 6 of the Proposed-contracts review queue): administration portal restrictive, no public signup, only designated/invited administrators (REG-04); per-client access policy (open, invitation-only or assigned-only), no automatic access to closed clients (REG-01/06); invitations client-bound, single-use, expiring, hashed, issuable by Administrator or responsible Client Manager (REG-05/07); layered anti-abuse without closing registration (rate limits, provider/email verification where applicable, new-account quarantine); emergency switch to stop new registrations in an incident without disabling existing Accounts (REG-09); email domain never proves identity/authorization (REG-08) ([registration policy](architecture/registration-and-client-access-policy.md)). Remaining operational details stay Proposed. No implementation is authorized. ~6 decision blocks remain, next dynamic providers (item 7).

## Client registration decided (item 5) — 2026-12-12

Owner decisions (2026-12-12, item 5 of the Proposed-contracts review queue): new client by request + administrator approval in the Auth-Gateway UI; limited Client Manager delegation (metadata and own provider allowlist; redirect URIs, scopes, credentials and suspension/block administrator-only); anti-SSRF destination governance (exact HTTPS allowlists, no wildcard; `backchannel_logout_uri` HTTPS-only with private/metadata IP blocking, anti DNS-rebinding, no redirect following); confidential-client secret generated by Auth-Gateway, shown once, hash-only, assisted rotation with short overlap, `private_key_jwt` optional, mTLS out for now; closed client types (confidential BFF, credentialed SPA, service/machine), one registration per environment with separate credentials, suspension/block revoking grants and refresh and notifying the responsible manager, audit of creation/approval/change/rotation/block ([client registration policy](architecture/oidc-client-registration-policy.md)). Still Proposed: CLI-06 grant types, CLI-08 scope/audience details, CLI-12 domain verification, fine-grained SPA conditions. No implementation is authorized. ~7 decision blocks remain, next remaining registration/access (item 6).

## Token/session lifecycle decided (item 4) — 2026-12-12

Owner decisions (2026-12-12, item 4 of the Proposed-contracts review queue): SSO reuse with independent access/provider checks and fresh authentication when the provider is not accepted by the requesting client; consent only for sensitive scopes, remembered and revocable; single grant per user+client; central session 8h idle / 7d absolute; local session consumer-defined up to the central ceiling; JWT access token of 5 minutes (residual validity until expiry); code 2 minutes single-use; atomic refresh rotation, single-flight, no grace window, lost response means reauthentication; `offline_access` off by default (credentialed client only, sensitive scope with consent); "sign out" leaves only that app, sign-out-everywhere is an explicit option (Back-Channel Logout, confirmation/antiforgery); unlink/disable revokes dependent sessions; step-up preserves `sid` with an immutable event ([lifecycle](architecture/oidc-authentication-authorization-lifecycle.md), [token/session contract](architecture/oidc-token-session-contract.md)). No implementation is authorized. ~8 decision blocks remain, next client registration (item 5).

## SPA client credentialing decided — 2026-12-12

Owner decision (2026-12-12, item 3 of the Proposed-contracts review queue): the confidential consumer-owned BFF remains the standard browser pattern; a browser SPA (public) client may exist only if registered and credentialed through the Auth-Gateway's own client registration/credentialing UI, an administrator can block a credentialed SPA client (revoking its access), and an SPA without credentialing does not authenticate ([browser client integration](architecture/browser-client-integration.md), [client registration policy](architecture/oidc-client-registration-policy.md)). Minimum derived requirements: active/blocked client state, issuer-side enforcement, audit trail of credentialing/blocking. Building the UI is future implementation, not authorized now; fine-grained SPA conditions remain Proposed/gated for following items (notably item 5). ~9 decision blocks remain, next token/session lifecycle (item 4).

## Issuer library selected: OpenIddict — 2026-12-12

Owner decision (2026-12-12, item 2 of the Proposed-contracts review queue): **OpenIddict (7.x line, minimum 7.10.1, Apache-2.0) is the selected issuer library** ([evaluation](architecture/dotnet-oidc-library-evaluation.md)). OP session, Back-Channel Logout and lifecycle are Auth-Gateway responsibilities (own extension, as proven in the POC). Duende IdentityServer is discarded; reopening it requires explicit owner approval of cost. The selection authorizes no production package, schema, implementation or deployment; ~10 decision blocks remained after item 2 (item 3 was decided on 2026-12-12: SPA credentialing, see above).

## ADR-003 core accepted — 2026-12-12

Owner decision (2026-12-12, item 1 of the Proposed-contracts review queue): the [ADR-003](decisions/ADR-003-oidc-protocol-and-client-flow.md) core is **Accepted** — OIDC provider, central hosted login, Authorization Code + PKCE (S256) including confidential BFF clients, confidential consumer-owned BFF as the standard browser pattern, per-client provider allowlist enforced server-side, exact redirect/post-logout URIs, public discovery/JWKS, ID Token for the client, Access Token with explicit audience, local consumer roles/permissions. Enabled upstream providers are a usage decision; no initial provider set is fixed. The ADR "Not decided" list (token format/lifetimes, refresh, sessions, logout, cookies/CSRF/CORS, consent, client authentication; library selection was decided on 2026-12-12, see above) and the remaining decision blocks stay open; no implementation, schema, packages or deployment is authorized. The audit "fix now" block was completed on 2026-12-12 (PR #4 merged, CI #237 green; PR #5 merged; `poc protection` ruleset; private vulnerability reporting enabled), superseding the stale section below.

## Security audit "fix now" block — execution status 2026-12-12 (superseded by the section above)

- Owner authorized executing the audit "fix now" block on 2026-12-12. POC hardening is in PR [#4](https://github.com/marcosbrandi/Auth-Gateway/pull/4) (`fix/poc-security-hardening` -> `poc/openiddict-dotnet11`, head `58d2d98a`): issuer fail-fast outside Development, `.local` redirect/post-logout URIs removed from the client seed, BFF security headers and `no-store` on `/bff/session`/`/bff/csrf`, redacted browser-test diagnostics, Microsoft packages/SDK on the 11.0.1 servicing line (SDK 11.0.101; Npgsql EF provider remains 11.0.0, no 11.0.1 published), and an explicit localhost-only AppHost warning in the POC README (Aspire does not guarantee loopback-only binding for fixed ports 7001-7006; diagnostics remain Development-only). Exact-head CI and merge of PR #4 are still pending: the POC workflow triggers only on push to `poc/openiddict-dotnet11` or manual `workflow_dispatch`, so a dispatch on the PR branch (or the post-merge push run) must be green before this is claimed validated.
- Repository hygiene in this change: `SECURITY.md`, issue/PR templates, `.github/dependabot.yml` (github-actions; NuGet entry deferred because Dependabot reads the default branch and the POC manifests do not exist on `master` yet), and `.gitignore` rules for `*.pfx`/`*.pem`/`*.key`/`.env.*`.
- Still pending settings/interface steps (not claimed done): POC workflow hygiene (`persist-credentials: false`, job timeouts, 7-day artifact retention, no container-log dumps) because the GitHub App lacks `workflows` permission; a ruleset protecting `poc/openiddict-dotnet11` against force-push/deletion; and enabling/verifying private vulnerability reporting. Merged branches (`foundation/identity-architecture`, `docs/add-mit-license`, `docs/post-merge-reconciliation`) were not deleted; that remains a separate owner decision.
- Remaining production gates, unchanged: master PR CI/required checks/CODEOWNERS (proposed, not imposed), logout CSRF/consent policy, BCL destination (SSRF) validation before dynamic client registration, production key protection/rotation, rate limiting, retention/operations, NuGet lockfiles, and approval of the Proposed ADRs/contracts. Confirming POC credentials were never reused outside the POC is the owner's item.

## PR #1 merged; security audit recorded — 2026-12-12

PR [#1](https://github.com/marcosbrandi/Auth-Gateway/pull/1) was merged into `master` on 2026-12-12 with the owner's explicit authorization (merge commit `ca0b31d1`); `foundation/identity-architecture` was kept as retained history and `master` is now the canonical architecture/documentation foundation (documentation only, no product code). The merge registered the proposed architecture; it did not approve ADRs 003/005/006 or the Proposed contracts, and it authorizes no production schema/migrations, package extraction/publication, deployment or HML/PRD decision. The POC remains isolated on `poc/openiddict-dotnet11` (Gate B closed, CI #236). Sections below describing PR #1 as open/Draft or awaiting a merge decision are historical and superseded.

A read-only security audit of the public repository (2026-12-12) found no real secret in the full Git history (682 commits, 872 blobs; only 3 distinct trivial POC/local-test credential values) and no critical/high vulnerability exploitable by an external party today. Conditional findings if the POC leaves localhost: the POC issuer lacks the BFF's environment fail-fast, and the AppHost exposes fixed ports with unauthenticated diagnostics probably beyond loopback. Medium hardening items: no CI/required checks/CODEOWNERS on `master` PRs, non-master branches apparently unprotected, Dependabot/CodeQL without POC-branch coverage, no `SECURITY.md`, POC logout CSRF/implicit consent, BCL destination (SSRF) validation to govern, and .NET 11.0.0 vs servicing 11.0.1. The audit's "fix now" block awaits the owner's separate authorization; no correction is claimed as applied.

## PR #1 conflict resolved; Gate B closed — 2026-12-12 (historical; PR #1 since merged)

The add/add conflict in `docs/architecture/credentials-account-administration.md` was resolved on `foundation/identity-architecture` by merging `master` (`1d0af52d`, merge commit `a713edc3`) and restoring this branch's evolved document version in full; the MIT `LICENSE` came in with the merge. PR #1 was then open/Draft and unmerged; it was merged later on 2026-12-12 (`ca0b31d1`). Proposed ADRs/contracts remain unapproved. Gate B is closed: POC CI [#236](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/49025284278) passed all jobs on exact head `4a17dbc6` (`poc/openiddict-dotnet11`, current head `508f8e18`). Sections below describing the conflict or an open Gate B are superseded.

## Pre-merge review corrections — 2026-12-12 (historical; PR #1 since merged)

A read-only pre-merge review of PR #1 found no technical blocker (documentation-only diff, coherent Accepted/Proposed statuses, explicit governance) and recommended punctual documentary corrections, applied in this update: the owner's open-registration decision (2026-12-12) is now registered, README/status/memory reflect Gate B closure on CI #236, volatile cross-repository snapshots were pruned (verify AI-Gateway/Rockpedia heads and CI live before any handoff instead of trusting dated snapshots), and the documentation indexes/link were fixed. PR #1 was then open/Draft awaiting the owner's merge decision; the owner authorized the merge on 2026-12-12 and the `foundation/identity-architecture` branch was kept. Gates that remain closed: ADRs 003/005/006 and the Proposed contracts are not accepted; no production schema/migrations, package extraction/publication, deployment or HML/PRD decision is authorized.

## Account-linking session preservation — 2026-12-12

The Proposed BFF contract now makes an additional security invariant explicit: successful account linking must preserve the original consumer-local session and must not replace its ticket or issue a new authenticated cookie for the newly linked central identity. Reauthentication as that identity is a separate user-initiated login. This is a contract requirement only; no implementation is claimed.

## Cross-repository snapshots pruned — 2026-12-12

Dated AI-Gateway PR/CI snapshots that previously lived here were removed because they go stale within hours and diverged between documents. Verify live branch heads, PR state and exact-SHA CI in each repository before any cross-repository handoff.

## POC browser gate — historical snapshot 2026-12-12 (superseded: Gate B closed on CI #236, see top)

The POC fix commit [f934fe2](https://github.com/marcosbrandi/Auth-Gateway/commit/f934fe252198211d2f6a0844500e930f8fcc5336) routes the dedicated browser BFF's server-to-server OIDC backchannel to the no-delay issuer replica while retaining the primary public authority for browser redirects. It addresses the CI #233 topology conflict: the primary issuer intentionally delays refresh responses by 50 seconds, while the BFF backchannel timeout is 30 seconds. The HTTP 400 on `/bff/logout` was the expected missing-CSRF rejection.

CI #234 on the fix commit failed before job steps were created; build and protocol jobs did not execute, Aspire smoke was skipped, and one failed-job rerun repeated the startup failure. No code or browser validation was obtained at that time. This was later resolved: after the repository became public, CI #236 passed all jobs including the real-browser test (Gate B closed).

## Handoff snapshot — 2026-12-12 (historical; Gate B statements superseded by CI #236)

The public `AuthGateway.Bff` contract remains **Proposed**. Review against AI-Gateway PR #30 identified two mandatory generic extension capabilities now documented in [BFF Public API Contract](architecture/bff-public-api-contract.md): (1) consumer-owned local identity resolution/provisioning after OIDC validation but before the BFF persists a ticket or issues a session cookie; and (2) explicit one-time account linking, bound to the existing consumer-local user and session, with protected challenge/callback handling. The BFF must not own consumer-local accounts, roles, permissions or account-linking policy. Exact signatures are intentionally open pending a compiled consumer sample.

The isolated POC's current code HEAD is [`f3c0fc9`](https://github.com/marcosbrandi/Auth-Gateway/commit/f3c0fc9860ea2f965d189ea1a1a81042eb6797c6). Workflow [#233](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/48303164794) passed the build and 26 protocol/security tests but failed the Aspire smoke in the real Chromium Blazor/BFF refresh scenario. Login/session rendering succeeded; the browser test timed out waiting for refresh completion. Gate B has since closed on CI #236; the 400 `/bff/logout` was the expected missing-CSRF rejection.

## Current state

`master` remains the canonical documentation and architecture foundation; it contains issuer slices 1–4, including the OpenIddict OIDC server, PostgreSQL persistence, upstream OIDC provider integration and credentialing portal. BFF Slice 5 is a compiled consumer package candidate on `feat/bff-slice5` / PR #26 and is not yet merged. The product uses .NET 11, Clean Architecture + Vertical Slices, Aspire and Docker. HML and PRD hosting decisions are deferred to a joint architecture across AI-Gateway, Auth-Gateway and RockPedia.

The first architecture extraction from AI-Gateway is recorded in [AI-Gateway Extraction](research/ai-gateway-extraction.md). The source PR #15 remains open and Draft; its implementation evidence must not be reported as merged or production-ready. Separately, an isolated OpenIddict/.NET 11 executable spike remains on `poc/openiddict-dotnet11`; it is evidence only and is not the production product branch.

## Completed

- [x] Accepted DEV baseline: .NET Aspire is mandatory for orchestration and Docker for application/infrastructure execution; integrated mode uses one PostgreSQL container with separate databases/users. The issuer AppHost and Docker image are implemented; integrated AppHost ownership across AI-Gateway, Auth-Gateway and RockPedia remains pending. See [ADR-007](decisions/ADR-007-docker-first-development.md).
- [x] Repository purpose and initial README.
- [x] Auth-Gateway versus consuming-application responsibility boundary.
- [x] Initial Google/GitHub provider direction.
- [x] Stable external identity principle (issuer + exact subject).
- [x] Consumer-owned local profiles and authorization.
- [x] Initial architecture and conceptual identity model.
- [x] AI-Gateway source extraction and reuse/exclusion assessment.
- [x] One-to-many Account–ExternalIdentity cardinality accepted: multiple external identities may be explicitly linked to one Account; no email-based auto-linking.
- [x] Account-linking lifecycle, accepted security invariants and open operational policies documented.
- [x] [Proposed Account Security Lifecycle Policy](architecture/account-security-lifecycle-policy.md) covering step-up, session/refresh-grant revocation, tombstones/re-linking, recovery, audit and provider profile refresh; all detailed decisions remain unapproved.
- [x] [Registration and Consumer Client Access Policy](architecture/registration-and-client-access-policy.md), separating central Account creation from per-client authorization; open registration via upstream providers decided by the owner on 2026-12-12 (enabled providers are a usage decision), while per-client access, anti-abuse and invitation details remain Proposed.
- [x] Browser client integration analysis: BFF, token-mediating backend and SPA options, informed by RFC 10017; same-origin, same-site sibling-subdomain and cross-site GitHub Pages hosting topologies compared.
- [x] [Proposed OIDC Token, Session and Logout Contract](architecture/oidc-token-session-contract.md), separating ID/access/refresh tokens, issuer and consumer sessions, client types, logout, revocation, claims, cookies and CSRF; all protocol choices remain unapproved.
- [x] [Proposed OIDC Client Registration and Delegated Management Policy](architecture/oidc-client-registration-policy.md), defining client types, redirect/origin controls, Client Manager delegation, scopes/audiences, credential rotation and suspension; all decisions remain unapproved.
- [x] Hosted login experience and per-client upstream provider policy proposal, using the standard OIDC authorization endpoint.
- [x] Reusable Blazor login component proposal, including a NuGet Razor Class Library, runtime provider discovery, consumer-selected per-client provider policy and no provider-specific component parameters.
- [x] Proposed reusable consumer integration architecture: `AuthGateway.Bff`, optional `AuthGateway.Bff.EntityFrameworkCore`, and consumer-oriented `AuthGateway.Templates`; each consumer owns its own BFF/session boundary. Package APIs, persistence contract and templates remain unimplemented and unapproved.
- [x] Reviewed the initial disposable BFF POC for extraction readiness; documented blockers, security gaps, reusable boundaries and staged extraction plan in [BFF POC Technical Review](architecture/bff-poc-extraction-review.md). A later implementation review of the isolated persistence/refresh POC is recorded at [BFF POC Implementation Review](https://github.com/marcosbrandi/Auth-Gateway/blob/poc/openiddict-dotnet11/poc/openiddict-dotnet11/docs/bff-poc-code-review.md). These are review/evidence records, not production-readiness approvals.
- [x] Drafted a proposed `AuthGateway.Bff` public API/configuration contract, endpoint DTOs, persistence boundaries and required test gates in [BFF Public API Contract](architecture/bff-public-api-contract.md); it is not implemented or approved.
- [x] Drafted a consumer-owned durable BFF session/ticket persistence model, including opaque handle hashing, protected ticket payloads, lifecycle metadata and refresh concurrency caveats in [BFF Durable Session Store](architecture/bff-durable-session-store.md); no schema or migration is approved.
- [x] Documented the proposed no-custom-JavaScript Blazor WebAssembly BFF integration, using the .NET 11 browser credential API, same-origin cookie flow, in-memory antiforgery token and full browser navigation in [Blazor WebAssembly BFF Integration](architecture/bff-blazor-wasm-integration.md); real-browser automation validated in the isolated POC (Gate B closed, CI #236).
- [x] Documented the proposed RP-Initiated Logout and OIDC Back-Channel Logout integration, including local-first revocation, client-scoped `sid`/`sub` matching and replay protection in [BFF Logout Protocol Integration](architecture/bff-logout-protocol-integration.md); RP-Initiated Logout has isolated POC evidence in CI #125. Back-Channel Logout is implemented and CI-validated in the isolated .NET 11 POC (CI #167, #168, #170 and networked multi-container CI #175); the separate API/issuer and BFF containers completed login, direct OP logout, HTTP Logout Token delivery and persisted session revocation. CI #179 additionally verifies session continuity and revocation across two separate BFF containers sharing the consumer-owned database and Data Protection key ring. Process-crash/failover across two issuer API processes and two BFF containers is now CI-validated; issuer browser authorization on a replica, remaining crash boundaries and other production gates remain open as detailed in [Back-Channel Logout POC Evidence](architecture/bff-backchannel-logout-poc-evidence.md).
- [x] Shared Clean Architecture + Vertical Slices + lightweight CQRS architecture decision and worked example.
- [x] Documentation-based OIDC server library evaluation; OpenIddict exercised in the POC and selected by the owner on 2026-12-12 (7.x, minimum 7.10.1).
- [x] Initial ADRs for responsibility, identity linking, OIDC direction and application architecture.
- [x] Future hosting/deployment reference documented (VPS, Docker, Nginx, private PostgreSQL, persistent cryptographic keys, GHCR/GitHub Actions, backup and rollback); explicitly deferred and not an HML/PRD decision.
- [x] Dynamic external provider administration decided by the owner on 2026-12-12 (item 7, ADR-006 Accepted): data-driven provider instances, generic OIDC adapter, secret handling and SSRF controls; not implemented.
- [x] Consumer provider setup wizard decided by the owner on 2026-12-12 (item 7): live provider-instance list, per-client selection, server-side allowlist persistence and generated consumer JSON that only narrows presentation; not implemented.
- [x] User-level provider responsibility split accepted: administrators configure global providers and upstream OAuth ClientIds/ClientSecrets; authenticated users manage enable/disable preferences for their own linked identities. Detailed lifecycle and UI remain proposed.
- [x] Auth-Gateway first-party account administration proposal: same federated sign-in after setup, initial administrator located by configured email without requiring a provider during bootstrap, explicit first federated identity linking, internal User/Administrator roles and administrator-managed role assignment. Bootstrap protection beyond email comparison remains an open security decision.
- [x] Ordinary user onboarding direction: federated sign-in creates a normal User account and first linked identity when registration policy permits; no local password and no personal API key required for OIDC consumer access.

## In progress / next

1. Review and approve or revise the proposed account security lifecycle and the remaining per-client access/anti-abuse registration details (open registration itself was decided 2026-12-12).
2. Finalize hosted login experience, reusable Blazor component/RCL and consumer provider setup wizard; define client-owner permissions, generated configuration contract and client display name/branding policy.
3. Review the proposed [BFF public API contract](architecture/bff-public-api-contract.md), [durable session-store model](architecture/bff-durable-session-store.md), [persistence/refresh coordination ADR](architecture/adr-bff-durable-session-and-refresh-coordination.md) and [BFF refresh protocol integration](architecture/bff-refresh-protocol-integration.md) against the isolated .NET 11 POC evidence and the proposed [BFF Logout Protocol Integration](architecture/bff-logout-protocol-integration.md). Use the [Blazor WebAssembly BFF Integration](architecture/bff-blazor-wasm-integration.md), [BFF Logout Protocol Integration](architecture/bff-logout-protocol-integration.md) and [Back-Channel Logout POC Evidence](architecture/bff-backchannel-logout-poc-evidence.md) to guide the outstanding issuer browser-authorization failover, remaining OS-process crash boundaries, issuer grant-family isolation, registration/SSRF governance and key-protection gates (real-browser Gate B closed on CI #236). Networked multi-container OP-to-BFF delivery passed POC CI #175 and was rerun successfully in full POC CI #178. RP-Initiated Logout has passed the isolated POC end-to-end CI flow (#125), but still requires review against the proposed durable state/callback requirements before any production API decision. Then decide whether to accept or revise the dedicated EF context, distributed single-flight, fencing and ambiguous-outcome reauthentication proposals. Do not publish packages, create production migrations or treat the API sketch as final.
4. Decide whether first release includes a central account-management UI.
5. Approve the browser client pattern and choose/test the frontend/API/BFF domain topology.
6. Approve the token/session contract: token format, audiences, scopes, claims, lifetimes, refresh rotation, client authentication and logout/revocation.
7. Approve OIDC client registration fields, Client Manager permissions, redirect URI governance, scopes/audiences and credential rotation.
8. Define MFA/step-up and security-event audit scope.
9. Review the isolated OpenIddict/.NET 11 POC evidence and close remaining gates. Latest full CI #236 passed all jobs including the real Chromium Blazor/BFF test (Gate B closed); earlier full CI #204 passed all 26 PostgreSQL-backed protocol/security tests and Aspire smoke. It validates two issuer API processes and two BFF containers sharing their respective durable stores and keys, cross-instance OIDC token interoperability, refresh-token redemption/rotation in both issuer directions, the complete BFF-initiated login redirect and authorization flow through the issuer replica, issuer BCL failover after process kill, and BFF failover to the surviving replica during ambiguous refresh. The surviving replica does not replay the consumed token, invalidates the shared session after lease expiry, and the restarted primary observes the invalidation. Other crash points, production key protection and operational lifecycle remain open (real-browser Blazor integration validated, Gate B closed on CI #236). Before a multi-issuer test, all instances must share signing and encryption credentials because OpenIddict development certificates are not shared across instances; do not confuse the spike with delivered product code.
10. Define the integrated Aspire AppHost ownership and container-based DEV workflows across AI-Gateway, Auth-Gateway and Rockpedia; verify application workloads run inside Docker containers.
11. Implement a minimal end-to-end vertical slice with automated protocol/security tests.
12. Validate Google/GitHub browser federation and a first consuming application.
13. Defer HML and PRD topology, hosting, domains and deployment decisions until the shared infrastructure architecture is reviewed across all three projects.

## Validation status

| Area | Status |
|---|---|
| Documentation consistency | Updated 2026-12-14; cross-document review remains pending |
| Aspire + Docker DEV architecture | Accepted; issuer AppHost and Docker image implemented; integrated three-project AppHost ownership remains pending |
| .NET solution/project structure | Implemented on master for issuer slices 1–4; BFF package candidate on PR #26 |
| OIDC library evaluation | OpenIddict selected by the owner on 2026-12-12 (7.x, minimum 7.10.1); Duende discarded absent explicit cost approval |
| OIDC discovery/JWKS | Implemented in issuer; BFF receiver validates discovery/JWKS in PR #26 candidate |
| Authorization Code + PKCE | Implemented in issuer and BFF candidate |
| Google federation | Not implemented/validated in Auth-Gateway |
| GitHub federation | Not implemented/validated in Auth-Gateway |
| Multi-identity account linking | Domain cardinality accepted; application flow not implemented |
| Hosted login page | Implemented in issuer |
| Reusable Blazor component / NuGet package | Proposed: `<AuthGateway />`, runtime discovery of providers selected for the consumer OIDC client; no provider-specific parameters; not implemented |
| Reusable consumer BFF packages and `AuthGateway.Templates` | `AuthGateway.Bff` + EF Core adapter candidate implemented on PR #26 with compiled sample; not merged/published. `AuthGateway.Templates` remains proposed and unimplemented |
| Per-client provider allowlist and generated JSON setup wizard | Per-client allowlist implemented; generated JSON setup wizard remains pending |
| User-level provider linking and enable/disable preferences | Provider identity preference and global ∩ client ∩ user enforcement implemented in issuer |
| Browser client pattern | BFF recommended; hosting topology and protocol contract proposed, not approved or implemented |
| Blazor WASM to BFF | .NET 11 no-JavaScript integration contract documented; real-browser automation validated in isolated POC (Gate B closed, CI #236) |
| BFF RP-Initiated / Back-Channel Logout | RP-Initiated Logout validated in isolated POC CI #125; networked OP-to-BFF delivery and two-BFF session continuity/revocation passed #175/#179/#183; two issuer API processes sharing the issuer database, signing/encryption PFXs and Data Protection keys passed the BCL dispatcher failover smoke in #196/#199/#202/#204; primary killover, same-token retry by the replica and primary restart were verified. #202 proves refresh-token redemption/rotation in both issuer directions. [CI #204](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47681246550) proves the complete BFF-initiated login redirect and authorization flow through the issuer replica, shared session visibility from the primary BFF, and BFF failover to the surviving replica during ambiguous refresh. Concurrent outbox single-claim also passed (#192). Real-browser Blazor integration validated (Gate B closed, CI #236); product BFF Slice 5 candidate is in PR #26 and CI #86 passed at head `3df72755e35d74ab3e33ae816bc93549f93137cd`; this later memory-only reconciliation must be checked on its own head. Not merged or published |
| PostgreSQL persistence | Implemented for issuer; consumer-owned EF persistence candidate in PR #26 |
| Automated security tests | 50 issuer tests pass; 19 BFF candidate tests pass on PR #26 CI #85. Isolated POC CI #236 passed all jobs; additional issuer grant-family isolation and other crash/failover points remain open |
| Aspire + Docker DEV runtime | Issuer AppHost and Docker image implemented and validated; isolated POC AppHost with two issuer API processes, two BFF containers and PostgreSQL passed CI #204/#236. Integrated shared AppHost ownership across all three projects remains pending |
| HML/PRD hosting/deployment reference | Proposed and deferred; not implemented or validated |
| Production deployment | Not started |

## Source evidence

- AI-Gateway source branch: feature/models-dev-catalog-persistence
- Source SHA: 1c9864a8555d97b2a3554209488b93a0e1a94b25
- Source PR: [#15](https://github.com/marcosbrandi/AI-Gateway/pull/15), open and Draft at extraction time.
- See [AI-Gateway Extraction](research/ai-gateway-extraction.md) for exact reuse boundaries and test scenarios.

## BFF Slice 5 implementation progress — 2026-12-14

PR #26 remains open and unmerged. The original review at code commit `0b3b88ade1d1bfdd2e707e38c6f019308e84ccff` identified eleven findings (nine high, two medium), recorded in [PR comment #7699357186](https://github.com/marcosbrandi/Auth-Gateway/pull/26#issuecomment-7699357186). All eleven implementation findings now have corresponding code changes on `feat/bff-slice5`.

Implementation changes:
- Ambiguous refresh outcomes, including cancellation after dispatch and malformed successful responses, retire the local session before the refresh lease can be released.
- Refreshed ID Tokens are independently validated against issuer metadata/JWKS and the configured client; the prior validated ID Token and existing refresh token are retained when replacements are omitted.
- Authenticated ticket retrieval updates activity without rewriting ticket payloads. Idle expiry slides monotonically and is capped by absolute expiry.
- EF and in-memory refresh commits require a live session and an unexpired lease; EF timestamp values use UTC ticks so conditional comparisons work consistently across relational providers.
- Back-Channel Logout requires `typ=logout+jwt`, `iat` within a five-minute age/30-second skew window, `jti`, an empty event object, no nonce and mandatory `sid`. Unknown signing keys request configuration refresh and return retryable 503.
- Replay insertion and issuer/client/sid/optional-subject revocation are atomic; duplicates are idempotent. Replay identity is a SHA-256 digest of issuer/client/`jti`. Unsafe unscoped store methods were removed, and the store contract requires `sid`.
- Expired or overlong (more than ten minutes) account-link transactions are rejected; startup validates both required hooks without resolving scoped services from the root provider.

Regression coverage includes cancellation after refresh dispatch, malformed refresh responses, invalid refreshed ID Tokens, retention when the refreshed response omits an ID Token, active idle sliding/absolute ceiling, expired lease commits in both stores, EF atomic logout and session scoping, duplicate replay delivery, malformed/missing-`iat`/subject-only Logout Tokens, key-refresh retry, invalid link expiry and missing linking-hook startup registration.

**Exact-head validation:** CI run #82 ([run 49302779261](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/49302779261)) passed on code head `c68e70b3c7e437532a30fa27763af9e681f83edf`: Release build succeeded, all 19 BFF tests and 50 issuer tests passed, and the issuer Docker image build passed. The latest branch commits after the original implementation are fixes/tests/docs only; no merge or package publication is authorized. A final review of the current diff and memory synchronization remains before asking for a separate merge decision.

## PR #26 follow-up hardening — 2026-12-14

On `feat/bff-slice5`, the follow-up review corrected the refresh race by loading the durable ticket only after acquiring the refresh lease, using its latest refresh token, and returning a newer committed access token without refreshing again. Discovery is resolved before the 30-second lease; the token request has a 10-second timeout. Refreshed ID Tokens must retain the session-bound `sub`; multi-audience tokens require `azp` to equal the client ID, and any supplied `azp` must match.

`POST /bff/logout` now performs RP-Initiated Logout: it removes the local durable session before redirecting through the OIDC sign-out handler with the validated ID Token hint and configured signed-out callback. The issuer confirmation flow performs central client/session refresh-family revocation. `POST /bff/logout/local` is the explicit local-only alternative. If the OP is unavailable or confirmation is not completed, only local revocation is guaranteed.

Outside Development, BFF configuration now requires a persistent Data Protection key ring and a certificate with a private key; the key ring is encrypted with that certificate. The compiled sample loads the certificate from a consumer-controlled PFX path/password supplied through configuration/secret management. Certificate rotation, multiple decryption certificates and backup/restore remain operational gates.

Regression coverage added for stale pre-lease tickets, refreshed ID Token subject/`azp` binding, production key-encryption certificate requirements, and local-first RP logout. Exact-head CI for the final follow-up commit is pending; do not infer validation from earlier green runs.

CI #110 (`49451467012`) on PR #26 head `b6be39b66f52cb8f617b32ec4dcc03b2d7b606b3` failed during compilation: the new `azp` helper treated `JsonWebToken.GetClaim` as a string rather than a `Claim`. The implementation now reads the claim's `.Value` in commit `c161aa21b3f994c2564c242a337df0217773b310`; exact-head CI must be rerun before validation can be claimed.

CI #113 (`49451654044`) compiled the BFF production projects and sample, but the test project failed to compile due to over-escaped JSON in the new JWT helper. The test payload was corrected in commit `d7848540413427689d32c1385fe6bbac76985b8e`. Markdown-link validation passed; exact-head .NET tests and Docker validation are still pending.

CI #116 (`49451808274`) compiled successfully; all 50 issuer tests and 20/22 BFF tests passed. Two new BFF tests exposed an absent-`azp` lookup exception and a test-only decorator enumeration issue. Both were corrected in commits `8694ece040a8d77294863839a2b5083624e87942` and `339690e5fda8f10144d98893037267d24f0eb467`; exact-head CI remains pending.


## PR #26 follow-up validation — 2026-12-15

- PR #26 remains open and unmerged on `feat/bff-slice5`. Implementation head `f12b1734bcbb699861bc2ee1d4b31f691f1f949a` passed GitHub Actions #119 (run `49452048950`) on that exact PR head.
- All validation jobs passed: Markdown-link validation, Release build, 22/22 BFF tests, 50/50 issuer tests, and issuer Docker image build.
- The validated follow-up covers durable ticket reload after refresh-lease acquisition, refreshed ID Token subject and authorized-party checks, local-first RP-Initiated Logout with an explicit local-only endpoint, and mandatory production Data Protection key encryption certificate.
- Logout is local-first. When the user completes the OP confirmation, the issuer revokes the matching client/OP-session refresh family. If OP confirmation is unavailable or incomplete, only local session revocation is guaranteed.
- CI success is not production acceptance. Remaining crash-boundary and issuer refresh single-flight validation, production key/certificate rotation and recovery, operational retention/cleanup/monitoring, and issuer-side durable Back-Channel Logout delivery remain open. The sample and BFF EF persistence tests now use PostgreSQL/Npgsql; the reusable EF adapter remains provider-agnostic.
- The subsequent memory-only commit `4a5d1816c551887fa068730b9b784c3b07e09781` records this exact-head evidence in `PROJECT_MEMORY.md`; this status update follows on the same branch. PR #27 remains open with an older competing memory snapshot and must be reconciled before either documentation branch is merged.
- No merge, package publication, deployment or RockPedia adoption is included.

## BFF PostgreSQL integration and provider alignment — 2026-12-15

PR #32 adds a PostgreSQL-backed integration suite and a test-only worker executable. PostgreSQL 17/Npgsql validates the real EF session store across independent service providers and two OS processes, including lease arbitration, refresh commit, restart durability and logout revocation.

SQLite has been removed from the compiled BFF sample and the EF persistence tests. Both now use Npgsql/PostgreSQL. Npgsql is confined to sample/test projects; the reusable EF adapter remains provider-agnostic. The sample includes a Docker Compose PostgreSQL 17 service and Development-only connection settings. Production consumers own database configuration and schema migrations; automatic schema creation is Development-only.

**Exact-head validation:** CI #185 (run `49599294324`) passed on `d35ef3b1645709fc797b06cd9fad82f53d91be63`: locked restore, Release build, PostgreSQL integration tests 4/4 (including cross-process Data Protection certificate rollover and end-to-end BFF refresh single-flight through two worker processes and a fake OIDC issuer), BFF tests 22/22, issuer tests 50/50 and issuer Docker image build.

PR #32 remains open and unmerged. No package publication, deployment or RockPedia adoption is included.

**Remaining gates:** additional crash/fencing boundaries beyond process restart and normal refresh; key-ring backup/restore; session retention/cleanup; monitoring and readiness; production security review.

**Latest exact-head CI:** #172 (run `49596515464`) passed on `0f5a56f94ce67238ba024b43ee895688c4fe2486`: locked restore, Release build, PostgreSQL integration tests 3/3, BFF tests 22/22, issuer tests 50/50 and issuer Docker image build. PostgreSQL coverage now includes two independent OS processes, process restart/session durability, refresh lease arbitration, logout revocation, and Data Protection shared key-ring/certificate rollover. SQLite references have been removed from executable sample/test code and lock files.

**Current exact-head CI:** #175 (run `49597114419`) passed on `af1013d636ff74c4d2bef09ac3436127539ba68b`: locked restore, Release build, PostgreSQL integration tests 3/3, BFF tests 22/22, issuer tests 50/50 and issuer Docker image build. This run validates the documentation/memory synchronization as well as the executable changes.

## BFF refresh dispatch crash-safety — 2026-12-15

The durable session record now carries a dispatch marker written before the BFF sends a one-time refresh token to the issuer. A live commit requires the matching owner/fencing token and marker. An expired lease without a dispatch marker can be transferred safely; an expired lease with a marker is ambiguous and retires the session instead of replaying the previous refresh token. A dispatched lease cannot be released as though no request had been sent.

The PostgreSQL suite includes a real process-kill boundary: the issuer holds a refresh request, the test verifies the marker was persisted, kills the BFF process, expires the lease, then confirms the surviving process does not redeem the old token again and the ambiguous session is retired.

**Exact-head CI:** #205 (run `49602051701`) passed on `fe8c7e671fbffeb7d99bfbbfb8c29b6c77945e30`: locked restore, Release build, PostgreSQL integration tests 8/8, BFF tests 22/22, issuer tests 50/50 and issuer Docker image build.

PR #32 remains open and unmerged. No production schema migration, package publication, deployment or RockPedia adoption is included. The dispatch-marker column must be included in a consumer-owned migration before any future production use.

Remaining production gates include coordinated database + key-ring backup/restore (the current backup test covers the key ring only), session retention/cleanup, monitoring/readiness, broader security review and any remaining crash boundaries.

**Latest exact-head CI:** #206 (run `49602625960`) passed on `f738e27479ad12f7470bfacbd328ea39942c82c3`: locked restore, Release build, PostgreSQL integration tests 8/8, BFF tests 22/22, issuer tests 50/50 and issuer Docker image build.


## BFF PostgreSQL integration — exact-head reconciliation — 2026-12-15

PR #32 remains open and unmerged on `test/bff-postgresql-integration-2026-12-15` at exact head `be38bee8530d0140f1560140c6d401413876755e`. Exact-head CI #207 (run `49603084898`) passed: locked restore, Release build, PostgreSQL integration tests 8/8, BFF tests 22/22, issuer tests 50/50 and issuer Docker image build.

The two-process end-to-end refresh single-flight test now passes against a fake OIDC issuer: exactly one BFF process redeems the shared one-time refresh token and both processes can read the committed replacement access token. The earlier test-harness JSON response parsing failure is resolved; production validation was not weakened.

SQLite has been removed from the compiled BFF sample and BFF EF tests, including executable source and lock files. They use Npgsql/PostgreSQL; the sample includes PostgreSQL 17 Docker Compose and Development-only connection settings. Npgsql remains confined to sample/test projects, and the reusable EF adapter remains provider-agnostic.

The PostgreSQL suite additionally covers process restart, lease arbitration/fencing, dispatch-marker crash safety, logout revocation, shared Data Protection key-ring behavior, certificate rollover, key-ring backup/restore and fail-closed behavior after key loss. The dispatch-marker property requires a consumer-owned schema migration before production use; none is included here.

**Remaining production gates:** coordinated database + key-ring backup/restore, session retention/cleanup, monitoring/readiness, remaining deterministic crash/fencing boundaries and broader production security review. PR #32 is not merged; no NuGet publication, deployment or RockPedia adoption is included.


## PostgreSQL provider-test reconciliation — 2026-12-15

The five PostgreSQL provider-focused tests originally isolated in PR #31 have been ported into PR #32's dedicated `AuthGateway.Bff.PostgreSql.Tests` project. They add explicit coverage for timestamp/nullable-field persistence, exclusive lease and stale fencing rejection, expired/revoked renewal rejection, idempotent client/session-scoped Back-Channel Logout, and one-time account-link transaction consumption.

The refresh test follows the current dispatch-marker protocol by persisting the marker before a successful commit. PR #32 now contains 13 PostgreSQL integration test methods. The reconciliation commit is `c19569b5d029f306a49a83f0d53c564bf9494849`; exact-head CI is pending, so the prior 8/8 PostgreSQL result does not validate these additions.

PR #31 remains open and unmerged pending the exact-head validation and a separate PR-lifecycle decision. No PR was merged or closed. No production migration, NuGet publication, deployment or RockPedia adoption is included.


## Coordinated PostgreSQL + Data Protection recovery — 2026-12-15

PR #32 adds an integration test that captures a PostgreSQL custom-format dump and the complete Data Protection key ring while its writers are quiesced, restores both into a clean recovery point and proves that a persisted BFF session ticket is decryptable. It also checks that restoring the database without the matching key ring fails closed with a cryptographic error. The test uses its own uniquely named disposable database and ephemeral test certificate; it does not drop the CI-provided database.

Added [BFF backup and restore runbook](operations/bff-backup-restore.md). It requires all BFF writers to be stopped during capture, treats the database and key ring as one recovery unit, and documents the separate private-certificate-key dependency. No online distributed snapshot coordinator is implemented.

The first test commit's CI #212 failed to compile due to a PostgreSQL identifier-quoting API mismatch. The correction is commit `b6af392328f9109099b73e850de3b30956377f07`; CI #213 (run `49642723243`) was still running when this status was written. The documentation and memory updates have not yet been validated on their final combined head.

PR #32 remains open and unmerged. Coordinated operational quiescence, certificate-key recovery, restore drills, retention, monitoring/readiness and broader security review remain production gates.


## Coordinated PostgreSQL and Data Protection recovery test — 2026-12-15

PR #32 now includes a test that creates its own uniquely named PostgreSQL database and matching Data Protection key ring, backs up both after quiescing writers, simulates loss, restores both artifacts, verifies the session row and ticket decryption, and confirms that a database-only restore without the matching key ring fails closed. The test uses PostgreSQL 17 tooling in Docker and never drops the CI-provided test database.

The PostgreSQL integration project now has 14 test methods: 13 provider/process/session tests (including the five reconciled from PR #31) plus the coordinated database/key-ring restore test.

**CI correction:** exact-head CI #212 (run 49642394786) failed during compilation because the initial test called NpgsqlCommandBuilder.QuoteIdentifier as a static method. No tests ran in that attempt. The test was corrected and isolated in commit b6af392328f9109099b73e850de3b30956377f07. Exact-head CI #213 (run 49642723243) is in progress; no success claim until completion.

This test establishes automated recovery-path coverage, not a production restore drill/runbook. Remaining gates include session retention/cleanup, monitoring/readiness, remaining deterministic crash/fencing boundaries and broader production security review. PR #32 remains open/unmerged; PR #31 remains open but its test scope is superseded by the consolidated suite. No package publication, deployment, production migration or RockPedia adoption is included.


## Coordinated recovery test — latest CI handoff — 2026-12-15

CI #213 (run 49642723243) was cancelled as the branch advanced. CI #216 (run 49642916803) failed at compile time because the installed MSTest Assert API did not expose ThrowsException; the PostgreSQL test suite did not execute. The missing-key-ring check was changed to an explicit CryptographicException try/catch and Assert.IsTrue in commit 1b827b177f7ba9b2bc1d961b3d12990043d760dd.

Exact-head CI #217 (run 49643152894) is running against that fix. Do not claim the consolidated 14-test PostgreSQL suite or coordinated recovery test is validated until it completes successfully. PR #32 remains open/unmerged; PR #31 remains open and superseded in implementation scope. No merge, close, package publication, deployment or RockPedia adoption.


## Coordinated BFF database + Data Protection recovery — exact-head validation — 2026-12-15

PR #32 now includes an end-to-end PostgreSQL recovery test that captures a custom-format database dump and the complete Data Protection key ring after disposing/quiescing its writers, restores both, and verifies a persisted BFF session ticket remains decryptable. It also verifies that a database-only restore without the matching key ring fails closed. The test uses a uniquely named disposable database and an ephemeral certificate; it never drops the CI-provided test database.

A test failure caused by a stale pooled Npgsql connection after database recreation was corrected by clearing Npgsql pools before database replacement and cleanup.

**Exact-head CI #219 (run `49643657166`) passed on `b87b03917285e5d3eff8b425f272e1cd57839b4d`:** locked restore, Release build, PostgreSQL integration tests **14/14**, BFF tests **22/22**, issuer tests **50/50**, Markdown-link validation and issuer Docker image build.

The [BFF backup and restore runbook](operations/bff-backup-restore.md) requires all BFF writers to be quiesced during capture, treats PostgreSQL and the key ring as one recovery unit, and documents checksum validation plus the separate private-certificate-key dependency. This is an offline operational baseline; no distributed online snapshot coordinator is implemented.

PR #32 remains open and unmerged. Retention/cleanup, monitoring/readiness, restore drills/recovery objectives and broader security review remain production gates. No production migration, NuGet publication, deployment or RockPedia adoption is included.

## BFF bounded expired-session cleanup — implementation pending exact-head CI (2026-12-15)

PR #32 now includes an explicit bounded cleanup operation on `IBffSessionStore`, implemented by the in-memory and EF Core stores. Each invocation deletes at most 500 eligible sessions. Eligibility is idle expiry OR absolute expiry at/before the supplied cutoff. The EF implementation rechecks eligibility in the DELETE statement after selecting an ordered candidate batch.

Live refresh leases, ambiguous dispatched refreshes and incomplete lease state are preserved. Expired pre-dispatch leases can be removed after lease expiry. Revoked sessions remain until their normal expiry. EF indexes were added for both expiry columns; consumers own schema/index migrations.

Added PostgreSQL integration coverage for batch limits, idle/absolute expiry, lease/dispatch preservation, active sessions, revoked-session expiry and invalid batch sizes. Added [BFF session retention and cleanup runbook](operations/bff-session-retention.md). Cleanup is caller-driven: the package does not add a hosted worker or scheduler. Consumers own cadence, retention duration, pacing, monitoring and alerting.

CI #220 (run `49644105887`) passed on the previous exact PR #32 head `fa8092ce53a58e0a9d5d3a9785b48acee36fda13`; it does not validate the cleanup commits. Exact-head CI for the current branch is pending. PR #32 remains open/unmerged; no production migration, NuGet publication, deployment or RockPedia adoption is included.

The first exact-head run #227 (run `49645938432`) failed at compilation because the selected MSTest package does not expose `Assert.ThrowsExceptionAsync`. Both assertions were changed to `Assert.ThrowsExactlyAsync` in commit `8b31522eb45ff46b5c16471aab47f30339007a2e`. Awaiting CI on that corrected head; no successful validation claim is made yet.

**Exact-head validation:** CI #229 (run `49646224008`) passed on `1f8ac421d3d158ed966684978efbf34ffc60bcbb`: locked restore, Release solution build, PostgreSQL integration tests **16/16**, BFF tests **22/22**, Issuer tests **50/50**, Markdown-link validation and issuer Docker image build. The initial cleanup CI #227 failed only because the chosen MSTest async exception assertion was unavailable; the test was corrected to the supported API and this exact-head run passed.

## BFF readiness and safe observability — implementation pending exact-head CI (2026-12-15)

PR #32 now includes an opt-in readiness check registration, `AddAuthGatewayBffReadinessChecks()`, tagged `ready`. The EF probe verifies database connectivity and queryability of `bff_sessions` without reading ticket payloads; missing/ambiguous probes and provider errors fail closed with fixed generic descriptions and no attached exception. The in-memory probe supports Development/test.

Added ActivitySource/Meter names `AuthGateway.Bff` and counter `authgateway.bff.access_token.requests`, without high-cardinality tags. Added unit tests for health result behavior and exception redaction, plus PostgreSQL tests for reachable and unavailable database cases. Added [BFF readiness and safe observability runbook](operations/bff-readiness-observability.md) and updated the durable-store architecture document.

The health check does not map an endpoint. Consumers own endpoint exposure, liveness separation, telemetry exporters, retention, dashboards and alert thresholds. This is not an availability SLO or production-readiness approval. Exact-head CI for the readiness implementation is pending; prior CI #229 validated cleanup only, and CI #230 validated a documentation-only follow-up.

PR #32 remains open and unmerged. No production migration, NuGet publication, deployment or RockPedia adoption is included.

### Readiness test CI corrections and exact-head validation

CI #240 (run `49647738180`) built successfully but five readiness tests failed because isolated test hosts omitted logging registration. Added `AddLogging()` to those hosts.

CI #242 (run `49648123441`) passed BFF **25/25** and Issuer **50/50**, but one PostgreSQL readiness test raced on the shared CI database during `EnsureCreatedAsync`. The test now creates a uniquely named disposable PostgreSQL database and drops only that generated database; the unavailable-endpoint test uses a unique database name.

**Exact-head CI #245 (run `49648643540`) passed on `05424aca1c1718ad2e8b2598f42d3d47c0fcd561`:** locked restore, Release solution build, BFF tests **25/25**, PostgreSQL integration tests **18/18**, Issuer tests **50/50**, Markdown-link validation and issuer Docker image build.

The readiness/diagnostics implementation is validated on this exact SHA. Consumers still own endpoint mapping/security, liveness separation, telemetry exporters/retention/alerts and cleanup scheduling/retention policy. This does not constitute a production-readiness approval or availability SLO.

### Exact-head readiness and cleanup concurrency validation

CI #245 (run `49648643540`) passed on `05424aca1c1718ad2e8b2598f42d3d47c0fcd561`: BFF 25/25, PostgreSQL 18/18, Issuer 50/50, Release build and issuer Docker image. CI #249 (run `49649680174`) passed on `9f4430db3fee65aba1ebe90e46b174a962ccf322`: BFF 25/25, PostgreSQL **19/19**, Issuer 50/50, Release build and issuer Docker image. The latter adds a deterministic cleanup-vs-renewal race test: candidate selection completes, DELETE waits on a row lock, a concurrent renewal commits, and the DELETE correctly preserves the renewed session after re-evaluating eligibility. The readiness probe is also validated for empty-but-valid session tables, connected PostgreSQL and unavailable PostgreSQL with generic output.

### Pre-dispatch crash/fencing boundary — exact-head validation

CI #252 (run `49650226331`) passed on `7ba00ad200ec0971862b01e4e975b0252d6f7554`: BFF **25/25**, PostgreSQL **20/20**, Issuer **50/50**, Release build, Markdown-link validation and issuer Docker image. Added deterministic coverage for the crash window after lease acquisition but before dispatch marker: expired pre-dispatch lease can be taken over with a higher fencing token, while the stale owner cannot mark dispatch, commit or release the replacement lease. The replacement owner commits successfully.

### Pre-dispatch crash takeover — exact-head validation

Added PostgreSQL coverage for the safe pre-dispatch crash boundary. A worker acquires a lease and crashes before setting the durable dispatch marker; after lease expiry, another store takes over with a newer fencing token. The test verifies the stale owner cannot mark dispatch, commit, or release the new lease, while the new owner can complete the refresh commit.

**Exact-head CI #252 (run `49650226331`) passed on `7ba00ad200ec0971862b01e4e975b0252d6f7554`:** Release build, BFF **25/25**, PostgreSQL **20/20**, Issuer **50/50**, Markdown-link validation and issuer Docker image build.

Together with the dispatched-crash test, the suite now covers safe takeover before dispatch and fail-closed retirement after dispatch. This is not exhaustive crash-state proof; remaining deterministic crash/fencing cases and broad security review remain open.

### Issuer-success / commit-crash test correction

CI #258 (run `49650952391`) passed build, BFF 25/25, Issuer 50/50 and 20/21 PostgreSQL tests. The new crash test observed the refresh commit waiting on a row lock and killed the BFF, but PostgreSQL could still complete the blocked statement after detecting the client disconnect; the replacement process consequently saw the committed ticket. The test now captures and explicitly terminates the blocked PostgreSQL backend while the lock is held, then verifies the dispatch marker survives before retry. This removes reliance on TCP disconnect timing. Exact-head CI is pending; #258 is not a successful validation.

### Issuer-success / database-commit crash boundary — exact-head validation

CI #261 (run `49651593631`) passed on `4d22dec7628050a1123f97b4d171ce2e573939e6`: BFF **25/25**, PostgreSQL **21/21**, Issuer **50/50**, Release build, Markdown-link validation and issuer Docker image. The new deterministic test holds the session row lock while the fake issuer returns a successful replacement refresh token, waits for the BFF commit UPDATE to block, kills the BFF and terminates the blocked PostgreSQL backend before releasing the lock. It verifies the dispatch marker survives and the replacement process retires the session without replaying the old refresh token. CI #258 was a failed earlier draft; #261 validates the corrected test.

### Issuer success followed by BFF crash before durable commit — exact-head validation

Added a deterministic PostgreSQL multi-process test for the gap after the issuer returns a rotated token but before the BFF durably commits its protected ticket. The test holds a row lock so the BFF commit statement is observably blocked, kills the BFF process, and explicitly terminates the blocked PostgreSQL backend before releasing the row lock. A plain process kill is insufficiently deterministic because PostgreSQL can complete a blocked statement after client disconnect.

The test verifies the durable dispatch marker/lease remain, the old ticket payload is unchanged, another process does not redeem the refresh token again, and the ambiguous session is retired.

**Exact-head CI #261 (run `49651593631`) passed on `4d22dec7628050a1123f97b4d171ce2e573939e6`:** Release build, BFF **25/25**, PostgreSQL **21/21**, Issuer **50/50**, Markdown-link validation and issuer Docker image build. CI #258 was a failed initial attempt (20/21 PostgreSQL) and is not success evidence.

### BFF security hardening — exact-head validation

Added refresh-token endpoint origin validation against the configured issuer's scheme/host/port; rejected endpoint user-info and fragments. Refresh now reuses the OIDC backchannel, applies a 10-second timeout, reads headers first and caps the token response at 64 KiB with bounded streaming. Issuer authority configuration rejects user-info/query/fragment components.

Back-channel logout now caps request/token size, requires exactly one logout_token form value and maps malformed form/JWT input to a generic 400 response. Added tests for cross-origin endpoint rejection, ambiguous authority values, oversized/duplicate/malformed logout input.

**Exact-head CI #270 (run `49652616282`) passed on `e50d02249281cbf6fe0660b54f5a18880899f2e5`:** Release build, BFF **28/28**, PostgreSQL **21/21**, Issuer **50/50**, Markdown-link validation and issuer Docker image build.

Security follow-up remains: inspect/disable cross-origin HTTP redirects on the OIDC backchannel before any refresh token can be forwarded; complete broad endpoint/configuration review. This is not a security certification.

## Partial BFF static security review — 2026-12-15

Added [BFF Security Review](security/bff-security-review-2026-12-15.md). This is a partial static review, not a penetration test or production approval.

Implemented: same-origin OIDC token endpoint validation; reuse of the managed OIDC Backchannel; 10-second refresh deadline and 64 KiB bounded response body; issuer Authority rejects user-info/query/fragment; Back-Channel Logout rejects request bodies above 32 KiB, token values above 16 KiB and duplicate token fields, and maps malformed validation input to generic 400 responses.

CI #270 (run `49652616282`) passed on `e50d02249281cbf6fe0660b54f5a18880899f2e5`: BFF **28/28**, PostgreSQL **21/21**, Issuer **50/50**, locked restore/Release build, Markdown-link validation and issuer Docker image.

Residual findings: expired logout replay rows are purged with an unbounded delete during each BCL request; expired account-link transactions have no cleanup path; anonymous BCL endpoint has no package-provided rate limit. Consumer-owned endpoint exposure/rate limiting and broader deployment/security review remain open. Next focused task is bounded explicit cleanup for expired link/replay rows.

## Bounded auxiliary record cleanup — implementation pending exact-head CI

Added explicit bounded cleanup for expired account-link transactions and Back-Channel Logout replay rows through `DeleteExpiredAuxiliaryRecordsAsync`. Each table is independently capped at 1–500 records per call, uses stable ordering and rechecks expiry in the delete statement. The EF model already indexes both expiry columns. The BCL request path no longer globally sweeps expired replay rows; it only removes a previous expired row for the exact replay key being processed.

Added PostgreSQL integration coverage for bounded per-table batches and preservation of unexpired records. Updated the [session retention runbook](operations/bff-session-retention.md) and [partial BFF security review](security/bff-security-review-2026-12-15.md). The previous residual findings for replay-table sweep and abandoned link transaction cleanup are addressed in code; consumer-owned BCL rate limiting remains open.

CI #270 predates this implementation. Exact current-head CI is pending; PR #32 remains open/unmerged.

### Bounded auxiliary retention and redirect hardening — exact-head validation

Added `DeleteExpiredAuxiliaryRecordsAsync` for expired account-link transactions and Back-Channel Logout replay records. Each table is independently capped at 500 rows per call, with expiry rechecked during deletion and per-table result counts. Added the missing link-transaction expiry index. The anonymous logout request path no longer sweeps the entire replay table; it only removes a prior expired row for the exact replay key.

The default OIDC backchannel disables automatic redirects. Supplied `HttpClientHandler` and `SocketsHttpHandler` instances are also configured not to redirect; other custom handlers must honor the documented no-redirect contract. Refresh responses are checked for a final issuer-origin URI.

**Exact-head CI #289 (run `49654167185`) passed on `0251cc3823559b41017c044f1380974fc5817703`:** Release build, BFF **30/30**, PostgreSQL **22/22**, Issuer **50/50**, Markdown-link validation and issuer Docker image build.

Cleanup cadence/retention duration, anonymous endpoint rate limiting/network ACLs, custom-handler behavior, production telemetry/alerts, restore drills and broader independent security review remain consumer or follow-up responsibilities. No hosted cleanup worker, production migration, deployment or package publication is included.

### Back-Channel Logout host policy hook — exact-head validation

Added an optional endpoint convention callback to `MapAuthGatewayBffEndpoints`, applied only to the anonymous Back-Channel Logout route. Consumers can attach rate-limit metadata without the package choosing a universal policy. The sample applies 30 requests/minute per source IP, zero queue, HTTP 429; documentation warns about trusted forwarded headers behind proxies.

**Exact-head CI #296 (run `49655285842`) passed on `263cce9535dd8d3fcaa9d155f158832c34d64520`:** Release build, BFF **31/31**, PostgreSQL **22/22**, Issuer **50/50**, Markdown-link validation and issuer Docker image build.

Production consumers still own proxy trust, rate-limit tuning, network ACLs, telemetry and monitoring. The package has no default rate-limit policy.

### Sample readiness/liveness demonstration — exact-head validation

The PostgreSQL sample now registers the opt-in BFF readiness check and maps:
- `/health/live` as process-only liveness, independent of PostgreSQL;
- `/health/ready` as session-store/database readiness, returning only generic status and `Cache-Control: no-store`.

The sample README instructs consumers to restrict readiness to internal/orchestrator probes and keep liveness separate to avoid restart loops during database outages.

**Exact-head CI #300 (run `49656188218`) passed on `fec4efbce5a624a5b47384b674d020c3fbadab4b`:** Release build, BFF **31/31**, PostgreSQL **22/22**, Issuer **50/50**, Markdown-link validation and issuer Docker image build.

## BFF readiness and observability — exact-head CI pending

Added opt-in BFF session-store readiness registration. The EF probe verifies DB connectivity and the required `bff_sessions` table, treats an empty table as healthy, and hides provider exceptions behind generic status. The package does not map a health endpoint; the sample separates process-only liveness from DB-aware readiness, returns generic status and disables caching.

Added `AuthGateway.Bff` ActivitySource/Meter, `bff.get_access_token` activity and `authgateway.bff.access_token.requests` counter. No sensitive dimensions are attached. Consumers own exporter configuration, sampling, retention, dashboards, alerts and health-route exposure.

Added a PostgreSQL integration test using a unique schema to verify empty-table readiness and missing-table failure without exception disclosure. Added [BFF readiness and observability runbook](operations/bff-health-observability.md).

CI #300 (run `49656188218`) passed on previous exact head `fec4efbce5a624a5b47384b674d020c3fbadab4b`: BFF **31/31**, PostgreSQL **22/22**, Issuer **50/50**, Release build, Markdown-link validation and issuer Docker image build. This does not include the new dedicated readiness integration test and documentation commits. Exact current-head CI remains pending. PR #32 remains open/unmerged.


## Account-link expiry enforcement follow-up — 2026-12-15

A static review found that the account-link persistence method could consume an expired transaction when invoked directly or when the expiry boundary passed after the initial lookup. PR #32 now checks expiry in both in-memory and EF stores. The EF implementation filters the read and repeats the expiry predicate in the atomic DELETE; expired entries are rejected and the exact expired hash is opportunistically removed. Added BFF unit and PostgreSQL integration tests. Bulk retention remains handled by DeleteExpiredAuxiliaryRecordsAsync.

The initial test commit referenced a nonexistent MutableTimeProvider.Advance API; this was corrected to set UtcNow. Exact-head CI must validate the latest branch head before this follow-up is considered complete.


## PR #32 validation and account-link expiry follow-up — 2026-12-15

- Exact-head CI #300 (run `49656188218`) passed on `fec4efbce5a624a5b47384b674d020c3fbadab4b`: Release build, BFF **31/31**, PostgreSQL **22/22**, Issuer **50/50**, Markdown-link validation and issuer Docker image build. This validates the readiness, bounded auxiliary cleanup and static security-review changes on that exact head.
- Subsequent commits added persistence-boundary expiry enforcement for one-time account-link transactions, with in-memory and PostgreSQL regression tests. EF consumption now uses a fresh timestamp for the conditional DELETE, so a transaction expiring after the initial read is still rejected.
- CI #309 (run `49656851258`) was triggered on documentation/test head `11953dccc5d6b4472d762cce7ea5de75cb44d331`; it does not include the subsequent EF timestamp correction `093752fc1d3192d510ba182cf6e2fe69ef4e3900`. Exact-head validation of `093752f` is still required.
- PR #32 remains open and unmerged. PR #31 remains open; its provider tests are included in #32, but no lifecycle action has been taken. No NuGet publication, deployment, production migration or RockPedia adoption.


## PostgreSQL readiness test follow-up — exact-head CI required

CI #312 (run `49657366650`) failed on `9400f458b93b14aa850283d80c6eff8376c911a4`: Release build succeeded, BFF **32/32** and Issuer **50/50** passed, PostgreSQL **23/24** passed. The single readiness-test failure was test-container setup: its ServiceCollection lacked logging required by `DefaultHealthCheckService`. Added `services.AddLogging()` in commit `55e1a8c6410586ff06295faef06aee08fbd1c55d`; the implementation under test was not changed. Exact-head CI for this correction is required before validation can be claimed. PR #32 remains open/unmerged.


## Durable consumer-restart test isolation — exact-head CI required

Exact-head CI #314 (run `49657774046`) failed on `7c934bbc5fedb08f56bdfff9e350b97e8ac0c7c9`: BFF **31/32**, PostgreSQL integration **24/24**, Issuer **50/50**. The failure was in `DurableSessionSurvivesConsumerRestart`: its `EnsureCreatedAsync()` ran against a shared CI database, where tables in another schema caused EF's database-wide existence check to skip table creation; a subsequent CREATE collided with an existing relation.

The test now creates a unique PostgreSQL schema, sets Npgsql `SearchPath` to that schema, creates only the mapped tables through `IRelationalDatabaseCreator.CreateTablesAsync()`, and drops the generated schema in `finally`. This is test isolation only; no production BFF behavior changed. Commits: `1db4620`, `e718d0f`, `bb402b0`.

A new exact-head CI run is required before validation can be claimed. PR #32 remains open/unmerged.


## PR #32 — latest exact-head validation — 2026-12-15

PR #32 remains open and unmerged at head `9d57a8634f664fdf32f1b60839f9b8f2715bf5e9`. Exact-head GitHub Actions CI #318 (run `49659912368`) passed on that exact commit:
- BFF tests: **32/32**;
- PostgreSQL integration tests: **24/24**;
- Issuer tests: **50/50**;
- Release build, Markdown-link validation and Issuer Docker image build: passed.

This validates the latest account-link expiry enforcement, readiness test setup, PostgreSQL schema-isolated durable-session restart test and the previously consolidated implementation on the PR head. The failures in CI #312 and #314 are historical and their corrections are covered by #318.

Review found no submitted PR reviews, inline review threads or PR comments on #32. PR #31 remains open but its five provider tests are included in #32; it is redundant in implementation scope, pending an explicit lifecycle decision. PR #29 remains the PR #28 memory record; PR #30 remains the operational acceptance plan and is not replaced by automated test coverage.

The CI result is not production approval. Consumer-owned migrations/index rollout, online backup coordination, production restore drills/objectives, cleanup scheduling/retention policy, telemetry exporters/alerts, endpoint/network policy and independent security testing remain outside this validation. No merge/close, NuGet publication, deployment, production migration or RockPedia integration was performed.


## PR #31 closed as superseded — 2026-12-15

PR #31 was closed without merge after its five provider-focused tests were reconciled into PR #32. The tests passed within PR #32 exact-head CI #318 (PostgreSQL 24/24). The documentation-only synchronization on PR #32 then passed exact-head CI #319 on `20335eb56c4ef934ab73e502c77d1d033256f0cf`.

At the time of this 2026-12-15 entry, PR #32 was still open and unmerged; it was subsequently merged as recorded in the 2026-12-16 section below. PRs #29 and #30 remained open at that point. No other PR lifecycle changes, NuGet publication, deployment, production migration or RockPedia integration occurred.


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


## PR #32 — exact-head CI #327 passed — 2026-12-16

- Exact-head CI #327 (run `49689048545`) passed on `769b585b838090f654c50c5eb1ee229481cba8c0`, the PR head at validation time.
- Markdown relative-link verification, product .NET build/tests and Issuer Docker image build all succeeded. The run is associated with PR #32 and targets `master`.
- PR #32 remains open, unmerged and mergeable. No merge, NuGet publication, deployment, production migration or RockPedia integration was performed.
- This CI result is not production approval. Consumer-owned migrations/index rollout, cleanup scheduling/retention, production backup/restore drills/objectives, telemetry/exporters/alerts, endpoint/network policy and independent security testing remain open responsibilities.


## PR #32 — exact-head CI #328 passed — 2026-12-16

- CI #328 (run `49689474866`) passed on exact head `7c7fd980cff50dafde59d60f7d29658240fc6ce8`.
- Markdown relative-link verification, product .NET build/tests and Issuer Docker image build succeeded; PostgreSQL test containers initialized and shut down successfully.
- PR #32 remains open and unmerged. No merge, NuGet publication, deployment, production migration or RockPedia integration was performed. CI success is not production approval.
- Operational/production responsibilities remain: consumer-owned migrations/index rollout, cleanup scheduling/retention, backup/restore drills and objectives, telemetry/exporters/alerts, endpoint/network policy and independent security testing.


## PR #32 — exact-head CI #329 passed — 2026-12-16

- CI #329 (run `49689921724`) passed on exact head `b46b45f24d91d1a7fe7a28cd8ee19d385bd8482b`.
- Markdown relative-link verification, product .NET build/tests and Issuer Docker image build all succeeded; PostgreSQL test containers initialized and shut down successfully.
- PR #32 remains open and unmerged. CI success is not production approval.
- Operational/production responsibilities remain: consumer-owned migrations/index rollout, cleanup scheduling/retention, backup/restore drills and RPO/RTO, telemetry/exporters/alerts, endpoint/network policy and independent security testing. No merge, NuGet publication, deployment, production migration or RockPedia integration was performed.


## PR #32 — exact-head CI #330 passed — 2026-12-16

- CI #330 (run `49690256709`) passed on exact head `8a0ae22381370f8afe0595a61c645c71e9d4c26c`.
- Markdown relative-link verification, product .NET build/tests and Issuer Docker image build succeeded; PostgreSQL test containers initialized and shut down successfully.
- PR #32 remains open and unmerged. CI success is not production approval.
- Operational/production responsibilities remain: consumer-owned migrations/index rollout, cleanup scheduling/retention, backup/restore drills and RPO/RTO, telemetry/exporters/alerts, endpoint/network policy and independent security testing. No merge, NuGet publication, deployment, production migration or RockPedia integration was performed.


## PR #32 — exact-head CI #331 passed — 2026-12-16

- CI #331 (run `49690668292`) passed on exact head `bc6ed9a0e0af458eee5f54d9e120967a29eed929`.
- Markdown relative-link verification, product .NET build/tests and Issuer Docker image build succeeded; PostgreSQL test containers initialized and shut down successfully.
- At the time of this CI #331 entry, PR #32 was still open; it was subsequently merged as recorded below. CI success is not production approval.
- Consumer-owned migrations/index rollout, cleanup scheduling/retention, backup/restore drills and RPO/RTO, telemetry/exporters/alerts, endpoint/network policy and independent security testing remain outstanding.
- No merge, NuGet publication, deployment, production migration or RockPedia integration was performed.


## PR #32 merged — 2026-12-16

- Owner-authorized squash merge into `master`: [PR #32](https://github.com/marcosbrandi/Auth-Gateway/pull/32), merge commit `a357ea96de4f7c169f8fbc2b37f5e1f8b4ab0362`.
- Exact-head CI #332 (run [49691047284](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/49691047284)) passed: Markdown relative-link verification, product .NET build/tests, PostgreSQL test containers and Issuer Docker image build.
- Integrated PostgreSQL BFF persistence/sample coverage, multi-process refresh and crash/fencing tests, bounded cleanup, readiness/observability and operational/security documentation.
- This is not production approval. Consumer-owned migrations/index rollout, cleanup scheduling/retention, backup/restore drills and RPO/RTO, telemetry/exporters/alerts, endpoint/network policy and independent security testing remain outstanding.
- No NuGet publication, deployment, production migration or RockPedia integration was performed.


## BFF container-level validation harness — 2026-12-16

- Implementation branch: `test/bff-container-validation-harness`.
- Added a dedicated non-root Docker image for the existing test-only PostgreSQL worker; default loopback-only behavior remains enforced unless the explicit private-container test opt-in is present.
- Added a Compose topology with two BFF worker containers, PostgreSQL 17, a shared Data Protection key-ring volume and an internal-only network with no published ports.
- The smoke test covers cross-container PostgreSQL session visibility and cross-container Data Protection protect/unprotect.
- CI invokes the Compose harness and removes its containers and volumes even after failure.
- Exact-head CI has not yet validated this branch. Scope is intentionally narrower than the full future matrix: refresh concurrency, OIDC fake issuer, crash/restart and backup/restore are not covered by this first container slice.
- PR #34 remains a separate documentation PR; no merge or deployment/publication action was performed.


## BFF container harness — CI failure diagnosis — 2026-12-16

- CI #346 failed during worker startup because the test-only containers ran outside Development without the private-key Data Protection encryption certificate that the BFF correctly requires in non-Development environments.
- The missing bff_sessions relation in PostgreSQL logs was downstream of worker startup failure; do not treat it as an independent schema defect based on this run.
- The Compose workers now explicitly use ASPNETCORE_ENVIRONMENT=Development for this ephemeral test-only topology. Production validation and the worker's default loopback-only binding are unchanged.
- Exact-head CI must rerun and pass before claiming container validation. PR #35 remains open/draft; PR #34 remains separate and unmerged.


## BFF container harness — exact two-worker environment correction — 2026-12-16

- CI #348 failed because only worker-a had the test-only ASP.NET Core Development setting; worker-b still failed the production Data Protection certificate requirement. The earlier one-worker-only correction was incomplete.
- Both Compose worker definitions now explicitly set ASPNETCORE_ENVIRONMENT=Development. Exact-head CI #349 (run 49793042828, head ee8bf8d9f8b4a00bbdf98ca9d7d3d3efb8773c64) is queued/pending.
- Do not claim the container smoke test passes until #349 completes. PR #35 remains open/draft and unmerged; PR #34 remains separate.


## BFF container harness — exact-head CI #351 passed — 2026-12-16

- Exact-head CI #351 (run [49793119263](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/49793119263)) passed on PR #35 head `58ce55396edb3d3c379baa9f3168c21945a6fb2f`.
- Product .NET build/tests and Issuer Docker image build passed. The Compose smoke test verified two independent workers, shared PostgreSQL session visibility, and cross-worker Data Protection protect/unprotect.
- The test runner exited 0; the workflow removed workers, PostgreSQL, the shared key-ring volume and internal network.
- This first container slice does not yet cover OIDC refresh concurrency/fake issuer behavior, crash windows, container restart recovery, certificate rollover or coordinated backup/restore. Existing OS-process tests remain separate evidence.
- PR #35 remains open/draft/unmerged. No master changes, publication, deployment, production migration or RockPedia integration. Passing CI is not production approval.


## BFF container refresh-concurrency extension — in progress — 2026-12-16

- The prior harness documentation head `eee93907ee0ae2423ed7df69b1c8c931910a721b` passed exact-head CI #353 (run [49801531874](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/49801531874)). CI #352 was cancelled.
- Follow-up implementation branch: `test/bff-container-refresh-concurrency`.
- Added a deterministic test-only OIDC fake issuer with a controllable refresh-response gate and redemption counter.
- Compose now includes the private fake issuer alongside worker A, worker B and PostgreSQL. No ports are published; the Docker network remains internal; worker binding protection remains unchanged.
- Smoke runner now tests one refresh redemption under cross-container contention and verifies worker B observes the committed refreshed ticket after worker A completes.
- **Not yet validated:** exact-head CI for the new fake-issuer/refresh-concurrency code is required. Do not claim the scenario passes until the complete build and container smoke test succeed on the exact branch head.
- Remaining container scenarios: crash/restart recovery, certificate rollover and coordinated backup/restore. No merge, package publication, deployment, production migration or RockPedia integration.

- CI #354 (run `49809820134`) failed at compile time with CS1529 because the fake-issuer top-level block preceded the worker's `using` directives. The imports were moved to the file header in commit `c332175532f4be62e6e4d0c0c8e8eba19ffc3922`. Container smoke tests did not run in #354; a new exact-head CI is required.


## BFF container refresh-concurrency harness — cookie forwarding correction — 2026-12-16

- Exact-head CI #355 (run [49810227101](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/49810227101)) passed product .NET build/tests and Issuer Docker image build, but failed in the container smoke test.
- Worker A completed one fake-issuer refresh and returned HTTP 200. Worker B returned HTTP 401 before any PostgreSQL session lookup because the smoke test reused curl's worker-A host-only cookie jar against worker B; curl correctly did not send a cookie scoped to the other host. The failure was in test request routing, not evidence of a BFF refresh regression.
- Corrected the runner to extract the same opaque BFF cookie value and explicitly send it to worker B for contention and post-refresh checks. No BFF production code, authentication validation, network isolation or binding guard was weakened.
- Fix commit `09e67878a32a897a3806006839bd27dc4598c543`; exact-head CI #359 (run [49813026994](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/49813026994)) is in progress. The refresh-concurrency scenario remains unvalidated until the container smoke test passes on this exact head.
- Do not begin crash/restart recovery until the refresh-concurrency harness is validated. PR #35 remains open/draft/unmerged; no package publication, deployment, production migration or RockPedia integration.


## BFF container refresh concurrency passed; crash/restart extension in progress — 2026-12-16

- Exact-head CI #361 (run [49813177506](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/49813177506)) passed on `9680f0183767226f0da150eb6142a6d8aa2477d0`. Product .NET build/tests, Issuer image build and the full Compose smoke test succeeded.
- The log proves shared PostgreSQL sessions and Data Protection, exactly one fake-issuer refresh redemption during contention, and worker B reading worker A's committed refreshed ticket after completion.
- Follow-up branch `test/bff-container-crash-recovery` adds test-only abrupt process termination, Docker `on-failure:3` restart for worker A, deterministic expiry of the durable dispatch lease, and assertions that the ambiguous session is retired without replaying the refresh token. The independent successful concurrency scenario remains in the same runner.
- **Not yet validated:** exact-head CI must demonstrate Docker restart and pass the complete Compose smoke test before crash/restart recovery is claimed. Certificate rollover and coordinated backup/restore remain later scenarios.
- The new crash/expiry probes are conditional on explicit private-container test binding. No production BFF code or security validation was relaxed; the network remains internal, no ports are published and containers remain non-root.
- No merge, package publication, deployment, production migration or RockPedia integration.


## Container crash-recovery harness — first validation attempt — 2026-12-16

- CI #370 (run [49814201071](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/49814201071)) passed product .NET build/tests and Issuer image build but failed before reaching the new crash scenario. The cross-container Data Protection smoke request returned HTTP 400 because a script edit removed the escaped JSON quotes from its curl body.
- Restored the correct JSON quoting in commit `5551e1515e50db0a97feef6be12769103ef1861b`. This is a test-runner quoting correction, not a product Data Protection or crash-recovery defect. The worker crash/restart path remains untested until a complete exact-head run passes.


## BFF container crash/restart recovery validated — 2026-12-16

- Exact-head CI #373 (run [49814666689](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/49814666689)) passed on `f91e02d23f6f907861b9bee114b5860ecf19dc85`.
- The Compose logs confirm abrupt worker A termination via the test-only `FailFast` endpoint, Docker restarting the same container, the restarted worker becoming healthy, and worker B expiring the persisted dispatch lease.
- Worker B's BFF recovery path detected the expired ambiguous dispatch marker, retired the session, returned HTTP 401 and did not redeem the old refresh token again. The runner then also passed the independent single-redemption concurrent refresh scenario and cross-worker refreshed-ticket visibility.
- The runner exited 0 and Compose removed containers, PostgreSQL, the key-ring volume and internal network. The topology remains internal-only, with no published ports and non-root app containers.
- CI #370 was an earlier script-quoting failure before the crash scenario; corrected JSON quoting is included in the validated exact head.
- Next container validation slices: Data Protection certificate rollover, then coordinated database/key-ring backup and restore. This is not production approval. No merge, publication, deployment, production migration or RockPedia integration.


## BFF container Data Protection certificate rollover — in progress — 2026-12-16

- Follow-up branch `test/bff-container-certificate-rollover` starts from the exact-head crash/restart validation pass in CI #373.
- Added ephemeral old/new PFX generation in the private fake-issuer container and a shared certificate volume. Core workers use the old encryption certificate; dedicated rollover workers use the new encryption certificate and both old/new private certificates for decryption.
- The smoke runner will rotate a new Data Protection key on worker C, protect a new payload, and require worker D to decrypt both the old payload and the new payload using the overlapping decryption certificate set.
- **Not yet validated:** exact-head CI must pass the full build and Compose harness. The existing OS-process rollover test is separate evidence, not a substitute for this container-level test.
- No production security validation was relaxed; Compose remains internal-only, no ports are published, and all app containers remain non-root. The generated certificates are ephemeral test fixtures.
- Coordinated PostgreSQL + Data Protection key-ring backup/restore remains the next container validation slice. No merge, publication, deployment, production migration or RockPedia integration.


## Container-level coordinated backup/restore in progress — 2026-12-16

- Branch `test/bff-container-coordinated-backup-restore` starts from the exact-head validated certificate-rollover branch.
- The harness now adds an isolated PostgreSQL restore instance, a dedicated restored worker, a runner image with PostgreSQL backup tools, and separate backup/restored-key-ring volumes.
- The runner is being extended to create a custom-format database dump and key-ring archive as one coordinated bundle, restore both into independent containers, then verify a persisted BFF session and decrypt values protected both before and after certificate rollover.
- This implementation is **not validated** until exact-head CI completes and logs prove the restore assertions. It remains test-only; no production backup schedule, RPO/RTO, off-site custody, or production restore drill is implied.


- First coordinated restore CI (#396) reached the restore worker but failed because the extracted key-ring files were owned by the runner user and the application runs non-root. The runner image now executes the restore step as root and explicitly assigns the restored key-ring volume to .NET `APP_UID=1654`; rerun exact-head CI is pending. The failure was a test-harness filesystem ownership issue, not evidence of a broken key or database backup.


- CI #401 (run `49821825569`) passed .NET build/tests and Issuer image build but failed the Compose restore scenario. Root cause was a race, not merely ownership: Compose started the restored worker before the runner extracted the key ring, causing Data Protection to initialize against an empty volume and create a key too early. The runner's subsequent `chown` could not undo the startup failure. Added a readiness marker gate: worker E waits for `.restore-ready`; runner creates it only after database restore, key-ring extraction, `chown` to UID 1654 and permissions setup. Latest branch head `57dfd1a03ff1fffd15122a485854cd166efd2e8b`; exact-head CI is required before validation can be marked successful.


- CI #405 (run `49822618443`) failed during the expected worker-A crash/restart scenario, not during backup/restore. Root cause was the workflow's `--abort-on-container-exit` behavior: Compose cancelled the test runner as soon as the intentionally crashed worker exited, before its restart/recovery assertions or backup script. Build/tests passed (32 BFF, 50 Issuer, 24 PostgreSQL) and Issuer image build passed. Corrected the workflow to start Compose detached, wait specifically for the test-runner container to exit, print all Compose logs, and propagate that container's exit code. Backup/restore remains **not validated** pending a passing exact-head run.

- Hardened the detached runner lookup to include stopped containers (`docker compose ps --all --quiet test-runner`), avoiding a race if the runner exits before the first status poll. CI #408 is running on the immediately preceding revision and does not validate this final adjustment; a new exact-head CI result is required.


## Container-level coordinated backup/restore validated — 2026-12-16

- Exact-head CI #411 (run [49826425777](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/49826425777)) passed on `e59c097e46b0ab4274df401848593d8cb4bbeac6`, the exact head of PR #36. The job passed .NET build/tests, Issuer Docker image build, and the complete BFF container validation harness.
- Compose logs prove the dedicated runner created a coordinated custom-format PostgreSQL dump and Data Protection key-ring archive, restored the database into an independent PostgreSQL 17 instance, restored the matching key ring into a separate volume, and started a dedicated restored worker only after both restores completed.
- The restored worker became healthy, read the expected persisted BFF session (including the expected subject), and successfully unprotected both the pre-certificate-rollover and post-certificate-rollover payloads. The runner emitted: `Coordinated backup/restore passed: PostgreSQL session state and the matching Data Protection key ring were restored into independent containers.` It then emitted the complete container validation success summary and exited with code 0.
- The same exact-head run also completed the shared PostgreSQL/Data Protection, crash/restart without refresh replay, single concurrent refresh redemption, cross-worker refreshed-ticket visibility, and certificate-rollover scenarios.
- CI #411 validates the detached Compose workflow correction: intentional worker-A crash no longer cancels the test runner; the workflow waits for the runner container and propagates its exit code. CI #408 was on the preceding workflow revision and is not used as exact-head evidence.
- PR #36 remains open/draft and unmerged. This private ephemeral harness is not a production backup/restore drill and does not prove backup scheduling, retention, encryption-at-rest, off-site custody, RPO/RTO, point-in-time recovery, certificate private-key custody, or production readiness. No merge, publication, deployment, production migration, or RockPedia integration was performed.


- Documentation/quiescence-scope follow-up commit `9d5a9182e268df4cf97ca3c7f6e7511775fae8ce` passed exact-head CI #415 (run [49850698259](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/49850698259)). CI #413 (run `49850214866`) was cancelled and is not treated as validation evidence. No product or harness behavior changed in the follow-up.
- Review scope: the container harness captures after its mutating scenarios finish and issues no further source-worker write requests during capture, but it does not implement an explicit distributed writer-quiescence gate or test backup under concurrent live writers. The validated claim is paired-artifact restore in a sequential quiescent test window, not online backup coordination.

## Local container harness invocation correction — 2026-12-16

- Corrected the local run instructions on PR #36 branch `test/bff-container-coordinated-backup-restore` in commit `cfb4b136f984a9ef44883bd1a8f2c3bdc1a1dbfc`.
- The prior `--abort-on-container-exit` command could cancel the runner when worker A intentionally terminates during the crash/restart test. The new instructions start Compose detached, wait for the test-runner container specifically, propagate its exit code, print logs and clean up with an EXIT trap, matching the CI workflow.
- Documentation-only change; exact-head CI is required to revalidate the updated PR head. No merge, deployment, publication, or production migration.


## PR #36 — final exact-head validation — 2026-12-16

- Exact-head GitHub Actions CI #421 (run [49918544880](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/49918544880), attempt 1) passed on `6f27a1911d8c76060436c2fa79fd0dad385457bf`. Markdown links, product .NET build/tests, Issuer Docker image build and the complete multi-container BFF validation harness all succeeded.
- This run validates the final local harness invocation correction: Compose starts detached, the workflow waits for the dedicated test-runner container, propagates its exit code, prints logs and cleans up the test resources.
- PR #36 remains open, Ready for review, mergeable and unmerged. No review submissions, review threads or discussion comments were present at the latest check. The active `master protection` ruleset requires the `validate` status check and configures zero required approving reviews; independent review remains advisable but is not a repository merge requirement.
- The harness validates container-level PostgreSQL session sharing, Data Protection sharing, refresh concurrency, crash/restart without refresh replay, certificate rollover, and sequential quiescent paired PostgreSQL/key-ring restore. It does not establish production backup scheduling, retention, off-site/private-key custody, RPO/RTO, online backup under concurrent writers, or production readiness.
- No merge, deployment, production migration, package publication or RockPedia integration was performed.
