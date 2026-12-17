# The workroom plan and the traveling bench

December 17, 2026 · Private Mac playtest

Should I carry a heavy bench back to the clearing, buy one near the road or use the hut I already have? I expected the bench to change the order. The more interesting result was how little I needed to add to the old house to make the same tool.

## At the counter

The existing Sill save at Overworld.10.10.0 had four loose panels and a camp bench. The inspected tinker had no bench. The starting provisioner supplied hut pieces and no bench before this change. On normal replenishment a provisioner now offers two different plans. A 22 lb bench comes after the usual stock, room for the heaviest pair of specials and a supply of up to eleven new panels. A tight shelf can still be short. The tinker’s chance stock and ordinary hand placement remain available.

In both private trials I set the shopper’s two drams to 500 and the hard pack limit from 150 to 90 lb. The strength display in the field was 240 lb. The merchant kept the real prices, funds and stock. This tests what can be ordered, carried and used. Earning this budget in the early game remains unproven.

| Yevven Reedfall, 42% trade performance | Pack before | Parts purchased | Price of parts | Pack after |
| --- | --- | --- | --- | --- |
| Bring bench 17600 | 65 lb | 11 panels, door, empty box | 189 drams | 90 lb |
| Drop bench 17600 and buy 17670 | 43 lb | Same pieces and a new bench | 461 drams | 90 lb |

In the first trial I bought the paper for another five drams, used the controller to order from my side and finished with 306. The seller went from 321 to 515. In the second trial I dropped the old bench on the ground in Sill with the inventory action. I opened the order with the pointer, backed out and saved. Continue kept the exact shelf. I used the seller’s drawing without buying it and paid with the pointer. I had 39 and the seller 782. A fresh keyboard repeat from the canceled order kept the same identities and prices. The 272-dram difference buys a bench, with no kit surcharge or discount.

![Bringing the bench leaves 25 lb of purchases](bring.png)

![Buying the bench adds 22 lb and 272 drams](buy.png)

**Full set** ignores carried pieces, so the eleven offered panels are four short of a new workroom. The buyer can edit a partial order. A player bringing four panels can instead choose **Missing from pack**. All fourteen purchased pieces moved exactly once. Buying the paper alone in a separate trial created no supplies.

![Four panels short and 22 lb over the test limit for the player already carrying the bench](short.png)

## Reading and building

The first in-game reading buried two rows of the sketch on the next page. Both plans now show the legend and the complete north and east choices before the building instructions. I checked the old trail hut drawing, the workshop with everything packed, and the workshop with only four panels. At the tested size both complete footprints and the first two directions fit on the first page.

![The workroom plan with both door choices and 47 lb still needed](plan.png)

1. With the purchased bench and the full 90 lb load I used Continue, went northeast then east on the world map and descended in Overworld.12.9.0. The east-facing hut was still there. Six steps west with one diagonal brought me to (34,13).
2. I used C to place the back row and west side. I saved after ten pieces at tick 5580. Fresh Continue kept 21 standing panels including the old hut’s eleven and five still packed. The finished north workshop at tick 5750 took 34 actions from the center, including movement and closing the door. I checked all fifteen panel IDs and positions, door 17654 at (34,11), box 17656 at (33,13) and bench 17670 at (34,14). The game reported enclosure and open sky. The structure alone gives no roof or security guarantee.
3. After another Continue I opened the door, went to the old hut, opened its east door and took iron spike 17601 and fire clay 15341 out of its box. I left a perch, water flask and the other clay there. I carried the 43 lb load through the workshop entrance, shut the door, put both supplies in the new empty box and selected **make steam condenser**. One action consumed the pair and put condenser 17671 in the pack. Continue kept the empty box, both structures and the 41 lb pack. I walked outside and back, closed the door and checked the bench.
4. On the branch carrying the original bench, I walked through the old hut’s east doorway at 90/90, placed bench 17600 in the one free square west of me and made a condenser straight from the existing box. The same spike and one clay were spent. All fifteen new panels remained packed and the tool survived Continue. The old hut already had an awning. The larger room leaves space for a second output box without removing the bench, as in the [previous workshop trial](../HousingWorkroom20261217/README.md).

