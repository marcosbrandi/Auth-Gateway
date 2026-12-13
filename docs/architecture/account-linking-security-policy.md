# Account Linking — Operational Security Policy (historical reference)

**Status:** Historical/invariant reference since 2026-12-12 (item 8): the single account/linking security policy is [Account Security Lifecycle Policy](account-security-lifecycle-policy.md), where the owner decided step-up (5 minutes), proportional revocation, 1-year tombstone, recovery ladder, audit retention, bootstrap proof and profile/MFA rules. This document is retained for its accepted invariants and history; where it differs from the single policy, the single policy prevails. No implementation is authorized.  
**Date:** 2026-12-04  
**Related decisions:** [ADR-002 — External Identity Linking](../decisions/ADR-002-external-identity-linking.md), [Identity Model](identity-model.md).

The one-to-many relationship between Account and ExternalIdentity and its core invariants are accepted. The operational safeguards are now decided in the single policy linked above (2026-12-12); the proposals below are retained as history and must not be read as still-open choices where that policy decides them.

## 1. Accepted invariants (not reopened here)

- One Account may link multiple external identities.
- Linking begins from an already authenticated Account and requires proof of control of the new provider identity.
- (trusted issuer/provider namespace, exact opaque subject) is unique and maps to at most one Account.
- Email equality never links or merges accounts.
- An identity linked to another Account is rejected by ordinary linking.
- Unlinking does not delete the Auth-Gateway Account or consumer-local profiles.
- The last usable sign-in method cannot be removed unless an independently approved recovery method remains.
- Account sub remains stable when identities are linked or unlinked.
- Account merging is outside the first release.

## 2. Re-authentication / step-up freshness

### Recommendation

Require recent proof of authentication to the existing Auth-Gateway Account before both link and unlink operations. The provider callback that proves control of the new identity is a separate proof and does not replace re-authentication to the existing Account.

Use a configurable freshness window, enforced server-side, with a conservative initial default selected during the threat-model review. Require full re-authentication if the existing authentication is older than the allowed window.

### Open choices

- Exact freshness window (e.g. 5, 10 or 15 minutes).
- Whether a stronger authentication method is required for high-risk accounts.
- Whether provider authentication time (auth_time) is trustworthy/available for every upstream provider.
- Whether a step-up event should elevate the current session or authorize only the single linking operation.

Do not hard-code a duration in UI or domain logic before this policy is approved.

## 3. Session and refresh-grant behavior after unlink

Distinguish:
- Upstream provider session/cookie (Google or GitHub).
- Auth-Gateway browser session.
- Auth-Gateway OIDC authorization session.
- Auth-Gateway refresh-token grant.
- Access token already issued to a consumer.

These are not interchangeable. Removing an ExternalIdentity prevents it from authenticating the Account in future; it does not automatically invalidate every existing Auth-Gateway or consumer session.

### Recommendation

- Revoke refresh-token grants and Auth-Gateway sessions whose authentication dependency is the removed ExternalIdentity, where that provenance is available.
- Preserve unrelated sessions authenticated through another still-linked identity, unless risk policy requires account-wide revocation.
- Do not claim that already-issued self-contained access tokens are immediately revoked unless consumers perform introspection or another revocation-aware validation.
- Define a maximum access-token lifetime and consumer behavior as part of the OIDC token policy.
- If the removed identity is suspected compromised, provide an explicit account-wide “revoke all sessions” security action.

### Open choices

- Whether unlink always revokes all Account sessions (simpler and safer, but disruptive) or only sessions/grants tied to that identity (more precise, but requires reliable provenance).
- Whether unlink revokes all refresh tokens or only affected grants.
- How consumers learn about account-wide revocation and how quickly they enforce it.
- Whether access tokens use short lifetimes, introspection or another revocation strategy.

## 4. Unlinked identity retention and re-linking

### Recommendation

Retain an auditable unlink event and a minimal tombstone or security record for the old (issuer, subject) association, while ensuring it can no longer authenticate the former Account. Separate security-event retention from active identity mapping.

A tombstone must not be treated as a live identity mapping. The system must define whether the same identity can later be linked again to the same Account, and under what proof, and whether it can ever be linked to a different Account.

### Open choices

- Retention duration and deletion/anonymization schedule.
- Whether an unlinked identity may be re-linked to its former Account without support intervention.
- Whether it may be linked to a different Account after unlink, or whether a cooling-off/support process is required.
- Whether provider subject identifiers are retained in full, encrypted, hashed for lookup, or otherwise minimized. Any transformation must preserve exact identity matching semantics.

