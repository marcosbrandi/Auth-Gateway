# Issuer Back-Channel Logout delivery design proposal

**Status:** Proposed architecture for review — not approved and not implemented.  
**Scope:** Issuer-side OpenID Connect Back-Channel Logout delivery to registered relying parties.

## 1. Goals and invariants

1. Central session, refresh-family and OpenIddict-token revocation must commit independently of consumer availability.
2. Delivery intent must be committed in the same PostgreSQL transaction as the corresponding domain revocation.
3. A delivery is scoped to exactly one registered client and one OP session, except where a separately approved subject-wide contract is explicitly introduced.
4. The Logout Token must contain the original opaque OIDC `sid`; the internal `OpSession.Id` is never a substitute.
5. Every retry of one delivery uses the same persisted signed token, including the same `jti`. Do not create a new token for each HTTP attempt.
6. No plaintext `sid`, Logout Token, client secret or credential may be written to logs, attempt diagnostics or ordinary outbox payloads.
7. Delivery is best-effort asynchronous notification. It must never undo or delay central revocation.

## 2. Source facts that drive the proposal

The current model has `OpSession.SessionIdHash`, but not recoverable protected `sid` material. `CentralSession.CreateAsync` has the raw `sid` when the session is created and places it in the protected OP cookie and OIDC principal. The current logout enqueue helper instead writes the internal session-row GUID to `LogoutDelivery.TargetSessionId`.

`ClientGrant` is account/client scoped, not session scoped. `RefreshTokenFamily` is session/client scoped, but exists only for refresh-token families and therefore cannot be the complete record of every client session. The current sign-out-everywhere loop also iterates grants once and passes only the initiating session to enqueue.

The current issuer stores pending rows but has no dispatcher, delivery lease, attempt writer, acknowledgement, retry scheduler or dead-letter processor. These are source-review findings, not runtime delivery evidence.

## 3. Recommended correlation model

### 3.1 Protect the OP session identifier

Add an encrypted session-correlation field to `OpSession` (for example `EncryptedSessionId`). At session creation:

- Continue storing `SessionIdHash = SHA-256(sid)` for lookup and uniqueness.
- Protect the raw `sid` using a dedicated ASP.NET Core Data Protection purpose/version and persist only the protected value.
- Keep the raw `sid` only in memory for the current sign-in/request and protected browser ticket.
- Ensure all issuer replicas share the persistent Data Protection key ring; include historical decrypting keys in backup/restore and rotation tests.
- Treat inability to unprotect the value as a delivery failure requiring safe dead-letter/alert handling. Never fall back to the internal row GUID or silently omit `sid`.

This keeps the existing hash-only lookup property while allowing an asynchronous sender to recover the protocol identifier without plaintext database storage.

### 3.2 Persist session/client association

Introduce an explicit durable association between `OpSession` and `OidcClient` (for example `OpSessionClient`) when an authorization is successfully completed for that client/session. Enforce a unique key on `(OpSessionId, OidcClientId)`.

Do not infer complete session/client membership from `ClientGrant` or `RefreshTokenFamily`: the former is account/client scoped, and the latter only covers clients with refresh families. Do not query arbitrary token payload text as the primary relationship model.

The association must be created only after the authorize request has passed client, account, provider, redirect, consent and grant checks. It must be durable before tokens are issued or in the same transaction boundary as the authorization completion. The exact OpenIddict event/transaction boundary must be verified in implementation.

## 4. Enqueue and fan-out semantics

### App-only logout

- Resolve the current OP session and validated client.
- Revoke only the selected client's token/family scope for the current OP session, preserving other clients and other OP sessions.
- If that client/session association exists and the client is active with a governed, valid Back-Channel Logout endpoint, enqueue exactly one delivery for that pair.
- Keep a unique deduplication key based on revocation event + client + OP session.

### Sign-out-everywhere

- Capture the full set of active OP sessions before/while terminating them.
- Revoke all relevant central sessions and token families in the existing central transaction.
- Enumerate the explicit session/client associations for every terminated session, joining only active clients with an enabled and validated Back-Channel Logout endpoint.
- Enqueue exactly one delivery per affected client/session pair. The initiating browser session is not special and must not replace the other sessions' identifiers.
- Enforce database uniqueness on the deduplication key so concurrent/repeated logout paths cannot create duplicate logical deliveries.

The exact pair cardinality must be covered by tests with multiple sessions and multiple clients, including a client used on only one of the sessions.

## 5. Token lifecycle and persistence

Use a two-stage durable-outbox flow:

1. The logout transaction writes a delivery intent with client, session association, revocation event, deduplication key and scheduling metadata. It does not call the consumer.
2. A worker claims the row under a PostgreSQL lease/fencing mechanism, decrypts the session `sid`, and creates the protocol Logout Token once.
3. Before any network request, persist the signed token encrypted at rest in `LogoutDelivery.EncryptedLogoutToken`, together with its stable `jti`/generation metadata if needed. Commit this persistence.
4. Only then send the persisted token. Every retry reads and reuses the exact stored token.
5. A crash before token persistence may safely regenerate because no request was sent. A crash after persistence or after remote acceptance must reuse the same token and `jti`.

