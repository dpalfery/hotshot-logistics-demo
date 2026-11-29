---
id: plans/2026-11-29-job-status-counts
title: Job status counts summary API, SignalR push, and dashboard overview cards
doc-type: plan
status: archived
component: Api
owner: 'unassigned'
last-reviewed: 2026-11-29
documentation-impact: extends-component
impact-components:
  - Api
  - admin-dashboard
---

# Job status counts summary API, SignalR push, and dashboard overview cards

Status: Completed
Date: 2026-11-29
Goal: Expose single-request atomic job status counts on the platform API, push updated counts over SignalR whenever job statuses change, and display four live status cards on the admin dashboard overview.

## Request

- **R1 (Platform API summary):** Expose a single-request HTTP endpoint in the documented job API contract (`JobController`) returning counts across the four existing `JobStatus` values (`Pending`, `Assigned`, `EnRoute`, `Received`) for any client already authorised to access operational job data (dashboard, reporting, driver app).
- **R2 (Point-in-time snapshot and fixed shape):** Compute all four counts from one SQL read against the `Jobs` table so they always describe the same moment, zero-fill statuses with no jobs, add up to the total job count at that moment, never return job records, and keep a constant response shape independent of total job volume.
- **R3 (Single source of truth):** Read counts directly from the `Jobs` table used by the jobs list without introducing a separate counter table, cache, sample dataset, or hardcoded numbers.
- **R4 (Real-time push and reconnect):** Push the updated four-status summary over SignalR whenever a job's status changes (including creation in `Pending`, status transitions, driver assignment, and `Pending` deletion) so open dashboards update in place without issuing HTTP re-requests on each change, re-reading over HTTP only after a lost SignalR connection reconnects.
- **R5 (Dashboard overview cards):** Render four status cards (`Pending`, `Assigned`, `EnRoute`, `Received`) as a group on `DashboardOverview` positioned between the existing headline metric cards and `RecentJobs`, matching `StatCard` card size, spacing, corner radius, shadow, and type scale.
- **R6 (Status badges, colours, and icons):** Render a rounded square icon badge to the left of each status name using exact theme colours and Lucide icons: `Pending` `#3B82F6` (`Hourglass`), `Assigned` `#0EA5E9` (`ClipboardList`), `EnRoute` `#0284C7` (`Truck`), and `Received` `#0369A1` (`Inbox`), displaying `0` when a status has no jobs.
- **R7 (Independent loading and error states):** Display a loading state before counts arrive and an error state if counts cannot be retrieved, while leaving headline metrics and `RecentJobs` usable.

## Decisions

