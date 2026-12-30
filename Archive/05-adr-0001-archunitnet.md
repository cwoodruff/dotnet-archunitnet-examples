# ADR: Enforce .NET Architecture Rules as Automated Tests Using ArchUnitNET

| Field | Value |
|---|---|
| **Status** | **Proposed** |
| **Date proposed** | 2026-10-06 |
| **Decision due** | 2026-10-29 |
| **Pilot start (contingent)** | 2026-12-01 |
| **Scheduled review** | 2027-06-25 |
| **Revision** | 3 (2026-10-19) — 111+ repositories; pilot moved to Dec 1 |
| **Deciders** | STME tech leads, STME architects |
| **Author** | Chris Woodruff |
| **Consulted** | STME .NET engineers |
| **Informed** | STME leadership, platform engineering |
| **Supersedes** | — |
| **Superseded by** | — |

---

## 1. Context

### 1.1 What prompted this

STME maintains a growing portfolio of .NET solutions — .NET 8–10, Azure Functions on the isolated worker model, Cosmos DB, Service Bus. Our architecture and coding standards are well documented, including as Agent Skills in `stme-common-ai-foundation` (`dotnet-developer`, `dotnet-code-review`, `cosmos-optimization`, `servicebus-optimization`, `azure-function-optimization`).

Those standards are currently enforced by exactly one mechanism: **human code review**.

This means enforcement quality is a function of which reviewer picked up the PR and how much time they had that day. The standards themselves are good. The enforcement is non-deterministic.

### 1.2 The forcing function

STME is deliberately increasing its use of AI-assisted development. That investment is delivering velocity, and it is not in question here.

However, AI coding assistants have a characteristic that is directly relevant to this decision: they optimize for *local* correctness and are indifferent to *global* structure. A generated class will take whatever dependency makes it compile.

Historically, human review throughput acted as an incidental throttle on architectural drift — we could only produce violations as fast as we could type them. As generated code increases as a share of our output, review becomes the bottleneck and drift outpaces our ability to catch it by reading.

**This is the core argument of this ADR:** the volume of code is scaling, the review capacity is not, and therefore the architectural controls must become executable rather than procedural.

### 1.2b Scale, measured

| meijer-stme, 2026-10-19 | Count |
|---|---|
| Active C# repositories | 231 |
| Deployable services (floor) | **111** |
| Unclassified by naming convention | 113 |

One service per repository. This number was assumed, not measured, in revision 1
of this ADR. Measuring it changed the rollout method, the budget, and the
enforcement model — see §5.8 and §5.9.

### 1.3 Problem statement

> We have no automated, repeatable, solution-independent mechanism for enforcing architectural constraints — dependency direction, module boundaries, cycle freedom, SDK containment — in our .NET codebases. Constraints are asserted in documentation and enforced inconsistently by human review.

### 1.4 Constraints on any solution

| # | Constraint |
|---|---|
| C1 | Must work with existing CI (Azure DevOps and GitHub Actions) — no new build infrastructure or agents |
| C2 | Must be adoptable by brownfield solutions **without** requiring a refactor before adoption |
| C3 | Must not materially increase PR build time (target: architecture stage < 90s) |
| C4 | Must express cross-assembly dependency rules, not just syntax-level style rules |
| C5 | Rules must be shareable and versionable across solutions, not copy-pasted |
| C6 | Must be free or near-free; this initiative has no budget line |
| C7 | Must be maintainable by STME engineers without specialist compiler knowledge |
| C8 | **Must be deployable to 111+ independent repositories without per-repository manual engineering** |
| C9 | **Coverage must be observable centrally**, because at this scale non-adoption is invisible |

---

## 2. Decision Drivers

- **D1 — Determinism.** The same violation should be caught identically in every repo, every time, regardless of reviewer.
- **D2 — Shift left.** The cheapest moment to catch a layering violation is the minute it is written.
- **D3 — Scale with AI-generated volume.** Controls must not depend on human reading throughput.
- **D4 — Reclaim senior engineer time.** Move experienced reviewers off mechanical checks and onto design and mentoring.
- **D5 — Brownfield viability.** Any solution that requires a refactor before adoption will not be adopted.
- **D6 — Team consent.** A control the engineers resent will be circumvented or abandoned. Adoption mechanics matter as much as tool choice.
- **D7 — Measurability.** We currently cannot put a number on architecture debt. We should be able to.

