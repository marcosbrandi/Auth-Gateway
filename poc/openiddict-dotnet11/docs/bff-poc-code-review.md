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
- **Crash/failover evidence:** current multi-host tests use independent `WebApplicationFactory` hosts in one OS process. They do not prove recovery after killing a process during an in-flight token request or after the upstream issuer rotates a token.
- **Cross-client isolation:** an integration scenario presents one consumer's cookie to a BFF host configured for a different client ID while both hosts share the disposable session database and Data Protection key ring. It asserts the foreign host rejects the ticket without revoking or mutating the owning client's session. This scenario passed in CI #112; broader issuer grant-family isolation remains a separate required test.
- **Logout protocols:** RP-Initiated Logout is now implemented and end-to-end CI-validated in workflow [#125](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47575150381), including local-first session revocation, registered post-logout callback, OIDC state handling and signed-out return. OIDC Back-Channel Logout remains unimplemented. No issuer refresh-token revocation on local logout is implemented.
- **Browser integration:** no complete Blazor WebAssembly browser flow has been exercised. The same-origin BFF endpoints, browser credential behavior, antiforgery contract and absence of browser-held tokens still require browser-level verification without custom JavaScript.
- **POC-only diagnostic contract:** `/bff/session` and its claim output are diagnostic scaffolding, not the public DTO contract proposed for `AuthGateway.Bff`.
- **Configuration and secrets:** development defaults and disposable client credentials are POC-only. Production startup must require explicit authority, client identity, server-side credential source, durable store and separately protected Data Protection keys.
- **Operational protections:** rate limits, login/refresh abuse controls, structured security audit events, trusted-proxy configuration, database availability/failover and observability have not been designed or validated for production.

## Verification required after this review

The workflow `.github/workflows/validate-openiddict-poc.yml` passed on commit `a3e37700d02ba263ed91840b5d8f81c63b8bb997` in run [#125](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47575150381), including the .NET 11 AppHost build, API/BFF Docker builds, PostgreSQL-backed protocol/security tests (including RP-Initiated Logout) and Aspire container smoke test. Passing CI is evidence only for the automated cases; local Docker/Aspire execution, browser verification and OS-process crash testing remain reserved for the final validation stage.

## Decision boundary

This review is not approval to:

- extract or publish `AuthGateway.Bff`, `AuthGateway.Bff.EntityFrameworkCore`, `AuthGateway.Templates` or `AuthGateway.Blazor`;
- define production schema/migrations or key-management policy;
- accept the durable-session/refresh ADR;
- merge the POC or architecture branch, or deploy anything.

The POC remains an implementation experiment until the open gates and owner review are completed.
