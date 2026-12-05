# ADR-004: Application architecture — Clean Architecture and Vertical Slices

- Status: Accepted
- Date: 2026-12-04

## Context

Auth-Gateway is a security-sensitive identity service with upstream external-provider federation and downstream OpenID Connect issuance. It must remain independently deployable while keeping security rules testable and avoiding unnecessary abstractions.

The same architectural principles adopted by Rockpedia are to be used here: Clean Architecture governs dependency direction; Vertical Slices organize use cases. The domain models differ, but the engineering conventions should remain consistent across the ecosystem.

## Decision

Adopt a **modular monolith organized by Vertical Slices, with Clean Architecture dependency boundaries and lightweight CQRS**.

1. **Domain** owns identity concepts and invariants: Account, ExternalIdentity, trusted issuer/provider identity keys, linking constraints and domain policies. It has no dependency on ASP.NET Core, EF Core, OIDC libraries, provider SDKs or UI frameworks.
2. **Application** owns use cases, orchestration, validation, authorization requirements, security policies and ports. Examples include resolving an external identity, creating an account, linking/unlinking an identity and managing client registrations.
3. **Infrastructure** implements persistence and external-provider adapters. OIDC protocol-library integration is isolated behind an explicit infrastructure/host boundary; its types must not leak into Domain.
4. **API/Host** composes the application and infrastructure, configures ASP.NET Core, exposes the necessary protocol and management endpoints, and owns middleware/transport concerns.
5. **Contracts** are explicit boundary models for management APIs or integration endpoints where needed. OIDC protocol messages remain governed by the selected protocol implementation and standards, not replaced by ad hoc DTOs.
6. UI/account-management presentation, if included, remains a separate presentation boundary and must not own identity invariants or security decisions.

The precise .NET project split is not fixed by this ADR. Create projects only where they protect meaningful dependency or deployment boundaries; do not create a project for every conceptual component.

### Vertical slice organization

- Organize use cases by capability and operation, such as ExternalSignIn/Callback, Accounts/Create, ExternalIdentities/Link, ExternalIdentities/Unlink, Clients/Register and Sessions/Revoke.
- Keep each use case's input, handler, validation, result and focused tests together where practical.
- Keep protocol endpoints and provider callbacks explicit and close to the feature they implement, while centralizing only genuinely shared protocol configuration.
- Do not make the conceptual component list a project-per-component architecture.

### Lightweight CQRS

- Separate queries from state-changing commands where responsibilities differ.
- Queries may use purpose-built projections for account lookup, linked identity listing, client lookup and security-event review.
- Commands must enforce identity invariants and authorization, including the accepted one-to-many Account-to-ExternalIdentity relationship and explicit authenticated linking.
- Direct handler invocation is the default. No mandatory MediatR, message bus, Event Sourcing or distributed CQRS.

### Security boundary rules

- Domain invariants must not depend on UI state or HTTP endpoint checks.
- Application use cases enforce authenticated actor/context requirements and coordinate atomic operations.
- Infrastructure must preserve unique issuer/provider namespace + exact opaque subject identity mapping under database constraints and concurrency.
- Protocol-library validation is not replaced by custom token or cryptography code. Use the selected mature OIDC implementation for protocol mechanics, while keeping Auth-Gateway-specific policies explicit and testable.

## Consequences

- Identity and account-linking rules can be tested without an HTTP server or live external provider.
- Provider-specific and OIDC-library-specific concerns remain replaceable at their boundaries.
- Features can be changed without scattering security behavior across global technical folders.
- Some mapping between protocol/API contracts and application use cases is intentional.
- The architecture remains a modular monolith unless a real operational or trust-boundary requirement justifies a separate deployment.

## Rejected defaults

- Business/security rules implemented only in controllers, endpoints or UI.
- A project per conceptual component or provider.
- Generic repositories and Unit of Work wrappers without demonstrated need.
- Mandatory mediator/message-bus infrastructure.
- Custom implementation of OIDC protocol, token signing or cryptographic primitives.
- Sharing Auth-Gateway database entities or direct database access with consumer applications.
