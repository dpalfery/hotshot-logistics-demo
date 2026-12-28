---
id: plans/2026-12-27-job-status-kwconductor-r29
title: Job status count summary
doc-type: plan
status: archived
component: Api
owner: unassigned
last-reviewed: 2026-12-27
task-file: none
documentation-impact: extends-component
impact-components:
  - Api
  - admin-dashboard
---

# Job status count summary

Status: Completed

Date: 2026-12-27

Goal: Add one persistence-backed job status summary to the API and display its four live counts on the dashboard overview.

## Request

| ID | Requirement |
| --- | --- |
| R1 | A client can retrieve Pending, Assigned, EnRoute, and Received counts in one documented job API request. |
| R2 | One aggregate read produces a same-moment snapshot whose four counts add up to the stored job total, including zeroes. |
| R3 | The summary response contains only four fixed-size count properties and never job records. |
| R4 | Every successful count-affecting path requests a fresh snapshot for broadcast to connected dashboards; emitted payloads are applied without fetching counts again, and superseded summary requests are intentionally suppressed. |
| R5 | After a SignalR reconnect, the dashboard fetches one fresh summary and cannot apply that response over a newer live payload; reconnect work cannot write state or cache for an overview that has unmounted. |
| R6 | The dashboard shows Pending, Assigned, EnRoute, and Received cards between headline metrics and recent jobs, using the specified icons and colours. |
| R7 | Count loading and error states remain isolated from the rest of the overview, and zero is a data value. |

## Decisions

| ID | Decision | Options considered | Why |
| --- | --- | --- | --- |
| D1 | Read all four counts with one conditional-aggregate SQL statement against `Jobs`. | Four filtered count requests; load job rows and count in memory | One statement supplies one snapshot and a constant-size response without a second count source. |
| D2 | Use a shared `JobStatusSummaryDto` for HTTP and the `JobStatusCountsUpdated` realtime event. | Dashboard-specific payload; reuse job list records; separate API and realtime DTOs | One shape keeps the API and live stream aligned and explicitly limits the contract to counts. |
| D3 | Store realtime summaries directly in the dedicated TanStack Query cache entry; fetch initially after handler registration (or after the initial connection fails) and refetch on reconnect. Cancellation, revisions, and unmount guards protect initial/reconnect/live races; reconnect refresh is exposed as `aria-busy`. | Invalidate and refetch every status event; calculate counts locally from the event | Directly applying the server snapshot satisfies no-per-change-request while preserving the same aggregate source and keeping the overview usable when live setup fails. |
| D4 | Reuse the headline metric card dimensions and visual classes in a dedicated status-card component. | Extend headline `StatCard` to own both icon variants; introduce different sizing | A dedicated component preserves the established surface exactly while supporting Lucide status icons and exact colours. |

## Design harvest

| ID | Design fact |
| --- | --- |
| H1 | `GET /api/Job/status/summary`, with two literal route segments, returns `{ pending, assigned, enRoute, received }` under the existing ManagerOrAdmin authorization policy without colliding with arbitrary-string job IDs. |
| H2 | `IJobRepository.GetJobStatusSummaryAsync` uses a single aggregate query and maps the four named columns into the shared DTO. It fails closed when any stored `Jobs` row has `NULL` or a status outside the four enum values, so an incomplete four-count snapshot is never returned. |
| H3 | Every successful job lifecycle path that can change counts requests a post-save summary; a full-job update does so even when its observed old/new statuses match, so a concurrent stale write cannot silently skip the count event. A path that sends `JobStatusUpdated` awaits that event before requesting the summary. The coordinator comment states that it reads a current summary and coordinates its broadcast; reads can run concurrently, broadcasts are serialized, and superseded snapshots are intentionally dropped, so not every successful path necessarily emits a summary. Successful deletion requests no `JobStatusUpdated` event. |
| H4 | The dashboard validates the summary at the API boundary and represents it with independent loading, error, and data states. It registers live handlers before the normal initial query; if initial connection fails, the error flag enables the query so the dashboard remains usable. Cancellation and live/read revisions protect initial, reconnect, and live races. A reconnect refresh is exposed as `aria-busy`; completion after overview unmount cannot write that subscriber's state or cache. An invalid live payload is logged and sets the group's error state; a valid payload or reconnect read recovers it, and distinct initial-query errors are logged once. |
| H5 | The overview uses `Hourglass`, `ClipboardList`, `Truck`, and `Inbox` badges in `#3B82F6`, `#0EA5E9`, `#0284C7`, and `#0369A1`, respectively. |

