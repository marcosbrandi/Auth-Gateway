# BFF Refresh Protocol Integration

**Status:** Decided contract direction — Owner decisions (2026-12-12, item 9 of the Proposed-contracts review queue, decided one by one) (9C, consistent with item 4); refresh coordination is integrated in AuthGateway.Bff; package freeze/publication and production adoption remain separate gates.
**Date:** 2026-12-05
**Scope:** Consumer-side BFF refresh behavior and its integration with Auth-Gateway.
**Related:** [OIDC Token, Session and Logout Contract](oidc-token-session-contract.md), [OIDC Authentication, Authorization and Session Lifecycle](oidc-authentication-authorization-lifecycle.md), [BFF Durable Session Store](bff-durable-session-store.md), [BFF Persistence and Refresh Coordination ADR](adr-bff-durable-session-and-refresh-coordination.md).

This document translates the existing Auth-Gateway refresh-token policy into consumer BFF behavior. It does not define a new OAuth endpoint or authorize a custom protocol extension.

## 1. Existing issuer policy to preserve

The decided Auth-Gateway OIDC contract (item 4) states:

- Refresh tokens are issued only to explicitly permitted confidential/server-side clients in the initial interactive browser profile; `offline_access` is not enabled by default.
- A refresh token belongs to one client grant and one refresh-token family.
- Rotation atomically consumes the active token and persists its successor.
- Reuse of a consumed token outside a recognized idempotent retry is treated as replay; revoke the active family and emit a security event.
- There is no generic grace window for an old refresh token.
- Every refresh rechecks client status, Account status, grant/consent, resource/scope ceiling, family state and applicable OP-session policy.
- A lost response after successful rotation may require a new authorization flow. A custom idempotency extension is only an optional future proposal and is not selected.

The BFF must not weaken these issuer rules to improve apparent availability.

## 2. BFF single-flight is distributed, not process-local

All requests sharing one consumer session/grant must coordinate through durable shared state. A local semaphore may reduce contention inside one process but is not a correctness mechanism.

The coordinator must:
1. Read the current active session and ticket generation.
2. Return the current access token if it remains valid for the operation's required safety margin.
3. Acquire one database-backed refresh operation for the session/grant with an atomic conditional update.
4. Persist a unique operation ID, fencing generation, start/deadline metadata and a state such as `InProgress`.
5. Allow only that operation owner to submit the refresh request.
6. Make other requests wait for a bounded interval and re-read the durable session state; they must never submit the same refresh token while an operation is in progress.
7. Commit the new protected ticket and successor refresh token only if the session remains active and the operation ID/generation still match.
8. Publish completion only after the durable commit succeeds.

The coordination key must identify the issuer + client registration + grant/family (or the consumer session when exactly one grant is guaranteed). It must not serialize unrelated users or unrelated client grants.

## 3. Lease expiry is not permission to retry

A lease/fencing token prevents a stale worker from overwriting a newer database value. It does **not** prevent the stale worker's HTTP request from reaching or completing at Auth-Gateway.

Therefore:

- The HTTP timeout and operation deadline must be bounded and coordinated with the lease duration.
- A worker should renew its lease while it owns a live operation, where the persistence design supports safe renewal.
- A second worker must not take over and redeem the same refresh token merely because the lease expired.
- If the lease expires while the outcome of the token request is unknown, transition the session to an explicit ambiguous/reauthentication-required state. Do not resubmit the old refresh token.
- A late response from a stale worker must not restore the session or overwrite a newer generation. Conditional commit must fail once the session has left the matching `InProgress` state.
- A process crash after the request may have been transmitted is treated as an ambiguous outcome, even if no response was persisted.

This deliberately favors security over transparent recovery. The user may need to sign in again after a worker crash at the wrong point in the refresh exchange.

## 4. Refresh operation state machine

States:

| State | Meaning | Permitted next states |
|---|---|---|
| `Ready` | Session has a usable refresh token and no refresh is active | `InProgress`, `Revoked`, `Expired` |
| `InProgress` | One fenced owner is executing the refresh exchange | `Ready` after durable successor commit; `ReauthenticationRequired`; `Revoked`; `Expired` |
| `ReauthenticationRequired` | The outcome is ambiguous, the refresh was rejected, or the token family can no longer be safely used | New session through a fresh authorization flow; terminal/revoked |
| `Revoked` | Session/grant was revoked | Terminal |
| `Expired` | Idle or absolute lifetime elapsed | Terminal |

