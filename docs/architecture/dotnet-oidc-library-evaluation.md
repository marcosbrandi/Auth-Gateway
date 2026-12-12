# .NET OpenID Provider Library Evaluation

**Status:** Selection decided by the owner on 2026-12-12 (item 2 of the Proposed-contracts review queue): **OpenIddict (7.x line, minimum 7.10.1, Apache-2.0) is the selected issuer library**. OP session, Back-Channel Logout and lifecycle are Auth-Gateway responsibilities (own extension, as proven in the POC). Duende IdentityServer is discarded; reopening it requires explicit owner approval of cost. Selecting the library does not authorize adding packages to production code, schema, implementation or deployment — the remaining queue items still apply. The evaluation below is retained as the decision record.
**Date:** 2026-12-05
**Scope:** Auth-Gateway as OpenID Provider (OP), with Rockpedia as an OIDC consumer. This is a library evaluation, not an implementation decision.

## 1. Executive summary

Two realistic .NET candidates were evaluated:

- **OpenIddict 7.x**: strongest default candidate for a cost-conscious, extensible, .NET-native implementation with control over persistence. Apache-2.0. It supplies the OAuth 2.0/OIDC protocol engine and storage abstractions, but leaves user authentication to the application. The reviewed official documentation does not establish first-class built-in support for the OP side of OIDC Back-Channel Logout (BCL). BCL must therefore be treated as a POC gate and likely an Auth-Gateway-owned extension.
- **Duende IdentityServer v8 documentation line**: more complete integrated identity-server product, with persisted-grant stores, server-side sessions, session-management APIs and Back-Channel Logout delivery. Custom persistence is supported through store abstractions. It is source-available, not generally free for production; production requires a paid license unless the organization qualifies for a Community Edition. Duende's BFF is a separate product/capability and licensing must be evaluated independently.

**Cost preference:** prefer integrations and libraries that are free to use in production and have a permissive/open-source license. Avoid recurring commercial licenses and per-deployment/per-client fees by default. A paid product may be considered only if a free alternative cannot meet a mandatory requirement and the owner explicitly approves the business case.

