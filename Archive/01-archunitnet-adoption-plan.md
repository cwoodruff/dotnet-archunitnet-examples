# ArchUnitNET Adoption Plan

**Author:** Chris Woodruff
**Date:** October 19, 2026 (revision 4)
**Status:** Draft for review
**Audience:** engineers, tech leads, architects
**Companion documents:** `02-milestones-and-schedule.md`, `05-adr-0001-archunitnet.md`

> **Revision 4 note — pilot moved to December 1, 2026.**
>
> Four working weeks from Dec 1 collide with the Dec 21 – Jan 1 shutdown, so the
> pilot spans **Dec 1 – Jan 8** with all build work completing by Dec 18. Later
> milestones shift about five weeks; the plan now ends **Jun 25, 2027**. Effort
> is unchanged at ~38 engineer-days.
>
> Two things improve as a result. The holiday freeze moves **off the critical
> path** — in revision 3 it sat inside shared-library development, where a slip
> would have reached all 111 consumers; it now sits inside a single-repository
> pilot. And November becomes a **preparation window** spent on work already on
> the critical path: classifying the 113 unidentified repositories, auditing
> namespaces fleet-wide, and spiking the campaign bot.
>
> ---
>
> **Revision 3 note — this is a material change, not a date rebase.**
>
> Revision 2 assumed STME had a modest number of multi-service .NET *solutions*.
> A repository inventory on 2026-10-19 showed otherwise: **meijer-stme contains
> 231 active C# repositories, of which at least 111 are deployable services**,
> under a one-service-per-repository model. See §5.0.
>
> Three things change as a result:
>
> 1. **Phase 4 cannot be done by hand.** At the old estimate of 0.5 engineer-day
>    per unit, 111 repositories is ~55 engineer-days — roughly four times the
>    entire approved budget. Phase 4 becomes an **automated pull-request
>    campaign** (§4.8).
> 2. **Org-level enforcement becomes mandatory, not optional.** Across 111
>    repositories nobody notices a repository that never adopted, or one that
>    quietly deleted its test project. New Phase 3 deliverable (§4.9).
> 3. **The budget changes from 12–16 to ~36 engineer-days.** Still cheap for the
>    coverage, but leadership approved a different number and must re-approve.
>
> Revision 1 (Aug 24, 2026) assumed an August start; revision 2 (Oct 6, 2026)
> rebased on a November 1 pilot. Those dates are unchanged through M3.

---

## 1. Executive Summary

STME writes and maintains a growing portfolio of .NET solutions (Azure Functions
isolated worker, Cosmos DB, Service Bus, .NET 8–10). Our architecture and coding
standards currently live in three places: people's heads, PR review comments, and
markdown documents such as the `dotnet-developer` and `dotnet-code-review` Agent
Skills in `stme-common-ai-foundation`.

None of those three are **enforceable**. A document cannot fail a build.

**ArchUnitNET** (Apache 2.0, free, `TngTech.ArchUnitNET` v0.13.4) turns
architecture rules into ordinary unit tests. It loads compiled assemblies,
builds a type/dependency graph, and lets us assert things like "the Domain
project must never reference the Cosmos SDK" as a plain `[Fact]`.

This plan proposes a **staged, nine-month rollout** that:

1. Pilots on one real service repository before committing the team.
2. Extracts a shared, versioned rule library — the only consistency mechanism
   that works across 111 independent repositories.
3. Uses `FreezingArchRule` so existing services adopt rules **without** a
   big-bang refactor.
4. Ships the repository template **before** the fleet campaign, so new
   repositories stop arriving non-compliant while we onboard the old ones.
5. Rolls out by **automated pull-request campaign**, not by hand.
6. Enforces coverage at the **GitHub organisation level**, because at this scale
   adoption cannot be tracked by looking.
7. Gates PRs only after rules have proven stable and low-noise.

**Scale:** at least **111 deployable service repositories** in meijer-stme alone,
one service per repository (§5.0).

**Cost:** $0 in licensing. Roughly **39 engineer-days** for the initiative team
plus ~4 distributed across owning teams. Doing the
same rollout by hand would cost 70+ engineer-days and would not finish.
Preparation begins November 2026; the pilot begins **December 1, 2026** and the
initiative closes **June 25, 2027**.

