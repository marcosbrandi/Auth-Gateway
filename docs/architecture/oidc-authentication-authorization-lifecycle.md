# OIDC Authentication, Authorization and Session Lifecycle

**Status:** FLOW-01..13 decided by the owner on 2026-12-12 (item 4 of the Proposed-contracts review queue; see Section 8). Remaining detail in this document (exact claims, assurance taxonomy, persistence shape) stays Proposed; implementation is not authorized.
**Date:** 2026-12-05
**Scope:** Auth-Gateway as OIDC Provider, initially interactive browser consumers such as Rockpedia.

This document connects hosted login, central Account/client access, OIDC authorization-code issuance, token renewal, session state and logout. It is a protocol and policy proposal, not an implementation specification. It does not authorize packages, schema, migrations, endpoints or production authentication behavior.

## 1. Security objects that must remain separate

| Object | Owner | Identity / relationship | Lifecycle |
|---|---|---|---|
| ExternalIdentity | Auth-Gateway | Trusted upstream issuer/provider namespace + exact subject; belongs to one Account | Linked, enabled/disabled, unlinked/tombstoned |
| Account | Auth-Gateway | Stable central subject (`sub`) | Active, suspended/disabled, recovery/closure policy |
| OP session | Auth-Gateway | One authenticated user-agent/device session; identified by opaque `sid` | Created by authentication, renewed under policy, terminated/expired |
| Authorization transaction | Auth-Gateway | One client request, bound to client, redirect URI, state, nonce and PKCE challenge | Pending, completed, denied, expired, consumed |
| Client authorization / grant | Auth-Gateway | Account + client + approved resource/scope context, associated with an OP session where applicable | Active, narrowed, revoked, expired |
| Refresh-token family | Auth-Gateway | One client grant and its rotation lineage | Active, rotated, revoked, expired |
| Access token | Auth-Gateway; validated by resource API | Client grant + one explicit resource audience + scopes | Short-lived, expires or is rejected by online revocation policy |
| Consumer local session | Consumer (e.g. Rockpedia) | Consumer-owned session mapped to issuer, client, `sid` and `sub` | Created, active, revoked, expired |

An authorization code is a one-time credential, not a durable grant. A refresh-token family is not a session. A consumer cookie is not an Auth-Gateway cookie. No identifier may be substituted for another merely because their lifetimes are related.

## 2. End-to-end interactive authorization

### 2.1 Request validation — before login UI

1. The client sends an OIDC Authorization Code request using its registered `client_id`, exact `redirect_uri`, `response_type=code`, requested scopes/resources, `state`, `nonce` and PKCE challenge.
2. Auth-Gateway validates the client is enabled, the redirect URI is an exact registered value, the response/grant type is permitted, PKCE uses S256, requested scopes/audiences are allowed, and protocol parameters are well-formed.
3. Invalid requests are rejected before showing a provider choice or disclosing account existence. Never accept a browser-supplied return URL as a redirect destination.
4. The authorization transaction is bound server-side to the client, redirect URI, PKCE challenge, state/nonce correlation, requested resources/scopes and expiry.

### 2.2 Resolve an existing OP session or authenticate

1. If the browser has a valid Auth-Gateway session cookie, resolve the active OP session and Account from server-side state.
2. Verify the Account and OP session remain active and satisfy required authentication freshness/assurance.
3. Honor OIDC interaction requirements such as `prompt=login`, `prompt=none` and `max_age`; do not silently bypass a required fresh authentication. If interaction is required but prohibited, return the appropriate OIDC error rather than issuing a code.
4. If no usable OP session exists, show the hosted Auth-Gateway provider-selection experience and authenticate through an enabled upstream provider.
5. Resolve the exact upstream (issuer, subject). Create a new Account + first ExternalIdentity atomically only when the requesting client's registration policy permits it. Never auto-link by email.
6. Record immutable authentication provenance for the OP session: the ExternalIdentity that performed the successful authentication, authentication time, provider reference and validated assurance/context.

