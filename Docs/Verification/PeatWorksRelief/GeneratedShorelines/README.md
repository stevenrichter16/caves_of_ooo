# Generated shorelines at the Peat Works

> **Historical experiment.** The selected design is the [second pass](../SecondPass/README.md) with rectangular peat cuts. The **Before** column shows the restored layout. Previously visited areas retain their saved terrain.
>
> Replaying the same approach in the restored Unity Mac player produced identical screenshots at arrival, the dry crossing, the north pool and the east arm. The traveler reached the maw-toad at tick 3350 and fought for two turns. The test save at tick 3370 contained 251 mire cells and 59 bank cells. All 105 focused generation and rendering tests passed, including new checks for the shape of the cuts and the dry crossing in all five variations. The inlet described below was specific to the experiment.

These are unedited 1440 × 900 Unity Mac player captures of Overworld.17.7.0. The baseline is eb5e164d1. Both runs used Continue from a copy of the same version 8 playtest save in world 2, one zone south at (42,12), tick 2230. The area had yet to generate. The driver queued keyboard input through the game's input system. No map, visibility, clock or creature state was injected.

| View | Before | After | Position |
| --- | --- | --- | --- |
| First sight from the south | [Original](arrival-before.png) | [Revised](arrival-after.png) | (40,24) |
| Dry crossing at dawn | [Original](causeway-before.png) | [Revised](causeway-after.png) | (40,22) |
| North pool in daylight | [Original](cove-before.png) | [Revised](cove-after.png) | (22,10) |
| East arm at dusk | [Original](east-before.png) | [Revised](east-after.png) | (50,23) |
| First exchange with the maw-toad | [Original](hit-before.png) | [Revised](hit-after.png) | (62,23) |

## Terrain and play

The generator interpolates a north and south edge along each excavation. Short sections of raised peat end at gaps, while eroded inlets reach the duckboards. The dry lane through x=40 separates the two southern arms. The local random stream varies the shapes without advancing the population generator. The native terrain rules still govern footing, visibility, liquid and harvesting. The renderer rounds the visible ends of banks. The shelter and crossing zones keep their layouts.

To repeat the route, go northwest twice and north eleven times, crossing into the Works. Wait fourteen turns, walk north thirteen cells along the dry strip, west fourteen, north one, west four. This reaches the north pool at tick 2820. Then go south twice, east eighteen, south eleven and east twenty-two. Both runs reached the resident maw-toad at (63,23) at tick 3350. Combat rolls varied. The revised player earned 42 XP at tick 3380.

After [reloading the north pool](load.png), I returned to x=40 and followed the boardwalk east to (47,16). The cell immediately south used to be a solid bank. I [skimmed acid crust with the dagger](skim.png) while standing on the boards. The first crust survived Continue. Four more skims exhausted the shared deposit while leaving all 60 measures of liquid. Another Continue kept the five crusts and showed the [spent source](spent.png) and [spent adjacent tile](spent-beside.png). [Walking into the mire](wade.png) applied the bog mire coating and cost 1 HP. I stepped back onto the boards.

## Compatibility and tests

The new shape applies on first generation. Previously visited Works keep the saved map. The fresh world 2 site contained 234 mire cells. All 346 recorded mire, bank, board, reed and dead tree identities and positions matched across the north pool and post-harvest saves. In a separate world 65 save with the old rectangular pools, all 397 such identities and positions matched after loading, walking and saving again. The ordinary app, saves and preferences were untouched.

Two new generation tests initially failed on the old layout. The first revision exceeded the water budget in a seed check. After revision the sweep passed for seeds 0 through 255, −1 and both signed integer limits. It checks the wet spans and raised banks, dry approaches, board access, wet cell bounds and reservations. A separate comparison varies seeds within a single shed layout. The rendering check verified that an exposed bank joins a visible neighbor and loses the join when the neighbor goes out of sight.

Unity 6000.3.4f1 built the private Mac player with zero errors and four unrelated warnings. The wider run had 679 passes, three inconclusive allocation checks and one failure in 683 cases. The allocation counter missed its positive control. The separate 3D art coverage test reported missing models for AbandonedFieldWorkRig and PeatWorksStillCase. Repeating that test on eb5e164d1 reproduced the same two omissions. The flat pixel playtest did not use those models.
