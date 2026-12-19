# Suncut · Dry Rim

[Watch the crossing and harvest](Suncut.mp4) · [World address review](../../../WORLD-VISUAL-PASS.md#address-review-after-the-overwrit) · [Ground art](../Lastlight/README.md)

Wind exposes a band of pale stone where the Beating meets the Overwrit. On the south edge, stair to stair, a player can follow the high ground to the growing beds or stay below and go around. Sand and scrub stop at the rim. There are no new roads, ruins, signs or wild harvests in the Blank.

## What changes on seed 65

Each comparison uses the same 1,440 × 900 game view, normal zoom, camera, seed and controlled game clock. Crops show the changed area. Clock settings, world arrivals and initial positions for walks were staged in the private desktop player. Movement, crop actions and saves used the ordinary game controls.

| World | Walking surface | Upper cells | Stair feet | Shortest across / around, diagonals allowed | Straight directions only |
|---|---|---:|---|---:|---:|
| (0,13) | Western fan | 120 | (35,21) and (62,20) | 27 / 29 | 28 / 32 |
| (1,13) | Absentmint terrace | 64 | (13,19) and (31,18) | 18 / 20 | 19 / 23 |
| (2,14) | Curved southern shoulder | 94 | (2,18) and (23,18) | 21 / 23 | 21 / 25 |

The distances run between the same stair feet in the finished chunk. They compare normal steps with steps restricted to the lower floor. The original flat world had no bank to walk around. The tables measure the route choice within the new terrain.

**West at 39,660.** The wide fan carries two pockets of soil for seed from another location. The first design left a lip of rock between the camera and one of the stair feet. Generation now checks the row behind the top tread, the row in front of the bottom tread and the next ground cell. The diagonal exit on seed 1729 also needs a setback to keep the faster crossing.

![First west stair and corrected landing](Steps.png)

![West before and after](West.png)

**Middle at 39,700.** A smaller tongue holds the actual Absentmint pair near its far edge. The original cave stair at (55,19) stays below, further east.

![Middle before and after](Mint.png)

**South at 39,880.** The terrace curves around an open return on the near side. The original south approach stays on low ground beside the bend. There is one playable rise, with no tunnel through its foundation.

![Southern terrace before and after](South.png)

## Fit, access and purpose

The new outline grows along the existing southern strip. It follows the actual crop coordinates, or a pair of open cells next to regrowth where there is no wild patch. Only cells connected to the first bed are considered. Reserved paths, occupied cells, the middle of the map and descents take priority. Retain the lower route to every previously reachable dry cell outside the new support. Every top cell must connect to both landings. Reject the placement if it fails and use the original flat layout when no candidate fits.

The Green Rim and Dry Rim share the bed placement, inventory, harvest and save rules. Their outlines, materials and saved foundation markers are distinct. The green marker remains valid only on Green Rim. The new marker is valid only on Dry Rim. Both require a single inert terrain owner below the bank. The renderer uses the existing bed frames and Dry Rim scrub, with continuous wind streaks, gravel near the lip, a thin chalk seam and dark contact along the base. The surface is composed when the bank atlas is built.

The seven seeds were 1, 17, 64, 65, 777, 1729 and 729490642. After population, 21/21 Dry Rim sites held working banks with two beds each. In total 2,190 upper cells were reachable, ranging from 51 to 136 per location. Thirteen sites retained a wild crop pair. Eight had open beds. All twelve descents remained reachable on foot below. The upper crossing saves one to three steps when diagonal movement is allowed. With only cardinal directions, 19 crossings are shorter. The other two tie at (2,14) on seeds 1 and 17. Both of those terraces still provide growing beds.

## What happened in the player

From (1,18), walked east onto the southern stair at (2,18), crossed the whole terrace to (23,18) and continued to (24,18). The stair-to-stair section took 21 steps. The four views below show the approach, crossing and exit.

![Crossing the southern shoulder](Crossing.png)

At (1,13) started on the low side at (12,19). Climbed east and turned north. From (23,18) used **Harvest onto the ground** on the ripe plant. Two Absentmint leaves and a seed replaced it on the upper bed at (23,17). The younger plant at (25,17) stayed intact. Saved above at 40,240.

![Ripe Absentmint and the harvested bed](Pick.png)

Continue restored all 2,030 visible records. Walked onto the bed and used the pickup menu to take the seed. Left the two leaves. Crossed east, descended at (31,18), fought a sari-snake with the dagger on the lower route, then walked onto the original cave stair at (55,19). The footage cuts travel between locations. The cave itself was not entered.

![Sari-snake, dropped meat and cave on low ground](Lower.png)

Returned to (0,13) with the seed, started the west walk at (34,21), climbed to (50,20) and planted it. Stepped aside and watered the shoot, taking the flask from 12 measures to 11. Another Continue at tick 40,870 restored 2,030 matching visible records and the action showed 11 remaining. Walked down the east flight. Advanced the controlled clock to 45,700 for a second climb and return at night.

![Planted Absentmint and wet soil on the western fan](Plant.png)

## Runtime checks

The same controlled visits in chalkrimFlat and chalkrimFinal matched 6,091 records across the three addresses, comparing identity and simulation fields separately from the changed top sprite. Timing samples from the private player follow in flat / terrace order.

| Event | Writes per pass | Render ms | Fog cells | Uploads |
|---|---|---|---|---|
| West arrival | 6114 / 6358 | 4.50 / 10.31 | 2000 / 2000 | 1 / 1 |
| Three steps east | 52 / 46 | 2.07 / 2.30 | 0 / 0 | 0 / 0 |
| Inventory return | 6114 / 6090 | 3.09 / 3.76 | 0 / 0 | 0 / 0 |
| Middle arrival | 6110 / 6230 | 3.81 / 5.20 | 2000 / 2000 | 1 / 1 |
| Three steps west | 51 / 39 | 1.95 / 2.21 | 0 / 0 | 0 / 0 |
| South arrival | 6134 / 6326 | 3.50 / 5.26 | 2000 / 2000 | 1 / 1 |

At rest, the flat and raised versions had zero map passes and zero fog uploads across 747 and 744 frames respectively. A moving step still checks 2,000 cells. The south walk averaged 77 writes per step, the middle climb 67 and the harvest took 17 writes with no fog upload. The watering menu return still did 6,154 writes. Full arrivals and most measured steps took longer, particularly the first western arrival. These are individual captures, with no claim of a speedup. The inherited ComputeBuffer disposal warning remains on quit. Long-session memory use is unverified.

## Saves and tests

- Continued the earlier flat world at (1,13) with 2,028 of 2,028 records identical. Revisited (0,13) after moving three turns beyond the western reference. It stayed flat. Only the sari-snake moving from (36,8) to (38,10) and the top occupants at those two cells differed among 2,029 records. The fresh visit to (2,14) in this same world received a terrace.
- Continued the previous Greenfold garden at (1,9). All 2,027 records matched at tick 40,130. The watered Greybladder survived. Stepped off the west side onto (58,3).
- The isolated clone passed 439 EditMode tests in chalkrimGold. After the last stair and setback adjustments, all 242 affected checks passed in chalkrimFinal. The other 197 were not rerun. All final comparison images and the walk use the adjusted version. The video enlarges crops, holds some menu frames and skips waits. The saved worlds, input driver and test builds stay outside the release.

## Next ground check

Both southern Pilgrimage Rim arrivals have the current ground art. These are controlled eastward camera positions at tick 39,990. Left is the regrowth at (3,13). Right is the bench and Binderroot at (3,14). Their heights remain to be designed. Keep a usable lower approach and leave the gathering at (4,12) open.

![Southern Pilgrimage Rim ground before further work](Pilgrimage.png)
