---
id: plans/2026-12-27-job-status-kwconductor-r24
title: Job status summary capability and dashboard cards
doc-type: plan
status: archived
component: Api
owner: 'unassigned'
last-reviewed: 2026-12-27
task-file: none
documentation-impact: extends-component
impact-components:
  - Api
  - admin-dashboard
---

# Job status summary capability and dashboard cards

Status: Completed
Date: 2026-12-27
Goal: Deliver one atomic job-status summary from storage through the API and SignalR into a four-card dashboard group.

## Request

- **R1.** Expose all four job-status counts to any authorized API client in one request without returning jobs.
- **R2.** Calculate all counts in one database query against the same `Jobs` data as the list endpoint, filling absent statuses with zero.
- **R3.** Publish the refreshed fixed-size summary to every admin dashboard after a stored job status or job count changes.
- **R4.** Update connected dashboards from the published summary without refetching it; refetch after reconnect.
- **R5.** Render Pending, Assigned, EnRoute, and Received cards between headline metrics and recent jobs.
- **R6.** Use the existing metric-card dimensions and the specified icon and color for each status.
- **R7.** Keep loading and error behavior local to the summary group so the rest of the overview remains usable.
- **R8.** Document the API response and live event contracts, and cover storage, transport, realtime, and rendering with focused tests.

## Decisions

| ID | Decision | Options considered | Why |
|---|---|---|---|
| D1 | Use `JobStatusSummaryDto` with four nonnegative integer properties and no records or total property. | Dictionary; one count per request; fixed DTO | A fixed DTO has constant wire size, preserves the closed status vocabulary, and zero-fills naturally. |
| D2 | Read the summary with one `GROUP BY Status` SQL query over `Jobs`. | Four `COUNT` queries; cached counters; list-derived counts | One statement supplies a single database snapshot with no duplicated source or page-dependent result. |
| D3 | Add `GET /api/Job/summary/status-counts` for manager/admin clients. | Dashboard-only endpoint; query parameter on the jobs list | A documented two-segment route is reusable, returns no job records, and cannot shadow the existing job-id route. |
| D4 | Add `JobStatusSummaryUpdated` carrying the DTO, while retaining `JobStatusUpdated` for job-tracking consumers and recent-job refreshes. | Replace the existing event; require a refetch | This avoids breaking existing clients and carries the new snapshot directly. |
| D5 | Store the summary in a dedicated TanStack Query cache entry; realtime events cancel an in-flight summary read and replace the cache, while reconnect invalidates only the stale summaries needed from the server. | Reuse the jobs query; optimistic status arithmetic | Server snapshots remain authoritative, and the dashboard never derives counts from page data. |

## Design harvest

| ID | Design fact |
|---|---|
| H1 | The JSON summary contract is the fixed camel-case shape `{ pending, assigned, enRoute, received }`; absent statuses are numeric `0`. |
| H2 | Storage returns one summary from the `Jobs` table for a single query snapshot; clients compare its sum with the unfiltered jobs total. |
| H3 | The admins SignalR group receives `JobStatusSummaryUpdated` with one summary argument after successful create, delete, or status-changing update. Save success is not failed by a broadcast or summary-read error. |
| H4 | `DashboardOverview` presents the four cards as one independent group in the order Pending, Assigned, EnRoute, Received. |
| H5 | The status badge uses Heroicons-style status icons in rounded squares and the exact `#3B82F6`, `#0EA5E9`, `#0284C7`, and `#0369A1` colors. |

## Tasks

1. Add failing repository, controller, and HTTP integration tests for fixed-shape snapshots, zero counts, and exact totals across status changes.
   Files: `JobRepositoryTests.cs`, `JobControllerTests.cs`, `JobControllerIntegrationTests.cs`.
   Proof: focused xUnit tests fail because the summary contract and endpoint do not exist.
2. Add failing service and dashboard realtime tests for summary broadcasts and cache updates without summary refetches.
   Files: `JobServiceStatusBroadcastTests.cs`, `RealtimeServiceTests.cs`, `dashboard-overview.spec.ts`.
   Proof: focused backend and Playwright tests fail on the missing event behavior and cards.
3. Implement the shared summary DTO, grouped repository query, API endpoint, service broadcast, and reconnect hook.
   Files: Domain DTOs, contracts, repository, controller, application services, hub contract, SignalR dashboard services.
   Proof: backend focused tests pass.
4. Add the summary API parser and four status cards with independent loading and error states between metrics and recent jobs.
   Files: dashboard types, API service, dashboard components, overview.
   Proof: Playwright verifies values, zero, colors/icons/order, states, live update, and reconnect.
5. Run changed-file gates and review the acceptance criteria against command output and rendered response/UI evidence.
   Proof: frontend gates and focused compiled tests pass; the existing backend `NU1903` gate blocker is recorded in the PR notes.

## Test plan

