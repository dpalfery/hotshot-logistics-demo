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

Status: Completed
Date: 2026-11-29
Goal: Make current job status counts available to API clients and live on the dashboard overview.

## Request

- R1: Return the four existing status counts together, including zeros, without returning jobs or increasing the response size with job volume.
- R2: Derive each summary from a single consistent read of stored jobs and push updated snapshots to open dashboards.
- R3: Show the four specified status cards between headline metrics and recent jobs, with independent loading and error states and a refresh after reconnect.

## Decisions

| ID | Choice | Options and reason |
|---|---|---|
| D1 | Aggregate the Jobs table in one statement with serializable read semantics. | Separate reads can disagree; cached counters would introduce another source. |
| D2 | Use the existing authenticated admin audience and a separate summary event. | Polling or reacting with a GET on each job event would violate the push contract. |
| D3 | Reuse the overview card design and keep the summary query independent. | Sharing the jobs query would couple failure and refresh behavior to the existing overview. |

## Design harvest

| ID | Fact |
|---|---|
| H1 | `GET /api/job/status/summary` is available to admins, managers and drivers and returns `pending`, `assigned`, `enRoute` and `received` as nonnegative integers. JSON whitespace keeps the uncompressed body size fixed without altering those values. |
| H2 | `JobStatusSummaryUpdated` sends the same four fields to the existing admin group after successful status-affecting writes; the existing per-job event remains unchanged. The overview confirms membership with `JoinDashboardUpdates` before reading the HTTP snapshot. |
| H3 | The overview reads the summary on load and after reconnection, and replaces it with pushed snapshots while connected. The summary cards retain the headline styling and treat zero as data. |

## Tasks

| Task | Files | Test |
|---|---|---|
| Add the summary read and broadcast. | `JobController`, `JobRepository`, job and realtime contracts/services | SQL-backed API response and push assertions against persisted jobs. |
| Render and synchronize the grouped cards. | Dashboard overview, stat card, API and SignalR clients | Playwright loading, error, zero, push without GET, reconnect and layout checks. |

## Test plan

Run focused SQL-backed integration and Playwright cases, then the affected .NET build, formatting gates and dashboard build/lint.

## Documentation to update

- [API architecture](../../api/architecture.md): public job contract and SignalR delivery.
- [Dashboard architecture](../../admin-dashboard/architecture.md): summary cards, recovery and independent errors.
- [Component catalog](../../catalog.md): review the affected existing Api and admin-dashboard entries.

## Risks

The consistent aggregation takes shared locks during its single read. A failed live send is logged separately from the already committed write; a reconnect reads the latest stored state.

## Completion summary

The authenticated job API returns one fixed-size JSON snapshot from the Jobs table. Successful changes publish updated counts with SignalR, and the dashboard displays them in four matching cards with independent loading and error states and an HTTP refresh on reconnect.

- SQL-backed API and status broadcast integration: 7 passed. Focused repository, job service, hub, and typed SignalR tests: 32 passed.
- Dashboard overview: 35 Chromium tests passed. Final status-card tests: 9 passed across Chromium, Firefox, and WebKit.
- .NET solution and Next.js builds, .NET whitespace and style gates, and dashboard lint passed.

## Closeout mapping

| ID | Destination | Documentation impact | Impact components | Last reviewed | Status | ADR disposition |
|---|---|---|---|---|---|---|
| D1 | [API: Job status summary](../../api/architecture.md#job-status-summary) | Required — records the single consistent read and serializable SQL aggregate, with no cached counters. | Api | 2026-11-29 | archived | no ADR — ADR waiver: refines an existing SQL repository read without changing the persistence architecture. |
| D2 | [API: Job status summary updates](../../api/architecture.md#job-status-summary-updates) · [Dashboard: Overview job status cards](../../admin-dashboard/architecture.md#overview-job-status-cards) | Required — records the existing audience, separate summary event, and push without polling or a GET on each event. | Api, admin-dashboard | 2026-11-29 | archived | no ADR — ADR waiver: reuses the established authenticated SignalR audience and event pattern. |
| D3 | [Dashboard: Overview job status cards](../../admin-dashboard/architecture.md#overview-job-status-cards) | Required — records the shared card styling and summary state independent of existing overview requests. | admin-dashboard | 2026-11-29 | archived | no ADR — ADR waiver: applies the existing overview card and query patterns. |
| H1 | [API: Job status summary](../../api/architecture.md#job-status-summary) | Required — records the route, roles, four numeric fields including zeros, and fixed-size uncompressed JSON body. | Api | 2026-11-29 | archived | no ADR — ADR waiver: documents an HTTP contract implemented with the existing controller and DTO patterns. |
| H2 | [API: Job status summary updates](../../api/architecture.md#job-status-summary-updates) · [Dashboard: Overview job status cards](../../admin-dashboard/architecture.md#overview-job-status-cards) | Required — records post-commit snapshots, the unchanged per-job event, and membership acknowledgement before the HTTP read. | Api, admin-dashboard | 2026-11-29 | archived | no ADR — ADR waiver: extends the existing hub and post-save broadcast behavior. |
| H3 | [Dashboard: Overview job status cards](../../admin-dashboard/architecture.md#overview-job-status-cards) | Required — records the initial read, reconnect recovery, push replacement, card placement and styling, and zero as data. | admin-dashboard | 2026-11-29 | archived | no ADR — ADR waiver: describes behavior within the existing overview and SignalR client. |
