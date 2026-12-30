# Hosted Login Experience and Client Provider Policy

**Status:** The core centrally hosted login page and client-specific provider selection are integrated in master. Branding and auto-redirect details remain open. The optional reusable Blazor RCL described here remains planned and is not implemented. See the detailed roadmap and current-state audit for the implementation and validation boundaries.  
**Date:** 2026-12-04  
**Owner:** Auth-Gateway  
**Applies to:** Auth-Gateway and registered consuming applications

## 1. Purpose

Auth-Gateway should provide a first-party, centrally hosted sign-in experience for all registered OIDC clients. A consuming application should not need to build, embed or independently maintain its own upstream-provider login screen.

The hosted experience is reached through the normal OIDC authorization flow. The public URL is an entry point to the Auth-Gateway issuer, not a separate authentication protocol or a shortcut around client validation.

Illustrative issuer: https://auth-gateway.example.com

Illustrative standard endpoints:
- OIDC discovery: /.well-known/openid-configuration
- Authorization: /connect/authorize
- Token: /connect/token
- JWKS: published through the discovery document's jwks_uri

Exact public issuer URL and endpoint paths are deployment/library decisions and remain open.

## 2. Hosted login versus embedded component

**Recommendation:** the initial reusable login component is an Auth-Gateway-owned hosted page, not a UI package copied into every consumer and not an iframe.

Reasons:
- Auth-Gateway controls the authentication transaction and provider policy.
- A single implementation provides consistent UX, accessibility, security fixes and branding.
- Consumers avoid provider-specific secrets, callbacks and authentication logic.
- The authorization request carries the registered client context; Auth-Gateway can select the correct login policy.
- An iframe would add cross-origin, cookie, framing and clickjacking complexity and should not be the default integration.

A reusable Blazor RCL is also planned as an optional embedded presentation. It must discover the effective provider list at runtime from Auth-Gateway and must not expose provider-specific parameters (such as Google=true or GitHub=false). The same package must display a newly configured supported provider without a package release or consumer redeployment. It initiates the OIDC flow; Auth-Gateway still owns provider callbacks and the authentication decision.

## 3. Client-specific provider selection

Each registered OIDC client has an explicit provider selection/allowlist. **The consuming application owner chooses which available providers that application will use**, by configuring its registered OIDC client in Auth-Gateway. Auth-Gateway administrators manage the global provider registry; only globally enabled instances can be selected by a client owner. The registry configures protocol adapter, display name, issuer/authority, client ID, client secret, scopes and provider-specific options such as Microsoft tenant. Auth-Gateway validates metadata, generates the upstream callback URI and protects secrets. See [Dynamic External Provider Administration](dynamic-provider-administration.md).

Example policy:

| Provider | Rockpedia | AI-Gateway |
|---|---:|---:|
| Google | Enabled | Enabled |
| GitHub | Disabled | Enabled |

The server-side effective provider set is the intersection of:
1. provider instances configured, globally enabled and operational in Auth-Gateway; and
2. provider instances allowed for the requesting OIDC client.

A consumer application may additionally configure a preferred subset by stable provider-instance keys (for example, `Providers: ["google", "microsoft"]` in its application configuration). Its embedded Blazor component intersects that list with the server-discovered set. This local list is a presentation/selection preference, not a grant. It can narrow the choices but cannot expand the Auth-Gateway client allowlist. If the consumer wants the hosted login page to use the same narrower subset, the OIDC request may carry a provider-selection hint; Auth-Gateway must intersect it with the server allowlist. The hint is not an authorization control and its protocol representation remains to be finalized.

The hosted page obtains its permitted set from Auth-Gateway. The reusable Blazor component also discovers that set dynamically, then applies the consumer application's configured provider-key subset. It receives safe presentation metadata only; it has no compile-time provider list or provider-specific boolean parameters. A newly configured supported provider is discoverable without changing the package; the consumer adds its returned key to local configuration if it wants to offer it.

A provider must not appear for a client unless both conditions are true. The policy is enforced server-side; hiding a button is only presentation and is not a security boundary.

Suggested conceptual configuration:

```yaml
client: rockpedia-web
externalProviders:
  google: true
  github: false
```

This is illustrative documentation, not a committed configuration format or database schema. The `externalProviders` selection is the server-side maximum allowlist for that client. Separately, the consumer may define a local `AuthGateway:Providers` list to narrow what its own UI offers. The local list is not an authorization grant and cannot expand the server-side allowlist.

Provider policy should support:
- enabled/disabled state per client;
- globally unavailable providers;
- safe behavior if a configured provider is temporarily unavailable;
- future providers without adding provider-specific branches or parameters to consumer applications;
- administrative audit of policy changes.

Do not expose provider secrets or provider registration details to consumers or the browser. For OIDC, the credential is an OAuth client secret, not a generic API key. Arbitrary metadata endpoints must be validated against SSRF, DNS-rebinding and credential-exfiltration risks.

Consumer-client owners should be able to manage their provider allowlist and generate the matching local JSON configuration through the [Consumer Application Provider Setup Wizard](consumer-provider-setup-wizard.md). The generated `AuthGateway:Providers` list is a local presentation preference; the server-side client allowlist remains authoritative.

## 4. Authorization flow

1. The consumer starts a standard OIDC Authorization Code + PKCE request.
2. The browser is redirected to Auth-Gateway' authorization endpoint with its registered client_id, exact redirect_uri, requested scopes, state, nonce and PKCE challenge.
3. Auth-Gateway validates the client, redirect URI, allowed grant/response type, requested scopes and protocol parameters.
4. Auth-Gateway resolves the client-specific provider policy.
5. The hosted page displays only providers in the effective provider set, or continues an already selected provider challenge.
6. The user chooses a provider; Auth-Gateway performs the upstream challenge and validates the provider-bound callback.
7. Auth-Gateway resolves or creates the central Account according to registration policy.
8. Auth-Gateway completes the OIDC authorization transaction and redirects only to the validated client redirect URI with an authorization code.
9. The client redeems the code according to its client type and PKCE requirements.

