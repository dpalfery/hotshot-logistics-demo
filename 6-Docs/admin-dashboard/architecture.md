---
id: admin-dashboard/architecture
title: Admin dashboard architecture
doc-type: architecture
status: current
component: admin-dashboard
source-root: 1-Presentation/admin-dashboard
owner: unassigned
last-reviewed: 2026-11-29
code-refs:
  - JobsManagement
  - DashboardOverview
  - JobStatusCards
---

# Admin dashboard architecture

## Overview

The admin dashboard is a Next.js App Router UI for dispatchers: jobs, drivers, tracking, billing, and login. It is a presentation client of the API. It does not own SQL access or domain invariants.

## Architecture

```mermaid
flowchart LR
  pages[App Router pages]
  components[Feature components]
  apiClient[apiService]
  api[HotshotLogistics.Api]
  pages --> components
  components --> apiClient
  apiClient --> api
```

TanStack Query caches server state. MSAL handles Azure AD sign-in. SignalR connects to the API `/realtime` hub for live updates: `useRealtimeSubscription` (`src/lib`) opens the connection while a view is mounted and registers its handlers, and the event names live in `src/services/signalr-events.ts`. The hub refuses anonymous clients, so the client sends the same token as the API calls (`accessTokenFactory`). The server sends `JobStatusUpdated` to the `admins` group, which the hub adds managers and admins to when they connect; the overview refetches its job queries on it, and says so when the connection cannot be opened.

### Live job status counts

`DashboardOverview` fetches job status counts via `apiService.getJobStatusSummary()` under the dedicated TanStack Query key `['job-status-summary']`, separate from `['jobs']` so that `JobStatusUpdated` invalidations for recent jobs and headline metrics never trigger a redundant `/api/job/status-summary` request.

`SignalRService` (`src/services/signalr.ts`) exposes `onJobStatusCountsUpdated` / `offJobStatusCountsUpdated` (subscribed to `JOB_STATUS_COUNTS_UPDATED_EVENT = 'JobStatusCountsUpdated'`) and `onReconnected` / `offReconnected` wired to `HubConnection.onreconnected`. When `JobStatusCountsUpdated` arrives, `DashboardOverview` validates the payload with `parseJobStatusSummary` and updates `['job-status-summary']` in place via `queryClient.setQueryData` without re-requesting the API. It invalidates `['job-status-summary']` only when SignalR fires `onreconnected`.

## Components and interfaces

| Area | Path |
| --- | --- |
| Shell | `src/app/layout.tsx` |
| Jobs | `src/app/jobs/page.tsx`, `JobsManagement` |
| Drivers | `src/app/drivers/page.tsx` |
| Overview | `src/components/dashboard/` (`DashboardOverview`, `StatCard`, `JobStatusCards`, `RecentJobs`) |
| Tracking | `src/app/tracking/page.tsx`, `TrackingDashboard` |
| Billing | `src/app/billing/page.tsx` |
| Login | `src/app/(auth)/login/page.tsx` |
| Auth | `src/components/auth/` |
| HTTP | `src/services/api.ts` |
| Live updates | `src/services/signalr.ts`, `src/services/signalr-events.ts`, `src/lib/useRealtimeSubscription.ts` |
| Request interception | `proxy.ts` (dashboard root) — production HTTPS redirect and security headers |

### Job status cards

`DashboardOverview` renders `JobStatusCards` (`src/components/dashboard/JobStatusCards.tsx`) between the headline metrics (`[data-testid="stats-container"]`) and `RecentJobs`. `JobStatusCards` is a dedicated component (keeping `StatCard` focused on headline metrics) that matches `StatCard` geometry—card size, padding, corner radius, shadow, and type scale—and displays the four statuses (`Pending`, `Assigned`, `EnRoute`, `Received`) with `lucide-react` icons (`Hourglass`, `ClipboardList`, `Truck`, `Inbox`) inside rounded square badges using inline hex background colours (`#3B82F6`, `#0EA5E9`, `#0284C7`, `#0369A1`). It renders its own loading and error states independently without blocking or hiding the rest of the overview.

## Data models

Shared TypeScript types live in `src/types`. They mirror API DTOs; the API remains the source of truth. `JobStatus` is the server's `Pending`, `Assigned`, `EnRoute` and `Received`; the API sends it as a number and `apiService` converts it. `JobStatusSummary` mirrors `JobStatusSummaryDto` (`pending`, `assigned`, `enRoute`, `received`). The other enums are not converted yet ([wire types todo](../todo/admin-dashboard-api-wire-types.md)).

## Error handling

`apiService` validates the shape of the jobs, job status summary, drivers and overdue-invoices responses (a job with a status the server does not define fails it; `apiService.getJobStatusSummary()` fetches `/job/status-summary` and `parseJobStatusSummary` validates at the service boundary that `pending`, `assigned`, `enRoute`, and `received` are non-negative integers); a response that fails is an error. Each view shows distinct loading, error, empty and data states, and each overview statistic, the `JobStatusCards` group, and the Recent Jobs list wait only for their own request (Active Jobs is a server-side count, `GET /api/job?isActive=true&pageSize=1`, separate from the first page of jobs). Query and mutation errors surface in the feature components. Auth failures redirect through the MSAL / protected-route wrappers.

## Testing strategy

Playwright specs under `tests/` cover auth, dashboard overview, jobs, drivers, tracking, and billing. Run `npm test` from the dashboard source root. Tests mock the API per test; live updates are tested by mocking the SignalR negotiate request and WebSocket (`tests/utils/signalr-mock.ts`), so the app runs its real client. `tests/dashboard-overview.spec.ts` verifies `JobStatusCards` rendering, independent loading and error states, in-place `JobStatusCountsUpdated` updates without re-requesting `/api/job/status-summary`, and reconnect re-fetching. A test pushes `JobStatusUpdated` and checks the overview refetches, and another checks the connection carries the token. Delivery from the server is covered by the API tests. The tracking view's `LocationUpdate` and `Notification` events do not yet match the hub ([tracking live events](../todo/tracking-live-events-contract.md)).
