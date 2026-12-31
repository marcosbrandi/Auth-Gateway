# Reusable Consumer Integration — BFF Libraries and Templates

**Status:** Package-boundary and integration principles decided by the owner on 2026-12-12 (item 10, 10A–10F); after the compiled consumer sample (CI #239 green on POC SHA `3210693a`) the owner froze **only the hook signatures** (see the [public API contract](bff-public-api-contract.md), section 12.4). The BFF runtime and EF durable store are integrated; options, DTO, registration and routes remain unfrozen, and package publication/templates/components remain unapproved gates. Browser pattern decided by the owner on 2026-12-12: confidential BFF standard; SPA only if credentialed via the Auth-Gateway UI, with admin block (see below).
**Applies to:** Auth-Gateway and independent consuming applications.
**Runtime baseline:** .NET 11, ASP.NET Core, Docker + .NET Aspire for DEV.

## 1. Goal

Provide a repeatable, secure default for browser-based applications consuming Auth-Gateway, without requiring each application team to reimplement OIDC callbacks, token custody, browser sessions, CSRF defenses, logout and token renewal.

The reusable unit is the server-side integration library. Each consuming application still owns and runs its own BFF instance, configuration, session store, cryptographic keys, local authorization and business APIs.

The libraries share implementation code; they do not create a shared BFF service and do not share cookies, sessions, tokens, databases or client credentials between applications.

## 1.1 Browser pattern and SPA credentialing (owner decision, 2026-12-12)

The confidential consumer-owned BFF is the standard browser pattern. A browser SPA (public) client is not a free alternative: it may exist only if registered and credentialed through the Auth-Gateway's own client registration/credentialing UI, and an administrator can block a credentialed SPA client, revoking its access. An SPA without credentialing does not authenticate. Minimum derived requirements: an active/blocked client state, issuer-side enforcement for authorization and refresh, and an audit trail of credentialing and blocking. Building that UI is future implementation, not authorized by this decision; fine-grained SPA conditions (token storage, refresh persistence, scopes, topology, token-mediating backend) remain Proposed/gated for the following queue items (client registration/credentialing flow decided in item 5, 2026-12-12). See [Browser Client Integration](browser-client-integration.md).

## 2. Naming

The consumer-facing template package is **`AuthGateway.Templates`**, not `AuthGateway.Bff.Templates`.

A consumer starts from the Auth-Gateway ecosystem template and does not need to know that the server-side integration uses the BFF pattern. BFF is an implementation detail of the generated server architecture, not a product concept that every consumer must understand.

Package family (boundary decided by the owner, 10A; exact APIs pending sample):

| Package | Responsibility | Status |
|---|---|---|
| `AuthGateway.Bff` | ASP.NET Core BFF integration: OIDC challenge/callback, cookie session, token custody, standard endpoints and security defaults | Boundary decided (10A); API pending sample |
| `AuthGateway.Bff.EntityFrameworkCore` | EF Core persistence adapter for server-side sessions/tickets and lifecycle data | Boundary decided (10A); API pending sample |
| `AuthGateway.Templates` | .NET project templates for new Auth-Gateway consumers | Boundary decided (10A); API pending sample |
| `AuthGateway.Blazor` | Separate optional Razor Class Library for the Auth-Gateway provider-selection/sign-in UI component | Existing architectural proposal; not the BFF runtime |

Keep the first release deliberately small (owner decision 10A): no `.Core`/`.Abstractions`/`.AspNetCore` split in the first iteration; revisit only if a real second host or implementation demonstrates that the separation is useful. Do not create a generic abstraction for every internal class.

The EF Core package is an optional persistence adapter, not a requirement that every consumer use EF Core. A different durable store can be added later through a demonstrated extension point. In-memory storage is allowed only for tests and disposable local experiments, never as the production default.

## 3. Runtime architecture

Each consumer owns a topology similar to:

```text
Browser
  |
  | same-origin HTTP + opaque session cookie
  v
Consumer.Bff
  |-- serves the consumer's Blazor WASM static assets (when selected)
  |-- uses AuthGateway.Bff
  |-- persists this consumer's sessions/tickets
  |
  | server-to-server OIDC / access-token calls
  +----------------------> Auth-Gateway
  |
  | authenticated application requests
  +----------------------> Consumer.Api (when separate)
```

The BFF may host the static Blazor WebAssembly assets so the browser and BFF share one origin. The consumer API may be a separate container/service, but authenticated browser calls should pass through explicit BFF endpoints or narrowly defined proxy routes. The BFF must not become a generic open proxy.

A BFF is not mandatory for every client type. Native applications and non-browser service clients follow their own approved OAuth/OIDC client profiles. The template should generate only supported combinations and must not imply that a browser BFF is appropriate for MAUI or machine-to-machine authentication.

## 4. Package responsibilities

### `AuthGateway.Bff`

Owns the reusable ASP.NET Core integration and secure defaults:

- Bind and validate consumer configuration (Authority, ClientId, callback paths, scopes and approved client-authentication configuration).
- Use OIDC Authorization Code + PKCE and confidential-client authentication where required by the registered client profile.
- Handle challenge, correlation/state, callback and code redemption on the server.
- Keep access and refresh tokens exclusively in server-side storage.
- Issue an opaque, host-only, Secure, HttpOnly browser session cookie; do not serialize OAuth tokens into the browser cookie.
- Expose a minimal session endpoint/contract that returns only the information the UI needs.
- Provide explicit login, logout and session operations.
- Apply antiforgery protection to state-changing cookie-authenticated operations.
- Provide token acquisition/renewal and revocation integration behind server-side services.
- Validate Back-Channel Logout tokens and map them only to sessions owned by the receiving consumer/client.
- Provide health/diagnostic integration without disclosing secrets or tokens.
- Fail startup when required production settings or durable persistence are missing.

The package offers a small registration/composition API and endpoint mapping API (login/session/csrf/logout, owner decision 10B), with fail-closed configuration (10C) and narrow extensibility — raw framework options are not the primary API and no hook disables PKCE, state, nonce, issuer/audience validation, secure cookie or antiforgery (10D). Hook method names and signatures are frozen (public API contract, section 12.4); the remaining method names and signatures stay pending the browser linking-callback proof and the durable session store.

### `AuthGateway.Bff.EntityFrameworkCore`

Provides a durable implementation for server-side session/ticket persistence:

- Store opaque session identifiers and protected ticket/token payloads.
- Associate every record with the registered consumer client and local session identity.
- Enforce expiration, revocation and one-time/idempotent processing requirements.
- Support atomic updates needed for refresh-token rotation and Back-Channel Logout.
- Provide indexes and cleanup mechanisms for expired/revoked records.
- Never store plaintext client secrets or plaintext token payloads.
- Use ASP.NET Core Data Protection with an explicitly managed, durable key ring; key persistence and encryption-at-rest are separate concerns and both must be addressed.
- Do not create or own Auth-Gateway's Account, ExternalIdentity, ClientGrant or central identity tables.

Persistence schema and transaction/concurrency behavior must be tested before the package is treated as production-ready. A successful local POC is not evidence that distributed concurrency or refresh-token replay handling is correct.

### `AuthGateway.Templates`

Provides `dotnet new` templates with consumer-oriented names.

Proposed initial command:

```powershell
dotnet new install AuthGateway.Templates
dotnet new authgateway --name MyApplication --ui blazor
```

The command and option names are illustrative until the template is implemented and tested.

The initial template should generate:

- A consumer-owned ASP.NET Core BFF host referencing the reusable packages.
- An optional Blazor WebAssembly UI configured to call same-origin BFF endpoints with browser credentials.
- An optional consumer API only when requested; do not force every application to have a separate API project.
- A .NET Aspire AppHost that runs application and infrastructure workloads in Docker containers for DEV.
- Configuration examples containing public Authority and ClientId values only; no real client secret, production key or credential.
- Automated tests for unauthenticated challenge, callback/session behavior, cookie flags, CSRF, logout, token non-disclosure and client isolation.
- A README explaining Auth-Gateway client registration, redirect URI setup, local configuration and which values must be supplied by the application owner.

The template should expose consumer-level choices such as UI type and whether a separate API is needed. It should not expose internal BFF implementation choices as mandatory user decisions.

Future templates may support other technologies, but should be added only when there is a tested and maintainable integration path.

## 5. Consumer responsibilities

The generated application remains responsible for:

- Its registered Auth-Gateway client ID and approved server-side client authentication.
- Authority, exact callback/logout URLs, scopes and audience configuration supplied by the client registration.
- Its local user profile, roles, permissions and business authorization.
- Its own APIs, resource ownership checks and business endpoints.
- Its own database and migrations.
- Its own session persistence resources and Data Protection key lifecycle.
- Its own origin/domain topology and operational controls.

The consumer may narrow the provider list shown by its UI, but cannot expand the provider allowlist enforced by Auth-Gateway. Provider selection is not authorization.

## 6. Isolation and security invariants

1. One BFF deployment and session boundary per consuming application.
2. No shared browser cookie, session table, ticket store or token cache across consumers.
3. Every server-side session/token record is bound to the receiving consumer's registered client.
4. The browser receives only an opaque session cookie and minimal session metadata; never an access token, refresh token, ID token or client secret.
5. Cookies are host-only, Secure, HttpOnly and use an explicitly chosen SameSite policy compatible with the approved topology.
6. SameSite is not a substitute for antiforgery protection. State-changing cookie-authenticated requests require CSRF defenses.
7. No arbitrary URL forwarding or open proxy behavior.
8. API authorization and resource ownership checks remain in the consumer API; an authenticated BFF session is not blanket authorization.
9. Logout, refresh-token replay and Back-Channel Logout affect only the receiving consumer's sessions/grants.
10. Tokens, authorization codes, cookies, client secrets and Data Protection keys never appear in logs or client-visible diagnostics.
11. Production mode fails closed if durable session storage, key persistence or required security configuration is absent.
12. In-memory ticket/session stores and development credentials are test-only.

The BFF reduces browser token exposure but does not eliminate XSS, CSRF, session riding, compromised dependencies or authorization bugs. The consumer must still apply CSP, secure dependency practices, output encoding, rate limits and server-side authorization.

## 7. Configuration contract

The consumer configuration should be small and contain only settings appropriate to its trust boundary. Illustrative shape:

```json
{
  "AuthGateway": {
    "Authority": "https://identity.example.invalid",
    "ClientId": "my-application",
    "CallbackPath": "/signin-oidc",
    "SignedOutCallbackPath": "/signout-callback-oidc",
    "Scopes": [ "openid", "profile" ]
  }
}
```

This is a proposed shape, not a committed options contract. Client secrets and private keys must be supplied through the consumer's server-side secret/configuration mechanism and must never be included in Blazor WASM configuration, source control or generated public appsettings files.

## 8. Relationship with `AuthGateway.Blazor`

`AuthGateway.Blazor` and `AuthGateway.Bff` solve different problems:

- `AuthGateway.Blazor` is an optional presentation component for provider selection/sign-in UI.
- `AuthGateway.Bff` is server-side authentication/session/token infrastructure.

A Blazor component must not contain client secrets or manage OAuth tokens. In a BFF topology it should call the consumer's same-origin BFF endpoints; the BFF performs the OIDC protocol. The component must not introduce a second independent browser OIDC client.

A consumer may also use Auth-Gateway-hosted login and omit the Blazor component entirely.

## 9. Delivery sequence and validation gates

1. Complete the isolated protocol/BFF POC and review its public API usage, security assumptions and remaining protocol gates.
2. Extract the smallest reusable ASP.NET Core BFF implementation without copying POC-only credentials, in-memory stores or development authority rewriting.
3. Define and test the durable ticket/session persistence contract, including refresh rotation, concurrency, revocation and cleanup.
4. Add Blazor WASM same-origin integration and prove that no OAuth token or client secret reaches browser storage, URLs, rendered state or logs.
5. Add Back-Channel Logout validation and consumer-local session invalidation with replay/idempotency tests.
6. Build a consumer reference implementation using the packages, then create `AuthGateway.Templates` from that proven reference.
7. Validate generated output in clean Docker + Aspire environments and test package version compatibility with the .NET 11 baseline.
8. Publish packages only after API review, license/security inventory, automated tests and explicit owner approval.

Do not treat the current disposable POC BFF as a production-ready package. Its in-memory ticket store, hard-coded client secret, local test identity and development-only backchannel routing must not be copied into a released implementation.

## 10. Decisions still open

Principles 10A–10F are decided (package boundary, minimal endpoints/DTO, fail-closed configuration, narrow extensibility, same-origin Blazor topology, hook invariants). Still open:

- Non-hook public API signatures (options, DTO, registration, routes), pending the browser linking-callback proof and the durable session store. Hook signatures are frozen.
- Exact ticket/token protection implementation and Data Protection key-management provider (principles in item 9).
- Exact template options and generated project composition.
- Package distribution feed and versioning/release policy.
- Whether BFF serves Blazor static assets or sits behind a same-origin reverse proxy.

No package, schema, template, production client registration, deployment or HML/PRD decision is authorized by this record.