| ID | Decision | Options considered | Why |
|---|---|---|---|
| D1 | Expose the summary at `GET /api/Job/summary/by-status` returning `JobStatusSummaryResponse` (`pending`, `assigned`, `enRoute`, `received`). | (a) Single-segment `GET /api/Job/summary`; (b) Separate controller `/api/job-summary`; (c) Two-segment `GET /api/Job/summary/by-status` on `JobController`. | `JobController` already exposes unconstrained single-segment `GET /api/Job/{id}` for string job IDs, so a two-segment route under `JobController` keeps the endpoint inside the documented job API contract while eliminating any route-shadowing collision with `{id}`. |
| D2 | Protect `GET /api/Job/summary/by-status` with `AuthorizationPolicies.ManagerAdminOrDriver` (`Admin`, `Manager`, `Driver`). | (a) `ManagerOrAdmin` only; (b) Controller-wide `[Authorize]` allowing `Customer`; (c) `ManagerAdminOrDriver` (`Admin`, `Manager`, `Driver`). | Allows the dashboard (`Admin`/`Manager`), reporting (`Manager`/`Admin`), and the driver app (`Driver`) without granting platform-wide operational job counts to external `Customer` callers or unauthenticated requests. |
| D3 | Execute one `SELECT Status, COUNT(*) AS JobCount FROM Jobs ... GROUP BY Status` query in `JobRepository.GetStatusSummaryAsync` and zero-fill all four `JobStatus` enum values in C#. | (a) Four `COUNT(*)` queries per status; (b) Loading jobs in memory and grouping; (c) Single `GROUP BY Status` SQL statement scanning `IX_Jobs_Status` with C# zero-fill. | A single SQL statement reads one consistent snapshot over the narrow `IX_Jobs_Status` index in O(statuses) result rows regardless of table size, guaranteeing the four counts describe one moment and sum to the total jobs at that moment. |
| D4 | Add `IRealtimeHubClient.JobStatusCountsUpdated(JobStatusSummaryDto counts)` and `IRealtimeService.BroadcastJobStatusCounts(JobStatusSummaryDto counts)` sent to `RealtimeGroups.Admins` from `JobService` after status-changing mutations (`CreateJobAsync`, `UpdateJobAsync` when status changes, `DeleteJobAsync` when a `Pending` job is deleted, `AssignDriverAsync`, and `UpdateJobStatusAsync` when status changes). | (a) Reuse `JobStatusUpdated(jobId, status)` and refetch counts via HTTP from the dashboard; (b) Maintain client-side deltas from `JobStatusUpdated`; (c) Push authoritative `JobStatusSummaryDto` via `JobStatusCountsUpdated` while keeping `JobStatusUpdated` intact for existing headline/recent-jobs consumers. | R4 forbids HTTP re-requests on each status change, client-side deltas cannot know the previous status without extra queries, and keeping `JobStatusUpdated` unchanged preserves out-of-scope headline metrics and recent jobs behaviour. |
| D5 | Store dashboard status counts under top-level TanStack Query key `['job-status-counts']` with `refetchOnWindowFocus: false` and `refetchOnReconnect: false`, updating via `queryClient.setQueryData` on `JobStatusCountsUpdated` and invalidating only from a SignalR `onReconnected` listener. | (a) Nest key under `['jobs', 'status-counts']`; (b) Local `useState` outside React Query; (c) Isolated `['job-status-counts']` query key updated via `setQueryData` and invalidated on SignalR `onReconnected`. | `DashboardOverview` invalidates `{ queryKey: ['jobs'] }` on `JobStatusUpdated`, which would cause HTTP re-requests if nested under `['jobs']`. Top-level `['job-status-counts']` isolates counts from `['jobs']` invalidations while preserving clean loading/error state management and deterministic reconnect refetching (`RealtimeHub.OnConnectedAsync` automatically rejoins authorized callers to `Admins`). |
| D6 | Define CSS theme tokens (`--color-job-pending`, `--color-job-assigned`, `--color-job-en-route`, `--color-job-received`) in `src/app/globals.css` `@theme inline` and render `JobStatusCards` using Tailwind utilities matching `StatCard`. | (a) Inline `style={{ backgroundColor }}` hex values; (b) Approximate built-in Tailwind palette classes; (c) Exact hex CSS custom properties exposed as Tailwind `@theme` colour tokens (`bg-job-*`). | Complies with the React coding standard ban on raw inline styles while producing the exact hex colours specified by the story (`#3B82F6`, `#0EA5E9`, `#0284C7`, `#0369A1`). |

## Design harvest

