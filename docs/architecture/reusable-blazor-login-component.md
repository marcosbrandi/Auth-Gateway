# Reusable Blazor Login Component

**Status:** Decided (owner decisions 2026-12-12 item 7 and 2027-01-01, DEC-145/DEC-146): Auth-Gateway provides the Blazor login component in the MudBlazor pattern and consumers only use it. The component is Blazor WebAssembly-compatible; Blazor Server and SignalR are not used in the ecosystem (SignalR was discarded for hosting reasons), and live UI updates use SSE (DEC-137). The component only presents and initiates the hosted flow, with no provider-specific parameters; hosted login remains the default. Package distribution/API contract remains Proposed below. Not implemented.  
**Date:** 2026-12-05  
**Owner:** Auth-Gateway  
**Applies to:** Blazor applications consuming Auth-Gateway

## 1. Goal

Auth-Gateway provides a reusable Blazor component, built in the ecosystem MudBlazor pattern, so any consuming Blazor application only uses it for a consistent sign-in entry point without implementing its own login UI, provider-specific UI or authentication flows.

Illustrative consumer markup:

```razor
<AuthGateway />
```

The proposed public component has no provider-specific parameters. Its configuration is resolved through the consumer application's Auth-Gateway client options and dependency injection.

This component is complementary to the Auth-Gateway-hosted login page. Both use the same OIDC authorization server, client registration and provider policy.

## 2. Delivery model

**Recommendation:** publish a versioned Razor Class Library (RCL) as a NuGet package owned by the Auth-Gateway repository, provisionally named `AuthGateway.Blazor`.

The package should:
- contain Razor components, styles and .NET code only;
- be Blazor WebAssembly-compatible, with no Blazor Server or SignalR dependency; any live UI update uses SSE, per DEC-137;
- avoid references to Rockpedia, AI-Gateway or consumer domain models;
- avoid requiring consumers to copy source files;
- follow semantic versioning and publish release notes;
- expose a small, documented public API.

Do not make this a project-specific shared UI library inside Rockpedia. It belongs to Auth-Gateway because it is a reusable identity integration surface.

## 3. Component responsibility

The component is a **sign-in UI and OIDC flow initiator**, not an authentication server and not an upstream provider SDK.

It may:
- render the enabled provider choices in the consuming application's page;
- provide localized labels, accessible buttons and loading/error states;
- initiate the standard OIDC Authorization Code flow with PKCE;
- redirect to Auth-Gateway for authorization and upstream authentication;
- expose callbacks/events for presentation-level outcomes where this can be done safely.

It must not:
- collect Google/GitHub passwords or provider credentials;
- call Google/GitHub authorization endpoints directly;
- contain provider client secrets;
- issue, validate or sign Auth-Gateway tokens;
- replace the Auth-Gateway OIDC authorization endpoint;
- decide consumer roles, permissions or account ownership;
- bypass OIDC state, nonce, PKCE, redirect URI or client validation;
- store long-lived tokens in browser localStorage.

After the user chooses a provider, the component initiates the registered OIDC authorization request. Auth-Gateway performs the actual provider authentication and issues the authorization code only after validating the OIDC transaction.

## 4. Dynamic provider discovery and enforcement

The public component must not expose provider-specific parameters or a compile-time provider enumeration. In particular, do not add properties such as `Google`, `GitHub`, `Microsoft` or a fixed provider list. The same compiled package must work when an administrator adds a new provider instance after the consumer application has been deployed.

The component obtains the provider choices dynamically from Auth-Gateway for its registered OIDC client. The response contains only safe presentation metadata (for example, stable provider-instance identifier, display name and optional approved icon reference); it must never contain upstream client IDs, secrets, tokens or internal endpoint configuration.

The consuming application chooses its preferred providers in its own configuration, using stable provider-instance keys rather than provider-specific component parameters. For example:

```json
{
  "AuthGateway": {
    "Authority": "https://auth-gateway.example.com",
    "ClientId": "rockpedia-web",
    "Providers": [ "google", "microsoft" ]
  }
}
```

A different application may configure `[ "github", "google" ]`. A future configured Microsoft Entra tenant could use an instance key such as `microsoft-workforce`. These are illustrative stable instance keys, not a promise that those instances are currently live. The identifiers are values returned by Auth-Gateway' provider-discovery endpoint; they are not a compile-time enum or a list of built-in provider types. The same application can change this list through configuration without changing its Razor markup or rebuilding the RCL.

At runtime, the component retrieves the provider instances available to the registered OIDC client and intersects that response with the consumer's configured `Providers` list. It displays only the intersection. If a configured key is no longer available, it is not displayed and the integration should report a diagnostic rather than silently substituting another provider.

There are two different controls here: the consumer's `Providers` list expresses its desired subset; Auth-Gateway' per-client allowlist is the server-side maximum permission. The effective set is the intersection of globally enabled/available providers, the Auth-Gateway client allowlist and the consumer's configured list. The consumer can narrow the options, but cannot use its configuration to add a provider that Auth-Gateway has not enabled for that client. The same compiled package works when a new provider is registered; the consumer only needs to add the new returned key to its configuration if it wants to offer it.

When a user selects a returned provider, the component starts the normal OIDC Authorization Code + PKCE request with a provider-selection hint. Auth-Gateway binds that hint to the validated authorization transaction and rechecks the current global and per-client policy before redirecting upstream. The hint is never an authorization grant; tampering, stale identifiers or a provider disabled after discovery must be rejected safely.

