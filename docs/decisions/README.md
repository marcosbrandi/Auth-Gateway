# Decision Records

This index lists the durable architecture, security and product-boundary decisions maintained by Auth-Gateway. Status describes the decision record; it does not, by itself, prove implementation, validation or production adoption.

| Record | Decision | Status |
|---|---|---|
| [ADR-001 — Auth-Gateway Responsibility Boundary](ADR-001-responsibility-boundary.md) | Central identity authority versus consumer-owned profiles, roles and business authorization | Accepted |
| [ADR-002 — Stable External Identity Linking](ADR-002-external-identity-linking.md) | Stable issuer/provider namespace + opaque subject; no email-only linking | Accepted |
| [ADR-003 — OIDC Protocol and Client Flow](ADR-003-oidc-protocol-and-client-flow.md) | OIDC issuer, hosted login, Authorization Code + PKCE and core client flow | Accepted (core); remaining contract details are tracked separately |
| [ADR-004 — Application Architecture](ADR-004-application-architecture.md) | Modular monolith, Clean Architecture, Vertical Slices and lightweight CQRS | Accepted |
| [ADR-005 — Hosting and Deployment Reference](ADR-005-hosting-and-deployment.md) | HML/PRD hosting and deployment direction | Proposed; explicitly not an approved deployment target |
| [ADR-006 — Dynamic External Authentication Provider Registry](ADR-006-dynamic-provider-registry.md) | Data-driven OIDC provider instances over code-defined protocol adapters | Accepted |
| [ADR-006 — Token-entry, OP-session and refresh-family association](ADR-006-token-entry-session-association.md) | Durable OpenIddict token-entry association, refresh-family isolation and session-scoped revocation | Accepted by owner; implementation integrated in master on 2026-12-27 |
| [ADR-007 — Aspire + Docker Development Environment](ADR-007-docker-first-development.md) | Containerized Aspire development environment | Accepted; DEV scope only |
| [ADR-008 — Server-to-browser live updates with SSE](ADR-008-live-ui-updates-sse.md) | SSE as exclusive one-way server-to-browser live-update transport; SignalR rejected | Accepted |

## Identifier note

Two distinct records currently use the identifier **ADR-006**. Both filenames and historical links are preserved. This index disambiguates them by title; neither record has been silently renumbered. The owner must decide whether a future correction should assign a new identifier to one record. Until then, refer to these decisions by their full titles and filenames when ambiguity is possible.

## Status and implementation boundaries

- ADR-003 accepts the OIDC core; it does not mean every open protocol/client contract item is closed.
- ADR-005 remains Proposed. Its reference topology does not authorize HML/PRD deployment.
- ADR-007 applies to DEV only.
- ADR-008 does not require an SSE endpoint where no live-update feature exists.
- Accepted decisions must still be checked against the implementation and validation evidence in the [roadmap](../project-roadmap.md) and [current-state audit](../audits/2026-12-29-current-state-audit.md).
