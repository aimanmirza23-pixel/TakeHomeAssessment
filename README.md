# APAC Claims Platform

Local-only full-stack assessment demo for a fictional six-market claims workflow. Use fictional data only; do not add proprietary material or branding, and do not publicly host the application.

## Delivered scope

- **Phase 1:** .NET 8 modular API, domain lifecycle, PostgreSQL persistence, transactional outbox, Kafka event publishing, OpenAPI, idempotency, and market-boundary checks.
- **Phase 2:** Angular claimant portal with decision receipt, claims officer workbench with team-performance metrics, and manager liability/workload view.
- **Phase 3 Step 12:** handover documentation and a [demo checklist](DEMO_CHECKLIST.md).

## Architecture decisions

- Keep one backend service with clear Domain, Application, Infrastructure, and API boundaries. REST handles user actions and queries; Kafka carries downstream domain events.
- Write claim changes and outbox records in one PostgreSQL transaction. A background dispatcher publishes asynchronously and retries failures.
- Use .NET Aspire as the default local orchestrator for PostgreSQL, Kafka/Kafka UI, the API, and Angular. Testcontainers provides disposable infrastructure for integration tests. Docker Compose remains an optional infrastructure-only fallback.
- Treat `MarketCode` as a first-class claim boundary and enforce market access in application/API queries. The manager view groups exposure by market and currency; it does not add unlike currencies.
- Use the API's OpenAPI document as the frontend contract. `ng-openapi-gen` generates Angular request functions and models; `ClaimsApiService` validates optional generated response fields before returning feature models.
- Keep all sample profiles and claims fictional and seeded. Claimant onboarding is not part of this assessment.

See [ARCHITECTURE.md](ARCHITECTURE.md) for the detailed API, domain, event, and persistence design, and [AI_WORKING_JOURNAL.md](AI_WORKING_JOURNAL.md) for the decisions and overrides as they occurred.

## Known limitations

- The role and market headers are a development preview stub, **not authentication or authorization for production**. Do not expose this application publicly.
- Market isolation is logical and enforced through application/API checks; database row-level security is not configured.
- Kafka delivery is at-least-once. A crash after Kafka accepts an event but before the outbox row is marked published can cause a duplicate; downstream consumers must deduplicate by `event-id`. A dead-letter workflow and outbox-lag metrics are not included.
- Kafka events are available for downstream consumers; notification, analytics, and finance consumers are not implemented.
- There is no claimant onboarding, document upload, SSO, currency conversion, or production deployment.
- The generated client must be regenerated when the API contract changes. The generation command reads the local OpenAPI endpoint; it is not a build-time network dependency.

## Prerequisites

- Docker Desktop with Docker Engine running
- .NET 10 SDK for the Aspire AppHost and .NET 8 runtime for the API
- Node.js 24.15 or newer and npm

## Run the full local stack

From the repository root in PowerShell:

```powershell
.\run-dev.ps1
```

Aspire starts PostgreSQL 16, Kafka with Kafka UI, the API, and the Angular development server; it waits for the database and broker and shows endpoints, health, and logs in its dashboard. Swagger is available from the `claims-api` endpoint at `/swagger`, and the OpenAPI document is at `/swagger/v1/swagger.json`.

Stop the AppHost with `Ctrl+C`. Aspire stops its processes and containers; its PostgreSQL data volume is retained. The launcher checks the required .NET, Docker, Node.js, and npm tools before starting.

For frontend-only work, first start the API and its dependencies, then run in a second terminal:

```powershell
Set-Location frontend
npm ci
npm start
```

Open the frontend endpoint shown by Aspire (normally `http://localhost:4200`). The Angular proxy forwards `/api/**` to the API; when run outside Aspire, its default target is `http://localhost:5051`.

To regenerate the typed client after API changes, ensure the API is running at the URL configured in `frontend/ng-openapi-gen.json`, then run:

```powershell
Set-Location frontend
npm run api:generate
```

## Verification

From the repository root:

```powershell
dotnet build ClaimsPlatform.sln
dotnet test ClaimsPlatform.sln
```

`dotnet test` includes Testcontainers integration tests and requires Docker Desktop; those tests create and clean up their own PostgreSQL and Kafka containers.

From `frontend/`:

```powershell
npm ci
npm test -- --watch=false
npm run build -- --configuration production
```

The repository uses a readable, stage-by-stage commit history; inspect it with `git log --oneline`.

## Assessment boundaries

The role switcher and seeded records are for a local fictional demo only. Do not use real claimant data, proprietary insurer material, or third-party branding assets. Do not publicly host or deploy this application.