The token factory must use the issuer's governed signing-key source and key-selection/rotation policy; it must not load a second, independently configured signing key. Confirm the appropriate OpenIddict integration point and supported APIs before coding.

Required protocol claims/validation contract must be checked against the current BFF receiver and OIDC Back-Channel Logout specification: issuer, client audience, issued-at, unique `jti`, back-channel logout event, subject and original `sid`; no `nonce`. The token lifetime and retry horizon must be designed together. A token must remain valid for the full bounded retry window; do not silently mint a new `jti` per attempt. If the retry horizon is exhausted, move to a terminal state and require governed operator replay/reconciliation.

## 6. Worker, HTTP and retry behavior

- Use PostgreSQL atomic claiming with row locking (for example `FOR UPDATE SKIP LOCKED`) plus lease expiry and a monotonically increasing fencing/version value. A stale worker must not acknowledge or reschedule a row after losing its lease.
- Claim bounded batches. Honor cancellation and an explicit per-attempt deadline.
- Resolve the endpoint from the persisted client registration, but re-check that the client remains active and the endpoint remains governed before dispatch.
- Require absolute HTTPS URIs; reject userinfo, fragments, invalid ports and non-public destinations. Apply DNS resolution/IP validation at connection time, block loopback/private/link-local/multicast/reserved ranges, defend against DNS rebinding, and disable redirects. Endpoint validation at registration alone is insufficient.
- Bound response headers/body and request duration. Do not follow redirects. Never include token/request bodies or raw endpoint credentials in logs.
- Classify outcomes explicitly: successful accepted response -> acknowledged; transient network/selected HTTP failures -> bounded exponential backoff with jitter; permanent configuration/client failures -> dead-letter; malformed/unsafe endpoint -> dead-letter and alert. Exact HTTP classification and retry budget remain policy decisions.
- Append one `LogoutDeliveryAttempt` per network attempt with timestamp, outcome, status and strictly allowlisted safe diagnostics. Do not overwrite attempt history.
- Expose queue age, pending/in-flight counts, attempt counts, oldest pending age, delivery latency, retry exhaustion and dead-letter metrics/alerts.
- Ensure abandoned `InFlight` rows become eligible only after lease expiry and fencing validation.

## 7. Persistence and migration implications

Likely schema changes, subject to detailed implementation review:

- `OpSession.EncryptedSessionId` (protected sid material).
- New `OpSessionClient` association with unique `(OpSessionId, OidcClientId)` and restrictive foreign keys.
- `LogoutDelivery` lease owner/expiry/fencing fields and explicit token-generation/expiry metadata if not derivable safely from the protected token.
- Indexes for due pending/retry rows, expired in-flight leases, and session/client fan-out.
- Keep `LogoutDeliveryAttempt` append-only and retain a bounded safe diagnostic policy.

Migrations remain consumer/operator-owned according to the repository's existing deployment policy; no automatic production migration is implied.

## 8. Required test matrix

1. Session creation stores a hash and decryptable protected `sid`, never plaintext.
2. Key rotation and clean-host restore preserve ability to decrypt active-session correlation data.
3. A single session authorizing two clients creates two associations; an unused client creates none.
4. App-only logout enqueues exactly one matching client/session delivery and does not notify another client or another session.
5. Sign-out-everywhere with at least two sessions and two clients enqueues exactly the expected pair set, not merely client count; assert each token's `sid` matches its terminated session.
6. Concurrent repeated logout is deduplicated by the database.
7. Two issuer processes cannot own the same live delivery lease; expired lease takeover fences the stale owner.
8. Token is persisted encrypted before first HTTP send and is byte-for-byte identical (including `jti`) across retries.
9. Crash before token persistence, after token persistence, after remote acceptance and before acknowledgement all recover without losing the durable revocation or minting a new token for an already-sent delivery.
10. Transient/permanent HTTP classification, retry horizon, dead-letter, operator replay and consumer outage/recovery.
11. Redirect, private IP, DNS rebinding, oversized response and timeout defenses.
12. Signing-key rollover during a pending retry does not invalidate a persisted token unexpectedly; historical validation keys and token lifetime are tested.
13. Consumer outage never rolls back central revocation and never restores a refresh family.

## 9. Decisions still requiring owner approval

- Exact client eligibility policy and whether Back-Channel Logout is opt-in per registered client.
- Whether session/client association is recorded at successful authorize or at a later, more precise token-issuance event.
- Token lifetime, maximum retry horizon, retry budget, terminal status and operator replay policy.
- Signing-key rollover behavior for already-persisted tokens and historical public-key publication/retention.
- Data Protection purpose/version and operational key-ring access/backup controls.
- HTTP response classification and acceptable destination policy, including DNS/IP controls.
- Retention period for delivery and attempt history, metrics and alert thresholds.

No production code, migration, worker, network delivery or deployment is implemented by this proposal.
