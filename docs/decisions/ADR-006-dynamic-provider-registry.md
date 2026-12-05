# ADR-006 — Dynamic External Authentication Provider Registry

- **Status:** Proposed
- **Date:** 2026-12-05

## Context

Auth-Gateway initially federates with Google and GitHub, but must support adding providers such as Microsoft without requiring a code change for every new tenant or provider configuration. The administration UI should manage provider configuration dynamically.

A naive generic form with a name, arbitrary endpoint and API key is insufficient for OIDC/OAuth federation and can create serious SSRF and credential-exfiltration vulnerabilities.

## Decision proposal

Introduce a data-driven external provider registry backed by code-defined protocol adapters.

- Administrators manage provider instances through the Auth-Gateway administration UI.
- Each instance selects a supported protocol adapter, initially a generic OpenID Connect adapter.
- OIDC configuration includes a trusted issuer/authority, optional validated metadata address, client ID, client secret, scopes and provider-specific options such as tenant.
- Auth-Gateway generates the upstream callback URI and validates discovery metadata and issuer consistency.
- Client secrets are write-only in UI/API and encrypted at rest using externally managed key material.
- The provider must be globally enabled and explicitly allowed for the downstream OIDC client before it appears in that client's sign-in experience.
- Existing external identities remain keyed by stable issuer/provider namespace plus exact subject.
- Provider configuration changes are audited and sensitive identity-namespace changes are treated as migrations.

A configuration for a protocol already supported by Auth-Gateway should be addable without a code deployment. A genuinely new protocol or non-standard provider behavior requires a reviewed adapter implementation and tests.

## Consequences

### Positive

- New OIDC-compatible providers and tenant instances can be configured without hard-coded provider branches.
- Provider selection is centrally controlled and client-specific.
- Secrets and provider metadata have a defined security boundary.
- Existing ExternalIdentity identity keys remain independent from mutable display names.
- The design can support Microsoft Entra ID through standard OIDC configuration where its required account/tenant model is supported.

### Costs and risks

- Dynamic metadata discovery and endpoint validation create SSRF and DNS-rebinding risks.
- Secret encryption, key rotation and audit become operational requirements.
- Different providers may vary in claims, account types and protocol behavior.
- Arbitrary OAuth 2.0 providers cannot all be treated as interchangeable OIDC providers.
- Dynamic configuration needs validation, versioning and safe rollout semantics.

## Explicit non-goals

- Executing arbitrary authentication code or scripts supplied through the admin UI.
- Treating any arbitrary API key as a user-authentication credential.
- Supporting every OAuth/OIDC provider regardless of protocol compatibility.
- Allowing provider configuration to override OIDC client redirect URI policy.
- Automatically migrating or merging ExternalIdentity records when issuer/subject namespaces change.

## Validation required

Before implementation, test the generic OIDC adapter against Google, GitHub (where applicable to its OIDC capabilities) and Microsoft Entra ID tenant scenarios. Add negative tests for issuer mismatch, malicious metadata endpoints, private-network destinations, redirects, DNS changes, secret leakage, invalid callbacks, provider/client policy bypass and concurrent provider disablement during sign-in.
