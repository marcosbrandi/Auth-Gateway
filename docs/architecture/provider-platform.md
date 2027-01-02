# Extensible Provider Platform

**Status:** Architecture proposal based on owner direction (2026-12-17; absorbed into master 2027-01-02 from PR #42; tracked by issue #43 and criteria P6-02a..P6-10). The top-level categories and platform purpose are agreed; the generalized model, contracts and implementation are not yet approved or implemented.

## 1. Purpose and product boundary

Auth-Gateway is intended to be a shared authentication and external-provider platform for independent applications. Any application that requires user authentication can register as a consumer and use Auth-Gateway as its central identity provider.

Auth-Gateway has two top-level provider categories:

- **Identity Providers** — systems that authenticate a person and establish an upstream identity.
- **Other Providers** — every external provider that is not an Identity Provider, regardless of business domain. Music, payments, storage, messaging and arbitrary APIs are examples, not separate top-level categories.

Do not introduce a top-level “Music Providers” category. Do not treat every OAuth-enabled API as an Identity Provider: classification depends on the provider's responsibility and the trust contract, not merely on the protocol.

The platform should share provider lifecycle and security infrastructure while keeping category-specific capabilities, adapters, credentials and authorization/token lifecycles separate.

## 2. Auth-Gateway as the identity provider for consumer applications

A consumer application integrates with Auth-Gateway, not independently with every upstream identity provider.

Target flow:

1. An application registers as an Auth-Gateway client and configures the identity providers it is permitted to offer.
2. The application sends the user to Auth-Gateway using the registered OIDC client flow.
3. Auth-Gateway presents the available sign-in choices and delegates authentication to the selected Identity Provider.
4. Auth-Gateway validates the upstream response and resolves the external identity.
5. Auth-Gateway applies its own account, linking, registration and security policies.
6. Auth-Gateway completes the downstream OIDC flow and issues tokens for the requesting application.
7. The consumer validates the Auth-Gateway token and applies its own local authorization, roles and business permissions.

Auth-Gateway remains the downstream issuer and central session/token authority. An upstream provider's tokens must not simply be forwarded to the consumer as if they were Auth-Gateway tokens.

A successful upstream sign-in establishes identity; it does not automatically grant access to a consumer application's business resources.

## 3. Identity Providers: standards and custom authentication APIs

An Identity Provider may be a commercial identity service, an organization's identity platform, or an API developed by the owner.

Examples include a standards-compatible OIDC provider, a corporate identity service, a future first-party API that authenticates users for one of the owner's applications, or a proprietary identity API that exposes a verifiable authentication and identity contract.

### Protocol handling

- Prefer OpenID Connect for upstream identity federation whenever available.
- OAuth 2.0 alone is an authorization framework, not an identity assertion. Do not infer a user's identity from an arbitrary OAuth access token. A supported non-OIDC provider needs a reviewed adapter and a documented, trustworthy identity endpoint/response contract.
- A proprietary authentication API can be supported through a dedicated adapter. The adapter must validate the authentication result, establish a stable issuer/provider namespace and immutable subject, and safely bind the callback/transaction to the initiating provider.
- Never use email alone as the external identity key. The canonical identity key remains provider/issuer namespace plus exact opaque subject.
- Do not let administrator-entered arbitrary URLs or scripts become executable authentication logic.

A new provider instance that uses an already-supported protocol should be configurable as data. A genuinely new protocol or provider-specific authentication behavior requires reviewed code, tests and deployment.

## 4. Other Providers: all non-identity integrations

Other Providers represent external systems consumed by applications or, where supported, by users acting through applications.

Possible authentication mechanisms include static API keys or client secrets, OAuth 2.0 Client Credentials, user-delegated OAuth 2.0 authorization and refresh tokens, signed requests, or a custom adapter for a documented proprietary scheme.

The presence of OAuth does not make a service an Identity Provider. For example, a music catalog API that uses OAuth to authorize access to its catalog remains an Other Provider.

Auth-Gateway should centrally manage the provider connection lifecycle and protect credentials/tokens. Whether consumers call an Auth-Gateway broker/proxy, request narrowly scoped short-lived credentials, or use another mediated contract remains an explicit design decision. Raw long-lived secrets must never be exposed to browser code or indiscriminately returned to consumer applications.

## 5. Shared management foundation and separated execution models

The shared foundation may provide stable provider definitions and keys; provider instance registration and configuration; global enable/disable and lifecycle state; capability and supported-authentication metadata; secure secret references, encryption/key management and rotation; connection tests and diagnostics; audit events and operational status; consumer/application authorization policies; and versioned configuration and controlled decommissioning.

The shared foundation must not imply one universal provider protocol or one universal token lifecycle.

Identity Providers and Other Providers retain separate adapter interfaces and protocol handlers, credential types and validation rules, authorization and callback flows, token storage/refresh/revocation/expiry semantics, consumer-facing contracts and permissions, and security/operational policies.

Keep provider SDKs and protocol-specific types out of the Domain model. Configuration is data; protocol execution is implemented by reviewed adapters.

## 6. Scope and ownership boundaries

The design must distinguish at least these concepts:

| Concept | Meaning |
|---|---|
| Provider definition/type | Supported protocol/capabilities and adapter implementation |
| Provider instance | A configured endpoint, tenant or service instance |
| Consumer application | An application registered with Auth-Gateway |
| Application provider grant | Explicit permission for a consumer to use a provider instance/capability |
| Application credential | Credential owned by or assigned to an application for a provider |
| User connection | A user's delegated account authorization, where supported |
| Identity link | A trusted upstream identity linked to a central Auth-Gateway account |

A provider definition may be reusable across many instances. A provider instance may be globally managed or application-specific, depending on the product and credential ownership model. A consumer may only use provider instances and capabilities explicitly authorized for it.

One application's credentials must not automatically become available to another application. Cross-application sharing requires explicit ownership, authorization, scope, audit and revocation rules. A user's delegated connection must remain distinct from application-level credentials.

For an Other Provider, the eventual model must support both application credentials and optional user-delegated connections without confusing either with the consumer's login to Auth-Gateway.

## 7. Example: a first-party authentication API

Suppose the owner later builds Company Identity API, which authenticates users for a separate product.

If the API's purpose is to authenticate people and return a verifiable identity, register it as an **Identity Provider**. Auth-Gateway uses an OIDC adapter if the API supports OIDC; otherwise, a dedicated adapter implements the reviewed proprietary authentication contract. Other consumer applications can then be authorized to offer that provider, while Auth-Gateway remains their OIDC issuer.

If the same organization also exposes an API that provides business data or operations, that service is an **Other Provider**. Its API credential and authorization lifecycle is managed separately, even if it happens to use OAuth.

This distinction lets one organization expose multiple services without forcing them into one provider category.

## 8. Security requirements

- Keep the existing OIDC issuer, central session, client registration, PKCE, token, logout and revocation invariants intact.
- Use exact issuer/provider namespace plus opaque subject for external identities.
- Bind each callback and response to the initiating provider, consumer and transaction.
- Validate state, nonce, PKCE, issuer, audience, signature, expiry and required claims as applicable to the protocol.
- Treat all provider configuration and endpoint inputs as untrusted; enforce SSRF protections, DNS-rebinding defenses, redirect restrictions, timeouts and response-size limits.
- Never expose provider secrets or long-lived delegated tokens to browser clients.
- Encrypt credentials at rest with keys managed outside the database/container image; support rotation and revocation.
- Apply least privilege by consumer, provider instance, capability, credential and user connection.
- Audit creation, configuration changes, tests, grants, access, rotation, revocation and decommissioning without logging secret material.
- Fail closed when a provider, application grant, credential or user connection is disabled, expired or revoked.
- Do not automatically link accounts by matching email.
- A consumer's local roles/permissions never grant Auth-Gateway administration or access to another consumer's provider credentials.

## 9. Compatibility and migration

The current implementation's provider registry and client provider allowlist are specifically for upstream OIDC Identity Providers. They must remain valid as the first implementation of the Identity Providers category.

Do not reinterpret existing OIDC Provider records as generic Other Provider records. Do not overload ExternalIdentity, OIDC client-provider policies, OIDC grants or BFF sessions to represent unrelated API credentials or delegated service connections.

Generalization should be additive: preserve current OIDC behavior and security invariants; introduce shared provider-definition/lifecycle concepts only where they do not weaken the existing identity model; add Other Providers as a separate capability family with explicit contracts and storage boundaries; migrate existing OIDC records only through a reviewed, data-preserving migration if the final model requires it; and validate all existing issuer and BFF tests after each step.

No runtime migration or code change is authorized by this proposal.

## 10. Open design decisions

- Exact shared provider definition and instance model.
- Whether provider instances and credentials are globally owned, consumer-owned, or support both modes.
- How consumer applications request and receive authorization to use a provider.
- Whether Other Provider calls are brokered through Auth-Gateway, mediated by short-lived scoped credentials, or use another secure integration contract.
- Credential vault/key-management boundary, rotation and recovery.
- Exact contracts for application-level credentials versus user-delegated connections.
- Token custody, refresh, revocation, disconnect and deletion semantics per supported grant type.
- How custom Identity Provider adapters are registered, versioned, tested and isolated.
- Whether the first Other Provider implementation targets a generic REST/JSON profile or a concrete provider.
- Audit, quota, rate-limit and provider-health requirements.
- Admin UI and consumer self-service workflows for the generalized model.
- Compatibility and migration plan from the current OIDC-specific registry.

## 11. Implementation sequence proposal

1. Document and approve the conceptual boundaries and vocabulary.
2. Map the existing OIDC registry, client allowlist, identity links, credentials and admin flows to the Identity Providers category without changing behavior.
3. Design shared provider definition/instance/lifecycle abstractions and explicit consumer grants.
4. Design secure credential custody and the application-credential contract.
5. Design user-delegated connections as a separate capability.
6. Implement Other Providers incrementally, starting with one validated use case.
7. Add first-party/custom Identity Provider adapter support only with a concrete API contract and security review.
8. Validate backward compatibility, multi-consumer isolation, auditability and revocation before release.

This document is a design proposal, not an implementation plan authorization. Existing OIDC behavior remains the baseline until separate design and implementation decisions are approved.