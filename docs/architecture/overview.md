# Architecture Overview

<!-- project-state:begin summary -->
**Audit:** closed. **Current priority:** Backlog disposition, one item at a time.
**Next step:** Give individual disposition to each open pull request and branch without an open pull request, with full review and fresh CI on the exact head. No feature work is authorized by this state.
**Progress:** 88.5/190 = **46.6%** (55 Completed / 67 Partial / 68 Pending; Completed = 1, Partial = 0.5, Pending = 0).
**Canonical register:** `docs/state/project-state.json`. **Single current-state entry point:** `docs/project-status.md`.
<!-- project-state:end summary -->

<!-- project-state:begin snapshot -->
**Snapshot date:** 2027-01-01.
**Documented baseline:** `master` at `781db0bc1cafd09cc29b8b2a75e0f238e7f0b7bb`.
Baseline semantics: dated snapshot baseline, not the current master tip; never treat this baseline as the current tip.
The documented baseline must be a real ancestor of `HEAD`; in a pull request it must equal the base `master` tip.
<!-- project-state:end snapshot -->

<!-- project-state:begin progress -->
| Phase | Completed | Partial | Pending | Total | Progress |
|---|---:|---:|---:|---:|---:|
| P0 — Governance and architecture | 9 | 3 | 1 | 13 | 80.8% |
| P1 — Issuer OIDC and central session | 17 | 19 | 1 | 37 | 71.6% |
| P2 — Identity Providers and central identities | 5 | 14 | 10 | 29 | 41.4% |
| P3 — Credentialing, registration and administration | 12 | 22 | 13 | 47 | 48.9% |
| P4 — Consumer BFF | 12 | 5 | 3 | 20 | 72.5% |
| P5 — Security, resilience and operations | 0 | 4 | 16 | 20 | 10.0% |
| P6 — Other Providers | 0 | 0 | 13 | 13 | 0.0% |
| P7 — Release and adoption | 0 | 0 | 11 | 11 | 0.0% |
| **Total** | **55** | **67** | **68** | **190** | **46.6%** |
<!-- project-state:end progress -->

This document distinguishes capabilities integrated in the authoritative implementation branch from planned capabilities and operational gates. It is not a production-readiness claim.

## 1. Purpose and responsibility

Auth-Gateway is the central identity and authentication service for independent applications. It federates sign-in with configured upstream identity providers and issues OpenID Connect tokens to registered downstream applications.

Auth-Gateway owns central accounts, external identity federation/linking, OIDC issuance, central authentication sessions and issuer-side security policy. Each consumer owns its local user/profile, roles, permissions, business authorization and application data.

Initial ecosystem consumers include Rockpedia and AI-Gateway. Consumer integration and adoption remain independently owned; no consumer production cutover is implied by the presence of Auth-Gateway code.

## 2. Current implementation

The following capabilities are integrated in the audited `master` baseline:

| Capability | Current implementation state | Boundary / remaining work |
|---|---|---|
| OIDC issuer | Integrated OpenIddict issuer with discovery/JWKS, Authorization Code + PKCE, token, UserInfo and logout flows | Full suite passed on code-bearing SHA `61ea5f1` (run #912); independent protocol/security review remains open. |
| Upstream Identity Providers | Generic OIDC adapter, persisted provider instances, provider eligibility policy and outbound URI/DNS protections | Deterministic mixed-answer/rebinding/localhost regression tests remain proposed in PR #50; provider production selection/operations remain open. |
| Account and external identity lifecycle | Central account provisioning, stable issuer/provider namespace + opaque subject identity, and link-event persistence | The issuer-owned authenticated multi-identity link/unlink application flow and recovery lifecycle remain unimplemented; broader lifecycle/security review remains. The separate consumer BFF one-time linking flow is integrated but delegates local identity persistence to the consumer. |
| Client administration | OIDC client registration/approval, redirect allowlists, client categories, secret handling and provider allowlists | P3-06/P3-07 remain Partial pending focused tests; P3-20 remains Partial because rotation replaces the secret immediately without the decided short overlap (reaffirmed by the owner on 2027-01-01, DEC-147; implementation after the synchronization freeze); administrator recovery and production bootstrap/migration procedures remain. |
| Central sessions and token associations | OP session lifecycle, refresh-family association, resource-scoped rotation/revocation and bounded daily orphan-association cleanup | Retention purge jobs are not implemented; SEC-12 as amended by DEC-149 (2027-01-01) retains security/administration audit for 365 days and access logs for one year. |
| Consumer BFF runtime | BFF login/session/logout, CSRF protection, consumer-side Back-Channel Logout receiver, durable EF Core session store and refresh coordination | Public API is not frozen; package publication, reusable Blazor components, templates and consumer adoption remain planned. |
| PostgreSQL persistence | EF Core persistence, migrations and PostgreSQL-backed test projects are integrated | Consumer/production operational migration/restore drills remain distinct validation gates. |

A test file or test method present in the repository is evidence of test-source coverage, not proof that it passed against the current master SHA. Full source-affecting evidence is run #912 on code-bearing `61ea5f1`; later synchronization merges are documentation/process-only unless the canonical register records a status change.

## 3. Planned capabilities and explicit non-claims

The following are not represented as completed implementation:

- Issuer-side Back-Channel Logout delivery: durable pending intents exist, but the issuer dispatcher/sender, protected Logout Token materialization with recoverable `sid`, attempt persistence, acknowledgement, retries and dead-letter handling are not complete. Sign-out-everywhere fan-out also requires correction.
- Separate refresh-history and security-audit retention purge workers and their database-backed boundary/idempotency tests.
- A frozen and published public BFF package API, the Auth-Gateway-provided MudBlazor Blazor login component (DEC-145; consumers only use it, hosted login remains the default) and the `AuthGateway.Templates` project.
- A generic non-identity **Other Providers** platform, including its lifecycle, adapter contracts, credentials and delegated-token custody.
- Complete telemetry exporters, actionable alerts, consumer operational runbooks and production drills.
- Production release/deployment approval, staged consumer adoption and production-readiness authorization.

These items remain planned or partially implemented as specified in the [roadmap](../project-roadmap.md). A design document, open PR or passing documentation check does not make a planned capability operational.

## 4. Trust boundaries

There are two distinct identity relationships:

1. **Upstream federation:** Auth-Gateway authenticates a person through a configured external Identity Provider.
2. **Downstream federation:** Auth-Gateway issues identity and tokens to a registered OIDC client such as Rockpedia or AI-Gateway.

A successful upstream sign-in does not automatically authorize access to a consuming application's business resources. The consumer validates the Auth-Gateway token and applies its own local authorization.

The stable consumer identity is the exact `(iss, sub)` pair. The subject is opaque: consumers must not parse it or assume it is an email address, provider subject or database implementation detail.

## 5. Logical components and implementation status

| Component | Responsibility | Status |
|---|---|---|
| External Identity Provider registry and administration | Stores provider instances, protocol adapter selection, configuration, global availability and client eligibility | Integrated for OIDC provider instances and management flows |
| Hosted login and OIDC endpoints | Handles validated OIDC authorization requests, hosted sign-in, discovery/JWKS, token and UserInfo endpoints | Integrated |
| Client/provider policy | Restricts which globally enabled upstream providers each registered OIDC client may use | Integrated |
| OIDC provider adapter | Executes upstream OIDC discovery, challenge and callback validation | Integrated; adversarial DNS regression suite remains proposed |
| External identity normalization and account resolution | Maps validated provider identity to the central account using trusted issuer/provider namespace and opaque subject | Integrated |
| Central session/token lifecycle | Manages OP sessions, grants, refresh families, revocation and token-entry associations | Integrated with the issuer-side Back-Channel Logout and retention gaps listed above |
| Consumer BFF runtime | Owns the consumer-side browser session boundary, token handling, CSRF, consumer-local one-time account linking and Back-Channel Logout reception | Runtime and EF Core store integrated; consumer-local link flow is implemented through a consumer hook; public package contract/publication and templates remain planned |
| Reusable Blazor login component | Optional consumer UI component that initiates the OIDC flow | Planned; not implemented as a supported package |
| Generic Other Providers adapters | Integrates non-identity external services | Planned; distinct from OIDC Identity Provider federation |
| Persistence | Stores central accounts, external identities, client registrations, sessions, token associations and security events | Integrated; operational retention/backup responsibilities remain |

This table describes logical responsibilities; it does not require a project or assembly for every row.

## 6. OIDC authentication flow

The integrated issuer flow follows this high-level sequence:

1. A user opens a consuming application.
2. The application redirects the browser to Auth-Gateway using OIDC Authorization Code + PKCE.
3. Auth-Gateway resolves the requesting OIDC client's provider allowlist and offers only providers that are globally enabled and permitted for that client.
4. The user selects an allowed Identity Provider; Auth-Gateway starts the upstream OIDC challenge.
5. The provider authenticates the user and returns a provider-bound callback.
6. Auth-Gateway validates the callback and provider response, including issuer/provider binding and required token/claim checks.
7. Auth-Gateway resolves the external identity by its trusted provider namespace and exact opaque subject.
8. The account/registration policy resolves or creates the central account. A separate explicit authenticated multi-identity linking operation is required but is not part of the integrated sign-in flow; email equality must never trigger an automatic merge.
9. Auth-Gateway completes the OIDC authorization transaction and returns an authorization code to the exact registered redirect URI.
10. The client redeems the code using the PKCE verifier.
11. The consuming application validates the token's issuer, audience, signature, expiry and required claims, then maps `(iss, sub)` to its local user.

The precise consent, registration and account-selection UX has additional project-specific constraints documented in the linked topic guides and ADRs.

## 7. Upstream Identity Provider administration

The integrated provider registry is configuration-driven for the supported OIDC protocol. Administrators manage provider instances through Auth-Gateway's management flows. Configuration includes a trusted issuer/authority, client ID, write-only client secret, scopes and provider-specific options such as tenant.

Auth-Gateway validates discovery metadata and outbound destinations before connecting. The outbound URI policy performs connect-time DNS validation/pinning, rejects unsafe private/mixed resolution, and avoids proxy and redirect behavior. The deterministic adversarial regression matrix remains proposed in PR #50 and is not part of the integrated baseline.

A new tenant or OIDC-compatible provider configuration can be added without a code change when the existing adapter supports its requirements. A new protocol or non-standard provider behavior requires a reviewed adapter implementation and tests.

This is Identity Provider federation. It does not imply that the broader **Other Providers** platform for arbitrary external services exists.

## 8. Consumer integration and BFF

Each consumer must:

- register as an OIDC client;
- configure the upstream Identity Providers permitted for that client in Auth-Gateway;
- use the hosted OIDC authorization flow and Authorization Code + PKCE;
- validate issuer, audience, signature, expiry, state/nonce and required scopes/claims as applicable;
- identify the central user by `(iss, sub), not email;
- create or resolve its own local profile and apply its own roles and permissions;
- avoid trusting client-side role flags or arbitrary user identifiers.

The `AuthGateway.Bff` runtime and its EF Core persistence adapter are integrated in the repository. The consumer owns its BFF instance, local session boundary, database/schema and cryptographic key lifecycle. The current public API is not frozen or published; `AuthGateway.Templates` and reusable Blazor components are not implemented. Consumer adoption requires separate consumer-owned, validated changes.

Consumer-side Back-Channel Logout reception and replay protection are implemented. They do not prove that the issuer currently delivers Back-Channel Logout notifications; issuer-side delivery remains incomplete.

See [Reusable Consumer Integration](reusable-consumer-integration.md), [BFF Public API Contract](bff-public-api-contract.md), [BFF Durable Session Store](bff-durable-session-store.md), [BFF Refresh Protocol Integration](bff-refresh-protocol-integration.md) and [BFF Logout Protocol Integration](bff-logout-protocol-integration.md) for the applicable current/proposed boundaries.

## 9. Data ownership and deployment

Auth-Gateway owns its PostgreSQL database and database user. It may share a PostgreSQL server with other applications, but must not share application tables or rely on cross-database joins.

Each consumer owns its local user profile, role/permission model and business data. There is no direct database dependency between Auth-Gateway and consumers.

The development environment and HML/PRD deployment decisions are separate. ADR-007 accepts Aspire + Docker for DEV only. ADR-005 remains Proposed; production hosting, public issuer/network boundaries, backup targets, key management and deployment pipeline have not been approved by that ADR. No production deployment or operational readiness is implied.

## 10. Security and operational boundaries

Integrated code includes issuer/client/provider policy enforcement, external-provider URI protections, token/session association rules, refresh-family scoping, audit-event writes, consumer BFF CSRF/session protections and fail-closed configuration checks.

The following are still required before any production-readiness claim:

- independent OIDC/security review and disposition of findings;
- deterministic adversarial provider URI/DNS regression tests;
- issuer-side Back-Channel Logout delivery and complete sign-out-everywhere fan-out;
- retention purge jobs (365-day security/administration audit and one-year access logs, DEC-149) after the synchronization freeze;
- production endpoint/network exposure, secret/certificate and Data Protection key lifecycle validation;
- complete telemetry, alerting, backup/restore and incident-response operational drills;
- independent protocol/security review and appropriate runtime/consumer validation (full suite already passed on code-bearing `61ea5f1`, run #912).

Consumer-owned operations include its BFF database/schema migrations, cleanup scheduling, retention, rate limiting, network exposure, secrets/certificates, telemetry, reverse proxy/TLS and backup/restore. Auth-Gateway code presence does not transfer those duties to the central issuer.

## 11. Architecture and durable decisions

Auth-Gateway follows **Clean Architecture for dependency direction, Vertical Slices for use-case organization and lightweight CQRS where read/write responsibilities differ**, as accepted in ADR-004. The implemented solution uses explicit Domain, Infrastructure and Host/API boundaries; the ADR-004 Application boundary is not yet demonstrated and remains Partial under P0-01b; per DEC-152 the boundary is created after the synchronization freeze. OIDC protocol-library integration remains behind the issuer/host boundary.

Durable decisions are indexed in [Decision Records](../decisions/README.md). In particular:

- ADR-001 defines Auth-Gateway versus consumer responsibility.
- ADR-002 defines stable external identity linking.
- ADR-003 accepts the OIDC issuer/client-flow core.
- ADR-004 accepts Clean Architecture and Vertical Slices.
- ADR-005 remains Proposed for HML/PRD hosting and deployment.
- ADR-006 is the dynamic provider registry. ADR-009 is the token-entry/session association, renumbered from the duplicate ADR-006 identifier by owner decision DEC-150 (2027-01-01).
- ADR-007 accepts Aspire + Docker for DEV only.
- ADR-008 accepts SSE as the exclusive one-way server-to-browser live-update transport. It does not require an SSE endpoint where no live-update feature exists; SignalR is not an approved fallback.
- ADR-009 accepts the durable token-entry/session/refresh-family association (formerly cited as ADR-006 token-entry).

## 12. Remaining project decisions

Consult the roadmap and decision index for the active queue. Material remaining decisions include the public BFF API freeze/release, generic Other Providers scope and contracts, production hosting/deployment approval, consumer adoption sequence, operational retention/telemetry requirements and production-readiness acceptance.
