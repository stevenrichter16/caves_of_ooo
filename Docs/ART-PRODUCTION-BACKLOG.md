# Art production backlog

This is the handoff between production sessions. Read the [director's workflow](AUTONOMOUS-ART-DIRECTOR.md), [standards](SPRITE-AND-ANIMATION-STANDARDS.md) and [decision library](ARTISTIC-DECISION-LIBRARY.md) before taking a row.

## Current run

| Field | Current value |
| --- | --- |
| Scope | Wildlife pilot, ten existing creatures in two batches of five |
| Starting point | Fetched `origin/main` at `c2bdd13ecbe874cb560cbcd47f0401ed2c538fde` on 2026-12-29. Baseline for both batches. |
| Production branch | `art/wildlife-pilot` in a separate full worktree. Resume from its newest checkpoint. |
| Progress | **A still in progress. B active.** Both batches have full baseline and candidate gameplay covering all 100 gestures. The B3 playback fixes passed the focused and broad tests. The web beside the player and frame timings remain open. |
| Next action | Retest silk beside the player and in the cave. Close the direct interaction, save and pacing evidence. Rotate by 23:20 UTC on 2026-12-29. |
| Last checkpoint | [B3 films and third read](ArtReviews/Wildlife/B/Iteration.md#third-gameplay-review) on build `163efb2f9`. [A11 films and studies](ArtReviews/Wildlife/A/Iteration.md#low-gecko-and-field-fly-in-play) on `b475fdee7`. |

These creatures already have **100 named idle behaviors**. Review the existing art and improve the weakest reads. Keep working poses and check for regressions across each creature's ten behaviors. Each row gives a specific question for the first viewing. It does not assert a defect.

**Persistent goal.** Audit all 100 existing idles, correct demonstrated misreads, verify native gameplay, save isolation and frame pacing, and publish evidence for both groups of five on this branch. Continue through both groups without routine sign-off. Stop at verified or retained rows, or document each independently irreducible blocker. Creative approval and a merge to `main` remain with the user.

**Rotation · 2026-12-29.** The user set a two-hour limit per batch of creature iterations. A had already exceeded the limit when the instruction arrived at 21:44 UTC. The active work moved to B. Count the current B window from 21:20 UTC, just before its first preflight. Switch by 23:20 UTC if it remains open. Do not add an eleventh subject to this pilot.

## Wildlife queue

Use the [behavior manifest](../Tools/Live16x24/Wildlife/behaviors.json) for exact names and order. Each camera mark below is a starting point from the [archived wildlife shoot](https://github.com/stevenrichter16/caves_of_ooo/blob/d4fca7366c410b8904c6d2c7b3a5d0e5fd938632/Docs/Verification/WorldVisualPass/Atmosphere/Wildlife.md). That shoot used a separate save, seed 65, tick 3610 and a subject three cells east of the mark. Prefix the zone suffix with `Overworld.` to get the zone ID. These are staged coordinates. Verify ordinary encounters separately and record the actual conditions.

| ID | Batch | Blueprint | Zone and camera mark | First gesture to inspect | What should a viewer see? | Status | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- |
| W01 | A | `ReedbackGrazer` | `11.3.0` (23, 14) | Clover Tug | Does the muzzle pull against the plant while the feet stay planted? | Still in progress | [First look and films](ArtReviews/Wildlife/A/Iteration.md#recognition-before-labels) |
| W02 | A | `Furrowstalker` | `11.3.0` (14, 12) | Cricket pounce | Can you follow the crouch, forepaws and landing through crop cover? | Still in progress | [First look and films](ArtReviews/Wildlife/A/Iteration.md#recognition-before-labels) |
| W03 | A | `GinFrog` | `16.8.0` (33, 6) | Throat Drums | Does the throat expand independently of the head and waterline? | Still in progress | [First look and films](ArtReviews/Wildlife/A/Iteration.md#recognition-before-labels) |
| W04 | A | `Riverwarden` | `16.8.0` (29, 6) | Basking Gape | Can you see the lower jaw open against the bank? Do water-only cues stay in shallows? | Still in progress | [First look and films](ArtReviews/Wildlife/A/Iteration.md#recognition-before-labels) |
| W05 | A | `PrickleBrowGecko` | `2.3.0` (39, 11) | Tail Lure | Is the moving tail tip distinct from the head and background? | Still in progress | [First look and films](ArtReviews/Wildlife/A/Iteration.md#recognition-before-labels) |
| W06 | B | `BrittleHound` | `16.13.0` (40, 12) | Salt pan howl | Does a lifted muzzle and stretched throat convey a howl with sound off? | In production | [B3 review](ArtReviews/Wildlife/B/Iteration.md#third-gameplay-review) · [Studies](ArtReviews/Wildlife/B/Studies/README.md) |
| W07 | B | `SimaSteward` | `2.3.0` (29, 10) | Scatter seeds | Can you trace the seeds back to the bird and distinguish them from a hazard? | In production | [B3 review](ArtReviews/Wildlife/B/Iteration.md#third-gameplay-review) · [Studies](ArtReviews/Wildlife/B/Studies/README.md) |
| W08 | B | `GroveLanternMoth` | `6.5.0` (37, 9) | Shed Lantern Dust | Can you follow the wings and body through the glowing dust? | In production | [B3 review](ArtReviews/Wildlife/B/Iteration.md#third-gameplay-review) · [Studies](ArtReviews/Wildlife/B/Studies/README.md) |
| W09 | B | `CaveBat` | `2.3.0` (19, 8) | Roost Inversion | Can you tell which end is the head through the turn and folded pose? | In production | [B3 review](ArtReviews/Wildlife/B/Iteration.md#third-gameplay-review) · [Studies](ArtReviews/Wildlife/B/Studies/README.md) |
| W10 | B | `GiantSpider` | `6.5.0` (26, 17) | Spinning Wheel | Can you distinguish the working legs and the silk from a vibrating outline? | In production | [B3 review](ArtReviews/Wildlife/B/Iteration.md#third-gameplay-review) · [Studies](ArtReviews/Wildlife/B/Studies/README.md) |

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
