# Grovelands old growth and the 60 FPS target

Start with [Paths through the wood](Region/README.md) for the current Grovelands layout, trail comparisons, one-step outline and frame timings. The [bank and clearing study](Banks/README.md) records the earlier landing and giant-tree work across 43 chunks.

![The player between two old-growth trunks in the Grovelands](Grovelands-Day.png)

[Full-resolution daylight](Grovelands-Day.png) · [Same clearing at night](Grovelands-Night.png) · [Raw frame samples and comparison counts](samples.zip) · [Reproduction steps](../../../../Tools/FrameStudy/README.md)

Four hand-authored procedural trunk designs rise 32 tile heights above the forest floor. Roots, hollows, bracket fungi and trailing greenery keep the 16-pixel world scale. Each candidate draws from its world seed and coordinates, giving roughly one giant per six eligible trees. Cutting down a tree leaves the other rolls alone. Set `TreesPerElder` in [PeatWorksRelief.Elders.cs](../../../../Assets/Scripts/Presentation/Rendering/PeatWorksRelief.Elders.cs) to tune density.

Only a disclosed, non-fruiting woodland tree on the Grovelands surface qualifies. The trunk sits behind objects, hazard markers and actors. Its center foot retains the existing foreground square. The whole image follows visibility at the root. Collision, sight, harvest rules and save data stay unchanged. Both captures use the existing player at (35,13) in Overworld.6.5.0, seed 65. The logs in the HUD reflect the preceding trial actions.

## Frame pacing

