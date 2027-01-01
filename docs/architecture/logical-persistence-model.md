# Auth-Gateway Logical Persistence Model and Transaction Invariants

**Status:** Logical model decided by the owner on 2026-12-12 (item 11, decisions 11A–11F below). Physical schema, EF mappings and migrations for the implemented slices now exist in master; the full logical inventory is not fully implemented. This document remains the logical model and does not authorize additional schema changes or production migration. See the roadmap and current-state audit for the implementation boundary.
**Date:** 2026-12-05; owner decisions registered 2026-12-12
**Scope:** Auth-Gateway identity, OIDC authorization, OP sessions, grants, refresh rotation, consent and revocation persistence.

This document defines logical records, relationships, uniqueness expectations and transaction boundaries independently of ORM/provider choices. Subsequent implementation PRs introduced physical schema, mappings and migrations for selected slices; the complete logical inventory is not implied to be implemented. This document does not authorize additional schema changes or production rollout.

## Owner decisions (item 11, 2026-12-12)

Decided one by one by the owner; this section prevails over any older proposal wording below, which is retained as rationale.

- **11A — Aggregate inventory and invariants approved as proposed.** Account, ExternalIdentity (with link events and tombstone), Provider, OidcClient and its policies, ClientAssignment, UserConsent (with events), OpSession, AuthenticationEvent (with dependencies), AuthorizationTransaction/Code, ClientGrant, RefreshTokenFamily/Token, RevocationEvent, LogoutDelivery (with attempts) and SecurityAuditEvent/Outbox are distinct logical records with the uniqueness rules and irreversible terminal states in sections 2, 4 and 7. This approves which facts exist, not any table, column or migration.
- **11B — Single grant per user+client, separate refresh families.** There is one logical ClientGrant per (Account, Client), reused across logins; revoking it cuts all access at once and a new sensitive scope consents and expands the same grant (item 4, FLOW-04). Refresh-token families are separate per OP session/resource context and hang off that single grant, so a compromised refresh kills only its family. This reconciles and supersedes the older proposal below of one grant per (Account, Client, OP session, resource).
- **11C — OpenIddict boundary.** OpenIddict (selected in item 2) owns only its protocol artifacts (codes, tokens, internal authorizations) through its supported stores. Account, ExternalIdentity, OpSession, ClientGrant, UserConsent, revocation and audit are Auth-Gateway-owned aggregates. State is not duplicated between the library stores and the owned aggregates; where both reference the same fact, one side is authoritative and the other holds only a reference.
- **11D — Secret protection.** Authorization codes and refresh tokens persist only as keyed hashes; client secrets persist only as one-way verifiers; upstream provider secrets are write-only and encrypted at rest; signing keys live outside the database in protected key storage; the Logout Token used for delivery retries is one stable signed token persisted encrypted until delivery completes (never regenerated with a new `jti` per retry, never logged). A database dump alone must not yield a usable credential.
- **11E — Transaction invariants approved as proposed** (section 5): concurrent first sign-in resolves to one Account/identity; code redemption has exactly one winner; refresh rotation is atomic; unlink/disable revokes dependent sessions/grants and enqueues logout delivery in the same transaction; central revocation and its outbox/delivery records commit atomically, independent of consumer availability.
- **11F — Audit and assurance.** Security audit events are append-only and immutable (retention per item 8E as amended by DEC-149: security/administration events 365 days, access logs 1 year). Step-up assurance is bound to the identity/provider evidence that proved it (AuthenticationEventDependency); if that evidence is revoked (unlink/disable/compromised provider), the assurance no longer counts and critical actions fail closed until fresh step-up.

## 1. Persistence principles

