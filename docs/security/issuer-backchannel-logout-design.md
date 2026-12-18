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


## 10. Protocol and authorization-pipeline reconciliation — 2026-12-18

### 10.1 Back-Channel Logout protocol constraints

The design must follow the final OpenID Connect Back-Channel Logout 1.0 specification, not assume a private extension:

- The OP advertises `backchannel_logout_supported=true`; when it supports session-specific logout it also advertises `backchannel_logout_session_supported=true`. The `sid` claim must also be present in ID Tokens when session support is advertised.
- A client registers an absolute `backchannel_logout_uri` without a fragment. The metadata `backchannel_logout_session_required` defaults to false; when true, the client requires `sid` in each Logout Token.
- The OP must remember which RPs are logged in. A durable session/client association is therefore the intended server-side tracking mechanism, rather than a best-effort browser cookie.
- Logout Token required claims include `iss`, `aud`, `iat`, `jti`, and the back-channel logout `events` member. It must contain `sub`, `sid`, or both, and must not contain `nonce`. The token must be signed; `typ=logout+jwt` is recommended.
- If `sid` is absent, the protocol intent is to log out all RP sessions for the `iss`+`sub` pair. This design's one-session fan-out therefore always includes the original session `sid` (and may also include `sub`). `backchannel_logout_session_required=true` means the RP requires `sid`; `false` does not prohibit the OP from sending `sid` and does not imply subject-wide delivery. The initial Auth-Gateway sender must not emit subject-only Logout Tokens. Never silently send a subject-wide token where the product intended one-session logout.
- The specification encourages short token expiration, preferably no more than two minutes in the future. The durable retry horizon must therefore be bounded by the persisted token's validity; it must not assume a long retry window while retaining the same token. Stop automatic delivery when the token expires. Any operator-authorized replay after expiry must create a new delivery generation and a new `jti`, with duplicate logout behavior proven idempotent at the RP.
- A successful RP response is HTTP 200 or 204. Retransmission is appropriate only when the OP suspects a recoverable failure and should be delayed to avoid overwhelming the RP.

Official protocol reference: https://openid.net/specs/openid-connect-backchannel-1_0-final.html (sections 2.1–2.8 and 4).

### 10.2 Authorization-code and ID-token issuance boundary

Current issuer source review confirms that `AuthorizeAsync` validates active client, central session, provider acceptance, account state, client access, consent and grant, then returns `Results.SignIn(principal, OpenIddictServerAspNetCoreDefaults.AuthenticationScheme)`. The OpenIddict server pipeline subsequently processes the sign-in principal and creates the authorization response/code. Thus, writing an association immediately before `Results.SignIn` is not proof that a client received an ID Token and can leave false-positive logged-in-RP records if downstream processing fails.

The association's business meaning is "this RP has successfully established an OIDC session for this OP sid". The preferred implementation boundary is therefore the successful token response that issues the ID Token (for this code flow), not merely the initial authorize controller's acceptance. Investigate a token-endpoint-scoped OpenIddict `ProcessSignInContext` handler and its exact handler ordering in the pinned OpenIddict 7.10.1 source/package. Persist only after the token/ID-token issuance path has succeeded as far as the framework permits, and document the remaining crash window between database commit and HTTP response delivery. If the framework event ordering cannot provide a safe point, use a durable pending association state and promote it at a verified post-issuance stage. Do not implement by guessing handler order or relying on current upstream dev source.

This remains an implementation investigation, not a confirmed hook choice. Tests must prove no association is recorded for rejected authorization, failed code exchange, failed token issuance, or an ID Token response that does not complete; and that successful issuance is recorded exactly once under retries/concurrency.

### 10.3 Required discovery and registration work

The product implementation must verify and test the issuer's discovery metadata and client-registration model for both OP support flags and the RP's `backchannel_logout_uri` / `backchannel_logout_session_required`. A session-specific implementation should fail closed for clients that require `sid` but cannot be served session-scoped delivery. Do not advertise support until the sender, durable tracking, token claims and delivery semantics are implemented end-to-end.

### 10.4 Updated retry and replay state model

A delivery should distinguish at least: pending token creation, ready (persisted token), in-flight, delivered, retry scheduled, expired/terminal, and dead-letter. Automatic retries reuse the same encrypted token and `jti` only while it remains valid. An expired delivery is not automatically resent. A governed operator replay creates a new generation linked to the original logical logout event, with a fresh `jti`; RP-side session termination must remain idempotent across distinct `jti` values. This replay policy and audit trail require owner approval.


## 11. Pinned OpenIddict 7.10.1 pipeline inspection — 2026-12-18

The previous investigation question was checked against the exact OpenIddict source tag used by the issuer, not the upstream development branch:

