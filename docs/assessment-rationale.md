# Assessment rationale

Use this page to explain the implementation and its trade-offs. Before submission, compare the
assessment PDF's exact wording with the "Requirement" column below, especially where a technology
may be mandatory rather than a design choice.

## Requirement-to-evidence map

| Requirement | Implementation | Evidence to show |
|---|---|---|
| Claimant can submit and follow a claim | Claimant workspace, claim detail, timeline and status lifecycle | [`demo-guide.md`](demo-guide.md), claimant API and lifecycle tests |
| Staff can process claims | Market-specific officer queue, assignment, information requests, assessment and decision | [`demo-guide.md`](demo-guide.md), officer API tests |
| Managers can see workload and exposure | Summary grouped by claim status, market and currency; officer workload | Manager workspace and API tests |
| Claims stay current without manual refresh | Per-claim and portfolio Server-Sent Events | Live-update walkthrough and SSE tests |
| Evidence is available to the reviewer | Any-format uploads on submission or information replies; bounded file count and size; download links | Evidence upload API tests and the upload walkthrough |
| App is practical to run and verify locally | One API, SQLite, seeded fictional users, documented startup and automated checks | [`README.md`](../README.md), [`test-results.txt`](evidence/test-results.txt) |
| Decisions are explainable | ADRs, architecture, API contract and AI working journal record choices and known limitations | [`decisions/`](decisions/), [`architecture.md`](architecture.md), [`ai-journal.md`](ai-journal.md) |

## Why these methods

- **Modular monolith:** one deployable is proportionate to a short assessment and keeps claim state
  and its outbox event in one database transaction. Domain, data, endpoint and event folders retain
  boundaries without adding distributed deployment or transactions.
- **ASP.NET Core minimal API with OpenAPI:** small, explicit endpoints fit the workflow and Swagger
  gives a reviewer a browsable contract. Request validation and lifecycle rules remain enforced by
  the API/domain rather than relying on the Angular form.
- **EF Core and SQLite:** a local file avoids requiring a database server and preserves data across
  restarts. EF Core keeps data access structured. SQLite is a demo choice, not a claim that it
  provides production-scale concurrency; production deployment needs versioned migrations and a
  production database.
- **REST for user actions; transactional outbox for events:** a claimant needs a reference
  immediately and an officer needs a definite assignment result. The outbox records events with
  the state change, avoiding a database/Kafka dual-write. Kafka is optional locally; delivery is
  at-least-once, so consumers must deduplicate.
- **Server-Sent Events:** updates flow from server to browser only, which is sufficient for live
  queues and claim details without a bidirectional WebSocket protocol. The current hub is
  in-process; multiple API instances would need a shared backplane.
- **Angular standalone components and signals:** the three-workspace UI has limited shared state,
  so local signals avoid the additional store and ceremony of a larger state-management library.
- **Explicit demo identities:** fixed fictional IDs make workflows reproducible in the UI, Swagger
  and tests. They are not authentication; production must use verified identity and server-side
  authorization.
- **Any-format evidence uploads with limits:** accepting all formats avoids rejecting a legitimate
  claimant document, while file-size and count limits constrain this local demo. There is no
  malware scanning or object storage, so uploads must remain fictional and non-sensitive.

## Final preparation

1. Check the PDF for mandatory technologies. The current implementation deliberately uses SQLite
   and keeps Kafka optional; explain that as an override only if the assessment permits it.
2. Capture fresh browser evidence for the newest features: upload a file, download it as an
   officer, and attach evidence to an information-request reply. Existing screenshots predate
   these changes.
3. Run the documented test and build commands, then rehearse one complete claim from submission
   through manager visibility and decision.
4. Describe limitations directly. Do not present demo actor IDs, unscanned file uploads, or the
   in-process event hub as production security or scaling solutions.