A newly configured provider that uses an already-supported protocol becomes available to the component through this discovery response without a package update or consumer redeployment.

The proposed [Consumer Application Provider Setup Wizard](consumer-provider-setup-wizard.md) helps the authorized client owner select the server-side provider allowlist and generates the corresponding consumer JSON. Its provider keys are stable configured instance identifiers, not component parameters or a compile-time enum.

## 5. OIDC client configuration

The component resolves the registered consumer configuration through dependency injection/options. At minimum, integration requires:
- Auth-Gateway authority/issuer URL;
- registered OIDC client identifier (public identifier for a browser client; never a secret);
- exact registered redirect URI;
- requested scopes;
- an optional/required consumer-selected list of provider-instance keys, depending on the chosen package defaults;
- a validated post-login navigation strategy.

Do not accept an arbitrary return URL as a trusted redirect. The OIDC redirect URI must be registered and validated by Auth-Gateway. Any final in-app return path must be validated locally against allowed application-relative paths.

For server-rendered/BFF integrations, use a separate integration mode or server-side package/extension. Do not expose confidential client auth-gateway to a browser component.

## 6. Two supported experiences

### A. Embedded Blazor component

The consumer places the reusable component in its own login page. The component presents provider buttons and initiates the OIDC flow.

This is the desired experience represented by the sample markup. It is not an iframe and does not embed the Auth-Gateway-hosted page.

### B. Auth-Gateway-hosted login page

The consumer redirects to the standard Auth-Gateway authorization endpoint without rendering the component. Auth-Gateway displays the central hosted login page using the same client provider policy.

Both experiences converge on the same authorization, provider federation, callback validation and token issuance logic.

## 7. Authentication and security model

- Authorization Code + PKCE is the only initial browser authorization flow.
- The client identifier is public; no client secret in WASM or downloadable assets.
- Exact redirect URI registration, state, nonce and PKCE validation are mandatory.
- Auth-Gateway remains authoritative for client/provider policy and account status.
- API token validation and consumer-side authorization remain server responsibilities.
- Do not infer a user's local role from provider claims or component state.
- Avoid account-existence disclosure in component errors.
- A provider being hidden in the UI is not an authorization control.
- For BFF consumers, prefer a server-side integration that keeps tokens server-side; do not force a browser token flow just to reuse the visual component.
- The hosted login and embedded component are alternative presentation entry points, not different identity systems.

## 8. No-JavaScript constraint

The package must follow the project's strict no-JavaScript policy:
- no custom JavaScript;
- no JavaScript-based storage or DOM manipulation;
- inspect every OIDC/client dependency for transitive JS interop;
- do not claim zero-JS compatibility until verified against the exact package version and target hosting model.

If the only viable standards-compliant OIDC library requires JS interop, stop and document the precise limitation, alternatives and smallest possible exception for explicit owner approval. Do not silently introduce JS.

## 9. Proposed package structure

Initial proposal:

- `AuthGateway.Blazor` — Razor Class Library with the public login component and presentation assets.
- Optional future `Auth-Gateway.Client` — protocol/client abstractions if a stable .NET-only integration API is justified.
- Optional future server-side integration package for BFF consumers.

Do not create multiple packages before real reuse needs justify them. The first RCL follows the ecosystem MudBlazor pattern (owner decision 2027-01-01, DEC-145), superseding the earlier framework-neutral styling direction; consumers use the component as provided instead of restyling or rebuilding login UI.

## 10. Open decisions and implementation gates

| ID | Decision | Recommendation | Status |
|---|---|---|---|
| BLAZOR-01 | Distribution | NuGet Razor Class Library owned by Auth-Gateway | Proposed |
| BLAZOR-02 | Public component | `<AuthGateway />` with no provider-specific parameters; only presents/initiates the flow | Decided (2026-12-12) |
| BLAZOR-03 | Provider discovery | Runtime discovery intersected with consumer-configured provider keys and server-side client allowlist | Required invariant |
| BLAZOR-04 | Enabled providers | No provider set is fixed; enabled providers are usage/configuration data, never component API constants | Decided (2026-12-12) |
| BLAZOR-05 | Hosting compatibility | Verify WASM and Server separately | Open |
| BLAZOR-06 | OIDC implementation | Standards-compliant Authorization Code + PKCE; no JS by default | Required constraint |
| BLAZOR-07 | BFF consumers | Separate server-side integration; do not expose confidential auth-gateway to component | Proposed |
| BLAZOR-08 | Styling | MudBlazor pattern, provided by Auth-Gateway; consumers only use it | Decided (2027-01-01, DEC-145) |
| BLAZOR-09 | Package versioning | Semantic versioning and compatibility matrix | Proposed |

Before implementation:
1. Approve the RCL/NuGet distribution and public API.
2. Resolve browser client versus BFF flow for each supported hosting model.
3. Select and test a .NET OIDC client library against the no-JavaScript requirement.
4. Define client configuration and safe return navigation.
5. Verify consumer-configured provider keys and authorization-request hints can narrow, but never expand, the server-side client allowlist.
6. Add component tests, protocol/security tests and a sample consumer app.
7. Publish no package until a working sample is validated.

No component, NuGet package, OIDC client dependency or application code is created by this decision, and no implementation is authorized.
