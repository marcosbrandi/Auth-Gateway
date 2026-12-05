# OpenIddict .NET 11 Proof of Concept

**Status:** Isolated technical spike; non-production; no architectural decision accepted.
**Base:** `foundation/identity-architecture`
**Branch:** `poc/openiddict-dotnet11`
**Cost policy:** production-usable free/open-source dependencies only. No paid service, commercial license, or external identity provider account is required for the baseline spike.

## 1. Purpose

Prove that OpenIddict can implement the Auth-Gateway protocol requirements on the project's standard .NET 11 runtime without compromising the logical persistence model, the Auth-Gateway/Rockpedia contract, or the project's cost preference.

This spike is intentionally isolated. It must not be merged into the foundation branch until results are reviewed. It must not introduce production migrations, production secrets, real user data, or deployment changes.

## 2. Fixed constraints

- .NET 11 — project standard.
- Docker-first development, orchestrated with .NET Aspire.
- C# only; no custom JavaScript.
- Blazor WebAssembly remains the UI runtime.
- Browser authentication uses a same-origin BFF and Secure/HttpOnly cookie.
- Access and refresh tokens remain server-side.
- Authorization Code + PKCE S256.
- Local deterministic test identity provider; no paid provider or account.
- Local database/container only; no production database or migration.
- Open-source dependencies with no production runtime license fee.
- Keep the POC small and disposable; no premature production abstractions.
- Verify package compatibility, support status and security advisories for .NET 11 at implementation time; do not downgrade the project runtime to accommodate an outdated dependency.

## 3. Proposed solution shape

Use the existing product naming conventions:

- `AuthGateway.Api`: ASP.NET Core host, OpenIddict server endpoints and BFF endpoints.
- `AuthGateway.Blazor`: reusable UI component library; no protocol implementation in the component.
- A disposable POC host/test harness may be added under a clearly named `poc/` folder if the existing repository has no source projects yet.
- Rockpedia consumer behavior is represented by an isolated test client/receiver in the POC, not by modifying Rockpedia production code.

Do not create a second permanent production host merely to make the spike convenient. Record any temporary harness separately from the intended production topology.

## 4. Test stages and gates

### Stage A — Protocol baseline

- OpenID Provider discovery document and signing keys.
- Authorization Code flow with PKCE S256.
- Exact redirect URI validation.
- state and nonce validation.
- ID Token validation, issuer, audience, expiry and signature.
- Stable central `sub`.
- Distinct client registrations and independent policy checks.
- Negative tests for invalid redirect, missing/invalid PKCE, replayed code and wrong audience.

**Gate A:** protocol tests pass; no implicit/hybrid flow or browser-held client secret/token.

### Stage B — BFF and Blazor WebAssembly

- Backend owns authorization redirect, callback, confidential-client authentication and token cache.
- Browser receives only a Secure, HttpOnly, host-only cookie.
- Blazor WebAssembly calls same-origin endpoints using supported .NET 11 HttpClient browser credential options.
- No access token, refresh token or client secret appears in browser storage, URL, rendered state or logs.
- CSRF defense for state-changing cookie-authenticated requests.
- Cookie rotation and logout behavior tested.

**Gate B:** end-to-end browser flow works without custom JavaScript and tokens remain server-side.

### Stage C — Persistence and lifecycle mapping

- Use temporary POC storage; do not create final production schema.
- Map library protocol artifacts separately from Auth-Gateway business aggregates.
- Demonstrate association between authorization/token artifacts and client, Account, OP session (`sid`) and grant context.
- Demonstrate atomic one-time authorization-code redemption.
- Demonstrate account/client/session/grant revocation boundaries.
- Verify custom store seams and transaction boundaries before selecting a production persistence approach.

**Gate C:** library storage does not force duplication or collapse of Account, ExternalIdentity, OpSession, ClientAssignment, UserConsent and ClientGrant.

### Stage D — Refresh-token behavior

- Configure rotation explicitly.
- Test sequential rotation, replay of consumed token, concurrent requests, concurrent revocation and lost response.
- Record the exact revocation scope after replay.
- Confirm one client's replay cannot revoke another client's unrelated grant/session.
- Test server-side synchronization assumptions; do not assume in-memory locking is sufficient.

**Gate D:** behavior is deterministic and compatible with the proposed RefreshTokenFamily boundary, or the mismatch is documented as a blocker.

### Stage E — Back-Channel Logout

- Verify whether OpenIddict exposes supported extension points sufficient for OP-side BCL.
- Implement only standards-based Logout Token generation and delivery in the spike if extension points are viable.
- Discovery metadata advertises BCL endpoint only when actually implemented.
- Validate signature, issuer, audience, `iat`, `jti`, `events`, and `sid`/ `sub` requirements.
- One Logout Token per receiving client with that client's audience.
- Durable outbox, retry, acknowledgement after durable consumer invalidation and idempotent replay.
- Test unavailable consumer, duplicate delivery, expired/invalid token and cross-client audience rejection.
- Do not confuse browser RP-Initiated Logout with server-to-server BCL.

**Gate E:** no unsupported library internals or brittle reflection/patching. If clean BCL implementation is not feasible, mark OpenIddict as failing this gate and assess free alternatives before proposing paid software.

### Stage F — Rockpedia consumer contract

- Simulate a Rockpedia OIDC client with its own cookie/local session.
- Map central `(issuer, sub)` and `sid` to local sessions.
- Validate BCL and invalidate only sessions belonging to the receiving client and matching the event.
- Persist replay/idempotency state locally.
- Do not copy central Account, ExternalIdentity, ClientGrant or consent records into Rockpedia.

**Gate F:** consumer invalidation is durable, idempotent and isolated from other clients.

## 5. Required evidence

For each stage, record:

- Test case and expected result.
- Actual result and test output.
- Package name/version/license.
- Whether the behavior uses documented public APIs or custom code.
- Persistence and concurrency assumptions.
- Security implications and unresolved issues.
- Whether the result is pass, fail or blocked.

A stage is not marked passed from code inspection alone; execute the test and retain its output.

## 6. Explicit non-goals

- No production schema or migrations.
- No production OAuth provider credentials.
- No production secrets, keys or certificates.
- No deployment, DNS, TLS or CI/CD changes.
- No changes to the existing Auth-Gateway or Rockpedia foundation branches.
- No accepted ADR or final library selection.
- No paid Duende or BFF dependency.
- No AI-Gateway work.

## 7. Exit criteria

The spike is complete when all stages are tested or explicitly blocked, evidence is recorded, package/license inventory is complete, and a recommendation is written comparing:

1. OpenIddict with supported extensions and Auth-Gateway-owned BCL.
2. Another production-usable free/open-source option if OpenIddict fails a mandatory gate.
3. The cost and maintenance impact of owning any protocol extension.

The result must not silently convert a POC implementation into production architecture. Owner review is required before merge, package adoption or schema design.
