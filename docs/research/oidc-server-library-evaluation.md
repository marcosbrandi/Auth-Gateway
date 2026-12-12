# OIDC Server Library Evaluation

**Status:** research completed; recommendation for a proof of concept only.  
**Date:** 2026-12-04  
**Decision:** OpenIddict is the preferred candidate for a focused technical proof of concept. It is not yet an approved production dependency.

## 1. Evaluation scope

Auth-Gateway is intended to be the OIDC issuer for Rockpedia, AI-Gateway and future independent applications. Google and GitHub are upstream identity providers; Auth-Gateway is the downstream identity provider for its client applications.

The initial protocol target remains:

- OpenID Connect over OAuth 2.0.
- Authorization Code flow with PKCE for interactive user sign-in.
- Exact redirect URI allowlists.
- Discovery metadata and JWKS.
- Stable consumer identity based on `(iss, sub)`.
- Central token and authorization lifecycle, with consumer-owned local authorization.

This evaluation compares implementation fit, licensing, persistence, extensibility and operational responsibility. It does not replace a security review or a working interoperability test.

## 2. OpenIddict

### Fit with the target architecture

OpenIddict provides separate client, server and token-validation stacks. Its ASP.NET Core integration supports Minimal APIs, controllers, Razor Pages and middleware-based applications. The official compatibility matrix explicitly lists ASP.NET Core/.NET 11.

Relevant capabilities confirmed in the official documentation:

- Authorization Code flow and PKCE, including global or per-client PKCE enforcement.
- ASP.NET Core integration and passthrough handlers, allowing application-owned user interaction and authorization logic.
- Client integration with external OAuth/OIDC providers; the WebIntegration package documents support for more than 100 providers, including GitHub.
- Entity Framework Core persistence for applications, authorizations, scopes and tokens.
- Token entries and authorization records, enabling lifecycle tracking and revocation.
- Asymmetric signing auth-gateway, discovery/JWKS and multiple registered keys to support key rotation.
- Optional reference access/refresh tokens; ordinary JWT/Data Protection tokens can also be revoked while token storage remains enabled.

OpenIddict is released under Apache License 2.0, including commercial use.

### Important limitation: it is a framework, not a turnkey identity product

The project explicitly describes itself as a framework requiring application code to become operational. Auth-Gateway must still implement and secure:

- Login, account selection, registration and consent UX.
- Account resolution and external identity linking.
- Claims and scopes policy.
- Client registration and lifecycle.
- Session, refresh-token and logout policy.
- Key provisioning, rotation, backup and incident recovery.
- Rate limiting, abuse detection, auditing and operational monitoring.

The library provides protocol machinery; it does not decide Auth-Gateway' identity or business policies.

### Fit assessment

| Requirement | Assessment |
|---|---|
| .NET 11 / ASP.NET Core | Supported by official compatibility matrix |
| Minimal API architecture | Supported |
| Authorization Code + PKCE | Supported; server can enforce PKCE |
| Google/GitHub upstream federation | Supported through client/provider integration; provider-specific behavior still needs validation |
| PostgreSQL persistence | Feasible through EF Core provider and OpenIddict EF Core stores |
| Client-specific scopes/permissions | Supported by application/client metadata and permissions |
| Token storage and revocation | Supported; immediate revocation checks have runtime/database trade-offs |
| Key rotation | Supported by registering multiple signing/encryption auth-gateway; operations remain our responsibility |
| Custom identity model | Supported through custom stores/entities and application-owned handlers |
| License cost | Apache 2.0; no production runtime license fee |
| Turnkey management UI | Not included in the core framework |
| Operational/security responsibility | Remains with Auth-Gateway |

## 3. Duende IdentityServer

Duende IdentityServer is a mature ASP.NET Core OIDC/OAuth framework and a credible alternative. It offers a more productized set of capabilities and commercial support options.

However, production use generally requires a paid license. A free Community Edition exists for qualifying startups and non-profits, but eligibility must be verified against the current terms and the actual organization. We must not assume Auth-Gateway qualifies.