1. Persist each security concept according to its own lifecycle. Account, ExternalIdentity, OP session, authentication event, client assignment, consent, authorization transaction, client grant, refresh-token family and consumer notification are not interchangeable.
2. Auth-Gateway is authoritative for central identity and authorization. Consumer business roles and consumer-local sessions are not owned here.
3. Use stable internal primary keys. Expose only protocol identifiers designed for external use (iss, sub, sid, client_id and token values).
4. Use immutable event/history records for security-relevant transitions. Mutable current-state records may be maintained as projections, but must not erase audit history.
5. Enforce security invariants in the database as well as application logic wherever practical: foreign keys, unique/check constraints, transactions and concurrency control.
6. Persist token verifiers, not bearer secrets, wherever possible. Never log passwords, authorization codes, access/refresh tokens, cookies, PKCE verifiers or client secrets.
7. Make revocation independent of consumer availability. Central state changes and durable notification intent must commit atomically.
8. Use UTC timestamps and explicit expiry/revocation timestamps. Do not infer state only from a missing row or boolean.
9. Security records transition to explicit unusable states; retention/tombstone policy is separate from authentication eligibility.
10. Keep the model provider- and ORM-neutral until protocol/library selection and a persistence POC are complete.

## 2. Logical aggregates and records

This is a logical inventory, not a final table list. A selected OIDC library may own some protocol records; avoid duplicating its internal state unless the library explicitly supports a custom persistence boundary.

### 2.1 Accounts and external identities

| Record | Important attributes | Relationships / invariants |
|---|---|---|
| Account | Internal ID, immutable public subject (sub), status, created/updated, suspended/closed timestamps | One Account has many ExternalIdentity links, OP sessions, client assignments, consents and grants. sub is unique within issuer and never reassigned. |
| ExternalIdentity | Internal ID, provider/issuer namespace, exact upstream subject, Account ID, state, linked/unlinked timestamps, policy verification metadata | (provider issuer namespace, exact subject) is unique across active links and retained tombstones. Never resolve identity by email. |
| ExternalIdentityLinkEvent | Identity ID, Account ID, event type, actor, timestamp, correlation/security-event reference | Append-only link, unlink, disable, re-link and recovery history. Tombstone remains non-authenticating. |
| Provider | Stable provider ID, issuer/authority, protocol type, enabled/disabled state, configuration reference | Provider configuration and secrets have their own lifecycle. Current provider status does not rewrite historical authentication provenance. |

The Account subject is the stable central identity. Changing email, display name or linked provider must not change sub.

The uniqueness rule for an unlinked identity must prevent ordinary self-service from attaching the same upstream (issuer, subject) to a different Account while its tombstone is retained. The physical implementation may use a protected normalized key or a separate identity-key registry if retention/privacy requirements prohibit retaining the raw upstream subject.

### 2.2 OIDC client registration and access policy

| Record | Important attributes | Relationships / invariants |
|---|---|---|
| OidcClient | Internal ID, immutable client_id, client type, display name/purpose, status, token/client-auth policy reference | Owns redirect URIs, post-logout URIs, provider allowlist, resource/scope policy and logout metadata. |
| ClientRedirectUri | Client ID, exact URI, kind (redirect / post_logout) | Exact match only; no wildcard matching in initial policy. |
| ClientProviderPolicy | Client ID, Provider ID, allowed state and policy version | Evaluated on every authorization request, including SSO reuse. |
| ClientResourcePolicy | Client ID, resource/audience, allowed scopes and policy version | Maximum requestable resource/scope envelope; does not itself authorize an Account. |
| ClientAssignment | Account ID, Client ID, status, assignment source, granted/revoked timestamps, actor | Entitlement to use this client. Separate from authentication and user consent. |
| ClientPolicyVersion | Client ID, version, effective time, policy snapshot/reference | Allows consent/grant invalidation when a material policy change requires re-approval. |

Suggested uniqueness: OidcClient.client_id unique; (ClientId, exact RedirectUri, Kind) unique; (ClientId, ProviderId) unique; one current assignment projection per (AccountId, ClientId), with append-only assignment events.

### 2.3 User consent

