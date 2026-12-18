# The old road through the Spread

[Spread layouts](../../../DesignLab/BIOME-LAYOUTS.md) · [Survey map](../../../WORLD-VISUAL-PASS.md)

December 18, 2026. The top of each comparison shows the original approach. The lower view shows a newly generated road. Both use seed 65, the same daylight, the same player position and the same camera in the isolated 1440 × 900 Mac player. The clock and map arrivals were staged. Local movement, combat, pickups and visibility used the game controls.

## The broken gate at (8,7)

![Northbound wheel ruts beside the carriageway and the footpath beyond the hedge](gate.png)

The old sack sat at (30,2). Now it rests beside the ruts at (46,9). The quick way across stays on the stones. For cover, turn north through the gate at column 45, head east at row 5 and take the narrow trail at column 57 back to the road.

On the first walk I took dried meat and reached 22 of 22 carry weight. One spark-root stayed in the sack. A sari-snake caught up while I was there. It hit for three damage before I killed it and leveled up. A viper interrupted the eastward turn. The fight left me three columns short of the turn. I went south too soon and broke one hedge. I retraced those steps, found the footpath and rejoined the stones. The sack fell out of view at (57,5) and came back into view at (57,12). I finished at (45,12) with 23 HP.

That walk used the first build, before the changes to the stone colors and turning ground. Continue matched all 2,061 sorted visible records at tick 40,270. The missing hedge, remaining item and full pack persisted. I could walk the path in reverse to (57,6). The save was made after combat.

I repeated the route on the final build, this time saving **before** the fight. Continue restored the sari-snake at (45,10), one item in the sack at (46,9), a full pack at (46,10) and all 2,015 visible records at tick 39,750. After fighting the snake and a viper I reached (57,5), followed the footpath back to (57,12) and returned to (45,12) with 32 HP. All 17 hedges remained intact. The same screen hid the sack until I came back to the road.

## The wagon stop at (13,5)

![Before and after at the southern pull-off, with the river shrine just east of the return](stop.png)

The second road keeps the stairs at (11,3), the shrine at (37,18), the sign at (47,9) and the crate at (20,20). The eastern exit bends toward the shrine. The paving itself never moves. The new sack position is (24,15), a short walk from the west opening.

![Fourteen steps down the eastern turn and along the back of the hedge](through.gif)

On the final build I continued at (36,12) beside the sari-snake. It hit my left hand for one damage before I killed it. The loop starts just after that fight. I walked south three steps, west two, south three and west six. The last frame shows the player behind the tall section at (28,18). From here the crate was visible and the sack was hidden. At (22,18) I could see both.

![The sack before taking the gold and meat, then the path beside it as the menu closes](stock.png)

I walked north to the shoulder, stepped east and opened the sack from (23,15). Three gold and dried meat brought me from 31 to 46 drams and 20 to 22 pounds. I left through the western opening and followed the road back east. Continue matched 2,067 sorted visible records at tick 40,190. The sack stayed empty, the crate kept both items and the pack stayed full. Going the other way a viper interrupted the approach, leaving me one column over at (23,18). I came out at (37,12) with 40 HP. The earlier arrival save also matched all 2,066 records before the snake fight.

![The same return with the clock advanced to darkness](light.png)

The light comparison uses the same spot after the fight. I advanced the clock from tick 40,190 to 46,260 in the private player after saving. The road darkened, the crate remained hidden and the sack remained visible. The older save from before this change kept its original materials, no new hedge, two items at (14,2) and all 2,136 visible records. The survey checks visible records. It does not compare entire save files.

## Generation and visibility

- New ordinary OldRoad chunks on current exploration routes can receive an entrance, a turnout or only the paving when no clear return fits. The north and south crossings choose the type. The layout fits around the actual grass, plants, hazards, stairs and stock. The road spill tries the new stop first, using the original reward source and reachability checks. The roadside exchange retains its own admission and stock rules.
- The original 430 and 442 road cells matched by coordinate. Neither local movement costs nor road connections changed. Four east and four west steps still took 40 ticks each. The new ground art reads the exposed edges saved on each dry stone. It uses 16 edge patterns and six variations. The ordinary visibility and ground checks still decide what can appear in the world or in Look.
- **403 selected Edit Mode tests passed**, including the road, exploration, terrain, exchange, source, sight, rendering and field regression checks. Across seeds 1, 65, 817, 1729, 3391 and 88041, 53 entrances and 36 pull-offs had connected tracks, two joins and access to the other three borders from the west. All 365 sampled containers, plants, stairs and shrines had an adjacent reachable cell. The walkability check treats actors as movable. The game still has real fights, hazards and occlusion.

## Mac player timings

| Sample | Original ms per paint | Revised ms per paint | Writes per paint, original → revised | Fog uploads, original → revised |
|---|---:|---:|---:|---:|
| Enter (8,7) | 4.77 | 5.38 | 6,361 → 6,248 | 1 → 1 |
| Four steps east | 2.12 | 2.96 | 105 → 222 | 0 → 4 |
| Enter (13,5) | 3.30 | 4.19 | 6,521 → 6,324 | 1 → 1 |
| Four steps west | 2.10 | 2.99 | 141 → 244 | 0 → 4 |

Both 0.9-second idle samples had zero paints and zero fog uploads. Opening the sack did neither. Taking both stacks and returning to the world checked 86 cells and wrote 46 in 1.67 ms with no fog upload. The lighting change took one 5.28 ms paint with no fog upload. Movement still checks 2,000 cells per step. The four eastward steps changed 348 fog cells and the four westward steps changed 372. These are short matched samples. Movement and transitions cost more here. Profile the full walk and fog changes before expanding the renderer. The existing ComputeBuffer disposal warning remains on exit. There was no long memory test or live rain run. A wet stone was checked in Edit Mode.
