# Leadership Brief — Architecture Governance Through Automated Testing

**Initiative:** ArchUnitNET adoption across STME .NET solutions
**Prepared by:** Chris Woodruff, STME Engineering
**Date:** October 19, 2026 (revision 3)
**Decision requested by:** October 29, 2026
**Pilot start (contingent on approval):** December 1, 2026

---

> **Revision note — the number has changed, and you should know why before
> anything else in this document.**
>
> The first version of this brief asked for 12–16 engineer-days. That estimate
> assumed STME maintained a modest number of .NET solutions. On October 19 we
> ran an actual inventory of our GitHub organisation. It found **231 active C#
> repositories in meijer-stme, of which at least 111 are deployable services.**
>
> The work is the same work. There is roughly ten times more of it than the
> original estimate assumed. The revised ask is **~38 engineer-days**, and the
> rollout method changes from manual onboarding to an automated campaign —
> because doing it the originally described way would cost 55 engineer-days for
> that phase alone and would not finish.
>
> We would rather correct this now than discover it in March.

## The Ask, Up Front

Approve a nine-month initiative to make STME's .NET architecture standards
automatically enforced by our build pipelines instead of manually enforced by
code review, across **111+ service repositories**.

- **Licensing cost:** $0 (Apache 2.0 open source)
- **Infrastructure cost:** $0 (existing CI, Azure Artifacts, and GitHub org)
- **Engineering cost:** ~38 engineer-days across eight months — about 34 for the
  initiative team, ~4 distributed across repository owners
- **Decision needed by Oct 29:** approval to proceed at the revised scope,
  1–2 engineers at ~20% for Nov–Feb, and agreement in principle to
  organisation-level enforcement
- **Why Oct 29:** the pilot begins November 1. Approval authorises the pilot —
  about five engineer-days of exposure — not the full programme.

---

## 1. Why — The Business Case

### 1.1 What we are actually protecting against

Software architecture doesn't fail dramatically. It erodes — one reasonable-looking
pull request at a time. Each individual shortcut is defensible. The cumulative
effect is a system where:

- Changes that should take days take weeks, because everything touches everything.
- Estimates become unreliable, because the blast radius of any change is unknown.
- Onboarding is slow, because the real structure doesn't match the documented one.
- Rewrites start being proposed, because incremental change stops feeling viable.

By the time architecture erosion is visible on a roadmap, it is expensive. The
cheapest possible moment to catch a layering violation is the minute it is
written — not in a design review eighteen months later.

### 1.1b The scale we are actually governing

| meijer-stme, measured 2026-10-19 | Count |
|---|---|
| Active C# repositories | 231 |
| — Web / API services | 67 |
| — Azure Functions services | 37 |
| — Other service repositories | 7 |
| **Deployable services (floor)** | **111** |
| — Unclassified by naming convention | 113 |

One service per repository. The 111 is a floor: classifying the remaining 113
repositories is the first task of discovery, and the realistic range is 111–231.

Two implications leadership should take from this table. First, **no human is
tracking architecture across 111 repositories** — that is not a criticism of
anyone, it is arithmetic. Second, any solution that requires per-repository
manual effort is not a solution at this scale.

### 1.2 Our current control is a human one

Today, STME's architecture standards are enforced by code review. That means
enforcement quality depends on **who reviewed the PR that day** and how much time
they had. Our standards are well documented — but a document cannot fail a build.

This has three costs:

| Cost | Detail |
|---|---|
| **Inconsistency** | The same violation is caught in one repo and missed in another |
| **Senior engineer time** | Our most experienced people spend review cycles on mechanical checks instead of design and mentoring |
| **Non-repeatability** | Knowledge leaves when people leave; a departing architect takes the rulebook with them |

### 1.3 Why this is more urgent than it was two years ago

STME is investing significantly in AI-assisted development — that is the entire
purpose of our `stme-common-ai-foundation` repository, and it is delivering real
velocity gains.

But AI coding assistants have a specific, well-understood characteristic: they are
excellent at *local* correctness and indifferent to *global* architecture. A
generated class will reference whatever dependency gets it compiling.

This changes the economics of governance:

> When humans wrote every line, review throughput naturally throttled
> architectural drift. As AI drafts an increasing share of our code, human review
> becomes the bottleneck — and architectural drift accelerates past our ability to
> catch it by reading.

**The controls have to scale with the code volume.** That means executable
guardrails, not documents. This initiative is the natural and necessary
counterpart to our AI investment: our Agent Skills tell Copilot what good looks
like; ArchUnitNET *verifies* it. Approving this protects the value of the AI
investment we have already made.

