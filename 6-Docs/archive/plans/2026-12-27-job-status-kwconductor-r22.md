---
id: plans/2026-12-27-job-status-kwconductor-r22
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

Status: Archived

Date: 2026-12-27

Goal: Show current job counts by status on the dashboard and expose the same summary to API clients.

## Request

- R1: Return all four counts in one authorized, counts-only API request from the jobs table.
- R2: Push complete summaries over the existing dashboard connection after count-changing writes; read again on reconnect.
- R3: Display the four requested icons and colors with the overview's existing card layout; isolate loading and failures.

## Decisions

| ID | Decision | Alternatives considered | Why |
|---|---|---|---|
| D1 | Aggregate all statuses in one consistent database read. | Separate requests or storing counters. | Guarantees a coherent summary without a second source of truth. |
| D2 | Publish full summaries to the existing admin SignalR group. | Invalidation over SignalR or client-side deltas. | Avoids refetches and does not require all clients to have seen every write. |
| D3 | Reuse `StatCard` and keep the summary query independent. | Separate card styling or sharing the existing jobs query. | Keeps the visuals consistent and leaves existing sections usable if the summary fails. |

## Design harvest

| ID | Design fact |
|---|---|
| H1 | The authenticated job API exposes a four-field, counts-only summary including explicit zeros. |
| H2 | The overview applies pushed summaries directly and refreshes the summary after reconnecting. |
| H3 | The status cards sit between headline metrics and recent jobs, with independent loading and error states. |

## Tasks

| Task | Files | Verification |
|---|---|---|
| Add summary read and publish | Job repository, contracts, application service, API controller | API integration and SignalR wire tests |
| Show overview cards | Dashboard overview, stat card, API and SignalR clients | Dashboard Playwright scenarios |

## Test plan

Exercise counts and update delivery against test jobs. Exercise zeros, initial loading, failure isolation, pushed updates without refetch, and reconnect in the overview.

## Documentation to update

- `6-Docs/api/architecture.md`: API response and real-time event contract.
- `6-Docs/admin-dashboard/architecture.md`: overview states and live refresh.
- `6-Docs/catalog.md`: component capabilities.

## Risks

Keep the existing job tracking event wire contract intact and prevent a pending HTTP response from replacing a newer pushed summary.

## Completion summary

- Added the counts-only `GET /api/job/status/summary` contract and a full snapshot pushed to managers and admins after job writes. Both use the same serializable aggregate over the jobs table.
- The overview renders four status cards independently, applies pushed counts without reading them again, and reconciles on reconnect.
- Dashboard lint, type-check, production build, and Chromium browser gates passed.
- The declared C# test gate, focused SQL/API integration tests (7), and typed SignalR/job-service tests (12) passed. The local .NET verification used `NuGetAudit=false` because two pre-existing package advisories are treated as errors during restore. No dependency or audit configuration changed.

## Closeout mapping

| ID | Destination | Documentation impact | Impact components | Last reviewed | Status | ADR disposition |
|---|---|---|---|---|---|---|
| D1 | [Job status summary](../../api/architecture.md#job-status-summary) | Updated the API contract with one serializable `Jobs` table read. | Api | 2026-12-27 | Archived | no ADR — ADR waiver: reuses the existing API, ADO.NET, and SQL Server architecture |
| D2 | [Realtime hub](../../api/architecture.md#realtime-hub) · [Job status summary cards](../../admin-dashboard/architecture.md#job-status-summary-cards) | Updated the distinct summary push contract and direct dashboard cache application. | Api, admin-dashboard | 2026-12-27 | Archived | no ADR — ADR waiver: extends the established admin SignalR group and preserves its legacy event |
| D3 | [Job status summary cards](../../admin-dashboard/architecture.md#job-status-summary-cards) | Updated the reusable card placement and independent summary query states. | admin-dashboard | 2026-12-27 | Archived | no ADR — ADR waiver: reuses the established overview component and query patterns |
| H1 | [Job status summary](../../api/architecture.md#job-status-summary) · [Component catalog](../../catalog.md) | Updated the four-field counts-only HTTP contract and Api capability. | Api | 2026-12-27 | Archived | no ADR — ADR waiver: documents the delivered existing-architecture contract |
| H2 | [Job status summary cards](../../admin-dashboard/architecture.md#job-status-summary-cards) | Updated direct push application, first fetch, and reconnect reconciliation behavior. | admin-dashboard | 2026-12-27 | Archived | no ADR — ADR waiver: documents the delivered existing SignalR and TanStack Query integration |
| H3 | [Job status summary cards](../../admin-dashboard/architecture.md#job-status-summary-cards) · [Component catalog](../../catalog.md) | Updated placement, appearance, independent states, and dashboard capability. | admin-dashboard | 2026-12-27 | Archived | no ADR — ADR waiver: documents presentation behavior that refines the existing overview |
