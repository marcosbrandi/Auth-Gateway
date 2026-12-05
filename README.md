# Credentials

**Central identity and authentication service for the RockPedia ecosystem and other applications.**

Credentials is intended to provide one trusted authentication authority for applications such as [Rockpedia](https://github.com/marcosbrandi/Rockpedia) and [AI-Gateway](https://github.com/marcosbrandi/AI-Gateway). Users authenticate through supported external identity providers; consuming applications rely on Credentials to establish a stable, verifiable identity.

The service centralizes **authentication and identity**. Each consuming application remains responsible for its own user profile, roles, permissions and business authorization.

> **Current state:** documentation and architecture foundation only. The existing AI-Gateway authentication work is being reviewed and extracted as prior art. Credentials does not yet provide a production OIDC issuer, public registration flow, or validated Google/GitHub federation.

## Goals

- Provide a central authentication authority for multiple independent applications.
- Initially support Google and GitHub as external sign-in providers.
- Remain extensible so additional identity providers can be added without redesigning consumer applications.
- Maintain stable external identity mapping using the identity provider's issuer/provider namespace and immutable subject.
- Issue standard OpenID Connect tokens to registered client applications.
- Support modern browser authentication flows, with Authorization Code + PKCE as the target.
- Keep application-specific authorization in the consuming application.
- Maintain independent deployment, data and release lifecycle.

## Responsibility boundaries

| Credentials owns | Consuming applications own |
|---|---|
| Central account identity | Local application profile |
| External identity federation and linking | Local roles and permissions |
| Authentication and sign-in lifecycle | Business authorization |
| OIDC issuer, client registration and token issuance | Application-specific data and user preferences |
| Central authentication sessions and token lifecycle | Access to application resources |
| Identity security policies | Application-specific account status/policies where required |

Credentials is **not** a shared business-user database for every application. A consuming application maps a validated Credentials identity to its own local user record using the token's issuer and subject.

### Explicit non-goals

- AI-Gateway API keys or inference authentication.
- Upstream AI provider API keys, credential encryption or provider routing.
- Rockpedia roles, catalog administration, ratings or personal collections.
- Generic cross-application RBAC or business permissions.
- Billing, subscriptions or entitlement management.
- A password-based local account system in the initial direction; external identity federation is the planned sign-in mechanism.

## Initial identity providers

- Google
- GitHub

The provider list is extensible. A provider's display name, OAuth/OIDC configuration and provider-specific claim mapping must be isolated behind a provider integration boundary.

External identity is never established by email matching alone. The stable identity key is the external issuer/provider namespace plus its subject. Email and display name are profile attributes, not identity keys.

## Target client flow

~~~text
User
  |
  v
Consuming application (Rockpedia / AI-Gateway)
  |
  | OpenID Connect Authorization Code + PKCE
  v
Credentials
  |
  | External sign-in
  v
Google / GitHub
  |
  | Verified external identity
  v
Credentials account + linked external identity
  |
  | Authorization code / OIDC tokens
  v
Consuming application
  |
  | Validates issuer, audience, signature, expiry and claims
  v
Local application user + local authorization
~~~

Credentials is the central identity provider to applications. Google and GitHub are upstream external identity providers to Credentials. These are two different protocol relationships.

## Technology direction

- .NET 11 / C# 15
- ASP.NET Core
- PostgreSQL
- OpenID Connect / OAuth 2.0
- Authorization Code + PKCE for browser-based clients
- A mature .NET OIDC server library; OpenIddict is a candidate to evaluate, not yet an approved dependency
- Docker-based deployment, with local orchestration and production hosting decisions to be documented separately
- PowerShell-friendly development workflow

The precise hosting topology, client UI/BFF model, token format, refresh-token policy, session/revocation behavior and OIDC library selection remain design decisions.

## Repository structure

~~~text
docs/
  README.md
  architecture/
    overview.md
    identity-model.md
    vertical-slice-example.md
  decisions/
    ADR-001-responsibility-boundary.md
    ADR-002-external-identity-linking.md
    ADR-003-oidc-protocol-and-client-flow.md
    ADR-004-application-architecture.md
  research/
    ai-gateway-extraction.md
  project-status.md
~~~

## Current status

| Area | Status |
|---|---|
| Project purpose and responsibility boundary | Accepted direction |
| Google and GitHub as initial external providers | Accepted direction |
| Stable external identity key (issuer + subject) | Accepted direction |
| Consumer-owned local profiles and authorization | Accepted direction |
| OIDC issuer for consuming applications | Target architecture; not implemented |
| Authorization Code + PKCE | Target architecture; not implemented |
| OpenIddict selection | Candidate; evaluation pending |
| Account linking / multiple external identities | One-to-many cardinality and core linking invariants accepted; operational lifecycle policies remain open |
| Token, session and revocation policy | Open |
| Production hosting and deployment | Open |
| Production security validation | Not started |

See [Project Status](docs/project-status.md), [Architecture](docs/architecture/overview.md), [Identity Model](docs/architecture/identity-model.md), and [AI-Gateway Extraction](docs/research/ai-gateway-extraction.md).

## Source material

The first extraction pass is based on AI-Gateway's multi-user workstream:

- Source branch: feature/models-dev-catalog-persistence
- Source snapshot: 1c9864a8555d97b2a3554209488b93a0e1a94b25
- Source PR: [AI-Gateway PR #15](https://github.com/marcosbrandi/AI-Gateway/pull/15) — open and Draft at the time of extraction
- Main source document: [AI-Gateway security design](https://github.com/marcosbrandi/AI-Gateway/blob/feature/models-dev-catalog-persistence/docs/security.md)

The source workstream is not merged into the AI-Gateway consolidated branch. Its implementation and validation status must be described as branch/PR evidence, not as a released or production-deployed authentication service.

## Development policy

- Keep architecture and decision status explicit: Accepted, Proposed, Open, Deferred or Implemented.
- Do not claim implementation from a design document or an open pull request.
- Do not copy AI-Gateway-specific API-key or provider-credential behavior into Credentials.
- Do not link accounts by email alone.
- Do not trust client-supplied user IDs or authorization claims without validating the token.
- Keep provider secrets out of source control, logs, API responses and documentation.
- Apply Clean Architecture dependency boundaries and organize use cases as Vertical Slices, consistently with Rockpedia.
- Use lightweight CQRS and explicit handler invocation; do not add mandatory mediator/message-bus infrastructure.
- Prefer focused classes over large startup files or generic abstractions without a demonstrated need.
- Preserve source links and implementation evidence when extracting decisions from other repositories.

## Next steps

1. Review the extracted AI-Gateway identity/authentication requirements.
2. Close the Credentials account and linked-external-identity model.
3. Select the OIDC server library and decide the client integration model.
4. Define registration, account linking, session, refresh, logout and revocation behavior.
5. Define the first deployable vertical slice and its security tests.
6. Implement and validate Google/GitHub federation and a first OIDC client.
