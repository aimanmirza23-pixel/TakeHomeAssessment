# APAC Claims Platform

Young Graduate Programme – Take-Home Assessment (Full-stack Developer)

**Stack (locked):**
- Backend: C# / .NET 8
- Local orchestration: .NET Aspire AppHost 13.6.5 (.NET 10)
- Database: PostgreSQL 16
- Messaging: Apache Kafka (KRaft)
- Frontend: Angular (full app – both roles)
- Architecture: Single service + well-defined domain events

---

## Current Status (Phase 1 – Steps 4–7)

Steps 1–6 are implemented. The persistence path writes domain events to a PostgreSQL outbox in the same transaction as claim changes, and a background dispatcher retries Kafka delivery. The solution builds, and all six Testcontainers integration tests passed in the current environment, including the claim lifecycle, outbox-to-Kafka delivery, and market-boundary checks. The Aspire launcher was not rerun as part of this follow-up.

### Assessment-use restrictions

Use fictional claim/person data only. Do not include proprietary insurer information or branding assets, and do not publicly host the application. Keep the assessment demo local/private.

### Solution Layout

```
claims-platform/
├── ClaimsPlatform.sln
├── docker-compose.yml          # Postgres + Kafka + Kafka UI
├── run-dev.ps1                 # One-command Aspire startup on Windows
├── AI_WORKING_JOURNAL.md
├── SCOPE_AND_ARCHITECTURE.md
├── README.md
├── src/
│   ├── ClaimsPlatform.Api/            # ASP.NET Core Web API (entry point)
│   ├── ClaimsPlatform.AppHost/        # .NET Aspire local orchestrator
│   ├── ClaimsPlatform.Application/    # Application services, DTOs, interfaces
│   ├── ClaimsPlatform.Domain/         # Entities, value objects, domain events
│   └── ClaimsPlatform.Infrastructure/ # EF Core, transactional outbox, Kafka publisher
└── tests/
    ├── ClaimsPlatform.Domain.Tests/
    ├── ClaimsPlatform.Application.Tests/
    └── ClaimsPlatform.Integration.Tests/ # Testcontainers smoke tests
```

### Project References
- Api → Application + Infrastructure
- Application → Domain
- Infrastructure → Application + Domain

This follows a pragmatic clean/modular layout suitable for a time-boxed assessment.

---

## Local Development and Activation

### Prerequisites
- Docker Desktop running
- .NET 10 SDK for the Aspire AppHost
- .NET 8 runtime for the API
- Node.js 18+ (for Angular later)

### Start the backend stack
```bash
.\run-dev.ps1
```

Aspire starts PostgreSQL, Kafka, Kafka UI, and the .NET 8 API, waits for infrastructure readiness, and displays endpoints, status, and logs in its dashboard. Swagger/OpenAPI is available at `/swagger` on the `claims-api` endpoint. The equivalent direct command is:

```bash
dotnet run --project src/ClaimsPlatform.AppHost
```

Stop the AppHost with `Ctrl+C`. Aspire stops the containers it started; named data volumes are retained.

The API publishes its OpenAPI document at `/swagger/v1/swagger.json`. Use that document as the source for a generated Angular client when the frontend is added.

Docker Compose remains an infrastructure-only fallback:
```bash
docker compose up -d
```

---

## Next Steps

1. Verify `.\run-dev.ps1` on the owner’s local setup
2. Review the completed Phase 1 backend and its documented delivery/security trade-offs

### Persistence

EF Core migrations are stored in `src/ClaimsPlatform.Infrastructure/Persistence/Migrations`. The migrations create market-aware claim tables, seed all six markets, and add the transactional outbox. `DatabaseInitializer` applies migrations and creates one fictional sample claim per market. The EF command-line tool is pinned in `.config/dotnet-tools.json` to match EF Core 8.

The database can be updated explicitly with:

```powershell
dotnet ef database update --project src/ClaimsPlatform.Infrastructure --startup-project src/ClaimsPlatform.Api
```

Set `ConnectionStrings__claims` for that command when PostgreSQL is not at the design-time default. Normal local activation will run migrations and the idempotent sample seeder through the API under Aspire.

### API requests and development role stub

The API request samples are in `src/ClaimsPlatform.Api/ClaimsPlatform.Api.http`. During Development, provide `X-User-Role`, `X-User-Id`, and `X-Market-Codes`; accepted roles are `Claimant`, `Officer`/`ClaimsOfficer`, and `Manager`. These headers are a development-only stub, not production authentication. All mutating routes require an `Idempotency-Key`. The claimant profile must already exist before submitting a claim.

### Automated integration checks

```bash
dotnet test tests/ClaimsPlatform.Integration.Tests/ClaimsPlatform.Integration.Tests.csproj
```

Testcontainers starts temporary PostgreSQL and Kafka instances for the tests and removes them afterward. Tests cover persistence, Kafka publication through the outbox, the API lifecycle, and role/market boundaries. Docker Desktop must be running; no `docker compose up` step is needed.

---

## AI Working Journal
See `AI_WORKING_JOURNAL.md` for the running log of decisions, challenges and overrides.