---

## 3. Considered Options

1. **Status quo** — continue enforcing architecture through code review and documentation
2. **Custom Roslyn analyzers**
3. **NetArchTest**
4. **`.editorconfig` + StyleCop/analyzers alone**
5. **Project-reference discipline alone**
6. **ArchUnitNET** *(proposed)*

---

## 4. Option Analysis

### Option 1 — Status quo

| | |
|---|---|
| **Pros** | Zero cost; zero change management; no new failure modes in CI |
| **Cons** | Fails D1, D2, D3, D4, D7 outright. Does not address the forcing function in §1.2 — this is the option that degrades as AI-assisted volume grows |
| **Verdict** | Rejected. It is the option whose cost is invisible until it is very large. |

### Option 2 — Custom Roslyn analyzers

| | |
|---|---|
| **Pros** | Maximum expressive power; IDE-integrated real-time feedback; can enforce syntax-level rules ArchUnitNET cannot |
| **Cons** | High authoring and maintenance cost; operates on syntax trees, making cross-assembly dependency rules awkward; requires specialist knowledge (violates C7); no baseline/freeze concept for brownfield (violates C2) |
| **Verdict** | Rejected **as the primary mechanism**, retained as a complement. Analyzers are the right tool for *code style*; they are the wrong tool for *architecture*. |

### Option 3 — NetArchTest

| | |
|---|---|
| **Pros** | Same conceptual model; simple API; low barrier |
| **Cons** | Substantially smaller feature set — no slice/cycle detection, no freeze/baseline mechanism, no diagram-as-rule; effectively unmaintained. The missing freeze capability alone violates C2 |
| **Verdict** | Rejected. Strictly dominated by Option 6. |

### Option 4 — `.editorconfig` + StyleCop/analyzers alone

| | |
|---|---|
| **Pros** | Already in place; zero marginal cost; excellent at what it does |
| **Cons** | Cannot express structural constraints. There is no `.editorconfig` rule for "Domain must not depend on Infrastructure" (violates C4) |
| **Verdict** | Rejected as a solution to *this* problem. Retained for its own purpose. |

### Option 5 — Project-reference discipline alone

| | |
|---|---|
| **Pros** | Free; already partially practiced; compiler-enforced and therefore unavoidable |
| **Cons** | Project-granularity only. Blind to namespace-level layering within a project, naming conventions, member- and call-level rules, cycles inside an assembly, and transitive SDK leakage. Also depends on humans correctly structuring projects in the first place |
| **Verdict** | Rejected as sufficient. Retained as a necessary foundation that ArchUnitNET builds on. |

### Option 6 — ArchUnitNET *(proposed)*

`TngTech.ArchUnitNET` v0.13.4, Apache 2.0, maintained by TNG Technology Consulting. C# port of ArchUnit, the de facto standard for architecture testing in the Java ecosystem.

| | |
|---|---|
| **Pros** | Rules are ordinary xUnit/NUnit/MSTest tests — runs in existing CI (C1), no new infrastructure. `FreezingArchRule` provides a committed violation baseline, making brownfield adoption possible without refactoring (C2). Slice-based cycle detection in a single rule. Operates on IL, so it sees real cross-assembly dependencies (C4). Fluent API learnable in an afternoon (C7). Apache 2.0, $0 (C6). Rules are plain C#, so they package and version like any library (C5). Can derive rules from a PlantUML component diagram |
| **Cons** | Requires Debug-configuration builds for full fidelity. Blind to dependencies through compile-time `const` fields (they are inlined by the compiler). Edge cases with generics and dynamic dispatch. Cannot enforce style/formatting. Rules can be over-fitted to current structure and become brittle. Version 0.x — API is not guaranteed stable across minor versions |
| **Verdict** | **Proposed.** |

---

## 5. Proposed Decision

**We will adopt ArchUnitNET as the standard mechanism for expressing and enforcing structural architecture constraints in STME .NET solutions.**

Specifically:

1. **Architecture rules are tests.** Each solution gains a
   `*.ArchitectureTests` project referencing `TngTech.ArchUnitNET` and the appropriate test-framework extension (xUnit v3 for new work, xUnit v2 where a solution has not migrated).

2. **Rules are centralized and versioned.** A shared internal package, `Meijer.Stme.ArchitectureRules`, published to our Azure Artifacts feed, exposes composable rule sets. Solutions consume it; they do not copy rules. Each solution controls when it takes a version bump.

