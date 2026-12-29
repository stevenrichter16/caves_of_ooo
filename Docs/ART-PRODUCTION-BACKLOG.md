# Art production backlog

This is the handoff between production sessions. Read the [director's workflow](AUTONOMOUS-ART-DIRECTOR.md), [standards](SPRITE-AND-ANIMATION-STANDARDS.md) and [decision library](ARTISTIC-DECISION-LIBRARY.md) before taking a row.

## Current run

| Field | Current value |
| --- | --- |
| Scope | Wildlife pilot, ten existing creatures in two batches of five |
| Starting point | Fetched `origin/main` at `c2bdd13ecbe874cb560cbcd47f0401ed2c538fde` on 2026-12-29. Baseline for both batches. |
| Production branch | `art/wildlife-pilot` in a separate full worktree. Resume from its newest checkpoint. |
| Progress | **A active. B still in progress.** All 100 actions have matched films. B has one matched timing pair, state and save checks, an assessment and three new source studies. Neither batch has user approval. |
| Next action | Recheck A on the shared renderer from `52d2df405`. Validate the current ordinary, hostile, feeding, neighboring and return cases, cross-version saves and frame timings. Switch by 01:15 UTC on 2026-12-30 if unfinished. |
| Last checkpoint | [B3 films and B4 interaction retest](ArtReviews/Wildlife/B/README.md) on builds `163efb2f9` and `52d2df405`. [A11 films and studies](ArtReviews/Wildlife/A/Iteration.md#low-gecko-and-field-fly-in-play) on `b475fdee7`. |

These creatures already have **100 named idle behaviors**. Review the existing art and improve the weakest reads. Keep working poses and check for regressions across each creature's ten behaviors. Each row gives a specific question for the first viewing. It does not assert a defect.

**Persistent goal.** Audit all 100 existing idles, correct demonstrated misreads, verify native gameplay, save isolation and frame pacing, and publish evidence for both groups of five on this branch. Continue through both groups without routine sign-off. Stop at verified or retained rows, or document each independently irreducible blocker. Creative approval and a merge to `main` remain with the user.

**Rotation · 2026-12-29.** The user set a two-hour limit per batch of creature iterations. A had already exceeded the limit when the instruction arrived at 21:44 UTC. The active work moved to B. The first B window ran from 21:20 to 23:15 UTC. Work switched back to A at 23:15 UTC, before the limit. Do not add an eleventh subject to this pilot.

**B handoff.** The [B4 review](ArtReviews/Wildlife/B/README.md), [measured route](ArtReviews/Wildlife/B/Checks.md#frame-times) and [50-action guide](ArtReviews/Wildlife/B/Motion.md) are ready. The second route overlapped an unrelated Unity process and was discarded. Finish the repeated route independently of footage. On returning to B, test the [raised seed release, hooked grip, far wrist and fly approach](ArtReviews/Wildlife/B/Studies/README.md#focused-alternatives-after-the-adjacent-web-check) at native scale with a new viewer. Keep the passing howl and moth gestures as controls. Repeat the ordinary, neighbor, save and performance checks on any new build before closing the rows.

## Wildlife queue

Use the [behavior manifest](../Tools/Live16x24/Wildlife/behaviors.json) for exact names and order. Each camera mark below is a starting point from the [archived wildlife shoot](https://github.com/stevenrichter16/caves_of_ooo/blob/d4fca7366c410b8904c6d2c7b3a5d0e5fd938632/Docs/Verification/WorldVisualPass/Atmosphere/Wildlife.md). That shoot used a separate save, seed 65, tick 3610 and a subject three cells east of the mark. Prefix the zone suffix with `Overworld.` to get the zone ID. These are staged coordinates. Verify ordinary encounters separately and record the actual conditions.

| ID | Batch | Blueprint | Zone and camera mark | First gesture to inspect | What should a viewer see? | Status | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- |
| W01 | A | `ReedbackGrazer` | `11.3.0` (23, 14) | Clover Tug | Does the muzzle pull against the plant while the feet stay planted? | In production | [First look and films](ArtReviews/Wildlife/A/Iteration.md#recognition-before-labels) |
| W02 | A | `Furrowstalker` | `11.3.0` (14, 12) | Cricket pounce | Can you follow the crouch, forepaws and landing through crop cover? | In production | [First look and films](ArtReviews/Wildlife/A/Iteration.md#recognition-before-labels) |
| W03 | A | `GinFrog` | `16.8.0` (33, 6) | Throat Drums | Does the throat expand independently of the head and waterline? | In production | [First look and films](ArtReviews/Wildlife/A/Iteration.md#recognition-before-labels) |
| W04 | A | `Riverwarden` | `16.8.0` (29, 6) | Basking Gape | Can you see the lower jaw open against the bank? Do water-only cues stay in shallows? | In production | [First look and films](ArtReviews/Wildlife/A/Iteration.md#recognition-before-labels) |
| W05 | A | `PrickleBrowGecko` | `2.3.0` (39, 11) | Tail Lure | Is the moving tail tip distinct from the head and background? | In production | [First look and films](ArtReviews/Wildlife/A/Iteration.md#recognition-before-labels) |
| W06 | B | `BrittleHound` | `16.13.0` (40, 12) | Salt pan howl | Does a lifted muzzle and stretched throat convey a howl with sound off? | Still in progress | [Assessment](ArtReviews/Wildlife/B/README.md#w06--brittle-hound) · [Checks](ArtReviews/Wildlife/B/Checks.md) |
| W07 | B | `SimaSteward` | `2.3.0` (29, 10) | Scatter seeds | Can you trace the seeds back to the bird and distinguish them from a hazard? | Still in progress | [Assessment](ArtReviews/Wildlife/B/README.md#w07--sima-steward) · [Checks](ArtReviews/Wildlife/B/Checks.md) |
| W08 | B | `GroveLanternMoth` | `6.5.0` (37, 9) | Shed Lantern Dust | Can you follow the wings and body through the glowing dust? | Still in progress | [Assessment](ArtReviews/Wildlife/B/README.md#w08--grove-lantern-moth) · [Checks](ArtReviews/Wildlife/B/Checks.md) |
| W09 | B | `CaveBat` | `2.3.0` (19, 8) | Roost Inversion | Can you tell which end is the head through the turn and folded pose? | Still in progress | [Assessment](ArtReviews/Wildlife/B/README.md#w09--cave-bat) · [Checks](ArtReviews/Wildlife/B/Checks.md) |
| W10 | B | `GiantSpider` | `6.5.0` (26, 17) | Spinning Wheel | Can you distinguish the working legs and the silk from a vibrating outline? | Still in progress | [Assessment](ArtReviews/Wildlife/B/README.md#w10--giant-spider) · [Checks](ArtReviews/Wildlife/B/Checks.md) |

The initial batches follow the archived reel so comparisons are easy to reproduce. After the baseline, move the most consequential mistakes forward. Prioritize misleading threats, collisions or targets, then common identification errors, then cosmetic polish. Use observed encounters for frequency. Record any changes to batch order and keep IDs stable.

## Status and resumption

| Status | What it means | Next move |
| --- | --- | --- |
| Unaudited | No current gameplay judgment | Capture a baseline and record the first read. |
| Needs redesign | A specific misread is reproducible | Identify the smallest change that could solve it. |
| In production | An edit or alternative is underway | Save the source and identify the next comparison. |
| Still in progress | The current batch reached the two-hour limit with open checks or changes. | Save the tested revision, evidence and exact pending items. Switch batches. |
| Under independent review | The candidate is ready for critique | Collect observations, fix failures and replay the same shot. Identify any self-review explicitly. |
| Integrated and verified | A candidate passed its applicable gameplay and technical checks on the production branch | Link evidence and queue it for user review. |
| Retained | The existing version passed the same review without requiring an edit | Link the baseline and explain what already reads well. |
| Blocked | A required check or edit cannot proceed | Record the cause, attempted recovery and exact next step. Continue other rows. |
| Approved | The user explicitly accepted this version and scope | Link the decision and protect the accepted features. |

Update the row, progress and next action together. Resume at the active batch recorded above. Follow the two-hour switch rule even if the prior batch has open work. Reopen a row if feedback or a shared change invalidates the evidence. Preserve the prior approved version. Only **Integrated and verified**, **Retained** and **Approved** count toward pilot completion. Pending user review does not block the next batch.

## Review record

Append one compact entry per subject or link the row to a record in its batch report. Use paths relative to the repository or accessible download links. Group repeated setup and test results at batch level.

| Record | What to include |
| --- | --- |
| Identity | Stable ID, baseline and tested candidate revisions, editable sources, blueprint, regional variants |
| First read | Intended cue, closest confusion, actual observation, review method and failed frames |
| Revision | Changes tried, why the selected one worked, rejected alternatives and preserved features |
| Evidence | Matched gameplay, neutral lineup, real-time clip, keyframes, test results and relevant frame timings |
| Disposition | Current status, remaining limits, next action and any explicit user decision |

### Future work

After the pilot, propose the next five subjects from captured problems. Keep later batches separate until the user extends the scope. Recheck any leads from historical coverage lists or review clips in current gameplay.