A valid OP session means the person has authenticated to Auth-Gateway. It does **not** mean the person is authorized to use every registered client.

### 2.3 Evaluate the requesting client's policy on every authorization

After authentication (including when reusing an existing OP session), independently evaluate:
- client registration is enabled and not suspended;
- Account is active and eligible;
- Account has access/assignment to this exact client;
- the requested provider/authentication context satisfies this client's provider policy;
- the requested resource audiences and scopes are allowed;
- any approved client-specific onboarding, terms or consent requirement is satisfied.

A client allowlist is not merely a list of buttons. If an existing OP session was authenticated through a provider that is not allowed for the requesting client, fresh authentication through a permitted provider is required (FLOW-02, owner decision 2026-12-12). If interaction is not possible, deny the request.

An Account created through Rockpedia does not thereby gain access to another client. A user who already has an OP session but lacks access to a second client must be denied or complete the separately approved assignment/invitation process; do not create another Account and do not silently broaden access.

### 2.4 Issue and redeem the authorization code

1. Complete any required consent or client-specific approval step. Explicit consent is required only for sensitive scopes (FLOW-03, owner decision 2026-12-12), is remembered and is revocable; authentication itself is not consent to every scope.
2. Create a short-lived, single-use authorization code bound to the validated client, exact redirect URI, PKCE challenge, authorization transaction and authenticated subject/session context.
3. Redirect only to the exact registered redirect URI with the code and original state.
4. The client redeems the code at the token endpoint. Validate client authentication for confidential clients, code expiry/single-use, client and redirect binding, and the PKCE verifier.
5. Reject code reuse, mismatched client/redirect/verifier, expired transactions and replay. Do not return tokens from an invalid transaction.

## 3. Session and token issuance

On successful code redemption:
- Issue an ID Token to the OIDC client with the correct issuer, client audience, subject, nonce and authentication claims required by the approved profile.
- If Auth-Gateway advertises `backchannel_logout_session_supported=true`, include the OP `sid` in ID Tokens so the client can correlate its local session with later Logout Tokens.
- Issue an access token only for an explicitly approved resource audience, with least-privilege scopes and the correct client context.
- Do not put Rockpedia roles, collection ownership or catalog-admin permissions into central tokens.
- Issue a refresh token only if the client type and policy explicitly allow it. Initial interactive browser direction: confidential BFF only; do not enable `offline_access` by default.

### 3.1 Existing OP session authorizing another client

A valid OP session may be reused to authenticate a new authorization request for another client, but that client must independently pass all client-access, provider, scope, audience and consent checks.

The same OP session `sid` may be present in ID Tokens issued to more than one client. The client-specific authorization/grant, refresh-token family and consumer local session remain separate. A Logout Token is addressed to one client through `aud`; the receiving client resolves the `sid` only against its own session mapping. A notification to one audience must not cause a different client to log out.

If the user signs in through a new browser/device, create a new OP session and a different opaque `sid`, even for the same Account.

### 3.2 Refresh and renewal

For each refresh request, validate:
- the refresh token is active, not expired, not previously consumed and belongs to this client/grant;
- the client is still enabled and the Account/client authorization remains valid;
- the OP session/grant remains eligible under the approved session and offline-access policy;
- the requested resource/scope is no broader than the original approved authorization.

When rotation is enabled, atomically consume the presented refresh token and issue its successor. Detect reuse of an already-rotated token and apply the approved family-revocation/security response. Concurrent refresh requests need an explicit race policy so normal parallel requests are not mistaken for token theft.

Do not let refresh silently restore a suspended Account, disabled client, revoked grant or terminated OP session. Define absolute lifetime, inactivity timeout, renewal and reauthentication separately; a sliding refresh window must not extend the absolute limit indefinitely.

