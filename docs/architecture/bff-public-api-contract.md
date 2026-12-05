# AuthGateway.Bff — Public API Contract Proposal

**Status:** Proposed contract for review; not implemented and not approved.
**Related:** [Reusable Consumer Integration](reusable-consumer-integration.md) and [BFF POC Technical Review](bff-poc-extraction-review.md).
**Target:** .NET 11 / ASP.NET Core.

## 1. Design goals

The consumer should compose a secure browser BFF with a small amount of application code, while retaining ownership of local authorization, APIs, UI, database and operations.

The package should:
- Own the OIDC Authorization Code + PKCE relying-party integration.
- Own the server-side cookie/session and token-custody mechanics.
- Expose only minimal, stable HTTP contracts to the browser.
- Make durable persistence mandatory outside disposable tests.
- Provide extension points only where consumers or storage adapters need them.
- Avoid leaking OpenID Connect implementation details into Blazor components or consumer business code.
- Remain independent of RockPedia and any specific consumer domain.

## 2. Package and project boundary

Initial NuGet package: `AuthGateway.Bff`.

Initial assembly/project: `AuthGateway.Bff`, targeting `net11.0`, referencing the ASP.NET Core authentication/OpenID Connect APIs. It contains the ASP.NET Core integration, public options/contracts and internal implementation.

Optional NuGet package: `AuthGateway.Bff.EntityFrameworkCore`.

It contains the durable EF Core persistence adapter and schema support. It must not own Auth-Gateway identity tables or force consumers to share a database. The consumer supplies its own DbContext/database or a dedicated BFF persistence context.

Do not create separate `.Core`, `.Abstractions` or `.AspNetCore` packages in the first iteration. Revisit only if a real non-ASP.NET host or second storage implementation demonstrates a stable independent boundary.

Template package: `AuthGateway.Templates`. It is a project-generation artifact, not a runtime dependency.

## 3. Consumer composition — illustrative API

The preferred usage should be small and explicit:

```csharp
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddAuthGatewayBff(
    builder.Configuration.GetSection("AuthGateway"));

builder.Services.AddAuthGatewayBffEntityFrameworkCore(
    options => options.UseNpgsql(
        builder.Configuration.GetConnectionString("BffSessions")));

var app = builder.Build();

app.UseAuthentication();
app.UseAuthorization();

app.MapAuthGatewayBffEndpoints();

app.Run();
```

This is a target usage sketch only. Exact method names, overloads and middleware requirements must be validated with a compiled sample before the API is frozen.

The consumer remains responsible for registering its database provider and any application-specific services. The BFF package should not silently create an application DbContext, choose a connection string or configure unrelated APIs.

## 4. Configuration contract

Illustrative non-secret configuration:

```json
{
  "AuthGateway": {
    "Authority": "https://identity.example.invalid",
    "ClientId": "sample-consumer",
    "CallbackPath": "/signin-oidc",
    "SignedOutCallbackPath": "/signout-callback-oidc",
    "Scopes": [ "openid", "profile" ],
    "Session": {
      "IdleTimeout": "00:30:00",
      "AbsoluteLifetime": "12:00:00"
    },
    "Cookie": {
      "Name": "__Host-sample.session",
      "SameSite": "Lax"
    }
  }
}
```

The names and defaults above are illustrative, not a frozen options schema.

### Required validation

- `Authority` must be an absolute HTTPS URI outside Development.
- `ClientId` must be non-empty and match a registered Auth-Gateway client.
- Callback paths must be local absolute paths, not arbitrary URLs.
- Scopes must include `openid`; additional scopes must be explicitly requested and granted.
- Cookie name/path/domain/SameSite combinations must be validated; a `__Host-` cookie requires Secure, Path=/ and no Domain.
- Session idle and absolute lifetimes must be positive and bounded by policy.
- The selected client authentication method must match the Auth-Gateway client registration.
- Production startup must fail if required client credentials, durable ticket storage or persistent Data Protection keys are unavailable.
- Unknown configuration keys should not silently change security behavior.

Client secrets/private keys are server-only configuration. They may be supplied through .NET configuration providers backed by user-secrets in development or a secure secret provider in deployed environments. They must not be committed to appsettings, generated into Blazor WASM assets or logged. If secret rotation needs runtime retrieval, introduce a narrowly scoped credential-provider extension after the first supported client authentication method is proven.

