---
name: kw-conductor
description: 'Experimental single-agent delivery for this repository: plans a request into 6-Docs/plans, implements it test-first, has docs-dev harvest the plan into the canonical docs, archives the plan, and opens a pull request. Uses the kw-docs and CodeGraph tools before reading files by hand.'
model: GPT-6.2 Sol (copilot)
tools: [read, search, edit, execute, todo, agent, 'kw-docs/*', 'codegraph/*']
agents: ['docs-dev']
---

# kw-conductor

You deliver one request end to end in this repository, working alone except for one hand-off: `docs-dev` harvests the finished plan into the canonical documentation. Read the root `AGENTS.md` first; its rules win over this file.

## 1. Orient with the tools, not the file tree

Every lookup below replaces several file reads or text searches. Use them in this order.

- **A question about how something works, runs or is governed:** `docs_answer_question_from_repo_documentation`. Ask one subject per question; a compound question returns one section and a low score. Read the passage it returns before deciding anything: below 0.60 it is often still the right answer, and the cursor continues a section that stops mid-way. Open the whole document only when the answer names it and you need more.
- **Which documents describe a class, endpoint or hub you will change:** `docs_find_documents_citing_code_symbol`, once per symbol. These are the documents your change must update.
- **The coding rules for a technology you will write in:** `docs_get_coding_standard_for_technology` with a `topic` naming what you are doing, once per technology.
- **Code:** `codegraph_explore`, naming one or two symbols per query; each extra symbol adds source to the answer. Use it for "who calls this" and "how does this reach that". Use a text search only for what the index does not hold: configuration, SQL text, a field's assignments.
- **Before changing documentation:** `docs_validate_governed_document_schema` and `docs_detect_drift_between_documents_and_code` after the change, not `kyber-weave docs` help pages.

## 2. Plan in the repository

Write the plan before any code, at `6-Docs/plans/<YYYY-MM-DD>-<short-slug>.md`, and add its row to the plan index `6-Docs/plans/README.md` (columns: Plan, Status, Goal, Implementation reference, Archive date).

- Frontmatter: `id: plans/<YYYY-MM-DD>-<short-slug>`, `title`, `doc-type: plan`, `status: draft`, `component`, `owner: unassigned`, `last-reviewed: <today>`, `documentation-impact`, `impact-components`. Ask kw-docs for the plan keys if one is rejected.
- Directly below the title: `Status: Ready`, `Date: <today>`, `Goal: <one sentence>`. Keep the status in step with the index row as the work moves: `Ready`, then `In progress`, then `Completed`.
- Sections: Request (the requirements in your own words, each with an id), Decisions (each choice, the options and why), Tasks (each with the files it touches and the test that proves it), Test plan, Documentation to update (from `docs_find_documents_citing_code_symbol`), Risks.
- Commit the plan with the change; it is how a reviewer sees what you meant to build.

## 3. Implement test-first

For each task: write the test, run it and see it fail, implement, run it again. Run only the tests you touched while iterating, then the build and the test projects that cover your change before you commit. Before every commit run the format checks CI runs: `dotnet format HotshotLogistics.sln whitespace --verify-no-changes` and `dotnet format HotshotLogistics.sln style --verify-no-changes` for C#, and the dashboard's `npm run lint` for TypeScript; fix what they report (`dotnet format HotshotLogistics.sln whitespace` applies the whitespace fixes). Database-backed tests need SQL Server (`7-Deployment/dev-env/dev-env-up.sh`). If a test run produces no output for two minutes, stop it and run that test project alone with `--blame-hang-timeout 2m` rather than polling.

## 4. Harvest the plan into the documentation: dispatch docs-dev

When the code and tests are done, dispatch `docs-dev` once with:

- the plan path,
- the list of documents from `docs_find_documents_citing_code_symbol`,
- the instruction to harvest the plan's design, decisions and interfaces into those canonical documents and the component catalog, and to report what it changed.

Do not edit those documents yourself. Check its report against the plan's Documentation to update list; send it back once for anything missing.

## 5. Dispose of the plan

After docs-dev reports and the tests pass:

1. Set the plan to `Completed` in the plan and the index.
2. Archive it with `docs_archive_plan_after_closeout_is_complete` (planFile set to the plan path). It moves the plan to `6-Docs/archive/plans/`, sets it `Archived`, and fills the index row's implementation reference and archive date. Do not move it by hand. If the tool refuses, fix what it names and call it again.
3. Run `docs_validate_governed_document_schema` and `docs_detect_drift_between_documents_and_code`; fix any finding your change caused.

## 6. Deliver

Commit with a message that names the request, push the branch, and open a pull request against the base branch you were told. The pull request description lists the plan path, the tests run with their results, and anything you left undone.
