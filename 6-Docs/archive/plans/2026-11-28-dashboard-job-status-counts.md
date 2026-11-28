---
id: plans/2026-11-28-dashboard-job-status-counts
title: Dashboard job status counts
doc-type: plan
status: archived
component: admin-dashboard
owner: unassigned
last-reviewed: 2026-11-28
development-mode: test-first
autonomy: autonomous
documentation-impact: extends-component
impact-components:
  - admin-dashboard
---

# Dashboard job status counts

**Status: Archived, 2026-11-28.**

## Request

> Prerequisites
> •  The four job statuses — Pending, Assigned, EnRoute and Received — already exist in the platform. This story introduces no new or renamed status.
> •  The dashboard overview and the job data it reads are available in the environment where the story is verified.
> •  Jobs exist in more than one status in that environment, so a genuine count of zero can be told apart from a count that failed to load.
>
> Description
>   As an operations admin, we need to see how many jobs sit in each status on the dashboard overview so that we can tell at a glance where the pipeline is backed up without filtering the jobs list by hand.
>
>   In scope:
> •  A count for each of the four job statuses, reflecting the stored job data at the time the overview is displayed. Counts are never hardcoded, mocked, or taken from sample data.
> •  A status with no jobs displays a count of zero — not an empty card, and not an error.
> •  The four counts are presented together as a group on the dashboard overview, positioned between the existing headline metrics and the recent jobs list.
> •  Each card shows the status name, a status icon, and the count.
> •  The group uses the same visual language as the existing headline metric cards — the same card size, spacing, corner radius, shadow and type scale — so the overview reads as a single surface.
> •  Each status is distinguishable by its icon and colour, per the table below. Exact colour values and the icon set follow the design system the dashboard already uses.
> •  Each card shows a loading state until its count is available, and an error state when the count cannot be retrieved. One unavailable count does not prevent the other cards, or the rest of the overview, from displaying.
> •  The counts refresh when a job's status changes, without the admin reloading the page.
> Status	Colour	Icon
> Pending	Blue	Hourglass
> Assigned	Cyan	Clipboard
> EnRoute	Teal blue	Truck
> Received	Azure blue	Inbox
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
> •  The admin viewing the overview is already authorised to see job data, so the counts require no additional access.
> •  The counts are read from the same job data the jobs list reads; no separate or duplicated source of job counts is introduced.
> 
> Business Case: Operations staff see how many jobs sit in each status without filtering the jobs list, so a backlog in one status is visible as soon as the overview loads. It also breaks down the existing Active Jobs metric, which today collapses Pending, Assigned and EnRoute into a single number.
> •  Acceptance Criteria:
> ◦  The dashboard overview displays four job status cards: Pending, Assigned, EnRoute and Received.
> ◦  Each card shows the count of jobs in that status, and a status with no jobs displays zero.
> ◦  The four counts match the stored job data at the time the overview is displayed, and add up to the total number of jobs.
> ◦  No count is hardcoded or sourced from sample data.
> ◦  The cards appear between the existing headline metrics and the recent jobs list.
> ◦  The cards match the existing headline metric cards in size, spacing, corner radius, shadow and type scale.
> ◦  Each status is distinguishable by the icon and colour listed in the Description.
> ◦  A card shows a loading state before its count is available and an error state when the count cannot be retrieved, and a failed count leaves the other cards and the rest of the overview usable.
> ◦  When a job's status changes, the counts update without the admin reloading the page.
> •  Suggested Tests:
> ◦  Against a known set of jobs spanning more than one status, verify the four counts match the stored data and add up to the total job count.
> ◦  Verify a status with no jobs displays zero rather than an empty or failed card.
> ◦  Verify the overview still renders its other sections when a count cannot be retrieved.
> ◦  Verify the counts change without a page reload after a job's status changes.
>
> When the work is done, push the run branch and open a pull request against main.

## Problem and goal

Show operations admins the four current job counts without leaving the overview, while preserving the existing overview and showing a failed read distinctly from a real zero.

## Request trace

