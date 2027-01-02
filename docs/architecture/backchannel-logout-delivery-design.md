# Back-Channel Logout Delivery — Issuer Design Proposal

**Status:** Engineering proposal only. It refines owner-approved logical/protocol decisions (items 9E/9F and 11D/11E); it does not approve physical schema, ORM mappings, migrations, implementation, retry constants, signing algorithms, deployment or production operation.

**Date:** 2026-12-17 (absorbed into master 2027-01-02, reconciled with DEC-149 and ADR-009; original PRs #45/#56)

**Scope:** Auth-Gateway issuer-side durable delivery of OIDC Back-Channel Logout notifications to registered confidential/BFF clients. The consumer validation/invalidation contract remains in [Consumer Logout and Revocation Contract](consumer-logout-and-revocation-contract.md).

## 1. Decisions already binding

This proposal preserves existing owner decisions:

- Central revocation and durable notification intent commit atomically; consumer availability never gates central revocation.
- Delivery is durable, at-least-once, bounded exponential backoff with jitter; consumer processing is idempotent and acknowledges only after durable local invalidation.
- A confidential BFF requires the OP `sid`; subject-wide logout is allowed only when explicitly permitted by client registration.
- One Logout Token is addressed to exactly one client audience.
- The exact signed Logout Token is stable across retries, persisted encrypted until delivery completes, and never regenerated with a new `jti` for each retry.
- OIDC `sid` is the opaque OP user-agent/device session identifier. It is not the internal `OpSession.Id`, grant ID, refresh-family ID or consumer-local session ID.
- Client-specific grants and consumer sessions remain separate even when multiple clients share the same OP `sid`.

## 2. Findings that the design must correct

The current issuer implementation does not yet send Back-Channel Logout:

- Logout flows enqueue `LogoutDelivery` rows in `Pending`; there is no issuer dispatcher/worker, delivery attempt recording, acknowledgement, retry scheduler or dead-letter handling.
- `AddLogoutDelivery` writes the internal `OpSession.Id` GUID to `TargetSessionId`, not the OIDC `sid`.
- `CentralSession` persists only `SessionIdHash`. The raw `sid` cannot be reconstructed from that hash for later asynchronous delivery.
- Sign-out-everywhere terminates multiple OP sessions but its current enqueue loop uses only the initiating browser's session object; it does not create one delivery for each affected client/terminated-session pair.
- `EncryptedLogoutToken` is not populated, and no product code writes `LogoutDeliveryAttempt` or processes `SecurityOutboxEvent`.

These are design/implementation gaps. The existing isolated BFF POC does not demonstrate that the current issuer product sends notifications.

## 3. Proposed logical flow

### 3.1 Preserve the OP sid securely for future revocation

At OP-session creation, the raw random `sid` is available in memory and is placed in the protected central-session principal. The issuer must also retain a recoverable, protected representation for future asynchronous fan-out:

- Recommended logical requirement: persist the OP sid only in an authenticated-encrypted form, protected with a dedicated purpose/version and issuer-controlled key material. Never persist it as plaintext.
- Keep the existing one-way `SessionIdHash` for lookup/uniqueness. The encrypted representation serves a different purpose: recovering the protocol identifier for a future Logout Token.
- Access to decrypt this value is limited to the issuer's delivery path. Never expose it in admin APIs, diagnostics, audit metadata or logs.
- Key rotation and backup/restore must preserve the ability to decrypt active sessions' protected sid values for the supported delivery/recovery window. Key loss must not silently substitute the internal database ID or fall back to subject-only logout for a sid-required client.

The exact physical representation (field, envelope format, protector/KMS, key identifiers and retention) remains open for a separate schema/key-management decision.


### 3.1.1 Establish the client-to-OP-session association before issuing the ID Token

A later logout can only target an RP session if the issuer durably remembers that the client received (or may have received) an ID Token containing the corresponding OP `sid`. The association is per client and OP session; it must not be inferred later from a grant, refresh-token family or the internal `OpSession.Id`.

The source investigation originally recorded in PR #40's issuer Back-Channel Logout design (absorbed into this document; that PR closes as superseded) identified OpenIddict's `ProcessSignInContext` as a candidate hook after ID Token generation and before the token response is transmitted. This is a candidate commit boundary, not yet an implemented or independently verified integration.

Required ordering and failure semantics:

1. For a client approved and enabled for Back-Channel Logout, capture the exact OP `sid`, client identifier and immutable subject association from the issuance context.
2. Durably commit the association before the HTTP response containing the ID Token can be sent. If the association cannot be committed, do not issue that ID Token for a client whose logout contract depends on the association; fail the issuance path closed.
3. Do not claim that the RP received the token merely because the association was committed. A network failure can occur after commit and before the RP receives the response.
4. Treat an association committed before a lost response as a safe possible-session record. A later valid Logout Token for a session the RP never created or has already cleared must still be accepted idempotently and acknowledged, consistent with the OIDC logout action semantics.
5. Repeated ID Token issuance for the same client/OP session must preserve the same `sid` and association identity; a new OP session must produce a distinct `sid`.
6. The association lifecycle must follow central session termination/retention without deleting evidence needed by a pending delivery. Endpoint eligibility and approval are revalidated separately at enqueue and dispatch.

The exact OpenIddict event registration, transaction participation, persistence boundary, idempotency key and cleanup/retention rules require source-pinned integration tests against OpenIddict 7.10.1. No hook or physical relationship is selected or implemented by this document.

### 3.2 Atomically revoke and enqueue the complete target set

Within the same database transaction that changes central session/grant/family state and records the `RevocationEvent`:

1. Determine the exact affected OP session set from authoritative relationships (session, refresh-token family, grant, account and authentication-event dependencies as appropriate to the trigger).
2. Determine active client registrations with an enabled, validated Back-Channel Logout endpoint and applicable session/subject policy.
3. For every affected pair `(OidcClient, OP sid)`, create one durable delivery intent. The same OP sid may produce separate rows for separate clients; each row has exactly one client audience.
4. Enforce a unique deduplication identity for the revocation event + client + target scope. Use a non-secret stable representation (e.g. keyed digest of the target sid in the deduplication calculation); never place raw sid in a log or diagnostic.
5. Commit revocation, `RevocationEvent`, and all required delivery intents together. A rollback must not leave partial revocation or a partial target fan-out.

Trigger-to-target mapping:

| Trigger | Central scope | Required delivery target set |
|---|---|---|
| Revoke one client's authorization/grant | That client's grant and its associated active refresh families | Each OP sid represented by an affected family, for that client only |
| End one OP session | That OP session and its associated client authorization/refresh families | Each affected client paired with that OP sid |
| Sign out everywhere | All active OP sessions and grants/families for the Account | Every affected client × each affected OP sid |
| Suspend/close Account | All active sessions and grants/families for the Account | Every affected client × each affected OP sid |
| Unlink/disable an ExternalIdentity or compromise-disable a Provider | Sessions whose authentication evidence depends on that identity/provider, and dependent grants/families | Every affected client × each affected OP sid |
| Suspend/block one OIDC client | That client's grants/families across affected OP sessions | That client × each affected OP sid |

The initiating OP session must not be substituted for other sessions in account-wide operations. A client must never receive a delivery for a different client's grant merely because the OP sid is shared.

For a registration with `BackChannelLogoutSessionRequired=true`, every delivery must contain the exact OP `sid` and the matching `sub`. If a client explicitly permits subject-wide notifications, use the subject-wide contract only for that registration; never silently downgrade a sid-required client.

### 3.3 Materialize one stable Logout Token before any send

Recommended two-stage processing:

1. The revocation transaction creates a pending delivery intent and retains the protected OP sid reference needed by the issuer. No network request occurs in this transaction.
2. A worker claims the delivery under a database-backed lease/fencing token.
3. If `EncryptedLogoutToken` is empty, the worker decrypts the OP sid, creates the standard Logout Token for this one client, signs it with the issuer's active signing key, encrypts the exact compact token for at-rest storage, and commits it conditionally under the same lease/fencing token.
4. The worker sends only after the encrypted token has been durably committed.
5. Every retry decrypts and sends those exact persisted bytes. It must not create a new `jti`, `iat`, claims or signature for an already-materialized delivery.

This avoids a failure window in which a token is sent before its stable representation is committed. If a worker crashes before the token commit, it has sent nothing and a later worker may safely materialize the first token. If it crashes after token commit, the next worker reuses that token. If it crashes after remote acceptance but before local acknowledgement, it resends the same token; the consumer's durable replay/idempotency handling makes that safe.

The protected token should be deleted or cryptographically erased only after successful acknowledgement and the approved short operational retention window. Dead-lettered deliveries retain the protected token only under an explicit restricted retention/replay policy.

### 3.4 Token content and signing

Use the standard OIDC Back-Channel Logout Token profile; do not add business-reason claims.

- `iss`: exact issuer identifier.
- `aud`: exactly the receiving `client_id`, never a multi-client audience.
- `iat`: issuance time.
- `exp`: required expiration time; the consumer validates it as part of the ID Token claim validation rules.
- `jti`: unique identifier generated once for this delivery.
- `events`: required Back-Channel Logout event claim.
- `sid`: exact OP sid for session-required registrations.
- `sub`: corresponding immutable Auth-Gateway subject when the profile requires/includes it; when both are present the consumer checks that they match its local mapping.
- `nonce`: must not be present.
- JOSE header `typ`: `logout+jwt` is recommended to reduce cross-JWT confusion; requiring it is a new-deployment profile choice and must be consistent with the receiver contract.

The algorithm allowlist and key rollover overlap remain explicit security decisions; do not infer them from library defaults. The current OIDC Back-Channel Logout specification incorporating errata set 1 requires `exp`. Its security considerations recommend short expiration, preferably at most two minutes in the future. Auth-Gateway should adopt that two-minute upper bound as its initial token-lifetime ceiling unless a documented interoperability/security review justifies a stricter value; do not extend expiry to accommodate a long retry queue. The signing key is held outside the database. The token is encrypted at rest using issuer-controlled protection independent of the signing key.

Publish/retain the signing public key needed to validate a queued token throughout its valid delivery/retry window. Signing-key compromise requires an explicit incident procedure: stop affected sends, identify queued tokens signed by the compromised key, revoke/replace the key according to issuer policy, and decide whether affected deliveries must be rematerialized with new `jti` values and consumer-side replay handling. Never silently mutate a previously sent token.


### Signing-key rollover and queued Logout Tokens

The current issuer configuration has one `SigningCertificatePath` and registers one signing certificate at startup; there is no automatic signing-key rotation lifecycle. The current OIDC token lifetimes include five-minute ID Tokens and five-minute access tokens, so signing-key retirement cannot be based only on the shorter Back-Channel Logout token lifetime.

OpenIddict supports registering multiple signing certificates and orders X.509 signing credentials by validity dates, preferring the certificate with the furthest `NotAfter` date; this supports overlap but is not itself an automated rotation, publication scheduler or key-custody solution. The issuer must explicitly provision, load and later retire credentials. The exact OpenIddict 7.10.1 behavior must be covered by source-pinned tests before relying on any staged-publication behavior.

Recommended lifecycle requirements:

1. Provision the next signing key/certificate through the separately approved key-custody process; never generate a new unrelated key on each restart.
2. Ensure consumers can discover and validate the new public key before or at first use. Because the documented OpenIddict credential ordering may select the newest-validity certificate as soon as it is registered, do not assume that merely loading two certificates creates a publish-only pre-activation phase. Prove the actual JWKS and cache behavior with tests.
3. During normal rollover, keep the previous public key available through JWKS until every token signed by it has expired, plus the agreed clock-skew allowance and the maximum relevant JWKS/cache propagation window. Calculate this across all signed token classes, not just Logout Tokens; current ID/access token lifetimes are five minutes.
4. Do not remove old private/public material from recovery before the required operational retention and incident window has elapsed. Separate the need to retain a verification public key from the need to retain a private signing key; the latter should be restricted and need not remain usable for new signatures after retirement.
5. For a queued immutable Logout Token, preserve the exact token and its original `kid` through its validity window. A normal rollover must not make its public key undiscoverable before the token expires. A suspected signing-key compromise is different: stop affected sends and use an explicit incident/revocation procedure; do not blindly retain a compromised key as trusted or silently re-sign a possibly delivered event.

The exact key algorithm, certificate validity, rotation cadence, JWKS cache assumptions, prepublication mechanism, private-key custody, compromise procedure and retention periods remain open decisions. No key provider or rotation schedule is selected by this proposal.

### 3.5 Claiming, sending and acknowledgement

- Use a database-backed claim/lease with a monotonically increasing fencing/version value. Claim bounded batches; a worker must not hold a database transaction open during HTTP I/O.
- Claiming must be atomic across issuer replicas. PostgreSQL row locking/skip-locked or a conditional update with concurrency fencing are implementation candidates; choose and test one in the physical design.
- A stale worker may not commit an attempt, retry schedule or acknowledgement after lease takeover.
- Revalidate the registered endpoint and its destination safety on every attempt. Require HTTPS; block private, loopback, link-local and metadata destinations; defend against DNS rebinding; bind the actual connection to the validated destination; disable redirects. Do not rely on validation performed only when the URI was first registered.
- Use bounded connect/overall timeouts, request and response size limits, cancellation, normal TLS validation, and safe structured diagnostics. Never log the token, request body, response body, secrets or full claim set.
- Send the standard form-encoded `logout_token` POST to the exact registered URI. Do not forward cookies or browser credentials.

Response classification recommendation, aligned with OIDC Back-Channel Logout 1.0 incorporating errata set 1:
- Only HTTP 200 OK and 204 No Content acknowledge success. The RP contract requires 200; the OP must also accept 204 for frameworks that substitute it for an empty 200. Do not treat arbitrary 2xx (notably 202 Accepted) as durable logout acknowledgement.
- HTTP 400 is terminal for that token/request: the specification requires it when the request is invalid or logout failed. Do not retry the same unchanged token automatically after 400; record a protocol/receiver failure for operator investigation.
- Network errors, connection failures, timeouts, HTTP 408, HTTP 429 and HTTP 5xx are recoverable candidates for bounded retry. Honor `Retry-After` only when valid, safely parsed, capped by local policy, and still within the token's validity window.
- Redirects are never followed and are terminal endpoint/configuration failures.
- Other 4xx responses are terminal by default; no automatic retries unless a future explicit interoperability exception is approved.
- Exhausted retry budget or delivery age moves the row to `DeadLetter`, records the terminal outcome and raises an operator-visible alert.

Use bounded exponential backoff with jitter as already decided. Numeric base delay, cap, maximum attempts, maximum age, lease duration, batch size and alert thresholds remain operational values to be decided and load-tested; this document does not invent them.

On 200/204 only, atomically append a `LogoutDeliveryAttempt`, set `Acknowledged` and `AcknowledgedAt`, and release the lease. For retryable outcomes, append the attempt and persist `RetryScheduled` + `NextAttemptAt`. For permanent/exhausted outcomes, append the attempt and set `DeadLetter`. Attempt history is append-only and contains only safe diagnostics.



### Token lifetime must bound automatic retry lifetime

Because the current OIDC Back-Channel Logout specification incorporating errata set 1 requires `exp`, and recommends short token expiration (preferably at most two minutes in the future), the immutable token's validity window is the hard upper bound for automatic delivery retries. Queue delay counts against that window. Stop retries early enough to account for the receiver's accepted clock skew and local safety margin; do not schedule a retry that could arrive after `exp` under the agreed validation policy. Do not solve an expired already-sent token by silently minting a new `jti`: move the delivery to an explicit terminal/operator-reconciliation path. A replacement token is only safe under a separately specified rule proving that no prior send could have been accepted, or through a governed new revocation/delivery event with consumer idempotency semantics. The concrete clock-skew allowance, safety margin and retry schedule still require an explicit decision and tests.

### 3.6 Keep the protocol delivery queue distinct from the generic outbox

`LogoutDelivery` is the protocol-specific durable queue and its state machine governs HTTP delivery to OIDC clients. `SecurityOutboxEvent` is a separate internal publication mechanism for safe domain/security events. Do not treat the existence of a generic outbox table as proof that logout delivery is implemented, and do not duplicate the same HTTP delivery lifecycle in both queues without a specific event-bus architecture decision.

## 4. Delivery state machine and invariants

| State | Meaning | Allowed next state |
|---|---|---|
| Pending | Durable intent exists; not yet claimed | InFlight |
| RetryScheduled | A retryable attempt completed and `NextAttemptAt` is due | InFlight |
| InFlight | A worker owns a bounded lease/fencing token | Acknowledged, RetryScheduled, DeadLetter |
| Acknowledged | Consumer durably accepted invalidation | Terminal |
| DeadLetter | Automatic retry budget/age exhausted or permanent failure | Terminal until audited operator replay policy |

Required invariants:

1. Central revocation remains committed even when the consumer is unavailable.
2. One delivery has exactly one client audience and one target scope.
3. A sid-required delivery always uses the original OP sid, never an internal row ID or guessed value.
4. The complete affected client/session fan-out is computed from authoritative relationships and committed atomically with revocation.
5. No HTTP send occurs before the exact signed token is durably stored encrypted.
6. Every retry sends the same compact token and same `jti`.
7. A stale worker cannot update state after lease/fencing ownership changes.
8. Acknowledgement means durable consumer invalidation, not merely receipt by an in-memory queue.
9. Delivery is at-least-once; exactly-once network delivery is not claimed.
10. No token, sid, secret or full payload appears in logs, metrics labels, audit metadata or diagnostics.
11. A dead-letter/replay action is audited and preserves the intended token/replay semantics.
12. Consumer failure never restores a central session, grant or refresh family.

## 5. Required implementation/test sequence

1. **Logical/physical mapping decision:** decide protected sid representation, delivery-to-session relationship, target scope representation, lease/fencing fields, unique deduplication and indexes. No schema/migration is approved by this proposal.
2. **Token protection/signing decision:** select issuer-controlled at-rest protection, key identifiers/rotation/recovery, signing algorithm allowlist, token age and JWKS rollover overlap.
3. **Fan-out query design:** define exact queries for each trigger and prove that grant/family/authentication-dependency relationships yield the expected affected set.
4. **Dispatcher vertical slice:** claim, materialize token once, persist, send, append attempt, acknowledge/retry/dead-letter.
5. **Destination safety:** shared anti-SSRF validation and safe HTTP transport, including DNS rebinding and redirects.
6. **Operations:** bounded schedule, metrics, alerting, dead-letter inspection/replay, cleanup and retention.
7. **Multi-process PostgreSQL tests:** concurrent claims by two issuer processes; lease expiry and fencing; crash before token persistence; crash after persistence/before send; crash after remote acceptance/before acknowledgement; duplicate send; endpoint outage/recovery; 429/5xx/redirect/4xx classification; key rotation and clean-host restore.
8. **Fan-out correctness tests:** multiple OP sessions × multiple clients; same sid shared across clients; one-client revocation; sign-out-everywhere; account suspension; identity unlink/provider disable; client suspension; exact one row per client/target pair; no cross-client leakage; subject-wide only for explicitly eligible clients.
9. **Consumer contract tests:** durable acknowledgement, duplicate same-jti idempotency, replay retention, sid+sub consistency and concurrent invalidation.

Do not duplicate existing BFF multi-process refresh/lease tests; add issuer-specific coverage for this delivery workflow.

## 6. Open decisions — not selected here

- Physical fields/relationships and migration strategy.
- Whether protected sid uses ASP.NET Core Data Protection or an approved envelope/KMS protector; key custody and recovery.
- Exact retry schedule, max attempts/age, lease duration, batch size, cleanup/retention and alert thresholds.
- Exact signing algorithm allowlist, token expiry/age and clock-skew tolerance.
- Exact permanent-vs-retryable HTTP status policy and operator replay controls.
- Whether subject-wide notifications are enabled for any initial client (BFF default remains sid-required).
- Operational proxy/egress/DNS architecture and how destination validation is bound to the actual socket connection.


## 6.1 Client eligibility and registration gate — cross-PR reconciliation

This section aligns this delivery proposal with the client-eligibility proposal in [PR #40, section 12](https://github.com/marcosbrandi/Auth-Gateway/blob/docs/bff-threat-model-code-reconciliation/docs/security/issuer-backchannel-logout-design.md#12-client-eligibility-and-opt-in-policy-proposal-2026-12-18). It is a recommendation for owner review, not an approved product policy.

### Recommended default-deny rule

A configured `backchannel_logout_uri` is necessary but never sufficient to enable delivery. Eligibility should require all of the following:

1. The client registration is active and not pending, blocked, revoked or disabled.
2. An administrator has explicitly approved Back-Channel Logout for that client and the exact endpoint. URI syntax validation or requester configuration alone is not approval.
3. The endpoint is absolute HTTPS, contains no user-info or fragment, passes registration-time policy and is revalidated with DNS/connect-time destination checks on every attempt. Redirects are never followed.
4. The receiver is a server-side HTTPS endpoint whose OIDC Logout Token validation, replay protection, durable invalidation and idempotency have been verified.
5. The receiver can correlate the original OP `sid` to its local session. The issuer has a durable client/session association established at the reviewed ID Token issuance boundary.
6. Eligibility is checked both when the delivery intent is created and immediately before dispatch. Revocation of approval, endpoint changes, client disablement or stale receiver verification prevents future sends; it never rolls back central revocation.

### Recommended initial client scope

- Confidential BFF clients may be eligible after explicit administrator approval and receiver-contract verification. This is the initial intended integration.
- Credentialed SPA/public clients and service clients are ineligible by default in the initial release. Reconsider only with a separately verified server-side receiver and a documented session model.
- Unknown, legacy, pending, blocked and partially configured clients remain ineligible.
- The initial sender always emits session-scoped tokens containing the original OP `sid`; it does not silently fall back to subject-only logout. For the current Auth-Gateway BFF receiver, registration must state `backchannel_logout_session_required=true`.
- Subject-wide notifications are outside the recommended initial scope. Any later support requires a separate owner-approved contract, explicit registration permission, impact analysis and dedicated tests.

This is a conservative product eligibility recommendation, not a claim that OIDC forbids other RP architectures.

### Registration lifecycle and verification

The exact approved endpoint, administrator approval, RP session-required metadata and receiver-verification evidence must be governed together. Changing the endpoint, client registration, session-required semantics or receiver capability invalidates prior verification and requires re-approval/retest before delivery resumes.

No fields, tables, migrations, UI, discovery flags or implementation details are selected here. In particular, this proposal does not authorize physical schema or product-code changes.

### Acceptance tests for eligibility

1. URI present without explicit administrator approval -> no delivery.
2. Active approved confidential BFF with verified receiver and matching session association -> exactly one session-scoped delivery per client/OP-session pair.
3. Missing URI, pending approval, disabled client, unsafe destination, stale verification or missing association -> no delivery.
4. SPA/public and service clients -> denied by default in the initial scope.
5. A session-required receiver never receives a token without `sid`.
6. A receiver whose protocol metadata default is false still receives `sid` from this initial sender; false does not cause subject-wide delivery.
7. Endpoint change or approval revocation blocks dispatch to the old endpoint.
8. Consumer outage or ineligibility never delays or rolls back central revocation.

## 7. References

- [Logical Persistence Model and Transaction Invariants](logical-persistence-model.md) — owner decisions 11A–11F.
- [Consumer Logout and Revocation Contract](consumer-logout-and-revocation-contract.md) — owner decisions 9E/9F.
- [OIDC Token, Session and Logout Contract](oidc-token-session-contract.md).
- [OIDC Client Registration and Delegated Management Policy](oidc-client-registration-policy.md) — exact HTTPS and anti-SSRF endpoint policy.
- [BFF threat model on PR #40](https://github.com/marcosbrandi/Auth-Gateway/blob/docs/bff-threat-model-code-reconciliation/docs/security/bff-threat-model.md) — current issuer implementation gaps and source evidence (not yet merged to master).
- [OpenID Connect Back-Channel Logout 1.0 incorporating errata set 1](https://openid.net/specs/openid-connect-backchannel-1_0.html) — current claim requirements (`exp`), response semantics (200/204 success; 400 invalid/failure), retransmission guidance and short-expiration recommendation.
- [OpenIddict — Encryption and signing credentials](https://documentation.openiddict.com/configuration/encryption-and-signing-credentials.html) — multiple credentials can support rollover; X.509 signing credentials are ordered by validity dates. This does not select Auth-Gateway's rotation/custody policy.
- [OpenID Connect Back-Channel Logout 1.0 (September 2022)](https://openid.net/specs/openid-connect-backchannel-1_0-final.html) — superseded original final text; retained for historical comparison only.


## 6.2 Endpoint approval, change, revocation and queued-delivery lifecycle

This section refines the registration gate in 6.1. It is a recommended operational/security policy for owner review; it does not select physical fields, state values, schema, migrations or implementation.

### Bind approval to an exact receiver configuration

Administrator approval must bind to the tuple of client identity, exact normalized HTTPS endpoint, Back-Channel Logout/session semantics and the receiver capability/profile that was verified. Approval of a client in general, a domain, or a previous URI is not approval of a replacement URI. URI normalization must be deterministic and conservative; do not silently treat materially different paths, ports, hosts or query strings as the same approved endpoint.

Receiver verification is evidence that the specific server-side receiver implements the agreed contract: signature/issuer/audience/time/claims validation, replay protection, sid correlation, durable local invalidation, idempotent duplicate handling and correct 200/204 acknowledgement. A successful TCP/TLS probe or a successful HTTP response alone does not establish those properties. Verification should record who/what performed it, when, which endpoint and protocol profile were tested, and the software/configuration revision or evidence reference. Evidence must have an explicit freshness/expiry policy; stale evidence makes the receiver ineligible until reverified.

### Endpoint or capability changes

Any of the following invalidates the prior approval/verification and blocks new delivery attempts until an administrator explicitly approves and verifies the new configuration:

- endpoint URI, host, port, path or other delivery-relevant URI component changes;
- client is disabled, suspended, blocked, revoked, or otherwise leaves the eligible state;
- Back-Channel Logout opt-in or administrator approval is withdrawn;
- backchannel_logout_session_required, sid/sub semantics, or receiver capability/profile changes;
- receiver verification expires, is withdrawn, or a security incident makes it unreliable.

### What happens to queued and in-flight work

- **Pending / retry-scheduled, no send started:** suppress/cancel automatic delivery when approval is revoked or the approved configuration changes. Keep enough minimized audit evidence to explain why central revocation has no corresponding consumer acknowledgement. Do not silently delete the intent or report it as acknowledged.
- **Token materialized but never sent:** retain the protected token only under the approved restricted retention policy. Do not send it to either the old or new endpoint automatically after configuration invalidation. Any later replay/replacement is an operator-governed action and must preserve the original event identity and consumer idempotency semantics.
- **Claimed but not yet dispatched:** re-check current eligibility, approval and configuration revision immediately before opening the network request. If the revision no longer matches the one under which the worker claimed the item, release/fence the claim and suppress the attempt.
- **HTTP request already initiated / outcome ambiguous:** a configuration change cannot recall bytes already sent or prove whether the receiver accepted them. Do not claim instantaneous revocation of an in-flight request. Record the outcome as ambiguous when no reliable acknowledgement exists, prevent subsequent automatic retries to the invalidated endpoint, and require operator reconciliation.
- **Already acknowledged:** retain the acknowledgement and attempt evidence under the existing retention policy. Later endpoint changes do not undo a completed receiver invalidation.

A database check immediately before dispatch narrows the race but cannot make an external HTTP send atomic with an administrator's configuration change. The policy must explicitly acknowledge this boundary. Do not hold a database transaction open across HTTP I/O to simulate atomicity. The implementation must use a short, fenced dispatch authorization/check and define the point after which an in-flight request is considered already initiated.

### Destination safety remains independent of approval

Administrator approval is not a permanent network-safety exemption. At registration and on every attempt, apply the endpoint URI policy and resolve/connect-time anti-SSRF controls. DNS answers must be checked at connection time and the actual socket must connect to a validated address; redirects and proxies remain disabled unless a separately reviewed trusted-egress design says otherwise. A previously safe DNS result, a successful verification probe, or a matching endpoint fingerprint does not authorize a later connection to a newly resolved private, loopback, link-local or metadata address.

Do not log Logout Tokens, raw sid, credentials, full request/response bodies or sensitive URI query values. Operational evidence should use a safe endpoint identifier/fingerprint, configuration revision, attempt outcome and correlation identifier. Administrative changes, approval/revocation, verification, suppression and operator replay decisions require append-only audit evidence.

### Operator reconciliation and replay boundary

A suppressed or ambiguous delivery is not equivalent to successful logout at the RP. Central revocation remains final and is never rolled back, but the operator must be able to distinguish: not sent, possibly sent, acknowledged, and suppressed due to registration/configuration change. Reconciliation must inspect whether any attempt could have reached the previous endpoint, whether the new receiver represents the same logical RP/session store, and whether replay with the same token/jti remains valid. If safe replay cannot be established, keep the item terminal for automatic processing and require an explicit new, audited recovery decision; never mint a replacement token silently.

### Additional acceptance tests

1. URI syntax valid but exact endpoint approval absent -> no delivery.
2. Change host/path/port/query or session-required semantics after approval -> old verification invalid; no automatic send to old or new URI.
3. Revoke approval or disable client while an item is pending/retry-scheduled -> automatic delivery suppressed; central revocation remains committed.
4. Revoke approval after claim but before dispatch authorization -> fencing/revision check prevents network initiation.
5. Revoke approval after request initiation -> test documents unavoidable in-flight ambiguity; no later retry is sent to the revoked endpoint.
6. Replace endpoint with a new verified URI -> old queued items are not automatically retargeted; operator reconciliation is required.
7. Verification evidence expires or is withdrawn -> client becomes ineligible until reverified.
8. DNS changes between registration/verification and dispatch to a prohibited address -> connect-time policy rejects before socket connection.
9. Duplicate/replayed delivery during operator reconciliation preserves the agreed token/jti semantics and receiver idempotency.
10. Audit evidence distinguishes suppressed, ambiguous and acknowledged outcomes without recording token, sid, secrets or sensitive payloads.


## 6.3 Retention, audit evidence, telemetry and operational alerting

This section is a proposed operational policy for owner review. It applies the existing logical-model retention decisions; it does not create new retention periods, SLOs, alert thresholds, physical fields, schema, migrations or implementation.

### Separate durable audit evidence from delivery payload

Use the existing retention decisions in the logical persistence model:
- Security and administrative audit evidence: retain for 365 days (DEC-149, 2027-01-01; supersedes the earlier two-year period).
- Access logs: retain for one year.

Back-Channel Logout registration and delivery lifecycle events belong to security/administrative audit, not ordinary access logs. Record, at minimum: approval requested/granted/rejected/revoked; endpoint or receiver-profile change; verification performed/expired/withdrawn; client eligibility change; delivery intent created; attempt started; acknowledgement; retry scheduling; terminal failure/dead-letter; suppression; ambiguous outcome; operator reconciliation/replay/closure. Each event should identify actor or system principal, UTC time, client reference, safe endpoint fingerprint/configuration revision, correlation/intent reference, outcome and reason. Record approval actor separately from the actor who requested a change. Preserve append-only history; do not overwrite an earlier approval or verification event when configuration changes.

Do not copy protocol payloads into audit records. Never record compact Logout Tokens, raw sid/sub, access/refresh/ID tokens, client secrets, private keys, cookies, authorization codes, full HTTP bodies, unredacted exception messages, or sensitive URI query values. Use opaque internal correlation references and minimized, non-secret endpoint identifiers. Apply restricted access, tamper-evidence and export controls consistently with the existing security-audit policy; the exact tamper-evidence mechanism remains open.

The encrypted stable Logout Token is delivery material, not audit evidence. Keep it protected and access-restricted only while required for the delivery lifecycle under the existing owner decision 11D. On acknowledgement or explicit terminal closure, remove the payload according to the approved cleanup process while retaining the minimized audit trail for the established 365-day security/administrative period (DEC-149). A dead-letter item is not an acknowledgement: retain its payload only while a valid, explicitly authorized recovery remains possible and the token is still within its validity window. Once expired or recovery is abandoned/closed, the payload is no longer useful for protocol delivery and should be removed; retain the fact and reason for terminal closure. Do not invent a new long-lived token-retention period or retain expired tokens merely for forensic convenience.

### Metrics and traces

Expose operational signals with low-cardinality dimensions only. Suitable aggregate measurements include queue depth by delivery outcome, age of oldest pending item, attempts and acknowledgements, retry counts, dead-letter count, suppressed count, ambiguous outcomes, token-expiry-before-ack count, worker heartbeat/lease acquisition and lease-expiry/fencing counts, endpoint eligibility failures, and transport failure classes.

Allowed dimensions should be bounded categories such as outcome class, HTTP status class, retryable/terminal classification and environment. Do not use client IDs, user IDs, subject, sid, token jti, endpoint URI/host/path, correlation IDs, session handles, IP addresses or exception messages as metric labels. Detailed per-delivery investigation belongs in access-controlled audit/operational records, not metric dimensions. Traces must not capture request/response bodies, authorization headers, tokens or raw sensitive URLs.

### Alert conditions and operator response

The following conditions should be observable and alertable. Numeric thresholds, evaluation windows, paging severity, notification channels and service objectives remain owner/operator decisions and must be set before production:

- Oldest pending/retry-scheduled delivery exceeds the approved delivery objective, or queue depth grows persistently.
- Any delivery reaches dead-letter, expires before acknowledgement, or remains ambiguous after the configured reconciliation window.
- Acknowledgement rate falls materially or retryable network/408/429/5xx failures rise persistently.
- A client becomes ineligible while deliveries are pending, or a queued item is suppressed due to endpoint/approval/verification changes.
- Worker heartbeat stops, leases repeatedly expire, fencing rejects stale workers, or no worker is making progress while the queue is non-empty.
- Signing/decryption key material is unavailable, token materialization fails, clock skew threatens token validity, or the remaining retry horizon is insufficient.
- Destination validation rejects a DNS/connect-time address, redirect, proxy path or other anti-SSRF condition.
- Audit persistence fails or an administrative approval/revocation action cannot be durably recorded.

Alerts must distinguish central revocation (which remains committed) from downstream RP acknowledgement (which may be delayed or absent). A downstream delivery failure must never reverse or delay central revocation. Suppressed, dead-letter and ambiguous outcomes require an accountable operator workflow; do not auto-clear alerts merely because the queue item was deleted or its token expired.

### Operational dashboards and runbooks

A dashboard should show aggregate queue health, oldest age, delivery outcomes, retry/dead-letter/suppression/ambiguity trends, worker progress and key/transport failures. Drill-down must require authorization and show only minimized delivery metadata. Runbooks should cover: transient endpoint outage; receiver approval/verification expiry; endpoint replacement; unsafe DNS result; key/certificate unavailability; expired token; ambiguous in-flight outcome; dead-letter reconciliation; audit-store outage; and cleanup/retention verification.

Before production, owners/operators must decide and document delivery objective/SLO, alert thresholds and escalation, reconciliation ownership and time window, dashboard/exporter/retention configuration, audit tamper-evidence, and cleanup verification. The current repository's BFF observability documentation does not provide issuer-side delivery telemetry or production alerting; this proposal must not be read as evidence those controls exist.


## 6.4 Operational recovery: audit failure, prolonged outage, expiry and dead-letter

This section defines a proposed recovery model for owner/operator review. It preserves the binding invariant that central revocation and its durable delivery intent are committed atomically, and that downstream availability never delays or reverses central revocation. It does not select physical schema, state enums, retry values, new token generations, implementation or production procedures.

### Audit persistence failure

Distinguish the authoritative transactional security record from an external audit/telemetry sink:

- **Administrative approval, endpoint change, verification, eligibility revocation or operator recovery action:** fail closed if the required append-only security audit event cannot be durably committed with the administrative state change. Do not apply the change, authorize a new endpoint, or initiate manual replay without durable actor/time/target/reason evidence. A failed audit write must not be treated as success.
- **Central logout/revocation:** do not make downstream delivery or a separate telemetry/export sink a prerequisite. The central state transition, its authoritative revocation event and the complete required delivery-intent fan-out remain one atomic database transaction. If that transaction cannot commit, neither a partial revocation nor partial fan-out may be reported as committed. If it commits, a later failure exporting audit/telemetry must not roll back or delay the already-committed central revocation; raise an operational incident and repair the export path from durable source records.
- **Before a network send:** persist the durable attempt-start/dispatch evidence required by the approved audit policy before initiating HTTP. If that persistence fails, do not send. The delivery remains pending/held for recovery; central revocation remains committed.
- **After a network send:** if the receiver may have accepted the token but attempt/acknowledgement persistence fails, the outcome is ambiguous. Do not report acknowledgement, do not discard the stable token, and do not generate a new token. Once durable persistence is restored, reconcile and, if still eligible and valid, retry only the exact same token and `jti` to the same still-approved endpoint. Receiver idempotency handles a duplicate. Preserve a separate indication that the acknowledgement write failed.

An external log exporter outage is not the same as failure of the authoritative transactional audit record. Keep durable source evidence locally; alert on export lag and never silently drop or fabricate audit events.

### Prolonged receiver outage and token expiry

- Continue only the already-approved bounded retry policy while the exact persisted token remains valid, the retry budget remains, the endpoint is still approved/verified, and connect-time destination validation succeeds.
- Queue age consumes token lifetime. Before every retry, check the token's actual `exp`, the agreed clock-skew allowance and safety margin. Do not dispatch a request that could arrive outside the receiver's accepted validity window.
- When the retry budget is exhausted, the endpoint becomes ineligible, or the token validity horizon is reached, stop automatic sends and move to an explicit terminal/reconciliation outcome. An expired token is not a retry candidate even if the receiver has recovered.
- A prolonged outage therefore may result in central revocation being complete while the RP has no confirmed acknowledgement. Surface that distinction to operators and retain minimized audit evidence. Never extend `exp` or silently mint a fresh `jti` merely to make the old queue item deliverable.

### Dead-letter classification and manual reconciliation

Dead-letter/reconciliation must distinguish at least these cases:

1. **Terminal protocol/receiver response:** for example HTTP 400 or a non-retryable response. Preserve the attempt and safe failure class; do not retry the unchanged request automatically.
2. **Retry budget exhausted or token expired:** no further automatic delivery. The old token is no longer a valid recovery mechanism after expiry.
3. **Eligibility or endpoint approval withdrawn/changed:** suppress future attempts to the old endpoint. Never retarget the queued item automatically to a replacement URI.
4. **Ambiguous in-flight result:** request may have reached the RP but no durable acknowledgement was recorded. Treat it as possibly delivered, not as definitely failed or acknowledged.
5. **Audit persistence failure:** hold before send if dispatch evidence cannot be persisted; after-send persistence failure is ambiguous and requires durable reconciliation before another attempt.

The operator workflow should be explicit and audited:

- Establish the central revocation event and affected client/session scope without exposing raw sid, sub or token material.
- Inspect append-only attempt history, endpoint/configuration revision, approval/verification status, token validity and whether an HTTP request could have started.
- Confirm whether the same logical RP and session store still own the approved endpoint. A replacement endpoint is not assumed equivalent.
- Choose only among supported outcomes: acknowledge from verified durable receiver evidence; resume the same immutable token while it is still valid and the same endpoint/configuration remains approved; suppress/close as unrecoverable; or escalate for a separately authorized recovery design.
- Record operator identity, timestamp, reason, evidence reference and decision. Do not rewrite historical attempts or convert suppression/dead-letter into acknowledgement without evidence.

### Token-generation boundary during recovery

The current proposal authorizes no automatic replacement generation for an expired or possibly accepted token. A new Logout Token necessarily has a new `jti` and is a distinct protocol delivery generation; it must not be disguised as a retry.

A future owner-approved recovery design would need to define the triggering authority, proof/handling of prior ambiguous delivery, new token issuance and expiry, receiver replay/idempotency semantics across generations, endpoint approval, signing-key availability, audit linkage to the original revocation and cleanup of both generations. Until those rules and tests are explicitly approved, expired or ambiguous items remain terminal for automatic processing. A new unrelated user logout/revocation event follows the normal flow and must not be fabricated solely to bypass expiry.

### Retention decision still requiring reconciliation

Owner decision 11D in the logical persistence model says the stable signed Logout Token is persisted encrypted until delivery completes. The retention proposal in section 6.3 recommends removing protected payload after acknowledgement or explicit terminal closure, and removing expired/unrecoverable payload. The documents do not yet define whether dead-letter, operator closure, or expiry constitutes "delivery completes" for decision 11D. Do not treat this wording as authority to implement deletion on those transitions. Before implementation, the owner must explicitly reconcile the lifecycle meaning, any authorized recovery period, and the point at which encrypted token material may be destroyed. Until then, retain the existing protection requirements and leave automated cleanup behavior undecided; minimized audit evidence remains governed by its separately decided retention period.

### Recovery acceptance tests

1. Administrative approval/revocation fails closed when its authoritative audit write cannot commit.
2. Central revocation + required delivery intents commit atomically; downstream audit exporter outage after commit does not roll back revocation.
3. Dispatch evidence persistence failure prevents network initiation.
4. Receiver accepts a request but local acknowledgement persistence fails: state remains ambiguous; recovery retries only the same token/`jti` while valid and eligible.
5. A recovered receiver after token expiry does not receive the expired token; no replacement `jti` is minted automatically.
6. Retry-budget exhaustion and terminal protocol response move to an operator-visible terminal state with append-only evidence.
7. Revoked/changed endpoint blocks future attempts and never retargets old queued work.
8. Operator reconciliation records actor, evidence and outcome; it cannot mark success without durable receiver evidence.
9. Duplicate same-token delivery is idempotent at the receiver; a separately generated token is rejected by the workflow unless a distinct approved recovery policy exists.
10. Cleanup behavior for expired/dead-letter token payload follows an explicit owner-approved reconciliation of decision 11D; tests must prevent premature deletion and verify the eventual approved terminal cleanup behavior.

No retry constants, numeric recovery windows, SLOs, physical data model, implementation or production runbook owner have been selected here.


## 6.5 Owner decision register before implementation

The following decisions are intentionally left open. The design sections above describe safety constraints, not a complete operational policy. Implementation must not infer defaults from examples or from the fact that a value is technically configurable.

| Decision | Required owner choice | Safety invariant until decided |
|---|---|---|
| Delivery success evidence | Define whether only a durable receiver HTTP 200/204 response is sufficient, and whether any separately authenticated receiver evidence may support manual reconciliation. | No operator may mark a delivery acknowledged from an unverified assertion, dashboard observation or absence of an error. |
| Ambiguous in-flight outcome | Define the accountable owner and maximum reconciliation workflow for a request that may have reached the RP but has no durable acknowledgement. | Treat as possibly delivered; no blind new-token generation, no false acknowledgement. |
| Retry policy | Select bounded attempt count, backoff/jitter, treatment of Retry-After, timeout and network failure classes. | Retry only the exact persisted token/`jti`, within validity and eligibility; no unbounded retry. |
| Clock and expiry guard | Select accepted clock skew, safety margin, clock-health gate and behavior when clock uncertainty exceeds the margin. | Never send when receiver acceptance before `exp` cannot reasonably be assured. |
| Delivery objective and escalation | Define SLO/objective, alert thresholds, escalation channel, reconciliation owner and response window. | Central revocation remains complete even if RP acknowledgement is late or absent; no silent queue ageing. |
| Endpoint/configuration revocation race | Define how operator UI reports an already-started request and how its result is reconciled after endpoint approval is withdrawn. | A request already initiated cannot be recalled; no subsequent retry to the revoked endpoint and no automatic retarget. |
| Manual acknowledgement evidence | Define acceptable cryptographic/administrative evidence, provenance, validation and audit linkage for any acknowledgement entered outside the normal HTTP response path. | Manual action cannot rewrite attempt history or convert dead-letter/suppression into success without verifiable evidence. |
| Terminal token payload retention | Reconcile decision 11D's "until delivery completes" with dead-letter, expiry, operator closure and unrecoverable outcomes; specify the destruction authority and verification. | Do not implement automatic payload deletion for these cases until the owner explicitly resolves the conflict. |
| New recovery generation | Decide whether a new Logout Token generation is ever allowed after expiry/ambiguity, who authorizes it, how it is linked to the original revocation, and how receiver idempotency spans generations. | No automatic replacement token or new `jti` as a retry. |
| Key/certificate outage recovery | Define key availability, rollover/retention and whether queued immutable tokens remain deliverable after signing-key changes; separately define compromise response. | Never weaken signature validation or silently re-sign an existing delivery with a different key/token. |

### Decision evidence and change control

Each decision should be recorded with: owner/approver, date, rationale, affected design sections, security/privacy impact, acceptance tests and whether it changes an already-approved logical decision. A decision that changes decision 11D or 11E must update the logical persistence model and all dependent design/status/memory documents in the same reviewed change.

Until these decisions are made, the delivery design remains a proposal. This register does not authorize schema, ORM mappings, migrations, code, UI, worker, retry values, retention behavior, deployment or production operations.

## 6.6 Cross-document reconciliation with logical decisions 11D–11F

A source-of-truth check against the owner-decided `docs/architecture/logical-persistence-model.md` (master, decisions dated 2026-12-12) establishes the following boundaries. This section clarifies existing decisions; it does not add or amend them.

### 11D — stable encrypted delivery token

- The exact signed Logout Token for one delivery must be persisted encrypted and reused unchanged, including its `jti`, for every retry. A database dump alone must not disclose a usable token, and the token must never appear in logs or audit metadata.
- The logical decision does not require signing or storing the token inside the central-revocation transaction. It requires the token to be durably materialized before the first HTTP send; the proposed worker may create it after claiming an already-committed delivery intent, then persist it conditionally under its lease/fencing token before network I/O.
- This distinction preserves 11E: central revocation and the complete required delivery-intent set commit atomically, while signing, token persistence, network attempts and acknowledgement occur asynchronously.
- The phrase “until delivery completes” remains authoritative but does not define whether post-ack retention includes a grace window or when an unrecoverable dead-letter/expired item may be erased. Sections 3.3 and 6.3 contain proposed cleanup wording that cannot override 11D. No automatic deletion on acknowledgement, dead-letter, expiry or operator closure is authorized until the owner resolves that lifecycle.

### 11E — atomic revocation and delivery-intent creation

- The authoritative transaction covers the central state changes, the append-only `RevocationEvent`, and every required `LogoutDelivery` for the affected client/target-scope set. It must not make central revocation depend on DNS, TLS, receiver availability, HTTP response or telemetry export.
- The set must be complete for the revocation trigger: app-only logout is scoped to its selected client and current OP session; sign-out-everywhere and identity unlink/disable derive all affected sessions/grants and eligible clients rather than reusing only the initiating browser session.
- Network dispatch, retry scheduling, acknowledgement and delivery-attempt history are subsequent durable work. A failed send cannot roll back central revocation or delete the already-committed intent. A consumer acknowledgement is valid only after durable local invalidation under the receiver contract.
- Session/client correlation required to build a session-specific token must be available to the asynchronous dispatcher without substituting internal `OpSession.Id` for OIDC `sid`. The association/issuance boundary and failure window documented in the issuer design remain unresolved implementation gates; this section does not select a new hook or persistence representation.

### 11F — audit is not delivery payload or telemetry

- Security audit history remains append-only and immutable, with the existing two-year security/administration retention; access logs retain the existing one-year period. Delivery lifecycle evidence belongs to security/administrative audit, with minimized identifiers and no token, raw `sid`/`sub`, cookie, secret or full HTTP payload.
- The encrypted Logout Token is delivery material, not an audit record. Retaining or deleting that payload does not change audit retention. Metrics/exporter failures after the authoritative transaction commits must not roll back revocation or erase audit evidence.
- Where a privileged administrative approval/configuration/recovery action requires an authoritative audit event, the proposed fail-closed behavior remains appropriate if that event cannot commit. This does not turn best-effort telemetry into a transaction prerequisite.

### Reconciliation outcome

No contradiction was found between the atomic intent requirement (11E) and lazy token materialization before send. The unresolved owner decision is the terminal encrypted-payload lifecycle under 11D, plus the operational choices already listed in section 6.5. Any change to the approved 11D/11E/11F semantics requires an explicit owner decision and a coordinated update to the logical persistence model and dependent documents. No physical schema, migration, product code or operational default is authorized by this reconciliation.


## 6.7 Receiver contract and current issuer conformance gaps — 2026-12-19

This section reconciles the proposed sender with the current BFF receiver implementation and current issuer source on `master`. It records compatibility requirements and implementation gaps; it does not approve or implement a sender.

### Current BFF receiver contract (source-verified)

The current `src/AuthGateway.Bff/BackchannelLogout.cs` implementation:

- Requires one form field named `logout_token`, limits the request body to 32 KiB and the compact token to 16 KiB, and returns `no-store` responses.
- Validates issuer against discovery, audience against the configured client ID, lifetime/expiry, issuer signing key and an explicit RSA/ECDSA algorithm allowlist. Unknown signing key triggers a JWKS refresh request and HTTP 503; other invalid tokens are HTTP 400.
- Requires `typ=logout+jwt`, a non-empty `jti`, integer `iat`, the Back-Channel Logout event, no `nonce`, and a non-empty `sid`. `sub` is optional; when present it is passed as an additional consistency constraint to the durable session store.
- Uses 30 seconds of clock skew and rejects an `iat` more than five minutes old (plus skew) or more than skew into the future. The replay record expiry is derived from `iat + 5 minutes + 30 seconds`. The JWT lifetime validator separately enforces the token's actual `exp`.
- Calls the session store to atomically record replay protection and revoke matching issuer/client/sid sessions; it returns HTTP 200 after that call completes.

Consequences for the sender proposal:

1. The sender must always include the original OP `sid`; subject-only delivery is incompatible with this receiver. Include `sub` only when the verified association supplies it and preserve the receiver's sid-first scoping.
2. The sender must set an explicit `exp` and stop retries before the earliest applicable boundary: token `exp`, the receiver's five-minute `iat` acceptance horizon, endpoint eligibility expiry/revocation, or the approved retry budget, with owner-approved safety margin. The OIDC specification's short-expiry recommendation (preferably no more than two minutes) is stricter than the receiver's five-minute maximum age; the receiver limit is not permission to issue five-minute tokens.
3. A 200 response is meaningful only because this receiver persists replay and session invalidation before returning it. A 204 is protocol-valid in OIDC, but the current receiver returns 200. The sender may treat either as protocol success only after the owner-approved response contract is fixed; do not infer manual acknowledgement from logs or telemetry.
4. A repeated identical token is idempotent at the receiver through `(issuer, client, jti)` replay handling and durable session revocation. A distinct `jti` is a distinct protocol generation, not a retry; any post-expiry replay requires a separately approved policy and explicit linkage to the original logical revocation.

### Current issuer source gaps (not merely future hardening)

The current issuer implementation does not yet satisfy the proposed sender prerequisites:

- `CentralSession.CreateAsync` generates the raw `sid`, stores only `SessionIdHash` in `OpSession`, and returns the raw value to the protected OP cookie/principal. No recoverable protected server-side `sid` field exists for an asynchronous sender.
- `TokenPrincipal` assigns `sid` to both Access Token and Identity Token destinations, but the issuer has no durable session/client association proving which client received an ID Token for that OP session. PR #40's pinned OpenIddict pipeline investigation identifies a possible token-endpoint `ProcessSignInContext` observation point after ID Token generation, but it is not implemented and still has a response-delivery crash window.
- Current `AddLogoutDelivery` writes the internal `OpSession.Id` GUID to `TargetSessionId`, not the OIDC `sid`. It also documents token generation at delivery time, while decision 11D requires one stable signed token encrypted before first send and reused unchanged on retries. The existing pending row is an intent, not a ready-to-send notification.
- App-only logout currently calls `AddLogoutDelivery` for a resolved client without checking a durable session/client association or the proposed default-deny administrator approval/receiver-verification gate. A registered URI alone is not proof of eligibility.
- Sign-out-everywhere obtains all active sessions from `TerminateAllAsync`, but the current enqueue loop iterates grants and passes only the initiating browser's `session` to each delivery. It therefore does not create the complete client/session pair set required by decision 11E and the consumer contract. The intended pairwise fan-out remains unimplemented.
- In the current logout handler, domain session/family changes, `RevocationEvent` and pending delivery rows are saved together through the issuer DbContext. OpenIddict token revocation is invoked afterward through the OpenIddict manager. Because decision 11C assigns protocol artifacts to OpenIddict, do not overstate this as one proven atomic transaction spanning both the domain records and every OpenIddict token artifact; preserve the library boundary and verify its transaction semantics separately before changing it.

### Reconciliation and implementation gate

The logical decisions remain authoritative: 11D governs stable encrypted token custody; 11E governs complete atomic domain revocation plus required delivery-intent fan-out; 11F governs append-only audit. The current source findings above are conformance gaps, not amendments to those decisions. Before any sender implementation, the owner-approved design must resolve session/client association and its issuance boundary, protected sid custody, eligibility/approval, complete pairwise fan-out, response/retry timing against the receiver's actual limits, and the domain/OpenIddict transaction boundary. No physical schema, migration, product code, worker, discovery capability flag, retry value, cleanup policy or production behavior is authorized here.


### Additional revocation-trigger coverage gaps

A focused inventory of the current issuer admin/provider paths found another mismatch with the decided consumer contract and logical decision 11E:

- The existing admin client-block path revokes domain grants and refresh families, changes the client to Blocked, writes a `RevocationEvent` and security audit record, and saves them together. It then revokes OpenIddict tokens through the manager. It does not enqueue any `LogoutDelivery` records for the affected client sessions before blocking the client. This is a missing notification path, not a reason to send to a now-blocked endpoint; the owner-approved policy must define the correct pre-block intent/eligibility semantics without dispatching to an ineligible endpoint.
- The reviewed issuer endpoints contain no implemented ExternalIdentity unlink/disable administrative operation that revokes dependent OP sessions and enqueues client/session notifications. A global provider disable action does exist (`POST /admin/providers/{providerKey}/disable` via `ProviderStateAsync`); it changes provider state and records administrative/security evidence, but does not revoke dependent OP sessions or enqueue client/session notifications.
- The consumer contract and lifecycle docs require notifications for account/client/provider/identity revocation scopes. Current implemented logout enqueue is concentrated in user RP-initiated app/everywhere logout; it is not yet a complete revocation-event-to-delivery-intent mechanism.

Before implementation, inventory every authoritative revocation command (app logout, sign-out-everywhere, client block, account suspension/closure, identity unlink/disable, provider compromise/disable, session expiry/revocation and grant revocation), define its exact affected session/client set, and prove that its domain state, audit/revocation event and complete required delivery-intent set share the approved transaction boundary. For blocked/revoked clients, endpoint eligibility and notification intent must be resolved before endpoint suppression; do not dispatch after approval is withdrawn and do not silently omit the required intent. No new trigger policy or implementation is approved by this source inventory.


## 6.8 Revocation-trigger coverage matrix — 2026-12-19

This matrix reconciles the decided [Consumer Logout and Revocation Contract](consumer-logout-and-revocation-contract.md) and [Account Security Lifecycle Policy](account-security-lifecycle-policy.md) with the issuer source currently on `master`. “Not found” means no implementing use case was found in the reviewed issuer source; it is not a policy decision to omit that trigger.

| Trigger / operation | Required affected set from decided contract | Current source evidence | Delivery coverage |
|---|---|---|---|
| RP-initiated app-only logout | Matching client authorization/session; preserve unrelated clients and the OP session | Implemented in issuer logout POST; revokes relevant client grant/families and creates a delivery intent | Partial: intent uses internal session GUID, not OIDC sid; no durable session/client association or sender |
| User sign-out-everywhere | Every active OP session and each affected client session | `CentralSession.TerminateAllAsync` terminates all Account sessions; issuer loops grants | Incomplete: enqueue loop associates grants with initiating session rather than all affected sessions; no sender |
| Admin client block/suspend | Every active session for the blocked client; central authorization denied | Admin block revokes grants/families, blocks client and records revocation/audit | Missing: no delivery intents; endpoint eligibility/revocation ordering unresolved |
| Account suspension/closure | All Account sessions/grants and all affected client sessions | Account states exist in domain and policy, but no account suspend/close revocation command was found in reviewed issuer endpoints | Missing use case and delivery fan-out |
| ExternalIdentity unlink | Only sessions/grants authenticated through that identity | Lifecycle policy defines scope; no unlink command/handler was found in reviewed issuer endpoints | Missing use case, provenance-based affected-set query and fan-out |
| ExternalIdentity disable | Only sessions/grants authenticated through that identity | Identity state exists and login/authorization checks reject non-active identity; no administrative disable/revocation command found | Existing-session revocation and delivery missing |
| Global provider disable/compromise | Only sessions authenticated through that provider | Provider disable UI/action exists; it changes provider availability, but reviewed path does not revoke dependent OP sessions or enqueue deliveries | Missing session-provenance fan-out and delivery intents |
| Central session expiry/admin revocation | Matching OP session and associated grants/client sessions | Session expiry is enforced by central session resolution; no expiry-triggered delivery path found. Direct admin session revoke use case not found in reviewed endpoints | Missing expiry/revocation delivery path |
| Refresh-token replay/compromise | At minimum affected refresh family; broader session/grant scope only if policy says so | Refresh replay handling revokes the family and records security evidence | No BCL intent found; policy must distinguish family-only revocation from session termination before adding notifications |
| Login replaces an existing browser/account session | Previous OP session is marked revoked in both local and upstream login paths | Previous session is revoked in issuer/provider callback code | No matching revocation event or delivery intent found; whether this is a logout notification trigger must be explicitly reconciled with session semantics |
| Consumer local logout | Consumer invalidates its own local session; may revoke own grant | Contract explicitly says no BCL notification to the initiating consumer is required | Correctly excluded as a notification-to-self trigger |

### Required next design artifact

Before implementation, define one revocation-trigger inventory with, for every command: authority and actor; event type; exact affected Account/ExternalIdentity/Provider/OP-session/client/grant/family set; provenance query and treatment of missing/ambiguous provenance; whether the OP session itself ends; whether BCL is required; exact audience + sid mapping; endpoint eligibility decision point; atomic domain records and delivery-intent set; OpenIddict artifact revocation boundary; audit evidence; idempotency/deduplication key; and failure/recovery behavior.

The inventory must not collapse refresh-family revocation into OP-session termination, nor infer identity provenance from the Account's current links. A session may have been authenticated through a different identity than the one currently linked. Use the authentication-event/dependency evidence described by the logical model. If the exact affected set cannot be proven, fail closed and do not broaden to unrelated client sessions.

The existing logical decision 11E requires the central revocation event and all required delivery intents for its decided affected set to be committed atomically in the domain persistence boundary. OpenIddict token artifacts are managed by OpenIddict (11C); current source saves domain changes before invoking the OpenIddict manager, so a shared transaction must not be assumed. A future design must document the recovery/consistency boundary rather than claim atomicity across both stores without evidence.

This is a coverage analysis only. It does not approve new trigger semantics, physical schema, migrations, implementation, sender/worker, retries, cleanup, or production changes.


## 6.9 Command-level transaction and consistency matrix — 2026-12-19

This section maps the current issuer command boundaries to the owner-decided lifecycle and logical transaction requirements. It is source analysis, not authorization to change command semantics or implement delivery.

| Command / trigger | Current domain mutation and evidence | Current persistence / external boundary | Required BCL target and unresolved gap |
|---|---|---|---|
| App-only RP logout | Revokes the selected client's grant/refresh families, records a `RevocationEvent`, creates pending delivery intent(s), retains central OP session | Domain records and pending intent are saved through the issuer DbContext; OpenIddict token revocation is then invoked via its manager | Must target only this client and the exact OP session(s) whose grant/families were revoked. Existing intent uses internal session GUID, not recoverable OIDC sid; prove transaction/deduplication and OpenIddict failure recovery |
| Sign-out-everywhere | Terminates all active Account OP sessions, revokes applicable grant/families, records revocation/audit and enqueues intents | Domain state and intent share issuer DbContext save; OpenIddict token revocation follows through manager | Must produce complete client × affected OP-session pairs, not grant × initiating-session. Need exact fan-out, concurrency and partial OpenIddict failure recovery |
| Admin client block | Revokes client's grants/families, changes client to Blocked, records `RevocationEvent` and security audit | Domain records saved by issuer DbContext; OpenIddict application/token manager operations occur outside that domain save boundary | No delivery intents currently. Decide how to create intent for each previously eligible session before endpoint eligibility becomes blocked; never dispatch after block/approval withdrawal. Cross-store consistency not proven |
| Admin provider disable | `ProviderStateAsync` changes provider state and records administrative/security audit | Provider state/audit saved in issuer DbContext | Existing endpoint exists, contrary to the earlier “no provider-disable action” wording. No dependent-session revocation or BCL intent fan-out. Need historical provenance query and atomic domain mutation + intent set |
| ExternalIdentity unlink / disable | Lifecycle policy requires proportional revocation; source has identity state/event/dependency concepts | No administrative/self-service unlink or disable command was found in reviewed issuer endpoints; no command transaction to assess | Must identify only sessions authenticated through that identity using immutable `AuthenticationEventDependency`; preserve last-usable-identity safeguard and tombstone rules; then revoke dependent sessions/grants and enqueue complete client/session pairs atomically |
| Account suspend / close | Domain status enum and lifecycle policy define all-session/grant revocation | No account suspend/close command was found in reviewed issuer endpoints | Must revoke all account sessions/grants and enqueue every eligible affected client/session pair in the same domain transaction |
| Admin-role removal | Lifecycle policy requires administrative sessions/grants revoked and authorization re-evaluated immediately | Admin role management exists; full session/grant revocation and delivery behavior was not verified in this review | Must distinguish privilege invalidation from full OP logout, define affected sessions and BCL requirement; no inferred scope |
| Refresh-token replay | Revokes the affected refresh-token family and records security evidence | Family mutation/audit are persisted by issuer DbContext; OpenIddict artifact handling is a separate library boundary | Policy does not equate family-only revocation with OP-session termination. Do not emit session-wide BCL until owner-approved target semantics establish it |
| Login replaces previous browser session | Previous `OpSession` marked Revoked during local/upstream login; new session/authentication event is created in the same relational transaction | Issuer DbContext transaction wraps session/provenance changes and audit; this is not an RP-initiated logout command | No delivery intent currently. Decide whether replacement is notification-worthy and whether it revokes all associated client grants or only the central browser session; do not silently widen |
| Idle/absolute session expiry | `ResolveAsync` denies expired session and clears/declines central session use; no scheduled expiry command found | Resolution path does not establish a durable revocation event + delivery fan-out for expiry | Define whether expiry is a notification trigger and how an asynchronous durable event is created; avoid relying on a request-time observation that may never occur |

### Transaction boundary rules for the future command inventory

1. For each approved revocation command, compute its complete affected set from authoritative domain relationships and immutable authentication provenance before mutating records. Current Account identity links are not a substitute for historical `AuthenticationEventDependency` evidence.
2. In one relational domain transaction, persist the central state changes, one immutable `RevocationEvent`, append-only security audit evidence, and the complete deduplicated delivery-intent set required by that event. Consumer network availability is never part of this transaction.
3. Keep refresh-family-only revocation distinct from OP-session termination. Keep grant/client scope distinct from account-wide scope. Never broaden an affected set because the exact provenance is missing; fail closed and record the unresolved case for governed handling.
4. OpenIddict owns protocol artifacts under decision 11C. Current issuer paths save domain changes before invoking OpenIddict managers; do not claim one atomic transaction across EF domain records and OpenIddict storage without proving the exact transaction enlistment/connection semantics. A future implementation needs an explicit consistency/recovery design for failure after domain commit but before/during OpenIddict revocation.
5. A successful database commit means the central revocation and required delivery intents are durable, not that consumers have logged out. The sender later materializes one stable encrypted Logout Token and performs at-least-once delivery under the separate delivery state machine.
6. Every command needs concurrency/idempotency rules: repeated command, concurrent command, partial target discovery, missing association, endpoint approval change, and OpenIddict manager failure. Append-only evidence must distinguish “domain revocation committed”, “protocol artifact revocation attempted/completed”, “delivery intent created”, and “consumer acknowledged”.

### Corrections to the earlier section 6.8 inventory

- A provider-disable administrative endpoint does exist. The gap is not absence of the disable command; it is absence of dependent-session revocation and delivery-intent fan-out.
- Account suspension/closure and ExternalIdentity unlink/disable are policy-defined but no corresponding command was found in the reviewed issuer endpoint source.
- This correction supersedes the earlier shorthand that provider disable itself was not implemented.

No policy decision, physical schema, ORM mapping, migration, product code, sender/worker, retry/retention behavior, or production operation is approved by this section.



## 6.10 Concurrency windows and required invariants — 2026-12-19

This section records source-derived race conditions and the behavioral invariants that future implementation and PostgreSQL integration tests must prove. It does not select a locking strategy, isolation level, schema, retry policy or implementation.

### Existing concurrency controls and their limits

- AuthGatewayDbContext maps PostgreSQL xmin as an optimistic concurrency token for domain entities. A stale update to the same tracked row can therefore fail with DbUpdateConcurrencyException; it is not a substitute for serializing a multi-row command or protecting a query-derived affected set from phantoms.
- EF Core SaveChangesAsync provides a transaction for the changes in that single save when the provider supports transactions. In RP logout, the domain revocation event, family/session mutations, audit and pending delivery rows are staged in one context and saved together. The endpoint does not wrap its preceding reads and the later OpenIddict manager calls in one explicit transaction.
- Provider callback has an explicit relational transaction around account/identity/session/provenance/audit persistence. It uses the provider instance read earlier in the callback and does not re-read/lock its enabled state inside that transaction after the external code exchange.
- The unique delivery deduplication index protects a repeated key. The current key includes a newly created RevocationEvent.Id; it prevents duplicate rows for the same event/client/session tuple, but does not make two separately submitted commands for the same logical revocation idempotent.

### Race matrix

| Concurrent operations | Source-derived window | Required invariant / test outcome |
|---|---|---|
| Two app-only logouts for the same client and OP session | Both can read the same active refresh families and create distinct RevocationEvent IDs. Concurrent family updates may conflict through xmin; each command has a separate delivery dedup key. | One logical revocation must not create duplicate semantic delivery intents. A stale-row conflict must not be reported as success; a safe retry must re-evaluate state and be idempotent. |
| App-only logout vs sign-out-everywhere | Both can target the same refresh-family rows; app logout scopes to one session, everywhere scopes all account families and sessions. | Central state must converge to revoked; no family may be resurrected or omitted. Conflict/retry must recompute the full authorized scope. Delivery fan-out must reflect the event's actual scope, not a stale snapshot. |
| Two simultaneous sign-out-everywhere commands | Both enumerate active sessions/grants/families before the save. xmin can detect conflicting updates to rows both mutate, but each command creates a different RevocationEvent and distinct delivery keys. | A single account-level logical operation must be idempotent; all sessions/grants that are in scope at its serialization point must be revoked and each eligible client/session pair represented exactly once for that operation. |
| Sign-out-everywhere vs new login/session creation | The sign-out query can enumerate active sessions before a concurrent login transaction inserts and commits a new session. Default transaction isolation does not by itself make the query's result a stable account-wide set. | Define an account-level serialization boundary so a session is either included in the sign-out or is created after its completion and cannot inherit stale authorization. Test both commit orders and a concurrent start barrier. |
| Sign-out-everywhere vs new authorization/grant creation | Existing grants are enumerated before commit; an authorize request can create a grant concurrently. | A grant/session authorization cannot escape the global sign-out boundary. Re-check account/session generation or equivalent approved invariant at the authorization/token boundary. |
| Client block vs authorize/token issuance | AuthorizeAsync reads client status and grant state before issuing an authorization result; TokenAsync rechecks client status and grant, but those reads are not serialized with the admin block transaction. Block saves domain state before revoking OpenIddict artifacts. | Once block is committed, no subsequent authorization or token issuance may succeed. Requests racing with block must have a defined linearization point; test block-before-check, block-between-check-and-issuance, and block-after-issuance. |
| Provider disable vs provider callback | Callback rechecks provider/client offering before exchanging the code, then performs external exchange; its relational transaction starts later and does not re-read provider state. Disable can commit in that interval. | A callback may create a session only if provider and client policy are still eligible at the chosen commit boundary. Test disable before recheck, during exchange, immediately before transaction, and during transaction. |
| Identity disable/unlink vs callback | Future command is absent; callback resolves identity in its transaction after earlier provider offering check. | Identity must still be active at the session/provenance commit boundary. The exact affected set for later revocation must use immutable authentication dependencies. |
| Two callback requests / parallel sign-ins in one browser | Provider-flow replay consumption is an IMemoryCache check/set per issuer process; source comments acknowledge it is not cross-replica. Parallel valid flows can both replace the same cookie session and create separate sessions. | State/code replay must be single-use across replicas. For same-browser replacement, only one successor session should remain active or the loser must be safely terminated. Test same-instance and multi-instance races. |
| Refresh rotation/replay vs logout or client block | Token handler reads grant/session/family and may rotate a family while a revocation command changes the same records; OpenIddict token artifacts are also mutated through its manager. | A revoked family/grant/session cannot produce a valid successor token after the revocation linearization point. Any concurrency conflict must fail closed and must not leave a successor refresh token usable. |
| Delivery sender vs endpoint/client eligibility revocation | Proposed worker claims a delivery while an administrator disables the client, revokes endpoint approval or changes its config. | Eligibility/config revision must be revalidated at the last safe point before dispatch; a stale claim must be fenced. A request already initiated cannot be recalled; no later retry/retarget is allowed after revocation. |

### Required concurrency invariants

1. **Linearizable revocation boundary:** each owner-approved revocation command has one defined point at which its affected account/session/client set is fixed. Concurrent session/grant creation must serialize before or after that boundary; it must not slip through a completed account-wide revocation.
2. **Atomic domain write set:** the central revocation state, immutable revocation event, audit evidence and complete required delivery-intent set commit or roll back together. If a stale xmin or unique constraint aborts the save, the command must not report success or continue to OpenIddict token revocation as if the domain commit succeeded.
3. **Idempotent command semantics:** retrying the same request after timeout must resolve to the same logical revocation result and not mint a second semantic event/delivery set. A unique index whose key includes a fresh event ID is only row-level deduplication, not command idempotency.
4. **No stale authorization after revocation:** authorization-code creation, token issuance, refresh rotation and client/provider eligibility must observe the revocation boundary. No read-before-write snapshot may authorize after the relevant revocation has committed.
5. **No false all-session claim:** sign-out-everywhere must include sessions created concurrently according to its serialization rule; its audit count and delivery set must correspond to the same committed affected set.
6. **Provider/identity provenance is checked at commit:** provider/identity status and client allowlist eligibility must be validated at the session creation commit boundary, not only before a remote round trip. Historical provenance remains immutable after sign-in.
7. **Cross-store recovery is explicit:** if domain commit succeeds but OpenIddict artifact revocation fails, the operation remains centrally revoked and the failure is durably recoverable; if domain commit fails, OpenIddict revocation must not proceed as though the coordinated operation committed. No shared transaction is assumed.
8. **At-least-once delivery remains separate:** sender concurrency, lease fencing and duplicate requests must preserve the same immutable token/jti; receiver replay/idempotency handles duplicates. Endpoint revocation fences future attempts, not an HTTP request already in flight.

### Minimum PostgreSQL concurrency test scenarios

- Two concurrent app-only logout requests for the same tuple: one semantic intent, no false success, no active family remains.
- App-only logout racing sign-out-everywhere: all affected families revoked, complete and correctly scoped intents, deterministic conflict/retry outcome.
- Two concurrent sign-out-everywhere requests: idempotent result, no duplicate semantic deliveries.
- New session and new grant creation racing sign-out-everywhere: each operation serializes on a documented boundary; no post-completion escape.
- Client block racing authorize and refresh/token issuance: no token is issued after block's linearization point.
- Provider disable racing callback at each boundary, including remote code exchange: no session commits against a disabled provider.
- Two callback replicas consume the same state concurrently: exactly one accepted callback.
- Two valid parallel callbacks for the same browser session: no orphan active session.
- Refresh rotation racing family/session/client revocation: no usable successor token after revocation.
- Sender claim racing endpoint approval revocation: stale claim fenced; no retry to revoked endpoint.
- Inject failure before domain save, after domain save but before OpenIddict manager completion, and after HTTP dispatch but before acknowledgement persistence; assert durable recovery state and truthful outcome.

These tests require real PostgreSQL and independent processes/DbContexts with barriers, not only in-memory tests. The exact isolation/locking primitive, command idempotency token, account serialization mechanism and recovery worker remain design choices for a separately approved implementation proposal.

No owner policy decision, physical schema, ORM mapping, migration, product code, worker, retry/retention behavior, deployment or production operation is approved by this section.


## 6.11 Cross-store consistency and recovery architecture — 2026-12-19

This section turns the source and race analysis in 6.8–6.10 into a conceptual recovery model. It separates three independently observable outcomes: (1) the authoritative Auth-Gateway domain revocation, (2) convergence of OpenIddict protocol artifacts, and (3) downstream RP Back-Channel Logout delivery. These outcomes must never be collapsed into one Boolean “logout succeeded” result.

### Consistency boundaries and guarantees

**A. Authoritative domain transaction.** The owner-approved logical decision 11E requires the central revocation state, its immutable RevocationEvent, append-only authoritative audit evidence, and the complete required LogoutDelivery intent set for the exact affected client/session pairs to commit atomically in the domain relational transaction. If this transaction rolls back, none of those effects is authoritative and no later OpenIddict revocation or network notification may be reported as having completed. The affected set must be derived from the immutable authentication provenance and the command's defined serialization boundary; incomplete provenance must not be expanded by guessing.

**B. OpenIddict protocol-artifact convergence.** OpenIddict owns its protocol token artifacts under logical decision 11C, but this is a logical ownership boundary, not a separate database boundary in the current host. Source review of the pinned OpenIddict.EntityFrameworkCore 7.10.1 implementation confirms that UseDbContext<AuthGatewayDbContext>() supplies the same scoped AuthGatewayDbContext used by issuer endpoints. OpenIddict token-store updates call SaveChangesAsync on that context. Current handlers nevertheless save the domain transaction before enumerating and revoking token entries, without an explicit transaction spanning both stages; partial token revocation can therefore follow an already committed domain revocation. A single explicit relational transaction spanning the domain write set and all required OpenIddict token-status updates is technically plausible and should be evaluated before introducing a separate reconciler. If exact token enumeration, cache consistency, concurrency handling or transaction cost prevents that guarantee, a durable event-scoped reconciliation mechanism remains the fallback. In either design, never resurrect domain state or report protocol-artifact convergence until the exact required token set is verified.

**C. Downstream BCL delivery.** LogoutDelivery is a protocol-specific durable intent, not proof that an RP received or processed a Logout Token. Delivery is asynchronous and at-least-once. The exact signed Logout Token and stable jti must be encrypted and durably persisted before the first HTTP request, then reused unchanged for retries. The receiver's durable replay protection and idempotent session invalidation absorb duplicate delivery. An HTTP acknowledgement is a separate outcome from central revocation and OpenIddict artifact convergence.

A generic SecurityOutboxEvent may be useful for dispatching internal work, but it does not replace the BCL-specific delivery record, its immutable protocol payload, per-client audience, sid correlation, endpoint eligibility checks or acknowledgement lifecycle. Likewise, a BCL delivery row does not by itself prove that OpenIddict artifacts were revoked.

### Failure-window matrix

| Failure window | Required interpretation | Recovery boundary |
|---|---|---|
| Before the domain transaction commits | No authoritative revocation, event, audit event or delivery intent has committed. Do not report success and do not proceed to OpenIddict mutation or HTTP. | Roll back. A retried command must resolve through command-level idempotency and recompute/revalidate the exact affected set. |
| Domain transaction commits, process stops before OpenIddict revocation begins | Central revocation and its complete delivery intents remain authoritative. OpenIddict artifacts may still exist and must not be mistaken for active domain authorization. | A durable reconciliation signal committed with the domain transaction must make the unfinished OpenIddict work discoverable after restart. |
| OpenIddict revocation partially succeeds, then fails or the process stops | Domain state remains revoked. Some protocol artifacts may have been revoked and others may remain. Do not roll back domain revocation or mark cross-store convergence complete. | Retry idempotently against the original event and exact target set; persist per-target progress/outcome or derive it safely from OpenIddict state. Repeated repair must not recreate or reactivate artifacts. |
| Domain commit succeeds but required delivery-intent fan-out is incomplete | This violates decision 11E and the atomic-domain-write invariant; it is not an ordinary worker retry condition. | Prevent through one domain transaction and constraints/tests. Add reconciliation that detects event-to-intent coverage gaps; surface an integrity incident and repair only from authoritative event/provenance evidence. Never infer missing targets from current account links. |
| Intent commits; token has not yet been materialized | Central revocation is complete. No RP delivery has been attempted. | Materialize for the recorded client/session/audience and eligibility profile. Persist the exact encrypted compact token and stable jti before any dispatch. A crash before that persistence may repeat materialization because no token was sent. |
| Token is persisted; worker stops before dispatch | No request was initiated if durable dispatch-start evidence is absent. | Resume with the already persisted token and same endpoint/configuration revision after eligibility and anti-SSRF checks. Do not mint a replacement token. |
| Dispatch-start evidence commits; worker stops around the HTTP call | The request may or may not have reached the RP. Treat as ambiguous unless durable evidence proves it was never initiated. | Do not claim acknowledgement. While the same endpoint remains approved and the immutable token remains acceptable, retry only the exact same token/jti under the separately approved bounded policy. Otherwise require audited reconciliation. |
| RP processes request, but response is lost or acknowledgement persistence fails | The RP may already have invalidated its session. Sender state remains unacknowledged/ambiguous; absence of a durable acknowledgement is not proof of failure. | Retry the same token/jti only within the approved validity and eligibility window. Receiver replay/idempotency must make repetition safe. Do not create a new jti to “fix” an uncertain result. |
| HTTP 200/204 is received and durable acknowledgement commits | Delivery is acknowledged under the owner-approved response contract. This does not change or roll back the already committed central revocation. | Preserve immutable audit evidence. Payload cleanup remains blocked until the owner resolves decision 11D's “until delivery completes” boundary. |
| Endpoint/client approval is withdrawn before dispatch | Future dispatch is no longer eligible, even if a worker previously claimed the row. | Revalidate configuration revision and approval at the last safe point; fence stale claims and suppress future attempts. Do not retarget queued work to a replacement URI. |
| Endpoint/client approval is withdrawn after an HTTP request has begun | An in-flight request cannot be recalled. Its outcome may be ambiguous. | Record the race and evidence. Do not send subsequent retries to the withdrawn endpoint; use audited operator reconciliation. |

### Candidate architecture shape — not selected or approved

The following is a candidate separation of responsibilities, not a physical design or implementation authorization:

1. **Revocation command boundary:** validate the command, establish its idempotency identity, compute the exact affected set from immutable provenance, and commit central state + RevocationEvent + authoritative audit + all required LogoutDelivery intents atomically. A failed commit has no externally reported success.
2. **OpenIddict protocol-artifact consistency:** first validate whether one explicit transaction can include the domain write set and all required OpenIddict token status changes through the shared scoped DbContext. If it can, commit them atomically and treat any unsuccessful token update as a transaction failure. Only if this cannot be made reliable should a durable reconciliation signal and separate event-scoped reconciler be introduced. That reconciler never reopens central state and remains separate from the BCL sender because protocol-store repair and RP HTTP delivery have different owners, failure modes and success criteria.
3. **BCL materialization and delivery worker:** claim an eligible delivery with lease/fencing; revalidate exact endpoint approval/configuration and anti-SSRF constraints; materialize and persist the immutable encrypted token before first send; persist dispatch evidence before initiating HTTP; send outside database transactions; then persist acknowledgement or a classified ambiguous/terminal/retry outcome. The worker never owns or delays central revocation.
4. **Audit and telemetry paths:** authoritative security/admin audit is committed with the domain operation where required and remains append-only. Operational telemetry/export is downstream and may fail independently after commit; its outage must not undo revocation. Delivery payload, audit evidence and telemetry have separate access, retention and deletion lifecycles.
5. **Reconciliation/operations view:** report at least four separate facts: domain revocation committed; OpenIddict artifact convergence pending/complete/failed; BCL intent pending/acknowledged/suppressed/ambiguous/terminal; and audit/telemetry health. Never present an aggregate “logout complete” status that hides one of these boundaries.

Potential implementation mechanisms include one explicit domain-plus-OpenIddict transaction (to be validated first), a transactional outbox/reconciliation marker only if atomic token revocation is not viable, a separate protocol-specific BCL delivery worker, PostgreSQL-backed leases/fencing, append-only attempt evidence and periodic integrity reconciliation. These are candidates only. In particular, this section does not choose whether the existing RevocationEvent, SecurityOutboxEvent or a new logical work item is the authoritative repair signal; it does not define state enums, tables, columns, indexes, isolation levels, locks, worker count, retry constants, timeouts, payload cleanup, or key custody.

### Required invariants and acceptance tests

- Domain commit is the sole authoritative revocation boundary; a rollback leaves no partial domain event/intent set and causes no subsequent OpenIddict/HTTP side effect.
- The committed event and intent set represent the same exact affected set and are idempotent under duplicate command submission and process restart.
- Every committed revocation that requires OpenIddict artifact revocation either includes the exact token-status changes in the same committed transaction or has durable, discoverable reconciliation work until all required targets are verified converged; partial progress survives restart and retry.
- OpenIddict repair is idempotent, scoped to the original event, and cannot reactivate domain grants, families, sessions or tokens.
- Every BCL first send has a previously committed immutable encrypted token and durable dispatch evidence; retries preserve byte-for-byte token and jti identity.
- No HTTP request occurs inside the authoritative domain transaction or an OpenIddict repair transaction.
- Acknowledgement, ambiguity, suppression, expiry and dead-letter remain distinct outcomes; no absence-of-error or dashboard assertion is treated as acknowledgement.
- Endpoint withdrawal fences future attempts, while already initiated requests remain explicitly ambiguous until evidence resolves them.
- Audit persistence failure blocks administrative approval/configuration/recovery writes as already proposed; downstream telemetry failure cannot reverse a committed revocation.
- Payload cleanup remains prohibited until decision 11D defines when “delivery completes”; audit retention remains governed separately by 11F.

Minimum fault-injection coverage must include: rollback before domain commit; crash immediately after commit; OpenIddict failure before any target, between targets and after all target operations but before progress persistence; restart during repair; missing/incomplete intent-set detection; crash before token persistence; crash after token persistence but before dispatch; crash after dispatch-start but before HTTP; RP processing with lost response; acknowledgement received but not persisted; endpoint withdrawal before claim, after claim and after dispatch; and independent audit-export/telemetry outage. Tests must assert the distinct persisted outcomes, not merely eventual HTTP status.

This section is architecture analysis only. It does not approve a physical schema, ORM mapping, migration, isolation/locking primitive, idempotency-token format, OpenIddict repair implementation, sender/worker implementation, retry/clock policy, retention cleanup, key provider, deployment or production operation. Owner decisions in 6.5 and the logical decisions 11C–11F remain controlling.


## 6.12 Issuer/OpenIddict token inventory and atomicity feasibility — 2026-12-20

This section records a source-level review of the exact PR #56 branch, the locked OpenIddict 7.10.1 package and its corresponding EF Core implementation. It qualifies section 6.11: the issuer and OpenIddict have separate logical ownership, but they do not currently use separate database contexts or separate databases.

### 6.12.1 Runtime wiring: one scoped DbContext

The issuer registers AuthGatewayDbContext with AddDbContext and configures PostgreSQL (or the Development-only in-memory provider). options.UseOpenIddict() is applied to that context. OpenIddict Core is configured with UseEntityFrameworkCore().UseDbContext<AuthGatewayDbContext>(). The project lock resolves OpenIddict.EntityFrameworkCore 7.10.1.

The pinned OpenIddict 7.10.1 source establishes the relevant mechanics:

- OpenIddictEntityFrameworkCoreBuilder.UseDbContext<TContext>() replaces the scoped IOpenIddictEntityFrameworkCoreContext with OpenIddictEntityFrameworkCoreContext<TContext>.
- That context adapter receives TContext and GetDbContextAsync() returns the injected context instance.
- OpenIddictEntityFrameworkCoreTokenStore.UpdateAsync() updates the token entity and calls context.SaveChangesAsync().
- AuthGatewayDbContext is scoped; within the same request scope, the domain endpoint and OpenIddict EF store therefore use the same scoped context instance.

Consequently, a relational transaction opened through db.Database.BeginTransactionAsync() can potentially encompass domain writes and OpenIddict manager store updates, because the manager's internal SaveChangesAsync() calls participate in the already-open transaction on that same context. This is a feasibility finding, not proof that the current handlers already do so. They do not open such a spanning transaction.

The current code first calls db.SaveChangesAsync() for domain revocation/event/audit/delivery rows. It then calls the token manager, whose store saves token status changes in later SaveChangesAsync() calls. With no outer transaction, those later saves are independent commits. A process failure or token update failure can therefore leave the domain revocation committed while some OpenIddict token entries remain usable at the OP.

### 6.12.2 Authorization storage is disabled; token storage is not

Program.cs explicitly calls options.DisableAuthorizationStorage() and its comment states that domain ClientGrant is the authorization record while OpenIddict token entries continue to back protocol-token revocation. There is no corresponding DisableTokenStorage() call in the reviewed configuration.

Implications:

- Do not design recovery around an OpenIddict authorization row or FindByAuthorizationIdAsync; authorization storage is deliberately disabled.
- The relevant OpenIddict artifacts are token entries. The default EF token model carries fields such as subject, application, token type, status, creation/expiry/redemption dates, reference ID and payload.
- Domain ClientGrant and RefreshTokenFamily do not store OpenIddict token-entry IDs. RefreshTokenRecord stores a keyed hash of the raw refresh token, not an OpenIddict token ID.
- OpSession stores only SessionIdHash; the raw OIDC sid is not recoverable from that hash. TokenPrincipal adds sid to access-token and ID-token destinations. The exact availability and representation of sid in each persisted token type, especially refresh-token entries, must be demonstrated by integration tests rather than assumed.

### 6.12.3 What the current manager APIs actually enumerate

In OpenIddict 7.10.1, the EF Core store implementation of FindBySubjectAsync(subject) filters on token.Subject only. It does not add a status or token-type filter. The manager's FindBySubjectAsync therefore yields token entries for that subject across statuses and types, subject to its entity-cache behavior.

The manager exposes token metadata accessors including GetIdAsync, GetApplicationIdAsync, GetTypeAsync, GetStatusAsync, GetCreationDateAsync, GetExpirationDateAsync and GetPayloadAsync. A recovery inventory should use these exact fields to build and verify a target set; it must not equate “returned by FindBySubject” with “currently active and in scope.”

GetPayloadAsync returns the stored payload string. The current issuer's session filter uses payload.Contains(sessionId, StringComparison.Ordinal). This is not an exact claim comparison. A future implementation must parse the actual OpenIddict payload representation and compare the sid claim value exactly, or use a separately persisted, integrity-protected token-to-session association. It must not infer session membership from substring matching. Missing payload or missing sid must be classified explicitly per token type; silently skipping such entries cannot establish complete revocation.

### 6.12.4 Existing revocation paths and source-level gaps

| Path | Domain write currently committed first | OpenIddict enumeration/revocation | Gap requiring resolution |
|---|---|---|---|
| RP-initiated app-only logout | Current grant's active refresh families for the current OP session; RevocationEvent, audit and one delivery row | Find subject; filter application ID; filter session by payload.Contains(raw sid); call TryRevokeAsync | No spanning transaction; substring sid match; all statuses/types are attempted; TryRevokeAsync result is ignored. |
| Sign-out-everywhere | Terminate all account sessions; revoke active families for account grants; RevocationEvent, audit and delivery rows | Find all tokens by subject, with no application or session filter | No spanning transaction; all token statuses/types are attempted; result ignored. Delivery rows still use the initiating session as already recorded in 6.8–6.10. |
| Administrator client block | Block client; revoke all non-revoked grants and active families; RevocationEvent and audit | Find tokens by OpenIddict application ID | No spanning transaction; TryRevokeAsync result is ignored. |
| Refresh-token replay | Revoke the one matched domain RefreshTokenFamily and audit | Find all token entries for subject + application; sessionId is null, so no OP-session filter | The protocol-token scope is broader than the domain family scope: other OP sessions for the same account/client can have their token entries revoked. Confirm whether this is intentional policy or an over-revocation defect before treating it as canonical. |

The source currently ignores the Boolean returned by IOpenIddictTokenManager.TryRevokeAsync. In OpenIddict 7.10.1 this method returns false on a concurrency failure and also catches non-fatal update exceptions and returns false; it does not guarantee that every attempted update succeeded merely because no exception escaped to the caller. The current helper and client-block loop do not inspect that result. Therefore they can continue to a success response after a token entry failed to transition to revoked. This is a concrete convergence/evidence gap.

FindBySubjectAsync uses OpenIddict's entity cache unless DisableEntityCaching() is configured. A lifetime correction is important here: OpenIddict 7.10.1 registers IOpenIddictTokenCache<T> as scoped (TryAddScoped), not as a process-wide singleton. Each request/service scope receives its own cache instance. Within that scope, the token cache can retain a subject-to-token-list result and token entities; updates invalidate the relevant cache entries only in the scope performing the update. A concurrent mutation from another request or replica cannot invalidate an already-running scope's cache. Consequently, a long-lived scope can continue to enumerate an older subject list or observe an older token entity after a remote insert/revocation, while a new request scope gets a fresh cache and queries PostgreSQL. This is a request-local concurrency window, not persistent cross-request/process-wide staleness. A security-critical complete token inventory must still account for same-scope stale enumeration during concurrent issuance/revocation. Candidate mitigations are to disable entity caching for the relevant OpenIddict core configuration or use a transactionally consistent direct store query that bypasses the subject-list cache; neither is selected here.

### 6.12.5 Preferred transaction candidate and fallback

**Candidate A — one explicit domain + OpenIddict transaction (evaluate first).**

1. Establish the exact affected domain set and exact OpenIddict token-entry set from authoritative provenance and protocol metadata.
2. Begin one explicit relational transaction on the scoped AuthGatewayDbContext.
3. Apply domain session/grant/family revocation, append the immutable RevocationEvent and audit event, and create the complete required LogoutDelivery intents.
4. Revoke every in-scope OpenIddict token entry using the same scoped context. Check every TryRevokeAsync result. A false result is not success: roll back the whole transaction or re-read/retry the whole command under an approved idempotency/concurrency policy. Do not continue after a partial token update.
5. Commit only when both the domain write set and the exact required OpenIddict token set are verified in the transaction. No HTTP request or RP delivery occurs inside this transaction; BCL remains a separate asynchronous worker after commit.

This candidate avoids a second durable repair queue for OpenIddict if, and only if, complete token enumeration, cache bypass, transaction participation, concurrency behavior, acceptable transaction duration and all token-type/session matching can be proven. Per-token TryRevokeAsync performs its own SaveChangesAsync, but those saves can participate in the ambient explicit transaction on the shared context. Its Boolean result must be checked because OpenIddict deliberately converts several update failures into false.

**Candidate B — durable OpenIddict reconciliation (fallback).**

If Candidate A cannot guarantee a complete and acceptably bounded token set in one transaction, the domain transaction must atomically commit a durable reconciliation signal containing enough immutable scope/provenance to rediscover the exact required token targets. A separate reconciler then processes the original event idempotently, records per-target outcomes and remains pending/partial until verified complete. It must not use a stale subject cache, infer current session membership from mutable account links, or broaden a family/session revocation to an account/client-wide revocation. This fallback is not implemented or selected.

### 6.12.6 Required verification tests before selecting either candidate

Use real PostgreSQL and the pinned OpenIddict 7.10.1 package:

- Assert through the actual DI scope that the injected issuer AuthGatewayDbContext and OpenIddict EF adapter resolve to the same context instance.
- Begin an explicit transaction, mutate a domain record, invoke TryRevokeAsync, roll back, and prove both domain and OpenIddict token status changes rolled back. Repeat with commit and prove both persisted.
- Inject a failure/false result on the first, middle and final token update. Prove the caller cannot report success or commit a partial set.
- Exercise concurrency-token conflict and process termination before commit, after token updates and immediately after commit.
- Keep one DI scope alive on replica B, warm its subject enumeration and token-entity cache, then insert/revoke tokens on replica A. Characterize the same-scope cached view, and prove a new scope (and the entity-caching-disabled path) sees the committed PostgreSQL state.
- Inventory each token type issued by the configured authorization-code/refresh flow. For each type, assert persisted subject, application, status, payload availability, expiry, and exact sid extraction behavior. Include missing/null payload and expired/redeemed/revoked entries.
- Verify app-only logout affects only the intended application + OP session, sign-out-everywhere covers every intended session/client, and client block covers only the blocked application.
- Verify refresh-token replay's intended scope explicitly: the current code revokes the matched domain family but enumerates all tokens for that account/client without session filter. Test at least two OP sessions to expose cross-session effects.
- Verify the documented five-minute offline JWT residual validity remains distinct from OpenIddict token-entry status; revoking a stored JWT entry does not by itself make an offline-validating resource server reject the JWT immediately.

No tests were run as part of this source review. These are acceptance requirements for a separately authorized implementation/validation slice.

### 6.12.7 Decision status

The first engineering experiment should validate Candidate A on PostgreSQL with the real scoped context, token cache behavior and failure injection. Only if that experiment cannot establish atomic, complete and bounded token revocation should Candidate B's durable reconciler be selected. The refresh-replay scope discrepancy also needs an explicit policy resolution.



### 6.12.8 Source references

The OpenIddict implementation details above were checked against the exact 7.10.1 source tag, not inferred from current main:

- [OpenIddictEntityFrameworkCoreBuilder.cs — UseDbContext](https://github.com/openiddict/openiddict-core/blob/7.10.1/src/OpenIddict.EntityFrameworkCore/OpenIddictEntityFrameworkCoreBuilder.cs)
- [OpenIddictEntityFrameworkCoreContext.cs — scoped context adapter](https://github.com/openiddict/openiddict-core/blob/7.10.1/src/OpenIddict.EntityFrameworkCore/OpenIddictEntityFrameworkCoreContext.cs)
- [OpenIddictEntityFrameworkCoreTokenStore.cs — subject enumeration and SaveChangesAsync](https://github.com/openiddict/openiddict-core/blob/7.10.1/src/OpenIddict.EntityFrameworkCore/Stores/OpenIddictEntityFrameworkCoreTokenStore.cs)
- [OpenIddictTokenManager.cs — FindBySubjectAsync and TryRevokeAsync result semantics](https://github.com/openiddict/openiddict-core/blob/7.10.1/src/OpenIddict.Core/Managers/OpenIddictTokenManager.cs)
- [OpenIddictTokenCache.cs — scoped subject-list and token-entity cache](https://github.com/openiddict/openiddict-core/blob/7.10.1/src/OpenIddict.Core/Caches/OpenIddictTokenCache.cs)
- [OpenIddictCoreExtensions.cs — scoped token-cache registration](https://github.com/openiddict/openiddict-core/blob/7.10.1/src/OpenIddict.Core/OpenIddictCoreExtensions.cs)

Auth-Gateway source reviewed on this branch: src/AuthGateway.Issuer/Program.cs, src/AuthGateway.Issuer/IssuerEndpoints.cs, src/AuthGateway.Issuer/AdminEndpoints.cs, src/AuthGateway.Domain/Entities.cs, src/AuthGateway.Infrastructure/AuthGatewayDbContext.cs, src/AuthGateway.Issuer/AuthGateway.Issuer.csproj and src/AuthGateway.Issuer/packages.lock.json.

This is source-derived architecture analysis only. It does not authorize product code, schema/ORM changes, migrations, cache configuration changes, transaction/locking/isolation choices, a reconciler, sender/worker, retry/retention values, key-provider selection, deployment or production operation. Logical decisions 11C–11F and owner decisions in 6.5 remain controlling.


### 6.12.13 — Default token-payload persistence and OP-session revocation scope

The prior 6.12 analysis assumed that `GetPayloadAsync` could inspect the persisted token payload to find the raw `sid`. That assumption is not valid for the Issuer's current default OpenIddict configuration.

Pinned OpenIddict 7.10.1 source behavior:
- Access-token generation sets `PersistTokenPayload` from `UseReferenceAccessTokens`; the default is false and the Issuer does not enable reference access tokens.
- Identity-token generation sets `PersistTokenPayload=false`.
- Refresh-token generation sets `PersistTokenPayload` from `UseReferenceRefreshTokens`; the default is false and the Issuer does not enable reference refresh tokens.
- The OpenIddict token entry is still persisted (token storage is enabled), but `GetPayloadAsync` returns null for these ordinary access, identity and refresh token entries.
- The returned access and ID JWTs do contain the `sid` claim because `TokenPrincipal` assigns it to those token destinations. The opaque refresh token does not expose the raw `sid` in its returned representation.

Consequences for current Issuer code:
1. `RevokeOpenIddictTokensAsync(..., sessionId: <sid>)` queries by subject and application, then uses `GetPayloadAsync` + `payload.Contains(sid)`. For ordinary access/identity/refresh token entries, payload is null, so the session-specific filter skips them. The persisted token metadata does not currently provide an alternative durable OP-session association.
2. The domain `RefreshTokenFamily` is associated with an `OpSession`, so domain refresh-family revocation remains session-scoped. That is not equivalent to having an OpenIddict token-entry-to-session association.
3. The refresh-replay path passes no session ID to OpenIddict token revocation. It therefore revokes token entries by subject + client across all OP sessions for that account/client.
4. A real two-browser PostgreSQL test in Draft PR #59 passed exact-head workflow #522 on `950a3e7871d9f8265c750808c0bb957193084f9b`. It confirms the second session's domain refresh family remains Active while replay of the first session's consumed refresh token causes the second session's refresh request to fail and its access token to be rejected by `/connect/userinfo` (HTTP Unauthorized). The test also confirms success at UserInfo before replay. This is behavior evidence, not an approved policy.

This finding is tracked separately in [issue #61](https://github.com/marcosbrandi/Auth-Gateway/issues/61). The fresh-database migration failure that required the test harness to use `EnsureCreated` is tracked in [issue #60](https://github.com/marcosbrandi/Auth-Gateway/issues/60).

Candidate design directions, none selected:
- Persist a protected, durable association between each OpenIddict token-entry ID and the exact OP session/client at issuance, with a transactionally defined write boundary.
- Consider reference access/refresh tokens only if the owner explicitly accepts their token-format, storage, confidentiality, rotation and operational consequences.
- Decide separately whether resource-server validation must enforce token-entry revocation for already issued JWTs. Enabling token-entry validation alone does not solve the missing session association and can still produce cross-session over-revocation if the wrong token set is revoked.
- Keep refresh-family revocation distinct from OP-session termination; never broaden a session-scoped action to all subject/client tokens when the affected set cannot be proven.

Required tests:
- Real PostgreSQL OIDC flow for two independent sessions sharing one account/client.
- Decode returned access/ID JWTs and prove the exact `sid` claim; inspect token-entry type, application, status and nullable persisted payload for access, ID, refresh and authorization-code entries.
- Prove the current session-specific payload filter cannot match default access/ID/refresh entries when payload is null.
- Prove refresh replay's domain family scope and actual OpenIddict/UserInfo effects across the second session.
- App-only logout coverage now passes in Draft PR #59 exact-head CI #527 on `6f869ac3dd7293e5d8fafc6619ce3931b716688e`. Across two sessions for one account/client, app-only logout leaves both OP sessions Active, revokes only the target domain refresh family, and leaves the default access/identity/refresh OpenIddict token entries Valid because their persisted payload is null. The target refresh request is rejected by its revoked domain family, the other session's refresh succeeds, and both access tokens remain accepted by UserInfo. This confirms the current session-specific OpenIddict payload filter under-revokes the target access token. The test is behavior evidence, not an approved policy.
- Repeat with any proposed association/reference-token/validation design only after explicit owner approval.

Source references:
- [OpenIddictServerHandlers.cs — token-type payload-persistence decisions, 7.10.1](https://github.com/openiddict/openiddict-core/blob/7.10.1/src/OpenIddict.Server/OpenIddictServerHandlers.cs)
- [OpenIddictServerHandlers.Protection.cs — token payload persistence, 7.10.1](https://github.com/openiddict/openiddict-core/blob/7.10.1/src/OpenIddict.Server/OpenIddictServerHandlers.Protection.cs)
- [OpenIddictServerOptions.cs — reference-token options, 7.10.1](https://github.com/openiddict/openiddict-core/blob/7.10.1/src/OpenIddict.Server/OpenIddictServerOptions.cs)
- [Issuer TokenPrincipal and revocation helper](https://github.com/marcosbrandi/Auth-Gateway/blob/master/src/AuthGateway.Issuer/IssuerEndpoints.cs)

No runtime code, reference-token option, token validation option, schema, migration, association table, key-management choice, or production behavior is authorized by this documentation update.

### 6.12.14 — Token-entry association through OpenIddict token IDs (implemented; ADR-009)

> Reconciliation note (2027-01-02): this candidate was accepted by the owner on 2026-12-20 and its implementation was integrated and validated on 2026-12-27; it is now recorded as ADR-009 (renumbered from ADR-006 by DEC-150). The candidate analysis below is retained as dated design evidence, not as an open proposal.

A stronger candidate than persisting or searching raw token payloads is to associate each OpenIddict token-entry ID with the exact OP session and client at issuance time.

Pinned OpenIddict 7.10.1 source exposes a concrete hook:
- OpenIddictServerHandlers.Protection.CreateTokenEntry creates the token entry through IOpenIddictTokenManager.CreateAsync, retrieves its ID through GetIdAsync, and calls context.Principal.SetTokenId(identifier).
- The built-in AttachTokenSubject handler runs after CreateTokenEntry.
- The generated token principal therefore carries the token-entry identifier before the final token payload is generated. OpenIddict later restores/reads this identifier with GetTokenId() and uses FindByIdAsync for token validation/redeem operations.
- The same nested GenerateTokenContext flow is used for access tokens, authorization codes, refresh tokens, identity tokens and other generated token types, with type-specific payload-persistence settings.

Candidate association record (logical only; not an approved schema):
- OpenIddict token-entry ID (unique key).
- Internal OpSession.Id (not raw sid).
- Internal OIDC client ID and, where needed, ClientGrant ID.
- Token type, creation time and expiration time.
- No raw token, compact JWT, refresh token, raw sid, or client secret.

Candidate handler:
1. Register a scoped GenerateTokenContext handler after the built-in CreateTokenEntry handler and before later token serialization handlers.
2. Read context.Principal.GetTokenId(), context.Principal.GetClaim("sid"), context.ClientId, context.TokenType, and expiry metadata.
3. Resolve the exact existing OpSession by the current keyed hash of sid; validate that the session, account, client and grant relationship is still eligible.
4. Persist the association using the same scoped AuthGatewayDbContext used by OpenIddict EF token storage.
5. Fail closed if the token ID, sid, session, client or relationship is missing/ambiguous. Do not create a broad subject/client association as fallback.

Atomicity constraint:
- The built-in token-entry creation handler calls the token manager, which can save immediately. A custom association write after that handler is not atomic by itself.
- The candidate therefore requires an explicit outer PostgreSQL transaction opened before nested token generation, covering the OpenIddict token-entry write, association row, and any required domain writes. The transaction must commit only after all token generation/association handlers succeed; any association failure rolls back the token entry and prevents the response from being issued.
- PR #59's exact-head transaction probe establishes that domain and OpenIddict EF writes can participate in one outer transaction on the shared scoped DbContext. It does not yet prove the full OpenIddict sign-in pipeline can be wrapped this way; that is a required experiment.
- No network call, BCL delivery or downstream consumer acknowledgement belongs inside this transaction.

Expected revocation use:
- App-only logout selects token-entry IDs by exact OpSession + client and calls the token manager by ID. It also revokes the corresponding domain refresh family.
- Refresh-token replay selects only the token-entry IDs associated with the affected family/session; it must not revoke other sessions for the same subject/client.
- Sign-out-everywhere expands only across the exact committed set of account sessions/clients established by the approved revocation command.
- If association is absent or inconsistent, fail closed for the scoped token operation and emit a durable security finding; never silently broaden scope.

Trade-offs and unresolved questions:
- This avoids storing token payloads or changing access/refresh token formats, but adds a durable association table, issuance handler, cleanup lifecycle and an explicit transaction around token generation.
- The transaction hook must be proven for authorization-code issuance, code exchange, refresh rotation and any other sign-in path. The sid claim must be present in the server-side principal for every token type requiring association, including refresh tokens.
- A response may fail after the database transaction commits, leaving an association for a token the client never received. This is safe orphan metadata but requires bounded cleanup and audit semantics.
- Association cleanup must not precede token-entry expiry/revocation requirements or any retained security evidence. Exact retention and cleanup timing remain owner decisions.
- Token-entry revocation only invalidates access JWTs at protected resources if their validation path enforces token-entry status. The two-session test shows UserInfo rejects a token after the broad replay revocation, but the exact validation mechanism and behavior across every resource-server integration still require source/test confirmation.

This was the preferred candidate for a feasibility spike; it has since been accepted and implemented (ADR-009). Reference-token mode remains an alternative with different wire-format, storage, privacy and resource-server costs. Token-entry validation is complementary, not a substitute for exact session association.

Required next experiment:
- Add a test-only handler at the proposed order and capture token ID, sid, client ID, type and expiry for real authorization-code, access, ID and refresh token generation.
- Prove the same scoped DbContext and outer transaction cover OpenIddict token-entry creation plus association writes.
- Inject association-write failure and prove neither token entry nor successful token response is committed.
- Prove exact session-scoped revocation for two sessions sharing one account/client.
- Do not implement a production association entity/table, migration, handler, transaction wrapper or token validation change until the owner approves the design and its operational lifecycle.

Source references:
- [OpenIddictServerHandlers.Protection.cs — CreateTokenEntry and AttachTokenSubject, 7.10.1](https://github.com/openiddict/openiddict-core/blob/7.10.1/src/OpenIddict.Server/OpenIddictServerHandlers.Protection.cs)
- [OpenIddictServerHandlers.cs — per-token GenerateTokenContext setup, 7.10.1](https://github.com/openiddict/openiddict-core/blob/7.10.1/src/OpenIddict.Server/OpenIddictServerHandlers.cs)