| Record | Important attributes | Relationships / invariants |
|---|---|---|
| UserConsent | Account ID, Client ID, resource/audience, normalized scope set or canonical scope-set reference, policy version, status, granted/denied/revoked/expiry timestamps, interaction/correlation reference | Scoped to subject, client, resource, scope set and policy version. Not a global Account flag. |
| UserConsentEvent | Consent ID, event type, timestamp, actor, presented purpose/version, correlation reference | Append-only grant, renewal, refusal, revocation and invalidation history. |

Do not store only HasConsented=true. Determine exactly which client, resource, scopes and purpose were approved. A subset may reuse still-valid consent; expansion, material purpose/policy change or expiry requires a new decision under approved policy.

Consent is not ClientAssignment, and neither is ClientGrant. All three checks remain independently evaluable. The canonical scope-set representation (normalized sorted values, separate scope rows or immutable snapshot) remains a physical design decision. A hash alone is insufficient if the system cannot reconstruct what the user approved.

### 2.4 OP sessions and authentication provenance

| Record | Important attributes | Relationships / invariants |
|---|---|---|
| OpSession | Internal ID, opaque sid, Account ID, state, created/authenticated/last-meaningful-activity/idle-expiry/absolute-expiry/terminated timestamps | One browser/device session at Auth-Gateway. sid is unique within issuer and never reused. |
| AuthenticationEvent | OP session ID, event type (initial / reauthentication / step-up), ExternalIdentity ID where applicable, provider reference, authenticated-at, validated acr/amr, freshness evidence, correlation and result | Append-only evidence. Never rewrite initial authentication event. |
| AuthenticationEventDependency | Authentication event ID, identity/provider evidence ID, contribution/purpose | Records identity/provider evidence contributing to current assurance, enabling safe response to unlink/disable. |
| OpSessionAssurance | OP session ID, current assurance projection, source event(s), evaluated-at | Derived/current view only; event history remains authoritative. Step-up does not change Account sub. |

One Account may have many OP sessions. Each OP session has one Account and one unique sid. One OP session may authorize multiple OIDC clients. Step-up within the same active session preserves sid (item 4, FLOW-11), while appending a new AuthenticationEvent. A new browser/device or terminated session receives a new sid.

Assurance dependency semantics decided 2026-12-12 (11F): step-up assurance is bound to its identity/provider evidence and fails closed if that evidence is revoked. Do not infer current assurance from the Account's currently linked identities.

### 2.5 Authorization transactions and authorization codes

| Record | Important attributes | Relationships / invariants |
|---|---|---|
| AuthorizationTransaction | Client ID, Account ID once authenticated, OP session ID, exact redirect URI, requested resources/scopes, state/nonce correlation, PKCE S256 challenge, creation/expiry/status, prompt/max_age/acr context | One browser authorization attempt, bound to one client, exact redirect, PKCE challenge and authenticated context. |
| AuthorizationCode | Transaction ID, keyed hash of random code, issued/expiry/redeemed timestamps, redemption client/result metadata | One-time credential. Persist verifier/hash, not raw code. Unique code hash; exactly one successful redemption. |

The authorization transaction may exist before Account and OP session are known. Those associations may be nullable only during pending authentication; before code issuance, required Account/session/client context must be present and validated.

State and nonce are transaction correlation/security values. Store only what is needed to validate the callback/ID Token, protect them from logs and bind them to the transaction. PKCE verifier stays with the client; Auth-Gateway stores the challenge and method, never the verifier.

An authorization code is single-use and bound to exact client, redirect URI, PKCE challenge and transaction. Re-check Account status, client status/assignment, provider policy, consent, grant policy and code state at redemption; a client suspended after code issuance must not receive tokens.

### 2.6 Client grants and refresh-token families

