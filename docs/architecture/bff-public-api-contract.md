# AuthGateway.Bff — Public API Contract Proposal

**Status:** Principles decided by the owner on 2026-12-12 (item 10, 10A–10F); the compiled consumer sample was then built as an isolated POC and the owner froze **only the hook signatures** on 2026-12-12 (section 12.4). The BFF runtime/EF adapter are integrated and hook signatures are frozen; remaining options, DTO, registration and routes are unfrozen. No supported package is published and no publication is authorized by this record.
**Related:** [Reusable Consumer Integration](reusable-consumer-integration.md) and [BFF POC Technical Review](bff-poc-extraction-review.md).
**Target:** .NET 11 / ASP.NET Core.

## 0. Owner-decided principles (item 10, 2026-12-12)

Decided one by one by the owner; the path was **principles first, compiled sample later**. The sample ran (CI #239 green on POC SHA `3210693a`) and only the hook signatures were then frozen (section 12.4); the rest stays unfrozen:

- **10A Package boundary:** `AuthGateway.Bff` + optional EF adapter + `AuthGateway.Templates`; no `.Core`/`.Abstractions`/`.AspNetCore` split in the first iteration.
- **10B Endpoints and minimal DTO:** login/session/csrf/logout endpoints; the session DTO carries no tokens, raw claims, roles or permissions; display projection is the consumer's.
- **10C Fail-closed configuration:** strong validation of authority/client/callbacks/cookie/session; production does not start without credential, durable store and persistent keys; secrets are server-only.
- **10D Narrow extensibility:** raw `OpenIdConnectOptions`/`CookieAuthenticationOptions` are not the primary public API; no hook may disable PKCE, state, nonce, issuer/audience validation, secure cookie or antiforgery.
- **10E Blazor topology:** same-origin baseline, no custom JavaScript, CSRF token in memory only; same-site sibling subdomains only later, with exact CORS and browser tests; cross-site third-party cookies are out.
- **10F Hook invariants:** pre-session local provisioning/resolution before ticket/cookie with denial issuing no session; explicit one-time linking bound to the current local user/session, preserving the original session with no new cookie; email never links. Hook names/types were frozen after the compiled sample (section 12.4).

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

## 6. Endpoint contract (principle decided 10B; exact routes/DTO names pending sample)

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

Only deliberately approved display fields are returned (owner decision 10B). No tokens, token-presence flags, raw claims, roles or permissions — not merely by default; display projection belongs to the consumer. Consumer-specific roles/permissions remain owned by the consumer and are exposed only through its own authorization-aware API.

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

Stored ticket/token payloads must be protected at rest. ASP.NET Core Data Protection keys must persist across restarts and replicas; the key ring itself must be access-controlled and protected. Database encryption alone does not protect against an application principal that can read both the database and decryption keys. The current Data Protection encryption certificate protects newly generated keys; previous private certificates may be supplied through the decryption-certificate collection during rollover. The current encryption certificate is automatically included for decryption. Every replica must retain old private certificates while retained key-ring entries still depend on them.

The durable adapter must:
- Persist consumer/client ownership on every session record.
- Use high-entropy opaque session handles.
- Fail closed for unknown, expired or revoked handles.
- Prevent concurrent renewal from resurrecting a revoked session.
- Support atomic state transitions required by refresh rotation and logout.
- Expire and clean up abandoned sessions/tickets.
- Avoid logging token payloads, session handles or secrets.

The in-memory implementation remains test-only. The EF Core adapter should not be considered production-ready until restart, multi-instance, concurrency, revocation and cleanup tests pass.

## 8. Extension points — narrow by owner decision (10D); exact signatures pending sample

Potential public extension points, only if needed by the first real consumer:
- Consumer-specific session display projection.
- Custom endpoint route prefix/paths.
- Ticket/session persistence adapter.
- Client credential retrieval for supported confidential-client methods.
- Consumer authorization hooks for BFF endpoints.

Do not expose raw `OpenIdConnectOptions`, `CookieAuthenticationOptions` or the entire service collection as the primary public API. Provide narrowly scoped configuration hooks and validate that customizations cannot accidentally disable state, nonce, PKCE, issuer/audience validation, secure cookies or antiforgery.

Owner decision 10D: no hook or customization may disable PKCE, state, nonce, issuer/audience validation, secure cookie or antiforgery. Any future advanced escape hatch would need a new explicit owner decision, documented responsibility transfer and tests.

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


### Consumer hook startup and link transaction bounds

The consumer must register both `ILocalIdentityProvisioner` and `IAccountLinkingService` whenever the BFF endpoints are mapped; startup validates their registrations without resolving scoped hook instances from the root provider. `IAccountLinkingService.BeginAsync` must return an expiry strictly later than the current time and no more than ten minutes in the future. The BFF rejects expired or overlong transactions; it never extends a consumer-provided expiry.

## 11. Implementation evidence to carry into the package design

The isolated .NET 11 spike on `poc/openiddict-dotnet11` has exercised the persistence and refresh responsibilities described above. Its current code review identified implementation invariants that must be preserved if the proposal is later extracted:

- Ticket renewal must enforce both idle and absolute expiry at the point of persistence; a request that started before the idle deadline must not revive an already-expired session.
- A persisted ticket must remain bound to the same consumer client, issuer and subject. Validate this binding when retrieving, renewing or updating a session, and fail closed on mismatch.
- A token-endpoint response does not make a refreshed ID Token trusted automatically. Validate it according to OIDC before replacing or using it; otherwise retain the previously validated value and do not use the new one.
- Non-development startup must require an explicit client ID, authority and server-side credential source rather than inheriting disposable POC defaults.

These are implementation observations, not a final package API or accepted security policy. The full findings and remaining blockers are recorded in the [BFF POC implementation review](https://github.com/marcosbrandi/Auth-Gateway/blob/poc/openiddict-dotnet11/poc/openiddict-dotnet11/docs/bff-poc-code-review.md).

## 12. Consumer integration hook invariants — owner-decided (10F, 2026-12-12)

The consumer integration review against AI-Gateway PR #30 identified two mandatory lifecycle capabilities that must be represented in this public contract before API signatures are frozen. These requirements are generic BFF extension capabilities; the BFF must not absorb consumer-specific account, role, permission or linking policy.

### 12.1 Pre-session consumer identity resolution

After the OIDC middleware has fully validated the authorization response — including state, nonce, issuer, audience, signature, lifetime and subject — the BFF must invoke a supported consumer hook **before** persisting the authentication ticket or issuing the consumer session cookie.

The hook contract must:
- Receive an immutable, server-created validated identity context containing the exact validated issuer and opaque subject, plus only deliberately selected profile attributes (email, email-verification state and display name where present and trustworthy).
- Never accept issuer, subject, email-verification state or local user identifiers supplied by browser request fields.
- Allow the consumer to resolve an existing local account, provision a new local account under its own policy, or deny the sign-in.
- Allow the consumer to add its own server-side principal claims (for example, a local user identifier and local role) without making those claims part of the generic BFF contract or automatically exposing them in the browser session DTO.
- Be idempotent for a repeated validated identity callback, with uniqueness and transaction guarantees owned by the consumer.
- Abort sign-in if the consumer denies, throws, reports an inactive account, or requires an explicit account-linking operation. In all such cases the BFF must not persist an authenticated ticket or issue an authenticated session cookie.
- Run only after protocol validation and before the final ticket/session write. A claims transformation that runs only after cookie issuance is not a substitute for this hook.

The BFF owns the callback ordering and failure behavior; the consumer owns local user creation, activation, local roles and authorization. The generic package must not match or link accounts by email. The session endpoint remains a minimal presentation DTO and must not return raw upstream claims, roles or permissions by default.

### 12.2 Explicit existing-account linking transaction

The BFF contract must support a consumer-controlled linking flow distinct from ordinary login. The generic package provides secure OIDC challenge/callback integration; the consumer owns the local account-linking policy and persistence.

Required behavior:
1. The user starts linking only while authenticated to the existing consumer-local account.
2. The consumer creates a short-lived, one-time server-side transaction bound to the resolved local user and the exact current local session. Browser-supplied user IDs are never authoritative.
3. The BFF exposes a supported way for the consumer to initiate a fresh OIDC challenge with protected state/correlation to that transaction. The linking purpose must not be inferred from an untrusted return URL or arbitrary browser parameter.
4. On callback, the BFF validates the OIDC response first. The consumer hook then verifies that the initiating local session is still active and belongs to the same local user, and atomically consumes the unexpired one-time transaction.
5. Only after those checks may the consumer link the exact validated (issuer, subject) pair to the existing local account. The BFF must not create, merge or select local accounts itself.
6. Expired, missing, replayed or mismatched transactions; changed local sessions; identities already linked elsewhere; and local accounts already linked contrary to consumer cardinality must fail closed.
7. A successful linking callback must preserve the original consumer-local session. It must not replace the existing ticket or issue a new authenticated session cookie for the newly linked central identity; after the link operation, the browser returns to the application under its original local session.
8. Email equality is never evidence of account ownership or permission to link. A failed linking callback must not create an ordinary authenticated session for the newly presented identity.

The package may implement this through narrowly scoped challenge and callback extension points or an equivalent API validated by a compiled consumer. Do not expose arbitrary OIDC middleware internals as the primary integration surface. Exact interface and method names remain open.

### 12.3 Required contract tests added

Before API freeze, a compiled consumer test must prove:
- The consumer identity hook runs only after successful OIDC protocol validation and before ticket persistence/cookie issuance.
- A successful hook can add consumer-owned local identity claims to the server-side principal.
- A denied/failed hook, inactive local user, registration denial or explicit-link-required result issues no authenticated ticket or session cookie.
- Browser-supplied issuer, subject, email-verification state and local user ID cannot override the validated callback context.
- Repeated callbacks do not create duplicate local identities.
- Linking transactions are bound to one local user and one local session, expire, are consumed once, and reject replay or session replacement.
- Successful linking preserves the original consumer-local session and does not issue a replacement authenticated cookie for the newly linked central identity.
- A central identity already linked elsewhere and a local account that violates the consumer's one-to-one policy are rejected without merging.
- Matching email addresses never create or authorize a link.
- No token, raw upstream claim bag, local role or permission is leaked through the generic session DTO.

These invariants are owner-decided (10F). The current package candidate is under review in PR #26; do not treat the implementation as accepted until all review findings, regression tests and exact-head CI pass.

### 12.4 Frozen hook signatures — owner decision, 2026-12-12

The compiled consumer sample (isolated POC branch, merged into `poc/openiddict-dotnet11`; CI #239 green on exact SHA `3210693a`, build + protocol-tests including the 15 sample hook tests + aspire-smoke) exercised both hooks. The owner then froze **only these hook signatures**; consumers may code against them:

```csharp
public sealed record AuthGatewayExternalIdentity(string Issuer, string Subject, string? SessionId);
public enum LocalIdentityDenial { AccessDenied, ExplicitLinkRequired }
public sealed record LocalIdentityResolution(bool IsAllowed, string? LocalUserId,
    LocalIdentityDenial? Denial, string? DenialDetail); // Allow(...) / Deny(...)
public interface ILocalIdentityProvisioner
{
    ValueTask<LocalIdentityResolution> ResolveOrProvisionAsync(
        AuthGatewayExternalIdentity identity, CancellationToken cancellationToken);
}

public sealed record AccountLinkBinding(string LocalUserId, string SessionId);
public sealed record AccountLinkTransaction(DateTimeOffset ExpiresAt); // token stays internal to the BFF
public enum AccountLinkOutcome { Linked, UnknownOrReplayedTransaction, ExpiredTransaction,
    SessionMismatch, IdentityAlreadyLinked }
public interface IAccountLinkingService
{
    ValueTask<AccountLinkTransaction> BeginAsync(AccountLinkBinding binding, CancellationToken cancellationToken);
    ValueTask<AccountLinkOutcome> CompleteAsync(string token, AccountLinkBinding currentBinding,
        AuthGatewayExternalIdentity identity, CancellationToken cancellationToken);
}
```

Frozen properties: `LocalUserId` is an opaque consumer-owned string; the external identity carries **no email** (email never links and is not a key); `SessionId` is the Auth-Gateway `sid`; denial is a closed enum plus optional detail; the linking transaction token is never exposed to the consumer (`BeginAsync` returns only expiry); `offline_access` is not requested by default (item 4).

**Not frozen:** options shape, session DTO, hook registration API, endpoint routes/paths, DI lifetimes, credential-provider shape, template options and versioning/feed policy. Those freeze only after the browser linking-callback proof and the durable session store (item 9) are exercised. Freezing the hooks authorizes no package implementation or publication.

## 13. Decisions still open

Principles 10A–10F are decided (section 0) and the hook signatures are frozen (section 12.4). Still open, pending the browser linking-callback proof, the durable session store and later queue items:

- Non-hook public signatures: DTO/option names and types, hook registration API, DI lifetimes, route customization shape, session-projection API, credential-provider shape, template options, versioning/feed policy.
- Whether the first package supports only confidential clients or also another server-side client authentication method.
- Exact session idle/absolute lifetime values (within the item-4 central ceiling) and cookie SameSite defaults.
- Data Protection key-management provider and ticket payload protection implementation (principles decided in item 9).
- Exact EF schema/mappings (dedicated consumer persistence decided in item 9A).
- Exact logout endpoint paths/DTOs (logout/revocation contract decided in item 9E/9F).
- Whether BFF serves Blazor WASM assets or sits behind a same-origin reverse proxy.

No package implementation, database schema, migration, non-hook public API freeze or NuGet publication is authorized by this record.

## Back-Channel Logout endpoint convention

`MapAuthGatewayBffEndpoints(Action<RouteHandlerBuilder>? configureBackchannelLogout = null)` accepts an optional host convention callback. It is applied only to the anonymous `{RoutePrefix}/backchannel-logout` endpoint. Consumers can use it to attach host-specific metadata such as ASP.NET Core rate limiting; the package deliberately does not impose a universal rate-limit policy.

Example:

```csharp
app.MapAuthGatewayBffEndpoints(endpoint =>
    endpoint.RequireRateLimiting("bff-backchannel-logout"));
```

The consumer must register the named policy and middleware, configure trusted forwarded headers when deployed behind a proxy, and tune limits/network ACLs for the issuer's delivery behavior. The callback does not change the endpoint's anonymous protocol status or its JWT validation requirements.
