---
id: plans/2026-11-20-job-status-summary
title: Job status summary
doc-type: plan
status: draft
component: Api
owner: unassigned
last-reviewed: 2026-11-28
development-mode: test-first
documentation-impact: extends-component
impact-components:
  - Api
  - admin-dashboard
---

# Job status summary

Status: Review required  
Date: 2026-11-20  
Goal: Show a live breakdown of all stored jobs by status and expose the same counts to other clients.

## Request

- R1: Return a single consistent set of four counts, including zeros, through an authorized job API endpoint; return no job records.
- R2: Push the complete summary to open dashboards after committed changes and read it again after reconnect.
- R3: Show four matching cards between the headline metrics and recent jobs, with independent loading and error states.

## Decisions

| ID | Question | Answer | Status |
|---|---|---|---|
| D1 | How do all four counts describe the same moment? | Use one conditional SQL aggregate over `Jobs` with statement-level serializable locking rather than separate status queries or a stored counter. | Implemented |
| D2 | How do live counts coexist with the existing job event? | Send full snapshots to the existing `admins` group and leave the legacy event unchanged. Keep summary reads independent of legacy job refreshes. | Implemented |
| D3 | How should the overview display the counts? | Reuse the headline card layout and existing icon library rather than introducing a separate card style. | Implemented |

## Design harvest

The change extends the existing `Api` and `admin-dashboard` components; it adds no component.

| ID | Requirements | Change | Component | Documentation impact |
|---|---|---|---|---|
| H1 | R1 | Authorized HTTP read of one consistent four-count snapshot, with zero values and no job records. | Api | extends-component |
| H2 | R2 | Post-save summary event, admin routing, initial HTTP fallback, snapshot replacement, and reconnect read. | Api, admin-dashboard | extends-component |
| H3 | R3 | Four matching cards in the overview with independent loading and error states. | admin-dashboard | extends-component |
| H4 | R1–R3 | Catalog entries reflect the API's new surface and the dashboard's live overview. | Api, admin-dashboard | extends-component |

## Tasks

| Task | Files | Verification |
|---|---|---|
| T1: Add the snapshot and API | Job repository, domain DTO, JobController | SQL-backed HTTP test checks the four fields and a zero against owned data. |
| T2: Publish snapshots | JobService, realtime contract and service | Integration tests check post-write payloads and admin routing. |
| T3: Render and update cards | DashboardOverview, StatCard, API and SignalR clients | Playwright checks loading, error, zero, push without HTTP, and reconnect. |

- [x] T1: Add the snapshot and API.
- [x] T2: Publish snapshots.
- [x] T3: Render and update cards.

## Test plan

Run the API, SQL integration and hub tests covering the change, then run the dashboard build and overview browser tests.

## Documentation to update

- [API architecture](../api/architecture.md): HTTP and SignalR contracts.
- [Admin dashboard architecture](../admin-dashboard/architecture.md): placement, fetch and live update behavior.
- [Catalog](../catalog.md): review affected components.

## Risks

Locking the scan trades brief writer contention for a consistent snapshot on SQL Server configurations without row versioning. The dashboard must not overwrite a newer push with an in-flight HTTP response.

## Completion summary

The final delivery evidence reports:

- The solution built cleanly. All 65 targeted job/realtime unit tests and 19 API/hub authorization tests passed.
- All 7 SQL job broadcast integration tests passed. The focused rerun also passed both the summary and invalid-status cases.
- All 34 Chromium dashboard-overview tests passed. All 6 final summary-focused Playwright cases passed across
  Chromium, Firefox, and WebKit.

Closeout checked the implementation and relevant test coverage against the requirements:

| Requirement | Implementation and verification evidence |
|---|---|
| R1 | `JobController.GetJobStatusSummary` allows Admin, Manager, or Driver and calls `IJobService.GetJobStatusSummaryAsync`, which delegates to `JobRepository.GetJobStatusSummaryAsync`. One SQL statement counts all four statuses from `Jobs`; the response DTO holds four integers and no job records. `JobStatusBroadcastIntegrationTests.StatusSummary_MatchesStoredJobsAndPublishesThePostWriteCounts` covers the SQL-backed HTTP counts. |
| R2 | After successful saves, including deletion, publication uses the same service method and repository aggregate as the GET, and `RealtimeService` sends the summary only to `admins`. `RealtimeBroadcastWireTests.BroadcastJobStatusSummary_DeliversOneCompleteSnapshotToTheAdminsGroup` covers event delivery; the overview browser spec covers snapshot replacement without HTTP and refresh on reconnect. |
| R3 | `DashboardOverview` renders the four `StatCard`s above Recent Jobs. The overview browser spec covers order, zero counts, and summary loading and failure isolated from the rest of the page. |

## Closeout mapping

The `archived` status below marks the mapped items as ready to retain in the historical record; the plan itself
remains in review until the archive step.

| ID | Destination | Documentation impact | Impact components | Last reviewed | Status | ADR disposition |
|---|---|---|---|---|---|---|
| D1, H1 | [API architecture — Job status summary](../api/architecture.md#job-status-summary) | extends-component | Api | 2026-11-28 | archived | no ADR — ADR waiver: a consistency guarantee implemented within the existing SQL repository architecture. |
| D2, H2 | [API architecture — Realtime hub](../api/architecture.md#realtime-hub), [Dashboard architecture — Overview job status cards](../admin-dashboard/architecture.md#overview-job-status-cards) | extends-component | Api, admin-dashboard | 2026-11-28 | archived | no ADR — ADR waiver: extends the existing authenticated hub and keeps the legacy event contract. |
| D3, H3 | [Dashboard architecture — Overview job status cards](../admin-dashboard/architecture.md#overview-job-status-cards) | extends-component | admin-dashboard | 2026-11-28 | archived | no ADR — ADR waiver: reuses existing presentation conventions. |
| H4 | [Component and owner catalog](../catalog.md) — Api and admin-dashboard rows | extends-component | Api, admin-dashboard | 2026-11-28 | archived | No architecture decision; records catalog impact. |
