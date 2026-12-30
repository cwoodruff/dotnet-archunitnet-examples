# Microservices Architecture Tests — .NET 10 + xUnit v3 + ArchUnitNET

A reference solution showing how to enforce microservice architecture rules as
ordinary unit tests.

Rules are derived from Microsoft's
[.NET microservices architecture guidance](https://learn.microsoft.com/dotnet/architecture/microservices/architect-microservice-container-applications/microservices-architecture):
services are autonomous, independently deployable, own their own data, and
interact only through explicit contracts.

| | |
|---|---|
| .NET | 10.0 |
| Test framework | xUnit v3 (`xunit.v3` 4.0.2, Microsoft.Testing.Platform) |
| Architecture library | `TngTech.ArchUnitNET` 0.13.4 (Apache 2.0) |
| Tests | 53 — all passing in ~0.2s after load |
| Services | 2 runnable ASP.NET services (Ordering, Catalog) with 10 endpoints |

---

## Quick start

```bash
dotnet build -c Debug
dotnet test  -c Debug --no-build          # 53 architecture tests

# run the services (separate terminals)
ASPNETCORE_URLS=http://localhost:5181 dotnet run --project src/Services/Ordering/Acme.Ordering.Api
ASPNETCORE_URLS=http://localhost:5182 dotnet run --project src/Services/Catalog/Acme.Catalog.Api
```

Both services use EF Core's in-memory provider, so they start with no database
and no configuration. Catalog seeds three items at startup.

### Endpoints

**Ordering** — `http://localhost:5181`

| Method | Route | Behaviour |
|---|---|---|
| POST | `/orders` | Place an order. Duplicate SKUs in one request merge quantities. 400 on blank reference, 409 on empty lines |
| GET | `/orders?status=` | List, newest first, optional status filter |
| GET | `/orders/{id}` | Fetch one, 404 if absent |
| POST | `/orders/{id}/confirm` | Placed → Confirmed. 409 if already confirmed or empty |
| POST | `/orders/{id}/cancel` | 409 once confirmed |
| GET | `/health`, `/openapi/v1.json` | Health probe and OpenAPI document |

**Catalog** — `http://localhost:5182`

| Method | Route | Behaviour |
|---|---|---|
| POST | `/catalog/items` | Add an item. SKU normalised to upper case; 409 on duplicate, 400 on invalid |
| GET | `/catalog/items?availableOnly=` | List by SKU, optionally only in-stock and not discontinued |
| GET | `/catalog/items/{id}` | Fetch one, 404 if absent |
| POST | `/catalog/items/{id}/reprice` | Change price; 409 if discontinued |
| POST | `/catalog/items/{id}/stock` | Apply a delta; 409 if it would go negative |
| GET | `/health`, `/openapi/v1.json` | Health probe and OpenAPI document |

Every state change publishes an integration event through `IIntegrationEventPublisher`.
The shipped implementation logs them; swapping it for Service Bus is a one-line
change in Infrastructure and no change anywhere else.

> **Always `-c Debug`.** ArchUnitNET analyses compiled IL. A Release build can
> optimise away the very dependencies these rules exist to catch, so rules would
> pass for the wrong reason.

---

## Two things the architecture rules forced

Both of these are design consequences of the rules, not stylistic choices — and
both are the point of the exercise.

### Persistence registration lives in Infrastructure

Rule D2 forbids the Api layer from referencing a persistence SDK. A conventional
`builder.Services.AddDbContext<OrderingDbContext>(...)` in `Program` would
therefore **fail the build**. Instead Infrastructure exposes:

```csharp
builder.Services.AddOrderingInfrastructure("ordering");   // Api sees no EF type
```

The composition root wires the service without ever naming EF Core. That keeps
the rule strict instead of carving out an exception for startup code.

### The composition root is an explicit class, not top-level statements

Top-level statements compile into the **global namespace**. Every rule here is
namespace-scoped, so a `Program.cs` using them would place the single most
security- and dependency-sensitive file in the repository outside the reach of
every rule — and nothing would report it.

Both services therefore declare `public static class Program` inside
`Acme.<Service>.Api`. That brings startup under the same rules as everything
else, which is precisely what then forces the pattern above.

---

## The design decision that matters

The services in this solution are decoupled. They share a solution file for
convenience, not for collaboration. A naive architecture test project would
`ProjectReference` every service — and immediately recreate the coupling the
architecture exists to prevent.

This project does not do that.

```xml
<ProjectReference Include="...Acme.Ordering.Domain.csproj"
                  ReferenceOutputAssembly="false" />
```

`ReferenceOutputAssembly="false"` gives **build ordering without compile-time
coupling**. The services are guaranteed to be built before the tests run, but
their types are invisible to the test project's compiler. Assemblies are then
discovered on disk at run time:

```csharp
loader.LoadFilteredDirectory(directoryOfAssembly, assemblyFileName);
```

Three consequences:

1. **No accidental re-coupling.** It is impossible to write a test that `using`s
   a service's internals, because the compiler cannot see them.
2. **New services are covered automatically.** Add a service to
   `ServiceArchitecture.Slices`; no other edit is needed.
3. **The test project is portable.** It analyses whatever it finds, not whatever
   it was compiled against — which is what lets it become a shared package.

This depends on `<UseArtifactsOutput>true</UseArtifactsOutput>` in
`Directory.Build.props`, which gives every project a predictable output path.

---

## Layout

```
MicroservicesReference.slnx
├── Directory.Build.props          net10.0, artifacts output
├── Directory.Packages.props       central package versions
├── global.json                    opts dotnet test into Microsoft.Testing.Platform
├── src/Services/
│   ├── Ordering/                  Domain · Contracts · Application · Infrastructure · Api
│   └── Catalog/                   Domain · Contracts · Application · Infrastructure · Api
└── tests/
    ├── Acme.ArchitectureTests/    the deliverable
    └── Violations.Fixture/        deliberately broken code (see below)
```

Each service follows `Acme.<Service>.<Layer>`. Every rule is written against
**namespace patterns**, never concrete type names — type-name rules are the main
cause of brittle architecture tests that fight legitimate refactoring.

---

## Rule catalog

### 1 · Service autonomy
*"each must be developed autonomously and be deployable independently"*

| | Rule | Why |
|---|---|---|
| A1 | A service must not depend on another service's `Domain`, `Application`, `Infrastructure`, or `Api` | The line between microservices and a distributed monolith |
| A2 | A service's `Contracts` must not leak its own internals | Otherwise consuming the contract drags the whole service along |
| A3 | No shared `Common`/`Shared`/`Core` library | A shared library couples release cycles and becomes a deployment chokepoint |

### 2 · Layering within a service

| | Rule |
|---|---|
| L1 | `Domain` must not depend on `Application`, `Infrastructure`, or `Api` |
| L2 | `Domain` must not depend on EF Core, Cosmos, Service Bus, or ASP.NET |
| L3 | `Application` must not depend on `Infrastructure` |
| L4 | `Application` must not depend on a web host |
| L5 | Nothing may depend on `Api` — it is the composition root |

### 3 · Data sovereignty
*"sovereignty and decentralized data management"*

| | Rule |
|---|---|
| D1 | `DbContext` types live only in `Infrastructure` |
| D2 | Only `Infrastructure` references a persistence SDK |
| D3 | `*Repository` implementations live in `Infrastructure` |

### 4 · Explicit contracts
*"maintaining clear contracts between them"*

| | Rule |
|---|---|
| C1 | `*IntegrationEvent` types live in `Contracts` |
| C2 | Integration events are immutable |

### 5 · Conventions · 6 · Security · 7 · Structure

| | Rule |
|---|---|
| N1 | Public `Task`-returning methods end with `Async` |
| N2 | No `System.Console` — use `ILogger` |
| N3 | No direct `HttpClient` construction — use `IHttpClientFactory` |
| S1 | No MD5 / SHA1 / DES / TripleDES / RC2 |
| S2 | No `System.Data.SqlClient`, no `Newtonsoft.Json` |
| X1 | No dependency cycles between a service's layers |

---

## Why `Violations.Fixture` exists

The quiet failure mode of architecture testing is a rule whose selector matches
nothing. It passes, and keeps passing forever, while enforcing nothing.

Two defences are built in:

**`SelectorSanityTests`** asserts that assemblies actually loaded and that every
expected layer of every service contains at least one type. If a namespace is
renamed, these go red instead of the real rules going silently green.

**`RuleEffectivenessTests`** points each rule at `Violations.Fixture`, an
assembly of deliberately broken code, and asserts the rule **fails**. A rule
that has never been observed to fail is indistinguishable from one that does
nothing.

### A rule that was wrong, not code that was wrong

When the services gained a real `async Task Main`, rule N1 flagged it: `Main`
does not end in `Async`. But `Main` is named by the runtime — `async Task Main`
is correct and idiomatic. The rule was at fault, not the code, so the rule now
excludes the entry point.

This is the quarterly-review principle in miniature: *a rule that consistently
fights legitimate code is a defective rule.* It is also why the rules live in
one parameterised file rather than being copy-pasted per service.

### A bug the two-way tests caught

This pair caught a real bug during development. An ArchUnitNET method member's
`Name` is its *full signature* —
`AddAsync(Acme.Ordering.Domain.Order,System.Threading.CancellationToken)` — so
the obvious `HaveNameEndingWith("Async")` matches nothing and flags **every**
async method. The negative test passed (the rule did fail against the fixture),
but the positive test failed against clean code, exposing it. You need both
directions:

- **Negative test** proves a rule *can* fire.
- **Positive test** proves it doesn't *over*-fire.

The corrected rule uses `HaveNameMatching(@"^[^(]*Async\(.*$")`.

---

## Verifying it actually works

Build the solution, then add a reference from one service to another's domain
layer. The C# compiler is perfectly happy. The architecture test is not:

```
ServiceAutonomyTests.Services_do_not_reach_into_each_others_internals
  (from: "Catalog", to: "Ordering") [FAIL]
```

That is the entire value proposition in one line: a change that compiles
cleanly, passes code review, and quietly destroys independent deployability —
caught automatically, in under a second.

---

## Adopting this in a real solution

1. **Rename `Acme`** to your company prefix, in `ServiceArchitecture.CompanyPrefix`
   and the namespace conventions.
2. **Delete the sample services.** Keep `Violations.Fixture` — it is what keeps
   the suite honest.
3. **Add your services** to `ServiceArchitecture.Slices`.
4. **Start non-blocking.** Run the suite in CI without failing the build until
   rules have been noise-free for two sprints.
5. **Baseline existing debt** with `FreezingArchRule` so adoption never requires
   a refactor first:

   ```csharp
   FreezingArchRule
       .Freeze(MicroserviceRules.DomainMustBeInfrastructureIgnorant(slice),
               "arch-baseline.json")
       .Check(ServiceArchitecture.Services);
   ```

   Existing violations are recorded and pass; new ones fail; fixed ones are
   removed permanently. The baseline can only shrink.
6. **Extract `MicroserviceRules` into a NuGet package** once the rules stabilise,
   so every solution gets identical guardrails and improvements ship as a
   version bump.

---

## Known limitations

| Limitation | Mitigation |
|---|---|
| Requires Debug builds for full fidelity | Pinned in the CI workflow |
| Compile-time `const` dependencies are inlined and invisible | Prefer `static readonly` where the dependency matters |
| Analyses IL, not source — no style or formatting rules | Keep `.editorconfig` and analyzers for that layer |
| ArchUnitNET is pre-1.0; minor versions can change behaviour | Central package management pins one version; `RuleEffectivenessTests` detects semantic drift on upgrade |
