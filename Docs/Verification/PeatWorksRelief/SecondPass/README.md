# Peat Works · second visual pass

These are full 1440 × 900 captures from the Unity Mac player with GameBootstrap, the normal HUD and the flat pixel renderer. The [previous pass](../README.md) at 3a8c8d2eb is the baseline. The private player loaded copies of the same version 8 playtest save in world 65 at (41,3), tick 5180. The driver sent movement, wait, skill, zoom and save keys. The resident creatures and damage rolls were left to the game.

| Scene | Before | After | What to look for |
| --- | --- | --- | --- |
| West pool at (37,6) | [Day](bank-before.png) | [Day](bank-after.png) | The raised lip, hanging roots, recessed corners and little shelves of wet soil. |
| North approach at (67,17) | [Bite](north-before.png) | [Bite](north-after.png) | The hood, scarf, broad jaw and canopy. The toad missed in one run and hit for 3 in the other. |
| East bank at (69,19) | [Reeds](../reeds.png) | [Reeds](reeds.png) | Three different trees and an uneven waterline at the same zoom. Both are at full evening light. The second fight took two turns longer. |
| South approach at (62,22) | [Before dawn](combat-before.png) | [Before dawn](combat-after.png) | Tick 5990 in both. The new light is already changing. The red flash and bleeding report are combat feedback. |

## What changed

- The original excavation footprints and collision cells remain rectangular. A continuous bank contour spans multiple tiles. Rounded corners, roots, patches of duckweed and shallow water soften the visible edges. The renderer uses the existing pool connection masks.
- Six tree profiles vary their trunks, moss and broken branches. Only the original trunk cell blocks movement. The overhanging pieces recede around an actor. Black areas in the captures are outside current sight.
- The traveler has an idle, two walking poses, an attack and a hurt pose. The maw-toad and sari-snake have new bodies. All three use existing gameplay cues. On the [boardwalk](snake.png) the snake was at (34,16). After one step south it struck the traveler for 4.
- The world clock drives 20 changes over 200 ticks at either end of the day. Day and night share an atlas. A reusable third page handles the intermediate colors. After [Continue](continued.png) at the east bank, the traveler waited in place for [5900](night.png), [5950](early.png), [6000](dawn.png), [6050](late.png) and [6100](day.png).
- During full Peat Works redraws the second pass can reuse the first pass's cell selection. It checks visibility and ownership and releases the data at the end of the pass. Dirty cells still resolve independently. The environment overlay also clears its own tilemap in bulk on a full reset.

## Replay and checks

On the north route Shank did 5, bleeding did another 2, and the dagger eventually finished the toad for 42 XP. The traveler saved at tick 5560 with 17/41 HP and 157 XP. After walking behind the crown, quitting and loading the saved position in a fresh process, the traveler had the same HP and XP and the toad was still dead. A separate run from the south reached the live toad at (63,22) at tick 5990. Shank east on the next turn did 3, followed by a bite for 4.

For the timing run, continue from the starting position and walk SW ×7, NE ×3, N, zoom in twice, S ×11, N ×10, NW, E ×2, W ×2, S ×11, E ×4, S ×6, E ×23. The last east input attacks. The west bank interrupts one southward move. Both runs ended at the same cell and tick. No test batch was running during this pair.

| Environment renderer timer | Passes | Mean | Peak |
| --- | --- | --- | --- |
| Baseline | 80 full, 1 incremental | 37.73 ms | 43.86 ms |
| Revised | 81 full | 5.84 ms | 11.75 ms |

These are two individual route samples on an Apple M5 with Unity 6000.3.4f1. They measure the environment pass on redraw. The main cell pass, other frame costs, cold loading and performance in other regions need separate measurement.

The isolated player built with zero errors and four warnings. All 22 Peat Works cases passed. The wider rendering run included 558 cases with 554 passes and no failures. Three were inconclusive and one was skipped because the allocation counter missed a known allocation. The normal player, its preferences and its save were left alone.
