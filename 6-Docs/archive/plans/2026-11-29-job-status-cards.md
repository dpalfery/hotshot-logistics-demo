---
id: plans/2026-11-29-job-status-cards
title: Job status counts API, live broadcast, and dashboard cards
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

# Job status counts API, live broadcast, and dashboard cards

Status: Completed
Date: 2026-11-29
Goal: Expose an atomic job status summary endpoint and live SignalR count broadcasts from the platform, and display the four job status cards (Pending, Assigned, EnRoute, Received) on the dashboard overview.

## Request

- **R1 — Single-request API contract:** Clients (dashboard, reporting, driver app) can retrieve all four job status counts (`Pending`, `Assigned`, `EnRoute`, `Received`) in a single `GET /api/job/status-summary` request, documented in the job API contract.
- **R2 — Single-moment consistency and zero counts:** The four counts are computed in one database query so they describe the same moment and sum to the total number of jobs; statuses with no jobs return `0`.
- **R3 — Fixed-size counts-only payload:** The summary response contains only the four counts (no job records) and has constant size regardless of job count.
- **R4 — Live SignalR count push and reconnect sync:** When a job's status changes (or a job is created/deleted), the platform broadcasts the updated counts to the `admins` SignalR group. Open dashboards update their cards from the pushed payload without re-requesting the summary endpoint, and only re-fetch the summary when a lost SignalR connection reconnects.
- **R5 — Dashboard status cards:** The dashboard overview renders four status cards (`Pending`, `Assigned`, `EnRoute`, `Received`) as a group between the existing headline metrics and the recent jobs list, matching the `StatCard` visual language (size, spacing, corner radius, shadow, type scale) with the specified colours (`#3B82F6`, `#0EA5E9`, `#0284C7`, `#0369A1`) and `lucide-react` icons (`Hourglass`, `ClipboardList`, `Truck`, `Inbox`) in a rounded square badge to the left of each status name.
- **R6 — Independent loading and error states:** The status cards group renders a loading state until counts arrive and an error state when retrieval fails, without blocking or hiding the rest of the overview.

## Decisions

| ID | Decision | Options considered | Why |
|---|---|---|---|
| D1 | Expose `GET /api/job/status-summary` on `JobController` returning `JobStatusSummaryDto` (`Pending`, `Assigned`, `EnRoute`, `Received`) with `[Authorize]` | 1) `GET /api/job/status-summary` with `[Authorize]`; 2) `ManagerOrAdmin`-only policy; 3) Separate `DashboardController` | Keeps the summary under the documented job API (`/api/job`), avoids shadowing `{id}`, and allows any authenticated client (reporting, driver app, dashboard) already authorized to read job data to fetch counts in one request. |
| D2 | Query counts in `JobRepository.GetJobStatusSummaryAsync` using a single `SELECT Status, COUNT(*) AS JobCount FROM Jobs GROUP BY Status` | 1) Single `GROUP BY Status` query; 2) Four separate `COUNT(*)` queries; 3) Cached counter table | A single `GROUP BY` query evaluates at one statement-level snapshot, reads directly from `Jobs` with no duplicated count store, and returns at most four rows. |
| D3 | Add `JobStatusCountsUpdated(JobStatusSummaryDto summary)` to `IRealtimeHubClient` / `IRealtimeHub` / `IRealtimeService` and broadcast from `JobService` | 1) Push full `JobStatusSummaryDto` on `JobStatusCountsUpdated`; 2) Push only `JobStatusUpdated(jobId, status)` and have dashboard refetch | Pushing the summary directly satisfies the requirement that open dashboards update without re-requesting the API on each status change, while preserving `JobStatusUpdated` for existing consumers. |
| D4 | Key the dashboard status summary query as `['job-status-summary']` (separate from `['jobs']`) and invalidate it only on SignalR `onreconnected` | 1) Separate `['job-status-summary']` key updated via `setQueryData`; 2) Key `['jobs', 'status-summary']` | Keeping the key outside the `['jobs']` prefix ensures `JobStatusUpdated` invalidation for recent jobs / headline metrics never triggers a redundant `/api/job/status-summary` request. |
| D5 | Create a dedicated `JobStatusCards` component using `lucide-react` icons (`Hourglass`, `ClipboardList`, `Truck`, `Inbox`) and inline hex background colours matching `StatCard` geometry | 1) Dedicated `JobStatusCards` component sharing `StatCard` Tailwind classes; 2) Extending `StatCard` with optional icon/colour props | Keeps `StatCard` simple and focused on headline metrics while guaranteeing identical card size, padding, corner radius, shadow, and type scale. |

