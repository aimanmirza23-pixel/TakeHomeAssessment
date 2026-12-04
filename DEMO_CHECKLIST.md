# Local Demo Checklist

Use only the fictional seeded profiles and records. Keep the demo local; the role switcher is not authentication.

## Start

- [ ] Start Docker Desktop and wait for Docker Engine.
- [ ] From the repository root, run `.\run-dev.ps1`.
- [ ] Wait for PostgreSQL, Kafka, API, and Angular to be healthy in the Aspire dashboard.
- [ ] Open the Angular endpoint shown in Aspire (normally `http://localhost:4200`).
- [ ] Optional: open Swagger at the API endpoint `/swagger` and Kafka UI from the Aspire dashboard.

## Walk through the user journeys

1. **Claimant — submit and track**
   - Open **Claimant**. The page selects the fictional Thailand (`TH`) profile by default; confirm a seeded profile is selected.
   - Submit a Motor claim with an earlier incident date, a fictional description (for example, “Low-speed collision in a carpark”), and an estimated amount such as `5000`.
   - Note the claim reference and select the claim to show its details.

2. **Officer — assign and request information**
   - Open **Officer** and keep the market set to `TH`.
   - In the shared **Request context** card, set **User ID** to `officer-th-demo`. Leave the status filter at **All statuses** and the assigned-officer filter empty.
   - Find the claim by its reference, open it, and select **Assign to me**.
   - Enter a fictional follow-up question and select **Send information request**.

3. **Claimant — respond**
   - Return to **Claimant**, select the same seeded `TH` profile if needed, and open the claim.
   - Enter a fictional response to the outstanding request and select **Send response**.

4. **Officer — assess and decide**
   - Return to **Officer**. Set **User ID** back to `officer-th-demo`, select the claim, and confirm the request is resolved.
   - Record short fictional assessment notes and a recommended amount; select **Record assessment**.
   - Record a settlement amount and reason; select **Save decision**. For a rejection, the amount must be zero.

5. **Manager — regional view**
   - Open **Manager** and review workload counts and outstanding exposure across markets.
   - Toggle markets to show filtering. Exposure remains separated by market and currency; unlike currencies are not combined.

6. **Optional event evidence**
   - In Kafka UI, inspect the claim topics shown in the Aspire dashboard. Outbox delivery is asynchronous, so allow a short delay after each mutation.

## Stop

- [ ] Stop the Aspire AppHost with `Ctrl+C`.
- [ ] Do not deploy the demo publicly or use real claimant information.
