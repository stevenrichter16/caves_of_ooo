# Browse recipes from a carried container

December 16, Sill. If I can see the clay in my camp box and already carry its weight, do I have to take it out just to find out what I can make?

## Decision

The old [menu](01-before.png) offered Take, Label and Back. The box contained two pieces of fire clay from different sources. After using Take on one, the pack search for "box" hid the withdrawn item. Now a player can browse from inside the holder. A returning player can still take a stack directly. Back from the preview should leave the player on the same stored item, with no time or items spent.

Keep the two choices explicit. The player may withdraw the displayed quantity for review, then decide whether to commit to the craft. The transfer must keep total carried weight constant. Crafting may change that weight, so it has its own price, eligibility and confirmation. The preview must never pay from a loose lookalike. A full merge follows its recipient. If a near-full stack would split the input, keep it together for this transaction. Ordinary withdrawals retain their existing stacking behavior.

The design fails if the holder hides a recipe, the selected stack ends up short, the player must find the item again, or previewing becomes a withdrawal. The independent review found both lost recipes and a split selection. Check what the material can do independently of where it can be paid from. Actual commands still enforce custody.

## Play at Sill

A private Mac GameBootstrap run used the bench-stock checkpoint from the earlier water and workbench tests. The fixtures included a workbench, iron spike and one additional clay. The other clay came from gathering. This was a controlled comparison of the choices, not a new acquisition run.

- From the box beside the traveler, Manage box and Take up moved the loaded box to the pack. At 4310 it weighed 20 lb inside a 39 lb load. From the expanded contents, ordinary Take moved clay 15341 out of the box and into the pack. The traveler saved here.
- On Continue the trial set the carry limit to the 39 lb already held. Ordinary Take retrieved spike 17601. Using Craft with on the other clay 17602 showed the [hearth nozzle preview](02-preview.png). The pack had one of two clay. Escape returned to the stored item with both quantities intact and no time spent.
- On controller, opening again and choosing Take 1 to pack and review left the [same nozzle selected](03-ready.png), showing two of two clay, still at 39/39 lb and 4310. Only the following mouse click on Make spent anything. The adjacent camp bench qualified. The pack showed [one hearth nozzle](04-result.png). Its 2 lb replaced one spike and two clay. The total fell to 36/39 lb. Fresh Continue at 4320 kept nozzle 17603 and the box with two perch and its original flask. The test carry limit was a fixture.
- The first preview named a bench under Tools but mentioned only a forge below. Native checks reproduced this omission for all eight bench recipes. The instruction now includes both. Product rows in this view say Preview so they cannot be mistaken for already stored products.

A good clue belongs on the ingredient, and must preserve its identity all the way through the choice. Check the equivalent view of an opened box still on the ground next.

Independent source review rechecked partial stacks and the difference between discovery and payment. The recorded play review checked the first transfer, craft and reload. The final rerun reproduced the same inventory at tick 4320 with the revised labels. The small repeated instruction still renders the multiplication sign as a space in the private Mac font. The ingredient counts remain legible in the right column.

## Checks and limits

- Eight of nine initial item-menu tests reproduced the missing option. The borrowed-material control already passed. The first implementation missed six ingredient cases and split a two-timber selection if one unit could fit in another stack. The second test run reproduced all seven.
- All 22 stored ingredient cases passed in the wider focused run. It passed 855 tests in 55.0 seconds with 0 skipped. This includes satchels, chests, camp boxes and baskets, late claims, a changed quantity, a changed label, movement between holders, locking and both full and partial merge cases. Both perch species, pale-salt, short sword, empty flask, brine, clay and spike offered matching recipe sets before and after stowing. Station, recipe and ordinary withdrawal tests ran alongside them.
- A separate traveler copy passed Continue and saving again at tick 24337. The 32 inventory entries, equipment, location, money, health and recorded quench effects matched. All four original hashes matched. No save format change. This check used a private Apple silicon Mac player. The public build is unchanged. No full regression, Intel or Deck run.
- The additional entry is for directly accessible contents in a carried holder. The Take step moves the displayed stack. It does not craft, spend a turn, or charge a box on the ground. Only supported camp jobs can draw in place. Keep ordinary Take, direct actions and separate Pack recipes.
