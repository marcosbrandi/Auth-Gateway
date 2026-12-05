# Reusable Blazor Login Component

**Status:** Proposed architecture and package contract  
**Date:** 2026-12-05  
**Owner:** Credentials  
**Applies to:** Blazor applications consuming Credentials

## 1. Goal

Credentials should publish a reusable Blazor component so any consuming Blazor application can provide a consistent sign-in entry point without implementing provider-specific UI or authentication flows.

Illustrative consumer markup:

```razor
<Credentials />
```

The proposed public component has no provider-specific parameters. Its configuration is resolved through the consumer application's Credentials client options and dependency injection.

This component is complementary to the Credentials-hosted login page. Both use the same OIDC authorization server, client registration and provider policy.

## 2. Delivery model

**Recommendation:** publish a versioned Razor Class Library (RCL) as a NuGet package owned by the Credentials repository, provisionally named `Credentials.Blazor`.

The package should:
- contain Razor components, styles and .NET code only;
- be usable by supported Blazor hosting models (initially Blazor WebAssembly and Blazor Server, subject to tested compatibility);
- avoid references to Rockpedia, AI-Gateway or consumer domain models;
- avoid requiring consumers to copy source files;
- follow semantic versioning and publish release notes;
- expose a small, documented public API.

Do not make this a project-specific shared UI library inside Rockpedia. It belongs to Credentials because it is a reusable identity integration surface.

## 3. Component responsibility

The component is a **sign-in UI and OIDC flow initiator**, not an authentication server and not an upstream provider SDK.

It may:
- render the enabled provider choices in the consuming application's page;
- provide localized labels, accessible buttons and loading/error states;
- initiate the standard OIDC Authorization Code flow with PKCE;
- redirect to Credentials for authorization and upstream authentication;
- expose callbacks/events for presentation-level outcomes where this can be done safely.

It must not:
- collect Google/GitHub passwords or provider credentials;
- call Google/GitHub authorization endpoints directly;
- contain provider client secrets;
- issue, validate or sign Credentials tokens;
- replace the Credentials OIDC authorization endpoint;
- decide consumer roles, permissions or account ownership;
- bypass OIDC state, nonce, PKCE, redirect URI or client validation;
- store long-lived tokens in browser localStorage.

After the user chooses a provider, the component initiates the registered OIDC authorization request. Credentials performs the actual provider authentication and issues the authorization code only after validating the OIDC transaction.

## 4. Dynamic provider discovery and enforcement

The public component must not expose provider-specific parameters or a compile-time provider enumeration. In particular, do not add properties such as `Google`, `GitHub`, `Microsoft` or a fixed provider list. The same compiled package must work when an administrator adds a new provider instance after the consumer application has been deployed.

The component obtains the provider choices dynamically from Credentials for its registered OIDC client. The response contains only safe presentation metadata (for example, stable provider-instance identifier, display name and optional approved icon reference); it must never contain upstream client IDs, secrets, tokens or internal endpoint configuration.

The consuming application **does choose which providers it wants to use**, but this is a client-registration setting, not a provider-specific component parameter. The application owner selects provider instances for its OIDC client in Credentials' client configuration/administration surface. For example, Rockpedia may allow Google and Microsoft, while another application allows GitHub and Microsoft. Credentials stores and enforces that per-client selection.

The effective list is the intersection of globally enabled/available provider instances and the provider instances selected for the requesting OIDC client. The component discovers that list at runtime using the registered client context. It has no `Google`, `GitHub`, `Microsoft` parameters and no consumer-side provider list in Razor markup. The client owner can change the provider selection centrally without changing component code or publishing a new package. The component may support presentation customization (CSS, localization and accessible labels), but presentation customization cannot add or authorize providers.

