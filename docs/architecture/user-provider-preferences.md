# User-Level External Provider Preferences

**Status:** Decided (owner decision 2026-12-12, item 7): the user connects, enables, disables and unlinks their own sign-in methods; effective availability is the intersection global ∩ client ∩ user. Detailed UX, persistence and step-up/recovery policies remain proposed/open below (step-up and retention belong to item 8). No UI, API, persistence or provider integration is implemented.

## 1. Goal

Auth-Gateway administrators configure the global upstream provider integrations. Each authenticated user independently chooses which configured providers are enabled as sign-in methods for their own Auth-Gateway Account.

This is a user-level preference and identity lifecycle feature. It does not allow users to register provider applications, supply upstream ClientIds or ClientSecrets, or change global provider configuration.

## 2. Three independent policy layers

A provider can be used for a user sign-in only when all applicable layers permit it:

1. **Global provider configuration — Auth-Gateway administrator:** registers the provider instance, including protocol, issuer/endpoint, upstream ClientId, ClientSecret and scopes; validates and enables it globally.
2. **Consumer OIDC client policy — authorized client owner:** selects which globally enabled provider instances the consuming application is allowed to offer. Auth-Gateway stores and enforces this server-side allowlist.
3. **User preference and identity — authenticated user:** links their own external identity and enables or disables that sign-in method for their Auth-Gateway Account.

The effective availability for a particular user and login request is the intersection of global provider availability, the requesting OIDC client's allowlist, and that user's enabled/linked identity state. No lower layer can override a higher-level restriction.

## 3. User experience

The authenticated account area should provide a page such as **My authentication methods**.

For each provider instance visible to the user, show:
- Display name and safe provider branding metadata.
- Whether the provider is globally available.
- Whether it is allowed for the relevant consumer application (where the UI is client-specific).
- Whether this user has linked an external identity.
- Whether that identity is enabled or disabled for sign-in.
- Actions to connect, enable, disable or explicitly unlink, as applicable.

A user who has not linked an identity cannot simply switch it on. Selecting **Connect / Enable** starts the normal provider authorization flow. Auth-Gateway verifies control of the external identity and explicitly links it to the already authenticated Account. The identity must never be attached based on matching email alone.

## 4. Enable, disable and unlink are different operations

- **Connect/link:** prove control of an external identity and attach it to the authenticated Account.
- **Enable:** permit an already-linked external identity to be used for future sign-ins, subject to global and client policy.
- **Disable:** prevent that linked identity from being used for future sign-ins. Keep the identity association and audit history.
- **Unlink:** remove the association between the ExternalIdentity and Account. This is a separate security-sensitive operation and follows the accepted account-linking invariants and the still-open recovery/retention/session policies.

Disabling a method must not delete the ExternalIdentity, revoke unrelated consumer profiles, or delete the Auth-Gateway Account. A globally disabled provider or provider disallowed for a client remains unavailable regardless of the user's preference.

## 5. Security invariants

- Only the authenticated account owner can change that account's provider preferences.
- Sensitive changes require recent authentication/step-up according to the policy that will be finalized before implementation.
- Linking proves control of the new provider identity through a provider-bound authorization transaction.
- Email equality never links identities or merges accounts.
- A provider identity remains globally unique by trusted issuer namespace plus exact opaque subject.
- The user cannot enable an identity linked to another Account.
- Disabling/unlinking the last usable sign-in method is blocked unless an independently approved recovery method remains.
- All connect, enable, disable, unlink, conflict and recovery operations are auditable.
- Provider disablement by an Auth-Gateway administrator overrides all user preferences.
- A consumer OIDC client's allowlist overrides user preference for that client; it does not unlink or globally disable the user's identity.
- Provider secrets are never exposed to users or browser clients.

## 6. Conceptual data-model implications

This is a domain sketch, not an approved relational schema:

~~~text
Account 1 ───── 0..N ExternalIdentity
ExternalIdentity
  AccountId
  ProviderNamespace
  ExactSubject
  SignInEnabled
  LinkedAt
  DisabledAt?
  LastAuthenticatedAt?
~~~

SignInEnabled is a candidate per-identity account preference. It must not be conflated with the provider instance's global Enabled flag or the OIDC client's provider allowlist. The final model may represent the preference as a separate entity if the lifecycle or audit requirements justify it.

The exact semantics of enabling one identity across all consumer clients versus a client-specific preference remain to be finalized. The initial recommendation is account-wide enablement, with client policy applied independently at each login transaction.

## 7. Relationship to upstream OAuth credentials

For standard OIDC/OAuth federation, the upstream ClientId and ClientSecret belong to the provider integration registered by the Auth-Gateway administrator. Users normally do not create their own OAuth applications or submit their own ClientIds/ClientSecrets.

The user authorizes their personal provider account through the standard authorization flow. Auth-Gateway stores the resulting external identity association, not the user's provider password.

Per-user OAuth client registrations or user-supplied API keys are separate advanced capabilities and are outside this feature's scope.

## 8. Acceptance criteria for implementation

- An authorized Auth-Gateway administrator can configure and globally enable supported provider instances.
- An authorized consumer-client owner can select the provider instances allowed for that OIDC client.
- An authenticated user can view the provider methods available to their account and connect a new external identity.
- The user can enable or disable an already-linked identity without unlinking it.
- The user can explicitly unlink an identity through the separately secured lifecycle.
- Login rejects disabled identities and rechecks global and client policy at transaction time.
- Users cannot change another Account's preferences or expose upstream ClientSecrets.
- Last-usable-method safeguards, audit, concurrency and recovery tests pass.

## 9. Open decisions

- Whether user enablement is account-wide (recommended) or independently configurable per consumer OIDC client.
- Whether a globally configured provider can be hidden from user account settings until at least one consumer client allows it.
- Exact step-up freshness, session/refresh-grant revocation, audit retention and recovery rules.
- Whether user-facing UI shows provider identities for disabled/decommissioned provider instances.
- Whether the preference is stored on ExternalIdentity or in a separate account-provider preference entity.
