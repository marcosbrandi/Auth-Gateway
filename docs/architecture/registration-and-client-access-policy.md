# Registration and Consumer Client Access Policy

**Status:** Open registration and the remaining registration/access policy decided by the owner on 2026-12-12 (items below, REG-01..09); remaining operational details remain Proposed and require owner approval before implementation.
**Date:** 2026-12-04

This document separates creation of a central Auth-Gateway Account from permission to use an individual consuming application. It defines a recommended first-release policy model; it does not authorize implementation.

**Owner decision (2026-12-12):** registration is open via Auth-Gateway, which authenticates multiple upstream providers; which providers are enabled is a usage decision, not a construction decision. For consumer clients the default is therefore Option A (public self-registration through an enabled provider), without invitation or approval. The rest of this policy was decided later the same day (item 6, below); remaining operational details stay Proposed.

**Owner decisions (2026-12-12, item 6 of the Proposed-contracts review queue, decided one by one):** the first-party administration portal is restrictive, with no public signup — only designated/invited administrators (REG-04); access policy is per client (open, invitation-only or assigned-only) and an existing Account gains no automatic access to a closed client (REG-01/06); invitations are client-bound, single-use, expiring, stored hashed, and may be issued by an Auth-Gateway Administrator or by the client's responsible Client Manager (REG-05/07); anti-abuse is layered without closing open registration — per-IP/per-account rate limits, provider/email verification where applicable, and new accounts in quarantine (no closed-client access or sensitive actions until verifications pass); the global emergency switch is approved (an Administrator can stop new registrations during an incident without disabling existing Accounts, REG-09), and an email-domain match never proves identity or authorization (REG-08). This authorizes no implementation; remaining operational details stay Proposed below.

## 1. The distinction that must remain explicit

There are two different questions:

1. **May this person create or use a central Auth-Gateway Account?**
2. **May this existing Account authenticate to this particular OIDC client/application?**

A successful upstream sign-in proves control of an external identity. It does not, by itself, grant access to every application registered with Auth-Gateway.

Likewise, an Account existing in Auth-Gateway must not automatically imply that it is authorized to use Rockpedia, AI-Gateway or another consumer. Each OIDC client must enforce its own access policy.

The stable central identity remains the Auth-Gateway issuer and Account subject (`iss`, `sub`). The external identity remains the trusted upstream issuer/provider namespace plus exact opaque subject. Email is not an identity key.

## 2. Registration policy options

### Option A — Public self-registration

Any previously unknown external identity may create a normal User Account when signing in through an eligible client.

**Advantages**
- Lowest onboarding friction.
- Suitable for public consumer applications.
- No manual invitation administration.

**Risks and controls**
- Requires abuse controls: rate limits, bot/automation defenses, monitoring and provider trust policy.
- Public account creation must not imply access to every consumer client.
- Account creation must be atomic with first ExternalIdentity linking.
- New accounts receive User only; never Administrator.

### Option B — Invitation-only

A previously unknown external identity may create an Account only by redeeming a valid invitation.

**Advantages**
- Controlled onboarding and predictable user population.
- Useful for private applications, pilots and administrative portals.

**Risks and controls**
- Invitation issuance, delivery, expiry, revocation and support become operational responsibilities.
- Invitations are bearer capabilities and must be high entropy, single-use, short-lived, stored hashed and bound to their intended purpose/client.
- An invitation email is not proof of identity. The user must still complete upstream authentication and explicitly link the resulting issuer/subject.
- Do not auto-link an identity to an existing Account based on matching email.

### Option C — Controlled registration

A client can allow registration only after an explicit administrative approval or a policy decision, such as a verified invitation or an approved identity assignment.

**Advantages**
- Flexible for mixed public/private deployments.
- Allows different consumer applications to have different onboarding policies.

**Risks and controls**
- More policy states and administrative UX.
- Must be explicit and deterministic; avoid hidden rules based only on email domain or untrusted profile claims.

## 3. Recommendation: policy per OIDC client, with a separate global safety switch

Prefer a registration policy configured for each OIDC client rather than one global public/private switch.

Initial policy values to evaluate:

| Policy | Unknown external identity | Existing central Account |
|---|---|---|
| Disabled | Cannot create an Account through this client | May authenticate only if client access policy permits |
| Open | May create a normal User Account | May authenticate only if client access policy permits |
| InvitationRequired | Must redeem a valid invitation scoped to this client | May authenticate only if client access policy permits |
| AdminApprovalRequired | Must satisfy an explicit approval/assignment rule | May authenticate only if client access policy permits |

A separate global emergency switch should be able to stop new Account registrations without disabling sign-in for existing Accounts. Existing-account access is still evaluated independently for every client.

The Auth-Gateway first-party administration portal should have its own OIDC client and a deliberately restrictive registration policy. It must not inherit public registration merely because a consumer application allows it.

This model allows Rockpedia to be public while another consumer remains invitation-only, without creating separate identity stores.

## 4. Account creation and client authorization flow

For an authorization request from a registered OIDC client:

1. Validate the OIDC client, redirect URI, requested response type, scopes, PKCE and transaction parameters.
2. Apply the client's enabled provider allowlist and global provider availability.
3. Authenticate the user through the selected upstream provider.
4. Resolve the exact trusted external identity.
5. If the identity maps to an existing Account, verify account status and then evaluate this client's access policy.
6. If the identity is unknown, evaluate the client's registration policy:
   - Disabled: reject registration with a safe, non-enumerating result.
   - Open: atomically create a normal User Account and first ExternalIdentity.
   - InvitationRequired: validate and redeem a client-bound invitation, then atomically create the Account and link the identity.
   - AdminApprovalRequired: require the defined approval/assignment before account creation or client access.