---

## 2. Why ArchUnitNET, and Why Now

### 2.1 The problem we actually have

| Symptom | What it costs us today |
|---|---|
| Architecture erosion — layering violations creep in one PR at a time | Refactors get progressively more expensive; "just this once" shortcuts become permanent |
| Standards live in docs and reviewer memory | Enforcement depends on *who* reviews the PR that day |
| Repetitive review comments ("this should use `IHttpClientFactory`", "don't call `.Result`") | Senior engineer time spent on mechanical checks instead of design |
| Onboarding | New engineers learn boundaries by breaking them |
| Inconsistency across solutions | Each repo drifts toward its own conventions |

### 2.2 Why now specifically

We are increasing our use of AI-assisted code generation (that is the entire
premise of `stme-common-ai-foundation`). AI assistants raise code *volume* and
*velocity*. They are excellent at local correctness and indifferent to global
architecture — a generated class will happily reference whatever gets it
compiling.

That changes the math on guardrails. When humans wrote every line, review
throughput naturally throttled architectural drift. When Copilot drafts large
chunks, **review becomes the bottleneck and the drift accelerates**. The answer is
to make the boundaries executable so that they scale with generated volume.

Put plainly: our Agent Skills tell Copilot what good looks like.
ArchUnitNET *verifies* it. The two are complements, and we already own half the pair.

### 2.3 Why ArchUnitNET over the alternatives

| Option | Assessment |
|---|---|
| **Roslyn analyzers** | Powerful but expensive to author and maintain; syntax-tree level, awkward for cross-assembly dependency rules. Good for *code style*, poor for *architecture*. Keep for style; not a substitute. |
| **NetArchTest** | Similar concept, much smaller feature set, effectively unmaintained. No slice/cycle detection, no freeze, no PlantUML support. |
| **`.editorconfig` / StyleCop** | Style only. Cannot express "Domain must not depend on Infrastructure". |
| **Project reference discipline alone** | Catches project-level violations only. Misses namespace layering, naming, member-level and call-level rules, and cycles within a project. |
| **ArchUnitNET** | Purpose-built, actively maintained (0.13.4, Aug 2026), Apache 2.0, xUnit/NUnit/MSTest extensions, cycle detection, freeze/baseline, PlantUML-diagram-as-rule. Direct port of the well-established Java ArchUnit. |

**Decision: ArchUnitNET**, complementing (not replacing) analyzers and `.editorconfig`.

---

## 3. What ArchUnitNET Can Enforce for STME

A concrete, STME-specific rule catalog. This is the substance of the proposal —
the rules matter more than the tool.

### 3.1 Layering and dependency direction

```csharp
// Domain is pure. No cloud SDKs, no persistence, no hosting.
Types().That().ResideInNamespace("Meijer.Stme.*.Domain", true)
    .Should().NotDependOnAny(Types().That().ResideInNamespace("Meijer.Stme.*.Infrastructure", true))
    .Because("the domain model must remain independent of infrastructure concerns");

Types().That().ResideInNamespace("Meijer.Stme.*.Domain", true)
    .Should().NotDependOnAny(Types().That().ResideInAssembly("Microsoft.Azure.Cosmos"))
    .AndShould().NotDependOnAny(Types().That().ResideInAssembly("Azure.Messaging.ServiceBus"))
    .AndShould().NotDependOnAny(Types().That().ResideInAssembly("Microsoft.Azure.Functions.Worker"))
    .Because("domain logic must be testable without Azure and portable across hosts");
```

### 3.2 Cycle detection (high value, zero authoring cost)

```csharp
Slices().Matching("Meijer.Stme.CashOffice.(*)")
    .Should().BeFreeOfCycles();
```

One rule, and it protects the whole module graph forever.

### 3.3 Azure Functions isolated-worker conventions

```csharp
// Function entry points are adapters — thin, well-named, correctly located.
Classes().That().HaveAnyAttributes(typeof(FunctionAttribute)) // via method members
    .Should().ResideInNamespace(".*\\.Functions", true)
    .AndShould().HaveNameEndingWith("Function");

// No hidden HttpClient socket exhaustion.
Types().Should().NotDependOnAny(Types().That().HaveFullName("System.Net.Http.HttpClient"))
    .Because("HttpClient must be obtained from IHttpClientFactory");
```

