# ADR 004 — Angular standalone, signals, and explicit demo actors

## Status
Accepted.

## Context
One Angular application must serve claimants and staff. The sprint has no time for identity
provider integration, and the brief forbids public hosting.

## Decision
- Angular 22 with standalone components, signals for local state, and the built-in router.
- A single shell with a persona switcher: Claimant, Officer, Manager.
- The API receives actor IDs explicitly (`claimantId`, `officerId` in requests and queries).
  There is no authentication or authorization layer.
- The typed API client is hand-written against the OpenAPI document instead of generated.

## Rationale
- Standalone components and signals remove NgRx ceremony for a three-screen app.
- Explicit actor IDs make every request reproducible in Swagger and curl, which is exactly what
  manual assessment needs. A header-based fake auth would hide the actor and add middleware.
- The API surface is twelve endpoints; a generator plus regeneration step costs more than the
  thin client, and generated response types still needed validation.

## Consequences
- Positive: fast to build, easy to test by hand, one app for both personas.
- Negative: this is a demo affordance, **not** a security model. Role and market checks are
  logical and enforced per endpoint; there is no token, session, or row-level security.
  Production would replace the actor switcher with OIDC and derive identity server-side.