- Package reference in `src/AuthGateway.Issuer/AuthGateway.Issuer.csproj`: `OpenIddict.AspNetCore 7.10.1`.
- Source tag `7.10.1` resolves to commit `101aeb482264eed64c1b4b34bf8be11a50ff826b` in `openiddict/openiddict-core`.
- In the token endpoint pipeline, `HandleTokenRequest` dispatches the token request handler. When it returns a principal, OpenIddict creates and dispatches a `ProcessSignInContext` for that same transaction. Rejected/handled/skipped outcomes short-circuit before normal token response completion.
- The pinned `ProcessSignInContext` exposes `EndpointType`, `Request`, `Response`, `ClientId` (inherited context), `IdentityToken` and `IdentityTokenPrincipal`.
- The built-in sign-in handler sequence evaluates generated token types, prepares token principals, generates the tokens, then runs `BeautifyGeneratedTokens` and attaches additional sign-in parameters. `GenerateIdentityToken` sets `context.IdentityToken` only after the token-generation dispatcher returns successfully; a handled/skipped/rejected generation outcome exits early.
- Therefore, a custom `ProcessSignInContext` handler constrained to `EndpointType == Token` and ordered immediately after the built-in `GenerateIdentityToken` handler is a technically viable candidate to observe a successfully generated ID Token and its principal. It is materially later and safer than persisting just before the authorization endpoint's `Results.SignIn`.
- This is not proof that the RP received or persisted the token. The candidate handler still runs before the HTTP response is transmitted; a crash or connection failure after the database commit can leave an association for a token the RP never received. The design must explicitly accept this protocol limitation, make delivery harmless/idempotent, and test the failure window. Do not describe this as confirmed RP session establishment.

Discovery inspection also found that the pinned OpenIddict 7.10.1 `HandleConfigurationRequestContext` exposes a generic `Metadata` dictionary for additional discovery members, but its built-in discovery handler does not itself define Back-Channel Logout support flags. If the issuer later implements this protocol, those flags must be added deliberately through the configuration event and tested from the actual discovery document. No support flag should be advertised before the complete sender contract is implemented.

The handler candidate is not implemented or registered. The remaining code-level checks before choosing it are: inspect the issuer's exact client-registration persistence/API for the two RP metadata values; verify the ID Token principal carries the correct OP `sid` with the ID Token destination; and add integration tests proving one association for successful token-endpoint ID Token issuance, none for rejected/failed issuance, and deterministic behavior under retries/concurrency and the response-delivery crash window.


### 11.1 Existing issuer client-registration state

A follow-up source check of the current issuer client model and admin flow found a partial implementation that must be preserved rather than described as wholly absent:

- Domain entity `OidcClient` already has nullable `BackchannelLogoutUri`.
- The admin client-request form accepts `backchannelLogoutUri`, validates it with the endpoint URI policy, and persists it to the domain client row.
- However, `SyncApplicationAsync` builds the OpenIddict `OpenIddictApplicationDescriptor` from client ID, display name, type, permissions, requirements, redirect URIs and post-logout redirect URIs; it does not copy the back-channel URI into OpenIddict application properties/metadata.
- No `BackchannelLogoutSessionRequired` domain field or admin input was found. Therefore the current product has a stored domain URI value but not a complete OIDC RP registration contract, and the value is not yet connected to an issuer delivery worker.
- `TokenPrincipal` explicitly assigns the OP `sid` claim with both Access Token and Identity Token destinations. This is source evidence for the intended ID Token claim placement, but an integration test must still decode the actual code-flow ID Token and assert the exact `sid` value.

Implementation must decide whether the domain client record remains the source of truth and how its two metadata values are represented in OpenIddict's application properties. Add admin validation and tests for absolute HTTPS endpoint URI, no fragment, session-required default false, and the invariant that session-required clients cannot be issued subject-only logout tokens. The existing URI field alone must not be interpreted as enabled Back-Channel Logout support.


### 11.2 Existing ID Token test coverage

The current `TokenFlowTests.FullFlow_CodeTokensUserInfoAndSingleGrant` decodes the code-flow ID Token and asserts that a `sid` claim exists. It does not assert that this value is the same opaque `sid` associated with the active `OpSession`. The current session row stores `SessionIdHash`, so the strongest direct assertion is to compare `CentralSession.Hash(idTokenSid)` with the active session's `SessionIdHash` (or an equivalent test-only assertion that does not expose raw session identifiers). Add this before treating ID Token/session correlation as proven. The test should also cover a second code redemption for the same central session and assert that the same `sid` is emitted.


### 11.3 Exact OpenIddict application metadata persistence path