### 3.4 SDK containment

```csharp
// Only repositories touch Cosmos. Only messaging adapters touch Service Bus.
Types().That().DoNotHaveNameEndingWith("Repository")
    .Should().NotDependOnAny(Types().That().ResideInAssembly("Microsoft.Azure.Cosmos"))
    .Because("Cosmos access is centralized so RU cost and partitioning stay reviewable");
```

This one directly reinforces the existing `cosmos-optimization` and
`servicebus-optimization` skills.

### 3.5 Async and concurrency hygiene

```csharp
MethodMembers().That().ArePublic().And().HaveReturnType(typeof(Task))
    .Should().HaveNameEndingWith("Async");

Types().Should().NotCallAny(
    MethodMembers().That().AreDeclaredIn(typeof(Task)).And().HaveName("Wait"))
    .Because("blocking on async code risks thread-pool starvation in Functions");
```

### 3.6 Security and dependency policy

```csharp
Types().Should().NotDependOnAny("System.Security.Cryptography.MD5")
    .AndShould().NotDependOnAny("System.Data.SqlClient")   // deprecated
    .AndShould().NotDependOnAny("Newtonsoft.Json");        // standardize on System.Text.Json
```

### 3.7 Naming and modeling conventions

- Interfaces begin with `I`.
- Exceptions end with `Exception` and derive from `Exception`.
- Types implementing `IRepository` end with `Repository` and live in `*.Repositories`.
- DTOs and value objects are immutable (`Should().BeImmutable()`).
- No `Console.WriteLine` outside test assemblies — use `ILogger`.

### 3.8 Diagram-as-rule (stretch goal, Phase 5)

ArchUnitNET can consume a PlantUML component diagram and enforce it:

```csharp
Types().Should().AdhereToPlantUmlDiagram("./Architecture/cash-office.puml");
```

Our architecture diagram stops being decoration and becomes a test. This pairs
naturally with the existing `mermify` skill and is the single most compelling
demo for a leadership audience.

---

## 4. Technical Design

### 4.1 Per-solution test project

Each solution gains one project:

```
src/
  Meijer.Stme.CashOffice.Domain/
  Meijer.Stme.CashOffice.Application/
  Meijer.Stme.CashOffice.Infrastructure/
  Meijer.Stme.CashOffice.Functions/
tests/
  Meijer.Stme.CashOffice.ArchitectureTests/   <-- new
    ArchitectureFixture.cs
    LayeringRules.cs
    NamingRules.cs
    SdkContainmentRules.cs
    arch-baseline.json
```

Packages: `TngTech.ArchUnitNET` + `TngTech.ArchUnitNET.xUnitV3` (both 0.13.4;
we standardize on xUnit v3 for new projects, xUnit v2 extension where a solution
has not migrated).

### 4.2 Load the architecture exactly once

Architecture loading is the expensive step. Load it once per test assembly via a
static field or an xUnit collection fixture. ArchUnitNET also caches the built
`Architecture` in a global singleton keyed by assembly set, so repeated loads of
the same assemblies are cheap — but explicit single-load is clearer and safer.

```csharp
public static class StmeArchitecture
{
    public static readonly Architecture CashOffice = new ArchLoader()
        .LoadAssemblies(
            typeof(Domain.Marker).Assembly,
            typeof(Application.Marker).Assembly,
            typeof(Infrastructure.Marker).Assembly,
            typeof(Functions.Marker).Assembly)
        .Build();
}
```

Expected runtime: **2–6 seconds** for the load, milliseconds per rule thereafter.

### 4.3 Shared rule library: `Meijer.Stme.ArchitectureRules`

The core of the strategy. A single internal NuGet package on our Azure Artifacts
feed exposing composable rule sets:

```csharp
public static class StmeRules
{
    public static IArchRule CleanLayering(string rootNamespace) { ... }
    public static IArchRule AzureFunctionsConventions() { ... }
    public static IArchRule SdkContainment() { ... }
    public static IArchRule AsyncHygiene() { ... }
    public static IArchRule SecurityBaseline() { ... }
    public static IArchRule NamingConventions() { ... }
}
```

