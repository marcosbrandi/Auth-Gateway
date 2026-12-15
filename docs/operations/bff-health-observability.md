# BFF readiness and observability

## Readiness and liveness

The package exposes opt-in readiness registration through `AddAuthGatewayBffReadinessChecks()`. The check verifies that exactly one session-store health probe is registered. The EF Core probe checks database connectivity and executes a bounded query against the required `bff_sessions` table. It reads at most one handle hash and does not return it; an empty table is healthy. A missing table, unavailable database or provider failure yields a generic unhealthy result without attaching the provider exception.

The in-memory store reports healthy when registered. It remains restricted to Development/test by the existing startup validation.

The package does not map an HTTP endpoint automatically. Consumers choose the path, authorization/network exposure, response writer, timeout and orchestration policy. Keep process liveness separate from dependency readiness:
- liveness should report only that the process is running;
- readiness should include the BFF session persistence dependency.

The sample maps `/health/live` separately from `/health/ready`, returns only generic status from readiness, applies `Cache-Control: no-store`, and documents that readiness should be reachable only from the internal orchestrator/probe network. Do not expose detailed health output publicly by default.

## Diagnostics

The BFF package exposes:
- `ActivitySource`: `AuthGateway.Bff`;
- `Meter`: `AuthGateway.Bff`;
- counter: `authgateway.bff.access_token.requests`.

The activity `bff.get_access_token` and counter record server-side access-token retrieval calls. They intentionally attach no tags/attributes. Do not add user IDs, session handles/hashes, issuer, client IDs, subjects, access/refresh/ID tokens, cookies, authorization codes, raw request URLs, or protected ticket contents as telemetry dimensions, activity events, baggage or log fields.

Consumers may subscribe using their OpenTelemetry or System.Diagnostics configuration and choose exporters, sampling, retention, dashboards and alert thresholds. Those systems are not configured by the package. Protect telemetry pipelines and apply the same access controls/retention as authentication/security logs.

Existing BFF warning logs are deliberately generic and, where needed, report only exception type names. Do not add raw exception messages from provider/network/token operations without an explicit sanitization review.

## Validation

The PostgreSQL integration test creates a uniquely named schema, creates the BFF schema with zero sessions, confirms readiness is healthy, drops the required session table, and confirms readiness becomes unhealthy without exposing the provider exception. The schema is removed after the test. The test does not clear or drop the CI database.

The current checks do not establish a production monitoring SLA, exporter configuration, alert coverage, endpoint network isolation, or a full dependency readiness graph. Those remain consumer deployment responsibilities.
