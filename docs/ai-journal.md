# AI working journal

A running log of what I asked, what I accepted, what I challenged, and what I overrode.
Written as the work happened, not retrofitted.

---

## Phase 0 — Reframe, reset, and lock decisions (2026-12-06)

**Assessment start:** 12:21 MYT (UTC+08:00), 2026-12-06.

**Goal:** turn an underspecified five-hour brief into a scoped build with decisions that can be
defended, and start a clean history that shows the process.

### What I asked the AI
- Read the assessment brief and separate *what is scored* from *what is listed*.
- Diagnose the existing repository before adding to it.
- Propose a phase plan that fits the hard cap and produces one visible commit per phase.

### What I accepted
- The reframe: the score is decomposition, backend depth, a runnable app, and evidence of AI
  direction — not feature breadth.
- .NET 10 minimal API + EF Core + SQLite. It runs with one command, which protects the
  "working application" deliverable, and the existing SDK is already installed.
- A single modular monolith. Claim state and its event must commit in one transaction; a sprint
  cannot justify distributed transactions.
- Angular 22 standalone + signals for the frontend, with three views in one shell.
- Eight phases, each a branch, a merge commit, and a tag.

### What I challenged
- The previous repository had **two contradictory architectures**. `origin/main` was a 205-file
  .NET/Angular/Postgres/Kafka build, while `main`'s README and six ADRs described Java/Spring
  Boot and the code was .NET + SQLite. Documentation written before code had drifted completely.
- The previous README was titled with the client's brand. The brief forbids proprietary branding,
  so the product is renamed "APAC Claims Platform" and all data is fictional.
- The previous plan was 442 lines before any code. That is the exact over-planning the brief warns
  about, so planning is capped at four short ADRs.

### What I overrode
- **Contract-first OpenAPI code generation** → code-first OpenAPI with a hand-written typed
  Angular client. At twelve endpoints, the generator and its regeneration step cost more time than
  the client it produces. Recorded in ADR 004.
- **Authentication** → explicit actor IDs (`claimantId`, `officerId`). This makes every request
  reproducible in Swagger, which is what manual assessment needs. Recorded as a known limitation.
- **Kafka as a hard dependency** → transactional outbox with Kafka off by default. The broker seam
  is code-complete and configurable, but the app must start on a clean machine.
- **The existing history** → wiped. Two architectures and a 211-file revert tell a confused story.
  The old tree is archived outside the repository; the new history starts at Phase 0.

### Verification
- Confirmed .NET SDK 10.0.404, Angular CLI 22.3.0, Node 24.16, and authenticated GitHub CLI.
- Confirmed the working tree contained only the abandoned rebuild, then re-initialised the repo.
- `git status` clean after the Phase 0 commit.

### Commit
- `chore: initialise clean submission repository`
- `docs: record scope, decisions and locked demo data`

### Next
Phase 1 — scaffold the API, SQLite context, health endpoint, OpenAPI, seed harness, and CI.

---

## Phase 1 — Runnable API skeleton (2026-12-06)

**Goal:** one command starts a real API with a real database, a health probe, Swagger, and CI.

### What I asked the AI
- Scaffold the minimal API, EF Core SQLite context, deterministic seed, and OpenAPI UI.
- Add a test host that uses a throwaway database so tests never touch the demo file.
- Add CI that builds and tests on every push.

### What I accepted
- `dotnet new web` + `dotnet new xunit`, one solution, one API project, one test project.
- Swashbuckle for Swagger UI. A reviewer must be able to click through endpoints, not read JSON.
- `WebApplicationFactory<Program>` plus a per-run temp SQLite file for API tests.
- `EnsureCreated` for schema creation. Migrations are deliberately deferred (ADR 002).

### What I challenged
- The default `dotnet add package` pulled EF Core 11 and MVC Testing 11, which target .NET 11
  and fail on `net10.0`. Pinned both to **10.0.15** to match the installed runtime.
- The first test run passed but exited non-zero: SQLite still held the temp database during
  cleanup. Fixed by calling `SqliteConnection.ClearAllPools()` before deleting, and made deletion
  best-effort so cleanup cannot fail a green run.