The exact OpenIddict 7.10.1 source confirms a supported persistence mechanism for the missing RP metadata:

- `OpenIddictApplicationDescriptor.Properties` is a `Dictionary<string, JsonElement>` for additional application properties.
- `OpenIddictApplicationManager.CreateAsync/UpdateAsync` persist descriptor properties through `Store.SetPropertiesAsync`; `PopulateAsync` restores them through `Store.GetPropertiesAsync`. The EF Core application model stores these additional properties as a JSON object.
- OpenIddict does not define Back-Channel Logout property constants in this pinned version. The issuer must deliberately own stable keys and JSON value types for `backchannel_logout_uri` and `backchannel_logout_session_required`, keep the domain `OidcClient` as the authoritative source, and populate both values in every `SyncApplicationAsync` create/update path. Do not silently drop the metadata when client secrets or other registration fields are synchronized.
- The issuer's sender/eligibility logic should read from the same authoritative domain model or typed wrapper, not depend on loosely typed JSON reads spread across the codebase. The OpenIddict properties should mirror the protocol registration so discovery/management integrations remain consistent.
- The discovery event's custom `Metadata` dictionary is a separate mechanism: it adds OP capability flags (`backchannel_logout_supported` and, only when applicable, `backchannel_logout_session_supported`) to the OP discovery document. It does not publish individual RP registration values.

Suggested implementation sequence, still requiring design approval: add the nullable session-required field with protocol default false; validate URI as absolute HTTPS with no fragment/user-info and an explicit host/destination policy; define typed constants/serialization for application properties; update descriptor synchronization and round-trip tests; then implement the sender and association pipeline. Only after the sender and RP metadata semantics are operational should discovery advertise support. Add tests that create/update/populate an application and prove both metadata values survive every synchronization path, including secret-preserving updates.


### 11.4 Existing outbound SSRF controls applicable to logout delivery

A further source check found that the admin Back-Channel Logout URI is already passed through `ProviderUriPolicy.ValidateEndpointUri` at registration. This is stronger than a generic HTTPS-only URI check:

- HTTPS is required in production; HTTP is allowed only for loopback in Development.
- User-info and fragments are rejected. Literal private, loopback, link-local and metadata destinations are rejected outside the Development loopback exception.
- The existing `ProviderUriPolicy.CreateHandler` disables automatic redirects and environment proxies, resolves DNS at connection time, rejects any answer containing a non-public address, and connects directly to a validated IP address to close the DNS-rebinding check/connect gap.
- The existing named OIDC provider HttpClient is configured with this handler. The future logout sender must use an equivalently configured dedicated client (or a deliberately shared named client) and revalidate the stored URI immediately before delivery. It must not use a default HttpClient that follows redirects or routes through an untrusted proxy.
- Registration-time validation is not sufficient by itself: DNS records can change, and persisted data may predate current policy. Revalidate on every attempt and preserve the connect-time DNS check. Redirect responses must be treated as delivery failure; never follow a redirect to a second destination.

This reuses a verified issuer control rather than inventing a second SSRF policy. Still required: tests for public DNS, mixed public/private DNS answers, DNS rebinding, IPv4/IPv6 special ranges, redirect rejection, development loopback behavior, bounded response/body handling, timeout and cancellation. No logout sender currently exists, so these are future sender acceptance tests, not claims of delivered logout safety.


### 11.5 Existing SSRF policy test coverage boundary

The current `ProviderUriPolicy_RejectsMetadataAndPrivateEndpoints` test covers URI rejection for literal metadata/private/loopback addresses, production HTTP rejection, IPv4-mapped metadata, selected IPv6 special ranges, public-address classification, issuer query rejection and endpoint fragment rejection. It does not execute the actual `SocketsHttpHandler.ConnectCallback`, simulate DNS answers, prove mixed-answer rejection, exercise DNS rebinding at connection time, or assert proxy/redirect behavior of the configured handler. The production code implements these checks, but the test suite does not yet provide runtime evidence for them.

Before reusing this policy for security-critical logout delivery, add an injectable resolver/connect abstraction or focused handler tests so DNS and socket behavior can be tested deterministically without external network access. Include mixed public/private answers, resolver changes between validation and connect, IPv4/IPv6 special ranges, proxy bypass, and redirect responses. Do not count URI-only tests as proof of the connect-time SSRF boundary.


## 12. Client eligibility and opt-in policy proposal — 2026-12-18

**Status:** Recommended policy for owner decision; not approved and not implemented.

### 12.1 Default-deny eligibility

Back-Channel Logout must be opt-in per client. A configured `backchannel_logout_uri` is necessary but is not, by itself, sufficient evidence that the client is ready to receive logout notifications.

A client is eligible only when all of the following are true:

