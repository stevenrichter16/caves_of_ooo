# Wildlife B · Player checks

[Matched film](Comparison.mp4) · [Close encounters](InContext.mp4) · [Alarm](Sheets/Alarm.png) · [Visibility and return](Sheets/Return.png) · [Scores](README.md)

## What ran

| Evidence | Game revision | How to interpret it |
| --- | --- | --- |
| [Original](Before.mp4) | `c2bdd13ec` | Original main at the initial fetch. Replayed on the candidate’s five-stop route after a resident mismatch in the first control. |
| [Revised](After.mp4) | `163efb2f9` | B3 native bodies, motion and interaction fixes. Full film outside nearby outline range. |
| [In context](InContext.mp4) | `b475fdee7` and `163efb2f9` with final web shots from `52d2df405` | The earlier side of supplementary pairs uses the pre-B player. Its six B idle sheets match the original. Shared rendering already includes A changes. |
| [Windfall](Windfall.mp4) | `73434454c` → `163efb2f9` | Two real feeding decisions on staged fruit. Elapsed-time replay followed by slow detail. |
| [Silk](Silk.mp4) | `163efb2f9` → `52d2df405` | B4 changes the interaction rim for the first spider gesture alone. The wider shots use identical art outside its range. |
| Cost | `c2bdd13ec` and `52d2df405` | Separate launches without video recording. The B4 player includes all earlier A and B changes. |

The production branch is `art/wildlife-pilot`. The recorder, disposable profiles and temporary player builds stayed outside it. These captures use Unity 6000.3.4f1, Apple M5, Metal, quality 5, vSync 1, target −1, Flat16x24. The world view is 1280×800 at normal zoom. Coordinates below are ground cells. Add `Overworld.` before the map ID.

## Full film route

Seed 65, tick 3610, South, unflipped. A harness placed the real creature near the traveler, selected `WildlifeStudy=11` and returned it to 0 afterward. Each full player film has five sequences of 360 ordered body steps. Within each take the actor stayed in its cell, the version and world tick held, and the tile agreed with each atlas index 0–359. The captured body clock plays at 12 Hz, one submitted pose per sample. Recording time does not establish rendering speed.

| ID | Map | Traveler | Subject | Blueprint | Idle sheet |
| --- | --- | --- | --- | --- | --- |
| W06 | 16.13.0 | 40,12 | 43,12 | BrittleHound | BrittleHound |
| W07 | 2.3.0 | 29,10 | 32,10 | SimaSteward | SimaSteward |
| W08 | 6.5.0 | 37,9 | 40,9 | GroveLanternMoth | GroveLanternMoth-Grove |
| W09 | 2.3.0 | 19,8 | 22,8 | CaveBat | CaveBat |
| W10 | 6.5.0 | 26,17 | 29,17 | GiantSpider | GiantSpider |

The ordinary moth sheet ran separately at 2.3.0, player (19,8) and moth (22,8). Weather, visible residents and their recorded cells were compared between the original and revised five-stop routes. The heavy summit cover is a stress view. See the underground bat and the adjacent web for alternate backgrounds.

## Ordinary behavior and interruption

All 6,952 indexed samples in B3 passed the pose and state checks. These comprise 1,800 main poses, 360 common moth poses, 1,800 in 25 selected situations, 792 in 11 [groups](Sheets/Neighbors.png), 360 in the night route at tick 9010, 540 at fourfold camera detail and 1,300 ordinary observations. Camera magnification changes no sprite resolution. The 24 cardinal checks cover all four logical headings on six sheets. These are authored profile or frontal actions. The renderer holds a positive transform on both axes. A logical heading alone does not imply four different painted views.

For the ordinary run, each animal had 260 body observations, no selected gesture, and two complete 36-pose actions. The table counts quiet samples before and between them. Numbers in the third column correspond to the [motion guide](Motion.md). The response tests used separate staged encounters. All five cleared the studied pose when the real response took over.

