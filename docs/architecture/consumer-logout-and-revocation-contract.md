# Consumer Logout and Revocation Contract

**Status:** Decided contract direction — Owner decisions (2026-12-12, item 9 of the Proposed-contracts review queue, decided one by one) (9E/9F); consumer-side reception is integrated; issuer-side delivery remains Partial/Pending in the canonical register. This is the issuer/delivery half of the single consolidated logout/revocation contract; the consumer half is [BFF Logout Protocol Integration](bff-logout-protocol-integration.md).
**Date:** 2026-12-05
**Scope:** Auth-Gateway notification of central session/grant revocation to OIDC consumer applications, initially Rockpedia.

This document defines the decided server-to-server logout notification and consumer invalidation responsibilities. It does not authorize endpoint, schema, token or production changes.

## 1. Goals and non-goals

The contract must allow Auth-Gateway to tell a consumer that a central login session is no longer valid, so the consumer can invalidate the corresponding local application session.

It must not imply that:
- Revoking a refresh token instantly invalidates a self-contained access token already issued.
- A browser redirect or front-channel notification is a reliable server-side revocation mechanism.
- The consumer owns or can override the central Auth-Gateway Account or ExternalIdentity state.
- An OIDC logout token is a general-purpose security event message carrying arbitrary business details.

Use OpenID Connect Back-Channel Logout 1.0 for logout propagation to registered confidential/BFF clients. Evaluate token introspection or an authenticated status-check mechanism separately if the chosen API token format requires online revocation.

## 2. Three separate operations

| Operation | Authority | Effect |
|---|---|---|
| Revoke central session/grant | Auth-Gateway | Prevent further use/refresh of the affected central session or grant under issuer policy |
| Notify consumer (Back-Channel Logout) | Auth-Gateway | Deliver a signed logout token identifying the affected issuer session and/or subject for a registered client |
| Invalidate local consumer session | Rockpedia | Mark the mapped local session unusable and reject subsequent requests using it |

These operations should be correlated, but each has its own persistence and failure boundary.

## 3. Revocation triggers and scope

Auth-Gateway should revoke the narrowest affected scope and issue notifications for affected client sessions. A consumer-initiated local logout is performed by that consumer; it clears its local session and may request revocation of its own grant. The table below describes central/issuer-side revocation actions and notifications:

| Central security event | Central action | Consumer notification scope |
|---|---|---|
| Issuer revokes one consumer authorization | Revoke that client's relevant grant/session | The matching client session at that client |
| Consumer initiates local logout | Consumer clears its own local session; it may revoke its refresh token/grant | No Back-Channel Logout notification to the initiating consumer is required |
| User signs out everywhere | Revoke all Account sessions/grants | Every active session for that subject at each affected client |
| Account suspended/disabled | Deny new authorization/refresh and revoke all Account sessions/grants | Every active session for that subject at each affected client |
| ExternalIdentity unlinked or disabled | Revoke sessions/grants authenticated through that identity | Only client sessions backed by affected central sessions |
| Global upstream provider disabled for compromise | Block new use and revoke sessions authenticated through that provider | Only affected client sessions |
| Central session expires or is administratively revoked | End that session and its associated grants | The matching client session |

Auth-Gateway must maintain enough server-side association between Account, ExternalIdentity, central session, client and grant to calculate the affected set. A consumer must not infer which upstream provider was used from email or other profile claims.

If the same consumer has multiple local sessions for one central subject, a session-scoped notification must not accidentally invalidate unrelated sessions. Conversely, account-wide suspension/global sign-out must cover every active session for that subject at that client.

## 4. OIDC Back-Channel Logout token

The consumer registers a dedicated HTTPS logout URI as part of its OIDC client registration. Auth-Gateway sends an HTTP POST containing a signed Logout Token as defined by the OpenID Connect Back-Channel Logout specification. The client registration must expose the exact BackChannelLogoutUri and the BackChannelLogoutSessionRequired metadata. For confidential BFF clients the session identifier is required (true, 9E) so notifications target the matching local session rather than all sessions for a subject; subject-wide notification only where the registration explicitly allows it.

The Logout Token must be validated by the consumer, including:
- trusted issuer and signature using the issuer's published signing keys;
- audience matching the exact registered consumer client;
- required issued-at and unique token identifier claims;
- the required back-channel logout event claim;
- presence of at least one supported session/subject identifier (sid and/or sub);
- rejection of a nonce claim;
- applicable time, algorithm and key-rotation policy.

The consumer must reject malformed, expired/out-of-policy, wrong-issuer, wrong-audience, invalid-signature and replayed notifications. Exact accepted algorithms and time tolerances must be configured, not guessed.

For BFF clients configured with BackChannelLogoutSessionRequired=true, Auth-Gateway must include sid in both ID Tokens and Logout Tokens, and advertise backchannel_logout_session_supported=true. The decided meaning is the OIDC Provider (OP) session: one opaque identifier for a continuous authenticated session of a user agent/device at Auth-Gateway. It is not a client ID, grant ID, refresh-token-family ID, access-token ID or Rockpedia local-session ID.

