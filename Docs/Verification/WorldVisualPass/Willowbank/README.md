# Willowbank • River Meadow

[Watch the walk and the waterfall](Willowbank.mp4)

The original berry patch stood a few strides inland. The first raised version put a little mound around it. The new version runs from the western meadow to the reed bend. A dry walk connects two stairs twenty cells apart. Step toward the river to reach the pool. Cross the old track on the low ground to get to the strongbox.

## The bend at (8,6)

![The flat bank on the first visit](arc-First.png)

![The new walk follows the waterline beneath the berry bush](arc-Gold.png)

The foreground bank is nineteen cells across at its widest. The pool spills from (17,18) into the actual channel at (17,19). A second rise follows the old path to the strongbox at (62,5). Its lock and contents stay with it. The old draw point at (39,14) retains its own three drams.

## The paired inlets at (11,6)

![The original inlets and route past the shrine](delta-First.png)

![Two approaches to the shrine with a separate dry cargo walk to the south](delta-Gold.png)

The path ends at a stair to the offering stone. The side exit leads back toward the trees. The crate has a different pair of stairs. In a separate movement test a wounded scribe chose sanctuary on the upper floor and reached the stone from (58,11). A donation from the ground failed without taking any money. Upstairs, five drams bought 150 turns of Stoneskin.

## How the water works

A raised pool starts with six drams. Every twelve player turns in this zone, a dram leaves the lip and reaches the plunge pool. Carry some off in a flask and that much less is available to fall. A permanent water coating marks the channel. The coating supplies no recoverable drams of its own. The river stays wet after the landed water is collected. A temporary spill, a dry channel, ice or unlike liquid prevents transfer. The supply does not refill.

When both ends are visible, the animation plays at twelve frames per second. Highlights drift to the lip, accelerate along the face and break into spray above two spreading rings. With the destination hidden the pool stays still. The source disappears when exhausted. This pass covers a single exposed front lip into running water. General fluid routing, lateral falls, other liquids and arbitrary pouring on upper floors remain future work.

## Verification

The comparison uses the foreground Mac test player, seed 65, 1440 × 900. World arrivals, clock and starting positions for the short walks were staged with the private driver. The bend starts at tick 39,660 and the paired inlets at 39,700. The comparison shots show the desktop map at its original pixel size. The movie uses enlarged crops. The app excludes the driver.

### Generation after population

| Seed | Raised / eligible | Two separate walks | Waterfalls | Cave stairs retained | Raised cells |
|---|---:|---:|---:|---:|---:|
| 1 | 1 / 10 | 0 | 0 | 0 | 16 |
| 17 | 4 / 12 | 2 | 2 | 1 | 158 |
| 65 | 3 / 14 | 2 | 1 | 1 | 259 |
| 1729 | 3 / 14 | 0 | 0 | 2 | 106 |
| 88041 | 1 / 15 | 0 | 0 | 0 | 16 |
| **Total** | **12 / 65** | **4** | **3** | **4** | **555** |

Across the same seeds, looking for usable waterfront after trying the original goods and shrine added two paired sites on seed 17. They occupy previously empty shore beside an existing working bank. The other 53 eligible locations remain flat. The numbers describe these five seeds only.

Each high area has two reversible flights with dry approaches and clear runouts. Validation checks the lower network independently with all four exits, cave entrances and other ground activities in place. Tests use real movement with a snake blocking the first exit, then try to build on both stairs and remove the supporting ground after a reload. The player can still reach the bank after its container is gone.

Tests loaded a save partway through the second transfer, waited beyond exhaustion, recovered six drams downstairs, and checked the river still held water. A separate run drew all six directly from the upper pool. A net did not gain any new fishing grounds.

### On foot

![West stair, berries and water going over the edge](spring.png)

![Beside the offering stone after paying five drams](offering.png)

![Poisoned on the way down from the crate](viper.png)

At the inlets, I approached the shrine from (58,11), donated five of 31 drams and followed the side flight down to (66,9). From a separate start at (47,21), I climbed to the crate, took dried meat and met a viper coming around the foot of the stair. I also tested a dagger strike on the low path from (36,12). It dealt seven damage to a sari-snake.

From the west approach at (8,15) I walked to (17,17) next to the pool and saved after eleven steps. Continue restored that position and all 2,154 rows in the scene survey. I gathered two wild berries and went down the east stair. After waiting out the rest of the flow the stream, spray and pool were gone. The lower water remained. The viper approached from below at the crate. It did not need to cross floors to reach the player.

### Performance

Before / after on matching arrivals and steps. Milliseconds refer to the map pass. A single timing sample is sensitive to other work on this Mac.

| Sample | Tile writes per map pass | ms | Fog cells | Fog uploads |
|---|---:|---:|---:|---:|
| Bend arrival | 6580 / 6827 | 6.61 / 12.48 | 2000 / 2000 | 1 / 1 |
| Three steps east | 166 / 164 | 2.64 / 2.56 | 0 / 0 | 0 / 0 |
| Inventory return | 6580 / 6576 | 4.31 / 3.72 | 0 / 0 | 0 / 0 |
| Inlets arrival | 6701 / 6848 | 4.35 / 6.75 | 2000 / 2000 | 1 / 1 |
| Three steps west | 204 / 199 | 2.57 / 2.51 | 0 / 0 | 0 / 0 |

The bend and inlets both cost more on arrival. Walking still checks 2,000 cells per step. Five stationary windows in each comparison covered 608 frames with no map passes or fog uploads. At the waterfall another 329 stationary frames had zero map passes or fog uploads. The captured frames changed at the pool, falling sheet and splash. Six waits around exhaustion used incremental updates averaging 35 cells and 29 writes per turn. The existing ComputeBuffer warning on exit persists.

### Test scope

The initial tests tried to place a fisher inside a new solid foundation. The revised check stands the actor on the corresponding walkable cell and still checks that a net cast is unavailable. The expanded run passed 234 tests. After the new platform tilesets landed, the integrated run passed 36 checks including both River Meadow layouts and the four tilesets. Those runs overlap.

The first player trial could select the pool but Examine then rejected its upper anchor. The fix checks the subject, viewer and body on the displayed floor. A second focused run passed 190 checks including visibility, body references, draw actions, examination and the five-seed survey.

In the corrected player, Examine showed six drams at tick 39,770 after Continue and five at 39,780 after one wait. The scene survey matched all 2,154 records. A pre-change version 8 save of the flat inlets restored all 2,182 recorded rows in place. I walked three steps west there. Existing visits retain their layouts. The controlled starts and tests used only private save copies.
