# DL-010: shorter gallery, core comparison and native cohort

The gallery keeps its bounded19×5 footprint but moves work from five approach
steps to two, shortening the useful opening after a throw. Its new finite
source uses ordinary capacity: four units on selected seed66 and three on
seed67. Authored Pale hearing remains Window10. Focused native generation tests
passed **39/39**, with zero failures or skips. The subsequent core comparison
has **two Inconclusive cases**, retaining all18 arms and both seeds.

A final native adjacent selection passed **173/173**, with zero failed,
skipped or inconclusive cases, at17:59:53–18:00:03Z on2026-12-02. The exact
receipt is `final-adjacent.xml.gz`; this is a separate selection and overlaps
the earlier39/152 selections. The counts are not added into unique coverage,
promoted to a full-suite pass, or treated as another player outcome.

| Final adjacent selection | Passed |
| --- | ---: |
| Cold feeding-site builder | 39 |
| Authored Pale hearing policy | 8 |
| Hazard terrain | 11 |
| Underground density/layout | 44 |
| Scraper | 71 |
| Total for this selection | 173 |

## Core results retained

The cells below show total paid actions including pickup, endpoint HP and
carried RimeFlakes. Arrival is at the actual up-stair cell, not ascent. Dead
actors carry no output at the endpoint even when the source was exhausted.
`core-arms.csv` records every arm, source debit, acceptance and stopping reason.

| Seed / policy | Direct | Wait six | Throw |
| --- | --- | --- | --- |
| 66 / production10 | Arrived:15 actions,40HP,4 units | Arrived:21 actions,40HP,4 units | Arrived:16 actions,40HP,4 units |
| 66 / experimental fixed10 | Dead:13 actions | Dead:14 actions | Arrived:17 actions,40HP,4 units |
| 66 / experimental interval9 | Dead:8 actions | Arrived:21 actions,24HP,4 units | Arrived:17 actions,40HP,4 units |
| 67 / production10 | Dead:10 actions | Dead:13 actions | Dead:19 actions |
| 67 / experimental fixed10 | Dead:12 actions | Dead:20 actions | Dead:19 actions |
| 67 / experimental interval9 | Dead:9 actions | Dead:14 actions | Dead:16 actions |

The production core run establishes no diversion advantage: seed66 direct is
one action cheaper at the same HP/output; every seed67 arm dies. Experimental
fixed10 and interval9 meet the registered benefit rule on seed66, despite the
fixed10 branch having the same duration as production. Production loading
resets Brain.Rng; these are not matched-random-future causal trials. The
same-duration divergence and all seed67 negatives remain visible.

## Separate standalone native transfer

Run `d9b3115b397d47819cb7a236e924eb6f` completed **9/9 checks**, with zero failures
or errors. Actual native pickup, ground throw, original-dagger work, retreat,
ascent to `Overworld.10.11.11`, and in-session F5/F6 preserved four harvested
RimeFlakes,40HP and original dagger. Cost is **17 total paid actions**: one
pickup,15 arm actions to the stair, and one ascent. The exact Bone remains on
the source-zone landing[37,2]. This transfer precedes and is excluded from the
balanced cohort below; it is not an extra favorable cohort sample.

## Completed preregistered native cohort

`cohort-plan.json` declares nine runs before execution: three per strategy,
rotating their order across three blocks, all from the same exact acquisition
checkpoint. All nine finished; root confirmed Editor idle and replaced the
provisional aggregate with final per-run reports. No failure was replaced and
no further cohort was run. Success requires full finite output and original
dagger, alive actual ascent within the declared budget, and exact in-session
F5/F6 custody. All six verified completions passed9/9 with zero engine errors.

| Order | Strategy | Observed outcome | Total paid actions through ascent | HP after ascent |
| --- | --- | --- | ---: | ---: |
| 1 | Direct | Verified completion | 16 | 24 |
| 2 | Wait six | Reporting failure; terminal state unknown | Unknown; last recorded13 | Unknown; last recorded40 |
| 3 | Throw | Verified completion | 17 | 40 |
| 4 | Wait six | Reporting failure; terminal state unknown | Unknown; last recorded12 | Unknown; last recorded40 |
| 5 | Throw | Verified completion | 18 | 40 |
| 6 | Direct | Reporting failure; terminal state unknown | Unknown; last recorded12 | Unknown; last recorded12 |
| 7 | Throw | Verified completion | 18 | 40 |
| 8 | Direct | Verified completion | 16 | 2 |
| 9 | Wait six | Verified completion | 22 | 11 |

Verified completions are **throw3/3, direct2/3, wait-six1/3**. Every completed
arm retains four RimeFlakes and the original dagger; direct/wait retain the
Bone while throws leave it at the landing. Throw arm actions are15/16/16 plus
pickup and ascent; the latter two use one clearance wait. Direct arms use14;
the completed wait-six arm uses20. These are observed completions and costs
from one assisted geometry, not gameplay success probabilities or global
balance estimates.

Runs2,4,6 each record a fatal `NullReferenceException` in the witness `Snapshot`
called by `WorkActionObserved`, with report `complete:false`, `failures:2` and
`errors:0`. The first two fail during retreat/work after their last recorded
40HP snapshot; the direct failure's last snapshot is12HP. The terminal state
and final action count are unrecorded. **They are reporting failures, not
confirmed deaths.** Zero engine-error counters do not turn them into passes.
The exact reports/stacks are retained; a later reporting fix cannot replace
these nine observations.

## Boundaries and artifact custody

These runs use assisted starting placement and complete-map/body-aware routes.
Native pickup, throw, actual C-menu work and ascent use real input, with declared
menu-targeting assistance. Production load normalizes the imported graph and
resets AI RNG. Native presentation and bootstrap are outside the core fixture's
coverage. Neither the cohort nor the standalone is uncoached
discovery, a fresh-character journey, matched RNG futures or fresh-process
Continue. Finite harvest and one-unit Bone spending are real; no Bone recovery
is claimed. Core/native differences and the earlier failed five-unit native
transfer remain separate evidence, not overwritten by the shorter-gallery run.
No quiet-native outcome or new performance profile is included here.

The archive contains three exact XML receipts, both raw core reports, all eight
core recipe/checkpoint pairs, the preregistration and final cohort aggregate,
all nine final cohort reports, and the separate standalone report. Every recipe
hash matches its exact decompressed graph. Four representative PNGs are kept:
standalone aim/restored custody, and actual destination for the first completed
direct and throw cohort runs (orders1/3). Redundant frames are omitted, not
failures or reports. Twenty-four source/meta snapshots freeze the current
compiled clone's gallery, content, core/native instrumentation and quiet-work
scaffold; that scaffold is not evidence of a quiet native run. The bounded
manifest does not reconstruct the full project. `runs.json` records hashes,
source paths and outcomes; `SHA256SUMS` covers every file except itself.

This supplies a completed native diversion route and a small, explicitly
limited comparison. It does not establish a universally preferable diversion,
resolve the retained seed67 negative, or by itself close the flagship review.

## Later reporting safeguard

[Separate reporting-only qualification](reporting-followup/README.md) retains the
three unknown terminal states and fixes future missing-placement observations.
One additional native wait run and two controlled fixtures are explicitly outside
the nine-run cohort; original source snapshots remain immutable.
