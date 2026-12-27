---
id: plans/2026-12-27-job-status-kwconductor-r25
title: Job status counts across the platform and dashboard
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

# Job status counts across the platform and dashboard

Status: Completed
Date: 2026-12-27
Goal: Deliver one consistent jobs-by-status summary from storage through the API and realtime transport to a dashboard card group.

## Request

- R1: Expose the Pending, Assigned, EnRoute and Received job counts through one fixed, counts-only jobs API response that requires `JobController`'s existing class-level authenticated access without requiring `ManagerOrAdmin` or another action-level access policy.
- R2: Calculate all four values from one SQL aggregate over the same stored Jobs data, including zero for an absent status and preserving a sum equal to the job total.
- R3: Broadcast a refreshed summary to admin dashboards after persisted status changes without requiring the dashboard to request the summary for every event.
- R4: Refetch the summary only at initial load and after a lost SignalR connection reconnects.
- R5: Render a four-card status group between headline metrics and recent jobs with the specified labels, icons and colours, matching existing metric-card styling.
- R6: Keep loading and retrieval failures scoped to the status group so the rest of the overview remains usable.
- R7: Document the summary in the job API contract and update the dashboard architecture for the live-data behaviour.

## Decisions

| ID | Decision | Options considered | Why |
| --- | --- | --- | --- |
| D1 | Add one conditional SQL aggregate to `JobRepository` behind a `IJobRepository` contract. | Load all jobs and count in memory; execute four count requests; one aggregate query | One statement supplies an atomic snapshot, transfers no job records, and has constant response cost. |
| D2 | Use a shared fixed four-field DTO with integer properties for the API and realtime payload. | Dictionary keyed by status; arrays; one API-specific model | Named fields are an explicit, stable contract and reject missing statuses at the client boundary. |
| D3 | Add a distinct `JobStatusSummaryUpdated` admin event instead of extending `JobStatusUpdated`. | Replace the existing event; overload the existing event; new event | Existing job tracking consumers keep their event contract while dashboards can update counts without another HTTP request. |
| D4 | Store realtime summaries in the TanStack Query cache and invalidate only on reconnect. | Refetch on every event; keep a component-local count; poll | Cache delivery uses the existing server-state model and satisfies no-per-change request and reconnect resynchronization. |
| D5 | Build the status group from a dedicated presenter using the same layout classes and a compatible card shell as the headline metrics. | Modify headline cards to become configurable; independent visual treatment | The group gains icons and status colours while preserving the established visual dimensions and avoiding changes to existing headline metrics. |

## Design harvest

| ID | Fact | Impact |
| --- | --- | --- |
| H1 | `GET /api/Job/status-summary` returns `{ pending, assigned, enRoute, received }` under `JobController`'s existing class-level authenticated access, without a `ManagerOrAdmin` or other action-level access policy. | Public job API contract and authorized non-dashboard clients, including the driver app. |
| H2 | The repository computes the four columns in one `SELECT SUM(CASE ...)` query and returns zero on an empty table. | Atomic snapshot and constant-size response. |
| H3 | `JobService` broadcasts the refreshed summary after a successful create or persisted status change; failures remain non-fatal and logged. | Stored data remains authoritative and status mutations do not fail because realtime delivery failed. |
| H4 | `SignalRService` exposes summary and reconnect handlers; dashboard event delivery replaces the cached summary without an API refetch. | All open dashboards receive one consistent payload. |
| H5 | The overview group has independent loading and error rendering; zero is rendered as data. | A failed summary request cannot hide headline metrics or recent jobs. |

## Tasks

- [x] T1: Add backend contract and aggregate tests in `JobControllerTests`, `JobRepositoryTests`, `JobServiceStatusBroadcastTests`, and `RealtimeServiceTests`; prove API shape, zero values, one saved snapshot and broadcasts.
- [x] T2: Implement `JobStatusSummaryDto`, repository contract/query, service contract/method, API action and realtime client event across Domain, Contracts, Persistence, Application and API.
- [x] T3: Add Playwright coverage in `dashboard-overview.spec.ts` for card values/order/icons/colours, loading/error isolation, event cache updates and reconnect refetch.
- [x] T4: Implement API response parsing, SignalR event/reconnect handlers, status-card presenter and overview integration under `admin-dashboard`.
- [x] T5: Run the touched backend tests, dashboard Playwright task tests, build and declared review gates.
- [x] T6: Harvest D1-D5 and H1-H5 into API and admin-dashboard architecture documentation and add the closeout mapping; the parent run updates the final status and archives the plan.

## Test plan

1. Controller unit and integration tests verify `GET status-summary` returns every fixed field, including zero, does not expose job records, and succeeds for an authenticated Driver role without `ManagerOrAdmin`.
2. Database repository tests verify an owned set spanning statuses is represented by an aggregate and its four values add to the stored total.
3. Service and realtime unit tests verify status changes query a summary after persistence, send it to admins, and tolerate broadcast failure.
4. Playwright verifies four cards in the required position, exact values including zero, visual classes/icons, independent loading/error states, direct event updates without a summary refetch, and a refetch after reconnect.
5. Run the focused backend task test selector, dashboard task E2E command, dashboard build, and per-file review gates.

## Documentation to update

- `6-Docs/api/architecture.md` — job status summary endpoint, aggregate source and realtime event contract.
- `6-Docs/admin-dashboard/architecture.md` — overview status group, summary HTTP parsing, event cache update and reconnect refetch.
- `6-Docs/catalog.md` — reviewed ownership/review facts for the impacted Api and admin-dashboard components.

## Completion summary

