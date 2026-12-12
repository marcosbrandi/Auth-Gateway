# OpenIddict .NET 11 Proof of Concept

**Status:** Isolated technical spike; RP-Initiated Logout and Back-Channel Logout implemented and CI-validated; non-production; no architectural decision accepted.
**Base:** `foundation/identity-architecture`
**Branch:** `poc/openiddict-dotnet11`
**Cost policy:** production-usable free/open-source dependencies only. No paid service, commercial license, or external identity provider account is required for the baseline spike.

## 1. Purpose

Prove that OpenIddict can implement the Auth-Gateway protocol requirements on the project's standard .NET 11 runtime without compromising the logical persistence model, the Auth-Gateway/Rockpedia contract, or the project's cost preference.

This spike is intentionally isolated. It must not be merged into the foundation branch until results are reviewed. It must not introduce production migrations, production secrets, real user data, or deployment changes.

> **Security warning (2026-12-12 audit):** this POC is for localhost only.
> The issuer refuses to start outside the Development environment, and its
> test login, seeded clients and development certificates must never be
> exposed beyond a trusted local machine. The Aspire AppHost publishes fixed
> HTTP ports 7001-7006 for the issuer/BFF containers; Aspire does not
> guarantee loopback-only binding for those published ports, so do not run
> the AppHost on a shared or untrusted network. Diagnostics endpoints are
> Development-only. POC credentials are public and must never be reused.

## 2. Fixed constraints

- .NET 11 — project standard.
- Use the newest stable .NET 11 SDK/runtime patch and stable compatible dependency versions available when the work is performed.
- Docker-first development, orchestrated with .NET Aspire.
- Use the newest stable Aspire release compatible with .NET 11; do not use preview/beta tooling as the baseline.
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

## 3. Verified tooling baseline (2026-12-05)

The following versions were checked against the official .NET release/download pages, Aspire release notes and NuGet package metadata on 2026-12-05. They are a dated baseline, not permanent pins: repeat the stable-version and security-advisory check before each implementation stage and update to newer stable compatible patches when available.

| Component | Version | Verification |
|---|---:|---|
| .NET SDK | 11.0.101 | .NET 11 servicing SDK (runtime 11.0.1), updated 2026-12-12 |
| .NET Aspire | 17.0.1 | Stable Aspire patch release, released 2026-12-04 |
| Aspire CLI | 17.0.1 | Stable local tool, pinned in `.config/dotnet-tools.json` |
| Aspire.Hosting.AppHost | 17.0.1 | Targets net10.0 and is NuGet-compatible with net11.0 |
| Aspire.Hosting.PostgreSQL | 17.0.1 | Targets net10.0 and is compatible with net11.0 |
| OpenIddict.AspNetCore | 7.10.1 | Stable release, compatible with net11.0; Apache-2.0 |
| Microsoft.AspNetCore.Authentication.OpenIdConnect | 11.0.1 | Stable ASP.NET Core 11 package |
| Microsoft.EntityFrameworkCore | 11.0.1 | Stable EF Core 11 package |
| Microsoft.AspNetCore.DataProtection.EntityFrameworkCore | 11.0.1 | Stable Data Protection EF Core provider |
| Npgsql.EntityFrameworkCore.PostgreSQL | 11.0.0 | Stable PostgreSQL provider compatible with EF Core 11 |

