---
id: plans/2026-12-27-job-status-kwconductor-r23
title: Job status summary and dashboard cards
doc-type: plan
status: archived
component: Api
owner: unassigned
last-reviewed: 2026-12-27
task-file: none
documentation-impact: extends-component
impact-components: [Api, admin-dashboard]
---

# Job status summary and dashboard cards

Status: Completed
Date: 2026-12-27
Goal: Expose one authoritative job status snapshot and display it live on the dashboard overview.

## Request

- R1: Return all four counts, including zero, in one authorized request from the same stored jobs as the job list.
- R2: Push updated counts after committed job status changes, and repair missed updates on reconnect.
- R3: Place four status cards between headline metrics and recent jobs, with the requested icons and colors and independent loading and error states.

## Decisions

| ID | Decision | Options considered and rationale |
|---|---|---|
| D1 | Aggregate directly in a single serializable SQL statement. | Independent requests can disagree, and materialized counters would duplicate job data. |
| D2 | Publish a separate full summary through the existing admin SignalR group. | Client-side deltas require reliable ordered delivery and an exact baseline; changing the existing job event would couple unrelated clients. |
| D3 | Reuse the headline card component and isolate the summary under its own query key. | Duplicating the layout risks visual drift; sharing the jobs key would refetch on every status event. |

## Design harvest

| ID | Contract |
|---|---|
| H1 | `GET /api/job/status/summary` returns `pending`, `assigned`, `enRoute` and `received` as nonnegative counts with no job records. Admin, Manager and Driver roles can read it. |
| H2 | `JobStatusSummaryUpdated` sends the same four-field snapshot after create, delete or a status change. Overview applies the payload directly and rereads the summary on SignalR reconnect. |
| H3 | Each status card shares headline sizing and typography, and summary loading or failure does not gate other sections. |

## Tasks

1. Extend `JobStatusBroadcastIntegrationTests` to cover the HTTP shape and pushed counts; implement SQL, HTTP and publishing in `JobRepository`, `JobController`, `JobService` and their related contracts.
2. Extend the dashboard overview Playwright spec and SignalR mock to cover loading, errors, zero, pushes and reconnect; implement the typed API client, SignalR subscriptions and shared-card rendering.

## Test plan

Run the affected .NET integration and unit tests and the dashboard overview Chromium spec, then the configured task gates.

## Documentation to update

- API architecture: routes, authorization and the admin SignalR event.
- Admin dashboard architecture: overview data flow and reconnect behavior.
- Component catalog: describe the capability on the existing components.

## Risks

Do not allow an in-flight snapshot request to replace newer pushed data. Preserve the pre-existing job status message and the rest of the overview.

## Completion summary

- Shipped the SQL-backed four-count API and admin SignalR event, along with the grouped overview cards and reconnect recovery.
- The targeted C# gate passed all 16 tests, including the SQL-backed API and broadcast tests. An additional service and SignalR wire run passed all 12 tests. Existing NuGet advisory errors were kept visible as warnings for local verification; no dependencies or audit settings changed in the repository.
- Dashboard lint, type checking, production build and targeted Chromium gate passed. A live Chromium smoke check matched the rendered counts to the SQL-backed API and verified the four icons and colors with the live WebSocket open.
- Whitespace and style checks passed for the changed C# files.

## Closeout mapping

| ID | Destination | Documentation impact | Impact components | Last reviewed | Status | ADR disposition |
|---|---|---|---|---|---|---|
| D1 | [API job status summary](../../api/architecture.md#job-status-summary) | Records one serializable SQL aggregation as the authoritative source of the four counts. | Api | 2026-12-27 | Archived | no ADR — ADR waiver: this is a data-access implementation choice, not a durable architecture constraint with expensive reversal cost. |
| D2 | [API summary broadcasts](../../api/architecture.md#job-status-summary-broadcasts), [dashboard summary flow](../../admin-dashboard/architecture.md#dashboard-job-status-summary) | Records the separate full-snapshot admin event while preserving the existing per-job event. | Api, admin-dashboard | 2026-12-27 | Archived | no ADR — ADR waiver: this refines the established SignalR event pattern without introducing a new system boundary. |
| D3 | [Dashboard job status summary](../../admin-dashboard/architecture.md#dashboard-job-status-summary) | Records card reuse and the isolated summary query that does not refetch with job events. | admin-dashboard | 2026-12-27 | Archived | no ADR — ADR waiver: this is reversible presentation state organization, not a cross-system architectural decision. |
| H1 | [API job status summary](../../api/architecture.md#job-status-summary) | Documents the route, roles, exact fields, integer-zero behavior, and no-record result. | Api | 2026-12-27 | Archived | no ADR — ADR waiver: this is the public behavior contract for the delivered route, not a separate decision. |
| H2 | [API summary broadcasts](../../api/architecture.md#job-status-summary-broadcasts), [dashboard summary flow](../../admin-dashboard/architecture.md#dashboard-job-status-summary) | Documents persisted-change snapshots, direct payload application, and reconnect rereads. | Api, admin-dashboard | 2026-12-27 | Archived | no ADR — ADR waiver: this harvest records event behavior and does not introduce an additional architectural decision. |
| H3 | [Dashboard job status summary](../../admin-dashboard/architecture.md#dashboard-job-status-summary) | Documents shared card presentation and independent loading and error behavior. | admin-dashboard | 2026-12-27 | Archived | no ADR — ADR waiver: this is the delivered presentation contract and implementation detail rather than an ADR-worthy constraint. |
