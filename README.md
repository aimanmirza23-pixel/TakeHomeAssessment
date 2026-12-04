# APAC Claims Platform

Young Graduate Programme – Take-Home Assessment (Full-stack Developer)

**Stack (locked):**
- Backend: C# / .NET 8
- Local orchestration: .NET Aspire AppHost 13.6.5 (.NET 10)
- Database: PostgreSQL 16
- Messaging: Apache Kafka (KRaft)
- Frontend: Angular 22 (standalone application)
- Architecture: Single service + well-defined domain events

---

## Current Status

Phase 1 backend implementation is complete. The persistence path writes domain events to a PostgreSQL outbox in the same transaction as claim changes, and a background dispatcher retries Kafka delivery. All six Testcontainers integration tests passed in the previous full run, including the claim lifecycle, outbox-to-Kafka delivery, and market-boundary checks. The Aspire launcher was not rerun as part of this follow-up.

Phase 2 Step 8 is implemented: the Angular workspace has development/production environments, an API proxy, a development-only role and market context, and a correlation/role-header interceptor. Aspire starts the Angular dev server alongside the backend, installing npm dependencies as needed. Its production build and six focused tests passed during Step 8 validation. Step 8 is complete.

Phase 2 Step 9 is implemented: the claimant portal uses fictional seeded profiles to submit claims, view a market-scoped claim list and detail, and answer information requests. A read-only development endpoint exposes only the seeded profile ID, name, and market; claimant listing is scoped by both claimant ID and market. Claimant onboarding remains out of scope.

Phase 2 Step 10 is implemented: officers have a filterable, paginated market worklist, claim details and lifecycle actions, and a workload summary. The shared summary endpoint now permits officers to query only their authorized markets while managers retain cross-market access.

Phase 2 Step 11 is implemented: managers can review liability exposure per market and currency alongside cross-market workload counts. It reuses the existing REST endpoints and does not combine unlike currencies. The Angular app now uses a generated typed client from OpenAPI; generated optional response fields are checked before being exposed to feature code.

### Assessment-use restrictions

Use fictional claim/person data only. Do not include proprietary insurer information or branding assets, and do not publicly host the application. Keep the assessment demo local/private.

### Solution Layout

```
claims-platform/
├── ClaimsPlatform.sln
├── frontend/                    # Angular workspace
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
- Node.js 24.15+ (for Angular 22)

### Start the full local stack
```bash
.\run-dev.ps1
```

Aspire starts PostgreSQL, Kafka, Kafka UI, the .NET 8 API, and the Angular development server. It waits for the database and broker, installs frontend packages through npm, and displays endpoints, status, and logs in its dashboard. Swagger/OpenAPI is available at `/swagger` on the `claims-api` endpoint. The equivalent direct command is:

```bash
dotnet run --project src/ClaimsPlatform.AppHost
```

Stop the AppHost with `Ctrl+C`. Aspire stops its processes and containers; named database volumes are retained.

The API publishes its OpenAPI document at `/swagger/v1/swagger.json`. The frontend client is generated from this contract after the feature routes settle. Swagger documents enums as strings to match the API's JSON serialization.

### Run only the Angular workspace (optional)

For frontend-only work, install dependencies and start Angular in a second terminal:

```powershell
cd frontend
npm ci
npm start
```

Open `http://localhost:4200`. Without Aspire, the proxy defaults to the API at `http://localhost:5051`; under Aspire it uses the API endpoint supplied by the AppHost. Browser calls remain same-origin and need no separate CORS setup. The development role switcher supplies the API's role stub headers only in development; it is not authentication, and production builds remove those headers.

The workspace checks are:

```powershell
npm test -- --watch=false
npm run build
npm run build -- --configuration production
```

Docker Compose remains an infrastructure-only fallback:
```bash
docker compose up -d
```

---

## Next Steps

All planned Phase 2 feature steps (8–11) are implemented. The next action is owner review and a local walkthrough; keep the assessment demo private and do not deploy it publicly.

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
