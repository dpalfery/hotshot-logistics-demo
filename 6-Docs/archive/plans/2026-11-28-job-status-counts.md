---
id: plans/2026-11-28-job-status-counts
title: Job status counts
doc-type: plan
status: archived
component: Api
owner: unassigned
last-reviewed: 2026-11-29
development-mode: test-first
autonomy: autonomous
documentation-impact: extends-component
impact-components:
  - Api
  - admin-dashboard
---

# Job status counts

**Status: Archived, 2026-11-29.**

## Problem and goal

Expose authoritative point-in-time totals by existing job status to API clients and show the same counts live on the dashboard overview without changing the existing metrics or recent jobs.

## Request

> Prerequisites
> •  The four job statuses — Pending, Assigned, EnRoute and Received — already exist in the platform. This story adds no new or renamed status.
> •  The dashboard overview, the job API and the jobs database are available in the environment where the story is verified.
> •  Jobs exist in more than one status in that environment, so a genuine count of zero can be told apart from a count that failed to load.
>
> Description
>   As an operations admin, we need to see how many jobs sit in each status on the dashboard overview so that we can tell at a glance where the pipeline is backed up without filtering the jobs list by hand.
>
>   The counts are a platform capability, not only a dashboard view: other clients use them too, and they travel from the stored job data to the dashboard.
>
>   In scope — the platform:
> •  Other clients, such as reporting and the driver app, can get the job counts by status from the platform's API in a single request, without the dashboard. The summary is part of the documented job API contract.
> •  The four counts always describe the same moment, so they add up to the total number of jobs at that moment. Counts taken by separate requests at different times do not meet this.
> •  Getting the summary returns only the counts, never job records, and the response is the same size however many jobs there are.
> •  When a job's status changes, the platform sends the updated counts to every open dashboard. The dashboard does not re-request them on each change; it reads them again only after a lost connection to the platform comes back.
> •  The counts come from the same stored job data the jobs list reads. No separate or duplicated source of job counts is introduced.
>
>   In scope — the dashboard:
> •  A count for each of the four job statuses, reflecting the stored job data. Counts are never hardcoded, mocked, or taken from sample data in production components.
> •  A status with no jobs displays a count of zero — not an empty card, and not an error.
> •  The four counts are presented together as a group on the dashboard overview, positioned between the existing headline metrics and the recent jobs list.
> •  Each card shows the status name, a status icon in a rounded square badge to the left of the name, and the count.
> •  The group uses the same visual language as the existing headline metric cards — the same card size, spacing, corner radius, shadow and type scale — so the overview reads as a single surface.
> •  Each status uses the colour and icon in the table below.
> Status	Colour	Icon
> Pending	#3B82F6 (Blue)	Hourglass
> Assigned	#0EA5E9 (Cyan)	ClipboardList
> EnRoute	#0284C7 (Teal blue)	Truck
> Received	#0369A1 (Azure blue)	Inbox
> Out of Scope
> •  New job statuses, and any change to the existing status names or their meaning.
> •  Selecting a card to drill into the jobs in that status.
> •  Historical, trend or time-series counts, and any charting.
> •  Counts for invoices, drivers or any entity other than jobs.
> •  Changes to the existing headline metrics or to the recent jobs list.
>
> Assumptions
> •  A job has exactly one status at a time, so the four counts add up to the total number of jobs.
> •  The job data behind the counts is current enough to be meaningful at the moment the overview is displayed.
> •  The admin viewing the overview, and any client using the summary, is already authorised to see job data, so the counts require no additional access.
>
> Business Case: Operations staff see how many jobs sit in each status without filtering the jobs list, so a backlog in one status is visible as soon as the overview loads, and other clients get the same numbers from the platform. It also breaks down the existing Active Jobs metric, which today collapses Pending, Assigned and EnRoute into a single number.
> •  Acceptance Criteria:
> ◦  A client other than the dashboard gets all four job status counts from the platform's API in a single request, and the summary is in the documented job API contract.
> ◦  The four counts describe one moment and add up to the total number of jobs; a status with no jobs is zero.
> ◦  The summary returns counts only, never job records, and its response is the same size however many jobs there are.
> ◦  The dashboard overview displays four job status cards — Pending, Assigned, EnRoute and Received — showing those counts.
> ◦  No count is hardcoded or sourced from sample data, and no separate source of job counts is introduced.
> ◦  The cards appear between the existing headline metrics and the recent jobs list.
> ◦  The cards match the existing headline metric cards in size, spacing, corner radius, shadow and type scale.
> ◦  Each status shows the icon and colour listed in the Description.
> ◦  The group shows a loading state before the counts are available, and an error state when they cannot be retrieved, and a failure leaves the rest of the overview usable.
> ◦  When a job's status changes, the platform sends the updated counts and every open dashboard shows them without reloading the page; after a lost connection comes back, the dashboard reads them again.
> •  Suggested Tests:
> ◦  Against a known set of jobs stored in the test database, spanning more than one status, verify the counts the API returns match the stored data, include a zero, and add up to the total.
> ◦  Verify the counts the cards display are the counts stored in the database.
> ◦  Change a job's status and verify the API's counts and the open dashboard's cards both move, without a page reload.
> ◦  Verify the overview still renders its other sections when the counts cannot be retrieved.
> ◦  Test data is created by the tests and kept apart from any production data.
>
> When the work is done, push the run branch and open a pull request against main.

