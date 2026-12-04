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

## Entry 002 – (to be continued)