1. The client registration is active and not blocked, revoked, pending approval or otherwise disabled.
2. An administrator has explicitly approved Back-Channel Logout for that client and the exact endpoint. A requester-supplied URI or a successful URI syntax/SSRF validation alone does not enable delivery.
3. The endpoint is an absolute HTTPS URI, has no user-info or fragment, passes the current endpoint policy at registration and passes DNS/connect-time destination validation on every delivery attempt. Redirects are never followed.
4. The RP has a server-side HTTPS endpoint (not a browser-only callback) that implements the OIDC Back-Channel Logout validation contract and has an operational test proving it can validate the issuer, audience, signature, event, time, `jti`, and session correlation.
5. The RP can process a session-scoped notification idempotently, including duplicate delivery with the same `jti` and a governed replay with a new `jti`.
6. The client has actually received an ID Token containing the same OP `sid` that the issuer will later use for logout correlation; durable session/client association is established at the reviewed token-issuance boundary.

Eligibility is re-evaluated at enqueue and immediately before dispatch. A client becoming blocked, disabled, unapproved, or unsafe must stop future delivery. Central revocation still commits even when the client is ineligible or unavailable.

### 12.2 Initial supported client scope

Recommended initial scope:

- **Confidential BFF clients:** eligible after explicit administrator opt-in and successful receiver-contract verification. This is the primary intended integration because the BFF has a server-side endpoint and its current receiver requires `sid`.
- **Credentialed SPA/public clients:** ineligible in the initial release. A browser-only application cannot receive a server-to-server POST. Reconsider only if the registration represents a separately verified server-side RP endpoint, not merely a browser origin.
- **Service clients:** ineligible in the initial release because service-to-service credentials do not, by themselves, establish an interactive OP browser session/ID Token relationship. Reconsider only with a distinct documented session model and tests.
- **Unknown, legacy, pending, blocked or partially configured clients:** ineligible by default.

This is a conservative product support boundary, not a claim that the OIDC specification forbids other RP architectures.

### 12.3 Session semantics and metadata

- The initial sender always creates a session-scoped Logout Token with the original opaque `sid`; it must never omit `sid` and fall back to `sub`-only behavior.
- Include `sub` as well when the validated session association provides it and the implementation contract requires it; the receiver must still scope the notification by `sid`.
- For the current AuthGateway.Bff receiver, register `backchannel_logout_session_required=true`, because that package requires `sid` and rejects tokens without it.
- For a future RP whose receiver supports session-scoped tokens but does not require `sid`, the protocol default `false` may be retained; the OP still sends `sid`. This requires explicit receiver-contract evidence.
- Do not support subject-wide logout in the initial sender. A future subject-wide mode would need a separate owner-approved product contract, explicit fan-out semantics, stronger impact warnings, and dedicated tests.
- The absence of a `backchannel_logout_uri`, explicit approval, compatible receiver, or reliable session association means no delivery. Do not infer eligibility from `ClientGrant`, `RefreshTokenFamily`, client type alone, or the mere presence of an endpoint URI.

### 12.4 Registration and administration implications

The existing `OidcClient.BackchannelLogoutUri` is requester-supplied and validated, but the source review did not find a separate enablement/approval state or `BackchannelLogoutSessionRequired` field. Preserve the current URI behavior, but do not interpret it as opt-in approval.

The implementation design must decide, with owner approval, how to represent:
- explicit Back-Channel Logout enablement/administrator approval;
- the approved endpoint and its change/re-approval lifecycle;
- the RP's `backchannel_logout_session_required` metadata (protocol default false);
- receiver capability/verification evidence and its freshness/revocation rules.

Changing the endpoint, changing session-required semantics, rotating the client registration, or changing receiver capability should invalidate prior verification and require re-approval/retest before delivery resumes. The exact fields, tables, migrations and UI are deliberately not selected here.

### 12.5 Acceptance tests for the eligibility gate

1. URI present but not explicitly approved -> no delivery.
2. Approved, active confidential BFF with verified `sid` receiver -> exactly one session-scoped delivery per associated client/session pair.
3. Missing URI, pending approval, blocked/disabled client, invalid destination, stale verification, or missing session/client association -> no delivery.
4. Credentialed SPA and service clients -> denied by default in the initial scope.
5. A client with `backchannel_logout_session_required=true` never receives a token without `sid`.
6. A client with protocol default `false` still receives `sid` from this sender; false does not trigger subject-wide semantics.
7. Endpoint modification or revocation prevents dispatch to the old endpoint.
8. Ineligible or unavailable consumers never delay or roll back central revocation.

No schema, field, migration, code, worker, discovery flag, or delivery behavior is authorized by this proposal.