**Direction taken:** a bounded OpenIddict POC was run first (isolated `poc/openiddict-dotnet11`, Gate B closed on CI #236, hardening validated on CI #237), proving BCL, session lifecycle and refresh coordination through Auth-Gateway-owned extensions. On that evidence the owner selected OpenIddict on 2026-12-12. Duende is discarded, not a fallback; reopening it requires explicit owner approval of eligibility, license terms and recurring cost.

## 2. Candidate comparison

| Criterion | OpenIddict 7.x | Duende IdentityServer |
|---|---|---|
| OIDC/OAuth server protocol | Yes; server stack integrated with ASP.NET Core | Yes; mature ASP.NET Core OP framework |
| User/account authentication | Deliberately left to host application; can integrate ASP.NET Core Identity or custom authentication | Integrates with ASP.NET Core authentication and custom user stores; user management is not the same thing as protocol persistence |
| Protocol persistence | EF Core, EF6 and MongoDB integrations; custom stores supported | EF-based stores plus replaceable operational stores, including IPersistedGrantStore and specialized stores |
| Authorization codes, tokens, grants | Built-in token/authorization storage and managers | Built-in persisted-grant model and stores |
| Token revocation | Token entries can be revoked even for JWTs when token storage remains enabled; immediate API enforcement requires online validation/introspection | Reference tokens can be revoked online; self-contained JWTs remain valid until expiry unless APIs perform online checks |
| Refresh rotation / replay | Token reuse/revocation logic exists; validate exact semantics and latest security fixes in POC | One-time rotation and consumed-token behavior configurable; replay response extensible; synchronization and lost-response trade-offs remain |
| OP server-side sessions | Application/session integration must be designed; do not assume a complete OP session-management product from protocol token storage | First-class server-side session and session-management facilities |
| OIDC Back-Channel Logout sender | No first-class support was confirmed in reviewed official docs; plan custom delivery and Logout Token generation/metadata unless POC proves otherwise | Documented BCL/session-management integration, including per-client delivery |
| BCL receiving endpoint in Rockpedia | Consumer responsibility regardless of OP library | Consumer responsibility regardless of OP library |
| Client registration/policies | Application-owned configuration and managers; flexible but more policy composition is ours | Rich client/resource/scope model; still requires application policy and registration governance |
| BFF | No bundled first-party BFF product established by reviewed docs; can implement a narrow BFF in the ASP.NET Core host | Duende.BFF is a separate product with its own feature/licensing considerations; a custom minimal BFF is also possible |
| Licensing | Apache-2.0; no per-production-deployment runtime license | Production license required unless eligible for Community Edition; commercial plans have deployment/app/frontend capacity limits |
| Architectural control | High; protocol and persistence are modular and replaceable | High, but within Duende's store/service contracts and product model |
| Operational ownership | Higher: more lifecycle/session/BCL orchestration likely belongs to Auth-Gateway | Lower for documented server-session and BCL paths; license/vendor coupling and product conventions increase |

## 3. OpenIddict findings

### 3.1 What fits

OpenIddict deliberately separates protocol implementation from user authentication and does not bind persistence to one ORM/database. EF Core, EF6 and MongoDB stores are provided; custom stores are supported. This matches the logical persistence model's requirement to keep business aggregates separate from protocol artifacts and to avoid ORM lock-in.

Token storage tracks issued tokens and associated metadata. Revocation is not restricted to opaque/reference tokens: JWT entries can also be revoked while token storage remains enabled. However, ordinary JWT validation does not check the database on every API request by default. Immediate revocation requires token-entry validation or introspection, with the associated availability and latency cost.

The library also has authorization storage that associates tokens in a chain with an authorization. This is relevant to revoking related tokens together and to replay handling.

### 3.2 Important current-version/security note

At the evaluation date, NuGet lists **OpenIddict 7.10.1** as the latest stable 7.x package, published 2026-12-03; 8.0 is still preview. Version 7.10.0 included security fixes for a refresh-token revocation race and a remote-code-execution issue involving endpoint URI schemes. The 7.10.1 patch is newer and should be the minimum POC baseline, subject to checking its release notes and transitive package compatibility before pinning.

Do not start a POC or implementation on an older 7.x release merely because an older tutorial uses it. Do not use 8.0 preview for the baseline POC.

The updated refresh-token reuse behavior revokes the authorization associated with a replayed token. This is broader than revoking only a single token record, and may require a new authorization flow/consent. The POC must verify that this maps correctly to the approved ClientGrant/RefreshTokenFamily boundary and does not revoke unrelated sessions or grants.

### 3.3 Gaps and risks to prove

- No official first-class OP Back-Channel Logout sender was confirmed in the reviewed documentation. Auth-Gateway would likely own client metadata, discovery advertisement, durable delivery/outbox, per-client signed Logout Token generation, retries, acknowledgement and stable replay semantics.
- Do not infer that an OIDC end-session endpoint automatically implements BCL. Browser RP-Initiated Logout and server-to-server BCL are distinct protocol behaviors.
- OpenIddict token/authorization records do not automatically replace the proposed Account, ExternalIdentity, OpSession, AuthenticationEvent, ClientAssignment, UserConsent or ClientGrant business records.
- Verify whether custom stores can enforce the required transaction boundaries and concurrency semantics without fighting manager assumptions or EF-oriented query APIs.
- Verify how to associate OpenIddict authorization/token records with the Auth-Gateway OP sid, immutable authentication provenance, client grant and revocation event.
- Verify the actual refresh-token family/reuse behavior, including parallel requests, concurrent revocation and response loss.

## 4. Duende IdentityServer findings

### 4.1 What fits

Duende provides a richer integrated server-side session model. Its session-management API can remove sessions by subject/session/client and coordinate removal of server-side sessions, persisted grants, refresh/reference tokens, consents and BCL notifications.

Operational protocol persistence is abstracted. The central IPersistedGrantStore handles authorization codes, refresh tokens, reference tokens and consent by default; individual stores can be replaced for finer control. This is a viable customization seam, but the POC must prove that it can coexist with the logical persistence model's transaction/outbox requirements.

Duende documents BCL delivery and server-side session lifecycle directly. This reduces the amount of protocol-specific machinery Auth-Gateway would need to own compared with the currently documented OpenIddict surface.

### 4.2 Refresh-token caveats

Duende IdentityServer v7+ defaults refresh-token usage to ReUse, so rotation must be explicitly configured as OneTime. Consumed-token handling and replay detection are extensible. The documentation warns that replay detection is most relevant to public clients without sender-constrained tokens; for confidential clients, strict replay-triggered revocation can be disruptive without providing the same benefit.

One-time rotation has a lost-response problem: if the server consumes the old token and the response containing the successor is lost, the client cannot recover using that old token. The BFF must coordinate refresh operations, and the server must synchronize token state across instances. These are the same reliability concerns already captured in the logical persistence model.

### 4.3 Commercial constraints

Duende IdentityServer is source-available and free for development/testing/personal projects, but production use requires a paid license unless the organization qualifies for its free Community Edition. Pricing is capacity-based and may count production deployments, connected applications and BFF frontends. The public pricing page currently lists paid plans; actual eligibility and quote must be confirmed with Duende before selecting it.

Do not assume that a free development license means the deployed Auth-Gateway is free. Do not assume Community Edition eligibility from company size or project status without checking the current written criteria.

## 5. Blazor WebAssembly, BFF and JavaScript policy

Blazor WebAssembly is a browser-resident application. C# compiled to WebAssembly does not make the browser a confidential client and does not protect tokens from malicious code executing in the same origin.

The preferred browser pattern remains a **server-side BFF**:

1. Browser navigates to the server-side OIDC login endpoint.
2. The backend performs the authorization-code callback and confidential-client authentication; PKCE S256 is still used.
3. Access/refresh tokens remain on the server.
4. Browser receives only a Secure, HttpOnly, host-only session cookie.
5. Blazor WebAssembly calls same-origin backend endpoints using cookie credentials.
6. Backend applies CSRF defenses to state-changing requests and enforces local/central session eligibility.

The .NET 11 Blazor documentation must be checked at POC time for cookie-authenticated API calls from WebAssembly using HttpClient and BrowserRequestCredentials.Include; the POC must verify the supported API surface end-to-end without custom JavaScript. This is available through .NET APIs; a custom JavaScript file is not inherently required. For cross-origin requests, credentialed CORS must be configured narrowly; same-origin hosting is simpler and avoids that CORS requirement.

This does **not** mean every Blazor WASM application automatically behaves as a BFF. The backend must own the OIDC callback, confidential client, server-side token/session storage and protected API boundary. The Blazor client must not receive refresh tokens or a client secret.

For Auth-Gateway's own management UI, the host can establish a protected first-party cookie session after the user authenticates. For Rockpedia, the Rockpedia server/API host is the BFF and owns its separate local session. The two cookies/sessions are not interchangeable.

A BFF does not require a separate microservice by default. It can be a well-bounded module in the existing ASP.NET Core API host. Avoid a generic reverse proxy: expose application-specific operations and preserve the API/use-case boundary.

## 6. Recommended POC plan (no production code)

Run the POC in a disposable branch or isolated sample, with Docker and Aspire as the development environment requires. It must not create migrations or alter the main Auth-Gateway/Rockpedia architecture branches until results are reviewed.

### POC A — OpenIddict baseline

Use OpenIddict 7.10.1 or the latest security-patched stable 7.x available at execution time. Demonstrate:

1. .NET 11 host and ASP.NET Core integration.
2. Authorization Code + PKCE S256, exact redirect URI, state and nonce.
3. One OP browser session and SSO reuse across two test clients, with independent per-client assignment/provider/scope checks.
4. ID Token with stable sub and sid, and discovery metadata behavior.
5. Durable token/authorization storage with a custom persistence adapter or supported EF Core store; demonstrate the mapping boundary rather than prematurely creating the final production schema.
6. Refresh-token rotation/reuse behavior, concurrent refresh, concurrent revocation and lost-response behavior.
7. Central grant/session revocation and access-token residual-validity behavior.
8. BCL sender: discovery advertisement, per-client audience, signed Logout Token claims, delivery retries, stable jti/replay behavior and consumer acknowledgement. If this requires extensive replacement of internals or unsupported protocol hooks, record as a failure rather than hand-waving it.
9. Blazor WASM + same-origin cookie BFF, no custom JavaScript.
10. Rockpedia consumer callback, local-session mapping and BCL receiver validation/replay protection.

### POC B — Duende comparison (only if needed)

If OpenIddict fails BCL/session/persistence gates or requires excessive custom protocol code, reproduce only the critical path in Duende:

- same .NET 11 / Blazor WASM / cookie BFF topology;
- server-side session lifecycle and BCL delivery;
- custom persisted-grant store boundary;
- refresh rotation/reuse and concurrency;
- licensing/Community Edition eligibility and production cost.

### Acceptance criteria

The selected library must pass all of the following:

- Protocol compliance and secure defaults for the selected flow.
- No tokens or client secrets exposed to browser storage/runtime.
- BCL behavior matching the approved Auth-Gateway/Rockpedia contract.
- Durable revocation/outbox behavior independent of consumer availability.
- Atomic code redemption and refresh rotation under concurrent requests.
- Custom persistence can preserve the logical invariants without duplicating library-owned protocol records.
- No custom JavaScript.
- Compatible with .NET 11, Docker and Aspire development workflow.
- Licensing and long-term maintenance acceptable to the owner.

## 7. Cost policy and recommendation

The Auth-Gateway should use production-usable integrations without recurring license fees wherever technically viable. This preference applies to protocol libraries, BFF components, persistence providers and supporting infrastructure. Open-source dependencies still require license review, security maintenance and operational cost assessment; “free” does not mean maintenance-free.

Duende is not an acceptable default fallback under this preference. It may be evaluated only to quantify the trade-off if the free candidate fails a mandatory acceptance criterion, and adoption requires explicit owner approval. The preferred response to a gap is to assess another free/open-source option or a small, standards-compliant Auth-Gateway-owned extension before proposing a paid dependency.

## 8. Recommendation and decision status

| Decision | Recommendation | Status |
|---|---|---|
| Issuer library | OpenIddict 7.x, minimum 7.10.1 (or later security-patched stable 7.x) | **Selected (owner, 2026-12-12)** |
| Duende | Discarded; reopening requires explicit owner cost approval | Decided (2026-12-12) |
| ASP.NET Core Identity | Optional user/password/MFA subsystem, not the OIDC OP implementation | Proposed |
| Browser pattern | Server-side BFF with HttpOnly cookie; tokens stay server-side | Proposed |
| Blazor WebAssembly | Retain as UI runtime; same-origin API/BFF calls | Proposed |
| JavaScript | No custom JS; validate .NET cookie credential APIs end-to-end | Proposed |
| Production package selection | OpenIddict selected; adding it to production code still requires the remaining queue items | Decided (2026-12-12) |
| Paid dependencies | Avoid by default; explicit owner approval required | Policy |
| Physical persistence schema | Defer until library/persistence POC and owner approval | Open |

The library selection above is the owner's decision of 2026-12-12. BFF placement details, token lifetimes, session policy and database schema remain open queue items; this selection authorizes no production package, schema, implementation or deployment.

## References

### OpenIddict
- [Introduction, architecture and custom stores](https://documentation.openiddict.com/introduction)
- [Token storage and revocation](https://documentation.openiddict.com/configuration/token-storage)
- [Authorization storage](https://documentation.openiddict.com/configuration/authorization-storage)
- [EF Core integration](https://documentation.openiddict.com/integrations/entity-framework-core)
- [OpenIddict releases](https://github.com/openiddict/openiddict-core/releases)
- [OpenIddict support policy](https://openiddict.com/support)
- [NuGet: OpenIddict.AspNetCore 7.10.1](https://www.nuget.org/packages/OpenIddict.AspNetCore/7.10.1)

### Duende
- [IdentityServer documentation](https://docs.duendesoftware.com/identityserver/)
- [Operational stores](https://docs.duendesoftware.com/identityserver/reference/v8/stores/)
- [Refresh tokens, rotation and replay](https://docs.duendesoftware.com/identityserver/tokens/refresh/)
- [Server-side session management](https://docs.duendesoftware.com/identityserver/ui/server-side-sessions/session-management/)
- [Licensing](https://docs.duendesoftware.com/general/licensing/)
- [Pricing](https://duendesoftware.com/pricing)
- [BFF licensing and trial mode](https://docs.duendesoftware.com/general/licensing/)

### Microsoft and OIDC
- [Blazor WebAssembly cookie authentication and HttpClient](https://learn.microsoft.com/en-us/aspnet/core/blazor/call-web-api?view=aspnetcore-11.0)
- [Secure Blazor WebAssembly with ASP.NET Core Identity](https://learn.microsoft.com/en-us/aspnet/core/blazor/security/webassembly/standalone-with-identity)
- [OIDC Back-Channel Logout 1.0](https://openid.net/specs/openid-connect-backchannel-1_0-final.html)