For confidential BFF clients, serialize refresh requests across all replicas for the same grant/family; process-local locks are insufficient. Do not introduce a generic grace window for a consumed token. If the request may have reached the token endpoint but its outcome is unknown, the conservative initial behavior is reauthentication rather than retrying the old token. A custom idempotent-response extension remains an unselected future option and requires separate approval. See [BFF Refresh Protocol Integration](bff-refresh-protocol-integration.md) for the consumer-side state machine, lease-expiry rules and failure matrix.

The first interactive-client proposal is no `offline_access` unless a distinct use case is approved. OIDC Back-Channel Logout says refresh tokens issued without `offline_access` for a session being logged out SHOULD be revoked; tokens issued with `offline_access` normally SHOULD NOT be revoked. Any later offline-access support therefore needs a deliberate policy and user-facing meaning, not an accidental flag.

## 4. Lifecycle and revocation matrix

| Event | OP session | Client grant / refresh family | Consumer local session |
|---|---|---|---|
| User signs out of Rockpedia only | Remains active unless user separately chooses issuer logout | Revoke the relevant Rockpedia grant/family according to policy | Rockpedia ends its own session immediately |
| User chooses issuer logout from Rockpedia | Terminate the identified OP session after validated logout flow | Revoke eligible grants/families associated with that OP session | Notify each affected client; each invalidates only its mapped session(s) |
| User signs out everywhere | Terminate all OP sessions for the Account | Revoke all eligible client grants/families | Notify every affected client/session |
| Account suspended/disabled | Terminate all active OP sessions | Revoke all grants/families; deny authorization and refresh | Notify all registered affected clients |
| One client suspended | Other OP sessions remain | Revoke grants for that client only | Notify that client; other clients remain active |
| One ExternalIdentity disabled/unlinked | Revoke OP sessions whose recorded authentication provenance depends on that identity, subject to approved recovery/step-up policy | Revoke grants associated with those sessions | Notify affected clients; preserve unrelated sessions |
| Upstream provider globally disabled for compromise | Revoke OP sessions whose recorded authentication provenance depends on that provider | Revoke associated grants/families | Notify affected clients |
| Refresh-token reuse detected | Do not automatically terminate every Account session unless the approved risk policy says so | Revoke the implicated token family/grant; consider broader action based on evidence | Invalidate the local session associated with the affected grant when signaled |
| Rockpedia local suspension | No central change | No central change | Rockpedia invalidates/denies local sessions and operations |

Central revocation must complete independently of consumer delivery. Back-Channel Logout delivery is durable and retried; consumers process it idempotently. A self-contained access token already issued may remain usable until expiry unless the API performs online status/introspection or an equivalent revocation check. Never claim instantaneous access-token revocation without that mechanism.

## 5. Logout operations and protocol boundaries

### Consumer-local logout

The consumer clears/revokes its own local session first. It may call the token revocation endpoint for its refresh token or grant according to the approved policy. It does not need a Back-Channel Logout notification to itself merely to clear the session that initiated logout. It must not claim that the Auth-Gateway browser session or other clients have ended.

### RP-Initiated Logout

When the user chooses to leave the issuer session as well, the consumer performs browser navigation to the Auth-Gateway end-session endpoint using the approved OIDC RP-Initiated Logout parameters (including a valid `id_token_hint` where applicable and an exact registered post-logout redirect URI). Auth-Gateway validates the request and applies the chosen issuer-session logout policy. A post-logout redirect is not an authorization decision and must never be open-ended.

### Auth-Gateway issuer logout

The user can end the current OP session from the Auth-Gateway account/session UI. Auth-Gateway terminates that OP session, revokes eligible associated grants and queues Back-Channel Logout notifications for affected clients. Other OP sessions/devices remain active unless the user chooses global sign-out or policy requires broader revocation.

### Global sign-out

The user explicitly chooses all devices/sessions. Auth-Gateway revokes all active OP sessions and eligible grants for the Account and queues notifications for all affected clients. The UI must distinguish this from ending only the current browser/device session.

