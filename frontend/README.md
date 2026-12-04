# Claims portal frontend

Angular 22 standalone workspace for the fictional, local assessment application. Do not use proprietary data or branding, and do not deploy it publicly.

## Local development

Use Node.js 24.15 or newer. Start the full local stack with `.\run-dev.ps1` from the repository root. Aspire starts PostgreSQL, Kafka, the API, and this Angular development server; it also installs the npm dependencies and passes the API endpoint to the proxy.

For frontend-only work, start the API separately and run:

```powershell
cd frontend
npm ci
npm start
```

Open `http://localhost:4200`. The development server proxies `/api/**` to the API endpoint supplied by Aspire, or to `http://localhost:5051` when run directly. This keeps browser requests same-origin and avoids separate CORS configuration.

The role preview supports Claimant, ClaimsOfficer, and Manager contexts, with the six market codes. In development, the HTTP interceptor adds `X-Correlation-Id` and the selected role headers to API calls. Those role headers are only a development stub, not authentication; production builds strip them. Claimant API calls still require an existing claimant profile ID.

The claimant route (`/claimant`) lists fictional seeded profiles, submits claims, tracks owned claims, and responds to information requests. The officer route (`/officer`) provides a market-scoped, filterable worklist, detail actions, and a status summary. The profile lookup endpoint is development-only and does not provide onboarding. All demo data is fictional.

## Checks

```powershell
npm test -- --watch=false
npm run build
npm run build -- --configuration production
```

The API's OpenAPI document is available at `/swagger/v1/swagger.json` when the backend is running. It remains the source contract; a typed Angular client will be generated once the Step 9–11 routes and API usage settle.