- Swagger returned 404 when the compiled DLL was started directly. The cause was the missing
  Development environment, not routing; `dotnet run` and `launchSettings.json` serve it correctly.
  I verified both paths rather than changing the code to hide the symptom.

### What I overrode
- EF migrations → `EnsureCreated`. At six tables and a disposable demo database, migration
  ceremony buys nothing. Recorded as a known limitation, not a silent shortcut.
- A custom Swagger title/config → defaults. Time is better spent on the domain.

### Verification
- `dotnet build` — 0 warnings, 0 errors.
- `dotnet test` — 3 passed, 0 failed.
- Manual: `/health` returned `{"status":"ready"}`, Swagger JSON returned 200, and the seeded
  claimant list returned Alice, Bob and Carol with the fixed IDs from the README.

### Commits
- `chore: scaffold .NET API with EF Core SQLite`
- `feat(api): add health, Swagger and deterministic demo identities`
- `ci: build and test on push`

### Next
Phase 2 — the claim aggregate, state machine, guards, information requests and timeline.

---

## Phase 2 — Claim aggregate and guarded lifecycle (2026-12-06)

**Goal:** make illegal states unrepresentable in code, with every transition named and tested.

### What I asked the AI
- Model the claim as an aggregate with explicit operations, not public status setters.
- Encode the transition table, market checks, assignment rules and decision guards.
- Add a timeline and information-request round trip, then seed six deterministic claims.

### What I accepted
- Explicit verbs: `Assign`, `RequestInformation`, `ProvideInformation`, `Assess`, `Decide`.
- `DomainException` carrying an HTTP status: 409 for illegal state, 403 for actor/market
  violations, 400 for validation, 404 for a missing information request.
- `Version` as an EF concurrency token, incremented on every mutation.
- A 15% reserve derived from estimated liability, overridable in seed data.
- A timeline entry for every transition, written by the same method that changes state.

### What I challenged
- The first seed design returned early if any claimant existed, which would silently skip claims
  after a schema change. Split it into two independent idempotent blocks: people, then claims.
- EF tried to map the computed `InformationRequest.IsOpen` property. Explicitly ignored it;
  it is a projection, not a column.
- SQLite cannot aggregate `decimal` in SQL. Rather than change the domain to `double`, exposure
  will be grouped and summed in memory in Phase 4. Flagged now so the manager query is designed
  around the constraint instead of discovering it later.

### What I overrode
- A generic `PATCH /claims/{id}/status` endpoint → domain verbs. A generic status setter would
  make illegal transitions expressible over HTTP and push the rules into the endpoint layer.
- Full event sourcing → a timeline table. The audit trail is readable in the UI and the outbox
  carries downstream events; rebuilding state from events would not fit the budget.

### Verification
- `dotnet build` — 0 warnings, 0 errors.
- `dotnet test` — 15 passed, 0 failed (lifecycle, market boundary, role, information round trip).
- Fresh database start: `/health` returned ready and `/api/markets` returned 200 after seeding.

### Commits
- `feat(domain): claim aggregate with guarded lifecycle`
- `feat(data): seed six deterministic demo claims`
- `test(domain): cover transitions, market rules and decisions`

### Next
Phase 3 — the claimant HTTP surface: submit, track, list, respond, and decision receipt.

---

## Phase 3 — Claimant HTTP surface (2026-12-06)

**Goal:** a claimant can submit, track, list and answer a request end to end over HTTP.

### What I asked the AI
- Add submit, get, list-by-claimant and information-response endpoints.
- Map domain rule failures to problem details instead of 500s.
- Keep the contract explicit enough for Swagger and curl.

### What I accepted
- Four endpoints under `/api`, DTO records in `Contracts`, and hand-written mapping.
- `201 Created` with a `Location` header on submission.
- Global `IExceptionHandler`s: `DomainException` → its own status code, EF concurrency → 409.
- `DateOnly` and string enums in the JSON contract.
- A `POST` endpoint for the information response rather than a `PATCH`, because it is an action
  with an identity (`informationRequestId`), not a partial update.

