# OIDC Authentication, Authorization and Session Lifecycle

**Status:** Proposed end-to-end lifecycle; owner approval required before implementation.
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

A client allowlist is not merely a list of buttons. If an existing OP session was authenticated through a provider that is not allowed for the requesting client, the initial recommendation is to require a fresh authentication through a permitted provider. If interaction is not possible, deny the request. Whether the allowlist instead governs only new provider challenges is an owner decision and must not be left implicit.

An Account created through Rockpedia does not thereby gain access to another client. A user who already has an OP session but lacks access to a second client must be denied or complete the separately approved assignment/invitation process; do not create another Account and do not silently broaden access.

### 2.4 Issue and redeem the authorization code

1. Complete any required consent or client-specific approval step. Consent requirements and persistence are still open; do not imply that authentication itself is consent to every scope.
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

## 7. Owner decisions still open

| ID | Decision | Initial recommendation | Status |
|---|---|---|---|
| FLOW-01 | Existing OP session across clients | Reuse SSO, but evaluate client access independently on every authorization | Proposed |
| FLOW-02 | Provider allowlist with reused OP session | Require fresh auth if the session's authentication provider is not allowed by the requesting client | Proposed |
| FLOW-03 | Consent and remembered consent | Define client/scope/resource consent and persistence; do not infer consent from login | Open |
| FLOW-04 | Client authorization/grant cardinality | Define when a new authorization reuses, narrows, supersedes or creates a separate grant | Open |
| FLOW-05 | Authorization code lifetime and transaction persistence | Short-lived, single-use, bound to client/redirect/PKCE/session context | Proposed |
| FLOW-06 | OP session idle and absolute lifetime | Define both; require reauthentication when policy demands | Open |
| FLOW-07 | Refresh rotation concurrency | Atomic rotation, reuse detection and explicit concurrent-request race policy | Open |
| FLOW-08 | Offline access | Disable by default for initial interactive clients; separately approve any offline use | Proposed |
| FLOW-09 | RP-Initiated Logout semantics | Distinguish local-only logout from ending the OP session | Proposed |
| FLOW-10 | Identity unlink/provider disable dependency | Revoke sessions based on immutable authentication provenance | Proposed |
| FLOW-11 | Step-up continuity | Define whether step-up preserves or replaces OP session/sid and how provenance is represented | Open |
| FLOW-12 | Access-token residual validity | Select JWT expiry, introspection or online status check | Open |
| FLOW-13 | Local session lifetime | Consumer local session must not outlive the approved central session/grant policy without an explicit offline model | Proposed |

## 8. Implementation gates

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
- [OIDC Token, Session and Logout Contract](oidc-token-session-contract.md)
- [Registration and Consumer Client Access Policy](registration-and-client-access-policy.md)
- [Hosted Login Experience](hosted-login-experience.md)
- [Consumer Logout and Revocation Contract](consumer-logout-and-revocation-contract.md)