## Request trace

| Request instruction | Covered by | Evidence that it is met |
|---|---|---|
| Authenticated non-dashboard client gets one documented, counts-only API response | D2, D5; T2; API harvest | Real HTTP route, exact four scalar JSON keys, allowed and denied roles, no job records or row-dependent collection. |
| Same-moment counts, total, zero, and same stored source | D1, D6; T1–T2 | One SQL aggregate on Jobs, snapshot-safe read, missing bucket maps to zero; test-created records and HTTP/SQL evidence. |
| Push to all open dashboards; no fetch per status event; reconnect resync | D3, D7; T2–T3 | Real server publication tests plus two browser views with wire messages, request counters, transport interruption and recovery. |
| Four named cards and approved location, icon, colour, and visual treatment | D4; T3 | Playwright assertions on order, separate section, shared card/grid dimensions, badge styling and SVG icon identity. |
| Real counts in production; clear loading, error, and zero; preserve the rest of the overview | T1–T3 | Stored-job/API and browser contract cases; no production fixtures, client-side counting, or changes to existing metrics/list. |
| No new statuses, drill-down, historical data, charts, other counts or legacy section changes | Out-of-scope boundaries | Review of changed contracts, dashboard DOM and dependency/schema diff. |
| Verify stored data, mutation to API and open cards, and independent error handling with isolated test data | Test contract, D8 | Existing SQL fixture and existing browser wire harness; proof limits disclosed in PR notes. |
| Push the run branch and open a PR against `main` | Review | Conductor delivery after independent review and closeout; confirm PR head and base. |

## Scale

Extends the existing API and admin dashboard; no new component or stored data model.

## Decisions

| ID | Question | Answer / decision | Mitigating and supporting information | Status / approval provenance |
|---|---|---|---|---|
| D1 | Source of truth? | Aggregate the existing Jobs source used by the jobs list in one database read; do not materialize jobs or maintain a count store. | Four buckets project from the same status field and use the existing status index where selected by SQL Server. | ANSWERED — autonomous recommendation, repository pattern. |
| D2 | Who can see global counts? | Use `ManagerOrAdmin` on HTTP and the hub read method; push only to `RealtimeGroups.Admins`. | The driver app as a client can use already-authorized credentials, but a driver-only identity has no global jobs access; deny it rather than widening access. | ANSWERED — autonomous recommendation, existing job list and security directives. |
| D3 | What changes trigger delivery? | Publish after persisted create, successful delete, driver assignment, full job update and status update when the operation can change the stored buckets. Keep `JobStatusUpdated(jobId,status)` separate and unchanged. | Full and status updates may republish unchanged counts to avoid suppressing a real change based on a stale pre-write read. Assignment-record-only operations do not change Jobs status; the separate tracking-write race is a PR note. | ANSWERED — autonomous recommendation, existing post-save SignalR pattern. |
| D4 | How to match the overview? | Reuse `StatCard` with an optional decorative SVG in the existing left badge, and share the responsive 1/2/4-column `gap-6` grid recipe. | Exact badge background values from the request via Tailwind literal utilities; existing lockfile pins `lucide-react` 1.70.0. Preserve headline initials, styling and recent jobs. | ANSWERED — autonomous recommendation, React standard and current card. |
| D5 | HTTP contract and route? | `GET /api/job/status/counts` → `200` with exactly `{"pending":0,"assigned":0,"enRoute":0,"received":0}` (illustrative values; all fields required, non-negative integer counts); `401` anonymous, `403` authenticated without policy; no parameters, cache or job records. | A two-segment literal suffix does not consume any legacy `{id}`; sizes are fixed by field count, not byte-padded for decimal digit width. OpenAPI describes the new DTO. | ANSWERED — autonomous recommendation, C# route and DTO rules. |
| D6 | What guarantees a single moment? | Get all buckets using one grouped `COUNT_BIG` by status under SQL Server serializable read semantics; map absent groups to zero, reject unexpected stored enum values rather than return a misleading partial total. | An ordinary locking read-committed scan can mix committed states during moves; use statement-local serializable locking and end the read before network I/O. No settings change, schema migration or new index. | ANSWERED — autonomous recommendation, read correctness and DAL standard. |
| D7 | How do bootstrap, pushes and reconnection reconcile? | On the authorized existing `/realtime` hub, `GetJobStatusCounts` returns `{counts, revision}` and server-to-client `JobStatusCountsUpdated` sends one `{counts, revision}` argument to `admins`; `counts` is exactly D5. `revision` is a positive per-host increasing safe integer used only within one connection generation. | Scope one ordering gate to aggregate-plus-revision allocation, not network send. Both mounting subscribers await the same start promise for the current connection; after readiness attach handlers before the initial read and apply only newer revisions. HTTP is a non-live startup fallback, never a per-event read. | ANSWERED — autonomous recommendation, existing shared connection; no new infrastructure. |
| D8 | What can verification prove without new infrastructure? | Use existing SQL/HTTP fixture and established network-mocked Playwright suite. Verify before/after bucket movement from writes to uniquely owned IDs in the focused gate; keep all seeded data and prove missing/empty buckets at the projection and browser seams. | Assert movement relative to an observed baseline with the existing serial DB collection and no overlapping writer process for those checks; neither seeded totals nor absolute post-write floors prove that writes affected counts. Do not add a lock, retry, fixture, or per-test count filter. | ANSWERED — autonomous recommendation, test standard and scope rule. |
| D9 | How does the new constructor dependency reach the existing integration-test caller? | Update `DataIntegrationTests.JobService_CreateJob_CallsRepository` in T2 to pass an `IJobStatusCountsService` mock; keep the existing repository assertion and run the test in T2's gate. | The target-typed constructor at `DataIntegrationTests.cs:129` is a direct caller; no compatibility overload is needed. | ANSWERED — autonomous recommendation, verified plan-review evidence. |
| AP1 | Approve and execute | Approved for execution as planned. | Recorded by the finalize step, which changed no task, file scope, test row or command. | ANSWERED: autonomous: recommendation accepted, AUTONOMOUS_APPROVAL: plan-approve-execute (autonomous: recommendation accepted), 2026-11-29 |

