# BFF POC Technical Review — Extraction Readiness

**Status:** Engineering review; findings and extraction plan only.
**Reviewed branch:** `poc/openiddict-dotnet11`
**Reviewed implementation:** `AuthGateway.Poc.Bff`, its endpoints, ticket store, AppHost wiring and protocol tests.
**Target architecture branch:** `foundation/identity-architecture`
**Runtime baseline:** .NET 11.

## 1. Executive assessment

The POC proves a useful baseline: ASP.NET Core's OpenID Connect handler can perform a confidential-client Authorization Code + PKCE challenge, and cookie authentication can use `ITicketStore` so the browser receives an opaque protected session reference while the authentication ticket (including saved tokens) remains server-side.

The POC is **not ready to be extracted as a reusable package**. Its current shape is a test host with hard-coded consumer identity, development-only routing, an in-memory ticket store and diagnostic endpoints. Extracting it mechanically would turn temporary assumptions into a public API.

Recommended next move: retain the POC unchanged as executable evidence, design the reusable package composition/configuration contract, then extract only after persistent session storage and the browser-facing contract are tested.

No POC code was changed as part of this review.

## 2. Existing implementation map

| POC element | Current behavior | Extraction assessment |
|---|---|---|
| `Program.cs` authentication setup | Registers cookie + OIDC handlers, Authorization Code, PKCE, token saving, validation parameters and cookie policy | Move into reusable service-registration extensions with validated options |
| `InMemoryTicketStore` | Implements ASP.NET Core `ITicketStore` using `ConcurrentDictionary`; stores full `AuthenticationTicket` in process | Replace before production; keep only as test fixture |
| `PocBffEndpoints` | Login, session diagnostics, CSRF token and local logout | Replace with stable, minimal contracts and explicit endpoint mapping |
| `IssuerAuthorityRewriteHandler` | Rewrites public issuer requests to Docker DNS while preserving HTTP Host | POC AppHost-only development adapter; never ship as generic package behavior |
| `AuthGateway.Poc.AppHost` | Runs API and BFF as separate Docker resources with PostgreSQL | Keep as harness; generated consumer AppHost should be independently composed |
| BFF integration tests | Check OIDC challenge, PKCE parameters, ticket-backed cookie, logout antiforgery and selected token validation cases | Expand into package contract and consumer-template tests |

## 3. Findings

### P0 — Must be resolved before a reusable/production release

#### 3.1 In-memory ticket store is process-local and has no lifecycle cleanup

`InMemoryTicketStore` stores full `AuthenticationTicket` instances in a `ConcurrentDictionary`. It is lost on restart, is not shared across replicas and does not implement expiry cleanup. The interface methods are sufficient for the cookie handler but do not by themselves define database expiry, cleanup, atomic refresh-token rotation or revocation semantics.

**Required direction:**
- Keep this implementation test-only.
- Implement a durable store adapter with explicit expiry, revoked state, client/tenant ownership, concurrency token and cleanup.
- Ensure all replicas for one consumer share that consumer's store and Data Protection key ring.
- Protect token-bearing ticket payloads at rest; Data Protection key persistence and database encryption are separate controls.
- Define atomic update behavior for refresh rotation and logout before claiming multi-instance support.

#### 3.2 Session endpoint exposes all principal claims

The current `GET /bff/session` returns every claim and an explicit `hasServerSideAccessToken` diagnostic. This is useful for a POC assertion but is not an appropriate consumer-facing contract. It can expose claims the UI does not need and couples the UI to upstream token contents.

**Required direction:** expose a minimal, application-approved session DTO (for example, authenticated state and a deliberately selected display name) and never return tokens, raw ticket properties, arbitrary claim collections or token-presence diagnostics. Consumer-specific authorization data must be resolved through server-side application policy, not inferred from a generic claim dump.

#### 3.3 POC identity and client configuration are hard-coded

The BFF currently defaults to `rockpedia-bff-poc`, `poc-bff-secret`, a RockPedia cookie name and local development authority assumptions. These values must not become package defaults.

**Required direction:** require a validated consumer configuration section. Require client authentication material through the consumer's server-side secret provider/configuration source. Cookie name, callback paths, scopes, audience expectations and authority must be consumer-specific. Fail startup when required settings are missing or inconsistent; no implicit production fallback.

#### 3.4 Local logout is not OIDC logout or grant revocation

The current `POST /bff/logout` validates antiforgery and signs out the local cookie. It does not prove upstream RP-Initiated Logout, refresh-token revocation, session revocation or Back-Channel Logout handling.

