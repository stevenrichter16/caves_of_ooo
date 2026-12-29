# Grovelands · light under old growth

The daytime pass groups shafts into openings in the canopy. The shape of the shade follows the visible trees, while wind carries a broader layer of cloud over the forest. At night, look for short, branching threads running underfoot between living columns and a restrained green reflection on the traveler. Trunk shadows extend down and to the right. Low mist favors roots and wet banks.

The 80 × 25 terrain mask updates when the visible surface changes. Character bodies share one material. The ground and body shaders share the same canopy function and presentation clock. The renderer clips the root threads to disclosed ground and updates the air between turns. The lighting leaves the simulation and visibility rules alone.

![Side-by-side daylight views in the clearing](day-comparison.png)

![Side-by-side night views in the clearing](night-comparison.png)

These stills come from the center of the synchronized gameplay videos, with the baseline on the left. The original captures include the full game window. The same route and camera were used for both builds.

## Paired runs

The baseline is `c2bdd13ec` and the revised lighting is `3f204c3aa`. Both players use the [same timing and capture tools](../../../../../Tools/FrameStudy/README.md#grovelands-light-and-motion). Unity 6000.3.4f1 on Apple M5, standalone Metal, 1920 × 1080, quality 5, VSync 1, Flat16x24. World seed 65, Overworld.6.5.0, start (35,13), day tick 3010 and night tick 9010.

Original trials 2 and 5 and revised trials 1 and 2 completed the route. Each accepted run completed 28 moves in daylight and 28 at night. Only complete routes with the expected position and tick at every step are pooled. Other creatures move independently. Original trials 1, 3 and 4 deviated from the route and were excluded.

Recording and encoding were separate from timing. Another Unity wildlife job used the same Mac during some measurements. Small differences in frame time cannot be attributed to lighting alone. The test covers one clearing on one machine. It does not establish worst-case performance across the game.

| Phase | Build | Frames | Mean FPS | p95 ms | p99 ms | >16.67 ms | >20 ms | >33.33 ms |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Day walk | Before | 1615 | 115.29 | 9.087 | 16.631 | 15 | 4 | 4 |
| Day walk | After | 1616 | 115.36 | 9.147 | 16.698 | 18 | 6 | 2 |
| Day step | Before | 56 | — | 33.881 | 41.641 | 15 | 4 | 4 |
| Day step | After | 56 | — | 25.687 | 41.558 | 18 | 6 | 2 |
| Day idle | Before | 722 | 119.99 | 8.848 | 9.081 | 0 | 0 | 0 |
| Day idle | After | 720 | 119.83 | 8.93 | 9.211 | 0 | 0 | 0 |
| Night walk | Before | 1620 | 115.64 | 9.174 | 16.716 | 20 | 5 | 0 |
| Night walk | After | 1616 | 115.36 | 9.103 | 16.601 | 14 | 8 | 0 |
| Night step | Before | 56 | — | 24.988 | 25.179 | 20 | 5 | 0 |
| Night step | After | 56 | — | 24.912 | 25.17 | 14 | 8 | 0 |
| Night idle | Before | 719 | 119.67 | 8.974 | 9.16 | 1 | 0 | 0 |
| Night idle | After | 719 | 119.66 | 8.868 | 9.157 | 0 | 0 | 0 |

The walk includes all frames during each seven-second route. Step rows are the subset that actually changed the player cell and tick, so they have no continuous FPS value. Idle measures three seconds in each period. The 60 FPS threshold uses 1000/60 before rounding. Percentiles use nearest rank. The average leaves headroom. In the revised build, 32 of the 112 frames that moved the player took over 16.67 ms. The slowest lasted 41.56 ms. The two walks together had 14 frames over 20 ms, up from 9, and two over 33.33 ms, down from four. This sample does not show a consistent 60 FPS on movement frames.

[Original summary](Before.csv) · [Revised summary](After.csv) · [Raw samples and capture traces](measurements.zip)

Each film is a separate 16-second, 384-frame pass at 24 fps with the HUD. The before and after keyboard inputs, positions and ticks matched on every frame. Clock-driven effects and NPCs can differ. The paired videos show the same central region of each recording. Frame 12 is the full-resolution comparison still in each take.


## Checks

The standalone build completed with zero build errors and four warnings. The optional Unity Cloud Diagnostics symbol upload was unavailable. All 74 focused EditMode cases passed in a separate copy with timing instrumentation removed. They cover the active sky, wind, animation and wildlife paths, the grove body material, hidden or felled trees, covered banks and interrupted mycelial links.