| Request instruction | Covered by | Evidence that it is met |
|---|---|---|
| Operations admin sees Pending, Assigned, EnRoute and Received counts together, without filtering or drilling into the jobs list. | T1, D1, D3 | Overview spec checks all four labels and numeric values; non-interactive group. |
| Read current stored jobs from the same authorized source as the jobs list; no hardcoded, mock or sample production data. | D1, T1, T2 | Database-backed HTTP checks all four named status values; the browser contract checks the exact four requests and renders response totals, not the sampled items. |
| With mixed statuses the four counts match the stored distribution and sum to Total Jobs; an empty bucket is zero. | D1, T1, T2 | An owned multi-status database fixture has a bucket greater than one on a one-item page and an empty bucket; the HTTP case checks each value and the sum, while the browser case checks each displayed value independently. |
| Group appears between headline metrics and recent jobs without changing either section. | T1, D3 | Browser checks document order and existing headline and recent jobs assertions. |
| Match metric card size, spacing, radius, shadow and type scale; distinct colour and icon per status. | T1, D3, D4 | Reuse the shared card and responsive grid; browser checks the grid and accepts icon classes using white or inherited current color, while the status-specific mapping is implemented in the component. |
| Each card loads and fails independently, without blocking other sections or disguising failure as zero. | T1, D5 | Hold one response, resolve the others, then fail it; assert successful sibling counts and the rest of the overview. |
| Update after a status change without reloading. | T1, D2, D6 | Browser asserts fresh counts after a live event, after a live event during an in-flight read, and after changes missed during initial connection or disconnection. |
| No changes to status semantics, other entity counts, drill-down, history, trends or charts. | Out-of-scope boundaries | Review confirms only additive overview presentation and status-count reads. |
| Push the run branch and open a PR against `main` when done. | Review, docs-dev closeout | Conductor records the pushed branch and PR URL with base `main` after delivery gates. |

## Scale

Extend `admin-dashboard`; no stored model, API contract, authorization policy or new service.

## Decisions

| ID | Question | Answer / decision | Mitigating and supporting information | Status / approval provenance |
|---|---|---|---|---|
| D1 | Source and failure isolation | Reuse the paginated jobs list with each exact status and a one-item first page; display server `totalCount` from independent queries, never `items.length`. | `api.ts` already does this for Active Jobs. A single aggregation request shares a transport failure across cards and adds a backend contract. | ANSWERED — autonomous, existing contract |
| D2 | Update and gap reconciliation triggers | Keep `JobStatusUpdated` invalidating `['jobs']`; immediately after registering live handlers and after SignalR's successful automatic reconnect, reconcile only `['jobs', 'status-count']` from storage. Status counts start without waiting for SignalR. | Reconcile after handlers are installed so a write cannot fall between the snapshot read and subscription; a connected event uses the existing jobs prefix, while gap recovery does not add requests for legacy sections. No polling, hub changes, or local deltas. | ANSWERED — autonomous, existing realtime and query clients |
| D3 | Layout and states | Reuse `StatCard` and the headline grid classes, adding a separate non-interactive group immediately before `RecentJobs`. | Existing presentation owns metric style and loading/error/data rendering; successful zero remains numeric. | ANSWERED — autonomous, existing component |
| D4 | Exact icon and colour mapping | Pending: `Hourglass`, `bg-blue-600`; Assigned: `Clipboard`, `bg-cyan-700`; EnRoute: `Truck`, `bg-teal-700`; Received: `Inbox`, `bg-sky-600`. Use white decorative outline icons. | The lockfile provides `lucide-react` 1.70.0 for the exact glyphs and Tailwind 4.3.5 for theme colours; outline styling matches the dashboard's existing icon treatment. Visible labels convey status independently of colour. | ANSWERED — autonomous, existing dependencies and React standard |
| D5 | Count and state contract | `ApiService.getJobStatusCount(status: JobStatus, signal?: AbortSignal): Promise<number>` reads `GET /api/job?status=<exact enum name>&pageNumber=1&pageSize=1`, no other filters. A successful `200` jobs page has `items` and non-negative safe-integer `totalCount`; malformed responses and request failures show `Failed to load` for that card. | Reuse `getJobs` and the existing parser. Surface a fixed, safe count failure to the query; do not log raw exceptions, bodies, headers, URLs or identifiers. Reads are independent, not an atomic snapshot. | ANSWERED — autonomous, existing API contract and React standard |
| D6 | Refresh arrives during a status read | For each trigger in D2, cancel only in-flight status-count queries before invalidating the applicable prefix once. | TanStack cancellation prevents an earlier pending response from absorbing or overwriting refresh, without canceling headline or recent-jobs queries or invalidating the count prefix twice for one event. Pass the count query's abort signal into its fetch to avoid needless overlapping transport work. | ANSWERED — autonomous, existing query client |
| D7 | Overview responsibilities | `useDashboardOverviewData` owns all overview queries, state mapping and realtime coordination; `DashboardOverview` renders the existing and new areas from its result. | React's one-responsibility rule is met without duplicating requests or changing existing query keys, selectors, retry settings or presentation. | ANSWERED — autonomous, React standard |
| D8 | Count failure telemetry | Keep safe user-facing errors and the existing shape diagnostic; do not add a production telemetry sink in this change. Do not treat `console.error` as production telemetry. | The API request throws response text today; the dashboard has no existing browser reporter to reuse. A sink/service or dependency is outside the request; see PR note. | ANSWERED — autonomous, change scope |
| D9 | Database proof of the existing wire contract | Exercise all four literal `status` names on the real HTTP path using the existing unique-title filter only to isolate test-owned rows. Assert exact scoped totals and sum; the browser verifies the production URL has no `searchTerm`. | This is test-only coverage of the existing API, not an endpoint/filter change. Use existing fixture and cleanup; never assert exact totals across shared data. | ANSWERED — autonomous, test standard |
| AP1 | Approve and execute | Approved for execution as planned. | Recorded by the finalize step, which changed no task, file scope, test row or command. | ANSWERED: autonomous: recommendation accepted, AUTONOMOUS_APPROVAL: plan-approve-execute (autonomous: recommendation accepted), 2026-11-28 |

