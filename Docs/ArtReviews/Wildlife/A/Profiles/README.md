# Wildlife A · Restored poses and the retired facing study

[Restored poses at 1×](Authored.png) · [4× detail](Authored-4x.png) · [Pre-direction gameplay](Before/RealTime.mp4) · [Archived side trial](Side/RealTime.mp4) · [Comparison](Side/Compare.mp4) · [Separate attack trial](Trial/RealTime.mp4)

**The user withdrew forced horizontal facing on December 30 at 03:05 UTC.** The runtime returns to A14 (`e9de244d3`). The Gin Frog faces the camera and the gecko keeps its original stance. The above stills are crops of the earlier A14 player, just before each attack. The top row places the traveler on the left and the bottom row on the right. The user requested these poses. No candidate has been marked approved. The PA1, PA2 and PA3 notes below document the earlier trials.

## What changed

**A14, the [baseline](Before/README.md).** At `e9de244d3` the creature's logical direction changed, yet none of the ten attack events turned a tile. The traveler took damage while the animal kept its old pose. [Nine original drawings](Study/Rest-pairs.png) explain why a single global flip is insufficient.

**PA1, the [side-by-side check](Side/Paired.png).** The renderer at `83ed3c8d1` tracks the observed side per owner, accounts for the authored direction of each body and keeps the last side for vertical movement. The footprint, motion and attack vectors still live in world coordinates. The active side changes on the damage frame in 01W, 02W, 04E and 05W. Four already face the target. The two frog shots still face out of the screen. The [same ten combat results](Side/Paired.csv) include matching rolls, messages, health, energy and event sequence. The [contact sheet](Side/Compare.png) uses the last submitted sample at or before +86 ms. The comparison films align on the resolver event, hold their endpoints and include the 1× crops.

**PA2, a separate player experiment.** [Matched views](Trial/Compare.mp4) · [Clocked study](Trial/AttackRead.mp4) · [Profile and attack trials](Study/README.md) · [Attack alternatives](Study/Attacks.md). This disposable variant added a side view for the Gin Frog and three attack drawings. Each had three performance blocks. It kept the hunter's leap, gave the Riverwarden a lower hinge and let the gecko strike down from a higher pose. The upper jaw is clear on the open side. The [mirrored trial](Trial/Bites.png) leaves a detached green outline beside several attacking bodies. The first jaw movement also starts after the outcome has been determined. Hold these drawings out of production.

## Internal quality assessment

| Subject | Recognition at 1× | Contact in actual play | Next check |
| --- | --- | --- | --- |
| W01 · Reedback Grazer | 8/10. Field muzzle now leads, though the tuft competes with it. | 4/10. The number still substitutes for a visible shove. | Test a head-led contact from fixed rear hooves, including the smaller common body. |
| W02 · Furrowstalker | 9/10. The pale nose and high brush stay opposite on both sides. | 6/10. The airborne strike reaches the traveler late. | Keep the dark gap between chin and paw. Compare a contact-first snap with an earlier cue. |
| W03 · Gin Frog | 5/10 in PA1. Two frontal eyes defeat the mirror. The [trial](Study/GinFrog-Profiles.png) shows one eye and a folded rear leg. | 3/10. No separate strike yet. | Check the new side at rest, on a vertical step and through contact in both light variants. Check for a bird misread. |
| W04 · Riverwarden | 8/10. The low tooth row distinguishes the snout in the pool. | 6/10. The hinge stays low but the gold eye and teeth compete with the rim. | Let an actual grapple own contact. Test a missed grip and backward haul. |
| W05 · Pricklebrow Gecko | 8/10. The pale eye and amber throat move together. Haze weakens the flank. | 5/10. The downward beat still resembles a headbutt. | Separate the lower lip on approach, keeping a visible toe at the rear. |

## Technical evidence and limits

All ten encounters in each player used seed 65, tick 3610, the normal 1280 × 800 camera and the same [west](west) and [east](east) routes. These are staged calls to the ordinary melee resolver. They do not measure autonomous attack selection. The grazer and frog used the unarmed fallback. No natural weapon was added. Each direction cost the traveler 2, 4, 2, 7 and 3 HP in roster order across all three captures. [Trial positions](Trial/Matches.csv) and [paired frames](Trial/Paired.csv) record the comparisons.

[Timing](Trial/Bites.csv) separates the scaled step from the unscaled player clock. In the trial the damage and first hurt image arrive at frame 18. The strongest reach near drawing 4 starts at frame 27, 150 ms later on the scaled clock. In some shots the traveler has already recovered. The real-time films follow all 780 recorded timestamps per player. The fixed 60 Hz film is useful for the body cadence. These are readback runs. Rendering cost, stable 60 FPS, hidden target facing through the full resolver, paid turns, post-change saves and vertical attack contact remain unverified.

PA1 passed 384 of 385 focused Edit Mode checks with one skip for an allocation counter that missed a positive control. A second run passed all 48 cases, including all 18 profile checks. The checks overlap. The matrix tests and the submitted outline parameter passed, but the player exposed a mismatch at the shader. The next review must inspect the final screen pixels in both orientations.

## Outline follow-up

The interaction material used the same property name as Unity's sprite flip. In a separate player I changed only this parameter name and its binding to `_NearbyFacing`. I replayed the three mirrored strikes. At sample 27 the mint edge moved to the expected side for all three. The [original values](Trial/rimcheck.txt) and [new values](Trial/Fixed.txt) give RGB medians on the original edge first, the reflected edge second. The hunter’s reflected median went from (97,120,34) to (117,175,127). The committed change is the binding. The separate bite trial still fails the contact timing check. The 48-case count above predates the rename.
