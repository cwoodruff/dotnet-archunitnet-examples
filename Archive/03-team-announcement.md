# Team Message — ArchUnitNET Rollout

Two versions below: a short chat/Teams post, and a longer email to accompany the
plan documents. Use whichever fits the channel.

---

## Version A — Teams / Slack post (short)

> **Making our architecture rules actually enforceable**
>
> We have great .NET standards written down — layering, async hygiene, keeping
> Cosmos and Service Bus out of the domain. The problem is they only get enforced
> when the right reviewer happens to catch it.
>
> I'm proposing we adopt **ArchUnitNET**: architecture rules written as plain
> xUnit tests. Things like *"Domain must never reference the Cosmos SDK"* become a
> `[Fact]` that fails the build. Free, Apache 2.0, actively maintained.
>
> Three things I want you to know up front:
>
> 1. **No big-bang refactor.** We use `FreezingArchRule` to snapshot existing
>    violations. Legacy debt stays green. Only *new* violations fail. It's a
>    ratchet, not a cliff.
> 2. **Nothing blocks your PR for months.** Rules start Advisory → Warning →
>    Blocking, with a two-sprint soak at each step.
> 3. **You write the rules.** This is engineers encoding what we already tell each
>    other in reviews — not a policy handed down.
>
> Scale check: I inventoried our GitHub org this week. **meijer-stme has 231
> active C# repos, at least 111 of them deployable services.** That's why the
> rollout is an automated PR campaign rather than me asking 111 teams for a
> favour — every PR lands non-blocking, and your team merges it, not a bot.
>
> 📄 Full plan + schedule attached. Pilot is Cash Office, starting **Dec 1**.
>
> **What I need from you:** read the rule catalog in §3 and tell me which rules are
> wrong, missing, or would be annoying in practice. Comments by **Fri Oct 23**.

---

## Version B — Email (full)

**Subject:** ArchUnitNET — making our .NET architecture rules enforceable (feedback by Oct 23)

Team,

Attached are two documents: a detailed plan for adopting **ArchUnitNET** across
our .NET solutions, and a milestone schedule running from this week through mid-May.
There is also an ADR (ADR-0001) if you prefer the decision-record format.

Here is the short version, and what I need from you.

### The problem

Our architecture and coding standards live in three places: people's heads, PR
review comments, and markdown docs like the `dotnet-developer` and
`dotnet-code-review` skills. All three are useful. None of them is enforceable.

A document has never once failed a build.

So layering erodes one reasonable-looking PR at a time, we type the same review
comments over and over, and each solution slowly drifts toward its own private
set of conventions.

### The proposal

ArchUnitNET lets us write architecture rules as ordinary unit tests. It reads our
compiled assemblies, builds a dependency graph, and lets us assert against it:

```csharp
Types().That().ResideInNamespace("Meijer.Stme.*.Domain", true)
    .Should().NotDependOnAny(Types().That().ResideInAssembly("Microsoft.Azure.Cosmos"))
    .Because("domain logic must be testable without Azure");
```

That's it. It runs in `dotnet test` alongside everything else.

A few things it gives us that are genuinely hard to get otherwise:

- **Cycle detection.** One rule — `Slices().Matching("Meijer.Stme.CashOffice.(*)").Should().BeFreeOfCycles()` — protects the entire module graph, permanently.
- **SDK containment.** Enforce that only repositories touch Cosmos, only messaging adapters touch Service Bus. This makes our existing `cosmos-optimization` guidance structural instead of advisory.
- **Diagram-as-rule.** ArchUnitNET can read a PlantUML component diagram and enforce it. Our architecture diagrams stop being decoration and become tests.

It's free (Apache 2.0), actively maintained (v0.13.4 shipped this month), and has
first-class xUnit v2/v3, NUnit, and MSTest extensions.

### Why I think this matters more now than it would have two years ago

We are leaning hard into AI-assisted development — that's the whole point of
`stme-common-ai-foundation`. Copilot is excellent at local correctness and
completely indifferent to global architecture. A generated class will reference
whatever makes it compile.

When humans wrote every line, review throughput naturally throttled architectural
drift. As more code is drafted for us, review becomes the bottleneck and drift
accelerates. Our skills tell Copilot what good looks like. ArchUnitNET *verifies*
it. We already own half the pair.

### Three concerns you probably have, answered directly

**"Our legacy code will light up with hundreds of violations."**
Yes, it will. That's why we use `FreezingArchRule` from day one. It snapshots
existing violations into a committed `arch-baseline.json` and passes. From then
on, new violations fail; existing ones stay green until someone fixes them. When
a violation is fixed it's automatically removed from the file, so the baseline
can only ever shrink. Nobody is being asked to stop feature work and refactor.