## 5. Authentication and session behavior

The library owns:
- OIDC challenge and callback handling.
- Authorization Code + PKCE.
- OIDC state, nonce and correlation protections through supported ASP.NET Core middleware.
- Confidential-client authentication for server-side code redemption, according to the registered client profile.
- ID Token validation (issuer, audience, signature, lifetime and required subject).
- Server-side storage of the authentication ticket and saved token values.
- Opaque protected browser session cookie.
- Session idle/absolute expiration and local sign-out.
- Server-side token acquisition/renewal APIs once the refresh lifecycle contract is implemented.

The browser must never receive:
- Authorization codes except the standard short-lived OIDC callback delivered to the BFF endpoint.
- Access, refresh or ID tokens.
- Client secrets/private keys.
- Serialized authentication tickets.
- Data Protection keys or server-side session identifiers outside the protected cookie.

The session endpoint returns a minimal DTO. It must not return raw upstream claims or a generic claim dictionary. Consumer-specific display/profile fields are selected through a server-side projection or consumer extension.

## 6. Endpoint contract proposal

Initial routes (customizable through a route options object):

| Method | Route | Purpose | Security |
|---|---|---|---|
| GET | `/bff/login` | Initiates OIDC challenge | OIDC middleware state/correlation |
| GET | `/bff/session` | Returns minimal session DTO | Authenticated session |
| GET | `/bff/csrf` | Issues antiforgery request token | Authenticated session |
| POST | `/bff/logout` | Ends local BFF session | Authenticated session + antiforgery |
| GET/POST | OIDC callback path | Completes OIDC response | OIDC middleware state/nonce/correlation |

A later protocol milestone may add an OIDC RP-Initiated Logout callback and a Back-Channel Logout endpoint. Those are distinct from local logout and must not be represented as supported until their contracts and tests exist.

### Session response

Illustrative shape:

```json
{
  "authenticated": true,
  "user": {
    "displayName": "Example User"
  }
}
```

Only deliberately approved display fields should be returned. No tokens, token-presence flags, raw claims, roles or permissions by default. Consumer-specific roles/permissions remain owned by the consumer and are exposed only through its own authorization-aware API.

### CSRF contract

The package may expose an antiforgery request token to the UI through `GET /bff/csrf`. The UI sends it in the configured header for state-changing cookie-authenticated requests. The antiforgery cookie remains HttpOnly. Every unsafe HTTP method must validate the antiforgery token. OIDC callback validation remains separate and is handled by the OIDC middleware.

The Blazor integration must be proven with supported .NET 11 browser credential options and no custom JavaScript. If the browser API cannot meet the contract without custom JavaScript, stop and reassess rather than silently adding JS.

## 7. Persistence contract

The cookie authentication middleware's `ITicketStore` seam is suitable for server-side ticket storage, but it is not a complete token-lifecycle concurrency contract.

The first implementation should distinguish:
1. **Ticket persistence:** store/retrieve/renew/remove the serialized authentication ticket.
2. **Session lifecycle:** track owner client, issued/last-used/idle-expiry/absolute-expiry/revocation and cleanup.
3. **Token lifecycle coordination:** serialize or atomically coordinate refresh-token rotation, replay detection, revocation and lost-response handling.

A database row version or conditional update can protect ticket updates, but `ITicketStore.RetrieveAsync` followed by a separate token refresh is not atomic by itself. The refresh coordinator needs a transaction/lease/compare-and-swap strategy and explicit recovery behavior.

Stored ticket/token payloads must be protected at rest. ASP.NET Core Data Protection keys must persist across restarts and replicas; the key ring itself must be access-controlled and protected. Database encryption alone does not protect against an application principal that can read both the database and decryption keys.

The durable adapter must:
- Persist consumer/client ownership on every session record.
- Use high-entropy opaque session handles.
- Fail closed for unknown, expired or revoked handles.
- Prevent concurrent renewal from resurrecting a revoked session.
- Support atomic state transitions required by refresh rotation and logout.
- Expire and clean up abandoned sessions/tickets.
- Avoid logging token payloads, session handles or secrets.

