# Demo guide

A ten-minute walkthrough of the claimant, officer and manager workspaces. Everything is seeded
locally with fictional data; there is no login and no external service.

## Prerequisites

- .NET 10 SDK
- Node 24

## Start

Open two terminals and make sure they are at the repository root:

```powershell
cd C:\Users\Acer\Downloads\Claim-platform
```

Terminal 1 — API:

```powershell
cd C:\Users\Acer\Downloads\Claim-platform\src\ClaimsPlatform.Api
dotnet run
```

Terminal 2 — UI:

```powershell
cd C:\Users\Acer\Downloads\Claim-platform\web
npm install
npm start
```

| Surface | URL |
|---|---|
| Web app | http://localhost:4200 |
| Swagger UI | http://localhost:5080/swagger |
| Health | http://localhost:5080/health |

The UI normally starts at **http://localhost:4200**. If that port is already in use, Angular may
ask to use another port; choose **Yes**, then open the UI address printed in the terminal (for
example, `http://localhost:4201`). The API and Swagger remain on port 5080.

Reset the demo at any time: stop the API, delete `src/ClaimsPlatform.Api/claims.db`, and start it
again. The seeder restores the fixed identities and recreates the six claims below. Existing
databases receive missing identities on API startup without needing a reset.

## Fixed identities

| Persona | ID | Role | Market |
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

Each market has a claimant and an officer; Lin Zhao is the single manager with an all-market view.
The header persona selector uses these identities. Selection is remembered in `localStorage`.

## Seeded claims

| Claim | Claimant | Market | Type | State | Officer |
|---|---|---|---|---|---|
| `aaaaaaaa-0000-0000-0000-000000000001` | Alice | SG | Motor | Submitted | — |
| `aaaaaaaa-0000-0000-0000-000000000002` | Alice | SG | Property | Under review | Chen |
| `aaaaaaaa-0000-0000-0000-000000000003` | Bob | TH | Motor | Information needed | Devi |
| `aaaaaaaa-0000-0000-0000-000000000004` | Bob | TH | Property | Assessed | Devi |
| `aaaaaaaa-0000-0000-0000-000000000005` | Alice | SG | Motor | Settled | Chen |
| `aaaaaaaa-0000-0000-0000-000000000006` | Carol | SG | Property | Rejected | Chen |

## Walkthrough

### 1. Claimant submits a claim

1. Open **http://localhost:4200/claimant**. Alice is selected by default.
2. Click **+ New claim**.
3. Keep **Singapore** as the incident market, or choose another market such as **Thailand** to
   demonstrate a claim filed while travelling.
4. Enter incident date `2026-12-01`, a short description, and an estimated liability of `2750`.
5. Optionally add supporting evidence in any file format. Each file can be up to 25 MB and each
   claim can have up to 5 files total. This demo stores uploads locally; use fictional data only
   and do not upload sensitive real-world documents.
6. Submit. The new claim appears at the top of the list with status **Submitted**, a generated
   reference such as `CLM-SG-20261206-A42EA4`, and a confirmation message.
7. Click the claim. The detail panel shows the description, reserve amount, first timeline entry
   and downloadable evidence.

**What this proves:** market-scoped submission, reference generation, reserve calculation, a
transactional outbox row, and the claimant's own list.

### 2. Officer picks the claim up

1. Switch to the **Officer** tab. Chen Wei is selected, with Singapore as the review market.
2. Change **Review market** to Thailand. The claim from step 1 appears at the top of the queue.
   Chen can inspect it, but the detail is read-only because his assigned market is Singapore.
3. Choose Devi Nair in the **Acting as** selector. The review market switches to Thailand.
4. Open **Unassigned**, select the claim, then click **Assign to me**.

The claim moves to **Under review**, and the queue follows it into **My work**. The claimant's
open view, officer queue and manager portfolio also refresh over SSE as claims change.

**What this proves:** newest-first queue ordering, cross-market review visibility, market isolation
on assignment, the state guard that prevents a second pick-up, and the live channel.

### 3. Officer requests information, claimant replies

1. With the claim open as Chen, click **Request information**.
2. Ask for a repair quote and photos, then send.
3. Switch to **Claimant** and choose Bob Lim. Open the claim marked **Information needed**.
4. Type a response, optionally attach evidence in any format, and click **Send response**.

The claim returns to **Under review**, both timelines record the exchange, and uploaded files
appear under **Evidence** for the claimant and reviewing officer.

**What this proves:** the information-request sub-entity, ownership checks (another claimant gets
403), state transitions, and readable history.

### 4. Officer assesses and decides

1. Back as Chen, open the claim. Click **Record assessment**.
2. Enter `2500` and a note, then save. The claim becomes **Assessed**.
3. Click **Record decision**, choose **Settle**, add a reason, and submit.
4. As Alice, reopen the claim. The decision receipt shows the amount, reason and decision time.

**What this proves:** assessment requires the assigned officer; a decision requires an
assessment; settlement is terminal; the claimant sees the outcome.

### 5. Manager reads the book

1. Open the **Manager** tab.
2. Read total/open/unassigned counts, status mix, exposure by market and currency, and officer
   workload.
3. Keep the manager view open while an officer changes a claim; the summary refreshes automatically.

All supported market currencies are reported separately. Unlike currencies are never added
together.

### 6. Live update in two windows

1. Open the claimant workspace as Alice and the officer workspace as Devi (TH) in separate
   windows. The officer's **Unassigned** queue is selected by default.
2. Keep the manager workspace open in a third window if desired.
3. Submit a claim as Alice and choose **Thailand** as its incident market.
4. The new claim appears in Devi's queue without a refresh, and the manager totals and THB exposure
   update automatically.
5. As Devi, assign the claim and record an assessment. The manager view refreshes again, while
   Alice's open claim view shows the updated status and timeline.

The browser may report an aborted `/events` request when a view closes its live connection. That
is the `EventSource` closing, not a failed API call.

## Swagger and curl

Swagger exposes every endpoint with example schemas. Useful calls for manual checks:

```powershell
# Any claim, full detail
curl.exe -s http://localhost:5080/api/claims/aaaaaaaa-0000-0000-0000-000000000003

# Alice's claims
curl.exe -s http://localhost:5080/api/claimants/11111111-1111-1111-1111-111111111001/claims

# SG queue, unassigned only
curl.exe -s "http://localhost:5080/api/claims?marketCode=SG&unassigned=true"

# Workload and portfolio
curl.exe -s http://localhost:5080/api/workload
curl.exe -s http://localhost:5080/api/manager/summary

# Live stream (leave running, then change the claim from Swagger or another shell)
curl.exe -N http://localhost:5080/api/claims/aaaaaaaa-0000-0000-0000-000000000002/events
```

For POST bodies, use Swagger or the typed forms in the UI. `docs/api-contract.md` has the full
request and response shapes.

## Expected failure cases

| Attempt | Result |
|---|---|
| Submit with an unknown incident market | `400 unknown market` |
| Another claimant answers Bob's request | `403` |
| Assign a claim twice | `409` |
| Devi (TH) picks up an SG claim | `403` |
| Assess before assignment | `409` |
| Unknown claim id | `404` |
| Upload a zero-byte or over-25-MB file | `400` |
| Upload more than 5 files to a claim | `400` |

## Evidence

See [`docs/evidence`](evidence/README.md) for screenshots and recorded test output.
