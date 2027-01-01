# OIDC Token, Session and Logout Contract

**Status:** Item 4 decisions recorded (owner, 2026-12-12). Token-entry/session association, resource-specific refresh-family cardinality and claim profile were accepted by ADR-009 (owner, 2026-12-20; formerly cited as ADR-006 token-entry, renumbered by DEC-150); token-entry/session association is integrated in master; merge/deployment/production migration remain separate gates. Merge, deployment and production migration execution remain separate gates.
**Date:** 2026-12-04
**Scope:** Auth-Gateway as OIDC Provider and registered consumer applications, initially Rockpedia.

This document defines the protocol boundary for identity tokens, API access tokens, consumer sessions, refresh grants and logout. The end-to-end request and lifecycle sequence is maintained in [OIDC Authentication, Authorization and Session Lifecycle](oidc-authentication-authorization-lifecycle.md). ADR-009 authorizes the token-entry association and refresh-family implementation in PR #63; it does not authorize merge, deployment or production migration execution.

## 1. Separate the three security contexts

There are three distinct sessions/contexts:

1. **Upstream identity session:** Google, GitHub or another external provider authenticates the person to Auth-Gateway. Auth-Gateway does not own or control that provider's session.
2. **Auth-Gateway issuer session:** Auth-Gateway maintains its own authenticated browser session and central account state.
3. **Consumer application session:** Rockpedia or another OIDC client maintains its own local session and authorization state.

Logging out of one context does not automatically mean the others have ended. The UX and protocol must state what is being signed out.

## 2. Token purposes

| Artifact | Intended recipient | Purpose | Must not be used for |
|---|---|---|---|
| ID Token | OIDC client that initiated sign-in | Authentication result and identity claims for that client | Calling a resource API |
| Access Token | Specific resource API/audience | Authorization to call that API within granted scope | Establishing an unrelated browser session or calling another API |
| Refresh Token | Registered OAuth client only | Obtain replacement access tokens under issuer policy | Browser application storage or direct API calls |
| Consumer session cookie | Consumer BFF/browser | Identify the consumer's own server-side session | Auth-Gateway or another consumer's session |
| Auth-Gateway session cookie | Auth-Gateway issuer | Maintain the issuer's central login session | Consumer API authorization |

An ID Token is not an API access token. A consumer API must accept only an access token intended for that API, validate it, and enforce its own authorization.

## 3. Client types and authentication

### Browser application using BFF — preferred

- Register the BFF as a confidential OIDC client.
- Use Authorization Code flow with PKCE (S256).
- Keep client authentication credentials, authorization-code verifier, access tokens and refresh tokens on the server.
- Authenticate the BFF using a selected confidential-client method. A secret is the simplest initial POC candidate; private_key_jwt or mTLS may be evaluated for stronger operational security.
- Never distribute a client secret to Blazor WebAssembly, browser code, MAUI or another public client.
- The browser receives only the consumer's protected session cookie and non-sensitive user presentation data.

PKCE is still recommended for confidential clients. The client authentication method and key/secret rotation process remain open.

### Browser-based public client — fallback only

If a consumer is deliberately registered as a public browser client:
- use Authorization Code + PKCE (S256);
- do not issue a client secret;
- do not use the Implicit grant;
- do not persist refresh tokens in localStorage or equivalent browser-readable persistent storage;
- prefer in-memory access-token handling if this pattern is approved;
- define refresh-token rotation, reuse detection, maximum lifetime and revocation explicitly;
- recognize that malicious code executing in the application origin can still act as the user even if token extraction is reduced.

This is a weaker security posture than a BFF and must not become an accidental consequence of static hosting.

### Native mobile

Native applications are public clients. They use the system browser, Authorization Code + PKCE, and a registered native redirect mechanism. No embedded client secret. Token storage and platform-specific logout/renewal require a separate mobile profile.

### Machine-to-machine

Client Credentials and service identities are deferred from the initial approved scope. They require a separate contract for service principals, credential lifecycle, audiences, scopes and audit.

## 4. Access-token audience and claims

Every access token must be issued for an explicit resource audience. Do not issue a broad token accepted by all consumer APIs.