**Required direction:** name and document local-session logout accurately. Add OIDC logout and token revocation only with explicit protocol contracts and tests. Back-Channel Logout is a separate server-to-server endpoint and must invalidate only sessions belonging to the receiving client. Do not advertise support until implemented and tested.

#### 3.5 Token renewal and refresh-token concurrency are absent

The POC uses `SaveTokens = true`, but has no tested refresh-token acquisition/rotation service, concurrency control, replay detection or lost-response behavior. A ticket store alone does not implement a safe token lifecycle.

**Required direction:** define a server-side token acquisition abstraction and durable atomic refresh workflow. Test sequential refresh, concurrent refresh, replay of consumed tokens, revocation races and lost responses. Do not assume cookie sliding expiration refreshes OAuth tokens.

### P1 — Must be resolved before package API stabilization

#### 3.6 POC endpoint contract mixes diagnostics and consumer behavior

`/bff/login` challenges OIDC and redirects to `/bff/session`. `/bff/csrf` returns an antiforgery request token. `/bff/session` exposes diagnostics. These are useful test endpoints but not yet a reviewed public contract.

**Required direction:** define documented route names, response DTOs, status codes and error behavior. Keep endpoint mapping optional/composable so consumers can add their own routes. CSRF token delivery must be explicit and usable by supported Blazor/.NET browser APIs without custom JavaScript. State-changing endpoints must validate antiforgery; authentication callback correlation/state/nonce remain handled by the OIDC middleware.

#### 3.7 Cookie policy needs production validation and consumer configurability

The POC uses a fixed cookie name, `SameSite=Lax`, a 30-minute ticket lifetime and `SecurePolicy.SameAsRequest` in Development / Always otherwise. It disables sliding expiration. Correlation and nonce cookies also use Lax.

**Required direction:** define secure defaults, but validate against the selected public origin topology and OIDC response mode. Require HTTPS outside Development, host-only cookies (no Domain attribute), HttpOnly, Secure and an explicit SameSite decision. Keep session idle/absolute lifetime and renewal policy separate from OIDC token expiry. Do not let a template silently weaken cookie policy to accommodate an unreviewed cross-site topology.

#### 3.8 Development backchannel rewriting is topology-specific

`IssuerAuthorityRewriteHandler` rewrites the public issuer to the API Docker DNS name and overrides the Host header. It is a narrowly scoped Aspire harness workaround, not a generic BFF capability.

**Required direction:** leave it in the POC AppHost/test harness. A consumer's Authority must be publicly valid and resolvable from its BFF runtime. If an environment needs a private network route, configure standard DNS/reverse-proxy/network topology without rewriting issuer semantics in the shared package.

#### 3.9 Test coverage is narrower than the future package contract

Current tests provide meaningful evidence for challenge parameters, server-side ticket storage, opaque cookie behavior, antiforgery logout, wrong audience and expiry rejection. They do not yet prove a real browser/Blazor flow, absence of token leakage in all client-visible responses/storage/logging, persistent multi-instance behavior, refresh rotation, logout protocol behavior or Back-Channel Logout.

**Required direction:** add package contract tests and a generated-consumer end-to-end suite. Keep the distinction between unit/options tests, protocol integration tests and real browser tests explicit. Do not mark a stage complete from source inspection alone.

### P2 — Design/maintainability

#### 3.10 POC host code needs composition boundaries

Authentication registration, cookie configuration, OIDC validation, antiforgery and endpoint mapping currently live in a single top-level `Program.cs`.

**Required direction:** extract into focused extension classes/internal services as part of package implementation, while keeping the generated consumer's `Program.cs` small. Avoid one extension method with dozens of unrelated options; provide a small options type with validation and narrowly scoped customization hooks.

#### 3.11 Ticket-store key and ticket lifecycle need a deliberate contract

The POC creates a cryptographically random 256-bit Base64Url key and stores the ticket under it. This is a good disposable opaque-handle direction, but the durable implementation must define lookup, rotation, expiry, revocation and protection. Avoid logging or exposing the key; cookie middleware protects the session cookie using ASP.NET Core Data Protection.

**Required direction:** retain high-entropy opaque identifiers, persist only what is required, and test that expired/revoked/missing ticket handles fail closed. Ensure concurrent renew/remove operations cannot resurrect revoked sessions.

## 4. Package extraction boundary

Recommended first package layout:

| Project/package | Contents | Must not contain |
|---|---|---|
| `AuthGateway.Bff` | ASP.NET Core registration, validated options, OIDC/cookie configuration, endpoint contracts, session/token lifecycle abstractions and security defaults | Consumer business rules, RockPedia naming, POC credentials, development issuer rewriting |
| `AuthGateway.Bff.EntityFrameworkCore` | EF Core implementation of durable BFF ticket/session persistence, schema mapping and cleanup integration | Auth-Gateway central Account/ExternalIdentity/ClientGrant tables |
| `AuthGateway.Templates` | `dotnet new authgateway` consumer templates, configuration samples, tests and documentation | Public package contract implementation or runtime state |
| Consumer `.Bff` host | Composition, app-specific endpoints, client settings, secret source, local API authorization | Duplicated OIDC/token/session implementation |
| Consumer `.Web` | Blazor WASM UI calling same-origin BFF endpoints | OAuth client secret, access/refresh token, direct OIDC token handling |

Do not create `AuthGateway.Bff.Core`, `AuthGateway.Bff.Abstractions` or separate storage abstractions packages yet. The first package can expose internal abstractions as public extension points only where at least one real adapter needs them. Keep the package count small until a second host/storage implementation justifies more boundaries.

The package must target the repository's .NET 11 baseline and use stable, supported dependencies. The first implementation should use the platform OIDC middleware already proven in the POC unless a concrete limitation is found; avoid adding a second OIDC client library without evidence.

## 5. Recommended public integration shape

Illustrative only; names and signatures are not approved API:

```csharp
builder.Services.AddAuthGatewayBff(
    builder.Configuration.GetSection("AuthGateway"));

builder.Services.AddAuthGatewayBffEntityFrameworkCore(
    builder.Configuration.GetConnectionString("BffSessions"));

var app = builder.Build();

app.UseAuthentication();
app.UseAuthorization();
app.UseAuthGatewayBff();

app.MapAuthGatewayBffEndpoints();
```

The API should provide:
- validated `AuthGatewayBffOptions`;
- explicit consumer client and callback configuration;
- pluggable durable ticket/session store contract;
- endpoint mapping with opt-in session and CSRF endpoints;
- server-side token acquisition and renewal services;
- a minimal session response contract;
- test hooks that do not leak into production behavior.

Avoid requiring every consumer to call both generic middleware and endpoint mapping if one clear composition method can safely wire the supported pipeline. The final API should be selected from executable usage in at least two small host examples, not from naming preference alone.

## 6. Extraction sequence

1. **Contract design:** define options, defaults, endpoint DTOs, lifecycle interfaces and production fail-fast validation.
2. **Persistent store design:** decide ticket payload protection, Data Protection key ring, schema, expiry, concurrency and revocation behavior.
3. **Library extraction:** move only generic ASP.NET Core authentication/session/endpoint behavior into `AuthGateway.Bff`; preserve POC host as a test consumer.
4. **EF Core adapter:** implement the durable store in `AuthGateway.Bff.EntityFrameworkCore` and test restart/multi-instance/concurrency behavior.
5. **Security and protocol completion:** implement/test refresh rotation, RP-Initiated Logout, Back-Channel Logout and CSRF behavior.
6. **Blazor integration:** prove same-origin browser requests and CSRF handling using supported .NET 11 APIs without custom JavaScript or browser-held tokens.
7. **Reference consumer:** convert the disposable POC BFF to consume the packages, while keeping POC-only credentials and test login outside the packages.
8. **Template generation:** generate a clean consumer from `AuthGateway.Templates`, build/run it in Docker + Aspire and execute the same integration tests.
9. **API review:** review public API compatibility, package license/security inventory, versioning and distribution before any publication.

## 7. Explicit non-goals for this extraction

- No merge into the foundation or master branch.
- No production client registration or real secrets.
- No production database migrations or schema adoption.
- No deployment or HML/PRD topology decision.
- No publication of NuGet packages.
- No changes to RockPedia or AI-Gateway.
- No copying of POC test login, in-memory ticket store, hard-coded secrets or development backchannel handler into reusable packages.

## 8. Review conclusion

The POC validates the protocol composition approach but not the reusable library contract or production lifecycle. The most reusable part is the ASP.NET Core OIDC + cookie + `ITicketStore` integration pattern. The least reusable parts are its RockPedia-specific naming/configuration, diagnostics, local test identity and Aspire-specific backchannel rewrite.

Proceed with contract and durable-store design before extraction. Keep `AuthGateway.Templates` consumer-oriented, and make the BFF an implementation detail generated and configured behind the template.
