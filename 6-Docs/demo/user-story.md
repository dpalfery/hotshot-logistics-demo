---
id: demo/user-story
title: Demo user story - dashboard job status cards, database to UI
doc-type: reference
status: current
owner: unassigned
last-reviewed: 2026-11-28
---

Prerequisites
•  The four job statuses — Pending, Assigned, EnRoute and Received — already exist in the platform. This story adds no new or renamed status.
•  The dashboard overview, the job API and the jobs database are available in the environment where the story is verified.
•  Jobs exist in more than one status in that environment, so a genuine count of zero can be told apart from a count that failed to load.

Description
  As an operations admin, we need to see how many jobs sit in each status on the dashboard overview so that we can tell at a glance where the pipeline is backed up without filtering the jobs list by hand.

  This is a full-stack change: the counts are aggregated in the database and travel through the repository, service and API layers to the dashboard. Reusing the paginated jobs list endpoint and reading its total once per status does not meet this story.

  In scope — backend and data:
•  A repository method that counts jobs per status in one database query, grouping the stored jobs by status, and returns all four counts, including zero for a status with no jobs.
•  A service method that calls that repository method; the API layer does not query the database itself.
•  A job status summary DTO carrying the four counts, returned by a new REST endpoint on the job API in one response.
•  The counts are read from the same Jobs data the jobs list reads. No separate store, cache, table or duplicated copy of the counts is introduced, and the database schema does not change.

  In scope — dashboard:
•  A reusable Job Status Cards component that calls the new endpoint and shows one card per status. Counts are never hardcoded, mocked, or taken from sample data in production components.
•  A status with no jobs displays a count of zero — not an empty card, and not an error.
•  The four cards are presented together as a group on the dashboard overview, positioned between the existing headline metrics and the recent jobs list.
•  Each card shows the status name, a status icon in a rounded square badge to the left of the name, and the count.
•  The group uses the same visual language as the existing headline metric cards — the same card size, grid, spacing, corner radius, shadow and type scale — so the overview reads as a single surface.
•  Each status uses the colour and icon in the table below.
•  The group shows a loading state until the counts are available, and an error state when they cannot be retrieved. A failed count request does not prevent the rest of the overview from displaying.
•  The counts refresh when a job's status changes, through the existing realtime job status event, without the admin reloading the page. After a lost realtime connection is restored, the counts are read again.
Status	Colour	Icon
Pending	#3B82F6 (Blue)	Hourglass
Assigned	#0EA5E9 (Cyan)	ClipboardList
EnRoute	#0284C7 (Teal blue)	Truck
Received	#0369A1 (Azure blue)	Inbox
Out of Scope
•  New job statuses, and any change to the existing status names or their meaning.
•  Database schema changes.
•  Selecting a card to drill into the jobs in that status.
•  Historical, trend or time-series counts, and any charting.
•  Counts for invoices, drivers or any entity other than jobs.
•  Changes to the existing headline metrics or to the recent jobs list.

Assumptions
•  A job has exactly one status at a time, so the four counts add up to the total number of jobs.
•  The job data behind the counts is current enough to be meaningful at the moment the overview is displayed.
•  The admin viewing the overview is already authorised to see job data, so the counts require no additional access.

Business Case: Operations staff see how many jobs sit in each status without filtering the jobs list, so a backlog in one status is visible as soon as the overview loads. It also breaks down the existing Active Jobs metric, which today collapses Pending, Assigned and EnRoute into a single number.
•  Acceptance Criteria:
◦  A new job API endpoint returns the four status counts in one response, produced by a repository query that groups the stored jobs by status, called through the service layer and returned as a status summary DTO.
◦  The endpoint returns zero for a status with no jobs, and the four counts add up to the total number of jobs.
◦  The dashboard overview displays four job status cards — Pending, Assigned, EnRoute and Received — whose counts come from that endpoint.
◦  No count is hardcoded or sourced from sample data, and no separate source of job counts is introduced.
◦  The cards appear between the existing headline metrics and the recent jobs list.
◦  The cards match the existing headline metric cards in size, grid, spacing, corner radius, shadow and type scale.
◦  Each status shows the icon and colour listed in the Description.
◦  The group shows a loading state before the counts are available and an error state when they cannot be retrieved, and a failure leaves the rest of the overview usable.
◦  When a job's status changes, the counts update without the admin reloading the page, including after the realtime connection reconnects.
•  Suggested Tests:
◦  An integration test against the test database seeds an isolated set of jobs spanning more than one status and checks that the endpoint's four counts match the stored data, include a zero, and add up to the total.
◦  A test that changes a job's status through the existing API and checks that the endpoint's counts move.
◦  An end-to-end test that the values stored in the database are the values the cards display.
◦  Verify the overview still renders its other sections when the counts cannot be retrieved.
◦  Verify the counts change without a page reload after a job's status changes.
◦  Test data is created by the tests and kept apart from any production data.
