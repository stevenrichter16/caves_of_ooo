# Make a camp box from salvaged timber

Select **Camp box** under **Crafting → Recipes → Field supplies** or
use the action on a stack of salvaged timber. Four sound timbers make
one empty camp box. The box weighs 12 pounds and holds 12 separate
items. The recipe uses the usual carried-storage weight limit.

This gives a traveler a local way to get a box when a quartermaster
has none to sell or the purchase is too dear. A player can still use
an existing box or buy one where a shop stocks it.

## Checks and play

The native test compares a five-unit stack with the same stack after
crafting. One timber remains and one empty ordinary box is in the
pack. The box can be placed normally. Separate checks cover short
stock, charred timber and a pack with too little room. All three
keep the original timber.

The seed-65 traveler continued their earned Peat Works save with 17 drams.
Ordinary harvesting took four salvaged timber from the original drying
frame. Crafting at turn 5230 used those four units, took one action and
increased carried weight from 55 to 63 pounds. The box was empty and no
money was spent. The traveler had lost five HP to local wildlife on the
walk to the frame.

The same box was set down at (40,3). The player moved the silver sand
previously gathered at Sill from their pack into the box and opened it.
A save from the normal game view at turn 5440 and a fresh Continue kept
the exact installed box and the silver sand. The initial save attempt
captured the starting checkpoint while the container view was open.
Its separate archive is excluded from the persistence proof.

The two recipe checks failed on the old runtime and the 11 controls
passed. All 215 focused Unity checks passed on the implemented recipe.
Independent review confirmed the tests, native actions, both screenshots
and the saved box and contents. Both preference files, 880 normal save
files and 87 unrelated tracked files matched their recorded bytes.

- [Craft the box](01-craft-the-box-from-earned-timber.png)
- [Open the stocked box](02-use-the-crafted-box.png)
- [Verification record](observations.json)
