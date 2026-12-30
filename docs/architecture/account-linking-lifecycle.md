# Account Linking and External Identity Lifecycle

**Status:** Accepted cardinality and core security invariants; operational policy decided 2026-12-12 (item 8) in the single [Account Security Lifecycle Policy](account-security-lifecycle-policy.md). Current master contains central Account/ExternalIdentity persistence and link-event records, but the issuer-owned authenticated multi-identity linking/unlinking/recovery application flow remains unimplemented. Separately, the consumer BFF implements an authenticated one-time link transaction delegated to the consumer's `IAccountLinkingService`; that flow links a consumer-local identity and does not implement central issuer Account/ExternalIdentity mutation. This document is a historical/invariant reference; the security policy prevails where they differ.  
**Date:** 2026-12-04

This document records the accepted one-to-many Account–ExternalIdentity relationship and its security invariants. The central Account/ExternalIdentity schema and link-event persistence are integrated in master; the issuer-owned application flow for linking/unlinking multiple identities remains unimplemented. The consumer BFF's `/link/start` transaction is a separate consumer-local linking contract and does not mutate central issuer identity records. Operational policy is maintained in [Account Security Lifecycle Policy](account-security-lifecycle-policy.md) and was owner-decided on 2026-12-12 (item 8). This document does not authorize additional schema changes, account migration or production rollout.

## 1. Problem

Auth-Gateway federates upstream identity providers; which providers are enabled is a usage decision, not a construction decision (owner decision, 2026-12-12). A person may authenticate with one provider at first and later attempt to sign in with another.

The system must decide whether those two external identities represent:
- one central Auth-Gateway Account with multiple sign-in methods; or
- two separate Auth-Gateway Accounts, even if the person controls both identities.

Email equality cannot answer this question. Providers may return the same email for different subjects, different verification semantics, or changing profile data.

## 2. Alternatives

### Option A — one external identity per Account

Each Account is permanently associated with exactly one upstream (issuer, subject) identity.

Advantages:
- Simplest initial lifecycle and database constraints.
- No account-linking or unlinking UI.
- Smaller initial attack surface.

Disadvantages:
- A person using two different providers can create separate Auth-Gateway accounts.
- Consumer applications may create duplicate local profiles for the same human.
- Changing or losing access to the original provider can require a difficult recovery process.
- Adding a second provider later becomes a migration or account-merge problem.

This option is appropriate only if Auth-Gateway intentionally treats each provider identity as a distinct account and accepts duplicate human accounts across providers.

### Option B — multiple external identities per Account, explicitly linked

One Account may have multiple ExternalIdentity records. A new provider identity is linked only after the user has authenticated to the existing Account and separately proves control of the new provider identity.

Advantages:
- One stable Auth-Gateway subject across sign-in methods.
- Users can add a recovery/sign-in option without changing consumer identity.
- Consumer applications keep one local profile and ownership graph.
- Provider additions do not require changing the downstream (iss, sub) contract.

Disadvantages:
- Requires careful linking/unlinking UX and security controls.
- Requires conflict handling when an identity is already linked elsewhere.
- Requires recovery policy to prevent users locking themselves out.
- Requires audit events and concurrency-safe uniqueness enforcement.

**Accepted decision.** The owner approved multiple external identities per Account, linked only through an explicit authenticated flow.

### Option C — automatic linking by matching email

Auth-Gateway silently links identities when provider emails match.

**Rejected.** Email equality is not proof of control of both identities and is not a stable identity key. This option conflicts with accepted ADR-002.

## 3. Recommended lifecycle if Option B is accepted

### New account registration

1. User chooses an enabled upstream provider.
2. Auth-Gateway validates the provider response, callback binding and required claims.
3. Auth-Gateway resolves the exact external identity using trusted issuer/provider namespace plus opaque subject.
4. If the identity already exists, load its linked Account.
5. If it does not exist, apply registration policy and create an Account plus its first ExternalIdentity atomically.
6. Issue the downstream Auth-Gateway identity using the stable Account subject.

An email match must never silently attach the new identity to an existing Account.

### Link another provider

1. User is already authenticated to an Auth-Gateway Account.
2. Require recent authentication or step-up before a sensitive linking operation.
3. User explicitly chooses the new provider.
4. Auth-Gateway starts a provider-bound challenge and protects the callback against state/nonce and provider mix-up.
5. Auth-Gateway validates the provider response and obtains the exact issuer/subject.
6. If the identity is unlinked, attach it to the current Account in one transaction.
7. If it is already attached to the same Account, report that it is already linked.
8. If it belongs to a different Account, reject the operation. Do not silently move it or merge accounts.
9. Record a security audit event.

### Unlink a provider

1. Require an authenticated Account and recent re-authentication.
2. Verify that at least one other usable sign-in method or an explicitly approved recovery method remains.
3. Remove the link without deleting the central Account or consumer-local profiles.
4. Record the unlink event and relevant actor/context.
5. Apply the approved session and refresh-token revocation policy.