A successful HTTP response alone does not complete the operation. The successor token and corresponding ticket must be durably committed before the BFF serves requests using the refreshed credentials.

A failed conditional commit is not success. If the operation no longer owns the expected generation, discard the response securely and do not attempt another refresh with either the old or new token without an explicitly defined recovery protocol.

## 5. Failure classification

| Failure point | BFF action |
|---|---|
| Validation fails before the refresh request is sent | Do not call token endpoint; reject or correct local request/configuration |
| Definitive OAuth error response (for example, invalid_grant) | Mark session reauthentication-required; do not retry the same token |
| Timeout, connection reset or cancellation after request dispatch may have occurred | Treat as ambiguous; mark reauthentication-required; do not retry old token |
| Process crash before request dispatch is provably started | Recovery may return to Ready only if durable evidence proves no request could have been sent |
| Process crash after request dispatch may have occurred | Ambiguous; reauthentication required |
| Success response received, database commit succeeds | Store successor and return to Ready |
| Success response received, database commit fails or process crashes before commit | Ambiguous; do not retry old token |
| Lease expires while request outcome is unknown | Reauthentication required; no takeover refresh |
| Session revoked/expired while refresh is running | Revocation/expiry wins; discard response and do not resurrect session |
| Stale worker returns after fencing generation changed | Reject commit; never overwrite the winning state |

In ordinary HTTP client stacks, it is often impossible to prove that a request was not transmitted after a timeout or connection failure. The conservative classification is therefore ambiguous unless the implementation can demonstrate otherwise.

## 6. Why not implement a custom idempotency retry now?

The existing OIDC lifecycle document describes a possible extension in which the client sends a unique request key and Auth-Gateway temporarily stores the exact encrypted successful response, bound to the client, old-token fingerprint and request key.

That is not a standard OAuth refresh behavior. It introduces additional protocol and security requirements:
- authenticated client binding and strict request-key scope;
- protection against cross-client and cross-family replay;
- encrypted short-lived response storage and key lifecycle;
- exact response replay semantics, including token and expiry fields;
- atomicity between token-family rotation and idempotency-response persistence;
- cleanup, retention and incident handling;
- abuse/rate limits and threat modeling.

Do not add an idempotency header, endpoint or response cache to the BFF package until the issuer extension is separately approved and implemented. The initial BFF behavior is reauthentication after an ambiguous outcome.

## 7. Required issuer guarantees

Before the BFF refresh coordinator can be considered validated, the Auth-Gateway implementation must demonstrate:

- a refresh token is bound to exactly one client grant/family;
- only one concurrent redemption of the active token succeeds;
- token consumption and successor persistence are atomic;
- reuse of a consumed token revokes the correct family, not unrelated clients or OP sessions;
- revocation, Account suspension, client disablement, grant revocation and absolute expiry are rechecked during refresh;
- token endpoint errors do not disclose whether another user's token/grant exists;
- tokens and sensitive request/response data never appear in logs;
- the chosen OpenIddict configuration and custom persistence behavior actually enforce the documented semantics.

These are issuer-side requirements; a BFF lease cannot compensate for an issuer that accepts duplicate refresh redemptions.

## 8. Required BFF validation scenarios

Use PostgreSQL and at least two independent BFF processes sharing only the consumer session store and its Data Protection key ring.

1. Many parallel requests for one session produce exactly one refresh request.
2. Requests handled by different BFF processes share the same single-flight operation.
3. A successful refresh is durably committed before waiting requests continue.
4. A definitive invalid-grant response requires reauthentication and is not retried.
5. A lost response after server-side rotation does not cause the old token to be sent again.
6. A process crash after request dispatch leads to reauthentication, not lease-takeover redemption.
7. A lease-expired stale worker cannot commit or resurrect a session.
8. A late successful response cannot overwrite a revoked or expired session.
9. Two different sessions/grants can refresh independently.
10. A refresh token from another client/grant is rejected.
11. Server-side replay revokes only the affected family and emits the expected security event.
12. Logs, traces and exception telemetry contain no refresh token, access token, cookie or raw session handle.

## 9. Approval boundary

This contract direction is decided (2026-12-12, item 9C). It does not approve:
- refresh-token issuance or `offline_access` for any client;
- a custom idempotency extension (explicitly not selected, 9C);
- a production refresh-token lifetime or absolute session lifetime;
- a production schema, migration or key-management provider;
- publication of `AuthGateway.Bff` or its EF Core adapter.

The isolated POC may implement the conservative default: distributed single-flight, atomic ticket successor commit, and reauthentication after ambiguous refresh outcomes.
