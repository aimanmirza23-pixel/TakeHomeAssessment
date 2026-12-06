# Evidence pack

Screenshots and recorded checks from the assessment build. All data is fictional and produced by
the local seeder.

## Screenshots

| File | What it shows |
|---|---|
| `01-claimant.png` | Alice's claimant workspace: open/settled counts, claim list, selected claim detail |
| `02-claimant-information-request.png` | Bob answering an open information request, with the request and timeline visible |
| `03-officer-queue.png` | Chen's SG queue, scope and status filters, and an actionable claim detail |
| `04-manager-portfolio.png` | Portfolio KPIs, exposure by market and currency, status mix, officer workload |
| `05-swagger.png` | Swagger UI with the claimant, officer, manager, demo and live endpoints |
| `06-live-update.png` | A claimant view updating from **Under review** to **Assessed** without a refresh, Live chip active |

Screenshots were captured at 1440×1000 in headless Chromium against the running API and Angular
dev server.

## Automated tests

See [`test-results.txt`](test-results.txt) for the recorded output.

| Suite | Tests | Covers |
|---|---|---|
| Domain lifecycle | 14 | submit, assign, request/provide information, assess, decide, guards, terminal state |
| Claimant API | 9 | submit/track/list, cross-market travel incidents, evidence uploads/downloads, upload limits, information-request attachments, list scoping, ownership, 404 |
| Officer and manager API | 8 | filters, newest-first ordering, assignment conflicts, cross-market guard, assess-before-pickup, workload, exposure |
| Outbox | 2 | event staged in the same transaction, dispatcher marks rows published |
| Live updates | 3 | claim detail updates, portfolio stream on submission, unknown claim returns 404 |
| Health and skeleton | 3 | liveness, six-market claimant/officer identities, OpenAPI |
| Seed data | 1 | adds missing identities to an existing database without duplication |
| Angular shell | 2 | shell renders product name and all three workspaces |

Total: **40 API/integration tests + 2 Angular tests, all passing.**

Screenshots are from the original Phase 8 capture. The later incident-market selector and
cross-market officer review flow are documented in the current demo guide.

## Browser checks performed

- Submitted a claim as Alice and confirmed it appeared in her list with a new reference.
- Answered Bob's information request and watched the status return to **Under review**.
- Picked up an unassigned SG claim as Chen, assessed it, settled it, and verified the claimant's
  decision receipt.
- Assigned a claim from the unassigned queue and confirmed the queue followed it into **My work**.
- Triggered an assessment through the API while a claimant view was open and confirmed the view,
  status badge and timeline updated through SSE.
- Checked the manager dashboard totals: status counts sum to the total, and exposure rows sum to
  the open-claim count.
- Console errors: **0** on every page. Failed requests were limited to aborted `/events` streams
  when navigating away from an open claim, which is expected EventSource teardown.

## Reproduce

```powershell
dotnet test
cd web
npx ng test --watch=false
npm run build
```

The demo script is in [`../demo-guide.md`](../demo-guide.md).
