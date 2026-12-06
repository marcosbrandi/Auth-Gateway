# BFF durable session and refresh coordination POC

**Status:** Experimental implementation on `poc/openiddict-dotnet11`; not production-ready and not an accepted ADR.

## Persistence boundary

- The relying-party BFF has a dedicated PostgreSQL database, distinct from the issuer's OpenIddict database.
- `BffSessionDbContext` owns session records, refresh coordination records and the ASP.NET Core Data Protection key ring for this POC.
- The browser cookie contains only an opaque, host-only session handle. The raw handle is generated from 256 random bits; the database lookup key is its SHA-256 hash.
- The serialized `AuthenticationTicket` is protected with a purpose-specific Data Protection protector before it is persisted. It contains the OIDC tokens, but the database stores only protected ticket bytes encoded as Base64.
- Session records carry client, issuer and subject binding, creation/last-seen timestamps, idle and absolute expiry, revocation metadata and a concurrency version.
- The POC uses 30-minute idle lifetime and 12-hour absolute lifetime. Cookie sliding expiration renews the server-side ticket; absolute lifetime is not extended.
- Local logout revokes the session and its refresh coordination row in one PostgreSQL transaction.

## Data Protection

The POC persists Data Protection keys through `Microsoft.AspNetCore.DataProtection.EntityFrameworkCore` in the BFF database and sets an explicit application name.

This proves key-ring durability across BFF restarts/instances when they share the same database and application name. It does **not** prove production-grade key protection. Production must protect the key material separately (for example with a certificate or managed key-encryption mechanism), restrict database access, and validate backup/restore of both session data and key material.

## Refresh coordination

The coordinator stores one row per BFF session hash with:

- state: `Ready`, `InProgress`, `ReauthenticationRequired` or `Revoked`;
- lease identifier and expiry;
- monotonically increasing fencing generation;
- dispatch-start timestamp;
- update timestamp and non-secret failure code.

Acquisition and dispatch use short PostgreSQL transactions and compare-and-set updates. The database transaction is never held open during the HTTP call to the issuer.

Rules:

1. Only one BFF instance can acquire a lease for a session at a time.
2. An expired lease can be acquired again only if the previous owner had not marked the upstream request as dispatched.
3. Once dispatch is marked, lease expiry is not permission to redeem the same refresh token again. An unknown outcome transitions the session to `ReauthenticationRequired`.
4. A stale worker must match both lease ID and generation before it can dispatch or complete.
5. The BFF persists the new protected ticket before completing the lease. If persistence or completion becomes ambiguous, the local session is invalidated and the user must authenticate again.
6. A definitive token-endpoint rejection revokes the local session. The issuer's token-family replay policy remains authoritative for issuer-side revocation.
7. Logout and refresh acquisition/dispatch serialize through the session row so a revoked session cannot begin a new refresh operation.

The BFF's `POST /bff/refresh` endpoint requires authentication and antiforgery validation. It sends the confidential-client refresh request through the configured OIDC backchannel, does not expose tokens in its response, and requires a rotated refresh token in a successful response.

## Issuer behavior under test

The isolated issuer POC explicitly enables the refresh-token grant and sets `SetRefreshTokenReuseLeeway(TimeSpan.Zero)`. The BFF requests `offline_access` only when the explicit POC configuration flag is enabled. This is a test profile, not a default consumer configuration.

OpenIddict's rolling refresh-token behavior and authorization/token storage remain issuer responsibilities. The BFF coordinator prevents concurrent redemption by its own replicas; it does not replace issuer-side replay detection or family revocation.

## Automated scenarios

The POC test suite includes:

- two independent BFF hosts racing to acquire one session lease;
- lease expiry before dispatch and reacquisition with a higher fencing generation;
- stale worker rejection after a newer generation acquires the lease;
- lease expiry after dispatch, transition to reauthentication and rejection of a late response;
- refresh revocation racing a worker completion;
- real Authorization Code + PKCE BFF login followed by server-side refresh-token redemption and persistence of the rotated token set;
- antiforgery-protected logout revoking the local session;
- consumed refresh-token replay rejection with zero reuse leeway and rejection of the successor token after authorization-family revocation;
- concurrent logout and refresh completion leaving the session and refresh attempt revoked;
- cookie renewal after refresh reusing the same session record, extending idle expiry without extending absolute lifetime.