Proposed baseline:
- iss: exact Auth-Gateway issuer.
- sub: stable Auth-Gateway Account subject.
- aud: one explicitly registered API/resource.
- exp and iat: validity timestamps.
- jti: unique token identifier where useful for revocation/audit.
- client_id (or equivalent): client to which the grant was issued.
- scope: only the API capabilities granted to this client/user.
- sid: not a baseline access-token claim. Include it only if a separately documented resource-server token profile needs session correlation; OIDC Back-Channel Logout session correlation is based on sid in the ID Token and Logout Token.
- auth_time, acr, amr: only when meaningfully validated and needed by the client.

Do not place consumer business roles, collection permissions, catalog-admin privileges or other Rockpedia-specific authorization in central Auth-Gateway roles/claims. Rockpedia resolves (iss, sub) to its local user and enforces its own roles, permissions, ownership and business rules.

Email and display name are optional profile claims, not stable identifiers. Avoid exposing claims that the consumer does not need.

## 5. Token format and validation

Owner decision (2026-12-12, TOK-02/03): access tokens are **JWTs with a 5-minute lifetime**; the residual-validity window after revocation runs until expiry. Reference/opaque tokens were not selected.

### If JWT access tokens are selected
- APIs validate signature using issuer JWKS, exact issuer, intended audience, expiry and applicable not-before/time constraints.
- Cache signing keys safely and support key rotation/overlap.
- Do not assume a valid signature means the account/session is still active after a security event.
- Define the maximum access-token lifetime and the acceptable revocation delay.

### If reference tokens are selected
- APIs need a trusted online validation/introspection path.
- Define issuer availability, caching, outage behavior and latency.
- Reference tokens can improve central revocation but introduce an online dependency.

Account/provider disablement and logout propagation therefore take effect for new issuance/refresh immediately and for already-issued JWTs within the 5-minute residual window.

## 6. Session and refresh-token lifecycle

Decided direction (owner, 2026-12-12, item 4), with token-entry association and resource-specific family persistence accepted by ADR-009 (owner, 2026-12-20; formerly cited as ADR-006 token-entry, renumbered by DEC-150):
- Auth-Gateway maintains a central OP session inventory, a separate per-client authorization/grant inventory, and refresh-token-family state.
- The OIDC sid identifies the OP user-agent/device session. It is stable for that session, opaque, unpredictable, non-PII and unique within the issuer. A new browser/device OP session gets a new sid.
- One OP session may authorize multiple OIDC clients. The same sid may therefore be present in ID Tokens for more than one client; each client's grant and each consumer's local session remain separate and are selected by the client audience and server-side mapping.
- Each BFF maintains its own consumer session and maps it to the validated issuer, client registration, sid and subject. The local session ID is never the OIDC sid.
- A client authorization/grant and its refresh-token family are not session identifiers. Revoking one client grant must not automatically end the OP session or other clients' grants.
- Refresh tokens are stored only by the confidential BFF/server-side client, encrypted at rest where persisted, and never returned to browser code.
- Use refresh-token rotation and reuse detection when refresh tokens are enabled.
- Reuse of a rotated/invalidated refresh token revokes the associated token family and raises an audit/security event.
- Central OP session: 8 hours idle, 7 days absolute (FLOW-06). Authorization code: 2 minutes, single-use (FLOW-05).
- Consumer local session lifetime is consumer-defined up to the central ceiling and never survives the end of the central session without reauthentication (FLOW-13).

### 6.1 OIDC sid semantics and lifecycle

The OIDC Back-Channel Logout specification reuses the sid claim defined by the Front-Channel Logout specification. It identifies a session of a user agent/device for a logged-in End-User at an RP, with distinct OP sessions represented by different sid values. The value is opaque to the RP and need only be unique within the issuer. It is not an OAuth grant, refresh-token family or individual token identifier. The issuer must advertise backchannel_logout_session_supported=true when it issues sid in ID Tokens and Logout Tokens.

