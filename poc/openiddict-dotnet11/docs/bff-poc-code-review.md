# BFF POC implementation review

**Review date:** 2026-12-05  
**Reviewed branch:** `poc/openiddict-dotnet11`  
**Scope:** BFF session persistence, ticket protection, refresh coordination, refresh-token handling and the RP-Initiated Logout POC flow.  
**Disposition:** Isolated POC remains non-production. This review does not accept the BFF ADR or authorize package extraction, production schema, key management or deployment.

## Findings addressed in the POC

### 1. Expired idle sessions could be renewed at a boundary race

The ticket store checked absolute expiry during renewal but did not check idle expiry. A request that retrieved a valid ticket just before the idle deadline could finish after the deadline and slide the session forward.

**Change:** `EfTicketStore` now rejects both idle-expired and absolute-expired sessions during renewal and update. An expired session cannot be revived by a late cookie renewal or ticket update.

### 2. Persisted session identity was not rechecked against the protected ticket

The session record stores the client ID, issuer and subject, but the ticket-store read/update paths did not consistently verify those values against the ticket being used.

**Change:** `EfTicketStore` now validates client, issuer and subject binding on retrieval, renewal and update of an existing session. Retrieval also verifies that the protected ticket's stored session-hash binding matches the lookup key. A mismatch fails closed.

### 3. A refreshed ID Token was copied without validation

The refresh service previously copied an optional `id_token` from the token-endpoint response directly into the persisted ticket. A token returned during refresh must not be treated as validated merely because it arrived over the configured backchannel.

**Change:** The POC no longer replaces the stored ID Token with an unvalidated refresh response. Any future use of a refreshed ID Token (for example as an RP-Initiated Logout hint) requires explicit OIDC validation first.

### 4. Non-development configuration could inherit the POC client ID

The BFF required an explicit authority and client secret outside Development, but the client ID still fell back to the disposable POC registration.

**Change:** The BFF now requires an explicit `Oidc:ClientId` outside Development. The hard-coded POC client ID remains available only in Development.

## Remaining limitations / production blockers

