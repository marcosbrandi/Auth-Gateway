# Account Security Lifecycle Policy

**Status:** Owner-decided policy (2026-12-12, item 8 of the Proposed-contracts review queue, decided one by one); this is the single account/linking security policy — the account-linking documents are historical/invariant references pointing here. Supporting slices such as bootstrap, core account/identity persistence and security-audit event recording are present in master, but the complete linking/unlinking/recovery/retention lifecycle is not implemented. Proposed/Open implementation details remain unapproved; this policy does not itself authorize further schema changes, production migration or rollout.
**Scope:** Central Auth-Gateway Accounts, ExternalIdentity links, browser/native sessions, refresh grants and security audit.
**Date:** 2026-12-04

This document is the single account/linking security policy. Owner decisions of 2026-12-12 (item 8): step-up with reauthentication at most 5 minutes old for critical actions (8A); revocation proportional to the event (8B); 1-year non-authenticating tombstone with controlled re-linking (8C); recovery ladder with single-use codes, controlled support as last resort and last-administrator break-glass (8D); append-only minimized audit, security/administration events retained 365 days and access logs 1 year, then purge/anonymization (8E as amended by the owner on 2027-01-01, DEC-149); first-administrator bootstrap by a one-time out-of-band secret (8F, registered in [credentials/account administration](credentials-account-administration.md)); allowlisted profile claims and configured-provider-only assurance claims (8G). It does not authorize schema, migrations or implementation.

## 1. Security objectives

- A stolen or abandoned upstream identity must not silently preserve access to an Auth-Gateway Account.
- Linking, unlinking, recovery and privilege changes must require proof appropriate to their impact.
- Revocation must have a defined effect on existing sessions and refresh grants, not only future sign-ins.
- Recovery must not weaken identity proof by treating email equality or mailbox access alone as account ownership.
- Audit evidence must support incident investigation without storing credentials, tokens or unnecessary personal data.

## 2. Step-up authentication and freshness

### Decided (2026-12-12, 8A)

Require a fresh authentication ceremony for:
- linking or unlinking an external identity;
- enabling or disabling a sign-in identity when it could materially change account access;
- account recovery and changing recovery methods;
- changing an Auth-Gateway internal role;
- changing high-impact OIDC client or global provider security settings.

The ceremony should use a currently linked, enabled identity and should be bound to the current Auth-Gateway session and intended operation. Prefer an upstream authentication request that obtains a recent authentication event (for OIDC, validate `auth_time` when the provider supports it and use `max_age` where appropriate). Do not infer freshness from a long-lived Auth-Gateway cookie alone.

### Decided freshness window (2026-12-12, 8A)

A maximum age of **5 minutes** for critical actions (link/unlink identity, recovery, role change, critical client/provider configuration). The system should record the authentication time and assurance/context used, and reject stale or missing evidence for operations that require step-up.

Provider capabilities differ; if a provider cannot demonstrate sufficiently recent authentication, the user should authenticate through another linked method or the operation should be denied. A provider's `amr`/MFA claims must be validated and interpreted only according to a documented provider trust policy.

## 3. Sessions, refresh grants and revocation

### Session model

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

Do not infer authentication provenance from the Account's current linked identities. Linking another identity later does not retroactively change how the current OP session was authenticated. Step-up preserves the same central session (`sid`) with an immutable audit event (decided 2026-12-12, item 4); it never silently rewrites the provenance of an existing session.

Refresh-token rotation should detect reuse. Reuse of an invalidated token should revoke the associated token family and trigger a security event.

### Revocation triggers — proportional to the event (decided 2026-12-12, 8B)

| Event | Decided effect |
|---|---|
| User signs out of one session | Revoke that session and its refresh-token family |
| User chooses sign out everywhere | Revoke all active sessions and refresh grants for the Account |
| ExternalIdentity is unlinked | Revoke only sessions and refresh grants authenticated through that identity |
| ExternalIdentity is disabled | Revoke sessions/grants authenticated through that identity and block future use |
| Global provider is compromised/disabled | Block new authentication through it; revoke sessions/grants whose authentication depended on that provider |
| Account is suspended/disabled | Revoke all sessions and refresh grants; deny new authorization/token issuance |
| Auth-Gateway Administrator role is removed | Revoke administrative sessions/grants and re-evaluate authorization immediately so stale privileges cannot remain usable |
| Password/MFA/security event at upstream provider | Apply provider-specific policy; do not assume Auth-Gateway receives reliable revocation notification |

