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

TanStack Query caches server state. MSAL handles Azure AD sign-in. SignalR connects to the API `/realtime` hub for
live updates using the same authentication as API calls. All mounted consumers of `useRealtimeSubscription`
(`src/lib`) share one connection. Each consumer registers and removes its own handlers; the last consumer to leave
closes the connection. The shared client automatically retries interrupted connections and notifies registered
reconnect handlers when the connection is restored.

### Overview job status cards

The **Jobs by status** group shows Pending, Assigned, EnRoute, and Received between the headline metrics and Recent
Jobs. It uses the same responsive grid and `StatCard` layout as the headline metrics. Counts load and fail as a group,
independently of the headline metrics and Recent Jobs, and a valid zero displays as `0`, not as a loading or error state.

On startup, the cards give SignalR up to two seconds to confirm `admins` membership with `SubscribeToJobStatusSummary`
before reading the [counts endpoint](../api/architecture.md#job-status-summary). If realtime stalls or fails, the cards
load counts over HTTP without waiting further. If startup membership is confirmed after that fallback begins, the
cards read the counts once more to catch up. After reconnect, the cards confirm membership again before resyncing.
A valid `JobStatusSummaryUpdated` push replaces all four counts directly without triggering an HTTP request, and
an already in-flight HTTP response cannot overwrite a newer valid push.

The separate `JobStatusUpdated` event still refreshes the headline job queries and Recent Jobs; it does not refresh the
status cards. The overview reports when the live connection cannot be opened.

## Components and interfaces

| Area | Path |
| --- | --- |
| Shell | `src/app/layout.tsx` |
| Jobs | `src/app/jobs/page.tsx`, `JobsManagement` |
| Drivers | `src/app/drivers/page.tsx` |
| Overview | `src/components/dashboard/` (`DashboardOverview`, `JobStatusCards`, `StatCard`, `RecentJobs`) |
| Tracking | `src/app/tracking/page.tsx`, `TrackingDashboard` |
| Billing | `src/app/billing/page.tsx` |
| Login | `src/app/(auth)/login/page.tsx` |
| Auth | `src/components/auth/` |
| HTTP | `src/services/api.ts` |
| Live updates | `src/services/signalr.ts`, `src/services/signalr-events.ts`, `src/lib/useRealtimeSubscription.ts` |
| Request interception | `proxy.ts` (dashboard root) — production HTTPS redirect and security headers |

## Data models

Shared TypeScript types live in `src/types`. They mirror API DTOs; the API remains the source of truth. `JobStatus` is the server's `Pending`, `Assigned`, `EnRoute` and `Received`; the API sends it as a number and `apiService` converts it. The other enums are not converted yet ([wire types todo](../todo/admin-dashboard-api-wire-types.md)).

## Error handling

`apiService` validates the shape of the jobs, drivers and overdue-invoices responses (a job with a status the server does not define fails it); a response that fails is an error. Each view shows distinct loading, error, empty and data states, and each overview statistic and the Recent Jobs list wait only for their own request (Active Jobs is a server-side count, `GET /api/job?isActive=true&pageSize=1`, separate from the first page of jobs). Query and mutation errors surface in the feature components. Auth failures redirect through the MSAL / protected-route wrappers.

## Testing strategy

Playwright specs under `tests/` cover auth, dashboard overview, jobs, drivers, tracking, and billing. Run `npm test`
from the dashboard source root. Tests mock the API and use `tests/utils/signalr-mock.ts` to exercise the real client
against mocked negotiation and WebSockets. The overview tests cover independent count states, zero counts, direct
summary pushes, and reconnect recovery. They also cover the separate `JobStatusUpdated` refetch path. Delivery from
the server is covered by the API tests. The tracking view's `LocationUpdate` and `Notification` events do not yet
match the hub ([tracking live events](../todo/tracking-live-events-contract.md)).