Do not use a tombstone to silently reserve an identity forever without a documented recovery and privacy policy.

## 5. Last sign-in method and recovery

### Recommendation

Do not permit unlinking the final usable sign-in identity unless an independently verified recovery method has been approved and is usable. An email address alone is not a recovery method unless a separate email verification and account-recovery design is approved.

Before unlink:
1. Re-evaluate usable sign-in methods on the server inside the operation.
2. Account for concurrent link/unlink operations.
3. Reject if the operation would leave the Account without a usable method.
4. Record the decision and result in the audit log.

A user-visible warning is helpful but is not a substitute for the server-side invariant.

### Open choices

- Whether a recovery method exists in the first release.
- Whether adding a new provider is sufficient to make it a usable alternative immediately, or whether a successful fresh sign-in is required first.
- Whether customer support can recover accounts and what proof is required.
- Whether locked/disabled provider accounts count as usable sign-in methods.

## 6. Audit events

### Recommendation

Record security events for:
- link started, succeeded and failed;
- unlink started, succeeded and failed;
- identity already linked to the same Account;
- identity conflict with another Account;
- rejected attempt to remove the last usable method;
- re-authentication/step-up success or failure;
- recovery initiation and completion;
- account-wide session revocation.

Minimum event context:
- stable Account ID;
- event type and outcome;
- provider/issuer identifier (not provider access token);
- timestamp;
- correlation/request identifier;
- initiating session or client context where available;
- reason/category for rejection.

Never log authorization codes, access/refresh tokens, client secrets, raw provider responses or unnecessary personal data. Define retention, access control, export and deletion policy before production.

## 7. Provider profile refresh

### Recommendation

Separate authentication identity from profile synchronization:
- (issuer, subject) is immutable identity linkage.
- Email, display name, avatar and other claims are mutable profile attributes.
- Store claim provenance and last-observed time where needed.
- Do not overwrite user-managed central profile fields with provider values on every login.
- A changed email must not change Account identity or cause account linking.
- Missing provider claims must not erase previously verified data automatically.

### Open choices

- Which claims are imported at first sign-in.
- Which claims refresh on every sign-in versus explicit user action.
- Whether the central Account has a user-editable profile or only provider-derived display attributes.
- How email verification state and provenance are represented across upstream providers (which providers are enabled is a usage decision).

## 8. Concurrency and atomicity requirements

These are implementation invariants derived from the accepted identity model:
- Enforce a unique database constraint for exact (Issuer, Subject) identity keys.
- Link and unlink operations are transactional.
- Re-check account status and remaining usable sign-in methods inside the transaction.
- Handle concurrent linking attempts safely; a uniqueness conflict must produce a controlled domain result, not an unhandled exception.
- Emit audit events consistently with the operation outcome. If audit persistence is in the same database, define whether it is transactionally coupled; if external delivery is needed, do not introduce an outbox without a concrete delivery requirement.
- Never temporarily expose an identity as linked to two Accounts.

## 9. Decision register

| ID | Decision | Recommendation | Status |
|---|---|---|---|
| AL-02 | Multiple identities at the same provider | Permit distinct exact subjects; no provider-only uniqueness | Decided 2026-12-12 in the single policy (item 8) |
| AL-03 | Step-up freshness | Recent re-authentication for link and unlink; exact window configurable | Decided 2026-12-12 in the single policy (item 8) |
| AL-04 | Last identity removal | Block unless another usable method or approved recovery exists | Accepted invariant; operational details open |
| AL-05 | Identity already linked elsewhere | Reject ordinary linking; no move/merge | Accepted invariant |
| AL-06 | Session/token behavior after unlink | Revoke affected sessions/grants; explicit compromised-account revoke-all | Decided 2026-12-12 in the single policy (item 8) |
| AL-07 | Unlinked identity retention | Retain auditable event and define tombstone/re-link rules | Decided 2026-12-12 in the single policy (item 8) |
| AL-08 | Account merge | Exclude from first release | Accepted scope boundary |
| AL-09 | Provider profile refresh | Separate immutable identity from mutable profile claims | Decided 2026-12-12 in the single policy (item 8) |
| AL-10 | Audit event retention | Security events required; duration/access policy open | Decided 2026-12-12 in the single policy (item 8) |

## 10. Implementation gate

Before implementation, approve the step-up window, session/refresh-grant revocation semantics, identity tombstone/re-link policy, recovery method and audit retention. Then validate these rules in a threat model and an isolated OIDC proof of concept.

No schema, migration, provider integration, account UI, token policy or production behavior is changed by this proposal.
