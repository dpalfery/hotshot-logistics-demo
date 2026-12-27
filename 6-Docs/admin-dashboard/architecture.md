---
id: admin-dashboard/architecture
title: Admin dashboard architecture
doc-type: architecture
status: current
component: admin-dashboard
source-root: 1-Presentation/admin-dashboard
owner: unassigned
last-reviewed: 2026-12-27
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

TanStack Query caches server state. MSAL handles Azure AD sign-in. SignalR connects to the API `/realtime` hub for live updates: `useRealtimeSubscription` (`src/lib`) opens the connection while a view is mounted and registers its handlers, and the event names live in `src/services/signalr-events.ts`. The hub refuses anonymous clients, so the client sends the same token as the API calls (`accessTokenFactory`). The server sends `JobStatusUpdated` to the `admins` group, which the hub adds managers and admins to when they connect; the overview refetches its job queries on it, and says so when the connection cannot be opened. The same connection carries the `JobStatusSummaryUpdated` counts-only event described below.

## Components and interfaces

| Area | Path |
| --- | --- |
| Shell | `src/app/layout.tsx` |
| Jobs | `src/app/jobs/page.tsx`, `JobsManagement` |
| Drivers | `src/app/drivers/page.tsx` |
| Overview | `src/components/dashboard/` (`DashboardOverview`, `StatCard`, `RecentJobs`) |
| Tracking | `src/app/tracking/page.tsx`, `TrackingDashboard` |
| Billing | `src/app/billing/page.tsx` |
| Login | `src/app/(auth)/login/page.tsx` |
| Auth | `src/components/auth/` |
| HTTP | `src/services/api.ts` |
| Live updates | `src/services/signalr.ts`, `src/services/signalr-events.ts`, `src/lib/useRealtimeSubscription.ts` |
| Request interception | `proxy.ts` (dashboard root) — production HTTPS redirect and security headers |

### Overview job status summary

The overview renders a four-card `JobStatusSummary` group after the headline
metrics and before Recent Jobs. The cards use the headline metrics' white,
rounded, shadowed dimensions and `grid-cols-1 sm:grid-cols-2 lg:grid-cols-4`
layout, while adding a status-specific Lucide icon and colour:

| Card | Lucide icon | Colour |
| --- | --- | --- |
| Pending | `hourglass` | `#3B82F6` |
| Assigned | `clipboard-list` | `#0EA5E9` |
| EnRoute | `truck` | `#0284C7` |
| Received | `inbox` | `#0369A1` |

The initial summary comes from `GET /api/Job/status-summary`. `apiService`
accepts it only when `pending`, `assigned`, `enRoute`, and `received` are all
present as non-negative integers; an unexpected shape is an error state, not
component data. Zero is valid and is rendered as a count.

The summary owns an independent TanStack Query key, loading placeholder, and
error presentation. A loading or failed summary request does not block the
headline metrics or Recent Jobs.

When the server sends `JobStatusSummaryUpdated` after a persisted job mutation,
the overview replaces the cached summary with the event payload. It does not
request `/api/Job/status-summary` for each event. If SignalR reconnects, the
overview invalidates the summary query once to refetch a resynchronizing snapshot;
that reconnect refresh is the only event-driven HTTP request for this data.

## Data models

Shared TypeScript types live in `src/types`. They mirror API DTOs; the API remains the source of truth. `JobStatus` is the server's `Pending`, `Assigned`, `EnRoute` and `Received`; the API sends it as a number and `apiService` converts it. `JobStatusSummary` is the fixed `pending`, `assigned`, `enRoute`, and `received` integer shape used by both HTTP and `JobStatusSummaryUpdated`. The other enums are not converted yet ([wire types todo](../todo/admin-dashboard-api-wire-types.md)).

## Error handling

`apiService` validates the shape of the jobs, job status summary, drivers and overdue-invoices responses (a job with a status the server does not define fails it); a response that fails is an error. Each view shows distinct loading, error, empty and data states, and each overview statistic, the status summary, and the Recent Jobs list wait only for their own request (Active Jobs is a server-side count, `GET /api/job?isActive=true&pageSize=1`, separate from the first page of jobs). Query and mutation errors surface in the feature components. Auth failures redirect through the MSAL / protected-route wrappers.

## Testing strategy

Playwright specs under `tests/` cover auth, dashboard overview, jobs, drivers, tracking, and billing. Run `npm test` from the dashboard source root. Tests mock the API per test; live updates are tested by mocking the SignalR negotiate request and WebSocket (`tests/utils/signalr-mock.ts`), so the app runs its real client. Overview coverage proves the status cards' placement, values, icons and colours; independent summary loading and error states; cache replacement by `JobStatusSummaryUpdated` without another summary request; and summary refetch after reconnect. A separate test pushes `JobStatusUpdated` and checks the job queries refetch, and another checks the connection carries the token. Delivery from the server is covered by the API tests. The tracking view's `LocationUpdate` and `Notification` events do not yet match the hub ([tracking live events](../todo/tracking-live-events-contract.md)).
