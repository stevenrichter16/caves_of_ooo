# Walking through the Sodden

The 95th percentile fell below the 16.67 ms frame budget on both revised walks. **Frames longer than 20 ms fell from 33 to 13** across 1,200 frames. Some turns still hitch, especially the first step and turns with NPC attacks.

## Night walk through the Drowned Copse

| Build | Mean FPS | p95 ms | p99 ms | Worst ms | Over 16.67 ms | Over 20 ms | GPU p95 ms |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Before | 107.9 | 16.83 | 24.42 | 59.00 | 61 / 1,200 | 33 | 4.76 |
| Revised | 109.3 | 15.04 | 20.10 | 45.08 | 46 / 1,200 | 13 | 4.30 |

Adding up only the time above the 60 FPS budget gives 347 ms before and 193 ms after, a 45% reduction. The two runs had 27 and 34 late frames before, then 22 and 24 after. Frames longer than 33.33 ms were rare and went from three to four. The mean includes idle frames between inputs. Of 60 input windows per build, 43 originally contained a late frame during the press or release, compared with 40 after. The slower of those two frames had a median of 19.56 ms before and 17.77 ms after. There is still room to improve how individual steps feel.

## What changed

| Median per movement after the first, using separate CPU traces | Before | Revised |
| --- | ---: | ---: |
| Terrain fallback lookups | 1,484 | 234 |
| Base cells painted | 270 | 68 |
| Cells resolved by the environment renderer | 324 | 155 |
| Terrain catalog | 8.27 ms | 2.72 ms |
| Zone renderer | 15.56 ms | 9.16 ms |
| Input handling including simulation | 7.39 ms | 5.58 ms |
| Lighting computation | 0.32 ms | 0.16 ms |

A moving light triggered hundreds of unnecessary terrain decisions. Plain grass and permanent water retain their authored colors when the light has zero influence on that material. The renderer now reuses those tiles while still processing visibility changes, actual terrain edits, render handlers, stairs and neighboring lamp spill. Flood banks inspect the four visible shorelines directly. Rays from a lamp share obstruction checks within one lighting calculation.

NPCs now consult the furniture present in the zone, keeping the original roll order and noticing additions and removals. Material simulation sorts the entities it will dispatch. Empty reaction inputs are rejected only when the loaded recipes permit it. All 28 movement ticks and positions agreed between the two CPU traces. The scopes overlap and the trace adds overhead, so use the standalone measurements above for frame pacing.

## Remaining spikes

The first movement in the final trace spent 13.1 ms checking scheduled jobs, including gathering and freight. On ticks 8740 and 8840, combat took 22.0 and 17.0 ms inside the turn. These costs can exceed a frame budget before drawing starts. One revised run also had an isolated 39.15 ms frame between inputs. It did not recur at that point in the CPU trace, so its cause remains unresolved. The collection counter stayed flat through both diagnostic walks. Both builds logged a ComputeBuffer cleanup warning on exit.

## Visual and performance checks

- At the end of each movement frame, compare the incremental result to a full redraw before advancing the flicker clock. All 952,000 layer cells matched across 17 tilemaps, 2,000 cells and 28 steps, including sprite or animated tile identity, color and transform. This check excludes UI and the playback phase of animated tiles.
- Captures of the [night route, dusk and rain](Walking.png) show the original on the left and the revision on the right. Water, foliage, particles and flames advance in real time in separate launches. Camera scale, weather effects, animation rates, resolution and graphics quality were held constant.
- Stationary dusk averaged 120.0 FPS on both versions. Rain averaged 119.9 and 120.0 FPS. Neither version missed the budget in either stationary scene across 960 frames per scene per build.

## Regression tests

All 120 tests in the final focused Edit Mode run passed. The earlier broad run covered 1,423 cases. Three allocation checks could not detect a known allocation in this runtime and were inconclusive. The one failure also reproduced on the original version. Lampwell now shares the marsh texture atlas, so its test checks the exact field grass sprite and still rejects marsh reed art. The revised test passed on rerun.

## Reproduction

Compare `ca8c2b82b` with `15fa1562f` using the [raw samples and runner](walking-samples.zip). Unity 6000.3.4f1 standalone Metal player on Apple M5, 1920 × 1080, VSync at 120 Hz. Two independent launches per revision, pooled by scene. Recording and CPU instrumentation were off during timing. Both versions used the wider ten-row camera preset and world seed 65. The night route started at (32, 12) in Overworld.17.8.0 at tick 8600. Thirty arrow inputs over 600 frames ended at (40, 12) at tick 8880 in every run. These are measurements of one route on one machine.