References:
- [.NET 11 downloads and SDK](https://dotnet.microsoft.com/en-us/download/dotnet/11.0)
- [.NET support policy](https://dotnet.microsoft.com/en-us/platform/support/policy)
- [Aspire 17.0.1 release notes](https://github.com/microsoft/aspire/releases)
- [Aspire.Cli 17.0.1](https://www.nuget.org/packages/Aspire.Cli/17.0.1)
- [Aspire.Hosting.AppHost 17.0.1](https://www.nuget.org/packages/Aspire.Hosting.AppHost/17.0.1)
- [Aspire.Hosting.PostgreSQL 17.0.1](https://www.nuget.org/packages/Aspire.Hosting.PostgreSQL/17.0.1)
- [OpenIddict.AspNetCore 7.10.1](https://www.nuget.org/packages/OpenIddict.AspNetCore/7.10.1)
- [OpenIddict releases](https://github.com/openiddict/openiddict-core/releases)
- [Microsoft.EntityFrameworkCore 11.0.0](https://www.nuget.org/packages/Microsoft.EntityFrameworkCore/11.0.0)
- [Microsoft.AspNetCore.DataProtection.EntityFrameworkCore 11.0.0](https://www.nuget.org/packages/Microsoft.AspNetCore.DataProtection.EntityFrameworkCore/11.0.0)
- [Npgsql.EntityFrameworkCore.PostgreSQL 11.0.0](https://www.nuget.org/packages/Npgsql.EntityFrameworkCore.PostgreSQL/11.0.0)
- [Microsoft.AspNetCore.Authentication.OpenIdConnect 11.0.0](https://www.nuget.org/packages/Microsoft.AspNetCore.Authentication.OpenIdConnect/11.0.0)
- [actions/checkout v7](https://github.com/actions/checkout/releases)
- [actions/setup-dotnet v6](https://github.com/actions/setup-dotnet/releases)
- [actions/upload-artifact v6](https://github.com/actions/upload-artifact/releases)

Aspire 17 declares .NET 10 as its minimum supported .NET version; the NuGet package metadata explicitly lists net11.0 as a compatible target. The application, API, test and AppHost projects must nevertheless target net11.0. This is not permission to introduce a net10 application project.

OpenIddict 8.x is still prerelease as of this check and is excluded from the stable baseline. OpenIddict 7.10.1 is the current stable candidate. The POC now exercises rolling refresh-token redemption, immediate replay rejection with zero reuse leeway, and authorization-family revocation; this is evidence for the isolated spike, not an accepted production business policy.

Before accepting any package update:
1. Prefer the newest stable release compatible with net11.0.
2. Check official release notes and security advisories, including transitive dependencies.
3. Check license and production runtime cost.
4. Restore and build using the .NET 11 SDK in the Docker/Aspire workflow.
5. Record the exact resolved package graph and test evidence.

## 4. Proposed solution shape

Use the existing product naming conventions:

- `AuthGateway.Api`: ASP.NET Core host, OpenIddict server endpoints and BFF endpoints.
- `AuthGateway.Blazor`: reusable UI component library; no protocol implementation in the component.
- The disposable implementation lives under `poc/openiddict-dotnet11/src/`; it is not the production application structure.
- The POC API and AppHost are separate projects, both targeting `net11.0`.
- Rockpedia consumer behavior is represented by an isolated test client/receiver in the POC, not by modifying Rockpedia production code.

Do not create a second permanent production host merely to make the spike convenient. Record any temporary harness separately from the intended production topology.

## 5. Current scaffold status

The initial executable scaffold has been committed:

- `global.json` selects the .NET 11 SDK baseline and disallows prerelease SDKs.
- `AuthGateway.Poc.Api` targets `net11.0`, configures OpenIddict 7.10.1 with its EF Core store and PostgreSQL provider, and exposes liveness/readiness endpoints.
- The initial authorization-code server scaffold requires PKCE S256, registers a public test client with an exact redirect URI, and uses a deterministic local-only test login protected by antiforgery validation.
- The test project targets .NET 11 and exercises discovery metadata, redirect URI rejection, mandatory PKCE and login CSRF/return-URL defenses against a PostgreSQL 18 CI service.
- The disposable POC database is created with `EnsureCreated`; this is not a production schema or migration strategy.
- The API's HTTP transport-security requirement is disabled only in the explicit Development environment so the local Aspire endpoint can be exercised without production certificates. This must never be carried into production.
- Its multi-stage Dockerfile builds with the official .NET 11 SDK image and runs on the official ASP.NET Core 11 image.
- `AuthGateway.Poc.AppHost` targets `net11.0`, uses Aspire 17.0.1, provisions PostgreSQL with a Docker volume, and starts the API and BFF as separate Docker resources. The public issuer is `http://localhost:7001/`; the BFF is exposed at `http://localhost:7002/`. Its development-only backchannel adapter rewrites server-to-server discovery, JWKS and token requests to the API container DNS name while preserving the public issuer in OIDC metadata. This adapter is restricted to Development and is not a production topology decision.
- `AuthGateway.Poc.Bff` is a separate relying-party BFF host. It uses a confidential OIDC client, Authorization Code + PKCE, a PostgreSQL-backed server-side ticket store, an opaque host-only session cookie, database-persisted ASP.NET Core Data Protection keys, and antiforgery-protected local logout.
- The BFF uses its own PostgreSQL database, separate from the issuer's OpenIddict database. Session handles are random 256-bit opaque values; only SHA-256 hashes are stored as lookup keys. Authentication tickets (including tokens) are protected with ASP.NET Core Data Protection before persistence.
- A PostgreSQL-backed refresh coordinator provides distributed single-flight, lease ownership, fencing generations and explicit handling for ambiguous token-endpoint outcomes. The isolated POC enables `offline_access` only through an explicit development setting and configures OpenIddict with zero refresh-token reuse leeway. The BFF exposes an antiforgery-protected `POST /bff/refresh` endpoint; refresh tokens are redeemed only by the server and the rotated successor is written to the protected ticket before the lease is completed.
- The BFF session database is initialized with `EnsureCreated` only inside this disposable POC. This is not a production schema, migration strategy or key-management recommendation. Production Data Protection keys require durable, separately protected storage and a tested backup/restore plan.
- Detailed design, state transitions, automated scenarios and known limitations: [BFF durable session and refresh coordination](docs/bff-persistence-and-refresh.md). The latest code review and remaining blockers are recorded in [BFF POC implementation review](docs/bff-poc-code-review.md).

**Validation status (2026-12-06):** Latest completed full validation [#204](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47681246550) passed all three jobs on exact commit `fd5ba08f6afb13059ff3cbd0206d175878c53153`: .NET 11 build, all 26 PostgreSQL-backed protocol/security tests and Aspire Docker smoke. The new concurrency test verifies that two independent dispatchers cannot claim or send the same pending outbox record concurrently; only one HTTP request is made, attempts remains 1 and the record is marked Delivered. The suite includes `Issuer_BackchannelLogoutDispatcher_RedeliversAfterProcessStopsBeforeAcknowledgement`, a deterministic test of dispatcher cancellation, lease expiry and retry of the same Logout Token after ambiguous acknowledgement, and `Issuer_BackchannelLogoutDispatcher_ClaimsOutboxItemOnlyOnceAcrossConcurrentWorkers`, which proves a single active lease prevents duplicate concurrent delivery. The Aspire smoke now runs two issuer API processes. Both share the same PostgreSQL database, AppHost-generated signing/encryption certificates and Data Protection key ring persisted in PostgreSQL under a common application name. It confirms both instances can decrypt the same issuer session cookie. It then kills the primary issuer after the BFF processes the Logout Token but before the issuer persists `delivered`; after lease expiry the replica claims the record, retries the same token ID, receives idempotent success and marks the shared outbox Delivered. The primary is restarted and both instances observe the same Delivered record. The same smoke now runs two BFF containers sharing the same session store and Data Protection keys. It initiates the browser OIDC login through the BFF replica; the browser is redirected to the primary issuer, while the replica redeems the authorization code through the issuer-replica Docker backchannel. The primary BFF then reads the session created by the replica, proving the shared opaque cookie and protected server-side ticket work in this direction too. This passed in #201 and was rerun in #202. CI #202 validates refresh-token redemption and rotation in both issuer directions: each issuer instance successfully redeems and rotates a token issued by the other. It kills the primary BFF during an ambiguous refresh after issuer rotation, waits for the lease to expire while the primary remains down, then has the surviving replica attempt refresh. The replica does not replay the consumed token; it invalidates the shared session and requires reauthentication. After the primary is restarted, it observes the replica's invalidation. This passed in #200. Earlier independent BFF continuity and networked OP-to-BFF delivery remain covered by [#175](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47651259951) and [#179](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47652267159). Workflow #203 failed only in the smoke helper's expected-URL comparison and credential-post target; #204 corrected both and passed. The fault-injection delay, authorization endpoint override and diagnostic endpoints are Development-only and enabled only in the disposable Aspire smoke.

The 26 test methods cover discovery/JWKS and BCL metadata; stable OP `sid` and client/session association; exact and cross-client redirect isolation; PKCE and authorization-code replay; login antiforgery and return-URL validation; ID Token issuer/audience/subject/nonce/expiry and RS256/JWKS validation; BFF confidential-client login; durable protected ticket storage; opaque host-only HttpOnly/Secure/SameSite=Lax cookies; session continuity across two independent BFF host instances sharing PostgreSQL and the Data Protection key ring; antiforgery-protected RP logout; refresh-token rotation through the BFF; zero-leeway replay rejection and successor-family revocation at the issuer; distributed lease single-flight; pre-dispatch lease recovery; post-dispatch ambiguous outcome requiring reauthentication; stale fencing rejection; logout racing refresh completion; idle sliding without extending absolute session lifetime; signed BCL Logout Token creation and delivery outbox; BFF token validation, replay/idempotency, session/client isolation and replay retention; excessive token-lifetime rejection; unknown signing-key retry behavior without state mutation; transient/permanent outbox response handling, token expiry, stale-lease fencing and single-claim delivery across concurrent dispatchers.

The POC's BFF persistence/refresh, RP-Initiated Logout and Back-Channel Logout flows are implemented and CI-validated. CI #202 validates interactive OIDC login initiated through the BFF replica, code redemption through the issuer-replica backchannel, shared session visibility from the primary BFF, bidirectional refresh-token redemption/rotation, issuer BCL failover and BFF failover to the surviving replica during ambiguous refresh. This does **not** mean the entire Auth-Gateway POC or production architecture is complete: Blazor WebAssembly integration, production schema/migrations, production Data Protection and signing-key protection/rotation/backup/restore, issuer grant-family isolation testing, real-browser Blazor integration, real-browser Blazor/browser integration, other untested crash boundaries remain open. CI #202 proves cross-instance OIDC token interoperability in both directions: both issuer instances redeem and rotate refresh tokens issued by the other. It also proves browser login initiated by the BFF replica where the replica redeems the code through its issuer-replica backchannel; BCL dispatcher failover and BFF failover during ambiguous refresh are validated. The PFXs are generated by the Development AppHost into the ignored `.aspire/issuer-certificates/` directory and mounted read-only. The issuer Data Protection key ring is persisted in PostgreSQL. Both are POC-only and do not define production key protection. OpenIddict development certificates are persisted across restarts but are not shared across instances ([OpenIddict documentation](https://documentation.openiddict.com/configuration/encryption-and-signing-credentials)). Networked OP-to-BFF delivery is covered by #175; shared session continuity/revocation across two BFF containers by #179/#202. Issuer BCL process-kill failover is covered by #191/#202; BFF process-kill failover through the surviving replica during ambiguous refresh is covered by #200/#202. Concurrent outbox single-claim is covered by #192. Cross-client BFF session lookup isolation is covered by the tests. Gate A and the broader POC gates remain open.

**Disposable test credentials:** `poc-user` / `poc-password`. These are hard-coded only in the isolated POC login handler; they are not production credentials and must never be reused or copied into the product.

The registered public test client is `rockpedia-poc`; the separate confidential BFF test client is `rockpedia-bff-poc`. Both are disposable POC registrations, not production client configuration. The BFF is a protocol test consumer only; it is not the RockPedia application or its final production BFF.

From this directory, the intended local startup sequence is:

```powershell
dotnet tool restore
dotnet tool run aspire -- run
```

Aspire must start PostgreSQL, the API container and the BFF container. The API health endpoint is `http://localhost:7001/health/live`; the BFF health endpoint is `http://localhost:7002/health/live`. Open `http://localhost:7002/bff/login` and confirm it redirects to the public issuer at `http://localhost:7001/connect/authorize` with `code_challenge_method=S256`. The BFF's internal backchannel calls must resolve through the API container DNS name.

## 6. Automated scaffold validation

The GitHub Actions workflow `.github/workflows/validate-openiddict-poc.yml` restores the pinned Aspire CLI, builds the AppHost with .NET 11, builds the API and BFF Docker images, runs the protocol/security integration suite against two disposable PostgreSQL 18 databases (issuer and BFF), and starts the full Aspire container topology for a runtime smoke test. It uses the current Node 24-compatible major releases `actions/checkout@v7`, `actions/setup-dotnet@v6` and `actions/upload-artifact@v6`. The protocol tests host the API with `WebApplicationFactory`; they do not start the API Docker image or Aspire AppHost. The separate smoke job verifies the real API/BFF containers, liveness endpoints and public OIDC redirect authority. A successful workflow therefore proves only the explicitly automated cases; it does not complete all Stage A checks or any of stages B-F.

### Running the automated protocol tests

CI starts one disposable PostgreSQL 18 service and creates two isolated databases: `authgateway_poc_tests` (issuer) and `authgateway_bff_poc_tests` (BFF). For a local run, start the Aspire AppHost first and set both `AUTHGATEWAY_POC_TEST_CONNECTION` (issuer database) and `AUTHGATEWAY_BFF_TEST_CONNECTION` (separate BFF database) to their disposable POC connection strings; never point this test suite at production or a database containing real user data.

From `poc/openiddict-dotnet11`:

```powershell
$env:AUTHGATEWAY_POC_TEST_CONNECTION = "<Aspire issuer POC PostgreSQL connection string>"
$env:AUTHGATEWAY_BFF_TEST_CONNECTION = "<Aspire BFF POC PostgreSQL connection string>"
dotnet test --project tests/AuthGateway.Poc.Tests/AuthGateway.Poc.Tests.csproj --configuration Release --results-directory TestResults --report-trx
```

The fallback connection strings are intended only for isolated CI PostgreSQL databases. The local Aspire issuer and BFF databases may use dynamically assigned host ports, so supply both actual connection strings explicitly. The BFF database is a separate consumer-owned database and must not be replaced with the issuer database.

## 7. Test stages and gates

### Stage A — Protocol baseline

- OpenID Provider discovery document and signing keys.
- Authorization Code flow with PKCE S256.
- Exact redirect URI validation.
- state and nonce validation.
- ID Token validation, issuer, audience, expiry and signature.
- Stable central `sub`.
- Distinct client registrations and independent policy checks.
- Negative tests for invalid redirect, missing/invalid PKCE, replayed code and wrong audience.

**Current evidence:** run #99 passed the 15-test PostgreSQL-backed protocol/security suite. It covers discovery/JWKS, exact and cross-client redirect isolation, mandatory PKCE, authorization-code replay, ID Token signature and claim validation, wrong-audience/expired-token rejection, BFF login and server-side token custody, refresh rotation/replay, and the durable session/refresh lifecycle.

**Gate A:** not yet passed. Blazor WebAssembly browser integration remains open. RP-Initiated Logout is covered by CI #125; Back-Channel Logout is implemented and validated in CI #167/#168/#170; actual networked multi-container OP-to-BFF delivery and persisted session revocation passed CI #175. CI #179 additionally verifies shared session continuity and revocation across two independent BFF containers. Process-crash, issuer-replica and operational gates remain open. No implicit/hybrid flow or browser-held client secret/token is introduced.

### Stage B — BFF and Blazor WebAssembly

- Backend owns authorization redirect, callback, confidential-client authentication and token cache.
- Browser receives only a Secure, HttpOnly, host-only cookie.
- Blazor WebAssembly calls same-origin endpoints using supported .NET 11 HttpClient browser credential options.
- No access token, refresh token or client secret appears in browser storage, URL, rendered state or logs.
- CSRF defense for state-changing cookie-authenticated requests.
- Cookie rotation and logout behavior tested.

**Gate B:** end-to-end browser flow works without custom JavaScript and tokens remain server-side.

### Stage C — Persistence and lifecycle mapping

**Current evidence:** the BFF consumer session store, protected server-side ticket, separate PostgreSQL database and persisted Data Protection key ring are implemented and tested in the isolated POC. This does not define the final production schema or complete the mapping of all issuer-side business aggregates.

- Use temporary POC storage; do not create final production schema.
- Map library protocol artifacts separately from Auth-Gateway business aggregates.
- Demonstrate association between authorization/token artifacts and client, Account, OP session (`sid`) and grant context.
- Demonstrate atomic one-time authorization-code redemption.
- Demonstrate account/client/session/grant revocation boundaries.
- Verify custom store seams and transaction boundaries before selecting a production persistence approach.

**Gate C:** library storage does not force duplication or collapse of Account, ExternalIdentity, OpSession, ClientAssignment, UserConsent and ClientGrant.

### Stage D — Refresh-token behavior

**Current evidence:** run #99 verifies a real BFF refresh-token exchange, successor-token persistence, immediate replay rejection with zero reuse leeway, authorization-family revocation, distributed lease coordination, fencing, ambiguous-outcome reauthentication, and logout racing refresh completion. The BFF requires a rotated successor and never retries a refresh token after an ambiguous dispatched request.

**Gate D remains open** pending cross-client family-isolation tests and an OS-process crash/failover exercise against multiple actual BFF processes. CI #179 now verifies two independent BFF containers can read and revoke the same persisted session, but it does not kill/restart a process during an in-flight refresh request.

- Configure rotation explicitly.
- Test sequential rotation, replay of consumed token, concurrent requests, concurrent revocation and lost response.
- Record the exact revocation scope after replay.
- Confirm one client's replay cannot revoke another client's unrelated grant/session.
- Test server-side synchronization assumptions; do not assume in-memory locking is sufficient.

**Gate D:** behavior is deterministic and compatible with the proposed RefreshTokenFamily boundary, or the mismatch is documented as a blocker.

### Stage E — Back-Channel Logout

**Current evidence:** OP-to-client Back-Channel Logout is implemented in the isolated POC and CI-validated in [#167](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47648556427), [#168](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47648960672), [#170](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47649548747), [#175](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47651259951) and [#179](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47652267159). CI #175 validates networked issuer-to-BFF delivery; #179 verifies that two BFF containers share the session and observe its revocation. RP-Initiated Logout is a separate flow, validated in #125.

- Verify whether OpenIddict exposes supported extension points sufficient for OP-side BCL.
- Implement only standards-based Logout Token generation and delivery in the spike if extension points are viable.
- Discovery metadata advertises BCL endpoint only when actually implemented.
- Validate signature, issuer, audience, `iat`, `jti`, `events`, and `sid`/ `sub` requirements.
- One Logout Token per receiving client with that client's audience.
- Durable outbox, retry, acknowledgement after durable consumer invalidation and idempotent replay.
- Test unavailable consumer, duplicate delivery, expired/invalid token and cross-client audience rejection.
- Do not confuse browser RP-Initiated Logout with server-to-server BCL.

**Gate E remains open for production consideration:** the POC uses application-owned BCL behavior around OpenIddict without unsupported internals or brittle reflection. The passing CI evidence now covers networked issuer-to-BFF delivery and two-container BFF session continuity/revocation. It does not cover process-kill recovery, multiple issuer replicas, BFF process termination during active requests, governed callback registration/SSRF protection, production key rotation, retention/observability or production persistence. Complete those gates before treating BCL as production-supported.

### Stage F — Rockpedia consumer contract

- Simulate a Rockpedia OIDC client with its own cookie/local session.
- Map central `(issuer, sub)` and `sid` to local sessions.
- Validate BCL and invalidate only sessions belonging to the receiving client and matching the event.
- Persist replay/idempotency state locally.
- Do not copy central Account, ExternalIdentity, ClientGrant or consent records into Rockpedia.

**Gate F:** consumer invalidation is durable, idempotent and isolated from other clients.

## 8. Required evidence

For each stage, record:

- Test case and expected result.
- Actual result and test output.
- Package name/version/license.
- Whether the behavior uses documented public APIs or custom code.
- Persistence and concurrency assumptions.
- Security implications and unresolved issues.
- Whether the result is pass, fail or blocked.

A stage is not marked passed from code inspection alone; execute the test and retain its output.

## 9. Explicit non-goals

- No production schema or migrations.
- No production OAuth provider credentials.
- No production secrets, keys or certificates.
- No deployment, DNS, TLS or CI/CD changes.
- No changes to the existing Auth-Gateway or Rockpedia foundation branches.
- No accepted ADR or final library selection.
- No paid Duende or BFF dependency.
- No AI-Gateway work.

## 10. Exit criteria

The spike is complete when all stages are tested or explicitly blocked, evidence is recorded, package/license inventory is complete, and a recommendation is written comparing:

1. OpenIddict with supported extensions and Auth-Gateway-owned BCL.
2. Another production-usable free/open-source option if OpenIddict fails a mandatory gate.
3. The cost and maintenance impact of owning any protocol extension.

The result must not silently convert a POC implementation into production architecture. Owner review is required before merge, package adoption or schema design.


## 8. RP-Initiated Logout POC (2026-12-05)

The isolated POC now exercises RP-Initiated Logout end to end:

- OpenIddict discovery advertises the OP `end_session_endpoint` at `/connect/logout`.
- The issuer validates the logout request and only permits registered post-logout redirect URIs; the disposable BFF client registers its exact callback URI.
- The BFF exposes an authenticated, antiforgery-protected `POST /bff/logout/oidc` endpoint. It obtains the previously validated ID Token from the server-side ticket, revokes the local BFF session first, clears the local cookie, and then delegates redirect/state handling to the OIDC middleware.
- The OP clears its issuer cookie and returns to the registered BFF signed-out callback. The test verifies state/callback handling and that the browser remains signed out.
- The RP-Initiated Logout integration test also verifies antiforgery rejection and invalid/unregistered post-logout URI rejection. The protocol permits client identification through `id_token_hint`; the test does not incorrectly require a separate `client_id` parameter.

**Validation:** workflow [#125](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47575150381) passed on commit `a3e37700d02ba263ed91840b5d8f81c63b8bb997`: AppHost build, API and BFF Docker builds, PostgreSQL-backed protocol/security tests, and Aspire runtime smoke all succeeded.

**Scope limits:** this proves the RP-Initiated Logout path in the disposable POC only. Back-Channel Logout is implemented separately in the POC (see the next section), but this RP flow does not prove production-grade global OP session management, refresh-token revocation on logout, production callback/state persistence policy or production key management. It does not complete Gate A or authorize package extraction, ADR acceptance, merge or deployment.


## 9. Back-Channel Logout POC (2026-12-06)

OpenIddict 7.10.1 does not provide a complete Back-Channel Logout implementation. The POC therefore owns the issuer and consumer behavior using documented application-level integration around OpenIddict; no OpenIddict internals, reflection or package fork are used.

### Issuer

- Stable OP `sid` is created for the authenticated session and included in ID Tokens.
- OP session and per-client session associations are persisted, including the configured Back-Channel Logout URI.
- Discovery advertises `backchannel_logout_supported` and `backchannel_logout_session_supported`.
- The issuer creates signed Logout Tokens with `iss`, client-specific `aud`, `iat`, `exp`, `jti`, `sub`, `sid` and the required event; `typ=logout+jwt` and RS256 are enforced.
- Logout Token delivery is persisted in an outbox before dispatch. Delivery uses a bounded retry schedule, a stable token/JTI, expiry handling, lease IDs/fencing and terminal handling for non-transient responses.
- The named HTTP client disables automatic redirects so the token is never forwarded to a redirect destination.

### Consumer BFF

- `POST /bff/backchannel-logout` accepts the server-to-server `logout_token` form parameter.
- Validation checks trusted issuer metadata/JWKS, RS256, token type, issuer, exact client audience, `iat`, `exp`, bounded token lifetime, required event, absence of `nonce`, and presence of `sid` or `sub`.
- An unknown signing key returns retryable `503` and requests discovery refresh; the token does not consume a replay key or mutate sessions.
- Replay protection is durable and keyed by issuer/client/JTI. Valid duplicate tokens return idempotent success.
- Session revocation is scoped to the receiving issuer/client and matching OP `sid`/subject. Protected tickets are cleared and refresh-coordination state is invalidated atomically.

### Validation

Workflow [#170](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47649548747) passed all three jobs on commit `7d3136274e8b4dba9fc23efd554a8816c247c3e4`: AppHost/API/BFF build, PostgreSQL-backed protocol/security suite (24 passed, 0 failed), and Aspire runtime smoke. The tests include discovery flags, issuer token creation, BFF validation, cross-client/session isolation, replay/retention, excessive lifetime rejection, unknown signing key retry without state mutation, outbox retry/permanent failure/expiry and lease fencing.

The OP logout integration test reads the persisted outbox token and posts it to the in-memory BFF test host; outbox delivery is also tested with a controlled HTTP handler. In addition, CI #175 verifies the actual outbox dispatcher-to-BFF HTTP delivery across separate API and BFF containers. CI #179 verifies that two independent BFF containers sharing the consumer database and Data Protection key ring can read the same opaque browser session and both observe its revocation. This does not prove process-kill recovery or multiple issuer replicas.

### Remaining production gates

- Real outbox delivery over HTTP to a separate BFF process/container.
- OS-process termination and restart at each delivery/commit/acknowledgement boundary.
- Multiple issuer and BFF replicas sharing their own durable stores.
- Client registration governance and HTTPS/DNS/IP/SSRF restrictions for callback URLs.
- Signing-key rollover with overlapping JWKS keys; production key protection, rotation, backup and restore.
- Production schema/migrations, outbox/replay retention and deletion, dead-letter operations, metrics and alerting.
- Rate limits/resource controls and full OIDC BCL conformance including `sid`-only and `sub`-only cases.

**Gate E is not marked passed for production.** This evidence does not authorize package publication, production migration, merge, deployment or ADR acceptance.


## 10. Blazor WebAssembly browser proof — Gate B in progress

A disposable Blazor WebAssembly client is now hosted by the same BFF origin under `src/AuthGateway.Poc.Bff/Client/`. It uses relative same-origin requests with the supported `BrowserRequestCredentials.Include` API. The application is C#/.NET only; it does not introduce custom JavaScript. The BFF exposes `GET /bff/browser/session`, a minimal anonymous-safe session DTO with `Cache-Control: no-store`; the existing diagnostic `/bff/session` remains protected.

The BFF login endpoint accepts only a local return path. Existing callers retain the default `/bff/session`; the Blazor client returns to `/`. The BFF session cookie is always marked Secure, HttpOnly and SameSite=Lax, with no Domain attribute.

The separate `tests/AuthGateway.Poc.BrowserTests` project uses MSTest and Playwright .NET 1.65.2. Workflow #211 first exposed a nested-project compile collision (CS8802); commit `345ed250c384c712c1402aab67be07e7caa30e3a` isolated the client sources. Workflow #212 passed all 26 protocol/security tests and both Docker builds, then exposed a Playwright `SameSiteAttribute` enum assertion; commit `617317f8551bb1a3ae35aa15fa684771de4fddd6` fixed it. Workflow [#213](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47686348813) then passed the builds, protocol tests, browser harness compilation and Chromium installation, but the existing Python smoke failed because Python's HTTP cookie jar does not send a Secure cookie over HTTP localhost. The failure came from applying Secure cookies to the regular Development BFF hosts before the Python smoke completed.

Commit [`8184b37b1b2e46e7ef0b466c04d1bf5d95008774`](https://github.com/marcosbrandi/Auth-Gateway/commit/8184b37b1b2e46e7ef0b466c04d1bf5d95008774) separates the test contexts: the primary and replica retain Development/SameAsRequest for the Python smoke, production remains Secure/Always, and a dedicated `authgateway-browser-bff` on `http://localhost:7006` forces Secure cookies for Chromium. That host uses the primary issuer (`http://localhost:7001`) and shares the BFF session database/key ring. Its resource name is intentionally outside the Python crash-test container prefix.

Workflow #214 was cancelled after the callback-registration follow-up. Commit [8785484](https://github.com/marcosbrandi/Auth-Gateway/commit/878548488a870ca08034655ef0121fb76680c799) adds `http://localhost:7006/signin-oidc` and the sign-out callback; workflow [#215](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47687111851) is running. Its AppHost build, API/BFF Docker builds, 26 protocol/security tests, browser harness build and Chromium installation have passed; the combined Aspire/Python/Chromium smoke is still in progress. **Validation is pending:** the complete Python smoke and real Chromium test must both pass; no browser integration pass is claimed yet. Gate B must remain open until the complete build, protocol/security tests, Aspire smoke and real Chromium test pass and the browser logs are reviewed. This disposable proof does not approve a production domain topology, reusable package, merge, deployment or ADR.
