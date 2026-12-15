# Stowing an item in a hollow log

## Can I leave the haft here?

The old Sodden trip showed the traveler could open a hollow log and take things out. Returning to the same save at (47,4) at 2140, I could put my rough field haft into the log through **C east → Open → Store from pack**. From the haft itself I saw only examine, set aside for crafting, label and drop. The log is solid, so trying to stand on it to get the pack option would never help.

A hint pointing back at the log would still make the player find the same item twice. I chose to let the item name each visible storage destination in reach. A traveler packing light gets a nearby cache. Someone with their own camp box keeps the services and portability of that box. The expected outcome is exactly one deposit, no reveal of the contents, no extra turn and no new unattended supply source. If the shortcut spends time, moves an extra item, or allows a remote transfer, the comparison fails.

## Two ways in, one way back out

The original seed-2 outing supplied the traveler, hatchet and haft. The branch is from the earned BeforeChop archive in [Hollow log salvage](../HollowLogChop20261129/README.md). No terrain, items or player values were inserted. The original log 10336 at (48,4) held duelist’s knot 10337 and fire-moss 10338. The earlier C branch put haft 7519 alongside both with no change to turn 2140.


With the pack open, **Put in hollow log east** now appears on the haft. Back kept it and the clock. Using the row put that same haft in the log at 2140. The log then showed all three items. A step west removed the option from the carried book I inspected. A step back east and a fresh Continue at 2160 preserved the contents. Taking the haft at 2170 returned only 7519. The book check shows a refreshed menu. Retained choices and hidden objects were tested separately in Unity.

## Where the shortcut belongs

Open and the pack share physical reach. The pack checks visible ground objects in the eight neighboring cells and gives a direction for each accessible destination. Underfoot storage, held camp fixtures, cargo and deliveries keep their own rules. Only a deliberate deposit gains this reach. A nearby box is not an automatic supply for processing, fire or traps.

The selection records the pack, actor, destination, cells and contents list. If access changes before payment, the haft stays with the traveler. An independent review caught a case where the rejection could reveal a repair fault after a case disappeared from view. The command now checks access before it asks about repair. A second review checked the correction. Independent recorded-play review confirmed the comparison and the limit of the book check.

## Coverage

* All 41 container blueprints covered as placed in the tests. Twenty-five accept an ordinary deposit in an accessible state, including the repaired Peat Works case. Eleven closed, special or ineligible examples offer no new ordinary row. Five delivery fixtures retain their own permissions. These fixtures do not establish access to every authored installation in a live town.
* Two baskets with separate directions, a full basket with room in a compatible stack, an unrepaired case, a hidden fault, late movement, replacement, locks, reservations and lost visibility are covered. A failed commit restores the item and leaves the independent change in place.
* Initially 33 of 47 cases failed. The first fix passed 134 of 135. The remaining positive fixture needed the case repaired. Final focused runs passed 323 of 323 twice, the second with an explicit assertion that a hidden destination stays hidden on rollback. Those runs overlap.
* Private GameBootstrap on Apple M5 with Unity 6000.3.4f1. The private build took 19.1 seconds with four warnings and zero errors. A separate Continue and resave on an isolated copy of the player's save retained tick 24337, location, 11/43 HP, 705 drams, 32 inventory entries and tracked effects. Four original files matched their starting hashes. No public build, full regression or performance benchmark.

A good follow-up for other solid objects is to try the same interaction from an item while standing beside the object. Testing only the object's menu missed this gap.

[Earlier pack choices beside the log](before.png) · [Stow the selected haft in the hollow log east](after.png) · [After a walk and Continue, all three items are there](continued.png)
