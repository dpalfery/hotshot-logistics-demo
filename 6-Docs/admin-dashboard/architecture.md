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
  - JobStatusCards
  - StatCard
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

Every mounted subscriber shares one connection (`signalRService`). A subscriber that calls `connect()` while another subscriber's start is still in progress waits for that same start, so every subscriber learns whether the connection opened or failed, and the overview's "Live updates are unavailable" alert appears no matter which subscriber started the connection. `onReconnected` / `offReconnected` let a view run a callback after an automatic reconnect, to re-read what it may have missed while offline.

### Job status cards

The overview shows four job status cards — Pending, Assigned, EnRoute and Received — between the headline metrics and Recent Jobs. `JobStatusCards` reads them with `apiService.getJobStatusCounts()` (`GET /api/job/status-counts`, see the API's [job status counts](../api/architecture.md#job-status-counts)) under its own query key `['job-status-counts']`. That key is outside the `['jobs']` prefix the overview invalidates on `JobStatusUpdated`, so a status change never re-requests the counts:

- On `JobStatusCountsUpdated` (`JOB_STATUS_COUNTS_UPDATED_EVENT`, subscribed with `SignalRService.onJobStatusCountsUpdated`) the card group writes the pushed counts straight into the query cache with `setQueryData`; it makes no request. A malformed push is ignored and the counts are read again.
- After the connection comes back (`onReconnected`), the query is invalidated, so the counts are read once to cover any push missed while offline.

```mermaid
sequenceDiagram
  participant Cards as JobStatusCards
  participant Api as HotshotLogistics.Api
  participant Hub as /realtime (admins)
  Cards->>Api: GET /api/job/status-counts (on mount)
  Api-->>Cards: { pending, assigned, enRoute, received, total }
  Hub-->>Cards: JobStatusCountsUpdated(counts) after each change
  Note over Cards: setQueryData, no request
  Hub-->>Cards: reconnected
  Cards->>Api: GET /api/job/status-counts (invalidate)
```

Each card is a `StatCard` with the headline metrics' size, spacing, corner radius, shadow and type scale, and a white `lucide-react` icon in a rounded square badge to the left of the status name: Pending `#3B82F6` Hourglass, Assigned `#0EA5E9` ClipboardList, EnRoute `#0284C7` Truck, Received `#0369A1` Inbox (Tailwind arbitrary colour values). `StatCard` takes an `icon` node — a letter for the headline metrics, an icon for the status cards — and an optional `cardTestId` that tells the groups apart (`stats-card`, `job-status-card`). Its loading skeleton is exactly the value's height (2rem), so the page does not shift when a card's value arrives.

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

## Data models

Shared TypeScript types live in `src/types`. They mirror API DTOs; the API remains the source of truth. `JobStatus` is the server's `Pending`, `Assigned`, `EnRoute` and `Received`; the API sends it as a number and `apiService` converts it. `JobStatusCounts` mirrors the API's five integers (`pending`, `assigned`, `enRoute`, `received`, `total`). The other enums are not converted yet ([wire types todo](../todo/admin-dashboard-api-wire-types.md)).

## Error handling

`apiService` validates the shape of the jobs, drivers, overdue-invoices and job status counts responses (a job with a status the server does not define fails it; every count must be a non-negative integer, so a missing count is an error, never a `0`). `parseJobStatusCounts` is exported so the pushed counts pass the same check. A response that fails is an error. Each view shows distinct loading, error, empty and data states, and each overview statistic and the Recent Jobs list wait only for their own request (Active Jobs is a server-side count, `GET /api/job?isActive=true&pageSize=1`, separate from the first page of jobs). The job status cards show a loading state until their counts arrive and, when they cannot be read, an alert that names only the status counts; the rest of the overview still renders. Query and mutation errors surface in the feature components. Auth failures redirect through the MSAL / protected-route wrappers.

## Testing strategy

Playwright specs under `tests/` cover auth, dashboard overview, jobs, drivers, tracking, and billing. Run `npm test` from the dashboard source root. Tests mock the API per test; live updates are tested by mocking the SignalR negotiate request and WebSocket (`tests/utils/signalr-mock.ts`), so the app runs its real client. A test pushes `JobStatusUpdated` and checks the overview refetches, and another checks the connection carries the token. The overview's Job Status Cards tests check the counts (including a `0`), their position, colours, icons and card classes, the loading and error states, an update from a pushed `JobStatusCountsUpdated` without a request, and a re-read after the connection drops and comes back. Delivery from the server is covered by the API tests. The tracking view's `LocationUpdate` and `Notification` events do not yet match the hub ([tracking live events](../todo/tracking-live-events-contract.md)). The tracking view's `LocationUpdate` and `Notification` events do not yet match the hub ([tracking live events](../todo/tracking-live-events-contract.md)).
