# The abandoned ferry landing

December 17, 2026 · World 2 · Drowned Copse · Unity 6000.3.4f1 · Mac player at 1440 × 900

## What the traveler can see

At the fire, a rolled green blanket and a handled basket separate sleeping from storage. Farther east, the worn patch, line and iron hook suggest where the missing ferry tied up. Two chalk slates share one cover so their contents stay private until read. Timber steps mark a single usable cell in the water. Four local frog species leave recognizable remains.

The wicker body works in ordinary flat world views and Examine wherever a woven basket is set down. It says nothing about cargo or permission to take it. The other storage rules still apply. The local landing art belongs to ordinary Drowned Copse sites. Dry scuffs require visible sources and grass. Water, hazards, cold and finite hearths keep their own treatment. The mossy log now requires visible marsh grass. Bare ground keeps the shared hollow log in the world and in Examine.

## Playing through the site

| View | What happened |
| --- | --- |
| [Camp](Camp.png) · [Wider view](Watch.png) | Continued at 64,12 on tick 8950. A maw-toad was already beside the traveler. After two blows it withdrew with 4 HP. Examined the five-pound basket to the north, walked onto it, picked it up and saved at 65,10 on tick 9010. |
| [Two moments after Continue](Move.png) · [Inside the basket](Food.png) | Relaunched and found basket 31418 in the pack. Dropped it, stepped east and watched a bandfrog cover it, then follow the traveler. The basket reappeared. Opened it from the east at tick 9130 and found both portions of dried meat. |
| [Landing](Post.png) · [Dusk](Dusk.png) · [Read the slate](Slate.png) | At 67,10 at dusk, the dropped basket and the one beside the post were distinct. Read the ferry slate and took it. Its image cleared. |
| [Steps](Steps.png) · [Below the landing](Below.png) | From a second copy, descended at 63,13 on tick 9020, moved underground, climbed back up and stepped onto the bank by tick 9060. The opening kept the surrounding water. |

The first five pairs compare the same views across builds. Combat outcomes, loose food and the moved basket differ between runs. Move shows two successive moments in the new player. The props still stand in tidy rows because their placement is unchanged. Below the landing the traveler blends into the sandstone and a row of breakable walls looks like hash marks. From 64,16 striking east reduced the wall from 40 to 39 HP. That scene is a reference for the next pass.

## Verification and limits

* Ten first checks failed before the art change. Two initial tests incorrectly assumed the texture catalog controlled visibility. The corrected checks exercise the map and Examine. Seven further cases failed before the ground, hazard and remains work. A storage check also exposed the hollow log mismatch on the previous revision, `ce43cb6b5`. All 182 focused checks passed after the fix. The broader run had 2,510 passes and no failures. Three allocation checks were inconclusive and one skipped because the counter missed known allocations.
* On an Apple M5 with 32 GB, three environment redraws during combat averaged 12.74 ms with no collections. Eight around the stair trip averaged 13.89 ms, including transitions with collections. These small samples cover only environment drawing and exclude the rest of the frame and GPU time.
* The isolated Mac build succeeded with four warnings. The optional cloud symbol upload lacked credentials. The run used copies of version 8 checkpoints. The regular save, public build and open project were left alone.

Full views, logs and the six self-contained comparisons in `Ferry.html` are under `~/coo-verification/runs/LostFerry20261217`.
