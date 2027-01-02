# BFF threat model — initial working draft

**Status:** Draft for engineering and independent security review (absorbed into master 2027-01-02 from PRs #39/#40). Code-reconciliation sections 4A-4E are dated evidence from 2026-12-16/17, not current state: several gaps they name were later closed (sid correlation, SSRF connect-boundary tests, EF schema isolation and the container backup/restore harness, merged 2027-01-01/02), while the issuer Back-Channel Logout sender remains unimplemented. This document is not an approved threat model, security assessment, penetration test, or production-readiness decision.

**Scope:** The Auth-Gateway BFF session boundary described by the current implementation and the BFF security/operations documentation. This draft focuses on browser sessions, server-side tickets, refresh-token renewal, PostgreSQL session coordination, Data Protection, Back-Channel Logout, and the deployment boundary around the BFF. It does not claim to assess the complete OIDC issuer, upstream identity providers, consumer applications, or a real deployment.

## 1. Security objectives

1. A browser receives only an opaque session handle; OAuth/OIDC tokens and protected authentication tickets remain server-side.
2. Only the intended BFF instance(s) can retrieve and use a session ticket, and only while its durable session state is valid.
3. A refresh token is not redeemed more than once after an ambiguous dispatch; stale workers cannot commit after lease takeover.
4. Logout and revocation invalidate the intended session scope and resist replay.
5. Database, Data Protection key ring, and required certificate private keys remain a recoverable and access-controlled trust set.
6. Failures do not disclose tokens, cookies, session identifiers, protected ticket contents, provider exception details, or sensitive telemetry dimensions.
7. Public network exposure is limited to explicitly intended endpoints, with proxy trust and rate limiting configured by the consumer.

## 2. Assets and security impact

| Asset | Security impact if disclosed, altered, or unavailable |
|---|---|
| Browser session cookie / opaque handle | Session impersonation or forced logout |
| Server-side protected ticket | Access to authenticated identity and token material |
| OIDC access, refresh and ID tokens | API impersonation, session continuation, identity forgery depending on token |
| PostgreSQL session, lease and replay state | Session theft, replay, stale commits, revocation bypass or denial of service |
| Data Protection key ring | Decryption/forgery of protected payloads within the applicable key scope |
| Certificate private keys protecting the key ring | Unauthorized key-ring decryption; loss can make persisted tickets unrecoverable |
| Issuer signing keys and client secrets | Identity/token compromise; included as dependencies, not assessed here |
| Configuration and proxy trust settings | Authority confusion, secret exposure, forged client/proxy context |
| Logs, traces, metrics and backups | Secondary disclosure of authentication material or durable compromise |

## 3. Trust boundaries and assumptions

- **Browser ↔ BFF:** Untrusted client network. Browser storage and execution are not trusted; cookie flags and antiforgery controls reduce but do not eliminate browser-origin threats.
- **BFF ↔ PostgreSQL:** Authenticated service-to-database boundary. Database credentials, network reachability, schema privileges, TLS policy and backup access are consumer/deployment responsibilities.
- **BFF ↔ OIDC issuer/token endpoint:** External protocol boundary. The current reviewed refresh path constrains the discovered token endpoint to the configured issuer origin, uses the managed OIDC backchannel, disables redirects for supported handlers, applies a deadline and response cap, and validates returned ID tokens. Issuer compromise remains outside this BFF-only review.
- **BFF ↔ reverse proxy / ingress:** Forwarded headers and client-IP attribution are trustworthy only when the application accepts them from explicitly configured proxy addresses/networks. Proxy and TLS configuration are not validated by this draft.
- **BFF process ↔ persistent cryptographic material:** Local/container filesystem or secret-store boundary. Access control, backup, certificate custody and rotation procedures must be verified in the target deployment.
- **BFF instance ↔ BFF instance:** Shared durable PostgreSQL coordination is relied upon for leases, fencing and session state. This draft assumes the production topology actually uses the shared store and consistent Data Protection configuration.

## 4. Threat scenarios and required treatment

| ID | Threat scenario | Existing mitigation / evidence in repository | Residual requirement |
|---|---|---|---|
| BFF-01 | Theft of browser cookie enables session impersonation | Secure/HttpOnly cookie configuration; opaque random handle; only SHA-256 handle hash persisted; server-side ticket custody | Verify SameSite, domain/path, expiry, TLS, cookie rotation and deployment-specific browser behavior; test fixation and theft response |
| BFF-02 | Cross-site request causes authenticated state change | Antiforgery validation on reviewed logout/account-link state-changing flows | Inventory every state-changing endpoint; verify Origin/Referer policy where appropriate and consumer routing |
| BFF-03 | Database read exposes raw tokens/tickets | Ticket protected with Data Protection; database stores server-side ticket state | Verify least-privilege DB access, encryption at rest, backup access, key separation and incident response |
| BFF-04 | Database write alters session/lease/replay state | Durable leases, fencing, dispatch marker, atomic state transitions and PostgreSQL integration tests | Threat-test privileged DB/operator compromise; define DB role boundaries and audit/alert coverage |
| BFF-05 | Concurrent refresh redeems one refresh token multiple times | Lease/fencing and pre-dispatch ambiguity marker; multi-process tests and crash scenarios | Validate production DB isolation, clock assumptions, failover behavior and issuer semantics |
| BFF-06 | Worker with expired lease commits stale result | Fencing token/lease ownership checks; integration tests | Confirm every write path checks current ownership and monitor lease churn |
| BFF-07 | Compromised discovery metadata redirects refresh token and client secret | Token endpoint same-origin validation; redirect prevention and final URI check | Reassess custom HttpMessageHandler implementations; verify issuer authority and outbound network policy |
| BFF-08 | Malformed or replayed Back-Channel Logout token revokes unintended sessions | Signature/issuer/audience/lifetime/algorithm/typ/event/sid/replay validation; scoped atomic revocation | Consumer-owned rate limiting and network exposure; test issuer/client isolation and operational replay-store retention |
| BFF-09 | Public logout endpoint abused for resource exhaustion | Request/body/token size caps and bounded persistence cleanup | Configure per-source rate limiting at ingress/app layer; forwarded-IP trust must be explicit; add abuse alerts |
| BFF-10 | Data Protection key ring or decrypting certificate is stolen | Production certificate private-key requirement and documented persistent storage | Define HSM/KMS or protected secret-store decision, access separation, rotation overlap, audit, escrow and compromise recovery |
| BFF-11 | Key ring or certificate is lost during restore | Coordinated DB + key-ring recovery procedure and fail-closed tests | Rehearse clean-host restore including private certificate keys; define RPO/RTO, off-site encrypted backups and custody |
| BFF-12 | Reverse proxy spoofing causes incorrect scheme/host/client-IP decisions | Documentation requires explicit trusted proxies/networks and stable issuer | Validate actual proxy configuration, forwarded-header allowlist, TLS termination, host filtering and security headers |
| BFF-13 | Logs/traces/backups leak credentials or session data | Low-cardinality telemetry with no identity/session/token tags; generic warnings | Scan real exporter, proxy, database, crash dump and backup pipelines; establish retention/access/incident procedures |
| BFF-14 | Database or issuer outage causes session failure or unsafe fallback | Fail-closed refresh behavior; readiness check; bounded timeout | Define availability objectives, alerting, retry/circuit policy and recovery exercise; no fail-open fallback |
| BFF-15 | Dependency vulnerability compromises BFF runtime | Existing build/test CI | Add automated dependency/SBOM/vulnerability review policy, triage SLAs and release-blocking severity thresholds |

## 4A. Code reconciliation — endpoint and middleware evidence (2026-12-16)

The following inventory was checked against `src/AuthGateway.Bff/Extensions.cs`, `Options.cs`, `TicketStore.cs`, `BackchannelLogout.cs`, and the compiled consumer example `samples/AuthGateway.Bff.Sample/Program.cs` on `master`. It is a source review, not a deployed-topology test.

| Route | Method | Access / protection observed |
|---|---|---|
| `/login` | GET | Starts OIDC challenge; return URL is restricted to a local absolute path. |
| `/session` | GET | Public session-state DTO; `Cache-Control: no-store`; no token/ticket returned. |
| `/csrf` | GET | Requires authorization; issues antiforgery request token; `Cache-Control: no-store`. |
| `/logout` | POST | Requires authorization and explicit antiforgery validation; removes local cookie session before initiating OIDC sign-out. |
| `/logout/local` | POST | Requires authorization and explicit antiforgery validation; removes local session only. |
| `/link/start` | POST | Requires authorization and explicit antiforgery validation; creates a 256-bit random transaction token, stores only its SHA-256 hash, and bounds transaction lifetime to 10 minutes. |
| `/link/result` | GET | Requires authorization; returns a result code, not credentials. |
| `/backchannel-logout` | POST | Anonymous protocol endpoint; validates bounded form input and Logout Token signature/issuer/audience/lifetime/event/nonce/jti/sid, then performs scoped replay-protected revocation. Host must add abuse controls. |

All routes are prefixed by the configured `RoutePrefix`; the table omits that prefix for readability. The endpoint mapper itself does not install a global or per-route rate limiter. The sample consumer installs a fixed-window policy of 30 requests/minute keyed by `Connection.RemoteIpAddress` and applies it only to Back-Channel Logout through `RequireRateLimiting`. This is sample configuration, not a package guarantee or production recommendation. The sample does not itself configure forwarded-header middleware; consumers behind proxies must establish trusted proxy/network configuration before relying on forwarded client addresses. Other public routes, including login and session, have no rate-limiting policy shown in this sample.

### Cookie and antiforgery configuration verified

- The default session cookie name is `__Host-authgateway.session`; cookie options set `HttpOnly`, `SameSite=Lax`, `Path=/`, no explicit Domain, and `SecurePolicy=Always` outside Development. Sliding expiration is disabled.
- The cookie name remains consumer-configurable. Therefore the `__Host-` prefix invariant is the default, not enforced for every production configuration. Production consumers should retain the prefix and its browser requirements unless a reviewed deployment constraint justifies otherwise.
- Correlation and nonce cookies are HttpOnly and SameSite=Lax. The antiforgery cookie is HttpOnly and SameSite=Strict; its Secure policy is Always outside Development. State-changing POST handlers explicitly call antiforgery validation.
- The sample selects a non-`__Host-` cookie name in Development. This is consistent with its HTTP development setup; production uses the default `__Host-` name.

### Data Protection and key-custody configuration verified

- Outside Development, options validation requires a persistent key-ring path and a Data Protection encryption certificate with a private key. Previous/current decryption certificates are accepted for rollover and must also contain private keys.
- The sample loads certificates from configured PFX file paths/passwords. This demonstrates a file-based consumer integration only; it does not establish protected secret delivery, file permissions, KMS/HSM custody, operator separation, audit, backup of private keys, or clean-host recovery.
- The ticket store places only an opaque 256-bit random handle in the browser cookie, persists its SHA-256 hash, and protects serialized ticket contents with Data Protection. Retrieval fails closed on missing/invalid protected payload, revoked/expired session, client mismatch or identity-binding mismatch.

These findings refine the draft's residual requirements: rate limiting is host-owned and currently demonstrated only for the sample Back-Channel Logout route; trusted proxy configuration is not supplied by the sample; and the `__Host-` cookie prefix is configurable rather than mandatory. Validate these points against each consumer's actual middleware order, ingress and runtime configuration before sign-off.

## 4B. Issuer source reconciliation — session, abuse controls and proxy boundary (2026-12-16)

The issuer review checked `src/AuthGateway.Issuer/Program.cs`, `IssuerOptions.cs`, `CentralSession.cs`, `IssuerEndpoints.cs`, `ProviderEndpoints.cs`, and `AdminEndpoints.cs` on `master`. This is static source evidence only.

### Central OP session and token revocation

- The central session cookie is HttpOnly, host-only by default (no Domain configured), SameSite=Lax, Secure=Always outside Development, and has sliding expiration disabled. The protected cookie ticket contains the raw 256-bit random session ID; PostgreSQL stores only its SHA-256 hash. Central idle and absolute ceilings are 8 hours and 7 days, enforced against the database record during session resolution.
- Session resolution checks the cookie principal's subject against the database account and checks session state/expiry. Suspended/closed accounts do not resolve. Activity is persisted at most once per minute to reduce concurrent row-version conflicts.
- App logout revokes refresh families scoped to the selected client and central session, records a durable logout-delivery row, and revokes corresponding OpenIddict tokens. Sign-out-everywhere terminates all active central sessions, revokes active refresh families across grants, creates per-client logout-delivery rows, revokes OpenIddict tokens, and clears the central cookie.
- The issuer maps GET `/connect/logout` to confirmation only; the state-changing POST validates antiforgery. Admin POST handlers also perform explicit antiforgery validation and administrator authorization.

### Rate limiting and its current limits

- The issuer installs an ASP.NET Core global fixed-window limiter: 120 requests/minute per `Connection.RemoteIpAddress`, with no queue.
- Credential/provider-specific `AttemptLimiter` partitions include IP plus account/client/provider key; observed examples include development login, provider initiation/callback, token endpoint and bootstrap. This limiter is an in-memory singleton per issuer process, not a distributed shared limiter. The global ASP.NET limiter is also process-local.
- No `UseForwardedHeaders` or `AddForwardedHeaders` configuration is present in the issuer host. Therefore, when deployed behind a reverse proxy, `RemoteIpAddress` will normally identify the immediate proxy unless the deployment supplies trusted forwarding integration before the rate limiter. Without forwarded-scheme processing, TLS-terminating proxy deployments must also ensure the application sees the original HTTPS scheme for OpenIddict transport-security checks and secure URL generation.
- The repository does not define trusted proxy addresses/networks, a forwarded-header allowlist, or an operational ingress policy. Do not trust arbitrary client-supplied `X-Forwarded-For` / `X-Forwarded-Proto` values. This is a deployment integration gate, not a reason to enable unrestricted forwarded headers.

### Transport, headers and cryptographic configuration

- Outside Development, issuer options require an HTTPS issuer URI, database connection string, signing and encryption certificate paths, and a persistent Data Protection key-ring path. The central session and provider-flow cookies are protected by a named Data Protection application and shared persistent key ring.
- The host adds HSTS outside Development and sets `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy: no-referrer`, a restrictive CSP, and `Cache-Control: no-store` for login, consent, connect and admin routes.
- The source does not configure HTTPS redirection or forwarded headers. TLS termination, host validation, certificate/key file permissions, certificate rotation/backup, and proxy trust must be proven in the actual deployment.
- The fixed-window rate limiter and per-key attempt limiter are in-memory. Multi-replica deployments therefore do not have a single global abuse budget; ingress-level and/or shared distributed limiting is required if a cluster-wide limit is part of the security objective.

### Evidence gaps and deployment decisions

1. Decide and document the trusted ingress/proxy topology, exact trusted proxy/network list, forwarded-header middleware ordering, and HTTPS scheme handling. Add integration tests for the chosen topology.
2. Decide whether the issuer's in-memory global and per-key limits are acceptable per replica, or introduce a shared/distributed limiter and define policy values by endpoint.
3. Validate TLS termination, HSTS behavior, security headers, host filtering, and external reachability of health/admin/protocol routes against the deployed ingress.
4. Exercise the durable logout-delivery/outbox path end-to-end, including retries, dead-letter/poison handling, consumer outage and recovery. The source review confirms creation of delivery records, not successful delivery or operational retry behavior.
5. Validate certificate and Data Protection private-key custody, permissions, rotation and clean-host recovery; configured paths alone do not establish secure custody.

No production topology, trusted proxy range, shared limiter, key vault/KMS/HSM, rotation schedule, delivery SLA, RPO/RTO, or operational alerting choice is selected by this source review.
## 5. STRIDE summary

- **Spoofing:** stolen cookies, forged proxy headers, issuer/authority confusion, invalid logout tokens.
- **Tampering:** database state mutation, stale lease commits, altered key rings/configuration, untrusted forwarded headers.
- **Repudiation:** insufficient audit trail for administrative key access, session revocation, backup/restore and production changes.
- **Information disclosure:** database/backup/key compromise, telemetry or logs containing authentication material, error detail leakage.
- **Denial of service:** logout flooding, expensive token validation, database exhaustion, cleanup pressure, issuer/database outages.
- **Elevation of privilege:** compromised BFF process, overly broad DB/service account, stolen certificate or signing keys, weak proxy/network isolation.

## 6. Required validation before security sign-off

1. Review the complete endpoint inventory and map every state-changing route to authentication, authorization, antiforgery, rate-limit and network policy.
2. Validate cookie attributes, TLS, host filtering, forwarded-header trust and security headers in a representative deployed topology.
3. Exercise cookie theft/fixation, CSRF, logout replay, cross-client revocation, refresh races, stale-worker fencing and issuer outage cases.
4. Review PostgreSQL roles, schema ownership, network isolation, TLS, backup permissions, audit and restore access.
5. Demonstrate recovery of database + Data Protection key ring + all required historical decrypting certificates on a clean host.
6. Define key generation, storage, access approval, rotation, overlap, revocation, backup, escrow and compromise response.
7. Run dependency/vulnerability review and independent threat-model challenge/penetration testing.
8. Verify logs, traces, metrics, crash dumps and backups contain no raw credentials, tokens, cookies, ticket payloads or sensitive identifiers.

## 7. Open questions for the target deployment

- Which process identities and operators can read the Data Protection key ring and certificate private keys?
- Is key encryption backed by a managed KMS/HSM, OS-protected certificate store, or file-based certificate? What is the recovery path if the provider/account is unavailable?
- How are current and historical decryption certificates retained, rotated, revoked and restored?
- Which exact reverse-proxy addresses/networks are trusted, and how are forwarded headers stripped/replaced at ingress?
- Which BFF routes are publicly reachable, and what rate limits and abuse alerts apply to each?
- What PostgreSQL roles can read/write BFF tables or backups? Are application and backup credentials separated?
- What are the defined RPO/RTO and the measured restore times?
- Which telemetry/exporter, proxy, database, crash-reporting and backup systems receive operational data, and who can access them?

## 8. Review status

This is an initial documentation draft derived from the repository's current BFF security review and operational runbooks. It is not evidence that each threat has been independently tested. Owners and an independent reviewer must validate assumptions, assign risk/severity, record accepted risks and sign off before this document is treated as an approved threat model.


## 4C. Issuer logout-delivery implementation boundary — 2026-12-17

A focused source search and review covered `src/AuthGateway.Issuer/Program.cs`, `IssuerEndpoints.cs`, `AuthGateway.Domain/Entities.cs`, and `AuthGateway.Infrastructure/AuthGatewayDbContext.cs` on `master`.

- App-only logout and sign-out-everywhere call `AddLogoutDelivery` in the same issuer database unit of work as the revocation changes. The helper inserts a `LogoutDelivery` with `State=Pending`, target client/session/subject and a deduplication key. This is durable enqueueing only.
- The current `AddLogoutDelivery` implementation does not populate `EncryptedLogoutToken`; it contains a comment that token generation is deferred until delivery. No issuer dispatcher, delivery worker, `BackgroundService`, or logout-specific `IHostedService` registration was found. The only `AddHostedService` found in product code is the BFF startup validator, unrelated to issuer logout delivery.
- No product-code writes to `LogoutDeliveryAttempts` or `SecurityOutboxEvents` were found. The DbContext exposes those sets and the domain has delivery states including `InFlight`, `RetryScheduled` and `DeadLetter`, but those declarations do not implement claiming, sending, acknowledgement, retries, dead-letter handling or recovery.
- Therefore the current issuer can persist pending logout-delivery records, but it does not yet send Back-Channel Logout notifications. Delivery must not be described as operational, at-least-once, retried or acknowledged. The existing isolated POC demonstrates networked OP-to-BFF delivery, but it is not the current issuer product implementation.
- There is also a design decision to reconcile before implementation: the logical persistence decision requires one stable signed Logout Token to be persisted encrypted and reused for retries, whereas the current helper comment says the token is generated at delivery time and the current row leaves `EncryptedLogoutToken` null. Do not silently choose either behavior; align the implementation proposal and persistence invariants first.

### Required implementation gates

1. Governed client eligibility and exact HTTPS `BackchannelLogoutUri` validation, including SSRF-safe outbound delivery policy and metadata publication.
2. Atomic claim/lease/fencing for pending deliveries across issuer replicas; bounded batches and cancellation/deadline handling.
3. Stable Logout Token creation and encrypted persistence with stable `jti`, issuer/client/session scope and signing-key rollover behavior.
4. HTTP delivery with redirects disabled, response/body/time limits, safe diagnostics and no secret/token logging.
5. Explicit response classification, bounded exponential retry with jitter, retry budget, `NextAttemptAt`, acknowledgement, terminal/dead-letter policy and operator replay.
6. Append-only `LogoutDeliveryAttempt` writes and retention/cleanup; metrics, alerts and dashboards for queue age, attempts, terminal failures and delivery latency.
7. Tests for two issuer processes, concurrent claims, duplicate delivery, crashes before/after send and acknowledgement, consumer outage/recovery, key rotation and poisoned destinations.
8. Preserve the invariant that central revocation commits independently of consumer availability; a delivery failure must never restore a central session or refresh family.

Until these gates are implemented and tested, Back-Channel Logout sender support remains unimplemented in the issuer product. This finding is static source review, not a deployed test or independent security assessment.


## 4D. OP `sid` availability and sign-out-everywhere fan-out — 2026-12-17

A further correlation review checked `CentralSession.cs` and the logout loops in `IssuerEndpoints.cs` on `master`.

- `CentralSession.CreateAsync` generates the opaque OIDC `sid` and returns it for the protected central-session cookie/principal. `OpSession` persists only `SessionIdHash`; the raw `sid` is not persisted in the database.
- `AddLogoutDelivery` stores `session.Id.ToString()` in `TargetSessionId`. That value is the internal domain row GUID, not the opaque OIDC `sid` that the consumer BFF stored from the ID Token and requires in the Logout Token. The two identifiers are not interchangeable.
- A future asynchronous sender cannot reconstruct the raw `sid` from `SessionIdHash`. The current delivery row therefore lacks the protocol identifier needed to build a session-specific Logout Token.
- In sign-out-everywhere, `TerminateAllAsync` returns all active session rows, but the current code creates delivery rows by iterating grants once and passes only the session from the browser initiating logout. It does not create the required per-client/per-terminated-session fan-out for all active OP sessions. The current behavior must not be interpreted as notifying every device/session.
- Because the BFF receiver requires `sid` for its confidential-client contract, silently substituting a subject-only Logout Token is not an acceptable workaround unless a future governed client-registration decision explicitly permits subject-wide logout.

These are pre-implementation contract gaps, not evidence of a functioning sender with a runtime delivery vulnerability. Resolve them before implementing the sender:

1. Decide how the opaque OIDC `sid` remains available to asynchronous delivery without storing it in plaintext (for example, protected/encrypted session correlation material or creating and encrypting the stable signed Logout Token while the raw `sid` is available).
2. Define atomic fan-out semantics: for every terminated OP session and every affected client with an eligible registered endpoint, enqueue exactly one deduplicated delivery for that client/session pair.
3. Ensure sign-out-everywhere enumerates all terminated sessions, while app-only logout targets only the current OP session and selected client.
4. Align the logical persistence model, `TargetSessionId` meaning, encrypted token lifecycle, deduplication key and recovery semantics before schema/migration work.
5. Add tests with multiple OP sessions across multiple clients; assert exact delivery cardinality, sid matching and no cross-client/session leakage.


## 4E. Proposed issuer delivery architecture — 2026-12-17

A separate design proposal now records a recommended two-stage durable-outbox flow and its unresolved decisions: [Issuer Back-Channel Logout delivery design](../architecture/backchannel-logout-delivery-design.md).

Key recommendations are to protect the raw OP `sid` at session creation while retaining the existing hash for lookup; persist an explicit session/client association rather than infer it from account/client grants or refresh families; enqueue one delivery per eligible client/session pair; persist one encrypted signed Logout Token before its first network send and reuse its stable `jti` for every retry; and use PostgreSQL lease/fencing, bounded retry/dead-letter handling, SSRF-safe HTTPS delivery and append-only attempt records.

The proposal is intentionally not an implementation decision. Client eligibility, the precise authorization event for recording associations, token lifetime versus retry horizon, signing-key rollover, destination policy, retry classification and retention still require owner approval. No production code or migration is included.


## Protocol and issuance-boundary refinement — 2026-12-18

The issuer logout design was refined against the final OpenID Connect Back-Channel Logout 1.0 specification and current `AuthorizeAsync` source. Important additions: discovery must advertise OP session support and ID Tokens must carry `sid`; client metadata includes `backchannel_logout_uri` and `backchannel_logout_session_required`; absent `sid` means subject-wide RP logout, not one-session logout; required Logout Token claims and no-`nonce` rule are explicit; recommended short expiry (preferably at most two minutes) constrains automatic retry horizon. Automatic retries reuse one persisted token only while valid; expired operator replay requires a new generation/`jti` and RP idempotency.

The association point is not yet selected: `AuthorizeAsync` returns OpenIddict `Results.SignIn` after local checks, but the framework still creates the authorization response/code. Association before that call can create false-positive RP records. Investigate the pinned OpenIddict 7.10.1 token-endpoint `ProcessSignInContext` pipeline/handler order and post-issuance persistence boundary before implementation. No hook is claimed as confirmed.


## Pinned OpenIddict 7.10.1 issuance-hook findings — 2026-12-18

The exact package source was inspected: issuer references `OpenIddict.AspNetCore 7.10.1`; tag `7.10.1` resolves to `openiddict/openiddict-core` commit `101aeb482264eed64c1b4b34bf8be11a50ff826b`. In the token endpoint path, OpenIddict dispatches `HandleTokenRequest`, then creates a `ProcessSignInContext` when a principal is returned. The built-in sign-in sequence generates the ID Token before `BeautifyGeneratedTokens` and final sign-in parameter attachment. `GenerateIdentityToken` assigns `context.IdentityToken` only after token generation succeeds. A custom handler scoped to `EndpointType == Token`, ordered immediately after that built-in handler, is therefore a viable candidate to observe a generated ID Token and its principal.

This candidate is not equivalent to proof that the RP received the HTTP response. A process/connection failure after association persistence can still leave a false-positive record. The exact failure window must be represented in the design and integration tests. No handler is registered and no sender support is implemented. Pinned OpenIddict discovery has an extensible configuration `Metadata` dictionary, but its built-in handler does not itself advertise Back-Channel Logout flags; any future flags must be explicitly added and tested only after end-to-end support exists. See [issuer delivery design](../architecture/backchannel-logout-delivery-design.md) section 11.


## Existing RP registration metadata — 2026-12-18

The issuer already has a partial domain/admin surface: `OidcClient.BackchannelLogoutUri` exists, and the admin client-request flow accepts, validates and persists `backchannelLogoutUri`. However, `SyncApplicationAsync` does not propagate this value into the OpenIddict application descriptor, and no `BackchannelLogoutSessionRequired` field or admin input was found. The value is therefore not a complete protocol registration and is not wired to a sender. Separately, `TokenPrincipal` sets the OP `sid` claim with Identity Token and Access Token destinations; an end-to-end code-flow test must still decode the actual ID Token and assert its value. See design section 11.1.
