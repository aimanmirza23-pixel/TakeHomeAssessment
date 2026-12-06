# ADR 001 — Single modular monolith

## Status
Accepted.

## Context
The brief asks whether the backend should be one service or several, and what would drive that
decision. The delivery window is 2–3 hours with a hard cap of 5 hours, including frontend.

## Options

| Option | Description | Trade-offs |
|---|---|---|
| A. Single modular monolith | One API process, folder boundaries (`Domain`, `Data`, `Endpoints`, `Events`), one SQLite database | One build and one transaction boundary; fast to run; extraction later needs discipline |
| B. Claims + notifications services | Two deployables connected by Kafka | Clear async seam, but two runtimes, distributed failure modes, more setup |
| C. Claims + staff + notifications | Three deployables | Team autonomy at scale, heavily over-engineered for a sprint |

## Decision
Option A. A modular monolith with explicit folder boundaries.

## Rationale
- Claim state and its outbox record must commit atomically. One database makes that trivial.
- A solo sprint cannot justify service discovery, dual deployment, and cross-service tracing.
- The module boundaries are real: `Domain` has no EF or HTTP references, and endpoints depend on
  domain operations rather than mutating fields directly. Extraction remains possible later.

## Consequences
- Positive: one command to run, one transaction for state + events, tests are fast.
- Negative: no independent scaling of workload queries; a future split needs schema ownership work.
