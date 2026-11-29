---
id: plans/2026-11-29-job-status-counts
title: Job status counts
doc-type: plan
status: current
component: Api
owner: unassigned
last-reviewed: 2026-11-29
documentation-impact: required
impact-components:
  - Api
  - admin-dashboard
---

# Job status counts

**Status: Ready, 2026-11-29.**
Date: 2026-11-29
Goal: Add an atomic job status summary API and real-time dashboard cards for Pending, Assigned, EnRoute, and Received.

## Request

- R1: Return all four job status counts in one documented job API request, with counts only and zeroes for empty statuses.
- R2: Calculate all counts from the Jobs table in one query so the values describe one database snapshot.
- R3: Broadcast an updated snapshot after persisted job status changes and reconnect dashboards by refetching once.
- R4: Show four matching status cards between headline metrics and recent jobs, with independent loading and error states.

## Decisions

| ID | Decision | Options considered | Why |
|---|---|---|---|
| D1 | Read the four values in one conditional aggregate query. | Four count calls; grouped rows; conditional aggregate | A single row provides one snapshot, fixed-size response, and explicit zeroes without loading jobs. |
| D2 | Keep the existing `JobStatusUpdated` event for job/driver consumers and add a separate admin `JobStatusSummaryUpdated` event. | Replace the existing event; put a new payload on it; add a summary event | Preserves existing consumers while allowing dashboards to use pushed counts without refetching. |
| D3 | Use a dashboard query key outside the `jobs` prefix for the summary. | Invalidate all job queries; local state; independent query key | Job list updates remain fetch-driven, while summary updates can be written directly from the event. |
| D4 | Re-read the summary only on initial load and SignalR reconnection. | Poll; refetch on every status event; direct event cache updates plus reconnect reconciliation | Meets live behavior without per-change requests and repairs missed events after reconnect. |
| AP1 | Approve and execute | Approved for execution as planned. | Recorded by the finalize step, which changed no task, file scope, test row or command. | ANSWERED: autonomous: recommendation accepted, AUTONOMOUS_APPROVAL: user explicitly requested implementation and PR delivery, 2026-11-29 |

## Design harvest

| ID | Design fact |
|---|---|
| H1 | `GET /api/Job/status-summary` returns `{ pending, assigned, enRoute, received }` and no job records. |
| H2 | `JobStatusSummaryUpdated` carries the same four-field summary to the `admins` SignalR group. |
| H3 | The summary repository contract reads one row from `Jobs`; invalid, missing, or failed responses remain a dashboard error state rather than becoming zero. |
| H4 | The overview status group uses the existing `StatCard` dimensions and type scale, with Hourglass, ClipboardList, Truck, and Inbox in the specified colours. |

## Tasks

### T1: Add the atomic status summary API

Files: `3-Domain/HotshotLogistics.Contracts`, `4-Persistence/HotshotLogistics.Data`, `1-Presentation/HotshotLogistics.Api`, `5-Test`
Capabilities: C# ASP.NET Core controllers, native ADO.NET repositories, SQL Server integration tests, and xUnit.
Technology: csharp

Tests: Write failing repository and API tests first, then prove unique persisted jobs yield exact counts, include zero, and sum to the owned total.
Command: `bash 5-Test/run-task-tests.sh 'FullyQualifiedName~JobRepositoryTests|FullyQualifiedName~JobController' .agent_scratchpad/job-status-counts/t1`
Acceptance criteria: The endpoint returns four count fields in one response, no job records, exact persisted values including zero, and a sum matching owned jobs.

### T2: Broadcast status summary updates

Files: `2-Application/HotshotLogistics.Application`, `3-Domain/HotshotLogistics.Contracts`, `5-Test`
Capabilities: C# application services, SignalR hub broadcasts, interface design, Moq, and xUnit.
Technology: csharp

Tests: Write failing service and real-time tests first, then prove each persisted status change sends one admin summary while retaining the existing job event.
Command: `bash 5-Test/run-task-tests.sh 'FullyQualifiedName~JobServiceStatusBroadcastTests|FullyQualifiedName~RealtimeServiceTests' .agent_scratchpad/job-status-counts/t2`
Acceptance criteria: A saved status change emits one current summary to admins, preserves the existing job status event, and does not fail the saved job request when broadcasting fails.

### T3: Add dashboard status cards

Files: `1-Presentation/admin-dashboard/src`, `1-Presentation/admin-dashboard/tests`
Capabilities: React, Next.js, TanStack Query, SignalR, Tailwind CSS, Lucide icons, TypeScript, and Playwright.
Technology: react

Tests: Write failing Playwright cases first for display, placement, styling, zero, loading, error, direct update without a request, and reconnect refetch.
Command: `bash 1-Presentation/admin-dashboard/scripts/task-e2e.sh 1-Presentation/admin-dashboard/src/components/dashboard/DashboardOverview.tsx 1-Presentation/admin-dashboard/src/services/signalr.ts`
Acceptance criteria: Four correctly styled cards show API counts and independent states, live events update them without a summary GET, reconnect reconciles with one GET, and other overview sections remain usable.

### T4: Validate and deliver the change

Files: `6-Docs/plans`, `1-Presentation/admin-dashboard`, `1-Presentation/HotshotLogistics.Api`, `2-Application`, `3-Domain`, `4-Persistence`, `5-Test`
Capabilities: .NET formatting and testing, dashboard lint/build/Playwright, and Git change verification.
Technology: test

Tests: Run affected backend/dashboard tests, format and lint checks, builds, and verify the final diff.
Command: `dotnet format HotshotLogistics.sln whitespace --verify-no-changes`
Acceptance criteria: All affected tests and builds pass, both .NET format gates and dashboard lint pass, and the diff contains only intended implementation and documentation changes.

## Test plan

- Unit/controller: endpoint route contract and count payload forwarding.
- Database integration: unique jobs in multiple statuses produce exact counts, include zero, and sum to the owned rows.
- Service/SignalR: persisted status changes broadcast one summary to admins and keep the existing event.
- Playwright: cards render between headline metrics and recent jobs, match visual structure, distinguish zero/loading/error, consume live summaries without a GET, and refetch after reconnect while the rest of the overview remains usable.
- Run affected .NET projects, dashboard Playwright and lint/build, plus required format checks.

## Documentation to update

- `6-Docs/api/architecture.md` for the documented job summary endpoint and event.
- `6-Docs/admin-dashboard/architecture.md` for the status cards and reconnect behavior.
- `6-Docs/catalog.md` for impacted component facts.

## Risks

| Risk | Mitigation |
|---|---|
| A concurrent write occurs around the aggregate | The values originate from one statement, which is the required snapshot boundary. |
| Summary broadcasts fail after the job save | Follow the existing best-effort broadcast behavior; log the failure and allow reconnect to reconcile. |
| Reconnect replay does not exist | Refetch the summary when SignalR reports reconnection; do not rely on event replay. |

## Completion summary

Pending implementation.
