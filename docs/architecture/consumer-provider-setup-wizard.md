# Consumer Application Provider Setup Wizard

**Status:** Decided administrative capability (owner decision 2026-12-12, item 7): the wizard saves the client's server-side provider allowlist and generates a consumer JSON snippet that only narrows presentation and never grants access. No UI or API is implemented.  
**Date:** 2026-12-05  
**Owner:** Auth-Gateway

## 1. Purpose

A developer integrating a consumer application should not need to guess provider identifiers or manually assemble the provider configuration. Auth-Gateway should provide a guided page in its administrative area where an authorized owner of a registered OIDC client can:

1. See the provider instances currently available to that client.
2. Select which providers the application should offer.
3. Save that selection as the server-side provider allowlist for the OIDC client.
4. Generate and copy a JSON configuration snippet for the consumer application.
5. See integration examples for the supported consumer technologies, beginning with Blazor.

This page is the configuration counterpart to the reusable `<AuthGateway />` component. It does not replace OIDC client registration or provider administration.

## 2. Three separate responsibilities

The design must keep these controls distinct:

1. **Global provider registry:** Auth-Gateway administrators configure, test, enable and disable provider instances.
2. **Per-client provider allowlist:** an authorized owner of a consumer OIDC client selects which globally available instances that client is permitted to use. The wizard saves this policy in Auth-Gateway.
3. **Consumer application configuration:** the generated JSON tells the consumer integration which provider keys it wants to present. This is a local preference/configuration value, not a security grant.

The effective provider set is:

```text
Globally enabled and operational provider instances
                    INTERSECT
Provider instances allowed for this OIDC client in Auth-Gateway
                    INTERSECT
Provider keys configured by the consumer application
```

Auth-Gateway enforces the first two conditions on the server. The local JSON can narrow the UI choices but cannot enable a provider or bypass the client allowlist. Any provider-selection hint received in an OIDC authorization request is revalidated against the server-side policy.

## 3. Suggested page and workflow

Suggested navigation: **Applications → [Consumer application] → Authentication providers → Setup / Generate configuration**.

### Step 1 — Select the consumer application

The developer selects an OIDC client they are authorized to manage. The page displays its trusted client name, client ID, authority/issuer and registered redirect URI information. Client secrets, if any exist for a confidential server-side client, are never included in generated browser configuration.

### Step 2 — Browse available provider instances

Show a list of provider instances with:
- display name and optional approved icon;
- stable provider-instance key;
- protocol/type;
- availability status (enabled/disabled, operational/temporarily unavailable);
- whether the instance is already allowed for this client;
- a concise note when the instance cannot currently be selected.

Only globally enabled and operational instances should be selectable for a new or updated policy. Disabled or unhealthy entries may be shown for transparency, but must not be presented as usable options. The UI must distinguish a provider protocol/type from a configured provider instance.

### Step 3 — Choose and save providers

The developer selects the provider instances the consumer application should offer. Saving updates the OIDC client's server-side allowlist through an authenticated, authorized Auth-Gateway operation. The server revalidates every selected key and rejects stale, unknown, disabled or unsupported instances. The browser selection itself is never trusted as authorization.

The page should show the effective server-side selection after saving, including when an administrator later disables a provider globally.

### Step 4 — Generate consumer configuration

The page generates a JSON snippet containing only consumer-safe settings, for example:

```json
{
  "AuthGateway": {
    "Authority": "https://auth-gateway.example.com",
    "ClientId": "rockpedia-web",
    "Providers": [
      "google",
      "microsoft-workforce"
    ]
  }
}
```

The generated provider keys must come from the selected provider instances, not from a hard-coded enum. The authority and client ID are public integration settings. Never include upstream client IDs, client secrets, API keys, access tokens, signing keys or other auth-gateway in this JSON.

The developer copies the snippet into the appropriate configuration source for the consumer app (for example, appsettings.json for a server-hosted app or a public client configuration source for Blazor WebAssembly). For a browser-delivered app, every setting is public; no secret may be placed there.

The page should offer a copy action and a clear indication of the target configuration section/key. It should also display the matching package/component example and link to the relevant integration documentation.

