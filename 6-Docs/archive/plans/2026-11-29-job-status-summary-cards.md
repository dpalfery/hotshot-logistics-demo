---
id: plans/2026-11-29-job-status-summary-cards
title: Job status summary API and dashboard cards
doc-type: plan
status: archived
component: Api
owner: unassigned
last-reviewed: 2026-11-29
documentation-impact: extends-component
impact-components:
  - Api
  - admin-dashboard
---

# Job status summary API and dashboard cards

Status: Completed
Date: 2026-11-29
Goal: Give operations admins, and any other client, the number of jobs in each status from one API request, pushed live to open dashboards, and show it as four cards on the dashboard overview.

## Request

- R1: `GET /api/job/status-summary` returns the Pending, Assigned, EnRoute and Received counts in one request, in the documented job API contract.
- R2: The four counts come from one read, so they describe one moment and add up to the total; a status with no jobs is zero.
- R3: The response holds counts only and is the same size however many jobs exist.
- R4: When a job's status changes, the platform sends the updated counts to every open dashboard; the dashboard re-reads them only after a lost connection comes back.
- R5: The counts come from the stored jobs the jobs list reads; no second source.
- R6: The overview shows four cards between the headline metrics and the recent jobs, in the headline cards' visual language, with the colour and icon per status, a loading state and an error state that leaves the rest of the overview usable.

## Decisions

| ID | Decision | Options considered | Why |
|---|---|---|---|
| D1 | One `GROUP BY Status` statement on the `Jobs` table | Four `COUNT` queries; `GetJobsAsync` and count in memory | A single statement reads one snapshot (R2), returns at most four rows (R3), and reads the same table as the list (R5). |
| D2 | Endpoint requires authentication only (class-level `[Authorize]`) | `ManagerOrAdmin` | Other clients such as the driver app need it, and the story assumes callers may already see job data. |
| D3 | Push the whole summary as `JobStatusSummaryUpdated` to the `admins` group after every status change, job creation and deletion | Push only the changed status and let the client adjust; make the client refetch | A full summary cannot drift and needs no request from the dashboard (R4). Deletion is included because it changes the total. |
| D4 | The summary broadcast is best effort, like `JobStatusUpdated` | Fail the request | The change is already saved. |
| D5 | The dashboard keeps the summary under its own query key, `job-status-summary`, and replaces it with each pushed summary; `SignalRService.onReconnected` invalidates it | Put it under the `jobs` key prefix | The `jobs` prefix is refetched on each status update, which R4 forbids for the counts. |
| D6 | One group-level loading and error state, in a new `JobStatusCards` component | Reuse `StatCard`; one query per card | The four cards share one request. `StatCard` has its own test ids and an initial-letter badge. |

## Design harvest

| ID | Design fact |
|---|---|
| H1 | `GET /api/job/status-summary` answers `JobStatusSummaryDto`: `pending`, `assigned`, `enRoute`, `received`, `total` (the sum of the four). It runs `IJobRepository.GetJobStatusSummaryAsync`. |
| H2 | `IRealtimeHubClient.JobStatusSummaryUpdated(JobStatusSummaryDto)` is sent to `RealtimeGroups.Admins` by `IRealtimeService.BroadcastJobStatusSummary`; `JobService` calls it after every status broadcast and after a delete. |
| H3 | The dashboard reads `apiService.getJobStatusSummary()`, shows pushed summaries through `queryClient.setQueryData`, and re-reads after `SignalRService.onReconnected`. |
| H4 | `JobStatusCards` renders Pending `#3B82F6` Hourglass, Assigned `#0EA5E9` ClipboardList, EnRoute `#0284C7` Truck, Received `#0369A1` Inbox, in the headline cards' classes, between the stats grid and `RecentJobs`. |

## Tasks