The same active OP session may authorize more than one OIDC client. In that case, the same issuer sid may appear in ID Tokens issued to those clients, while each client's authorization/grant and each consumer's local session remain separate. Auth-Gateway sends a Logout Token to a particular registered client with that client's client_id as aud; that client resolves the sid only within its own registration and local session inventory. A notification to one audience must not cause another client to log out merely because the OP sid is shared.

Use a new, unpredictable, opaque sid for each new OP browser/device session; keep it stable for that session's lifetime, never reuse it, and do not encode PII or internal database identifiers. A separate OP session on another browser/device receives a different sid. The RP learns sid from the ID Token and maps it to its own local session; the issuer maintains the association between the OP session, Account, client authorizations/grants and relevant authentication provenance.

An issuer-initiated revocation of one client's authorization revokes only the affected client authorization/grant and sends a session-scoped Logout Token to that client. It does not end the shared OP session or notify other clients unless the user explicitly chooses issuer-wide/global sign-out or a central security policy requires it. A consumer-initiated local logout is different: the consumer invalidates its own local session immediately and may request token/grant revocation; it does not need a Back-Channel Logout notification to itself. Ending the OP session revokes its associated active client authorizations/grants and queues a notification for each affected client.

A Logout Token MUST contain sid or sub (or both). For clients requiring sid, Auth-Gateway must not silently fall back to a subject-only token. When both are present, the consumer should also verify that sub matches the subject mapped to the identified local session. Subject-only notification remains available only for clients whose registration permits it and has the broader all-sessions-for-that-subject effect at that client.

Do not invent custom claims in the standard Logout Token to communicate a reason such as "provider unlinked" or "account suspended". The consumer's security action is to invalidate the matching session regardless of the central reason. Detailed reason and investigation data remain in Auth-Gateway's own audit log.

## 5. Consumer endpoint and idempotency

Each BFF consumer exposes a dedicated server-to-server HTTPS endpoint. It must not be a browser endpoint and must not depend on a user being online.

On receipt, the consumer:
1. Validates the Logout Token completely.
2. Enforces replay protection using the issuer and unique token identifier (iss, jti) for an appropriate retention window.
3. Resolves affected local sessions using the validated issuer plus sid, or issuer plus sub when the notification is subject-wide, scoped to the registered client.
4. Marks matching sessions revoked in durable server-side state.
5. Makes subsequent requests fail authentication even if the browser still holds a cookie.
6. Returns success only after the invalidation has been durably accepted.

Repeated delivery of the same valid notification must be safe. A duplicate must not recreate, extend or reactivate a session. Concurrent requests must not race a revoked session back into an active state.

Do not accept a logout request based only on an unverified sid, sub, query parameter, browser cookie or caller-supplied account ID.

## 6. Delivery reliability and operational behavior

Auth-Gateway should persist logout-notification work durably (for example, through an outbox associated with the revocation transaction) so a process restart does not silently lose pending notifications.

Decided delivery behavior (9E):
- at-least-once delivery with bounded exponential backoff and jitter;
- retry network failures and retryable server responses;
- treat a successful consumer response as durable acceptance, not merely receipt by an in-memory queue;
- record attempt count, last outcome, next retry and terminal failure;
- alert operators when a consumer remains unavailable or delivery is permanently failing;
- retain enough correlation data to investigate without logging tokens or unnecessary personal data.

The consumer endpoint must be idempotent because duplicate delivery is expected. Do not claim exactly-once delivery.

If Rockpedia is unavailable, Auth-Gateway must still revoke the central session/grant and retain/retry the notification. The already-issued access token may remain usable until expiry if the API validates it entirely offline. This residual window must be explicit and bounded by the selected token profile.

## 7. Rockpedia session mapping and enforcement

If Rockpedia selects BFF:
- Store a durable mapping between the local session and the validated central issuer/client/session identifiers.
- The browser cookie identifies only the Rockpedia local session; it is not the Auth-Gateway session ID or token.
- On logout notification, revoke the mapped Rockpedia session(s) server-side.
- Every authenticated request must verify that the local session is still active; a cookie that remains in the browser must not restore a revoked session.
- Delete/expire the browser cookie on the next browser interaction where possible, but server-side revocation is authoritative.
- A local logout ends the Rockpedia session and applies the approved central grant-revocation behavior; it does not imply issuer-wide logout.

If Rockpedia selects token-mediating or public WASM:
- Back-channel logout cannot erase an access token already held by browser code.
- The API must use short access-token lifetimes and explicitly accept the residual validity window, or use online token introspection/session-status checks (or another approved effective revocation mechanism).
- Do not claim that the browser has been logged out merely because a back-channel endpoint received a notification.

The chosen pattern must determine whether the Rockpedia API trusts a BFF session, validates a bearer access token, or supports both through distinct endpoints. Do not mix the models implicitly.

## 8. Token revocation and residual access

Revoking a refresh token/grant prevents future token renewal according to issuer policy. It does not by itself invalidate an already-issued self-contained JWT at an API that validates only signature, issuer, audience and expiry.