## Design harvest

| ID | Design fact |
|---|---|
| H1 | `JobStatusSummaryDto` (`HotshotLogistics.Domain.DTOs`) is a `sealed record` with `init` `int` properties `Pending`, `Assigned`, `EnRoute`, and `Received`, defaulting to `0`. |
| H2 | `IJobRepository.GetJobStatusSummaryAsync(CancellationToken)` executes `SELECT Status, COUNT(*) AS JobCount FROM Jobs GROUP BY Status` via `ISqlConnectionFactory` and maps each `JobStatus` enum value into `JobStatusSummaryDto`, defaulting missing statuses to `0`. |
| H3 | `GET /api/job/status-summary` (`JobController.GetJobStatusSummary`) delegates to `IJobRepository.GetJobStatusSummaryAsync` and returns `200 OK` with `JobStatusSummaryDto`. |
| H4 | `IRealtimeHubClient` / `IRealtimeHub` declares `JobStatusCountsUpdated(JobStatusSummaryDto summary)`, `IRealtimeService` / `RealtimeService` exposes `BroadcastJobStatusCountsUpdate(JobStatusSummaryDto summary)` targeting `RealtimeGroups.Admins`, and `JobService` broadcasts it (logging warnings on failure) after `CreateJobAsync`, `UpdateJobAsync` (on status change), `AssignDriverAsync`, `UpdateJobStatusAsync`, and `DeleteJobAsync`. |
| H5 | `SignalRService` (`1-Presentation/admin-dashboard/src/services/signalr.ts`) exposes `onJobStatusCountsUpdated` / `offJobStatusCountsUpdated` (using `JOB_STATUS_COUNTS_UPDATED_EVENT = 'JobStatusCountsUpdated'`) and `onReconnected` / `offReconnected` wired to `HubConnection.onreconnected`. |
| H6 | `apiService.getJobStatusSummary()` fetches `/job/status-summary` and validates at the service boundary that `pending`, `assigned`, `enRoute`, and `received` are non-negative integers. |
| H7 | `DashboardOverview` renders `JobStatusCards` between `[data-testid="stats-container"]` and `RecentJobs`, updates `['job-status-summary']` in place via `setQueryData` on `JobStatusCountsUpdated`, and invalidates `['job-status-summary']` on SignalR `onreconnected`. |

## Tasks

