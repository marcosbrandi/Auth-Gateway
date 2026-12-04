# Identity Model

**Status:** conceptual model. Persistence schema and EF Core mappings are not approved.

## 1. Core concepts

### Account

Represents one central Credentials account.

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
- Account ID.
- Issuer/provider identifier.
- Opaque external subject.
- Provider-specific profile claims needed for display or account management.
- Email and email-verification state as attributes.
- Linked/created timestamps and last-authenticated timestamp.

Uniqueness invariant: one external identity key (issuer, subject) can be linked to at most one Credentials account.

A central Account should be able to link multiple ExternalIdentity records over time, subject to an explicit account-linking policy. This is a target model recommendation; the detailed link/unlink UX and recovery rules remain open.

### OidcClient

Represents an application authorized to use Credentials as its identity provider.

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

For Credentials itself, an external identity is resolved by the external issuer/provider namespace and the exact subject returned by that provider.

For a consuming application, the stable central identity is:
- iss identifies the Credentials issuer.
- sub identifies the central Credentials account.
- Both values are required and validated.
- The pair is stable across changes to email, display name or upstream provider profile.
- A consumer must not use email as the primary key or silently merge accounts when email addresses match.

The external provider subject and Credentials subject are different namespaces. A consumer must never store a Google/GitHub subject as though it were the Credentials sub.

## 3. Multiple external identities and account linking

The recommended model permits multiple external identities per Account, for example a user signing in with Google today and explicitly linking GitHub later.

Rules to preserve:
- Never auto-link solely because two providers return the same email.
- Linking must be initiated from an already authenticated account and prove control of the identity being linked.
- Require recent/re-authenticated proof for sensitive linking or unlinking operations.
- Prevent one external identity from being linked to multiple accounts.
- Do not allow removal of the last usable sign-in method unless an approved recovery method exists.
- Record security events for linking, unlinking and recovery.
- Provider disconnection must not delete the central Account or consumer-local profiles.

The exact UX, recovery alternatives, verification freshness and last-identity policy remain open. See [Account Linking and External Identity Lifecycle](account-linking-lifecycle.md) for the detailed options, recommended flow and approval gate.

## 4. Email and profile attributes

Email and display name are profile/contact attributes, not identity keys.

- Email may change at the provider.
- A provider may not return email on every sign-in.
- Email verification semantics differ by provider and integration.
- Email equality does not prove two external subjects represent the same Credentials account.
- If verified email is required for registration, store verification state and provenance rather than inferring it from the presence of an email claim.

The AI-Gateway implementation requires an explicit verified-email claim in its current multi-user branch. Credentials should retain that security lesson while defining a provider-neutral verification contract.

## 5. Application-local identity

Each consuming application maintains a local user record keyed by the validated central issuer/subject pair. The local record may contain:
- application-specific display/preferences;
- local role/permission assignments;
- application-specific activation/suspension state;
- application data ownership relationships.

The consumer decides what happens when a central account becomes inactive or a token is revoked/expired, within the agreed integration contract. Credentials does not own Rockpedia's Admin role or AI-Gateway's Admin policy.

## 6. Open domain decisions

- Whether the central Account has any central administrative roles.
- Exact Account status state machine and lockout policy.
- Email uniqueness and verified-email uniqueness policy.
- Whether phone number or recovery email is in scope.
- Whether external profile attributes are snapshotted or refreshed on each sign-in.
- Whether a user can unlink a provider and under what recovery constraints.
- Session and refresh-token persistence, device inventory and revocation.
- Audit event retention and privacy policy.