| Record | Important attributes | Relationships / invariants |
|---|---|---|
| ClientGrant | Account ID, Client ID, approved scope ceiling, consent/policy references, authorization version, state, created/expiry/revoked timestamps | Single logical grant per (Account, Client) (11B). No consumer business roles. |
| RefreshTokenFamily | Grant ID, OP session ID, resource/audience, state, created/last-rotated/idle-expiry/absolute-expiry/revoked timestamps, rotation version | Separate family per OP session/resource context under the single grant (11B). Cannot outlive grant, OP session or applicable policy. |
| RefreshToken | Family ID, keyed token hash, issued/expiry/consumed/revoked timestamps, replacement token reference, client binding metadata | High-entropy opaque token; hash unique. One active token per family under rotation policy. Never persist raw token. |
| GrantScope | Grant ID, resource/audience, scope value or immutable scope-set version | Enforces least privilege and prevents refresh from broadening original authorization. |

Cardinality decided 2026-12-12 (11B): one logical ClientGrant per (Account, Client); separate RefreshTokenFamily records per OP session/resource context under that grant; multiple rotated RefreshToken records in one family. Different OP sessions/devices produce separate families, not separate grants. Repeated authorization reuses the single grant rather than creating duplicates. The earlier proposal of one grant per (Account, Client, OP session, resource) is superseded.

Resource/audience separation lives at the family level: a family is bound to one resource/audience context, so refresh cannot broaden beyond its original ceiling. A client needing multiple APIs gets separate families per resource under the same grant.

A scope expansion must not be minted by an old refresh token. It requires new consent/policy evaluation and a new authorization version; supersede or rotate the family so tokens issued under the prior ceiling cannot restore broader permissions. A reduction must block future issuance immediately; residual access-token validity follows the selected resource-server revocation strategy.

Suggested uniqueness: one current logical grant for its subject/client/sid/resource context, with versions/history as needed; each family has one active refresh token at a time; each refresh-token hash is unique. Enforce one-active-token transactionally, not only with an application pre-check.

### 2.7 Revocation, Back-Channel Logout and delivery

| Record | Important attributes | Relationships / invariants |
|---|---|---|
| RevocationEvent | Event ID, subject/account, event type, scope (session / grant / client / account), affected record IDs, occurred-at, actor/correlation | Append-only record of central security action. Does not depend on delivery. |
| LogoutDelivery | Revocation event ID, Client ID, target sid and/or sub, state, created/next-attempt/last-attempt/acknowledged timestamps, attempt count | One durable delivery per affected client/audience and target scope. |
| LogoutDeliveryAttempt | Delivery ID, attempt time, outcome, HTTP status/category, retry schedule and safe diagnostics | Append-only operational history; never include token secrets or raw Logout Token in logs. |
| LogoutReplayRecord (consumer-owned) | Issuer, jti, received-at/expiry | Replay protection belongs to each consumer. Auth-Gateway does not own consumer replay state. |

Central revocation and creation of required LogoutDelivery records must commit in one transaction. A dispatcher retries pending deliveries independently. Consumer acknowledgement is accepted only after the consumer durably invalidates matching local sessions.

Generate a standard OIDC Logout Token per registered client audience. Do not add custom claims for business reasons. To make retries stable and replay-safe, either persist the exact signed Logout Token encrypted until delivery completes, or define a deterministic delivery/retry strategy that reuses the same jti and claims. Do not regenerate a fresh token with a new jti on every retry without a documented deduplication policy. Encrypted temporary token storage is sensitive and needs strict retention/cleanup.

A subject-wide event may fan out to multiple client deliveries; a session-scoped event targets only clients with grants associated with that OP session. The aud for each Logout Token is exactly the receiving OIDC client. Central revocation is complete even while deliveries are pending.

### 2.8 Audit and security events