3. **Rules are tiered by severity.** Advisory (logged only) → Warning (reported, non-failing) → Blocking (fails the PR build). A rule is promoted only after running clean for two sprints, with tech lead approval. The Blocking tier is reserved for material issues — layering violations, dependency cycles, deprecated cryptography, SDK leakage — and explicitly **not** for naming or stylistic preferences.

4. **Existing violations are frozen, not fixed.** Every solution establishes a `FreezingArchRule` baseline (`arch-baseline.json`, committed) on adoption. New violations fail; pre-existing violations stay green until voluntarily fixed; fixed violations are automatically removed from the store. The baseline is a one-way ratchet. **No team is ever asked to pause delivery in order to adopt this.**

5. **Architecture tests run in Debug configuration** in a dedicated, early, fast CI stage, so structural failures surface in roughly a minute rather than after the full integration suite.

6. **Rules are owned by engineers.** Rule changes go through PR review in the shared rules repository. A quarterly review promotes, demotes, and retires rules. A rule that consistently fights legitimate refactoring is a defective rule and will be removed.

7. **Scope is structural, not stylistic.** ArchUnitNET complements, it does not replace, `.editorconfig`, StyleCop, Roslyn analyzers, or project-reference discipline.

### 5.8 Rollout is automated, not manual *(new in revision 2)*

Each repository needs the same five mechanical changes. At 111 repositories,
hand-onboarding is ~55 engineer-days — roughly four times the originally approved
budget for the entire initiative — and would not finish.

We therefore adopt an **automated pull-request campaign**: a tool that scaffolds
the test project, builds, freezes a baseline, and opens a PR, run across three
cohorts of roughly 5, 40 and 66 repositories. Constraints that are part of this
decision, not implementation detail:

- Every campaign PR lands **advisory (non-blocking)**.
- **Humans merge.** The tool never pushes to a default branch.
- **Fails safe**: a repository that does not build cleanly beforehand is skipped
  and reported, never modified.
- **Idempotent**: re-running updates the existing PR rather than opening another.

### 5.9 Coverage is enforced at the organisation level *(new in revision 2)*

At 111 repositories, adoption cannot be verified by looking. Two failure modes
appear that do not exist at small scale: a repository that never adopts, and one
that deletes its test project to turn a build green. Both are the normal end
state of voluntary adoption at scale.

We therefore adopt three central controls:

1. A **GitHub organisation ruleset** requiring the architecture workflow on .NET
   service repositories. It requires the workflow to *run*, not to pass — teams
   retain control of their own rules and tiers.
2. A **nightly inventory** recording package presence, version, workflow status
   and baseline size per repository.
3. A **version-lag policy**: no more than two minor versions behind the rule
   package. Without it, 111 independent consumers drift into enforcing 111
   different architectures and fleet metrics become meaningless.

This is the only part of the decision requiring authority outside engineering.

### 5.10 Cross-repository rules are out of scope *(new in revision 2)*

With one service per repository, ArchUnitNET can only see the assemblies in the
repository being built. A rule of the form *"Ordering must not reference
Catalog.Domain"* cannot be written — and worse, if written it would **pass
vacuously forever while appearing to protect something**.

Service autonomy is therefore enforced as a **dependency allowlist**: a service
may reference only approved assemblies, and another service's package only if it
is a published contract. This catches coupling arriving through the package feed,
which is how it actually arrives in a polyrepo.

### 5.1 Illustrative rules

```csharp
// Layering: the domain stays independent of infrastructure and cloud SDKs.
Types().That().ResideInNamespace("Meijer.Stme.*.Domain", true)
    .Should().NotDependOnAny(Types().That().ResideInAssembly("Microsoft.Azure.Cosmos"))
    .Because("domain logic must be testable without Azure and portable across hosts");

// Cycles: one rule, permanent protection of the whole module graph.
Slices().Matching("Meijer.Stme.CashOffice.(*)").Should().BeFreeOfCycles();

// SDK containment: makes our Cosmos cost guidance structural rather than advisory.
Types().That().DoNotHaveNameEndingWith("Repository")
    .Should().NotDependOnAny(Types().That().ResideInAssembly("Microsoft.Azure.Cosmos"))
    .Because("Cosmos access is centralized so RU cost and partitioning stay reviewable");
```

### 5.2 Explicitly out of scope

