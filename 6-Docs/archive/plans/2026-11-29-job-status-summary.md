---
id: plans/2026-11-29-job-status-summary
title: Job status summary
doc-type: plan
status: archived
component: Api
owner: unassigned
last-reviewed: 2026-11-29
documentation-impact: extends-component
impact-components: [Api, admin-dashboard]
---

# Job status summary

Status: Completed
Date: 2026-11-29
Goal: Give clients and the overview one live breakdown of jobs across the four existing statuses.

## Request

- R1: Return all four counts in one authorized, documented request with no job records.
- R2: Count the same stored jobs as the list at one consistent point, including zero buckets.
- R3: Push full updated counts after job changes and resynchronize after reconnect, without fetching on each push.
- R4: Show matching icon cards between headline metrics and recent jobs, with independent loading and failure states.

## Decisions

| ID | Decision | Options and reason |
|---|---|---|
| D1 | Read all buckets in one SQL aggregate protected by a shared table lock. | Separate reads can disagree; snapshot isolation would require a database setting change. The lock lasts for the aggregate statement only. |
| D2 | Extend the existing admin SignalR group with a full summary event. | Polling and event-driven client refetches violate R3; deltas cannot stand alone when a connection drops. |
| D3 | Reuse the overview's `StatCard` with an icon slot. | Separate card styling could diverge from the headline metrics. |

## Design harvest

| ID | Design fact |
|---|---|
| H1 | `GET /api/job/summary/status-counts` returns `pending`, `assigned`, `enRoute`, and `received` to Admin, Manager, and Driver users. It reads `Jobs` directly and returns no records. |
| H2 | `JobStatusSummaryUpdated` sends the same shape to the `admins` group after successful job creation, deletion, or updates. Existing per-job events keep their contract. `JoinDashboardUpdates` acknowledges group membership before the overview reads the snapshot. |
| H3 | The overview reads an initial snapshot, uses pushes directly, and reads again after reconnect. Its status cards have independent loading and error states. |
| H4 | Job mutations reject undefined statuses; location updates persist to the location repository without rewriting the job status. |

## Tasks

1. Cover the route and push in `JobStatusBroadcastIntegrationTests.cs` and the realtime wire tests; implement the DTO, repository aggregate, API action, and publication through the job and realtime services.
2. Cover the cards, independent failures, push and reconnect in `dashboard-overview.spec.ts`; implement the API parser, SignalR subscription, and shared card rendering in `admin-dashboard`.

## Test plan

- Assert the four buckets and their sum against SQL and verify changes after a stored status update.
- Check the real SignalR wire contract and the dashboard's loading, zero, error, push, and reconnect paths.
- Run the affected .NET projects, dashboard Playwright specs, builds and format checks.

## Documentation to update

- `6-Docs/api/architecture.md` (cites `JobController`): summary HTTP and SignalR contracts.
- `6-Docs/admin-dashboard/architecture.md`: overview placement, state and reconnect behavior.
- `6-Docs/catalog.md`: component coverage and review dates.

## Risks

- The aggregate temporarily blocks concurrent writes; no migration or separate count storage is needed.
- A fetch in progress must not overwrite a newer push; reconnect must recover changes missed while disconnected.

## Completion summary

- The jobs API and admin hub use the same four-count snapshot from `Jobs`; the overview renders it using the headline card component.
- The Release solution build and production dashboard build passed. The focused SQL integration suite passed 10 tests, the repository/job/realtime/tracking selection passed 61, the API suite passed 106, and the Chromium overview and tracking suites passed 51.
- The three focused status-card tests passed in Firefox and WebKit (six runs). C# formatting, dashboard lint, and TypeScript checks passed.
- R1–R2: `JobStatusBroadcastIntegrationTests` compares the HTTP counts with SQL and checks role access and changes after stored mutations. The repository test covers zero buckets.
- R3–R4: `RealtimeBroadcastWireTests` checks full-summary delivery to the `admins` group; `RealtimeHubAuthenticationTests` checks the join acknowledgement. `dashboard-overview.spec.ts` covers card placement and independent failures, push updates without refetching, and a fresh read on reconnect.

## Closeout mapping

| ID | Destination | Documentation impact | Impact components | Last reviewed | Status | ADR disposition |
|---|---|---|---|---|---|---|
| D1 | [API: Job status counts](../../api/architecture.md#job-status-counts) | extends-component | Api | 2026-11-29 | archived | no ADR — ADR waiver: statement-level consistency uses the existing database and requires no configuration change. |
| D2 | [API: Realtime hub](../../api/architecture.md#realtime-hub) | extends-component | Api, admin-dashboard | 2026-11-29 | archived | no ADR — ADR waiver: adds an event to the existing hub and authorization boundary. |
| D3 | [Dashboard: Overview job status cards](../../admin-dashboard/architecture.md#overview-job-status-cards) | extends-component | admin-dashboard | 2026-11-29 | archived | no ADR — ADR waiver: reuses an existing UI component and grid. |
| H1 | [API: Job status counts](../../api/architecture.md#job-status-counts) | extends-component | Api | 2026-11-29 | archived | no ADR — ADR waiver: records an HTTP contract on the existing jobs API. |
| H2 | [API: Realtime hub](../../api/architecture.md#realtime-hub) | extends-component | Api, admin-dashboard | 2026-11-29 | archived | no ADR — ADR waiver: records the wire contract and join acknowledgement on the existing hub. |
| H3 | [Dashboard: Overview job status cards](../../admin-dashboard/architecture.md#overview-job-status-cards) | extends-component | admin-dashboard | 2026-11-29 | archived | no ADR — ADR waiver: records view behavior within the existing HTTP and SignalR client boundary. |
| H4 | [API: Job status integrity](../../api/architecture.md#job-status-integrity) | extends-component | Api | 2026-11-29 | archived | no ADR — ADR waiver: enforces the existing status model and separates location writes from job writes. |
