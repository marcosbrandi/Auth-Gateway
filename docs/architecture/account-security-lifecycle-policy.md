# Account Security Lifecycle Policy

**Status:** Proposed recommendations; owner approval required before implementation.
**Scope:** Central Auth-Gateway Accounts, ExternalIdentity links, browser/native sessions, refresh grants and security audit.
**Date:** 2026-12-04

This document turns the open operational questions in [Account Linking and External Identity Lifecycle](account-linking-lifecycle.md) into a coherent first-release proposal. It is not an accepted security policy and does not authorize schema, migrations or implementation.

## 1. Security objectives

- A stolen or abandoned upstream identity must not silently preserve access to an Auth-Gateway Account.
- Linking, unlinking, recovery and privilege changes must require proof appropriate to their impact.
- Revocation must have a defined effect on existing sessions and refresh grants, not only future sign-ins.
- Recovery must not weaken identity proof by treating email equality or mailbox access alone as account ownership.
- Audit evidence must support incident investigation without storing credentials, tokens or unnecessary personal data.

## 2. Step-up authentication and freshness

### Recommendation

Require a fresh authentication ceremony for:
- linking or unlinking an external identity;
- enabling or disabling a sign-in identity when it could materially change account access;
- account recovery and changing recovery methods;
- changing an Auth-Gateway internal role;
- changing high-impact OIDC client or global provider security settings.

The ceremony should use a currently linked, enabled identity and should be bound to the current Auth-Gateway session and intended operation. Prefer an upstream authentication request that obtains a recent authentication event (for OIDC, validate `auth_time` when the provider supports it and use `max_age` where appropriate). Do not infer freshness from a long-lived Auth-Gateway cookie alone.

### Proposed freshness window

A maximum age of **5 minutes** is a reasonable starting proposal for high-impact identity and administrator operations. The system should record the authentication time and assurance/context used, and reject stale or missing evidence for operations that require step-up.

This is a proposed default, not an accepted value. Provider capabilities differ; if a provider cannot demonstrate sufficiently recent authentication, the user should authenticate through another linked method or the operation should be denied. A provider's `amr`/MFA claims must be validated and interpreted only according to a documented provider trust policy.

## 3. Sessions, refresh grants and revocation

### Recommended session model

Maintain separate server-side records and relationships for:
- Each Auth-Gateway OP browser/device session, identified by one opaque OIDC sid and associated with the Account.
- Each client authorization/grant established under that OP session, associated with its client ID and resource/audience policy.
- Each refresh-token family, associated with exactly the relevant client grant and its rotation/revocation lifecycle.
- Each consumer's local session, which is owned by that consumer and mapped to the validated issuer, client/audience, sid and subject.

The OP sid identifies the authenticated user-agent/device session at Auth-Gateway. It is not a client ID, grant ID, refresh-token-family ID or consumer local-session ID. One OP session may authorize multiple OIDC clients; those clients may receive the same sid in their ID Tokens, but their grants and local sessions remain independent. A new browser/device OP session receives a new sid.

Record authentication provenance as a durable event associated with the OP session:
- the ExternalIdentity used by the successful authentication ceremony, where applicable;
- authentication time and validated authentication context/assurance;
- the provider/issuer reference and the relevant internal identity reference;
- correlation to any later step-up or reauthentication event.

Do not infer authentication provenance from the Account's current linked identities. Linking another identity later does not retroactively change how the current OP session was authenticated. The initial proposal is that a fresh authentication through another identity creates a new OP session/sid rather than silently rewriting the provenance of an existing session. The exact step-up/session-continuity policy remains open.

Refresh-token rotation should detect reuse. Reuse of an invalidated token should revoke the associated token family and trigger a security event.

### Revocation triggers

| Event | Recommended effect |
|---|---|
| User signs out of one session | Revoke that session and its refresh-token family |
| User chooses sign out everywhere | Revoke all active sessions and refresh grants for the Account |
| ExternalIdentity is unlinked | Revoke sessions and refresh grants authenticated through that identity; require reauthentication for remaining sessions if risk warrants |
| ExternalIdentity is disabled | Revoke sessions/grants authenticated through that identity and block future use |
| Global provider is disabled for compromise | Block new authentication through it; revoke sessions/grants whose authentication depended on that provider |
| Account is suspended/disabled | Revoke all sessions and refresh grants; deny new authorization/token issuance |
| Auth-Gateway Administrator role is removed | Re-evaluate authorization immediately; revoke or refresh administrative sessions/grants so stale privileges cannot remain usable |
| Password/MFA/security event at upstream provider | Apply provider-specific policy; do not assume Auth-Gateway receives reliable revocation notification |

