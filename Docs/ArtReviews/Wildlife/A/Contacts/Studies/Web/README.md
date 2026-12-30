# Gin Frog · Can you see the hand?

A broad, webbed fist should hit the traveler while both eyes stay on the player. In AR4 the west strike can look like a tongue, the east strike loses the hand in the cloak, and the northwest strike draws a line straight to the boot. This study puts the elbow below the cheek and keeps a gap above the wrist.

[1× sequence](Native.png) · [Contact details](Detail.png) · [Silhouettes, coats and values](Shape.png) · [Height trials](Trials.png)

**Source projections only.** The traveler covers the frog in these examples. The mint border in the color studies is a one-pixel guide. Timing, lighting, terrain, weather, status text and impact effects need a fresh gameplay review. No user approval is recorded.

## What changed

The high hand missed the upright Opening traveler in one Common-coat test. The low hand brushed under the cloak and missed the hurt pose. The wider knuckle cluster now clears part of the hood in the east strike. Its tips still merge into the hood on the press. In the northwest view the space inside the elbow survives, though at 1× the raised hand could still read as a wave.

The table counts uncovered frog pixels inside the hurt Peat Works traveler's tile. Each entry gives hit then press. A higher count alone cannot establish recognition.

| Strike | AR4 | Study |
| --- | ---: | ---: |
| West | 16, 13 | 33, 30 |
| East | 3, 3 | 12, 7 |
| Northwest, open | 11, 10 | 14, 14 |
| Northeast, open | 15, 15 | 19, 18 |

From the [AR4 rows](AR4.png) to the [study rows](Study.png), only cels 0, 1, 2, 21 and 23 change in each of the three coats. The horizontal fist folds behind the cheek. The high diagonal reuses its original return. The frontal rest, all misses, occupied corners and straight vertical actions stay intact.

## Evidence and limits

The projected AR4 counts match all 37 reach and press [observations](AR4-Samples.csv) from the earlier Hands study, filtered from `Hands/Samples.csv` at build `656bd1f33`. Open northwest uses the same four-pixel lift as the clear corner in 03NW. The 16 × 24 spacing, native 32 × 32 attack cells and upright or hurt traveler masks are fixed.

Across 192 proposed impact and press placements, at least three opaque pixels overlap the traveler each time. Both release poses clear the target tile. The two horizontal directions and two upper diagonals each use two travelers, two postures, two reflections and three frog coats. The [full table](Checks.csv) includes releases and both versions.

The union of 31 resting neighbor masks and their reflections shares no opaque pixels with the study in occupied positions. Horizontal edges still touch. Open diagonals rely on both adjacent flanks being clear. The largest possible overlap in those **vacant** spaces grew from 25 to 53 pixels for Marsh at impact. Retest when a bystander steps in between impact and press. Poisoned or moving bodies, independent fist rolls and live compositing remain outside this projection.

Run `python3 -B Check.py /path/to/AR4` with Pillow to [repeat the checks](Check.py). The script reads the project and supplied rows. It verifies the two eye windows, unchanged palette, connected silhouettes, clear gutters, all 576 placement records and the 37 earlier observations.
