# APAC Claims Platform

Young Graduate Programme – Take-Home Assessment (Full-stack Developer)

**Stack (locked):**
- Backend: C# / .NET 8
- Database: PostgreSQL 16
- Messaging: Apache Kafka (KRaft)
- Frontend: Angular (full app – both roles)
- Architecture: Single service + well-defined domain events

---

## Current Status (Phase 0 → early Phase 1)

Solution structure and local infrastructure definition are in place.  
Domain model, EF Core, APIs and Angular are **not yet implemented** (next step after your review).

### Solution Layout

```
claims-platform/
├── ClaimsPlatform.sln
├── docker-compose.yml          # Postgres + Kafka + Kafka UI
├── AI_WORKING_JOURNAL.md
├── SCOPE_AND_ARCHITECTURE.md
├── README.md
└── src/
    ├── ClaimsPlatform.Api/            # ASP.NET Core Web API (entry point)
    ├── ClaimsPlatform.Application/    # Application services, DTOs, interfaces
    ├── ClaimsPlatform.Domain/         # Entities, value objects, domain events
    └── ClaimsPlatform.Infrastructure/ # EF Core, Kafka producer, external concerns
```

### Project References
- Api → Application + Infrastructure
- Application → Domain
- Infrastructure → Application + Domain

This follows a pragmatic clean/modular layout suitable for a time-boxed assessment.

---

## Local Infrastructure

### Prerequisites
- Docker & Docker Compose
- .NET 8 SDK
- Node.js 18+ (for Angular later)

### Start infrastructure
```bash
docker compose up -d
```

Services:
| Service     | Port  | Notes                          |
|-------------|-------|--------------------------------|
| PostgreSQL  | 5432  | user: `claims_app` / pass: `claims_dev_password` / db: `claims_platform` |
| Kafka       | 9092  | KRaft mode, auto-create topics |
| Kafka UI    | 8080  | http://localhost:8080          |

### Stop
```bash
docker compose down
```

---

## Next Steps (waiting for Owner review)

1. Domain model (entities + status lifecycle + domain events)
2. EF Core DbContext + migrations + seed data
3. Application services + REST endpoints
4. Kafka producer integration
5. Angular frontend

---

## AI Working Journal
See `AI_WORKING_JOURNAL.md` for the running log of decisions, challenges and overrides.
