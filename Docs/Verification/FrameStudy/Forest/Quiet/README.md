# Grovelands banks at walking speed

The first read should be the traveler, the usable stair and the clear route across the bank. The [original revision](../Banks/Banks.png) had recognizable faces but similar tops. In the [next pass](../Surfaces/Banks.png), the center of a growth ring or a leaf took priority over the route. The player called out the poor fit between the curving illustration and a rectangular platform.

In `b48b07545` short, fixed-size marks grow from the exposed edges. The turf stays open in the middle. The same moss tiles still determine the outline and there is still only one upper level. This is a candidate for review.

![The regular traveler crossing the four kinds of bank](Crossing.png)

## With the camera held in place

The left column is the turf in the supplied photo at `29dd431be`. The middle is the full-surface study at `0abcee280`. The right is this revision. The [night comparison](Night.png) uses the same camera positions. These are actual crops from the game, with its own lights and actors.

![Earlier turf, large designs and revised banks in daylight](Comparison.png)

- **Spring grove.** The exposed root stays on the supporting face. Clumps of leaves follow the lip and the sign remains distinct from the stairs.
- **Tendril fen.** Wet moss and little slate chips leave the red growth and the parallel boards legible. The span can still fade above a traveler on the ground.
- **Fruiting wall.** The russet edge and young caps sit above the folded gills. The tiny shelf at 3.8.0 still has room for the oval object, the traveler and two approaches.
- **Composting field.** The soil breaks into short ridges. A dark strip follows the real working row, one cell behind the side stair. This matched the occupied row on all eight plots, including the paired banks in 6.2.0.

### What survives without the walls

Compare the [native tops](Native.png) and [grayscale tops](Gray.png) with [the same banks in game](Surfaces.png). The [control sheet](Same-footprint.png) puts each material on the same rectangular 8 × 4 test layout. Read the controls at [native size](Same-footprint-native.png) or [without color](Same-footprint-gray.png). These were read back from the Unity tile sheets without lighting, props or actors.

The variants are local changes in moisture, wear and plant cover. You can tell worked earth from living moss in gray. Two mosses can look alike when their distinctive edges, colors and walls are hidden. The four formations are the useful distinction in play. A very short run can have no spare space for a clump.

| Informed review | Evidence |
| --- | --- |
| Outline and playable edges | The alpha masks matched the earlier turf in all 56 generated examples and 16 controls. The recessed steps, narrow ledges and inside corners stayed open. |
| Readability and contrast | In the paired shots, the yellow hood, red fruit, basket and cut in the stair remain distinguishable from their surroundings. The smallest edge marks recede in the dark. |
| Material and local identity | Exposed slate, immature shelves, grass and tilled soil lead into the existing faces. The compost row has the strongest interior line. |
| Movement and state | All 58 movement commands and 724 frame records agreed on tick, position, input and elevation. The actor, movement rules, reactions, canopy and fog were unchanged. |

This was an informed self-review. No blind identification or user approval is implied. Anatomy and animation changes were outside the correction.

The [value measurements](Value.csv) describe the middle 90% of brightness in the inner 6 × 2 cells of each control, using integer `(3R + 6G + B) / 10` on a 0–255 scale. The earlier turf spans 8–16 levels, the large patterns span 75–146 and the revision spans 8–21. The strongest remaining interior differences belong to the actual working row. These numbers measure background contrast. Recognition still needs a look at the moving player.

## How it was checked

