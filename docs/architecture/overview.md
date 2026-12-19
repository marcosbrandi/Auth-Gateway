# Architecture Overview

**Status:** target architecture foundation. No production implementation is implied.

## 1. Purpose

Auth-Gateway is a central identity and authentication service. It federates authentication with external identity providers and acts as an OpenID Connect provider for independent applications.

Initial consumers:
- Rockpedia
- AI-Gateway

The architecture must allow additional applications and external identity providers without coupling their business domains. Authorized Auth-Gateway administrators should be able to add and configure instances of already-supported authentication protocols dynamically, without a code deployment for each provider configuration.

## 2. Trust boundaries

There are two distinct identity relationships:

1. **Upstream federation:** Auth-Gateway authenticates a person through Google, GitHub or another configured external identity provider.
2. **Downstream federation:** Auth-Gateway issues an identity/token to Rockpedia, AI-Gateway or another registered OIDC client.

A successful upstream sign-in does not automatically authorize access to a consuming application's business resources. The consumer validates the Auth-Gateway token and applies its own local authorization.

## 3. Logical components

| Component | Responsibility |
|---|---|
| External provider registry and administration | Manages provider instances, protocol adapter selection, configuration, global availability and claim mapping |
| Hosted login experience | Presents the central sign-in page for a validated OIDC authorization request |
| Reusable Blazor component | Provides an optional NuGet Razor Class Library for consumers that want provider buttons embedded in their own Blazor page |
| Reusable consumer integration | Provides optional server-side BFF libraries and consumer-oriented .NET templates; each consumer owns its own BFF instance and session boundary |
| Client provider policy | Restricts which globally available upstream providers each registered OIDC client may use |
| External authentication handlers | Executes provider-specific OAuth/OIDC challenges and callbacks |
| External identity normalizer | Converts provider claims into a canonical external identity without changing the opaque subject |
| Account service | Creates and manages central Auth-Gateway accounts |
| External identity link service | Associates one or more external identities with one central account under explicit rules |
| OIDC server | Publishes discovery/JWKS metadata and handles authorization/token endpoints |
| Client registry | Stores trusted client identifiers, redirect URIs, allowed flows and scopes |
| Session/token lifecycle | Owns authentication sessions, refresh and revocation policy |
| Persistence | Stores central accounts, external identities, client registrations and security events |

The component list is conceptual. It does not prescribe a project-per-component structure or generic abstraction for every row.

## 4. Target authentication flow

1. A user opens a consuming application.
2. The application redirects the browser to Auth-Gateway using OIDC Authorization Code + PKCE.
3. Auth-Gateway resolves the requesting OIDC client's provider allowlist and displays the centrally hosted login page with only providers both globally available and enabled for that client.
4. The user selects an allowed provider; Auth-Gateway starts authentication with that upstream provider.
5. The provider authenticates the user and returns a provider-bound callback.
6. Auth-Gateway validates the callback and provider response, including issuer/provider binding and required claims.
7. Auth-Gateway resolves the external identity by its stable provider namespace and subject.
8. A new account may be created under the registration policy; an existing account is loaded. Account linking is an explicit authenticated operation, never an email-based automatic merge.
9. Auth-Gateway completes the OIDC authorization transaction and returns an authorization code to the exact registered redirect URI.
10. The client redeems the code using the PKCE verifier.
11. The consuming application validates the token's issuer, audience, signature, expiry and required claims, then maps (iss, sub) to its local user.

Auth-Gateway owns the hosted login page and provider selection. A reusable Blazor component may alternatively render provider buttons inside a consumer's own page and initiate the same OIDC flow. Exact consent, registration and account-selection screens remain open. See [Hosted Login Experience and Client Provider Policy](hosted-login-experience.md).

## 5. Dynamic external provider administration

Provider instances are managed through a proposed Auth-Gateway administration UI. The initial generic adapter target is OpenID Connect. Administrators configure display name, stable internal key, issuer/authority, client ID, client secret, scopes and provider-specific options such as a Microsoft tenant. Auth-Gateway validates discovery metadata, generates the upstream callback URI, protects secrets and audits changes. See [Dynamic External Provider Administration](dynamic-provider-administration.md).

This is configuration-driven extensibility, not arbitrary endpoint execution. A new tenant or OIDC-compatible provider configuration can be added without code changes when the generic adapter supports its requirements. A new protocol or non-standard provider behavior still requires a reviewed adapter implementation. For standard OIDC federation, the credential is an OAuth client secret, not a generic API key. Arbitrary metadata endpoints must be protected against SSRF, DNS rebinding and credential exfiltration.

