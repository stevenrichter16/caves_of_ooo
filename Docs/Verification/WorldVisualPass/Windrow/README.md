# Windrow · all six Composting Fields

[Watch the stairs, the search and the two well repairs](Windrow.mp4) · [Grovelands address review](../Wayside/AddressReview.md#grovelands) · [Original Loamyard](../Loamyard/README.md)

## Ground first

The grass, compost, windbreaks, clearing, stairs and earlier raised beds were visible on the six seed 65 arrivals. The repair allotment at (2,6) still showed letters and punctuation among the crops. The first change was to draw the objects on those cells. This [view of the well yard](allotment.png) shows the original visit above and its saved layout with new art below. Both were dry. The second visit was 40 ticks later. The address comparisons below use the same clock for each pair.

The stone well starts with a split lining. The timber well needs a new line. Each also has a working and an empty state. There are separate frames for the notice, gate, clay, timber, cord, rain-fed seam, bark and public catch cloths. State comes from the owner on the visible cell. No new supplies, buildings or work orders were added.

Before changing the generator I returned to that original layout, gathered four fire clay, spent two to [patch the lining](lining.png), gathered two knotflax cord and spent one to [restore the hoist](hoist.png). The paired images show each broken well above its repaired state. The existing crop beds, workshop supplies and expedition basket still sit on the lower ground.

## Foreground walks

Each link compares the original visit above with the same arrival on the new build below. These are map crops at native scale from the 1440 × 900 desktop player. The coordinates in the last column are local ground cells. Each crossing starts at one stair and ends on the ground at the other.

| Map | Time | Cells | Stairs crossed on foot |
|---|---:|---:|---|
| [(4,0)](a40.png) | 39660 | 26 | (54,17) to (68,17) |
| [(1,1)](b11.png) | 39700 | 24 | (16,9) to (29,9) |
| [(6,2)](c62.png) | 39740 | 65 | (47,16) to (61,16), (28,16) to (39,16) |
| [(0,4)](d04.png) | 39780 | 44 | (26,18) to (21,20), (18,9) to (29,9) |
| [(2,6)](e26.png) | 39820 | 31 | (30,16) to (42,16) |
| [(4,8)](f48.png) | 39860 | 31 | (31,18) to (44,18) |

These were private game sessions in the foreground. A fresh seed 65 test save began at (7,8) with the normal starting loadout. The driver set the clock and arrival, and placed the player at the ground foot of each flight. The player crossed with movement keys. First visits used the same order in both builds. Among 10,838 visible survey entries across the six arrivals, all blueprint counts matched. Comparing map positions irrespective of level, only the (2,6) compost find moved.

On [the new bed](bed.png) I walked up from (30,16) and east to (40,16), opened the pile to the north, selected the compost find and used **search the pockets**. [The find disappeared and the crop remained](search.png). This search was empty. I saved at tick 40860 and continued from a cold start on the same upper cell. All 1,627 visible entries matched and the row was still spent. Two more steps took me down the opposite stair. From a staged ground position beside the hollow log at (14,16), searching a second find gave one gold, raising the balance from 50 to 55 drams.

A separate cold start at tick 39950 on the earlier flat layout kept both well repairs. All 1,676 visible entries matched. Returning to the already visited (4,8) kept it flat and matched 1,771 entries against the original arrival save at tick 39860. These comparisons check the visible survey. Ambient animation can still change the pixels. The movie uses cropped play frames and held stills. The repairs were recorded on the original layout.

## What changed in generation

- (4,0) and (1,1) keep compact rows where the crossing or the trees leave little room. [(6,2) has two work areas](lane.png) on opposite sides of a lane. At (0,4) an inset flight turns south toward the square. Both packing beds have their own stairs.
- (2,6) keeps the original row across the arrival. Its find at (43,12) moves to (40,15) on the next intact planted course. The other find at (15,16) stays below. All 13 repair and planting stations plus the delivery basket must have a dry adjacent cell at ground level.
- [(4,8) leaves the hauling barrel](bay.png) on the ground. A loading bay interrupts the apron, so the crossing bends up the row and back down. Both landings stay wide. The lower aisle and the way to the cave stay clear.

Every new support stops at +1. The first draft hid the transplanted find under the planted row. Placing the find last makes it visible again and a test now checks the visible order. The second draft also removes narrow extensions behind the beds. A back strip now needs at least three consecutive cells on an existing shoulder. Saved layouts keep their original geometry.

## Checks

Five populated worlds used seeds 1, 17, 64, 65 and 777. The earlier generator raised 22 of the 30 fields. The new one raised all 30, with five additional packing banks, 1,040 solid upper cells and 13 cave descents on the ground. A trial must leave every previously dry reachable cell outside the footprint connected. The tests check each connected top in isolation, both flights, unbroken rows, real work, ground exits and a return after population. All six seed 65 addresses also check real movement in both directions, attempted construction on approaches and a snake on one foot while an alternate way back remains open. The (6,2) save test checks a spent find, payment, row survival and support protection. Different seeds and orders of discovery can yield different populations. If no safe layout fits, the field can stay flat.

All 355 EditMode checks passed together in the isolated Unity copy. The run covered Grovelands composition and materials, field layouts, Loamyard, stairs, the cultivation site, delivery work and the shared atlas. The earlier eight art checks and twelve focused field checks are included in that total.

## Rendering cost

The paired run used the same camera, field order and time at each arrival. Reported milliseconds are per renderer pass. Timings include run-to-run noise.

| Sample | Before | Windrow |
|---|---|---|
| Six arrivals, median writes and ms | 5,707.5 and 13.17 | 5,751.5 and 13.80 |
| Six idle windows, Unity frames | 663 | 681 |
| Four steps at (4,8), average writes and ms | 392 and 9.55 | 365 and 10.80 |
| Inventory return, writes and ms | 5,669 and 9.72 | 5,621 and 11.56 |

Both runs had zero idle paints or fog uploads, one upload per arrival, four on the four steps for 766 fog cells and none on inventory return. A stationary search above cost 334 writes and 9.50 ms. The ground search took 263 writes and 6.20 ms. Neither uploaded fog. Movement and local changes still check 2,000 cells. Timings rose on this run even where writes fell. The 26 new frames grew the shared atlas from 512 × 9,888 to 512 × 9,936, with 11 unused slots. The existing ComputeBuffer disposal warning still appears on exit. No prolonged memory test, live storm cycle or new combat proof in this pass.
