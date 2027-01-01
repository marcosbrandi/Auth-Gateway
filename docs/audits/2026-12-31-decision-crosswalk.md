# Decision Crosswalk — Clean Audit Rebuild Step B

> **sealed-closed-snapshot** — historical snapshot, superseded for current state by [Project Status](../project-status.md). Do not use counts, baselines, inventories or status claims below as current state.

**Date:** 2026-12-31  
**Base:** `master` `d1dc4f100b3d354102d59f96beccf5e8179b7008` (PR #116 merged; exact post-merge validation run 53044747513 succeeded).  
**Rule:** [Denominator and synchronization rules](2026-12-31-denominator-and-synchronization-rules.md).

This document maps every owner decision found in `PROJECT_MEMORY.md` (read in full, including duplicated snapshots), decision items 1–12, ADRs, architecture contracts, `AGENTS.md` and transversal decisions to exactly one disposition:

- **Existing** — a current roadmap criterion already names the separately verifiable result;
- **Existing\*** — a current criterion covers it only inside a composite and must be decomposed in Step C;
- **New** — no criterion names the result; a forgotten decision becomes a proposed atomic criterion in Step C;
- **Constraint** — a boundary, prohibition or gate with no point of its own;
- **Parked** — Proposed/Open/Deferred, outside the active denominator only with the named gate;
- **Contradiction** — sources disagree, or integrated code diverges from the decision; resolution is recorded here and status changes wait for Step D evidence review.

Step B does **not** close the denominator, publish a percentage, or change any criterion status. PRs #110, #114 and #115 were read as evidence only; nothing from that stack is treated as integrated or canonical.

## Items 1–2 — Responsibility boundary and external identity

| Decision | Source | Disposition |
|---|---|---|
| Auth-Gateway owns central account, federation, linking, authentication, session and policy; consumers own local profile, roles, permissions and business authorization | ADR-001 | Constraint; partial evidence in P2-01/P4-02. No generic boundary point. |
| Consumer maps identity only by validated `(iss, sub)`; email is never a key | ADR-001/002, identity model | Constraint + Existing\* P2-06/P4-02; separate central resolution from local provisioning. |
| Own database/user; a PostgreSQL server may be shared, tables and cross-database joins may not | ADR-001 | Constraint. P0-02 covers persistence, not this prohibition. |
| Consumer validates issuer, audience, signature, expiry and required claims | ADR-001/003 | New: consumer validation contract, related to P4-01/P7-09a. |
| Central deactivation/revocation propagates to sessions, grants and consumers | ADR-001, lifecycle | New. P1-09/P5-05–P5-10 cover sign-out-everywhere/BCL, not account/provider suspension. |
| ExternalIdentity is trusted issuer/provider namespace plus exact opaque external `sub`, never normalized or parsed | ADR-002, identity model | Existing\* P2-06; decompose exact-match and opacity. |
| One ExternalIdentity belongs to at most one Account; namespace+subject is unique | ADR-002 | New or decomposition of P2-06: uniqueness and concurrency are not named today. |
| One Account may hold 0..N ExternalIdentities | ADR-002 | New — forgotten. P4-03 is consumer-local linking and must not absorb central multi-identity. |
| Linking is explicit, with an authenticated Account and proof of control of the new identity | ADR-002 | New — forgotten; project memory confirms the central link/unlink/recovery flow is not integrated. |
| Another Account's identity is never moved by ordinary linking; account merge is a separate process outside the first release | ADR-002 | New for conflict rejection; Parked/constraint for merge. |
| Unlink preserves the Account and local profiles | ADR-002 | New: central unlink. |
| The last usable sign-in method cannot be removed without approved recovery | ADR-002 | New: unlink/disable guard. |
| Central `sub` remains stable across link/unlink | ADR-002 | New or linking sub-criterion. |
| Account plus first identity creation, and later link addition, are atomic and concurrency-safe | ADR-002 | New, one criterion each. |
| Link/unlink emit security audit events | ADR-002 | Existing\* P1-10; decompose by event or attach to the link/unlink criteria. |
| Email/display name are attributes; email never triggers link/merge and verification is never inferred from claim presence | ADR-002 | Constraint + Existing\* P2-06. |
| Users connect, enable, disable and unlink their own methods; disable is not unlink; user preference never overrides global/client policy | Identity model, LOGIN-02 | New — forgotten central enable/disable/unlink flow. P2-07 covers login eligibility only. |
| Effective availability is global ∩ client allowlist ∩ user-enabled/linked methods, enforced server-side | ADR-003, LOGIN-02, FLOW-02 | Existing\* P2-02/P2-07; decompose the three layers. |

## Item 3 — OIDC core, browser client and SPA credentialing

| Decision | Source | Disposition |
|---|---|---|
| Auth-Gateway is the OIDC Provider with central hosted login; consumers start at the authorization endpoint and never embed provider login | ADR-003, LOGIN-01/03 | New: hosted login. No current criterion names it. |
| Enabled upstream providers are a usage/configuration decision; no fixed initial set | ADR-003, REG-02 | Constraint/Parked. P2-10 is operational validation of the chosen set, not construction. |
| Authorization Code + PKCE S256 for browser clients, including confidential BFF | ADR-003, TOK-01, CLI-04 | Existing\* P1-02/P4-01; P1-02 names public clients and must be widened or split. |
| Consumer-owned confidential BFF is the browser standard; tokens, secret and verifier stay server-side; the browser receives only the consumer session cookie | ADR-003, TOK-01 | Constraint + Existing\* P4-01/P4-04. No shared Auth-Gateway BFF. |
| A public SPA exists only when registered and credentialed in the Auth-Gateway UI, with admin approval and admin block; uncredentialed SPA does not authenticate; block revokes access | CLI-05, TOK-01 | Existing\* P3-01/P3-02/P3-03 + New for block, authorize/refresh enforcement and audit. |
| Fine SPA conditions: storage, refresh persistence, scopes, lifetimes, topology | ADR-003, OIDC-04 | Parked/Proposed until owner decision; never inferred from CLI-05. |
| ID Token is for the OIDC client; Access Token carries an explicit resource audience; consumer roles stay local | ADR-003, TOK-09 | Existing\* P1-04a/P1-04b + constraint; exact audience/scope profile needs its own criterion. |
| Redirect and post-logout URIs are exact allowlist entries, no wildcard or open redirector | ADR-003, CLI-09 | Existing P3-04 for redirect; New for post-logout. |
| Discovery and JWKS are published | ADR-003 | Existing P1-01a/P1-01b. |
| OpenIddict 7.x with floor 7.10.1; OP session, Back-Channel Logout and lifecycle are Auth-Gateway's own extension; Duende is discarded and reopening needs explicit cost approval | ADR-003, OIDC-07 | Constraint/gate + Existing P0-02. BCL remains P1-09/P5-05–P5-10. |

## Item 4 — Token, session and lifecycle

| Decision | Source | Disposition |
|---|---|---|
| SSO reuses the central session across clients, but every authorization repeats independent access/provider/scope/audience/consent checks | FLOW-01 | New or decomposition of P1-03/P1-06. SSO is not authorization. |
| A reused session from a provider the client does not allow requires fresh authentication through an allowed provider, or denial | FLOW-02 | New or decomposition of P2-07. |
| Explicit consent only for sensitive scopes; remembered and revocable; ordinary login shows no consent screen; authentication is not consent | FLOW-03 | New — forgotten. Separate issuance, remembering, expansion and revocation. |
| One grant per user+client, reused across logins; revocation cuts access; a new sensitive scope requires consent and expands the same grant | FLOW-04, TOK-06 | New. Refresh families per grant+session+resource refine, not contradict, this decision. |
| Authorization code lives 2 minutes, is single-use and bound to client, redirect, PKCE and session | FLOW-05 | New. P1-02 covers PKCE only. |
| Central session: 8 hours idle, 7 days absolute | FLOW-06 | Existing P1-06. |
| Refresh rotates atomically with client single-flight and no grace window; a lost response requires reauthentication | FLOW-07, TOK-04 | Existing\* P1-07 issuer side and P4-05 BFF coordination; decompose replay, concurrency and lost response. |
| `offline_access` is off by default, only for a credentialed client, as a sensitive scope requiring consent | FLOW-08 | New — forgotten. |
| Sign-out leaves only that app by default; sign-out-everywhere is a separate explicit option with confirmation/antiforgery and Back-Channel Logout | FLOW-09, TOK-07/08 | Existing\* P1-08/P1-09/P4-06/P4-07/P5-05–P5-10; New for global confirmation/antiforgery if decomposition does not name it. |
| Unlink/disable of an identity revokes dependent sessions using immutable provenance | FLOW-10 | New — forgotten. |
| Step-up preserves `sid` and appends an immutable authentication event | FLOW-11 | New — forgotten. Assurance taxonomy (`acr`/`amr`) remains Proposed. |
| Access token is a 5-minute JWT; residual validity until expiry is accepted, with no promise of instant offline revocation | FLOW-12, TOK-02/03, DATA-09 | New: format, lifetime and residual validity. P1-04a names claims/scopes only. |
| A consumer local session never exceeds the central ceiling and never survives the central session without reauthentication | FLOW-13, TOK-10 | New or decomposition of P4-04/P4-06. |
| OP sessions/`sid`, per-client grants, per-resource refresh families and token-entry associations are separate inventory | TOK-06 | Existing P1-12/P1-13/P1-14/P1-15. |
| Claims profile: stable `iss`/`sub`, explicit `aud`, minimum scopes/claims, `sid` in the ID Token and not baseline in the Access Token, local roles | TOK-09 | Existing\* P1-04a/P1-04b/P1-05 + New for the exact profile. |
| Machine-to-machine/service flow is deferred from the first release | TOK-12 | Parked. The service category in P3-03 does not close flow, credential, audience, scope or audit. |

## Item 5 — Client registration

| Decision | Source | Disposition |
|---|---|---|
| New client by request in the UI plus admin approval; neither free self-service nor admin-only creation; no authentication before approval; client ID unique and immutable | CLI-01 | Existing\* P3-01/P3-02 + New for rejection, ID immutability and pre-approval denial. Contradiction: the integrated request handler requires an administrator, diverging from “not admin-only creation”; P3-01/P3-02 are broader than the evidence. |
| Client Manager delegation is limited: view metadata, select the own client's provider allowlist, generate safe JSON, view redirect URIs and request changes, view docs/status and authorized audit history; everything else is admin-only | CLI-02 | New — forgotten. Only the allowlist touches P3-05. Each delegated permission and each prohibition needs atomic criteria. |
| Only an admin changes redirect URIs; a manager requests the change | CLI-03 | New: admin-only authorization plus change-request workflow. P3-04 is the allowlist, not who may change it. |
| Browser default is the confidential BFF | CLI-04 | Constraint + P4-01; no separate point. |
| SPA credentialing and admin block | CLI-05 | Mapped under item 3; not counted twice. |
| Grant types beyond Authorization Code + PKCE | CLI-06 | Parked/Proposed; add to the parked register. P1-02/P4-01 do not close this decision. |
| Strong generated secret shown once, hash-only; assisted rotation with short overlap; `private_key_jwt` optional; mTLS out for now | CLI-07 | Existing P3-06/P3-07 for shown-once/verifier. New for rotation overlap, `private_key_jwt`, credential audit and compromise effect. mTLS Parked. Contradiction: rotation currently replaces the OpenIddict secret immediately and the previous verifier is written but never read, diverging from the decided overlap. |
| Explicit audience and least-privilege scopes; no consumer roles | CLI-08 | Parked/Proposed, add to the register, plus the local-roles constraint. |
| Separate exact HTTPS allowlists for redirect, post-logout, origin/CORS and Back-Channel Logout; no wildcard; BCL destination blocks private/metadata IPs, resists DNS rebinding and never follows redirects; PKCE S256 without downgrade; client/redirect validated before the login page | CLI-09 | Existing\* P3-04/P1-02 + New for post-logout, origin/CORS, BCL anti-SSRF, pre-login validation and audited callback changes. P2-03/P2-04 are upstream-provider protections, not client BCL destinations. |
| One registration per environment (dev/hml/prd) with separate IDs, redirects, credentials, audiences and provider policy; dev holds no production scopes | CLI-10 | New — forgotten. An environment field alone does not prove separation or enforcement. |
| Suspension/block stops new flows, revokes grants/refresh, enqueues BCL, notifies the Client Manager, preserves audit and leaves issued JWTs to their 5-minute expiry; decommission is a separate state | CLI-11 | New, decomposed. No current criterion names client suspension. |
| Domain verification for Client Managers | CLI-12 | Parked, already registered. |
| Closed client types: confidential BFF, credentialed SPA, service/machine; native is outside the closed set | CLI §2/§13 | Existing\* P3-03 for categories; Parked for native and for the service flow. P3-03 must not imply a delivered service flow. |
| Mandatory audit of creation, approval, change, rotation and block with actor, target, timestamp, outcome, changed fields without secrets, reason and correlation | CLI §11 | New. P1-10 is issuer audit, not this catalog. |
| One client per runtime boundary; credentials never reused across apps or environments | CLI §1/§5 | Constraint. Conceptual registration fields are not an approved schema. |

## Item 6 — Registration and client access

No REG decision has a current criterion. P1-03/P2-07 address client/provider eligibility, not Account creation or per-client access.

| Decision | Source | Disposition |
|---|---|---|
| Per-client access policy: open, invitation-only or assigned-only, plus a global emergency switch | REG-01 | New. |
| A new consumer client defaults to open through enabled providers | REG-02 | New; which providers are enabled is a usage constraint, not construction. |
| Rockpedia is open, separate from the restrictive admin portal | REG-03 | New as policy capability; Rockpedia's configuration itself is usage. |
| The first-party admin portal is restrictive, with no public signup; only designated/invited administrators enter | REG-04 | New. |
| Invites are client-bound, single-use, expiring and hash-only, with revocation and audit; email is only a hint | REG-05 | New, atomic and concurrency-safe with Account creation. |
| An existing Account gains no automatic access to a closed client; policy is re-evaluated at every authorization, including SSO | REG-06 | New. P1-03 only touches this. Contradiction to verify in Step D: an open client with any assignment currently behaves as closed. |
| An Administrator or the responsible Client Manager may invite | REG-07 | New, depends on invites and on the CLI-02 role. |
| Email/domain match never proves identity, linking, recovery, admin status, invite or authorization | REG-08 | Constraint, counted once with ADR-002/SEC. |
| Emergency switch stops new registrations without disabling existing Accounts | REG-09 | New. |
| Layered anti-abuse without closing open registration: per-IP/per-account rate limits, provider/email verification where applicable, new-account quarantine with no closed-client or sensitive access until checks pass, generic non-enumerating errors | REG §8 | Existing\* P1-11 for login/token/provider/bootstrap limits; New for registration limits, verification, quarantine and non-enumeration. |
| Account creation plus first ExternalIdentity is atomic; a new account is a User, never an Administrator; creation is idempotent under concurrency | REG §2/§4 | New + constraint. |
| **Activation after quarantine:** a `Pending` account reaches neither closed clients nor sensitive actions until verification passes, then becomes `Active` | REG §8 | New, critical and forgotten. Integrated code creates `Pending` accounts and blocks closed/sensitive access, but no `Pending → Active` transition, verification, UI, audit or criterion exists; first-admin bootstrap requires an active account. The exact verification mechanics remain Proposed, but the outcome “approved verification activates the account” must enter the denominator. |
| Rate-limit values, verification/quarantine mechanics, invite lifetimes and emergency-switch procedure/audit | REG §10 | Parked/Proposed; add to the register with an owner-approval gate. |

## Item 7 — Dynamic providers, hosted login, wizard and preferences

| Decision | Source | Disposition |
|---|---|---|
| Provider registry is data-driven over code adapters; a new protocol requires reviewed code; only an admin creates, tests, enables and disables global instances; a manager only selects the own client's allowlist | ADR-006 dynamic registry | Existing\* P2-01/P2-02/P3-08 + New for per-operation admin authorization, edit/update, generated callback URI display, namespace change as migration and provider-change audit. |
| Provider secrets are write-only, encrypted at rest under an external key and rotatable without ever returning the old secret | ADR-006 dynamic registry | Existing\* P3-09 for write-only; New for encryption at rest, key management and rotation. |
| Test before enabling; anti-SSRF issuer/discovery validation | ADR-006 dynamic registry | Existing P3-10/P2-03/P2-04; deterministic tests remain P2-08. |
| Disabling blocks new sign-ins without deleting linked identities; deletion only with no linked identities, otherwise decommission/tombstone | ADR-006 dynamic registry | New — provider lifecycle is incomplete and no delete/decommission route exists. |
| Microsoft account types, separate secret-storage service, health/test semantics, second-admin approval and non-OIDC OAuth in the first release | Dynamic provider §13 | Parked/Open; add to the register. Admin roles and audit retention are already decided under item 8 and must leave the open list. |
| Central hosted login page | LOGIN-01 | New; mapped under item 3, counted once. |
| Effective provider set is the three-layer intersection, enforced server-side | LOGIN-02 | Existing\* P2-07. Contradiction: P2-07 claims the user layer while central preferences/linking are not integrated; Step C must separate the user layer into its own criterion. |
| The public login URL is the standard OIDC authorization endpoint, with no arbitrary return URL | LOGIN-03 | New/constraint. |
| No iframe; the optional Blazor component only presents and starts the flow, with no per-provider parameters, dynamic discovery and enabled providers as usage data | LOGIN-04, BLAZOR-02/04 | Existing\* P4-14 + New for runtime discovery, local subset intersection, server-side hint revalidation and adding a provider without package update or redeploy. |
| Consumer SDK/redirect helper | LOGIN-05 | Parked, already registered. |
| Client branding/logo and single-provider auto-redirect | LOGIN-06/07 | Parked/Open; add to the register. |
| A local `Providers` subset and an OIDC hint only narrow presentation and never grant access | Hosted login §3 | Constraint; hint representation Parked. |
| Consumer wizard: an authorized owner sees available instances, selects and saves the allowlist server-side, generates consumer-safe JSON without secrets, uses stable keys, revalidates stale/disabled entries, audits and shows examples | Consumer provider setup wizard | New. P3-05 is allowlist persistence/enforcement through the admin portal, not the wizard; the wizard document states no UI or API is integrated. |
| Wizard page location, permission model, immediate save versus review, snippet content, other frameworks and download | Wizard §7 | Parked/Open; add to the register. |
| Users connect, enable, disable and unlink their own sign-in methods; the user never supplies provider ClientId/Secret; email never links; the last usable method is protected | User provider preferences | New. The source states no UI, API or persistence is integrated. P4-03 is consumer-local BFF linking, explicitly not this. |
| Account-wide versus per-client enablement, visibility of providers without a client, disabled/decommissioned display and preference persistence location | Preferences §9 | Parked/Open; add to the register. A recommendation is not a decision. |
| Blazor component distribution, WASM/Server compatibility, styling and versioning | BLAZOR-01/05/07/08/09 | Parked/Proposed/Open. P4-14/P7-02 presuppose a package whose distribution is still Proposed; the gate must be explicit before counting. |
| Discovery invariants, Authorization Code + PKCE and no custom JavaScript for the component | BLAZOR-03/06 | Constraint. |

## Item 8 — Account security, recovery and administration

| Decision | Source | Disposition |
|---|---|---|
| Critical actions require reauthentication no more than 5 minutes old, bound to session and operation, never inferred from a cookie | SEC-01/02 | New. |
| Separate inventory of OP session/`sid`, per-client grant, refresh family and immutable provenance; step-up preserves `sid` | SEC-03 | Existing\* P1-06/P1-12/P1-13 + New for durable provenance and the step-up rule. Exact model Parked/Proposed. |
| Unlink/disable revokes only the sessions/grants of that identity | SEC-04 | New. |
| Account suspension revokes everything and denies new tokens | SEC-05 | New. |
| Removing the admin role revokes admin sessions/grants and re-evaluates immediately | SEC-06 | New. |
| Five-minute JWT with accepted residual validity | SEC-07 | New/constraint; mapped under item 4, counted once. |
| One-year non-authenticating tombstone; re-link only to the previous Account with fresh proof and step-up; another Account only through a controlled process; every step audited | SEC-08/09 | New. Account deletion/legal retention Parked. |
| Recovery ladder: another linked identity, then single-use recovery codes, then controlled support with dual control, delay/notification and audit, then last-admin break-glass; no email shortcuts, impersonation or silent merge | SEC-10 | New, decomposed into recovery codes, support process and break-glass. Account merge Parked outside the first release. |
| Audit is append-only, minimized, secret/token-free, with defined event families, audited audit access and integrity/export | SEC-11 | Existing\* P1-10 + New for the properties and catalog. |
| Retention: security/administration audit 2 years, access logs 1 year, then purge or anonymize | SEC-12 | New, with a major contradiction: P5-03/P5-04, README, status, project memory and the token-entry ADR still describe a 365-day security-audit purge. Step C must rewrite P5-03/P5-04 for two years and add the one-year access-log criteria separately. |
| Profile refresh updates only allowlisted claims without re-keying identity or granting roles; `auth_time`/`amr`/`acr` count only from a provider configured for that trust; distinct subjects at one provider are distinct identities | SEC-13/14 | New. Profile fields, precedence and trigger Parked/Open. |
| First-admin bootstrap by a one-time out-of-band secret: single-use, expiring, dead forever after completion; email is only a locator; identity linking is explicit before completion; idempotent, concurrency-safe and audited, with no reopening | Item 8F, credentials §3 | New, decomposed. P3-11/P3-12 are procedure and review, not the decided mechanism. |
| The portal authenticates through the same federation as a first-party client with no local password; two roles, User and Administrator; promotion/demotion is admin-only with step-up, no self-change, audit and last-admin protection; internal roles never become consumer roles; enforcement is server-side | Credentials §2/§4/§5/§7 | New + constraint. No current criterion names roles. |
| Future personal API keys with scopes, expiry, hash storage, revocation and audit, never replacing OIDC | Credentials §6.1 | Parked; add to the register. |
| Multiple explicitly linked identities, conflict rejection, last-method guard, retention and profile rules | Account linking AL-01–AL-09 | Mapped to SEC and preferences above; AL-08 merge Parked. Never counted twice. |

## Item 9 — Durable BFF session, refresh and logout

| Decision | Source | Disposition |
|---|---|---|
| Dedicated BFF DbContext in the consumer database/schema; the consumer provisions and migrates; no automatic `Database.Migrate()` in production | 9A | Existing P4-04/P4-11; consumer migration is a constraint plus P5-13a/P7-05. A business-DbContext placement stays rejected without a new owner decision. |
| Opaque hash-only cookie handle, Data Protection payload, durable key ring shared only by that consumer's replicas; key loss/change or restore without compatible keys fails closed into reauthentication | 9B | Existing P4-04 for runtime; P5-13a/P5-14b/P7-04/P7-06 for operation and drills. |
| Distributed lease with fencing and conditional commit; revocation/expiry win; an expired lease never authorizes reuse; ambiguous refresh requires reauthentication; no idempotency extension | 9C, DATA-08 | Existing P4-05/P5-11, counted once. Grace-window and idempotency rejections are constraints. |
| Local lifetimes inside the central ceiling, bounded batch cleanup, short retention of revoked/expired records and logout replay, then purge | 9D | Partially existing: ceiling in P4-04 and tested cleanup operation, but no explicit criterion. Fold the operation as P4-04/P4-11 evidence; scheduling/retention ownership is a consumer constraint toward P5-11/P5-13. The “short” duration itself is undecided and not yet countable. |
| Back-Channel Logout for confidential BFF with mandatory `sid`, durable at-least-once outbox, acknowledgement only after durable local invalidation, central revocation proceeding while the consumer is down | 9E | Existing P4-08/P4-09 for reception/replay and P5-05–P5-10 for issuer delivery. Contradiction: the stored Logout Token material is not populated and a code comment says it is generated at delivery time, against DATA-06's stable encrypted token; P5-06 already captures the gap. |
| Local-first RP-Initiated logout; OP failure never undoes local logout; the refresh token is revoked on logout; short Logout Token with restricted algorithms; replay retained only for the necessary window | 9F | P4-06 is too vague and hides a gap. Split in Step C: local logout plus local-first RP-Initiated, and refresh revocation on logout including local-only logout and OP unavailability. Integrated evidence shows no revocation-endpoint call, so a refresh family can survive local logout until expiry. |

## Item 10 — BFF public API principles and frozen hooks

| Decision | Source | Disposition |
|---|---|---|
| Packages are `AuthGateway.Bff`, an optional EF adapter and `AuthGateway.Templates`; no `.Core`/`.Abstractions`/`.AspNetCore` split in the first iteration | 10A | Existing P4-15 for Templates and gated P7-02 for publication; anti-split is a constraint. Whether P7-02 includes Templates and any Blazor package must be explicit at freeze. |
| Login/session/csrf/logout endpoints; minimal session DTO without tokens, raw claims, roles or permissions; projection belongs to the consumer | 10B | Existing P4-01/P4-07 plus freeze in P4-12. Exact DTO and routes are not frozen yet. |
| Fail-closed configuration: strong authority/client/callback/cookie/session validation; production never starts without credential, durable store and persistent keys; secrets stay server-side | 10C | Existing behavior without a named criterion; fold as P4-04/P4-12 evidence rather than a new point. |
| Narrow extensibility; raw framework options are not the primary API; no hook disables PKCE, state, nonce, issuer/audience validation, secure cookie or antiforgery | 10D | Constraint plus P4-12 freeze. A future escape hatch needs a new owner decision. |
| Same-origin Blazor WASM baseline, no custom JavaScript, CSRF token only in memory; sibling subdomains only later with exact CORS and browser tests; cross-site third-party cookies out | 10E | P4-14 mixes two deliveries. Split in Step C: same-origin Blazor WASM integration proven in a real browser, and the optional login component from item 7. Sibling-subdomain Parked with its gate; cross-site rejected by constraint. The browser proof is a declared freeze precondition, so it gates P4-12. |
| Frozen hooks: provisioning before ticket/cookie with denial issuing no session; one-time linking bound to local user/session preserving the original session without a new cookie; email never links; hook signatures are frozen | 10F | Existing P4-02/P4-03, with a partial freeze inside P4-12. Split P4-12 in Step C into frozen hook signatures and the remaining options/DTO/routes/registration/DI/credential-provider/template/versioning freeze, so partial completion stops being invisible inside one Pending. |

## Item 11 — Logical persistence model

| Decision | Source | Disposition |
|---|---|---|
| Aggregate inventory and invariants | 11A | No umbrella criterion; each aggregate maps to its functional criterion. Contradiction: some aggregates exist as schema without a write path, and others are missing entirely. Table presence is never delivery. |
| Single grant per Account+Client with separate refresh families per session/resource | 11B, DATA-03 | Existing P1-12/P1-13. The older grant-per-session proposal is superseded in its own document. |
| OpenIddict owns protocol artifacts; Auth-Gateway owns account, identity, session, grant, consent, revocation and audit; no duplicated state | 11C, DATA-02 | Existing P0-02/P1-12; the boundary is a constraint. Known redundant verifier fields are duplication debt to record, not a new criterion. |
| Codes and refresh tokens only as hashes, client secret only as verifier, provider secret write-only encrypted, signing keys outside the database, stable encrypted Logout Token retry payload | 11D, DATA-06 | Existing P3-06/P3-07/P3-09/P5-06; signing keys toward P5-14b/P7-04. A database dump yielding no usable credential is a transversal constraint. |
| Transactional invariants: concurrent first sign-in creates one account, code redemption has one winner, refresh rotation is atomic, unlink revokes and enqueues in one transaction, revocation plus outbox are atomic | 11E | Existing P1-07/P1-12/P5-05; unlink/disable belongs to the account-lifecycle criteria from items 2/8. Counted once. |
| Append-only immutable audit with 2-year/1-year retention; step-up assurance bound to identity/provider evidence and fail-closed if revoked | 11F, DATA-07/10 | Retention mapped under SEC-12. Tamper-evidence mechanics are still open and append-only is currently code convention only: Parked with a mechanics-decision gate, or an explicit Pending criterion if Step C prefers it active — never silent. |
| Physical provider and transaction behavior | DATA-01 | Contradiction, stale: marked Open while PostgreSQL/EF Core/Npgsql are the integrated choice under P0-02. Step E must record it as decided in fact; the BFF core stays provider-neutral by constraint. |
| Scope-set representation | DATA-04 | New criterion or named expansion. The de facto implementation is a canonical ordered string without normalized rows, consent lookup ignores resource and policy version, and material policy change does not demonstrably invalidate consent. |
| One-year tombstone reserving `(issuer, subject)` with the identifier protected at rest | DATA-05 | Fold into the tombstone criterion from SEC-08/09, naming at-rest protection; the subject is currently stored as indexed plaintext. |
| No refresh grace window or idempotency extension | DATA-08 | Existing P4-05/P5-11, counted once with 9C. |
| Five-minute JWT with accepted residual validity; online checking only if a future operation requires it | DATA-09 | New lifetime criterion mapped under item 4; introspection/online check Parked with an immediate-revocation gate. |
| Assurance aggregation | DATA-10 | Mapped under SEC; counted once. |

## Item 12 — Hosting deferred

| Decision | Source | Disposition |
|---|---|---|
| ADR-005 stays Proposed until the joint final phase; VPS + Docker Compose + Nginx + GHCR is a non-binding reference only | ADR-005 | Parked, already registered with the joint-decision gate. The reference selects no vendor, region, hostname, database placement, keys, backup or monitoring, and authorizes no deploy. |
| Deployment topology, production secrets/keys, migration rehearsal, backup/DR drills and production approval | P7-03/P7-04/P7-05/P7-06/P7-10 | Existing as final-phase gates, not as commitment to the reference topology. Production migration and cutover remain separate gates. |

## ADRs and transversal decisions

| Decision | Source | Disposition |
|---|---|---|
| Clean Architecture, Vertical Slices and lightweight CQRS in a modular monolith; no endpoint-only rules, generic repository/UoW without need, mandatory mediator/bus, custom crypto/OIDC or shared consumer database | ADR-004 | Existing P0-01, currently Partial: no Application boundary is demonstrated and admin handlers perform validation, authorization, EF access and audit in the host. Rejections are constraints. An optional Step C split separates stack/coarse boundaries from application-boundary placement, with the denominator effect stated explicitly. |
| Dynamic provider registry | ADR-006 (registry) | Mapped under item 7, counted once. |
| Token-entry, session and refresh-family association with bounded cleanup | ADR-006 (token entry) | Existing P1-12–P1-16 and retention criteria P5-01–P5-04. Dated sections still citing 365-day audit retention and a Draft PR are superseded history. |
| Two distinct ADR-006 records, unrenumbered | Project memory | Constraint of record; renumbering is Parked pending an owner decision and both records are cited by title/file until then. |
| DEV is Aspire plus Docker: independent Auth-Gateway development with issuer and PostgreSQL as containers and a persistent volume; integrated ecosystem development shares one PostgreSQL with separate database/user per app; build, test and migration run in containers without a host runtime; secrets stay out of image and Git with a documented example; commands are documented and accepted on a clean workstation | ADR-007, DEV-only | New P0 criteria. The stack evidence proposes one Partial criterion and under-dimensions this decision. Step C should separate independent DEV execution, integrated ecosystem DEV with its joint AppHost ownership gate, and reproducible containerized build/test/migration with documented commands. Compose is an auxiliary artifact, never the source of truth. Development auto-migration is not production behavior. |
| SSE is the exclusive future one-way server-to-browser transport when a live-update feature exists; HTTP stays authoritative; SignalR is rejected with no fallback; no endpoint is owed without a feature | ADR-008 | Constraint, trigger-based, no criterion. A future approved feature is born with its own criterion covering stream authentication, minimum data, bounds/heartbeat and HTTP reconnect. |
| Repository artifacts in English; focused branch and PR; nothing direct to `master`; exact Repo-Governance v1.5.0 baseline; no production, deploy, production-migration, package-publication or consumer-cutover claim without separate evidence and approval | Project memory, `AGENTS.md` | Constraints/gates. P0-04 covers governance adoption. Post-v1.5.0 governance content stays Parked until published and adopted by its own PR. |
| Cross-repository project memory is read before consumer-facing work; live refs and exact SHAs are verified before acting; `PROJECT_MEMORY.md` is updated on the working branch; CI evidence applies only to the exact SHA tested | `AGENTS.md` | Constraints mapping to P0-03/P0-07 and release gates. No separate point. |
| Merged-branch cleanup requires exact successful validation and preserves open-PR head/base branches; abandoned branches require reviewed classification; no manual branch deletion | Governance, cleanup workflows | Existing P0-05/P0-06a/P0-06b plus constraints. The reviewed cleanup schedule runs only over a finite versioned allowlist with exact SHAs; it is not historical backfill. |
| MudBlazor page/layout/form/table/dialog/dashboard standard, home as dashboard, logged-in user menu at top-right, same pages/routes/endpoints for Admin, user and Visitor with no separate admin area, English UI; premium templates are visual reference only | `AGENTS.md` owner standard, 2026-12-17 | Contradiction requiring an owner scope decision. No Blazor/MudBlazor project exists in the integrated tree; issuer UI is server-side HTML with a literal separate `/admin` surface, while the reusable login component contract decides the opposite for that component: framework-neutral and consumer-stylable. Step C must not silently create a dashboard criterion or discard the standard. The owner decides whether the standard governs consumer application UIs and future Auth-Gateway Blazor UI with explicit exceptions for the framework-neutral component and hosted login/admin surfaces, or applies literally to issuer login/admin as well, creating Pending UI criteria. Until then it constrains any new UI. |
| N+1 avoidance rule proposed in PR #68 | Project memory | Parked/proposed: not integrated into `master`, therefore not an adopted criterion until its own disposition. |
| `AuthGateway.Templates` is the required future template name; reusable components/templates are not integrated; the BFF API is unfrozen and packages unpublished | Project memory | Existing P4-14/P4-15/P4-12/P7-02. |

## Contradictions carried into Steps C–E

1. `PROJECT_MEMORY.md` contains duplicated snapshots with different baselines, criterion totals and statuses for P0-07, P1-17, P2-04 and P3-06/P3-07. It is history and decision evidence, never the denominator.
2. Composite criteria P1-03, P1-04a/b, P1-06, P1-07, P1-10, P2-07 and P3-01/P3-02 absorb several independent decisions and must be decomposed before the denominator closes.
3. P4-03 consumer-local linking must never be read as central Account/ExternalIdentity linking.
4. TOK-05 still presents client authentication as open after CLI-07 decided secret, optional `private_key_jwt` and no mTLS for now; the token contract is stale.
5. ADR-003 still lists ID-token lifetime, audiences, scopes, claims and userinfo as open while integrated code uses a 5-minute ID token and a fixed scope set. Implementation does not replace an owner decision.
6. ADR-002 lists freshness, unlink sessions, tombstone, recovery, profile refresh and audit retention as open; item 8 later decided them. The ADR is stale, not contradictory in intent.
7. Client request requiring an administrator, missing Client Manager delegation, ineffective secret-rotation overlap, missing invitation-only policy, missing emergency switch and missing `private_key_jwt` are forgotten or divergent decisions, not detail inside P3-01–P3-07.
8. Open registration creates `Pending` accounts with no activation path; account creation, quarantine, activation and client access must become separate criteria.
9. BFF and logout contract documents still describe themselves as unimplemented, POC-only or unauthorized while P4-01–P4-11 are integrated; their principles remain valid and their status lines are superseded.
10. Roadmap evidence for P4-04 describes an in-memory default that no longer matches startup behavior, which fails closed outside Development without a durable store. The status may stand; the evidence text must be corrected in Step D/E.
11. `SHARED-GOVERNANCE.md` still describes the roadmap as proposed by an open PR and the tracking issue as undefined; both are superseded by the integrated roadmap and issue #57, without changing P0-04.
12. Overview and status texts that describe the whole project as target foundation, no production implementation, or older baselines and inventories are dated snapshots to supersede explicitly in Step E.

## Parked register additions from this crosswalk

Already registered in Step A: ADR-005, LOGIN-05, CLI-12, TOK-12, fine SPA conditions, BFF freeze/publication, production migration/deploy/cutover and unpublished Repo-Governance changes.

Step C must add, each with its gate: CLI-06 grant types, CLI-08 scope/audience model, LOGIN-06 branding, LOGIN-07 auto-redirect, login hint representation, REG operational values and mechanics, dynamic-provider open items, wizard open items, preference open items, BLAZOR distribution/compatibility/styling/versioning, native clients, mTLS, account merge, personal API keys, account deletion/legal retention, exact SEC-03 model, SEC-13 profile fields, ADR-006 renumbering, joint integrated-DEV AppHost ownership if not kept active with a gate, future SSE features, DATA-07 tamper-evidence mechanics if not made an active Pending criterion, and online token checking.

## Next step

Step C decomposes composites, adds the New criteria above exactly once under their most specific phase, folds constraints without points, completes the parked register and proposes the closed denominator per phase for owner approval. No percentage is calculated until that denominator is approved and Step D evidences every Completed/Partial status against integrated code and tests.
