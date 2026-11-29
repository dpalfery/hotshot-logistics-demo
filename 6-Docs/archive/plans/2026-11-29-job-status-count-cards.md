---
id: plans/2026-11-29-job-status-count-cards
title: Job status counts on the dashboard overview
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

# Job status counts on the dashboard overview

Status: Completed
Date: 2026-11-29
Goal: The platform serves the number of jobs in each status in one request and pushes the updated counts on every status change, and the dashboard overview shows them as four status cards.

## Request

| ID | Requirement |
| --- | --- |
| R1 | Any authorised client gets the Pending, Assigned, EnRoute and Received counts from the job API in one request; the endpoint is in the documented (OpenAPI) job API contract. |
| R2 | The four counts describe one moment and add up to the total number of jobs; a status with no jobs is `0`. |
| R3 | The summary returns counts only, never job records, so its size does not depend on the number of jobs. |
| R4 | The counts are read from the `Jobs` table the jobs list reads; no second source of counts is introduced. |
| R5 | When a job's status changes, the platform pushes the updated counts to every open dashboard. The dashboard does not re-request on each change; it reads them again only after a lost connection comes back. |
| R6 | The overview shows four status cards (Pending, Assigned, EnRoute, Received) between the headline metrics and Recent Jobs, with the status name, an icon in a rounded square badge to the left of the name, and the count. |
| R7 | The cards match the headline metric cards' size, spacing, corner radius, shadow and type scale, and use the colours and icons Pending `#3B82F6` Hourglass, Assigned `#0EA5E9` ClipboardList, EnRoute `#0284C7` Truck, Received `#0369A1` Inbox. |
| R8 | The group shows a loading state until the counts arrive and an error state when they cannot be read; the rest of the overview still renders. No count is hardcoded, mocked or sample data in production code. |

## Decisions

| ID | Decision | Options considered | Why |
| --- | --- | --- | --- |
| D1 | New endpoint `GET api/Job/status-counts` on `JobController`, answering `JobStatusCounts`. | A new controller; a query flag on `GET api/Job`; a literal route on `JobController`. | It is part of the job API and its contract; a literal segment takes precedence over `{id}` in ASP.NET Core routing, as `overdue` already does, and a test proves both routes still resolve. |
| D2 | One aggregate `SELECT` (`COUNT(*)` plus one conditional `COUNT` per status) in `JobRepository.GetJobStatusCountsAsync`. | Four `GetJobCountAsync` calls; `GROUP BY Status`; an explicit snapshot transaction. | One statement reads every row once, so the four counts and the total come from the same scan and add up; four calls could interleave with writes. Snapshot isolation needs a database option the schema does not set. A missing status is `0` by construction, unlike `GROUP BY`. |
| D3 | The counts accept the optional `customerId` filter the jobs list already has, through the same `BuildWhereClause`. | No filter; every jobs-list filter. | Reporting can scope by customer, and tests scope to their own rows so shared and seed data never change their outcome. More filters can be added later through the same clause. |
| D4 | Same authorization as the jobs list: `ManagerOrAdmin`. | Any authenticated user; `ManagerOrDriver`. | The story adds no access: a client allowed to read job data reads the counts. Drivers do not read the whole jobs list today. |
| D5 | `JobService` pushes `JobStatusCountsUpdated(counts)` to the `admins` group after every saved status change, job creation and job deletion, reading the counts after the save. A failure to read or send is logged as a warning and does not fail the request. | Push from the controller; let clients refetch on `JobStatusUpdated`. | `JobService` already owns every status-changing path and the `JobStatusUpdated` broadcast; the story forbids a re-request per change. Create and delete change the counts too. |
| D6 | `JobStatusCounts` is a shared DTO in `HotshotLogistics.Domain.DTOs` (sealed record, `init` properties). | An API model under `Api/Models`. | The HTTP response and the SignalR push carry the same shape, and the Application layer, which sends the push, cannot reference the API project. |
| D7 | Dashboard: a `JobStatusCards` component with its own query key `['job-status-counts']` (outside the `['jobs']` prefix the overview invalidates on `JobStatusUpdated`), written by `setQueryData` on `JobStatusCountsUpdated` and invalidated on SignalR reconnect. | Refetch on every `JobStatusUpdated`. | Meets R5: no request per change, one read after a reconnect. |
| D8 | Icons from `lucide-react` (already a dependency); colours as Tailwind arbitrary values; the card reuses `StatCard`'s classes. | Heroicons; a new card component with its own styling. | lucide provides exactly the named icons; reusing `StatCard` guarantees the same visual language. No dependency is added. |
| D9 | The `StatCard` loading skeleton drops its `mt-1`, so it is exactly the value's height (2rem). | Leave it; give only the status cards a different skeleton. | The 4px taller skeleton shifted everything below the new group when its counts arrived, which made the Quick Actions clicks land mid-shift in WebKit. One skeleton height keeps the two groups identical and the page still. |
| D10 | `SignalRService.connect()` makes a second caller wait for the start already in progress instead of returning at once. | Leave it; give the cards their own connection. | With two subscribers on the overview, the one that did not start the connection never learnt it failed, so the "Live updates are unavailable" alert disappeared. Waiting for the shared start reports the same outcome to every subscriber over one connection. |

