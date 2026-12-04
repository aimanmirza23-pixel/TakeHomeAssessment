# Detailed Architecture – APAC Claims Platform

**Version:** 1.0  
**Date:** 2026-12-04  
**Status:** Locked for implementation  
**Scope:** Young Graduate Programme Take-Home Assessment

---

## 1. Business Context Recap

The assessment scenario covers **motor and property claims across six APAC markets**.  
The current process is fragmented (phone/email + shared inboxes + spreadsheets).  

**Target state:**
- Claimants can report, track, respond to information requests, and receive decisions.
- Claims officers can pick up work, assess, progress to settlement/rejection, and see team workload.
- Managers have real-time visibility of outstanding claims and liability exposure.
- One Angular application serves claimant, claims officer, and manager workspaces.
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
│  │  • Transactional outbox + retrying Kafka dispatcher                 │  │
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
- OutboxMessage (persisted integration-event delivery record)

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
| `claim.assigned`            | Officer assigned or reassigned | ClaimId, MarketCode, PreviousOfficerId, OfficerId |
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

`POST /api/claims/{id}/status` starts review by assigning the current officer; other transitions must use their dedicated action routes so domain invariants cannot be skipped. Claim submission requires an existing claimant profile.

### Manager / Cross-market
- `GET    /api/liability-exposure`        → Outstanding liability (filterable by market(s))
- `GET    /api/workload/summary`          → Counts by status & market

### Cross-cutting
- `GET    /health/live` / `/health/ready`
- Required `Idempotency-Key` header on all mutating endpoints
- Correlation ID via `X-Correlation-Id` (generated if missing)

---

## 6. Quality Package Implementation Notes

### Persistence
- EF Core 8 maps claims, claimants, information requests, assessments, decisions, market metadata, and idempotency responses to PostgreSQL.
- Claims are indexed by market/status/report time and market/officer/status; the market/reference pair is unique.
- PostgreSQL `xmin` is used as the claim concurrency token.
- The initial migration seeds all six market records. A repeatable initializer adds one demo claim and claimant per market.
- Repository read paths use no-tracking queries and bounded pagination. Idempotency inserts rely on a unique database key and replace expired entries.

### Messaging and cross-cutting behavior
- Domain events are serialized into outbox rows in the same EF Core `SaveChanges` transaction as their claim changes. A background dispatcher publishes pending rows to the corresponding Kafka topics, keyed by ClaimId.
- The dispatcher uses a database lease to avoid concurrent workers claiming the same row, retries failed deliveries with capped exponential backoff, and records the last error. Kafka producer idempotence and acknowledgements are enabled.
- Delivery is at-least-once: a process failure after Kafka accepts an event but before PostgreSQL records it as published can cause a duplicate. Consumers should deduplicate using the stable `event-id` header.
- Serilog writes structured request logs to the console, and `X-Correlation-Id` is validated/generated and returned in the response.
- `/health/live` checks only process liveness. `/health/ready` checks PostgreSQL and Kafka dependencies.
- Known domain and validation failures return ProblemDetails; unexpected exceptions remain handled by the framework exception middleware.

### Security
- **Role stub**: `X-User-Role` + `X-User-Id` + `X-Market-Codes` headers (development only; production rejects these stub routes).  
  In a real system this would be replaced by JWT from an identity provider.
- **FluentValidation** on every command DTO.
- Application contracts cover claim submission, officer actions, claimant responses, workload queries, and manager liability/workload queries. Pagination is capped at 100; market codes are validated against the six supported markets.
- **No secrets in source** – connection strings and Kafka bootstrap servers come from environment / user secrets / Docker Compose.
- API integration coverage checks that claimants and officers cannot cross market boundaries and that managers cannot query markets outside their assigned set.

### Speed
- `AsNoTracking()` on all pure read queries.
- User requests wait for the database transaction, not Kafka delivery; the outbox dispatcher publishes asynchronously.
- Claim worklist responses are paginated (`page`, `pageSize`, max 100); manager summaries are bounded by the six supported markets.

### Robustness
- Idempotency reservations and results are stored for 24 hours to prevent duplicate operations on retry.
- `IIdempotencyStore` exposes lookup, atomic insert, completion, and removal semantics; entries retain a request hash and response so retries can be distinguished from key reuse with a different payload.
- Serilog structured logging + correlation ID enrichment.
- Health checks for PostgreSQL and Kafka.
- Global exception handler returns RFC 7807 ProblemDetails.
- EF Core transactions around multi-step status changes.
- Kafka producer configured with retries and delivery timeout.

**Known limitations:**  
The outbox guarantees eventual retry but not exactly-once delivery. Consumers must deduplicate by `event-id`; a dead-letter workflow and operational outbox-lag metrics are not included in this assessment scope.

---

## 7. Frontend Architecture (Angular)

Single Angular application with:

- **Development role context** that sends preview headers to the API; this is not authentication.
- Lazy standalone feature routes:
  - Claimant – submit, track, and respond
  - Officer – market-scoped worklist, claim detail, and lifecycle actions
  - Manager – liability exposure by market/currency and cross-market workload summary
- A typed client generated from the backend OpenAPI contract. The API facade validates optional generated response fields before returning feature models.

---

## 8. Deployment / Local Run Topology

```
dotnet run --project src/ClaimsPlatform.AppHost
                              → PostgreSQL + Kafka + Kafka UI + .NET API
                              → Angular development server
                              → Aspire dashboard with status, logs, and endpoints
```

Aspire AppHost is the default local orchestrator. It waits for PostgreSQL and Kafka readiness and injects their connection strings into the API project. Swagger/OpenAPI is the frontend contract. Docker Compose remains an infrastructure-only fallback.

Testcontainers provides disposable PostgreSQL and Kafka instances for integration checks, independent of the persistent local-development resources started by Aspire.

The one-command Aspire stack and API proxy were verified when the Angular frontend was registered with the AppHost. All six Testcontainers integration tests passed in the previous full run. During Step 11, the targeted API lifecycle test passed with OpenAPI enum-schema assertions; the Angular suite passed 13 tests and its production build succeeded. Full Aspire startup was not rerun during Step 11.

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
| Single Angular app                       | Claimant, officer, and manager workspaces                |
| Explainable decisions                    | This document + AI Working Journal                       |
| Working locally                          | Aspire AppHost starts API + dependencies in one command |
| Meaningful git history                   | Separate commits for completed phase steps               |

---

## 10. Evolution Path (Post-Assessment)

If this were production:
1. Replace role stub with real JWT / OIDC.
2. Add dead-letter handling, outbox backlog/lag metrics, and consumer-side deduplication.
3. Consider schema-per-market or Citus-style sharding if a single market becomes very large.
4. Add read models / projections for complex manager dashboards.
5. Extract Notification and Finance services that subscribe to the domain events.

The current design deliberately makes these steps incremental rather than requiring a rewrite.

## Assessment Use Restrictions

Use fictional claim/person data only. Do not include proprietary insurer information or branding assets, and do not publicly host the application. Keep the assessment demo local/private.

---

*This architecture is the binding reference for implementation. Any deviation will be logged in the AI Working Journal with reasoning.*
