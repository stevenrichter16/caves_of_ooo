# Bower · A tool for the workshop

[Walk through Cinderhold](Bower.mp4) · [Surface review](../Wayside/AddressReview.md#grovelands) · [Upper levels](../../../WALKABLE-UPPER-LEVELS.md#bower--cinderhold-receiving-yards)

## The receiving yard at (6,6)

![Cinderhold before and after, seen from the low lane](square.png)

[Full viewport comparison](cinder.png). The mine pump and well share the low road. The upper yard wraps the outside of the office and puts real supplies on the way to the workshop. The inn can have a separate loading yard to the south. The two never stack. No new buildings or replacement building images.

1. Check the existing settlement art and stock after population. Only consider loose outdoor containers with something in them. Avoid room footprints, approaches, authored fittings and reserved cells.
2. Try both yards, a single working yard or no change. Each needs at least ten cells and two flights with open approaches. Preserve ground routes to the four doors, porter stop and descents. Keep the original container and its contents.
3. Keep the route usable when the last item leaves. Empty pegs and a stocked rack have different silhouettes. Changes to and from empty invalidate the upper container cell after a successful transfer. A failed second take leaves it alone.

| Fresh seed | Yards | Upper cells | Stairs | Stock |
|---|---:|---:|---:|---|
| 1 | 2 | 70 | 4 | Two sacks |
| 2 | 2 | 64 | 4 | Crate and sack |
| 17 | 2 | 71 | 4 | Crate and sack |
| 64 | 1 | 30 | 2 | Inn barrel |
| 65 | 1 | 34 | 2 | North weapon rack |
| 777 | 2 | 65 | 4 | Crate and sack |

These are populated movement tests. The filmed route uses seed 65. The other five seeds have automated coverage only.

## Moving a hatchet

![A loaded rack, the same rack after taking the hatchet, then after putting it back](transfer.png)

The first trial left the hatchet painted on empty pegs until Continue. Repeated the sequence with the corrected redraw. From the east foot (39,2) walk west, south twice and west to (37,4). Open the rack to the west at (36,4), take the six-pound hatchet, replace it and take it again. Save on the boards at tick 39840. Continue matched 752 surveyed rows. Leave west via (32,5).

The first trip cuts to the street by the pump. Walk east to (44,9), open the wooden crate to the north and store the hatchet. Save at 39980. Continue matched all 1,251 rows and the crate held one hatchet. Take it out and walk **without staging** 12 west, five north and three east. Hang the hatchet back from (35,4). Walk two north and four east to (39,2) in the rain. The return reached the opposite foot at 40250 with 40 HP. No attack or special travel needed. The film shows sampled views of the return.

## Keeping the grove quiet

![Woven Doll before and after at the same tree line](quiet.png)

[Full arrival comparison](doll.png). The protected grove at (1,6) was still drawing glyphs on black. It now uses woodland floor, crowns, trunks, vines and the bound figure. Only show the joined arm when the attached column is also disclosed. Keep the old encounter, trees and exit lanes. No platform, extra path, liquid or new interaction. At the figure, stepping north struck the tree, then stepping south reached (16,21).

The earlier flat save loaded at (39,11) in Cinderhold at tick 39740. All 1,319 surveyed rows matched there, 967 in [Morrowfast](moor.png) and 683 in the grove. The comparison checks visible survey records. It does not compare every value in the save. Morrowfast still needs an on-foot review of the authored scene and its own design.

## Capture and cost

Isolated desktop build, private saves, seed 65, 1440 × 900. The paired images use unscaled crops. The video enlarges gameplay, holds stills and plays stair frames at 24 fps. Controlled arrivals and clock at 39660, 39700 and 39740 in the same order on each build. Also staged close views of the grove and the start of the east climb, and repositioned beside the pump. The stairs, movement, inventory transfers and Continue use the game controls. Rain started in play.

| Matched observation | Before | Bower |
|---|---:|---:|
| Three arrivals, median measured map pass | 7.47 ms | 11.99 ms |
| Cinderhold arrival, writes | 4,210 | 4,281 |
| Idle Unity frames across three stops | 342 | 341 |
| Idle map passes and fog uploads | 0 and 0 | 0 and 0 |
| Four steps at Cinderhold, mean map pass | 3.41 ms | 3.54 ms |
| Writes per step | 340 | 337 |
| Fog cells and uploads across four steps | 348 and 4 | 348 and 4 |
| Return from inventory, writes and fog uploads | 4,266 and 0 | 4,255 and 0 |

The first use of the material set took about 173 ms in each run. It moved from the second arrival to the first. Arrival fog uploads rose from two to three with woodland rendering enabled. Both walks still checked 2,000 cells per step. Taking the last item used one incremental pass on 56 cells, 31 writes. Replacing it checked nine cells and wrote five. Neither uploaded fog. Short measurements include cold starts. No performance gain claimed. The known ComputeBuffer warning remains on private player exit. No extended memory soak or new combat encounter in this pass.

## Regression checks

561 distinct passing cases across the grove, depot, inventory and regression runs. The final run passed 539 of 539. Included populated stair and ground access, reserved approaches, occupancy and support checks, empty and full storage, save restoration, protected grove visibility, Cinderhold composition, merchant pickup and inventory acquisition. The isolated comparison uses the previous Cairn revision as the baseline. The deployment excludes the verification driver, private saves and unrelated drafts.