### Access-token limitation

Revoking a refresh grant does not invalidate an already-issued self-contained access token at every consumer instantly. Recommended first-release controls:
- short-lived access tokens (proposal: 5–10 minutes);
- revoke refresh grants immediately;
- use OIDC back-channel logout or a trusted revocation/event mechanism where supported by the client;
- require consumers to enforce token expiry and validate issuer, audience, signature and time claims;
- for especially sensitive consumer operations, allow online account/session status checks rather than relying only on a previously issued role or account-status claim.

The exact access-token lifetime, back-channel logout support and consumer behavior remain open. Do not promise instantaneous global revocation unless the selected token-validation architecture actually provides it.

The logical record inventory, cardinalities, uniqueness constraints and transaction boundaries are consolidated in the [Logical Persistence Model and Transaction Invariants](logical-persistence-model.md).

The consumer-facing notification format, Logout Token validation, durable delivery/retry and consumer acknowledgement requirements are specified in the [Consumer Logout and Revocation Contract](consumer-logout-and-revocation-contract.md). The OP sid lifecycle and client-grant separation are specified in the [OIDC Token, Session and Logout Contract](oidc-token-session-contract.md). The complete login, SSO reuse, client authorization, refresh and logout sequence is specified in the [OIDC Authentication, Authorization and Session Lifecycle](oidc-authentication-authorization-lifecycle.md). Central revocation must not depend on successful consumer delivery.

## 4. Unlinking, tombstones and re-linking

### Recommended unlink behavior

Unlinking is a security-sensitive operation, not deletion of the Account:
1. Require an authenticated session and successful step-up.
2. Re-check, inside the same transaction, that another enabled sign-in identity or approved recovery method remains.
3. Mark the identity as unlinked and unusable for authentication before completing the operation.
4. Revoke sessions and refresh grants tied to that identity.
5. Record the event and notify the account through remaining trusted channels where possible.
6. Preserve the stable Account subject (`sub`) and all consumer-local profiles.

The last usable identity must not be removed. A user who cannot satisfy the safeguard must use the recovery process rather than bypassing it through support or direct data changes.

### Tombstone and re-link proposal

Prefer a retained, non-authenticating tombstone over immediate hard deletion. It should preserve the identity's issuer namespace, exact subject (or a protected representation sufficient for uniqueness), former Account reference, unlink time and audit correlation. It must never be treated as a usable login identity.

Recommended rules:
- The same external identity may be re-linked to its former Account only after fresh proof of control and step-up to that Account, provided the Account remains active.
- It must not be linked to a different Account through ordinary self-service while the tombstone is retained.
- Re-linking must create a new auditable link event; it must not erase the unlink history.
- Account deletion, legal retention and tombstone expiry require a separately defined policy. Do not silently free an identity key in a way that permits account takeover or unintended account reassignment.

Whether tombstones are retained indefinitely, for a defined period, or until a controlled account-deletion process is open. The exact storage representation and privacy/legal retention period require review.

## 5. Account recovery

### Recovery hierarchy proposal

1. **Preferred:** authenticate with another already-linked, enabled external identity.
2. **If configured:** use a pre-enrolled recovery method that was established while the user had a valid authenticated session and protected by step-up.
3. **Last resort:** a controlled support/administrator recovery process with independent identity verification, dual control for high-risk cases, delay/notification and complete audit.

A matching email address, a provider email claim, access to an unverified mailbox or knowledge of profile information is not sufficient proof to recover or merge an Account.

### Recovery codes

One possible first-release recovery mechanism is a set of high-entropy, single-use recovery codes generated while the account is securely authenticated. Store only a strong hash of each code, display each code only once, support regeneration (which invalidates prior codes), rate-limit attempts and audit use. Recovery-code use should trigger notification and revoke existing sessions/refresh grants before issuing a new authenticated session.

Recovery codes are a proposal, not an accepted product requirement. Their operational support, safe delivery/storage guidance and usability must be evaluated before adoption.

### Prohibited shortcuts

- Do not auto-link a newly authenticated provider identity because its email matches the Account.
- Do not allow support to change an Account's issuer/subject mapping based only on email correspondence.
- Do not silently merge two Accounts during recovery.
- Do not let an administrator impersonate a user as a recovery shortcut.
- Do not remove the last usable identity without a verified replacement or approved recovery path.

Account merge remains outside first-release scope.

## 6. Audit events

### Required event families

