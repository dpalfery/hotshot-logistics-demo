---
id: catalog
title: Component and owner catalog
doc-type: reference
status: draft
owner: 'unassigned'
last-reviewed: 2026-11-29
---

# Component and owner catalog

This table is the **authoritative vocabulary** for the `component` and `owner`
frontmatter keys. A document naming a component with no row here fails
`KW-DOC-SPEC-004`. The check exists so that components cannot be invented one
document at a time until nobody can say how many there are.

This catalog lists the platform's independently runnable products and tools, not
every solution project or implementation layer. The current runnable components
are the admin dashboard, API, and DbSetup CLI; internal libraries and test
projects belong to those components and are not separate catalog entries.

Add a row when a new independently runnable component is introduced and
documented. Keep the catalog aligned with the [project overview](project-overview.md)
instead of mirroring the repository's folder structure.

| Component | Type | Source root | Overview | Detailed documentation | Owner | Last reviewed | Status |
|---|---|---|---|---|---|---|---|
| admin-dashboard | Service | `1-Presentation/admin-dashboard` | Next.js admin UI for jobs, drivers, tracking, and billing, with [live job status counts](admin-dashboard/architecture.md#overview-job-status-cards) on the overview. | [architecture](admin-dashboard/architecture.md), [onboarding](admin-dashboard/onboarding.md) | unassigned | 2026-11-29 | current |
| Api | Service | `1-Presentation/HotshotLogistics.Api` | ASP.NET Core HTTP and SignalR edge for the platform, including the [job status summary](api/architecture.md#job-status-summary) and [live summary updates](api/architecture.md#job-status-summary-updates). | [architecture](api/architecture.md), [onboarding](api/onboarding.md) | unassigned | 2026-11-29 | current |
| DbSetup | Tool | `7-Deployment/DbSetup` | Console tool that provisions the SQL Server database, login, and application user. | [architecture](dbsetup/architecture.md), [onboarding](dbsetup/onboarding.md) | unassigned | 2026-11-09 | current |

## How the columns are read

Only **Component** (index 1) and **Owner** (index 6) are parsed, counting the empty
cell produced by the leading pipe. The other columns are for human readers and may
be reworded freely. Moving either parsed column requires a matching
`ontology.catalog` override in `.kyber-weave/kyber-weave.yml`.
