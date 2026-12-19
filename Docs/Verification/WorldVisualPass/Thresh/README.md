# Thresh · Field Strips in the Spread

[Watch the climb, harvest, fight and delivery](Thresh.mp4) · [Full playfield at normal zoom](FieldStrips.png)

The south steps come up from the wagon lane. A second flight on the left connects the field to the west yard. A snake can follow you onto the bank. Both stairs work in both directions, so after gathering grain you can leave by the other side even if a creature is on the first landing.

## Find it

Seed 65, world **(7,10)**, on first generation. From the middle of the farm, walk west on the lower lane to **(28,12)**. Go north four steps to **(28,8)**. Interact east and harvest the gold patch. Follow the row west to the burlap sack at **(25,8)**. The west steps cross from **(24,7)** to **(23,7)**. The underground stairs at **(22,15)** and second sack at **(22,18)** remain on the lower side.

Same camera, seed and time. The upper picture shows the previous flat field. Below it, one sack and one existing ripe patch have moved onto the bank. The track still ends at a working sack.

![Flat and raised versions of the two yards](Field.png)

## What happened in play

The camera captures come from the isolated foreground Mac player. The test driver loaded a prior world, set daylight to tick 39660 and selected the new zone for the comparison. After arrival, normal movement, interaction, combat and Continue drove the action. The snake, damage, grain and stock came from the game. The edited silent video uses crops, held frames and two close-ups with the game's combat log. No images from the reference boards appear in it.

- A sari-snake at (38,8) chased the player along the lane. It climbed to (28,10), then moved beside the player at (28,9) during harvest. The ripe patch turned to short stubble. One ordinary sheaf joined two already carried.
- A dagger and fist hit for 5 and 4. Bleeding cost the snake another 2 HP. The following dagger hit ended the fight. The combat log confirmed melee practice.
- All three sheaves went into the upper sack beside a stoneburr seed. After Continue, the player took the grain, left the seed, descended west, climbed back up and went south to the wagon lane. The sheaves went into the ground sack alongside three gold coins. A second Continue confirmed both the sack and its contents.
- A separate Continue on an older, visited flat yard kept the player on the original grass at (28,9). The comparison matched all 2,250 visible rows. The two new saves each matched 2,249 visible rows, counting duplicates. The sacks were opened to check their contents separately.

![The ripe patch before harvest and stubble after it as the snake approaches](Harvest.png)

![On the ground beside the west steps and back on the south wagon lane](Steps.png)

![The top sack after the first Continue and the lower sack after the second](Stores.png)

## Generation and checks

A late pass on a fresh two-yard field can raise a pair of existing drills. It requires an accessible ripe patch and lower storage. A spare sack may go up if it leaves no orphaned track. A cut row takes the place of the original ripe row. The field at (7,10) still has 147 row entities, one harvest and two sacks. There is no additional yield. Fields with configured grazer work, protected sites and obstructed candidates are skipped.

The check walks the populated zone using cardinal step destinations. It verifies access to both edges, the underground stair, every previously reachable ground cell outside the bank, every open top cell, both stairs and interaction positions. Failure reverses the moves and removes the proposed floor. Fixed blockers are barred from the beds, both transitions and their approaches. Creatures and loose items can still occupy them. The solid bank has no underpass. Its grass marker restores these rules with the existing version 9 floor data.

| World seed | Populated two-yard fields checked | Banks installed | Locations |
| --- | ---: | ---: | --- |
| 1 | 18 | 0 | — |
| 65 | 13 | 2 | (7,10), (10,5) |
| 817 | 15 | 2 | (11,15), (9,6) |
| 1729 | 12 | 0 | — |
| 3391 | 19 | 0 | — |
| 88041 | 15 | 0 | — |

All 294 targeted Edit Mode checks passed in the isolated project. Only (7,10) was played in the foreground test build. The remaining three placements were checked by movement and content tests. The tests also cover full packs leaving the product on the cut row, a second harvest attempt, saved stubble, an occupied approach, removing the sack, rejected hedges and the return trip.

## Rendering

The bank shares the upper-floor atlas and writes only changed tiles and tints. Cut furrows, ripe ears and harvested stalks use separate frames. The darker contact strip sits below the earth face. No shoreline changes.

| Measurement | Flat yard | Raised yard |
| --- | ---: | ---: |
| Arrival tile writes | 6,975 | 7,041 |
| Arrival render time | 9.18 ms | 11.21 ms |
| Arrival fog uploads | 1 | 1 |
| Idle frames sampled | 145 | 144 |
| Idle map passes and fog uploads | 0 | 0 |
| Lower walk mean writes per step | 261 | 251 |
| Lower walk mean render time | 4.45 ms | 4.37 ms |

Arrival used the same staging. The lower walk used six west and five south steps from (28,12) to (22,17). The saves differed in clock and actor state. These timings do not establish a speedup. Both walks still checked 2,000 cells per step with no fog uploads. The three uphill steps with a pursuing snake averaged 303 writes. The harvest turn checked 2,000 cells with 235 writes as actors moved. The two combat turns checked 59 and 57 cells with 28 and 30 writes. Closing the sack produced no map pass over 90 frames.

Sight, lighting and weather still share parts of the original map. No dedicated farmer work, simultaneous blockade of both stairs, independent night comparison or long memory soak was tested. The existing ComputeBuffer disposal warning still appears when the test player quits.