At minimum, record:
- account registration, activation, suspension, reactivation and deletion request/completion;
- successful and failed sign-in, including provider/client outcome and failure category;
- identity link, unlink, enable, disable, conflict and re-link;
- step-up challenge requested, passed, failed or expired;
- recovery method enrollment, use, regeneration and removal;
- recovery request, approval, rejection and completion;
- session creation, individual logout, global logout and revocation;
- refresh-token reuse detection and token-family revocation;
- internal role grant/revoke and last-administrator safeguard rejection;
- global provider/client security disablement and resulting revocation actions.

### Event fields

Each event should include:
- immutable event ID and UTC timestamp;
- event type and outcome;
- actor Account ID (when authenticated), target Account ID and affected identity/session/client references as applicable;
- correlation/interaction ID;
- reason or controlled reason code;
- security context (authentication time, assurance level and step-up result);
- source IP and user-agent only if the retention and privacy policy explicitly permits them.

Do not store passwords, access/refresh/ID tokens, authorization codes, client secrets, recovery codes, full provider claims or unnecessary raw request payloads in audit records. Avoid recording raw email addresses unless a documented operational need and retention policy justify it.

Audit records should be append-only to normal application workflows, access-controlled, integrity-protected and exported/backed up independently of the primary database. Administrative access to audit data should itself be audited.

### Retention

A concrete retention duration is not selected. Define separate retention classes for security events, operational diagnostics and legally required records. Apply data minimization, access controls and deletion/archival rules consistently with applicable privacy obligations. Never claim that append-only storage alone makes records tamper-proof.

## 7. Provider profile refresh

Treat upstream claims as provider-sourced profile data, not as identity keys or authorization instructions.

Recommended rules:
- The identity key remains the exact trusted issuer plus opaque subject; never derive it from email, username or display name.
- Refresh only allowlisted claims from a successfully validated provider response.
- Record when profile data was last refreshed and which provider supplied it.
- Do not overwrite user-managed fields (for example, a chosen display name) without an explicit product rule.
- Email changes must not re-key, merge or automatically link Accounts. Email verification and notification policy are separate concerns.
- Ignore upstream role/group claims for Auth-Gateway Administrator assignment unless a future, explicit enterprise federation policy is designed and approved.
- Avoid retaining raw ID tokens or full claim payloads as a profile snapshot.

The profile fields, source precedence, refresh trigger and user-editable fields remain open.

## 8. Decisions requiring owner approval

| ID | Decision | Recommendation | Status |
|---|---|---|---|
| SEC-01 | Step-up required for link/unlink, recovery and role changes | Require fresh upstream authentication bound to the operation | Proposed |
| SEC-02 | Step-up freshness window | 5 minutes for high-impact actions; provider assurance must be validated | Proposed |
| SEC-03 | Session inventory | Separate OP sessions/sid, client grants, refresh-token families and immutable authentication provenance | Proposed |
| SEC-04 | Unlink/disable revocation | Revoke sessions and refresh grants tied to the affected identity | Proposed |
| SEC-05 | Account suspension | Revoke all sessions/grants and deny new tokens | Proposed |
| SEC-06 | Role change propagation | Re-evaluate central authorization promptly; prevent stale admin claims from authorizing operations | Proposed |
| SEC-07 | Access-token lifetime | 5–10 minutes initially, subject to client topology and usability | Proposed |
| SEC-08 | Tombstone | Retain a non-authenticating identity tombstone; define expiry and privacy rules | Proposed |
| SEC-09 | Re-link | Permit only to former Account after fresh proof and step-up while tombstone is retained | Proposed |
| SEC-10 | Recovery | Prefer another linked identity; evaluate single-use recovery codes; controlled support as last resort | Proposed |
| SEC-11 | Audit | Append-only, structured, minimized security event stream | Proposed |
| SEC-12 | Audit retention | Define separate retention classes and durations | Open |
| SEC-13 | Provider profile refresh | Allowlisted claims; no identity re-keying or automatic role grants | Proposed |
| SEC-14 | MFA assurance | Define provider trust rules for `auth_time`, `amr` and `acr` | Open |

## 9. Implementation gates

Before implementation, approve the decisions above and specify:
- exact session/refresh-grant model and logout/revocation protocol;
- consumer behavior for back-channel logout and short-lived tokens;
- recovery method and support authorization workflow;
- tombstone retention and account deletion policy;
- audit storage, access, export, privacy and retention;
- provider assurance and profile-claim mapping.

Until then, this proposal must not be represented as an accepted policy. No schema, migration, token configuration or production behavior is implied.