![Back in the workroom with the condenser after opening and closing the door](return.png)

## Scope and evidence

Real GameBootstrap with keyboard, virtual controller and pointer in the isolated Apple M5 player. Previous controlled supplies include the older bench, wall panels, old hut and material lot. The counter provided the new items. No time skipping, injected purchase results or added room bonuses. Both printed workroom orientations were built by hand. The second comparison below used the final private build. This does not establish automatic construction, site-aware guidance, worker access, commissioned orders or a public release.

The initial focused run failed 19 new cases. Three failures on the next run were attempts to read the seller's paper through the player inventory reader. The corrected tests use the appropriate owner. The first grid order checks failed on both drawings. Native countercases include cramped merchants across rotations, altered stock, reserved, used, marked and broken benches, loss of the forge capability, a changed drawing, exact saved identities after restocking, cancellation and both sides of trade. Independent review caught an assertion that would also match the total weight. The revised check requires the exact missing weight and zero eligible benches.

The final focused Editor run passed all 1,787 cases in 86.7 seconds, including 26 new cases. Private evidence is in the HousingBenchPlan20261217 run. The first player build exercised the order and construction. Subsequent builds refined the reading and repeated purchases, both drawings, the loaded doorway and the return with the tool. The isolated traveler copy continued and resaved at tick 24337, 11/43 HP with 32 top-level pack entries, the same worn items, location, drams and one temper on the short sword with Electrified, Poison and Wet. All four production file hashes matched. No public build, whole-game regression, Intel or Deck check, or timing benchmark.

## Next decision in the clearing

At (35,13) Look showed a bush at (37,14). One step west put grass in that position relative to the player. With a drawing in hand I placed the rear and west walls, then stood at (34,13). Look showed both western corners and the empty north entrance. The drawing correctly said five panels packed and ten pounds missing for a fresh kit. I already had all the parts for this particular site. This is a reason to distinguish a local check from the shopping list.

### Choosing the entrance after ten panels

From the same **ten-with-plan** Continue at tick 5590, I could still face either the older hut to the east or the clear space north of the room. Neither doorway cell had a wall yet. I kept the footprint fixed, with the traveler at (34,13), and finished the room differently in two separate saves.

| Entrance | Door | Bench | Box | Closed and back at center | Step just outside |
| --- | --- | --- | --- | --- | --- |
| North | 34,11 | 34,14 | 33,13 | 5750 | 34,10 |
| East | 36,13 | 33,13 | 34,12 | 5760 | 37,13 |

Both used exactly five more panels, the door, the carried bench and the box. The east sequence took one extra action with my placement order. The player can decide on an entrance partway through this build. The game does not rotate installed objects. In each case I saved, used fresh Continue, opened the door, stepped fully outside, came back and checked the direction from the center. C and Examine named the correct open doorway, then reported enclosure after closing it.

![The alternate east entrance with the box on the north wall and bench to the west](east.png)

The saved results at ticks 5850 and 5860 kept all ten original panel identities and positions, all pieces of the older hut, and the same drawing in the pack. The eight pieces that left the pack were exactly those added to the footprint in each branch. Independent review checked the two play logs and screenshots, the common starting point and the comparison. The private evidence includes sites-run.txt, east.txt, north.txt, compared.txt, north-again and east-again. All four protected save hashes matched after the trials.

### Site guidance still to build

Try a non-spending site preview next. Compare against the exact footprint, keep the footprint in place when rotating an even-sized hut and distinguish visible matches, obstructions and unobserved cells. Check the approach outside the proposed doorway. Nearby buildings must never inflate progress. A clear drawing cannot certify placement, security or worker access. The saved ten-panel comparison is available in the private run as ten-with-plan.