- Code formatting, naming style, and documentation comments these remain with `.editorconfig` and analyzers.
- Runtime behavior, performance, and security scanning, unchanged.
- Non-.NET STME codebases.
- Mandating any particular architecture. This ADR decides *that* we enforce structural rules and *how*; the specific rule catalog is a separate, engineer-owned artifact subject to quarterly review.

---

## 6. Consequences

### 6.1 Positive

- Architectural constraints become deterministic and solution-independent (D1).
- Violations are caught at commit time rather than review time, or never (D2).
- Enforcement capacity decouples from human review throughput, which is the point of §1.2 (D3).
- Senior reviewers stop spending cycles on mechanical structural checks (D4).
- Architecture debt becomes a tracked number — frozen baseline size — for the first time (D7).
- New engineers receive immediate, impersonal feedback on boundaries.
- Compliance posture improves: "deprecated cryptography is not referenced anywhere" becomes a continuously verified build artifact rather than an assertion.
- Inherited or vendor code can be assessed against our standards in hours.

### 6.2 Negative

- **New failure mode in CI.** PR builds can now fail for structural reasons. Mitigated by tiering (§5.3) and by the fact that nothing blocks until a rule has soaked for two sprints.
- **Build time increases.** Architecture load is 2–6 seconds per test assembly. Mitigated by loading once per suite and by running as a separate early stage. Tracked as a metric with a < 90s target.
- **Maintenance burden.** Rules are code and will rot. Mitigated by a named library maintainer and a quarterly review with explicit authority to retire rules.
- **Risk of brittle rules.** Over-fitted rules fight legitimate refactors and destroy trust in the suite. Mitigated by preferring namespace- and assembly-level rules over type-name rules, and by treating a rule that blocks good refactoring as a bug in the rule.
- **Debug-configuration dependency.** A Release-configuration run may silently miss dependencies and produce false passes. Mitigated by pinning `-c Debug` in the shared pipeline templates and documenting it prominently.
- **Known blind spot.** Dependencies expressed through compile-time `const` fields are invisible because the compiler inlines them. We accept this. ArchUnitNET is a net, not a wall.
- **0.x versioning.** API stability is not guaranteed across minor releases. Mitigated by centralizing the dependency in one package, so an upgrade is one team's work rather than every team's.

### 6.3 Neutral

- Teams must learn a new fluent API. Assessed as a few hours, not a few days.
- Existing analyzers and `.editorconfig` configuration are unaffected.
- The baseline file becomes a reviewed artifact in each repo, and its size becomes a visible quality signal. Some teams may find this uncomfortable. That is working as intended.

---

## 7. Confirmation — How We Will Know If This Was Right

**This is the section that matters, because this ADR is being proposed without evidence.**

### 7.1 What we do not currently know

| Unknown | Why it matters | Resolved by |
|---|---|---|
| ~~How many solutions are in scope~~ | Determines rollout method and budget | **RESOLVED 2026-10-19: 111+ service repositories. Changed the decision — see §5.8–5.10** |
| Actual violation counts in our real solutions | If a flagship solution produces thousands of violations, the baseline file becomes unreviewable and the "ratchet" framing weakens | M0 spike |
| Actual architecture-load time on our largest assembly set | C3 (< 90s) is assumed, not measured | M0 spike |
| Whether our namespaces are consistent enough for namespace-based rules | Inconsistent namespacing would force brittle type-name rules instead | M0 inventory |
| Whether engineers find the fluent API tolerable | D6 — team consent is a hard requirement, not a nice-to-have | M1 pilot feedback |
| False-positive rate on our actual code | Determines whether the Blocking tier is ever reachable | M1 pilot, two-sprint soak |

### 7.2 Validation gates

**Gate 1 — Spike (end of M0, Oct 29, 2026).** Reject or amend this ADR if the spike shows architecture load exceeding 30 seconds on our largest solution, or if namespace structure is too inconsistent to support namespace-level rules without extensive
per-solution customization.

**Gate 2 — Pilot (end of M1, Jan 8, 2027).** Reject or amend if any of the following hold:

- Engineers report the rules as net-negative to their workflow.
- The false-positive rate on Warning-tier rules exceeds roughly 10%.
- The architecture CI stage exceeds 90 seconds.
- The frozen baseline for the pilot solution is so large that it is not reviewable in a PR.

