# Sprayfall · Cascade Gorge

## The ground pass came first

The November gorge work included a special wet wall at (4,4). Ordinary foothills still used the older flat material sheet. I extended the daylight, fog and moving-water renderer to native foothills only. The dry bed has broken quartz, iron-rich scree and tufted growth. Stone shows horizontal fractures and a warmer edge in daylight. The three pools show deep water, shallow rims and glints. Covered water remains visible under a creature. Empty water stays wet but stops glinting. Walls and water use only the last disclosed material in fog.

The two images below show the same initial arrival at (3,1) in the private Mac player. Both use world 65, tick 39700, 1440 × 900 and the regular camera. The preceding visit to (2,1) was at tick 39660. The test driver set time and arrival. The visible object surveys matched exactly for both pairs, 1,121 rows in the west and 1,690 in the middle. The discarded first pass had conspicuous scratches and diagonal bands of wavelets.

![Old material sheet at the central pool](01-before.png)

![Quartzite and dark water with the original ground layout](02-stone.png)

The next image is a separate light check after walking west and fighting a sari-snake. The clock advanced to tick 44400 and the next wait revealed the night palette.

![Dim violet layers and cool water after dark](03-evening.png)

## Cost of the graphics change

The entries show before / graphics only. Measurements are from one run on each build and include the terrain renderer only. The westward walk involved combat, which could roll differently. This comparison cannot predict total frame time.

| Sample | Writes per pass | Mean ms per pass | Fog cells | Fog uploads |
|---|---:|---:|---:|---:|
| West gorge arrival | 3163 / 3205 | 27.37 / 8.00 | 0 / 2000 | 0 / 1 |
| Three steps east | 3303 / 195 | 18.90 / 2.19 | 0 / 347 | 0 / 3 |
| Inventory return | 3423 / 3480 | 20.35 / 3.24 | 0 / 0 | 0 / 0 |
| Middle gorge arrival | 4379 / 4487 | 28.40 / 6.57 | 0 / 2000 | 0 / 1 |
| Three steps west | 3261 / 216 | 21.20 / 2.50 | 0 / 176 | 0 / 2 |

Idle samples showed zero renderer passes and zero fog uploads over 417 baseline and 608 updated frames. While the water moved on screen the turn count stayed fixed. Both runs logged the existing ComputeBuffer warning at exit. No exceptions were logged.

## What changes on a fresh visit

The longer exposed north shore of an outer basin becomes a curving quartzite shelf. Either side stair reaches the spring. The second route is a pair of split trunks over another pool, with a front flight up from the near bank and a sideways exit at the far end. Water and wildlife can pass underneath. The two heights are ground and a single raised surface. The shelf and the tree do not connect to each other.

Each shallow spring holds 12 drams borrowed from the existing 40 in its receiving cell. One dram falls every 12 turns in the active zone. Every other wet cell stays in the original basin. Ice pauses the outlet. When the spring empties the waterfall disappears and the wet pool below remains. The spray animation can run between turns without changing volume.

The planner checks the whole width of the stone abutments and reserves a dry apron around each approach. On fresh maps a cave entrance is chosen from the dry routes away from these landings. Support and access are checked again after population. Existing saves retain their original terrain and caves.

## Test record

- The graphics-only build passed 180 checks in mistcutQuartz. Original catalog tests still check exact native frames. Renderer tests check the new relief sheet and live exposed edges on wall cover, uncover, drainage and destruction.
- The integrated run mistcutTrial passed 139 checks, including both layouts in all 11 ordinary foothill chunks across seeds 64, 65 and 1729. The tests check both feet on each route, the lower network, all upper cells, fishable basins, cave stairs and access after a save. Two initial edge cases were corrected before this run. A wider abutment had reached into the water, and the ordinary random cave builder could place a descent in a pool.
- The player and a sari-snake exercised occupied stairs. The turn before a transfer was saved, reloaded and advanced. The twelfth transfer restored 40 drams below and left zero above. A new wall could not seal a landing after Continue.
- After play review the quartz seams were broken into small faults, the rim gained sparse plants and the spring favored a three-cell-wide landing in water. All 216 checks in mistcutShoulder passed on the revised code. The original layouts stayed active in all 33 samples.

## Private player walkthrough

[Watch the walk](Sprayfall.mp4). All scenes come from the isolated game. Close-ups are crops from the normal camera. The old and graphics-only comparisons use the original terrain. Fresh visits include the revised generation, so the light and camera match but terrain, encounters and object placement can change.

![A split trunk crosses a living spray pool](04-crossing.png)

![The cut steps and the player on the trunk](05-midway.png)

![A separate stone flank feeds a wider part of the basin](06-spring.png)

The driver staged the starts at (42,15) and (7,13) in map (3,1). The first followed a fight at (37,12) with a sari-snake. The dagger strike and Rejoinder took the player to level two. Ordinary movement crossed the trunk to the east steps at (46,3). The second climb reached (19,12) north of the outlet. The player saved at tick 40030. The spring and pool held 10 and 30 drams.

![Examine shows the volume and flow rate of the quartz spring](07-read.png)

Continue matched all 1,867 visible records. Walking down to (26,13) advanced the count to 9 and 31 drams. Loading the earlier flat map at (40,12), tick 39700, matched all 1,690 records from before the change. Existing saves receive the art with no new solid terrain under the player.

![Previous save with the new art and its original ground layout](08-existing.png)

The final player averaged 6.11 and 5.77 ms for the two parts of the crossing, 5.51 ms going to the spring and 4.01 ms coming back down. Raised movement still checked 2,000 cells per step. The 280-frame idle waterfall sample had no terrain passes or fog uploads. The recorded runs mistcutLight, mistcutReturn and mistcutOldBack showed the same ComputeBuffer warning at exit and no exceptions. The video uses 24 fps sampling and short holds. The screen captures preceded a parallel update to other biomes' tilesets. The gorge has a separate stone and wood painter.

After integrating the other tilesets from 354c20775, all 45 checks in mistcutJoint passed, including native stone, upper movement, tileset selection and the saved outlet.