## 4. Provider examples in documentation

Documentation should show concrete examples while clearly distinguishing initial provider direction from future/configurable examples.

| Display name | Example stable instance key | Status in current design |
|---|---|---|
| Google | `google` | Initial provider direction; not yet implemented or live-validated in Auth-Gateway |
| GitHub | `github` | Initial provider direction; not yet implemented or live-validated in Auth-Gateway |
| Microsoft Entra ID — workforce tenant | `microsoft-workforce` | Illustrative additional OIDC instance; proposed, not yet implemented or validated |

The key identifies a configured provider **instance**, not necessarily a provider brand or protocol. A second Microsoft tenant could have a different key, and a future provider could be added without changing the Blazor component API, provided its protocol/capabilities are supported by Auth-Gateway.

Do not describe Microsoft or any other example as available in a running Auth-Gateway deployment until an administrator has configured, tested and enabled that instance. The live page must be populated from the actual provider registry and client policy, not from this documentation table.

## 5. Consumer integration examples

### Blazor

The consumer adds the proposed `AuthGateway.Blazor` package, configures the authority, client ID and selected provider keys, then places the provider-agnostic component on its login page:

```razor
<AuthGateway />
```

Illustrative JSON:

```json
{
  "AuthGateway": {
    "Authority": "https://auth-gateway.example.com",
    "ClientId": "rockpedia-web",
    "Providers": [ "google", "microsoft-workforce" ]
  }
}
```

The component dynamically discovers the providers permitted for the OIDC client, intersects them with this local list and renders the resulting options. It has no `Google`, `GitHub` or `Microsoft` boolean parameters.

### Another consumer

A different application may select GitHub and Google:

```json
{
  "AuthGateway": {
    "Authority": "https://auth-gateway.example.com",
    "ClientId": "ai-gateway-web",
    "Providers": [ "github", "google" ]
  }
}
```

The actual keys and client ID must match the values generated for that registered client. These examples are illustrative, not evidence that the clients or provider instances currently exist in production.

## 6. Security and operational requirements

- Require authenticated access and explicit permission to manage the selected OIDC client.
- A consumer's local administrator role must not automatically grant Auth-Gateway administration.
- Validate selected provider keys against the current global registry and client policy on every save.
- Keep global provider administration separate from consumer-client provider selection.
- Do not return provider secrets or sensitive upstream configuration to the browser.
- Do not include secrets in generated JSON, logs, telemetry or copyable snippets.
- Treat provider keys as stable identifiers; renaming a display name must not silently change the key.
- If a provider is disabled after configuration, Auth-Gateway must stop offering it even if the consumer JSON still contains its key.
- Audit who changed the client allowlist, what changed and when.
- The page is a developer convenience, not a substitute for OIDC protocol validation or server-side authorization.

## 7. Open design details

- Whether the page is part of the Auth-Gateway admin console or a separate developer portal area.
- Exact ownership/permission model for consumer OIDC client registrations.
- Whether selection is saved immediately or through an explicit review/save step.
- Whether generated snippets include optional scopes, callback paths or only the minimal provider selection.
- Whether the page can generate examples for non-Blazor frameworks in the first release.
- Whether configuration can be downloaded as a file in addition to copy-to-clipboard.

## 8. Acceptance criteria

- An authorized consumer-client owner can view provider instances actually available to their OIDC client.
- The page clearly distinguishes initial examples, configured instances, disabled instances and unavailable instances.
- The owner can select and save the client's server-side provider allowlist.
- The page generates valid JSON using the exact stable keys selected for that client.
- The JSON contains no secrets or private upstream provider configuration.
- The Blazor example uses `<AuthGateway />` without provider-specific parameters.
- A new supported provider instance appears in the wizard without a AuthGateway.Blazor package update.
- A browser-supplied or stale provider key cannot expand the server-side client allowlist.
- Documentation examples are clearly labelled as illustrative until the corresponding provider instance is configured and validated.

No UI, API, configuration generator or persistence schema is implemented by this decision, and no implementation is authorized.
