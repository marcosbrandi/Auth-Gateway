# BFF readiness and safe observability

## Readiness check

The BFF package exposes an opt-in readiness check. Consumers register it after the BFF session-store adapter:

```csharp
builder.Services.AddAuthGatewayBffEntityFrameworkCore(
    options => options.UseNpgsql(connectionString));

builder.Services.AddAuthGatewayBffReadinessChecks();
```

The registration adds a health check named `authgateway-bff-session-store`, tagged `ready`. It does not map an HTTP endpoint or expose a route. The consumer owns endpoint mapping, authorization/network exposure, probe cadence and orchestration policy. A typical consumer maps only checks tagged `ready` to its readiness endpoint and keeps liveness separate.

For the EF adapter, the probe:
1. verifies the configured database can be reached;
2. performs a minimal query against `bff_sessions` to verify the required session table is present and queryable;
3. reads no ticket payload, session handle, user identifier or token.

The Development/test in-memory store reports healthy when its probe is registered. A missing or ambiguous probe registration fails closed. Provider exceptions are intentionally not attached to the health result because they may disclose server, schema or connection details. The public description is a fixed generic status.

The probe is an availability/readiness signal, not a schema migration tool. Consumers must provision the required schema/indexes before routing traffic. It does not verify every optional BFF table, the issuer's availability, Data Protection certificate validity, external dependencies or end-to-end authentication.

## Tracing and metrics

The BFF emits:
- `ActivitySource`: `AuthGateway.Bff`;
- `Meter`: `AuthGateway.Bff`;
- counter: `authgateway.bff.access_token.requests`.

The access-token operation activity and counter intentionally carry no tags/labels. In particular, do not add user IDs, local account IDs, issuer/client identifiers, session hashes, raw handles, cookies, authorization codes, access/refresh/ID tokens, protected ticket content, connection strings or request URLs as metric dimensions or trace attributes.

Consumers may subscribe using their OpenTelemetry instrumentation and exporter. Exporter retention, sampling, access controls and alert thresholds remain consumer-owned. The counter is a request volume signal, not a success/failure ratio or an availability SLO.

## Logging policy

Current BFF refresh warnings use fixed messages and bounded diagnostic values such as HTTP status or exception type. They do not log exception objects, request/response bodies, token values, cookies, session hashes, local user identifiers or protected payloads.

Keep logs and telemetry metadata-only. Never enable HTTP body logging or EF sensitive-data logging for production BFF traffic. If more diagnostics are added, use bounded event names/reason codes and verify that provider exceptions and protocol payloads cannot leak through structured state.

## Operational limits

The check does not create or map endpoints, schedule probes, start cleanup jobs, or configure a monitoring backend. Consumers own liveness/readiness endpoint policy, network restrictions, OpenTelemetry exporters, log retention, dashboards and alerts.
