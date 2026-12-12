# OIDC Client Registration and Delegated Management Policy

**Status:** Proposed policy; owner approval required before implementation.
**Date:** 2026-12-04

This document defines the proposed lifecycle and security boundary for OIDC clients registered with Auth-Gateway. It separates global issuer administration from delegated consumer-application configuration. It does not authorize implementation or database schema creation.

## 1. Purpose and terminology

An OIDC Client represents one application integration with Auth-Gateway. A single product may need multiple clients for distinct runtime boundaries, such as:
- Rockpedia browser BFF;
- Rockpedia native mobile application;
- Rockpedia administrative interface, if it has a separate security boundary;
- AI-Gateway web BFF.

Do not create one client per end user. Do not reuse a confidential client credential across unrelated applications or environments.

A client registration is not the same as:
- an Account;
- an upstream ExternalProvider configuration;
- a resource/API audience;
- a consumer application's local user, role or permission.

## 2. Client types

| Type | Example | Client authentication | Recommended flow | Status |
|---|---|---|---|---|
| Confidential web/BFF | Rockpedia BFF | Server-held credential or stronger approved method | Authorization Code + PKCE | Preferred browser pattern |
| Public browser | Blazor WebAssembly direct client | None; client ID is public | Authorization Code + PKCE | Only if credentialed via the Auth-Gateway UI; admin block (owner decision, 2026-12-12) |
| Native | .NET MAUI app | None; client ID is public | System browser + Authorization Code + PKCE | Supported direction; details separate |
| Service | Background integration | Client authentication | Client Credentials or another service flow | Deferred; separate decision |

The client type determines which grants, response types and authentication methods can be enabled. A public client must never be issued or expected to protect a client secret.

## 2.1 SPA credentialing and admin block (owner decision, 2026-12-12)

Owner decision (item 3 of the Proposed-contracts review queue): a browser SPA (public) client must be registered and credentialed on the Auth-Gateway site, through a client registration/credentialing UI in Auth-Gateway itself, and an administrator must have a block option for a credentialed SPA client. The confidential BFF remains the standard browser pattern; an SPA without credentialing does not authenticate, and blocking revokes the client's access. Minimum derived requirements: an active/blocked client state, issuer-side enforcement on authorization and refresh, and an audit trail of credentialing and blocking actions. The detailed credentialing flow, who may request credentialing, approval steps, block/unblock semantics and the UI itself are part of this document's subject (queue item 5, client registration) and remain Proposed; building the UI is future implementation, not authorized by this decision. See [Browser Client Integration](browser-client-integration.md).

## 3. Registration lifecycle

Recommended lifecycle:

1. An Auth-Gateway Administrator creates a client registration with a unique, immutable client ID.
2. The Administrator chooses the client type, owning consumer/product, initial responsible Account(s), environment and initial protocol settings.
3. The Administrator registers exact redirect URIs, post-logout redirect URIs, allowed grant/response types, scopes and resource audiences.
4. The Administrator assigns one or more Client Managers to the registration.
5. The Client Manager can manage the delegated application settings described in Section 4, including the per-client upstream provider allowlist.
6. Changes to security-critical protocol settings are either restricted to an Auth-Gateway Administrator or require explicit approval.
7. The client can be enabled, suspended, rotated or decommissioned with audit and defined session/grant revocation effects.

A client must be disabled by default until its required registration fields and security settings have been reviewed. Client IDs are identifiers, not secrets.

## 4. Delegated Client Manager permissions

### Recommended permissions

A Client Manager should be able to:
- view the client ID, issuer/authority, client type and safe integration metadata;
- view the currently effective global provider instances available for that client;
- select/deselect provider instances from the globally enabled set, saving the server-side client allowlist;
- generate and copy the consumer-safe AuthGateway configuration JSON;
- view registered redirect/logout URI values and request changes;
- view the client integration documentation and validation status;
- view a security/audit history for changes they are authorized to manage.

The provider selection workflow is an explicit delegated responsibility: the Client Manager selects which globally configured provider instances the consumer application offers. The user's own linked identity enablement is a separate account-level preference and cannot override the client allowlist.

### Keep administrative control over high-impact settings

Initial recommendation: only an Auth-Gateway Administrator can:
- create or delete a client registration;
- change client type or client authentication method;
- add/change/remove redirect URIs or post-logout redirect URIs;
- change allowed grant types, response types or protocol extensions;
- assign or remove Client Managers;
- create, rotate or revoke confidential client credentials;
- change resource audiences and privileged scopes;
- suspend/reactivate a client or revoke all of its sessions/grants;
- change global provider registry settings.

A Client Manager may submit a change request for these fields. This is deliberately stricter than allowing an arbitrary project developer to redirect authorization codes to a new host or broaden token privileges.

Whether a verified organization/domain owner should be allowed to manage redirect URIs without an Auth-Gateway Administrator remains open. If later supported, it needs domain ownership verification, audit, notification and safe removal of stale URI entries.