Session/refresh revocation is proportional to the event (decided 2026-12-12, 8B); see the single policy.

### Provider identity already linked to another Account

Reject linking by default. Account merging is not the same operation as linking and must never happen automatically.

A future account-recovery/merge process would need:
- proof of control of both accounts or an approved recovery process;
- conflict resolution for profile and security state;
- preservation/reassignment of audit history;
- downstream identity continuity policy;
- explicit confirmation and audit trail.

Account merging is outside the first-release scope.

## 4. User enablement versus identity linking

The authenticated user may enable or disable an already-linked external identity as a sign-in method. This is not the same operation as linking or unlinking:

- Connecting a provider proves control of a new external identity and links it to the current Account.
- Enabling permits an already-linked identity to be used for future sign-ins.
- Disabling blocks future sign-ins through that identity but retains the Account–ExternalIdentity association.
- Unlinking removes the association and remains subject to the last-usable-method, step-up, audit and retention safeguards.

A provider disabled globally by an Auth-Gateway administrator cannot be re-enabled by an individual user. Likewise, a consumer OIDC client's allowlist remains authoritative for that client. The initial recommendation is that a user's enabled/disabled preference is account-wide, while global and per-client policies are checked independently at login. The account settings experience is described in [User-Level External Provider Preferences](user-provider-preferences.md).

## 5. Invariants

The following invariants are accepted:

1. (trusted issuer/provider namespace, exact subject) is globally unique within Auth-Gateway.
2. One external identity maps to at most one Account.
3. One Account may own multiple external identities.
4. Email and display name are profile attributes, never identity keys.
5. Provider subject is opaque; do not lowercase, parse or normalize it.
6. A linking operation must start from an authenticated Account and prove control of the new identity.
7. An external identity linked to another Account cannot be moved by ordinary linking.
8. Unlinking never deletes the central Account or consumer-local profiles.
9. The last usable sign-in method cannot be removed without an approved recovery alternative.
10. Link, unlink, failed conflict and recovery events are auditable.
11. Auth-Gateway Account subject remains stable when external identities are added or removed.
12. Consumer applications continue to identify the user by validated (iss, sub).

## 6. Data-model implications

The conceptual relationship is:

    Account 1 ───── 0..N ExternalIdentity

    ExternalIdentity:
      Id
      AccountId
      Issuer
      Subject
      Provider profile attributes
      LinkedAt
      LastAuthenticatedAt
      Status / unlinked metadata (policy pending)

    Unique key:
      (Issuer, Subject)

A unique (Issuer, Subject) constraint is required. Do not add a uniqueness constraint on email as a substitute.

Unlinked identities are retained as a non-authenticating tombstone for 1 year (decided 2026-12-12, 8C); it must not allow the identity to authenticate to the former Account, and re-linking follows the single policy.

## 7. Decisions required

| ID | Decision | Recommendation | Status |
|---|---|---|---|
| AL-01 | One or multiple external identities per Account? | Multiple, explicitly linked | Accepted |
| AL-02 | Is linking allowed only across providers or also multiple accounts at one provider? | Allow multiple exact subjects if needed; no provider-only uniqueness rule | Decided 2026-12-12 in the single policy (item 8) |
| AL-03 | Re-authentication freshness for link/unlink | Require recent authentication; define exact window during security design | Decided 2026-12-12 in the single policy (item 8) |
| AL-04 | Last identity removal | Block unless another usable method or approved recovery exists | Accepted invariant |
| AL-05 | Identity already linked to another Account | Reject; no automatic move or merge | Accepted invariant |
| AL-06 | Session/token behavior after unlink | Revoke affected sessions/refresh grants according to explicit policy | Decided 2026-12-12 in the single policy (item 8) |
| AL-07 | Unlinked identity retention | Preserve audit history; decide tombstone/retention policy | Decided 2026-12-12 in the single policy (item 8) |
| AL-08 | Account merge | Exclude from first release; separate recovery process if ever needed | Accepted scope boundary |
| AL-09 | Provider profile refresh | Define which claims are refreshed and which are user-managed | Decided 2026-12-12 in the single policy (item 8) |

## 8. Accepted decision and remaining approval gates

Option B is accepted. One Account may link multiple external identities. The link operation must start from an authenticated Account, prove control of the new provider identity, and reject an identity already linked to another Account. Email matching never links or merges accounts. Account merging remains outside first-release scope.

The cardinality and core invariants are approved. The operational controls in [Account Security Lifecycle Policy](account-security-lifecycle-policy.md) were owner-decided on 2026-12-12 (item 8); implementation of sensitive identity lifecycle operations remains unauthorized until separately approved. The accepted consumer identity remains stable (iss, sub).

## 9. Validation disclaimer

This is a domain/security design proposal only. No account data, database schema, migration, provider integration, UI or authentication behavior has been changed or validated.