### 1.4 Secondary benefits

- **Audit and compliance.** "Deprecated cryptography is not used anywhere in our
  codebase" becomes a demonstrable, continuously-verified build artifact rather
  than an assertion.
- **Onboarding.** New engineers learn boundaries from immediate, automated
  feedback rather than from a reviewer's memory.
- **M&A / vendor code intake.** Any inherited codebase can be assessed against our
  standards in hours.
- **Objective architecture-debt metric.** For the first time we can put a number on
  architecture debt and trend it quarterly.

---

## 2. What — The Solution

**ArchUnitNET** is an open-source library that expresses architecture rules as
ordinary automated tests. It reads our compiled .NET assemblies, builds a
dependency graph, and verifies rules against it.

In practice, a rule looks like this:

```csharp
Types().That().ResideInNamespace("Meijer.Stme.*.Domain", true)
    .Should().NotDependOnAny(Types().That().ResideInAssembly("Microsoft.Azure.Cosmos"))
    .Because("domain logic must be testable without Azure");
```

That runs in our existing test suite, in our existing pipelines. No new
infrastructure, no new vendor, no new agent on a build server.

**Maturity:** ArchUnitNET is the C# port of ArchUnit, the de facto standard for
architecture testing in the Java ecosystem. Maintained by TNG Technology
Consulting, Apache 2.0 licensed, currently at v0.13.4 (released this month).

**A note on what it is not:** this is not a code-style tool and does not replace
our linters or analyzers. It governs *structure* — dependency direction, module
boundaries, cycles, SDK containment. It is a net, not a wall: it will not catch
every possible violation, and it is not a substitute for design review. It is a
high-leverage automation of the checks we already perform manually.

---

## 3. How — The Approach

The delivery approach is deliberately conservative. The risk in an initiative like
this is not technical failure; it is **team rejection**. Three design decisions
address that directly.

### 3.1 Prove it on one repository before asking anyone to commit

Discovery, then a four-week pilot beginning **November 1** on a single service
repository (recommended: a Cash Office / Money Rush service). If the pilot does
not demonstrate value we stop, having spent roughly five engineer-days. The pilot
repository also becomes the reference implementation the later campaign
replicates, so it earns its cost twice.

### 3.2 Freeze existing debt rather than demanding a refactor

The most common way an initiative like this dies is switching on a rule, surfacing
400 violations in a legacy system, and asking teams to stop delivering features to
fix them.

ArchUnitNET's `FreezingArchRule` prevents that. On first run it snapshots existing
violations to a committed baseline file and passes. From then on:

- **New** violations fail the build.
- **Existing** violations remain green until someone chooses to fix them.
- Once fixed, a violation is permanently removed from the baseline.

It is a ratchet. Architecture debt can only decrease. **No team is ever asked to
pause delivery to adopt this.** That single mechanism is what makes brownfield
adoption realistic, and it is the reason I am confident recommending this.

### 3.3 Earn the right to block builds

Rules ship in three tiers and are promoted only after they prove themselves:

| Tier | CI behavior | Promotion criteria |
|---|---|---|
| **Advisory** | Logged only | Gathering data |
| **Warning** | Reported, does not fail | Clean for two sprints |
| **Blocking** | Fails the PR build | Approved by tech leads |

Nothing blocks a pull request until late January, and only for rules that have run
noise-free for two sprints. The Blocking tier is reserved for material issues —
layering violations, dependency cycles, deprecated cryptography, SDK leakage —
never for naming preferences.

### 3.4 Roll out by automation, not by willpower

This is the change that distinguishes this revision from the last.

Onboarding 111 repositories by hand — the method the first brief implied — is
~55 engineer-days, roughly four times the originally approved budget, spread
across dozens of teams who did not ask for it. It would stall.

Instead, the five changes each repository needs are entirely mechanical, so we
script them. A campaign tool opens a pull request on each repository, in three
cohorts of roughly 5, 40, and 66. Four safeguards make this acceptable rather
than alarming:

- **Every PR lands advisory.** Nothing starts failing because a bot merged.
- **Humans merge.** The tool opens PRs; owning teams review and merge them.
- **It fails safe.** If a repository was already broken, it is skipped and
  reported — never "fixed" by a bot.
- **Cohorts, not a blast.** A template defect caught in cohort 1 costs five
  repositories instead of the fleet.