A consuming solution's entire test suite can then be a dozen lines. Rule
improvements ship to every solution as a version bump, and each team controls
**when** it takes the bump.

### 4.4 Severity tiers

Not every rule deserves to break the build on day one.

| Tier | Meaning | CI behavior |
|---|---|---|
| **Blocking** | Layering, cycles, security, SDK containment | Fails the PR build |
| **Warning** | Naming, immutability, async naming | Reported in build summary; does not fail |
| **Advisory** | Experimental / newly proposed rules | Logged only; used to gather data before promotion |

Rules are promoted Advisory → Warning → Blocking only after they run clean for
two sprints. This is what prevents the rollout from being resented.

### 4.5 Brownfield strategy: freeze the debt, stop the bleeding

The single biggest adoption risk is switching on a rule and getting 400
violations in a legacy solution. `FreezingArchRule` solves this:

```csharp
FreezingArchRule
    .Freeze(StmeRules.CleanLayering("Meijer.Stme.CashOffice"),
            "arch-baseline.json")
    .Check(StmeArchitecture.CashOffice);
```

On first run it records existing violations to `arch-baseline.json` and passes.
Afterwards:

- **New** violations fail the build.
- **Existing** violations stay green until fixed.
- When a violation is fixed, it is automatically removed from the store — so the
  baseline can only shrink. It is a ratchet.

The baseline file is committed. Its line count becomes a tracked
architecture-debt metric, reviewed quarterly.

### 4.6 CI/CD integration

**Critical detail:** ArchUnitNET analyzes compiled IL and needs debug artifacts
for full fidelity. Run architecture tests in **Debug** configuration.

Azure DevOps:

```yaml
- task: DotNetCoreCLI@2
  displayName: 'Architecture Tests'
  inputs:
    command: test
    arguments: >
      -c Debug
      --filter Category=Architecture
      --logger trx
      --results-directory $(Agent.TempDirectory)
```

GitHub Actions equivalent runs on `pull_request`. Architecture tests run as a
**separate, early, fast stage** so a layering violation fails in ~60 seconds
rather than after the full integration suite.

### 4.7 Known limitations (documented up front, honestly)

| Limitation | Impact | Mitigation |
|---|---|---|
| Requires Debug build for full accuracy | Release-config runs may miss dependencies | Pin the arch stage to `-c Debug` |
| Compile-time `const` fields are inlined by the compiler | Dependencies via constants are invisible to analysis | Known gap; prefer `static readonly` where the dependency matters |
| Analyzes IL, not source | Cannot enforce formatting/comments/style | Keep `.editorconfig` + analyzers for that layer |
| Generic and dynamic dispatch edge cases | Occasional false negatives | Accept; ArchUnitNET is a net, not a wall |
| Rules can be over-fitted to current structure | Brittle tests that fight legitimate refactors | Prefer namespace/assembly rules over type-name rules; review rules quarterly |

---

### 4.8 Fleet onboarding as an automated campaign

Onboarding 111 repositories by hand is not a plan, it is a wish. Each repository
needs the same five changes, and they are entirely mechanical:

1. Add `<Service>.ArchitectureTests` project.
2. Reference `Meijer.Stme.ArchitectureRules`.
3. Add the architecture CI workflow (Debug configuration).
4. Generate and commit `arch-baseline.json`.
5. Open a pull request against the owning team.

So we script it. The campaign tool runs from one place and, for each repository
in a target cohort:

```
discover  -> is this a .NET service repo? which layers/namespaces does it use?
scaffold  -> apply the template changes on a branch
build     -> dotnet build -c Debug; abort this repo if it was already broken
baseline  -> run the suite, freeze existing violations
pr        -> open a PR, assign CODEOWNERS, apply label "architecture-onboarding"
report    -> write outcome to a central run log
```

**Design rules learned the hard way from campaigns like this:**

- **Idempotent.** Re-running must update the existing PR, never open a second one.
- **Fails safe.** If a repository does not build cleanly *before* our change, skip
  it and report. We never want "the architecture bot broke our build" to be a
  true statement.
