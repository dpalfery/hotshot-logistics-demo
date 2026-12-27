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
  - DashboardOverview
  - JobStatusCountCards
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

TanStack Query caches server state. MSAL handles Azure AD sign-in. SignalR connects to the API `/realtime` hub for live updates: `useRealtimeSubscription` (`src/lib`) opens the connection while a view is mounted and registers its handlers, and the event names live in `src/services/signalr-events.ts`. The hub refuses anonymous clients, so the client sends the same token as the API calls (`accessTokenFactory`). The server sends dashboard events to the `admins` group, which the hub adds managers and admins to when they connect, and the overview says when the connection cannot be opened.

The overview reads `GET /api/Job/summary/by-status` after the real-time
subscription is registered or if the connection cannot be opened. It reads the
summary again after a SignalR reconnect and
applies every pushed `JobStatusCountsUpdated(snapshot)` directly to the status
count cache without an HTTP refetch. The older `JobStatusUpdated` event has a
separate role: it invalidates the existing jobs queries, including the recent
jobs list, and does not drive the status-count cards.

## Components and interfaces

| Area | Path |
| --- | --- |
| Shell | `src/app/layout.tsx` |
| Jobs | `src/app/jobs/page.tsx`, `JobsManagement` |
| Drivers | `src/app/drivers/page.tsx` |
| Overview | `src/components/dashboard/` (`DashboardOverview`, `StatCard`, `JobStatusCountCards`, `RecentJobs`) |
| Tracking | `src/app/tracking/page.tsx`, `TrackingDashboard` |
| Billing | `src/app/billing/page.tsx` |
| Login | `src/app/(auth)/login/page.tsx` |
| Auth | `src/components/auth/` |
| HTTP | `src/services/api.ts` |
| Live updates | `src/services/signalr.ts`, `src/services/signalr-events.ts`, `src/lib/useRealtimeSubscription.ts` |
| Request interception | `proxy.ts` (dashboard root) — production HTTPS redirect and security headers |

## Data models

Shared TypeScript types live in `src/types`. They mirror API DTOs; the API remains the source of truth. `JobStatus` is the server's `Pending`, `Assigned`, `EnRoute` and `Received`; the API sends it as a number and `apiService` converts it. `JobStatusCounts` contains the API's `pending`, `assigned`, `enRoute` and `received` nonnegative integer totals. The client rejects a payload with a missing, negative, or non-integer count as an invalid response. The other enums are not converted yet ([wire types todo](../todo/admin-dashboard-api-wire-types.md)).

## Error handling

`apiService` validates the shape of the jobs, drivers, overdue-invoices and job-status-count responses (a job with a status the server does not define fails it); a response that fails is an error. Each view shows distinct loading, error, empty and data states. The overview keeps its headline metrics, four job-status cards, and Recent Jobs list independent: a failure in one request changes that section without blocking the others. Active Jobs is a server-side count, `GET /api/job?isActive=true&pageSize=1`, separate from the first page of jobs.

On the overview, the Pending, Assigned, EnRoute and Received cards appear after
the four existing headline metrics and before Recent Jobs. The cards have their
own loading and error states, then display the last complete snapshot. A received
live snapshot replaces that cache entry atomically; the dashboard does not
refetch the endpoint for a pushed update. Query and mutation errors otherwise
surface in the feature components. Auth failures redirect through the MSAL /
protected-route wrappers.

## Testing strategy

Playwright specs under `tests/` cover auth, dashboard overview, jobs, drivers, tracking, and billing. Run `npm test` from the dashboard source root. Tests mock the API per test; live updates are tested by mocking the SignalR negotiate request and WebSocket (`tests/utils/signalr-mock.ts`), so the app runs its real client. Overview coverage exercises the initial count snapshot, reconnect refresh, pushed count snapshot, and the existing `JobStatusUpdated` invalidation of job data. Another test checks that the connection carries the token. Delivery from the server is covered by the API tests. The tracking view's `LocationUpdate` and `Notification` events do not yet match the hub ([tracking live events](../todo/tracking-live-events-contract.md)).
