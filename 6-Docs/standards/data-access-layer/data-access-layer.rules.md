---
id: standards/data-access-layer/rules
title: data-access-layer rules
doc-type: rule
status: draft
owner: unassigned
last-reviewed: 2026-11-28
technology: data-access-layer
---

# data-access-layer rules

## Approved schema

- Never apply a migration to a shared database, and never rewrite a connection string
  against one. A task that needs that is reported as an open item; the task's own tests may
  use whatever database the test standard prescribes.
- Before writing repository or migration code, confirm the approved schema: column names,
  data types, nullability, keys and indexes. A script that would diverge from it is not
  applied; finish the rest and report the divergence with the corrected DDL.
- The shared contract with the schema owner and with application code is one table
  definition: table name, columns, types, nullability and key/index declarations.

## Interfaces

- Deliver `IRepository<T>` implementations that satisfy the interfaces in the Contracts
  project this standard names.

## Statements and rows (DAL-001 to DAL-003)

- **DAL-001 Parameterized.** Every value enters SQL as a named `@parameter` on the `SqlCommand`,
  including in a migration. A value is never concatenated or interpolated into statement text,
  even an integer.
- **DAL-002 Constant statement text.** Statement text is built only from constants the repository
  owns: a `const string` query, the `EntityColumns` column lists, and the table and key names
  `BaseRepository<T>` is given. A dynamic filter appends fixed fragments, each with its parameter,
  as `JobRepository.BuildWhereClause` does. Caller text never becomes SQL, and a runtime
  identifier comes from an allow-list.
- **DAL-003 Named fields.** Read a row by column name (`reader.GetOrdinal("Column")`) into a typed
  row or DTO, never by position. A migration's single-column helper query is the exception.