All R1-R7 outcomes are represented in the delivered implementation and focused
test evidence. The summary endpoint inherits `JobController`'s class-level
authentication and adds no `ManagerOrAdmin` or other action-level access policy.
`JobControllerTests` verifies the fixed counts-only endpoint shape and zero
values; `JobRepositoryTests` verifies one stored snapshot and that the counts add
to the stored total; `JobServiceStatusBroadcastTests`, `RealtimeServiceTests`,
and `RealtimeBroadcastWireTests` verify post-persistence broadcasts, non-fatal
delivery failure, admin-group delivery, event name, and counts-only payload.
`dashboard-overview.spec.ts` verifies card order and presentation, independent
loading/error states, zero rendering, event cache replacement without an HTTP
summary request, and refetch after SignalR reconnect.

Focused verification passed: 61 backend unit/wire tests, 9 job-controller
integration tests (including the `GET /api/Job/status-summary` request as the
Driver test role), and all 37 dashboard overview Playwright scenarios. The
dashboard production build and per-file review command also passed; the review
command reported the repository's pre-existing `KW-REVIEW-027` warning because
it declares no `dev-medium` task gates.

Canonical architecture documentation was reviewed and updated for both affected
components. The `Api` and `admin-dashboard` catalog rows were materially impacted
by the new endpoint, realtime contract, and overview workflow, so their
last-reviewed dates were advanced to 2026-12-27. The plan is `Completed`
pending archival after the final checks.

## Risks

- A summary query and a subsequent mutation can race; one aggregate statement still represents one database moment, and the next mutation broadcasts the newer snapshot.
- Realtime payloads and HTTP payloads can drift if their shapes are duplicated; both use the same DTO and the dashboard validates the same shape.
- Existing SignalR test infrastructure must model reconnects explicitly; production logic remains delegated to SignalR automatic reconnect.

## Closeout mapping

Every decision and design-harvest row maps to live canonical documentation.
Paths are relative to this active plan's `6-Docs/plans/` directory.

| ID | Destination | Documentation impact | Impact components | Last reviewed | Status | ADR disposition |
| --- | --- | --- | --- | --- | --- | --- |
| D1 | [`6-Docs/api/architecture.md`](../../api/architecture.md#job-status-summary) | updated: one atomic conditional aggregate over `Jobs`, zero semantics, and constant-size response contract | `Api` | 2026-12-27 | archived row | no ADR — ADR waiver: applies the established repository aggregate pattern and is a reversible implementation choice |
| D2 | [`6-Docs/api/architecture.md`](../../api/architecture.md#job-status-summary) · [`6-Docs/admin-dashboard/architecture.md`](../../admin-dashboard/architecture.md#data-models) | updated: shared fixed four-field integer DTO for HTTP and realtime | `Api`, `admin-dashboard` | 2026-12-27 | archived row | no ADR — ADR waiver: refines the existing DTO boundary without adding a durable architectural constraint |
| D3 | [`6-Docs/api/architecture.md`](../../api/architecture.md#realtime-hub) · [`6-Docs/admin-dashboard/architecture.md`](../../admin-dashboard/architecture.md#overview-job-status-summary) | updated: distinct admin `JobStatusSummaryUpdated` event with a complete counts payload | `Api`, `admin-dashboard` | 2026-12-27 | archived row | no ADR — ADR waiver: reversible event-contract extension that preserves the existing event |
| D4 | [`6-Docs/admin-dashboard/architecture.md`](../../admin-dashboard/architecture.md#overview-job-status-summary) | updated: TanStack cache replacement on events and invalidate/refetch only after reconnect | `admin-dashboard` | 2026-12-27 | archived row | no ADR — ADR waiver: applies the existing server-state cache model and does not constrain future architecture |
| D5 | [`6-Docs/admin-dashboard/architecture.md`](../../admin-dashboard/architecture.md#overview-job-status-summary) | updated: dedicated presenter using the shared metric visual language | `admin-dashboard` | 2026-12-27 | archived row | no ADR — ADR waiver: presentation-level choice with compatible alternatives |
| H1 | [`6-Docs/api/architecture.md`](../../api/architecture.md#job-status-summary) · [`6-Docs/admin-dashboard/architecture.md`](../../admin-dashboard/architecture.md#overview-job-status-summary) | updated: `GET /api/Job/status-summary` response shape and dashboard client contract; the endpoint uses `JobController`'s class-level authentication without `ManagerOrAdmin` or another action-level access policy, including access for the Driver role | `Api`, `admin-dashboard` | 2026-12-27 | archived row | no ADR — ADR waiver: public-contract implementation of D2 |
| H2 | [`6-Docs/api/architecture.md`](../../api/architecture.md#job-status-summary) | updated: one `SUM(CASE ...)` aggregate, atomic snapshot, and zero-on-empty behavior | `Api` | 2026-12-27 | archived row | no ADR — ADR waiver: implementation mechanism supporting D1 |
| H3 | [`6-Docs/api/architecture.md`](../../api/architecture.md#realtime-hub) | updated: refreshed summary broadcast after persisted mutations, with non-fatal logged failures | `Api` | 2026-12-27 | archived row | no ADR — ADR waiver: operational detail of the established best-effort realtime pattern |
| H4 | [`6-Docs/admin-dashboard/architecture.md`](../../admin-dashboard/architecture.md#overview-job-status-summary) | updated: SignalR summary and reconnect handlers plus direct cache replacement | `admin-dashboard` | 2026-12-27 | archived row | no ADR — ADR waiver: client implementation of D3-D4 |
| H5 | [`6-Docs/admin-dashboard/architecture.md`](../../admin-dashboard/architecture.md#overview-job-status-summary) | updated: independent summary loading/error rendering and zero-as-data semantics | `admin-dashboard` | 2026-12-27 | archived row | no ADR — ADR waiver: reversible presentation and validation behavior |