Cost: ~13 engineer-days instead of ~55, and it actually completes.

### 3.5 Make coverage measurable, because it no longer is

At ten repositories you can see which ones have architecture tests. At 111 you
cannot. Two failure modes appear that do not exist at small scale: a repository
that never adopts, and a repository that quietly deletes its tests to make a
build green. Neither is hypothetical; both are the normal end state of voluntary
adoption at scale.

Three controls, all built in M3:

1. **A GitHub organisation ruleset** requiring the architecture workflow on .NET
   service repositories. Note carefully: it requires the workflow to *run*, not
   to pass. Teams keep control of their own rules and tiers.
2. **A nightly inventory** recording, per repository, whether the rule package is
   present, which version, and how much architecture debt remains.
3. **A version-lag policy** — no more than two minor versions behind — so 111
   repositories do not drift into enforcing 111 different architectures.

This is the one part of the initiative that needs a decision outside engineering:
the ruleset requires platform/org admin approval.

### 3.6 Make it permanent, not a project

The initiative ends by removing itself from the critical path:

- A shared, versioned `Meijer.Stme.ArchitectureRules` package so every repository
  gets identical guardrails and improvements ship as a version bump. Across 111
  independent repositories this package is the *only* consistency mechanism.
- A `dotnet new` service template with architecture tests pre-wired — shipped
  **before** the campaign, so new repositories stop arriving non-compliant while
  we onboard the existing ones.
- A new `architecture-tests` Agent Skill so Copilot itself scaffolds and explains
  rules in our house style.
- A quarterly rule review — roughly two hours — so rules that stop earning their
  keep get retired.

---

## 4. Timeline and Investment

| Phase | Window | Effort | Outcome |
|---|---|---|---|
| **M0** Discovery & November preparation | Oct 6 – Nov 25, 2026 | ~4 days | Go/no-go Oct 29; 113 repos classified; bot spiked |
| **M1** Pilot | **Dec 1, 2026 – Jan 8, 2027** | ~3 days | Proven on one repository |
| **M2** Shared rule library | Jan 11 – Feb 5, 2027 | ~5 days | v1.0.0 published |
| **M3** Gating + org enforcement + template | Feb 8 – Mar 12, 2027 | ~11 days | Coverage measurable; new repos compliant |
| **M4** Automated campaign (3 cohorts) | Mar 15 – May 28, 2027 | ~13 days | ≥80% of 111+ repos covered |
| **M5** Promotion & close-out | May 31 – Jun 25, 2027 | ~3 days | Enforcement live fleet-wide |

**Total: ~39 engineer-days** (initiative team) plus ~4 distributed across
repository owners. Ongoing cost after June is approximately two hours per quarter
plus an unattended nightly job.

> **On the December pilot start.** Four working weeks from December 1 collide
> with the holiday shutdown, so the pilot spans Dec 1 – Jan 8 with all build work
> due by Dec 18. This is a net risk *reduction*: in the previous schedule the
> shutdown fell inside shared-library development, where a slip would have
> reached all 111 repositories. It now falls inside a single-repository pilot.

### 4.1 Where the increase went

| | First brief | This brief |
|---|---|---|
| Assumed fleet size | a handful of solutions | **111+ repositories** |
| Rollout method | manual, 0.5 day each | automated campaign |
| Coverage enforcement | not addressed | org ruleset + nightly inventory |
| Phase 4 cost | ~0.5 day × *n* | ~13 days total |
| **Total** | 12–16 days | **~38 days** |

Had we kept the original manual method at the real fleet size, Phase 4 alone
would be ~55 engineer-days. The increase from 16 to 38 buys roughly ten times the
coverage that was originally scoped, and the automation is reusable by any other
Meijer organisation that adopts this later — meijer-digital, meijer-merch and
meijer-sce together hold a further 443 active C# repositories.

There is a natural off-ramp at every milestone gate. The largest amount we can
spend before the first genuine go/no-go decision is about five engineer-days.

**Calendar note.** Two fixed shutdowns sit inside this schedule and have been
absorbed rather than ignored: Thanksgiving (Nov 26–27) falls in the pilot's final
week, and the Dec 21 – Jan 1 freeze falls inside shared-library development. M1
and M2 are each given extra calendar time to preserve their working weeks. No
effort estimate has increased.

---

## 5. What Success Looks Like

