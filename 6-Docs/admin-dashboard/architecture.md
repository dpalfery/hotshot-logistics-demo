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

TanStack Query caches server state. MSAL handles Azure AD sign-in. SignalR connects to the API `/realtime` hub for live updates: `useRealtimeSubscription` (`src/lib`) opens the connection while a view is mounted and registers its handlers, and the event names live in `src/services/signalr-events.ts`. The hub refuses anonymous clients, so the client sends the same token as the API calls (`accessTokenFactory`). Managers and admins receive `JobStatusUpdated` and
`JobStatusCountsUpdated` through the `admins` group. The overview invalidates its job queries on
`JobStatusUpdated`; for `JobStatusCountsUpdated`, it writes the complete summary directly into the
`['job-status-summary']` TanStack cache entry rather than requesting the counts again. Before enabling the normal
initial summary query, the overview registers its live handlers so an arriving broadcast is not missed. If the
initial connection fails, the connection-error flag enables the query without live handlers so the dashboard
remains usable. A live summary cancels an in-flight initial summary query before replacing the cache. A successful
automatic reconnect reads the summary again; reconnect reads carry read revisions, and live events advance the
live and read revisions. Together, these cancellation and revision guards prevent stale HTTP completions from
replacing a newer reconnect result or live payload. Reconnect refreshes expose `aria-busy` while work is in
progress. If the overview unmounts, reconnect work that was already running cannot write component state or the
summary cache for that subscriber; the connection's shared lifecycle is managed separately across subscribers.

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

Shared TypeScript types live in `src/types`. They mirror API DTOs; the API remains the source of truth. `JobStatus` is the server's `Pending`, `Assigned`, `EnRoute` and `Received`; the API sends it as a number and `apiService` converts it. The shared `JobStatusSummary` shape contains exactly the non-negative integer fields `pending`, `assigned`, `enRoute`, and `received`. `apiService` validates those fields for the HTTP response, and the SignalR service applies the same parser to `JobStatusCountsUpdated`. An invalid live payload is logged at that boundary and does not replace the cache; the overview status-card group enters its existing error state until a later valid live payload or successful reconnect read clears it. The other enums are not converted yet ([wire types todo](../todo/admin-dashboard-api-wire-types.md)).

## Error handling

`apiService` validates the shape of the jobs, drivers, status-summary, and overdue-invoices responses. On a jobs page, an item with an unrecognized status is omitted; if every item on a non-empty page is invalid, the page fails and enters the jobs error state. Each view shows distinct loading, error, empty and data states, and each overview statistic and the Recent Jobs list wait only for their own request (Active Jobs is a server-side count, `GET /api/job?isActive=true&pageSize=1`, separate from the first page of jobs). The status-card group has its own independent loading, error, and data state: loading and failure affect only that group, invalid `JobStatusCountsUpdated` payloads set that error state, and zero is rendered as a data value. A later valid live payload or successful reconnect read restores the data state. Each distinct initial summary-query error is logged once. Query and mutation errors surface in the feature components. Auth failures redirect through the MSAL / protected-route wrappers.

## Overview job status cards

`DashboardOverview` renders the four status cards after the headline metric row and before `RecentJobs`. The
dedicated `JobStatusCards` component reuses the headline card dimensions and visual classes, with this exact
status mapping:

| Status | Icon | Badge colour |
| --- | --- | --- |
| Pending | `Hourglass` | `#3B82F6` |
| Assigned | `ClipboardList` | `#0EA5E9` |
| EnRoute | `Truck` | `#0284C7` |
| Received | `Inbox` | `#0369A1` |

The values come from `GET /api/Job/status/summary` on initial load and from the complete
`JobStatusCountsUpdated` payload afterward. A valid live payload updates the TanStack cache immediately without a
count request and supersedes any in-flight summary read. If the initial SignalR connection fails, the overview still
enables its summary query using the connection-error flag. After reconnect the overview starts a fresh summary read;
revision guards allow overlapping reconnect reads only the latest result unless a live event supersedes them. The
status-card group exposes that refresh as `aria-busy=true` without clearing existing data and returns to
`aria-busy=false` when the latest refresh ends or a live payload supersedes it. Cancellation and revision checks
protect initial, reconnect, and live work from each other. An unmounted overview ignores a reconnect completion:
that work cannot update component state or repopulate its `['job-status-summary']` cache entry. An invalid live
payload shows the group's error state until a later valid payload or reconnect read succeeds.

## Testing strategy

Playwright specs under `tests/` cover auth, dashboard overview, jobs, drivers, tracking, and billing. Run `npm test` from the dashboard source root. Tests mock the API per test; live updates are tested by mocking the SignalR negotiate request and WebSocket (`tests/utils/signalr-mock.ts`), so the app runs its real client. Dashboard overview coverage checks card order, the exact icon and colour mapping, zero, isolated loading and error states, direct `JobStatusCountsUpdated` cache updates without a summary request, invalid-live-payload failure, stale reconnect-response protection, one summary refetch after reconnect, and job-query invalidation on `JobStatusUpdated`. Another test checks the connection carries the token. Delivery from the server is covered by the API tests. The tracking view's `LocationUpdate` and `Notification` events do not yet match the hub ([tracking live events](../todo/tracking-live-events-contract.md)).
