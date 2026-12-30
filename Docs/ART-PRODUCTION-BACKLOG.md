# Art production backlog

This is the handoff between production sessions. Read the [director's workflow](AUTONOMOUS-ART-DIRECTOR.md), [standards](SPRITE-AND-ANIMATION-STANDARDS.md) and [decision library](ARTISTIC-DECISION-LIBRARY.md) before taking a row.

## Current run

| Field | Current value |
| --- | --- |
| Scope | Original ten-creature pilot (A and B), followed by C and D at the user's direction. Use five wildlife subjects per group. |
| Starting point | Fetched `origin/main` at `c2bdd13ecbe874cb560cbcd47f0401ed2c538fde` on 2026-12-29. Baseline for A and B. C starts at pilot checkpoint `3604e522c`. |
| Production branch | `art/wildlife-pilot` in a separate full worktree. Resume from its newest checkpoint. |
| Progress | **All four groups have been worked on. B remains in progress after the BR9 contact pass.** Choose each animal’s strongest native pose. New animation work is confined to attacks. Preserve the other gestures and the restored A14 poses. No candidate has user approval. |
| Next action | Continue to C with W11–W15 from the latest pilot checkpoint. Establish which attacks actually fire. Preserve the working bill, legs, fork and sting when the evidence supports them. Test the contact body part through the player’s hand and pack, released poses and actual wounds. Rotate to A and then D before returning to B. Give each group at most two hours of active work. |
| Last checkpoint | [BR9 controls, field encounters, film and reviews](ArtReviews/Wildlife/B/Contacts/README.md) at `706c8a3c6`, [BR9 verification](ArtReviews/Wildlife/B/Contacts/Checks/README.md). [D5 films, angles, saves and timing](ArtReviews/Wildlife/D/README.md) on `1c3007a6c`, [private study results](ArtReviews/Wildlife/D/Studies/Replay/README.md), [restoration retest](ArtReviews/Wildlife/D/Checks/OriginalA/README.md) and [motion findings](ArtReviews/Wildlife/D/Studies/Readback/README.md). Restored the pre-direction runtime from `e9de244d3`. [Horizontal facing study](ArtReviews/Wildlife/A/Profiles/README.md) archived. [A14 matched films and review](ArtReviews/Wildlife/A/README.md) on `e9de244d3`. [C4 player and save checks](ArtReviews/Wildlife/C/Checks.md) in `bb545081f`. [C4 films and field studies](ArtReviews/Wildlife/C/Studies/C4/README.md) on `79e8bd43e`. [C2 revisions](ArtReviews/Wildlife/C/Studies/C2/README.md) on `336561af8`. [C1 controlled and natural checks](ArtReviews/Wildlife/C/Studies/README.md) on `c97b95f45`. [B3 films and B4 interaction retest](ArtReviews/Wildlife/B/README.md) on builds `163efb2f9` and `52d2df405`. [A11 films and studies](ArtReviews/Wildlife/A/Iteration.md#low-gecko-and-field-fly-in-play) on `b475fdee7`. |

The first ten creatures already have **100 named idle behaviors**. Review the existing art and improve the weakest reads. Keep working poses and check for regressions across each creature's ten behaviors. For C, capture existing rest and any active animation before developing the same ten-gesture format. Each row gives a specific question for the first viewing. It does not assert a defect.

**Persistent goal.** Preserve the prior 100-action audit and the separate C extension. The user changed the immediate scope to the strongest pose for each creature and attacking animations only. Carry the [lessons](ArtReviews/Wildlife/Lessons.md) between batches. Keep the real combat result, saves and timing intact. Publish verified checkpoints to the pilot branch. Only the user can accept an artwork or authorize merging to main.

**Rotation · 2026-12-29.** The user set a two-hour limit per batch of creature iterations. A had already exceeded the limit when the instruction arrived at 21:44 UTC. The active work moved to B. The first B window ran from 21:20 to 23:15 UTC. A short A retest began at 23:15. The user corrected the order and explicitly sent the work to C at 23:16:55 UTC. Stop the unfinished A replay and the queued B timing repeat. **Give every batch a first pass before returning to any earlier batch.** At the two-hour limit record remaining items, mark unfinished rows Still in progress and move forward. The existing two batches remain recoverable.

**Rotation · 2026-12-30.** The first C window ended at 01:15:26 UTC, before the 01:16:55 UTC limit. The [C4 review](ArtReviews/Wildlife/C/README.md) covers all 50 new gestures. The 27 older textures and 100 earlier actions are intact. Four timing attempts overlapped other Unity work, two on each build. Only the separate successful control is reported. Rerun the five C4 scenes, standard route and full-paint comparison on returning to C. Do not use these data as a candidate speed claim.

**Current focus.** From 02:16 UTC, prioritize sprite recognition and attack contact. Earlier outstanding idle instructions below are historical. Preserve the editable drawings and the old films without further idle iterations.

**A combat handoff.** The user withdrew forced horizontal facing at 03:05 UTC and requested the [A14 poses](ArtReviews/Wildlife/A/Profiles/Authored.png). Retire the [PA1 experiment](ArtReviews/Wildlife/A/Profiles/README.md). Start any attack from the restored drawing and recover to the same stance. Check vertical approaches, contact timing, target loss, held bites and frame cost separately.

**Previous A handoff.** [A14](ArtReviews/Wildlife/A/Studies/Fourteen/README.md) has 50 matched actions, a lower back for the gecko and new digging and washing paws. [A13](ArtReviews/Wildlife/A/Studies/Thirteen/README.md) preserves the earlier art on the same renderer. Preserve the corrected harvest tests. The calf can still resemble an extension of the muzzle. [Try the first clod](ArtReviews/Wildlife/A/Studies/Fourteen/Dig/README.md), check ground under the gecko’s front foot and preserve the tail gap. Complete the supplemental player and timing checks. The user has requested D next.

**B attack study.** Started 04:34:20 UTC on December 30 at `fed1012d4` with a cutoff of 06:34:20. [BR9](ArtReviews/Wildlife/B/Contacts/README.md) covers all eight directions, five generated or placed encounters with queued input, 30 save loads and [timing](ArtReviews/Wildlife/B/Contacts/Checks/README.md#frame-times). All five remain in progress. Retain the raised wrist and high abdomen pending review. Resolve the cold hound frame, steward tip behind the pack, pale moth’s east strike in dust, bat’s wrist on the return and leg-versus-jaw ambiguity in the spider. The [two-input counter](ArtReviews/Wildlife/B/Contacts/Field/Mark/README.md) still has a partly covered marker. Test a real resident east bite for the poison display and trace the small recovery transform before changing it. [Lessons](ArtReviews/Wildlife/Lessons.md#b--who-acted-and-who-was-hurt) carry the failed trials and checks to other groups.

**B handoff.** The [B4 review](ArtReviews/Wildlife/B/README.md), [measured route](ArtReviews/Wildlife/B/Checks.md#frame-times) and [50-action guide](ArtReviews/Wildlife/B/Motion.md) are ready. The second route overlapped an unrelated Unity process and was discarded. Finish the repeated route independently of footage. On returning to B, test the [raised seed release, hooked grip, far wrist and fly approach](ArtReviews/Wildlife/B/Studies/README.md#focused-alternatives-after-the-adjacent-web-check) at native scale with a new viewer. Keep the passing howl and moth gestures as controls. Repeat the ordinary, neighbor, save and performance checks on any new build before closing the rows.

**C handoff.** [C4](ArtReviews/Wildlife/C/README.md) is the latest gameplay candidate. The [player checks](ArtReviews/Wildlife/C/Checks.md) include the pre-C and new save round trips, interacting neighbors, day and night bodies, wet ownership, moving actors, ordinary intervals, direction, injury and visibility. Keep the [seven source comparisons](ArtReviews/Wildlife/C/Studies/Next/Pairs/README.md) separate. Preserve the Magpie’s existing bill and ankle. Test the thinner lifted hind web, the supported shield and the fork opening over ground. Leave the Viper hook open, soften the heel below the sting and restore the length of the oil stroke while keeping the dark row above the toe. Verify the scorpion’s front against the recurring hooked-head misread. Repeat moving weather and traveler contact on both sides before selecting changes. Finish the 1920×1080 route on matching builds and retest any regressions.

**D handoff.** [D5](ArtReviews/Wildlife/D/README.md) keeps the requested Batch A poses. The field evidence includes ten held-mark attempts, two passive waits per nonaggressor, 83 directed actions plus a repeat, ten cross-build loads and 68 paint comparisons. All five remain in progress. The [two further trials](ArtReviews/Wildlife/D/Studies/Replay/README.md) stayed in isolated players. Use the shorter wing on the return, test two occupied neighbors, and check the opposite grip before integrating. Treat first-use performance separately. See [the two routes](ArtReviews/Wildlife/D/Checks/README.md) for the cold strike and late travel steps.

## Wildlife queue

Use the [behavior manifest](../Tools/Live16x24/Wildlife/behaviors.json) for exact names and order. Each camera mark below is a starting point from the [archived wildlife shoot](https://github.com/stevenrichter16/caves_of_ooo/blob/d4fca7366c410b8904c6d2c7b3a5d0e5fd938632/Docs/Verification/WorldVisualPass/Atmosphere/Wildlife.md). That shoot used a separate save, seed 65, tick 3610 and a subject three cells east of the mark. Prefix the zone suffix with `Overworld.` to get the zone ID. These are staged coordinates. Verify ordinary encounters separately and record the actual conditions.

| ID | Batch | Blueprint | Zone and camera mark | First gesture to inspect | What should a viewer see? | Status | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- |
| W01 | A | `ReedbackGrazer` | `11.3.0` (23, 14) | Clover Tug | Does the muzzle pull against the plant while the feet stay planted? | Still in progress | [Attack review](ArtReviews/Wildlife/A/Profiles/README.md) · [A14 assessment](ArtReviews/Wildlife/A/README.md#w01--reedback-grazer) · [Key poses](ArtReviews/Wildlife/A/Sheets/W01.png) |
| W02 | A | `Furrowstalker` | `11.3.0` (14, 12) | Cricket pounce | Can you follow the crouch, forepaws and landing through crop cover? | Still in progress | [Attack review](ArtReviews/Wildlife/A/Profiles/README.md) · [A14 assessment](ArtReviews/Wildlife/A/README.md#w02--furrowstalker) · [Key poses](ArtReviews/Wildlife/A/Sheets/W02.png) |
| W03 | A | `GinFrog` | `16.8.0` (33, 6) | Throat Drums | Does the throat expand independently of the head and waterline? | Still in progress | [Attack review](ArtReviews/Wildlife/A/Profiles/README.md) · [A14 assessment](ArtReviews/Wildlife/A/README.md#w03--gin-frog) · [Key poses](ArtReviews/Wildlife/A/Sheets/W03.png) |
| W04 | A | `Riverwarden` | `16.8.0` (29, 6) | Basking Gape | Can you see the lower jaw open against the bank? Do water-only cues stay in shallows? | Still in progress | [Attack review](ArtReviews/Wildlife/A/Profiles/README.md) · [A14 assessment](ArtReviews/Wildlife/A/README.md#w04--riverwarden) · [Key poses](ArtReviews/Wildlife/A/Sheets/W04.png) |
| W05 | A | `PrickleBrowGecko` | `2.3.0` (39, 11) | Tail Lure | Is the moving tail tip distinct from the head and background? | Still in progress | [Attack review](ArtReviews/Wildlife/A/Profiles/README.md) · [A14 assessment](ArtReviews/Wildlife/A/README.md#w05--pricklebrow-gecko) · [Key poses](ArtReviews/Wildlife/A/Sheets/W05.png) |
| W06 | B | `BrittleHound` | `16.13.0` (40, 12) | Salt pan howl | Does a lifted muzzle and stretched throat convey a howl with sound off? | Still in progress | [Assessment](ArtReviews/Wildlife/B/README.md#w06--brittle-hound) · [Checks](ArtReviews/Wildlife/B/Checks.md) · [BR9 attacks](ArtReviews/Wildlife/B/Contacts/README.md#w06--brittle-hound) · [Directions](ArtReviews/Wildlife/B/Contacts/Direction06.png) |
| W07 | B | `SimaSteward` | `2.3.0` (29, 10) | Scatter seeds | Can you trace the seeds back to the bird and distinguish them from a hazard? | Still in progress | [Assessment](ArtReviews/Wildlife/B/README.md#w07--sima-steward) · [Checks](ArtReviews/Wildlife/B/Checks.md) · [BR9 attacks](ArtReviews/Wildlife/B/Contacts/README.md#w07--sima-steward) · [Directions](ArtReviews/Wildlife/B/Contacts/Direction07.png) |
| W08 | B | `GroveLanternMoth` | `6.5.0` (37, 9) | Shed Lantern Dust | Can you follow the wings and body through the glowing dust? | Still in progress | [Assessment](ArtReviews/Wildlife/B/README.md#w08--grove-lantern-moth) · [Checks](ArtReviews/Wildlife/B/Checks.md) · [BR9 attacks](ArtReviews/Wildlife/B/Contacts/README.md#w08--grove-lantern-moth) · [Directions](ArtReviews/Wildlife/B/Contacts/Direction08.png) |
| W09 | B | `CaveBat` | `2.3.0` (19, 8) | Roost Inversion | Can you tell which end is the head through the turn and folded pose? | Still in progress | [Assessment](ArtReviews/Wildlife/B/README.md#w09--cave-bat) · [Checks](ArtReviews/Wildlife/B/Checks.md) · [BR9 attacks](ArtReviews/Wildlife/B/Contacts/README.md#w09--cave-bat) · [Directions](ArtReviews/Wildlife/B/Contacts/Direction09.png) |
| W10 | B | `GiantSpider` | `6.5.0` (26, 17) | Spinning Wheel | Can you distinguish the working legs and the silk from a vibrating outline? | Still in progress | [Assessment](ArtReviews/Wildlife/B/README.md#w10--giant-spider) · [Checks](ArtReviews/Wildlife/B/Checks.md) · [BR9 attacks](ArtReviews/Wildlife/B/Contacts/README.md#w10--giant-spider) · [Directions](ArtReviews/Wildlife/B/Contacts/Direction10.png) |
| W11 | C | `Viper` | `11.3.0` (14, 12) | Taste the breeze | Does the fork emerge from the lifted head without making the tail look like a second face? | Still in progress | [C4 assessment](ArtReviews/Wildlife/C/README.md#w11--viper) · [Checks](ArtReviews/Wildlife/C/Checks.md) |
| W12 | C | `SariSnake` | `2.3.0` (39, 11) | Stone bask | Can a player distinguish the broad pit viper from a Wardline and a lighter Viper? | Still in progress | [C4 assessment](ArtReviews/Wildlife/C/README.md#w12--sari-snake) · [Checks](ArtReviews/Wildlife/C/Checks.md) |
| W13 | C | `Scorpion` | `16.13.0` (40, 12) | Stinger polish | Does the hook curl down toward a hind foot without suggesting an attack? | Still in progress | [C4 assessment](ArtReviews/Wildlife/C/README.md#w13--scorpion) · [Checks](ArtReviews/Wildlife/C/Checks.md) |
| W14 | C | `Magpie` | `11.3.0` (23, 14) | Silt probe | Do bill and tail counterbalance above planted feet? | Still in progress | [C4 assessment](ArtReviews/Wildlife/C/README.md#w14--magpie) · [Checks](ArtReviews/Wildlife/C/Checks.md) |
| W15 | C | `Reedfrog` | `16.8.0` (33, 6) | Oil rub | Does one web trace a slick flank while the other limbs carry the weight? | Still in progress | [C4 assessment](ArtReviews/Wildlife/C/README.md#w15--reedfrog) · [Checks](ArtReviews/Wildlife/C/Checks.md) |
| W16 | D | `SkySari` | `2.3.0` (39, 11) | Dive | Direct contact works. Tuck the trailing wing between the escaped traveler and a closing snake, then test both steps. | Still in progress | [D review](ArtReviews/Wildlife/D/README.md) |
| W17 | D | `BrocchiniaSentinel` | `2.3.0` (39, 11) | Bite | Check K1’s elbow against the longer K3 neck on the open resident and the brick edge. | Still in progress | [D review](ArtReviews/Wildlife/D/README.md) |
| W18 | D | `SummitSinger` | `2.3.0` (39, 11) | Close strike | The Singer needs a clearer throat and a recognizable W under cloud. Register the north strike below the eye. | Still in progress | [D review](ArtReviews/Wildlife/D/README.md) |
| W19 | D | `MawToad` | `17.0.0` (28, 12) | Jaw closure | A4 read more clearly in grass and water. Rework vertical hinge and foot support before promotion. | Still in progress | [D review](ArtReviews/Wildlife/D/README.md) |
| W20 | D | `GlasspaneFrog` | `2.1.0` (65, 17) | Close strike | Preserve the frontal knee and heart. Reconcile the two hands on the east with the thin west touch. | Still in progress | [D review](ArtReviews/Wildlife/D/README.md) |

The D marks are initial encounter cameras. The last one uses seed 64. Attack marks are listed separately with their films. The initial batches follow the archived reel so comparisons are easy to reproduce. After the baseline, move the most consequential mistakes forward. Prioritize misleading threats, collisions or targets, then common identification errors, then cosmetic polish. Use observed encounters for frequency. Record any changes to batch order and keep IDs stable.

## Status and resumption

| Status | What it means | Next move |
| --- | --- | --- |
| Unaudited | No current gameplay judgment | Capture a baseline and record the first read. |
| Needs redesign | A specific misread is reproducible | Identify the smallest change that could solve it. |
| In production | An edit or alternative is underway | Save the source and identify the next comparison. |
| Still in progress | A batch was paused with open work at the time limit or on a change of direction. | Save the tested revision, evidence and exact pending items. Switch batches. |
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

After D, propose the next five subjects from captured problems. Keep later batches separate until the user extends the scope. Recheck any leads from historical coverage lists or review clips in current gameplay.