**Gate 2b — Campaign canary (end of cohort 1, Apr 9, 2027).** *New in revision 2.*
The campaign is the expensive, irreversible-feeling part of this decision, so it
gets its own gate. Halt the campaign and rework the tooling if, across the five
canary repositories, any of the following hold:

- More than one canary PR requires manual rework before it can merge.
- The tool modified a repository that was already failing to build.
- Median time from PR opened to merged exceeds two weeks — a signal that teams
  will not absorb 111 of these, regardless of how good the rules are.

**Gate 3 — Fleet (end of M4, May 28, 2027).** Downgrade to advisory-only across the fleet if teams are routinely requesting rule exceptions rather than fixing violations. That signals the rules, not the code, are wrong.

### 7.3 Success metrics

| Metric | Baseline | Target | Measured |
|---|---|---|---|
| Service repositories with architecture tests | 0 of ~111 | ≥ 80% | Nightly (automated) |
| Repositories covered by the required workflow | 0% | 100% | Nightly (automated) |
| Blocking rules enforced per repository | 0 | ≥ 10 (cohorts 1–2) | Monthly |
| Repositories >2 minor versions behind | n/a | < 10% | Nightly (automated) |
| Frozen baseline violations, fleet-wide | Not yet measurable | −25% | Quarterly |
| Campaign PRs merged without rework | n/a | ≥ 90% | Per cohort |
| Median architecture CI stage duration | n/a | < 90s | Per build |
| Rule exception requests per quarter | n/a | Trending to zero | Quarterly |

Note on interpretation: *violations caught pre-review* should **rise** initially, that means we are finding real problems, and then **fall**. Both directions are success, at different times. A flat line is the failure signal.

### 7.4 Revisit triggers

This ADR is reviewed if any of the following occur:

- ArchUnitNET reaches 1.0 with breaking API changes, or maintenance visibly stalls.
- Microsoft ships first-party architecture testing in the .NET SDK.
- Two or more teams request blanket exemption.
- The org ruleset is rejected or rolled back, removing the coverage guarantee.
- The campaign tool proves unable to handle the diversity of the 111 repositories.
- The quarterly rule review retires more rules than it adds, two reviews running.
- Architecture CI stage duration exceeds 90 seconds fleet-wide.

**Scheduled review: 2027-06-25** (end of M5), or on any trigger above.

---

## 8. Implementation Plan

Full detail in `01-archunitnet-adoption-plan.md` and `02-milestones-and-schedule.md`.

> **Schedule note.** Schedule revision 4 (2026-10-19) anchors the plan to a
> **confirmed pilot start of December 1, 2026**. Four working weeks from that
> date collide with the Dec 21 – Jan 1 shutdown, so M1 spans Dec 1 – Jan 8 with
> all build work due by **Fri Dec 18**; only the demo and feedback consolidation
> fall after the freeze.
>
> This is a net risk reduction. In revision 3 the shutdown fell inside
> shared-library development, where a slip past a hard checkpoint would have
> reached all 111 consumers. It now falls inside a single-repository pilot.
>
> The four weeks between the Oct 29 gate and the Dec 1 pilot are a funded
> preparation window, not a pause: classifying the 113 unidentified repositories,
> auditing namespaces fleet-wide, and spiking the campaign bot (M0.7–0.11).

| Phase | Window | Gate |
|---|---|---|
| **M0** Discovery & November preparation | Oct 6 – Nov 25, 2026 | Go/no-go Oct 29; 113 repos classified; campaign bot spiked |
| **M1** Pilot (one service repo) | **Dec 1, 2026 – Jan 8, 2027** | Green non-blocking pipeline, engineer feedback |
| **M2** Shared rule library v1.0.0 | Jan 11 – Feb 5, 2027 | Package published and consumed |
| **M3** Gating + org enforcement + template | Feb 8 – Mar 12, 2027 | Coverage measurable; new repos compliant |
| **M4** Automated campaign (3 cohorts) | Mar 15 – May 28, 2027 | ≥ 80% of 111+ repos covered |
| **M5** Promotion & close-out | May 31 – Jun 25, 2027 | Enforcement live fleet-wide |

Estimated effort: **~39 engineer-days** (initiative team) plus ~4 distributed
across repository owners. Licensing and infrastructure cost: $0.

