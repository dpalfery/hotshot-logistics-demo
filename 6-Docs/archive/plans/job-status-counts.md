---
id: plans/job-status-counts
title: Job status counts on the dashboard
doc-type: plan
status: superseded
component: Api
owner: unassigned
last-reviewed: 2026-11-28
documentation-impact: extends-component
impact-components:
  - Api
  - admin-dashboard
---

# Job status counts on the dashboard

Status: Archived

Date: 2026-11-28

Goal: Give authorized clients and dashboard users a consistent snapshot of the four job status counts.

## Implementation

1. Aggregate all four counts and a comparison total in one SQL statement over the existing `Jobs` table with serializable read semantics. Return zero for missing statuses; do not introduce a count store.
2. Expose a counts-only `GET /api/job/summary/status-counts` endpoint without shadowing job IDs or widening the existing global job-read policy. Document fixed-width decimal strings in OpenAPI so count digit changes do not change the response size.
3. Use the same repository read for ordered, post-commit SignalR snapshots to the existing admin group. Cover all count-changing job writes without changing the existing tracking event.
4. Add the Pending, Assigned, EnRoute, and Received cards between the headline metrics and Recent Jobs. Reuse the existing card layout and the approved colors and icons. Load once, apply pushed snapshots, and reconcile after reconnect. Keep loading and errors isolated to the group.
5. Verify the API with isolated SQL Server data and verify the dashboard renders zeroes, handles failure, receives pushed counts, and reads again after reconnect. Update the API and dashboard architecture documentation, commit, and open the PR against `claude/docs/agents-kw-docs-tools`.

## Decisions

| ID | Question | Answer | Status |
|---|---|---|---|
| D1 | How do clients get a consistent, fixed-size summary? | One serializable aggregate over `Jobs`; a separate job route returns four fixed-width properties to clients with existing global job-read authorization. | Approved |
| D2 | How do dashboards get timely updates without re-reading on every change? | Broadcast committed snapshots through the existing admin group and reconcile by HTTP after reconnect. | Approved |
| D3 | How do the new cards fit the overview? | Share the headline card and grid styles; keep all existing overview sections and their requests independent. | Approved |

## Closeout mapping

| ID | Destination | What was documented |
|---|---|---|
| D1, H1 | [API architecture](../../api/architecture.md#job-status-counts) | Job route, snapshot semantics, fixed-width JSON fields, and authorization. |
| D2, H2 | [API architecture](../../api/architecture.md#realtime-hub) and [dashboard architecture](../../admin-dashboard/architecture.md#data-models) | Group membership, push contract, and reconnect read. |
| D3, H3 | [Dashboard architecture](../../admin-dashboard/architecture.md#data-models) | Placement and independent overview sections. |

## Design harvest

| ID | Change |
|---|---|
| H1 | The API exposes a fixed-size job counts contract used by any client with global job-read access. |
| H2 | A status snapshot event reaches the existing admin group after writes; a reconnect reconciles via the API. |
| H3 | The status card group shares the headline metrics layout and fails independently. |

## Verification

The API returned all zeros for an empty test database and the expected four counts for a known
mixed-status population with a zero. The generated OpenAPI schema requires all four fixed-width
fields. Two live dashboards received a committed status change with no navigation or summary
refetch; the dashboard disconnected for a subsequent change made one catch-up read on reconnect.
Focused backend, SignalR, and dashboard browser tests and the dashboard production build passed.

Implementation: [d928b45](https://github.com/dpalfery/hotshot-logistics-demo/commit/d928b45).
