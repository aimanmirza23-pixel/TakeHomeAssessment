# APAC Claims Platform

Local-only claims workflow demo for a fictional APAC insurer writing business in six APAC markets.
Claimants report incidents and track claims; claims officers work a live, market-specific queue
and decide outcomes; managers see live workload and liability exposure. One Angular application
serves all three personas.

**Fictional data only. No authentication. Do not publicly host this application.**

## Brief

Build a claims platform in a 2–3 hour sprint (5 hour hard cap) from a deliberately
underspecified brief. The assessed work is decomposition, defensible backend depth, a
runnable local app, and evidence of how AI was directed, challenged, and overridden.

Functional scope:

- **Claimant** — report an incident, attach evidence in any file format, track a claim, respond to an information request with more evidence, and receive a decision.
- **Officer** — pick up an incoming claim, review and assess it, progress it to settlement or rejection, see team workload.
- **Manager** — real-time outstanding claims and liability exposure across markets.

## Stack (locked)

| Concern | Choice | Why |
|---|---|---|
| Backend | .NET 10 minimal API, single deployable | Fast to run, folder-level module boundaries, no build orchestration |
| Persistence | EF Core + SQLite file | Zero setup on a clean machine; schema is provider-portable |
| Frontend | Angular 22 standalone components + signals | Preferred by the brief; one app, three role views |
| API contract | Code-first OpenAPI, hand-written typed Angular client | Contract-first codegen cost more time than it saved at this scale |
| Async | Transactional outbox; optional Kafka publisher | Same-transaction durability, Kafka off by default so the app runs anywhere |
| Real time | Server-Sent Events | Per-claim updates plus portfolio events for live staff queues and manager summaries |

## Build status

| Phase | Scope | Status |
|---|---|---|
| 0 | Scope, decisions, sample data contract | done |
| 1 | Runnable API skeleton, SQLite, OpenAPI, CI | done |
| 2 | Domain lifecycle and guarded transitions | done |
| 3 | Claimant API | done |
| 4 | Officer queue, decisions, workload and exposure | done |
| 5 | Transactional outbox and optional Kafka | done |
| 6 | Angular claimant, officer and manager views | done |
| 7 | Live updates over SSE | done |
| 8 | Tests, demo guide and evidence pack | done |

## Run locally

Prerequisites: .NET 10 SDK and Node 24.

Terminal 1 — API on port 5080:

```powershell
cd src/ClaimsPlatform.Api
dotnet run
```

Terminal 2 — Angular UI on port 4200:

```powershell
cd web
npm install
npm start
```

Open **http://localhost:4200** and switch between the Claimant, Officer and Manager tabs. A
claimant can choose the incident market independently of their home market; the claim uses the
incident market's currency and is routed into that market's officer queue. Officer queues and the
manager summary refresh over SSE when a claim is submitted or changed. The dev server proxies
`/api` to the API, so both processes are needed for the UI.
Officers can change the **Review market** filter to inspect other market queues; those claims are
read-only unless the selected officer persona belongs to that market.
Claimants can attach any file format when submitting a claim or replying to an officer. Each file
is limited to 25 MB, with up to 5 files per claim; attached files are available for download in
claim detail.

| Endpoint | URL |
|---|---|
| Web app | http://localhost:4200 |
| API | http://localhost:5080 |
| Swagger UI | http://localhost:5080/swagger |
| OpenAPI document | http://localhost:5080/swagger/v1/swagger.json |
| Health | http://localhost:5080/health |

`dotnet run` reads `launchSettings.json`, which sets the Development environment and port 5080.
The SQLite file `claims.db` is created beside the API on first run; delete it to reset the demo.

### Events

Every claim command writes an outbox row in the same transaction. A background dispatcher
publishes it and marks it, so the API keeps working when no broker is running. The default
publisher writes to the log. To send to Kafka instead:

```powershell
docker compose up -d
$env:Events__Publisher = "Kafka"
cd src/ClaimsPlatform.Api; dotnet run
```

Delivery is at-least-once; consumers should treat `eventId` as the idempotency key.

## Sample identities for manual testing

These IDs are fixed in the seed data and are safe to paste into Swagger, curl, or the UI.