| Record | Important attributes | Relationships / invariants |
|---|---|---|
| SecurityAuditEvent | Event type, actor, subject/account where known, target type/ID, occurred-at, correlation/causation IDs, outcome, safe structured metadata | Append-only and tamper-evident according to operational requirements. No secrets or unnecessary personal data. |
| SecurityOutboxEvent | Event ID/type, aggregate reference, safe payload/version, created-at, processing state | Transactional publication to internal consumers/notifications. Distinct from protocol-specific LogoutDelivery state. |

Audit decisions and outcomes: authentication success/failure, identity link/unlink, consent, assignment, code redemption failure/replay, refresh reuse, grant/session revocation and administrator changes. Do not store credentials or full bearer tokens. Define retention, access controls, export and tamper-evidence separately.

## 3. Relationship overview

- Account 1 — N ExternalIdentity
- Account 1 — N OpSession
- OpSession 1 — N AuthenticationEvent
- AuthenticationEvent N — M identity/provider evidence through AuthenticationEventDependency
- Account 1 — N ClientAssignment; OidcClient 1 — N ClientAssignment
- Account 1 — N UserConsent; OidcClient 1 — N UserConsent
- Account 1 — N ClientGrant; OidcClient 1 — N ClientGrant
- OpSession 1 — N RefreshTokenFamily (through the single Account+Client grant)
- ClientGrant 1 — N RefreshTokenFamily (separate families per OP session/resource; history may retain superseded families)
- RefreshTokenFamily 1 — N RefreshToken
- AuthorizationTransaction 1 — 0..1 AuthorizationCode
- RevocationEvent 1 — N LogoutDelivery
- LogoutDelivery 1 — N LogoutDeliveryAttempt

Client registration owns policy records and exact redirect/logout endpoints. Consumer-local sessions and consumer replay records belong to Rockpedia or another OIDC client and are deliberately absent.

## 4. Critical uniqueness and integrity invariants

1. Account.sub unique within issuer; immutable after creation.
2. External identity key (issuer namespace, exact subject) cannot be linked to two Accounts; tombstones reserve the key while retained.
3. OidcClient.client_id unique.
4. Redirect URI exact value unique per client and URI kind.
5. One current ClientAssignment per (Account, Client); no overlapping active assignment periods.
6. Consent lookup is scoped by (Account, Client, resource, policy version) and distinguishes scope sets/status; never use an Account-wide consent boolean.
7. OpSession.sid unique within issuer and never reused.
8. Authorization code hash unique, short-lived and can transition to redeemed exactly once.
9. ClientGrant belongs to exactly one Account and one client (11B); each RefreshTokenFamily belongs to that grant and one OP session/resource context.
10. Refresh-token hash unique; at most one active token per family; consumed token cannot be consumed again.
11. Grant, family and token expiry/revocation are monotonic: revoked/expired records cannot become active through refresh or retry.
12. LogoutDelivery is unique for its revocation event, receiving client and target scope; duplicate event processing must not create unbounded duplicate deliveries.
13. Outbox and revocation state commit atomically.
14. Every relationship crossing Account/client/session/grant boundaries is validated for consistency; a client-supplied foreign key is never proof of authorization.

Some constraints require filtered/partial indexes or serialized transactions, depending on database. Do not assume a portable ORM annotation alone can enforce all of them.

## 5. Transaction boundaries and concurrency

### 5.1 First external identity and Account creation

Create Account and first ExternalIdentity in one transaction. Concurrent first sign-ins for the same external (issuer, subject) must resolve to one identity/Account, not create duplicates. Use the database uniqueness constraint as final arbiter; on conflict, re-read and resolve the winner safely. Never use email as a fallback merge key.

### 5.2 Identity link/unlink and security revocation

Link/unlink/disable must atomically update identity state, append immutable event, determine affected OP sessions/grants, revoke those central records and enqueue required LogoutDelivery/outbox work. Unlink must re-check the “at least one usable identity/recovery method remains” invariant inside the same transaction as the state change.

### 5.3 Authorization code redemption

