# Credentials — Project Status

**Last updated:** 2026-12-04

## Current state

The repository is an initial documentation and architecture foundation. No application code, OIDC server, database schema, migrations, client registrations or production deployment have been delivered.

The first architecture extraction from AI-Gateway is recorded in [AI-Gateway Extraction](research/ai-gateway-extraction.md). The source PR #15 remains open and Draft; its implementation evidence must not be reported as merged or production-ready.

## Completed

- [x] Repository purpose and initial README.
- [x] Credentials versus consuming-application responsibility boundary.
- [x] Initial Google/GitHub provider direction.
- [x] Stable external identity principle (issuer + subject).
- [x] Consumer-owned local profiles and authorization.
- [x] Initial architecture and conceptual identity model.
- [x] AI-Gateway source extraction and reuse/exclusion assessment.
- [x] Documentation-based OIDC server library evaluation; OpenIddict recommended for a proof of concept, not yet selected.
- [x] External account-linking lifecycle options and safeguards documented; multiple identities per Account still require owner approval.
- [x] Initial ADRs for responsibility, identity linking and OIDC direction.

## In progress / next

1. Obtain owner decision on one-versus-multiple external identities per Account; finalize the lifecycle only after that decision.
2. Decide whether first release includes a central account-management UI.
3. Run an isolated OpenIddict proof of concept against required OIDC flows, provider federation, persistence and operational lifecycle.
4. Decide BFF versus SPA client integration and browser token handling.
5. Define client registration, scopes, claims, redirect URI and logout policy.
6. Define refresh-token rotation, session inventory, logout and revocation.
7. Define account recovery, MFA/step-up and security-event audit scope.
8. Define local development topology, PostgreSQL lifecycle, production hosting and deployment.
9. Implement a minimal end-to-end vertical slice with automated protocol/security tests.
10. Validate Google/GitHub browser federation and a first consuming application.

## Validation status

| Area | Status |
|---|---|
| Documentation consistency | Initial review pending |
| .NET solution/project structure | Not created |
| OIDC library evaluation | Documentation review completed; proof of concept pending |
| OIDC discovery/JWKS | Not implemented |
| Authorization Code + PKCE | Not implemented |
| Google federation | Not implemented/validated in Credentials |
| GitHub federation | Not implemented/validated in Credentials |
| Account linking | Not implemented |
| PostgreSQL persistence | Not implemented |
| Automated security tests | Not implemented |
| Production deployment | Not started |

## Source evidence

- AI-Gateway source branch: feature/models-dev-catalog-persistence
- Source SHA: 1c9864a8555d97b2a3554209488b93a0e1a94b25
- Source PR: [#15](https://github.com/marcosbrandi/AI-Gateway/pull/15), open and Draft at extraction time.
- See [AI-Gateway Extraction](research/ai-gateway-extraction.md) for exact reuse boundaries and test scenarios.