| Persona | ID | Group | Market |
|---|---|---|---|
| Alice Tan | `11111111-1111-1111-1111-111111111001` | Claimant | SG |
| Bob Lim | `22222222-2222-2222-2222-222222222002` | Claimant | TH |
| Carol Wong | `66666666-6666-6666-6666-666666666006` | Claimant | SG |
| Nadia Ismail | `77777777-7777-7777-7777-777777777007` | Claimant | MY |
| Wai Lam | `88888888-8888-8888-8888-888888888008` | Claimant | HK |
| Dewi Putri | `99999999-9999-9999-9999-999999999009` | Claimant | ID |
| Minh Tran | `aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa` | Claimant | VN |
| Chen Wei | `33333333-3333-3333-3333-333333333003` | Officer | SG |
| Devi Nair | `44444444-4444-4444-4444-444444444004` | Officer | TH |
| Aisha Rahman | `77777777-7777-7777-7777-777777777107` | Officer | MY |
| Maya Chan | `88888888-8888-8888-8888-888888888108` | Officer | HK |
| Agus Santoso | `99999999-9999-9999-9999-999999999109` | Officer | ID |
| Linh Nguyen | `bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb` | Officer | VN |
| Lin Zhao | `55555555-5555-5555-5555-555555555005` | Manager | All markets |

## Seeded claims

| Claim ID | Claimant | Market | Type | Status | Assigned |
|---|---|---|---|---|---|
| `aaaaaaaa-0000-0000-0000-000000000001` | Alice | SG | Motor | Submitted | — |
| `aaaaaaaa-0000-0000-0000-000000000002` | Alice | SG | Property | UnderReview | Chen |
| `aaaaaaaa-0000-0000-0000-000000000003` | Bob | TH | Motor | InformationRequested | Devi |
| `aaaaaaaa-0000-0000-0000-000000000004` | Bob | TH | Property | Assessed | Devi |
| `aaaaaaaa-0000-0000-0000-000000000005` | Alice | SG | Motor | Settled | Chen |
| `aaaaaaaa-0000-0000-0000-000000000006` | Carol | SG | Property | Rejected | Chen |

Seeding is idempotent: missing demo identities are added on startup, while the six example claims
are created only when the claims table is empty. Restart the API to add the new identities to an
existing database; no reset is needed. Delete `claims.db` only to reset the demo claims.

## Manual test path

1. **Claimant** — choose Alice, submit a motor claim with Thailand as its incident market, open it,
   and confirm it appears in her list.
2. **Officer** — as Chen, change **Review market** to Thailand and see Alice's new claim at the top
   of the queue. It is read-only for Chen; choose Devi to pick it up and request information.
3. **Claimant again** — choose Alice, answer the information request, and return to the officer
   workspace.
4. **Officer** — assess and settle the claim.
5. **Manager** — keep the dashboard open and confirm totals, unassigned work and THB exposure
   update automatically as the claim moves through the workflow.

The full walkthrough, including expected failure cases, is in [`docs/demo-guide.md`](docs/demo-guide.md).
Screenshots and recorded test output live in [`docs/evidence`](docs/evidence/README.md).
The implementation rationale and final preparation checklist are in
[`docs/assessment-rationale.md`](docs/assessment-rationale.md).

## Evidence upload limits

Evidence accepts any file extension and MIME type, up to 25 MB per file and 5 files per claim.
Files are stored in the local SQLite database. This is a local demo without authentication or
malware scanning; use fictional data and do not upload sensitive real-world documents.

## Deliberately out of scope

Authentication and SSO, malware scanning, object storage, notifications, multi-service deployment,
Docker and Aspire orchestration, currency conversion, production migrations, and any hosted demo.
These are cuts, not omissions; each is recorded in `docs/decisions/`.

## Repository map

```
src/ClaimsPlatform.Api/     .NET minimal API
  Domain/                   entities, market catalogue, lifecycle guards
  Data/                     EF Core context and deterministic seed data
  Endpoints/                claimant, officer, manager and demo routes
  Events/                   outbox, dispatcher, portfolio SSE hub, optional Kafka publisher
tests/ClaimsPlatform.Api.Tests/   domain, API, outbox and SSE tests
web/                        Angular 22 application
docs/                       architecture, API contract, ADRs, AI journal, demo guide, evidence
```