## 5. Required client registration fields

Proposed conceptual fields:

| Field | Purpose | Security notes |
|---|---|---|
| ClientId | Stable public identifier | Unique; never treated as a secret |
| DisplayName | Human-readable application name on hosted login/consent | Sanitized; no untrusted HTML |
| Product/Owner | Consumer product and responsible organization/team | Audit and ownership |
| ClientType | Confidential, public browser, native or service | Drives allowed flows and credentials |
| Environment | Development, staging, production | Do not reuse production credentials in non-production |
| RedirectUris | Exact callback destinations | Exact string allowlist; no wildcard matching |
| PostLogoutRedirectUris | Exact destinations after logout | Exact allowlist; no arbitrary returnUrl |
| BackChannelLogoutUri | Dedicated server-to-server logout endpoint for the consumer | Exact HTTPS URI; no wildcard; high-impact audited change |
| BackChannelLogoutSessionRequired | Whether the client requires a session identifier (sid) in Logout Tokens | Recommend true for BFF clients; requires issuer sid in ID Tokens and Logout Tokens |
| AllowedGrantTypes | Permitted OAuth grants | Authorization Code only for initial interactive clients |
| AllowedResponseTypes | Permitted protocol response types | Code only for initial interactive clients |
| RequirePkce | Enforce PKCE | Required for public clients; recommended for confidential clients |
| AllowedScopes | Approved OIDC/API scopes | Least privilege |
| AllowedAudiences/Resources | APIs for which access tokens may be issued | Explicit resource boundary |
| ProviderAllowlist | Globally available upstream providers selected for this client | Server-side enforcement |
| AllowedOrigins | Browser origins allowed for CORS where applicable | Exact origins; separate from redirect URIs |
| PostLogoutBehavior | Logout endpoint and supported protocol behavior | No arbitrary redirects |
| ClientManagers | Accounts delegated to manage approved client settings | Least privilege and audited |
| Status | Pending, enabled, suspended, decommissioned | Disabled until reviewed |

These are conceptual requirements, not a proposed final EF Core entity or JSON schema.

## 6. Redirect, origin and callback validation

Redirect URIs and CORS origins are different controls:

- Redirect URI: where the authorization server sends the browser with the authorization response.
- Post-logout redirect URI: where the browser may be sent after a validated logout transaction.
- Allowed origin: which browser origin may read credentialed cross-origin API responses under CORS.

Required direction:
- exact string matching for redirect and post-logout URI allowlists;
- no wildcard host/path matching for web clients;
- HTTPS in production;
- no open redirector or user-controlled returnUrl;
- validate native redirect schemes under a separate platform policy;
- bind the authorization transaction to state, nonce, client, redirect URI and PKCE verifier/challenge;
- use PKCE S256; do not allow downgrade;
- treat callback changes as high-impact audited changes;
- do not assume that a CORS allowlist makes a redirect URI safe or vice versa.

The authorization server must validate the client and redirect URI before showing the hosted provider-selection/login page.

For clients that enable OIDC Back-Channel Logout, validate the registered BackChannelLogoutUri as an exact HTTPS endpoint. Changes to this URI or its session-required setting are security-critical registration changes and must be administrator-controlled and audited. For a BFF client, recommend requiring sid. Auth-Gateway's sid identifies its OP user-agent/device session and is included in ID Tokens as well as Logout Tokens. Each Logout Token is still addressed to one client through aud; the receiving client resolves the sid only within its own local-session mapping. The same OP sid may be associated with more than one client, while grants and local sessions remain client-specific. See the [OIDC Token, Session and Logout Contract](oidc-token-session-contract.md).

## 7. Scopes and resource audiences

Separate OIDC identity scopes from API authorization scopes.

Initial identity scopes to evaluate:
- openid — required for OIDC sign-in;
- profile — only the profile claims the consumer actually needs;
- email — optional; not an identity key or account-linking mechanism.

Resource/API scopes must be defined per API audience and represent coarse protocol capabilities, not consumer business roles. Example names might describe API access such as rockpedia.catalog.read or rockpedia.collection.write, but their final meaning and enforcement are owned by the Rockpedia API.

The access token audience must identify the intended API. A client must not obtain a token for an API merely because it has a valid login session. Auth-Gateway should issue only scopes and audiences approved for that client and resource.

The offline_access scope and refresh-token issuance must remain disabled unless the client type and refresh-token policy explicitly permit them. A browser BFF may request refresh capability under its approved confidential-client policy. A direct browser public client must not inherit that capability by default.

## 8. Credentials and rotation

For confidential clients:
- generate high-entropy credentials through Auth-Gateway;
- show a newly generated secret only once;
- never include a secret in the generated consumer JSON, browser config or source-controlled examples;
- store verifier material using a suitable one-way protection mechanism where supported by the selected library; if a credential must be recoverable, protect it with the approved secret-management/encryption design;
- support overlapping credentials during rotation where the library supports it;
- record creation, last use, rotation, revocation and failed authentication;
- revoke compromised credentials promptly and define the effect on active grants/sessions.

