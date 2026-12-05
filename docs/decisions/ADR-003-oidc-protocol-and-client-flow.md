# ADR-003: OIDC Protocol and Client Flow

- **Status:** Proposed
- **Date:** 2026-12-04

## Context

Auth-Gateway must authenticate users centrally and provide a standard integration contract for independent applications. AI-Gateway currently performs provider sign-in directly for its own browser UI and issues an application-specific cookie; that implementation is not a central OIDC issuer.

## Proposal

- Auth-Gateway will act as an OpenID Connect Provider for registered consuming applications.
- Auth-Gateway will host the central login experience; consumers initiate it through the standard OIDC authorization endpoint rather than embedding upstream provider login screens.
- Each client will have an explicit upstream-provider allowlist. The effective set is the intersection of globally configured/available providers and the providers enabled for that client. Enforcement is server-side.
- Google and GitHub will initially act as upstream external identity providers to Auth-Gateway.
- Browser-based clients will use Authorization Code flow with PKCE (S256); confidential BFF clients should also use PKCE.
- A confidential BFF is the preferred browser architecture for evaluation. Static-hosting compatibility, exact origin/site topology, cookies, CSRF and CORS must be resolved before approval.
- OIDC client registration, Client Manager delegation, exact redirect URI governance, resource audiences and least-privilege scopes will follow the proposed [OIDC Client Registration and Delegated Management Policy](../architecture/oidc-client-registration-policy.md).
- ID Tokens are for the OIDC client; Access Tokens are issued for explicit resource audiences and validated by the corresponding APIs. Consumer business roles and permissions remain local.
- Redirect URIs and post-logout redirect URIs will be exact allowlisted values.
- Consumers will validate issuer, audience, signature, expiry, state, nonce and required claims as applicable.
- The proposed end-to-end login, SSO reuse, per-client authorization, refresh and logout lifecycle is documented in [OIDC Authentication, Authorization and Session Lifecycle](../architecture/oidc-authentication-authorization-lifecycle.md); it remains proposed and does not close the listed owner decisions.
- Auth-Gateway will publish OIDC discovery metadata and signing keys through standard discovery/JWKS endpoints.
- Client-specific scopes and claims will be deliberately defined; consumers retain local authorization.

OpenIddict is a candidate .NET implementation. It has not yet been selected. The comparison of OpenIddict and Duende, including BFF and persistence implications, is recorded in [ .NET OpenID Provider Library Evaluation](../architecture/dotnet-oidc-library-evaluation.md). The evaluation remains Proposed; the POC and owner review are required before package selection.

## Not decided

- OpenIddict versus another mature OIDC server implementation.
- JWT versus reference access tokens.
- Access-token and ID-token lifetimes.
- Refresh-token rotation, reuse detection and storage.
- BFF versus SPA architecture and browser token storage.
- Token format (JWT versus reference), audiences/scopes/claims, access-token lifetime and refresh-token policy.
- Consumer-local sessions, issuer sessions, RP-Initiated/Back-Channel Logout and revocation propagation.
- Cookie attributes, CSRF and CORS for same-origin or same-site cross-origin deployments.
- Hosted login branding, client display-name/logo policy and provider-selection UX.
- Consent, scopes, claims and userinfo contract.
- Single logout, back-channel logout and revocation propagation.
- Client authentication method and public/confidential client registration policy.

## Approval gate

Do not add an OIDC server package, create token persistence schema or expose protocol endpoints until the library and client integration decisions are reviewed and accepted.
