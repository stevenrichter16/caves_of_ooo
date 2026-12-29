# A garden bed between crops

In the Sodden, a traveler had just gathered three sumpsieve and still had the last seed. Could the camp still stand on the cleared bed until it was time to replant?

## What happened before

I started from the [earlier harvest](../CampGarden20261213/README.md) at (34,12) in Overworld.15.7.0, tick 7550. I took up still 15138, tilled the grass to the south and picked up the torch underfoot. With that obstruction gone, the original harvested bed to the east accepted the still. The soil was still labeled ready for planting. The C menu offered all three seed types. The packed sumpsieve seed offered both east and south. Choosing east spent the seed and put crop 23330 directly under the still at (35,12). On a separate newly hoed southeast bed, C also let me plant under that same still.

## The change

The traveler can share the ground over time. When the still stands there, the bed says what covers it. The spare bed remains available. Lifting the still or moving it clears the patch for planting if the soil is otherwise suitable. An existing crop keeps its ground. No new tilling, seed refund, rain allowance or ownership transfer is involved.

Keeping equipment off all tilled ground would take away a useful campsite. Hiding the planting choice alone would make the empty patch look lost. A new sign of trouble would be a traveler spending another hoe action after lifting their own gear. Keep the visible bed attached to the soil through both uses.

## After the change

PLAY

PHOTOS

## Checks and limits

* Native Unity EditMode. The first run passed 111 controls and failed 11 new checks. After the planting fix, 589 passed. A second challenge placed a crop during the placement action. Eleven kits still committed on top of it. The pump intake already refused. The final check now keeps the incoming crop and restores the kit. All 1,065 focused tests passed.
* Coverage includes all 40 seed blueprints on covered ground, all 12 kit kinds loose and installed, all 12 facing an arriving crop, three other fire sources, two laid devices and a cord snare. The planting side also tests a late arriving fixture, a hidden blocker, an old rain marker and a handed-over installation. These are separate category checks. Only the still and sumpsieve were used for the complete outdoor sequence.
* SAVE
* Hardware and evidence. Private Mac GameBootstrap on Apple silicon, Unity 6000.3.4f1. Keyboard actions from copied checkpoints. No new items, weather or world state injected in play. BUILD No controller, Intel, performance benchmark, public package refresh or full regression.
* EVIDENCE

The reusable check is to try both orders on the same square, including the moment when the other action has already been chosen. A bed and an installation can each have correct rules in isolation and still overlap.