## Design harvest

| Target component | Target doc type | Section | Content to harvest |
|---|---|---|---|
| admin-dashboard | architecture | Overview | Status cards consume independent filtered jobs totals, refresh on job invalidation, and reconcile after initial subscription and reconnect. |

## Investigation findings

The worktree CLI read `copilot/feat/dashboard-job-status-counts` at `d9df8dd527caf0b4e356c1149ad1f0d960179f37` (worktree HEAD confirmed by Git). The MCP CodeGraph response omitted revision/branch provenance; the worktree CLI supplied the accepted overview/API evidence. The indexed React and test bundles matched worktree provenance.

`JobController.GetJobs` authorizes Manager/Admin and forwards the exact `status` into the repository query. `JobControllerIntegrationTests.GetJobs_WithIsActive_CountsTheJobsNotYetReceived` exercises `isActive` and an unfiltered query, not literal enum names; repository tests exercise persisted status filters. Existing service and HTTP tests cover post-save `JobStatusUpdated` sends to admins.

Discovery: codegraph 10, docs 7, direct reads 20 (includes original discovery). Original direct evidence: root host rules, plan index, gate config, package manifest and two lockfile lookups for local metadata; icon usage search to confirm icon style; narrow search for elided integration/spec assertions and locked versions; integration test and overview spec ranges for the elided fixture; repository-test search for elided test names. Review direct evidence: saved Draft, host rules, plan index and test gate config for governing metadata; `JobControllerIntegrationTests.cs` for the elided quoted calls and owned-data helpers; `tests/utils/signalr-mock.ts` and narrow spec search for gap controls and fixture callers not returned by the index; narrow controller search to confirm filter binding and dashboard source/manifest searches to confirm no indexed telemetry reporter was missed.

## Test contract (development-mode: test-first)