- **Data Protection key protection:** the POC persists its key ring in the BFF database but does not encrypt key material with a separately protected certificate or managed key. Database access therefore remains a high-value trust boundary. Production key encryption, rotation and restore testing are mandatory.
- **Schema lifecycle:** `EnsureCreated` is used only for disposable POC databases. No production migrations, schema ownership automation or upgrade/rollback policy exists.
- **Session retention:** expired/revoked sessions and refresh-attempt rows have no cleanup/retention worker. Add bounded retention and cleanup only after audit, incident-response and legal retention requirements are defined.
- **Crash/failover evidence:** independent `WebApplicationFactory` hosts share PostgreSQL in one test process. Aspire CI #179 starts two separate BFF Docker containers sharing the session database and Data Protection key ring; the second instance can read the same opaque cookie/ticket and both observe session revocation after Back-Channel Logout. The smoke scenario that kills/restarts the primary BFF container after the issuer rotates a refresh token but before the buffered response reaches the BFF passed in #188 and #191; the restarted process requires reauthentication and does not redeem the consumed token again. The issuer BCL acknowledgement boundary is now also tested with a real issuer API container kill: after the BFF has processed the Logout Token and the issuer has received the successful response, fault injection holds the issuer before persisting `delivered`; CI #191 kills/restarts the issuer container, waits for lease expiry, and verifies same-token retry is accepted idempotently and the outbox becomes Delivered on attempt 2. The deterministic dispatcher-stop test remains as a faster protocol-level check. CI #199 proves BCL dispatcher failover across two issuer API processes sharing the issuer database, AppHost-generated signing/encryption PFX files and the issuer Data Protection key ring in PostgreSQL. Both instances decrypt the same issuer session cookie. It also proves one cross-instance OIDC path: authorization code issued by the replica is redeemed by the primary, and the primary-issued refresh token is redeemed/rotated by the replica. CI #200 additionally kills the primary BFF during ambiguous refresh and verifies the surviving replica waits for lease expiry, refuses to replay the consumed refresh token, invalidates the shared session and the restarted primary observes that invalidation. CI #201 initiates the interactive OIDC login through the BFF replica; its backchannel redeems the authorization code at the issuer replica, and the primary BFF then reads the shared session created by the replica. CI #202 proves bidirectional refresh-token interoperability: the primary redeems and rotates a refresh token issued by the replica, while the replica also redeems and rotates one issued by the primary. Interactive login initiated through the BFF replica and refresh-token rotation in both issuer directions are validated in #202. The normal BFF challenge/redirect still targets the primary issuer. Separately, #202 directly calls the replica's authorization endpoint with the authenticated browser OP cookie and verifies a code is returned; a complete BFF challenge/redirect chain configured to target the replica, additional crash points and arbitrary active-request failover remain untested. The PFX and Data Protection arrangements are Development-only; production key protection/rotation remains open.
- **Cross-client isolation:** an integration scenario presents one consumer's cookie to a BFF host configured for a different client ID while both hosts share the disposable session database and Data Protection key ring. It asserts the foreign host rejects the ticket without revoking or mutating the owning client's session. This scenario passed in CI #112; broader issuer grant-family isolation remains a separate required test.
- **Logout protocols:** RP-Initiated Logout is implemented and end-to-end CI-validated in workflow [#125](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47575150381), including local-first session revocation, registered post-logout callback, OIDC state handling and signed-out return. OIDC Back-Channel Logout is also implemented in the POC: issuer OP session/client associations, signed RS256 Logout Tokens, durable fenced outbox delivery, BFF issuer/audience/signature/type/time/event validation, replay protection and client/session-scoped revocation. Workflow [#170](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47649548747) validates the compositional tests and original Aspire smoke. Workflow [#175](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47651259951) passed the real networked OP-to-BFF flow. Workflow [#179](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47652267159) passed the same flow with two independent BFF containers, proving shared ticket/Data Protection continuity and revocation visibility across both instances. OS-process crash/restart, issuer replicas and active-request failover remain untested. No issuer refresh-token revocation on local logout is implemented.
- **Browser integration:** no complete Blazor WebAssembly browser flow has been exercised. The same-origin BFF endpoints, browser credential behavior, antiforgery contract and absence of browser-held tokens still require browser-level verification without custom JavaScript.
- **POC-only diagnostic contract:** `/bff/session` and its claim output are diagnostic scaffolding, not the public DTO contract proposed for `AuthGateway.Bff`.
- **Configuration and secrets:** development defaults and disposable client credentials are POC-only. Production startup must require explicit authority, client identity, server-side credential source, durable store and separately protected Data Protection keys.
- **Operational protections:** rate limits, login/refresh abuse controls, structured security audit events, trusted-proxy configuration, database availability/failover and observability have not been designed or validated for production.

## Verification required after this review

The workflow `.github/workflows/validate-openiddict-poc.yml` passed all jobs in run [#202](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47679101680) on exact commit `db9d666edae6a0c8700bc519cdd0449fbc6bd623`: .NET 11 build, all 26 PostgreSQL-backed protocol/security tests and Aspire container smoke. The smoke completed networked OIDC login, confirmed a second BFF container could read the same persisted session and protected ticket, initiated direct OP logout, delivered the Logout Token over HTTP and confirmed both BFF containers observed session revocation. It then killed/restarted the issuer API container after the BFF accepted the Logout Token but before the issuer persisted the outbox acknowledgement; the restarted dispatcher retried the same token after lease expiry, the BFF accepted the replay idempotently and the outbox became Delivered on attempt 2. The same smoke killed the primary BFF during the ambiguous refresh-response window, then validated lease expiry and recovery through the surviving BFF replica: the replica did not replay the consumed refresh token, invalidated the shared session and the restarted primary observed the invalidation. It also killed the primary issuer API process during the BCL acknowledgement window; the second issuer process claimed the expired lease, retried the same token and completed the shared outbox, then the primary restarted and observed the same Delivered state. Passing CI is evidence only for these automated cases; local Windows Docker/Aspire execution, real-browser Blazor verification, browser-facing authorization on an issuer replica, other crash points and arbitrary active-request failover remain reserved for the final validation stage.

## Decision boundary

This review is not approval to:

- extract or publish `AuthGateway.Bff`, `AuthGateway.Bff.EntityFrameworkCore`, `AuthGateway.Templates` or `AuthGateway.Blazor`;
- define production schema/migrations or key-management policy;
- accept the durable-session/refresh ADR;
- merge the POC or architecture branch, or deploy anything.

The POC remains an implementation experiment until the open gates and owner review are completed.
