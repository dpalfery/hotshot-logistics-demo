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

TanStack Query caches server state. MSAL handles Azure AD sign-in. SignalR connects to the API `/realtime` hub for live updates: `useRealtimeSubscription` (`src/lib`) opens the connection while a view is mounted and registers its handlers, and the event names live in `src/services/signalr-events.ts`. The hub refuses anonymous clients, so the client sends the same token as the API calls (`accessTokenFactory`). The server sends both `JobStatusUpdated` and `JobStatusSummaryUpdated` to the `admins` group, which the hub adds managers and admins to when they connect. The overview refetches its job queries on the job event and writes a pushed status summary directly to its independent query cache; it says when the connection cannot be opened.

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

Shared TypeScript types live in `src/types`. They mirror API DTOs; the API remains the source of truth. `JobStatus` is the server's `Pending`, `Assigned`, `EnRoute` and `Received`; the API sends it as a number and `apiService` converts it. `JobStatusSummary` is the validated four-field response from `GET /api/Job/status-summary`: `pending`, `assigned`, `enRoute`, and `received`. The other enums are not converted yet ([wire types todo](../todo/admin-dashboard-api-wire-types.md)).

`DashboardOverview` stores that summary under the independent TanStack Query key `['job-status-summary']`, outside the `jobs` prefix. The initial mount fetches it once. A `JobStatusSummaryUpdated` payload is validated and written directly to that cache, so the dashboard consumes pushed counts without another summary request. On SignalR reconnect, the summary query is invalidated for one reconciliation fetch; job-list queries remain separately driven by `JobStatusUpdated`.

The status group is placed between the headline metric cards and `RecentJobs`. It uses the existing `StatCard` layout and
type scale, in this order:

| Status | Lucide icon | Icon background |
|---|---|---|
| Pending | `Hourglass` | `#3B82F6` |
| Assigned | `ClipboardList` | `#0EA5E9` |
| EnRoute | `Truck` | `#0284C7` |
| Received | `Inbox` | `#0369A1` |

The four cards share loading and error state from the summary response, while remaining independent of the other
overview requests. A valid zero is rendered as data rather than as an empty or error state.

## Error handling

`apiService` validates the shape of the jobs, drivers, overdue-invoices, and job-status-summary responses (a job with a status the server does not define fails it). A missing, malformed, or failed summary remains an error; it is never converted to zero. Each view shows distinct loading, error, empty and data states, and each overview statistic and the Recent Jobs list wait only for their own request (Active Jobs is a server-side count, `GET /api/job?isActive=true&pageSize=1`, separate from the first page of jobs). Query and mutation errors surface in the feature components. Auth failures redirect through the MSAL / protected-route wrappers.

## Testing strategy

Playwright specs under `tests/` cover auth, dashboard overview, jobs, drivers, tracking, and billing. Run `npm test` from the dashboard source root. Tests mock the API per test; live updates are tested by mocking the SignalR negotiate request and WebSocket (`tests/utils/signalr-mock.ts`), so the app runs its real client. The suite checks status-card placement and appearance, loading/error/zero states, direct `JobStatusSummaryUpdated` cache updates without a summary GET, and one summary refetch after reconnect. It also checks that `JobStatusUpdated` refetches the job queries and that the connection carries the token. Delivery from the server is covered by the API tests. The tracking view's `LocationUpdate` and `Notification` events do not yet match the hub ([tracking live events](../todo/tracking-live-events-contract.md)).
