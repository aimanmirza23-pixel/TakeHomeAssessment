# ADR 003 — REST for commands, outbox events for downstream work

## Status
Accepted.

## Context
The brief requires REST/HTTP and Kafka, and asks which operations are synchronous and which are
event-driven. The reviewer must be able to run the app without a broker.

## Decision
- **Synchronous REST** for every user action and read: submit, assign, request information,
  respond, assess, decide, queue, workload, exposure.
- **Kafka** for downstream domain events only, published through a transactional outbox.
- Kafka is **disabled by default**; a logging publisher stands in. Enabling it needs only config.

## Rationale
- A claimant submitting a claim needs an immediate reference number; an officer assigning a claim
  needs an immediate conflict-or-success answer. These are commands, not events.
- Downstream consumers (notifications, analytics, finance) do not exist in this build but are the
  realistic reason to publish events. The outbox keeps the write atomic and the publish retryable.
- Coupling the demo to a broker would violate "working application that can be started locally".

## Consequences
- Positive: the app runs with zero infrastructure; event delivery is at-least-once and auditable.
- Negative: no live broker path is exercised by default. The Kafka publisher is configuration and
  code-complete, and `compose.yaml` provides a local broker for anyone who wants to verify it.
- Delivery is at-least-once: a crash after publish but before the row is marked published can
  duplicate an event. Consumers must deduplicate by event id.