## 5.1 Future direction: Other Providers

**Status: future requirement; not part of the current OIDC implementation phase.**

The provider platform is expected to evolve beyond upstream Identity Providers to support **Other Providers**: any non-identity external service such as music, payments, storage or arbitrary APIs. These are the only two agreed top-level categories: **Identity Providers** and **Other Providers**. Music providers must not become a separate top-level category.

This future capability must be generic and consumer-oriented, not a MusicHub-specific feature. Its design must distinguish:

- **Application-level provider credentials**, granted to a registered consumer application and used for service access (for example API keys or OAuth client-credentials grants).
- **User-delegated provider connections**, where an individual authorizes access to their own provider account (for example OAuth authorization-code flows).

Both are separate from Auth-Gateway's own downstream OIDC login and from upstream OIDC identity federation. The design must define explicit consumer grants, least-privilege scopes, secure credential/token custody, rotation, revocation, auditing, endpoint/SSRF protections and a versioned consumer integration contract. It must not expose long-lived secrets to consumer applications.

The current OIDC provider registry, per-client identity-provider allowlist, ExternalIdentity model, OIDC grants and BFF sessions must not be repurposed as generic Other Provider infrastructure. Existing OIDC behavior and consumers must remain compatible. OAuth 2.0 alone does not classify a service as an Identity Provider; responsibility determines the category.

MusicHub is the first identified consumer requirement: Auth-Gateway would own shared provider registration, grants and credential/delegated-authorization custody, while MusicHub would continue to execute music API requests, normalize metadata and expose Discovery. MusicHub must not depend on this capability until a stable contract is designed, reviewed and implemented.

