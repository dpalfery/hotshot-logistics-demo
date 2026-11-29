# AGENTS.md

## Project Overview
**bolt-hotshot-logistics** - A comprehensive cloud-native logistics platform designed to modernize hotshot delivery operations through automated, real-time technology.

## Non-negotiable rules

`AGENTS.md` files are mandatory. Read this file before work anywhere in the repo, and read the nearest scoped `AGENTS.md` before editing in that subtree.

- Do not create infrastructure, deployment assets, dependencies, cross-cutting concerns, or governed docs under `6-Docs/` without user approval — except plans, specs, and todos written by `architect` or `product-owner` under **<plan-index>**, **<specification-index>**, and **<todo-index>** via the conductor workflow. Ask before architectural decisions and present trade-offs.
- Do not introduce stubs or workarounds without explicit approval; fix the root cause.
- **Absolute secrets ban (non-overridable):** Never place any secret, token, password, API key, connection string, or private key anywhere in the repository working tree (tracked, untracked, or gitignored). Use process env vars, OS keychain, Azure Key Vault, GitHub Actions secrets, or .NET user secrets outside the tree. If a secret is found in the tree, stop, remove it, rotate it, and clean the working tree before continuing. Redact secrets and PII from logs and prompts.
- Azure CLI reads (no approved subscription allowlist), Azure writes, local `terraform apply` / `terraform destroy`, direct Docker builds, and ACR pushes are forbidden. Terraform under `7-Deployment/` is the only IaC (never Pulumi, Bicep, or Ansible).
- Fix issues within task scope, including defects caused by the change. Record unrelated findings via the todo workflow; do not expand scope without approval.
- Do not create files or folders at repository root except `.agent_scratchpad/` (git-ignored transient notes). Scripts/deployment belong in `7-Deployment/`; canonical docs belong in `6-Docs/` (never scratch or ignored files).
- Read [security directives](6-Docs/security.md) when a task touches security.

## Local verification environment

DB-backed tests need SQL Server (`7-Deployment/dev-env/dev-env-up.sh`; `dev-env-down.sh` stops it); the dashboard builds with `npm ci && npm run build`. See [Test coding standard](6-Docs/standards/test/test.standards.md) and [DbSetup onboarding](6-Docs/dbsetup/onboarding.md).

<!-- CODEGRAPH_START -->
## CodeGraph

In repositories indexed by CodeGraph (a `.codegraph/` directory exists at the repo root), reach for it BEFORE grep/find or reading files when you need to understand or locate code:

- **MCP tool** (when available): `codegraph_explore` answers most code questions in one call — the relevant symbols' verbatim source plus the call paths between them, including dynamic-dispatch hops grep can't follow. Name a file or symbol in the query to read its current line-numbered source. If it's listed but deferred, load it by name via tool search.
- **Shell** (always works): `codegraph explore "<symbol names or question>"` prints the same output.

If there is no `.codegraph/` directory, skip CodeGraph entirely — indexing is the user's decision.
<!-- CODEGRAPH_END -->

## Documentation tools (kw-docs)

When the `kw-docs` MCP server is available, use it before reading files by hand:

- Ask `docs_answer_question_from_repo_documentation` before opening a document under `6-Docs/` or an `AGENTS.md`: how something works or runs, a rule, or a plan's format and lifecycle. Open the whole file only when the answer names it and you need more than it returned.
- Before writing code in a technology, call `docs_get_coding_standard_for_technology` instead of reading the standards files.
- Before changing a class, endpoint or hub, call `docs_find_documents_citing_code_symbol` to find the documents to update.
- To find every caller or writer of something, such as every place a job's status changes, use `codegraph_explore` rather than repeated text searches.
- Check documentation changes with `docs_validate_governed_document_schema` and `docs_detect_drift_between_documents_and_code`, and archive a finished plan with `docs_archive_plan_after_closeout_is_complete`. The `kyber-weave docs` commands are the shell fallback.

<!-- KYBER_WEAVE_CONFIG_REG_START -->
## Repository Configuration & Paths Registry (Config Reg)

Agents and skills look up the following properties to find the documentation and
references that belong to this repository.

- **<docs-root>**: `6-Docs`
- **<documentation-index>**: `6-Docs/README.md`
- **<documentation-ontology>**: `6-Docs/documentation-ontology.md`
- **<component-catalog>**: `6-Docs/catalog.md`
- **<standards-root>**: `6-Docs/standards`
- **<azure-coding-standard>**: `6-Docs/standards/azure/azure.standards.md`
- **<csharp-coding-standard>**: `6-Docs/standards/csharp/csharp.standards.md`
- **<data-access-layer-coding-standard>**: `6-Docs/standards/data-access-layer/data-access-layer.standards.md`
- **<github-actions-coding-standard>**: `6-Docs/standards/github-actions/github-actions.standards.md`
- **<react-coding-standard>**: `6-Docs/standards/react/react.standards.md`
- **<sql-coding-standard>**: `6-Docs/standards/sql/sql.standards.md`
- **<test-coding-standard>**: `6-Docs/standards/test/test.standards.md`
- **<plan-index>**: `6-Docs/plans/README.md`
- **<specification-index>**: `6-Docs/specs/README.md`
- **<todo-index>**: `6-Docs/todo/README.md`
- **<adr-index>**: `6-Docs/adr/README.md`
- **<rules-index>**: `6-Docs/rules/README.md`
- **<reference-index>**: `6-Docs/reference/README.md`
- **<onboarding>**: `done`

Skills and other portable instruction files SHALL reference these paths by the
property name above — "the path declared as **<component-catalog>**
in the repository root `AGENTS.md`" — rather than embedding a relative link that
traverses out of the skill's own directory. A skill written that way stays correct
when this repository moves something; only this registry has to change.

Generated by `kyber-weave docs init` from `.kyber-weave/kyber-weave.yml`. Edit that
file rather than this block: everything between the markers is rewritten on the next
run. The configuration is the authority when the two disagree: follow it, and have
`docs init` regenerate this block, rather than stopping a run over the difference.
<!-- KYBER_WEAVE_CONFIG_REG_END -->
