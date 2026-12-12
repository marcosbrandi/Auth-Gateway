# Credentials Account Registration and Administration

**Status:** Bootstrap administrator and central administration responsibility accepted; detailed registration and recovery policies remain open. No implementation exists.

## 1. Purpose and boundary

Credentials needs an internal account and administration model for operating its own identity service. This is separate from the local user, role and permission models of Rockpedia, AI-Gateway and other consumer applications.

A Credentials administrator is authorized to manage Credentials itself: global upstream provider instances, OIDC clients and their provider allowlists, account administration and security settings. Credentials administrator privileges are not automatically issued to consumer applications and do not make the person an administrator in those applications.

## 2. Authentication of Credentials users

Users of the Credentials administration/account portal authenticate through the same central identity system Credentials provides to consumer applications.

The portal uses the Credentials-hosted authentication experience and the globally configured upstream provider instances:
1. The user opens the Credentials portal.
2. Credentials offers the globally enabled upstream sign-in providers appropriate for its own first-party portal client.
3. The user completes the selected provider's normal authorization flow.
4. Credentials resolves the exact trusted external identity (issuer/provider namespace plus opaque subject) to a central Account.
5. Credentials loads the account's internal status and administrative role before authorizing portal operations.

There is no separate local password store or second authentication system introduced solely for administrators. The portal itself is an OIDC client of the Credentials issuer, using a first-party client registration and the approved browser-client security pattern.

## 3. Initial administrator bootstrap

The initial Credentials administrator is provisioned from protected application configuration (the existing appsettings/environment bootstrap mechanism specified for the original Credentials design).

Bootstrap is an initialization mechanism, not a recurring privilege grant:
- On startup or during an explicit idempotent initialization operation, Credentials checks whether the configured bootstrap administrator has already been provisioned.
- If not, it creates or promotes the corresponding central Account to the internal Administrator role once the configured identity has been securely resolved.
- Subsequent restarts do not reset roles, overwrite account state or re-grant privileges based on mutable profile attributes.
- Bootstrap configuration must be protected as operationally sensitive configuration and removed/disabled after the initial administrator is securely established, where the chosen bootstrap mechanism permits.
- The bootstrap operation must be idempotent, concurrency-safe and auditable.

The exact setting names and the identity-matching mechanism must preserve the original Credentials bootstrap contract; this document does not invent new configuration keys or silently replace that design.

The bootstrap account must resolve to a trusted external identity. Prefer an exact configured issuer/provider namespace plus opaque subject. If the original bootstrap configuration identifies the administrator by email, email alone must not be treated as proof of identity: require the provider's applicable verified-email assurance and a controlled first-link/bootstrap ceremony, then persist the stable external identity key. Never silently auto-link a new external identity to an existing account merely because the email strings match.

## 4. Internal Credentials roles

The initial central role model is deliberately small:

| Role | Capabilities |
|---|---|
| User | Manage own Credentials account, linked external identities and sign-in preferences |
| Administrator | All User capabilities plus global provider administration, OIDC client administration, user/role administration and Credentials security/operations settings |

Every newly registered account receives the ordinary User role by default. No upstream provider, consumer application or user-controlled profile claim can grant the Administrator role.

Credentials roles are internal to Credentials. They are not a shared RBAC system and are not automatically emitted as consumer application roles. A consumer continues to map the stable Credentials identity (iss, sub) to its own local user and applies its own authorization policy.

## 5. Granting and revoking administrator privileges

After bootstrap, an existing active Administrator can promote an existing Credentials Account to Administrator or demote an Administrator to User through the Credentials administration UI.

Controls:
- Only an authenticated, authorized Administrator may perform the operation.
- Require recent authentication/step-up for privilege changes, subject to the detailed security policy.
- Never allow a user to change their own role through account self-service.
- Record actor, target Account, previous role, new role, timestamp and security context in an audit event.
- Apply role changes to authorization checks promptly; do not rely solely on a long-lived role claim in an existing browser session.
- Prevent removal/demotion/deactivation of the last active Administrator. A controlled recovery procedure is required if the last administrator is inaccessible.
- Role changes do not alter external identity links or consumer-local profiles.

## 6. Registration and account status

The first-release registration policy must be explicit. The recommended direction is that a successful, permitted upstream sign-in may create a normal User Account when registration is enabled; it must never create an Administrator. Whether public/self-service registration is open, invitation-only or restricted to approved domains remains a separate decision.

Credentials must also define account activation/deactivation, suspension, recovery and audit behavior. A disabled or suspended central Account must not be able to access the Credentials portal or obtain new tokens, subject to the final session-revocation policy.

## 7. Authorization enforcement

The UI may hide or disable administrative controls for ordinary users, but that is presentation only. Every administrative API/use case must independently enforce the internal Credentials Administrator policy on the server.

Do not trust:
- a role value supplied by the browser;
- a role claim from Google/GitHub/Microsoft;
- an email-domain match;
- a consumer application's local role;
- a stale administrator claim without current account-status/authorization checks.

Use the central Account's authoritative role and status. Sensitive actions must be audited.

## 8. Acceptance criteria

- The Credentials portal authenticates through the same upstream provider federation as consumer identities.
- The first administrator is provisioned using the original protected appsettings/environment bootstrap mechanism.
- Bootstrap is idempotent and does not reset role assignments on later restarts.
- New accounts receive User, never Administrator, by default.
- An Administrator can promote/demote other accounts through server-authorized use cases.
- The last active Administrator cannot be accidentally removed or demoted.
- Credentials internal roles are not automatically propagated as consumer business roles.
- Administrative operations and bootstrap events are auditable.
- Provider-supplied role claims and user-controlled profile data cannot grant administrative access.

## 9. Open decisions

- Exact registration policy: public, invitation-only or controlled registration.
- Exact bootstrap identity locator and first-link ceremony, preserving the original Credentials definition.
- Whether internal role model remains two roles or requires finer-grained administrative permissions later.
- Exact step-up freshness, session revocation and role-change propagation semantics.
- Last-administrator recovery and break-glass procedure.
- Account suspension, deletion, retention and audit retention policies.