| Metric | Baseline (Oct 2026) | Target (Jun 2027) |
|---|---|---|
| Service repositories with automated architecture tests | 0 of ~111 | ≥ 80% |
| Repositories covered by the required workflow | 0% | 100% of classified service repos |
| Enforced blocking rules per repository | 0 | ≥ 10 (cohorts 1–2) |
| Repositories >2 minor versions behind the rule package | n/a | < 10% |
| Architecture debt (frozen violations, fleet-wide) | Not currently measurable | −25% |
| Median architecture-test CI stage duration | n/a | < 90 seconds |

Two deliberate honesty adjustments. Fleet debt targets **−25%, not −40%**: at
111 repositories most will have been enforcing rules for weeks, not months, by
the close-out report. And that metric is *not currently measurable at all* — the
aggregator that makes it computable is itself an M3 deliverable.

A closing report against these metrics is delivered June 25, 2027.

---

## 6. Risks and How They Are Managed

| Risk | Impact | Mitigation |
|---|---|---|
| **Team perceives it as imposed bureaucracy** — the primary risk | High | Rules authored and reviewed by engineers, not mandated; Advisory-first tiering; team feedback gate before the leadership decision |
| **Legacy violation flood stalls adoption** | High | `FreezingArchRule` baseline from day one; no team ever pauses delivery |
| **Brittle rules fight legitimate refactors and erode trust** | High | Prefer namespace/assembly-level rules over type-name rules; two-sprint soak; quarterly retirement review |
| **Build-time regression** | Medium | Architecture load happens once per suite; runs as a separate early CI stage; duration is a tracked metric |
| **Key-person dependency** | Medium | Named library maintainer plus a champion per solution; all documentation in the shared repo |
| **Initiative stalls after initial enthusiasm** | Medium | M5 explicitly removes manual steps via template and skill; quarterly cadence is part of the plan, not an afterthought |

**Honest limitations:** ArchUnitNET analyzes compiled IL, so it requires Debug-configuration
builds for full fidelity, cannot see dependencies through compile-time constants,
and has edge cases with generics. These are documented, mitigated in our pipeline
templates, and do not materially affect the value case.

---

## 7. Decisions Requested

| # | Decision | Needed by |
|---|---|---|
| 1 | **Re-approve** the initiative at the revised scope: Oct 2026 – Jun 2027, ~39 engineer-days, 111+ repositories | Oct 29, 2026 |
| 2 | Confirm a Cash Office / Money Rush service as the pilot repository | Oct 30, 2026 |
| 3 | Allocate 1–2 engineers at ~20% for Nov 2026 – Feb 2027 | Oct 30, 2026 |
| 4 | **Agree in principle** to organisation-level enforcement, and identify the platform/org admin who owns the GitHub ruleset | Oct 30, 2026 |
| 5 | Approve an internal Azure Artifacts package for the rule library | Jan 11, 2027 |
| 6 | Ratify the policy that Blocking-tier violations fail PR builds | Mar 12, 2027 |

Decisions 1–4 are needed now: they unblock **November preparation** and the
**December 1 pilot start**.
Decision 4 is new in this revision and is the one that needs someone outside
engineering: the ruleset cannot be configured by the initiative team alone, and
raising it in February rather than October is the most likely way this slips.

---

## 8. Recommendation

Approve at the revised scope. The cost is still small and still capped, the
off-ramps are still frequent and cheap, and the two mechanisms that normally sink
initiatives like this both have concrete technical answers: the legacy violation
flood is handled by baseline freezing, and the rollout cost is handled by
automation rather than by asking 111 teams for a favour.

The honest framing: we got the fleet size wrong, we found out by measuring rather
than by assuming, and we are telling you in October instead of March. The
underlying case has not weakened — it has strengthened, because 111 repositories
with no automated architectural control is a materially larger exposure than the
handful we thought we were governing.

Most importantly, this is the control layer that our AI-assisted development
strategy needs in order to scale safely. We have invested in making our engineers
faster. This ensures that speed compounds into a maintainable system rather than
an expensive one.

---

### Appendix — Supporting Documents

- `01-archunitnet-adoption-plan.md` — full technical plan and rule catalog
- `02-milestones-and-schedule.md` — milestone detail, dependencies, critical path
- `03-team-announcement.md` — engineering team communication
- `05-adr-0001-archunitnet.md` — architecture decision record (Proposed)

### Appendix — References

- ArchUnitNET: https://github.com/TNG/ArchUnitNET (Apache 2.0)
- Documentation: https://archunitnet.readthedocs.io/en/latest/
- Upstream Java project: https://www.archunit.org/
