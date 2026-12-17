# Below the flooded wood

December 17, 2026. The Mac player continued copies of version 8 saves from world 2. These are matching crops from 1440 × 900 gameplay. The normal player, saves and settings were left alone.

## What changed in play

On floor 4 I approached the three vents near (54,19), crossed the first opening and stepped back. The first revision still dimmed the floor behind each vent. The final one lights that floor like the rest of the shelf. The nearby cold mark is separate from the source.

![Frost vents on limestone](Cold.png)

I fought a pale stalker on the way east. Combat rolled differently across the two walks. For this comparison both builds continued the same checkpoint at (63,14), turn 11280, with the stalker at (62,14) and 8 HP left on the traveler. My dagger missed and the stalker killed me on the next exchange in the final run. Its posture now follows the long, eyeless animal in Examine. The matriarch shares that body and was checked in the renderer only.

![Pale stalker at arm's length](Talon.png)

The descent from (40,12) on floor 4 goes down one stair to the east. Floor 5 uses slate blue plates, a winding grain and warmer masonry. The route and wall collision are unchanged. The same bed is eligible on floor 6, covered by tests.

![Standing beside both ladders at (41,12)](Shale.png)

At (43,12) I walked south. The worked wall lost one point, from 40 to 39. A hairline fracture appeared and the traveler stayed put. All six damage states, removal, hidden edges and the shared portrait were checked in tests.

![First impact against a worked wall](Strike.png)

I passed the stalagmite and walked to (59,13). Two separate 95-unit oil supplies share a reflective edge. In each build I stepped onto the first pool and picked up oil. I slipped in the original run, but stayed on the first pool in the final one. The comparison stops before that random roll. The stepped waterline, residual oil, depleted bed, overlaid charge and mixed liquid were tested separately.

![The two connected tar seeps](Seep.png)

## Work and limits

The environment pass averaged 12.74 ms before and 6.23 ms after on the 21 matching full movements on shale. The earlier build resolved the same terrain twice. The last 13 movement passes averaged 5,643 tile writes before and 5,958 after with the extra shadows. The wall strike updated 45 cells both times, 292 to 302 writes and 0.76 to 1.03 ms, without a fog upload. The two walks toward the vents on limestone averaged 6.69 and 6.56 ms for 19 passes. These are small samples of the environment pass on this M5, excluding most of the frame.

The last shale run recorded 119 idle frames with no environment draw and one restore on closing inventory with no fog upload. The trip back up from the separate floor 1 save took one 117.93 ms environment pass, including the first surface setup. The next 111 idle frames took none. The cold path uses the original frost texture. Pools share one lazy atlas among all three beds. The rock atlases and their tiles are released on renderer teardown. Both comparison players logged a ComputeBuffer disposal warning on exit. Its source and longer-term memory behavior are unverified.

Private evidence is in ~/coo-verification/runs/SoddenShale20261217. Shale.html has full images. Compare survey with oilFinal, frostOld with iceFinal and talonOld with talonNew. The isolated plates build finished with four warnings. The first 13 material cases and two creature cases failed before their changes. One added cold test counted a vent's radiated effect twice. It now checks the actual initial cold and clears it before checking the mark. The final shale-final.xml has 871 passes, zero failures and one skipped allocation check because the counter control was unavailable.
