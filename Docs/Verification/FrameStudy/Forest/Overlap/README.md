# Grovelands · depth around old growth

The earlier build drew the whole tall tree behind ordinary props. The revised renderer uses the visible tree's foot to order its bark. A short crown can overlap the roots while a column several rows farther north disappears behind the trunk. The underlying terrain, occupancy, and action targets are unchanged. The cutaway follows the player's moving feet. A tree still leaves the scene when its foot leaves sight, even when its upper branches would reach across a visible path.

![Daylight in the clearing before and after the change](clearing.png)

![Mycelium, ground mist, a sign and small trees in the eastern grove](columns.png)

![Water and the raised bank recede behind the near trunk](bank.png)

## Repeat the visual checks

Use world seed 65, the flat 16 × 24 view and a 1920 × 1080 standalone window. Compare daylight at tick 3010 and night at tick 9010. X increases east and Y increases south. The camera marks below came from a survey of 20 Grovelands chunks.

| Overworld | Player (X, Y) | Check |
| --- | --- | --- |
| 6.5.0 | 35, 13 | The column at (32, 12) sits behind the elder at (32, 15). The short crown at (36, 17) remains in front of the roots at (38, 17). |
| 6.5.0 | 44, 9 | The right trunk hides the rear sign, small trees and floating green threads. Reflected light can still reach the wood. |
| 6.2.0 | 45, 17 | Walk five steps east and back. The player remains visible behind the tree. Check the bank, the edge of sight and the trunk at (45, 19). |
| 0.1.0 | 67, 19 | Walk five steps east and back. The left trunk crosses the distant platform. On the right, the cutaway travels with the player. |
| 5.0.0 | 54, 4 | Check the overlapping trees at (55, 4), (54, 5) and (54, 7). The nearest trunk covers more distant roots. |
| 2.0.0 | 65, 18 | The foreground tree at (63, 16) still covers the foot of the elder at (62, 15). |
| 6.1.0 | 18, 4 | The vine wall and fruiting body stay behind the nearer wood. Only visible roots supply silhouettes at the fog boundary. |

## Verification

Compared `d2a511a60` with `82b9d47b8`. All 14 camera positions and disclosed roots matched. The [clearing route](../../../../../Tools/FrameStudy/README.md#grovelands-light-and-motion) contributed two 384-frame walks. The raised path by day and riverbank at night added two 168-frame walks. Player positions, inputs and world ticks matched for all 1,104 frame pairs. NPCs and wind can vary. One earlier development take diverged on night frame 190 and was excluded.

All 169 selected Unity EditMode tests passed, including the new checks for trunk geometry, hidden cells, loot, mycelial columns, idle mask uploads and tree removal.

## Frame timing

The separate timing run used Unity 6000.3.4f1 on Apple M5 Metal with sync enabled, outside the editor. Each accepted run includes a seven-second walk in each period. These are short samples. Movement still causes hitches.

| Version | Walk | Average FPS | p95 ms | Worst ms | Frames over 16.67 ms |
| --- | --- | ---: | ---: | ---: | ---: |
| Before | Day | 114.91 | 9.067 | 32.76 | 12 |
| Before | Night | 114.84 | 9.136 | 33.70 | 12 |
| After | Day | 113.86 | 9.185 | 45.85 | 22 |
| After | Night | 113.52 | 9.152 | 33.30 | 25 |

Excluded 3 timing runs with a route mismatch. Step frames over budget increased from 23 of 56 to 47 of 56 in this pair. A single pair cannot isolate the rendering cost from timing variability. The [original](Before.csv) and [revised](After.csv) summaries separate those steps from all walking frames and stationary views.