### What I challenged
- The API test caught a real SQLite limitation: **`ORDER BY` on `DateTimeOffset` is unsupported**.
  Fixed with a global value converter to a binary integer, so chronological ordering and range
  filtering work. This was found by executing the query, not by reading documentation.
- A late-bound `Guid` on a new timeline entry was sent as `UPDATE`, matched zero rows, and
  surfaced as a concurrency conflict. Root cause: EF treated client-set keys as existing rows.
  Fixed with `ValueGeneratedNever()` on all client-assigned Guid keys. The test caught it; the
  exception handler correctly reported 409 while the real bug was insert/update classification.
- Request validation was initially duplicated in every endpoint. Kept the guards in the domain
  and limited endpoints to identity and market checks, so there is one source of truth.

### What I overrode
- AutoMapper → a 40-line static mapper. Two DTO shapes do not justify a dependency.
- A generic `PATCH /claims/{id}` → the four explicit claimant actions.

### Verification
- `dotnet build` — 0 warnings, 0 errors.
- `dotnet test` — 20 passed, 0 failed (5 new API tests, including market mismatch and wrong owner).
- Manual: submitted a claim against a fresh database, fetched it, listed Alice's claims.

### Commits
- `feat(api): claimant submission, tracking and information responses`
- `test(api): cover claimant submission, tracking and ownership`
- `fix(data): store DateTimeOffset as sortable integers and stop EF updating new child rows`

### Next
Phase 4 — officer queue, assignment conflict handling, assessment, decisions, workload and exposure.

---

## Phase 4 — Officer and manager surface (2026-12-06)

**Goal:** staff can run the claim end to end, and a manager can read live workload and exposure.

### What I asked the AI
- Add a filterable queue, assignment, information request, assessment and decision endpoints.
- Add workload per officer and a portfolio exposure summary by market.
- Keep market isolation enforced on every mutation.

### What I accepted
- One `GET /api/claims` with `status`, `marketCode`, `assignedOfficerId`, `unassigned` and `take`.
  The officer queue and the manager list share it instead of duplicating read models.
- Explicit actor ids in request bodies (`officerId`), consistent with ADR 004.
- Workload and exposure derived from current claims rather than stored snapshots.
- Exposure grouped by market **and** currency; unlike currencies are never added together.
- Domain guards do the work: assignment checks role and market, assessment requires the assigned
  officer, decision requires an assessment.

### What I challenged
- SQLite cannot `SUM(decimal)`. Rather than weaken the domain to `double`, the manager and
  workload aggregates load the small working set and sum in memory. The trade-off is documented
  in the endpoint and scales badly beyond a demo; a production build would store minor units.
- The queue sorts by `ReportedAt` in SQL. That only works because Phase 3 added the
  `DateTimeOffset` converter; without it the query would throw at runtime.
- A second assignment currently returns 409 through the domain guard. The concurrency token also
  covers the true race, where both requests load the claim before either saves.

### What I overrode
- A `WorkloadSnapshot` table and scheduled rollup → derived queries. The snapshot would need a
  scheduler, a staleness policy, and backfill logic for a six-claim demo.
- Separate `GET /officer/{id}/queue` and `GET /manager/claims` endpoints → one filterable queue.

### Verification
- `dotnet build` — 0 warnings, 0 errors.
- `dotnet test` — 27 passed, 0 failed (7 new officer and manager tests).
- Test coverage includes double assignment, cross-market assignment, assess-before-pickup, and
  exposure totals reconciling with the open-claim count.

### Commits
- `feat(api): officer queue, assignment and decision endpoints`
- `feat(api): workload and liability exposure summaries`
- `test(api): cover officer workflow and manager exposure`
- `refactor(api): share claim loading and problem helpers`

### Next
Phase 5 — the transactional outbox and optional Kafka publisher.

---

## Phase 5 — Transactional outbox and optional Kafka (2026-12-06)

**Goal:** every state change emits an integration event without making the request depend on a broker.

### What I asked the AI
- Persist events in the same transaction as the claim change.
- Publish them in the background with retries, and make Kafka optional.

