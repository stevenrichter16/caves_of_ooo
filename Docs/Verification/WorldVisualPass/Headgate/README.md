# Headgate • Working banks in the Spread

December 19 · Seed 65 · [Watch the walk](Headgate.mp4) · [Upper levels](../../../WALKABLE-UPPER-LEVELS.md) · [The original holdings](../Hedgerow/README.md)

## A single rise

![The previous compost strip above and the same saved bank with leaf mould mixed into the grass below](Loam.png)

In [Loamyard](../Loamyard/README.md) the dark line just behind the walking strip was the compost itself. A shadow under that line and a solid bright edge made it look like a step. The new soil breaks up into the grass at both edges. The amber cups, scraps and gold pockets still mark the working row. Its height, joins, harvest rules and position in existing saves are unchanged.

In the [Composting Fields](../CompostingFields/README.md), the Rot Choir returns bodies to the earth. Cloth, chitin and scraps of equipment remain in the soil. Search the gold pouch once for a 60% chance at one to three coins. The row stays in place whether or not the search finds anything.

## Shared gate at (7,9)

![The loading spur and the separate strip behind the northern screen before and after](Gate.png)

The cart track still runs straight through the gap in the tall thorns. Follow the southern return to the loading spur. The sack at (49,18) is in its original square. To reach it, turn at (48,17) and climb from the side. The inset stairs at (52,19) open towards the lower field. At the far end of the holding a hatchet lies on a narrow turf bank. That strip has separate approaches at (46,3) and (54,3).

## Long corner at (9,7)

![The covered packing yard and a separate berry patch across the ground lane](Corner.png)

There are two ways around the woven screen. Inside the bend a second sack rests on the short bank at (46,8). A berry bush grows on a separate rise at (54,6). Descend the side steps and cross the junction on the ground to reach it. The [farm tracks](../FarmTracks/README.md) still end at genuine loads. No extra trail was painted.

## Placement rules

The farm track builder hands off eligible, newly populated Hedgerows. A sack or crate can support a working yard. A second bank requires a separate use and enough clear space for a pair of stairs of its own. Existing items retain their identities and locations. The packing surface has worn earth where people work. The narrower secondary bank keeps its turf. Woven hazel and pegs show on the exposed face. A filled sack is tied up and an empty one lies open.

Every rise uses the same one-block height. Clearance checks protect hedges, trees, worn tracks, lawns, crossing approaches, map exits and cave stairs. The decision is reversible until all reachable dry ground outside the footprint is still connected and every walkable upper cell has a route to both landings. Supports and access points remain protected after Continue. The collector's return, protected addresses, existing visits and fields that fail these checks retain their original ground.

| Seed | Raised / eligible | With a second bank | Upper cells | Ground cave stairs in raised fields |
|---|---:|---:|---:|---:|
| 1 | 16/27 | 3 | 262 | 9 |
| 17 | 8/20 | 1 | 119 | 3 |
| 65 | 10/27 | 2 | 155 | 7 |
| 1729 | 11/23 | 3 | 198 | 4 |
| 88041 | 9/25 | 2 | 178 | 4 |
| Total | 54/122 | 11 | 912 | 27 |

The five-seed sample follows world assignment order. The two highlighted sites were also generated individually. Tests walk each stair, place a snake on an exit, verify a second route, remove a sack and reload with the player on that spot. They try to block the landings and remove their supports after reloading. The baseline failed both new movement cases on flat terrain. All 38 layout and farm-track checks passed after adding the banks. The subsequent run passed 63 checks including the expanded placement suite, Loamyard, upper-level movement and slingshots.

## Foreground verification

The comparison uses the private Mac player at 1440 × 900. The test driver stages arrivals, the clock and selected walk starts. Both runs enter the shared gate at tick 39,660 and the long corner at 39,700 from the same saved world. The player uses normal movement and interaction controls. The original [Spread traditions](../../../../Lore/History/03_History.md#L128) inform the working yards. The two concept pictures supplied direction for the shapes and access. All pictures here are captures of the game.

All 1,831 surveyed entries matched the earlier Loamyard save. Walking east across the row put the player on (56,15), sharing the row's own square. Back at (51,16), searching north paid two gold and left the original soil visible.

The first Hedgerow walk showed a single blue fruit instead of a plant. The generic bag sprite also obscured the change to the empty sack. The second art pass gives the bush its own foliage and selects the yard's sack sprites using the current container contents. The wider Unity run passed 194 tests with no failures. One actor motion test skipped because the runtime counter could not detect a known allocation.

The sack initially stayed tied until the next step. A container update now refreshes that square as soon as the last item leaves or the first item returns. A new test checks both transitions and verifies that changing the count while the sack is still full causes no extra request. The last focused run passed all 115 tests.

In the final long corner walk the player started at (44,12) and climbed up to the sack from the south. Emptying it credited four gold, taking the balance from 31 to 51 drams. The player descended to the east, crossed the road, climbed the berry bank from the west and harvested from (54,7). Two wild berries went into the pack. A third stayed on the bank at (54,6). The player walked down the front steps and saved at (56,10).

Continue restored all 1,583 surveyed entries at the long corner, including the berry left behind. The sack still lay open. Twenty steps back over both banks brought the player to (44,12). A separate check restored all 2,071 entries in a long corner visited before the update. That field stayed flat.

At the shared gate, Continue matched all 2,098 entries. From a staged start on the spur at (47,17), the player climbed east to (49,17), opened the sack and left the fire-moss inside. The player went down the front steps to (52,20), returned by the same steps and walked the ground route to (45,3). The hatchet was too heavy to take with a pack already at 20 of 22 pounds. It stayed on the bank at (50,3) while the player crossed to (55,3) and back.

For the combat check the driver placed the player on grass at (42,19) beside the sari-snake. Two dagger strikes and a point of bleeding killed it. The player took a hit and bled, then reached level two. This checks combat on the lower field. The stair occupancy check above used a test fixture.

### Matched render samples

| Action | Writes before / after per paint | Map time before / after (ms) | Fog uploads before / after |
|---|---:|---:|---:|
| Gate arrival | 6,457 / 6,529 | 6.92 / 10.78 | 1 / 1 |
| Three steps east | 847 / 845 | 4.11 / 4.57 | 3 / 3 |
| Inventory return | 7,498 / 7,494 | 4.37 / 5.56 | 0 / 0 |
| Corner arrival | 6,406 / 6,460 | 5.32 / 6.38 | 1 / 1 |
| Three steps west | 713 / 714 | 4.06 / 4.73 | 3 / 3 |

The paired idle windows in the new build recorded no paints and no fog uploads in 516 frames. The moving samples still checked 2,000 cells per step. Fog updates matched at 642 cells east and 588 cells west. Arrivals cost more. Each transition has a single sample on a shared machine. Opening the sack cost no map paint. Emptying it checked 52 cells, wrote 31 tiles and took 1.35 ms. Harvesting the plant still required a full pass and 760 writes. Neither action uploaded fog. The pre-existing ComputeBuffer warning remains on shutdown. No long memory test was run.