## Tasks

| ID | Files | Test |
| --- | --- | --- |
| T1 | Shared DTO, `IJobRepository`, `JobRepository`, and repository tests | Database test proves all four values, an explicit zero, and equality to the owned-job total. |
| T2 | `JobController`, controller tests, and HTTP integration tests | Tests resolve the literal summary route, validate the response contains counts only, and return the repository snapshot. |
| T3 | `IRealtimeHubClient`, `IRealtimeService`, `RealtimeService`, `JobService`, and realtime tests | Tests prove count-affecting paths request the correct snapshot for the admin group, `JobStatusUpdated` precedes the summary when both apply, and broadcast failures do not fail the saved operation. |
| T4 | Dashboard types, API parser, SignalR service/events, reconnect hook, and overview realtime tests | Tests prove invalid payloads fail, count events update the cards without another summary request, and reconnect refetches once. |
| T5 | Status card group and dashboard overview Playwright coverage | Tests prove order, icons, exact colours, zero, loading/error isolation, and stored API values. |

## Test plan

1. Add failing backend unit/integration tests for the aggregate repository response, controller route, and realtime summary broadcast.
2. Add failing Playwright cases for status cards, isolated loading/error states, direct realtime updates, and reconnect refresh.
3. Run the mapped task backend tests and the dashboard overview Playwright project while iterating.
4. Run the declared review gates for every changed path before committing and run the dashboard build.

## Documentation to update

- `6-Docs/api/architecture.md` — Job summary HTTP contract and realtime payload.
- `6-Docs/admin-dashboard/architecture.md` — Overview status-card placement and reconnect/cache behaviour.
- `6-Docs/catalog.md` — Review the Api and admin-dashboard component rows after the feature harvest.

## Risks

| Risk | Mitigation |
| --- | --- |
| A summary endpoint can be shadowed by `api/Job/{id}` routing. | Use the two-literal-segment `/status/summary` route and assert route resolution in HTTP integration coverage. |
| The realtime snapshot and database transition can be observed out of order under rapid concurrent changes. | Every successful count-affecting save requests one aggregate snapshot; broadcasts are serialized, and superseded snapshot requests are intentionally not broadcast. |
| Dashboard event delivery could be lost while disconnected. | Refetch the summary on successful automatic reconnect. |
| A local invalid summary could silently become zeroes. | Validate all four non-negative integer fields at the service boundary and render an error on failure. |

## Completion summary

The implemented API, repository, realtime, and dashboard contracts were verified from the branch source. The
aggregate repository and `GET /api/Job/status/summary` controller path return exactly the four stored counts without
colliding with arbitrary-string job IDs. Every successful count-affecting path requests a shared summary for the
admin group; superseded requests can be intentionally suppressed. The
aggregate query fails closed when a stored row has `NULL` or an unsupported status. Every successful count-affecting
path requests a fresh snapshot; the singleton coordinator's comment states that it reads a current summary and
coordinates its broadcast. Reads run concurrently, broadcasts are serialized, and superseded snapshots are dropped,
so a successful request can intentionally be suppressed rather than broadcast. Any successful full-job update
requests a summary even when its observed old/new statuses match. Creation and status-changing paths emit
`JobStatusUpdated` first, then request the potentially slower summary read and broadcast; successful deletion
requests only the summary path and sends no `JobStatusUpdated`. The overview renders and updates the four cards
without a per-event count request, registers
its handlers before the normal initial summary load, and falls back to the connection-error flag to run the query if
initial live setup fails. Cancellation and live/read revisions protect initial, reconnect, and live races. Reconnect
refresh is exposed as `aria-busy`, and work completing after overview unmount cannot write state or cache for that
subscriber. Malformed live payloads are logged and set the status-card error state; valid payloads or reconnect reads
recover it, and distinct initial-query errors are logged once. The jobs client omits unrecognized items and fails a
page only when every item on a non-empty page is invalid.

