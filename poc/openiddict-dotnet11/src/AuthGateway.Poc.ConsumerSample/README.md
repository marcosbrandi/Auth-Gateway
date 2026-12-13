# Compiled consumer sample (isolated POC)

Owner-authorized on 2026-12-12 to close item 10's dependency on a compiled
consumer sample. This project is disposable POC code on the
`poc/consumer-sample` branch: it is not product code, publishes no package,
creates no production schema, and must not be exposed beyond localhost.

It reuses the POC issuer through configuration (`Oidc:Authority`, default
`http://localhost:7001/` in Development) and exercises the candidate BFF
API shape from principles 10A-10F:

- `AddAuthGatewayBff(options, isDevelopment)` with fail-closed options;
  the consumer registers `ILocalIdentityProvisioner` and
  `IAccountLinkingService` with its own lifetimes.
- Provisioning runs in `OnTokenValidated`, after OIDC validation and before
  any ticket/cookie: denial fails the sign-in with no local session.
- Explicit linking starts at `POST /bff/link/start` (authenticated +
  antiforgery), re-authenticates with `prompt=login`, and completes in
  `OnTicketReceived` before cookie sign-in, preserving the original
  consumer-local session and issuing no new cookie for the linked identity.
  Transactions are one-time, expiring, hash-stored, and bound to the current
  local user + OP session; replay/mismatch/expiry fail closed.
- Email equality never links accounts: an unknown identity whose email
  matches an existing local user is denied with `explicit-link-required`.
- Browser endpoints: `/bff/login`, `/bff/browser/session` (minimal DTO: no
  tokens, raw claims, roles or permissions), `/bff/csrf`, `/bff/logout`,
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
