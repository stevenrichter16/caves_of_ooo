# How much timber is right here?

December 14, 2026 · The Grovelands and a peat bank · Outdoor action audit

## Start with the tool

Standing one step northwest of a tree, the traveler examined a sound hatchet carried in their pack. It told them to look for a dry fallen branch and described cutting one length of wood. The tree beside them already offered three.

The hatchet now points to one visible source within reach and repeats the actual option from **C**. When a useful local action is available, the longer list of other sources lives in Details. A nearby ordinary source takes priority over spilling a container or giving up a workshop. No second target picker is needed. The player still chooses what to cut in the world.

![Instructions beside the Grovelands tree](tree.png)

## The same decision from two directions

- At tick 25827 the traveler stood at (56,17) in the Grovelands. The hatchet pointed southeast. The tree offered **chop for timber (3)**. Examine and Back left both the tree and the traveler's two lengths intact.
- One cut at 25837 removed tree 82656. The existing timber stack went from two to five. The exact hatchet stayed in the pack. Continue kept that state and the local offer disappeared.
- In the peat country, a private copy of the traveler walked to (73,18). The southeast hollow log offered one length and could also be opened. The old highlight gave no warning. Both the carried tool and **Chop** now explain that chopping destroys the container and spills its contents. Neither says what is inside. The traveler backed out at tick 24437, keeping the log, hatchet and timber. The actual spill and ordinary pickup are covered by the existing native container tests.

![Hollow log warning on the carried tool](log.png)

![The same warning before selecting Chop](warning.png)

## Coverage

| Source | Timber | What matters |
| --- | ---: | --- |
| Tree, dead tree | 3, 2 | Lose the tree. A burning or destroyed source is unavailable. |
| Hollow log | 1 | The contents fall to the ground. |
| Gleaners’ fallen branch | 1 | The ground must be dry and the local weather and season must allow cutting. The stock can be spent. |
| Reclaimable pallet | 2 | Follow the actual dismantling action. |
| Fallen frame salvage, collapsed drying frame | 4 each | Both use the common yield label. |
| Field work rig | 2 | Dismantling removes the workshop. |

The wood capability is explicit. The guide ignores an ordinary chest and unavailable tools, hidden, spent or distant wood, and invalid yields. It reads the current cell and its neighbors without opening the target's menu or reserving goods. The ordinary action still owns the harvest and cost. The recipe for processing a carried slat is separate.

The first comparison reproduced 19 failures in 41 cases. All 381 focused checks passed after the first correction. A live look found that the count could wrap onto a line by itself, so the action now starts on its own line. Highlighting Chop on a hollow log also exposed the missing spill warning. A separate native test reproduced the empty hint. The final run passed 382 of 382 focused cases. Independent source and recorded gameplay reviews confirmed the direction, amount, cost and warning. Harvest costs and yields did not change.

The private Mac build ran GameBootstrap using keyboard input on an Apple M5 under Unity 6000.3.4f1. It built with four warnings. The previous and final private players both logged thread and ComputeBuffer cleanup warnings on exit. No full regression, performance benchmark, public rebuild or Deck trial. Local evidence is in `~/coo-verification/runs/TimberReader20261214` with the older tree reader in `../WaterFromPack20261214/grove-walk`. A separate Continue and save on an isolated traveler copy matched the original tick, place, health, money, 32 carried entries and existing three temper effects. All four original save and backup files retained their hashes.

The lesson is to show the available action before the list of possibilities, and to put irreversible consequences where the player is about to act.