### What I accepted
- An `Outbox` table written through the same `SaveChangesAsync` as the claim, so a crash cannot
  leave a committed claim with a lost event (or the reverse).
- A `BackgroundService` polls unpublished rows every two seconds, publishes, then marks them.
- Two publishers behind `IEventPublisher`: logging (default) and Kafka (`Events:Publisher=Kafka`).
- One small event per command (`claim.submitted`, `claim.assigned`, …) carrying ids rather than a
  full read model, which avoids duplicating the claim into the event stream.
- Failed publishes increment `Attempts` and store `LastError`; after ten attempts the row is
  parked for an operator instead of retrying forever.

### What I challenged
- A background service that shares the request `DbContext` would race with requests and fail on
  disposed scopes. Each poll creates its own scope.
- Publishing inside the request would make the API depend on Kafka latency and availability.
  The outbox is the reason the API stays up when the broker is down.
- At-least-once delivery means consumers must be idempotent. That trade-off is deliberate and
  documented rather than pretending the dispatcher can guarantee exactly-once.

### What I overrode
- A message bus abstraction (MassTransit/Rebus) → a five-method interface. The assessment is
  about the pattern, not the library.
- Kafka as a hard dependency → logging publisher by default, `compose.yaml` for an opt-in broker.

### Verification
- `dotnet build` — 0 warnings, 0 errors.
- `dotnet test` — 29 passed, 0 failed (2 new outbox tests: transactional staging, dispatcher
  marking rows published).
- Manual: started the API without a broker and confirmed requests succeed while events are logged.

### Commits
- `feat(events): transactional outbox with pluggable publisher`
- `feat(events): optional Kafka publisher behind configuration`
- `test(events): verify transactional staging and background dispatch`

### Next
Phase 6 — the Angular workspace with claimant, officer and manager views.

---

## Phase 6 — Angular workspaces (2026-12-06)

**Goal:** give each persona a focused screen over the API, not a generic CRUD table.

### What I asked the AI
- Scaffold Angular 22 with standalone components, signals and lazy routes.
- Build three views: claimant submission and tracking, officer queue and actions, manager
  portfolio and workload.
- Keep the demo personas switchable without a login system.

### What I accepted
- A single shell with a persona selector persisted in `localStorage`; the API still receives
  explicit actor ids on every command.
- Typed `ClaimsApi` service and plain interfaces for the contract, no generated client.
- One reusable `claim-detail-card` shared by the claimant and officer views.
- Hand-written CSS design tokens instead of a component library, so there is no extra runtime
  or theme dependency.
- A dev-server proxy for `/api`; CORS remains configured as a fallback for direct calls.
- Manager view derives all figures from `/api/manager/summary` and `/api/workload`, including
  per-currency totals so SGD and THB are never added together.

### What I challenged
- The first browser pass caught a **stale-detail race**: selecting a queue item left the previous
  claim rendered until the new fetch resolved, so an action clicked quickly would target the old
  claim. Clearing the detail before loading fixes the window. Found by driving the real page,
  not by reading the component.
- The officer queue stayed on "Unassigned" after picking up a claim, leaving an empty list next
  to a populated detail. The view now follows the claim into "My work".
- Full-page screenshots with a sticky header produce misleading overlaps. Visual checks use
  viewport screenshots so the header is judged where it actually renders.

### What I overrode
- A UI kit (Material/PrimeNG) → small CSS tokens and shared classes. The assessment values
  clarity over breadth, and the layout is three screens.
- Client-side routing deep links into per-claim URLs → in-page selection. The brief asks for
  three views, and keeping the URL stable avoids server-side route fallback work in a demo.

### Verification
- `npm run build` — production bundle succeeds, lazy chunks for each view.
- `npx ng test --watch=false` — 2 shell tests pass.
- Browser pass at 1440×1000 and narrow width: submitted a claim, answered an information
  request, assigned and settled a claim, and read the manager dashboard. Zero console errors
  and zero failed requests in each run.
- Screenshots captured for the claimant, officer and manager views as evidence.

### Commits
- `feat(web): scaffold Angular shell with persona-aware navigation`
- `feat(web): claimant submission, tracking and information responses`
- `feat(web): officer queue and claim actions`
- `feat(web): manager portfolio and workload dashboard`
- `ci: build and test the Angular workspace`

