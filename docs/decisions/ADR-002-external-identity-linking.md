# ADR-002: Stable External Identity Linking

- **Status:** Accepted
- **Date:** 2026-12-04

## Context

External providers can change email addresses and display names. Different providers may return the same email for one person, but email equality is not proof that two provider identities are controlled by the same person.

AI-Gateway's external authentication implementation already resolves an existing user by provider + subject and does not merge accounts solely by email. Credentials must generalize this behavior for multiple applications and multiple linked providers.

## Decision

1. A Credentials external identity is identified by its trusted issuer/provider namespace and the exact opaque subject supplied by that issuer.
2. A Credentials account may have multiple linked external identities, subject to an explicit account-linking flow and recovery policy.
3. An external identity may be linked to at most one Credentials account.
4. Email and display name are profile attributes, not identity keys.
5. Email equality must never trigger automatic account linking or account merging.
6. The consuming application identifies the central account using the Credentials token's (iss, sub) pair.
7. Provider subjects are opaque identifiers. Do not lowercase, parse or reinterpret them.

## Account linking

Linking another provider identity requires:
- an already authenticated Credentials account;
- proof of control of the new external identity;
- protection against callback/provider mix-up;
- a policy for recent authentication or step-up;
- audit events and a recovery path.

Unlinking must not delete the Credentials account or consumer-local profiles. The last usable authentication method must not be removed unless a separately approved recovery method exists.

The exact UX, re-authentication window, recovery policy and unlink restrictions remain open.

## Consequences

The conceptual model separates Account from ExternalIdentity. A single provider/subject pair must be unique globally within the Credentials issuer's trusted external identity namespace. Email uniqueness and account recovery are separate policy decisions.