| ID | Surface | Fact |
|---|---|---|
| H1 | `JobStatusSummaryDto` (`HotshotLogistics.Domain.DTOs`) and `JobStatusSummaryResponse` (`HotshotLogistics.Api.Models`) | Sealed records carrying four non-negative `int` properties (`Pending`, `Assigned`, `EnRoute`, `Received`) serialized as camelCase JSON `{"pending":0,"assigned":0,"enRoute":0,"received":0}` with no job entity fields. |
| H2 | `GET /api/Job/summary/by-status` (`JobController.GetJobStatusSummary`) | Authenticated endpoint (`AuthorizationPolicies.ManagerAdminOrDriver`) returning `200 OK` with `JobStatusSummaryResponse` documented via `[ProducesResponseType]`; distinct two-segment path does not shadow `GET /api/Job/{id}`. |
| H3 | `IJobRepository.GetStatusSummaryAsync(JobFilterDto? filter = null, CancellationToken cancellationToken = default)` | Runs a single `SELECT Status, COUNT(*) AS JobCount FROM Jobs {whereClause} GROUP BY Status` command (using `IX_Jobs_Status` when unfiltered) and zero-fills missing `JobStatus` buckets so `Pending + Assigned + EnRoute + Received` equals total matching jobs at that instant. |
| H4 | `IRealtimeHubClient.JobStatusCountsUpdated` & `IRealtimeService.BroadcastJobStatusCounts` | SignalR server-to-client method `JobStatusCountsUpdated` broadcast to `RealtimeGroups.Admins` with the post-commit `JobStatusSummaryDto` whenever `JobService` creates a job, deletes a `Pending` job, assigns a driver, or changes a job's `Status`; broadcast failures are logged and swallowed so persisted job mutations are never rolled back. |
| H5 | `SignalRService` (`src/services/signalr.ts`) & `JOB_STATUS_COUNTS_UPDATED_EVENT` (`src/services/signalr-events.ts`) | Exposes `onJobStatusCountsUpdated`/`offJobStatusCountsUpdated` and `onReconnected`/`offReconnected`; when `@microsoft/signalr` completes an automatic reconnect (`connection.onreconnected`), the server's `RealtimeHub.OnConnectedAsync` automatically adds authorized admin/manager callers back to `RealtimeGroups.Admins` and `SignalRService` notifies registered reconnect subscribers to re-fetch status counts. |
| H6 | `apiService.getJobStatusSummary()` & `parseJobStatusCounts` (`src/services/api.ts`) | Calls `GET /api/job/summary/by-status` and validates at the trust boundary that `pending`, `assigned`, `enRoute`, and `received` are non-negative integers; shared validator also guards incoming `JobStatusCountsUpdated` SignalR payloads before cache writes. |
| H7 | `JobStatusCards` (`src/components/dashboard/JobStatusCards.tsx`) & `DashboardOverview` | Four-card responsive grid (`grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-6`) rendered between headline metrics and `RecentJobs`, using `StatCard` card geometry (`bg-white p-6 rounded-lg shadow`, `w-8 h-8 rounded-md` left icon badge, `text-sm font-medium text-gray-500` label, `text-2xl font-semibold text-gray-900` count), theme badge classes (`bg-job-pending`, `bg-job-assigned`, `bg-job-en-route`, `bg-job-received`), Lucide icons (`Hourglass`, `ClipboardList`, `Truck`, `Inbox`), skeleton placeholders while loading, and an isolated `role="alert"` error state that leaves the rest of the overview functional. |

## Tasks

- **T1 — Domain DTO, repository atomic status aggregation, and scoped DB tests:**
  - Files: `3-Domain/HotshotLogistics.Domain/DTOs/JobStatusSummaryDto.cs`, `3-Domain/HotshotLogistics.Contracts/Repositories/IJobRepository.cs`, `4-Persistence/HotshotLogistics.Data/Repositories/JobRepository.cs`, `5-Test/tests/HotshotLogistics.Tests/Jobs/JobRepositoryTests.cs`.
  - Test proof: `JobRepositoryTests` proves `GetStatusSummaryAsync` returns exact counts across multiple statuses, zero-fills statuses with no jobs, and sums to `GetJobCountAsync` for the test's isolated customer rows.
- **T2 — Application service, SignalR hub contract, and real-time counts broadcast:**
  - Files: `3-Domain/HotshotLogistics.Contracts/Hubs/IRealtimeHub.cs`, `3-Domain/HotshotLogistics.Contracts/Services/IRealtimeService.cs`, `3-Domain/HotshotLogistics.Contracts/Services/IJobService.cs`, `2-Application/HotshotLogistics.Application/Services/RealtimeService.cs`, `2-Application/HotshotLogistics.Application/Services/JobService.cs`, `5-Test/tests/HotshotLogistics.Tests/Jobs/JobServiceStatusBroadcastTests.cs`, `5-Test/tests/HotshotLogistics.Tests/Communication/RealtimeBroadcastWireTests.cs`.
  - Test proof: `RealtimeBroadcastWireTests` proves `BroadcastJobStatusCounts` targets `IRealtimeHubClient.JobStatusCountsUpdated` on `RealtimeGroups.Admins`; `JobServiceStatusBroadcastTests` proves counts broadcast on create, status change, driver assignment, and `Pending` delete, does not broadcast when status is unchanged, and swallows hub failures.
