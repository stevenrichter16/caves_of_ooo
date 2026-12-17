# A continuous vine wall

17 December 2026. Both sides show the same game location, clock and zoom in 1440 × 900 foreground Mac players, using isolated world 2 saves. The left side is the previous woven design. These comparisons supersede the wall art in Causeway and QuietDoor.

![Turn at dusk](HedgeTurn.png)

At the Quiet’s Door on turn 10240 the old posts separated every cell. Branches now run through the corner and exposed ends keep their caps. Four bends along each axis share matching edges. Only visible neighbors can join.

![Vertical run](Upright.png)

Six steps north, at (39,5), the vertical section continues across tile boundaries. The same grass, movement, visibility and collision rules apply. Nearby residents can move independently. Walked west to check the view alongside the wall at (31,5).

![Split in the wall](Split.png)

In the Reed Maze, hit the center section eight times from the same private turn 9650. The last root still spans the gap at one hit point. The ninth blow removed it. No adjacent section lost health.

![Inside the hut](Mended.png)

Stepped into the opening, saved, went inside and repeated from Continue. Surveys of the opening agree across Continue, as do those inside the hut across versions. Comparable player captures and measurements are under ~/coo-verification/runs/SoddenShale20261217 in Vines.html, braidHut, braidAgain, braidNorth, vineFinal and newSpring.

## Verification

The previous artwork failed the new edge comparison on both axes. All 91 selected native cases passed after the change. The test compares every edge pixel on nine connected horizontal and vertical cells in both lighting palettes. Existing tests cover all 16 disclosed connection masks, actors, breaks, variants, reeds, hidden neighbors and removal. Six additional frames are painted once per palette. The same lookup serves the world and the visible wall portrait.

Eight blows averaged 6,304 to 6,256 counted writes and 10.91 to 10.82 ms for the environment pass. No fog upload before the break. One upload on the break and one on entering. Six steps north averaged 4,894 to 4,897 writes and 9.20 to 11.06 ms with six actual visibility changes. Inventory return made one restoration and no fog upload. Idle runs of 119 frames by the opening, 119 by the well and 111 after Continue made no environment passes or uploads. Timings are individual samples and include different activity by residents. Unity logged thread finalization and ComputeBuffer warnings at shutdown. No general speed or memory improvement is inferred.