## Design harvest

| Target component | Target doc type | Section | Content to harvest |
|---|---|---|---|
| Api | architecture | Job API and Realtime hub | Counts contract, persistence semantics, authorization and live audience. |
| admin-dashboard | architecture | Overview | Status cards, independent states, live updates and reconnect recovery. |

## Investigation findings

The worktree CLI CodeGraph query read branch `copilot/feat/job-status-counts` at `21c62dc884f80af564932a39fab36afece13384d`, verified against `HEAD` and `origin/main`. The dashboard invalidates its legacy jobs-prefix queries in response to `JobStatusUpdated`; summary state does not use this key.

Existing model (unchanged):

| Entity | Field | SQL type | Nullable | Key/index and use |
|---|---|---|---|---|
| Jobs | Id | nvarchar(50) | No | Existing primary key; one stored job per row. |
| Jobs | Status | int | No | Existing `IX_Jobs_Status`, supports the grouped scan; existing `JobStatus` enum defines the four valid buckets. |

No persisted projection, relationship, constraint, migration, partial-apply state or rollback operation is introduced; rollback removes application functionality only.

The existing integration suite records the last SignalR send through a wrapper; its `VerifyAdminSendOnce` currently selects on group alone. Keep the legacy assertion by narrowing it to `(group, method)` when the new event makes the old selector ambiguous. Do not remove any legacy signal assertions.

Discovery: codegraph 6, docs 10, direct reads 10. Direct reads: root `AGENTS.md` for Config Reg, plan `README.md` for index mutation, catalog for exact component names, security directives for authorization, host YAML for task gates, and five narrow source lookups (path/fixture inventory, route and schema, existing constructor callers, canonical endpoint/wrapper locations, namespace/harness confirmation). CodeGraph had no provenance line; the worktree CLI used verified branch and HEAD, and the direct source lookups filled only omitted symbols, manifest/schema facts or exact selectors.

Review revision discovery: codegraph 4, docs 4, direct reads 6. Verified worktree `HEAD` and `origin/main` at `21c62dc884f80af564932a39fab36afece13384d` on `copilot/feat/job-status-counts`; CodeGraph omitted provenance, so confirmed the cited constructor and startup branch with the worktree CLI. Direct reads: this Draft (two ranges) for quoted evidence and task scope, root `AGENTS.md` for Config Reg, `5-Test/run-task-tests.sh` (two lookups) for process scheduling and class-filter discovery omitted by CodeGraph, and `DataIntegrationTests.cs` for the one namespace line omitted by CodeGraph. The runner executes selected projects in sequence; existing `DatabaseCollection` serializes within each assembly only.

