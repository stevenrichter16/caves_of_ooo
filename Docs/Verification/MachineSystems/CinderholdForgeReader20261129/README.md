# The public forge at a glance

The forge and the placed camp bench give one line each for forging,
re-forging and tempering. Re-forging returns the removed component
and clears any temper. Tempering spends the brew, lowers maximum
durability and can add effects on hit. The first view also tells the
player to select the material in their pack for tool work and reclaiming.
A carried bench explains placement.

Details keeps the workshop description, the quick way to temper during
a new forge, the temper cap, the batch path and the exact cold recipes.
The public forge, camp bench and field rig use the same recipe list.
The short reader omits the optional material. The main Examine retrieves
the reviewed description setting for a forge loaded from an older save.

## Native Cinderhold play

Continue opened the earned ForgeReady save in Cinderhold at tick 7510,
with the traveler at (56, 6), 42 HP, and two earned choir iron. The
normal interaction menu reached forge 25612, one step northwest.
Examine showed all three weapon choices, the pack route and costs
on one page. The Craft preview said to pick a complete set of supplies.

Tab opened the recipe list and the original workshop description.
Escape returned to the same first page. After closing both menus, the
same traveler had the same position, tick, health, coins and pack
identities and quantities. This playtest checked discovery, the live
action list and reading costs. The actual production behavior was
covered by the native tests and earlier earned field receipts.

## Regression

The old production guide failed four updated reader tests and passed
three controls. The native pickup trace showed the same one-unit torch
already equipped and the redundant Equip correctly refused. The renderer
fixture now opts out of auto-equip so it can exercise the exact carried
item before equipping again. The final run passed all 490 cases, including all 480
from the oil and torch regression.

[First read](01-forge-first-read.png) · [Details](02-forge-recipes-in-details.png) · [Live actions](03-forge-actions.png) · [Observations](observations.json)