1. **Domain DTO & Contracts:** Add `JobStatusSummaryDto` (`3-Domain/HotshotLogistics.Domain/DTOs/JobStatusSummaryDto.cs`), `GetJobStatusSummaryAsync` to `IJobRepository` (`3-Domain/HotshotLogistics.Contracts/Repositories/IJobRepository.cs`), `JobStatusCountsUpdated` to `IRealtimeHub` / `IRealtimeHubClient` (`3-Domain/HotshotLogistics.Contracts/Hubs/IRealtimeHub.cs`), and `BroadcastJobStatusCountsUpdate` to `IRealtimeService` (`3-Domain/HotshotLogistics.Contracts/Services/IRealtimeService.cs`).
2. **Repository & Integration Tests:** Implement `JobRepository.GetJobStatusSummaryAsync` (`4-Persistence/HotshotLogistics.Data/Repositories/JobRepository.cs`). Prove with `JobRepositoryTests` (`5-Test/tests/HotshotLogistics.Tests/Jobs/JobRepositoryTests.cs`) against SQL Server that counts match stored jobs, include `0` for empty statuses, and sum to the total.
3. **Application Services & Wire Tests:** Implement `RealtimeService.BroadcastJobStatusCountsUpdate` (`2-Application/HotshotLogistics.Application/Services/RealtimeService.cs`), `RealtimeHub.JobStatusCountsUpdated` (`2-Application/HotshotLogistics.Application/Hubs/RealtimeHub.cs`), and broadcast calls in `JobService` (`2-Application/HotshotLogistics.Application/Services/JobService.cs`). Prove with `RealtimeBroadcastWireTests` and `JobServiceStatusBroadcastTests`.
4. **API Controller & Integration Tests:** Add `GetJobStatusSummary` (`GET /api/job/status-summary`) to `JobController` (`1-Presentation/HotshotLogistics.Api/Controllers/JobController.cs`). Prove with `JobControllerTests` (unit + routing) and `JobControllerIntegrationTests` (HTTP + real DB).
5. **Dashboard Client & E2E Tests:** Add `JobStatusSummary` type (`1-Presentation/admin-dashboard/src/types/index.ts`), `apiService.getJobStatusSummary()` (`1-Presentation/admin-dashboard/src/services/api.ts`), SignalR event/reconnect hooks (`signalr-events.ts`, `signalr.ts`), `JobStatusCards` (`1-Presentation/admin-dashboard/src/components/dashboard/JobStatusCards.tsx`), and `DashboardOverview` integration (`DashboardOverview.tsx`). Prove with Playwright specs in `1-Presentation/admin-dashboard/tests/dashboard-overview.spec.ts`.

## Test plan

- `JobRepositoryTests`: real SQL Server test verifying `GetJobStatusSummaryAsync` returns exact counts across multiple statuses including a zero count.
- `RealtimeBroadcastWireTests` & `JobServiceStatusBroadcastTests`: verify `JobStatusCountsUpdated` is sent to `admins` with `JobStatusSummaryDto` on job create, status change, driver assignment, and delete.
- `JobControllerTests` & `JobControllerIntegrationTests`: verify `GET /api/job/status-summary` routing (alongside `{id}`), counts-only fixed payload, and real-DB status change reflection.
- `1-Presentation/admin-dashboard/tests/dashboard-overview.spec.ts`: verify four status cards render between headline metrics and recent jobs with matching styling, icons, and colours; loading and error states leave the rest of the overview usable; `JobStatusCountsUpdated` updates cards without re-requesting `/api/job/status-summary`; SignalR reconnect triggers a re-fetch.

## Documentation to update

- `6-Docs/api/architecture.md` (cites `JobController`; documents `GET /api/job/status-summary` and `JobStatusCountsUpdated` on `RealtimeHub`)
- `6-Docs/admin-dashboard/architecture.md` (documents `JobStatusCards` on the dashboard overview and live count updates)
- `6-Docs/catalog.md` (review dates / component summary if applicable)

## Risks

- **SignalR reconnect in Playwright:** Testing `onreconnected` requires closing and reopening the mocked WebSocket or triggering reconnect; `signalr-mock.ts` may need a helper or test-specific WebSocket close/reopen to verify reconnect re-fetch deterministically.
- **SQL Server availability:** `JobRepositoryTests` and `JobControllerIntegrationTests` require the local SQL Server container (`7-Deployment/dev-env/dev-env-up.sh`).

## Completion summary

Shipped:
- `JobStatusSummaryDto` (`3-Domain/HotshotLogistics.Domain/DTOs/JobStatusSummaryDto.cs`) and `IJobRepository.GetJobStatusSummaryAsync` / `JobRepository.GetJobStatusSummaryAsync` using a single `SELECT Status, COUNT(*) AS JobCount FROM Jobs GROUP BY Status` query.
- `GET /api/job/status-summary` on `JobController` returning `JobStatusSummaryDto` (`Pending`, `Assigned`, `EnRoute`, `Received`).
- `JobStatusCountsUpdated(JobStatusSummaryDto)` on `IRealtimeHub` / `IRealtimeHubClient`, `RealtimeHub`, `IRealtimeService` / `RealtimeService`, and `JobService` broadcasts on job creation, status change, driver assignment, and deletion.
- Dashboard `JobStatusCards` component (`1-Presentation/admin-dashboard/src/components/dashboard/JobStatusCards.tsx`) positioned between headline metrics and `RecentJobs`, with `lucide-react` icons (`Hourglass`, `ClipboardList`, `Truck`, `Inbox`), specified hex colours, independent loading/error states, in-place SignalR `JobStatusCountsUpdated` updates via `setQueryData`, and `onreconnected` re-fetching.

