# Back-Channel Logout POC evidence

**Status:** Implemented and CI-validated in the isolated POC; not production-ready  
**Repository:** `marcosbrandi/Auth-Gateway`  
**Branch:** `poc/openiddict-dotnet11`  
**Runtime:** .NET 11, OpenIddict 7.10.1, PostgreSQL, Aspire and Docker

## Validated revision

- Baseline commit: `9d898a7d248db6136f0fd2e7afb8fcf6a31e9c6b`, validated by [workflow #167](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47648556427) — all jobs passed.
- Follow-up hardening commit: `51437453ddcb3991a34d1c3d2f6101f864778d7b`, validated by [workflow #168](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47648960672) — all jobs passed, including the no-redirect delivery client and retryable unknown-signing-key behavior.
- The first attempt to add the unknown-key/no-state-mutation test, commit `9df8a79bdcc3dbef22790981d8840676e9b4858b` / workflow [#169](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47649388024), exposed an overly broad test assertion against shared test data. The test was scoped to its own JTI and session in commit `7d3136274e8b4dba9fc23efd554a8816c247c3e4`; workflow [#170](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47649548747) passed all jobs, including the original Aspire smoke.
- Networked multi-container validation was added in commit `73f2ed60ed5ffe6b347ad0adc23cf6c7493d04ab`; workflow [#175](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47651259951) passed all jobs, including a full OIDC login followed by direct OP logout and HTTP Logout Token delivery to the separate BFF container. The smoke confirmed that the still-present browser cookie no longer represented an authenticated persisted BFF session.
- BFF replica continuity was added in commit `877e75f3ed9f79c3f07d788e3d6e3d0f3ab91372`; workflow [#179](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47652267159) passed all jobs. Aspire started two separate BFF Docker containers sharing the consumer-owned PostgreSQL session database and Data Protection key ring. The second container loaded the same opaque browser cookie and protected ticket created by the first; after OP logout, both instances rejected the persisted session.
- Earlier full POC validations: [#166](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47648237053) and [#161](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47646830323).

Latest full CI: workflow [#204](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47681246550) passed all jobs on exact commit `fd5ba08f6afb13059ff3cbd0206d175878c53153`: .NET 11 build, 26 PostgreSQL-backed protocol/security tests and Aspire smoke. The protocol suite includes concurrent dispatcher single-claim validation. The Aspire smoke runs two issuer API processes sharing the issuer database, AppHost-generated signing/encryption PFX files and a Data Protection key ring persisted in PostgreSQL with a common application name; both instances decrypt the same issuer session cookie. It also issues an authorization code at the replica and redeems it at the primary, then redeems/rotates the primary-issued refresh token at the replica. It kills the primary issuer after the BFF accepted a Logout Token but before the primary persisted the acknowledgement; after lease expiry the replica retries the same token ID, the BFF acknowledges the replay idempotently and the shared outbox becomes Delivered. The primary is restarted and both instances observe the same state. The same run also validates the complete BFF-initiated login through the issuer replica, including the sign-in form and credential POST at the replica, authorization-code issuance there and code redemption through the BFF replica's issuer backchannel. The primary BFF reads the shared session. It also reruns BFF process-kill recovery during ambiguous refresh and multi-BFF session continuity/revocation. In #200 the primary BFF is killed while the issuer has rotated the refresh token but its response has not reached the BFF. After the shared lease expires, the surviving BFF replica attempts refresh, does not replay the consumed token, invalidates the shared session and requires reauthentication. The primary BFF is restarted and observes the same invalidation.

This evidence is specific to the isolated POC branch. No package extraction, production migration, deployment or ADR acceptance is implied.

## Implemented issuer behavior

- Generates a stable OP `sid` for the authenticated OP session and includes it in the ID Token.
- Persists OP session records and client/session associations, including the configured client Back-Channel Logout URI.
- Publishes `backchannel_logout_supported` and `backchannel_logout_session_supported` in discovery.
- Creates signed Logout Tokens with `iss`, single-client `aud`, `iat`, `exp`, `jti`, `sub`, `sid` and the required Back-Channel Logout event.
- Uses `typ=logout+jwt` and RSA-SHA256; the BFF validation allow-list is aligned with that algorithm.
- Persists one outbox item per affected client/session before delivery.
- Dispatches asynchronously with a lease ID/fencing check, bounded retry schedule, stable token/JTI across retries, expiry handling and terminal failure for non-transient HTTP responses.
- Disables automatic HTTP redirects for the delivery client; 3xx responses are not followed and are treated as terminal client responses.

## Implemented consumer behavior

- Exposes a server-to-server `POST /bff/backchannel-logout` endpoint accepting the `logout_token` form field.
- Validates signature, RSA-SHA256, token type, issuer, client audience, `iat`, `exp`, bounded token lifetime, logout event and absence of `nonce`.
- Requires at least one of `sid` or `sub`; when both are present, it checks subject consistency for the matching session.
- Returns a retryable 503 and requests discovery refresh when the signing key ID is unknown, rather than marking a possible key-rollover delivery as a permanent invalid-token failure.
- Stores replay markers keyed by issuer/client/JTI; retention extends through token expiry plus accepted clock skew.
- Atomically records replay protection, revokes only sessions for the receiving issuer/client, clears protected tickets and invalidates corresponding refresh coordination state.
- A duplicate valid token is acknowledged idempotently.

## Automated test coverage

The PostgreSQL-backed integration suite includes:

- OP session and client association persistence.
- Discovery BCL metadata.
- RP-Initiated Logout producing a persisted BCL outbox token.
- BFF validation of an issuer-signed token using discovery JWKS.
- Session-specific revocation and cross-client/session isolation.
- Replay/idempotency and replay-retention assertions.
- Excessive Logout Token lifetime rejection.
- Outbox successful delivery acknowledgement.
- Permanent HTTP response handling and transient retry without changing the token.
- Expired outbox token handling.
- Lease fencing: a stale worker cannot acknowledge a lease claimed by another worker.
- Concurrent dispatchers: two independent dispatcher instances racing for the same pending row result in one active lease, one HTTP delivery and one persisted attempt.
- Issuer replica failover: two API processes share database, signing/encryption credentials and Data Protection key ring; the primary can be killed during the BCL acknowledgement window and the replica retries the same token after lease expiry.
- Full AppHost/API/BFF build and Aspire health/login smoke test.
- Networked OP-to-BFF Back-Channel Logout smoke: browser login through the real issuer/BFF containers; direct OP logout; issuer outbox dispatch over the Docker network; BFF token validation and persisted session revocation while the browser cookie remains present.
- Two-container BFF continuity: a second independent BFF container shares the consumer-owned database and Data Protection key ring, reads the first instance's opaque cookie/ticket, and observes the same session revocation after Back-Channel Logout.
- Deterministic ambiguous-ack recovery: a controlled handler represents consumer acceptance while withholding the HTTP response; dispatcher cancellation and lease expiry cause a second dispatcher to retry the same token.
- Issuer process-kill recovery: Aspire smoke holds the issuer after the successful BFF response but before persisting `delivered`, kills/restarts the issuer API container, waits for lease expiry and verifies same-token retry, idempotent BFF acknowledgement and final Delivered state.
- BFF process-kill recovery: Aspire smoke kills the primary BFF after the issuer rotates a refresh token but before the response reaches the BFF. Workflow #200 leaves the primary down while the lease expires, verifies that the surviving BFF replica does not replay the consumed token and invalidates the shared session, then restarts the primary and confirms it observes the same invalidation.

The RP logout integration test still provides compositional coverage by extracting the persisted outbox token and posting it to the in-memory BFF test host; outbox dispatch is separately tested with a controlled HTTP handler. Workflow #175 verifies the actual outbox dispatcher-to-BFF HTTP delivery across separate API and BFF Docker containers. Workflow #179 additionally verifies that two separate BFF containers sharing their consumer-owned database and Data Protection key ring can read the same session and both observe its revocation. Workflow #191 first adds an OS-level issuer API container kill after consumer acceptance. Workflow #196 strengthens this to two issuer API processes: the primary is killed during the acknowledgement window and the replica claims the expired lease, retries the same token and completes the shared outbox; the primary is then restarted. #199 additionally proves a cross-instance OIDC path: the replica issues an authorization code redeemed by the primary, then the replica redeems/rotates the primary-issued refresh token. Both runs verify shared issuer-cookie decryption across both processes. BFF process-kill recovery during ambiguous refresh and concurrent dispatcher single-claim behavior are also validated. Workflow #200 specifically proves recovery through the surviving BFF replica and shared session invalidation after primary restart. Workflow #201 also proves interactive OIDC login initiated through the BFF replica, token redemption at the issuer replica, and shared session visibility from the primary BFF. Workflow #202 additionally proves refresh-token redemption and rotation in both issuer directions. These are specific crash/concurrency proofs, not exhaustive load-balanced OIDC failover or production key-management evidence.

## Outstanding gates before production consideration

1. Extend OS-process termination coverage to the remaining boundaries: before delivery, during HTTP delivery and around issuer database claim/commit. The after-consumer-response/before-issuer-acknowledgement boundary is now covered by CI #191.
2. Real-browser Blazor integration of the now CI-validated BFF challenge/redirect chain, cookie behavior and same-origin deployment remains open. #204 validates the HTTP-based browser-flow smoke through the issuer replica. Reverse-direction refresh-token redemption is now covered in #202. The current Development POC uses AppHost-generated shared signing/encryption PFX files and a PostgreSQL-backed Data Protection key ring; production must use managed signing/encryption credentials and protected Data Protection key storage. OpenIddict development certificates are persisted across restarts but are not shared across instances ([OpenIddict documentation](https://documentation.openiddict.com/configuration/encryption-and-signing-credentials)). Separately test BFF process termination and restart while arbitrary requests are active. CI #179 proves two BFF containers can share sessions and observe revocation, not crash recovery.
3. Test signing-key rollover with overlapping JWKS keys and unknown `kid`, including metadata refresh timing versus Logout Token expiry.
4. Define governed client registration for `backchannel_logout_uri`: HTTPS requirements, redirect prohibition, DNS/IP/SSRF protections, private-network policy and endpoint-change audit.
5. Define production outbox/replay retention, deletion, dead-letter inspection, metrics, alerting and operational replay procedures. The POC currently retains outbox metadata; production retention must be explicit.
6. Protect issuer signing keys and consumer Data Protection keys with approved production storage, rotation, backup and restore procedures.
7. Design and review production EF schemas/migrations; do not copy POC EnsureCreated/schema behavior into production.
8. Add rate limiting/resource controls and operational limits for the public BCL receiver.
9. Validate all relevant OIDC BCL conformance cases, including `sid`-only and `sub`-only tokens, malformed claims, wrong keys/algorithms, and subject-wide logout.
10. Complete a security review of the full issuer/consumer boundary and approve the public package/API contract.

## Non-goals and explicit exclusions

- This POC does not implement a production client-registration UI or governance workflow.
- It does not provide a production multi-tenant SSRF defense for administrator-configured callback URLs.
- It proves BCL dispatcher failover across two issuer API processes, cross-instance OIDC token redemption/rotation in both directions and the complete BFF-initiated login redirect/authorization flow through the issuer replica. It does not prove real-browser Blazor integration, every crash point or BFF process-kill recovery during arbitrary active requests. The shared PFX and Data Protection arrangements are Development-only and not a production key-management design. BFF session continuity/revocation across two containers is covered by CI #179/#191.
- It does not establish production database schema, migration ownership, key management, observability or retention policy.
- It does not authorize package publication, production deployment, merge to the architecture branch or acceptance of proposed ADRs.
