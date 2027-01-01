# Grovelands walking and wind · 1 January

Tested `aa087e6eeee5677a866444c075c9d08f2f5b07b2` against `919208854d5cee5230b71a94a43c2ef1ba295fc2` on `feature/grovelands-jade-light`. The separate village branch has its own baseline and measurements.

## Walking

On the M5, the 95th percentile for a step through a forest light transition dropped from 62.84 to 21.36 ms. The game still misses a strict 60 Hz deadline, especially on the first step and when entering a new zone. The worst dry steps after the change were first steps in the nave in daylight and darkness. Inspect time spent starting turns and receiving the first input before spending more on the sky shader.

The standalone Metal player used Unity 6000.3.4f1, quality 5, 1920×1080, ordinary sight, full HUD, Flat16x24, the default camera and seed 65. The synchronized display ran at 120 Hz. Timing and filming used separate launches. Match commands, tick, position, elevation, camera marks and environment before pooling trials. Discard runs interrupted by a second player or a build. This study repeated every interrupted comparison.

These distributions count the frames on which the player actually moved. Every pair in the table runs from earlier to later. Percentiles use nearest rank. Budget columns count times strictly above the threshold. The handheld-sized trial used the same Mac at 1280×800 in rain. Actual Steam Deck hardware remains untested.

| Route and samples per version | Median ms | p95 ms | p99 ms | Worst ms | Over 16.67 | Over 33.33 |
| --- | --- | --- | --- | --- | --- | --- |
| Dry, 672 | 23.81 → 16.62 | 25.70 → 22.18 | 33.47 → 25.93 | 48.52 → 36.48 | 467 → 286 | 8 → 3 |
| Rain, 672 | 24.50 → 16.65 | 28.33 → 17.29 | 33.35 → 24.57 | 48.50 → 31.64 | 554 → 310 | 7 → 0 |
| Held input, 672 | 21.62 → 16.68 | 25.63 → 17.44 | 37.85 → 25.03 | 49.41 → 31.18 | 546 → 349 | 10 → 0 |
| Forest at a light transition, 448 | 24.14 → 16.64 | 62.84 → 21.36 | 66.72 → 24.81 | 66.90 → 33.39 | 395 → 197 | 56 → 1 |
| Sodden control at a light transition, 112 | 53.18 → 41.58 | 66.68 → 45.44 | 70.38 → 46.29 | 71.43 → 49.82 | 112 → 112 | 112 → 95 |
| Smaller window, 448 | 24.88 → 16.65 | 29.18 → 21.53 | 33.22 → 24.88 | 48.21 → 26.48 | 415 → 203 | 4 → 0 |
| Unsynchronized dry, 448 | 9.54 → 5.11 | 14.80 → 7.69 | 21.54 → 12.16 | 29.09 → 15.70 | 16 → 0 | 0 → 0 |

The dry comparison repeated the [standard eight walks](../../../Tools/FrameStudy/Grovelands/timing.tsv) three times per build. The revised build spent 8.33 ms at the median of all 18,743 walk frames, with 293 misses above 16.67 ms. It missed that budget on 286 of just 672 actual steps. The 8,636 idle frames had four misses. The first measured entry frame across 12 cold visits took a median 206.29 ms, with a worst of 499.89 ms. The corresponding median on 12 returns was 41.74 ms. A fast overall frame rate can conceal these stalls.

### What changed

- Reuse the stable world drawing during a change of light, preserving real dirty cells. Full passes in the combined transition walk fell from 60 to zero. The Sodden comparison still has an expensive turn and is reported separately.
- Cache repeated lookups and reject inert grass work, warm up late code paths and parallelize the fog buffer. In the dry sample the median zone section fell from 11.26 to 6.55 ms, environment drawing from 4.88 to 2.20 ms and fog from 0.84 to 0.19 ms. These sections overlap. The median number of resolved cells stayed at 219.5, while environment writes fell from 215 to 147.
- Keep the tree shadow rooted while the outer silhouette bends with the direction and strength of the wind. Include small trees, orchard trees, the great trunks and bare snags. Keep body light, the worn upper banks and water in the same exposure field. Keep the camera and cell movement intact.

### Checks

Repeated the forced paint at each step of the three standard walking, light-transition and boundary sweeps. Each version had 756 comparisons over 25,748,000 tilemap cells. Zero differences in those comparisons. All 756 fog hashes also matched between the two runs.

Measured the submitted frames on Metal separately. On the revised build all 973 supported samples matched a repeat draw across 2,011,315,200 pixel pairs. At the same samples the baseline had 63 differing images, 24,174 changed pixels and a stationary eyelid left behind during the contact pose in the leaf study. At the shared Beating return control, the forest map comparator does not support 17 frames per build. Both versions differed by 38 pixels on field frame 41, seed 65, 19.14 at (46,21) at entry. Keep this case open. The check here compares redraws within one revision. It does not require two revisions of the art to look identical.

Verified 31 profiles in the moving shadow readback. The base held while the outside edge moved. Checked the small trees, snag and orchard cases separately. A real 60 fps recording has a scheduled presentation clock. It is independent of throughput.

Of 3,193 distinct EditMode cases across the two selections, 3,168 passed, 20 failed, four were inconclusive and one was skipped. Every pre-existing case retained its original outcome. All 15 additions passed. The existing failures include 10 LookFocusRefresh, six FlatPixelBeatingMaterials, two DensityLairRewardBudget and two RainClaySeam cases. The full suite is not green.

### Replays and an unresolved rapid input

Six filmed comparisons cover the nave, waterline, crossing, composting field, rain and shambler at night. All 92 steps, 2,925 frames of position, level, turn and camera, the six initial maps and the observed actor logs matched. Each film has 48.75 seconds of 1920×1080 pictures at 60 fps and 48 kHz stereo. Checked frame times, full decode, nonzero stereo and 18 source images per export.

The separate checks comparing earlier and revised gameplay included 46,324 frame records in 33 sets. One sub-walk differed. Keep these observations out of the matched timing table.

1. Seed 65, 7.3, tick 3010. In the same process, first walk at (23,8) and (62,8). Start the third shot at (37,13). Use the [input table](Walks/ShortRecovery.tsv) with the Grovelands probe at 60 Hz, offset eight and 20 frames between taps. At frame 400, press down to strike the spore shambler. At 660 the earlier player remained at (34,17) on turn 3120 and the revised one stepped north. The last 180 of 840 rows differ. A retry with a longer gap *after* the rightward taps diverged one command earlier, at frame 640. The first two walks matched.
2. Playing the fight from a fresh launch changes the approach at frame 340. A matched result there cannot clear the original case.
3. Keep the lead-in and use [the longer recovery](Walks/LongRecovery.tsv). The trace through the original contact matches. Wait until frame 800 for the next command. Both builds agree on every row, including all 1,460 fight frames, and finish at (37,9) on turn 3230. In 26 more Metal readbacks per build, repeat draws produced identical submitted pixels. The earlier version left one more stationary eyelid in the map at (34,18), frame 395. The revised one cleared it.

The input repeat gate uses game time. Hit stop can pause it and resume on a real-time timer. Capture time and real time differ here. The cause remains unconfirmed. Before changing combat, trace the gate, pause and actual input beside an unscheduled real-time replay of the original fight. This pass leaves the player's movement rules and combat timing alone.

## Next work

Keep this [regional development plan](../../GROVELANDS-PLAYABLE-REGION.md) separate from the village build. Confirm the cold load and first-step costs on the target display. Check an actual handheld before claiming a portable performance level.