Verification:
- `HotshotLogistics.Tests` (`JobRepositoryTests`, `JobControllerTests`, `JobServiceStatusBroadcastTests`, `RealtimeBroadcastWireTests`): 51 passed, 0 failed.
- `HotshotLogistics.IntegrationTests` (`JobControllerIntegrationTests`): 10 passed, 0 failed.
- Dashboard `npm run lint` and `npm run build`: passed.
- Dashboard Playwright (`tests/dashboard-overview.spec.ts`): 36 passed, 0 failed.
- `dotnet format HotshotLogistics.sln whitespace --verify-no-changes` and `dotnet format HotshotLogistics.sln style --verify-no-changes`: passed.

## Closeout mapping

| ID | Destination | Documentation impact | Impact components | Last reviewed | Status | ADR disposition |
|---|---|---|---|---|---|---|
| D1 | [API architecture — Job status summary](../../api/architecture.md#job-status-summary) | extends-component | Api | 2026-11-29 | archived | no ADR — ADR waiver: extends existing JobController and `[Authorize]` pattern under `/api/job` |
| D2 | [API architecture — Job status summary](../../api/architecture.md#job-status-summary) | extends-component | Api | 2026-11-29 | archived | no ADR — ADR waiver: applies existing native ADO.NET single-query repository pattern |
| D3 | [API architecture — Realtime hub](../../api/architecture.md#realtime-hub) | extends-component | Api | 2026-11-29 | archived | no ADR — ADR waiver: extends existing RealtimeHub and IRealtimeService broadcast contract |
| D4 | [Admin dashboard architecture — Live job status counts](../../admin-dashboard/architecture.md#live-job-status-counts) | extends-component | admin-dashboard | 2026-11-29 | archived | no ADR — ADR waiver: applies existing TanStack Query and SignalR subscription pattern |
| D5 | [Admin dashboard architecture — Job status cards](../../admin-dashboard/architecture.md#job-status-cards) | extends-component | admin-dashboard | 2026-11-29 | archived | no ADR — ADR waiver: UI component composition matching existing StatCard styling |
| H1 | [API architecture — Job status summary](../../api/architecture.md#job-status-summary) | extends-component | Api | 2026-11-29 | archived | no ADR — ADR waiver: DTO record following existing Domain DTO convention |
| H2 | [API architecture — Job status summary](../../api/architecture.md#job-status-summary) | extends-component | Api | 2026-11-29 | archived | no ADR — ADR waiver: repository method following existing ISqlConnectionFactory pattern |
| H3 | [API architecture — Job status summary](../../api/architecture.md#job-status-summary) | extends-component | Api | 2026-11-29 | archived | no ADR — ADR waiver: controller action delegating to repository per existing pattern |
| H4 | [API architecture — Realtime hub](../../api/architecture.md#realtime-hub) | extends-component | Api | 2026-11-29 | archived | no ADR — ADR waiver: extends existing RealtimeHub, RealtimeService, and JobService broadcast flow |
| H5 | [Admin dashboard architecture — Live job status counts](../../admin-dashboard/architecture.md#live-job-status-counts) | extends-component | admin-dashboard | 2026-11-29 | archived | no ADR — ADR waiver: extends existing SignalRService event subscription pattern |
| H6 | [Admin dashboard architecture — Error handling](../../admin-dashboard/architecture.md#error-handling) | extends-component | admin-dashboard | 2026-11-29 | archived | no ADR — ADR waiver: extends existing apiService boundary validation pattern |
| H7 | [Admin dashboard architecture — Job status cards](../../admin-dashboard/architecture.md#job-status-cards) | extends-component | admin-dashboard | 2026-11-29 | archived | no ADR — ADR waiver: overview component integration using existing TanStack Query and SignalR hooks |