### Back-Channel Logout

Back-Channel Logout is an issuer-to-client server notification, not the consumer's local logout action and not a generic security-event payload. Each Logout Token is addressed to the registered client audience and contains `sid`, `sub` or both. A client that requires `sid` must not receive a subject-only fallback. The client validates the token and durably invalidates matching local session state before acknowledging success.

RP-Initiated Logout (browser navigation), Back-Channel Logout (server-to-server notification), token revocation and local-session deletion are distinct mechanisms. One must not be presented as a substitute for the others.

## 6. Edge cases and required behavior

- **Existing OP session, new client:** reuse authentication only after independent client-access and provider-policy checks; never equate SSO with authorization.
- **Existing OP session, client access denied:** do not issue a code; preserve the OP session unless the denial is itself a security event.
- **Existing OP session, provider no longer allowed:** require a fresh permitted authentication or deny; do not silently ignore the provider policy.
- **`prompt=none` but interaction/reauthentication required:** return the applicable OIDC interaction/login error; never display UI or silently downgrade the requirement.
- **Account suspended during authorization/code redemption/refresh:** re-check at the relevant trust boundary and deny; do not rely solely on the earlier login result.
- **Client suspended after code issuance but before redemption:** reject code redemption and token issuance.
- **Client suspended after token issuance:** revoke its grants/families and notify only that client; access-token residual validity remains governed by the selected API validation strategy.
- **Duplicate authorization callback or code redemption:** use transaction/code single-use semantics; do not create duplicate local users or grant families.
- **Concurrent refresh:** serialize or otherwise safely coordinate rotation; define whether a narrowly bounded reuse grace mechanism exists before implementation.
- **Consumer unavailable during logout:** keep the notification pending and retry; central revocation does not wait for the consumer.
- **Multiple local sessions mapped to one `sid`:** invalidate every local session in the receiving client that genuinely maps to that issuer/client/sid tuple; do not affect another client.
- **External identity linked after session creation:** do not rewrite the session's authentication provenance. A new step-up event is separately recorded; whether it changes the current session's dependency set is open.

## 7. Consent, grant cardinality, refresh concurrency and step-up

These policies connect the protocol flow to the security objects above. The FLOW decisions were approved by the owner on 2026-12-12 (Section 8); they do not authorize a persistence schema or implementation.

### 7.1 Consent is not client assignment

Treat the following as separate controls:

1. **Client registration:** Auth-Gateway operator decides whether a client is trusted, which redirect URIs it may use, which resources/scopes it may request and which authentication methods it accepts.
2. **Account-to-client assignment:** an administrator, invitation or approved self-service process decides whether the Account is eligible to use that client. This is an entitlement, not user consent.
3. **User consent:** the Account holder authorizes the client to receive particular claims or exercise particular permissions, where the data/action and applicable policy require consent.
4. **Authentication:** proves an authentication event occurred. It does not grant the client arbitrary scopes or data access.

Initial proposal:

- Do not show a consent screen on every login solely for `openid` and the minimum identity claims required to establish the user's session, provided the client is registered, the user has client assignment, and the disclosure is covered by the approved first-party privacy/product policy.
- Require explicit, understandable consent for non-essential profile disclosure, sensitive or personal-data scopes, access to external/private data, write/destructive scopes, and any future offline/background access.
- Consent UI must identify the registered client using operator-controlled display name and purpose, and describe the requested resource and actions. Never trust a display name supplied in the authorization request.
- `prompt=consent` must cause a consent interaction even when a remembered consent record exists. If interaction is prohibited (for example `prompt=none`), return the applicable interaction-required error rather than silently accepting or displaying UI.
- A remembered consent is bound to the central subject, client ID, resource/audience, normalized scope set and consent/policy version. It is not global across clients, devices or audiences.
- A remembered consent may satisfy a request whose scopes are a subset of the still-valid consent for the same client and resource. Any scope/resource expansion, materially changed purpose, policy version invalidation or expired consent requires a new decision.
- Provide a way for the user to review and revoke remembered consents. Revocation prevents future issuance/refresh under that consent and revokes affected grants/families according to the approved propagation policy.
- Account-to-client assignment may be revoked independently of user consent; either condition can block authorization.