## Test contract (development-mode: test-first)

| Task | Test project or file | Runner command | Observable behavior | RED evidence required | GREEN acceptance |
|---|---|---|---|---|---|
| T1 | `5-Test/tests/HotshotLogistics.Tests/Jobs/JobRepositoryTests.cs` — extend `HotshotLogistics.Tests.Jobs.JobRepositoryTests` | `bash 5-Test/run-task-tests.sh 'FullyQualifiedName~HotshotLogistics.Tests.Jobs.JobRepositoryTests' .agent_scratchpad/T1/artifacts` | `GetStatusCountsAsync_ReadsStoredBucketsWithoutMaterializingJobs`: read baseline, insert uniquely owned rows spanning at least two statuses, verify their persisted statuses by ID, and assert each populated bucket rises from baseline by at least the number inserted into it (D8). `ProjectStatusCounts_MissingBucketsAreZero`, `ProjectStatusCounts_NoBucketsAreAllZero`, `ProjectStatusCounts_UnknownStatusFailsClosed` use the actual projection. | Missing summary/projection symbol, missing movement, or zero/unknown-bucket assertion fails. | Same tests pass; SQL case runs and cleans up only rows it created. A fixed count vector fails the movement checks. |
| T2 | Extend `HotshotLogistics.IntegrationTests.JobControllerIntegrationTests`, `HotshotLogistics.IntegrationTests.JobStatusBroadcastIntegrationTests`, `HotshotLogistics.Api.Tests.RealtimeHubAuthenticationTests`, `HotshotLogistics.Tests.Communication.RealtimeBroadcastWireTests`, `HotshotLogistics.Tests.Jobs.JobServiceStatusBroadcastTests`, `HotshotLogistics.Tests.Utils.Infrastructure.JobServiceTests`; retain `HotshotLogistics.Tests.Utils.Integration.DataIntegrationTests` | `bash 5-Test/run-task-tests.sh 'FullyQualifiedName~HotshotLogistics.IntegrationTests.JobControllerIntegrationTests\|FullyQualifiedName~HotshotLogistics.IntegrationTests.JobStatusBroadcastIntegrationTests\|FullyQualifiedName~HotshotLogistics.Api.Tests.RealtimeHubAuthenticationTests\|FullyQualifiedName~HotshotLogistics.Tests.Communication.RealtimeBroadcastWireTests\|FullyQualifiedName~HotshotLogistics.Tests.Jobs.JobServiceStatusBroadcastTests\|FullyQualifiedName~HotshotLogistics.Tests.Utils.Infrastructure.JobServiceTests\|FullyQualifiedName~HotshotLogistics.Tests.Utils.Integration.DataIntegrationTests' .agent_scratchpad/T2/artifacts` | `StatusCounts_UsesCountsOnlyAndKeepsIdRoute`, `StatusCounts_RequiresExistingGlobalJobsAccess`, `JobMutations_PublishStoredCountsOnlyToAdmins`, `StatusCountsHubRead_RequiresPolicy`, `StatusCountsPush_UsesTypedClientWire`, `CountsPublications_IndependentOfLegacyFailure`, `SnapshotRevisions_TrackReadOrder`: verify D5/D7 wire and roles, live SQL, post-save create/update/assign/delete, no push after failed write, unchanged legacy payload, ordered revisions under controlled overlap and persisted mutation despite send failure. For an owned Pending-to-Assigned transition, capture the HTTP baseline immediately before assignment, verify persisted status by ID, then require both the emitted snapshot and a fresh HTTP summary to show Pending down and Assigned up by at least one (D8). Run the existing `JobService_CreateJob_CallsRepository` with its assertions unchanged. | Route/method missing, push absent, no directional movement, or ordering/authorization assertion fails. | All focused tests pass; HTTP and mutation run against SQL, fixed snapshots fail the transition checks, and denied hub invocation returns no counts. |
| T3 | Extend `1-Presentation/admin-dashboard/tests/dashboard-overview.spec.ts` (`Dashboard Overview`); extend `tests/utils/signalr-mock.ts` fixture | `cd 1-Presentation/admin-dashboard && npx playwright test tests/dashboard-overview.spec.ts --project=chromium` | `renders grouped styled status cards with zero`, `keeps overview usable while counts load or fail`, `updates two open dashboards without rereading until reconnect`, `does not overwrite a newer push with an older read`, `falls back to the counts API when realtime startup fails`: assert exact D5/D7 wire, rejection of malformed counts/revision, valid zero and safe stale callbacks/StrictMode cleanup. `waits for shared connection readiness before reading counts`: in one page mount both existing overview realtime and counts subscribers while the mock holds the handshake acknowledgement; assert one live connection attempt shared by both, no summary invocation or HTTP fallback while held, then release it and verify exactly one summary invocation and working legacy and summary subscriptions. | Overview has no status group / new live protocol cannot move cards / initial summary read or fallback runs before readiness. | Existing and new assertions pass, including the held-handshake case; no page reload or per-push read and one refresh per recovered generation. |