### Access-token limitation

Revoking a refresh grant does not invalidate an already-issued self-contained access token at every consumer instantly. Decided controls:
- JWT access tokens of 5 minutes (decided 2026-12-12, item 4), accepting residual validity until expiry;
- revoke refresh grants immediately;
- use OIDC back-channel logout or a trusted revocation/event mechanism where supported by the client;
- require consumers to enforce token expiry and validate issuer, audience, signature and time claims;
- for especially sensitive consumer operations, allow online account/session status checks rather than relying only on a previously issued role or account-status claim.

Do not promise instantaneous global revocation unless the selected token-validation architecture actually provides it.

The logical record inventory, cardinalities, uniqueness constraints and transaction boundaries are consolidated in the [Logical Persistence Model and Transaction Invariants](logical-persistence-model.md).

The consumer-facing notification format, Logout Token validation, durable delivery/retry and consumer acknowledgement requirements are specified in the [Consumer Logout and Revocation Contract](consumer-logout-and-revocation-contract.md). The OP sid lifecycle and client-grant separation are specified in the [OIDC Token, Session and Logout Contract](oidc-token-session-contract.md). The complete login, SSO reuse, client authorization, refresh and logout sequence is specified in the [OIDC Authentication, Authorization and Session Lifecycle](oidc-authentication-authorization-lifecycle.md). Central revocation must not depend on successful consumer delivery.

## 4. Unlinking, tombstones and re-linking

### Unlink behavior

Unlinking is a security-sensitive operation, not deletion of the Account:
1. Require an authenticated session and successful step-up.
2. Re-check, inside the same transaction, that another enabled sign-in identity or approved recovery method remains.
3. Mark the identity as unlinked and unusable for authentication before completing the operation.
4. Revoke sessions and refresh grants tied to that identity.
5. Record the event and notify the account through remaining trusted channels where possible.
6. Preserve the stable Account subject (`sub`) and all consumer-local profiles.

The last usable identity must not be removed. A user who cannot satisfy the safeguard must use the recovery process rather than bypassing it through support or direct data changes.

### Tombstone and re-link (decided 2026-12-12, 8C)

Retain a non-authenticating tombstone for **1 year** over immediate hard deletion. It should preserve the identity's issuer namespace, exact subject (or a protected representation sufficient for uniqueness), former Account reference, unlink time and audit correlation. It must never be treated as a usable login identity.

Decided rules:
- The same external identity may be re-linked to its former Account only after fresh proof of control and step-up to that Account, provided the Account remains active.
- It must not be linked to a different Account through ordinary self-service while the tombstone is retained; a different Account is possible only through a controlled process.
- Re-linking must create a new auditable link event; it must not erase the unlink history.
- Account deletion, legal retention and tombstone expiry require a separately defined policy. Do not silently free an identity key in a way that permits account takeover or unintended account reassignment.

After the 1-year tombstone period, purge/anonymization follows the retention policy; the exact storage representation remains an implementation detail.

## 5. Account recovery

### Recovery ladder (decided 2026-12-12, 8D)

1. **First:** authenticate with another already-linked, enabled external identity.
2. **Then:** single-use recovery codes enrolled while securely authenticated.
3. **Last resort:** a controlled support recovery process with dual control, delay/notification and complete audit.
4. **Last administrator:** a separate break-glass procedure.

A matching email address, a provider email claim, access to an unverified mailbox or knowledge of profile information is not sufficient proof to recover or merge an Account.

### Recovery codes

The decided recovery-code mechanism is a set of high-entropy, single-use recovery codes generated while the account is securely authenticated. Store only a strong hash of each code, display each code only once, support regeneration (which invalidates prior codes), rate-limit attempts and audit use. Recovery-code use should trigger notification and revoke existing sessions/refresh grants before issuing a new authenticated session.

Operational support, safe delivery/storage guidance and usability details remain Proposed.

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