The exact baseline identity claims, consent expiry, policy-version migration and whether first-party clients can use a simplified notice remain owner/product/privacy decisions. Do not encode consent as a boolean on Account or treat a prior login as consent.

### 7.2 Grant cardinality and reuse

Keep the following cardinalities distinct:

- One Account can have many OP sessions (for browsers/devices).
- One OP session can authorize multiple clients through independent client grants.
- One client grant can contain one or more explicitly approved resource/scope permissions, subject to the resource-audience model.
- A refresh-token family belongs to one client grant and one rotation lineage.
- A client may have multiple grants for the same Account when they represent genuinely separate OP sessions/devices or distinct approved authorization contexts.
- A consumer may maintain multiple local sessions mapped to the same issuer/client/sid tuple; Back-Channel Logout invalidates all matching sessions for that client only.

Initial grant policy proposal:

1. Use a stable grant identity for the same `sub + client_id + OP sid + resource/audience` authorization context. Do not create a new grant or refresh family on every authorization-code flow when an active grant already represents the same approved authorization.
2. Reuse an active grant only when its Account, client, OP session, resource, scope ceiling, consent record/version and client policy remain compatible.
3. A request for a strict subset of the existing approved scopes may reuse the grant without broadening it. The access token issued for that transaction still contains only the scopes requested and approved for that token.
4. A scope or resource expansion requires the corresponding new/expanded consent and policy checks. After approval, update the grant's authorization version and rotate or replace its refresh family; do not let an old refresh token mint the expanded privileges.
5. A material reduction in privileges must take effect immediately for future issuance. Prefer superseding the old grant/family rather than silently retaining a refresh token that can restore the broader scope set. Existing self-contained access tokens remain subject to the separately selected residual-validity strategy.
6. If consent is revoked, client assignment is removed, the client is suspended, or the OP session ends, mark the relevant grant/family revoked. Do not create a replacement grant as a side effect of refresh.
7. Different OP sessions/devices receive separate grants and refresh families, even for the same Account and client. Do not merge device sessions merely because the subject/client pair matches.

This is a logical cardinality rule, not a final database uniqueness constraint. The persistent model may need grant versions, consent records and resource-specific permission sets. Exact handling of multiple resources in one grant versus one grant per resource must be aligned with the selected OIDC library and token profile before schema design.

### 7.3 Refresh rotation, concurrency and lost responses

The authorization server must retain the rotation relationship so reuse of a consumed token can be detected. RFC 9700 describes rotation as issuing a successor, invalidating the previous token and retaining their relationship; if an invalidated token is replayed, the server cannot reliably know whether the legitimate client or an attacker was the replaying party. Revoking the active family is therefore the secure response, even though it may force the legitimate user to authorize again.

Initial proposal:

- **Client behavior:** a confidential BFF serializes refresh operations per grant/family (single-flight). All requests that need a new access token await the same in-progress refresh instead of submitting the same refresh token concurrently.
- **Server behavior:** atomically compare-and-consume the active token, persist its successor and update the family state in one transaction. Exactly one request can win the rotation.
- **Replay behavior:** use of an already-consumed token outside a recognized idempotent retry is treated as reuse; revoke the active family and emit a security event. Do not automatically terminate unrelated OP sessions or other clients.
- **No generic grace window:** do not accept an old token for an arbitrary time window merely to mask concurrency. Such a window also gives an attacker holding the old token time to race the legitimate client.
- **Lost response:** if the server committed rotation but the response was lost, the client may no longer possess the active successor. The simplest safe fallback is to require a new authorization flow. A more available option is a narrowly scoped idempotency extension: the client sends a unique request key; Auth-Gateway stores the exact successful response encrypted for a short bounded period, bound to the authenticated client, old-token fingerprint and request key; an identical retry returns the same response without creating another successor. Reuse with a different key remains replay and revokes the family. This extension is not an OAuth standard and must be approved and threat-modeled before implementation.
- **Storage:** refresh-token secrets must be high-entropy opaque values, stored as keyed hashes for lookup/verification where possible; any short-lived cached response required for idempotent retry must be encrypted with a dedicated key and aggressively expired. Never log tokens or idempotency response bodies.
- **Public clients:** do not issue refresh tokens to a public browser client by default. If ever approved, apply the RFC 9700 requirement for sender-constrained refresh tokens or rotation and define device binding/replay behavior explicitly.
- **Policy rechecks:** every refresh checks client status, Account status, grant/consent validity, resource/scope ceiling, family state and relevant OP-session policy. Rotation cannot revive revoked or suspended authorization.

Absolute lifetime and inactivity timeout remain separate limits. The client must handle invalidation at any time and must be able to restart authorization safely.

### 7.4 Step-up authentication and continuity

Step-up is a new authentication event that raises the assurance of an existing authenticated interaction; it is not account linking and not a new client grant by itself.

Initial proposal:

1. When a client requests stronger authentication, Auth-Gateway evaluates the requested context against its supported assurance policy. Use `max_age` to require recent active authentication and `acr_values` (where supported by the approved profile) to request an authentication context. `prompt=login` requires active reauthentication; `prompt=none` cannot be used to bypass an unmet step-up requirement.
2. For a successful step-up within the same still-active browser/device OP session and same Account, preserve the existing `sid`. This maintains the identity of the OP session while its assurance state changes.
3. Append an immutable authentication event recording time, exact ExternalIdentity/provider, validated methods (`amr`), achieved context (`acr`), assurance evidence and the reason/transaction that requested step-up. Never overwrite the original login event.
4. Maintain an explicit current-assurance view derived from the relevant successful events. ID Tokens must report `auth_time`, `acr` and `amr` consistently with the authentication context actually achieved and the claims profile. Do not claim a stronger context merely because the user completed another login screen.
5. A step-up through a different ExternalIdentity is allowed only if that identity is already securely linked to the same Account or a separately approved linking flow completes. Never change `sub` or merge Accounts as a side effect of step-up.
6. Record which identity/provider evidence contributed to the current assurance level. If an identity/provider is disabled or unlinked and the current assurance depends on it, the initial safe policy is to invalidate the affected OP session (or require a new qualifying step-up before further authorization); do not silently retain a higher assurance claim after its evidence is withdrawn.
7. A step-up does not automatically expand client assignment, scopes, resources, remembered consent or refresh-token privileges. Those checks remain independent.
8. If the user changes browser/device or the original OP session has expired/terminated, create a new OP session with a new `sid`; do not carry step-up state across unrelated sessions without a separately approved device/session continuity design.

The exact assurance taxonomy, accepted provider/method combinations, whether assurance can be downgraded without ending the session, and the identity-dependency revocation policy require owner approval. The initial recommendation is preserve sid for same-session step-up, immutable event history, and fail closed when the evidence supporting current assurance is revoked.

### 7.5 OP session and consumer-session lifetimes

Do not model session lifetime as one timestamp or one sliding timeout. Keep at least these controls distinct:

- **OP session idle timeout:** maximum inactivity period before the Auth-Gateway browser/device session requires authentication again.
- **OP session absolute lifetime:** maximum age from initial authentication, regardless of activity or token refresh.
- **Authentication freshness:** maximum age of the last qualifying active authentication event for a client or operation; enforce through `max_age` and the approved step-up policy.
- **Client grant lifetime:** authorization lifetime for one Account/client/resource context. It is not automatically extended by a browser visit.
- **Refresh-token family inactivity and absolute limits:** independent limits; rotation must not extend the family beyond its absolute lifetime.
- **Consumer local-session idle and absolute limits:** Rockpedia's own cookie/session limits, enforced independently of the browser's Auth-Gateway cookie.