- T1: `JobStatusSummaryDto`, repository query, service method and controller action. Files: `JobStatusSummaryDto.cs`, `IJobRepository`, `JobRepository`, `IJobService`, `JobService`, `JobController`. Proof: `JobRepositoryTests.GetJobStatusSummaryAsync_CountsStoredJobsByStatus`, `JobStatusBroadcastIntegrationTests` summary tests.
- T2: Broadcast. Files: `IRealtimeHub`, `IRealtimeService`, `RealtimeService`, `JobService`. Proof: `RealtimeBroadcastWireTests`, `JobServiceStatusBroadcastTests`, the integration push test.
- T3: Dashboard. Files: `types/index.ts`, `signalr-events.ts`, `signalr.ts`, `api.ts`, `JobStatusCards.tsx`, `DashboardOverview.tsx`. Proof: the `Job Status Cards` Playwright tests.

## Test plan

Unit and wire tests for the broadcast, database-backed repository and integration tests for the counts (test rows are created by the tests and removed by `TestRowCleanup`), and Playwright tests with the API and SignalR mocked for the cards' values, position, styling, states and live push.

## Documentation to update

`6-Docs/api/architecture.md` (job endpoint and realtime hub), `6-Docs/admin-dashboard/architecture.md` (overview, live updates, tests), `6-Docs/catalog.md` if a component entry changes.

## Risks

- Counts read by the broadcast are taken after the save, so two near-simultaneous changes can send summaries out of order; the later read wins on the next push or reconnect.
- A push sent between the dashboard's first fetch and its hub subscription is missed until the next change.

## Closeout mapping

| ID | Destination | Documentation impact | Impact components | Last reviewed | Status | ADR disposition |
|---|---|---|---|---|---|---|
| D1 | [API architecture — Job status summary](../../api/architecture.md#job-status-summary) | extends-component | Api | 2026-11-29 | archived | no ADR — ADR waiver: applies the established ADO.NET repository pattern; implementation detail of one query |
| D2 | [API architecture — Job status summary](../../api/architecture.md#job-status-summary) | extends-component | Api | 2026-11-29 | archived | no ADR — ADR waiver: applies the existing class-level `[Authorize]` convention |
| D3 | [API architecture — Realtime hub](../../api/architecture.md#realtime-hub) | extends-component | Api | 2026-11-29 | archived | no ADR — ADR waiver: extends the existing hub broadcast pattern with one more event |
| D4 | [API architecture — Realtime hub](../../api/architecture.md#realtime-hub) | extends-component | Api | 2026-11-29 | archived | no ADR — ADR waiver: repeats the existing best-effort broadcast rule of `JobStatusUpdated` |
| D5 | [Admin dashboard architecture — Job status cards](../../admin-dashboard/architecture.md#job-status-cards) | extends-component | admin-dashboard | 2026-11-29 | archived | no ADR — ADR waiver: query-key choice inside one component |
| D6 | [Admin dashboard architecture — Job status cards](../../admin-dashboard/architecture.md#job-status-cards) | extends-component | admin-dashboard | 2026-11-29 | archived | no ADR — ADR waiver: component-level design inside the dashboard |
| H1 | [API architecture — Job status summary](../../api/architecture.md#job-status-summary) | extends-component | Api | 2026-11-29 | archived | no ADR — ADR waiver: contract description, no new architecture |
| H2 | [API architecture — Realtime hub](../../api/architecture.md#realtime-hub) | extends-component | Api | 2026-11-29 | archived | no ADR — ADR waiver: contract description, no new architecture |
| H3 | [Admin dashboard architecture — Job status cards](../../admin-dashboard/architecture.md#job-status-cards) | extends-component | admin-dashboard | 2026-11-29 | archived | no ADR — ADR waiver: contract description, no new architecture |
| H4 | [Admin dashboard architecture — Job status cards](../../admin-dashboard/architecture.md#job-status-cards) | extends-component | admin-dashboard | 2026-11-29 | archived | no ADR — ADR waiver: visual detail of one component |

## Completion summary

Added: see Tests. Ran `HotshotLogistics.Tests` (430 passed), `HotshotLogistics.IntegrationTests` (47 passed, before the final test additions of the same files), `HotshotLogistics.Api.Tests` (104 passed), the dashboard Playwright suite (288 passed), `npm run lint`, and `dotnet format` whitespace and style checks.
