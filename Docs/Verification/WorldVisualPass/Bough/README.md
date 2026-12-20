# Bough · the thirteen Groves

[Watch the walk](Bough.mp4) · [Address inventory](../Wayside/AddressReview.md#grovelands) · [First Springwell visit](../Springwell/README.md)

## What changed

On the opening map eight of the thirteen Grove addresses had short shelves. Two of the five flat sites turned out to be entrances to lairs. The first check in the desktop player showed the existing Grovelands ground, columns, root walls, growth and camp art at the ordinary sites and the vine chambers at the two lairs. This pass reuses the existing sprites. No new buildings, roads or rewards.

Leave the drinking place, sign, camp supplies, exits and cave descent below. A long bank follows the column aisle in the young fringe. A mature sanctuary can wrap around a clearing. A reclaiming thicket can have a spur across the grain of the roots. An additional bank needs an independent use, its own two stairs and dry ground between the two. A stocked log is a reason to cross the clearing. An empty one is not.

At (1,0) and (7,0) the chamber has a lower corridor to the cave with an existing supply cache nearby. Put that cache on the accessible root bank and leave the original approach clear. Only a fresh surface qualifies. Keep deeper floors and existing lair progress unchanged.

## Foreground walks

Each map link pairs the earlier screen above the new one, cropped to the play area at 1×. The private player started from the same seed 65 save at (55,10) in (1,1), tick 19200, on both runs. The comparison build used Stillwater at `3cb3f8215`. The study set arrivals and the clock to the listed ticks, then saved at (2,8). Later walks used that world's actual stair pairs. Staging moved the traveler to a ground approach. Ordinary movement took the traveler up, across and down at the listed coordinates. Tests checked the other direction.

| Map | Time | Cells | Stairs crossed on foot |
|---|---:|---:|---|
| [(1,0)](a10.png) | 39660 | 14 | (36,15) to (44,14) |
| [(2,0)](b20.png) | 39700 | 50 | (22,13) to (34,10), (49,14) to (58,16) |
| [(7,0)](c70.png) | 39740 | 19 | (41,9) to (34,11) |
| [(0,2)](d02.png) | 39780 | 24 | (21,14) to (29,11) |
| [(0,3)](e03.png) | 39820 | 45 | (23,15) to (33,9) |
| [(6,3)](f63.png) | 39860 | 48 | (9,15) to (19,10) |
| [(6,4)](g64.png) | 39900 | 31 | (21,10) to (34,11) |
| [(0,5)](h05.png) | 39940 | 29 | (39,10) to (32,7) |
| [(6,5)](i65.png) | 39980 | 27 | (24,12) to (30,17) |
| [(1,7)](j17.png) | 40020 | 27 | (12,8) to (23,3) |
| [(4,7)](k47.png) | 40060 | 37 | (32,10) to (41,4), (57,11) to (52,8) |
| [(1,8)](l18.png) | 40100 | 58 | (31,15) to (40,11), (58,13) to (47,16) |
| [(2,8)](m28.png) | 40140 | 27 | (32,11) to (19,12) |

The sequential world held **16 banks and 436 upper cells**. The paired sites were (2,0), (4,7) and (1,8). In the older opening inventory eight sites had a rise. The matched player run can differ from that inventory, including an earlier bank at (0,2).

![Two banks across the clearing at (2,0)](b20.png)

![The cache and separate cave descent at (1,0)](a10.png)

At (1,8) a shambler on the west landing stopped the first descent. A sari-snake came up and died after the fight. The level-up notice interrupted the next walk. After closing it, I repeated the routes at (4,7) and crossed both banks at (1,8) from the opposite ends. The temporary obstruction cost turns. The second staircase remained available.

![Fight at the landing and the later exit to the right](crossing.png)

At (1,0) the traveler opened the hollow log from (39,15) above. It held spark-root and bog sap. A snake at the stair died in the fight on the way out. At (7,0) another snake climbed onto the sack. Both banks were crossed a second time from the opposite end to check the complete walk.

![The original log and its two reagents](log.png)

At (0,2) I started below at (21,14), climbed and picked two grove-red from (25,13). Continue at tick 42580 put the player back at (25,12). All 1,767 visible survey rows matched. I walked down at (29,11). The lower route met a column at (30,12). After several strikes I walked around it to the north and drank at (40,13). Water fell from 40 to 39. The film uses cuts and held frames. Rain came during play.

![The fruit immediately south of the traveler before and after picking](fruit.png)

## Placement checks

The first trial clipped the bases of violet columns and hid lower growth against the back of some banks. The north edge now recedes a tile where its projection would cover a low object. The first trim lost two layouts in the tests. An off-center aisle recovered one. A tight patch can also shift one existing edge plant up to four cells when the other shapes fail. A rejected attempt puts the plant back. A lower harvest stays in the grove.

Tests apply the game's movement rule at both ends of every stair, preserve the previous dry connections and check an adjacent usable cell for each interaction. They check all walkable tops, temporary occupancy, attempts to build across an approach, harvest persistence, the two lairs' original cache identities and inventory through Continue, and access after cache removal. The Woven Doll remains flat.

All **240 EditMode tests** passed in the isolated project after the final change. No cases skipped. In the five-seed survey the previous build put height in 46 of the 63 ordinary groves. Both lairs were flat. The new survey covered all 63 plus the two seed 65 lairs, with **72 separate banks and 2,009 upper cells** in total. The result includes 115 real red growths, four talking tendrils and 104 containers above. The ordinary groves kept 27 cave descents and the two chambers kept theirs. These are results for the sampled visits. A site without a safe fit can still stay flat.

| Seed | Ordinary groves raised | With an upper speaker | With upper storage | Descents |
|---|---:|---:|---:|---:|
| 1 | 13/13 | 2 | 12 | 5 |
| 17 | 13/13 | 1 | 13 | 5 |
| 64 | 13/13 | 0 | 12 | 6 |
| 65 | 11/11 | 0 | 11 | 6 |
| 777 | 13/13 | 1 | 13 | 5 |

The table excludes lairs. At (1,0) the chamber had a log on 14 upper cells. At (7,0) it had a sack on 19. Both retained four ground exits, the stair down at (44,12) and the return below at (36,12). Population can differ between an independent generator visit and a walk through the same world. The route table uses the latter's saved geometry.

## Matched desktop work

The two runs used the same 1440 × 900 view and the same sequence of thirteen arrivals. Timings measure map render work. They exclude generation and the cost of presenting the whole frame.

| Check | Stillwater | Bough |
|---|---|---|
| Median arrival | 12.29 ms, 5,674 writes | 12.59 ms, 5,750 writes |
| Thirteen idle windows | 1,478 frames, zero map passes | 1,463 frames, zero map passes |
| Four steps at (2,8) | 9.94 ms, 274 writes per pass | 10.90 ms, 277 writes per pass |
| Return from inventory | 10.59 ms, 6,101 writes | 12.32 ms, 6,101 writes |

Both builds checked 2,000 cells on each walking step, with 140 fog cells and four uploads across four steps. Each arrival needed one full fog update. No idle or inventory return uploaded fog. The walk and inventory return were slower in this sample. The measurements do not establish a speed improvement. Placement runs during fresh generation. Existing supports and stairs persist in the save. No renderer, texture or idle work was added.

The earlier private save also reopened at tick 40140 in (2,8) with all 1,946 visible rows unchanged. Its prior flat lair at (1,0) still matched all 232 visible rows on return. The game still reports the earlier ComputeBuffer disposal warning on exit. No long memory soak was run.
