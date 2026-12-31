# Evidence and next checks

[Direction](../README.md) · [Illustrated guide](../The-Beating.pdf) · [Earlier campaign and tests](../../README.md) · [Return points](../Recovery.md)

The hood, nearby threats, next traversable cell and real cut are the first recognition test. All game images and measurements here predate this proposal. The review used earlier Unity captures, inventories, logs and test results. **No Unity session, fresh gameplay test or benchmark of the proposals took place during this study.** The paintings are separate in [the concept archive](../Concepts.md).

## Performance first

**The current evidence does not meet a consistent 60 FPS target.** Reanalysis of the same eight routes rejected mismatched data by hardware, display mode, visibility, camera, tick and position trace. The three accepted recordings below were collected without video export. Each used full visibility, seed 65, Unity 6000.3.4f1 standalone, Apple M5 Metal, 1920×1080, quality 5, automatic Flat16×24 camera 14.3438, normal display sync. B41e uses P41Pace1 and P41Pace2. B44a is one archived experiment, P44aPace1. It has no repeat trial and may predate the last edits included in the saved checkpoint. Avoid attributing an exact speedup to the patch.

[System and starting cameras](System.txt) · [Per-route and combined results](Timings.tsv) · [Individual movement frames](Movement.tsv) · [Eight route scripts](../../../../../Tools/FrameStudy/Beating/timing.tsv) · [FrameStudy](../../../../../Tools/FrameStudy/README.md)

| Trial and phase | Frames | Median ms | p95 ms | p99 ms | Worst ms | >16.67 ms | >33.33 ms |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| B41e cold | 16 | 132.584 | 207.880 | 207.880 | 207.880 | 16 | 16 |
| B41e idle | 5,752 | 8.330 | 8.872 | 9.371 | 26.174 | 6 | 0 |
| B41e whole walks | 8,884 | 8.333 | 9.327 | 24.604 | 45.322 | 247 | 6 |
| B41e movement | 312 | 21.351 | 28.691 | 38.020 | 45.322 | 244 | 6 |
| B44a cold | 8 | 125.419 | 189.792 | 189.792 | 189.792 | 8 | 8 |
| B44a idle | 2,881 | 8.332 | 8.737 | 9.152 | 16.745 | 2 | 0 |
| B44a whole walks | 4,547 | 8.333 | 9.181 | 16.729 | 43.487 | 54 | 1 |
| B44a movement | 156 | 16.048 | 25.089 | 28.203 | 43.487 | 50 | 1 |

Cold is the first entry frame before idle. Movement is a subset of the whole walk, selected on change of position or level. Pool the frames before calculating percentiles. Profile sections may be nested. Adding their times can overstate cost. Fourteen of the sixteen baseline first steps were late, but so were 230 of the other 296 steps. Preparing the first input alone cannot fix the walk.

### Work order after resumption