### Next
Phase 7 — live updates over server-sent events.

---

## Phase 7 — Live updates over SSE (2026-12-06)

**Goal:** an open claim view reflects an officer's or claimant's change without a refresh.

### What I asked the AI
- Add `GET /api/claims/{claimId}/events` as `text/event-stream`.
- Emit `claim-updated` after any successful mutation, plus a heartbeat.
- Subscribe from the Angular claim views and refetch the claim on each event.

### What I accepted
- A small in-process `ClaimEventHub` with a `Channel` per subscriber, keyed by claim id.
- Endpoints publish the claim id **after** `SaveChangesAsync`, so a subscriber can never read an
  older state than the event implies.
- One loop with a 15-second `WaitToReadAsync` timeout writes either queued events or a
  `: heartbeat` comment. Single writer means SSE frames cannot interleave.
- The Angular `ClaimsApi.watchClaim` wraps `EventSource`; components refetch their own read
  models on the event instead of receiving a second copy of the claim shape.
- Unknown claims return 404 before any stream headers are written.

### What I challenged
- Pushing the whole `ClaimDetail` would create two sources of truth and a second DTO to keep in
  sync. The event carries only the id; the existing GET remains the source of truth.
- An in-process hub is correct for one instance and wrong for a load-balanced one. That limit is
  stated in the class comment rather than hidden.
- The browser reports a `net::ERR_ABORTED` when the previous `EventSource` is closed on claim
  switch. That is normal teardown, not a failed API call; the console stays clean.
- Outbox payloads serialized enums as numbers (`"outcome":0`) while HTTP used names. Now both use
  `JsonStringEnumConverter`, so a consumer sees `"Settled"`.

### What I overrode
- SignalR/WebSockets → SSE. One-way updates need no more, and SSE works through the dev proxy
  with no extra handshake or client package.
- Polling every few seconds → push with heartbeat. Polling would still require a staleness policy
  and would multiply requests per open claim.

### Verification
- `dotnet test` — 31 passed, 0 failed, including a streaming test that assigns a claim and reads
  `claim-updated` from the open response, and a 404 test for an unknown claim.
- Browser: opened Alice's claim, called the assess endpoint from the page, and watched the badge
  change from **Under review** to **Assessed** with the timeline updated and the Live chip active.
- Screenshot captured for `docs/evidence` in Phase 8.

### Commits
- `feat(api): stream claim updates over server-sent events`
- `feat(web): subscribe open claim views to live updates`
- `test(api): cover the SSE stream and unknown claim`
- `fix(events): serialize outbox enums as names`

### Next
Phase 8 — the demo guide, evidence pack and final README pass.

---

## Phase 8 — Demo guide, evidence and final pass (2026-12-06)

**Goal:** make the build reviewable without a walkthrough from me: start it, follow the script,
see the proof.

### What I asked the AI
- Write a ten-minute demo guide covering every persona and the failure cases.
- Capture screenshots of each workspace, Swagger and a live update.
- Record the exact test and build output as a file in the repository.
- Do a final README pass and close out the status table.

### What I accepted
- `docs/demo-guide.md` with fixed identities, seeded claim table, six numbered scenarios and a
  table of expected failures (403/409/404), plus curl examples.
- `docs/evidence/` with six 1440×1000 screenshots and `test-results.txt` captured from a real run.
- `docs/evidence/README.md` indexes each screenshot and maps test suites to what they cover.
- Three more tests while closing gaps: settled claims are terminal, only the assigned officer can
  request information, and a claimant list never includes another claimant's claim. Total is now
  **34 API/integration tests + 2 Angular tests**.
- Swagger now has a product title and description instead of the default document title.
- The officer queue prefers an actionable (non-closed) claim when it first loads, so the detail
  pane is useful immediately instead of showing a settled claim at the top.

### What I challenged
- A screenshot of a page is weak evidence on its own. The guide pairs each screen with the state
  transition it demonstrates and the guard it exercises.
