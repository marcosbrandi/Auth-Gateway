# ADR-002: Stable External Identity Linking

- **Status:** Accepted
- **Date:** 2026-12-04
- **Updated:** 2026-12-04 — multi-identity-per-account decision accepted

## Context

External providers can change email addresses and display names. Different providers may return the same email for one person, but email equality is not proof that two provider identities are controlled by the same person.

AI-Gateway's external authentication implementation already resolves an existing user by provider + subject and does not merge accounts solely by email. Auth-Gateway must generalize this behavior for multiple applications and multiple linked providers.

## Decision

1. A Auth-Gateway external identity is identified by its trusted issuer/provider namespace and the exact opaque subject supplied by that issuer.
2. An external identity key must resolve to at most one Auth-Gateway account; uniqueness is enforced for the trusted issuer/provider namespace plus exact subject.
3. Email and display name are profile attributes, not identity keys.
4. Email equality must never trigger automatic account linking or account merging.
5. The consuming application identifies the central account using the Auth-Gateway token's (iss, sub) pair.
6. Provider subjects are opaque identifiers. Do not lowercase, parse or reinterpret them.
7. **One Auth-Gateway Account may be linked to multiple ExternalIdentity records.** This is an accepted domain rule.
8. Linking is explicit and requires an already authenticated Account plus proof of control of the new external identity.
9. An ExternalIdentity already linked to a different Account cannot be moved through ordinary linking. Reject the attempt; account merging is a separate, out-of-scope process.
10. Unlinking an external identity does not delete the Auth-Gateway Account or consumer-local profiles.
11. The last usable sign-in method must not be removed unless an independently approved recovery method remains available.
12. Account subject (Auth-Gateway sub) remains stable when external identities are linked or unlinked.

## Account linking lifecycle

The accepted cardinality and security invariants are defined above. The detailed operational lifecycle is documented in [Account Linking and External Identity Lifecycle](../architecture/account-linking-lifecycle.md).

The following details remain policy/implementation decisions and must be finalized before implementation:
- exact recent-authentication/step-up freshness window;
- behavior of existing sessions and refresh grants after unlink;
- tombstone versus deletion/retention for unlinked external identities;
- exact recovery process and any future account merge procedure;
- profile claim refresh and conflict policy;
- audit event schema, retention and access.

These open details do not reopen the accepted one-to-many Account–ExternalIdentity relationship or permit email-based auto-linking.

## Consequences

- The conceptual relationship is Account 1 to 0..N ExternalIdentity.
- A unique constraint on (trusted issuer/provider namespace, exact subject) is required.
- AccountId is required on each linked ExternalIdentity.
- Account creation with the first ExternalIdentity must be atomic.
- Adding an ExternalIdentity to an existing Account must be atomic and concurrency-safe.
- Consumers continue to use validated Auth-Gateway (iss, sub), never upstream provider subjects.
- Linking/unlinking operations require security audit events.
- Email uniqueness and account recovery remain separate policy decisions.
