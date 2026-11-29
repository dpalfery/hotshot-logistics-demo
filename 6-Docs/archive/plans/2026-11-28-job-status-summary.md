---
id: plans/2026-11-28-job-status-summary
title: Job status summary and overview cards
doc-type: plan
status: archived
component: Api
owner: unassigned
last-reviewed: 2026-11-28
documentation-impact: extends-component
impact-components:
  - Api
  - admin-dashboard
---

# Job status summary and overview cards

Status: Completed
Date: 2026-11-28
Goal: Make current job status counts available to API clients and visible live on the dashboard.

## Request

- R1: Return all four status counts, including zeros, in one documented API response from the jobs store.
- R2: Push the updated counts to dashboards after writes and resync on reconnect.
- R3: Show a matching group of status cards between headline metrics and recent jobs without coupling their data states.

## Decisions

| ID | Choice | Alternatives and rationale |
|---|---|---|
| D1 | Read all buckets in one serializable SQL aggregate. | Per-status queries can mix snapshots; a materialized counter duplicates the source. |
| D2 | Extend the existing admin SignalR channel with a counts-only event. | Invalidating the summary on every job event would make every dashboard request it again. |

## Design harvest

| ID | Contract |
|---|---|
| H1 | `GET /api/Job/status/summary` returns only `pending`, `assigned`, `enRoute`, and `received` counts to existing admin, manager and driver roles. It does not change access to job records. |
| H2 | `JobStatusSummaryUpdated` sends the same snapshot shape to the admins group after committed job writes. The overview confirms membership with `SubscribeToJobStatusSummary` before refreshing counts, but starts its initial HTTP read if the hub is unavailable or slow. Pushes update the cards directly. |
| H3 | The status group shares the headline card layout and has independent loading and failure states. |

## Tasks

- Add the route, count DTO, repository aggregate, and realtime publication; verify using the job API and SignalR integration tests.
- Add the client summary contract and reconnect handling, and render shared cards in the overview; verify with Playwright.

## Test plan

Exercise the HTTP response and real SQL counts, the outgoing SignalR payload, and dashboard zero/loading/error states, push and reconnect.

## Documentation to update

- [API architecture](../../api/architecture.md) (`JobController` and realtime contract).
- [Dashboard architecture](../../admin-dashboard/architecture.md) (overview and reconnection behavior).
- [Component catalog](../../catalog.md).

## Risks

Concurrent writes can reorder unsynchronized broadcasts. A push can also race an HTTP response; the overview must not overwrite pushed data with an older response.

## Completion summary

- Added the OpenAPI-discoverable summary and the shared SQL aggregate without changing job records or statuses.
- Added snapshot broadcasts and the overview status group, with push updates and reconnect recovery.
- Passed 11 SQL-backed job status integration tests, 42 realtime and job service tests, and 51 Chromium overview and tracking tests. Dashboard lint and production build and .NET solution build and format checks passed.
- Verified the four values rendered by Chromium against the real SQL-backed API both with a live SignalR connection and while the local handshake stalled. The local cross-origin dev CSP blocks WebSockets; the live transport smoke check used a test-only browser CSP override.

## Closeout mapping

| ID | Destination | Documentation impact | Impact components | Last reviewed | Status | ADR disposition |
|---|---|---|---|---|---|---|
| D1 | [API: Job status summary](../../api/architecture.md#job-status-summary) | required | Api | 2026-11-29 | completed | no ADR — ADR waiver: refines the existing SQL repository read contract without adding a store. |
| D2 | [API: Job status summary updates](../../api/architecture.md#job-status-summary-updates); [Dashboard: Overview job status cards](../../admin-dashboard/architecture.md#overview-job-status-cards) | required | Api, admin-dashboard | 2026-11-29 | completed | no ADR — ADR waiver: extends the existing admin SignalR channel without changing its authorization boundary. |
| H1 | [API: Job status summary](../../api/architecture.md#job-status-summary) | required | Api | 2026-11-29 | completed | no ADR — ADR waiver: adds a counts-only route under the existing jobs controller and authorization model. |
| H2 | [API: Job status summary updates](../../api/architecture.md#job-status-summary-updates); [Dashboard: Overview job status cards](../../admin-dashboard/architecture.md#overview-job-status-cards) | required | Api, admin-dashboard | 2026-11-29 | completed | no ADR — ADR waiver: applies the existing hub and HTTP snapshot paths to overview synchronization. |
| H3 | [Dashboard: Overview job status cards](../../admin-dashboard/architecture.md#overview-job-status-cards) | required | admin-dashboard | 2026-11-29 | completed | no ADR — ADR waiver: reuses existing overview layout and card state patterns. |