Initial proposal:

1. Define configurable session policy profiles by client risk classification rather than one global timeout for every consumer. Auth-Gateway's client registration selects an approved profile; clients cannot lengthen their own policy by sending request parameters.
2. Apply both idle and absolute expiry to the OP session. Meaningful user activity may renew the idle deadline under policy, but silent background refresh, polling or token rotation must not keep the session alive indefinitely.
3. Enforce authentication freshness separately. A still-active OP session may need active reauthentication for a sensitive client or operation. An SSO cookie alone does not satisfy `max_age` or a stronger `acr` requirement.
4. A consumer local session must be invalidated when its mapped central grant/session is revoked or expires. Its own idle/absolute limits may be shorter, never silently longer than the authorization model that sustains it.
5. If a future offline-access grant is approved, document its independent lifetime and revocation semantics. Do not infer that an OP browser session remains active merely because an offline refresh token remains valid; nor assume logout revokes an `offline_access` token contrary to the approved OIDC policy.
6. Record creation, last meaningful activity, absolute expiry and revocation separately. Clock skew allowances are protocol-validation tolerances, not extensions to business session lifetime.

Owner decision (2026-12-12, FLOW-06/FLOW-13): the central OP session lasts 8 hours idle and 7 days absolute; each consumer defines its local session lifetime up to that central ceiling, and no local session survives the end of the central session without reauthentication. Risk tiers and which user actions count as meaningful activity remain open detail. Do not hard-code arbitrary durations into the entity model or confuse cookie expiry with central session expiry.

### 7.6 Access-token lifetime and residual validity

A signed self-contained access token remains cryptographically valid until its expiry unless the resource API performs an additional online or locally synchronized revocation check. Ending an OP session, revoking a refresh-token family or sending Back-Channel Logout does not magically erase a previously issued JWT from a resource server's validation path.

Initial proposal for interactive clients:

- Access tokens are JWTs with a **5-minute lifetime** (owner decision 2026-12-12, TOK-02/03/FLOW-12); the residual-validity window after revocation is therefore at most until expiry.
- Keep access-token audience and scopes narrow. A token must not outlive the relevant grant by design; token expiry should be no later than the remaining authorization lifetime.
- For ordinary low/medium-risk API calls, short expiry may be an acceptable residual-validity window if the product explicitly accepts it.
- For operations requiring immediate revocation (account suspension, sensitive writes, high-impact administration), the resource API needs an online authorization/grant check or a reliably propagated revocation/version mechanism. Do not rely on short expiry while claiming immediate invalidation.
- If reference tokens/introspection are selected, define availability, caching, timeout and fail-closed/fail-open behavior. If JWTs are selected, define how revocation events reach each API, how long caches may remain stale and what happens during event-delivery failure.
- The Rockpedia BFF can stop using tokens and invalidate its local session immediately after receiving a valid revocation notification, but this does not by itself revoke a token already copied elsewhere or invalidate an in-flight API request.
- The token profile, format, signing/key rotation, API cache behavior and exact lifetime must be selected together with the OIDC library and resource-server architecture.

There is no universal token lifetime that guarantees both immediate revocation and fully offline validation. The owner chose the 5-minute JWT residual window on 2026-12-12; documentation and UI must not promise instantaneous revocation of offline-validated JWTs within that window.

## 8. Owner decisions — item 4 decided 2026-12-12



