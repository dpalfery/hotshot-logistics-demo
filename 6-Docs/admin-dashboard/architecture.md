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
  - SignalRService
  - parseJobStatusCounts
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

TanStack Query caches server state. MSAL handles Azure AD sign-in. SignalR connects to the API `/realtime` hub for live updates: `useRealtimeSubscription` (`src/lib`) opens the connection while a view is mounted and registers its handlers, and the event names live in `src/services/signalr-events.ts`. The hub refuses anonymous clients, so the client sends the same token as the API calls (`accessTokenFactory`). The server sends `JobStatusUpdated` to the `admins` group, which the hub adds managers and admins to when they connect; the overview invalidates its `['jobs']` queries on it, and says so when the connection cannot be opened.

`DashboardOverview` stores job status counts under the top-level TanStack Query key `['job-status-counts']` (kept outside the `['jobs']` key prefix, with `refetchOnWindowFocus: false` and `refetchOnReconnect: false`) so `JobStatusUpdated` invalidations of `['jobs']` never trigger HTTP re-requests of the status summary. When `SignalRService` receives `JobStatusCountsUpdated` (`JOB_STATUS_COUNTS_UPDATED_EVENT` via `onJobStatusCountsUpdated` / `offJobStatusCountsUpdated`), `DashboardOverview` validates the payload with `parseJobStatusCounts` and updates `['job-status-counts']` in place via `queryClient.setQueryData` with zero HTTP re-requests per status change (ignoring malformed live frames). When `@microsoft/signalr` completes an automatic reconnect, the server's `RealtimeHub.OnConnectedAsync` re-adds authorized `ManagerOrAdmin` callers to `RealtimeGroups.Admins` and `SignalRService.onReconnected` (`offReconnected`) notifies subscribers so `DashboardOverview` invalidates `['job-status-counts']` and `['jobs']` to re-fetch over HTTP.

## Components and interfaces

| Area | Path |
| --- | --- |
| Shell | `src/app/layout.tsx` |
| Theme | `src/app/globals.css` (`@theme inline` CSS custom properties) |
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

On `DashboardOverview`, `JobStatusCards` (`src/components/dashboard/JobStatusCards.tsx`) renders a four-card responsive grid (`Pending`, `Assigned`, `EnRoute`, `Received`) positioned between the headline `StatCard` metrics and `RecentJobs`, matching `StatCard` card size, spacing, corner radius, shadow, and type scale. Each card renders a rounded-square left icon badge with a Lucide icon and Tailwind `@theme` hex colour token defined in `src/app/globals.css` (without inline styles): `Pending` `#3B82F6` (`--color-job-pending` / `bg-job-pending`, `Hourglass`), `Assigned` `#0EA5E9` (`--color-job-assigned` / `bg-job-assigned`, `ClipboardList`), `EnRoute` `#0284C7` (`--color-job-en-route` / `bg-job-en-route`, `Truck`), and `Received` `#0369A1` (`--color-job-received` / `bg-job-received`, `Inbox`), displaying `0` when a status has no jobs.

## Data models

Shared TypeScript types live in `src/types`. They mirror API DTOs; the API remains the source of truth. `JobStatus` is the server's `Pending`, `Assigned`, `EnRoute` and `Received`; the API sends it as a number and `apiService` converts it. `JobStatusCounts` (`pending`, `assigned`, `enRoute`, `received`) models the four non-negative integer counts returned by `GET /api/Job/summary/by-status` and pushed on `JobStatusCountsUpdated`. The other enums are not converted yet ([wire types todo](../todo/admin-dashboard-api-wire-types.md)).

## Error handling

`apiService` validates the shape of the jobs, job status summary, drivers and overdue-invoices responses (a job with a status the server does not define fails it); a response that fails is an error. `apiService.getJobStatusSummary()` requests `GET /api/job/summary/by-status` and validates the payload at the trust boundary with `parseJobStatusCounts`, requiring `pending`, `assigned`, `enRoute`, and `received` to be non-negative integers; `parseJobStatusCounts` also guards incoming `JobStatusCountsUpdated` SignalR payloads before cache writes. Each view shows distinct loading, error, empty and data states: each overview headline statistic, `JobStatusCards` (skeleton placeholders while loading and an isolated `role="alert"` error state), and the `RecentJobs` list wait only for their own request so a status-summary failure leaves headline metrics and `RecentJobs` usable (Active Jobs is a server-side count, `GET /api/job?isActive=true&pageSize=1`, separate from the first page of jobs). Query and mutation errors surface in the feature components. Auth failures redirect through the MSAL / protected-route wrappers.

## Testing strategy

Playwright specs under `tests/` cover auth, dashboard overview, jobs, drivers, tracking, and billing. Run `npm test` from the dashboard source root. Tests mock the API per test; live updates are tested by mocking the SignalR negotiate request and WebSocket (`tests/utils/signalr-mock.ts`), so the app runs its real client. Overview specs (`tests/dashboard-overview.spec.ts`) verify `JobStatusCards` placement, `StatCard`-aligned styling, theme badge colours and icons, loading and isolated error states, `JobStatusUpdated` query invalidation, in-place cache updates on `JobStatusCountsUpdated` with zero extra HTTP summary requests, token propagation on negotiate/WebSocket, and HTTP refetch on simulated SignalR reconnect. Delivery from the server is covered by the API tests. The tracking view's `LocationUpdate` and `Notification` events do not yet match the hub ([tracking live events](../todo/tracking-live-events-contract.md)).