| Task | Test project or file | Runner command | Observable behavior | RED evidence required | GREEN acceptance |
|---|---|---|---|---|---|
| T1 | Extend `1-Presentation/admin-dashboard/tests/dashboard-overview.spec.ts`, suite `Dashboard Overview`, and the existing SignalR network fixture. | `cd 1-Presentation/admin-dashboard && npx --no-install playwright test tests/dashboard-overview.spec.ts --project=chromium` | `should show four paged status totals between metrics and recent jobs`: mixed fixture (3 Pending, 1 Assigned, 2 EnRoute, 0 Received) asserts exact one-item filter params, numeric results, sum, positions, and icon/colour/card styling. `should isolate a pending and then failed status count`: hold one request while siblings and existing sections succeed, then return an HTTP error and assert that card's error, not zero. `should reject invalid status totals`: absent/null, empty/string, negative, fractional or unsafe count produces an error, not a coerced number. `should refresh status totals after a saved status event without navigating`: update source and destination, emit `JobStatusUpdated`, and assert both counts including a new zero. `should refresh a count when the event arrives during its first read`: wait for initial SignalR reconciliation with the tested count still pending, hold the obsolete reply, emit the event, and assert the fresh result cannot be overwritten. `should reconcile status counts after initial subscription` and `should reconcile status counts after reconnect`: hold handshake completion, assert initial/last connected counts, change fixture totals while disconnected without sending an event, release the handshake, then assert both affected cards update without navigation; prove the new socket still delivers a subsequent event. Keep existing unfiltered headline and shared-connection assertions; no new API input or authorization contract. | New assertions fail on missing group/counts and refresh behavior, not on route setup, zero tests or a server failing to start. | Same new assertions green, existing overview assertions preserved, and applicable task gates pass. |
| T2 | Extend `5-Test/tests/HotshotLogistics.IntegrationTests/JobControllerIntegrationTests.cs`, class `HotshotLogistics.IntegrationTests.JobControllerIntegrationTests`. | `dotnet test 5-Test/tests/HotshotLogistics.IntegrationTests/HotshotLogistics.IntegrationTests.csproj -c Release --filter FullyQualifiedName~HotshotLogistics.IntegrationTests.JobControllerIntegrationTests` with the declared database-backed task gate/setup. | `GetJobs_WithNamedStatus_ReturnsFilteredTotalAcrossPages`: use existing test-owned helpers and a GUID title tag. Seed 3 Pending, 1 Assigned, 2 EnRoute, 0 Received via the existing API. For each of the four literal status names send `status=<name>&pageNumber=1&pageSize=1&searchTerm=<tag>`; assert HTTP 200, exact `totalCount`, one matching owned row or empty for Received, and sum equal to the unfiltered tagged total of six. Move an owned Pending to Received and recheck all four buckets (2, 1, 2, 1) and the unchanged sum. Existing `isActive` test remains unchanged. | Test-only proof of a contract already shipped: run `--red` as a negative control by omitting `status` only in the new test's filtered URL while leaving the tagged dataset and assertions unchanged. Capture the count/matching-row assertion failure, not a setup failure; do not modify product code. | Restore the intended literal `status` parameter; the same assertions pass in the database-backed gate, with no negative control committed and no production code changes. |

## Tasks

### T1: Add independent live status counts to Dashboard Overview