Proposed Auth-Gateway model:
1. Create one OP session and opaque sid after successful authentication establishes the Auth-Gateway browser/device session.
2. Keep sid unchanged while that OP session remains active. Do not derive it from Account ID, email, provider subject, client ID, grant ID or timestamps.
3. When an OIDC client authorizes a flow under that OP session, create/associate a separate client authorization/grant record with the OP session. Include the same sid in the ID Token issued to that client.
4. A client may have multiple grant/token records over time under the same OP session; those records are not interchangeable with the sid.
5. On a new browser/device OP session, issue a different sid even for the same Account.
6. On OP-session termination, revoke the session's eligible active client authorizations/grants and queue notifications for each affected client. An issuer-initiated revocation of one client's authorization revokes only that client's grant/family and notifies only that client. A consumer-initiated local logout clears the consumer's own session and may revoke its grant; it does not need to send a Back-Channel Logout notification to itself.
7. Never reuse a sid after termination. Retain only the minimum historical association needed for audit, replay handling and delayed notification processing.

A Back-Channel Logout Token is addressed to one RP/client through aud. The receiving client resolves (validated issuer, its registered client_id/audience, sid) to its own local session(s). A shared sid across two clients does not make one client's notification a command to the other client. If a token contains both sid and sub, the consumer must ensure they identify the same mapped subject/session; sid is the primary session selector.

The OIDC Logout Token must contain sid, sub, or both. A client that registered backchannel_logout_session_required=true requires sid; Auth-Gateway must not send a subject-only fallback to that client. Without sid, a token containing sub means all sessions for that subject at the receiving RP are to be logged out.

This model is a proposed contract, not approval of a database schema or library-specific implementation. The exact relationship between upstream authentication provenance and OP sessions (especially when an ExternalIdentity is unlinked/disabled) remains a separate policy detail: Auth-Gateway must be able to identify which active OP sessions depend on the affected identity without treating a later identity-link operation as proof that an existing session was authenticated through it.

Access-token lifetime is 5 minutes (owner decision 2026-12-12). Do not promise immediate revocation of self-contained JWT access tokens already issued; the residual window is bounded by that lifetime.

### 6.2 Token-entry association and resource-specific refresh families

Owner decision (ADR-009, 2026-12-20):
- One logical ClientGrant remains scoped to Account + OidcClient.
- Each refresh family is keyed by ClientGrant + OP session + canonical validated resource context. The current issuer's resource context is the registered client ID set on the token principal; no untrusted raw request value is used as a discriminator.
- Each OpenIddict token entry is associated by its opaque token-entry ID with the internal OP session and ClientGrant. The issuer carries validated internal IDs in request-scoped context during authorize/token processing; token exchange resolves the source session/grant from the incoming token-entry association. Refresh-token entries additionally reference exactly one refresh family; other token types do not receive an artificial family association.
- Raw token values and raw sid are not stored in the association.
- Token association persistence runs after OpenIddict creates the token entry and shares the same PostgreSQL request transaction. Protocol errors that intentionally persist security state commit; unexpected exceptions and association failures roll back.
- Refresh rotation resolves the exact family through the presented refresh token's token-entry association. Replay revokes only that family and its associated refresh-token entries.
- App-only logout revokes all associated token entries and refresh families for the selected ClientGrant + current OP session, while keeping the central OP session and other OP sessions active. Sign-out-everywhere remains account-wide.
- Existing refresh-token entries created before the association rollout cannot be mapped reliably from token payloads in the current token profile. They fail closed on refresh and require reauthentication; there is no subject/client-wide fallback.
- Access-token sid is not emitted. sid remains in the ID Token for OIDC session/logout correlation. Self-contained JWT access tokens retain their five-minute lifetime and may remain usable at offline-validating resource servers until expiry.

See [ADR-009: Token-entry, OP-session and refresh-family association](../decisions/ADR-009-token-entry-session-association.md).

## 7. Logout semantics

Owner decision (2026-12-12, FLOW-09): "Sign out" in an app ends only that app's session; sign-out-everywhere is a separate explicit option. The three distinct operations:

### Consumer-local logout
- Revoke the consumer's local BFF session.
- Revoke or terminate its associated refresh grant when the user explicitly chooses to end that authenticated client session, according to the approved grant model.
- Clear the consumer session cookie.
- Do not imply that the Auth-Gateway browser session or other consumer sessions have ended.