### Retention (decided 2026-12-12, 8E)

Audit is append-only and minimized, never storing secrets/tokens. Security/administration events are retained for **365 days** and access logs for **1 year** (owner amendment DEC-149, 2027-01-01, superseding the original 2-year audit period); after that, purge or anonymize. Apply data minimization, access controls and deletion/archival rules consistently with applicable privacy obligations. Never claim that append-only storage alone makes records tamper-proof.

## 7. Provider profile refresh

Treat upstream claims as provider-sourced profile data, not as identity keys or authorization instructions.

Decided rules (2026-12-12, 8G):
- The identity key remains the exact trusted issuer plus opaque subject; never derive it from email, username or display name.
- Refresh only allowlisted claims from a successfully validated provider response; profile refresh never re-keys identity and never grants a role.
- `auth_time`/`amr`/`acr` assurance claims are trusted only from a provider configured for that trust.
- Multiple distinct subjects at the same provider are distinct identities; there is no provider-only uniqueness.
- Record when profile data was last refreshed and which provider supplied it.
- Do not overwrite user-managed fields (for example, a chosen display name) without an explicit product rule.
- Email changes must not re-key, merge or automatically link Accounts. Email verification and notification policy are separate concerns.
- Ignore upstream role/group claims for Auth-Gateway Administrator assignment unless a future, explicit enterprise federation policy is designed and approved.
- Avoid retaining raw ID tokens or full claim payloads as a profile snapshot.

The profile fields, source precedence, refresh trigger and user-editable fields remain open.

## 8. Decision register (owner-decided 2026-12-12, item 8)

| ID | Decision | Recommendation | Status |
|---|---|---|---|
| SEC-01 | Step-up required for link/unlink, recovery and role changes | Require fresh upstream authentication bound to the operation | Decided 2026-12-12 |
| SEC-02 | Step-up freshness window | 5 minutes for high-impact actions; provider assurance must be validated | Decided 2026-12-12 |
| SEC-03 | Session inventory | Separate OP sessions/sid, client grants, refresh-token families and immutable authentication provenance | Decided in substance (items 4/8); exact model Proposed |
| SEC-04 | Unlink/disable revocation | Revoke sessions and refresh grants tied to the affected identity | Decided 2026-12-12 |
| SEC-05 | Account suspension | Revoke all sessions/grants and deny new tokens | Decided 2026-12-12 |
| SEC-06 | Role change propagation | Re-evaluate central authorization promptly; prevent stale admin claims from authorizing operations | Decided 2026-12-12 |
| SEC-07 | Access-token lifetime | JWT, 5 minutes, residual validity until expiry | Decided 2026-12-12 (item 4) |
| SEC-08 | Tombstone | Retain a non-authenticating identity tombstone; define expiry and privacy rules | Decided 2026-12-12 |
| SEC-09 | Re-link | Permit only to former Account after fresh proof and step-up while tombstone is retained | Decided 2026-12-12 |
| SEC-10 | Recovery | Prefer another linked identity; evaluate single-use recovery codes; controlled support as last resort | Decided 2026-12-12 |
| SEC-11 | Audit | Append-only, structured, minimized security event stream | Decided 2026-12-12 |
| SEC-12 | Audit retention | Security/administration events 365 days; access logs 1 year; then purge/anonymize | Decided 2026-12-12 (8E), audit period amended 2027-01-01 (DEC-149) |
| SEC-13 | Provider profile refresh | Allowlisted claims; no identity re-keying or automatic role grants | Decided 2026-12-12 |
| SEC-14 | MFA assurance | `auth_time`/`amr`/`acr` trusted only from a provider configured for that trust | Decided 2026-12-12 (8G) |

## 9. Implementation gates

Before implementation, approve the decisions above and specify:
- exact session/refresh-grant model and logout/revocation protocol;
- consumer behavior for back-channel logout and short-lived tokens;
- recovery method and support authorization workflow;
- tombstone retention and account deletion policy;
- audit storage, access, export, privacy and retention;
- provider assurance and profile-claim mapping.

The policy decisions above are owner-decided; remaining implementation details stay Proposed/Open. No schema, migration, token configuration or production behavior is authorized.
