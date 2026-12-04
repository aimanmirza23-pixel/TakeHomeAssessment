# Claims portal frontend

Angular 22 standalone workspace for the fictional, local assessment application. Do not use proprietary data or branding, and do not deploy it publicly.

## Local development

Use Node.js 24.15 or newer. Start the backend with `.\run-dev.ps1` from the repository root, then in a second terminal:

```powershell
cd frontend
npm ci
npm start
```

Open `http://localhost:4200`. The development server proxies `/api/**` to `http://localhost:5051`; this keeps browser requests same-origin and avoids separate CORS configuration. If the API's local port changes, update `proxy.conf.json`.

The role preview supports Claimant, ClaimsOfficer, and Manager contexts, with the six market codes. In development, the HTTP interceptor adds `X-Correlation-Id` and the selected role headers to API calls. Those role headers are only a development stub, not authentication; production builds strip them. Claimant API calls still require an existing claimant profile ID.

## Checks

```powershell
npm test -- --watch=false
npm run build
npm run build -- --configuration production
```

The API's OpenAPI document is available at `/swagger/v1/swagger.json` when the backend is running. It remains the source contract for future frontend features; no generated API client is included in this foundational step.