| ID | First rest | Actions | Between | What interrupted the pose |
| --- | ---: | --- | ---: | --- |
| W06 | 30 | 3, 6 | 121 | One wait. Acquired a target and moved. |
| W07 | 25 | 10, 3 | 113 | One point of damage to a neighboring steward. The focal bird acquired a target, showed a flare for 15 observed frames and moved. |
| W08 | 46 | 9, 6 | 96 | One point of damage to the moth. It fled within two waits. |
| W09 | 37 | 6, 9 | 137 | One wait. Acquired a target and moved. |
| W10 | 27 | 3, 10 | 94 | One wait. Acquired a target and moved. |

The meal at 6.5.0 used a fallen Starapple beside the moth. After two waits the game chose the sip. The visit ended after 851 ms in ordinary play and 852 ms in a selected gesture, with the game tick fixed during recovery. The [comparison and setup](Iteration.md#return-to-flight) include the stuck earlier version. Separate loss-of-sight checks hid each subject, restored the first frame of the selected gesture, released it to the regular occupant, replaced that occupant and cleared the cell. No old idle survived replacement. The [web retest](Iteration.md#web-beside-the-traveler) covers a further 864 recorded body samples and the intervening displayed outline states.

## Natural encounters and saves

Ordinary unplaced residents completed full idles at 7.18.0 (34,13) for W06, 2.7.2 (48,4) for W07 and 8.11.0 (74,13) for W10 on seed 65. A second W10 at 8.12.0 (51,13) on seed 64 retained ID, location, tick and body through a save and reload with no study key.

**Natural W08 and W09 encounters are unverified.** A separate scratch population search over all 400 unique seed-65 surface cells found neither. The authored groves sit above the moth’s usual tiers. The map lacks a Cave surface, and generic underground tables differ from the legacy Cave tables. These are route limits, not evidence about every saved world. The staged players exercised both species without changing generation, migration or combat rules.

The separate cross-version check loaded disposable games made on the original revision into B3. Ten subjects retained identity, sheet, cell and tick. Five serialized records remained byte-identical. Five gained the same type of change as when the original player loaded its own fixture. The two initially anonymous natural weapons on each gained IDs. These were fists on W03 and W08, glass fangs on W06, a bite on W09 and fangs on W10. Removing just those ten assignments recovered the exact originals. All ten records then stayed byte-identical during ordinary playback, quicksave, reload and resumed observation. This scope covers these fixtures. No personal save was used.

## Art and automated checks

The [manifest](../../../../Tools/Live16x24/Wildlife/behaviors.json), [build script](../../../../Tools/Live16x24/Wildlife/build.py) and [verifier](../../../../Tools/Live16x24/Wildlife/verify.py) define the native export. [Playback](../../../../Assets/Scripts/Presentation/Rendering/EnvironmentSpriteRenderer.Wildlife.cs) selects the real owner and [registered atlas](../../../../Assets/Scripts/Presentation/Rendering/FieldBehaviorArt.cs). The world remains on the 16×24 grid. The idle cell is 32×32 with transparent margins, centered at 16 pixels per unit. The 18 columns hold two rows per gesture. No experimental 3× asset entered the player.

From the worktree root, with Python 3 and Pillow, run the scratch check below.

```sh
python3 -B Tools/Live16x24/Wildlife/verify.py --baseline c2bdd13ec
```

The check reproduced 27 textures, 100 gestures and 5,400 regular plus 360 compact poses. Recorded B3 and B4 textures match. The two original moth gestures retained identical pixels. The other B changes are described in the [sketchbook](Studies/README.md) and [iteration log](Iteration.md).

| Run | Pass | Fail | Skip | Inconclusive |
| --- | ---: | ---: | ---: | ---: |
| B3 broad | 2,451 | 0 | 1 | 3 |
| B3 separate warmed checks | 108 | 0 | 0 | 0 |
| B4 focused | 337 | 0 | 0 | 0 |
| B4 separate warmed checks | 108 | 0 | 0 | 0 |

Suites overlap. The moving-body readout skipped and three regional authority allocation cases were inconclusive because their thread allocation counter missed its positive control. The warmed checks use separate instrumentation. Both original and candidate players reported thread finalization messages and a ComputeBuffer disposal warning on shutdown. No conclusion about native leaks follows from the managed allocation tests.

The B4 standalone paint comparison found **zero mismatches in 68 comparisons across 2,464,000 tilemap cells**. That oracle compares incremental and full painting of the same build. It cannot determine whether an animal is easy to recognize.

## Frame times

[Download the measurements](Measurements.zip) · [Frame study route](../../../../Tools/FrameStudy/README.md)

Original and candidate used the same seed, hardware and display settings. The five 1280×800 scenes use the film positions at normal zoom, 31 seconds each after settling, with the study playing and the tick fixed. One 1920×1080 trial per build uses the standard 13 scenarios, including a rainy shore, Grove travel at night, melee, doors, crowd movement and intentionally forced redraws. The route zooms in three steps. Travel position and tick sequences match. Each weapon trial recorded five inputs, strikes, poses and paid turns.

**The travel route still misses 60 FPS.** Both builds went over 16.67 ms on 34 of 40 steps. The candidate’s first two steps after staging were slower. On the other 38 its p99 fell from 43.60 to 35.14 ms and 32 still missed. The median forced repaint improved by 4.16 ms. At dagger ticks 9230 and 9250, the original repainted 2,000 cells each time, taking 49.64 and 49.56 ms. The candidate repainted 83 and 94, taking 8.56 and 24.07 ms. The [remote door comparisons](../A/Iteration.md#drawing-and-timing) cover full-paint equivalence at the earlier change. The standard B4 paint oracle above excludes paid attacks.

At the ordinary camera the same 155 seconds yielded 119.84 FPS before and 119.73 FPS after. One late interval coincided with a body surface update in each set of 1,860 such updates. The other late intervals did not coincide with that marker. These are correlations within one launch pair. No causal speedup follows from an idle percentile. A second candidate launch overlapped another Unity process and was excluded in full. Repeat the routes before attributing changes in the travel tail to these sprites.

Intervals include waits. Times are in milliseconds. The last three columns count individual intervals over **16.67**, **20** and **33.33** ms. The last threshold is exactly 1/30 second. The data file includes exact 60 Hz counts as well. Percentiles use nearest rank. The route windows include both inputs and the frames in between. The event subsets below overlap those windows. A long step matters even when a whole-window percentile is low.

| Scope | Build | Frames | Median | p95 | p99 | Worst | >16.67 | >20 | >33.33 |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Five field scenes | Before | 18,579 | 8.321 | 9.049 | 9.392 | 21.376 | 3 | 1 | 0 |
| Five field scenes | After | 18,561 | 8.331 | 8.802 | 8.998 | 21.357 | 4 | 2 | 0 |
| All route windows | Before | 5,429 | 8.330 | 9.118 | 17.482 | 58.110 | 65 | 54 | 25 |
| All route windows | After | 5,458 | 8.329 | 9.047 | 17.107 | 49.972 | 68 | 50 | 22 |
| Travel inputs | Before | 40 | 24.892 | 31.340 | 43.602 | 43.602 | 34 | 31 | 2 |
| Travel inputs | After | 40 | 24.901 | 35.138 | 47.783 | 47.783 | 34 | 28 | 3 |
| Other travel inputs | Before | 38 | 24.882 | 31.340 | 43.602 | 43.602 | 32 | 29 | 1 |
| Other travel inputs | After | 38 | 24.881 | 32.381 | 35.138 | 35.138 | 32 | 26 | 1 |
| Forced redraws | Before | 20 | 45.851 | 47.362 | 58.110 | 58.110 | 20 | 20 | 20 |
| Forced redraws | After | 20 | 41.696 | 41.882 | 49.972 | 49.972 | 20 | 20 | 19 |

### Field detail

| Scope | Build | Frames | Median | p95 | p99 | Worst | >16.67 | >20 | >33.33 |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| W06 | Before | 3,717 | 8.318 | 9.032 | 9.357 | 21.376 | 1 | 1 | 0 |
| W06 | After | 3,715 | 8.333 | 8.485 | 8.679 | 20.426 | 2 | 1 | 0 |
| W07 | Before | 3,716 | 8.324 | 9.030 | 9.342 | 16.718 | 1 | 0 | 0 |
| W07 | After | 3,710 | 8.330 | 8.926 | 9.023 | 16.599 | 0 | 0 | 0 |
| W08 | Before | 3,718 | 8.321 | 9.035 | 9.421 | 12.623 | 0 | 0 | 0 |
| W08 | After | 3,708 | 8.333 | 8.869 | 9.031 | 21.357 | 1 | 1 | 0 |
| W09 | Before | 3,713 | 8.322 | 9.085 | 9.450 | 17.550 | 1 | 0 | 0 |
| W09 | After | 3,711 | 8.329 | 8.515 | 8.999 | 13.225 | 0 | 0 | 0 |
| W10 | Before | 3,715 | 8.321 | 9.042 | 9.416 | 16.660 | 0 | 0 | 0 |
| W10 | After | 3,717 | 8.324 | 8.703 | 8.870 | 16.931 | 1 | 0 | 0 |

### Route detail

| Scope | Build | Frames | Median | p95 | p99 | Worst | >16.67 | >20 | >33.33 |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Wade and walk windows | Before | 1,120 | 8.335 | 9.290 | 25.382 | 43.602 | 34 | 31 | 2 |
| Wade and walk windows | After | 1,127 | 8.331 | 9.255 | 25.017 | 47.783 | 34 | 28 | 3 |
| First inputs after staging | Before | 2 | 31.950 | 33.910 | 33.910 | 33.910 | 2 | 2 | 1 |
| First inputs after staging | After | 2 | 44.748 | 47.783 | 47.783 | 47.783 | 2 | 2 | 2 |
| Wade inputs | Before | 20 | 24.890 | 31.340 | 43.602 | 43.602 | 19 | 17 | 1 |
| Wade inputs | After | 20 | 24.947 | 35.138 | 47.783 | 47.783 | 16 | 15 | 2 |
| Walk inputs | Before | 20 | 24.899 | 25.643 | 33.910 | 33.910 | 15 | 14 | 1 |
| Walk inputs | After | 20 | 24.016 | 25.268 | 41.712 | 41.712 | 18 | 13 | 1 |
| Dagger turns | Before | 5 | 17.482 | 49.644 | 49.644 | 49.644 | 3 | 2 | 2 |
| Dagger turns | After | 5 | 16.691 | 24.067 | 24.067 | 24.067 | 3 | 1 | 0 |
| Sword turns | Before | 5 | 16.624 | 16.834 | 16.834 | 16.834 | 2 | 0 | 0 |
| Sword turns | After | 5 | 16.779 | 17.110 | 17.110 | 17.110 | 3 | 0 | 0 |
| Dagger ticks 9230 and 9250 | Before | 2 | 49.601 | 49.644 | 49.644 | 49.644 | 2 | 2 | 2 |
| Dagger ticks 9230 and 9250 | After | 2 | 16.316 | 24.067 | 24.067 | 24.067 | 1 | 1 | 0 |
| Direct melee | Before | 6 | 8.408 | 33.436 | 33.436 | 33.436 | 1 | 1 | 1 |
| Direct melee | After | 6 | 8.267 | 33.250 | 33.250 | 33.250 | 1 | 1 | 0 |
| Group moves | Before | 16 | 15.106 | 16.890 | 16.890 | 16.890 | 1 | 0 | 0 |
| Group moves | After | 16 | 12.273 | 16.328 | 16.328 | 16.328 | 0 | 0 | 0 |
| Door changes | Before | 12 | 16.464 | 17.232 | 17.232 | 17.232 | 4 | 0 | 0 |
| Door changes | After | 12 | 16.220 | 17.531 | 17.531 | 17.531 | 6 | 0 | 0 |

Extract the ZIP and open `Segments.csv` for individual trials, counts at both 60 Hz thresholds and the timing breakdown. To reproduce the summary, run `python3 segments.py /path/to/caves-of-ooo/Tools/FrameStudy` in the extracted folder. This export was rechecked against the downloaded bytes. The ZIP also contains a save comparison without IDs, camera and resident records, the ordered film traces, supplemental observations and test names. No save files or binaries are included.
