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

TanStack Query caches server state. MSAL handles Azure AD sign-in. SignalR connects to the API `/realtime` hub for live
updates: `useRealtimeSubscription` (`src/lib`) opens the connection while a view is mounted and registers its handlers,
and the event names live in `src/services/signalr-events.ts`. The hub refuses anonymous clients, so the client sends the
same token as the API calls (`accessTokenFactory`). The overview still refreshes its existing job queries on
`JobStatusUpdated` and shows a live-updates warning when the connection cannot be opened.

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

### Overview job status cards

The overview shows Pending, Assigned, EnRoute, and Received between the existing headline metrics and the Recent Jobs
list. The four icon cards use the same `StatCard` component and responsive grid as the headline metrics, using the
card's icon slot. The group loads independently and displays zero as a valid count. A failed or invalid summary shows a
group-specific error without replacing Total Jobs, Active Jobs, Active Drivers, Overdue Invoices, or Recent Jobs. The
live-updates warning is separate from the count read error: the overview can still read counts over HTTP when it cannot
connect to the hub.

The overview reads the [HTTP snapshot](../api/architecture.md#job-status-counts) on mount and again after reconnect to
recover missed changes. When the [hub](../api/architecture.md#realtime-hub) is available, the overview waits for the
`JoinDashboardUpdates` acknowledgement before reading; if joining fails, it still attempts the HTTP read. A
`JobStatusSummaryUpdated` push replaces all four counts directly without requesting another snapshot. A newer push
takes precedence over a snapshot request already in flight.

## Data models

Shared TypeScript types live in `src/types`. They mirror API DTOs; the API remains the source of truth. `JobStatus` is the server's `Pending`, `Assigned`, `EnRoute` and `Received`; the API sends it as a number and `apiService` converts it. The other enums are not converted yet ([wire types todo](../todo/admin-dashboard-api-wire-types.md)).

## Error handling

`apiService` validates the shape of jobs, drivers, overdue-invoices, and job status summary responses. It rejects jobs
with undefined statuses. Both HTTP summaries and realtime summary pushes must contain all four counts as non-negative
integers. Each view shows distinct loading, error, empty and data states, and each overview statistic and the Recent
Jobs list wait only for their own request (Active Jobs is a server-side count, `GET /api/job?isActive=true&pageSize=1`,
separate from the first page of jobs). Query and mutation errors surface in the feature components. Auth failures
redirect through the MSAL / protected-route wrappers.

## Testing strategy

Playwright specs under `tests/` cover auth, dashboard overview, jobs, drivers, tracking, and billing. Run `npm test` from
the dashboard source root. Tests mock the API per test; live updates are tested by mocking the SignalR negotiate
request and WebSocket (`tests/utils/signalr-mock.ts`), so the app runs its real client. Overview tests cover the existing
`JobStatusUpdated` refresh, connection authentication, and the status cards' independent errors, direct push updates,
and reconnect reads. The API tests cover delivery from the server. The tracking view's `LocationUpdate` and
`Notification` events do not yet match the hub ([tracking live events](../todo/tracking-live-events-contract.md)).
