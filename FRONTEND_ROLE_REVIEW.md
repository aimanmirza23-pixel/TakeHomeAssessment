# Frontend Role Review and API Connection

Date: 2026-12-04  
Scope: claimant, claims-officer, and manager experiences in the shared Angular application.

## Assessment expectations

The brief asks for one Angular application used by two primary user types:

- **Claimants** report an incident, track their claim, provide additional information when asked, and receive decisions.
- **Claims staff** pick up incoming claims, review and assess them, progress claims to settlement or rejection, and see their team's workload and performance.
- **Managers** need a real-time picture of outstanding claims and liability exposure.

The implementation keeps these journeys in separate routed workspaces, but shares the same API contract, request-context interceptor, and design system.

## Role coverage

| Assessment expectation | Frontend behaviour | API contract |
| --- | --- | --- |
| Claimant reports an incident | Claimant form captures market, type, incident date, description, and estimated amount. | `POST /api/claims` with an idempotency key. |
| Claimant tracks a claim | Claim list shows reference, type, incident date, and status. Selecting a claim loads the full claim. | `GET /api/claims` and `GET /api/claims/{claimId}`. |
| Claimant provides information | Outstanding information requests render a response box and submit action. Answered requests show the saved response. | `POST /api/claims/{claimId}/information-responses`. |
| Claimant receives a decision | A **Final decision** panel shows outcome, amount, reason, decision time, and deciding officer once the claim is settled or rejected. | `decision` on `ClaimDetailsDto`. |
| Officer picks up work | **My queue** filters the market worklist to the current officer; **Assign to me** claims submitted or under-review work. | `GET /api/workload` and `POST /api/claims/{claimId}/assign`. |
| Officer reviews and assesses | Claim detail shows evidence, current reserve, assessment, and a review form when the claim is under review with no outstanding information. | `POST /api/claims/{claimId}/assess`. |
| Officer progresses to settlement or rejection | The decision form enforces a reason and a zero amount for rejection; settled and rejected claims show the recorded decision. | `POST /api/claims/{claimId}/decide`. |
| Officer sees team workload and performance | Status counts show the market queue; a **Team performance** strip adds open, decided, settlement-rate, and my-assigned metrics. | `GET /api/workload/summary` and an officer-filtered `GET /api/workload`. |
| Manager sees outstanding claims and exposure | Market selector, total/open claim metrics, per-market status table, and outstanding reserve by market in local currency. | `GET /api/liability-exposure` and `GET /api/workload/summary`. |

## Role distinctness and navigation

- `/claimant`, `/officer`, and `/manager` are separate lazily loaded workspaces.
- Entering a workspace sets the matching development role and user context.
- Changing the **Preview role** select now navigates to the matching workspace, so the page and API role headers cannot drift apart.
- The global market selector refuses to remove the last market because the API requires a non-empty `X-Market-Codes` header.
- Claimant, officer, and manager user identifiers have different shapes: claimant IDs are seeded GUIDs; officer and manager IDs are demo strings. The UI sets the correct shape automatically.

## Angular-to-API connection

- The Angular environment uses `apiBaseUrl: '/api'`, so the browser calls the app origin and the development proxy forwards `/api/**` to the API.
- `frontend/proxy.conf.js` targets `API_HTTP` when Aspire supplies it, otherwise `http://localhost:5051`.
- `apiContextInterceptor` adds `X-User-Role`, `X-User-Id`, `X-Market-Codes`, and `X-Correlation-Id` to API requests.
- Claim `POST` requests receive an `Idempotency-Key`; a caller-supplied key is preserved.
- Requests outside the API base URL are left untouched.
- `ClaimsApiService` uses the generated OpenAPI functions and validates required response fields before handing data to components. Missing fields become explicit errors instead of partial claims.
- The API contract is the OpenAPI document; regenerate the client after API changes with `npm run api:generate` while the API is running.

## Verification

Frontend, from `frontend/`:

```powershell
npx ng test --watch=false
npm run build
```

Backend, from the repository root:

```powershell
dotnet build ClaimsPlatform.sln
dotnet test tests/ClaimsPlatform.Domain.Tests/ClaimsPlatform.Domain.Tests.csproj
dotnet test tests/ClaimsPlatform.Application.Tests/ClaimsPlatform.Application.Tests.csproj
```

Current results:

- Angular unit tests: **7 files, 16 tests passed**.
- Angular production build: succeeded; initial bundle **296.67 kB**; no component-style budget warnings after the role panels were added.
- .NET build: **0 warnings, 0 errors**.
- Domain tests: **5/5**; Application tests: **6/6**.

## Boundaries

- The role and market headers are a development preview stub, not authentication. The production Angular configuration intentionally strips them, so the application is meant to run through Aspire or the Angular development server.
- Market isolation is enforced in application/API queries, not by database row-level security.
- There is no claimant onboarding, document upload, currency conversion, real authentication, or public hosting.
- Seeded claims start in `Submitted`; the full claimant decision panel is visible after an officer progresses a claim through assessment and settlement or rejection.
