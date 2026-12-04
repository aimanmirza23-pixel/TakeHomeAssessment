# Detailed Architecture – APAC Claims Platform

**Version:** 1.0  
**Date:** 2026-12-04  
**Status:** Locked for implementation  
**Scope:** Young Graduate Programme Take-Home Assessment

---

## 1. Business Context Recap

APAC processes **motor and property claims across six markets**.  
Current state is fragmented (phone/email + shared inboxes + spreadsheets).  

**Target state:**
- Claimants can report, track, respond to information requests, and receive decisions.
- Claims officers can pick up work, assess, progress to settlement/rejection, and see team workload.
- Managers have real-time visibility of outstanding claims and liability exposure.
- One Angular application serves both user types.
- The platform must be ready to operate across six distinct markets without becoming six separate systems.

---

## 2. Architectural Style (Locked)

**Single Modular Service + Well-defined Domain Events**

```
┌────────────────────────────────────────────────────────────────────────────┐
│                        Angular Frontend (SPA)                              │
│  Role-aware: Claimant Portal  |  Claims Officer Workbench  |  Manager View │
└────────────────────────────────┬───────────────────────────────────────────┘
                                 │ HTTPS / REST
┌────────────────────────────────▼───────────────────────────────────────────┐
│                     ClaimsPlatform.Api (.NET 8)                               │
│  ┌──────────────┐  ┌──────────────────┐  ┌─────────────────────────────┐  │
│  │ Presentation │  │ Application      │  │ Domain                      │  │
│  │ (Minimal APIs│  │ (Services,       │  │ (Entities, Value Objects,   │  │
│  │  + Filters)  │  │  Validators,     │  │  Domain Events,             │  │
│  │              │  │  Idempotency)    │  │  Status Lifecycle)          │  │
│  └──────────────┘  └────────┬─────────┘  └──────────────┬──────────────┘  │
│                             │                           │                 │
│  ┌──────────────────────────▼───────────────────────────▼──────────────┐  │
│  │ Infrastructure                                                      │  │
│  │  • EF Core + PostgreSQL (multi-market aware schema)                 │  │
│  │  • Kafka Producer (domain events)                                   │  │
│  │  • Serilog + Correlation ID                                         │  │
│  │  • Health Checks (DB + Kafka)                                       │  │
│  │  • Outbox table (documented, light implementation)                  │  │
│  └─────────────────────────────────────────────────────────────────────┘  │
└────────────────────────────────────────────────────────────────────────────┘
          │                                           │
          ▼                                           ▼
   PostgreSQL 16                               Kafka (KRaft)
   (single logical DB,                         Topics:
    market-partitioned                         • claim.created
    data via MarketCode)                       • claim.status.changed
                                               • info.requested
                                               • claim.decided
                                               • liability.updated
```

### Why this style?
- Delivers maximum working functionality inside 2–5 hours.
- Still demonstrates event-driven thinking and Kafka usage (core assessment signal).
- Clear internal module boundaries make future extraction of services straightforward.
- Avoids distributed-system complexity (sagas, distributed transactions, service discovery) that would consume the entire time budget.

---

## 3. Multi-Market Design (Six Markets)

The six markets are treated as a **first-class dimension**, not an afterthought.

### 3.1 Market as a Core Concept

```csharp
public sealed class Market
{
    public string Code { get; }          // e.g. "SG", "MY", "TH", "HK", "ID", "VN"
    public string Name { get; }
    public string Currency { get; }      // SGD, MYR, THB, HKD, IDR, VND
    public string TimeZone { get; }
}
```

Every `Claim` is **owned by exactly one Market**.

### 3.2 Data Isolation Strategy (Chosen)

**Logical isolation inside a single database** using `MarketCode` as a mandatory discriminator.

| Approach                    | Chosen? | Reason |
|----------------------------|---------|--------|
| Separate database per market | No     | Too heavy for assessment; operational overhead |
| Schema-per-market          | No     | Migration complexity |
| **Row-level with MarketCode** | **Yes** | Simple, performant, easy to query cross-market for managers, still enforces isolation in application code |

**Enforcement rules:**
- Every write operation requires a valid `MarketCode`.
- Claimants and Officers are scoped to one or more markets.
- Cross-market queries are only allowed for users with a “Manager / Regional” role.
- All indexes on claim tables start with `MarketCode` for partition pruning potential.

### 3.3 Market-Aware Workload & Liability

- Officer worklist is filtered by the markets the officer is assigned to.
- Manager liability exposure endpoint can aggregate across selected markets or the whole region.
- Currency is stored on the claim (and optionally converted later via a rates service – out of scope).

---

## 4. Core Domain Model

### 4.1 Aggregates & Entities

**Claim (Aggregate Root)**
- Id (Guid)
- ReferenceNumber (human-readable, market-prefixed e.g. `SG-M-2026-000123`)
- MarketCode
- Type (Motor | Property)
- Status (see lifecycle)
- ClaimantId
- IncidentDate / ReportedAt
- Description
- EstimatedLiability / ReserveAmount (in market currency)
- AssignedOfficerId (nullable)
- CreatedAt / UpdatedAt
- RowVersion (concurrency token)

**Supporting entities**
- Claimant
- InformationRequest (1–* per Claim)
- Assessment
- Decision (0–1 per Claim)
- DomainEventRecord (lightweight outbox support)

### 4.2 Claim Status Lifecycle (State Machine)

```
Submitted
    │
    ▼
UnderReview  ←──────────────────────────────┐
    │                                       │
    ├──► InformationRequested ──────────────┘  (claimant responds)
    │
    ▼
Assessed
    │
    ├──► Settled
    └──► Rejected
```