This licensing dependency is a material disadvantage for a self-hosted project whose objective includes predictable operating cost. If the organization qualifies for Community Edition, Duende should remain a viable alternative and may deserve a second comparison based on support and operational features.

## 4. Other alternatives

- **Keycloak:** mature, open-source identity and access management server. It would reduce the amount of protocol-server code we own, but introduces a separate runtime, configuration model, operational lifecycle and integration boundary outside the .NET application. It should be reconsidered if a turnkey administration and identity-management product becomes more important than a .NET-native implementation.
- **ASP.NET Core authentication middleware alone:** useful for upstream Google/GitHub sign-in and for validating tokens, but it is not itself an OIDC authorization server. It cannot replace the server component required by Auth-Gateway.
- **Custom OIDC implementation:** rejected. Implementing protocol endpoints, cryptography, token validation and lifecycle from scratch would create unnecessary security risk.

## 5. Recommendation

Proceed with **OpenIddict as the preferred proof-of-concept candidate**, subject to the following gates:

1. Confirm the actual stable NuGet package versions and dependency compatibility for the selected .NET 11 SDK at implementation time.
2. Build a throwaway or isolated proof of concept for Authorization Code + PKCE with one public client and one confidential client.
3. Verify OIDC discovery, JWKS, issuer/audience validation and exact redirect URI enforcement.
4. Verify Google and GitHub upstream sign-in, including provider callback binding and stable subject extraction.
5. Verify PostgreSQL/EF Core persistence, refresh-token behavior, token revocation and key rotation.
6. Test multiple Auth-Gateway instances sharing the same persistent stores and signing/encryption keys.
7. Review security-sensitive configuration and operational runbooks before accepting the library.

The proof of concept must be disposable or isolated: it must not introduce production schema, migration history, secrets or protocol endpoints into the main implementation before the decision is accepted.

## 6. Open decisions not answered by library selection

Selecting OpenIddict would not decide:

- BFF versus SPA client integration or browser token storage.
- Public versus confidential client policy for each consumer.
- JWT versus reference access tokens.
- Access-token and ID-token lifetimes.
- Refresh-token rotation, reuse detection and absolute/sliding expiration.
- Immediate revocation requirements and acceptable validation latency.
- Central session inventory, single logout and revocation propagation.
- Claims, scopes, userinfo and consent policy.
- Key custody, rotation schedule, backup and recovery.
- Account linking, unlinking and recovery lifecycle.

These remain separate architecture decisions.

## 7. Sources

Official project and documentation sources reviewed on 2026-12-04:

- [OpenIddict ASP.NET Core integration and supported runtimes](https://documentation.openiddict.com/integrations/aspnet-core)
- [OpenIddict introduction and server architecture](https://documentation.openiddict.com/introduction)
- [OpenIddict Authorization Code flow and PKCE](https://documentation.openiddict.com/configuration/proof-key-for-code-exchange)
- [OpenIddict external web-provider integrations](https://documentation.openiddict.com/integrations/web-providers)
- [OpenIddict EF Core integration](https://documentation.openiddict.com/integrations/entity-framework-core)
- [OpenIddict token storage and revocation](https://documentation.openiddict.com/configuration/token-storage)
- [OpenIddict signing/encryption auth-gateway and key rotation](https://documentation.openiddict.com/configuration/encryption-and-signing-auth-gateway)
- [OpenIddict project repository and Apache-2.0 license](https://github.com/openiddict/openiddict-core)
- [Microsoft Learn: community OSS authentication options](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/community)
- [Duende IdentityServer licensing](https://docs.duendesoftware.com/general/licensing/)
- [Duende Community Edition](https://duendesoftware.com/products/communityedition)

## 8. Validation disclaimer

This is a documentation-based evaluation. No package was installed, no code was compiled, no OIDC flow was executed, no provider auth-gateway were used and no production behavior was validated.
