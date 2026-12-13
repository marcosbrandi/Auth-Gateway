# Blazor WebAssembly integration with the consumer BFF

**Status:** Topology principles decided by the owner on 2026-12-12 (item 10E: same-origin baseline, no custom JavaScript, CSRF token in memory only; same-site sibling subdomains only later with exact CORS and browser tests; cross-site third-party cookies out); exact API remains Proposed pending the compiled consumer sample and browser tests.  
**Runtime baseline:** .NET 11 stable / ASP.NET Core 11.  
**Constraint:** No custom JavaScript. Use supported Blazor WebAssembly HTTP APIs and browser navigation.

## 1. Owner-decided baseline (10E)

Same-origin is the decided baseline:

- Blazor WebAssembly static assets are served by the same consumer host that exposes the BFF routes.
- The browser calls relative same-origin paths such as `/bff/session`, `/bff/csrf` and consumer-owned API endpoints.
- The BFF is the confidential OIDC client. It alone handles discovery, Authorization Code + PKCE, token exchange, token storage and refresh.
- The browser receives only an opaque HttpOnly session cookie and a short-lived antiforgery request token held in application memory.
- No access token, refresh token, ID Token, authorization code or client secret is delivered to the WASM runtime.

Same-origin is the baseline, not a hosting decision for HML/PRD. A same-site sibling-subdomain arrangement comes only later, with exact credentialed CORS and browser testing. Cross-site third-party-cookie hosting is out (owner decision 10E).

## 2. Supported .NET browser credential API

Blazor WebAssembly uses the browser Fetch API for client-side HTTP. The supported .NET API is `HttpRequestMessage.SetBrowserRequestCredentials(BrowserRequestCredentials.Include)` from `Microsoft.AspNetCore.Components.WebAssembly.Http`. It does not require application-authored JavaScript.

For cookie-authenticated requests, a small `DelegatingHandler` can set the credentials mode and a non-simple marker header:

```csharp
using Microsoft.AspNetCore.Components.WebAssembly.Http;

public sealed class BffCookieHandler : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        request.SetBrowserRequestCredentials(BrowserRequestCredentials.Include);
        request.Headers.TryAddWithoutValidation("X-Requested-With", "XMLHttpRequest");

        return base.SendAsync(request, cancellationToken);
    }
}
```

Register it on the dedicated same-origin BFF `HttpClient`. The handler does not add a bearer token and does not make a request authenticated by itself; the browser sends the cookie and the BFF validates the server-side session.

Microsoft's .NET 11 guidance documents this cookie-based Blazor WebAssembly pattern and the `SetBrowserRequestCredentials` API:
- [Call a web API from an ASP.NET Core Blazor app (.NET 11)](https://learn.microsoft.com/aspnet/core/blazor/call-web-api?view=aspnetcore-11.0)
- [Blazor WebAssembly HTTP namespace](https://learn.microsoft.com/dotnet/api/microsoft.aspnetcore.components.webassembly.http?view=aspnetcore-11.0)

## 3. Login and session bootstrap

1. The UI performs a full browser navigation to the fixed same-origin `/bff/login` route. Do not initiate the OIDC redirect by using `HttpClient`; browser navigation is the protocol interaction.
2. The BFF challenges the configured OIDC handler. It owns state, nonce, PKCE verifier, callback and token exchange.
3. The issuer redirects to the registered BFF callback. The BFF validates the OIDC response and creates the server-side session.
4. The browser returns to a fixed local path; the browser cookie is opaque, Secure in HTTPS environments, HttpOnly, host-only and configured with an explicit SameSite policy.
5. The UI calls `GET /bff/session` and uses only the minimal session DTO to render signed-in/signed-out state.

The session DTO is a UI hint, not an authorization decision. Consumer APIs and BFF endpoints must authorize every operation on the server.

## 4. Antiforgery contract

Cookie authentication is ambient browser authority, so every unsafe BFF/consumer operation requires antiforgery validation.

- After login/bootstrap, the UI calls `GET /bff/csrf` using the cookie-authenticated client.
- The response contains a request token. Keep it in memory only; do not put it in localStorage, sessionStorage, URLs or logs.
- Every POST/PUT/PATCH/DELETE request sends that token in the configured header (the POC uses `X-CSRF-TOKEN`).
- The server validates the antiforgery token and the cookie pair before processing the operation.
- Refresh the request token after a full login or when the server rejects it as expired/invalid.
- GET/HEAD/OPTIONS routes must not mutate application state.

The `X-Requested-With` marker is defense in depth and may be part of a cross-origin CORS policy; it is not a replacement for the framework antiforgery token.

## 5. Logout and browser navigation

Local logout is an unsafe POST with the antiforgery header. The BFF revokes the local session and clears its cookie.

For future RP-Initiated Logout, the POST response should return a server-generated, allowlisted navigation target (or a dedicated navigation result) after local revocation. The Blazor UI then performs a full browser navigation to that target using `NavigationManager`. Do not use a cross-origin OP redirect as an `HttpClient` fetch result and do not accept arbitrary redirect URLs from the browser.

Back-Channel Logout is server-to-server and must not depend on a browser or Blazor component being active. See [BFF Logout Protocol Integration](bff-logout-protocol-integration.md).

## 6. Same-site extension (later only, owner decision 10E)

If the frontend and BFF later use sibling subdomains:

- Set `BrowserRequestCredentials.Include` for browser requests.
- Configure CORS with the exact allowed frontend origin; never combine credentials with wildcard origins.
- Keep the BFF cookie host-only on the BFF host. Do not widen the cookie Domain attribute to the parent domain.
- Require antiforgery validation for every unsafe method; a custom request header and strict CORS are additional controls.
- Validate callback/correlation cookie behavior independently.
- Treat every sibling subdomain and DNS record as part of the same-site security boundary.

Do not use cross-site third-party cookies as the basis for the BFF session model.

## 7. Required browser tests

The integration is not complete until real browser automation verifies:

1. Anonymous browser navigates to login and completes OIDC callback.
2. Browser receives only the opaque BFF cookie; token values never appear in cookies, browser storage, response DTOs, URLs or console/network diagnostics.
3. Session endpoint returns the minimal DTO and returns anonymous after local logout.
4. Cookie is sent on same-origin requests without custom JavaScript.
5. Every unsafe operation rejects missing/invalid antiforgery token and accepts a valid token.
6. Refresh is performed server-side; only the opaque cookie is renewed.
7. Browser refresh/reload preserves the session through durable ticket storage.
8. A revoked or expired server-side session is rejected even if the browser still holds a stale cookie.
9. RP-Initiated Logout uses full browser navigation and validates one-time state.
10. Browser back/forward cache or a stale Blazor UI cannot restore authorization after logout.
11. The same tests run against supported Chromium and Firefox/WebKit engines if those are in the consumer's browser support matrix.
12. The app works with strict browser privacy settings and does not rely on third-party cookies.

The first automation harness may use Playwright for .NET; it must remain test tooling and must not add application-authored JavaScript. If a required behavior cannot be validated with supported .NET browser APIs, stop and document the limitation instead of introducing custom JavaScript.

## 8. Approval boundary

This record decides the topology principles (10E) only. It does not approve a hosting domain, cookie defaults, exact public BFF API signatures, package publication, a compiled sample or production implementation. Browser-test evidence must be reviewed before extracting `AuthGateway.Bff` or `AuthGateway.Templates`.