**"This is going to block my PRs over naming nitpicks."**
No. Rules ship in three tiers — Advisory (logged only), Warning (reported, doesn't
fail), Blocking (fails the build). A rule only reaches Blocking after running
clean for two sprints. Naming rules may never get there, and that's fine. The
Blocking tier is reserved for things that genuinely hurt: layering violations,
dependency cycles, deprecated crypto, SDK leakage.

**"More process handed down from above."**
The rule catalog is in §3 of the plan and it's a draft written by an engineer,
for review by engineers. Rules are proposed and reviewed like any other code, in
a shared repo, with a quarterly review to retire the ones that turned out to be
annoying. If a rule is fighting a legitimate refactor, the rule is wrong.

### How big is this actually? I measured.

I ran an inventory against our GitHub org this week rather than guessing:

| meijer-stme, 2026-10-19 | Count |
|---|---|
| Active C# repositories | 231 |
| Web / API services | 67 |
| Azure Functions services | 37 |
| Other service repos | 7 |
| **Deployable services (floor)** | **111** |
| Unclassified by name | 113 |

That is roughly ten times what the first version of this plan assumed, and it
changes the rollout method completely.

### The plan in one paragraph

Discovery through October, then November spent on preparation — classifying the
repos we could not identify by name, auditing namespaces, and proving a bot can
do the onboarding. The pilot runs on **Cash Office / Money Rush from December 1
to January 8** (it spans the holiday freeze, so all the real work lands before
Dec 18). If it goes well we extract the rules into a shared
`Meijer.Stme.ArchitectureRules` package in January; in February and early March
we turn on gating, ship the repo template, and make fleet coverage measurable;
from mid-March an **automated PR campaign** onboards the 111+ repositories in
three cohorts; and we close out in late June.

Total cost: about 39 engineer-days, and $0 in licensing.

### What this means for your repo specifically

At some point between late March and the end of May, **a bot will open a pull
request on your repository.** Here is exactly what it does and does not do:

- It adds an architecture test project, a CI workflow, and a frozen baseline of
  your existing violations.
- The baseline means **none of your current code has to change.** Existing
  violations stay green.
- The PR lands **advisory** — nothing in your build starts failing.
- **You merge it, not the bot.** Nothing is force-pushed to your default branch.
- If your repo does not build cleanly before the change, the tool skips it and
  tells me. "The architecture bot broke our build" will never be a true
  statement.
- Blocking enforcement comes later, per cohort, after two clean sprints — and
  only for rules that have proved they do not generate noise.

### What I need from you

1. **Read §3 of the plan — the rule catalog.** That's the part that actually
   affects your day. Tell me which rules are wrong, which are missing, and which
   would be genuinely annoying in practice. I would much rather hear it now than
   in February.
2. **Tell me if Cash Office is the wrong pilot.** I picked it because it's active,
   well understood, and already has domain skills. Happy to be argued out of it —
   and if its release calendar makes November bad, I need to know this week.
3. **Tell me what our root namespace convention actually is.** Most of the draft
   rules key off something like `Meijer.Stme.*.Domain`. If our solutions don't
   agree on this, the rules get brittle fast and I'd rather find out during
   discovery than during the pilot.
4. **Volunteer if you want to be the pilot engineer.** It's roughly 20% time for
   four weeks starting December 1, and you'll end up owning a piece of tooling
   every STME service repo uses.
5. **Tell me if your repo is unusual.** Non-standard namespaces, an odd build, a
   service that isn't really a service. I would rather hear it now than have the
   campaign tool discover it in March.

Comments by **Friday, October 23** please — I'm taking this to leadership on
**Thursday, October 29**, and I want it to reflect the team's view rather than
just mine.

Thanks,
Chris

---

**Attachments**
- `01-archunitnet-adoption-plan.md` — detailed plan and rule catalog
- `02-milestones-and-schedule.md` — milestones, dates, and dependencies
- `05-adr-0001-archunitnet.md` — the decision record (Proposed)

**Key dates**
- Fri Oct 23 — your feedback due
- Thu Oct 29 — leadership go/no-go
- **Tue Dec 1 — pilot starts**
- Fri Jan 8 — pilot complete
- Fri Mar 12 — gating live, repo template ships
- Mar 29 – May 28 — automated campaign reaches your repo
- Fri Jun 25 — initiative closes

**Reference**
- ArchUnitNET: https://github.com/TNG/ArchUnitNET
- Docs: https://archunitnet.readthedocs.io/en/latest/
