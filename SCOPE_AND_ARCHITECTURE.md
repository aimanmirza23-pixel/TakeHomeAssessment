# Scope & Architecture – APAC Claims Platform

**Locked decisions (Owner):**  
Backend = C# / .NET 8 | DB = PostgreSQL | Messaging = Real Kafka | Frontend = Full Angular | Style = Single service + well-defined domain events

**As-built handover:** Phase 1 and Phase 2 Steps 8–11 are implemented. Aspire is the default local orchestrator, Testcontainers supplies disposable integration dependencies, and the Angular API client is generated from OpenAPI. Docker Compose remains a fallback. See [README.md](README.md) and [ARCHITECTURE.md](ARCHITECTURE.md) for the final design and limitations.

---

## 1. Prioritised Scope (Initial Plan)

### Must-have (Phase 1 – Backend focus)
- Claim lifecycle: Create → Under Review → Additional Info Requested → Assessed → Settled / Rejected
- Core domain entities and relationships
- REST API for synchronous operations (create claim, get claim, update status, request info, submit additional info, assign/view workload)
- Domain events published to Kafka for key state transitions
- PostgreSQL persistence with clean schema + EF Core
- Basic claims officer workload view (list of claims assigned / unassigned, status counts)
- Simple outstanding liability exposure endpoint (sum of reserves / estimated amounts on open claims)
- Seed data for demo
- Aspire for local PostgreSQL + Kafka + Kafka UI; Docker Compose remains an optional fallback
- Health checks and basic observability

### Should-have (if time after solid backend)
- Full Angular application with three role experiences:
  - Claimant: Submit claim, track status, respond to information requests
  - Claims Officer: Worklist, claim detail, status progression, request info, view team workload summary
  - Manager: Cross-market workload and liability exposure by currency
- Role switcher / simple auth stub (no real identity provider)
- Clean Angular architecture (feature modules, services, interceptors)

### Explicitly out of scope (and why)
- Real authentication / SSO / multi-tenancy across 6 markets
- Complex rules engine or automated liability calculation
- Document / photo upload storage
- Full audit trail UI
- Notifications (email/SMS)
- Advanced analytics or dashboards beyond basic workload + liability
- Multiple backend services / true microservices
- Production-grade security hardening, rate limiting, etc.
- Public hosting or any third-party branding

**Rationale for prioritisation:**  
The assessment explicitly values a strong backend over a rushed full-stack attempt. Domain modelling, clear API contracts, and correct use of REST vs Kafka are higher signal than polished UI. We will still deliver a usable Angular surface if Phase 1 finishes with buffer.

---

## 2. Core Domain Model (Initial)

### Entities
- **Claim** – aggregate root  
  - Id, ReferenceNumber, Status, Type (Motor/Property), Description, IncidentDate, ReportedAt, EstimatedLiability, ReserveAmount, AssignedTo (officer id/name), CreatedBy (claimant)
- **Claimant** – simple profile linked to claims
- **Incident** – details of what happened (can be owned by Claim or separate)
- **Assessment** – notes, recommended outcome, assessed amount
- **InformationRequest** – question from officer, response from claimant, status
- **Decision** – final outcome (Settled / Rejected), amount, reason, decidedAt
- **ClaimEvent** (or domain event records) – for audit / replay if needed

### Status Lifecycle (state machine)
```
Submitted
  → UnderReview
    → InformationRequested  ↔  (claimant responds → back to UnderReview)
    → Assessed
      → Settled
      → Rejected
```

### Key Relationships
- Claim 1—* InformationRequest
- Claim 1—1 Decision (at end of life)
- Claim *—1 Claimant
- Claim *—0..1 ClaimsOfficer (assignment)

---

## 3. High-Level Architecture

```
┌─────────────────────────────────────────────────────────────┐
│                     Angular Frontend                        │
│  (Claimant Portal + Officer Workbench + Manager View)        │
│  Standalone routes | Shared services | Role context          │
└───────────────────────────┬─────────────────────────────────┘
                            │ REST (HTTP)
┌───────────────────────────▼─────────────────────────────────┐
│                  .NET 8 Single Service                      │
│  ┌─────────────┐  ┌──────────────┐  ┌──────────────────┐   │
│  │ API Layer   │  │ Application  │  │ Domain Layer     │   │
│  │ (Minimal    │  │ Services     │  │ (Entities,       │   │
│  │  APIs /     │  │ + Domain     │  │  Events,         │   │
│  │  Controllers)│  │ Event       │  │  Value Objects)  │   │
│  └─────────────┘  │ Publishers)  │  └──────────────────┘   │
│                   └──────┬───────┘                          │
│  ┌───────────────────────▼──────────────────────────────┐  │
│  │ Infrastructure                                       │  │
│  │  EF Core → PostgreSQL                                │  │
│  │  Kafka Producer (domain events)                      │  │
│  │  (Optional Kafka Consumer for internal projections)  │  │
│  └──────────────────────────────────────────────────────┘  │
└─────────────────────────────────────────────────────────────┘
          │                                    │
          ▼                                    ▼
   PostgreSQL                           Kafka Cluster
   (claims, claimants,                  (topics:
    assessments,                         claim.created
    info requests…)                      claim.status.changed
                                         info.requested
                                         claim.decided)
```

### Communication Decisions
- **Synchronous (REST):** Anything the user is waiting for right now  
  (create claim, fetch claim details, submit additional info, change status, get workload)
- **Asynchronous (Kafka domain events):** State transitions and side-effect triggers  
  (claim created, status changed, information requested, final decision made).  
  These events allow future projections, notifications, analytics, or other services without coupling.

### Why single service + domain events?
- Maximises delivery in 2–5 hours
- Still demonstrates event-driven design and Kafka usage
- Clear internal boundaries (Domain / Application / Infrastructure / API)
- Easy to extract services later if needed

---

## 4. Local Development Stack (.NET Aspire)
- Aspire AppHost orchestrates PostgreSQL 16, Kafka, Kafka UI, and the .NET 8 API.
- Aspire 13.6.5 targets .NET 10; the API itself remains on .NET 8.
- Run `.\run-dev.ps1` on Windows or `dotnet run --project src/ClaimsPlatform.AppHost` directly.
- Aspire waits for infrastructure readiness and injects connection details into the API.
- Testcontainers starts disposable PostgreSQL and Kafka dependencies for integration tests.
- Docker Desktop must be running; developers do not manually start Compose services.

---

## 5. Success Criteria for “Done”
- `.\run-dev.ps1` starts the API and local dependencies through Aspire
- Aspire dashboard shows service health, logs, and API endpoint
- `dotnet test tests/ClaimsPlatform.Integration.Tests` starts disposable database and Kafka containers
- Key REST endpoints work and publish the expected Kafka events
- Angular app can create a claim as claimant and progress it as officer
- AI Working Journal + README explain every major decision
- Meaningful git history

---

***See ARCHITECTURE.md for the binding detailed design (multi-market, domain model, events, API surface, quality package).**

This document will be updated as decisions evolve. All changes logged in AI_WORKING_JOURNAL.md.*
