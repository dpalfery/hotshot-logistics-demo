---
id: plans/2026-11-28-job-status-summary
title: Live job status summary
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

# Live job status summary

Status: Completed

Date: 2026-11-28

Goal: Expose one consistent count per existing job status to API clients and show live counts on the dashboard.

## Request

- R1: Return the four counts, including zeros, in one documented API response from the jobs data.
- R2: Push the new snapshot after a job changes status; reread on reconnect rather than on every change.
- R3: Between the metrics and Recent Jobs, show four matching cards with their assigned icons and colors and independent loading and error states.

## Decisions

| ID | Choice | Alternatives and rationale |
|---|---|---|
| D1 | Aggregate the existing Jobs table in one statement with consistent locking. | Separate requests or client-side counting cannot guarantee one snapshot; a counter store duplicates state. |
| D2 | Publish a complete snapshot through the existing authenticated SignalR dashboard group. | Sending only a status change would require refetching or keeping counts from deltas. |
| D3 | Reuse the headline card component and isolate summary state from the other queries. | A separate design would duplicate layout and risk blocking unrelated sections. |

## Design harvest

| ID | Contract |
|---|---|
| H1 | `GET /api/job/status-summary` returns only `pending`, `assigned`, `enRoute`, and `received` counts. |
| H2 | `JobStatusSummaryUpdated` sends the post-write snapshot, including on job creation and deletion; existing job events keep their contracts. |
| H3 | The overview reads once on load and again after reconnect, renders a genuine zero, and leaves headline metrics and recent jobs available if the summary fails. |

## Tasks

| Task | Files | Verification |
|---|---|---|
| T1 | Job repository, domain DTO, service and controller | SQL-backed HTTP counts, zeros, and post-mutation snapshot. |
| T2 | Job service and realtime contract/service | Verify the snapshot payload and admin group delivery. |
| T3 | Dashboard overview, shared card, API and SignalR clients | Playwright checks card placement, icons/colors, zero, loading, failure, push and reconnect. |

## Test plan

Use the isolated SQL integration fixture, realtime wire tests, and dashboard browser tests. Run solution build and formatting and dashboard build and lint.

## Documentation to update

- [API architecture](../../api/architecture.md): HTTP and SignalR contracts.
- [Dashboard architecture](../../admin-dashboard/architecture.md): card states and realtime updates.
- [Catalog](../../catalog.md): review existing Api and admin-dashboard entries.

## Risks

Consistent reads can briefly block job writes; keep the query to one aggregation. Ensure an in-flight HTTP response cannot overwrite a newer push.

## Completion summary

The API and realtime payload use the same consistent database aggregate. The overview renders the
four counts in matching cards and replaces them from SignalR pushes, with a fresh read on reconnect.

- SQL-backed HTTP and broadcast integration tests: 8 passed against a disposable database.
- Local API smoke test: Driver access, anonymous rejection, expected counts including zeros, and an empty table.
- Job controller, service, and realtime contract tests: 35 passed.
- Dashboard Chromium overview tests: 34 passed, using mocked HTTP and SignalR transport.
- Solution build, C# whitespace and style checks, dashboard lint, and dashboard production build passed.

## Closeout mapping

| ID | Destination | Documentation impact | Impact components | Last reviewed | Status | ADR disposition |
|---|---|---|---|---|---|---|
| D1 | [API — Job status summary](../../api/architecture.md#job-status-summary) | extends-component | Api | 2026-11-28 | archived | no ADR — ADR waiver: a consistent aggregate extends the existing Jobs repository without a new data store or boundary. |
| D2 | [API — Job status summary updates](../../api/architecture.md#job-status-summary-updates) | extends-component | Api | 2026-11-28 | archived | no ADR — ADR waiver: full snapshots reuse the established authenticated hub and audience. |
| D3 | [Dashboard — Jobs by status](../../admin-dashboard/architecture.md#jobs-by-status) | extends-component | admin-dashboard | 2026-11-28 | archived | no ADR — ADR waiver: card reuse and independent loading and error states extend the existing overview pattern. |
| H1 | [API — Job status summary](../../api/architecture.md#job-status-summary) | extends-component | Api | 2026-11-28 | archived | no ADR — ADR waiver: the counts-only HTTP contract adds a read to the existing Job API. |
| H2 | [API — Job status summary updates](../../api/architecture.md#job-status-summary-updates) | extends-component | Api | 2026-11-28 | archived | no ADR — ADR waiver: the post-write event is additive and leaves existing event contracts intact. |
| H3 | [Dashboard — Jobs by status](../../admin-dashboard/architecture.md#jobs-by-status) | extends-component | admin-dashboard | 2026-11-28 | archived | no ADR — ADR waiver: the load, fallback, and reconnect behavior use the existing HTTP and SignalR clients. |
