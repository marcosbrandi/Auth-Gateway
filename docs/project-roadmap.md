# Auth-Gateway — Project Roadmap

**Status:** Issuer, dynamic OIDC provider administration and the BFF implementation are integrated into `master`. The BFF is not a published NuGet package or production deployment. Percentages are provisional estimates of functional scope; they do not represent production readiness.

## Progress overview

| Phase | Progress | Scope |
|---|---:|---|
| Issuer and OIDC protocol foundation | 100% | OIDC discovery, Authorization Code + PKCE, tokens, sessions, consent and revocation |
| External identity federation and administration | 100% | Generic OIDC provider adapter, provider registry, credentialing portal and client allowlists |
| Consumer BFF and durable session package | 100% | BFF endpoints, durable EF-backed sessions, refresh coordination, linking and Back-Channel Logout receiver |
| Reusable consumer templates and adoption | 20% | BFF implementation/sample exists; reusable Blazor component, templates and package publication remain |
| Production validation and operations | 35% | Automated tests and fail-closed behavior exist; operational rollout, key lifecycle and production drills remain |

**Estimated overall functional progress: 75%.** The issuer and BFF feature scope is substantially implemented; publication, consumer adoption and production operations remain significant completion gates.

## Phase 0 — Issuer and OIDC protocol foundation

- [x] Implement the OIDC issuer and discovery metadata.
- [x] Implement Authorization Code + PKCE, token issuance, refresh and revocation.
- [x] Implement central sessions, consent and logout behavior.
- [x] Establish exact `(iss, sub)` identity semantics; never link accounts by email alone.

## Phase 1 — External identity federation and administration

- [x] Implement the generic OIDC provider adapter and provider registry.
- [x] Implement provider discovery validation and SSRF protections.
- [x] Implement the administrator credentialing portal and one-time bootstrap secret.
- [x] Implement client registration, access policy and per-client provider allowlists.
- [x] Enforce provider/client/user eligibility at login and token boundaries.

## Phase 2 — Consumer BFF and durable session package

- [x] Implement the `AuthGateway.Bff` package and compiled consumer sample.
- [x] Implement durable, Data-Protection-protected EF-backed session storage.
- [x] Implement refresh coordination with distributed lease/fencing.
- [x] Implement explicit account linking while preserving the local session.
- [x] Implement Back-Channel Logout token reception and replay protection.
- [ ] Complete issuer-side durable Back-Channel Logout delivery/outbox.

## Phase 3 — Reusable consumer templates and adoption

- [ ] Finalize and freeze the public BFF API contract.
- [ ] Implement the reusable Blazor component and `AuthGateway.Templates` package.
- [ ] Publish and document supported NuGet packages.
- [ ] Integrate and validate the package in consuming applications, beginning with Rockpedia.

## Phase 4 — Production validation and operations

- [ ] Validate PostgreSQL concurrency and multi-instance behavior under production-like conditions.
- [ ] Validate Data Protection certificate rollover and key-ring backup/restore.
- [ ] Define and validate cleanup scheduling, retention, monitoring and alerting.
- [ ] Complete deployment, endpoint/network policy and independent security review.
- [ ] Perform operational backup/restore and recovery drills.

## Evidence and authority

- [Project Status](project-status.md) — implementation slices, merge evidence and remaining gates.
- [Architecture documentation](architecture/) — protocol, identity, provider and BFF contracts.
- [Security documentation](../security/) — security review and validation records.
- Revalidate the live `master` SHA and exact-SHA CI before treating a completed item as current.
