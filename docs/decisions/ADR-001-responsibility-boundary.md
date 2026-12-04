# ADR-001: Credentials Responsibility Boundary

- **Status:** Accepted
- **Date:** 2026-12-04

## Context

Rockpedia and AI-Gateway are separate applications with independent domain models, data stores and deployment lifecycles. Duplicating external authentication and identity mapping in every application would create inconsistent identity behavior and increase security maintenance.

At the same time, a central authentication service must not become a shared owner of each application's business users, roles, permissions or data.

## Decision

Credentials is the central authentication and identity authority.

Credentials owns:
- central account identity;
- external identity federation and linking;
- authentication and central sign-in lifecycle;
- central authentication security controls and policies;
- central authentication security controls and policies.

A standard downstream federation protocol is required. OpenID Connect is the current proposed direction and is tracked separately in ADR-003; this responsibility ADR does not approve a specific protocol implementation.

Each consuming application owns:
- its local user/profile record;
- local roles, permissions and business authorization;
- application-specific account state and user data;
- resource ownership and authorization decisions.

Consumers map a validated Credentials identity by the exact pair (iss, sub). They must not use email as the identity key.

Credentials has its own PostgreSQL database and database user. It may share a PostgreSQL server with other applications, but does not share application tables or use cross-database joins.

## Consequences

- Applications depend on Credentials through standard OIDC protocols, not direct database access.
- Credentials does not own Rockpedia's Admin role or AI-Gateway's Admin/provider governance rules.
- Each application must validate token issuer, audience, signature, expiry and required claims.
- Application-local authorization remains independent and can evolve without changing the central identity service.
- Central account deactivation/revocation propagation requires a defined token/session policy; this remains a design task.

## Out of scope

This ADR does not decide OIDC library, hosting provider, token format/lifetime, BFF versus SPA, account recovery, MFA or detailed account-linking UX.