The hosted page must not accept an arbitrary return URL or redirect destination. It must not infer a client from an untrusted returnUrl parameter. The OIDC client_id and registered redirect URI are authoritative.

A valid Auth-Gateway browser session may be reused for SSO, but it never bypasses the requesting client's access/assignment, provider, scope, audience or consent policy. These checks run for every authorization request, including when the user is already signed in. If the current session's authentication provider does not satisfy the requesting client's provider policy, the proposed behavior is fresh authentication through a permitted provider or denial; see [OIDC Authentication, Authorization and Session Lifecycle](oidc-authentication-authorization-lifecycle.md).

## 5. Public URL behavior

The public entry point should be the standard authorization endpoint, not a standalone login form that accepts arbitrary redirect URLs.

A consumer may:
- redirect the browser to the authorization endpoint as part of OIDC; or
- offer a normal “Sign in” link/button that initiates that same authorization request.

A person visiting the Auth-Gateway base URL without an authorization request may see a neutral public landing/help page. It should not create an authenticated consumer session or offer an ambiguous login flow without knowing which client is requesting authentication.

If a convenience login URL is introduced later, it must resolve to a registered client configuration and still initiate the full OIDC protocol. It must not bypass state, nonce, PKCE, redirect URI validation or client provider policy.

## 6. UX and security requirements

- Auth-Gateway owns the login page, provider buttons, error states and accessible presentation.
- Provider labels/logos must reflect configured providers; do not expose disabled providers as selectable.
- Never collect upstream provider passwords in Auth-Gateway. Authentication occurs at the provider.
- Do not place provider secrets, access tokens or refresh tokens in consumer pages.
- Protect the hosted login and account session with HTTPS and appropriate secure cookie settings.
- Apply anti-CSRF protections to state-changing browser operations.
- Validate state, nonce, PKCE and provider callback binding.
- Rate-limit login attempts and provider challenge initiation; add abuse monitoring.
- Do not reveal whether an email/account exists through error messages.
- Record security-relevant provider and client policy changes in the audit trail.
- A consumer's local roles/permissions remain owned and enforced by that consumer.
- The login page must not issue a consumer token merely because upstream sign-in succeeded; the OIDC authorization transaction must be valid for the registered client.

## 7. Relationship to BFF and SPA

The hosted login page is compatible with both a BFF and a browser-based public OIDC client. It does not decide where tokens are stored or how the consumer maintains its application session.

- **BFF:** consumer redirects to Auth-Gateway; after callback, the consumer BFF maintains the browser session and keeps tokens server-side.
- **SPA/public client:** browser client redirects to Auth-Gateway and redeems the authorization code using PKCE; token handling remains a separate security decision.

The BFF remains the preferred consumer integration pattern for evaluation. Hosted login does not remove the need to resolve the consumer's frontend/API domain and cookie topology. The proposed token, session, refresh, logout and revocation contract is documented in [OIDC Token, Session and Logout Contract](oidc-token-session-contract.md).

## 8. Responsibilities

AuthGateway:
- hosts the central login experience;
- owns upstream provider integrations and provider configuration;
- maintains global provider availability;
- maintains per-client provider allowlists, with each consumer application owner selecting providers for its own registered client;
- validates OIDC authorization requests and redirects;
- owns central account/session authentication.

Each consumer:
- registers as an OIDC client;
- initiates the standard authorization flow;
- validates tokens or establishes its BFF session;
- owns local profile, roles, permissions and business authorization;
- never directly invokes upstream provider authentication as a substitute for Auth-Gateway.

## 9. Open decisions

| ID | Decision | Recommendation | Status |
|---|---|---|---|
| LOGIN-01 | Login experience | Auth-Gateway-hosted page | Decided (2026-12-12) |
| LOGIN-02 | Provider policy | Intersection of global provider availability, the requesting client's allowlist and the user's enabled/linked methods | Decided (2026-12-12) |
| LOGIN-03 | Public URL | Standard OIDC authorization endpoint with a hosted login UX | Decided (2026-12-12) |
| LOGIN-04 | Embedded UI/iframe | Do not use; optional Blazor component only presents/initiates, no provider parameters | Decided (2026-12-12) |
| LOGIN-05 | Consumer SDK | Optional redirect helper only, after protocol integration is stable | Deferred |
| LOGIN-06 | Branding | Auth-Gateway baseline branding with client display name/logo from trusted registration | Open |
| LOGIN-07 | Provider selection | User chooses among allowed providers unless a future explicit client policy requests one-provider auto-redirect | Open |

## 10. Implementation gate

Before implementation:
1. Hosted login and per-client provider policy: approved by the owner on 2026-12-12 (item 7).
2. Decide public issuer URL and hosting.
3. Define client registration fields and ownership permissions, including display name, optional logo, consumer-selected allowed providers, generated consumer JSON configuration and exact redirect/logout URIs.
4. Decide account registration, blocked-account and recovery behavior.
5. Decide BFF/SPA client flow and browser cookie/token lifecycle.
6. Verify the chosen UI and OIDC libraries against the no-JavaScript policy.
7. Threat-model authorization, login-CSRF, clickjacking, open redirect, account enumeration and provider callback binding.

This decision adds no OIDC endpoints, UI, database schema, provider configuration or authentication code, and authorizes no implementation.