Invalid transitions throw a domain exception (translated to ProblemDetails).

### 4.3 Domain Events (Published to Kafka)

| Event                        | When                          | Key Payload                     |
|-----------------------------|-------------------------------|---------------------------------|
| `claim.created`             | New claim submitted           | ClaimId, MarketCode, Type, EstimatedLiability |
| `claim.status.changed`      | Any valid status transition   | ClaimId, FromStatus, ToStatus, MarketCode |
| `info.requested`            | Officer requests more info    | ClaimId, RequestId, Question    |
| `info.provided`             | Claimant responds             | ClaimId, RequestId              |
| `claim.decided`             | Settled or Rejected           | ClaimId, Outcome, Amount, MarketCode |
| `liability.updated`         | Reserve / estimate changes    | ClaimId, OldAmount, NewAmount, MarketCode |

Events are the integration contract. Future services (notifications, analytics, finance) can subscribe without changing this service.

---

## 5. API Surface (REST)

All endpoints are market-aware and protected by the role stub.

### Claimant-facing
- `POST   /api/claims`                    → Submit new claim
- `GET    /api/claims/{id}`               → Track claim
- `POST   /api/claims/{id}/information-responses` → Answer info request

### Claims Officer-facing
- `GET    /api/workload`                  → My / team worklist (paginated, filterable)
- `GET    /api/claims/{id}`               → Full detail
- `POST   /api/claims/{id}/assign`        → Pick up claim
- `POST   /api/claims/{id}/status`        → Progress status
- `POST   /api/claims/{id}/information-requests` → Ask for more info
- `POST   /api/claims/{id}/assess`        → Record assessment
- `POST   /api/claims/{id}/decide`        → Settle or Reject

### Manager / Cross-market
- `GET    /api/liability-exposure`        → Outstanding liability (filterable by market(s))
- `GET    /api/workload/summary`          → Counts by status & market

### Cross-cutting
- `GET    /health` / `/health/ready`
- Idempotency via `Idempotency-Key` header on all mutating endpoints
- Correlation ID via `X-Correlation-Id` (generated if missing)

---

## 6. Quality Package Implementation Notes

### Security
- **Role stub**: `X-User-Role` + `X-User-Id` + `X-Market-Codes` headers (development only).  
  In a real system this would be replaced by JWT from an identity provider.
- **FluentValidation** on every command DTO.
- **No secrets in source** – connection strings and Kafka bootstrap servers come from environment / user secrets / Docker Compose.

### Speed
- `AsNoTracking()` on all pure read queries.
- Explicit Npgsql connection pooling settings.
- Kafka publish is **awaited** for critical events (status change, decision) and fire-and-forget only for non-critical ones (documented decision).
- All list endpoints are paginated (`page`, `pageSize`, max 100).

### Robustness
- Idempotency keys stored for a short window (prevents duplicate claims on retry).
- Serilog structured logging + correlation ID enrichment.
- Health checks for PostgreSQL and Kafka.
- Global exception handler returns RFC 7807 ProblemDetails.
- EF Core transactions around multi-step status changes.
- Kafka producer configured with retries and delivery timeout.

**Known limitation (documented):**  
We do not implement a full transactional outbox in this time box. Domain events are published after the database commit. Under extreme failure this can cause a missed event. The dual-write risk is acknowledged in the journal and README; a proper outbox is the obvious next evolution.

---

## 7. Frontend Architecture (Angular)

Single Angular application with:

- **Role context service** (reads the stub headers or a simple login switcher)
- Feature modules:
  - `ClaimantModule` – submit + track + respond
  - `OfficerModule` – worklist + claim detail + actions
  - `ManagerModule` – liability + cross-market summary (can be thin)
- Shared module for claim status badges, market selector, etc.
- Strict typing against the backend OpenAPI contract (generated or hand-maintained).

---

## 8. Deployment / Local Run Topology

```
docker compose up -d          → Postgres + Kafka + Kafka UI
dotnet run --project src/ClaimsPlatform.Api
ng serve                      → Angular (later)
```

All six markets are seeded with sample data so the multi-market behaviour is immediately demonstrable.

---

## 9. What This Architecture Delivers Against the Brief

| Requirement                              | How it is satisfied                                      |
|------------------------------------------|----------------------------------------------------------|
| Claimants report & track                 | REST create + get + information response                 |
| Officers pick up, assess, decide         | Workload + status + assess + decide endpoints            |
| Visibility of workload                   | `/api/workload` + summary                                |
| Liability exposure                       | `/api/liability-exposure` (multi-market)                 |
| Six markets                              | MarketCode first-class, seeded, enforced                 |
| REST + Kafka                             | Clear split: sync user actions vs async domain events    |
| Single Angular app                       | Role-aware SPA                                           |
| Explainable decisions                    | This document + AI Working Journal                       |
| Working locally                          | Docker Compose + dotnet run                              |
| Meaningful git history                   | Atomic commits at each phase                             |

---

## 10. Evolution Path (Post-Assessment)

If this were production:
1. Replace role stub with real JWT / OIDC.
2. Introduce transactional outbox + Kafka Connect or a dedicated publisher.
3. Consider schema-per-market or Citus-style sharding if a single market becomes very large.
4. Add read models / projections for complex manager dashboards.
5. Extract Notification and Finance services that subscribe to the domain events.

The current design deliberately makes these steps incremental rather than requiring a rewrite.

---

*This architecture is the binding reference for implementation. Any deviation will be logged in the AI Working Journal with reasoning.*