### Auth-Gateway issuer logout
- End the Auth-Gateway browser session.
- Define whether the user is also asked to sign out of the current consumer.
- Central logout alone does not guarantee that all consumer sessions or already-issued access tokens have stopped working.

### Global sign-out / sign out everywhere (explicit option only, with confirmation/antiforgery — closes the audit logout-CSRF finding as a requirement)
- Revoke all Auth-Gateway sessions and refresh grants for the Account.
- Notify or trigger revocation at registered consumers where supported.
- Consumer applications must invalidate their local sessions when they receive a valid logout event or detect central session/grant revocation.
- The UI must describe any residual access-token validity window.

### Protocol mechanisms to evaluate
- OpenID Connect RP-Initiated Logout for browser navigation to the issuer's end-session endpoint.
- OIDC Back-Channel Logout for server-to-server notification to registered clients.
- Front-Channel Logout only if required and its browser/iframe constraints are acceptable.
- Token revocation endpoint and, if reference tokens are chosen, introspection.

Back-channel logout is the preferred propagation mechanism to evaluate for BFF consumers because it does not depend on a browser tab being open. It requires secure client registration, logout-token validation, replay protection and reliable consumer session lookup. Support and semantics depend on the selected OIDC server library.

## 8. Revocation and security-event propagation

The central security lifecycle policy defines the proposed triggers. The protocol contract must map them to observable effects:

| Central event | Auth-Gateway action | Consumer expectation |
|---|---|---|
| User signs out of one consumer | Revoke the relevant grant/session according to policy | End the matching local session |
| User signs out everywhere | Revoke all central sessions/grants and emit logout events | End all mapped local sessions |
| Account suspended | Deny new authorization/refresh; revoke grants; emit logout events | Reject new requests after token/session revocation is observed |
| External identity disabled/unlinked | Block future authentication through it; revoke dependent grants | End sessions associated with the affected central session/grant |
| Global provider compromised/disabled | Block new upstream sign-in; revoke dependent grants | End sessions whose authentication depended on the provider, subject to defined policy |
| Internal Auth-Gateway role changed | Apply immediately to central administration authorization | No automatic change to consumer business roles |

For self-contained access tokens, an API may continue accepting a token until expiry unless it checks online status or receives an effective revocation signal. The design must explicitly select an acceptable maximum exposure window.

The exact consumer notification, Back-Channel Logout Token validation, delivery reliability, idempotency and local-session invalidation contract is specified in [Consumer Logout and Revocation Contract](consumer-logout-and-revocation-contract.md). Token revocation and consumer logout notification are separate operations; neither should be treated as an instantaneous substitute for the other.

## 9. Browser cookie and CSRF contract

For BFF consumer sessions, the proposed defaults are:
- HTTPS only.
- Secure and HttpOnly.
- Host-only cookie; omit the Domain attribute.
- Path=/.
- Prefer SameSite=Strict where compatible with the chosen login/callback flow.
- Prefer a __Host-Http- cookie name where the platform/browser support the required prefix semantics.
- Server-side session state for the strongest central control, subject to persistence/scale design.

SameSite is not a complete CSRF defense when the frontend and BFF live on different origins within the same site. A sibling subdomain is same-site but cross-origin. Use a strict exact-origin CORS allowlist with credentials only for the intended frontend, require a custom request header for state-changing API requests, and/or use framework anti-forgery tokens. Reject state-changing requests that do not satisfy the chosen CSRF defense.

The OIDC callback is a navigation from Auth-Gateway and may interact with correlation/nonce cookies. The selected response mode and cookie SameSite behavior must be tested in supported browsers. Do not weaken the main application session cookie globally just to make the callback work; use correctly scoped protocol correlation cookies.

## 10. Consumer-side authorization

- The consumer API validates tokens independently; the frontend is never an authorization boundary.
- The consumer maps exact (iss, sub) to its local user.
- Every protected operation checks local authorization and resource ownership.
- The consumer does not trust user IDs, roles, scopes or account status supplied in request bodies.
- Auth-Gateway scopes identify API capabilities granted at the protocol boundary; they do not replace consumer business authorization.
- CORS is not authentication or authorization. It limits browser access to responses but does not prevent non-browser clients from calling an API.