> **Revision 2 changed this table.** Revision 1 estimated 12–16 engineer-days
> against an assumed handful of solutions, with M4 as manual waves of 2–4. At the
> measured fleet size that method is ~55 engineer-days for M4 alone. M3 also
> grows from 3 to 5 weeks to absorb org enforcement and to ship the repository
> template *before* the campaign.

**This ADR becomes *Accepted* only after Gate 2 (M1 pilot, Jan 8, 2027), not on approval to proceed.** A decision on Oct 29 authorizes November preparation and the December pilot, roughly eight engineer-days of exposure, and nothing more. The campaign and the org ruleset, the expensive and the politically sensitive parts respectively, are gated separately at Gate 2b (Apr 9, 2027) and at the M3b approval.

---

## 9. Open Questions

| # | Question | Owner | Needed by |
|---|---|---|---|
| Q1 | Is Cash Office / Money Rush the right pilot, or does its Nov–Dec release schedule make it a poor choice? | Tech leads | Oct 30, 2026 |
| Q2 | What is the authoritative root namespace convention across STME solutions? Rules depend on it | Architects | Oct 23, 2026 |
| Q3 | Who owns `Meijer.Stme.ArchitectureRules` long-term? Unowned shared packages rot | Tech leads | Dec 7, 2026 |
| Q4 | What is the exception process — how does a team legitimately suppress a rule, and who approves? | Tech leads | Jan 29, 2027 |
| Q5 | Do we gate on Azure DevOps, GitHub Actions, or both? Affects which pipeline template ships first | Platform | Nov 20, 2026 |
| Q6 | Does the Agent Skills library need a corresponding `architecture-tests` skill so Copilot generates compliant code *and* rules in house style? | Initiative lead | Mar 12, 2027 |
| Q7 | **Who owns the GitHub organisation ruleset, and will platform engineering accept it?** Without this the coverage guarantee in §5.9 does not exist | Platform / org admin | Oct 30, 2026 |
| Q8 | **What are the 113 unclassified repositories?** The campaign's target list and the ≥80% denominator both depend on the answer | Initiative lead | Oct 30, 2026 |
| Q9 | Do meijer-digital, meijer-merch and meijer-sce (443 further active C# repos) intend to adopt this? Affects whether the tooling is built STME-only or org-agnostic | Architects | Feb 5, 2027 |

---

## 10. Related Decisions and References

**Related STME artifacts**
- Agent Skills: `dotnet-developer`, `dotnet-code-review`, `cosmos-optimization`, `servicebus-optimization`, `azure-function-optimization` — this ADR makes a subset of their guidance mechanically enforceable
- `01-archunitnet-adoption-plan.md` — detailed plan and full rule catalog
- `02-milestones-and-schedule.md` — milestones, owners, critical path
- `04-leadership-brief.md` — business case and funding rationale

**External**
- ArchUnitNET — https://github.com/TNG/ArchUnitNET (Apache 2.0, v0.13.4)
- Documentation — https://archunitnet.readthedocs.io/en/latest/
- `FreezingArchRule` — https://github.com/TNG/ArchUnitNET/blob/main/ArchUnitNET/Fluent/Freeze/FreezingArchRule.cs
- Debug-artifact limitation — https://archunitnet.readthedocs.io/en/stable/limitations/debug_artifacts/
- Upstream Java ArchUnit — https://www.archunit.org/

---

## Changelog

| Date | Status | Note |
|---|---|---|
| 2026-10-06 | Proposed | Initial draft. Rebased on a confirmed Nov 1, 2026 pilot start; milestones run Oct 6, 2026 – May 14, 2027. |
| 2026-10-19 | Proposed (rev 3) | Pilot moved to Dec 1, 2026 at sponsor request. M0 extended to Nov 25 as a funded preparation window; M1 now spans the holiday freeze with a hard Dec 18 checkpoint; all later gates shift ~5 weeks (Gate 2 → Jan 8, Gate 2b → Apr 9, Gate 3 → May 28). Review date → Jun 25, 2027. Net risk reduction: the shutdown moves off the shared-library critical path. |
| 2026-10-19 | Proposed (rev 2) | GitHub inventory resolved the fleet-size unknown: 111+ service repositories, one per repo. Added §5.8 automated campaign, §5.9 org-level enforcement, §5.10 cross-repo rules out of scope. Added constraints C8–C9, Gate 2b, questions Q7–Q9. Effort 12–16 → ~38 engineer-days; end date May 14 → Jun 11, 2027. |
