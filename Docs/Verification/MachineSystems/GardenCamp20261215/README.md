# A garden bed between crops

In the Sodden, a traveler had just gathered three sumpsieve and still had the last seed. Could the camp still stand on the cleared bed until it was time to replant?

## What happened before

I started from the [earlier harvest](../CampGarden20261213/README.md) at (34,12) in Overworld.15.7.0, tick 7550. I took up still 15138, tilled the grass to the south and picked up the torch underfoot. With that obstruction gone, the original harvested bed to the east accepted the still. The ground still read “prepared planting bed.” The C menu offered all three seed types. The packed sumpsieve seed offered both east and south. Choosing east spent the seed and put crop 23330 directly under the still at (35,12). On a separate newly hoed southeast bed, C also let me plant under that same still.

## The change

The traveler can share the ground over time. When the still stands there, the bed says what covers it. The spare bed remains available. Lifting the still or moving it clears the patch for planting if the soil is otherwise suitable. An existing crop keeps its ground. No new tilling, seed refund, rain allowance or ownership transfer is involved.

Keeping equipment off all tilled ground would take away a useful campsite. Hiding the planting choice alone would make the empty patch look lost. A new sign of trouble would be a traveler spending another hoe action after lifting their own gear. Keep the visible bed attached to the soil through both uses.

## After the change

From the same tick 7580 checkpoint, the still could be set down to the east from the pack or from the ground menu. Parking it from the pack took one turn. At 7590 the ground named the covering still. The C menu no longer offered a seed there. The packet in the inventory still offered the southern bed. A fresh Continue kept the still on the eastern bed and seed 23329 in the pack.

* **Take up.** Lifting the still at 7600 restored the three seed choices. Planting sumpsieve at 7610 spent the one seed. I put the still on ordinary grass to the west at 7620. Fresh Continue kept crop 23330 to the east and the same player-owned still installed to the west at (33,12). The bed on grass 19151 kept rain window 12 throughout.
* **Move.** From an earlier save with the bed covered, cancelling Move kept the clock at 7590. Moving the still west at 7600 freed the patch. Planting at 7610 prevented moving the still back. The refusal left the clock at 7610 and both objects where they were.
* **Move the plant.** The first playtest exposed a second route onto covered soil. After planting south, the young crop could still be moved under the still to the east. On the final build, the same saved crop at 7600 offered no move there until I lifted the still. Transplanting at 7620 and continuing kept that exact crop in the eastern bed. Its relocation menu still uses coordinates.
* **An older overlap.** In the save with both objects on the eastern square at 7600, I selected the still through Everything here and took it up. The original crop remained planted, the still returned to the pack and the rain window stayed at 12.

![The standing still covers the bed. Its menu explains why the ground is unavailable.](1-covered-bed.png)
![Taking up the still restores all three seed choices without another turn of tilling.](2-open-again.png)
![After Continue, the sumpsieve can be watered or moved to the spare bed.](3-growing-again.png)
![On the other branch, taking up the still opens the east bed for a transplant.](4-transplant-after-lifting.png)

## Checks and limits

* Native Unity EditMode. The first run passed 111 controls and failed 11 new checks. After the planting fix, 589 passed. A second challenge placed a crop during the placement action. Eleven kits still committed on top of it. The pump intake already refused. The final check now keeps the incoming crop and restores the kit. The transplant follow-up reproduced three more failures with two controls passing. All 1,113 final focused tests passed.
* Coverage includes all 40 seed blueprints on covered ground, all 12 kit kinds loose and installed, all 12 facing an arriving crop, three other fire sources, two laid devices and a cord snare. The planting side also tests a late arriving fixture, a hidden blocker, an old rain marker and a handed-over installation. These are separate category checks. Only the still and sumpsieve were used for the complete outdoor sequence.
* A separate copy of the production traveler kept tick 24337, position, 11/43 HP, 705 drams, 32 inventory entries and all three tracked effects after Continue and a fresh save. Four production hashes matched.
* Hardware and evidence. Private Mac GameBootstrap on Apple silicon, Unity 6000.3.4f1. Keyboard actions from copied checkpoints. No new items, weather or world state injected in play. The private build reported 22.3 seconds, zero errors and four warnings. No controller, Intel, performance benchmark, public package refresh or full regression.
* Independent design, source and recorded gameplay review. Local receipts in `~/coo-verification/runs/GardenCamp20261215` include the earlier `before.log`, `se.log` and `transplant.log`, final `verified.xml`, `garden-final.log` and `harvest-save-compatibility.json`.

The reusable check is to try both orders on the same square, including the moment when the other action has already been chosen. A bed and an installation can each have correct rules in isolation and still overlap.
