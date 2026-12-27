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
  - DashboardOverview
  - JobStatusSummaryCards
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
live updates: `useRealtimeSubscription` (`src/lib`) opens the connection while a view is mounted and registers its
handlers, and the event names live in `src/services/signalr-events.ts`. The hub refuses anonymous clients, so the
client sends the same token as the API calls (`accessTokenFactory`). Managers and admins join the `admins` group;
the overview receives both `JobStatusUpdated` and `JobStatusSummaryUpdated` and says when live updates could not
be connected. The hook reports when the handlers are registered; the overview waits for that readiness, or for a
known initial connection failure, before starting its summary HTTP query.

## Components and interfaces

| Area | Path |
| --- | --- |
| Shell | `src/app/layout.tsx` |
| Jobs | `src/app/jobs/page.tsx`, `JobsManagement` |
| Drivers | `src/app/drivers/page.tsx` |
| Overview | `src/components/dashboard/` (`DashboardOverview`, `StatCard`, `JobStatusSummaryCards`, `RecentJobs`) |
| Tracking | `src/app/tracking/page.tsx`, `TrackingDashboard` |
| Billing | `src/app/billing/page.tsx` |
| Login | `src/app/(auth)/login/page.tsx` |
| Auth | `src/components/auth/` |
| HTTP | `src/services/api.ts` |
| Live updates | `src/services/signalr.ts`, `src/services/signalr-events.ts`, `src/lib/useRealtimeSubscription.ts` |
| Request interception | `proxy.ts` (dashboard root) — production HTTPS redirect and security headers |

## Data models

Shared TypeScript types live in `src/types`. They mirror API DTOs; the API remains the source of truth. `JobStatus`
is the server's `Pending`, `Assigned`, `EnRoute` and `Received`; the API sends it as a number and `apiService`
converts it. The other enums are not converted yet ([wire types todo](../todo/admin-dashboard-api-wire-types.md)).

The job status summary is the fixed camel-case object
`{ pending, assigned, enRoute, received }`. `apiService.getJobStatusSummary` reads
`GET /api/Job/summary/status-counts`, and the parser rejects responses that do not match this shape or contain
invalid counts.

## Dashboard overview status summary

`DashboardOverview` presents `JobStatusSummaryCards` as one group between the headline metric cards and `RecentJobs`.
The four cards appear in this order: Pending, Assigned, EnRoute, and Received. Their rounded icon squares use
`#3B82F6`, `#0EA5E9`, `#0284C7`, and `#0369A1`, respectively, with Hourglass, ClipboardList, Truck, and Inbox
icons. The group has independent loading and error states, so a failed or delayed summary request does not block the
rest of the overview.

TanStack Query stores the summary in the dedicated `['job-status-summary']` cache entry. On a valid
`JobStatusSummaryUpdated` event, the dashboard first cancels an in-flight summary read, then replaces that cache
entry with the event's authoritative snapshot and invalidates `['jobs']`; it does not re-request the summary
endpoint. This invalidation keeps headline job totals and recent jobs synchronized after deletes or status changes
that accompany a summary broadcast. A malformed event invalidates the summary entry so the server response can
recover it. The existing `JobStatusUpdated` event independently invalidates the `['jobs']` queries used for totals
and recent jobs.

The summary HTTP query is disabled until `useRealtimeSubscription` reports that the event handlers are registered.
If the initial SignalR connection fails, the query is enabled as an explicit HTTP fallback. This ordering closes the
initial subscription gap without allowing the summary event to trigger an extra summary request.

When SignalR reconnects, the overview invalidates the summary and job queries. This refetches only the server state
that may have become stale while the connection was unavailable; the dedicated summary entry remains the one source
for the four cards.

## Error handling

`apiService` validates the shape of the jobs, drivers, overdue-invoices and job-status-summary responses (a job with
a status the server does not define fails it); a response that fails is an error. Each view shows distinct loading,
error, empty and data states, and each overview statistic, the status-summary group and the Recent Jobs list wait
only for their own request (Active Jobs is a server-side count, `GET /api/job?isActive=true&pageSize=1`, separate
from the first page of jobs). Query and mutation errors surface in the feature components. Auth failures redirect
through the MSAL / protected-route wrappers.

## Testing strategy

Playwright specs under `tests/` cover auth, dashboard overview, jobs, drivers, tracking, and billing. Run `npm test`
from the dashboard source root. Tests mock the API per test; live updates are tested by mocking the SignalR negotiate
request and WebSocket (`tests/utils/signalr-mock.ts`), so the app runs its real client. They verify the four-card
values, order, icons and colors; summary-local loading and error states; cache replacement without another summary
request; job-query invalidation from both summary and job events; delayed summary loading until subscription readiness
or a known connection failure; and one summary refetch after reconnect. A test pushes `JobStatusUpdated` and checks
the overview refetches its job queries, and another checks the connection carries the token. Delivery from the server
is covered by the API tests. The tracking view's `LocationUpdate` and `Notification` events do not yet match the hub
([tracking live events](../todo/tracking-live-events-contract.md)).