This requirement is tracked for future prioritization in [GitHub issue #43](https://github.com/marcosbrandi/Auth-Gateway/issues/43). Its prioritization and phase assignment remain under the normal Auth-Gateway workflow; this note does not authorize implementation or advance any current phase.

---

## 6. Consumer integration contract

Each consumer must:
- register as an OIDC client;
- configure the upstream providers permitted for that client in Auth-Gateway;
- redirect users to Auth-Gateway' hosted login through the standard OIDC authorization endpoint, or use the optional Auth-Gateway Blazor component to initiate the same flow;
- never implement upstream provider authentication or treat component parameters as server-side provider authorization;
- use exact registered redirect URIs;
- use Authorization Code + PKCE for browser-based clients;
- validate issuer, audience, signature, expiry, state/nonce and relevant scopes/claims;
- identify the central user by (iss, sub), not email;
- create or resolve its own local profile;
- apply its own roles and permissions;
- avoid trusting client-side role flags or arbitrary user identifiers.

The Auth-Gateway subject is an opaque stable identifier. Consumers must not parse it or assume it is an email, provider subject or database implementation detail.

For browser applications, the proposed reusable integration is described in [Reusable Consumer Integration — BFF Libraries and Templates](reusable-consumer-integration.md). The shared packages provide implementation; each consumer runs and owns its own BFF, session store, cryptographic keys and local authorization. This is a proposed direction, not an approved package API or production implementation.
The current disposable BFF spike has been reviewed for extraction readiness; see [BFF POC Technical Review](bff-poc-extraction-review.md) for concrete findings and the staged extraction plan. The POC remains a separate, non-production branch.
A proposed package API/configuration contract is documented in [AuthGateway.Bff Public API Contract](bff-public-api-contract.md); its names, signatures and security defaults remain subject to implementation and review.
A candidate consumer-owned persistence model for opaque sessions, protected tickets and refresh coordination is documented in [BFF Durable Session Store](bff-durable-session-store.md); no schema or migration is approved. A proposed persistence/refresh decision, including a dedicated BFF EF context and database-backed lease/fencing strategy, is recorded in [ADR: Durable BFF Session Persistence and Refresh Coordination](adr-bff-durable-session-and-refresh-coordination.md); it remains Proposed and unapproved. The consumer-side behavior for distributed single-flight, ambiguous outcomes and fail-closed reauthentication is specified in [BFF Refresh Protocol Integration](bff-refresh-protocol-integration.md). The separate [BFF Logout Protocol Integration](bff-logout-protocol-integration.md) defines the proposed RP-Initiated Logout and Back-Channel Logout contracts, including client isolation, replay protection and local-first revocation; it remains a proposal and neither flow is implemented in the POC. The [Blazor WebAssembly BFF Integration](bff-blazor-wasm-integration.md) contract documents the .NET 11 cookie-credential API, in-memory antiforgery handling and full browser navigation without custom JavaScript; real-browser validation is still required.

## 7. Data ownership and deployment

Auth-Gateway owns its own PostgreSQL database and database user. It may share a PostgreSQL server with other applications, but must not share application tables or rely on cross-database joins.

Each consumer owns its local user profile, role/permission model and business data. There is no direct database dependency between Auth-Gateway and consumers.

HML and PRD hosting provider, public issuer URL, network topology, backup policy and deployment pipeline remain open and will be decided jointly across all three projects. The issuer URL must be stable because it becomes part of the identity trust contract.

A VPS-based Docker Compose topology remains a future deployment proposal only. It does not define DEV and is not an approved HML/PRD decision. See [Hosting and Deployment](../operations/hosting-and-deployment.md) for the proposal and its open questions.

This is a proposed, portable reference. The VPS vendor, issuer hostname, same-host versus external PostgreSQL, TLS automation, key-management implementation and operational targets remain open. No production deployment is implied.

## 8. Security requirements

- External identity key is issuer/provider namespace plus opaque subject.
- Email is an attribute, not an account key.
- Require verified email where the registration or recovery policy depends on email ownership; do not assume every external provider supplies equivalent claims.
- Bind each OAuth callback to the provider that initiated it.
- Validate state, nonce, PKCE, redirect URI and token signature/issuer/audience as applicable.
- Do not accept arbitrary client IDs, redirect URIs, scopes or post-logout redirect URIs.
- Keep access/refresh tokens and client secrets out of logs.
- Use secure cookies and an explicit CSRF defense for browser sessions.
- Define rate limits, abuse controls, account recovery and security-event auditing before public launch.
- Fail closed for inactive, blocked or unresolved identities.

## 9. Application architecture

Auth-Gateway follows the same engineering architecture adopted by Rockpedia: **Clean Architecture for dependency direction, Vertical Slices for use-case organization, and lightweight CQRS where read and write responsibilities differ**. This is a shared engineering convention, not a shared domain model or shared runtime.

- **Domain:** account and external-identity concepts, invariants and security-relevant domain policies; independent of ASP.NET Core, EF Core, provider SDKs and OIDC libraries.
- **Application:** use cases, commands, queries, validation, authorization requirements and ports.
- **Infrastructure:** persistence and external-provider adapters; implements Application ports. OIDC protocol-library integration stays behind an explicit boundary.
- **Host/API:** ASP.NET Core composition, protocol endpoints, callbacks, middleware and transport mapping.
- **Contracts:** explicit management/integration API models where useful. Standard OIDC protocol messages remain owned by the selected standards-compliant implementation.
- **Presentation:** any account-management UI is a separate presentation concern and cannot own security invariants.

Organize use cases by capability and operation (for example, external sign-in, account creation, identity linking/unlinking, client registration and session revocation). Do not create one project per conceptual component or provider.

Use lightweight CQRS: distinguish queries from commands when useful, allow purpose-built read projections, and enforce state-changing identity rules through Application and Domain. Direct handler invocation is the default; no mandatory mediator, message bus, Event Sourcing or distributed CQRS is planned.

The precise project split remains open until the first implementation scaffold demonstrates which boundaries merit separate assemblies.

## 10. Decisions still open

- OIDC server library: OpenIddict (7.x, minimum 7.10.1) selected by the owner on 2026-12-12; OP session/BCL/lifecycle are Auth-Gateway responsibilities.
- Provider administration and generic OIDC adapter capability set; see the dynamic provider administration proposal.
- Public registration and account recovery policy.
- Whether Auth-Gateway exposes a first-party account-management UI in the first release.
- BFF versus SPA client integration and browser token handling.
- Access-token format and lifetime.
- Refresh-token rotation, reuse detection and revocation.
- Central session inventory and logout semantics.
- Account linking, unlinking and provider disconnection lifecycle.
- MFA/passkeys and step-up authentication.
- Client consent, scopes and claims contract.
- Final hosting choices: VPS vendor, public issuer domain, same-host versus external PostgreSQL, TLS automation, secret/key management, backup targets and deployment pipeline details.
