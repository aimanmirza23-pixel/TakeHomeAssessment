# AI working journal

A running log of what I asked, what I accepted, what I challenged, and what I overrode.
Written as the work happened, not retrofitted.

---

## Phase 0 — Reframe, reset, and lock decisions (2026-12-06)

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
