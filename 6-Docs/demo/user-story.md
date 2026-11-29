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

  The counts are a platform capability, not only a dashboard view: other clients use them too, and they travel from the stored job data to the dashboard.

  In scope — the platform:
•  Other clients, such as reporting and the driver app, can get the job counts by status from the platform's API in a single request, without the dashboard. The summary is part of the documented job API contract.
•  The four counts always describe the same moment, so they add up to the total number of jobs at that moment. Counts taken by separate requests at different times do not meet this.
•  Getting the summary returns only the counts, never job records, and the response is the same size however many jobs there are.
•  When a job's status changes, the platform sends the updated counts to every open dashboard. The dashboard does not re-request them on each change; it reads them again only after a lost connection to the platform comes back.
•  The counts come from the same stored job data the jobs list reads. No separate or duplicated source of job counts is introduced.

  In scope — the dashboard:
•  A count for each of the four job statuses, reflecting the stored job data. Counts are never hardcoded, mocked, or taken from sample data in production components.
•  A status with no jobs displays a count of zero — not an empty card, and not an error.
•  The four counts are presented together as a group on the dashboard overview, positioned between the existing headline metrics and the recent jobs list.
•  Each card shows the status name, a status icon in a rounded square badge to the left of the name, and the count.
•  The group uses the same visual language as the existing headline metric cards — the same card size, spacing, corner radius, shadow and type scale — so the overview reads as a single surface.
•  Each status uses the colour and icon in the table below.
•  The group shows a loading state until the counts are available, and an error state when they cannot be retrieved. Unavailable counts do not prevent the rest of the overview from displaying.
Status	Colour	Icon
Pending	#3B82F6 (Blue)	Hourglass
Assigned	#0EA5E9 (Cyan)	ClipboardList
EnRoute	#0284C7 (Teal blue)	Truck
Received	#0369A1 (Azure blue)	Inbox
Out of Scope
•  New job statuses, and any change to the existing status names or their meaning.
•  Selecting a card to drill into the jobs in that status.
•  Historical, trend or time-series counts, and any charting.
•  Counts for invoices, drivers or any entity other than jobs.
•  Changes to the existing headline metrics or to the recent jobs list.

Assumptions
•  A job has exactly one status at a time, so the four counts add up to the total number of jobs.
•  The job data behind the counts is current enough to be meaningful at the moment the overview is displayed.
•  The admin viewing the overview, and any client using the summary, is already authorised to see job data, so the counts require no additional access.

Business Case: Operations staff see how many jobs sit in each status without filtering the jobs list, so a backlog in one status is visible as soon as the overview loads, and other clients get the same numbers from the platform. It also breaks down the existing Active Jobs metric, which today collapses Pending, Assigned and EnRoute into a single number.
•  Acceptance Criteria:
◦  A client other than the dashboard gets all four job status counts from the platform's API in a single request, and the summary is in the documented job API contract.
◦  The four counts describe one moment and add up to the total number of jobs; a status with no jobs is zero.
◦  The summary returns counts only, never job records, and its response is the same size however many jobs there are.
◦  The dashboard overview displays four job status cards — Pending, Assigned, EnRoute and Received — showing those counts.
◦  No count is hardcoded or sourced from sample data, and no separate source of job counts is introduced.
◦  The cards appear between the existing headline metrics and the recent jobs list.
◦  The cards match the existing headline metric cards in size, spacing, corner radius, shadow and type scale.
◦  Each status shows the icon and colour listed in the Description.
◦  The group shows a loading state before the counts are available and an error state when they cannot be retrieved, and a failure leaves the rest of the overview usable.
◦  When a job's status changes, the platform sends the updated counts and every open dashboard shows them without reloading the page; after a lost connection comes back, the dashboard reads them again.
•  Suggested Tests:
◦  Against a known set of jobs stored in the test database, spanning more than one status, verify the counts the API returns match the stored data, include a zero, and add up to the total.
◦  Verify the counts the cards display are the counts stored in the database.
◦  Change a job's status and verify the API's counts and the open dashboard's cards both move, without a page reload.
◦  Verify the overview still renders its other sections when the counts cannot be retrieved.
◦  Test data is created by the tests and kept apart from any production data.
