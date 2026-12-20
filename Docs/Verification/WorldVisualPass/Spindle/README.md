# Spindle · Morrowfast’s west-bank produce porch

[Walk both stairways](Spindle.mp4) · [Review by address](../Wayside/AddressReview.md#grovelands) · [Building rules](../../../BUILDING-SPRITE-HANDOFF.md)

## Why here

Pell's counter faces the fields at the west end of the bridge. Nell waits in the cart lane. The turf just north of them leaves enough room to sort supplies under cover and come down either towards the bridge or the courier. The porch has an empty produce crate. Depositing food there leaves it in storage until someone retrieves it. The existing order at (22,14) still requires a raw hearthbulb and pays eight drams once.

The town uses its own scene. The fixed masonry, roads, market awnings, cistern and doorways were already drawing at desktop zoom. The market, the five buildings, the six starting garden squares, both bridge approaches, the quest counter, the kitchen and the animals keep their original positions. The [existing market walk](../MorrowfastMarket/README.md) documents the two longer routes and the doorways.

## What gets built

- At the end of fresh generation, check the actual occupied cells, the scene's anchors, footprints and bridge supports, and the dry approach from the lane. All 2,000 terrain cells are pre-reserved in Morrowfast, including open turf. Preserve those reservations and the original land entities and IDs. An obstruction cancels the porch.
- Build one 45-cell flagstone court on original TepuiStone. Its broad side turns toward the river. The south flight starts at (15,13) and the east flight at (21,10). Both lead to the same working floor. No higher walking surface.
- The back wall is five independent stone blocks. Fifteen timber floors carry separate roof panels. The striped canopy, sign and posts belong to their individual supporting pieces. The roof shades each covered cell. Removing one roof panel opens the square beneath it. A separate floor can break while its awning stays intact.
- Keep the cart lane, the produce counter, the west exit and the existing crossing on the ground. Check every previously accessible dry ground cell outside the court. After placing the building, reach every usable upper square from either landing. Reject a blocked visit before publishing the layout.

The first trial mistook the authored terrain reservations for obstacles. The next trial used a loose stone icon above each wall and grouped the canopy with the contents of the crate. The release draws fitted courses, treats a fixed roof like a floor for menu priority and keeps it selectable through the list of owners. Other loose goods still create a pile. Portable awnings retain their usual behavior.

## Foreground check on seed 65

The isolated desktop player ran at 1440 × 900. These are crops at the game's normal zoom. The video enlarges the action and holds individual frames for the final pursuit. The test driver brought the traveller to the same town, time and camera for both runs. The [town square](square.png) and [bridge comparison](bridge.png) show the wider setting. The first view from the square matched all 967 visible survey entries. The frog moved between the two bridge views.

![West bank at the same hour, first flat and then with the produce porch](lane.png)

1. Start on the river side at (21,10), turn 39,700. Six ordinary west steps reach the covered sorting spot (15,10). Open the crate directly north, deposit both pieces of dried meat and save. [The working floor](porch.png) stays one step above ground.
2. Continue kept all 829 visible entries and both portions. Strike the crate five times. It loses two of its ten hit points on each strike. When it breaks, the food stays on the upper boards at (15,9). Save there. Another Continue matched 829 entries. Pick up both portions. The awning and boards still provide cover and footing.
3. Three steps south lead back to the cart lane. Walk to the counter, cross the bridge to (27,14), return and climb the south stair. Walk east to the river again. The [rain](rain.png) began during play. No staged moves between the river departure and the return at 40,200.
4. The traveller had no raw hearthbulb, so the sell option stayed disabled. In the separate automated sale, carry a bulb upstairs, put it in the box, retrieve it, descend the other stair and sell the very same item to Pell. The purse goes from 50 to 58 drams. The counter refuses a second sale. Leaving goods in storage alone never completes an order.
5. In a separate controlled encounter after the return, place a neutral sari-snake at (21,12). It blocks the walk. Throwing a dagger for eight damage starts a fight. The snake attacks, follows onto the upper floor by the east stair, passes under the canopy and comes down the south stair to (15,13). The player reaches (18,13) with 30 health. The snake's movement was its own.
6. Continue a visit saved with the previous build at (21,14). All 959 visible entries matched. Walk onto the former south landing at (15,12). The old ground remains flat and uncovered.

![Stocked crate, final damage, upper spill and collection](loss.png)
![The staged snake at the river, on the porch and back on the cart lane](chase.png)

## Drawing cost

One matched pair on the private player. Times are mean milliseconds per measured map pass. The first view cost 30.52 ms more in this pair. Repeat cold starts before drawing a timing conclusion.

| Action | Earlier | Spindle | Fog uploads per sample |
|---|---|---|---|
| Arrival | 3,361 writes in 170.33 ms | 3,361 in 200.85 ms | 1 each |
| 144 idle frames | No map pass | No map pass | 0 |
| Four steps in the square | 444 writes per step in 3.93 ms | 438 in 3.65 ms | 4 each |
| Return from inventory | 3,638 writes in 3.08 ms | 3,638 in 3.00 ms | 0 |

Walking still checks 2,000 cells per step. Depositing the food checked nine cells and wrote three. The five strikes checked 35, 26, 23, 9 and 23 cells and wrote 45, 39, 5, 5 and 5 respectively. These were local passes with no fog uploads. The existing ComputeBuffer disposal warning at exit remains. No extended memory soak.

## Repeatable checks

The six fresh worlds use seeds 1, 2, 17, 64, 65 and 777. Check ordinary movement in both directions, repeated visits, an occupied landing, rejected walls and support removal, the crate under the roof and loose items on the same square. A separate save round trip removes one floor and a different roof panel, verifies cover and retained stock, then takes the food down the south stair.

The isolated Unity run passed all 11 focused checks. The larger selection passed **595 of 596** including those 11. It covers Morrowfast, the west bank, produce orders, the new porch, Skycup, interactions, upper geometry and rendering. The only failure was `GuestRestUsesNativeHealingAndHostileRefusalWithoutChargingMoney`. Asking to rest identifies an unseen marlback scrabbler. The same test on a clean copy of `d7108dff7` failed with the identical message. Keep that separate rest change out of the porch release.

Private run labels are `shuttleBefore`, `shuttleFinal`, `shuttleAfter`, `shuttleFood`, `shuttleOld`, `shuttleTrim`, `shuttleRegress` and `shuttleBase`. No test controls or private saves ship with the game.
