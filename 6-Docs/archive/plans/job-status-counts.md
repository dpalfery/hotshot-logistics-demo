---
id: plans/job-status-counts
title: Live job status counts
doc-type: plan
status: archived
component: Api
owner: unassigned
last-reviewed: 2026-11-28
development-mode: code-first
documentation-impact: extends-component
impact-components:
  - Api
  - admin-dashboard
---

# Live job status counts

Status: In progress
Date: 2026-11-28
Goal: Count the four existing job statuses in one consistent API read and show them together on the dashboard with live updates.

## Decisions

| ID | Decision | Status | Approval |
|---|---|---|---|
| D1 | Use one serializable aggregate over the existing Jobs table, with a fixed four-field counts-only response. Expose it to Admin, Manager, and Driver callers. | APPROVED | User approved the implementation plan. |
| D2 | Publish full committed snapshots through the existing dashboard SignalR group. Use HTTP initially and on reconnection, not on each update. No database or infrastructure changes. | APPROVED | User approved the implementation plan. |
| D3 | Reuse the headline card layout. Keep the four cards between headline metrics and Recent Jobs, with independent loading and error states. | APPROVED | User approved the implementation plan. |

## Tasks

1. Define the shared summary DTO, query the existing jobs table once, and add the documented Job API endpoint. Return zeros for absent statuses and no job records.
2. Push complete snapshots in order after successful writes that can change counts. Preserve existing per-job broadcasts. Confirm the dashboard group's readiness before resynchronizing on connection and recovery.
3. Reuse the existing card layout for Pending (Hourglass, `#3B82F6`), Assigned (ClipboardList, `#0EA5E9`), EnRoute (Truck, `#0284C7`), and Received (Inbox, `#0369A1`). Separate the summary query from existing overview queries and prevent late HTTP responses from overwriting live snapshots.
4. Verify SQL results, HTTP shape and authorization, delivery to two live clients, and dashboard layout, loading, failure, push, and reconnect behavior. Use isolated test data.
5. Update the API and dashboard architecture and catalog entries, validate the documentation, commit this plan with the implementation, and open a pull request against `main`.

## Design harvest

| ID | Change |
|---|---|
| H1 | HTTP and SignalR share the four-field count shape. The SQL aggregate uses serializable isolation and returns zero for missing statuses. |
| H2 | A group-membership acknowledgement gates the initial and recovery reads. A push cancels an older HTTP read and replaces the whole dashboard snapshot. |

## Acceptance verification

- SQL Server tests verified sparse and empty inputs. The API exposes the four-field response through OpenAPI and returns the same committed counts as the browser.
- Two Chromium dashboards connected to the same API host reflected a test job's transition from Pending to Received without reloading or making another summary request.
- The overview Playwright tests verified visual placement, badges, zero, loading and error isolation, reconnection, and the race between a live snapshot and an older HTTP response.

## Closeout mapping

| ID | Destination |
|---|---|
| D1, H1 | [Job status summary API](../../api/architecture.md#job-status-summary) |
| D2, H2 | [Realtime hub](../../api/architecture.md#realtime-hub) and [dashboard architecture](../../admin-dashboard/architecture.md#architecture) |
| D3 | [Dashboard architecture](../../admin-dashboard/architecture.md#architecture) |
