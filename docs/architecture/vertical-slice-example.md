# Vertical slice example: Link an External Identity

This is a **structural design example**, not implemented application code. It illustrates how the accepted account-linking rule is enforced across the Auth-Gateway architecture.

## User-visible behavior

An already authenticated user explicitly links a new Google or GitHub identity to the currently authenticated Auth-Gateway Account. The user must prove control of the new provider identity. Email equality is not sufficient.

If the external identity is already linked to another Account, the operation is rejected. The account and identity relationship must be committed atomically.

## Feature layout

```text
Auth-Gateway.Application/
└── ExternalIdentities/
    └── Link/
        ├── LinkExternalIdentityCommand.cs
        ├── LinkExternalIdentityHandler.cs
        ├── LinkExternalIdentityResult.cs
        └── LinkExternalIdentityPolicy.cs

Auth-Gateway.Api/
└── Features/
    └── ExternalIdentities/
        └── LinkExternalIdentityEndpoint.cs

Auth-Gateway.Contracts/
└── ExternalIdentities/
    └── LinkExternalIdentityResponse.cs

Auth-Gateway.Infrastructure/
├── Persistence/
│   └── ExternalIdentityConfiguration.cs
└── ExternalProviders/
    └── ...

tests/
├── Auth-Gateway.Domain.Tests/
│   └── ExternalIdentities/
├── Auth-Gateway.Application.Tests/
│   └── ExternalIdentities/Link/
└── Auth-Gateway.Api.Tests/
    └── ExternalIdentities/
```

These names are illustrative. The selected OIDC/provider library may own callback mechanics and protocol-specific models; those types must not become domain contracts.

## Request flow

```mermaid
sequenceDiagram
    participant User
    participant Host as Auth-Gateway Host
    participant Provider as Google/GitHub
    participant App as Application handler
    participant Store as Infrastructure
    participant DB as PostgreSQL

    User->>Host: Start explicit link while authenticated
    Host->>Host: Bind operation to current Account/session
    Host->>Provider: Provider challenge
    Provider-->>Host: Authenticated provider callback
    Host->>Host: Validate state, nonce and provider binding
    Host->>App: LinkExternalIdentityCommand
    App->>Store: Find exact issuer + subject
    Store->>DB: Lookup identity key
    DB-->>Store: Existing or absent
    App->>App: Enforce linking and recovery policies
    App->>Store: Atomically create relationship
    Store->>DB: Unique constraint + transaction
    DB-->>Store: Commit or conflict
    Store-->>App: Outcome
    App-->>Host: Application result
    Host-->>User: Success or safe rejection
```

## Responsibility by boundary

| Area | Responsibility |
|---|---|
| Host/API | Require authenticated session, bind operation to current Account, handle protocol callback and map result |
| Contracts | Return a safe, minimal operation outcome; never expose provider tokens |
| Application | Enforce actor/account context, linking policy, conflict behavior and atomic use-case orchestration |
| Domain | Preserve identity ownership invariants; one external identity key belongs to at most one Account |
| Infrastructure | Persist the relationship with transaction and database uniqueness/concurrency protection |
| Provider adapter | Normalize trusted issuer/provider namespace and preserve exact opaque subject |

## Security and consistency requirements

- The current Account comes from validated server-side authentication context, never from a client-supplied AccountId.
- The new provider identity is established by a validated provider callback bound to the initiated flow.
- Email is not used to locate, merge or link accounts automatically.
- The unique key is the trusted issuer/provider namespace plus the exact opaque subject.
- Concurrent attempts to link the same external identity must not attach it to two Accounts.
- A failed operation must not leave a partial link.
- Audit security-relevant success and failure outcomes without logging tokens or secrets.
- Account subject remains stable when identities are linked or unlinked.
- Step-up freshness, session revocation, identity retention and recovery details must follow their separately approved lifecycle policies; this example does not invent those unresolved policies.

## Expected tests

- Authenticated actor is required; anonymous linking is rejected.
- Client-supplied AccountId cannot change the target account.
- Same-account duplicate linking is handled idempotently or with a documented conflict result.
- Identity already owned by another account is rejected.
- Exact subject matching is preserved; no case folding or email matching.
- Concurrent linking cannot violate uniqueness.
- Transaction failure leaves no partial relationship.
- Provider callback state/nonce/provider binding is validated by the protocol/adapter boundary.
- No tokens or provider secrets appear in logs or responses.

## Why this is a command slice

Linking changes security-critical identity state and must enforce domain invariants. It is therefore a command with an explicit authenticated actor and atomic persistence. The protocol callback remains a transport/security boundary; it does not own the account-linking business rule.