## Design harvest

| ID | Fact |
| --- | --- |
| H1 | `GET api/Job/status-counts[?customerId=]` (policy `ManagerOrAdmin`) answers 200 with `{ "pending": n, "assigned": n, "enRoute": n, "received": n, "total": n }`: five integers, no job records. |
| H2 | `IJobRepository.GetJobStatusCountsAsync(JobFilterDto? filter, CancellationToken)` runs one `SELECT COUNT(*) AS Total, COUNT(CASE WHEN Status = @PendingStatus THEN 1 END) AS Pending, …` over `Jobs` with the jobs list's `WHERE` clause. |
| H3 | `IRealtimeHubClient.JobStatusCountsUpdated(JobStatusCounts counts)` is sent by `RealtimeService.BroadcastJobStatusCounts` to `admins`, after `JobStatusUpdated`, on job create, status-changing update, driver assignment, status update and delete. |
| H4 | Dashboard: `apiService.getJobStatusCounts()` validates the five integers; `SignalRService.onJobStatusCountsUpdated` / `onReconnected`; event name `JOB_STATUS_COUNTS_UPDATED_EVENT` in `signalr-events.ts`. |
| H5 | `JobStatusCards` renders a `<section data-testid="job-status-counts">` holding a grid (`grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-6`) of four `StatCard`s (`data-testid="job-status-card"`, values `job-status-count-pending|assigned|enroute|received`, badges `<id>-badge`), between the stats grid and Recent Jobs; its error alert names only the status counts. `StatCard` takes an `icon` node (a letter or an icon) and an optional `cardTestId`. |

## Tasks

| ID | Task | Files | Proving test |
| --- | --- | --- | --- |
| T1 | Counts DTO and repository query. | `Domain/DTOs/JobStatusCounts.cs`, `IJobRepository.cs`, `JobRepository.cs` | `JobRepositoryTests.GetJobStatusCountsAsync_*` (database) |
| T2 | Endpoint and OpenAPI contract. | `JobController.cs` | `JobStatusCountsIntegrationTests` (database), `OpenApiContractTests` |
| T3 | Push the counts on change. | `IRealtimeHub.cs`, `IRealtimeService.cs`, `RealtimeService.cs`, `JobService.cs` | `JobServiceStatusBroadcastTests`, `RealtimeBroadcastWireTests`, `JobStatusBroadcastIntegrationTests` |
| T4 | Dashboard cards, client, live updates and reconnect. | `types/index.ts`, `services/api.ts`, `services/signalr*.ts`, `components/dashboard/JobStatusCards.tsx`, `DashboardOverview.tsx`, `StatCard.tsx` | `tests/dashboard-overview.spec.ts` (Job Status Cards) |

## Test plan

- Repository, against SQL Server: rows created by the test under a unique customer id spanning three statuses give the exact counts, a `0` for the fourth, and a total equal to their sum; with no rows every count is `0`.
- API integration, against SQL Server: the endpoint returns the stored counts for the test's customer, the counts move after `PUT api/Job/{id}/status`, `GET api/Job/{id}` still resolves, and the push is sent once to `admins` with counts that add up.
- OpenAPI: `/swagger/v1/swagger.json` declares `GET /api/Job/status-counts` with the `JobStatusCounts` schema.
- Unit: `JobService` pushes the counts read after the save, once per change and on delete; a failed read or send leaves the request successful. `RealtimeService` delivers `JobStatusCountsUpdated` to `admins` through the real hub context.
- Playwright: cards show the API counts including a `0`, sit between the metrics and Recent Jobs, carry the colours, icons and card classes, show loading and error states without blocking the rest, update from a pushed `JobStatusCountsUpdated` without a request, and read again after the connection drops and comes back.

## Documentation to update

- `6-Docs/api/architecture.md` (cites `JobController`): the endpoint and the realtime counts push.
- `6-Docs/admin-dashboard/architecture.md`: the status cards, their query and live update.
- `6-Docs/catalog.md`: last-reviewed dates for Api and admin-dashboard.

## Risks

- A response to the initial `GET` that arrives after a push could briefly show older counts; the next push or reconnect corrects it.
- The push reads the whole table's counts on every status change; the query is one indexed-or-scanned aggregate with a fixed-size result.
- The push sends unscoped (all-jobs) counts; a client that scopes by customer must re-read on its own.

## Completion summary