- **T3 — Job API summary endpoint, authorization policy, wire shape, routing, and end-to-end DB+SignalR integration tests:**
  - Files: `2-Application/HotshotLogistics.Application/Authorization/AuthorizationPolicies.cs`, `1-Presentation/HotshotLogistics.Api/Program.cs`, `1-Presentation/HotshotLogistics.Api/Models/JobStatusSummaryResponse.cs`, `1-Presentation/HotshotLogistics.Api/Controllers/JobController.cs`, `5-Test/tests/HotshotLogistics.Tests/Jobs/JobControllerTests.cs`, `5-Test/HotshotLogistics.Api.Tests/DtoWireShapeTests.cs`, `5-Test/HotshotLogistics.Api.Tests/JobSummaryAuthorizationAndRoutingTests.cs`, `5-Test/tests/HotshotLogistics.IntegrationTests/JobStatusBroadcastIntegrationTests.cs`, `5-Test/tests/HotshotLogistics.IntegrationTests/JobStatusSummaryIntegrationTests.cs`.
  - Test proof: `DtoWireShapeTests` pins JSON wire shape; `JobSummaryAuthorizationAndRoutingTests` proves `401` anonymous, `403` `Customer`, `200` for `Admin`/`Manager`/`Driver`, OpenAPI contract presence in `/swagger/v1/swagger.json`, constant-shape count-only payload, and non-shadowing coexistence with `GET /api/Job/{id}` (including `id = "summary"`); `JobStatusSummaryIntegrationTests` runs serialized in `DatabaseCollection` against `hotshot_logistics_test` with `TestRowCleanup` and `IAsyncLifetime.DisposeAsync` restoration so a status has a genuine count of zero, proving exact stored-data counts, sum-to-total, and live SignalR `JobStatusCountsUpdated` + API movement on status transition.
- **T4 — Admin dashboard API parser, SignalR push + reconnect handling, `JobStatusCards` UI, and Playwright E2E suite:**
  - Files: `1-Presentation/admin-dashboard/src/types/index.ts`, `1-Presentation/admin-dashboard/src/app/globals.css`, `1-Presentation/admin-dashboard/src/services/api.ts`, `1-Presentation/admin-dashboard/src/services/signalr-events.ts`, `1-Presentation/admin-dashboard/src/services/signalr.ts`, `1-Presentation/admin-dashboard/src/components/dashboard/JobStatusCards.tsx`, `1-Presentation/admin-dashboard/src/components/dashboard/DashboardOverview.tsx`, `1-Presentation/admin-dashboard/tests/utils/signalr-mock.ts`, `1-Presentation/admin-dashboard/tests/dashboard-overview.spec.ts`.
  - Test proof: `dashboard-overview.spec.ts` proves the four status cards render between headline metrics and `RecentJobs`, match `StatCard` styling, display exact counts including `0`, use the specified hex badge colours and icons, render loading and isolated error states without blocking the rest of the overview, update in place on SignalR `JobStatusCountsUpdated` with zero additional HTTP summary requests, and re-fetch over HTTP when a lost SignalR connection reconnects.

## Test plan

1. **Red/green unit & wire tests:** Run `5-Test/run-task-tests.sh` before and after each backend task (`JobRepositoryTests`, `JobServiceStatusBroadcastTests`, `RealtimeBroadcastWireTests`, `JobControllerTests`, `DtoWireShapeTests`, `JobSummaryAuthorizationAndRoutingTests`, `JobStatusSummaryIntegrationTests`).
2. **Red/green Playwright E2E tests:** Run `1-Presentation/admin-dashboard/scripts/task-e2e.sh` before and after T4 (`dashboard-overview.spec.ts`).
3. **Full verification gates before commit:**
   - `dotnet format HotshotLogistics.sln whitespace --verify-no-changes`
   - `dotnet format HotshotLogistics.sln style --verify-no-changes`
   - `dotnet build HotshotLogistics.sln -c Release -nr:false -p:UseSharedCompilation=false`
   - `7-Deployment/dev-env/dev-env-up.sh` followed by `HotshotLogistics.Tests`, `HotshotLogistics.IntegrationTests`, `HotshotLogistics.Api.Tests`, and `HotshotLogistics.DbSetup.Tests`
   - In `1-Presentation/admin-dashboard`: `npm run lint`, `npx --no-install tsc --noEmit`, `npm run build`, and `npx --no-install playwright test --project=chromium`

## Documentation to update

- `6-Docs/api/architecture.md` (cites `HotshotLogistics.Api.Controllers.JobController` via `docs_find_documents_citing_code_symbol`; harvest `GET /api/Job/summary/by-status`, `ManagerAdminOrDriver` policy, `JobStatusSummaryDto`/`JobStatusSummaryResponse`, and `JobStatusCountsUpdated` SignalR event).
- `6-Docs/admin-dashboard/architecture.md` (documents dashboard overview data flow, React Query cache keys, and SignalR client events; harvest `JobStatusCards`, `['job-status-counts']` cache push + reconnect refetch, and `/api/job/summary/by-status` consumption).
- `6-Docs/catalog.md` (update review metadata/summary for `Api` and `admin-dashboard` components during `docs-dev` closeout).

## Risks