1. **Reproduce the new failure.** The recorded `shelf44a.xml` run matched 1,755 cases, with 1,745 passes, 7 failures, 3 inconclusive and zero skips. Six `StumpBrineSubmittedMarksRemainAuthoritative` failures and three inconclusive allocation controls match the earlier B0 report. The additional failure is [RenewedBrineRequiresTheSameStockTheSameVisibleSourceAndNoOtherCue, line 49](https://github.com/stevenrichter16/caves_of_ooo/blob/ecee28e29703981ab69dfd900228e3bb8a071260/Assets/Tests/EditMode/Presentation/Rendering/FlatPixelBeatingMaterialsTests.Reuse.cs#L49). The initial `PlainBrine` query returned false. Compare the fixture with a naturally generated, seeded pool before changing any predicate. Retain guards for owner, visibility, occupied cell, temperature, cue, source and stock. A missing proof of reuse must fall back to drawing the real state.
2. **Reproduce the expensive steps.** At Dune (45,21), tick 3020, the three logged times were 45.322, 39.213 and 43.487 ms. Input took about 28 ms each time. Compare a genuinely cold first command with the same command after idle and after a different first route. At Lens (40,12), tick 9130, the values were 41.498, 38.020 and 25.486 ms. Also trace (51,12) at 9020. Isolate turn work, visibility, material submission, air, light, display wait and GPU time. Do not presume a cause from a single counter.
3. **Check repeated pressure.** B44a still missed 11/17 rainy Wind steps, 9/16 busy steps and 9/18 Lens steps. Compare the quiet pan and the clear Ruin walk, 0/17 late in the one trial. Profile the [pressure routes](../../../../../Tools/FrameStudy/Beating/pressure.tsv), [paused action routes](https://github.com/stevenrichter16/caves_of_ooo/blob/ecee28e29703981ab69dfd900228e3bb8a071260/Tools/FrameStudy/Beating/turns.tsv) and actual transitions. Log waits and stationary actions separately. Check mining at 3030 and 9070 for unnecessary full redraws, the first strike, level changes and changes of light. Inspect [input](../../../../../Assets/Scripts/Presentation/Input/InputHandler.cs) and [incremental painting](../../../../../Assets/Scripts/Presentation/Rendering/ZoneRenderer.FlatStep.cs) together.
4. **Establish pixel equivalence.** The separate archived Paint44a check compared 156 forced repaints, 5,162,000 tilemap submissions and 479,232,000 fog-mask bytes without mismatches. This checks submission consistency in full visibility. It cannot establish final shader pixels, correct hidden state or reuse on every intended branch. Inspect matching screenshots and isolate the allocation and disposal of any buffers across entry and unload.
5. **Prove pace.** Use the same committed probe in both verification builds. Archive the two exact source revisions. Alternate cold launches across at least three paired runs at full quality. Compare display sync with display sync and uncapped with uncapped. Disable capture, background build, transfer and export work. Reject trace mismatches and mixed visibility. Report every phase and misses per run, including worst outliers. The goal stays at 16.67 ms per gameplay frame, including movement. A fast idle median, 60 Hz export or a favorable mean cannot certify it. Treat any reproducible new miss or visible compromise as grounds to rework the candidate.

**Test selection.** Recount the actual cases matched by [the existing filter](../../../../../Tools/FrameStudy/Beating/tests.txt). Explicitly include `BeatingComposition*`, `FlatPixelBeating*`, `BeatingPolishTests`, oasis and memory checks, `PorticoTests`, `WaystationTests`, `DunePassTests`, `SaltShelfTests`, `FirebreakTests` and `StrandlineTests`. For wear or water add the `FlatPixelSoddenTravelTests` crossings and outer flats, `SandPrintTests`, `DesertBloomTests`, `ScouredCampTests` and `BrineRimStockTests`. Try prints on generated sand too. Verify the shared material users independently. Distinguish pre-existing failures, new failures, inconclusive controls and skips.

## Captures

**Design views.** These are original 1920×1080 Unity screenshots at normal zoom with the HUD and full visibility on seed 65. B0 is the original overhaul baseline. B39b is the later region survey, before the ledge and pursuit corrections. The B0 and B39b marks matched at the same world and local addresses, camera, season, rain, level, visible count and tick. [Capture marks](Marks.tsv) · [PNG checksums](Images.tsv)

| Light and place | Earlier Unity baseline | Later Unity survey |
| --- | --- | --- |
| Height · 19,14 · (46,21) · t3010 | [![Dune before](../References/before-close.png)](../References/before-close.png) | [![Dune later](../References/close.png)](../References/close.png) |
| Night · 16,14 · (39,12) · t9010 | [![Brine before](../References/before-night.png)](../References/before-night.png) | [![Brine later](../References/night.png)](../References/night.png) |
| Rain · 17,14 · (30,20) · t2010 | [![Wind before](../References/before-storm.png)](../References/before-storm.png) | [![Wind later](../References/storm.png)](../References/storm.png) |

**Videos.** The separate gameplay download contains twelve actual before-and-after pairs, two individual detail clips, the six PNGs above, per-frame traces and a [file index](Gameplay.tsv). B0 is paired with the named milestone for each shot. The recordings are individual takes with game sound. The 3,695 frame rows on each side match byte for byte within each pair. They record input, board address, position, level, tick, season, weather, camera, screen, shade and overhead flags. They cannot establish every hidden variable or pixel. The fire traces also match. All 26 movies passed a complete video and audio decode. Each video frame count matches its trace. The ZIP passed integrity and per-file digest checks.

| Walk | Milestone | Frames per take | What to compare |
| --- | --- | ---: | --- |
| Ruin Field, day | B32b | 228 | Explicit wall damage, rubble and crossing. |
| Caravan Road, climb / rain / water | B37e | 332 / 326 / 552 | Cover at both sides of the red sail, cistern use and ration. |
| Dune Belt, day | B19 | 320 | Ascent, controlled damage and removal of the cloth. |
| Salt Pan, day | B20d | 260 | Existing impression during the crossing. |
| Wind Barrens, night combat | B41e | 452 | Staged ignition, actual fight and pursuit up the stair. |
| Brine Lens, night / High Sun | B22c / B20d | 241 / 178 | Wet boots and the real scrape with a staged tool. |
| Three oases, west / east / south | B15j / B22d / B22d | 264 / 264 / 278 | Crescent in daylight, fork at night, southern shallows in rain. |

The combat pair and B43 detail are fully revealed. The other archived films use ordinary sight. The individual details are B20e night contact at 24 Hz and the B43 bank at 60 Hz. The pairs are 24 Hz. Offline playback rate has no bearing on the performance table.

**Next time.** Keep `COO_DESIGN=1` active before initial spawn in the [disposable verification player](../../../../../Tools/FrameStudy/Beating/BeatingRun.cs). Use a real route table. Check `design.txt`, 2,000 visible ground cells, actual upper cells and the initial frame, including timing runs. Use `COO_ATLAS=1` only for an additional survey view. Label development views. Keep these switches out of ordinary play and personal saves. Announce any dedicated ordinary-sight replay in advance and keep it out of full-visibility comparisons.

## What changed after critique

Three specialist agent reviews covered composition, native pixel readability and motion. They had project context. The material included unlabeled selections, sampled video, sound on selected clips and specific frame comparisons. The second read of the revised paintings was informed by the first. There was no new blind human playtest. The decisions below are self-review and informed critique, awaiting live validation and the project owner’s judgment.

- **Threat first.** Two reviewers missed the animal behind the lip in the [twin approach](../References/w00s14.png), near screen pixel (346,744). Compare the clearer figure at the upper left of [17,14](../References/w17s14.png). They are different surroundings. Verify the current level, occupied cell, disclosure and painter order before changing contrast. Keep the existing [pursuit correction](../../Study/climb40.png) and [ledge correction](../../Study/ledges39c.png) as controls.
- **Cover.** One viewer wanted to stop by the vessel at about four seconds. The back row looked exposed several seconds later. The B37e trace shows shade and overhead protection on both f96 and f163. The raised front hem in the revised painting opens the view. Recheck it with an actor on each edge.
- **Interaction cue.** In B43 a mint line appears across the hood on f99 and disappears on f100. Reproduce the moving overlap before testing a small body cutout in the [outline shader](../../../../../Assets/Resources/NearbyOutline.shader). Keep the intended low edge visible beside the feet. Do not remove the cue globally.
- **Water.** A reviewer heard the entry but found the traveler floating after the ring faded in B20e. The matched f80 in B22c has the water across the soles. Preserve this later correction. Inspect the new reflection over the contact, through exit and after depletion.
- **Combat.** At 24 Hz the B41e health count and log update at f166. The fist reaches f172 and the returning bite f179, about 0.54 s after the count. Preserve the actual turn, existing player art, timings and truthful health display. Check visual contact under the proposed glare and gust.
- **Wonder.** The wide split impression was the strongest read. The revised Road and Dune restored the cloth as a focus. The new Lens removed the apparent crossing. The new Oasis dropped a misleading gold disk. The ruin rings still look actionable, the lower stair at the Lens needs light and the Barrens recess can read as a tunnel. These remain explicit rejection tests.

## How the region was measured

The [folded daylight](../../Study/Region39.png) and [rain](../../Study/Region777.png) views show 107 addresses each. The eastern half sits above the western half for reading. Calculations used the unfolded maps. The [existing assembly tool](../../../../../Tools/FrameStudy/Beating/region.py) takes the 1280×600 playable crop at (90,159) from each full-visibility survey at zoom 28.6875, then reduces it to 320×150 at scale four. The whole map starts at world (0,12).

**Repeated basins.** Use the earlier B0 generator inventories for seeds 65 and 777. On every Brine Lens address, group ground cells containing `BrinePool` by four-way adjacency. Keep the three largest connected groups and calculate each unweighted mean cell position. The size columns in [Pools.tsv](Pools.tsv) are in descending order. Centers are ordered left to right. In all 24 samples, the middle center had a larger local y than either outer center. These are the same twelve addresses observed twice. The test describes the repeated underlying layout, without claiming every seed or saved modification behaves this way.

**Edge contrast.** For each actual horizontal and vertical neighbor pair, take the inside two cells along both edges. At the reduced size these strips are eight pixels wide or twelve pixels high. At each position along the boundary take the per-channel median across each strip. Project the difference onto encoded RGB weights 0.2126, 0.7152 and 0.0722. Take the absolute value, then the median along that boundary. [Edges.tsv](Edges.tsv) stores that result to one decimal place on a 0–255 scale. The final column restricts the same calculation to the three-cell lane of the five seed 65 crossings, projected onto both surveys. A dash marks edges outside that route. The table’s edge order follows the map grid.

| Survey | Salt to another formation, 59 edges | Other different formations, 79 edges |
| --- | ---: | ---: |
| Seed 65, t3010, day | 36.9 | 9.6 |
| Seed 777, t3010, rain | 32.6 | 7.2 |

The group summary is the median of those rounded edge values. Exclude same-formation pairs and headers marked `other`. A surface lair may retain a formation header. Occupants, shadows and weather remain visible. These are displayed brightness differences, with both seed and weather changing between surveys. They rank which seams to inspect. They are neither a target color nor evidence that rain caused the difference. Check the real transition in motion before smoothing it. Preserve the sudden scale and brilliance of the pan.
