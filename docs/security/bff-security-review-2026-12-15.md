# BFF security review — 2026-12-15

**Status:** Partial static review with targeted hardening and automated regression coverage. This is not a penetration test, independent security assessment, production-readiness approval or deployment authorization.

## Scope reviewed

The review covered the compiled BFF's OIDC configuration and refresh path, token endpoint transport, Back-Channel Logout input/validation, opaque ticket custody, Data Protection configuration, EF session/lease/replay operations, bounded session cleanup, readiness output and telemetry/logging behavior.

## Hardening implemented in PR #32

### OIDC refresh token endpoint trust boundary

The token endpoint from discovery is now required to use the same scheme, IDN host and port as the configured issuer authority. User-info and fragments are rejected. This prevents a compromised or misconfigured discovery document from redirecting the BFF's refresh token and confidential-client secret to an unrelated origin.

The refresh path reuses the OIDC handler's managed Backchannel instead of allocating a new HttpClient/handler for each refresh. It applies a 10-second linked cancellation deadline and caps the response body at 64 KiB, including responses without a Content-Length header.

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

1. **Expired replay-record purge is unbounded.** ProcessBackchannelLogoutAsync currently deletes all expired replay rows inside each incoming logout transaction. Move this to an explicit bounded maintenance operation, or otherwise cap deletion work without weakening replay protection.
2. **Expired link transactions lack a cleanup path.** Transactions are consumed once when used, but abandoned/expired rows can accumulate. Add a bounded cleanup operation with expiry rechecks and concurrency-safe semantics.
3. **Back-Channel Logout endpoint rate limiting is consumer-owned.** The package maps an anonymous protocol endpoint but does not impose a host-specific rate-limit policy or network ACL. Consumers must restrict exposure and configure rate limiting at the host/proxy boundary.
4. **Production operational controls remain consumer-owned:** secret/certificate provisioning and rotation, database/schema migrations, backup/restore drills and objectives, endpoint exposure, telemetry exporters/retention, dashboards/alerts, cleanup scheduling and restore of the certificate private key.
5. **Broader review remains outstanding:** real deployment configuration, reverse-proxy/TLS and security headers, threat modeling, dependency/vulnerability review, independent penetration testing and any additional issuer-side durable logout delivery work.

## Validation evidence

Exact-head CI #270 (run 49652616282) passed on e50d02249281cbf6fe0660b54f5a18880899f2e5:
- BFF tests: **28/28**;
- PostgreSQL integration tests: **21/21**;
- Issuer tests: **50/50**;
- locked restore and Release build;
- Markdown-link validation;
- issuer Docker image build.

The new tests cover cross-origin token endpoint rejection, ambiguous authority rejection, and oversized/duplicate/malformed Back-Channel Logout input. CI evidence validates the reviewed code paths, not the residual operational findings above.

PR #32 remains open and unmerged. No NuGet publication, deployment, production migration or RockPedia adoption is included.