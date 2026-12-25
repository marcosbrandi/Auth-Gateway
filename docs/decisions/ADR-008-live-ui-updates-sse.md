# ADR-008: Server-to-browser live updates with Server-Sent Events

- Status: Accepted
- Date: 2026-12-25
- Scope: Auth-Gateway UI and server-to-browser live-update behavior
- Decision source: Ecosystem-wide owner decision recorded in [Rockpedia ADR-006](https://github.com/marcosbrandi/Rockpedia/blob/517d04823e95cb273717c06bc1007176239eee6d/docs/decisions/ADR-006-live-ui-updates-sse.md)

## Context

Auth-Gateway owns central identity, OIDC issuance, provider administration and reusable consumer BFF capabilities. Its browser-facing surfaces include hosted authentication and administrative experiences. A future UI feature may need one-way server-to-browser updates, but no such feature is required by this decision.

The Rockpedia ecosystem has explicitly selected SSE as its exclusive live-update transport because it must remain compatible with broadly available, low-cost hosting infrastructure. SignalR is rejected and is not an approved fallback.

## Decision

**Use Server-Sent Events (SSE) exclusively for server-to-browser live updates in Auth-Gateway. Use HTTP for client-to-server commands and authoritative reads.**

1. SSE is a notification/invalidation channel, not a replacement for OIDC, OAuth, BFF, REST or other HTTP contracts.
2. Keep commands and authoritative reads on authenticated HTTP endpoints.
3. Send only the minimum event data needed by the browser. Never send access tokens, refresh tokens, authorization codes, client secrets, session handles, antiforgery tokens or other credentials through SSE.
4. Authenticate and authorize each stream independently. Scope account-, client- or administrator-specific events to the validated principal and its permissions; do not infer authorization from the page that opened the stream.
5. Reconnect by refreshing authoritative state through HTTP. Do not promise replay unless a future feature explicitly designs and validates durable event replay.
6. Bound subscriber queues, coalesce replaceable invalidations, emit heartbeats and configure reverse proxies to flush SSE responses without buffering.
7. Use the .NET streaming APIs available to the consuming Blazor client; do not introduce custom JavaScript when a supported .NET implementation is practical.
8. Do not add or retain SignalR hubs, client packages, negotiation endpoints, backplanes, adapters, fallback or rollback paths.
9. This decision does not require adding an SSE endpoint where no live-update requirement exists. A future feature must justify its event contract, authorization scope, lifecycle, resource bounds and validation.

## Consequences

- New one-way live-update requirements use SSE + HTTP.
- Existing OIDC and BFF request/response flows remain HTTP-based and are not converted into event streams.
- SSE connection lifecycle and authorization become explicit operational responsibilities whenever a stream is introduced.
- No code migration is implied by this documentation-only adoption.

## Current implementation assessment

A default-branch code search for `SignalR` returned no matches on `master` at `979ea8ace769198ea5ef0eb4dd43a1aa72824cd7`. This is evidence only for the searched default-branch code, not a claim about every historical or open branch.

No SSE endpoint or live-update feature is introduced by this ADR. Adoption is architectural; implementation remains feature-driven.