- Unity 6000.3.4f1, Flat16x24, default platform art, seed 65. The [camera list](Camera.tsv) holds 35 marks at ticks 3010 and 9010. The four comparison marks are `stair`, `fen`, `stair3` and `twin`. All three builds used the same positions at 1920 × 1080. Particles and wildlife can move between takes.
- The [bank survey](Banks.csv) lists all 56 connected banks in 40 chunks, with 1,279 solid upper cells visible in the matched captures. The last two columns locate the 720 × 500 crop in the original frame. [Selections](Selections.tsv) gives the gallery crops. The [world comparison](World.csv) matched the earlier turf on 86,000 cell records across 43 chunks, 172 camera marks and 172 visibility masks. Morrowfast and Cinderhold retain their own artwork on 45 and 34 supports respectively. All [47 raised red growths](Growth.tsv) retained a single night tint.
- The [day routes](Crossings.csv) start at the indicated marks. The player walks west and back on the spring bank, turns north and east across the fen, descends the mushroom steps, then walks west through the worked field. The [night routes](Night-walk.csv) include walking beneath the span, climbing one flight and descending another, and walking past the red growth. The films use real input and the normal camera at 24 recorded frames per second. Zone and time were set between takes. An earlier continuous take carried combat damage from the fen into the next scene, so the bridge and shelf were recorded separately.
- [Targeted EditMode tests](Tests.csv) cover 29 suites. The [rendering fixture](../../../../../Assets/Tests/EditMode/Presentation/Rendering/ArchwayArtTilesetTests.cs) checks the corner masks, quiet interior, different margins and unchanged pixels after extending either axis. Reversing support insertion must produce identical tops. The [art handoff](../../../../../ArtSource/Live16x24/Grovelands/README.md) lists the runtime inputs and the archive.
- The [Mac preview](Preview.png) uses its own save location and starts a new traveler in 2.0.0 at (61,16). Choosing the Duelist and walking six steps left reached (55,16) on the spring bank at dawn in rain. Only the disposable preview sets that starting point. The uninstrumented app was verified again after extracting its archive. The probe used for the screenshot is absent from the distributed build.

## Rendering cost

The painter runs when the zone sheet is prepared. It adds no update loop, actors or draw layers. The [large-pattern build](SheetsBefore.csv) and the [revision](SheetsAfter.csv) each cover 40 zones in nine alternating traversals. The initial pass includes loading. Eight further passes provide 320 warm samples per version. The previous sheet timings came from the preceding study on the same machine. The player build’s managed allocation counter returned zero even for known allocations, so allocation cost is unverified.

| Preparation | Median | 95th percentile | Slowest |
| --- | ---: | ---: | ---: |
| Large patterns, first pass | 0.655 ms | 1.334 ms | 5.698 ms |
| Revised, first pass | 0.619 ms | 1.251 ms | 5.776 ms |
| Large patterns, warm | 0.564 ms | 0.977 ms | 1.467 ms |
| Revised, warm | 0.542 ms | 1.053 ms | 1.464 ms |

The first revision took 0.761 ms at the warm median. Blending each channel in place brought that down without changing a single pixel across the 72 top readbacks. The small difference between the two warm medians is within the variation between runs. The revised warm 95th percentile is slightly higher.

### Walking frame times

The [standard 28-step walk](../../../../../Tools/FrameStudy/README.md#grovelands-light-and-motion) starts in 6.5.0 at (35,13). Three verified trials per version, each with day and night play, ran on Apple M5 with Metal at 1920 × 1080, quality 5, vertical sync enabled. Timing runs were separate from film capture. [Raw samples and route checks](Samples.zip) cover the original large patterns and the final optimized revision. On two earlier runs and five revised runs, the fourteenth night input advanced time while the player stayed at (44,9) instead of moving west. The validator excluded each entire run for following a different route. The archive lists those attempts.

| Version | Walk | Mean FPS | p95 | p99 | Worst | Over 16.67 ms |
| --- | --- | ---: | ---: | ---: | ---: | ---: |
| [Before](Before.csv) | Day | 115.10 | 9.253 ms | 16.759 ms | 47.22 ms | 52 / 2,419 |
| [After](After.csv) | Day | 113.72 | 9.089 ms | 24.939 ms | 50.06 ms | 55 / 2,391 |
| Before | Night | 115.33 | 9.291 ms | 17.051 ms | 25.14 ms | 59 / 2,424 |
| After | Night | 113.44 | 9.081 ms | 25.012 ms | 30.53 ms | 64 / 2,384 |

The revision exceeded the frame budget on 119 of 4,775 walking frames (2.49%), compared with 111 of 4,843 (2.29%). Of the 119 overages, 117 coincided with a step. The 99th percentile also rose. Background system load varied during these runs, so attributing that change to the new art alone would be unwarranted. Looking specifically at the 84 frames that advanced the traveler in each period, the revised 95th percentile was 32.74 ms by day and 25.30 ms by night. This test does not establish a locked frame rate or measure other seeds, hardware or biomes. The static bank painter runs before these walking samples.