## Tasks

### T1: Add coherent status aggregation to the Jobs repository

- **Objective:** Expose the four counts from one consistent SQL Server read of the existing Jobs source.
- **Capabilities:** SQL Server read isolation, ADO.NET repository, fixture-backed xUnit tests.
- **Difficulty:** medium
- **Technology:** data-access-layer
- **Session:** `job-count-data`
- **Depends on:** none
- **Files:**
  - `3-Domain/HotshotLogistics.Domain/DTOs/JobStatusCountsDto.cs`: shared immutable `JobStatusCountsDto`, with four `long` properties `Pending`, `Assigned`, `EnRoute`, `Received` for D5 (`pending`, `assigned`, `enRoute`, `received` non-negative integers).
  - `3-Domain/HotshotLogistics.Contracts/Repositories/IJobRepository.cs`: `Task<JobStatusCountsDto> GetStatusCountsAsync(CancellationToken cancellationToken = default)`.
  - `4-Persistence/HotshotLogistics.Data/Repositories/JobRepository.cs`: implement `GetStatusCountsAsync` and its grouped-row projection per D1/D6, following named field access, explicit database isolation, and async disposal/cancellation.
  - `5-Test/tests/HotshotLogistics.Tests/Jobs/JobRepositoryTests.cs`: tests in T1 row; preserve existing fixture and tests.
- **Commands:**
  - `kyber-weave review gates . --agent <assigned-agent> --task T1 --red`
  - `kyber-weave review gates . --agent <assigned-agent> --task T1`
- **Acceptance:**
  - One bounded-result query and one database read; no job rows, duplicated count store, new index or migration.
  - Projection returns all four correctly typed buckets even when no rows match a bucket, or the source is empty; unexpected stored status fails closed.
  - Before/after reads prove owned inserts raise their respective buckets; no shared fixture rows removed or overwritten.

### T2: Expose HTTP summary and ordered server snapshots

- **Objective:** Read one authoritative snapshot contract and publish it independently of legacy status notifications.
- **Capabilities:** ASP.NET Core endpoints and policy authorization, typed SignalR, async ordering and SQL-backed integration tests.
- **Difficulty:** hard
- **Technology:** csharp
- **Session:** `job-count-platform`
- **Depends on:** T1 (repository aggregate and `JobStatusCountsDto`).
- **Files:**
  - `1-Presentation/HotshotLogistics.Api/Controllers/JobController.cs`: `GetJobStatusCounts` produces D5 — `GET /api/job/status/counts`, exactly `{pending,assigned,enRoute,received}` non-negative integers, `200/401/403` — and OpenAPI response annotations; call the existing repository directly as `GetJobs` does, without a new controller dependency.
  - `3-Domain/HotshotLogistics.Domain/DTOs/JobStatusCountsSnapshotDto.cs`: `JobStatusCountsSnapshotDto` with `Counts` (D5 DTO), `Revision` (D7 integer).
  - `3-Domain/HotshotLogistics.Contracts/Services/IJobStatusCountsService.cs`: `ReadAsync(CancellationToken)` and `PublishAsync(CancellationToken)` for D7.
  - `2-Application/HotshotLogistics.Application/Services/JobStatusCountsService.cs`: scoped `JobStatusCountsService`, owns read and publish, dispatch D7 through existing wrapper; process-only ordering support named `JobStatusCountsReadOrder`.
  - `2-Application/HotshotLogistics.Application/Services/JobStatusCountsReadOrder.cs`: singleton `JobStatusCountsReadOrder`, disposable gate and increasing counter, no scoped dependencies.
  - `2-Application/HotshotLogistics.Application/ServiceCollectionExtensions.cs`: register scoped counts service, singleton ordering state, and pass scoped counts service to `JobService`.
  - `2-Application/HotshotLogistics.Application/Services/JobService.cs`: call the publisher for D3 after committed mutations independently of the legacy event; preserve notification/business outcomes; log handled infrastructure failures without counts, secrets or customer data.
  - `2-Application/HotshotLogistics.Application/Hubs/RealtimeHub.cs`: `GetJobStatusCounts`, protected with `ManagerOrAdmin`; returns D7 `{counts,revision}` and uses connection cancellation. Resolve the service through the hub method's explicit service parameter to avoid unrelated constructor changes.
  - `3-Domain/HotshotLogistics.Contracts/Hubs/IRealtimeHub.cs`: client-only `IRealtimeHubClient.JobStatusCountsUpdated(JobStatusCountsSnapshotDto snapshot)`; wire `JobStatusCountsUpdated` has exactly one `{counts,revision}` argument, never sent to per-job groups.
  - `5-Test/tests/HotshotLogistics.IntegrationTests/JobControllerIntegrationTests.cs`: T2 HTTP case names, exact JSON and route coexistence.
  - `5-Test/tests/HotshotLogistics.IntegrationTests/JobStatusBroadcastIntegrationTests.cs`: `VerifyAdminSendOnce` method-specific selector and T2 mutation snapshot evidence; no fake DB.
  - `5-Test/HotshotLogistics.Api.Tests/RealtimeHubAuthenticationTests.cs`: requested hub read succeeds for allowed caller and rejects authenticated driver-only caller without data; existing HTTP/hub security remains.
  - `5-Test/tests/HotshotLogistics.Tests/Communication/RealtimeBroadcastWireTests.cs`: T2 typed method and serialized payload assertions, existing wrapper test convention.
  - `5-Test/tests/HotshotLogistics.Tests/Jobs/JobServiceStatusBroadcastTests.cs`: `JobService` constructor setup and T2 independent failure path; avoid weakening any legacy cases.
  - `5-Test/tests/HotshotLogistics.Tests/Utils/Infrastructure/ServiceTests.cs`: `JobServiceTests` constructor setup with counts service mock; keep existing assertions.
  - `5-Test/tests/HotshotLogistics.Tests/Utils/Integration/DataIntegrationTests.cs`: pass a counts service mock into the existing direct `JobService` constructor call in `JobService_CreateJob_CallsRepository`; preserve the existing verification.