These tests use the two disposable PostgreSQL 18 databases configured in GitHub Actions. The baseline run [#102](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47569737229) passed all 15 protocol/security tests, both Docker builds, and the Aspire runtime smoke test. Follow-up run [#112](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47574234074) also passed all jobs with the additional cross-client session-isolation assertions. They do not touch production databases or secrets.

The multi-host tests create independent `WebApplicationFactory` host instances that share PostgreSQL and the Data Protection key ring. Aspire smoke also starts two separate BFF containers and verifies shared cookie/session continuity and revocation. A further smoke scenario buffers a successful issuer refresh response after token rotation, kills the primary BFF container before the response reaches it, restarts that same container, waits for the dispatched lease to expire and verifies that the restarted process requires reauthentication without dispatching the consumed refresh token again. This real BFF container kill/restart scenario passed in workflow [#188](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47661738499) and was rerun successfully in [#189](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47662455456).

The issuer's Back-Channel Logout outbox has deterministic protocol tests for concurrent claiming and ambiguous acknowledgement, plus a real container-crash smoke for ambiguous acknowledgement recovery. `Issuer_BackchannelLogoutDispatcher_RedeliversAfterProcessStopsBeforeAcknowledgement` uses a controlled HTTP handler to represent consumer processing while withholding the response; it stops/cancels the dispatcher, expires the lease, then verifies a second dispatcher retries the exact same token and marks the record Delivered after idempotent success. This passed in #189, #191 and #192.

The Aspire smoke now runs two issuer API processes over the real Docker network. Both instances share the issuer PostgreSQL database, the same signing/encryption PFX files generated by the AppHost, and the issuer Data Protection key ring persisted to PostgreSQL with the same application name. The smoke verifies that the issuer session cookie created by the primary can also be decrypted by the replica. A Development-only delay then holds whichever dispatcher receives the first successful BFF response before it writes `delivered`. The smoke kills that issuer process, waits for the one-minute lease to expire, and verifies that the surviving issuer process retries the same `TokenId`; the BFF recognizes the repeated Logout Token as an idempotent replay, and the survivor persists `Delivered` with attempt 2. The killed issuer is restarted, and both instances observe the same Delivered row. Workflow [#199](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47669642905) passed the issuer failover scenario and cross-instance OIDC token test: the replica issued an authorization code redeemed by the primary, and the replica redeemed/rotated the primary-issued refresh token. Workflow [#200](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47670502009) adds the complementary BFF failover proof: while the primary BFF is killed during an ambiguous refresh, the surviving BFF replica waits for lease expiry, does not replay the consumed refresh token, invalidates the shared session and requires reauthentication; after restart, the primary observes the same invalidation. Workflow [#201](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47677350606) also starts the interactive OIDC login on the BFF replica, redeems the authorization code through the issuer-replica backchannel, and confirms the primary BFF can read the shared session created by the replica. Workflow [#202](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47679101680) additionally redeems and rotates refresh tokens in both issuer directions: each issuer instance redeems a token created by the other. Workflow #204 validates the complete BFF-initiated login through the issuer replica: the BFF replica redirects the browser to the replica authorization endpoint, the sign-in form and credential POST are handled by the replica, the replica issues the authorization code, and the BFF replica redeems it through its issuer-replica backchannel. The primary BFF reads the resulting shared session. #202 separately validates cross-instance authorization-code redemption and bidirectional refresh-token rotation. This is an HTTP-based browser-flow smoke; real-browser Blazor integration remains open. The deterministic concurrency test in #192 separately confirms only one dispatcher can claim a pending record and send the HTTP request. The injected delay, diagnostics and generated PFX files are Development-only; the PFX directory is ignored by Git and mounted read-only.

## Known limitations and non-goals

- BCL dispatcher failover across two issuer API processes and one cross-instance OIDC authorization-code/refresh-token path are validated in #199. BFF failover during an ambiguous refresh, with the surviving replica invalidating the shared session and the primary observing that state after restart, is validated in #200. Interactive login initiated through the BFF replica, with token redemption through the issuer replica and shared session visibility from the primary BFF, is validated in #201. Interactive login initiated through the BFF replica is validated in #201; the browser-facing authorization endpoint still targets the primary issuer. A real-browser Blazor integration of the BFF challenge/redirect chain remains untested; refresh-token redemption/rotation in both issuer directions is validated in #202. Both POC instances share AppHost-generated signing/encryption PFX files and the issuer Data Protection key ring in PostgreSQL. These are Development-only arrangements; production requires managed signing/encryption credentials and protected Data Protection key storage. OpenIddict development certificates persist across restarts but are not shared across instances; see [OpenIddict signing and encryption credentials](https://documentation.openiddict.com/configuration/encryption-and-signing-credentials).

- This is a POC, not the reusable `AuthGateway.Bff` package or `AuthGateway.Templates` template.
- `EnsureCreated` is used only for disposable local/CI databases. No production migration or schema is defined.
- RP-Initiated Logout is implemented as a separate OIDC flow and passed end-to-end CI validation in run [#125](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47575150381). Local session revocation occurs before the OP redirect. Back-Channel Logout is also implemented in the POC: the issuer persists and dispatches signed Logout Tokens through a durable outbox, and the BFF validates replay-safe tokens and revokes only matching consumer sessions. The networked Aspire smoke #175 exercises this issuer-to-BFF HTTP path, and #179 additionally verifies shared session continuity/revocation across two BFF containers. The POC does not implement refresh-token revocation at the issuer on local logout.
- No custom idempotency extension, generic retry window or automatic retry after an ambiguous refresh outcome is implemented.
- The BFF and issuer Data Protection key rings are persisted in PostgreSQL, but neither is encrypted with a production key-encryption mechanism. The issuer's Development PFX files are also unencrypted, local files; production key management remains open.
- No production key rotation, retention cleanup, distributed database failover or disaster-recovery exercise has been performed.
- No deployment, package publication, production configuration or architecture ADR acceptance is implied.


See [BFF POC implementation review](bff-poc-code-review.md) for code-review findings addressed and remaining production blockers.


## RP-Initiated Logout evidence

The POC advertises the OpenIddict end-session endpoint, validates registered post-logout redirect URIs, and registers the exact BFF signed-out callback. The BFF's authenticated `POST /bff/logout/oidc` endpoint requires antiforgery validation, uses only the previously validated ID Token as `id_token_hint`, revokes the local session before redirecting, and relies on the OIDC middleware for protocol state and callback processing. The issuer clears its own cookie and returns to the registered callback.

The end-to-end test verifies missing-CSRF rejection, invalid post-logout URI rejection, local revocation before OP redirect, presence of the ID Token hint/registered callback/state, and that the callback leaves the browser signed out. Workflow [#125](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47575150381) passed all build, protocol/security and Aspire smoke jobs on 2026-12-05.

The RP-Initiated Logout endpoint itself is a separate flow and does not perform Back-Channel Logout or issuer refresh-token revocation. The POC implements Back-Channel Logout separately (see the issuer/BFF implementation review and CI #175/#179 evidence). Production state/key persistence remains out of scope; the implementation is disposable POC code.


## Blazor WebAssembly browser proof

The BFF now serves a disposable same-origin Blazor WebAssembly client from the BFF host. The client uses the .NET browser HTTP API `SetBrowserRequestCredentials(BrowserRequestCredentials.Include)` and keeps the antiforgery request token in component memory. The BFF session cookie is configured as Secure, HttpOnly, SameSite=Lax and host-only. An anonymous-safe `GET /bff/browser/session` returns only authentication state and display name; the protected diagnostic `/bff/session` remains unchanged.

A real Chromium scenario was added in `tests/AuthGateway.Poc.BrowserTests` using Playwright for .NET. It exercises browser navigation through the BFF replica and issuer replica, cookie inspection, absence of browser token-endpoint requests and token fields in BFF responses, browser storage, refresh, reload, CSRF rejection and local logout. It is a disposable proof, not a reusable package or production hosting decision.

Workflow #211 exposed a nested client compilation collision (CS8802); #212 exposed a Playwright `SameSiteAttribute` enum assertion (CS0411). Those issues were corrected in commits `345ed250c384c712c1402aab67be07e7caa30e3a` and `617317f8551bb1a3ae35aa15fa684771de4fddd6`. Workflow #213 then passed the protocol/build/harness/Chromium-install stages but failed in the legacy Python HTTP smoke because its cookie jar does not send Secure cookies over HTTP localhost. Commit `8184b37b1b2e46e7ef0b466c04d1bf5d95008774` restores Development/SameAsRequest on the normal BFF hosts, keeps non-Development cookies Secure/Always, and adds a dedicated `authgateway-browser-bff` on port 7006 with `Bff:ForceSecureCookies=true`; Chromium will use this host while Python smoke remains on the original primary/replica BFFs. Workflow #214 is running on the first isolation commit, before the browser callback URI was registered. Follow-up commit [8785484](https://github.com/marcosbrandi/Auth-Gateway/commit/878548488a870ca08034655ef0121fb76680c799) registers the 7006 callback and sign-out URI; workflow [#215](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47687111851) is running on that configuration. AppHost/API/BFF builds, 26 protocol/security tests, browser harness compilation and Chromium installation passed; the combined smoke/browser step is still running. **No browser integration pass is claimed until #215's full smoke and Chromium test complete successfully.**
