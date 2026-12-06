# ADR 002 — SQLite with EF Core

## Status
Accepted.

## Context
The app must start locally with minimal ceremony, and the reviewer may have no database server.
The domain is small: claimants, officers, claims, information requests, timeline entries, outbox.

## Options

| Option | Trade-offs |
|---|---|
| SQLite file | Zero install, one file, real SQL and transactions, easy reset; single writer |
| PostgreSQL in Docker | Closer to production, JSONB and row-level features; requires Docker and startup wait |
| In-memory only | Fastest tests, but the app loses state on restart and cannot demonstrate persistence |

## Decision
SQLite through EF Core, with a file beside the API. Tests use a temporary database file.

## Rationale
- "Working application that can be started locally" is a scored deliverable; SQLite protects it.
- The schema and queries stay provider-neutral enough to move to PostgreSQL later.
- A file database proves persistence across restarts, which an in-memory store does not.

## Consequences
- Positive: `dotnet run` is the whole setup, and `claims.db` can be deleted to reset the demo.
- Negative: no row-level security and limited write concurrency. Schema creation uses
  `EnsureCreated` for the demo; a production build would use versioned migrations.
