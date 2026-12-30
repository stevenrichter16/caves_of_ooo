# W13 · The scorpion’s blue needle

[Normal-speed source loop at 1×](Playback.png) · [4× loop](Playback-4.png) · [Quarter speed](Playback-Slow.png) · [Unlabeled poses](Lineup.png) · [Labeled comparison](Plate.png)

At ordinary zoom the copper tail should drive the blue needle beyond both claws, then spring clear of the traveler. Two pale eyes stay between the wrists. This is an informed source review. User approval is open.

The loop plays one 300 ms strike after 800 ms at rest. Read the columns as a west hit, east hit, west miss and east miss. All three rows start from the same portrait. The ground is a native salt-pan crop. The figure and scorpion use unlit source colors. The player’s Hurt pose is held through the first three hit drawings for comparison. The game owns recoil, armor, poison and the second hand’s result.

## Three performances

| Row | Informed first read | Change and retest |
| --- | --- | --- |
| 0 · Overhand arc | The high hook cleared the pincers, but the first draft barely touched the unflipped hand. | **First choice.** Lowering the tip to row 19 and folding the upper legs away gave the point a clear diagonal. The eyes turn toward it. The leading edge retreats to x8 at 106 ms and the hook rises above the standing crown at 160 ms. |
| 1 · Low sweep | The shaft skimmed the wrist. The first far claw broke into two pieces. | Rejoining the lower finger and turning that wrist restored the hand. Its low sweep still passes close to the eyes and catches just one opaque pixel on the unflipped Opening Hurt pose. |
| 2 · Straight jab | The steeper path suggested a long beak on the first pass. | Moving the eyes down and tipping the ridge up isolated the face. The long straight shaft and fast return still offer less of the standing hook than row 0. |

[Silhouettes](Silhouette.png) · [Values](Values.png) · [Three passes and final retest](Progress-3.png) · [All 60 native drawings](Source.png) · [Proposed row](Selected.png)

In the progress strip, each row compares the three takes westward followed by the same three eastward. Read down from blocking through the opened wrist, brighter point, separated upper knees and final retest. The first arc overlapped one Peat Hurt pixel at the hand and 15 on the pack side. The final impact overlaps three and nine. With the traveler in front, four blue pixels remain exposed in the most occluded level test. The sand value in the pose strip is the most frequent color in C4 Field/07.png, #c0935c.

## Direction and recovery

[Contact at 1×](Directions.png) · [Contact at 3×](Directions-3.png) · [Short strokes and low pullbacks](Withdrawal-3.png) · [Checks](Checks.json)

Each contact strip runs west, east, north, south, northwest, northeast, southwest and southeast. The rows show Peat Hurt, the same setup with an estimated one-pixel interaction rim, then Opening Hurt and its reflection. Coordinates use the 32 × 32 cell with y increasing downward. Mirror the animal and reverse horizontal offsets on easterly diagonals.

| Direction | First hit cel | Offset in pixels | Opaque contact range | Fewest visible blue pixels |
| --- | ---: | ---: | ---: | ---: |
| W, E | 0 | 0, 0 | 3–9 | 4 |
| N | 7 | +2, −2 | 2–7 | 4 |
| S | 8 | +4, +3 | 2–10 | 3 |
| NW, NE | 10 | −2, −3 for NW | 1–9 | 2 |
| SW, SE | 11 | −2, +3 for SW | 2–9 | 4 |

The first lower diagonal passed through a resident beside the attacker. At offset (−2,+5) the original shaft could cover 34 of that resident’s pixels. Moving the bend below the occupied cell and drawing the two lower returns separately cleared the bystander. The selected row passed all eight impact orientations against every other adjacent cell, ten C body variants and both reflections. The narrowest upper diagonal still needs field review against the traveler’s boots.

The level hit uses cels 0, 1, 2, 3 and 4 at 0, 60, 106, 160 and 222 ms. Cel 12 bridges a reflected attack back to the standing tile. The level miss uses 5, 6 and 13 before the common finish. Upper misses use 14 and 15, lower misses 16 and 17. Cel 9 is the high withdrawal. Cels 18 and 19 are the south and lower diagonal pullbacks. The withdrawal strip shows paired views of 5, 6, 13 across the top, 14, 15, 16 in the middle and 17, 18, 19 below.

Every cel uses binary alpha, the original eight opaque inks, one edge-connected body and two pale eyes. All 216 combinations of the nine miss and withdrawal cels, eight directions and three takes cleared other residents, the standing traveler and the central miss bar with a two-pixel margin at zero offset. The first fourteen drawings per take matched their archived RGBA bytes after the six new drawings were added. The JSON contact arrays use Peat then Opening, each unflipped then reflected, Hurt before standing.

## Control and limits

[Original player capture at 1×](Before.png) · [4× crop](Before-4.png)

The two rows are crops of the original Unity player at checkpoint `98f77bee1`, Overworld.16.13.0, seed 65, combat seed 2, tick 3610 and 1280 × 800. The scorpion occupies (41,12). The traveler stands at (40,12) then (42,12). The columns show samples 17, 18, 23 and 32. Both hand rolls happened at sample 18. The traveler could already appear compressed that early in the eastward control. That frame should be rechecked in play.

The remaining images are source studies. Contact ranges use opaque projected masks with the traveler on top. The C4 standing sheet and all non-attack gestures remain separate. The Unity candidate, moving dust, actual outlines, timing under load, interruption, repeated input, armor, save restoration and independent recognition need the coordinator’s field tests.