- **Query invalidation leakage (`['jobs']` vs `['job-status-counts']`):** `DashboardOverview` invalidates `{ queryKey: ['jobs'] }` on `JobStatusUpdated`. Using top-level `['job-status-counts']` prevents prefix invalidation from triggering unintended HTTP re-requests on status changes, verified by asserting request count in Playwright.
- **SignalR group membership and state staleness across reconnects:** `@microsoft/signalr` assigns a new `connectionId` on automatic reconnect; `RealtimeHub.OnConnectedAsync` automatically adds authorized admin/manager callers to `RealtimeGroups.Admins`, and `SignalRService` triggers `onReconnected` callbacks so `DashboardOverview` re-reads `/api/job/summary/by-status` over HTTP.
- **Shared seeded test database interference:** The shared `hotshot_logistics_test` database contains seeded jobs across all four statuses and uses the least-privilege `hotshot_app` login (`db_datareader`/`db_datawriter`). `JobRepositoryTests` verifies scoped zero-filled `GROUP BY Status` SQL counts for an isolated customer, and `JobStatusSummaryIntegrationTests` runs serialized in `DatabaseCollection` using batched parking/restoration in `IAsyncLifetime.DisposeAsync` plus `TestRowCleanup` so unfiltered summary counts, genuine zero-status counts, and live WebSocket SignalR deltas are verified deterministically without leaving residual changes.

## Completion summary

### Shipped changes

- **Domain & Persistence (`T1`):** Added `JobStatusSummaryDto` (`Pending`, `Assigned`, `EnRoute`, `Received`) and `IJobRepository.GetStatusSummaryAsync` / `JobRepository.GetStatusSummaryAsync`, executing a single `SELECT Status, COUNT(*) AS JobCount FROM Jobs ... GROUP BY Status` query with C# zero-filling across all four `JobStatus` values.
- **Application & SignalR (`T2`):** Added `IRealtimeHubClient.JobStatusCountsUpdated`, `IRealtimeService.BroadcastJobStatusCounts`, `IJobService.GetJobStatusSummaryAsync`, and post-commit `JobStatusCountsUpdated` broadcasts to `RealtimeGroups.Admins` in `JobService` whenever a job is created, assigned a driver, transitions status, or is deleted while `Pending`, swallowing broadcast errors so persisted job changes never fail.
- **Job API Contract & Security (`T3`):** Added `AuthorizationPolicies.ManagerAdminOrDriver` (`Admin`, `Manager`, `Driver`), `JobStatusSummaryResponse`, and `GET /api/Job/summary/by-status` on `JobController` documented in OpenAPI without shadowing `GET /api/Job/{id}`.
- **Admin Dashboard (`T4`):** Added `JobStatusCounts`, theme colour variables (`--color-job-pending` `#3B82F6`, `--color-job-assigned` `#0EA5E9`, `--color-job-en-route` `#0284C7`, `--color-job-received` `#0369A1`), `parseJobStatusCounts` and `apiService.getJobStatusSummary()`, `JOB_STATUS_COUNTS_UPDATED_EVENT` + `SignalRService` `onJobStatusCountsUpdated` and `onReconnected` listeners, and `JobStatusCards` integrated on `DashboardOverview` between headline metrics and `RecentJobs` with `['job-status-counts']` SignalR cache updates and reconnect-only HTTP refetching.

### Verification results

- `dotnet format HotshotLogistics.sln whitespace --verify-no-changes`: passed (0 changes).
- `dotnet format HotshotLogistics.sln style --verify-no-changes`: passed (0 changes).
- `dotnet build HotshotLogistics.sln -c Release`: passed (0 warnings, 0 errors).
- `HotshotLogistics.Tests`: 435 passed, 0 failed.
- `HotshotLogistics.Api.Tests`: 112 passed, 0 failed.
- `HotshotLogistics.IntegrationTests`: 45 passed, 0 failed.
- `HotshotLogistics.DbSetup.Tests`: 6 passed, 0 failed.
- `1-Presentation/admin-dashboard` (`npm run lint`, `tsc --noEmit`, `next build`): passed (0 errors).
- `1-Presentation/admin-dashboard` Playwright E2E (`npx playwright test --project=chromium`): 95 passed, 0 failed.

## Closeout mapping

