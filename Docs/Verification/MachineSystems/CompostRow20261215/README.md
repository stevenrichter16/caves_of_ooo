# The plant and the pockets

A traveler standing in a Grovelands compost row could see a mendleaf plant to the west and a compost find to the east. **C** called each a pile. Examine simply repeated the names. Only **Everything here → select the object** revealed an action, and both said Harvest.

Now the first menu offers **Harvest** on the plant and **Search the pockets** on the find. The plant tells you how many sprigs to expect. The pockets warn that the one search can come up empty. Everything here still lets you inspect the underlying row and grass.

## Same position in the private Mac player

The previous walk in BeamSalvage20261215/pockets.log and pickbaseline.log reached (20,3) in Overworld.2.6.0 at 3690. The branch had a supplied hatchet from an earlier test. Neither action requires it. Continued that same old save.

| Input | What happened |
| --- | --- |
| East, Everything here, inspect the compost row, then back out of the west menu | No time or stock spent. The two original sources, both rows and 104 drams remained. |
| East, Search the pockets | At 3700 the log said “You search the pockets and find nothing.” Find 7124 was gone. The row and purse were unchanged. |
| West, Harvest | The menu quoted 1–2 sprigs. At 3710 the pack held two mendleaf sprigs in stack 15344. Plant 7128 was gone. |
| Fresh Continue | Both squares opened on their original compost rows 7084 and 7086. Neither offered a repeat. The purse stayed at 104 and the same two sprigs offered a recipe that needs a working alchemy still. No alchemy performed. |

The shorter path saved two selections per source. If an actual choice exists, keep the list. An item, creature, second source or modified row retains the normal pile. This change concerns how the menu opens. The row remains a separate world object, with no change to terrain, placement, yield, cost or the hidden 60% roll.

## Boundary and verification

* Native tests opened the actual interaction menu over the row for all nine declared visible forage sources and the two ordinary searches. The hollow stump uses its own search label. Custom saved verbs remain. Controlled empty and successful searches stayed spent on reload. The only live search here was empty. The stump and successful payments have native coverage.
* An invisible object was selectable in a counterexample. World interaction now omits explicitly hidden owners from its target selection, description, picker and ID lookup. An unrendered owner keeps its prior treatment. A native Glowmaw control checks the hidden and visible states. No live creature encounter was staged.
* Initial native checks had 15 failures and nine passes. The first broader run passed 479 of 480. An older hidden-speaker control expected an extra picker just for an invisible resident. Independent review agreed that the visible chair should open directly. The revised test requires that exact target, an occupied reason, no chat or picker, and only the chair in the target list. Visible speakers and dropped goods retain the previous assertions. All 483 final focused cases passed, including the earlier 480. Only tests changed after the private build.
* Independent design, source and recorded gameplay review completed. The Mac test build had four warnings. The pack text is small. A separate traveler copy continued and resaved at 24337 with the same zone, cell, HP 11/43, drams, 32 pack entries and checked temper effects. All four production hashes matched. No full regression, public build, performance or cross-platform claim. Evidence is in ~/coo-verification/runs/CompostRow20261215.

[Before, the pile hid the useful action.](01-before.png) · [East, search the pockets once. A find is never promised.](02-pockets.png) · [West, harvest one or two sprigs and use up the plant.](03-plant.png) · [This search came up empty.](04-empty.png) · [Continue kept both sprigs. Concentrating them needs a still.](05-continued.png)
