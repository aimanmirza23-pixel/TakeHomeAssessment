# Architecture

## Context

Six APAC markets, motor and property claims. Claimants report incidents and need visibility.
The incident market can differ from a claimant's home market; that market determines currency and
the officer queue. Officers work a shared, live queue and need workload. Managers need live
exposure. The build is a
five-hour vertical slice, so the architecture optimises for a defensible, runnable core rather than
breadth.

## System shape

```mermaid
flowchart LR
    B[Angular 22 app<br/>claimant / officer / manager] -->|REST JSON| A[.NET 10 minimal API]
    A -->|EF Core| D[(SQLite claims.db)]
    A -->|same transaction| O[(outbox)]
    O -.->|dispatcher, optional| K[[Kafka]]
    A -->|SSE| B
```

One deployable API and one database. The Angular app proxies `/api` to the API in development.
Kafka is a downstream seam, not a runtime dependency.

## Modules

| Folder | Responsibility | Depends on |
|---|---|---|
| `Domain` | Entities, market catalogue, lifecycle transitions, guards | nothing |
| `Data` | EF Core context, mappings, deterministic seed | Domain |
| `Endpoints` | HTTP surface, validation, DTO mapping, problem details | Domain, Data |
| `Events` | Outbox entity, dispatcher, publisher abstraction, in-process SSE fan-out | Domain, Data |

`Domain` contains no EF Core or ASP.NET references. Endpoints call domain operations
(`Assign`, `RequestInformation`, `Assess`, `Decide`) instead of writing status fields directly.

## Domain model

```mermaid
erDiagram
    CLAIMANT ||--o{ CLAIM : submits
    OFFICER ||--o{ CLAIM : handles
    CLAIM ||--o{ INFORMATION_REQUEST : has
    CLAIM ||--o{ TIMELINE_ENTRY : records
    CLAIM ||--o{ CLAIM_EVIDENCE : includes
    CLAIM_EVIDENCE ||--|| CLAIM_EVIDENCE_FILE : stores
    CLAIM ||--o{ OUTBOX_MESSAGE : emits

    CLAIM {
        guid id PK
        string referenceNumber
        guid claimantId FK
        guid assignedOfficerId FK
        string marketCode
        string currency
        string type
        string status
        date incidentDate
        string description
        decimal estimatedLiability
        decimal reserveAmount
        decimal assessedAmount
        string outcome
        datetime reportedAt
        datetime decidedAt
        int version
    }
    INFORMATION_REQUEST {
        guid id PK
        guid claimId FK
        string question
        string response
        datetime requestedAt
        datetime respondedAt
    }
    TIMELINE_ENTRY {
        guid id PK
        guid claimId FK
        string event
        string detail
        string actor
        datetime at
    }
    CLAIM_EVIDENCE {
        guid id PK
        guid claimId FK
        guid informationRequestId
        string fileName
        long length
        datetime uploadedAt
    }
    CLAIM_EVIDENCE_FILE {
        guid id PK,FK
        blob content
    }
```

Officers and managers are staff records. A manager has no market restriction; an officer is
bound to one market. Evidence metadata is returned with claim detail, while binary contents are
stored in a separate SQLite table so ordinary detail reads do not load file bytes.

Claimants can attach evidence during submission or when replying to an information request. Any
file format is accepted, with a 25 MB per-file limit and 5 files per claim. Downloads are served
as attachments with a generic binary content type. The demo has no authentication or malware
scanning and must only be used with fictional, non-sensitive files.

## Claim lifecycle

```mermaid
stateDiagram-v2
    [*] --> Submitted : claimant submits
    Submitted --> UnderReview : officer assigns
    Submitted --> InformationRequested : officer requests info
    UnderReview --> InformationRequested : officer requests info
    InformationRequested --> UnderReview : claimant responds
    UnderReview --> Assessed : officer assesses
    Assessed --> Settled : officer settles
    Assessed --> Rejected : officer rejects
    Settled --> [*]
    Rejected --> [*]
```

| From | Action | To | Guards |
|---|---|---|---|
| Submitted | assign | UnderReview | officer exists; officer market matches claim market; claim unassigned |
| Submitted, UnderReview | request information | InformationRequested | actor is the assigned officer; question non-empty; no open request |
| InformationRequested | respond | UnderReview | claimant owns the claim; request is open; response non-empty |
| UnderReview | assess | Assessed | actor is the assigned officer; amount ≥ 0; notes required |
| Assessed | decide | Settled / Rejected | actor is the assigned officer; reason required; amount present |

Illegal transitions raise `DomainException`, mapped to HTTP 409. Market or ownership violations
map to HTTP 403. Validation failures map to HTTP 400.

## Synchronous vs event-driven

| Operation | REST | Event | Why |
|---|---|---|---|
| Submit claim | yes | `claim.submitted` | Caller needs the reference number now |
| Assign claim | yes | `claim.assigned` | Caller needs conflict-or-success now |
| Request / provide information | yes | yes | State change is immediate; downstream may care |
| Assess | yes | `claim.assessed` | Validation and feedback are synchronous |
| Decide | yes | `claim.decided` | Officer needs an immediate receipt; finance/analytics are downstream |
| Queue, workload, exposure | yes | — | Read models, computed on demand |
| Open claim detail updates | SSE | — | Per-claim stream updates the claimant/officer detail |
| Queue and portfolio invalidation | SSE | — | Portfolio stream refreshes officer queues and manager summaries on claim changes |

Both SSE streams use the in-process event hub in this single-instance demo. Running multiple API
instances requires a shared event backplane so every instance can deliver events to its connected
clients.

Events are written to `OutboxMessages` in the same `SaveChanges` call as the claim mutation. A
background dispatcher publishes unpublished rows and marks them. With Kafka disabled, the
logging publisher records the event and the row is still marked published, so the outbox path is
exercised on every run.

## Market isolation

- A claim's incident market may differ from the claimant's home market; it determines the claim's
  currency and which market's officer may act on it.
- An officer may review queues in any market, but may only act on claims in their assigned market.
- A manager may read across markets.
- Exposure is grouped by market **and currency**; unlike currencies are never summed.

This is logical isolation enforced in the API, not database row-level security. Stated as a
known limitation in ADR 004.

## Persistence and concurrency

- SQLite file `claims.db` beside the API, created with `EnsureCreated` for the demo. The evidence
  tables are also created idempotently at startup so existing demo databases can accept uploads.
- Missing fixed claimant and officer identities are added on startup; the six demo claims are
  created only when the claims table is empty.
- `Claim.Version` is an EF concurrency token. A conflicting assignment or transition raises
  `DbUpdateConcurrencyException`, mapped to HTTP 409, so two officers cannot both pick up a claim.

## Observability and failure

- `/health` is a liveness probe used by the demo and CI smoke test.
- The dispatcher catches per-message failures, records the error and attempt count, and retries
  on the next poll. There is no dead-letter queue in this build.
- Errors use RFC 7807 problem details with a trace id.

## Explicit cuts

Authentication, malware scanning, object storage, notifications, multi-service deployment,
Docker/Aspire, Testcontainers, currency conversion, historical event sourcing, and hosted
deployment. Each cut is either in `docs/decisions/` or the README, and each is a deliberate trade
for the five-hour cap.
