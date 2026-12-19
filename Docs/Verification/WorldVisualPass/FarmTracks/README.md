# Farm tracks • following the load

December 18 • Spread • [footpath review](../Footpaths/README.md)

The Spread has [harvest traditions](../../../../Lore/History/03_History.md#L128), paired drills and hedges that can shelter a work party. The earlier field plan drew the clearance a farmer might need as a track even when there was no load to collect. At (7,10) that left short pieces of wheel marks between trees. In the holding at (7,9) one turn ended at an empty hedge. I looked at the actual stock, then sketched these revisions.

| Seed 65 | Keep | Try on foot |
|---|---|---|
| Loading lane (12,7) | Ripe rows, long clear sightline | Use the straight haul. Walk a short way north to the sack. Leave the two empty side lanes green. |
| Two yards (7,10) | Western copse, two sacks and ripe grain | Skirt the trees on the way uphill. Approach the sacks from the clear side. |
| Fork (7,13) | Crate at the crop and a separate sack | Favor a single wagon route above the beds. Leave the south side open for cutting across. |
| Shared gate (7,9) | The tall thorn and a way behind it | Only walk off the return for actual stock. The snake must still lose sight behind the thorns. |
| Long corner (9,7) | The north walk and the sheltered route inside | Stop at the sack. Avoid extending the trail into the unoccupied end of the yard. |
| Field gate (8,7) and wagon stop (13,5) | Road stones and both open mouths at each stop | Check the outer edge and the foot return. Leave room for the cart to turn. |

## How a path earns a mark

The first plan still sets aside the original space for carts, crops and stock. The new pass runs after actual stairs and cargo exist, on the exact initial generation attempt. It leaves occupants, reserves, harvest, water, terrain, sightlines and random draws alone. Its outcome is a small mark on grass. The extra search happens once per new field. The renderer has no map search to repeat.

* **Fields.** Pick the cheapest unbroken way from the west crossing to the east. Old wheel lines cost less than a detour. Grass around an obstructing tree can take a bend. A ripe plant, bush or copse stays where it grew.
* **Hedges.** Keep the two ways around real screens and the approaches to all four sides. Trim unused ends until only the crossings and circuit remain. A walker can stand on a descent before choosing to go down. An early version treated those stairs as walls and lost two east approaches and two circuits.
* **Loading.** Start at the rolled sack or crate and look back toward the lane, at most six steps. Stop the wear on the tile a person can stand on. Leave an inside corner alone when a new mark would close a square.
* **OldRoad.** Keep the paving and two entrances. A RoadSpill placement can pick loose goods. In seed 88041 at (18,11), a one-tile spur appeared beside a single hatchet. Prefer a place next to the wagon or foot entrance. Let ordinary cargo placement handle the fallback.
* **Surface.** Two darker wheel lines round each bend, with tufts between and a fan of crushed straw where a cart turns. The short walks have one lighter band. The weather and light still apply to these tiles. There are 64 new static wheel frames per palette, with the existing croft footpath tiles reused for light wear. Old saves without the new marker keep the earlier path art. The step sprite with a yellow cloth can also appear on older visits.

## Matched walks

Isolated foreground Mac player, seed 65. The pairs show the prior release above and the revision below. Each uses controlled daylight, the same source save, order of visits, scale and camera. World map arrivals and the close start at (17,16) in the western yard were staged. The movement, menus and attacks are ordinary player commands.

![Western copse and the two sacks](copse.png)

The old lane at (7,10) skipped over trees. Follow the bend above the copse. Before the stair, one short walk runs alongside the grain to both sacks. The remaining carts turn north and keep going east. The paired drills, ripe row, steam and trees stay put.

![Straight haul and the two earlier dead ends](harvest.png)

At (12,7) the only short branch left leads to the sack at (60,10). The western stair sits just below a bend outside this crop. The rest of the grass is a quiet way to cross the rows.

![A single haul above the grain](fork.png)

At (7,13) follow the upper line to the crate, then turn toward the sack by the short eastern drills. The open middle stays available as a shortcut.

![A shared entrance and the two ends leading out of the holding](gate.png)

At (7,9) the opening in the tall hedge still joins east to west. The north and south routes now reach the map edge. The path ends to the west of the sack at (49,18).

![At the inside corner](yard.png)

At (9,7) the walk stops at the sack, leaving the rest of the yard unmarked.

![Returning to the road by the northern field gate](paving.png)

At (8,7) the narrow way back meets the stones on the far side of the screen.

![South of the wagon stop](stop.png)

At (13,5) the rolled sack has moved from (24,15) to the eastern turn at (33,15). The old paving, crate and shrine stay put.

## What the checks measure

The graph checks read actual finished zones across six world seeds, including places with work parties, rolled supplies, wickets, harvests and road spills. Each marked cell must connect to its recorded neighbors. Each lane must have an unbroken route to the crossing. Both side routes around the thorn enclosures must survive. The checks look for two-by-two blocks, disconnected marks and blind ends. A storage stop needs an owner next to the end. A wagon stop needs two connections to actual stone. Farm and hedge marks reach the shared edge. Neighboring zones still use their own terrain rules.

This catches the original failures, including trees dividing a wheel line and a branch with no sack. One later visual comparison caught something the connectivity check missed. The route briefly left a clear line to pick up three old marks between trees. The final cost for open turf makes going straight cheaper there. Four regression cases cover that turn, the two ends of the gate walk and the old rectangular soil patch at the northern road stop.

The final run passed 773 selected EditMode tests. Seeds 1, 65, 817, 1729, 3391 and 88041 gave 172 ordinary fields, 155 hedgerow holdings and 89 old roads. All 416 passed. There were 361 ends at an adjacent stop. These are generated samples. Only the seven addresses above were compared on screen in this pass.

## Desktop checks

Each sample uses the same initial arrival and four steps on both builds. The table compares the earlier release with the revision. Single values were identical. Timings refer to instrumented world paint, excluding generation. Walking columns show mean and maximum milliseconds per paint, average writes, and total fog cells and uploads for each four-step walk.

| Location | Arrival ms | Walk ms | Maximum walk paint ms | Walk writes per paint | Fog cells | Fog uploads |
|---|---:|---:|---:|---:|---:|---:|
| Straight haul | 8.10 → 8.26 | 5.00 → 4.99 | 5.05 → 5.12 | 302 | 0 | 0 |
| Two yards | 5.71 → 5.75 | 4.26 → 4.42 | 4.63 → 4.56 | 260 | 0 | 0 |
| Upper haul | 6.93 → 7.06 | 4.68 → 5.19 | 4.74 → 5.43 | 304 → 303 | 0 | 0 |
| Road gate | 4.30 → 4.41 | 3.06 → 3.01 | 3.25 → 3.10 | 223 | 348 | 4 |
| Wagon stop | 4.13 → 4.20 | 2.97 → 3.06 | 3.32 → 3.13 | 245 | 372 | 4 |
| Long corner | 4.97 → 5.00 | 4.37 → 4.67 | 4.52 → 4.75 | 880 → 881 | 917 | 4 |
| Shared gate | 4.55 → 4.61 | 4.65 → 4.52 | 5.16 → 4.98 | 861 → 862 | 888 | 4 |

The seven idle windows on each build covered 718 frames with zero world paints and zero fog uploads. Every arrival painted the whole zone once with 2,000 fog cells and one upload. Movement still checks 2,000 cells each step. Arrival times were slightly higher on all seven. Walking performance was mixed, including 4.68 → 5.19 ms at the upper haul. There is no demonstrated speedup. All seven retained their fog counts. The existing ComputeBuffer disposal warning still appears at quit. No long memory soak.

Matching visible blueprint and cell pairs on arrival found one relocation across these seven scenes, the wagon stop sack. No roll was added for the new marks.

Starting both players at the same staged western bend (17,16), three steps east averaged 4.53 → 4.61 ms and 261 → 260 writes, without fog uploads. At (19,17) I opened the western burlap sack from above. Opening the menu and exiting it gave no world paints or fog uploads on either build. The sack still held its one item.

## The gate fight and the southern load

![The first exchange beside the wheel marks](fight.png)

From (36,12) the dagger missed. The other hand hit for four. A sari-snake answered for six. The player killed it in the next two turns and reached level two. After closing the announcement I went east through the hedge, then south and one step east. The clip uses one screenshot per step at the closer gameplay zoom.

![Eighteen steps through the shared gate to the sack](walk.gif)

At (48,18) I opened the sack to the east and took the last fire-moss. Opening produced no paint. Taking the item checked 26 cells, wrote 22 and uploaded no fog in one 0.54 ms incremental paint. A controlled clock change after the save cost one full 4.17 ms paint with no fog upload.

![The sack in daylight and controlled night](light.png)

Continue matched all 1,877 sorted survey records on the new arrival save. Reloading a pre-change save matched all 1,877 at the gate and 2,249 in the western yard. The earlier 144 and 119 wear masks matched exactly, including the old broken line in the west.

After the fight and transfer, Continue matched all 1,635 surveyed records at tick 40,160. I opened the same sack again and confirmed it was empty. The traveler had 40 HP. I did not walk every border, change a hedge or descend the stairs on this run.
