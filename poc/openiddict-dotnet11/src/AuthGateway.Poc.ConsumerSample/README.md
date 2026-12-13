# Compiled consumer sample (isolated POC)

Owner-authorized on 2026-12-12 to close item 10's dependency on a compiled
consumer sample. This project is disposable POC code on the
`poc/consumer-sample` branch: it is not product code, publishes no package,
creates no production schema, and must not be exposed beyond localhost.

It reuses the POC issuer through configuration (`Oidc:Authority`, default
`http://localhost:7001/` in Development) and exercises the candidate BFF
API shape from principles 10A-10F:

- `builder.AddAuthGatewayBff(options)` with fail-closed options; the
  environment is derived from the host (`IHostEnvironment`), never passed
  as a consumer-supplied flag. Hooks are registered explicitly via
  `AddLocalIdentityProvisioner<T>()`, `AddAccountLinkingService<T>()`, or
  `AddAuthGatewayBffHooks<T>()` when one class implements both (shared
  instance). `LocalUserId` is an opaque consumer-owned string, denial is a
  closed `LocalIdentityDenial` enum plus optional detail, and the external
  identity carries no email. `ClientSecret` stays for now; a
  credential-provider abstraction is a recorded evolution.
- Provisioning runs in `OnTokenValidated`, after OIDC validation and before
  any ticket/cookie: denial fails the sign-in with no local session.
- Explicit linking starts at `POST /bff/link/start` (authenticated +
  antiforgery), re-authenticates with `prompt=login`, and completes in
  `OnTicketReceived` before cookie sign-in, preserving the original
  consumer-local session and issuing no new cookie for the linked identity.
  Transactions are one-time, expiring, hash-stored, and bound to the current
  local user + OP session (`SessionId`); replay/mismatch/expiry fail closed.
  `BeginAsync` returns expiry only: the transaction token is internal to the
  BFF flow and never exposed to the consumer. Session refresh does not
  request offline access by default: `offline_access` is a sensitive scope
  available only to a client credentialed for it on the issuer side, with
  explicit consent (item 4), so it is absent from the default scope set.
- Email never links accounts: the external identity has no email field, an
  unknown identity provisions its own local user, and attaching another
  identity to an existing user requires the explicit linking flow
  (`LocalIdentityDenial.ExplicitLinkRequired` is available to consumers
  whose policy denies instead of provisioning).
- Browser endpoints: `/bff/login`, `/bff/browser/session` (minimal DTO:
  `Authenticated` + `LocalUserId` only; no display name, tokens, raw claims,
  roles or permissions), `/bff/csrf`, `/bff/logout`,
  `/bff/link/start`, `/bff/link/result`.

Candidate signatures live in `BffCandidateApi.cs` under the
`AuthGateway.Bff.Sample` namespace and are **not frozen** until the owner
approves them. Hook semantics are covered by
`tests/AuthGateway.Poc.Tests/ConsumerSampleHookTests.cs`.

Known limitations: in-memory consumer store, no durable BFF session store,
no Blazor client in this sample host, and no browser test yet. The POC
workflow triggers only on pushes to `poc/openiddict-dotnet11`, so this
branch produces no CI run by itself; the sample project sits under `src/`
and its tests in the existing protocol-test project so both compile and run
if/when this branch is merged into `poc/openiddict-dotnet11`.