Shipped:
- `GET api/Job/status-counts[?customerId=]`, which answers the five counts from one aggregate query and is declared in the OpenAPI document.
- `JobStatusCountsUpdated`, pushed to `admins` after every status change, create and delete.
- The dashboard's four status cards between the headline metrics and Recent Jobs. Each has the specified colour and lucide icon and the `StatCard` styling, with its own loading and error states, live updates from the push, and a re-read after a reconnect.

Tests run, all passing:
- `dotnet format` whitespace and style verify: clean.
- `dotnet build HotshotLogistics.sln`: succeeded.
- `HotshotLogistics.Tests`: 434 passed, 0 skipped (SQL Server running).
- `HotshotLogistics.IntegrationTests`: 48 passed.
- `HotshotLogistics.Api.Tests`: 105 passed.
- Dashboard: `npm run lint` clean, `npm run build` succeeded, Playwright across Chromium, Firefox and WebKit 297 passed. The WebKit overview spec, repeated three times twice over, passed 246/246.

Not done: no end-to-end run of the live API with the dashboard in a deployed environment. The API side was proven against SQL Server and the dashboard side against the mocked API and hub.

## Closeout mapping

Every Decisions and Design harvest item is mapped to the canonical section that now records it. The component catalog's `Api` and `admin-dashboard` rows carry the review date.

| ID | Destination | Documentation impact | Impact components | Last reviewed | Status | ADR disposition |
| --- | --- | --- | --- | --- | --- | --- |
| D1 | [API architecture — Job status counts](../../api/architecture.md#job-status-counts) | updated | `Api` | 2026-11-29 | migrated | no ADR — ADR waiver: a new endpoint on the existing job controller, following the established `overdue` literal-route pattern |
| D2 | [API architecture — Job status counts](../../api/architecture.md#job-status-counts) | updated | `Api` | 2026-11-29 | migrated | no ADR — ADR waiver: a query shape inside the existing ADO.NET repository pattern |
| D3 | [API architecture — Job status counts](../../api/architecture.md#job-status-counts) | updated | `Api` | 2026-11-29 | migrated | no ADR — ADR waiver: reuses the jobs list's existing filter clause |
| D4 | [API architecture — Job status counts](../../api/architecture.md#job-status-counts) | updated | `Api` | 2026-11-29 | migrated | no ADR — ADR waiver: applies the existing `ManagerOrAdmin` policy; no new access |
| D5 | [API architecture — Realtime hub](../../api/architecture.md#realtime-hub) | updated | `Api`, `admin-dashboard` | 2026-11-29 | migrated | no ADR — ADR waiver: extends the existing `JobService` broadcast to `admins` with one more event |
| D6 | [API architecture — Data models](../../api/architecture.md#data-models) | updated | `Api` | 2026-11-29 | migrated | no ADR — ADR waiver: follows the established rule that shared DTOs live in Domain |
| D7 | [Admin dashboard architecture — Job status cards](../../admin-dashboard/architecture.md#job-status-cards) | updated | `admin-dashboard` | 2026-11-29 | migrated | no ADR — ADR waiver: TanStack Query cache usage within the existing client architecture |
| D8 | [Admin dashboard architecture — Job status cards](../../admin-dashboard/architecture.md#job-status-cards) | updated | `admin-dashboard` | 2026-11-29 | migrated | no ADR — ADR waiver: reuses an existing dependency and component; no dependency added |
| D9 | [Admin dashboard architecture — Job status cards](../../admin-dashboard/architecture.md#job-status-cards) | updated | `admin-dashboard` | 2026-11-29 | migrated | no ADR — ADR waiver: a styling detail of an existing component |
| D10 | [Admin dashboard architecture — Architecture](../../admin-dashboard/architecture.md#architecture) | updated | `admin-dashboard` | 2026-11-29 | migrated | no ADR — ADR waiver: corrects the existing shared-connection client; no architectural change |
| H1 | [API architecture — Job status counts](../../api/architecture.md#job-status-counts) | updated | `Api` | 2026-11-29 | migrated | no ADR — ADR waiver: interface fact of D1 |
| H2 | [API architecture — Job status counts](../../api/architecture.md#job-status-counts) | updated | `Api` | 2026-11-29 | migrated | no ADR — ADR waiver: implementation fact of D2 |
| H3 | [API architecture — Realtime hub](../../api/architecture.md#realtime-hub) | updated | `Api`, `admin-dashboard` | 2026-11-29 | migrated | no ADR — ADR waiver: interface fact of D5 |
| H4 | [Admin dashboard architecture — Job status cards](../../admin-dashboard/architecture.md#job-status-cards) | updated | `admin-dashboard` | 2026-11-29 | migrated | no ADR — ADR waiver: client interface fact of D7 |
| H5 | [Admin dashboard architecture — Job status cards](../../admin-dashboard/architecture.md#job-status-cards) | updated | `admin-dashboard` | 2026-11-29 | migrated | no ADR — ADR waiver: component structure fact of D8 and D9 |
