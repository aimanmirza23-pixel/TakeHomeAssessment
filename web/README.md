# APAC Claims web app

Angular 22 workspace with three persona-driven views: claimant, officer and manager.

## Run

Start the API first (`dotnet run` from `src/ClaimsPlatform.Api`), then:

```powershell
cd web
npm install
npm start
```

Open `http://localhost:4200`. The dev server proxies `/api` to `http://localhost:5080`
through `proxy.conf.json`, so no CORS setup is needed for local work.

## Routes

| Route | View | What it does |
|---|---|---|
| `/claimant` | Claimant | Submit a claim, track it, answer information requests, read the decision |
| `/officer` | Officer | Filter the queue, pick up claims, request information, assess, settle or decline |
| `/manager` | Manager | Portfolio KPIs, status mix, exposure by market and currency, officer workload |

The persona selector in the header uses the fixed seed identities from the API. Selection is
stored in `localStorage` so a page refresh keeps the same claimant or officer.

## Build and test

```powershell
npm run build
npx ng test --watch=false
```
