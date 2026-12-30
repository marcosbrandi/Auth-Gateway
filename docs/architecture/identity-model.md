# Identity Model

**Status:** Conceptual model; core Account/ExternalIdentity entities, persistence schema and EF Core mappings are integrated in master. The full identity lifecycle—especially explicit multi-identity linking, unlinking and recovery—is not implemented. See the roadmap and current-state audit for implementation boundaries.

## 1. Core concepts

### Account

Represents one central Auth-Gateway account.

Candidate attributes:
- Stable internal account ID.
- Status (active, disabled, locked or other states after policy is defined).
- Created/updated timestamps.
- Optional central profile attributes, such as display name.
- Security lifecycle metadata.

The account ID is not an external provider subject and must not be derived from email.

### ExternalIdentity

Represents one authenticated identity at an upstream provider.

Candidate attributes:
- Internal ID.
- Required Account ID.
- Trusted issuer/provider identifier.
- Exact opaque external subject.
- Provider-specific profile claims needed for display or account management.
- Email and email-verification state as attributes.
- Linked/created timestamps and last-authenticated timestamp.
- Optional unlink/retention metadata, subject to policy.

Uniqueness invariant: one external identity key (trusted issuer, exact subject) can be linked to at most one Auth-Gateway Account.

**Accepted cardinality:** one Account may have zero or more linked ExternalIdentity records. A usable account must have at least one usable sign-in method or an independently approved recovery method. Account creation and initial identity attachment are atomic.

### OidcClient

Represents an application authorized to use Auth-Gateway as its identity provider.

Candidate attributes:
- Client ID.
- Display name.
- Client type and authentication method.
- Exact redirect URI allowlist.
- Allowed post-logout redirect URIs.
- Allowed grant/response types.
- Allowed scopes and claims.
- Active/disabled state.

Client registration must be controlled. Public clients cannot safely store a client secret; use PKCE and the correct client authentication model.

### Session / AuthorizationGrant

Represents an authenticated browser or authorization transaction. Exact persistence and lifecycle depend on the selected OIDC server library and session policy.

Do not assume that an external provider login cookie, an OIDC client session, an access token and a refresh token are interchangeable concepts.

## 2. Stable identity key

For Auth-Gateway itself, an external identity is resolved by the trusted external issuer/provider namespace and the exact subject returned by that provider.

For a consuming application, the stable central identity is:
- iss identifies the Auth-Gateway issuer.
- sub identifies the central Auth-Gateway account.
- Both values are required and validated.
- The pair is stable across changes to email, display name or upstream provider profile, including linking or unlinking an upstream identity.
- A consumer must not use email as the primary key or silently merge accounts when email addresses match.

The external provider subject and Auth-Gateway subject are different namespaces. A consumer must never store a Google/GitHub subject as though it were the Auth-Gateway sub.

## 3. User-level provider preferences

**Accepted responsibility split:** Auth-Gateway administrators own global provider configuration and OIDC client is registered with Auth-Gateway; authenticated users own the enable/disable preference for their linked external identities; consumer-client owners control the separate per-client allowlist. Detailed account-wide versus per-client preference semantics remain open.

Provider availability has three independent policy layers:
1. Auth-Gateway administrator configures and globally enables the provider instance, including the upstream ClientId and ClientSecret.
2. An authorized consumer OIDC client owner selects which globally enabled instances that application may offer.
3. The authenticated Account owner links their own ExternalIdentity and enables or disables it for future sign-ins.

The user's preference cannot override global provider disablement or the requesting OIDC client's allowlist. A user cannot enable an identity that has not been linked; connecting requires an authenticated linking flow and proof of control of the external identity. Email matching is never sufficient.

**Enable, disable and unlink are distinct:** disabling blocks future sign-in through that linked identity but retains the association; unlinking removes the association and follows the separate account-linking safeguards. Disabling a provider globally overrides all user preferences.

The preferred initial behavior is account-wide user enablement, with global and per-client policy evaluated independently on every login transaction. Whether enablement should instead vary by consumer client remains open. See [User-Level External Provider Preferences](user-provider-preferences.md).

## 4. Account and external identity lifecycle

The Account–ExternalIdentity relationship is **one-to-many**. Multiple providers (or distinct identities at a provider) may be linked to one Account, but only through an explicit authenticated flow.

Accepted invariants:
- Never auto-link solely because two providers return the same email.
- Linking must be initiated from an already authenticated Account and prove control of the identity being linked.
- One exact (issuer, subject) pair can belong to at most one Account.
- An identity linked to another Account cannot be moved by ordinary linking.
- Require recent/re-authenticated proof for sensitive linking or unlinking; exact freshness policy remains open.
- Do not allow removal of the last usable sign-in method unless an approved recovery method exists.
- Record security events for linking, unlinking, conflicts and recovery.
- Provider disconnection must not delete the central Account or consumer-local profiles.
- Account merging is not part of the first-release linking workflow.

Open implementation policies include exact step-up freshness, session/refresh-grant revocation after unlink, unlinked-identity retention, recovery process, audit retention and provider profile refresh. See [Account Linking and External Identity Lifecycle](account-linking-lifecycle.md).

## 5. Email and profile attributes

Email and display name are profile/contact attributes, not identity keys.

- Email may change at the provider.
- A provider may not return email on every sign-in.
- Email verification semantics differ by provider and integration.
- Email equality does not prove two external subjects represent the same Auth-Gateway account.
- If verified email is required for registration, store verification state and provenance rather than inferring it from the presence of an email claim.

The AI-Gateway implementation requires an explicit verified-email claim in its current multi-user branch. Auth-Gateway should retain that security lesson while defining a provider-neutral verification contract.

## 6. Application-local identity

Each consuming application maintains a local user record keyed by the validated central issuer/subject pair. The local record may contain:
- application-specific display/preferences;
- local role/permission assignments;
- application-specific activation/suspension state;
- application data ownership relationships.

The consumer decides what happens when a central account becomes inactive or a token is revoked/expired, within the agreed integration contract. Auth-Gateway does not own Rockpedia's Admin role or AI-Gateway's Admin policy.

## 6. Open domain decisions

- Whether the central Account has any central administrative roles.
- Exact Account status state machine and lockout policy.
- Email uniqueness and verified-email uniqueness policy.
- Whether phone number or recovery email is in scope.
- Whether external profile attributes are snapshotted or refreshed on each sign-in.
- Exact re-authentication freshness window for link/unlink.
- Session and refresh-token revocation behavior after unlink.
- Unlinked identity retention/tombstone policy.
- Account recovery and merge process (merge remains out of first-release scope).
- Session and refresh-token persistence, device inventory and revocation.
- Audit event retention and privacy policy.