Use one atomic state transition from issued to redeemed, conditioned on not expired, not previously redeemed and exact client/redirect/PKCE match. Two concurrent redemptions must result in one winner. Token/grant issuance must not occur if Account, client, assignment, provider policy or consent became invalid after code issuance.

### 5.4 Refresh-token rotation

Within one transaction:
1. Lock or compare-and-swap the RefreshTokenFamily/current RefreshToken.
2. Re-check Account, client, OP session, grant, consent and policy status/expiry.
3. Mark presented token consumed exactly once.
4. Create successor token verifier and update family rotation version.
5. Commit before returning raw successor to client.

If the presented token is already consumed, apply approved reuse response to that family. Do not revoke unrelated grants or OP sessions by default. Client-side single-flight prevents legitimate parallel refresh requests. A narrowly scoped idempotent retry extension for a lost response is optional and separately approved; it requires encrypted temporary storage of the original response bound to client, consumed-token fingerprint and idempotency key. Without that extension, safe recovery is a new authorization flow.

### 5.5 Central revocation and durable notification

In one transaction, mark affected sessions/grants/families revoked, append RevocationEvent and create all required LogoutDelivery records. A background dispatcher handles HTTP delivery and retries outside that transaction. Consumer downtime must never roll back central revocation.

### 5.6 Consent, assignment and client-policy changes

Consent revocation, assignment removal and material client-policy changes must prevent future authorization and refresh immediately. In the same transaction, mark affected grants/families revoked or superseded and enqueue notifications where active consumer sessions may remain. Define policy-version compatibility so a stale grant cannot survive a policy change merely because its row remains active.

## 6. Secret and data protection requirements

- Authorization codes and refresh tokens: cryptographically random, high entropy, stored as keyed hashes for lookup/verification; raw values returned only at issuance and never logged.
- Client secrets: one-way verifier storage where compatible with selected client-authentication method; support rotation and overlap. Private keys belong in a managed secret/key store, not plaintext database fields.
- Upstream provider client secrets/tokens: use dedicated secret-management/encryption boundary; do not mix with user profile data. Avoid storing upstream access/refresh tokens unless a specific provider use case requires them.
- Temporary signed Logout Tokens or idempotent refresh responses: if persisted for stable retry, encrypt at rest with dedicated key, restrict access, expire aggressively and never log payload.
- PKCE verifier: never persisted by Auth-Gateway; store only challenge and method.
- Cookies, passwords, raw ID/access tokens and recovery secrets: never write to application logs or audit metadata.
- Apply encryption at rest, transport security, least-privilege database access, backup protection, key rotation and retention/deletion policy.
- Use keyed hashes for high-entropy token lookup where appropriate; an ordinary unsalted password hash is not the correct primitive for opaque high-entropy bearer tokens.

## 7. Lifecycle state transitions

Do not rely on generic IsActive as the entire lifecycle. Each aggregate defines allowed transitions and terminal states:

| Aggregate | Example states | Terminal / irreversible behavior |
|---|---|---|
| Account | Pending, Active, Suspended, Closed | Closed is not silently reactivated; recovery/reopening is explicit |
| ExternalIdentity | Active, Disabled, Unlinked/Tombstoned | Unlinked identity cannot authenticate; re-link is a new audited event |
| OpSession | Active, Expired, Revoked | Expired/revoked session cannot be restored by refresh |
| ClientAssignment | Pending, Active, Revoked, Expired | Revocation blocks new authorization and refresh |
| UserConsent | Pending, Granted, Refused, Revoked, Expired, Invalidated | Revoked/expired consent cannot silently authorize new scopes |
| AuthorizationTransaction | Pending, Authenticated, Consented, CodeIssued, Denied, Expired | Terminal transactions cannot issue a new code |
| AuthorizationCode | Issued, Redeemed, Expired, Revoked | Redeemed code cannot be redeemed again |
| ClientGrant | Active, Narrowed, Superseded, Revoked, Expired | Revoked/superseded grant cannot mint tokens |
| RefreshTokenFamily | Active, Rotating, Revoked, Expired | Revoked/expired family cannot be revived |
| RefreshToken | Active, Consumed, Revoked, Expired | Consumed token cannot become active again |
| LogoutDelivery | Pending, InFlight, Acknowledged, RetryScheduled, DeadLetter | Dead-letter delivery requires remediation; central revocation remains in force |

