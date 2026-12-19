# Loamyard • Two separate platforms

Grovelands · Composting Field · December 19 · Seed 65

[Watch the walk](Loamyard.mp4) · [Design rules](../../../WALKABLE-UPPER-LEVELS.md) · [The original fields](../CompostingFields/README.md)

## Cross aisle at (6,2)

![The original field above and the same field with two separate one-block platforms below](Aisle.png)

The [Rot Choir](../../../../Lore/Factions/01_RotChoir.md) tends long beds of decaying material. The two southern rows now do different jobs. The right one has a pocket to search. The left one holds the basket for packing. Both tops sit exactly one block off the ground. To move between them, go down the steps and walk across the open aisle. The ground route through the center and the old beds at the west end remain usable.

The basket can move up to three cells from its original location to a nearby row end. It keeps its contents. Baskets at camp stay in place. A pocket still has a 60% chance to yield one to three coins. The soil stays after the pocket is searched.

## Work square at (0,4)

![The open square before and after the change](Square.png)

The southern stair is set into the front of the bank. The side stair turns in before the end of the bed. That leaves room for a basket that can appear at (28,18). Two pockets at (23,17) and (28,17) stay on the same planted row.

![Climbing the front steps, reaching the pocket, searching and walking down the side](Pockets.png)

## Placement checks

Only fresh ordinary fields are candidates. After population the builder tries whole rows with a pocket above and at least one left on the ground. It looks for a separate bed near a field basket and keeps ground between the two sites. If the packing bed would obstruct a route the search bed can stand alone. If neither layout fits, the field stays flat.

Each top has two independent stairways. The generator checks every upper cell, the landings in both directions, the original dry ground outside the bank, storage and work sites, map exits and cave entrances. Rejected placements restore the original objects. The tests follow each upper area separately, then walk the stairs, try a blocked exit, try to remove the support and check the return trip after saving and loading.

| Seed | Raised fields | Two separate platforms | Upper cells | Ground cave stairs in raised fields |
|---|---:|---:|---:|---:|
| 1 | 6/6 | 2 | 191 | 3 |
| 17 | 3/6 | 0 | 64 | 1 |
| 64 | 5/6 | 1 | 127 | 3 |
| 65 | 4/6 | 2 | 142 | 2 |
| 777 | 4/6 | 0 | 83 | 1 |
| Total | 22/30 | 5 | 607 | 10 |

The sample visits fields in map order. Visit order can change the occupants and where a second platform fits. Both highlighted fields also passed the four-stair check when loaded individually. One early design joined the beds. Another crowded the square. The final placement keeps the beds separate and allows the walking strip to narrow around occupied ground.

All 90 Unity EditMode tests in the final focused run passed. They cover Loamyard, Composting Field, Grovelands generation, upper-level movement and slingshots. The Unity connection to the test copy reported no console errors during the run.

## Player checks

The paired screenshots use the same private Mac player settings, camera, seed and visit order. The starts at (6,2) and (0,4) use ticks 39,660 and 39,700. The test driver sets arrivals, the clock and starting positions. Movement, interactions and Continue use game controls. The video crops the captured game at 24 frames per second and pauses at key points.

In the work square the player started south of the steps at (21,21), climbed, searched north from (23,18) and earned one gold. The balance rose from 31 to 36 drams. After saving on the bank, the player left via (26,18), climbed back up and returned down the front steps. From there the player walked north on the ground beside both beds, climbed the western stairs of the second platform, took a mendleaf sprig from the woven basket at (28,7) and came down to (30,9).

In the cross aisle the player climbed from (47,16), searched the pocket at (51,15), went back down and crossed the ground to (39,16). The basket at (38,14) held honeycomb and a mendleaf sprig. After taking both, the player walked west down to (27,16). A sari-snake followed onto the western platform. The player climbed back up, fought the snake, earned 42 XP and walked east across both platforms to (62,16) in the rain.

### Save and rendering checks

An existing flat save stayed flat. All 1,831 surveyed rows matched after Continue. In a fresh field with the two raised beds, the first reload also matched 1,831 rows. The save made on top of the square after searching matched all 1,911 surveyed rows. The player stood at (23,18) with 36 drams and could still walk both stairways in both directions.

After the fight in the cross aisle, a fourth reload matched all 1,699 surveyed rows. Starting at (62,16), the player crossed both platforms in reverse and opened the empty basket from (38,15). Both ingredients stayed in the pack.

The two initial arrivals cost 5,800 and 5,970 tile writes before the change, then 5,880 and 6,044 with the platforms. The first three eastward moves went from 375, 391 and 373 writes to 363, 376 and 358. Full movement updates still examine 2,000 cells. No map redraw or fog work occurred in 618 idle frames during the paired visit. The first arrival took 17.03 ms of map work versus 14.41 ms before. These are single runs on this Mac. A ComputeBuffer disposal warning remains on shutdown.