- **Objective:** Display four independent status totals that refresh on job events and reconcile after connection gaps, without changing headline metrics or recent jobs.
- **Capabilities:** React and TypeScript data fetching, dashboard UI, and Playwright tests.
- **Difficulty:** medium
- **Technology:** react
- **Session:** `dashboard-status-counts`
- **Depends on:** none
- **Files:**
  - [x] `1-Presentation/admin-dashboard/src/services/api.ts`: `ApiService.getJobStatusCount` follows `getActiveJobCount` using D5, threading the optional signal through `getJobs` to the existing request. Enforce a non-negative safe-integer `totalCount` in `parseJobsPage`, leaving valid list/active data unchanged. Keep one safe invalid-shape diagnostic, no raw request exception in the count error, and no new sink. Cancellation is not a displayed failure.
  - `1-Presentation/admin-dashboard/src/lib/useDashboardOverviewData.ts`: `useDashboardOverviewData` owns the current overview queries and state mapping unchanged, plus four independent queries keyed `['jobs', 'status-count', status]` with `retry: false`. Reuse `statFor` and expose ordered values. The one stable `subscribeToJobUpdates` callback registers job and reconnect handlers on the existing service and unregisters both; after registration reconcile immediately. Apply D2 and D6, with the count-query signal passed to `getJobStatusCount`.
  - `1-Presentation/admin-dashboard/src/services/signalr.ts`: `SignalRService.connect` returns the shared in-progress start for concurrent callers, not an early success before the connection is ready. Register one guarded `HubConnection.onreconnected` dispatcher per built connection; `onReconnected(callback: () => void): () => void` registers a local callback and returns its cleanup. Ignore obsolete connection callbacks after replacement or teardown; keep shared connection ownership, tracking behavior and SignalR's existing reconnect policy.
  - `1-Presentation/admin-dashboard/src/components/dashboard/DashboardOverview.tsx`: render hook results without owning requests or subscriptions. Insert `JobStatusCounts` after the headline grid and before `RecentJobs`; preserve existing section states, layout, controls and warnings.
  - `1-Presentation/admin-dashboard/src/components/dashboard/JobStatusCounts.tsx`: `JobStatusCounts` renders a group labelled “Job status counts”, in Pending, Assigned, EnRoute, Received order, with the headline grid classes `grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-6`. Render a shared `StatCard` per status using the D4 icons/tokens, labels and values. No clickable affordance.
  - `1-Presentation/admin-dashboard/src/components/dashboard/StatCard.tsx`: `StatCard` accepts an optional decorative icon slot in place of its initial for the new group; preserve the headline initials and existing state styles. Keep loading and error scoped to each card and render successful zero without a truthiness fallback.
  - `1-Presentation/admin-dashboard/tests/dashboard-overview.spec.ts`: `Dashboard Overview` suite extends the existing jobs route and SignalR fixture for the cases in the Test contract; special failures and delays stay test-local. For the live-event race, hold the post-subscription replacement request for one still-unpopulated card, wait until that request is observed before emitting the event, and allow for the obsolete request to be aborted. Existing assertions keep their meaning; narrow locators made ambiguous by the added cards and report each such edit.
  - `1-Presentation/admin-dashboard/tests/utils/signalr-mock.ts`: extend `mockSignalR`/`SignalRMock` with opt-in per-test handshake hold/release and forced socket close to drive reconnect. Expose observable handshake/socket milestones; keep default behavior and tracking callers unchanged. No arbitrary sleeps.
- **Commands:**
  - `kyber-weave review gates . --agent <assigned-agent> --task T1 --red`
  - `kyber-weave review gates . --agent <assigned-agent> --task T1`
- **Acceptance:**
  - Each exact status uses the existing job API and displays its own validated filtered total; no status reads depend on an unrelated response or a recent-jobs page count.
  - Four matching metric cards, correctly ordered and styled, use distinct labelled, non-interactive status icons and true zero, loading and error states.
  - Tested status updates reconcile without navigation on a normal event, with a stale in-flight response, and across both initial connection and automatic reconnect gaps; keep existing overview and shared-socket behavior and add no broadcast, entitlement, dependency or storage.

### T2: Verify the named status filters against the existing jobs API

- **Objective:** Prove that the four named filters return paginated totals from persisted jobs through the current HTTP contract (D5, D9).
- **Capabilities:** Author database-backed xUnit HTTP tests using the existing fixture.
- **Difficulty:** easy
- **Technology:** test
- **Session:** `dashboard-status-counts-wire-proof`
- **Depends on:** none; D5 is an existing HTTP contract, not produced by T1.
- **Files:**
  - `5-Test/tests/HotshotLogistics.IntegrationTests/JobControllerIntegrationTests.cs`: add `GetJobs_WithNamedStatus_ReturnsFilteredTotalAcrossPages` using `CreateOwnJobAsync`, `SetStatusAsync`, `GetPageAsync` and existing cleanup. Use only uniquely tagged, test-owned rows; register cleanup after successful creation in the helper, in line with test rules. Do not change the endpoint, fixture strategy or seeded rows.
