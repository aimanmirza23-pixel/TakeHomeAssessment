# API contract

Base URL in development: `http://localhost:5080`. Swagger UI: `/swagger`. OpenAPI document:
`/swagger/v1/swagger.json`.

## Conventions

- JSON, camelCase, enums as strings (`"Motor"`, `"UnderReview"`).
- Errors are RFC 7807 `application/problem+json`.
- Actor identity is explicit in each request (`claimantId`, `officerId`). There is no auth token.
- All timestamps are ISO 8601 UTC. Dates are `yyyy-MM-dd`.

### Status codes

| Code | Meaning |
|---|---|
| 200 | Read or transition succeeded |
| 201 | Claim created; `Location` points at the claim |
| 400 | Malformed body or failed validation |
| 403 | Actor does not own the claim, or officer/claim markets differ |
| 404 | Claim, claimant, officer, or information request not found |
| 409 | Illegal transition, claim already assigned, or concurrency conflict |
| 413 | Request exceeds the upload request limit |

### Problem details

```json
{
  "type": "https://httpstatuses.io/409",
  "title": "Claim cannot be assessed",
  "status": 409,
  "detail": "Assign the claim to an officer before assessing it.",
  "traceId": "00-6f2c...-01"
}
```

## Reference data

### `GET /api/markets`

```json
[
  { "code": "SG", "name": "Singapore", "currency": "SGD" },
  { "code": "MY", "name": "Malaysia", "currency": "MYR" },
  { "code": "TH", "name": "Thailand", "currency": "THB" },
  { "code": "HK", "name": "Hong Kong", "currency": "HKD" },
  { "code": "ID", "name": "Indonesia", "currency": "IDR" },
  { "code": "VN", "name": "Vietnam", "currency": "VND" }
]
```

### `GET /api/demo/claimants`

```json
[
  { "id": "11111111-1111-1111-1111-111111111001", "name": "Alice Tan", "marketCode": "SG" }
]
```

### `GET /api/demo/officers`

```json
[
  { "id": "33333333-3333-3333-3333-333333333003", "name": "Chen Wei", "marketCode": "SG", "team": "Motor SG", "role": "Officer" }
]
```

### `GET /health`

```json
{ "status": "ready" }
```

## Claimant

### `POST /api/claims`

```json
{
  "claimantId": "11111111-1111-1111-1111-111111111001",
  "marketCode": "SG",
  "type": "Motor",
  "incidentDate": "2026-11-28",
  "description": "Rear-ended at a traffic light. Bumper and boot damaged.",
  "estimatedLiability": 4200
}
```

Returns `201` with a claim detail. `marketCode` is the incident market and can differ from the
claimant's home market; it determines the claim's currency and officer queue.

### `POST /api/claims/with-evidence`

Accepts `multipart/form-data` using the same claim fields as `POST /api/claims`, plus zero or more
repeated `evidence` file fields. Any file format is accepted. Each file must be non-empty and no
larger than 25 MB; each claim can contain up to 5 files total.

The claimant UI uses this endpoint when evidence is selected. If no files are selected, the
existing JSON `POST /api/claims` endpoint remains available.

### `GET /api/claims/{claimId}`

Returns the claim detail below.

### `GET /api/claimants/{claimantId}/claims`

Returns summaries ordered by `reportedAt` descending.

### `POST /api/claims/{claimId}/information-responses`

```json
{
  "claimantId": "11111111-1111-1111-1111-111111111001",
  "informationRequestId": "bbbbbbbb-0000-0000-0000-000000000003",
  "response": "Photos attached to the workshop report. The repair quote is THB 26,000."
}
```

Returns the updated claim detail. The claim moves back to `UnderReview`.

### `POST /api/claims/{claimId}/information-responses/with-evidence`

Accepts `multipart/form-data` with `claimantId`, `informationRequestId`, `response`, and zero or
more repeated `evidence` file fields. It follows the same format, size, and per-claim file limits
as claim submission.

### `GET /api/claims/{claimId}/evidence/{evidenceId}`

Downloads the specified file as `application/octet-stream` with an attachment filename.

## Officer

### `GET /api/claims`

Query: `status`, `marketCode`, `assignedOfficerId`, `unassigned=true`, `take` (default 100,
maximum 200).

Returns claim summaries ordered by `reportedAt` descending, so the newest claims appear first.
The market filter can be used to review any market. When `assignedOfficerId` is supplied, its
market must match the filter. Mutations still require an officer assigned to the claim's market;
the officer UI presents other markets as review-only.

### `POST /api/claims/{claimId}/assign`

```json
{ "officerId": "33333333-3333-3333-3333-333333333003" }
```

Returns the claim detail. `409` if already assigned or the officer's market differs.

### `POST /api/claims/{claimId}/information-requests`

```json
{
  "officerId": "33333333-3333-3333-3333-333333333003",
  "question": "Please provide the workshop repair quote and photos of the damage."
}
```

### `POST /api/claims/{claimId}/assess`

```json
{
  "officerId": "33333333-3333-3333-3333-333333333003",
  "assessedAmount": 3800,
  "notes": "Damage consistent with description. Repair quote accepted at SGD 3,800."
}
```