Two independent launches per build on an Apple M5 running Unity 6000.3.4f1, standalone Metal, 1920×1080, Flat16x24, quality 5, VSync 1. Compare the [previous rendering build](https://github.com/stevenrichter16/caves_of_ooo/commit/30d6313a67c7a221b4adbc8853ad7e991f031b5f) with the [forest build](https://github.com/stevenrichter16/caves_of_ooo/commit/230857ccacf2c2f65ed2d01a091a1ed8a5e2a791). Both use the same timers on the paired phases. Frame times include presentation waits. This screen often presents near 8.33, 16.67, 25 or 33.33 ms. Small differences near the budget can change the number of misses. Results from one machine do not establish performance on slower devices.

Movement still misses 60 FPS. The rainy shore and Grovelands routes average 110.0 and 111.5 FPS overall because most frames occur between inputs. Of 80 actual movement frames, 78 exceeded 16.67 ms. On the night route, full world redraws fell from four to zero. All 24 door toggles now use incremental painting.

| Action | Frames per build | Median ms | p95 ms | Over budget |
| --- | ---: | ---: | ---: | ---: |
| Rainy shore step | 40 | 33.00 → 25.01 | 41.92 → 33.49 | 40 → 40 |
| Grovelands night step | 40 | 33.12 → 24.91 | 66.67 → 30.55 | 40 → 38 |
| Door toggle | 24 | 58.31 → 16.68 | 61.25 → 22.41 | 24 → 13 |
| Eight creatures moving together | 32 | 16.62 → 12.84 | 17.36 → 16.98 | 14 → 5 |
| Forced full redraw | 40 | 49.65 → 42.60 | 56.03 → 50.17 | 40 → 40 |
| First direct melee command | 2 | 44.40 → 40.28 | 47.71 → 41.63 | 2 → 2 |
| Following direct melee commands | 10 | 8.19 → 10.38 | 15.14 → 13.95 | 0 → 0 |


The first direct attack still exceeds the frame budget. With only two first attacks per build, treat the change as directional. The median of the ten subsequent attacks per build rose while their p95 fell. See the raw timings before drawing conclusions about that difference. A direct attack omits ordinary turn processing.

The added input-driven test equipped the actual starter dagger and a longsword. Each weapon registered ten player strikes, ten matching poses and ten paid turns across two launches. Equipment setup failed during the earlier probe, so these are forest-build measurements only.

| Keyboard attack | Median ms | p95 ms | Full redraws |
| --- | ---: | ---: | ---: |
| Dagger | 16.70 | 55.45 | 4 of 10 |
| Longsword | 16.57 | 16.85 | 0 of 10 |


The second and fourth dagger inputs in both trials coincided with 2,000-cell repaints. Trace the invalidation source at ticks 9230 and 9250 before changing combat. The comparison alone cannot attribute those hitches to the weapon.

## Additional travel checks

| Forest build | Steps | Median step ms | p95 step ms |
| --- | ---: | ---: | ---: |
| Morrowfast | 32 | 49.65 | 74.52 |
| Gleaners Cellar | 32 | 24.75 | 33.70 |


These are separate input-driven routes outside the selective wilderness movement path. Each launch follows four cells east and back twice, without removing nearby owners. Morrowfast starts at (38,9) and the cellar at (38,13). All 64 steps triggered full redraws. Morrowfast alone spent a median 29.82 ms on material resolution per step. Its multi-cell buildings and room cutaways need their own invalidation tests before enabling selective updates there.

## What changed

| Median CPU time per step in ms | Rainy shore | Grovelands night |
| --- | ---: | ---: |
| World renderer including UI | 19.77 → 15.02 | 18.36 → 12.38 |
| Material resolution across passes | 8.82 → 5.68 | 7.71 → 3.99 |
| Environment cell painting | 8.03 → 4.95 | 7.39 → 4.48 |
| Light map | 0.94 → 0.07 | 1.28 → 0.26 |
| Sight | 1.35 → 1.11 | 1.45 → 0.99 |
| Fog | 0.83 → 0.97 | 0.90 → 0.96 |
| Rain | 0.99 → 1.11 | 0.00 → 0.00 |
| Atmosphere | 0.42 → 0.45 | 0.96 → 0.92 |


The timers overlap. Adding them would double-count work.

1. **Terrain and lighting.** Tint-only changes can repaint their own cell. Geometry, ownership and sight changes still refresh joins. Plain grass can bypass unrelated catalogs after native validation. Light sources and inventory owners retain the zone's exact blend order, including after removal and save reindexing.
2. **Doors.** A tracked door change recomputes sight and lighting, then checks door positions and changed cells. Layout changes and unrelated invalidations still request a full repaint.
3. **Melee.** The renderer builds one stance strip on demand. Desktop Mono prepares selected methods gradually after startup. CPU access to 97 small creature sheets costs at most 98 KiB of pixel data for the full set. Median sprite sampling on the first direct command changed from 2.42 → 0.07 ms and swing startup from 6.00 → 2.19 ms.
4. **Weather.** Rain and atmosphere project shelter from visible fixtures. Rain bounds the potential drops while retaining tails that enter sight. Point-filtered masks avoid redundant reads. The grove keeps its bilinear blend, lighting, animation rate and particle density.
5. **Actors.** The renderer validates the graph once per scan, reuses the current cell and asset, and skips unchanged transform and sprite writes. With 33 active views and eight moving together, median actor update time changed from 0.27 → 0.20 ms.

| Stationary scene | Whole-phase FPS | Median GPU ms |
| --- | ---: | ---: |
| Rain | 119.50 → 119.76 | 3.59 → 3.52 |
| Grovelands night | 119.51 → 119.00 | 2.99 → 3.05 |
| 33 active views | 119.50 → 117.76 | 3.03 → 3.10 |


Unity reports GPU timings with a delay. Only positive, fresh stationary samples are included. The GPU differences are small. No per-shader speedup can be inferred here. The main remaining costs are CPU material resolution, input and world turns, and full redraws.

## Verification

The comparison player checked 68 events and 2,580,000 tilemap cell positions against a forced full redraw with zero mismatches in submitted tile or sprite identity, per-cell color and transforms. This checks the map, including the new tree layer. It does not compare every shader pixel, actor pose or HUD frame. The separate timing runs keep consecutive incremental updates intact.

Focused Unity EditMode run with 1258 passed, 0 failed and 1 skipped. The allocation control skipped because this runtime did not register a known allocation. All 18 failures from the initial run also reproduced on the previous build. The door fixture now isolates the current drama session. Movement checks use the existing 120 ms stride and 1/64 unit snapping.