Verification evidence:

- 64 focused tests passed.
- The full 97-test Chromium Playwright suite passed.
- The Release build succeeded with `-p:NuGetAudit=false`; the default audit-enabled build is not claimed to pass
  because pre-existing `NU1903` advisories are reported as errors.

The documentation-impact list was fully reviewed. `6-Docs/api/architecture.md`,
`6-Docs/admin-dashboard/architecture.md`, and `6-Docs/catalog.md` were updated; no other listed document required
content.

## Closeout mapping

| ID | Destination | Documentation impact | Impact components | Last reviewed | Status | ADR disposition |
| --- | --- | --- | --- | --- | --- | --- |
| D1 | [API job status summary](../../api/architecture.md#job-status-summary) | Adds the one-aggregate-read persistence contract, fixed four-count response, and fail-closed handling for null or unsupported stored statuses. | Api | 2026-12-27 | Archived | no ADR — ADR waiver: the choice is a repository query-shape optimization within the established ADO.NET data-access pattern, not a durable architectural boundary. |
| D2 | [API job status summary](../../api/architecture.md#job-status-summary) · [realtime hub](../../api/architecture.md#realtime-hub) | Records one shared DTO for the HTTP and realtime summary payloads. | Api | 2026-12-27 | Archived | no ADR — ADR waiver: sharing a contract DTO is an implementation detail that does not constrain future architecture. |
| D3 | [Admin dashboard realtime architecture](../../admin-dashboard/architecture.md#architecture) · [overview job status cards](../../admin-dashboard/architecture.md#overview-job-status-cards) | Records direct TanStack cache updates, handler-before-query ordering with the connection-failure fallback, cancellation and revision protection, reconnect `aria-busy`, the reconnect refetch, and unmount isolation. | admin-dashboard | 2026-12-27 | Archived | no ADR — ADR waiver: the cache strategy refines the existing TanStack/SignalR presentation pattern and is cheaply reversible. |
| D4 | [Overview job status cards](../../admin-dashboard/architecture.md#overview-job-status-cards) | Records the dedicated status-card component and reuse of the established card surface. | admin-dashboard | 2026-12-27 | Archived | no ADR — ADR waiver: component presentation is an implementation choice with no lasting architectural constraint. |
| H1 | [API job status summary](../../api/architecture.md#job-status-summary) | Records the two-literal-segment route, ManagerOrAdmin policy, arbitrary-string ID routing protection, and exact response fields. | Api | 2026-12-27 | Archived | no ADR — ADR waiver: this is a delivered HTTP behavior contract, not an architectural decision. |
| H2 | [API job status summary](../../api/architecture.md#job-status-summary) | Records the single aggregate query, mapping of the four named counts, and fail-closed null/unsupported-status behavior. | Api | 2026-12-27 | Archived | no ADR — ADR waiver: this is a persistence implementation fact supporting the documented contract. |
| H3 | [Realtime hub](../../api/architecture.md#realtime-hub) | Records count-affecting snapshot requests, full-job-update behavior, event ordering, and concurrent reads with serialized broadcasts and superseded-request dropping. | Api | 2026-12-27 | Archived | no ADR — ADR waiver: the event behavior is a public contract refinement, not an expensive architectural choice. |
| H4 | [Admin dashboard data models](../../admin-dashboard/architecture.md#data-models) · [error handling](../../admin-dashboard/architecture.md#error-handling) | Records payload validation, connection-failure fallback, invalid-live error presentation and recovery, independent states, one-time initial-query logging, cancellation/revision protection, reconnect `aria-busy`, and unmount isolation. | admin-dashboard | 2026-12-27 | Archived | no ADR — ADR waiver: validation and view-state handling are implementation-level client behavior. |
| H5 | [Overview job status cards](../../admin-dashboard/architecture.md#overview-job-status-cards) | Records the exact status, Lucide icon, and badge-colour mapping. | admin-dashboard | 2026-12-27 | Archived | no ADR — ADR waiver: the visual mapping is presentation detail with no durable architecture constraint. |