## 11. Decisions requiring owner approval

| ID | Decision | Recommendation | Status |
|---|---|---|---|
| TOK-01 | Preferred browser pattern | Confidential BFF; SPA only if credentialed via the Auth-Gateway UI, admin block | Decided (owner, 2026-12-12, item 3) |
| TOK-02 | JWT vs reference access token | JWT | Decided (owner, 2026-12-12) |
| TOK-03 | Access-token lifetime | 5 minutes; residual validity until expiry | Decided (owner, 2026-12-12) |
| TOK-04 | Refresh-token use | Atomic rotation, single-flight, no grace window; lost response means reauthentication | Decided (owner, 2026-12-12) |
| TOK-05 | BFF client authentication | Evaluate secret for POC vs private_key_jwt/mTLS | Open |
| TOK-06 | Session inventory | Separate OP sessions/sid, per-client grants and resource-specific refresh-token families, linked to OpenIddict token entries | Accepted (owner, 2026-12-20, ADR-009) |
| TOK-07 | Logout propagation | Local sign-out by default; sign-out-everywhere explicit, via Back-Channel Logout with confirmation/antiforgery | Decided (owner, 2026-12-12) |
| TOK-08 | Global sign-out | Explicit option only: revoke all central sessions/grants and notify consumers | Decided (owner, 2026-12-12) |
| TOK-09 | Claim contract | Stable iss/sub, explicit aud, minimal scopes/claims; sid in ID Token, not baseline Access Token; consumer roles stay local | Accepted (owner, 2026-12-20, ADR-009) |
| TOK-10 | Consumer local session | Consumer-defined lifetime up to the central ceiling (8h idle / 7d absolute) | Decided (owner, 2026-12-12) |
| TOK-11 | CSRF/CORS | Exact origins, credentials only when needed, custom header/anti-forgery defense | Proposed |
| TOK-12 | Machine-to-machine | Defer from first release | Deferred |

## 12. Implementation gates

Before implementation:
1. Approve BFF versus public-client policy for each initial consumer.
2. Decide token format, audience, scopes, claims and lifetimes.
3. Decide refresh-token rotation, storage and reuse handling.
4. Decide issuer and consumer session inventory and persistence.
5. Define RP-Initiated/Back-Channel Logout and consumer session mapping.
6. Define cookie, callback correlation, CORS and CSRF behavior for the chosen domain topology.
7. Confirm that the selected .NET/OIDC libraries meet the no-JavaScript rule for the Blazor integration.
8. Validate the design in an isolated end-to-end proof of concept before any production deployment.

Related documents:
- [Browser Client Integration](browser-client-integration.md)
- [Account Security Lifecycle Policy](account-security-lifecycle-policy.md)
- [Logical Persistence Model and Transaction Invariants](logical-persistence-model.md)
- [OIDC Authentication, Authorization and Session Lifecycle](oidc-authentication-authorization-lifecycle.md)
- [Consumer Logout and Revocation Contract](consumer-logout-and-revocation-contract.md)
- [Registration and Consumer Client Access Policy](registration-and-client-access-policy.md)
- [ADR-003: OIDC Protocol and Client Flow](../decisions/ADR-003-oidc-protocol-and-client-flow.md)

## References

- [RFC 10017 — OAuth 2.0 for Browser-Based Applications (August 2026)](https://www.rfc-editor.org/rfc/rfc10017.html)
- [RFC 9700 — Best Current Practice for OAuth 2.0 Security (January 2025)](https://www.rfc-editor.org/rfc/rfc9700.html)
- [OpenID Connect RP-Initiated Logout 1.0](https://openid.net/specs/openid-connect-rpinitiated-1_0.html)
- [OpenID Connect Back-Channel Logout 1.0](https://openid.net/specs/openid-connect-backchannel-1_0-final.html)
- [OpenID Connect Front-Channel Logout 1.0 — Session and sid definition](https://openid.net/specs/openid-connect-frontchannel-1_0.html)