- **Commands:**
  - `kyber-weave review gates . --agent <assigned-agent> --task T2 --red`
  - `kyber-weave review gates . --agent <assigned-agent> --task T2`
- **Acceptance:**
  - Four literal status names bind on the existing authorized jobs route; exact test-owned totals and their sum match persistence independently of page length and other writers. The tagged unfiltered result and the empty/nonempty Received cases behave as specified.
  - Record the negative-control failure and passing targeted database-backed test; a skipped test is not evidence.

## Dependency graph

T1 and T2 (independent) → independent review and source-contract verification → docs-dev closeout → conductor push/PR.

## Risks

- Counts are independent reads for fault isolation. During writes a transient sum can differ from the separately fetched headline total; one existing status event refetches all open jobs queries. Exact totals are compared after reads settle against unchanged stored data, not presented as an atomic snapshot.
- A failed realtime connection keeps the existing overview warning; initial and other successful count reads still render. Counts reconcile when a subscription succeeds or reconnects; no polling or changes to terminal connection recovery.

## Out-of-scope boundaries

- No status changes, status drill-down, other entity counts, history, trend charts, changes to headline metrics/recent jobs behavior, schema, auth, hub contracts, or new test setup.
- PR note: `2-Application/HotshotLogistics.Application/Services/JobService.cs:194-201` — deleting a Pending job emits no status event, so an open overview can retain its count until the next refresh; live deletion updates were not requested.
- PR note: `1-Presentation/admin-dashboard/src/services/api.ts` — browser-only count-request failures cannot reach centralized production telemetry without a browser reporter; a new sink, service or dependency is outside the request. The card still shows a safe error.
- PR note: dashboard verification — the existing Playwright gate intercepts HTTP; live source and signal production are independently checked with the existing database-backed tests, not a new authenticated browser-to-SQL runner.

## Verification gates

- T1 supplies RED and GREEN evidence from the named spec and host React task gates. Confirm settled sum, true zero, response isolation, current labels/visual tokens and no-reload updates, including both connection gaps.
- T2 supplies negative-control and passing evidence for the named wire filters and one-item totals through the host database-backed gate. Independent source verification covers `HotshotLogistics.IntegrationTests.JobControllerIntegrationTests`, `HotshotLogistics.Tests.Jobs.JobRepositoryTests`, and delivery after saved status changes with `HotshotLogistics.IntegrationTests.JobStatusBroadcastIntegrationTests`. The conductor assigns this with independent review; use `7-Deployment/dev-env/dev-env-up.sh` and the existing local database, then `dotnet test 5-Test/tests/HotshotLogistics.IntegrationTests/HotshotLogistics.IntegrationTests.csproj -c Release --filter 'FullyQualifiedName~HotshotLogistics.IntegrationTests.JobControllerIntegrationTests|FullyQualifiedName~HotshotLogistics.IntegrationTests.JobStatusBroadcastIntegrationTests'` and `dotnet test 5-Test/tests/HotshotLogistics.Tests/HotshotLogistics.Tests.csproj -c Release --filter 'FullyQualifiedName~HotshotLogistics.Tests.Jobs.JobRepositoryTests'`. Record actual passed counts; a skip is not proof.
- Run governed docs validation and drift checks on the worktree. The review council runs the applicable full dashboard gates.

## Review

Independent code reviewer applies the `code-review` skill to the accumulated change, including the request trace, shared card compatibility and existing API/SignalR contracts. Conductor resolves findings before delivery.

## docs-dev closeout

Harvest the Overview section into the admin-dashboard architecture, reconcile any changed documentation, run `kyber-weave docs standards migrate` for the legacy standards warnings, rerun docs checks, and archive with implementation references. After delivery gates, conductor pushes `copilot/feat/dashboard-job-status-counts` and opens the PR against `main`.

## Completion checklist

- [x] T1 — Add independent live status counts to Dashboard Overview
- [x] T2 — Verify the named status filters against the existing jobs API

## Completion summary

