# BFF security review — 2026-12-15

**Status:** Partial static review with targeted hardening and automated regression coverage. This is not a penetration test, independent security assessment, production-readiness approval or deployment authorization.

## Scope reviewed

The review covered the compiled BFF's OIDC configuration and refresh path, token endpoint transport, Back-Channel Logout input/validation, opaque ticket custody, Data Protection configuration, EF session/lease/replay operations, bounded session cleanup, readiness output and telemetry/logging behavior.

## Hardening implemented in PR #32

### OIDC refresh token endpoint trust boundary

The token endpoint from discovery is now required to use the same scheme, IDN host and port as the configured issuer authority. User-info and fragments are rejected. This prevents a compromised or misconfigured discovery document from redirecting the BFF's refresh token and confidential-client secret to an unrelated origin.

The refresh path reuses the OIDC handler's managed Backchannel instead of allocating a new HttpClient/handler for each refresh. It applies a 10-second linked cancellation deadline and caps the response body at 64 KiB, including responses without a Content-Length header. The default OIDC backchannel disables automatic redirects; supplied HttpClientHandler and SocketsHttpHandler instances are also configured not to redirect. Other custom handler types must honor the documented no-redirect contract. The final response URI is checked against the issuer origin as defense in depth.

### Issuer authority validation

The configured authority rejects user-info, query and fragment components in addition to requiring an absolute HTTPS URI outside Development.

### Back-Channel Logout input hardening

The anonymous receiver:
- rejects a declared request body larger than 32 KiB and applies the same maximum through IHttpMaxRequestBodySizeFeature when the server permits it;
- requires exactly one logout_token form value;
- caps the compact token string at 16 KiB;
- maps malformed form/token validation exceptions to a generic 400 response without exposing exception details;
- retains issuer, audience, lifetime, signature, asymmetric algorithm allowlist, typ, iat, event, sid, nonce and replay checks.

### Existing controls confirmed in the reviewed paths

- OIDC Authorization Code + PKCE; issuer/audience/lifetime/signature validation.
- Secure, HttpOnly cookie configuration; server-side ticket custody; opaque random browser handle with only its SHA-256 hash stored.
- Data Protection for ticket payloads; production key-ring persistence and certificate private-key requirement.
- Idle and absolute session ceilings, durable refresh lease/fencing, dispatch ambiguity marker and fail-closed refresh behavior.
- Refreshed ID Token subject and authorized-party binding.
- Antiforgery validation on state-changing logout and account-link endpoints.
- Local-first logout behavior.
- Back-Channel Logout signature validation, algorithm allowlist, sid requirement, replay persistence and client/issuer-scoped session revocation.
- Generic readiness descriptions, no attached provider exceptions, low-cardinality metrics/activities without session/token/user tags, and metadata-only refresh warnings.

## Residual findings and follow-up

1. **Custom backchannel handlers are consumer-owned.** A custom handler type other than HttpClientHandler or SocketsHttpHandler must not automatically follow redirects; the package cannot introspect arbitrary custom transport behavior. Consumers must preserve the no-redirect contract because refresh POST bodies contain a one-time refresh token and confidential-client secret.
2. **Back-Channel Logout endpoint rate limiting is consumer-owned.** The package exposes a route convention hook; the sample demonstrates a 30/minute per-source-IP policy with HTTP 429. Production consumers must tune the policy and restrict network exposure. Behind a reverse proxy, trust only explicitly configured forwarded-header proxies/networks.
3. **Production operational controls remain consumer-owned:** secret/certificate provisioning and rotation, database/schema migrations, backup/restore drills and objectives, endpoint exposure, telemetry exporters/retention, dashboards/alerts, cleanup scheduling and restore of the certificate private key.
4. **Broader review remains outstanding:** real deployment configuration, reverse-proxy/TLS and security headers, threat modeling, dependency/vulnerability review, independent penetration testing and any additional issuer-side durable logout delivery work.

The previously identified unbounded replay-row sweep and missing expired-link cleanup path have been addressed by DeleteExpiredAuxiliaryRecordsAsync. It removes bounded, expiry-checked batches from each table. The Back-Channel Logout request path only removes a prior expired row for the exact replay key being processed; it no longer sweeps the entire replay table.

## Validation evidence

Exact-head CI #296 (run 49655285842) passed on 263cce9535dd8d3fcaa9d155f158832c34d64520:
- BFF tests: **31/31**;
- PostgreSQL integration tests: **22/22**;
- Issuer tests: **50/50**;
- locked restore and Release build;
- Markdown-link validation;
- issuer Docker image build.

The tests cover cross-origin token endpoint rejection, ambiguous authority rejection, redirect prevention, oversized/duplicate/malformed Back-Channel Logout input, bounded auxiliary cleanup and expired-record retention. The sample rate-limit convention hook is also covered. CI evidence validates the reviewed code paths, not the residual operational findings above.

PR #32 was merged into `master` on 2026-12-16 through merge commit `a357ea96de4f7c169f8fbc2b37f5e1f8b4ab0362`; the documentation synchronization was merged by PR #33 (merge commit `0e26d9394837359f3f22e5a5bf69fc39cf4bfb5c`). This historical review remains a partial static review: the merge does not close the residual findings or constitute independent security approval. No NuGet publication, deployment, production migration or RockPedia adoption is included.

## Account-link expiry enforcement follow-up

A review of the one-time account-link transaction store found that the endpoint checked the transaction lifetime, but the persistence contract itself could still consume an expired record if called directly or if time crossed the expiry boundary between layers. PR #32 now enforces expiry in both in-memory and EF stores. EF consumption filters by expiry on read and repeats the expiry predicate in the atomic DELETE; expired rows are rejected and removed individually. Regression coverage exists for both in-memory and PostgreSQL stores.

This closes the expired-transaction consumption gap; it does not replace the bounded auxiliary cleanup operation, which remains responsible for bulk retention.
