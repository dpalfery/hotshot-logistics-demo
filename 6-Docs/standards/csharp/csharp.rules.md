---
id: standards/csharp/rules
title: csharp rules
doc-type: rule
status: draft
owner: unassigned
last-reviewed: 2026-11-28
technology: csharp
---

# csharp rules

## Scope

- A repository, SQL or migration change is written to the `data-access-layer` standard,
  not to this one. When a task needs a schema change it does not name, finish the C# part
  and report the need as an open item, naming the table and columns.

## HTTP endpoints

- A new route must not shadow an existing one. A literal segment beside a parameter route
  (`jobs/{id}`) needs a constrained parameter (`{id:int}`, `{id:guid}`) or a distinct path, and a
  routing test proving both routes still resolve to the right action.
- A change to a shared response contract (a type more than one client reads) is called out in
  the plan's design and keeps every existing consumer working; narrowing it is a breaking change.

## Design and code (CS-001 to CS-020)

An id in brackets names the analyzer that enforces the rule (`analyzers/rules.globalconfig`). Until
the code is clean of a rule, `analyzers/ratchet.globalconfig` holds its analyzer at suggestion; new
code follows the rule anyway.

- **CS-001 One source per literal fact.** A path, route, status word, header, role, policy name,
  table or column name, configuration key or meaningful number is a `const`, `enum` or `nameof()`
  in one place. Code that matches the fact uses that source, never a re-typed string.
- **CS-002 One responsibility.** One reason to change per class and per method; split a class that
  does two jobs. Guard clauses return or throw early instead of nesting. [CA1502, CA1506]
- **CS-003 Encapsulated and immutable.** `private` fields, `init` properties, records for values,
  `IReadOnly*` collections exposed and no public collection setter. [CA2227]
- **CS-004 Null-safe.** Check with `is null` / `is not null`; guard public arguments with
  `ArgumentNullException.ThrowIfNull`. [CA1062, not applied to test code] The null-forgiving `!`
  is not used in new code; review enforces that.
- **CS-005 Catch discipline.** No empty `catch`. Catch named types; catch bare `Exception` only to
  log and rethrow with `throw;`, never `throw ex;`. [CA1031]
- **CS-006 Open/closed, substitutable.** New behaviour is a new implementation of an interface, not
  another branch in a `switch` over kinds. An implementation honours its interface: no
  `NotImplementedException` or `NotSupportedException` stubs.
- **CS-007 Small interfaces, composition.** Role-sized interfaces, so no class implements a member
  it does not use. Share behaviour by injecting a helper, not through a base class.
  The existing bases, `ApiControllerBase` for controllers and `BaseRepository<T>` for
  repositories, are the sanctioned exceptions.
- **CS-008 Explicit comparison and culture.** Every string comparison method names its
  `StringComparison` and every dictionary or set keyed by string names its `StringComparer`;
  casing and formatting name their culture. `==` on strings is ordinal and stays allowed. Build
  strings in a loop with `StringBuilder`. [CA1304, CA1305, CA1307, CA1309, CA1310, CA1311] The
  analyzers cover method calls and formatting; the collection and `StringBuilder` clauses are
  review-only.
- **CS-009 No primitive obsession.** A new domain identifier or value (a tracking number, a money
  amount, a distance) is a `readonly record struct` or value object in
  `HotshotLogistics.Domain/ValueObjects`, not a raw `string`, `decimal` or `int`.
- **CS-010 No boolean flag arguments.** A `bool` parameter that switches behaviour becomes an
  `enum` or two methods.
- **CS-011 Disposal.** Wrap every `IDisposable` and `IAsyncDisposable` you create in a `using`
  declaration. A type that owns a disposable field is itself disposable. The container disposes
  what it created. [CA1001, CA1063]
- **CS-012 Async all the way.** No `.Result`, `.Wait()` or `GetAwaiter().GetResult()` outside
  `Main`, and no `async void`. Every async I/O method takes a `CancellationToken` and passes it on.
- **CS-013 Collections.** Return `[]`, never `null`. Enumerate an `IEnumerable<T>` once,
  materializing it when it is read twice. Break a dense LINQ chain into named variables.
- **CS-014 Closed vocabularies.** A fixed set of words (job status, role, policy) is an `enum` or
  one constants class, parsed fail-closed at the entry point: an unknown value is rejected, never
  mapped to a default.
- **CS-015 Deliberate lifetimes.** Every registration's lifetime is a choice. A singleton never
  captures a scoped or transient service. No `GetService` outside a composition root.
- **CS-016 Typed configuration.** No URL, timeout or path hard-coded in logic. Settings bind
  through the Options pattern into a typed, validated class, as the standard's Configuration
  section describes.
- **CS-017 Long-lived HTTP handlers.** Never `new HttpClient()`. Outbound HTTP is a typed client
  from `IHttpClientFactory`, registered with `AddOutboundResilience()`.
- **CS-018 No dead code, no duplication.** Delete commented-out code and unused members, and
  extract logic the second time it is written.
- **CS-019 Shared state.** No mutable static state. Shared state is immutable or guarded.
- **CS-020 Logging.** Log through `ILogger<T>` with message templates and structured properties,
  never string interpolation, under the standard's "Security and data handling" section.
