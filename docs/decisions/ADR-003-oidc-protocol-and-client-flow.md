# ADR-003: OIDC Protocol and Client Flow

- **Status:** Accepted (core) — owner decision 2026-12-12, item 1 of the Proposed-contracts review queue
- **Date:** 2026-12-04; accepted 2026-12-12

## Context

Auth-Gateway must authenticate users centrally and provide a standard integration contract for independent applications. AI-Gateway currently performs provider sign-in directly for its own browser UI and issues an application-specific cookie; that implementation is not a central OIDC issuer.

## Decision

- Auth-Gateway will act as an OpenID Connect Provider for registered consuming applications.
- Auth-Gateway will host the central login experience; consumers initiate it through the standard OIDC authorization endpoint rather than embedding upstream provider login screens.
- Each client will have an explicit upstream-provider allowlist. The effective set is the intersection of globally configured/available providers and the providers enabled for that client. Enforcement is server-side.
- Which upstream external identity providers are enabled is a usage decision, not a construction decision (owner decision 2026-12-12); this ADR does not fix an initial provider set.
- Browser-based clients will use Authorization Code flow with PKCE (S256), including confidential BFF clients.
- A confidential, consumer-owned BFF is the standard browser architecture. Static-hosting/SPA exceptions, exact origin/site topology, cookies, CSRF and CORS remain open in the queue below.
- OIDC client registration, Client Manager delegation, exact redirect URI governance, resource audiences and least-privilege scopes follow the [OIDC Client Registration and Delegated Management Policy] (decided in queue item 5, 2026-12-12; scope/audience details remain Proposed)(../architecture/oidc-client-registration-policy.md).
- ID Tokens are for the OIDC client; Access Tokens are issued for explicit resource audiences and validated by the corresponding APIs. Consumer business roles and permissions remain local.
- Redirect URIs and post-logout redirect URIs will be exact allowlisted values.
- Consumers will validate issuer, audience, signature, expiry, state, nonce and required claims as applicable.
- The proposed end-to-end login, SSO reuse, per-client authorization, refresh and logout lifecycle is documented in [OIDC Authentication, Authorization and Session Lifecycle](../architecture/oidc-authentication-authorization-lifecycle.md); it remains proposed and does not close the listed owner decisions.
- Auth-Gateway will publish OIDC discovery metadata and signing keys through standard discovery/JWKS endpoints.
- Client-specific scopes and claims will be deliberately defined; consumers retain local authorization.

OpenIddict (7.x line, minimum 7.10.1, Apache-2.0) is the selected issuer library — owner decision 2026-12-12, item 2 of the review queue, after extensive exercise in the isolated POC. OP session, Back-Channel Logout and lifecycle are Auth-Gateway responsibilities (own extension, as proven in the POC). Duende IdentityServer is discarded; reopening it requires explicit owner approval of cost. The comparison is recorded in [.NET OpenID Provider Library Evaluation](../architecture/dotnet-oidc-library-evaluation.md). Selecting the library does not authorize adding packages to production code, schema, implementation or deployment.

## Not decided

Decided since acceptance (owner, 2026-12-12): issuer library (item 2, OpenIddict), SPA credentialing (item 3), client registration and client authentication (item 5 — request + administrator approval, limited Client Manager delegation, anti-SSRF destination governance, strong secret shown once/hash-only with assisted rotation, `private_key_jwt` optional, mTLS out for now, per-environment registrations, suspension/block and audit), and token/session lifecycle (item 4 — SSO reuse with independent checks, consent only for sensitive scopes, single grant per user+client, central session 8h idle / 7d absolute, local session up to the central ceiling, JWT access token of 5 minutes, code of 2 minutes single-use, atomic refresh rotation without grace window, `offline_access` off by default, local sign-out by default with explicit sign-out-everywhere). See [OIDC Authentication, Authorization and Session Lifecycle](../architecture/oidc-authentication-authorization-lifecycle.md) and [OIDC Token, Session and Logout Contract](../architecture/oidc-token-session-contract.md).

Still open:

- ID-token lifetime, audiences/scopes/claims and userinfo contract.
- Fine-grained SPA conditions (token storage, topology) beyond credentialing.
- Cookie attributes, CSRF and CORS for same-origin or same-site cross-origin deployments.
- Hosted login branding, client display-name/logo policy and provider-selection UX.

## Approval gate

Accepting this core does not close the "Not decided" list above and does not authorize implementation: do not add an OIDC server package, create token persistence schema, publish packages, deploy or expose protocol endpoints until the remaining queue items are reviewed and accepted item by item. (Library selection, formerly the first of them, was decided on 2026-12-12: OpenIddict.)
