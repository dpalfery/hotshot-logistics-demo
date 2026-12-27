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

TanStack Query caches server state. MSAL handles Azure AD sign-in. SignalR connects to the API `/realtime` hub for live updates: `useRealtimeSubscription` (`src/lib`) registers handlers before opening the connection while a view is mounted, and the event names live in `src/services/signalr-events.ts`. The hub refuses anonymous clients, so the client sends the same token as the API calls (`accessTokenFactory`). The server sends `JobStatusUpdated` to the `admins` group, which the hub adds managers and admins to when they connect; the overview refetches its job-list and active-count queries on it. The separate `JobStatusSummaryUpdated` event carries all four counts and a snapshot time, cancels any older in-flight summary request, discards older pushes, and updates the cache without another request. The overview also reconciles the summary after initial connection and re-reads it after SignalR reconnects, and says when the initial live connection cannot be opened.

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

Shared TypeScript types live in `src/types`. They mirror API DTOs; the API remains the source of truth. `JobStatus` is the server's `Pending`, `Assigned`, `EnRoute` and `Received`; the API sends it as a number and `apiService` converts it. `JobStatusSummary` is the four-field response from `GET /api/job/summary/status`. The other enums are not converted yet ([wire types todo](../todo/admin-dashboard-api-wire-types.md)).

## Error handling

`apiService` validates the shape of jobs, drivers, overdue invoices, and job status summaries (a job with a status the server does not define or a negative/non-integer summary count fails validation); a response that fails is an error. Each view shows distinct loading, error, empty and data states, and each overview statistic, the job-status group, and the Recent Jobs list wait only for their own request. Active Jobs is a server-side count, `GET /api/job?isActive=true&pageSize=1`, separate from the first page of jobs. Query and mutation errors surface in the feature components. Auth failures redirect through the MSAL / protected-route wrappers.

## Testing strategy

Playwright specs under `tests/` cover auth, dashboard overview, jobs, drivers, tracking, and billing. Run `npm test` from the dashboard source root. Tests mock the API per test; live updates are tested by mocking the SignalR negotiate request and WebSocket (`tests/utils/signalr-mock.ts`), so the app runs its real client. Dashboard tests hold the summary response to prove loading, fail it to prove the rest of the overview remains usable, and push `JobStatusSummaryUpdated` to prove the cards change without another summary request. Delivery from the server is covered by the API tests. The tracking view's `LocationUpdate` and `Notification` events do not yet match the hub ([tracking live events](../todo/tracking-live-events-contract.md)).