7. Evaluate client access/assignment independently of whether the Account is new or existing.
8. Complete the OIDC authorization flow only if all authentication and client access checks pass.

Do not create an Account first and assume that successful authentication authorizes the client. The account-creation transaction and invitation redemption must be concurrency-safe and idempotent.

## 5. Invitations

If InvitationRequired is adopted, use a purpose-built invitation record rather than an unstructured email allowlist.

Recommended properties:
- Cryptographically random, high-entropy token; store only a strong hash.
- Bound to one OIDC client and one invitation purpose.
- Single use, with explicit expiry, revocation and redemption timestamp.
- Optional intended email as a delivery/eligibility hint only; it is not the Account identity key.
- Issued by an authorized client administrator or Auth-Gateway Administrator according to the ownership model.
- Audit issuance, delivery attempt, revocation, failed redemption and successful redemption.
- Redeem only after successful upstream authentication and required email verification (if the invitation policy uses an email constraint).
- Never attach the external identity to an existing Account solely because its email matches the invitation.

Decided 2026-12-12 (REG-07): invitations may be issued by an Auth-Gateway Administrator or by the client's responsible Client Manager.

## 6. Existing Accounts and access to another consumer

An Account created through one client may later attempt to use another client. The second client must evaluate its own policy:
- Is the client enabled and correctly registered?
- Is the Account allowed/assigned to this client?
- Is the requested provider permitted by the client's provider allowlist?
- Are any required consent, terms or client-specific onboarding steps complete?

The default recommendation is that an Account is not automatically entitled to every client. Public registration on one application does not grant access to a private application. This evaluation is repeated on every OIDC authorization request, even when Auth-Gateway reuses an existing browser/OP session. Existing SSO state is authentication context, not client authorization.

Client access must not be implemented by copying consumer business roles into Auth-Gateway. Consumer roles, permissions and business authorization remain owned by the consuming application.

## 7. Email and domain restrictions

Email may be used as a contact attribute, invitation delivery address or an input to a separately approved verification policy. It must never replace the external identity key.

Do not use an email-domain match as the sole proof of:
- identity linking;
- account recovery;
- administrator status;
- invitation redemption where the invitation token itself is absent;
- authorization to a private consumer application.

If enterprise domain restrictions are later required, define the verified-email source, issuer trust, domain ownership/tenant policy, lifecycle when a user changes employer, and how the rule interacts with existing Accounts. Microsoft tenant/organization identifiers are preferable to a bare email suffix for tenant-specific policies, but their semantics must be explicitly configured and validated.

## 8. Abuse prevention and operational controls

For public or invitation-based registration, define:
- per-IP, per-provider, per-client and per-identity rate limits;
- anti-automation measures that do not become an inaccessible user challenge;
- generic errors that do not reveal whether an email or external identity already has an Account;
- alerting for registration spikes, invitation abuse and repeated identity conflicts;
- safe retry/idempotency behavior for interrupted provider callbacks;
- administrative audit for policy changes and emergency registration shutdown;
- new-account quarantine (decided 2026-12-12): until applicable provider/email verifications pass, a new Account has no access to closed (invitation/assigned) clients and cannot perform sensitive actions; open registration itself stays open.

Avoid storing unnecessary provider claim payloads or raw tokens as registration evidence.

## 9. Decisions requiring owner approval

| ID | Decision | Recommendation | Status |
|---|---|---|---|
| REG-01 | Registration policy granularity | Per OIDC client (open, invitation-only or assigned-only), plus global emergency disable; consumer default is open registration | Decided 2026-12-12 |
| REG-02 | Default policy for new consumer clients | Open registration via enabled upstream providers (owner decision 2026-12-12) | Decided |
| REG-03 | Public Rockpedia registration | Open via Auth-Gateway upstream providers, separate from the restrictive administration portal | Decided 2026-12-12 |
| REG-04 | Auth-Gateway first-party portal registration | Restrictive; no public signup, only designated/invited administrators | Decided 2026-12-12 |
| REG-05 | Invitation model | Client-bound, single-use, expiring, hashed token | Decided 2026-12-12 |
| REG-06 | Existing Account access to a new client | Independent per-client access policy; no automatic access to a closed client | Decided 2026-12-12 |
| REG-07 | Client-owner invitation authority | Administrator and the client's responsible Client Manager may invite | Decided 2026-12-12 |
| REG-08 | Email/domain restrictions | Never use domain match alone as identity proof or authorization | Decided 2026-12-12 |
| REG-09 | Global emergency registration switch | Administrator can stop new registrations in an incident without disabling existing Accounts | Decided 2026-12-12 |

## 10. Implementation gates

Open registration and REG-01..09 were decided on 2026-12-12 (item 6). Before implementation, remaining operational details (exact rate-limit values, verification/quarantine mechanics, invitation lifetimes, emergency-switch procedure/audit) stay Proposed and require owner approval; this document authorizes no implementation.

Do not conflate this policy with:
- Auth-Gateway's one-time first-Administrator bootstrap;
- consumer application's local first-Administrator bootstrap;
- upstream provider configuration or user-level provider linking;
- consumer business roles and permissions.

All of those have separate ownership and security boundaries.

See [OIDC Authentication, Authorization and Session Lifecycle](oidc-authentication-authorization-lifecycle.md) for the end-to-end request, SSO reuse and token lifecycle.
