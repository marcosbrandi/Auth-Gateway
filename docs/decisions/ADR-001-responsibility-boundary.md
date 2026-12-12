# ADR-001: Auth-Gateway Responsibility Boundary

- **Status:** Accepted
- **Date:** 2026-12-04

## Context

Rockpedia and AI-Gateway are separate applications with independent domain models, data stores and deployment lifecycles. Duplicating external authentication and identity mapping in every application would create inconsistent identity behavior and increase security maintenance.

At the same time, a central authentication service must not become a shared owner of each application's business users, roles, permissions or data.

## Decision

Auth-Gateway is the central authentication and identity authority.

Auth-Gateway owns:
- central account identity;
- external identity federation and linking;
- authentication and central sign-in lifecycle;
- central authentication security controls and policies.

A standard downstream federation protocol is required. OpenID Connect is the accepted core direction in ADR-003 (accepted 2026-12-12); this responsibility ADR does not approve a specific protocol implementation or library.

Each consuming application owns:
- its local user/profile record;
- local roles, permissions and business authorization;
- application-specific account state and user data;
- resource ownership and authorization decisions.

Consumers map a validated Auth-Gateway identity by the exact pair (iss, sub). They must not use email as the identity key.

Auth-Gateway has its own PostgreSQL database and database user. It may share a PostgreSQL server with other applications, but does not share application tables or use cross-database joins.

## Consequences

- Applications depend on Auth-Gateway through a standard federation protocol (OIDC is the current proposal), not direct database access.
- Auth-Gateway does not own Rockpedia's Admin role or AI-Gateway's Admin/provider governance rules.
- Each application must validate token issuer, audience, signature, expiry and required claims.
- Application-local authorization remains independent and can evolve without changing the central identity service.
- Central account deactivation/revocation propagation requires a defined token/session policy; this remains a design task.

## Out of scope

This ADR does not decide OIDC library, hosting provider, token format/lifetime, BFF versus SPA, account recovery, MFA or detailed account-linking UX.