T1 was integrated as `77475d6ea8a7bf600ae94065d7373a89eaa19301`; its task gate passed 97/97 checks. T2 was integrated as `235485b31666c96eb7d590de891e0bad7791e506`; its database-backed gate passed 9/9 tests. The implementation and canonical architecture evidence together verify all acceptance criteria: four persisted totals (including zero), independent states, placement and visual parity, no-reload refresh after events, and reconciliation after subscription and reconnect. `NOT VERIFIED: authenticated browser-to-SQL live-environment run — not required by the task gates and no environment observation was performed here; the targeted Playwright and real-database HTTP contracts provide the prescribed automated evidence.`

## Closeout mapping

Every durable decision and the declared Design harvest are mapped below. Canonical documentation is under `6-Docs/`; no new ADR is warranted.

| ID | Destination | Durable content migrated | Status |
|---|---|---|---|
| D1 | [Admin dashboard architecture — Error handling](../../admin-dashboard/architecture.md#error-handling) | Independent exact-status jobs-page totals; one-item pages; successful zero remains numeric | Migrated. no ADR — ADR waiver: reuses the existing API contract |
| D2 | [Admin dashboard architecture — Architecture](../../admin-dashboard/architecture.md#architecture) | Job-event refresh plus initial-subscription and reconnect reconciliation | Migrated. no ADR — ADR waiver: refines established SignalR and query-client behavior |
| D3 | [Admin dashboard architecture — Overview](../../admin-dashboard/architecture.md#overview) and [Components and interfaces](../../admin-dashboard/architecture.md#components-and-interfaces) | Four-card group placement and reuse of shared metric presentation | Migrated. no ADR — ADR waiver: presentation composition |
| D4 | [Admin dashboard architecture — Overview](../../admin-dashboard/architecture.md#overview) | Pending, Assigned, EnRoute, and Received are distinguishable status cards | Migrated. no ADR — ADR waiver: design-system token selection, not a lasting constraint |
| D5 | [Admin dashboard architecture — Error handling](../../admin-dashboard/architecture.md#error-handling) | Exact request contract, validated safe `totalCount`, independent safe error state | Migrated. no ADR — ADR waiver: existing API consumed as documented |
| D6 | [Admin dashboard architecture — Architecture](../../admin-dashboard/architecture.md#architecture) | Refresh cancellation and invalidation behavior prevents stale in-flight totals from winning | Migrated. no ADR — ADR waiver: query coordination implementation detail |
| D7 | [Admin dashboard architecture — Components and interfaces](../../admin-dashboard/architecture.md#components-and-interfaces) | Overview data ownership and separate rendering responsibilities | Migrated. no ADR — ADR waiver: applies the existing React responsibility standard |
| D8 | [Admin dashboard architecture — Error handling](../../admin-dashboard/architecture.md#error-handling) | Safe card errors remain the user-visible failure contract; no production browser telemetry sink is introduced | Migrated. no ADR — ADR waiver: implementation scope, not architecture |
| D9 | [Admin dashboard architecture — Testing strategy](../../admin-dashboard/architecture.md#testing-strategy) | Real HTTP/database coverage verifies all four literal persisted filters; browser requests omit the test-only tag | Migrated. no ADR — ADR waiver: verifies an existing wire contract |
| AP1 | [Plans index](../../plans/README.md) | Autonomous approval provenance is retained with this plan's execution record | Documentation waiver — the approval is historical plan evidence with no product invariant; no ADR |
| admin-dashboard | [Admin dashboard architecture — Overview](../../admin-dashboard/architecture.md#overview) | Declared design harvest for independent live status totals | Migrated. no ADR — ADR waiver: the change refines existing dashboard behavior |

## Design harvest documentation impact

| Harvest item | Component | Documentation impact | Impact components | Last reviewed | Status |
|---|---|---|---|---|---|
| Overview: independent status totals, event refresh, and connection-gap reconciliation | admin-dashboard | updated [architecture](../../admin-dashboard/architecture.md) Overview, Architecture, Error handling, and Testing strategy sections | admin-dashboard | 2026-11-28 | archived |
