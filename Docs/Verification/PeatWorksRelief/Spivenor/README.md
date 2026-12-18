# Spivenor and the Sodden’s waterlines

17 December 2026. The player called out the dark face below the north bank of every little wet spot. The top of a full mire pool used a strip of brown soil up to seven pixels deep on a 24-pixel tile, with more shadow below it. On one-cell pools it looked like a vertical wall. The new art puts the water against a thin, damp edge on all sides. The taller, physical peat bank is unchanged.

![Same pools by the stair and boardwalk in daylight](MireShallows.png)

![The interrupted crossing later in the day](ShoreByTheLog.png)

These two comparisons use the intermediate thicket build and the finished lowShore build. The shape, supply and collision of each pool are the same. Tall and low tree forms are already in both. Small patches of open dirt that had a solid black background are also painted in lowShore.

![Long bank beside the reed maze](ReedWater.png)

At dawn in the reed maze the old upper edge ran across the entire pool. The water now reaches the grass. In the new player I struck the nearby vine wall, took a critical bite, returned from inventory and missed the bandfrog with the dagger. Both combatants remained readable against the reeds. These views compare the same encounter before attacking, so the earlier weave differs too.

## The sinkhole

![Spivenor before and after the complete pass](SpivenorRim.png)

The wider view compares the prior braided player with lowShore. It shows the full change to the surface, including trees, bushes, the stair, the 60 visible sections of the sinkhole rim, fog, pools, vines and decking. The new local treatment requires the current Spivenor site and its ordinary visual forms. No geometry, save format or control changes. An occluded tree uses a shorter complete crown. A rock across the boardwalk interrupts its join. No hidden neighbor supplies a live connection.

## Other bodies of water

![Fresh water at the Quiet's Door before and after](SpringShallows.png)

At the Quiet’s Door I loaded the private shore save at turn 10790, walked east six spaces and south one, and opened the interaction list at (76,19). The submerged stair stayed visible at the same rectangular shore.

![The three-cell brine pool in sandstone](SaltShallows.png)

Below the marsh I loaded the private turn 10380 save. The pools at (34–36,9) started with 90 measures each. Filling a tonic flask took four measures only from the east end. I lit cracked glow-quartz there, walked across the brine and came back out. The traveler picked up and then lost the brine coating. A thin mineral stain now shows the water level. This updates the older dark-ledge illustration in the [brine comparison](../Brine/README.md).

## Play

Foreground 1440 × 900 private Mac players, world 2. Started at (40,12) on turn 10160, stepped through the bush at (41,12), walked onto the stair at (52,12) and opened and closed inventory. The rim at (52,10) stopped forward movement. Attacked the tree at (53,11) from the west, cleared it and moved into its old spot. Saved and used Continue on the private copy at turn 10490. The opening persisted. Damage rolls and roaming creatures differ between runs.

On a second walk from the same pre-change save at turn 10490, the traveler lost five health crossing mire. The log at (57,15) blocked the planks. Went north around it and stepped in acid at (63,14). The acid remained underfoot. Returned to the boards at (63,15) with 11 health, down three from the log. The log and acid are separate from the ordinary shore.

## Cost in the actual game

Single matched runs on this Mac. These are environment pass times and the renderer’s instrumented tile writes. They exclude other frame costs and do not measure all Unity work. The older player did not draw the new fog here.

| Action | Prior writes per pass | New writes per pass | Prior mean ms | New mean ms |
| --- | ---: | ---: | ---: | ---: |
| Eleven steps toward the stair | 7,095 | 5,332 | 48.82 | 14.27 |
| Return from inventory | 7,425 | 7,926 | 48.97 | 9.99 |
| Five consecutive strikes, fixed position | 6,232 | 152 | 18.82 | 13.48 |
| Fourteen further inputs including moving into the gap | 6,290 | 533 | 20.63 | 13.79 |

During the five strikes the renderer still resolved 593 cells per pass on average, including other world activity. It reused 4,224 layer entries in total and made zero fog uploads. The first attempt with new art made 8,401 writes per pass for these strikes. The final pass carries over unchanged layers while honoring replacement paint and retaining the restoration state. Normal local changes inspect a 3 by 3 neighborhood, extending farther for a tall snag or a previous crown that must clear. The eleven steps still ran eleven full visibility updates with eleven fog uploads. The inventory return wrote more tiles. In two idle samples of 121 frames there was no environment pass and no fog upload. These results do not imply a general frame rate gain.

## Checks and limits

The first 22 Spivenor cases failed on the prior art. Seven additional cases caught clipped crowns and redundant painting. Five more failed on empty tiles and the unnecessarily large local update. All 36 passed in the final run. The four water families each failed on the old upper edge. Their final checks sample all sixteen edge combinations in daylight and evening, including joined water and the full brine and bog states. Acid retains its own corroded rim. Surface channels and underground mineral pools have separate artwork.

The broader Unity run passed 1,139 cases with zero failures. Three checks were inconclusive and one skipped because the allocation counter missed known allocations. The private Mac build succeeded with four warnings. The same ComputeBuffer disposal warning seen in the older build remains at shutdown. No long-session memory or general FPS claim. No exhaustive live inspection of every liquid, depletion level or location.

Private comparison files are under `~/coo-verification/runs/SoddenShale20261217`. See `Spivenor.html` for embedded full frames, `spire-regression.xml` for the checks and the `passes.txt` files in `lipOld`, `spireWalk`, `rimWalk`, `rimDeck` and `rimLoad`. Other runs include `shoreWell` and `shoreStone`. Drowned Ledger and the remaining northern residents of the Quiet’s Door are separate visual work.
