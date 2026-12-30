# ArchUnitNET Rollout — Milestones and Schedule

**STME Engineering, Meijer**
**Schedule revision:** 4 (pilot moved to December 1, 2026)
**Revised:** October 19, 2026
**Plan start:** Tuesday, October 6, 2026
**Pilot start:** Tuesday, December 1, 2026
**Plan end:** Friday, June 25, 2027
**Fleet size:** 111+ service repositories (meijer-stme), one service per repo
**Owner:** Chris Woodruff
**Companion document:** `01-archunitnet-adoption-plan.md`

> **Revision 4 note — pilot moved to December 1, 2026.**
>
> Four working weeks from December 1 runs straight into the Dec 21 – Jan 1
> shutdown, so **M1 spans Dec 1 – Jan 8** with all substantive build work
> completing by Dec 18. Only the demo and feedback consolidation sit after the
> freeze. Every later milestone shifts by about five weeks; the plan now ends
> **Jun 25, 2027**. Effort is unchanged at ~38 engineer-days.
>
> **Two consequences worth reading before the dates.**
>
> 1. **The holiday freeze moves off the critical path.** In revision 3 it fell
>    inside M2, shared-library development, where a slip past a hard Dec 18
>    checkpoint cost three weeks and would have reached all 111 consumers. It now
>    falls inside M1, a single-repository pilot, which tolerates a pause far
>    better. This is a genuine risk reduction, not just a reshuffle.
> 2. **November is now a preparation window, not dead time.** The four weeks
>    between the Oct 29 gate and the Dec 1 pilot are spent on work that was
>    already on the critical path: classifying the 113 unidentified repositories,
>    auditing namespaces across the fleet, and a throwaway spike proving the
>    campaign is automatable (M0.7–0.11).
>
> **Note on approval scope.** Because November is now inside the initiative, a
> go/no-go on Oct 29 authorises roughly **8 engineer-days** of exposure rather
> than 5. The off-ramp is still before any shared package, any org policy, and
> any change to another team's repository.
>
> ---
>
> **Revision 3 note — rescope, not a rebase.**
>
> A repository inventory on 2026-10-19 found **231 active C# repositories in
> meijer-stme, of which at least 111 are deployable services**. Revision 2
> assumed a handful of multi-service solutions. Consequences:
>
> - **M3 expands from 3 to 5 weeks** and absorbs two new workstreams:
>   organisation-level coverage enforcement, and the repository template —
>   which must ship *before* the fleet campaign so new repos stop arriving
>   non-compliant.
> - **M4 becomes an automated pull-request campaign in three cohorts**, not
>   hand-onboarding in waves of 2–4. At the old rate, 111 repositories was
>   ~55 engineer-days; automated it is ~13.
> - **M5 shrinks** to tier promotion and close-out, because the template and
>   Agent Skill already shipped in M3.
> - **Budget moves from 12–16 to ~38 engineer-days.**
>
> *(Revision 3's dates were superseded by revision 4 above.)*

---

## Timeline at a Glance

```
2026                                                             2027
Oct     Nov      Dec      Jan      Feb      Mar      Apr      May      Jun
│       │        │        │        │        │        │        │        │
├───M0──────────┤│        │        │        │        │        │        │  Discovery + prep
│       │        ├───M1───┤        │        │        │        │        │  Pilot ◄ Dec 1
│       │        │        ├──M2────┤        │        │        │        │  Rule Library
│       │        │        │        ├──M3────┤        │        │        │  Gate + Org + Template
│       │        │        │        │        ├────────M4───────┤        │  Automated Campaign
│       │        │        │        │        │        │        ├──M5───┤  Promote & Close
                          ▲                          ▲
                   holiday freeze              cohorts: 5 → 40 → 66+
                   Dec 21 – Jan 1
                   (now inside the pilot,
                    off the critical path)
```

---

## M0 — Discovery and Preparation
**Oct 6 – Nov 25, 2026 (7.4 working weeks)**

*Extended in revision 4. With the pilot moved to December, November becomes a
preparation window rather than dead time. Everything scheduled in November is
work that is needed regardless of the pilot's outcome, so none of it is
speculative.*

### Before the gate
| # | Deliverable | Owner | Due |
|---|---|---|---|
| 0.1 | ~~Inventory of STME .NET solutions~~ **Done 2026-10-19: 231 active C# repos, 111+ services** | Initiative lead | ✔ Oct 19 |
| 0.2 | Throwaway spike: run ArchUnitNET against the largest service; record real violation counts and architecture load time | Pilot engineer | Fri Oct 23 |
| 0.3 | Draft rule catalog v0 with severity tiers | Initiative lead | Fri Oct 23 |
| 0.4 | Team feedback window closes on the rule catalog | STME engineers | Fri Oct 23 |
| 0.5 | Leadership brief delivered; go/no-go decision; ADR-0001 decision | Initiative lead | Thu Oct 29 |
| 0.6 | Pilot repository confirmed; engineers allocated | Tech leads | Fri Oct 30 |

**Milestone gate — Oct 29:** Go/no-go with real violation numbers, named pilot
repository, named engineers.
**Gate 1 rejection criteria** (ADR-0001 §7.2): architecture load > 30s on the
largest service, or namespace structure too inconsistent to support
namespace-level rules.

### After the gate — November preparation
| # | Deliverable | Owner | Due |
|---|---|---|---|
| 0.7 | **Classify the 113 repositories that did not match a naming convention** — service or library? Fixes the campaign's target list and the ≥80% denominator | Initiative lead | Fri Nov 13 |
| 0.8 | **Fleet namespace audit** across the classified services — at 111 repositories this is the difference between one shared rule set and 111 bespoke ones *(Q2)* | Architects | Fri Nov 20 |
| 0.9 | **Campaign tooling spike** — throwaway proof that a bot can scaffold, build and open a PR on three real repositories | Campaign engineer | Fri Nov 20 |
| 0.10 | Platform/org admin identified and engaged for the GitHub ruleset *(Q7)* | Initiative lead | Fri Nov 20 |
| 0.11 | Pilot environment ready; engineer onboarded | Pilot engineer | Wed Nov 25 |

*Thanksgiving break: Nov 26–27.*

> **Why this is preparation and not padding.** Deliverables 0.7–0.9 were already
> on the critical path for M3 and M4. Doing them in November de-risks the two
> largest unknowns in the plan — how many repositories there really are, and
> whether the campaign is automatable — before a single rule is written.

---

## M1 — Pilot Implementation
**Dec 1, 2026 – Jan 8, 2027 (3.8 working weeks)**
*Recommended pilot: a Cash Office / Money Rush service repository*
*Holiday freeze: Dec 21 – Jan 1. No scheduled work.*

> **All substantive build work completes before Dec 18.** Only the demo and
> feedback consolidation sit after the freeze, so a two-week pause costs
> momentum rather than progress.

| # | Deliverable | Owner | Due |
|---|---|---|---|
| 1.1 | `*.ArchitectureTests` project created; `TngTech.ArchUnitNET` 0.13.4 + xUnit v3 extension wired | Pilot engineer | Fri Dec 4 |
| 1.2 | Architecture fixture with single-load pattern; runtime measured against the < 90s target | Pilot engineer | Fri Dec 4 |
| 1.3 | Layering + cycle rules implemented (Blocking tier candidates) | Pilot engineer | Fri Dec 11 |
| 1.4 | Naming, async hygiene, SDK containment rules (Warning tier) | Pilot engineer | Fri Dec 11 |
| 1.5 | `FreezingArchRule` baseline generated and committed (`arch-baseline.json`) | Pilot engineer | Wed Dec 16 |
| 1.6 | CI stage added — **non-blocking**, Debug configuration | Pilot engineer | Fri Dec 18 |
| — | *Holiday freeze — Dec 21, 2026 – Jan 1, 2027* | — | — |
| 1.7 | Team demo: walk through a real violation caught by the suite | Initiative lead | Wed Jan 6 |
| 1.8 | Feedback captured; rule catalog revised to v1 | Initiative lead | Fri Jan 8 |

**Milestone gate — Jan 8:** Green pipeline on the pilot repository, ~15 rules
live, documented engineer feedback.
**Gate 2 rejection criteria** (ADR-0001 §7.2): engineers report net-negative
workflow impact; Warning-tier false-positive rate > ~10%; CI stage > 90s;
baseline too large to review in a PR.
**On passing this gate, ADR-0001 moves from Proposed to Accepted.**

> **Hard internal checkpoint: Fri Dec 18.** Deliverables 1.1–1.6 must be done.
> Anything that slips past that date slips a full three weeks, not one.

---

## M2 — Shared Rule Library
**Jan 11 – Feb 5, 2027 (4 working weeks)**

*No holiday interruption. In revision 3 this phase straddled the shutdown and
carried a hard Dec 18 checkpoint; the December pilot start moved that risk out
of the critical path — see the revision 4 note.*

| # | Deliverable | Owner | Due |
|---|---|---|---|
| 2.1 | `Meijer.Stme.ArchitectureRules` repository scaffolded | Library maintainer | Fri Jan 15 |
| 2.2 | Pilot rules extracted into composable, layout-parameterised API | Library maintainer | Fri Jan 22 |
| 2.3 | Package CI/CD + publish pre-release to internal Azure Artifacts feed | Library maintainer | Fri Jan 22 |
| 2.4 | Rule-effectiveness tests — every rule proven able to fail | Library maintainer | Fri Jan 29 |
| 2.5 | Rule reference docs — every rule with rationale and "how to fix" | Library maintainer | Fri Jan 29 |
| 2.6 | Pilot re-pointed at the package (proves the consumption model) | Pilot engineer | Wed Feb 3 |
| 2.7 | **v1.0.0 released** | Library maintainer | Fri Feb 5 |

**Milestone gate — Feb 5:** v1.0.0 on the feed, consumed by the pilot, fully
documented, with evidence that each rule can actually fail.

---

## M3 — Gating, Org Enforcement, and the Template
**Feb 8 – Mar 12, 2027 (5 weeks) · ~11 engineer-days**

*Expanded from 3 weeks in revision 2. Three workstreams run in parallel; 3b and
3c are new and are what make a 111-repository rollout possible at all.*

### 3a · Gating the pilot
| # | Deliverable | Owner | Due |
|---|---|---|---|
| 3.1 | Blocking tier promoted to build-failing on the pilot repo | Pilot engineer | Fri Mar 5 |
| 3.2 | Branch policy / required check configured | Pilot engineer | Fri Mar 5 |
| 3.3 | ADR-0001 updated to Accepted with real pilot evidence | Initiative lead | Fri Mar 12 |
| 3.4 | Rule exception process defined (how to suppress, who approves) | Tech leads | Fri Mar 12 |
| 3.5 | Golden pipeline templates published (Azure DevOps + GitHub Actions) | Library maintainer | Fri Feb 26 |

### 3b · Organisation-level coverage enforcement *(new)*
| # | Deliverable | Owner | Due |
|---|---|---|---|
| 3.6 | GitHub ruleset requiring the architecture workflow on .NET service repos | Platform / org admin | Fri Feb 26 |
| 3.7 | Nightly inventory job — package presence, version, workflow, baseline size | Campaign engineer | Fri Mar 5 |
| 3.8 | Baseline aggregator; fleet architecture-debt metric becomes computable | Campaign engineer | Fri Mar 5 |
| 3.9 | Version-lag policy ratified (max 2 minor versions) + Renovate enabled | Tech leads | Fri Mar 12 |

### 3c · Template and Agent Skill, moved ahead of the campaign *(new ordering)*
| # | Deliverable | Owner | Due |
|---|---|---|---|
| 3.10 | `dotnet new` service template with architecture tests pre-wired | Library maintainer | Fri Mar 5 |
| 3.11 | `architecture-tests` Agent Skill in `stme-common-ai-foundation` | Initiative lead | Fri Mar 12 |

**Milestone gate — Mar 12:** pilot PRs genuinely blocked; fleet coverage
measurable; new repositories compliant by default.

> **Why 3c moved earlier.** Shipping the template at the end, as revision 2 did,
> means onboarding 111 existing repositories while new non-compliant ones keep
> appearing. Close the inflow before draining the backlog.

---

## M4 — Automated Fleet Campaign
**Mar 15 – May 28, 2027 (11 weeks, three cohorts) · ~13 engineer-days**

*Replaces "waves of 2–4 solutions". Hand-onboarding 111 repositories at the
revision-2 rate would be ~55 engineer-days and would not finish.*

Each campaign run is: discover → scaffold → build → baseline → open PR → report.
Every PR lands **advisory (non-blocking)**, so no team's build breaks because a
bot merged something. Repositories that were already broken are skipped and
reported, never "fixed" by the bot.

### Campaign tooling · Mar 15 – Mar 26
*Shortened because the November spike (M0.9) already proved the approach.*

| # | Deliverable | Owner | Due |
|---|---|---|---|
| 4.1 | Campaign tool hardened: idempotent, fails safe, batched, human-merge | Campaign engineer | Fri Mar 26 |
| 4.2 | Run log + dashboard wired to the M3.7 nightly inventory | Campaign engineer | Fri Mar 26 |

### Cohort 1 — Canary (~5 repositories) · Mar 29 – Apr 9
| # | Deliverable | Due |
|---|---|---|
| 4.3 | 5 canary repos onboarded, hand-held, tool defects fixed | Fri Apr 9 |

**Gate 2b — campaign canary (ADR-0001 §7.2).** Halt and rework if more than one
canary PR needs manual rework, if the tool touched an already-broken repository,
or if median open-to-merge time exceeds two weeks.

### Cohort 2 — Core (~40 repositories) · Apr 12 – May 7
| # | Deliverable | Due |
|---|---|---|
| 4.4 | Highest-traffic services onboarded, advisory tier | Fri Apr 30 |
| 4.5 | Cohort 1 promoted to Blocking (two-sprint soak complete) | Fri May 7 |

### Cohort 3 — Remainder (~66+ repositories) · May 10 – May 28
| # | Deliverable | Due |
|---|---|---|
| 4.6 | Remaining repos onboarded, including those classified in M0.7 | Fri May 21 |
| 4.7 | Coverage report: % of service repos reporting; stragglers triaged | Fri May 28 |

**Milestone gate — May 28:** ≥80% of STME .NET service repositories covered and
reporting to the dashboard.
**Gate 3 criterion** (ADR-0001 §7.2): if teams routinely request rule exceptions
rather than fixing violations, downgrade the fleet to advisory-only — that
signals the rules are wrong, not the code.

---

## M5 — Promotion and Close-out
**May 31 – Jun 25, 2027 (4 weeks) · ~3 engineer-days**

*Shrunk from revision 2: the template and Agent Skill already shipped in M3c.*

| # | Deliverable | Owner | Due |
|---|---|---|---|
| 5.1 | Cohort 2 promoted to Blocking tier | Tech leads | Fri Jun 25 |
| 5.2 | PlantUML diagram-as-rule for one flagship service | Pilot engineer | Fri Jun 25 |
| 5.3 | Fleet coverage + architecture-debt baseline report published | Campaign engineer | Fri Jun 18 |
| 5.4 | Quarterly rule-review cadence established; first review scheduled | Tech leads | Wed Jun 23 |
| 5.5 | Closing report to leadership against success metrics | Initiative lead | Fri Jun 25 |

**Milestone gate — Jun 25:** enforcement live across the fleet; initiative moves
to steady state. Cohort 3 promotes on its own soak schedule in Q3.

---

## Steady State — from June 28, 2027

| Cadence | Activity |
|---|---|
| Every PR | Blocking-tier architecture tests run automatically |
| Nightly | Inventory job reports coverage, version drift, baseline size |
| Monthly | Fleet debt trend and version-lag exceptions reviewed by tech leads |
| Quarterly | Rule review — promote, demote, retire, add. ~2 hours |
| Per new repository | Template supplies architecture tests; org ruleset enforces the workflow |

---

## Critical Path and Dependencies

```
M0.5 (go/no-go, Oct 29)
  └─> M0.7–0.11 (November preparation)   ── classify repos, audit namespaces, spike the bot
        └─> M1 (pilot, Dec 1 – Jan 8)    ── becomes the reference the campaign replicates
              └─> M2.7 (rule package v1.0.0, Feb 5)
                    ├─> M3a (gating, Feb 26)
                    ├─> M3b (org enforcement, Mar 12)  ── coverage becomes measurable
                    └─> M3c (template, Mar 12)         ── inflow of new repos closed
                          └─> M4.1 (campaign tool, Mar 26)
                                └─> M4.3 cohort 1 (Apr 9)   ── Gate 2b
                                      └─> M4.4 cohort 2 (Apr 30)
                                            └─> M4.6 cohort 3 (May 21)
                                                  └─> M5 (promotion, Jun 25)
```

**Hard dependencies:**
- M2 cannot start before M1.8 — extracting unvalidated rules produces a bad library, and at 111 consumers a bad library is 111 bad repositories.
- M3a gating must not precede the ratified policy — never gate builds before the rules of engagement are agreed.
- **M3c (template) must ship before M4 starts.** Otherwise new non-compliant repositories arrive faster than the campaign onboards old ones.
- **M3b (inventory) must ship before M4 starts.** Without it there is no way to know which repositories the campaign missed.
- M4 cohorts are strictly sequential: a template defect found in cohort 1 costs 5 repositories, in cohort 3 it costs 66.
- Tier promotions require a full two-sprint soak; do not compress.
- **M1.1–1.6 must complete by Dec 18** or the holiday freeze converts a one-week slip into a three-week slip. This is now the only deadline the shutdown threatens, and it sits on a single repository rather than on the shared package.

---

## Schedule Risks

| Risk | Window | Mitigation |
|---|---|---|
| **Holiday freeze now sits inside the pilot** | Dec 21 – Jan 1 | All build work due Dec 18; only demo and feedback fall after. Lower risk than revision 3, where the freeze hit the shared package |
| **Momentum loss between the Oct 29 gate and the Dec 1 pilot** | November | November carries real deliverables (M0.7–0.11), not a pause; team feedback round stays Oct 23 so attention is not lost |
| **Pilot restarts cold after a two-week break** | Jan 4 | Demo scheduled Wed Jan 6, two days after return; nothing requiring deep context is scheduled in that week |
| Pilot reveals larger violation counts than expected | M1 | Freeze baseline absorbs it; scope stays fixed |
| Engineer allocation slips | M0–M1 | Escalate at the Oct 29 gate, not later |
| Namespace inconsistency forces brittle type-name rules | M0.3 | Explicit Gate 1 rejection criterion — resolve before the pilot, not during it |
| Competing release priorities | M4 | Cohorts are independent — reorder repositories freely |
| **M3 is now the heaviest milestone (11 days) and lands in Q1 planning** | Jan–Feb | Three parallel workstreams with different owners; 3b needs platform/org admin time booked in December |
| **Campaign PR fatigue across 111 repositories** | M4 | Three cohorts, not one blast; every PR advisory on arrival; PR body states exactly what changed |
| **The 113 unclassified repos turn out to be mostly services** | M0 | Cohort 3 deliberately sized to absorb overflow; coverage target is a percentage, not a count |
| **Org ruleset requires an approval this initiative does not own** | M3b | Raise with platform/org admin at the Oct 29 gate, not in February |

---

## Key Dates Summary

| Date | Event |
|---|---|
| **Tue Oct 6, 2026** | Initiative starts (discovery) |
| **Fri Oct 23, 2026** | Team feedback on rule catalog closes |
| **Thu Oct 29, 2026** | Leadership go/no-go; ADR-0001 decision |
| **Nov 2 – Nov 25, 2026** | Preparation: classify 113 repos, namespace audit, campaign spike |
| **Tue Dec 1, 2026** | **Pilot starts** |
| **Fri Dec 18, 2026** | Hard checkpoint: all pilot build work done before the freeze |
| **Fri Jan 8, 2027** | Pilot complete; ADR-0001 → Accepted |
| **Fri Feb 5, 2027** | Shared rule library v1.0.0 |
| **Fri Mar 12, 2027** | Gating live; org enforcement active; template shipped |
| **Fri Apr 9, 2027** | Campaign cohort 1 (canary) complete — Gate 2b |
| **Fri Apr 30, 2027** | Campaign cohort 2 (~40 core services) complete |
| **Fri May 28, 2027** | Campaign complete; ≥80% fleet coverage |
| **Fri Jun 25, 2027** | Initiative complete; steady state begins |

---

## Revision History

| Rev | Date | Change |
|---|---|---|
| 1 | 2026-08-24 | Initial schedule. Aug 24 start, Sep 7 pilot, Feb 26 2027 end. |
| 2 | 2026-10-06 | Rebased on confirmed Nov 1, 2026 pilot start. M0 expanded to 3.5 weeks. M1 and M2 extended in calendar terms to absorb Thanksgiving and the holiday freeze. Plan end moves to May 14, 2027. |
| 4 | 2026-10-19 | **Pilot moved to Dec 1, 2026.** M0 extended to Nov 25 as a preparation window; M1 spans the holiday freeze with a hard Dec 18 checkpoint; all later milestones shift ~5 weeks. Plan end Jun 11 → Jun 25, 2027. Effort unchanged. Net risk *reduction*: the freeze moves off the shared-library critical path. |
| 3 | 2026-10-19 | **Rescoped for 111+ service repositories** after a GitHub inventory. M3 expands to 5 weeks and gains org-level enforcement plus the template (moved ahead of the campaign). M4 becomes an automated three-cohort PR campaign. M5 shrinks to promotion and close-out. Plan end moves to Jun 11, 2027; budget 12–16 → ~38 engineer-days. |
