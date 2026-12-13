# Auth-Gateway Account Registration and Administration

**Status:** Bootstrap administrator and central administration responsibility accepted; open registration via upstream providers decided by the owner on 2026-12-12 (which providers are enabled is a usage decision, not a construction decision); registration/access policy (REG-01..09) decided by the owner on 2026-12-12 (item 6); account/linking security policy (item 8, including bootstrap proof, recovery ladder and audit retention) decided by the owner on 2026-12-12; remaining operational details remain Proposed/open. No implementation exists.

## 1. Purpose and boundary

Auth-Gateway needs an internal account and administration model for operating its own identity service. This is separate from the local user, role and permission models of Rockpedia, AI-Gateway and other consumer applications.

An Auth-Gateway administrator is authorized to manage Auth-Gateway itself: global upstream provider instances, OIDC clients and their provider allowlists, account administration and security settings. Auth-Gateway administrator privileges are not automatically issued to consumer applications and do not make the person an administrator in those applications.

## 2. Authentication of Auth-Gateway users

Users of the Auth-Gateway administration/account portal authenticate through the same central identity system Auth-Gateway provides to consumer applications.

The portal uses the Auth-Gateway-hosted authentication experience and the globally configured upstream provider instances:
1. The user opens the Auth-Gateway portal.
2. Auth-Gateway offers the globally enabled upstream sign-in providers appropriate for its own first-party portal client.
3. The user completes the selected provider's normal authorization flow.
4. Auth-Gateway resolves the exact trusted external identity (issuer/provider namespace plus opaque subject) to a central Account.
5. Auth-Gateway loads the account's internal status and administrative role before authorizing portal operations.

There is no separate local password store or second authentication system introduced solely for administrators. The portal itself is an OIDC client of the Auth-Gateway issuer, using a first-party client registration and the approved browser-client security pattern.

## 3. Initial administrator bootstrap

The first Auth-Gateway administrator is initialized from the original protected appsettings/environment bootstrap configuration. The bootstrap identifies the intended administrator by **email address**; it does not require an upstream provider to be configured before the first administrative access.

The initial bootstrap is deliberately distinct from normal authentication:
- Before the first administrator exists, Auth-Gateway may expose a temporary, tightly restricted setup flow.
- The operator supplies the email configured for the bootstrap administrator. Auth-Gateway compares it with the configured value to identify the intended initial account.
- This email comparison is **not authentication** and is not proof that the operator controls that mailbox. Knowledge of an email address alone must never grant an Administrator session.
- The temporary setup flow is protected by a **one-time bootstrap secret generated at installation and supplied out-of-band** (owner decision, 2026-12-12, 8F): single-use, expiring, and permanently dead after bootstrap completes. The email remains only an account locator, never proof.
- The temporary setup flow provisions a stable central Account and grants the initial internal Administrator role. It then allows the administrator to configure at least one upstream provider and explicitly link an external identity by completing that provider's normal authorization flow.
- The bootstrap is considered complete only after the initial administrator has a usable linked external identity and the system has atomically recorded completion. Normal federated authentication is then used for subsequent access.
- No provider name, issuer or provider-specific credential is required in the bootstrap email configuration. Providers are configured through the normal Auth-Gateway administration model after the protected initial setup begins.
- Bootstrap is available only while no initial Administrator has been securely established. It is one-time, idempotent, concurrency-safe and auditable; restarts must not reopen it or re-grant privileges.
- The temporary bootstrap authority must expire or be invalidated after completion. A configuration flag alone must not silently reopen a completed bootstrap.

The email is an **account locator**, not an identity key. The linked external identity is persisted using the trusted issuer/provider namespace plus the exact opaque subject. Do not auto-link an external identity merely because its email claim matches the bootstrap email, even if the provider marks that email as verified. The operator must complete the explicit linking ceremony while in the protected bootstrap setup flow.

The exact appsettings key names must be finalized before implementation; the bootstrap protection mechanism is decided above (8F). The existing bootstrap configuration contract is preserved conceptually; this proposal does not silently replace it with a provider-specific configuration.

## 4. Internal Auth-Gateway roles

The initial central role model is deliberately small:

| Role | Capabilities |
|---|---|
| User | Manage own Auth-Gateway account, linked external identities and sign-in preferences |
| Administrator | All User capabilities plus global provider administration, OIDC client administration, user/role administration and Auth-Gateway security/operations settings |

Every newly registered account receives the ordinary User role by default. No upstream provider, consumer application or user-controlled profile claim can grant the Administrator role.

Auth-Gateway roles are internal to Auth-Gateway. They are not a shared RBAC system and are not automatically emitted as consumer application roles. A consumer continues to map the stable Auth-Gateway identity (iss, sub) to its own local user and applies its own authorization policy.

## 5. Granting and revoking administrator privileges

After bootstrap, an existing active Administrator can promote an existing Auth-Gateway Account to Administrator or demote an Administrator to User through the Auth-Gateway administration UI.

Controls:
- Only an authenticated, authorized Administrator may perform the operation.
- Require recent authentication/step-up for privilege changes, subject to the detailed security policy.
- Never allow a user to change their own role through account self-service.
- Record actor, target Account, previous role, new role, timestamp and security context in an audit event.
- Apply role changes to authorization checks promptly; do not rely solely on a long-lived role claim in an existing browser session.
- Prevent removal/demotion/deactivation of the last active Administrator. A controlled recovery procedure is required if the last administrator is inaccessible.
- Role changes do not alter external identity links or consumer-local profiles.