The API revocation strategy was decided in item 4: **short-lived self-contained JWT access tokens (5 minutes)** with the bounded residual validity window accepted; BFF session revocation blocks browser requests routed through that BFF, while direct bearer-token API access remains possible only until expiry. Reference-token introspection and online status checks are not selected.

A token revocation endpoint and Back-Channel Logout solve related but different problems. The former changes token/grant validity at the issuer; the latter informs the consumer to invalidate its own session. The final design may require both.

## 9. RP-Initiated Logout and browser behavior

RP-Initiated Logout is a browser navigation to the issuer's end-session endpoint. It is useful for ending the Auth-Gateway browser session and coordinating user-facing sign-out, but it is not a substitute for server-to-server Back-Channel Logout.

Front-channel logout depends on browser behavior and must not be the sole mechanism for invalidating Rockpedia server sessions.

A Rockpedia local logout must clearly distinguish:
- signing out of Rockpedia only;
- signing out of the Auth-Gateway issuer session;
- signing out everywhere (central sessions/grants and registered consumer sessions).

The UI must not promise that other consumer sessions or already-issued offline-validated access tokens have ended unless the corresponding mechanisms are implemented and verified.

## 10. Security and observability

Auth-Gateway and Rockpedia should correlate notification processing using safe identifiers such as client ID, issuer session ID, logout-token jti and a non-sensitive interaction/correlation ID.

Never log the raw Logout Token, access/refresh/ID tokens, authorization codes, client secrets or full claim payloads. Restrict endpoint exposure, request size, rate and accepted methods. Require TLS and normal issuer-signature validation; do not rely on network location alone as authentication.

Audit:
- central revocation decision and affected client-session set;
- notification queued, attempted, acknowledged, retried and terminally failed;
- consumer validation outcome (without raw token);
- local session invalidation and duplicate/replay outcome;
- operational override/recovery actions.

Audit/access retention was decided in item 8E and amended by DEC-149 (365 days / 1 year); alert thresholds, exact retry schedule and incident response remain operational Proposed details.

## 11. Decisions requiring owner approval

| ID | Decision | Recommendation | Status |
|---|---|---|---|
| REV-01 | Consumer logout protocol | OIDC Back-Channel Logout for confidential BFF clients | Decided 2026-12-12 (9E) |
| REV-02 | Session identifier | One opaque sid per OP user-agent/device session; client-specific grants and local sessions map to it independently | Decided 2026-12-12 (9E) |
| REV-03 | Notification scope | Session-specific sid mandatory for confidential BFF; subject-wide only where registration allows | Decided 2026-12-12 (9E) |
| REV-04 | Delivery guarantee | Durable at-least-once outbox/retry; consumer idempotency | Decided 2026-12-12 (9E) |
| REV-05 | Consumer acknowledgement | Success only after durable local invalidation | Decided 2026-12-12 (9E) |
| REV-06 | Access-token revocation | Short-lived JWT expiry; introspection/online check not selected | Decided 2026-12-12 (item 4) |
| REV-07 | Token lifetime | JWT access token 5 minutes, residual window accepted | Decided 2026-12-12 (item 4) |
| REV-08 | Consumer outage behavior | Central revocation proceeds; notifications retry; residual token window documented | Decided 2026-12-12 (9E) |
| REV-09 | Logout UX | Distinguish local, issuer and global sign-out; local-first, refresh token revoked on logout | Decided 2026-12-12 (items 4, 9F) |
| REV-10 | Audit/alert retention | Security/administration audit 365 days, access logs 1 year (item 8E as amended by DEC-149); alert thresholds operational | Decided 2026-12-12 (item 8), amended 2027-01-01; thresholds Proposed |

## 12. Implementation gates

Do not implement logout endpoints, outbox tables, token revocation or session invalidation until:
1. The issuer session and sid semantics are approved.
2. Client registration supports a dedicated exact HTTPS back-channel logout URI.
3. Logout Token signing, validation, replay and key-rotation rules are approved.
4. The consumer session mapping is defined for the selected browser pattern.
5. The access-token residual validity/revocation strategy is selected.
6. Durable delivery, retry, acknowledgement and alert behavior are specified.
7. Tests cover session-scoped and subject-wide logout, duplicate/replay delivery, concurrent requests, consumer outage/recovery, central account suspension, identity unlink and already-issued access tokens.

## References

- [OpenID Connect Back-Channel Logout 1.0](https://openid.net/specs/openid-connect-backchannel-1_0-final.html)
- [OpenID Connect Front-Channel Logout 1.0 — Session and sid definition](https://openid.net/specs/openid-connect-frontchannel-1_0.html)
- [OpenID Connect RP-Initiated Logout 1.0](https://openid.net/specs/openid-connect-rpinitiated-1_0.html)
- [OIDC Token, Session and Logout Contract](oidc-token-session-contract.md)
- [Account Security Lifecycle Policy](account-security-lifecycle-policy.md)
- [OIDC Authentication, Authorization and Session Lifecycle](oidc-authentication-authorization-lifecycle.md)
