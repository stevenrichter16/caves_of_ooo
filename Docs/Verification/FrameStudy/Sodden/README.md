# The Sodden · Lighting and camera check

[Follow-up on walking stutters](Walking.md) covers the terrain and turn optimizations, the repeat benchmark and the remaining spikes.

The night walk averaged **106.7 FPS**. A few long frames remain. The 95th percentile was 18.17 ms, above the 16.67 ms target, and the slowest frame was 38.08 ms. In both stationary scenes all frames stayed within budget.

## Standalone Metal player · Apple M5 · 1920 × 1080

| Scene | Build | Avg FPS | Median ms | 95th ms | 99th ms | GPU 95th ms | Over 16.67 ms |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Drowned Copse at dusk | Previous | 120.0 | 8.33 | 9.25 | 9.62 | 3.77 | 0 / 480 |
| Drowned Copse at dusk | Revised | 119.8 | 8.32 | 8.91 | 9.28 | 4.00 | 0 / 480 |
| Open Mire in rain | Previous | 119.8 | 8.32 | 9.11 | 9.46 | 4.05 | 0 / 480 |
| Open Mire in rain | Revised | 119.8 | 8.32 | 8.89 | 9.26 | 4.06 | 0 / 480 |
| Night walk | Previous | 104.8 | 8.34 | 18.43 | 26.00 | 4.03 | 39 / 600 |
| Night walk | Revised | 106.7 | 8.34 | 18.17 | 26.26 | 4.37 | 38 / 600 |

Both builds used the wider camera, the same seed (65), the same inputs, VSync every refresh, and real time with recording disabled. The control used the lighting at 6a0718bd1. The walk began in the Drowned Copse at (32, 12) on tick 8600 and ended at (40, 12) on tick 8880 in both runs. Each sequence sent 30 movement inputs in 600 frames. The single paired run shows similar performance. It cannot establish a speed gain.

The Timings folder in [samples.zip](samples.zip) contains the raw samples. The first column is elapsed wall time in milliseconds per frame. The second is GPU time in milliseconds reported by Unity. Screenshots were taken outside the timed intervals.

## What to look for

- [Wider view](Camera.png) shows the same location and time with the original and revised cameras. At 1080p a tile is now 48 pixels wide, previously 64. The HUD is unchanged. [Windowed view](Window.png) shows the 1600 × 900 default. Page Down zooms out and Page Up zooms in.
- The foot shadow, lamp center and surrounding light follow the visible stride. The regression suite also covers stationary torch spill, duckboards, interrupted movement and crossing reeds.
- [Foliage](Foliage.png) compares the two lighting versions at the wider zoom. In a wet grass patch the median brightness rose from 30.5 to 38.9 on a 0–255 scale. Around the flowers, the spread between the 10th and 90th brightness percentiles increased from 33.7 to 39.2. The samples cover the same locations at the same game times. Individual drops and wisps vary.

## Reproducing the standalone preview

All 171 selected Edit Mode tests passed at `966f4f41e`. The game uses its ordinary camera controls. The preview only sets a starting view for a new game and for Continue. The previous preview targeted eight rows. Both camera setup paths now set `TargetVisibleTileRows = 10` with the scene’s 1.2 zoom multiplier. The renderer then snaps to a whole pixel scale.

The profile folder inside the archive contains the exact preview bootstrap changes and the build entry point. In a disposable clone of the tested revision, apply `Sodden.patch` from the project root and copy `PlayHarnessBuild.cs` to `Assets/Editor`. Set `COO_BUILD_PRODUCT` to `Caves of Ooo - The Sodden` and `COO_BUILD_OUT` to a new absolute .app path. Build with Unity 6000.3.4f1 in batch mode using `-executeMethod PlayHarnessBuild.Mac`. This preview shares the previous Sodden preview’s save directory. The regular game defaults remain unchanged.