When a user selects a returned provider, the component starts the normal OIDC Authorization Code + PKCE request with a provider-selection hint. Credentials binds that hint to the validated authorization transaction and rechecks the current global and per-client policy before redirecting upstream. The hint is never an authorization grant; tampering, stale identifiers or a provider disabled after discovery must be rejected safely.

A newly configured provider that uses an already-supported protocol becomes available to the component through this discovery response without a package update or consumer redeployment.

## 5. OIDC client configuration

The component resolves the registered consumer configuration through dependency injection/options; the provider list is fetched dynamically at runtime. At minimum, integration requires:
- Credentials authority/issuer URL;
- registered OIDC client identifier (public identifier for a browser client; never a secret);
- exact registered redirect URI;
- requested scopes;
- a validated post-login navigation strategy.

Do not accept an arbitrary return URL as a trusted redirect. The OIDC redirect URI must be registered and validated by Credentials. Any final in-app return path must be validated locally against allowed application-relative paths.

For server-rendered/BFF integrations, use a separate integration mode or server-side package/extension. Do not expose confidential client credentials to a browser component.

## 6. Two supported experiences

### A. Embedded Blazor component

The consumer places the reusable component in its own login page. The component presents provider buttons and initiates the OIDC flow.

This is the desired experience represented by the sample markup. It is not an iframe and does not embed the Credentials-hosted page.

### B. Credentials-hosted login page

The consumer redirects to the standard Credentials authorization endpoint without rendering the component. Credentials displays the central hosted login page using the same client provider policy.

Both experiences converge on the same authorization, provider federation, callback validation and token issuance logic.

## 7. Authentication and security model

- Authorization Code + PKCE is the only initial browser authorization flow.
- The client identifier is public; no client secret in WASM or downloadable assets.
- Exact redirect URI registration, state, nonce and PKCE validation are mandatory.
- Credentials remains authoritative for client/provider policy and account status.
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

- `Credentials.Blazor` — Razor Class Library with the public login component and presentation assets.
- Optional future `Credentials.Client` — protocol/client abstractions if a stable .NET-only integration API is justified.
- Optional future server-side integration package for BFF consumers.

Do not create multiple packages before real reuse needs justify them. The first RCL should have a narrow dependency surface and should not pull in a UI framework such as MudBlazor. Consumers should be able to style the component or adapt its presentation without inheriting a specific component library.

## 10. Open decisions and implementation gates

| ID | Decision | Recommendation | Status |
|---|---|---|---|
| BLAZOR-01 | Distribution | NuGet Razor Class Library owned by Credentials | Proposed |
| BLAZOR-02 | Public component | `<Credentials />` with no provider-specific parameters | Proposed |
| BLAZOR-03 | Provider discovery | Runtime list from Credentials, based on consumer-selected client policy; no fixed provider flags | Required invariant |
| BLAZOR-04 | Initial providers | Google/GitHub are initial data/configuration, not component API constants | Proposed |
| BLAZOR-05 | Hosting compatibility | Verify WASM and Server separately | Open |
| BLAZOR-06 | OIDC implementation | Standards-compliant Authorization Code + PKCE; no JS by default | Required constraint |
| BLAZOR-07 | BFF consumers | Separate server-side integration; do not expose confidential credentials to component | Proposed |
| BLAZOR-08 | Styling | Framework-neutral baseline, consumer-overridable | Proposed |
| BLAZOR-09 | Package versioning | Semantic versioning and compatibility matrix | Proposed |

Before implementation:
1. Approve the RCL/NuGet distribution and public API.
2. Resolve browser client versus BFF flow for each supported hosting model.
3. Select and test a .NET OIDC client library against the no-JavaScript requirement.
4. Define client configuration and safe return navigation.
5. Verify consumer-selected client policy, runtime discovery and provider-selection hints cannot override server-side global/provider constraints.
6. Add component tests, protocol/security tests and a sample consumer app.
7. Publish no package until a working sample is validated.

No component, NuGet package, OIDC client dependency or application code is created by this proposal.
