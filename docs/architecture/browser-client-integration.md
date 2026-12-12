# Browser Client Integration — BFF vs SPA Decision Analysis

**Status:** Browser pattern decided by the owner on 2026-12-12 (see decision section below); fine-grained SPA conditions and implementation remain Proposed  
**Date:** 2026-12-04  
**Applies to:** Auth-Gateway and its browser-based consumers, initially Rockpedia.

> **Environment boundary:** DEV always uses .NET Aspire + Docker. The GitHub Pages, custom-domain and VPS examples below are comparative topology scenarios only. They do not select HML or PRD. Those environments will be decided together across AI-Gateway, Auth-Gateway and Rockpedia as part of the shared infrastructure architecture.\n\n## Owner decision — SPA client credentialing (2026-12-12)

Owner decision (2026-12-12, item 3 of the Proposed-contracts review queue), in the owner's words: "O cliente spa deve ser credenciado no site do auth-gateway, criar uma ui para cadastro e credenciamento, com opção admin de block" (the SPA client must be credentialed on the Auth-Gateway site; create a UI for registration and credentialing, with an admin block option). Confirmed interpretation:

- The confidential consumer-owned BFF remains the standard browser pattern (already Accepted in ADR-003).
- A browser SPA (public) client may exist only if it is registered and credentialed through the Auth-Gateway's own client registration/credentialing UI. An SPA without credentialing does not authenticate.
- An administrator can block a credentialed SPA client, revoking its access.
- Minimum derived requirements (requirements only; no schema or UI design is approved by this decision): a client state distinguishing at least active from blocked; issuer-side enforcement so a blocked or uncredentialed client cannot authorize or refresh; and an audit trail of credentialing and blocking actions.
- Building the registration/credentialing UI is future implementation and is not authorized by this decision.

Still **not decided** (proposal/gate for the following queue items, client registration itself was decided in item 5, 2026-12-12): fine-grained SPA conditions such as in-memory-only token handling, no persisted refresh token, strict scopes/audiences/lifetimes, same-site versus cross-site topology, and whether a token-mediating backend is allowed at all. Nothing in this decision approves those conditions.

## 1. Why this decision matters

Auth-Gateway is intended to issue OIDC tokens to consuming applications. Rockpedia's frontend is planned as Blazor WebAssembly, but its HML/PRD hosting topology is not currently being selected. This document compares browser OAuth/OIDC patterns and deployment scenarios without approving an environment.

A Blazor WebAssembly application is still a browser-based application for OAuth threat analysis. The IETF's August 2026 RFC 10017 explicitly says its browser security recommendations apply to WebAssembly runtimes as well as JavaScript runtimes. The user's no-JavaScript implementation rule therefore does not remove browser-origin/XSS or token-exposure concerns.