- Create uniquely identified jobs spanning multiple statuses, query the repository summary, and verify exact counts, one zero, and a sum equal to an unfiltered total for that isolated set.
- Use the HTTP API to read the four counts in one response, assert fixed payload shape, then change a test job and verify the new counts.
- Verify each successful status/count mutation produces the existing job event plus the summary event, and failed broadcasts do not undo stored changes.
- Hold the dashboard summary request to assert its loading state; fail it to assert the local error state while headline metrics and recent jobs remain visible.
- Publish a mocked SignalR summary update and assert all four cards change without another summary request; simulate reconnect and assert exactly one summary refetch.

## Documentation to update

- `6-Docs/api/architecture.md` for `JobController`, grouped storage summary, API route, response shape, and realtime event.
- `6-Docs/admin-dashboard/architecture.md` for `DashboardOverview`, status group placement, cache behavior, and reconnect behavior.
- `6-Docs/catalog.md` if either component's reviewed ownership/impact description changes.

## Risks

- Concurrent updates may make old and new broadcasts arrive in either order; the server must publish a fresh database snapshot after each successful save, and clients treat each payload as authoritative.
- A summary endpoint beneath the parameterized job route needs an explicit routing test to prove literal-route resolution.
- Reconnect testing must model the actual SignalR client's automatic reconnect, not a React-only timer or mock callback.
- SQL Server availability can block database-backed tests; use the repository's idempotent environment script rather than bypassing the real engine.

## Completion summary

The endpoint, grouped repository query, realtime summary event, dedicated dashboard cache, reconnect refresh, and
four-card overview group are implemented. A valid summary event cancels an in-flight summary read, replaces the
cache without re-requesting the summary endpoint, and invalidates the `['jobs']` queries so headline totals and
recent jobs refresh after deletes and status changes. The compiled backend focused run passed 62 unit/repository
tests and the compiled API run passed 15 HTTP/SignalR integration tests. TypeScript and Playwright passed 52
overview/tracking tests, including loading, error, zero, icons/colors, live cache replacement, and automatic reconnect.
Frontend changed-file gates passed lint, typecheck, production build, and E2E. The solution built with zero
warnings/errors when the pre-existing NuGet audit was suppressed. The declared backend task gate remains blocked by
`NU1903` advisories for existing Microsoft package versions; dependency updates are outside this story and will be
noted in the pull request. Canonical API and dashboard architecture documentation carries every durable decision and
design fact.

## Closeout mapping

| ID | Destination | Documentation impact | Impact components | Last reviewed | Status | ADR disposition |
|---|---|---|---|---|---|---|
| D1 | [API job status summary](../../api/architecture.md#job-status-summary) | Fixed `JobStatusSummaryDto` response and closed four-property contract | Api | 2026-12-27 | Migrated | no ADR — ADR waiver: fixed DTO is an implementation-level contract detail |
| D2 | [API job status summary](../../api/architecture.md#job-status-summary) | One `GROUP BY Status` query over `Jobs`, with a single database snapshot | Api | 2026-12-27 | Migrated | no ADR — ADR waiver: this refines the existing ADO.NET data-access pattern |
| D3 | [API job status summary](../../api/architecture.md#job-status-summary) | Manager/admin `GET /api/Job/summary/status-counts` contract and no job-record payload | Api | 2026-12-27 | Migrated | no ADR — ADR waiver: endpoint addition refines the existing API surface |
| D4 | [API realtime hub](../../api/architecture.md#realtime-hub) | Additive `JobStatusSummaryUpdated` admin event while preserving `JobStatusUpdated` | Api | 2026-12-27 | Migrated | no ADR — ADR waiver: compatible event evolution uses the established hub and group model |
| D5 | [Dashboard overview status summary](../../admin-dashboard/architecture.md#dashboard-overview-status-summary) | Dedicated cache; event replacement without summary refetch, job invalidation, readiness-gated initial query, and reconnect invalidation | admin-dashboard | 2026-12-27 | Migrated | no ADR — ADR waiver: client cache behavior is reversible presentation architecture |
| H1 | [API job status summary](../../api/architecture.md#job-status-summary) | Exact camel-case JSON shape and numeric zero fill for absent statuses | Api | 2026-12-27 | Migrated | no ADR — ADR waiver: details D1's wire representation |
| H2 | [API job status summary](../../api/architecture.md#job-status-summary) | `Jobs` single-query snapshot and comparison with the unfiltered jobs total | Api | 2026-12-27 | Migrated | no ADR — ADR waiver: observable consequence of D2 |
| H3 | [API realtime hub](../../api/architecture.md#realtime-hub) | Admin-group summary broadcast after successful count/status mutations without failing saves | Api | 2026-12-27 | Migrated | no ADR — ADR waiver: delivery behavior follows the existing best-effort realtime pattern |
| H4 | [Dashboard overview status summary](../../admin-dashboard/architecture.md#dashboard-overview-status-summary) | Independent four-card group in status order between headline metrics and recent jobs | admin-dashboard | 2026-12-27 | Migrated | no ADR — ADR waiver: presentation placement and grouping |
| H5 | [Dashboard overview status summary](../../admin-dashboard/architecture.md#dashboard-overview-status-summary) | Hourglass, ClipboardList, Truck, and Inbox icon squares with the exact blue color sequence | admin-dashboard | 2026-12-27 | Migrated | no ADR — ADR waiver: visual implementation detail |