- Capturing the evidence once by hand goes stale. `test-results.txt` is generated from the same
  commands a reviewer runs, and the README points at both suites.
- The first officer screenshot selected the first row by list order, which could be a settled
  claim. Selection now prefers an open claim; the queue order stays newest-first.

### What I overrode
- A generated PDF or slide deck → Markdown plus screenshots. It diffs, links and stays current.
- Browser-driven end-to-end tests for every scenario → API integration tests plus a scripted
  manual browser pass. The cost of a stable Playwright suite was not justified for a take-home,
  and the manual pass is recorded with screenshots.

### Verification
- `dotnet test` — 34 passed, 0 failed.
- `npm run build` — production bundle succeeds with lazy chunks per view.
- `npx ng test --watch=false` — 2 tests pass.
- Browser pass at 1440×1000 for claimant (including an open information request), officer queue,
  manager dashboard, Swagger, and a live SSE update.
- Console errors: 0. The only failed requests are aborted `/events` streams from closing an
  `EventSource`, documented in the guide.

### Commits
- `test(api): cover terminal decisions, request ownership and claimant scoping`
- `feat(web): prefer an actionable claim when the officer queue loads`
- `docs: add demo guide, evidence pack and final README pass`
- `docs(api): describe the OpenAPI document`

### Next
Assessment complete. The build stops here at the five-hour cap.

---

## Follow-up — Travel-market claims and live staff workspaces (2026-12-06)

These are user-directed changes after the assessment build was completed. Prompt times below
are the timestamps shown in the user's local timezone (UTC+08:00).

### Prompt log

| Prompt time (UTC+08:00) | User request |
|---|---|
| 14:05:28 | Allow a claimant to choose a different incident market when travelling, without changing their user identity. |
| 14:14:07 | Make new claims visible to officers and managers in real time, and let an officer assess the claim. |
| 14:19:33 | Update the AI journal and documentation, and record when the prompts were sent. |

### What changed

- Added an incident-market selector for all six supported markets. The claimant's home market stays
  unchanged; the claim's market determines its currency, reference prefix and matching officer
  queue.
- Added a portfolio SSE stream in addition to the existing per-claim stream. New submissions and
  subsequent claim changes notify connected officer and manager workspaces.
- The officer workspace opens on **Unassigned**, making incoming work visible by default. It
  refreshes its current queue on portfolio events; assigning a claim moves the officer into **My
  work** as before.
- The manager summary and workload reload on each portfolio event without a blocking loading
  screen. A Live indicator reflects the active client-side subscription.
- Updated the demo walkthrough to demonstrate Alice submitting a Thailand incident and Devi
  receiving, assigning and assessing it while the manager dashboard updates.
- The default officer persona's queue was limited to that officer's home market, which hid a
  travel claim filed in another market. Added a **Review market** selector across all six markets,
  made non-home-market claim details explicitly read-only, and sorted the queue newest-first.
- Changing the active officer persona resets the review market to that officer's assigned market;
  server-side assignment and lifecycle market guards remain authoritative.

### Verification

- `dotnet test` — 35 passed, 0 failed, including a portfolio-stream test for a new submission.
- `npm run build` — succeeded.
- `npx ng test --watch=false` — 2 passed.
- Portfolio SSE fan-out is in-process for the single-instance demo. Multi-instance hosting needs
  a shared backplane; this limitation is documented in the architecture and API contract.
- `GET /api/claims` returns newest claims first; a focused API test verifies queue ordering.

### Commits

- `dfa2206` — allow cross-market incident submission.
- `c38efa1` — stream live claim activity to staff workspaces.

---

## Follow-up — Cross-market officer review (2026-12-06)

Prompt time below is the timestamp shown in the user's local timezone (UTC+08:00).

### Prompt log

| Prompt time (UTC+08:00) | User request |
|---|---|
| 14:28:00.059 | The officer cannot find the latest claimant claim; add a way to change markets for review and record the prompt as a challenge/override. |

### What I challenged

- The fixed officer-market queue was correct for mutation authorization but too restrictive for
  discovering claims created while a claimant was travelling. Review visibility and permission to
  change a claim are separate concerns.
