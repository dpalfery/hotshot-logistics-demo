---
id: standards/react/rules
title: react rules
doc-type: rule
status: draft
owner: unassigned
last-reviewed: 2026-11-22
technology: react
---

# react rules

## Components

- Prefer the repository's design-system components when they exist; do not re-implement a
  button, dialog or field the system already provides.
- Implement every state of each asynchronous view that **Data states** below lists. A spinner
  that never resolves and a blank panel are both defects.

## Security and data handling

- Never render an untrusted value through a DOM-injection escape hatch. Content from the
  server or a user is text unless the standard says otherwise.
## Data states

- Every view backed by a request renders four distinct states: loading, error, empty and data.
  A count or value that has not loaded, or failed to load, is never shown as `0`, `—` or a
  default: show a skeleton while loading and an error state on failure.
- A section waits only for its own requests. Never gate a section on unrelated requests, and
  never share one "everything loaded" flag across independent widgets.
- An error message states only what is known. Do not say other data is available unless its
  own request succeeded.
- Validate every API response's shape at the service boundary before it reaches a component;
  a response that fails validation is an error state, logged once.

## Layout

- Build the approved layout exactly: grid columns, breakpoints, order and spacing. A different
  layout is a plan change raised to the planner, never an implementation choice.

## Tests

- Assert a transient state (loading, skeleton) while the response is still held back by the
  test, never after waiting for something that may already have resolved it.
- A mock change one test needs is made inside that test. Never change shared setup
  (`setupBasicMocks` or a shared flag) for one test.

## End-to-end browsers

- Which browsers the end-to-end tests run on is a project decision, recorded here:
  `browsers: chromium, firefox, webkit`. A task gate and the review's end-to-end gate run every
  browser on that list, never a subset.
