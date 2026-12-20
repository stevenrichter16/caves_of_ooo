# Pollen · Two meadows and two fallows

The four locations lie in a row on seed 65. On a fresh visit each has one connected upper floor. A returning player keeps the terrain, storage and encounters from the original visit.

[Watch all four routes](Pollen.mp4)

## The meadow above the cave at (8,4)

![Same trail, viper and descent before and after the crescent](Crescent.png)

The curve opens toward the pipe and pool. From the west, climb beside the flowers, take an antidote from the shelf, then choose between oil on the north arm and a torch on the south arm. The original berry patch and viper are below. The trail still goes straight to the steps down. No supplies or climb are required to reach them.

## The sorting room at (9,4)

![Open lane followed by the raised sorting room and its separate receiving court](Loft.png)

The gap between thorn rows opens onto a berry basket and loading area. Walk east above the lane to two doors into the sorting room. An oil barrel occupies the brick corner, with a torch and hatchet on either side of a flagstone aisle. Each wall, door, floor square and cutaway shade panel is an independent object. The original strongbox remains on the grass to the southeast. No trap or keeper was added. A previously committed worksite disqualifies this plan.

## The cook and the mill at (10,4)

![Original oven and hand mill above, updated sprites below](Work.png)

The oven now has a visible mouth and chimney and the mill has a hand crank. The base pass kept the same owners and used existing frames. The same pass made the meadow use its updated crate and sack art when the approved object is visible.

![Same kitchen before and after the raised growing strip](Kitchen.png)

The cook and the oven sit on opposite sides of a living hedge. The two low stairs alone offered little advantage over walking along the south lane. Side stairs now shorten the trip. In the first side-entry version the cap hid the oven and the grain overlapped the eastern stair. The west approach now turns by the mill. The grain grows on the south lip. Walk south once from (16,17), then east five times to reach the cook's side. The two planked cells pass over intact thorn. The lower path remains open.

## The hive bank at (11,4)

![The flowering margin before and after adding the hive bank](Honey.png)

The western flight starts beside the original hive. The gallery leads past a basket of comb, two berry bushes, a wickrush candle and another harvestable hive. The east stair leads toward the croft. The south stair leaves a second way out of the middle of the gallery. Both original hives, the flower drifts and the farmer's walls remain below.

## Generation and access

| Address | Upper cells | Ground ends of stairs |
|---|---:|---|
| 8,4 | 62 | (57,8) (65,11) (72,5) |
| 9,4 | 93 | (51,18) (71,21) (74,18) |
| 10,4 | 13 | (16,18) (17,21) (20,21) (21,18) |
| 11,4 | 36 | (12,22) (19,23) (26,21) |

Counts include supports beneath walls and fixtures. Across seeds 1, 17, 64, 65 and 777, 53 ordinary candidate sites matched formation and encounter. Earlier passes already served 16. These specific arrangements fit four, all on seed 65. The remaining 33 require other layouts. The selection uses local objects, terrain and reservations. The generator has no seed or address whitelist for the four additions.

For each plan, test the low road from the west after placing the fixtures. Keep formerly reachable ground outside solid supports, the center, four edges and any cave descent reachable. Check both directions of each stair and access to the upper working area. Reject the plan if that fails. Tests walked all 13 flights in both directions, temporarily blocked each with a snake and found another way down. They also tried permanent blockers and support removal, closed the front door, broke a corner wall, emptied the shelf and reloaded each upper floor. A closed door leaves the second exit available. Simultaneous occupation of every stair by mobile creatures was not tested.

## Playing the routes

![Player carrying the hatchet inside the sorting room](SortingRoom.png)

I took the antidote, equipped the torch, used the original cave descent and came back. In the next field I entered from the south, picked up and equipped the hatchet and walked out through the east door. The lower strongbox still offered Unlock. I crossed under the arch from south to north.

![Standing and cut grain, with the resulting meal and honey in the pack](Harvest.png)

After the six steps across the hedge I went back up, gathered one emberwheat sheaf, came down the south steps and cooked that sheaf in the original oven. The hand mill on this visit offered examination only. At the apiary I took the candle, harvested two honeycomb, walked off the eastern end and entered the existing farmhouse from the north.

![Torchlight and a viper on the hive bank](Night.png)

[Watch the short pursuit loop](Pursuit.gif). At ground level a thrown dagger took the wild viper from 8 to 4 HP. Its bite cost one HP. After moving the clock forward and starting by the western flight, I walked east. The same snake climbed after me, crossed the bank, descended the central stairs and followed on the grass. It was at (14,22) above, then (19,22) at the stair head and (22,24) below. The two early blocked west inputs at the base were cut from the loop.

### Conditions and saves

Captured in a foreground isolated Mac player at 1440 × 900, ordinary zoom. Crops and nearest-neighbor enlargement show actual frames. The five pairs above use matched player positions at day tick 39660. Work compares the previous version with the ground pass. Each other pair compares the ground pass to the playable layout. The private driver selected addresses and set walk starts, including the cave approach, oven, farmhouse door and combat approach. The video cuts between those starts. The night clock was staged at 45330. Steps, attacks, harvesting, equipment, cooking and inventory changes used the game controls.

Across the four central views the ground pass retained 2,297, 2,229, 2,209 and 2,109 visible rows after normalizing new IDs. The final build lost none of these original rows. These are visibility samples. In particular the western hives are outside the exposed portion of the centered fourth view. We checked them separately from (8,21).

The save from (23,22) after harvesting returned upstairs at tick 40470 with 1,745 visible rows identical including IDs, candle and honey in inventory and the hive still gone. The east stair worked after Continue. The pre-change visit at (50,20) in the first meadow returned at 39700 with all 2,297 visible rows identical. The three neighboring addresses revisited from that save still had their original flat ground. No personal save was used.

### Rendering checks

| Same day, first meadow | Previous | Pollen |
|---|---:|---:|
| First arrival, one render pass | 16.19 ms | 24.34 ms |
| Writes on first arrival | 7,147 | 7,286 |
| Idle Unity frames with zero redraws or fog uploads | 181 | 180 |
| Four level steps, mean time per render pass | 2.79 ms | 2.85 ms |
| Mean writes per step | 338 | 337 |
| Inventory return, one pass | 3.95 ms | 4.04 ms |

One paired run. The extra first-entry cost merits further measurement. The previous candidate with the same crescent took 23.72 ms. Ground art alone took 16.56 ms. All first arrivals touched 2,000 fog cells with one upload. Walking still checked 2,000 cells per step. The four day steps and inventory return uploaded no fog. Emptying the shelf needed one incremental pass over 69 cells, 52 writes and no fog upload. Grain and comb each caused a turn and a full 2,000-cell check. At night four steps with light and pursuit averaged 3.85 ms and 1,209 writes per step with four fog uploads. The next 187 idle frames needed no redraws or uploads. No sustained memory or frame-rate benchmark was taken. The existing ComputeBuffer warning remained on player exit.

### Automated checks

The isolated Edit Mode regression run passed 300 of 301 cases. One earlier Larkspur test treated the shared meadow rendering flag as a guarantee that at least five flowers had moved upstairs. The original assertion remains for the older herb walks. For a Pollen crescent, the test now requires at least five flowers, all on the lower floor, plus the high torch, antidote and oil. The 17 Larkspur and Pollen cases passed on rerun. Together those runs cover 301 distinct passing cases. The other 284 were not repeated after this test-only change.