- **Commands:**
  - `kyber-weave review gates . --agent <assigned-agent> --task T2 --red`
  - `kyber-weave review gates . --agent <assigned-agent> --task T2`
- **Acceptance:**
  - HTTP and hub contracts meet D2/D5/D7; all supported mutations publish after commit without rolling back if realtime fails; no job records exposed.
  - Existing status event, business rules, by-id route and direct test callers remain compatible. Server publishes no global counts to a job-tracking group. An owned assignment moves both affected buckets in the push and HTTP summary.
  - Failure mode: parallel snapshots or delayed sends cause an older snapshot to overwrite a newer one; a legacy broadcast failure can suppress summary delivery if sends are chained.
    - Allocate increasing revisions in the same process gate as the complete aggregate; requests share the singleton gate, not scoped state.
    - Release the gate before sending; late envelopes can be discarded by D7.
    - Establish the SignalR audience before the authorized snapshot invocation; retain existing authorization boundaries.
    - Attempt old and new sends independently after commit. Propagate normal caller cancellation for reads; don't use the client disconnect token as the sole lifetime for a post-commit notification.
  - Model OpenAPI `200` with the exact body in D5 and document the failure/authorization behavior at closeout.

### T3: Render and synchronize job status cards

- **Objective:** Show authoritative, accessible job status cards without refetching on ordinary events or blocking legacy sections.
- **Capabilities:** React/TypeScript, SignalR lifecycle and Playwright network-level verification.
- **Difficulty:** medium
- **Technology:** react
- **Session:** `job-count-dashboard`
- **Depends on:** T2 (HTTP and SignalR contracts).
- **Files:**
  - `1-Presentation/admin-dashboard/src/components/dashboard/DashboardOverview.tsx`: place `JobStatusCounts` between headline cards and `RecentJobs`; preserve legacy query and subscription behavior.
  - `1-Presentation/admin-dashboard/src/components/dashboard/StatCard.tsx`: shared grid recipe and badge rendering with optional decorative icon; existing headline initials unchanged.
  - `1-Presentation/admin-dashboard/src/components/dashboard/JobStatusCounts.tsx`: accessible labelled card group and four stat definitions in order: Pending `#3B82F6`/`Hourglass`, Assigned `#0EA5E9`/`ClipboardList`, EnRoute `#0284C7`/`Truck`, Received `#0369A1`/`Inbox`. Loading and failure are not displayed as zero; all-zero is valid data.
  - `1-Presentation/admin-dashboard/src/lib/useJobStatusCounts.ts`: initial/recovered readiness, loading/error/data, highest accepted revision per connection generation, cancellation/cleanup, one HTTP fallback on initial transport failure.
  - `1-Presentation/admin-dashboard/src/lib/useRealtimeSubscription.ts`: optional lifecycle hooks for summary subscriber; preserve one shared connection and cleanup under StrictMode.
  - `1-Presentation/admin-dashboard/src/services/api.ts`: `getJobStatusCounts` and shared decoder of D5 `GET /api/job/status/counts` with `{pending,assigned,enRoute,received}` non-negative safe integers; reject unknown shapes and fields, never coerce missing values. Use the same decoder for counts on the hub.
  - `1-Presentation/admin-dashboard/src/services/signalr-events.ts`: `GetJobStatusCounts` and `JobStatusCountsUpdated` constants, preserving existing names.
  - `1-Presentation/admin-dashboard/src/services/signalr.ts`: typed subscription, `GetJobStatusCounts` invocation and lifecycle notifications for D7; read and push are `{counts,revision}` with positive safe-integer `revision`. Share one pending start promise per connection generation; an existing connection reference does not imply readiness. Disconnect invalidates that generation; stale resolve/reject cannot mark or clear the replacement. Attach/detach by subscriber identity.
  - `1-Presentation/admin-dashboard/src/types/index.ts`: `JobStatusCounts` and `JobStatusCountsSnapshot` matching D5/D7.
  - `1-Presentation/admin-dashboard/tests/dashboard-overview.spec.ts`: `Dashboard Overview` T3 cases; narrow existing card/spinner locators to their original headline or recent-jobs sections where necessary.
  - `1-Presentation/admin-dashboard/tests/utils/signalr-mock.ts`: extend `mockSignalR` to hold/release handshake acknowledgement on demand, count connection attempts and hub reads, deliver typed read completions and force recovery; preserve other specs' defaults.