Do not send a confidential secret to a Client Manager unless the product explicitly requires that person to provision the server. Prefer a secure one-time delivery/secret retrieval process with least privilege. Client Manager access to the generated public JSON must not expose client secrets.

For public browser and native clients, no client secret exists. Security comes from the public-client flow, PKCE, exact redirects, audience/scope restrictions and API authorization.

## 9. Environment isolation

Development, staging and production must have separate client registrations:
- separate client IDs;
- separate redirect and post-logout URI allowlists;
- separate confidential credentials;
- separate API audiences/resources where practical;
- separate provider policy where appropriate;
- no production secrets in local settings or GitHub repositories.

A development client must not be allowed to request production API scopes/audiences by default.

## 10. Client suspension and decommissioning

Suspending a client should:
- block new authorization requests and token issuance for that client;
- revoke its refresh grants;
- enqueue OIDC Back-Channel Logout notifications for affected consumer sessions when a valid endpoint is registered;
- use durable retry and consumer idempotency as defined in the [Consumer Logout and Revocation Contract](consumer-logout-and-revocation-contract.md);
- define the remaining lifetime/validation behavior for already-issued access tokens;
- preserve audit history and registration metadata.

Decommissioning should be a separate explicit state/operation from temporary suspension. It must prevent reactivation without administrator review and follow a defined retention policy for audit and client identifiers.

## 11. Audit requirements

Record at minimum:
- client created, enabled, suspended, reactivated and decommissioned;
- Client Manager assigned/removed;
- provider allowlist changed;
- redirect URI, post-logout URI, scope, audience or grant policy change requested/approved/rejected;
- confidential credential created, rotated, revoked or failed authentication;
- generated integration configuration accessed/copied if the product can reliably audit that action;
- client logout/revocation events and delivery failures.

Each event should include actor, target client, UTC timestamp, outcome, changed fields (without secrets), reason/correlation ID and approval actor where applicable. Never log client secrets, authorization codes or tokens.

## 12. Decisions requiring owner approval

| ID | Decision | Recommendation | Status |
|---|---|---|---|
| CLI-01 | Client registration ownership | Auth-Gateway Administrator creates clients and assigns Client Managers | Proposed |
| CLI-02 | Client Manager authority | Delegate provider allowlist and safe metadata; keep protocol/security settings administrator-controlled | Proposed |
| CLI-03 | Redirect URI changes | Administrator-only initially; Client Manager can request changes | Proposed |
| CLI-04 | Browser client default | Confidential BFF | Proposed |
| CLI-05 | Public browser clients | Allow only by explicit approval and documented threat model | Proposed |
| CLI-06 | Grant types | Authorization Code only for first interactive release; no Implicit or Resource Owner Password | Proposed |
| CLI-07 | Client authentication | Secret for initial confidential-client POC; evaluate private_key_jwt/mTLS | Open |
| CLI-08 | Scope/audience model | Explicit resource audience and least-privilege scopes; no consumer roles in Auth-Gateway | Proposed |
| CLI-09 | Redirect/CORS distinction | Separate exact allowlists and validation | Proposed |
| CLI-10 | Environment separation | Separate client registration and credentials per environment | Proposed |
| CLI-11 | Client suspension | Block new flows, revoke refresh grants, notify consumers; define access-token residual window | Proposed |
| CLI-12 | Client Manager domain verification | Consider only after initial release | Deferred |

## 13. Implementation gates

Before implementation:
1. Approve client types and first-release client registration fields.
2. Decide the Client Manager delegation boundary and redirect URI change workflow.
3. Define the first resource audience and scopes for Rockpedia and AI-Gateway.
4. Select confidential-client authentication and secret rotation behavior.
5. Define environment isolation, client suspension and Back-Channel Logout callback registration/validation.
6. Integrate provider allowlist management with the existing consumer setup wizard.
7. Validate the registration model, Logout Token metadata and callback behavior in the OIDC server library proof of concept.

Related documents:
- [Hosted Login Experience](hosted-login-experience.md)
- [Consumer Application Provider Setup Wizard](consumer-provider-setup-wizard.md)
- [OIDC Token, Session and Logout Contract](oidc-token-session-contract.md)
- [Consumer Logout and Revocation Contract](consumer-logout-and-revocation-contract.md)
- [Registration and Consumer Client Access Policy](registration-and-client-access-policy.md)
- [ADR-003: OIDC Protocol and Client Flow](../decisions/ADR-003-oidc-protocol-and-client-flow.md)

## References

- [RFC 9700 — Best Current Practice for OAuth 2.0 Security](https://www.rfc-editor.org/rfc/rfc9700.html)
- [RFC 10017 — OAuth 2.0 for Browser-Based Applications](https://www.rfc-editor.org/rfc/rfc10017.html)
