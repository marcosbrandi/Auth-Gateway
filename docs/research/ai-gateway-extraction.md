# AI-Gateway Identity and Authentication Extraction

**Extraction date:** 2026-12-04  
**Source repository:** [marcosbrandi/AI-Gateway](https://github.com/marcosbrandi/AI-Gateway)  
**Source branch:** feature/models-dev-catalog-persistence  
**Source snapshot:** 1c9864a8555d97b2a3554209488b93a0e1a94b25  
**Source PR:** [#15 — feat: add external catalog and multi-user provider access](https://github.com/marcosbrandi/AI-Gateway/pull/15), open and Draft at extraction time.

This document transfers requirements, design lessons and implementation evidence. It does not copy AI-Gateway-specific behavior into Auth-Gateway and does not claim the source PR has been merged or deployed.

## 1. Source status and evidence

PR #15 contains a multi-user implementation workstream on top of AI-Gateway's consolidated branch. The PR description records a 303-test CI run on implementation commit 9b91357c540f9947e06711d3e911082b1b9b49ea (Build #1336), followed by later parser and documentation commits. The live PR head at extraction was 1c9864a8555d97b2a3554209488b93a0e1a94b25; no exact-head CI run was found in the source documentation. The PR explicitly defers real Google/GitHub OAuth browser validation and production migration/deployment.

Therefore:
- The branch contains implementation and automated test evidence.
- PR #15 is still Draft and unmerged.
- The implementation is not a released Auth-Gateway service.
- The CI run does not validate real external OAuth, production OIDC, production deployment or session behavior.

## 2. What exists in AI-Gateway

### External sign-in

The Admin authentication work includes:
- Google and GitHub as initial external sign-in providers.
- A provider registry based on descriptors and required configuration keys.
- Provider ID canonicalization (trim + lowercase).
- External claim normalization into provider, subject, email and display name.
- A requirement for non-empty subject and email.
- In the multi-user branch, an explicit verified-email claim check.
- A provider-binding value stored in the temporary authentication ticket and checked on callback, preventing a callback route from accepting a ticket initiated by a different provider.
- Cookie-based Admin browser session.
- Development-only authentication bypass, excluded from Staging/Production.

Relevant source:
- [Security design](https://github.com/marcosbrandi/AI-Gateway/blob/feature/models-dev-catalog-persistence/docs/security.md)
- [AdminAuthenticationService](https://github.com/marcosbrandi/AI-Gateway/blob/feature/models-dev-catalog-persistence/src/AiGateway.Infrastructure/Security/AdminAuthenticationService.cs)
- [ExternalIdentityNormalizer](https://github.com/marcosbrandi/AI-Gateway/blob/feature/models-dev-catalog-persistence/src/AiGateway.Infrastructure/Security/ExternalIdentityNormalizer.cs)
- [ExternalAuthenticationProviderRegistry](https://github.com/marcosbrandi/AI-Gateway/blob/feature/models-dev-catalog-persistence/src/AiGateway.Infrastructure/Security/ExternalAuthenticationProviderRegistry.cs)
- [ExternalAuthenticationRegistration](https://github.com/marcosbrandi/AI-Gateway/blob/feature/models-dev-catalog-persistence/src/AiGateway.Infrastructure/Security/ExternalAuthenticationRegistration.cs)
- [AdminAuthenticationEndpoints](https://github.com/marcosbrandi/AI-Gateway/blob/feature/models-dev-catalog-persistence/src/AiGateway.Api/AdminAuthenticationEndpoints.cs)
- [AdminCookieEvents](https://github.com/marcosbrandi/AI-Gateway/blob/feature/models-dev-catalog-persistence/src/AiGateway.Api/AdminCookieEvents.cs)

### Identity and account behavior

The AI-Gateway AdminUser model currently combines account data, one external provider identity and an application-specific Admin flag:
- Id
- Email
- DisplayName
- ExternalProvider
- ExternalSubject
- IsActive
- IsAdmin
- CreatedAt
- LastLoginAt

This is reasonable prior art for a single application's first external sign-in, but it is not the target Auth-Gateway model. Auth-Gateway should separate a central Account from linked ExternalIdentity records so one account can support multiple provider identities and account-linking lifecycle.

The source implementation links by provider + subject and does not auto-link accounts merely because email matches. In the multi-user target, the configured master email is an AI-Gateway-specific bootstrap rule; ordinary verified external sign-ins create ordinary users.

### Session validation

AI-Gateway's cookie validation reloads the persisted account's active and Admin state. It rejects missing, inactive or deleted users and refreshes the role claim if the database role changed.

This is a useful pattern to evaluate for Auth-Gateway sessions, but its exact implementation depends on the selected OIDC server and session architecture. Auth-Gateway must not copy the AI-Gateway-specific Admin role.

### Multi-user security that belongs to AI-Gateway, not Auth-Gateway

PR #15 also implements or documents:
- Gateway API keys owned by AI-Gateway users, stored as hashes and shown only once.
- Upstream provider auth-gateway encrypted at rest and owned by (UserId, ProviderId).
- User-scoped provider/model eligibility, inference routing, quota observations and Playground.
- AI-Gateway-specific master administrator bootstrap and Admin promotion.
- Migration of legacy AI-Gateway API keys and provider auth-gateway to an owning Admin account.
- AI-Gateway browser Origin/Referer checks and account UI.

These are not Auth-Gateway responsibilities. Auth-Gateway must not store, issue, hash, encrypt, rotate or authorize AI-Gateway Gateway API keys or upstream provider auth-gateway. Those remain AI-Gateway application concerns.

## 3. What is not implemented in AI-Gateway

The AI-Gateway external sign-in implementation is not a central identity provider:
- It creates an AI-Gateway-specific browser cookie.
- It authenticates against Google/GitHub for the Gateway's own Admin/Account UI.
- It does not provide a Auth-Gateway-owned OIDC issuer for independent applications.
- It does not establish a cross-application central issuer + subject contract.
- It does not implement the complete central account-linking lifecycle.
- It does not prove a production Google/GitHub browser flow; the source PR defers real OAuth validation.

Auth-Gateway therefore needs its own OIDC server and central account model. Reuse the lessons and selected provider integration patterns, not the AI-Gateway Admin authentication service as-is.

## 4. Extraction decision matrix

| Source capability or decision | Auth-Gateway treatment |
|---|---|
| Google and GitHub as initial external sign-in providers | Carry forward as initial provider scope |
| Provider registry/descriptors | Reuse the pattern; define a provider-neutral contract |
| Canonical provider IDs | Carry forward |
| Stable provider + subject identity mapping | Carry forward, with issuer namespace explicit |
| Never link by email alone | Carry forward as a security invariant |
| Require verified email where registration depends on email ownership | Carry forward as a policy requirement; normalize provider differences |
| Bind callback ticket to initiating provider | Carry forward as a security requirement |
| Provider-specific claim normalization | Reuse concept; implement with explicit issuer and claim mapping |
| Persisted account active-state check | Carry forward as a session/security requirement |
| AdminUser with one ExternalProvider/ExternalSubject pair | Do not copy; split Account and ExternalIdentity |
| AI-Gateway master Admin bootstrap | Do not copy; central Auth-Gateway admin policy is not yet defined |
| Gateway API keys and key hashes | Exclude; remain in AI-Gateway |
| Upstream provider auth-gateway and AES-GCM encryption | Exclude; remain in AI-Gateway |
| Provider quotas, routing, Playground and model eligibility | Exclude |
| Cookie-based Admin UI session | Evaluate; Auth-Gateway requires an OIDC issuer and a defined client/session model |
| Development authentication bypass | Development-only test aid; never a production authentication path |

## 5. Reusable tests and security scenarios

The AI-Gateway tests provide scenarios to adapt:
- Provider identifier canonicalization.
- Missing provider, subject or email rejection.
- Verified-email requirement.
- Display-name fallback behavior.
- External identity lookup by canonical provider + exact subject.
- No email-only account linking.
- Configured master bootstrap cannot be claimed by a different external subject.
- Existing inactive account rejection.
- Provider callback ticket cannot be replayed against a different provider route.
- Persisted account status and authorization state are checked on session validation.

Auth-Gateway must add tests that AI-Gateway does not currently establish:
- One central Account can have multiple linked ExternalIdentity records.
- One external identity cannot belong to two accounts.
- Email changes do not change the central subject.
- Matching emails from two providers do not merge accounts.
- Account linking requires authenticated proof of both identities and respects recovery policy.
- OIDC authorization code requires PKCE for public clients.
- Exact redirect URI, state, nonce, issuer, audience, signature and expiry validation.
- Refresh-token rotation/reuse detection and revocation according to the selected policy.
- Cross-client and cross-account isolation.

## 6. Code reuse recommendation

Do not copy the AI-Gateway AdminAuthenticationService or AdminAuthenticationEndpoints wholesale. They are tightly scoped to an Admin cookie, a single application's account table and its bootstrap policy. Auth-Gateway has a different responsibility: central account/identity management plus OIDC server endpoints.

Potentially reusable ideas:
- Provider descriptor/registry pattern.
- Provider ID canonicalization.
- External claim normalization with provider-specific adapters.
- Explicit callback/provider binding.
- Security-focused tests and fail-closed behavior.
- Persisted account-status validation.

Any direct code reuse must be reviewed for protocol correctness, library integration, licensing and responsibility boundaries before adoption.