References:
- [RFC 10017 — OAuth 2.0 for Browser-Based Applications (August 2026)](https://www.rfc-editor.org/rfc/rfc10017.html)
- [RFC 9700 — Best Current Practice for OAuth 2.0 Security (January 2025)](https://www.rfc-editor.org/rfc/rfc9700.html)

RFC 10017 identifies three browser client patterns, ordered from stronger to weaker security properties: Backend for Frontend (BFF), token-mediating backend, and browser-based OAuth client. It applies to WebAssembly runtimes as well as JavaScript runtimes, recommends Authorization Code with PKCE for browser-based clients, and discourages the Implicit grant.

## 2. Options

### Option A — Backend for Frontend (BFF)

The BFF is the OAuth/OIDC confidential client for the browser application.

- Authorization Code + PKCE is handled by the server.
- Access and refresh tokens are kept server-side and associated with a cookie-based browser session.
- The browser receives an opaque session cookie, protected with Secure and HttpOnly.
- The browser sends application requests to the BFF; the BFF forwards approved requests to resource APIs with the appropriate access token.
- The browser never receives OAuth access or refresh tokens.

Security:
- Strongest of the three patterns in RFC 10017.
- Reduces token theft and prevents browser code from independently redeeming authorization codes as a public client.
- Does not prevent malicious code from using the user's active browser session to invoke actions; server-side authorization, CSRF defenses and strict request handling remain mandatory.

Operational cost:
- Requires a server-side component and session lifecycle.
- BFF must proxy or expose explicit backend operations; avoid a generic open proxy.
- Must define CSRF, CORS, cookie, session persistence, revocation, rate-limit and deployment behavior.
- RFC 10017 notes server-side session storage gives strong revocation control but introduces scaling/session-replication considerations.

Fit with Rockpedia:
- The existing Rockpedia API host on the VPS could host Rockpedia's BFF responsibilities, avoiding a separate microservice. This must remain a Rockpedia-owned BFF, not a shared Auth-Gateway BFF: each consumer owns its own application session and API routing.
- Static frontend assets can remain separately hosted, but the browser must call the BFF for authenticated operations.
- GitHub Pages' default project hostname (for example, a project under github.io) and a VPS API hostname are normally cross-site. A BFF cookie in that arrangement can be treated as a third-party cookie and blocked or partitioned by browsers; do not build the security model around that working consistently.
- A custom domain can make the frontend and BFF same-site while still cross-origin, for example app.rockpedia.example and api.rockpedia.example. This can preserve static GitHub Pages hosting, but requires credentialed cross-origin requests, an exact CORS origin allowlist, a mandatory custom request header and/or framework anti-forgery tokens, host-only cookies, and careful subdomain/DNS security.
- Same-site is not the same as same-origin. SameSite=Strict alone does not protect a BFF from a compromised sibling subdomain.
- The strongest/simple browser arrangement is one origin with the frontend and BFF routed under it, for example rockpedia.example/ and rockpedia.example/bff. This likely means serving/proxying the static assets through the VPS or another controlled edge rather than relying on the default GitHub Pages hostname.

### Option B — Token-mediating backend

A server component handles the authorization code exchange and refresh-token custody, but the browser receives access tokens and calls resource APIs directly.

Advantages:
- Refresh tokens and client authentication credentials remain server-side.
- The browser does not handle the full authorization flow or persistent refresh-token lifecycle.
- API calls do not need to be proxied through the backend.

Disadvantages:
- Access tokens are still exposed to browser runtime code and can be stolen or abused by malicious code.
- The browser remains an OAuth bearer-token client for API requests.
- It is weaker than BFF in RFC 10017's threat analysis.

Fit:
- May reduce proxying complexity while avoiding browser-held refresh tokens.
- Still requires a server component, a secure browser-to-token-mediating-backend session, CSRF protection and strict origin policy.
- It is not equivalent to a BFF and should not be described as one.

### Option C — Browser-based public OIDC client (SPA)

Blazor WebAssembly directly performs Authorization Code + PKCE as a public client and calls the Rockpedia API with access tokens.

Advantages:
- No additional BFF server component.
- Natural fit for static GitHub Pages hosting.
- Fewer server-side moving parts.

Disadvantages:
- Browser code handles access tokens; browser storage is not a secure secret store.
- Malicious code executing in the application's origin can access tokens or perform authorized actions.
- Refresh-token issuance/rotation, if supported, requires careful public-client policy and does not eliminate malicious-code risks.
- The client ID is public; a client secret cannot be embedded in a WASM bundle.
- The API must enforce issuer, audience, signature, expiry, scope/role and resource ownership on every request.

If selected, require Authorization Code + PKCE, exact redirect URI registration, state/nonce validation, strict token scope/audience/lifetime, no Implicit grant, and a deliberate token-storage policy. Do not store refresh tokens in localStorage. Prefer in-memory access-token handling where viable; persistence/renewal must be reviewed against current IETF guidance.

## 3. Recommendation

**Recommend Option A (BFF) as the preferred security architecture for authenticated browser applications, subject to a deployment feasibility review.**

Reasons:
1. Auth-Gateway is a shared identity platform and should offer a strong default to multiple consuming applications.
2. Rockpedia includes private collection data and privileged catalog-administration operations.
3. Keeping OAuth tokens out of browser code reduces token-exfiltration risk.
4. The current VPS-hosted API provides a plausible place to implement BFF responsibilities without introducing a separate microservice.

However, this recommendation is not yet an accepted decision. The current static GitHub Pages hosting plan creates a real origin/cookie topology question. A custom domain with app and API/BFF subdomains is a plausible compromise that may preserve GitHub Pages while keeping the browser and BFF same-site, but it is cross-origin and needs explicit CORS/CSRF controls. Do not implement BFF until the domain topology is chosen and tested.

If static hosting must remain exactly as currently planned and a same-site BFF topology cannot be achieved, compare Option B and Option C explicitly rather than quietly falling back to SPA tokens. Security requirements must not be weakened by deployment convenience.

## 4. Shared versus application-specific responsibility

AuthGateway:
- Acts as OIDC authorization server and upstream Google/GitHub federation broker.
- Registers each consuming client with exact redirect URIs, grant types, scopes, audiences and logout URIs.
- Issues stable issuer/subject identities.
- Applies central authentication, account and session policies.

Each consumer:
- Owns its BFF or public-client integration.
- Owns local profile, roles, permissions and business authorization.
- Validates the Auth-Gateway issuer and intended audience at its resource API.
- Does not trust UI visibility or client-side role checks as authorization.
- Does not use provider email as a local account key.

Rockpedia:
- If BFF is selected, its API host may combine resource-server and BFF responsibilities while keeping those responsibilities in separate application modules.
- Catalog APIs remain the resource boundary; the BFF must not become a generic proxy to arbitrary hosts or paths.

## 5. No-JavaScript policy implications

- Blazor WebAssembly remains subject to the browser-based OAuth threat model even though application code is C#/.NET.
- No custom JavaScript is authorized by this analysis.
- Any OIDC library or component must be inspected for JavaScript interop and browser storage behavior.
- If a required OIDC flow cannot be implemented without JS interop, document the exact limitation and evaluate alternatives; do not silently add JS.
- Browser security still requires secure dependency management, output encoding, CSP where supported by hosting, HTTPS, strict redirect URI registration and server-side authorization.

## 6. Domain and hosting topology options

| Option | Example | GitHub Pages | Cookie/BFF implications | Assessment |
|---|---|---|---|---|
| A. Same origin | rockpedia.example for UI, /bff and /api routed to VPS/edge | Not as a direct browser-to-pages deployment; static assets must be served or proxied through the controlled origin | Simplest cookie and browser request model; no cross-origin API calls | Best security/operational simplicity if changing static hosting is acceptable |
| B. Same-site sibling subdomains | app.rockpedia.example on GitHub Pages; api.rockpedia.example on VPS hosting BFF/API | Yes, with a custom domain and correct DNS/HTTPS setup | Cross-origin but same-site; credentialed CORS, exact origin allowlist, custom header/anti-forgery defense and host-only cookie required | Promising compromise; must be browser-tested and protect all sibling subdomains |
| C. Cross-site default hosting | username.github.io/project and api.example.net | Yes, unchanged | Cross-site cookie behavior may be blocked/partitioned; BFF session reliability cannot be assumed | Do not select for cookie-based BFF without a different controlled topology |

Important details for Option B:
- The browser sends requests to the BFF origin with credentials enabled; the BFF accepts only the exact configured frontend origin.
- The BFF cookie remains host-only on api.rockpedia.example; do not broaden its Domain attribute to the parent domain merely to share it with the frontend.
- Require a non-simple custom header on state-changing browser requests and enforce anti-forgery validation. CORS alone does not protect endpoints that accept simple form submissions.
- SameSite=Strict does not protect against a compromised sibling subdomain, because sibling subdomains are same-site. Treat every subdomain and DNS record as part of the security boundary; prevent dangling DNS/custom-domain takeover.
- OIDC callback/correlation cookies and response mode must be tested independently from the main BFF session cookie.

The recommendation is to test Option B first if retaining GitHub Pages is important, and compare it with Option A before implementation. Option C should not be the assumed production topology.

## 7. Decisions still required

| ID | Decision | Recommendation | Status |
|---|---|---|---|
| OIDC-01 | Browser client pattern | Confidential BFF standard; SPA only if credentialed via the Auth-Gateway registration/credentialing UI, with admin block | Decided (owner, 2026-12-12) |
| OIDC-02 | Static hosting compatibility | Evaluate custom domain and same-origin/same-site topology before implementation | Open |
| OIDC-03 | BFF placement | Initially evaluate co-hosting with each consumer API rather than a shared generic BFF | Proposed |
| OIDC-04 | Token storage if SPA selected | No localStorage refresh tokens; prefer in-memory access token and strict lifecycle | Proposed |
| OIDC-05 | Token-mediating backend | Keep as fallback alternative, not equivalent to BFF | Proposed |
| OIDC-06 | Client registration | Exact redirect URI, post-logout URI, scopes, audience and grant allowlists | Required design work |
| OIDC-07 | OIDC library | OpenIddict selected by the owner on 2026-12-12 (7.x, minimum 7.10.1) | Decided |

## 8. Related protocol contracts

The BFF/browser topology analysis must be read together with the proposed [OIDC Token, Session and Logout Contract](oidc-token-session-contract.md) and [OIDC Client Registration and Delegated Management Policy](oidc-client-registration-policy.md). The former defines token/session/logout semantics; the latter defines client types, redirect URI governance, audiences/scopes and delegated management. Neither is approved for implementation yet.

## 9. Implementation gate

Before code:
1. Confirm the public frontend domain and API/BFF domain topology.
2. Decide whether Rockpedia can use a same-origin BFF or a secure same-site custom-domain arrangement.
3. Define cookie attributes, CSRF defense, CORS allowlist and session persistence.
4. Define access-token audience/scope/lifetime, refresh rotation and revocation.
5. Verify the chosen Blazor/OIDC libraries against the no-JavaScript rule.
6. Run a threat-model review and an isolated end-to-end OIDC proof of concept.

No OIDC package, token storage, cookie, client registration, API authentication or deployment is changed by this analysis.


## 10. Initial consumer alignment — Rockpedia

Rockpedia's accepted frontend technology is Blazor WebAssembly. That technology choice does not imply that the browser must be the OAuth client or that tokens should be exposed to browser code.

The Rockpedia target architecture previously described the browser directly initiating Authorization Code + PKCE. This analysis recommends a confidential BFF as the stronger security direction. These are alternative client patterns, not interchangeable descriptions of the same flow.

The browser-pattern decision was closed by the owner on 2026-12-12 (see the decision section at the top); the remaining integration status is:
- Confidential consumer-owned BFF is the standard browser pattern.
- A direct public Blazor WebAssembly (SPA) client may exist only if registered and credentialed through the Auth-Gateway client registration/credentialing UI, and an administrator can block it; an uncredentialed SPA does not authenticate.
- A token-mediating backend remains an undecided alternative (proposal/gate), not an approved pattern.
- If BFF is selected, it belongs to Rockpedia and may be hosted as modules in its existing API host; Auth-Gateway must not become a shared consumer BFF.
- No hosting domain, origin topology, cookie policy or HML/PRD target is selected by this analysis.

See Rockpedia's [Auth-Gateway Integration Contract](https://github.com/marcosbrandi/Rockpedia/blob/foundation/architecture/docs/architecture/auth-gateway-integration-contract.md) for the consumer-side responsibilities and implementation gates.

Do not implement a client flow or install an OIDC package until the consumer pattern, token/session contract, client registration and browser security requirements are approved.
