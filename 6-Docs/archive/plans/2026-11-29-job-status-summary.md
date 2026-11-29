---
id: plans/2026-11-29-job-status-summary
title: Job status summary
doc-type: plan
status: archived
component: Api
owner: unassigned
last-reviewed: 2026-11-29
documentation-impact: extends-component
impact-components: [Api, admin-dashboard]
---

# Job status summary

Status: Archived

Date: 2026-11-29

Goal: Show the same live job status counts to API clients and the dashboard.

## Request

- R1: Return all four status counts, including zeros, in one documented API response without job records.
- R2: Derive the counts from a consistent view of the existing jobs table and push updates after job changes.
- R3: Show a matching group of four status cards between the headline metrics and recent jobs, with independent loading and error states.
- R4: Update the cards from the push payload and resynchronize by HTTP after reconnection.

## Decisions

| ID | Choice | Alternatives and rationale |
|---|---|---|
| D1 | Aggregate directly in the jobs repository. | Separate list calls can disagree and would transfer job data; a separate counter store duplicates state. |
| D2 | Publish a separate summary event over the existing admin group. | A dedicated event keeps existing per-job consumers compatible and avoids client-side deltas or fetches for every change. |
| D3 | Reuse the overview's `StatCard` layout. | Separate markup would make visual consistency harder to maintain. |

## Design harvest

| ID | Contract |
|---|---|
| H1 | An authenticated job summary endpoint returns only the four named counts. |
| H2 | `JobStatusSummaryUpdated` sends the same count shape to the `admins` group after persisted changes; the overview recovers missed changes after reconnecting. |
| H3 | The status group has its own request state and treats zero as a valid count. |

## Tasks

1. Add HTTP and SQL Server coverage, then implement the DTO, repository aggregate, API route, and post-write SignalR broadcast. Verify the four-field response, zero, existing route behavior, and post-write event.
2. Add Playwright coverage, then wire the API service, SignalR subscription, and status cards. Verify placement, style, loading, failure isolation, and push/reconnect behavior.
3. Update canonical docs and the catalog; validate and archive this plan.

## Test plan

Run focused SQL Server integration, SignalR, and dashboard overview tests, followed by build, formatting, and lint checks.

## Documentation to update

- [API architecture](../../api/architecture.md): job summary HTTP and SignalR contracts.
- [Dashboard architecture](../../admin-dashboard/architecture.md): overview placement and data flow.
- [Catalog](../../catalog.md): review dates for the affected runnables.

## Risks

- A job update during an in-flight HTTP load must not overwrite a newer pushed snapshot.
- The database read must not aggregate a mix of states from concurrent writes.

## Completion summary

- Added the OpenAPI-documented `GET /api/Job/stats/by-status` contract, a consistent SQL Server aggregate, and the post-write `JobStatusSummaryUpdated` broadcast.
- Added four dashboard cards that share the headline card layout, render zero and independent loading/error states, and use pushed snapshots until a reconnect requires an HTTP refresh.
- Passed 13 focused API integration tests and 24 job repository, service, and SignalR tests. Passed all 35 Chromium overview tests and the nine targeted status-card tests across Chromium, Firefox, and WebKit. Solution and dashboard builds, C# formatting, dashboard lint, and TypeScript checks passed.

## Closeout mapping

| ID | Destination | Documentation impact | Impact components | Last reviewed | Status | ADR disposition |
|---|---|---|---|---|---|---|
| D1 | [API: Job status summary](../../api/architecture.md#job-status-summary) | Consistent counts from one aggregate over `Jobs` | Api | 2026-11-29 | Archived | no ADR — ADR waiver: a query in the existing repository does not change the persistence boundary. |
| D2 | [API: Realtime hub](../../api/architecture.md#realtime-hub) | Separate summary event preserves the per-job event and reuses the existing admin group | Api, admin-dashboard | 2026-11-29 | Archived | no ADR — ADR waiver: the new event extends the established hub and authorization pattern. |
| D3 | [Dashboard: Jobs by status](../../admin-dashboard/architecture.md#jobs-by-status) | Status cards reuse the headline `StatCard` layout | admin-dashboard | 2026-11-29 | Archived | no ADR — ADR waiver: reusing the existing card is a local UI implementation choice. |
| H1 | [API: Job status summary](../../api/architecture.md#job-status-summary) | Authorized OpenAPI route and four-count response contract | Api | 2026-11-29 | Archived | no ADR — ADR waiver: the endpoint extends existing API conventions. |
| H2 | [API: Realtime hub](../../api/architecture.md#realtime-hub); [Dashboard: Jobs by status](../../admin-dashboard/architecture.md#jobs-by-status) | Post-commit snapshot push, direct cache replacement, and HTTP reconnect recovery | Api, admin-dashboard | 2026-11-29 | Archived | no ADR — ADR waiver: the snapshot and recovery contract uses the existing hub and HTTP client. |
| H3 | [Dashboard: Jobs by status](../../admin-dashboard/architecture.md#jobs-by-status) | Independent loading and error states; zero displayed as data | admin-dashboard | 2026-11-29 | Archived | no ADR — ADR waiver: these are view-level behaviors within the existing overview. |