Exact state names and transition mechanics are implementation choices. The irreversible security properties are the invariant.

## 8. Decision status before physical schema

| ID | Decision | Initial recommendation | Status |
|---|---|---|---|
| DATA-01 | Physical database/provider and transaction capabilities | Model requires strong relational constraints and atomic transactions; provider selection stays with the physical-schema decision | Open (physical) |
| DATA-02 | OIDC library ownership of protocol persistence | OpenIddict owns protocol artifacts; Auth-Gateway owns account/identity/session/grant/consent/revocation/audit aggregates; no duplicated state (11C) | Decided 2026-12-12 |
| DATA-03 | Grant cardinality across multiple resources | Single grant per user+client; separate refresh families per OP session/resource (11B) | Decided 2026-12-12 |
| DATA-04 | Scope-set representation | Canonical immutable scope-set snapshot plus queryable normalized values | Open |
| DATA-05 | External identity tombstone representation and retention | Non-authenticating tombstone retained 1 year (item 8C); reserve (issuer, subject) while retained; protect identifier at rest. Physical representation stays open | Decided (retention); representation open |
| DATA-06 | Logout delivery retry payload | Persist one stable signed Logout Token encrypted until delivery completes (11D) | Decided 2026-12-12 |
| DATA-07 | Audit retention and tamper evidence | Append-only immutable events; security/administration 365 days, access logs 1 year (items 8E, 11F, amended by DEC-149). Tamper-evidence mechanics stay open | Decided (retention); mechanics open |
| DATA-08 | Idempotent refresh retry extension | No grace window and no custom idempotency extension; lost response means reauthentication (items 4, 9C) | Decided 2026-12-12 |
| DATA-09 | Token revocation strategy | JWT access token of 5 minutes with accepted residual validity (item 4); online check only if a future operation requires immediate revocation | Decided 2026-12-12 |
| DATA-10 | Assurance dependency aggregation | Immutable events with explicit identity/provider dependencies; step-up fails closed if its evidence is revoked (11F) | Decided 2026-12-12 |

## 9. Implementation gates

The logical model is decided (item 11); that does not authorize physical implementation. Do not create physical entities, ORM configurations, migrations, indexes or production stores until the owner separately authorizes the physical schema, with at least:

1. Database/provider selected with verified transaction, locking, unique-index and concurrency semantics (DATA-01).
2. Consent scope-set representation (DATA-04) and policy-version invalidation defined.
3. Tombstone physical representation, audit tamper-evidence mechanics and key-management implementation defined.
4. Tests designed for concurrent first identity creation, code redemption, refresh rotation, identity unlink, policy revocation and duplicate notification delivery.

## References

- [.NET OpenID Provider Library Evaluation](dotnet-oidc-library-evaluation.md)

- [OIDC Authentication, Authorization and Session Lifecycle](oidc-authentication-authorization-lifecycle.md)
- [OIDC Token, Session and Logout Contract](oidc-token-session-contract.md)
- [Account Security Lifecycle Policy](account-security-lifecycle-policy.md)
- [Registration and Consumer Client Access Policy](registration-and-client-access-policy.md)
- [Consumer Logout and Revocation Contract](consumer-logout-and-revocation-contract.md)
- [OAuth 2.0 Security Best Current Practice (RFC 9700)](https://www.rfc-editor.org/rfc/rfc9700.html)
- [OpenID Connect Back-Channel Logout 1.0](https://openid.net/specs/openid-connect-backchannel-1_0-final.html)
