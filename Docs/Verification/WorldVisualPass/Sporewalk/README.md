# Sporewalk • December 19

[Watch the stair and hollow log walk](Sporewalk.mp4). The camera crops are enlarged from the desktop player at its regular zoom. The upper frame of each pair shows Mossreach. The lower frame shows Sporewalk.

## Where the stairs end

![Timber stair at the east end of a marsh bank before and after](timber.png)

![Stone stair in Brine Lens before and after](stone.png)

Four treads sit in the opening. Only the contact shadow reaches onto the approach. The first cut was narrow and straight. The final version flares the bottom of the stair into adjoining solid faces, by up to four pixels per side. The stone opening has room on both sides. In the fen, the right edge runs along open water. The extra pixels use cached variants on the same sheet. An unexplored stair cannot put a notch in the visible neighboring face.

The traveler turns away to climb and looks toward the camera to descend. The front approach now places the feet 20 pixels above ordinary ground contact. Side contact stays at 18 pixels and the top at 26 pixels. Motion lasts 0.17 seconds on approach and 0.24 seconds across levels. This visual change leaves the movement cost alone. Creatures without walking animation still move in whole cells.

![Walking up across the first row and down across the second](steps.png)

## Where a shelf belongs

A dry edge can hold one existing hollow log. The player can reach the contents from the upper row and leave by either flight. A new visit may move the log at most four dry steps on the same side of the living wall. A log directly behind a straight cut through the fungus stays below. The mushroom wall remains breakable. A hollow log now has a mossy lip, exposed wood and a dark cavity. It keeps its original storage and loot roll.

![The deep bend at (7,4)](rise.png)

![The shorter shoulder beside the curve at (7,5)](shoulder.png)

The seed 65 player entered (7,4) at tick 39660 and (7,5) at 39700. A second route compared nine other Fruiting Wall maps in the same order, starting at 39660 and advancing by 40 ticks per map. Only (3,0) of those nine had a raised log. The final (3,9) view also had a staged night check at 45670. The ledger distinguishes these samples from walks. These are isolated foreground players. The study controls set arrival addresses, starting positions and clocks. Commands handled movement, combat, interaction and saving.

## Validation

Using the populated map generator on seeds 1, 17, 64, 65 and 777 gave 3, 5, 6, 5 and 4 raised layouts respectively out of 11 ordinary walls per seed. Of the 23 raised layouts, 21 included a lateral flight. Twelve cave stairs on those maps stayed reachable. Each rise had two working entrances. Tests covered both directions, blockers at a landing, an alternative around an occupant, removing the log, return visits, save reconstruction and the Woven Doll exclusion. The test population and a continuing character can roll different stock and positions. The breach test supplies the lower log when the fixture lacks it. The running game generated its own.

In the final stair run, **193 passed**. The runtime allocation counter was unavailable for one body readout check. The first front visit to Brine Lens met a sky-sari on the landing. The replay used the right descent, from (33,6) to (38,4). In Tendril Fen, after a healing tonic, the traveler walked up and back at x22. The old Fen and Lens starts matched 1,949 and 2,017 visible survey records. The old flat Fruiting Wall remained flat with 1,842 records matching. Counts compare multisets of survey lines. They do not establish binary save equality.

## Desktop measurements

| Matched action | Previous writes / ms | Sporewalk writes / ms |
|---|---:|---:|
| Arrive at the deep bend | 5,764 / 13.91 | 5,787 / 16.03 |
| Three steps west, mean | 303 / 10.24 | 302 / 9.83 |
| Return from inventory | 5,864 / 12.13 | 5,858 / 10.80 |
| Arrive at the second bend | 5,957 / 13.43 | 5,974 / 15.11 |

The larger scenes cost more on entry. The wider run took longer even for unchanged layouts. These single samples do not establish a speedup. Ordinary movement still checked 2,000 cells per step. Taking the gold checked 42 cells and wrote 15 in 1.20 ms with no fog upload. The paired arrivals and wider survey logged 497 and 986 idle frames respectively without a map paint or fog upload. The old player logged 498 and 992. The existing ComputeBuffer warning at shutdown remains. No long memory soak was run.

## Both logs in play

The traveler climbed from the west via (57,16) and opened the upper log at (61,17). Seven gold raised the purse from 31 to 66 drams. Continue kept the player at (61,16), the log empty, and all 1,826 surveyed records. The traveler left by the east stairs, then walked back across the entire shelf and down the west stairs to (56,16).

![Inside the raised log and the receipt](loot.png)

In the same visit I staged the approach at (31,11). Five ordinary attacks took the fruiting body at (31,10) from 8 HP through 7, 5, 4 and 2 to destruction. The first strike checked 38 cells, wrote 15 in 1.99 ms and uploaded no fog. Two steps reached the second log at (31,8). Taking 13 gold brought the purse to 131 drams. Continue matched 1,616 records, including the open breach. The lower log still held its mendleaf sprig and leather binding. By the cave stair, the traveler hit a sari-snake for 7, took 13 damage and lost another point to bleeding.

![The standing wall, damage, opening and final approach](breach.png)

The mosshulk caught and killed the 26 HP traveler on a straight retreat. On an independent replay the traveler drank a tonic, started at (23,23), waited, went west, then took three diagonal steps northwest. The hulk lost sight, reacquired the traveler, then lost sight again on the road. At the shelf approach (56,16) the hulk was at (32,14). The traveler crossed in rain with all 40 HP, then returned by both flights after a controlled clock change to tick 45671. The escape happened on the low road. The shelf was not necessary to evade this enemy.

![Three positions around the lower corner](chase.png)

![Crossing in rain and from the same position at night](night.png)

## Ranged impact

[Watch a piece of choir-iron land twice](Impact.mp4) • [Chances, equipment and class momentum](../../../COMBAT-MOMENTUM.md)

![Combat feedback from the second hit](confusion.png)

At (5,6) a normal harvest of the vein at (3,3) yielded one choir-iron ore and cost 15 Rot Choir reputation. I staged the thrower at (36,8) for the first throw and on the dropped ore at (38,8) for pickup. The 15% chance shown in Examine was live. No roll or status was forced. The first hit dealt 2. Pickup cost a turn, and the snake hit for 6. Throwing the same unit again dealt 1 and confused the snake. The snake missed and the traveler countered for 7. Continue matched 1,533 records. Look showed 4 HP, one turn of confusion left, and the same ore at (37,8). F3 showed 20 Ranged and 20 Improvised. Rejoinder also earned 10 Melee and 10 Short blades.

The first combat run caught 14 cases in which ordinary materials lacked the Throw action. Enabling Handling on those five blueprints fixed them. **784 checks passed** in the expanded run, covering command validation, existing throws, status thresholds, armor bypass for a single impact, prior class points, recovery and Examine. The armor and bleeding cases used controlled dice in the real command. Only confusion was observed in foreground combat. The first throw took two incremental passes, averaging 27 cells checked and 18 writes in 0.68 ms, with no fog upload. No combat speedup is claimed.

The stair and placement comparisons used the isolated player before the ranged update. The two descents from the log, breach, pursuit, combat and final reloads used the subsequent player including the projectile changes. The two films use crops from game frames, with pauses, cuts and labeled slow motion. The jump between the two logs and the change of position to recover the ore are controlled starts. The recordings omit setup time.
