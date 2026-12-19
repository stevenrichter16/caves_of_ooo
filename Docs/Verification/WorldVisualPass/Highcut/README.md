# Highcut • Bog Face in the Sodden

[Watch both crossings, the fight and the return after Continue](Highcut.mp4). These are cropped foreground game captures at ordinary zoom. The edit adds captions and brief holds. Arrivals and the late rain view use a staged location and clock. Movement, inventory, combat and damage use normal game controls.

## Long cut • seed 65 at (18,1)

![The same arrival before and after adding the long cut](face.png)

The long face stands above grass between the work area and the pool. The cut runs west to steps facing sideways. On the first visit the player took the front flight at (39,10), went along the top to the west foot at (17,6), reversed the crossing and came back to (40,12). The 58 steps left health at 26. The low path still runs through without a climb.

## Recessed cut • seed 65 at (17,2)

![The same arrival before and after adding a second pool and a recessed shelf](fork.png)

The two faces meet around a recessed flight. There is a choice between the dry gap at ground level and a high route past the drying mat. Water edges lie flat. Only the raised peat has a projecting face and a shadow at its base. The cuttable low banks keep their own damage art. Buried finds have no surface marker.

![Taking the brick while a sari-snake climbs after the player](Work.png)

The player went up at (40,8) and took one dried peat brick from the basket at (45,6). A sari-snake followed and missed. Rejoinder dealt 12 damage. The player stepped back and the snake died bleeding. F3 showed 10 points each in Melee and Short blades, and the player reached character level two.

After leaving by the east steps at (58,8), the player cut the low bank at (61,8). A bandfrog bit and confused the player during the cut. The player killed it, finished the opening, walked through and returned up the east steps to save at (48,8). Continue restored the player on the shelf with 35 HP. The opening was still there. After walking back down the front flight to (40,12) the player climbed again and reopened the empty basket. Its pack view showed the same dried peat brick.

![The recessed shelf in rain after advancing the clock](Night.png)

## Verification

- Foreground private player at 1440 × 900. The same isolated starting save was used for both first visits at ticks 39,660 and 39,700 on d82b79836 and Highcut. The two comparison pairs show the old view first. The late view uses tick 45,670 after three eastward moves. No player saves were used.
- Exact visible row comparisons including entity IDs on Continue matched 2,249 rows on the initial shelf, 2,194 on the edited shelf and 1,786 in an old visit. The old visit remained flat. These checks do not compare the entire save file. The basket was separately opened in play.
- All 286 targeted tests passed. The five fixed seeds 1, 17, 64, 65 and 777 produced 35 ordinary Bog Faces with 16 cave stairs. The dry route checks walk reversible movement edges after population and again after removing a low bank. They cover all upper cells, both feet, exits, the focal point, stocked basket and cave stairs. A separate movement test loads each of the two saves with an actor occupying one approach and uses the other exit, then clears the first approach for the return.
- Fresh ordinary wilderness only. A failed placement leaves the footing flat. Named places, districts and visited chunks retain their own rules. The basket contains a finite brewing ingredient. The mat has no crafting action. The solid supports remain protected and cannot be mined. Visibility, lighting and weather still share some state across heights.

## Desktop cost

One matched pair of runs. The numbers are map renderer passes, not full frame times. Changes to sight and the number of visible cells make the costs of individual art changes hard to isolate.

| View | Previous writes | Highcut writes | Previous ms | Highcut ms |
| --- | ---: | ---: | ---: | ---: |
| Long cut arrival | 5,556 | 8,166 | 10.51 | 16.60 |
| Recessed cut arrival | 6,685 | 8,337 | 8.92 | 12.30 |
| Three steps east, mean per step | 666 | 725 | 5.75 | 7.64 |

Each arrival uploaded fog once. Each step checked 2,000 cells and uploaded fog once. Taking the brick checked 78 cells, wrote 99 tiles in 2.43 ms and uploaded no fog. The first two bank strikes wrote 71 and 52 tiles. Removing the bank changed sight and cost a full pass with 6,422 writes and one upload. Idle windows at both arrivals and during rain recorded zero map passes or uploads. Closing the reopened basket and another 151 idle frames also produced none. A long memory soak remains outstanding. The existing ComputeBuffer disposal warning still appeared at shutdown.
