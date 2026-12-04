# AI Working Journal – APAC Claims Platform
**Assessment:** Young Graduate Program (Full-stack Developer) – Take-Home Assessment  
**Candidate role:** Full-stack Developer (system owner)  
**Date started:** 2026-12-04  
**Target time:** 2–3 hours | Hard cap: 5 hours  
**Session window:** 2026-12-04 15:00–18:30 +08 (3.5 hours)  

---

## Journal Format
Each entry records:
- What was asked of the AI
- What was accepted
- What was challenged / overridden
- Brief reasoning

---

## Entry 001 – 2026-12-04 15:00 +08 | Phase 0 Kick-off

**Context:** Owner locked technology and architecture decisions after reviewing the workflow plan.

**Owner Decisions (locked):**
- Backend: C# / .NET 8
- Database: PostgreSQL
- Messaging: Real Kafka
- Frontend: Full Angular app (both Claimant + Claims Officer roles)
- Architecture style: Single service + well-defined domain events

**AI Proposal that was accepted:**
- Sequential phases with backend-first priority
- Ruthless prioritisation under time pressure
- Single service with clear domain events rather than multiple microservices (pragmatic for 2–5h window while still demonstrating event-driven thinking)
- Real Kafka (via Docker) for authenticity

**AI Proposal that was challenged / noted:**
- None yet – decisions came cleanly from owner.

**Reasoning for accepting single-service + domain events:**
- Under a hard 5-hour cap, a well-structured modular monolith with explicit domain events gives higher delivery confidence than distributed services.
- Still allows demonstration of Kafka usage, event contracts, and async processing – the core learning signal the panel wants.
- Easier local developer experience and fewer moving parts to debug under time pressure.
- Clear internal module boundaries can still be drawn so the design remains extensible.

**Next actions logged:**
1. Produce prioritised scope statement
2. Define core domain model + status lifecycle
3. Sketch high-level architecture (text + mermaid)
4. Scaffold .NET 8 solution + Angular workspace
5. Set up Docker Compose for PostgreSQL + Kafka

---

## Entry 002 – 2026-12-04 15:06 +08 | Scaffolding – Solution + Docker Compose

**What was asked of the AI:**  
Owner chose option **B** – step-by-step. First create only the solution structure and Docker Compose, then pause for review before domain model.

**What was accepted / done:**
- Created .NET 8 solution `ClaimsPlatform.sln`
- Four projects with clean layered references:
  - `ClaimsPlatform.Api` (Web API entry point)
  - `ClaimsPlatform.Application`
  - `ClaimsPlatform.Domain`
  - `ClaimsPlatform.Infrastructure`
- Project reference graph correctly wired (Api → Application + Infrastructure, Application → Domain, Infrastructure → Application + Domain)
- Removed default `Class1.cs` placeholders
- Created `docker-compose.yml` with:
  - PostgreSQL 16
  - Kafka 3.7 in KRaft mode (no Zookeeper)
  - Kafka UI on port 8080
- Created initial `README.md` describing current state and how to start infrastructure
- Committed structure (this entry)

**What was challenged / overridden:**
- None. Followed the explicit “pause after structure + compose” instruction.

**Reasoning:**
- Keeping the first concrete step small and reviewable matches the owner’s preferred control style.
- KRaft mode chosen over Zookeeper-based Kafka for simpler local developer experience while still being “real Kafka”.
- Bitnami Kafka image selected for reliable single-node KRaft configuration out of the box.
- Kafka UI included because it makes the event-driven story visible and demonstrable during the walkthrough.

**Current pause point:**  
Owner review of solution layout + docker-compose.yml before we proceed to Domain model.

---

## Entry 003 – 2026-12-04 15:14 +08 | Quality Package + Multi-Market Architecture

**What was asked of the AI:**
- Use the recommended Quality Package (Security A1/A3/A5, Speed B1/B3/B4/B5, Robustness C3–C8).
- Create a detailed architecture that satisfies the background, tasks and deliverables **across six markets**.

**What was accepted:**
- Full Quality Package locked.
- New `ARCHITECTURE.md` written covering:
  - Six-market design (Market as first-class concept, logical isolation via MarketCode)
  - Complete domain model + status lifecycle
  - Domain events contract for Kafka
  - Full REST surface for Claimant, Officer and Manager
  - Explicit quality package implementation notes
  - Known limitation (no full transactional outbox) documented
  - Clear evolution path

**What was challenged / overridden:**
- None. Owner accepted the recommendation set.

**Reasoning:**
- Treating Market as a mandatory discriminator keeps the single-service decision intact while still making the platform genuinely multi-market.
- Row-level MarketCode is the pragmatic choice under time pressure; it still allows managers to see regional exposure and keeps indexing simple.
- Documenting the dual-write risk instead of implementing a full outbox is an honest, high-signal decision for a 5-hour assessment.

**Next:** Proceed to Domain layer implementation (entities, enums, domain events, status transitions) incorporating the multi-market and quality decisions.

## Entry 004 – 2026-12-04 15:24 +08 | Step 1 – Domain Layer Foundations

**What was asked of the AI:** Green light for Phase 1. Execute Step 1 (Domain Foundations).

**What was accepted / implemented:**
- Enums: ClaimType, ClaimStatus, DecisionOutcome
- Value Object: Market (all six APAC markets with code, name, currency, timezone)
- Common: Entity, AggregateRoot, DomainEvent
- Exception: DomainException (with ErrorCode)
- Entities: Claimant, InformationRequest, Assessment, Decision, Claim (skeleton with Submit factory)
- Domain Events: ClaimCreated, ClaimStatusChanged, InformationRequested, InformationProvided, ClaimDecided, LiabilityUpdated

**What was challenged / overridden:**
- None.

**Reasoning:**
- Market is a proper value object with validation – supports the six-market requirement without over-engineering.
- Claim is already an AggregateRoot and raises events in later steps.
- Submit factory enforces basic invariants early.
- All types compile cleanly.

**Status:** Step 1 complete. Ready for owner review before Step 2 (behaviour & status transitions).