- **Commands:**
  - `kyber-weave review gates . --agent <assigned-agent> --task T3 --red`
  - `kyber-weave review gates . --agent <assigned-agent> --task T3`
- **Acceptance:**
  - Four approved cards share headline dimensions, spacing, radius, shadow and type scale, show real zero and do not alter existing metrics/list.
  - Isolate missing/invalid/delayed summary state; late responses or callbacks from stale connection generations cannot regress fresh data.
  - Concurrent mounts await the same readiness result and cannot invoke summary or fallback while it is pending. A connected dashboard does one initial summary read and one per successful reconnect; no reads on a valid push, focus, network-up alone, or legacy event. When recovery is exhausted surface live loss without inventing counts.
  - Two open browser views consume the same pushed snapshot with no page reload; after forced loss each reads an updated snapshot on recovery.

## Dependency graph

`T1 → T2 → T3 → independent run review → docs-dev closeout → conductor delivery`. T1 supplies the real repository contract; T2 supplies both dashboard wire contracts. No task changes deployment or CI.

## Risks

- Concurrent writes during an aggregate: guarantee read consistency at SQL Server, not by comparing four requests; keep locking limited to one index-friendly statement.
- Out-of-order delivery or late startup data: sequence per host and reset state on a new connection generation.
- Persist succeeds but delivery fails: existing best-effort SignalR behavior; log failure, converge on next committed snapshot or reconnect.

## Out-of-scope boundaries

- No statuses or semantic changes, dashboard drill-down, history, charts, other entities, or modifications to the headline metric/recent jobs behavior.
- No extra database, schema, cache, service, dependency, test project or test fixture strategy.
- PR note: browser-to-DB verification — current Playwright harness prohibits real-API traffic; SQL→HTTP/hub and wire→browser are proven separately, not by one real browser→DB run.
- PR note: shared SQL fixture — every status is seeded; an end-to-end live database with an exact zero is not forced by removing shared data. Run missing/empty projection and browser zero cases without touching seed rows.
- PR note: shared SQL fixture — exact global deltas with unrelated writers are not attributable to a test's own IDs; focused movement checks require a run without overlapping external writers on the test database.
- PR note: `TrackingService.cs:362,394` and `JobRepository.cs:70` — a tracking update can restore a stale status after a concurrent status change without publishing a fresh snapshot; fixing the separate tracking write path needs an owner decision.
- PR note: realtime hosting — current SignalR audience and revision order are process-local; resilient multi-instance fan-out and durable replay require a hosting/backplane decision outside this story.

## Verification gates

- Task-local red and green gates in the test contract; no zero-test or SQL-skip green evidence. Reuse the gate-managed test server and test DB, not production data. Run the focused T1/T2 SQL movement checks without another test or application process writing to that test DB.
- For existing tests keep assertions; only narrow fixture/locator selectors made ambiguous by the new group/event and report each adjustment; changing what a legacy test asserts requires escalation.
- Review verifies D5 and D7 across producer and consumer, including casing, counts-only response, roles, race handling and exact requested card presentation.

## Review

Independent run code-reviewer applies the `code-review` skill after integration. The conductor owns run-branch push and PR against `main` after delivery gates; verify head/base and surface the PR notes.

## docs-dev closeout