The in-memory implementation remains test-only. The EF Core adapter should not be considered production-ready until restart, multi-instance, concurrency, revocation and cleanup tests pass.

## 8. Extension points — provisional

Potential public extension points, only if needed by the first real consumer:
- Consumer-specific session display projection.
- Custom endpoint route prefix/paths.
- Ticket/session persistence adapter.
- Client credential retrieval for supported confidential-client methods.
- Consumer authorization hooks for BFF endpoints.

Do not expose raw `OpenIdConnectOptions`, `CookieAuthenticationOptions` or the entire service collection as the primary public API. Provide narrowly scoped configuration hooks and validate that customizations cannot accidentally disable state, nonce, PKCE, issuer/audience validation, secure cookies or antiforgery.

If advanced protocol customization is required, it should be an explicit opt-in escape hatch with documented responsibility transfer and tests.

## 9. Package compatibility and dependencies

- Target `net11.0`.
- Use the newest stable .NET 11-compatible Microsoft authentication packages after checking release notes and advisories.
- Do not add a second OIDC client library unless the built-in ASP.NET Core handler fails a required test.
- Keep EF Core and provider-specific packages out of `AuthGateway.Bff`; they belong in the optional EF adapter/consumer.
- Preserve the project's zero-cost/open-source preference and review transitive licenses/advisories.
- Keep custom JavaScript out of the baseline.

## 10. Required contract tests

Before freezing the public API, tests must cover:
- Missing/invalid options and fail-closed production startup.
- Discovery and challenge parameters, exact redirect URI, state, nonce and PKCE.
- Issuer, audience, signature, expiry and required subject validation.
- Opaque cookie flags and server-side-only ticket/token storage.
- No tokens, token claims or secrets in session DTO, browser responses, URLs or logs.
- CSRF rejection/acceptance for every unsafe endpoint.
- Session idle and absolute expiration.
- Ticket persistence across process restart and multiple BFF replicas.
- Concurrent renew/remove and no resurrection after revocation.
- Refresh rotation, replay, concurrency and lost response.
- Local logout, RP-Initiated Logout and Back-Channel Logout as distinct flows, using the [BFF Logout Protocol Integration](bff-logout-protocol-integration.md) contract.
- Cross-client isolation for ticket lookup, refresh, logout and Back-Channel Logout.
- Generated template builds and runs through Docker + .NET Aspire.

## 11. Implementation evidence to carry into the package design

The isolated .NET 11 spike on `poc/openiddict-dotnet11` has exercised the persistence and refresh responsibilities described above. Its current code review identified implementation invariants that must be preserved if the proposal is later extracted:

- Ticket renewal must enforce both idle and absolute expiry at the point of persistence; a request that started before the idle deadline must not revive an already-expired session.
- A persisted ticket must remain bound to the same consumer client, issuer and subject. Validate this binding when retrieving, renewing or updating a session, and fail closed on mismatch.
- A token-endpoint response does not make a refreshed ID Token trusted automatically. Validate it according to OIDC before replacing or using it; otherwise retain the previously validated value and do not use the new one.
- Non-development startup must require an explicit client ID, authority and server-side credential source rather than inheriting disposable POC defaults.

These are implementation observations, not a final package API or accepted security policy. The full findings and remaining blockers are recorded in the [BFF POC implementation review](https://github.com/marcosbrandi/Auth-Gateway/blob/poc/openiddict-dotnet11/poc/openiddict-dotnet11/docs/bff-poc-code-review.md).

## 12. Decisions still open

- Final public options and endpoint DTO names.
- Whether the first package supports only confidential clients or also another server-side client authentication method.
- Exact session idle/absolute lifetime and cookie SameSite defaults.
- Data Protection key management and ticket payload protection implementation.
- EF Core schema ownership and whether session persistence is a dedicated DbContext or consumer-provided model.
- Refresh coordination/lease and replay semantics.
- Exact logout endpoints and Back-Channel Logout persistence/idempotency contract; see [BFF Logout Protocol Integration](bff-logout-protocol-integration.md), still proposed and not implemented.
- How consumer-specific session display fields are projected.
- Whether BFF serves Blazor WASM assets or sits behind a same-origin reverse proxy.

No package implementation, database schema, migration, public API freeze or NuGet publication is authorized by this proposal.
