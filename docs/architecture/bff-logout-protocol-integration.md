# BFF logout protocol integration

**Status:** Decided contract direction — Owner decisions (2026-12-12, item 9 of the Proposed-contracts review queue, decided one by one) (9E/9F); RP-Initiated Logout and Back-Channel Logout have isolated POC evidence, with no production implementation authorized  
**Target:** `AuthGateway.Bff` and the isolated consumer BFF persistence model  
**Runtime baseline:** .NET 11 stable  
**Scope:** RP-Initiated Logout, OIDC Back-Channel Logout, local session invalidation and refresh-token revocation on logout (9F). This is the consumer half of the single consolidated logout/revocation contract; the issuer/delivery half is [Consumer Logout and Revocation Contract](consumer-logout-and-revocation-contract.md).

This document defines the protocol boundary. The isolated `poc/openiddict-dotnet11` branch contains end-to-end RP-Initiated Logout and Back-Channel Logout POC implementations. They are evidence for a disposable .NET 11/OpenIddict spike only; they are not production implementations, accepted API contracts or accepted architecture decisions. See [Back-Channel Logout POC Evidence](bff-backchannel-logout-poc-evidence.md) for implementation scope, CI evidence and outstanding gates.

## 0. Current POC evidence (2026-12-06)

The RP-Initiated Logout flow passed workflow [#125](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47575150381) on commit `a3e37700d02ba263ed91840b5d8f81c63b8bb997`. The POC advertises the OpenIddict end-session endpoint, validates registered post-logout redirect URIs, and exposes an authenticated/antiforgery-protected BFF logout endpoint. It uses the previously validated ID Token as `id_token_hint`, revokes the local BFF session before redirecting, and uses the OIDC middleware's state/callback handling. The end-to-end test verifies CSRF rejection, invalid post-logout URI rejection, local-first revocation and a signed-out callback.

Back-Channel Logout implementation evidence is recorded separately in [Back-Channel Logout POC Evidence](bff-backchannel-logout-poc-evidence.md). The baseline BCL implementation passed workflow [#167](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47648556427), and follow-up hardening (HTTP redirect prohibition and retryable unknown-key handling) passed workflow [#168](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47648960672), and the explicit unknown-key/no-state-mutation test passed in workflow [#170](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47649548747), commit `7d3136274e8b4dba9fc23efd554a8816c247c3e4`. This remains POC-only evidence. It does **not** establish production-grade schema/migration ownership, OS-process crash recovery, real multi-instance deployment, endpoint registration/SSRF governance, production key protection/rotation, operational retention or production readiness.

## 0.1 OpenIddict 7.10.1 capability boundary

A source review of the exact stable POC dependency, OpenIddict 7.10.1, found its server session handlers and discovery handlers cover the end-session endpoint but contain no Back-Channel Logout token generation/delivery, `backchannel_logout_uri` registration, `sid` session registry, or Back-Channel Logout discovery metadata implementation. The relevant version-pinned source files are:

- [OpenIddictServerHandlers.Session.cs (7.10.1)](https://github.com/openiddict/openiddict-core/blob/7.10.1/src/OpenIddict.Server/OpenIddictServerHandlers.Session.cs)
- [OpenIddictServerEvents.Session.cs (7.10.1)](https://github.com/openiddict/openiddict-core/blob/7.10.1/src/OpenIddict.Server/OpenIddictServerEvents.Session.cs)
- [OpenIddictServerHandlers.Discovery.cs (7.10.1)](https://github.com/openiddict/openiddict-core/blob/7.10.1/src/OpenIddict.Server/OpenIddictServerHandlers.Discovery.cs)

Therefore, do not assume that enabling OpenIddict's end-session endpoint also enables Back-Channel Logout. The isolated POC implements the missing behavior outside OpenIddict; a reusable production implementation must still own: stable OP session identifiers (`sid`) in ID Tokens, active client/session association, registered BCL endpoint metadata, signed Logout Token creation, and reliable delivery/retry to each affected client. The consumer BFF must independently validate tokens and apply idempotent client-scoped revocation. This is custom application integration around the library, not a built-in OpenIddict feature in the pinned version.

The protocol requirements are defined by [OpenID Connect Back-Channel Logout 1.0](https://openid.net/specs/openid-connect-backchannel-1_0.html): a Logout Token carries the logout event, issuer/audience, `iat`, `jti`, and either `sid` or `sub`, must not contain `nonce`, and is delivered to a registered RP back-channel URI. If the OP advertises session-specific BCL support, `sid` must also be present in ID Tokens. The OP must retain enough session/client association to know which RPs to notify; discovery support flags must reflect actual implementation, not merely configuration.

**Production implementation sequence:** (1) formalize issuer session IDs and active OP-session/client associations; (2) integrate governed client registration and advertise BCL only for eligible clients; (3) harden the durable outbox, retry/idempotency and operational cleanup; (4) package the consumer BFF receiver, replay store and atomic session revocation behind the approved public API; (5) test OS-process crashes, duplicate delivery, client isolation, key rotation and session-wide logout across multiple BFF instances. The POC has not passed all these production gates. Do not advertise production BCL support until they do.

## 1. Ownership and invariants

- The consumer BFF owns its browser cookie, local session records, protected ticket, Data Protection key ring and Back-Channel Logout replay store.
- Auth-Gateway is the OpenID Provider (OP). It owns its own OP session and authorization grants.
- An OP logout event must invalidate only the consumer sessions belonging to the receiving `client_id`; it must never invalidate another OIDC client's sessions.
- Local logout must succeed even if the OP is unreachable. The local session is revoked first; remote logout is a best-effort protocol continuation.
- RP-Initiated Logout and Back-Channel Logout are separate protocol flows. Neither may be represented as a synonym for clearing a local cookie.
- Logout processing is idempotent. Duplicate or stale messages must not restore, renew or otherwise mutate an already-revoked session.
- No token, session handle, logout token or client secret may be written to application logs.

## 2. RP-Initiated Logout (browser -> BFF -> OP)

### 2.1 Initiation

The browser sends a same-origin, antiforgery-protected POST to the BFF logout endpoint. The BFF:

1. Authenticates the current opaque session handle and resolves the persisted ticket.
2. Captures only the previously validated ID Token needed as an `id_token_hint`, plus the issuer's discovered `end_session_endpoint`. It must not use a refreshed ID Token unless that token has been independently validated.
3. Revokes the local BFF session and invalidates its refresh-coordination state in one local database transaction. This is the security boundary; it must complete before redirecting to the OP.
4. Clears the browser's BFF cookie and antiforgery state.
5. Creates a cryptographically random, one-time `state` value bound to a short-lived server-side logout transaction. The transaction records the expected issuer, client, callback and expiry; it must not contain a raw browser session handle.
6. Redirects the browser to the discovered OP `end_session_endpoint` with `id_token_hint`, pre-registered `post_logout_redirect_uri` and `state`, following the OP's supported RP-Initiated Logout parameters.

The post-logout callback validates and consumes state exactly once, checks issuer/client binding and expiry, then redirects only to a configured local path. Never accept an arbitrary return URL.

### 2.2 Failure behavior

- If the OP is unavailable, the local session remains revoked and the BFF shows a local signed-out result. Do not recreate the cookie or restore the ticket.
- If the callback is missing, expired or replayed, reject the logout transaction and remain locally signed out.
- If no ID Token hint is available, use only the parameters supported by the OP and its discovery metadata; do not fabricate an ID Token.
- Remote logout failure must not make local logout fail.

### 2.3 Refresh-token revocation

Revoking the BFF's refresh token at the OP is decided behavior on logout (9F), executed as a separate operation that must not delay local invalidation. If attempted, it runs server-side using the exact token captured before ticket deletion, uses the OP's advertised revocation endpoint and confidential-client authentication, and never retries an ambiguous request with a possibly consumed/rotated token. The issuer's revocation semantics and audit behavior must be explicitly tested before enabling this option.

## 3. OIDC Back-Channel Logout (OP -> consumer BFF)

### 3.1 Endpoint and token validation

The consumer exposes a dedicated POST endpoint, separate from browser logout. The endpoint accepts the `logout_token` form parameter and validates it using the configured issuer's trusted signing keys and strict OIDC Back-Channel Logout rules:

- JWT signature and allowed signing algorithm.
- Exact configured issuer.
- Audience contains this BFF's configured OIDC client ID.
- Required `iat` and `jti`; the current Slice 5 implementation candidate enforces a five-minute maximum age and 30-second future/clock skew.
- `events` contains `http://schemas.openid.net/event/backchannel-logout` with an empty JSON object value.
- `nonce` is absent.
- `sid` is present and required for confidential BFF clients (9E); subject-wide (`sub`-only) notification only where the client registration explicitly allows it.
- JOSE header `typ` is exactly `logout+jwt`.

Reject malformed, expired, future-dated, wrong-issuer, wrong-audience, wrong-event, nonce-bearing, unsigned or otherwise invalid logout tokens before touching session data.

### 3.2 Session matching

- If `sid` is present, revoke active local sessions matching the configured issuer, this BFF client ID and the OP session identifier. If the token also contains `sub`, verify that it matches the subject bound to each matched local session before revocation.
- If only `sub` is present, revoke active local sessions matching the configured issuer, this BFF client ID and subject, consistent with the protocol's subject-wide logout semantics.
- Never match on subject alone across clients or issuers.
- The local session schema must persist the validated OP `sid` when present. This is distinct from the BFF's opaque session handle and from a refresh-token family identifier.
- Session revocation and refresh-attempt state transition occur atomically. A refresh worker must not resurrect a session after logout wins the race.

### 3.3 Replay and idempotency

Persist a replay marker keyed by issuer, client ID and `jti`, with a uniqueness constraint and bounded retention. Insert the marker and revoke the matching sessions in one transaction. A duplicate `jti` returns an idempotent success response without repeating state changes. An invalid token must never consume a replay key.

Replay records must be retained for at least the maximum accepted logout-token age plus clock-skew allowance. Cleanup must not remove entries earlier than that bound. Retention and storage limits must be operationally bounded.

### 3.4 Response behavior

Return a generic success response for a valid token whether or not any active session matched. Do not reveal whether a subject, `sid` or local session exists. Invalid tokens receive an appropriate client error; do not include validation internals in the response.

## 4. Persistence requirements

The consumer's durable store needs the following data in addition to the existing BFF ticket/session and refresh-coordination data:

- Optional OP `sid` on each BFF session, captured only from a validated authentication result.
- A Back-Channel Logout replay table with issuer, client ID, `jti` and expiry, uniquely keyed by a SHA-256 digest of the issuer/client/`jti` tuple (avoids oversized composite indexes while preserving tuple identity).
- A short-lived RP logout transaction table/store containing only a hash of the random state, issuer, client ID, fixed callback identifier/path and expiry.
- Atomic operations to revoke sessions and invalidate refresh attempts without holding a database transaction open during network calls.

Do not share replay data or session rows with the issuer database. Do not add production migrations or automatic schema creation as part of this contract.

## 5. Required tests before implementation is considered complete

### RP-Initiated Logout
1. Local session is revoked before OP redirect.
2. Callback state is random, client/issuer-bound, one-time and expires.
3. Callback rejects missing, invalid, expired and replayed state.
4. Arbitrary post-logout return URLs are rejected.
5. OP unavailable still leaves the BFF locally signed out.
6. Logout racing with refresh ends in the revoked state.
7. A refreshed ID Token is never used as a hint unless independently validated.

### Back-Channel Logout
1. Valid signed logout token revokes matching `sid` sessions for this client only.
2. Valid subject-only token revokes subject sessions for this client only.
3. Wrong issuer, audience, signature, event, `typ`, missing `iat`/`jti`, nonce-bearing and invalid time-window tokens are rejected without state changes.
4. Duplicate `jti` is idempotent and does not disclose whether sessions matched.
5. The same `sid` or `sub` belonging to another client or issuer is untouched.
6. Logout racing with refresh cannot resurrect a session or commit a stale ticket.
7. Replay records survive process restart and multiple BFF replicas.
8. Retention cleanup respects the replay acceptance window.
9. Database failure is fail-closed; no success is returned if the transaction did not commit.

### Process and deployment
10. A process killed after receiving a logout token but before commit can safely retry the same token.
11. A process killed after commit but before response returns idempotent success on retry.
12. Multiple OS processes sharing the same consumer database and protected Data Protection key ring observe the same revocation.

## 6. Decided and still open

Decided 2026-12-12 (item 9E/9F): one consolidated logout/revocation contract with consumer and issuer halves; Back-Channel Logout for confidential BFF clients with mandatory `sid` (subject-wide only where registration allows); durable at-least-once issuer outbox with retry; consumer acknowledges only after durable local invalidation; central revocation proceeds while a consumer is unavailable; RP-Initiated Logout is local-first and OP failure never undoes local revocation; the refresh token is revoked on logout; Logout Tokens are short-lived with a restricted signing-algorithm allow-list; replay records are retained only for the bounded acceptance window.

Still Proposed/Open (implementation detail): exact endpoint paths/DTOs, exact algorithm list and maximum token age values, exact replay/state retention durations and cleanup scheduling, Data Protection key encryption/rotation/backup provider, and production schema/migration artifacts. No production implementation or deployment is authorized.


## 7. Slice 5 implementation review note — 2026-12-14

The current PR #26 candidate applies the strict checks above, requires `sid` for this confidential-client package, scopes revocation by issuer + client + sid and optional subject, and processes replay insertion plus revocation in one consumer-database transaction. The implementation uses a five-minute `iat` age limit with 30-second clock skew; replay retention is set to the end of that accepted window. The EF adapter stores persisted timestamps as UTC ticks so lease, idle/absolute expiry, link expiry and replay-retention comparisons remain translatable across the supported relational providers. Unknown signing-key failures request discovery/JWKS refresh and return retryable HTTP 503 without consuming replay or session state. These are implementation details under review, not production approval. See [PR #26 review](https://github.com/marcosbrandi/Auth-Gateway/pull/26#issuecomment-7699357186); exact-head CI and the remaining regression suite are still required.
## Slice 5 consumer implementation

The BFF exposes two distinct browser logout operations:

- `POST /bff/logout` is RP-Initiated Logout. After antiforgery validation, it captures the already-validated ID Token hint, removes the durable local session first, then invokes the OIDC sign-out handler. The handler redirects to the issuer's end-session endpoint with the configured `SignedOutCallbackPath`; the issuer's confirmation POST validates the registered post-logout redirect and terminates the current OP session/client grant, including its refresh-token family. OP unavailability or a failed confirmation never restores the local BFF session.
- `POST /bff/logout/local` is explicitly local-only. It removes the local BFF session and does not contact the OP. Consumers must not present this as central sign-out or refresh-family revocation.

The consumer must register its exact `SignedOutCallbackPath` as a post-logout redirect URI for the confidential OIDC client. Arbitrary return URLs are not accepted. The browser must complete the issuer confirmation page for central session/grant revocation to occur; if the OP is unavailable, only local revocation is guaranteed and central revocation remains pending/unverified.

The BFF package candidate also requires a persistent Data Protection key ring encrypted with a consumer-managed certificate outside Development. The certificate, including its private key, must be supplied from a secure certificate/secret store; certificate rotation, multi-certificate decryption and backup/restore remain deployment gates.