Harvest the contract into `6-Docs/api/architecture.md` (HTTP route/response/roles, hub lookup and push contract, stored source and delivery limits) and UI behavior into `6-Docs/admin-dashboard/architecture.md` (overview, states, placement, reconnect). Reconcile impacted component docs, update closeout mapping and pass docs checks before archiving; preserve decisions and test evidence. Report one PR note for the legacy standards warning period naming `kyber-weave docs standards migrate`; do not run it in this change.

## Completion summary

- [x] T1 — coherent repository aggregation.
- [x] T2 — HTTP and ordered realtime snapshot contracts.
- [x] T3 — dashboard status cards and synchronization.

Platform commit `2d506d7` and dashboard commit `2045f98` are integrated and their task-local gates passed.
Verification used two independent seams: focused SQL/HTTP/hub tests proved stored SQL-to-wire behavior, while
focused Playwright tests proved mocked-wire-to-browser behavior. No single live browser-to-database run is claimed.
Status reads and live pushes use the approved `ManagerOrAdmin` policy and the `admins` audience.

NOT VERIFIED: one live browser-to-database run — the current Playwright harness prohibits real-API traffic, and the
request is verified independently at the SQL-to-wire and mocked-wire-to-browser seams.

## Closeout mapping

| ID | Canonical destination | Durable content migrated | Status |
|---|---|---|---|
| D1 | [Job status counts](../../api/architecture.md#job-status-counts) | Existing stored source, one aggregate, no count store. | Migrated. no ADR — ADR waiver: established persistence pattern |
| D2 | [Job status counts](../../api/architecture.md#job-status-counts) and [Realtime hub](../../api/architecture.md#realtime-hub) | `ManagerOrAdmin` HTTP/read access and `admins` push audience. | Migrated. no ADR — ADR waiver: applies existing job access policy |
| D3 | [Job status counts](../../api/architecture.md#job-status-counts) and [Realtime hub](../../api/architecture.md#realtime-hub) | Post-persistence mutation publication independent of legacy status delivery. | Migrated. no ADR — ADR waiver: extends established best-effort SignalR behavior |
| D4 | [Dashboard overview](../../admin-dashboard/architecture.md#overview) | Shared card treatment, placement, icons, colours, and independent states. | Migrated. no ADR — ADR waiver: reversible presentation implementation |
| D5 | [Job status counts](../../api/architecture.md#job-status-counts) | Route, exact response, counts-only size, and 200/401/403 contract. | Migrated. no ADR — ADR waiver: API contract refinement |
| D6 | [Job status counts](../../api/architecture.md#job-status-counts) | One-moment serializable aggregate, zero mapping, and fail-closed status handling. | Migrated. no ADR — ADR waiver: repository consistency implementation |
| D7 | [Realtime hub](../../api/architecture.md#realtime-hub) and [Dashboard architecture](../../admin-dashboard/architecture.md) | Ordered `{counts,revision}` bootstrap/push contract, reconnect read, and stale rejection. | Migrated. no ADR — ADR waiver: refines existing realtime client pattern |
| D8 | [API testing strategy](../../api/architecture.md#testing-strategy) and [Dashboard testing strategy](../../admin-dashboard/architecture.md#testing-strategy) | Independent SQL-to-wire and mocked-wire-to-browser proof boundaries. | Migrated. Documentation waiver for the transient harness limitation; the canonical testing sections record the surviving verification contract |
| D9 | [API testing strategy](../../api/architecture.md#testing-strategy) | Focused compatibility verification after the constructor dependency change. | Migrated. no ADR — ADR waiver: test caller adjustment is implementation detail |
| AP1 | Documentation waiver — approval provenance remains in the permanent `## Decisions` table; the plan index records review-required status. | Approval to execute the plan. | Documentation waiver: transient process approval has no product invariant |
| Api | [Job status counts](../../api/architecture.md#job-status-counts) and [Realtime hub](../../api/architecture.md#realtime-hub) | API design harvest: contract, source semantics, roles, and live audience. | Migrated; documentation-impact: update; impact-components: Api; last-reviewed: 2026-11-29 |
| admin-dashboard | [Dashboard overview](../../admin-dashboard/architecture.md#overview), [Error handling](../../admin-dashboard/architecture.md#error-handling), and [Testing strategy](../../admin-dashboard/architecture.md#testing-strategy) | Dashboard design harvest: cards, independent states, updates, and reconnect recovery. | Migrated; documentation-impact: update; impact-components: admin-dashboard; last-reviewed: 2026-11-29 |

PR note: browser-to-database verification — SQL-to-wire and mocked-wire-to-browser are proven separately, not by one
real browser-to-database run.

PR note: legacy standards warning period — run `kyber-weave docs standards migrate`.