- An oldest-first queue made the newest claim harder to notice even within the selected market.

### What changed

- Added a **Review market** filter for all six supported markets. Switching away from the selected
  officer's home market displays matching claims in read-only mode.
- Returning to an officer persona assigned to the claim market enables the existing assign,
  request-information, assessment and decision workflow.
- The officer queue is now sorted newest-first; the default unassigned queue brings incoming work
  into view.
- Updated the API contract, README and demo guide to explain cross-market review versus market-bound
  actions.

### Verification

- `dotnet test` — 36 passed, 0 failed.
- `npm run build` — succeeded.
- `npx ng test --watch=false` — 2 passed.

---

## Follow-up — Demo identities across all six markets (2026-12-06)

Prompt time below is the timestamp shown in the user's local timezone (UTC+08:00).

### Prompt log

| Prompt time (UTC+08:00) | User request |
|---|---|
| 14:37:11.968 | Add sample IDs for claimant and officer personas covering all six markets, with one global manager. |

### What changed

- Added one fixed claimant and one fixed officer persona for SG, TH, MY, HK, ID and VN; retained
  the existing additional SG claimant and one all-market manager.
- Added each persona to the Angular header selector and the API's existing demo identity lists.
- Made identity seeding additive and idempotent: existing demo databases receive missing identities
  on startup without deleting or resetting their claims.
- Updated the README and demo guide with every ID, and clarified the seed behavior in the
  architecture documentation.

### Verification

- `dotnet test` — 37 passed, including checks for six-market identity coverage and additive
  idempotent seeding into an existing database.
- `npm run build` — succeeded.
- `npx ng test --watch=false` — 2 passed.

---

## Follow-up — Evidence uploads in any format (2026-12-06)

### Prompt log

| Prompt time (UTC+08:00) | User request |
|---|---|
| 14:53:35.135 | Add a section for uploading evidence files in any format. |
| 15:11:11.374 | Commit the evidence-upload changes to GitHub. |

### Scope confirmed

- Enable uploads both when submitting a claim and when replying to an officer's information
  request.
- Accept any file format, with a maximum of 25 MB per file and 5 files per claim.

### What changed

- Added evidence selectors to the claimant submission and information-reply forms. Claimants see
  selected filenames, file sizes and upload limits.
- Added multipart API routes for claim submissions and information replies, plus a download route.
  Evidence metadata is returned in claim detail for claimant and officer review.
- Store evidence bytes separately from metadata in SQLite. Create the evidence tables idempotently
  at startup so existing local databases gain the feature without a reset.
- Serve downloads as generic attachments, cap request payloads, and document the demo's lack of
  authentication and malware scanning. The UI warns against uploading sensitive real documents.
- Updated the README, API contract, architecture, demo guide and verification evidence.

### Verification

- `dotnet test --configuration Release -p:UseAppHost=false` — 40 passed, including any-format
  uploads, downloads, information-request attachments and file-limit rejection.
- `npm run build` — succeeded.
- `npx ng test --watch=false` — 2 passed.


---

## Follow-up — Assessment readiness review (2026-12-06)

### Prompt log

| Prompt time (UTC+08:00) | User request |
|---|---|
| 15:13:35.244 | Review the assessment PDF and advise on next steps, documentation and rationale for the chosen methods. |
| 15:18:05.460 | Commit the assessment-rationale documentation to GitHub. |
| 15:20:30.546 | Remove the final-preparation section from the assessment rationale and commit the update. |
| 16:24:23.622 | Add a demo-guide note for using an alternate UI port when the default is occupied, then commit it. |

### What changed

- Added [`docs/assessment-rationale.md`](assessment-rationale.md), mapping assessment outcomes to
  implementation and evidence, and summarizing technology choices and trade-offs.
- Linked the rationale from the README.
- Flagged the SQLite/Kafka choices for a final check against any mandatory technology wording in
  the assessment brief; documented that current screenshots predate evidence uploads.

### Local UI port note

- Documented that the Angular UI normally uses port 4200, but can use the alternate port printed
  by Angular when 4200 is occupied. The API and Swagger remain on port 5080.