| ID | Destination | Documentation impact | Impact components | Last reviewed | Status | ADR disposition |
|---|---|---|---|---|---|---|
| D1 | [`6-Docs/api/architecture.md#components-and-interfaces`](../../api/architecture.md#components-and-interfaces) | extends-component | Api | 2026-11-29 | Archived | no ADR — ADR waiver: extends the existing `JobController` route table with two-segment `GET /api/Job/summary/by-status` to avoid `{id}` shadowing without introducing a new API boundary or cross-cutting routing pattern |
| D2 | [`6-Docs/api/architecture.md#authorization`](../../api/architecture.md#authorization) | extends-component | Api | 2026-11-29 | Archived | no ADR — ADR waiver: composes existing operational role claims (`Admin`, `Manager`, `Driver`) using the established `AuthorizationPolicies` pattern on a single endpoint |
| D3 | [`6-Docs/api/architecture.md#data-models`](../../api/architecture.md#data-models) | extends-component | Api | 2026-11-29 | Archived | no ADR — ADR waiver: applies the repository's native ADO.NET pattern via a single `GROUP BY Status` SQL read over `IX_Jobs_Status` with C# zero-filling |
| D4 | [`6-Docs/api/architecture.md#realtime-hub`](../../api/architecture.md#realtime-hub) | extends-component | Api | 2026-11-29 | Archived | no ADR — ADR waiver: adds one typed client event (`JobStatusCountsUpdated`) on the existing `/realtime` hub and `RealtimeGroups.Admins` broadcast path without altering hub topology |
| D5 | [`6-Docs/admin-dashboard/architecture.md#architecture`](../../admin-dashboard/architecture.md#architecture) | extends-component | admin-dashboard | 2026-11-29 | Archived | no ADR — ADR waiver: component-scoped TanStack Query cache-key isolation (`['job-status-counts']`) and SignalR reconnect refetch handling within `DashboardOverview` |
| D6 | [`6-Docs/admin-dashboard/architecture.md#components-and-interfaces`](../../admin-dashboard/architecture.md#components-and-interfaces) | extends-component | admin-dashboard | 2026-11-29 | Archived | no ADR — ADR waiver: applies the existing React coding standard by defining Tailwind `@theme` custom properties in `globals.css` rather than inline styles |
| H1 | [`6-Docs/api/architecture.md#data-models`](../../api/architecture.md#data-models) | extends-component | Api | 2026-11-29 | Archived | no ADR — ADR waiver: endpoint response record (`JobStatusSummaryResponse`) and domain summary DTO (`JobStatusSummaryDto`) following existing `sealed record` DTO conventions |
| H2 | [`6-Docs/api/architecture.md#components-and-interfaces`](../../api/architecture.md#components-and-interfaces) | extends-component | Api | 2026-11-29 | Archived | no ADR — ADR waiver: documents the delivered `GET /api/Job/summary/by-status` endpoint and OpenAPI response contract under `JobController` |
| H3 | [`6-Docs/api/architecture.md#data-models`](../../api/architecture.md#data-models) | extends-component | Api | 2026-11-29 | Archived | no ADR — ADR waiver: repository aggregation contract (`IJobRepository.GetStatusSummaryAsync`) and zero-fill invariant within the existing ADO.NET persistence layer |
| H4 | [`6-Docs/api/architecture.md#realtime-hub`](../../api/architecture.md#realtime-hub) | extends-component | Api | 2026-11-29 | Archived | no ADR — ADR waiver: extends post-commit SignalR broadcasting in `JobService` and `RealtimeService` with existing non-throwing error-handling semantics |
| H5 | [`6-Docs/admin-dashboard/architecture.md#architecture`](../../admin-dashboard/architecture.md#architecture) | extends-component | admin-dashboard | 2026-11-29 | Archived | no ADR — ADR waiver: extends the dashboard `SignalRService` wrapper with `JobStatusCountsUpdated` and `onReconnected` listeners over the existing `/realtime` hub connection |
| H6 | [`6-Docs/admin-dashboard/architecture.md#error-handling`](../../admin-dashboard/architecture.md#error-handling) | extends-component | admin-dashboard | 2026-11-29 | Archived | no ADR — ADR waiver: extends `apiService` trust-boundary validation (`parseJobStatusCounts`) using the established response-parser pattern |
| H7 | [`6-Docs/admin-dashboard/architecture.md#components-and-interfaces`](../../admin-dashboard/architecture.md#components-and-interfaces) | extends-component | admin-dashboard | 2026-11-29 | Archived | no ADR — ADR waiver: presentation component composition (`JobStatusCards`) and isolated loading/error UI matching existing `StatCard` conventions |


