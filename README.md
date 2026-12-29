# Auth-Gateway

> **Implementation status:** the OIDC issuer, dynamic OIDC provider registry/credentialing portal and reusable `AuthGateway.Bff` implementation are integrated in `master`. The BFF package is not published, its public API contract is not frozen, and `AuthGateway.Templates` remains planned. Automated tests cover PostgreSQL-backed sessions, multi-instance coordination, crash boundaries and Data Protection recovery; production-like operational drills and key-management procedures remain gates. Bounded cleanup and readiness/diagnostic capabilities are implemented. The daily token-entry cleanup worker is integrated and validated; separate 180-day refresh-history and 365-day security-audit purge jobs, telemetry exporters/alerts and issuer-side durable Back-Channel Logout delivery remain open. Neither issuer nor BFF is declared production-ready. See [Project Status](docs/project-status.md) and verify the current branch/CI before operational use.


**Central identity and authentication service for the Rockpedia ecosystem and other applications.**

Auth-Gateway is intended to provide one trusted authentication authority for applications such as [Rockpedia](https://github.com/marcosbrandi/Rockpedia), [AI-Gateway](https://github.com/marcosbrandi/AI-Gateway), and future applications built with different UI and backend technologies.

Auth-Gateway centralizes **authentication and identity**. Each consuming application remains responsible for its own user profile, roles, permissions and business authorization.

> **Current state:** the .NET 11/OpenIddict OIDC issuer and the `AuthGateway.Bff` package implementation are integrated into `master`. The BFF implementation includes durable EF-backed sessions, distributed refresh coordination, RP-Initiated Logout and Back-Channel Logout reception. Its compiled sample and EF persistence tests use PostgreSQL/Npgsql; the reusable EF adapter remains provider-agnostic. The package has **not** been published, its public API contract is not frozen, and neither the issuer nor BFF has been declared production-ready. PostgreSQL/two-instance validation, crash-boundary testing, Data Protection certificate rollover and key-ring backup/restore have automated coverage; bounded expired-session cleanup, opt-in persistence readiness/safe low-cardinality diagnostics and the daily token-entry cleanup worker are implemented; separate refresh-history/audit purge jobs, consumer-owned endpoint exposure, telemetry exporters/alerts and issuer-side durable Back-Channel Logout delivery remain open. A partial static BFF security review has added token-endpoint origin binding, bounded refresh responses, and bounded Back-Channel Logout input; residual cleanup/rate-limit and deployment findings are documented in [BFF Security Review](docs/security/bff-security-review-2026-12-15.md). The reusable Blazor component and `AuthGateway.Templates` package are still planned. A separate executable .NET 11/OpenIddict POC exists on `poc/openiddict-dotnet11`; its browser and multi-process results are isolated POC evidence, not production acceptance. See [Persistent Project Memory](PROJECT_MEMORY.md) and [Project Status](docs/project-status.md).

## Current delivery status

The roadmap uses delivery states rather than provisional percentages. Phase and overall percentages are omitted until the active acceptance criteria have been decomposed into objectively comparable units and reconciled against the codebase under the adopted governance calculation.

| Workstream | Current state |
|---|---|
| Governance and branch lifecycle | Shared [Repo-Governance v1.5.0](https://github.com/marcosbrandi/Repo-Governance/releases/tag/v1.5.0) adopted; 55-ref inventory completed; cleanup workflow correction in PR #82, prior exact-head CI passed and audit amendments await revalidation ([inventory](docs/branch-inventory-2026-12-29.md)) |
| Issuer and OIDC protocol foundation | Integrated and validated |
| External identity federation and administration | Integrated; operational validation remains |
| Consumer BFF implementation | Integrated and validated; package publication and adoption remain |
| Reusable consumer templates | Planned |
| Security, resilience and operations | Partially implemented; retention and operational gates remain |
| Other Providers platform | Direction agreed; contracts and implementation remain planned |

See the [detailed project roadmap](docs/project-roadmap.md) for acceptance criteria, current blockers and next actions, and [project history](docs/project-history.md) for completed milestones.

## What Auth-Gateway provides

- One central account per person, with support for explicitly linking multiple external identities.
- Upstream sign-in providers enabled per client allowlist; which providers are enabled is a usage decision.
- A standard OpenID Connect (OIDC) issuer for registered client applications.
- A hosted sign-in experience that can be used by applications regardless of their UI technology.
- A planned reusable Blazor component package for applications that want to render the provider choices inside their own Blazor page.
- An implemented but unpublished reusable ASP.NET Core BFF package candidate (`AuthGateway.Bff` plus its optional EF Core adapter). Its public API contract remains proposed/not frozen; `AuthGateway.Templates` is still planned.
- Stable consumer identity based on the OIDC `iss` (issuer) and `sub` (subject) claims.

Auth-Gateway is the identity provider **for consuming applications**. Upstream providers are external identity providers **for Auth-Gateway**. These are separate protocol relationships.

## Live UI updates

When an Auth-Gateway UI feature requires one-way server-to-browser updates, SSE is the exclusive approved transport. Commands and authoritative reads remain on HTTP; SignalR is rejected. This does not imply that an SSE endpoint is currently required or implemented. See [ADR-008](docs/decisions/ADR-008-live-ui-updates-sse.md).

## Ways to consume Auth-Gateway

There are two complementary sign-in experiences, both using the same OIDC authorization flow:

1. **Auth-Gateway-hosted sign-in:** the application redirects the user to Auth-Gateway. This is the technology-neutral option and works for web applications that do not use Blazor.
2. **Reusable Blazor component:** a Blazor application places an Auth-Gateway component on its own login page. The component initiates the standard OIDC flow; it does not authenticate directly against upstream providers.

After authentication, the consuming application validates the OIDC result and establishes its own local application session or user context. Its API independently validates access tokens before authorizing protected requests.

For browser applications, the standard integration (ADR-003, accepted 2026-12-12) is a consumer-owned confidential BFF using the reusable packages described in [Reusable Consumer Integration — BFF Libraries and Templates](docs/architecture/reusable-consumer-integration.md). The packages share implementation only: every consumer runs its own BFF and owns its sessions, tokens, persistence and local authorization. The template package is named `AuthGateway.Templates`; consumers do not need to know the BFF implementation detail to start a project.

### Integration overview

| Consumer | Recommended integration | What the user sees |
|---|---|---|
| Blazor WebAssembly | Planned `AuthGateway.Blazor` component, or hosted sign-in redirect | Provider buttons in the app, or Auth-Gateway-hosted page |
| Blazor Server | OIDC server-side web-client flow; optional Blazor component as presentation | Provider buttons in the app, or Auth-Gateway-hosted page |
| ASP.NET Core MVC / Razor Pages | OIDC middleware and hosted sign-in | Auth-Gateway-hosted page |
| Other web SPA | Standard OIDC Authorization Code + PKCE client | Auth-Gateway-hosted page or app-owned sign-in screen that redirects to Auth-Gateway |
| .NET MAUI / native mobile | Native OIDC client using the system browser and PKCE | System browser opens Auth-Gateway |
| Backend API | Validate Auth-Gateway access tokens; do not initiate interactive sign-in in the API | No login UI; the client signs in |

The exact client registration, redirect URIs, scopes, token policy and supported client types must be finalized before implementation. A client must never be able to choose an unregistered redirect URI.

## Practical examples

The following examples use illustrative values. Replace the authority, client ID, callback URL and scopes with values issued for the registered application. Do not copy placeholders into production configuration.

### 1. Blazor application — reusable component

The intended NuGet package is **`AuthGateway.Blazor`**, a Razor Class Library. The public component API is proposed to support a concise declaration such as:

```razor
@* Login.razor *@

<AuthGateway />
```

The consumer selects the providers it wants through configuration, using provider-instance keys discovered from Auth-Gateway, not fixed component parameters. Example:

```json
{
  "AuthGateway": {
    "Authority": "https://auth-gateway.example.com",
    "ClientId": "rockpedia-web",
    "Providers": [ "google", "microsoft" ]
  }
}
```

Another consumer could use `[ "github", "google" ]`. A future configured Microsoft Entra tenant could use an instance key such as `microsoft-workforce`. These are examples, not a claim that Microsoft is currently configured or that Google/GitHub federation is already implemented. The component queries Auth-Gateway for the provider instances permitted for that client, then displays only the intersection with the consumer's configured list. The same package works with providers added later; the consumer only adds a new provider key to configuration when it wants to offer it.

The effective provider list in the embedded component is:

```text
Globally enabled and available provider instances
                 INTERSECT
Provider instances allowed for this OIDC client in Auth-Gateway
                 INTERSECT
Provider keys selected in the consumer application's configuration
```

The component receives only safe presentation metadata. It does not receive upstream endpoints, client IDs or secrets. Provider selection is revalidated by Auth-Gateway when the OIDC authorization request is processed.

Auth-Gateway is authoritative. There are no provider selection flags in the component API. The consuming application selects its preferred subset in local configuration. Auth-Gateway separately enforces the maximum provider allowlist for that OIDC client; the local list can narrow but never expand that server-side policy.

The consuming Blazor application configures its OIDC client once through dependency injection/options, using its registered public client ID and exact callback URI. The component discovers providers allowed by Auth-Gateway at runtime, filters them using `AuthGateway:Providers`, and starts the authorization flow; it does not:

- Call Google or GitHub directly.
- Collect or handle provider passwords.
- Store provider client secrets.
- Issue or validate Auth-Gateway tokens.
- Define the application's local roles or permissions.

**Illustrative configuration (not yet an implemented package API):**

```csharp
// Example only: the final AuthGateway.Blazor configuration API
// and OIDC library have not been selected or implemented.
builder.Services.AddAuthGateway(options =>
{
    options.Authority = "https://auth-gateway.example.com";
    options.ClientId = "rockpedia-web";
    options.CallbackPath = "/authentication/callback";
    options.Scopes = ["openid", "profile"];
});
```

The component is intended to be reusable in Blazor WebAssembly and Blazor Server. Compatibility, callback handling and the exact configuration API will be verified in the package proof of concept. A Blazor Hybrid/MAUI integration must use a native/system-browser OIDC flow where required; it must not assume that the browser component is automatically suitable for native authentication.

### 2. Blazor application — redirect to hosted sign-in

A Blazor application may choose not to render provider buttons itself. It can instead start the normal OIDC challenge and let Auth-Gateway render the sign-in page:

```text
User selects "Sign in"
        |
        v
Blazor application starts OIDC Authorization Code + PKCE
        |
        v
Browser navigates to Auth-Gateway authorization endpoint
        |
        v
Auth-Gateway displays providers allowed for this client
        |
        v
User authenticates with Google or GitHub
        |
        v
Auth-Gateway returns the authorization response
        |
        v
Blazor application completes sign-in
```

This is the simplest UI-independent integration. The hosted page is not embedded in an iframe. Auth-Gateway enforces the server-side provider allowlist. The embedded component additionally applies the consumer's `AuthGateway:Providers` configuration. A narrower local selection can also be sent as an authorization-request hint for hosted login, subject to server-side intersection; that hint never grants access.

### 3. ASP.NET Core MVC or Razor Pages application

A server-rendered ASP.NET Core application uses the standard OIDC middleware. The application is registered as an OIDC client and redirects unauthenticated users to Auth-Gateway.

Illustrative setup:

```csharp
builder.Services
    .AddAuthentication(options =>
    {
        options.DefaultScheme = "Cookies";
        options.DefaultChallengeScheme = "Auth-Gateway";
    })
    .AddCookie("Cookies")
    .AddOpenIdConnect("Auth-Gateway", options =>
    {
        options.Authority = "https://auth-gateway.example.com";
        options.ClientId = "my-server-web-app";

        // The final client type determines whether a confidential
        // client secret or another approved client-authentication
        // method is required. Never put a secret in browser code.
        options.ResponseType = "code";
        options.UsePkce = true;
        options.Scope.Add("profile");
        options.SaveTokens = false;
    });
```

This is a configuration sketch, not a drop-in production recipe. The embedded component's preferred provider subset is configured by the consumer in `AuthGateway:Providers`; the server-side maximum allowlist remains managed in Auth-Gateway. The final secret storage, callback path, scopes, token persistence, logout and refresh behavior depend on the approved client and session policy. Confidential client auth-gateway belong only on the server.

### 4. Backend API — validate access tokens

A backend API does not show a login page and must not trust a user ID supplied by the caller. The frontend obtains an access token through the OIDC flow; the API validates the token and uses its trusted claims to identify the caller.

Illustrative ASP.NET Core API setup:

```csharp
builder.Services
    .AddAuthentication("Bearer")
    .AddJwtBearer("Bearer", options =>
    {
        options.Authority = "https://auth-gateway.example.com";
        options.Audience = "my-api";
        options.RequireHttpsMetadata = true;
    });

builder.Services.AddAuthorization();

var app = builder.Build();

app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/profile", (ClaimsPrincipal user) =>
{
    var subject = user.FindFirst("sub")?.Value;
    return Results.Ok(new { Subject = subject });
}).RequireAuthorization();
```

The issuer, audience, signing keys, token format and claims must match the final Auth-Gateway configuration. The API must validate signature, issuer, audience, expiry and other applicable protocol requirements. It then maps `(iss, sub)` to its own local user and applies its own authorization rules.

### 5. .NET MAUI or another native mobile application

A native application uses a standards-compliant native OIDC client and opens the **system browser** for authentication:

```text
Native app
   |
   | Authorization Code + PKCE
   v
System browser -> Auth-Gateway -> Google / GitHub
   |
   | Registered app redirect / universal link
   v
Native app receives the authorization response
   |
   v
Native app obtains tokens and calls its API
```

Use the platform's secure storage for tokens according to the final mobile security policy. Do not embed the Auth-Gateway login page in a WebView, do not ship a client secret in the mobile application, and do not implement the Google/GitHub OAuth flows separately in each app.

The precise redirect mechanism (custom URI scheme, app/universal link), logout behavior and token renewal policy remain to be specified and tested for each target platform.

### 6. Any other OIDC-compatible web application

A consumer written in another language or framework does not need an Auth-Gateway-specific SDK. It uses standard OIDC discovery and a maintained OIDC client library for its platform:

1. Read the issuer's discovery document at `{authority}/.well-known/openid-configuration`.
2. Configure the registered client ID and exact redirect URI.
3. Use Authorization Code + PKCE for a public browser client.
4. Redirect the browser to the authorization endpoint discovered in metadata.
5. Complete the callback and validate the protocol response using the OIDC library.
6. Send an access token to the API over HTTPS; never send an ID token as an API access token.

Use the Auth-Gateway-hosted sign-in page unless the application has a supported integration component for its own technology.

### 7. Service-to-service applications

Machine-to-machine authentication is **not yet part of the approved initial scope**. Do not assume that a service can use a user's interactive login or that the OAuth Client Auth-Gateway grant is already supported. A future service identity/client-auth-gateway model requires a separate decision covering client registration, credential lifecycle, scopes, audience and revocation.

## Development environment — Aspire + Docker

The current implementation and validation priority is local DEV. **.NET Aspire is mandatory for orchestration and Docker is mandatory for application and infrastructure execution.** The Aspire AppHost is the source of truth for the local application model, dependencies, service references, startup ordering and health-aware orchestration.

All application workloads must run as Docker/container resources. Aspire's default project-resource behavior can launch .NET applications as host processes; that mode is not acceptable for application services in this environment. Container execution must be verified, not inferred from a successful AppHost launch.

AI-Gateway, Auth-Gateway and Rockpedia remain independently runnable. When developed together, they use one shared local PostgreSQL container with a separate database and least-privilege user for each application. They do not share application tables, credentials or migration ownership.

The integrated Aspire AppHost ownership and exact Docker network/service names remain open and will be decided across all three repositories. Docker Compose may be generated or used as an auxiliary interoperability artifact, but it is not a parallel source of truth. See [Aspire + Docker Development Environment](docs/operations/development-environment.md) and [ADR-007](docs/decisions/ADR-007-docker-first-development.md).

## HML and PRD hosting — deferred

HML and PRD topology, domains, hosting, deployment pipelines and shared infrastructure are not being decided in this repository independently. They will be designed together for AI-Gateway, Auth-Gateway and Rockpedia.

The VPS, Nginx, GHCR, GitHub Actions and production Compose material in [Hosting and Deployment](docs/operations/hosting-and-deployment.md) and [ADR-005](docs/decisions/ADR-005-hosting-and-deployment.md) is a future proposal only. It is not the DEV setup and is not an approved HML/PRD architecture.

## Identity and authorization responsibilities

| Concern | Auth-Gateway | Consuming application |
|---|---|---|
| Authenticate a person | Yes | No; redirects/delegates to Auth-Gateway |
| Link Google/GitHub identities to a central account | Yes, through explicit authenticated linking | No |
| Issue OIDC identity/access tokens | Yes | No |
| Validate incoming access tokens | Issuer signs; consumers validate | Yes, for its APIs |
| Create local user profile | No | Yes |
| Define roles and permissions | No shared business roles | Yes |
| Authorize access to application features/data | No | Yes |
| Store application-specific preferences/data | No | Yes |

A consumer identifies a central account by the pair **(`iss`, `sub`)**, not by email. Email and display name are profile attributes and must not be used as stable identity keys.

One Auth-Gateway account may have multiple linked external identities. Linking is explicit: the user must already be authenticated to the existing account and prove control of the new provider identity. Auth-Gateway does not automatically merge or link accounts based on matching email addresses.

## Consumer provider setup wizard

The planned Auth-Gateway administration/developer experience includes a guided page for each registered consumer OIDC client. The authorized client owner can browse provider instances actually available to that client, select which ones the application should offer, save the server-side client allowlist and generate a consumer-safe JSON snippet such as:

```json
{
  "AuthGateway": {
    "Authority": "https://auth-gateway.example.com",
    "ClientId": "rockpedia-web",
    "Providers": [ "google", "microsoft-workforce" ]
  }
}
```

Initial provider examples are Google (`google`) and GitHub (`github`); Microsoft Entra ID (`microsoft-workforce`) is an illustrative future configured instance. Auth-Gateway must populate the live page from its actual registry and policy, and must not describe an unconfigured instance as available. The JSON contains only public consumer settings; it never contains upstream secrets. The local list narrows presentation choices and cannot expand the server-side allowlist.

See [Consumer Application Provider Setup Wizard](docs/architecture/consumer-provider-setup-wizard.md) for the decided workflow and security boundaries.

## External provider administration

Which upstream providers are enabled is a usage/configuration decision; no initial provider set is fixed. The issuer's generic OIDC provider registry and administrator credentialing portal are implemented in `master`: authorized administrators can register, configure, test, enable and disable supported provider instances dynamically; each client is constrained by its server-side provider allowlist.

For standard OIDC providers, the decided configuration includes display name, internal key, issuer/authority, client ID, client secret, scopes and provider-specific settings such as a Microsoft Entra ID tenant. Auth-Gateway validates discovery metadata, generates the upstream callback URI and protects secrets at rest. Each consuming application's owner selects which globally enabled provider instances its OIDC client may use; Auth-Gateway stores and enforces that per-client allowlist.

The intended extensibility is protocol-first: new instances of an already-supported protocol (initially generic OIDC) should not require a code deployment. A new protocol or provider-specific behavior outside the adapter's capabilities still requires implementation and tests. For OIDC, the secret is an OAuth client secret, not an arbitrary API key. Arbitrary endpoints must be validated to prevent SSRF and credential disclosure.

See [Dynamic External Provider Administration](docs/architecture/dynamic-provider-administration.md), [Consumer Application Provider Setup Wizard](docs/architecture/consumer-provider-setup-wizard.md) and [ADR-006](docs/decisions/ADR-006-dynamic-provider-registry.md). The generic OIDC provider registry and administration portal are implemented; production provider configuration and credentialed upstream validation remain operational gates.

## User authentication methods

A new user chooses an enabled provider and authenticates on that provider's own page. Auth-Gateway validates the response and, when the registration policy permits, creates an ordinary User account with the first external identity linked. Auth-Gateway does not collect or store a local password. After sign-in, the user can connect additional provider identities through explicit authorization and enable or disable already-linked identities. Disabling retains the link; unlinking is a separate, security-sensitive action. Users do not supply upstream ClientIds or ClientSecrets: administrators configure those globally.

Users do not need to generate a personal API key to access consumer applications. Consumers use their registered OIDC client and Authorization Code + PKCE, then map the stable `(iss, sub)` identity to a local user. Personal API keys, if ever offered for a separate programmatic API, will be an independent feature and will not replace OIDC.

A sign-in is permitted only when the provider is globally enabled, the requesting consumer OIDC client allows it, and the user's linked identity is enabled. User preferences cannot override global or per-client restrictions.

See [User-Level External Provider Preferences](docs/architecture/user-provider-preferences.md) and [Account Linking Lifecycle](docs/architecture/account-linking-lifecycle.md) and [Account Security Lifecycle Policy](docs/architecture/account-security-lifecycle-policy.md). This account-management capability is proposed and not implemented.

## Auth-Gateway administrators and bootstrap

The administration portal is restricted to designated administrators. The first administrator is bootstrapped through a one-time secret supplied by installation configuration (`Issuer:BootstrapSecret`) with a mandatory expiry. Bootstrap requires an active signed-in account, recent authentication, rate limiting and a one-time persistent consumption record; the secret is consumed permanently and cannot be reused. Email is never proof of identity. After bootstrap, administrators grant or revoke the internal Administrator role by subject; the last administrator cannot be revoked through the portal. New accounts do not gain administrator privileges from upstream provider claims or consumer-application roles. These internal roles are not propagated as Rockpedia or AI-Gateway business roles.

See [Auth-Gateway Account Registration and Administration](docs/architecture/credentials-account-administration.md). The administrator portal and one-time bootstrap flow are implemented in `master`; production rollout and operational validation remain separate gates.

## Technology and architecture direction

- .NET 11 / C# 15
- ASP.NET Core
- PostgreSQL
- OpenID Connect / OAuth 2.0
- Authorization Code + PKCE for interactive browser clients
- OpenIddict 7.x (7.10.1 baseline), used by the implemented issuer; production deployment and operational acceptance remain separate gates
- Clean Architecture dependency boundaries
- Vertical Slice organization for use cases
- Lightweight CQRS with direct handler invocation by default
- Independent deployment, database and release lifecycle

Auth-Gateway and Rockpedia use the same architecture principles. Auth-Gateway remains a separate identity service, not a shared application database.

## Security and integration rules

- Use HTTPS for all production issuer, callback and API communication.
- Register exact redirect URIs; do not use wildcard redirect matching.
- Use Authorization Code + PKCE for public clients.
- Never embed a client secret in Blazor WebAssembly, JavaScript, MAUI or any other distributed client.
- Validate issuer, audience, signature, expiry, state, nonce and PKCE as applicable to the flow.
- Validate access tokens at APIs; do not accept client-supplied user IDs as proof of identity.
- Use `(iss, sub)` as the central identity key; never auto-link by email.
- Keep local roles, permissions and business authorization in each consuming application.
- Do not embed the hosted login page in an iframe.
- Each consumer application configures its preferred provider-instance keys in `AuthGateway:Providers`; the proposed setup wizard saves the server-side client allowlist and generates this local JSON. Auth-Gateway enforces the server-side maximum allowlist. The reusable Blazor component discovers available providers dynamically and exposes no provider-specific parameters.
- Do not log passwords, authorization codes, access tokens, refresh tokens or provider secrets.

## Current status

| Area | Status |
|---|---|
| Project purpose and responsibility boundary | Accepted direction |
| Enabled upstream external providers | Usage decision; not fixed by architecture (2026-12-12) |
| Stable external identity key (`iss` + `sub`) | Accepted direction |
| Multiple external identities per Auth-Gateway account | Cardinality and core linking invariants accepted |
| Consumer-owned local profiles and authorization | Accepted direction |
| OIDC issuer and Authorization Code + PKCE | Implemented in `master`; production rollout and operational acceptance remain open |
| Dynamic external provider administration and generic OIDC adapter | Implemented in `master`; production provider configuration/validation remains an operational gate |
| Auth-Gateway-hosted sign-in and per-client provider allowlist | Implemented in `master`; production rollout remains open |
| Reusable `AuthGateway.Blazor` component / NuGet package | Not yet published; consumer-facing reusable component/package remains separate work |
| OpenIddict selection | Selected by the owner on 2026-12-12 (7.x, minimum 7.10.1), after extensive POC exercise; Duende discarded absent explicit cost approval |
| Token, session, refresh, logout and revocation policy | Implemented in issuer/BFF code; production operational validation remains open |
| Registration and consumer client access policy | Open registration via upstream providers decided 2026-12-12; per-client access and anti-abuse details remain Proposed |
| Native mobile integration details | Open |
| Machine-to-machine authentication | Deferred; not in initial approved scope |
| Production federation and security validation | Not started |

## Repository structure

```text
docs/
  README.md
  architecture/
    account-linking-lifecycle.md
    account-linking-security-policy.md
    account-security-lifecycle-policy.md
    adr-bff-durable-session-and-refresh-coordination.md
    bff-backchannel-logout-poc-evidence.md
    bff-blazor-wasm-integration.md
    bff-durable-session-store.md
    bff-logout-protocol-integration.md
    bff-poc-extraction-review.md
    bff-public-api-contract.md
    bff-refresh-protocol-integration.md
    browser-client-integration.md
    consumer-logout-and-revocation-contract.md
    consumer-provider-setup-wizard.md
    credentials-account-administration.md
    dotnet-oidc-library-evaluation.md
    dynamic-provider-administration.md
    hosted-login-experience.md
    identity-model.md
    logical-persistence-model.md
    oidc-authentication-authorization-lifecycle.md
    oidc-client-registration-policy.md
    oidc-token-session-contract.md
    overview.md
    registration-and-client-access-policy.md
    reusable-blazor-login-component.md
    reusable-consumer-integration.md
    user-provider-preferences.md
    vertical-slice-example.md
  operations/
    development-environment.md
    hosting-and-deployment.md
  decisions/
    ADR-001-responsibility-boundary.md
    ADR-002-external-identity-linking.md
    ADR-003-oidc-protocol-and-client-flow.md
    ADR-004-application-architecture.md
    ADR-005-hosting-and-deployment.md
    ADR-006-dynamic-provider-registry.md
    ADR-007-docker-first-development.md
  research/
    ai-gateway-extraction.md
    oidc-server-library-evaluation.md
  project-status.md
```

See [Hosting and Deployment](docs/operations/hosting-and-deployment.md), [ADR-005](docs/decisions/ADR-005-hosting-and-deployment.md), [Project Status](docs/project-status.md), [Architecture](docs/architecture/overview.md), [Identity Model](docs/architecture/identity-model.md), [Hosted Login](docs/architecture/hosted-login-experience.md), [Dynamic Provider Administration](docs/architecture/dynamic-provider-administration.md), [Reusable Blazor Component](docs/architecture/reusable-blazor-login-component.md), [Browser Client Integration](docs/architecture/browser-client-integration.md) and [OIDC Token, Session and Logout Contract](docs/architecture/oidc-token-session-contract.md), [OIDC Client Registration Policy](docs/architecture/oidc-client-registration-policy.md), and [AI-Gateway Extraction](docs/research/ai-gateway-extraction.md).

## Source material

The first extraction pass is based on AI-Gateway's multi-user workstream:

- Source branch: `feature/models-dev-catalog-persistence`
- Source snapshot: `1c9864a8555d97b2a3554209488b93a0e1a94b25`
- Source PR: [AI-Gateway PR #15](https://github.com/marcosbrandi/AI-Gateway/pull/15) — open and Draft at the time of extraction
- Main source document: [AI-Gateway security design](https://github.com/marcosbrandi/AI-Gateway/blob/feature/models-dev-catalog-persistence/docs/security.md)

The source workstream is not merged into the AI-Gateway consolidated branch. Its implementation and validation status must be described as branch/PR evidence, not as a released or production-deployed authentication service.

## Development policy

- Keep architecture and decision status explicit: Accepted, Proposed, Open, Deferred or Implemented.
- Do not claim implementation from a design document or an open pull request.
- Do not copy AI-Gateway-specific API-key or provider-credential behavior into Auth-Gateway.
- Do not link accounts by email alone.
- Keep provider secrets out of source control, logs, API responses and documentation.
- Apply Clean Architecture dependency boundaries and organize use cases as Vertical Slices, consistently with Rockpedia.
- Use lightweight CQRS and explicit handler invocation; do not add mandatory mediator/message-bus infrastructure.
- Prefer focused classes over large startup files or generic abstractions without a demonstrated need.
- Preserve source links and implementation evidence when extracting decisions from other repositories.


## Persistent project memory — mandatory for every development branch

The repository's durable working memory is [`PROJECT_MEMORY.md`](PROJECT_MEMORY.md). It is **not a main/master-only document**. Every active development branch must update and carry this file whenever substantive code, architecture, test, CI, security or documentation work changes project state. Update it on the branch where the work occurs, record exact commits and verified CI outcomes, and keep branch-specific work distinct. When branches are consolidated, reconcile the memory from all participating branches instead of overwriting one branch's history. Before handoff, verify the branch head and latest relevant CI run, then update the memory and [Project Status](docs/project-status.md). Never record unverified success or secrets. See the memory file for the complete mandatory workflow.