| ID | Decision | Initial recommendation | Status |
|---|---|---|---|
| FLOW-01 | Existing OP session across clients | SSO reuse of the central session, with independent access/provider checks on every authorization | Decided (owner, 2026-12-12) |
| FLOW-02 | Provider allowlist with reused OP session | Fresh authentication through an allowed provider when the session's provider is not accepted by the requesting client | Decided (owner, 2026-12-12) |
| FLOW-03 | Consent and remembered consent | Explicit consent only for sensitive scopes; remembered and revocable; ordinary login shows no consent screen | Decided (owner, 2026-12-12) |
| FLOW-04 | Client authorization/grant cardinality | Single grant per user+client, reused; revoking it cuts all access; a new sensitive scope requires consent and expands the same grant | Decided (owner, 2026-12-12) |
| FLOW-05 | Authorization code lifetime | 2 minutes, single-use, bound to client/redirect/PKCE/session context | Decided (owner, 2026-12-12) |
| FLOW-06 | OP session idle and absolute lifetime | Central session: 8 hours idle, 7 days absolute | Decided (owner, 2026-12-12) |
| FLOW-07 | Refresh rotation concurrency | Atomic rotation, client single-flight, no grace window; lost response means reauthentication | Decided (owner, 2026-12-12) |
| FLOW-08 | Offline access | `offline_access` off by default; only for a client credentialed for it, as a sensitive scope with consent | Decided (owner, 2026-12-12) |
| FLOW-09 | Logout semantics | "Sign out" leaves only that app; sign-out-everywhere (central session + all clients via Back-Channel Logout, with confirmation/antiforgery) is a separate explicit option | Decided (owner, 2026-12-12) |
| FLOW-10 | Identity unlink/provider disable dependency | Unlinking/disabling an identity revokes the sessions that depend on it (immutable authentication provenance) | Decided (owner, 2026-12-12, as proposed) |
| FLOW-11 | Step-up continuity | Step-up preserves the same central session (`sid`) and appends an immutable authentication event | Decided (owner, 2026-12-12, as proposed) |
| FLOW-12 | Access-token residual validity | JWT access token, 5 minutes; residual validity runs until expiry | Decided (owner, 2026-12-12) |
| FLOW-13 | Local session lifetime | Consumer-defined, up to the central ceiling; never survives the end of the central session without reauthentication | Decided (owner, 2026-12-12) |

## 9. Implementation gates

Do not implement protocol endpoints, persistence, migrations or production authentication until:
1. The OIDC server/library and its supported session/logout semantics are validated in an isolated POC.
2. Client access, provider allowlist behavior for reused OP sessions, registration and onboarding policies are approved.
3. Browser client pattern and consumer trust boundary are selected.
4. Consent/scope/resource behavior is defined.
5. OP session, client grant, refresh family and local session lifetimes are approved.
6. Refresh rotation, concurrent refresh and reuse response are specified.
7. RP-Initiated Logout, Back-Channel Logout, revocation and access-token residual behavior are approved.
8. Identity provenance and step-up continuity are defined.
9. Tests cover the edge cases in Section 6, including multi-client SSO and client-specific logout isolation.

## References

- [OpenID Connect Core 1.0](https://openid.net/specs/openid-connect-core-1_0-final.html)
- [OpenID Connect RP-Initiated Logout 1.0](https://openid.net/specs/openid-connect-rpinitiated-1_0.html)
- [OpenID Connect Back-Channel Logout 1.0](https://openid.net/specs/openid-connect-backchannel-1_0-final.html)
- [OAuth 2.0 Security Best Current Practice (RFC 9700)](https://www.rfc-editor.org/rfc/rfc9700.html)
- [Logical Persistence Model and Transaction Invariants](logical-persistence-model.md)
- [OIDC Token, Session and Logout Contract](oidc-token-session-contract.md)
- [Registration and Consumer Client Access Policy](registration-and-client-access-policy.md)
- [Hosted Login Experience](hosted-login-experience.md)
- [Consumer Logout and Revocation Contract](consumer-logout-and-revocation-contract.md)