Requires `UnderReview` and the assigned officer.

### `POST /api/claims/{claimId}/decide`

```json
{
  "officerId": "33333333-3333-3333-3333-333333333003",
  "outcome": "Settled",
  "reason": "Liability accepted. Settlement approved at the assessed amount."
}
```

Requires `Assessed` and the assigned officer. `outcome` is `Settled` or `Rejected`.

### `GET /api/workload`

```json
{
  "unassigned": 1,
  "totalOpen": 4,
  "officers": [
    {
      "officerId": "33333333-3333-3333-3333-333333333003",
      "name": "Chen Wei",
      "marketCode": "SG",
      "assignedOpen": 1,
      "inReview": 1,
      "awaitingInformation": 0,
      "assessed": 0,
      "decided": 1,
      "oldestOpenDays": 6
    }
  ]
}
```

### `GET /api/manager/summary`

```json
{
  "totalClaims": 6,
  "openClaims": 4,
  "unassigned": 1,
  "awaitingInformation": 1,
  "settled": 1,
  "rejected": 1,
  "statusCounts": [{ "status": "Submitted", "count": 1 }],
  "exposureByMarket": [
    {
      "marketCode": "SG",
      "currency": "SGD",
      "openClaims": 3,
      "estimatedExposure": 32600,
      "reserveAmount": 15000
    }
  ]
}
```

## Claim detail

```json
{
  "id": "aaaaaaaa-0000-0000-0000-000000000002",
  "referenceNumber": "CLM-SG-20261125-A00002",
  "status": "UnderReview",
  "type": "Property",
  "marketCode": "SG",
  "currency": "SGD",
  "claimant": { "id": "11111111-1111-1111-1111-111111111001", "name": "Alice Tan" },
  "assignedOfficer": { "id": "33333333-3333-3333-3333-333333333003", "name": "Chen Wei" },
  "incidentDate": "2026-11-24",
  "description": "Water damage to the kitchen ceiling after a pipe burst.",
  "estimatedLiability": 18500,
  "reserveAmount": 15000,
  "reportedAt": "2026-11-25T02:10:00Z",
  "updatedAt": "2026-11-26T04:30:00Z",
  "assessedAmount": null,
  "assessment": null,
  "decision": null,
  "informationRequests": [
    {
      "id": "bbbbbbbb-0000-0000-0000-000000000002",
      "question": "Please provide the plumber's report.",
      "requestedBy": "Chen Wei",
      "requestedAt": "2026-11-26T04:30:00Z",
      "response": "Uploaded to the claim reference.",
      "respondedAt": "2026-11-27T01:00:00Z",
      "isOpen": false
    }
  ],
  "evidence": [
    {
      "id": "dddddddd-0000-0000-0000-000000000001",
      "fileName": "repair-quote.pdf",
      "length": 24576,
      "uploadedBy": "Alice Tan",
      "uploadedAt": "2026-11-27T01:00:00Z",
      "informationRequestId": null,
      "downloadUrl": "/api/claims/aaaaaaaa-0000-0000-0000-000000000002/evidence/dddddddd-0000-0000-0000-000000000001"
    }
  ],
  "timeline": [
    {
      "id": "cccccccc-0000-0000-0000-000000000001",
      "event": "Claim submitted",
      "detail": "Reported by Alice Tan",
      "actor": "Alice Tan",
      "at": "2026-11-25T02:10:00Z"
    }
  ]
}
```

## Claim summary

```json
{
  "id": "aaaaaaaa-0000-0000-0000-000000000002",
  "referenceNumber": "CLM-SG-20261125-A00002",
  "status": "UnderReview",
  "type": "Property",
  "marketCode": "SG",
  "currency": "SGD",
  "claimantName": "Alice Tan",
  "assignedOfficerName": "Chen Wei",
  "estimatedLiability": 18500,
  "reportedAt": "2026-11-25T02:10:00Z",
  "ageDays": 10
}
```

## Server-Sent Events

### `GET /api/claims/{claimId}/events`

`text/event-stream`. Emits `claim-updated` with the claim id whenever the claim changes, and a
`heartbeat` comment every 15 seconds. The Angular claim view subscribes while open.

### `GET /api/events/claims`

`text/event-stream`. Emits the same `claim-updated` event for every claim change. Officer queues
and the manager portfolio subscribe to this stream to refresh new submissions and workflow changes
without a manual reload. The stream is process-local; a multi-instance deployment needs a shared
event backplane.

## Outbox events

| Type | Payload | Emitted by |
|---|---|---|
| `claim.submitted` | claimId, referenceNumber, marketCode | submit |
| `claim.assigned` | claimId, officerId | assign |
| `claim.information-requested` | claimId, informationRequestId, question | request information |
| `claim.information-provided` | claimId, informationRequestId | respond |
| `claim.assessed` | claimId, assessedAmount | assess |
| `claim.decided` | claimId, outcome, assessedAmount | decide |

Kafka topic when enabled: `claims.events`. Delivery is at-least-once; consumers deduplicate by
event id.