- **Advisory on arrival.** Every campaign PR lands non-blocking. Nobody's build
  starts failing because a bot merged something.
- **Batched.** Three cohorts, not 111 simultaneous PRs. A bad template caught at
  cohort 1 costs five repositories, not the fleet.
- **Human merge.** The bot opens PRs; owning teams merge them. We are not
  force-pushing into 111 repositories.

**Effort.** ~5 engineer-days to build the tool, ~8 to operate it across three
cohorts including triage of repositories that need hand-holding, and roughly
0.25 hours per repository of review time distributed across owning teams
(~4 engineer-days in total, but spread across the organisation rather than borne
by this initiative).

Compare: ~13 initiative-days plus 4 distributed, against ~55 engineer-days to do
the same work by hand — assuming anyone could sustain that for 111 repositories.

### 4.9 Organisation-level coverage enforcement

In a monorepo, a solution missing architecture tests is visible in the directory
tree. Across 111 repositories it is invisible. Two failure modes appear that
simply do not exist at small scale:

| Failure | Why it happens | Detection |
|---|---|---|
| A repository never adopts | It was missed, or created after the campaign | Scheduled inventory |
| A repository silently drops the tests | A PR deletes the project to make a build green | Required workflow + inventory diff |

Neither is hypothetical; both are the normal end state of voluntary adoption at
scale. Three controls:

**1. Required workflow (GitHub ruleset).** An organisation-level ruleset requires
the architecture workflow on every repository matching the .NET service pattern.
A repository cannot opt out by deleting its own workflow file.

**2. Scheduled inventory.** A nightly job enumerates service repositories and
records, per repository: does it reference `Meijer.Stme.ArchitectureRules`, which
version, is the workflow present, how many frozen violations remain. Output is a
dashboard and a drift alert.

**3. Version-lag policy.** With 111 independent consumers, "each team controls
when it takes the bump" — framed as a feature in §4.3 — becomes drift. Teams on
v1.0 and v1.6 are enforcing materially different architectures, and fleet
metrics stop meaning anything. Policy: **no more than two minor versions behind**,
with Renovate or Dependabot raising the bump automatically.

**Effort.** ~6 engineer-days total: ruleset configuration, the inventory job, the
baseline aggregator that makes the fleet-debt metric computable, and the written
policy.

### 4.10 Why the template must ship before the campaign

Phase 5 originally ended the initiative with a `dotnet new` template. At 111
repositories that ordering is wrong: new service repositories keep appearing
while we onboard old ones, and every one created by hand arrives non-compliant
and invisible. The template and the `architecture-tests` Agent Skill therefore
move **ahead of** the fleet campaign (M3, §5), so the inflow is closed before we
start draining the backlog.

---

## 5. Rollout Strategy

### 5.0 Scale: what the inventory actually found

Measured on 2026-10-19 with the GitHub API against `meijer-stme`:

| Repository shape (231 active C# repos) | Count |
|---|---|
| Web / API services | 67 |
| Azure Functions services | 37 |
| Other `*-service` repositories | 7 |
| **Deployable services (floor)** | **111** |
| Library / tooling | 7 |
| Unclassified by naming convention | 113 |

The 111 is a **floor, not a ceiling**. The 113 unclassified repositories are the
first task of M0: some are services with non-conforming names, some are
libraries. The realistic range for meijer-stme is **111–231**.

For context, other Meijer organisations hold further active C# repositories
(meijer-digital 145, meijer-merch 222, meijer-sce 76, meijer-common 19). They are
**out of scope** for this initiative, but the shared rule library and campaign
tooling are deliberately built so another organisation could adopt them without
rework.

### Phase 0 — Discovery and Preparation
**Oct 6 – Nov 25, 2026 · ~4 engineer-days**

Repository inventory is now partly done (§5.0) and partly urgent: **classify the
113 repositories that did not match a naming convention**, so the campaign has a
definitive target list. Capture per repository: target framework, test framework,
CI system, root namespace.

Audit namespace conventions to confirm rules can be namespace-based rather than
brittle type-name-based — at 111 repositories, inconsistent namespacing is the
difference between one shared rule set and 111 bespoke ones. Run a throwaway
spike against the largest service to measure *actual* violation counts and
architecture load time.
**Exit (Oct 29):** go/no-go with real violation counts, signed-off rule catalog
v0, pilot repository selected.

**November preparation (after the gate).** The four weeks before the pilot are
spent on work already on the critical path, not on waiting: classify the 113
unidentified repositories, audit namespaces across the classified services, spike
the campaign bot against three real repositories, and engage the platform admin
who must own the GitHub ruleset (Q7). This converts a scheduling gap into
de-risking, and means a go/no-go on Oct 29 authorises ~8 engineer-days of
exposure rather than 5.

### Phase 1 — Pilot
**Dec 1, 2026 – Jan 8, 2027 (~4 working weeks) · ~3 engineer-days**

One service repository (recommended: a **Cash Office / Money Rush** service —
active, well understood, has domain skills already). Stand up the test project,
implement ~15 rules across all three tiers, wire into CI as non-blocking,
establish the freeze baseline. Run a team demo of a real caught violation.

This repository also becomes the **reference implementation the campaign tool
replicates**, so its layout matters more than it would have at small scale.

*The Dec 21 – Jan 1 shutdown falls inside this phase. All build work is due by
**Fri Dec 18**; only the demo and feedback consolidation sit after the freeze, so
a two-week pause costs momentum rather than progress.*
*Thanksgiving (Nov 26–27) falls in the final week; the demo is pulled forward to Nov 24.*
**Exit (Dec 4):** green pipeline, documented findings, engineer feedback captured.

### Phase 2 — Shared Rule Library
**Jan 11 – Feb 5, 2027 (4 working weeks) · ~5 engineer-days**

Extract the pilot's rules into `Meijer.Stme.ArchitectureRules` v1.0.0. Publish to
Azure Artifacts. Document every rule with rationale and a "how to fix" section.
Re-point the pilot at the package to prove the consumption model.

*No holiday interruption: in revision 3 this phase straddled the shutdown and
carried a hard Dec 18 checkpoint. Moving the pilot to December moved that risk
onto a single repository instead of the shared package.*

**At 111 consumers this package is load-bearing, not a convenience.** A defect
ships to the whole fleet at once, so it gets its own test suite — including
rule-effectiveness tests that prove each rule can actually fail — and a
deprecation policy before v1.0.0 is tagged.
*The Dec 21 – Jan 1 holiday freeze falls inside this phase. Deliverables 2.1–2.3
must land by Dec 18 or a one-week slip becomes a three-week slip.*
**Exit (Jan 15):** package published, pilot consuming it, docs complete.

### Phase 3 — Gating, Org Enforcement, and the Template
**Feb 8 – Mar 12, 2027 (5 weeks) · ~11 engineer-days**

The largest change in revision 3. Three workstreams run in parallel:

**3a — Gating (≈2 days).** Promote the pilot's Blocking tier to build-failing.
Add branch policy. Move ADR-0001 to Accepted with real pilot evidence. Write the
rule exception process. Publish golden pipeline templates for ADO and Actions.

**3b — Organisation-level enforcement (≈6 days, §4.9).** Configure the GitHub
ruleset requiring the architecture workflow on .NET service repositories. Build
the nightly inventory job and the baseline aggregator that makes fleet-debt
measurable. Ratify the version-lag policy and enable Renovate.

**3c — Template and skill, moved earlier (≈3 days, §4.10).** Ship the `dotnet new`
service template with architecture tests pre-wired, and the `architecture-tests`
Agent Skill. This closes the inflow of non-compliant repositories *before* the
campaign starts draining the backlog.

**Exit (Mar 12):** pilot PRs genuinely blocked; coverage measurable fleet-wide;
new repositories compliant by default.

### Phase 4 — Automated Fleet Campaign
**Mar 15 – May 28, 2027 (11 weeks, three cohorts) · ~13 engineer-days**

Not waves of 2–4 hand-onboarded solutions. An **automated pull-request campaign**
(§4.8) across 111+ repositories, in three cohorts so a template defect is caught
cheaply:

| Cohort | Window | Repositories | Purpose |
|---|---|---|---|
| Tooling | Mar 15 – Mar 26 | — | Harden the November spike into a real tool |
| 1 — Canary | Mar 29 – Apr 9 | ~5 | Prove the tool end to end; hand-held; Gate 2b |
| 2 — Core | Apr 12 – May 7 | ~40 | Highest-traffic services |
| 3 — Remainder | May 10 – May 28 | ~66+ | Everything else, including newly classified repos |

Every campaign PR lands **advisory** — non-blocking — so no team's build breaks
because a bot merged something. Tier promotion happens later, per cohort, after a
two-sprint soak.

Repositories that do not build cleanly *before* our change are skipped and
reported, never "fixed" by the bot.
**Exit (May 28):** ≥80% of STME .NET service repositories covered and reporting.

### Phase 5 — Promotion and Close-out
**May 31 – Jun 25, 2027 (4 weeks) · ~3 engineer-days**

The template and Agent Skill have already shipped in M3. What remains:

- Promote cohorts 1 and 2 from advisory to Blocking tier after their soak.
- PlantUML diagram-as-rule for one flagship service.
- Publish the fleet coverage and architecture-debt baseline report.
- Establish the quarterly rule-review cadence and schedule the first one.
**Exit (Jun 25):** enforcement live across the fleet; initiative moves to steady state.

---

## 6. Roles

| Role | Responsibility |
|---|---|
| **Initiative lead** (Chris Woodruff) | Overall plan, leadership comms, rule catalog ownership |
| **Pilot engineer(s)** (1–2) | Phase 1 implementation, feedback loop |
| **Rule library maintainer** | Owns `Meijer.Stme.ArchitectureRules`, reviews rule PRs |
| **Campaign engineer** | Owns the onboarding tool (§4.8); operates the three cohorts |
| **Platform / org admin** | GitHub ruleset, required workflow, inventory job (§4.9) |
| **Repository owners** | Review and merge their campaign PR; ~0.25 hr each |
| **Tech leads / architects** | Approve tier promotions and rule exceptions |

---

## 7. Success Metrics

| Metric | Baseline (Oct 2026) | Target (Jun 2027) |
|---|---|---|
| Service repositories with architecture tests | 0 of ~111 | ≥ 80% |
| Repositories covered by the required workflow | 0% | 100% of classified service repos |
| Blocking rules enforced per repository | 0 | ≥ 10 (cohorts 1–2) |
| Repositories more than 2 minor versions behind on the rule package | n/a | < 10% |
| Frozen baseline violations (fleet total) | TBD in M0 | −25% from baseline |
| Median architecture-test stage duration | n/a | < 90 seconds |
| Campaign PRs merged without rework | n/a | ≥ 90% |

Two notes on honesty. The fleet-debt target drops from −40% to **−25%**: at 111
repositories most will have been enforcing rules for weeks, not months, by the
close-out report. And the debt number is only computable once the baseline
aggregator (§4.9) exists — before M3 it is not measurable at all.

The "caught pre-review" metric should rise initially (we are finding real
problems) and then fall (we stopped creating them). Both directions are success.

---

## 8. Risks and Mitigations

| Risk | Likelihood | Impact | Mitigation |
|---|---|---|---|
| Team perceives it as bureaucracy | Medium | High | Tiered rollout; Advisory-first; engineers propose rules, not management |
| Legacy violation flood | High | Medium | `FreezingArchRule` baseline from day one |
| Flaky/brittle rules erode trust | Medium | High | Namespace-level rules over type-name rules; two-sprint soak before promotion |
| Build time regression | Low | Medium | Single architecture load; separate fast CI stage; monitor duration metric |
| Rules become stale/unowned | Medium | Medium | Named library maintainer + quarterly review in the plan |
| Debug-vs-Release confusion causes false passes | Medium | Medium | Pipeline template pins `-c Debug`; documented in ADR |
| Key-person dependency | Medium | Medium | Campaign tool and docs in a shared repo, not one laptop |
| **Campaign PR fatigue** — 111 bot PRs annoy teams | High | High | Three cohorts not one blast; advisory on arrival so nothing breaks; PR body states exactly what changed and how to opt into a later cohort |
| **A defect in the rule package reaches 111 repos at once** | Medium | High | Package has its own effectiveness tests; cohort 1 is 5 repos; version-lag policy means not every repo is on the newest release simultaneously |
| **Campaign bot blamed for pre-existing broken builds** | High | Medium | Tool verifies the repo builds cleanly *before* applying changes; skips and reports otherwise (§4.8) |
| **Org ruleset seen as central overreach** | Medium | High | Ruleset requires the workflow to *run*, not to pass; teams keep control of their rules and tiers |
| **Version drift across 111 consumers** | High | Medium | Max two-minor-version lag policy, Renovate automation, drift reported by the nightly inventory |
| **The 113 unclassified repos turn out to be mostly services** | Medium | Medium | M0 classifies them before the campaign scope is fixed; cohort 3 is deliberately sized to absorb overflow |

---

## 9. Cost

| Item | Cost |
|---|---|
| ArchUnitNET license | $0 (Apache 2.0) |
| Tooling / infrastructure | $0 (existing CI, existing Artifacts feed, existing GitHub org) |
| M0 — Discovery and November preparation | ~4 engineer-days |
| M1 — Pilot | ~3 engineer-days |
| M2 — Shared rule library (hardened for 111 consumers) | ~5 engineer-days |
| M3a — Gating and policy | ~2 engineer-days |
| M3b — Org enforcement, inventory, aggregator | ~6 engineer-days |
| M3c — Template and Agent Skill | ~3 engineer-days |
| M4 — Campaign tool (~5) and operation (~8) | ~13 engineer-days |
| M5 — Promotion and close-out | ~3 engineer-days |
| **Initiative team total** | **~39 engineer-days over ~9 months** |
| Repository owners (0.25 hr × 111, distributed) | ~4 engineer-days |

Ongoing: roughly 2 hours per quarter for rule review, plus the nightly inventory
job which runs unattended.

### 9.1 Why this is still the cheap option

Revision 2 budgeted 12–16 engineer-days against an assumed handful of solutions.
The inventory showed 111+ repositories. Doing that rollout the way revision 2
described — 0.5 engineer-day per repository, by hand — is **~55 engineer-days for
Phase 4 alone**, roughly four times the entire approved budget, and it would not
realistically finish.

| Approach | Phase 4 cost | Finishes? |
|---|---|---|
| Manual, as revision 2 described | ~55 engineer-days | Unlikely at 2–4 repos per wave |
| Automated campaign (this revision) | ~13 engineer-days | Yes, by May 2027 |

The increase from 16 to 38 engineer-days buys **ten times the coverage** that was
originally scoped, and the automation is reusable by any other Meijer
organisation that adopts this later.

---

## 10. Decisions Required

*Decisions 1–3 are needed by **Thursday, October 29, 2026** so November preparation can begin and the pilot can start on December 1.*

1. **Re-approve the initiative** at the revised scope and budget: Oct 6, 2026 –
   Jun 25, 2027 and ~39 engineer-days, covering 111+ service repositories. The previously approved figure of 12–16 engineer-days was based
   on an incorrect estimate of fleet size.
2. **Confirm the pilot solution** (recommendation: Cash Office / Money Rush).
3. **Allocate** 1–2 engineers at roughly 20% for preparation, pilot and shared library (Nov 2026 – Feb 2027).
4. **Ratify the gating policy** — that Blocking-tier violations fail PR builds. *(Due Mar 12, 2027.)*
5. **Approve** an internal Azure Artifacts feed package for the rule library. *(Due Jan 11, 2027.)*
6. **Approve organisation-level enforcement** — a GitHub ruleset requiring the
   architecture workflow on .NET service repositories, which individual teams
   cannot opt out of. *(Due Mar 12, 2027; needs platform/org admin sign-off — engage in November.)*

---

## 11. References

- ArchUnitNET: https://github.com/TNG/ArchUnitNET
- Documentation: https://archunitnet.readthedocs.io/en/latest/
- NuGet (v0.13.4): https://www.nuget.org/packages/TngTech.ArchUnitNET/
- Java ArchUnit (upstream project): https://www.archunit.org/
- Related STME skills: `dotnet-developer`, `dotnet-code-review`,
  `cosmos-optimization`, `servicebus-optimization`, `azure-function-optimization`