Step-up freshness (5 minutes), proportional session revocation and audit controls are decided in [Account Security Lifecycle Policy](account-security-lifecycle-policy.md) (owner decisions, 2026-12-12, item 8).

## 6. Registration and account status

Registration is open: by owner decision (2026-12-12), a successful upstream sign-in through an enabled provider may create a normal User Account via Auth-Gateway, which authenticates multiple providers; which providers are enabled is a usage decision, not a construction decision. Open registration must never create an Administrator. The first-party administration portal is a restrictive exception with no public signup (only designated/invited administrators, REG-04), access policy is per client with no automatic access to closed clients (REG-01/06), invitations are client-bound/single-use/expiring/hashed and issuable by an Administrator or the client's responsible Client Manager (REG-05/07), anti-abuse is layered without closing registration (per-IP/per-account rate limits, provider/email verification where applicable, new-account quarantine until verifications pass), an Administrator emergency switch can stop new registrations in an incident without disabling existing Accounts (REG-09), and an email-domain match never proves identity or authorization (REG-08) — all decided 2026-12-12; see the registration policy document.

Auth-Gateway must also define account activation/deactivation, suspension, recovery and audit behavior. A disabled or suspended central Account must not be able to access the Auth-Gateway portal or obtain new tokens, subject to the final session-revocation policy.

### 6.1 Ordinary user registration and first sign-in

The ordinary user onboarding flow uses upstream federation; Auth-Gateway does not collect or store a local password.

1. The visitor selects an enabled provider offered by the Auth-Gateway first-party client (for example, Google, GitHub or a later administrator-configured provider).
2. The browser follows the normal provider authorization flow. The user enters credentials only on the provider's own trusted page.
3. Auth-Gateway validates the provider response and resolves the exact external identity using its trusted issuer/provider namespace and opaque subject.
4. If that external identity is already linked, Auth-Gateway loads its existing Account and checks account status and sign-in preferences.
5. If it is unknown, under the open-registration policy Auth-Gateway atomically creates an ordinary Account and its first ExternalIdentity association. The new account receives the internal User role; the first linked identity is enabled for sign-in.
6. The user enters the authenticated account area and can connect additional provider identities through explicit authorization, then enable or disable already-linked identities according to the user-provider preference policy.

Email and display name are profile attributes. Email may be used for display, notifications or a separately defined verification policy, but it is not the identity key and matching email addresses must never automatically link or merge accounts. The central account identity remains stable when the user connects another provider.

The first successful provider authentication is not an API-key issuance flow. The user does not need to generate a personal API key to use a consumer application. Consumer applications use the registered OIDC client and standard Authorization Code + PKCE flow; they identify the user by the Auth-Gateway issuer and subject (`iss`, `sub`) and maintain their own local profile and authorization.

Personal API keys, if introduced later for programmatic access to a dedicated Auth-Gateway API, must be treated as a separate capability with explicit scopes, expiry, one-time secret display, hashed storage, revocation and audit. They must not replace OIDC for interactive user sign-in or be placed in browser-delivered consumer configuration.

## 7. Authorization enforcement

The UI may hide or disable administrative controls for ordinary users, but that is presentation only. Every administrative API/use case must independently enforce the internal Auth-Gateway Administrator policy on the server.

Do not trust:
- a role value supplied by the browser;
- a role claim from Google/GitHub/Microsoft;
- an email-domain match;
- a consumer application's local role;
- a stale administrator claim without current account-status/authorization checks.

Use the central Account's authoritative role and status. Sensitive actions must be audited.

## 8. Acceptance criteria

- The Auth-Gateway portal authenticates through the same upstream provider federation as consumer identities.
- The first administrator is identified by the configured bootstrap email; no upstream provider is required for initial setup.
- Email comparison alone never authenticates the operator; the one-time out-of-band bootstrap secret (8F) protects the temporary setup flow.
- The initial administrator explicitly links a federated identity before bootstrap is considered complete.
- Bootstrap is one-time, idempotent and does not reset role assignments or reopen on later restarts.
- New accounts receive User, never Administrator, by default.
- An Administrator can promote/demote other accounts through server-authorized use cases.
- The last active Administrator cannot be accidentally removed or demoted.
- Auth-Gateway internal roles are not automatically propagated as consumer business roles.
- Administrative operations and bootstrap events are auditable.
- Provider-supplied role claims and user-controlled profile data cannot grant administrative access.

## 9. Open decisions

- Remaining operational details of the decided registration/access policy (exact rate-limit values, verification/quarantine mechanics, invitation lifetimes, emergency-switch procedure).
- Exact appsettings key names, temporary setup session lifetime, completion marker and recovery procedure.
- Exact first-admin external identity linking ceremony and required provider assurance.
- Whether internal role model remains two roles or requires finer-grained administrative permissions later.
- Operational details of the decided step-up/revocation/audit policy (exact event catalog, purge/anonymization mechanics).
- Last-administrator break-glass procedure details (the break-glass requirement itself is decided, 8D).
- Account deletion policy details (audit retention durations are decided, 8E).
