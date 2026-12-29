# Frame pacing in the Grovelands and Sodden

See the [follow-up measurements and Grovelands screenshots](Forest/README.md) for the five changes tested after this study.

Player movement was the biggest repeatable hitch. Each step repainted **2,000 cells** even when only a small part of the view changed. With the new renderer, the median step fell from **66.84 to 33.28 ms in rain** and from **66.72 to 32.38 ms at night**. A steady 60 FPS needs a frame every **16.67 ms**. The travel frames still miss that budget.

## What the player feels

The arrows run from the [Grovelands lighting build](https://github.com/stevenrichter16/caves_of_ooo/commit/3490f7292664c71cdf13044d9f3214b7ac678622) to the [optimized renderer](https://github.com/stevenrichter16/caves_of_ooo/commit/1023200e66b3207187c06b6254bb62d85c29cd14). Each column pools two complete standalone runs per build.

| Event | Frames per build | Median ms | 95th percentile ms | Over 16.67 ms |
| --- | ---: | ---: | ---: | ---: |
| Sodden in rain | 40 | 66.84 → 33.28 | 74.80 → 41.73 | 40 → 40 |
| Grovelands at night | 40 | 66.72 → 32.38 | 73.24 → 65.09 | 40 → 40 |
| Forced full repaint | 40 | 58.35 → 50.09 | 60.50 → 56.17 | 40 → 40 |
| First melee attack | 2 | 62.36 → 57.95 | 74.84 → 67.99 | 2 → 2 |
| Subsequent attacks | 10 | 14.68 → 14.41 | 16.16 → 16.38 | 0 → 0 |

These are the frames that actually advanced a turn, forced a repaint or invoked an attack. The two first attacks give only a rough indication of cold-start cost. The first attack call itself took 50.04 → 44.67 ms on the median. Repeating it took 0.57 → 0.81 ms. This includes game logic and synchronous effect setup. Their individual shares need separate timers.

| Whole sequence including time between inputs | Average FPS | 99th percentile ms |
| --- | ---: | ---: |
| Rain, stationary | 120.0 → 119.6 | 9.38 → 9.65 |
| Grovelands night, stationary | 119.8 → 119.5 | 9.41 → 9.50 |
| Sodden route | 90.7 → 106.9 | 73.05 → 39.19 |
| Grovelands route | 91.7 → 106.6 | 68.61 → 33.22 |
| Melee | 117.5 → 117.2 | 14.80 → 14.54 |

Each 5-second route contains just 20 movement inputs. Most frames fall between those inputs, so the FPS average hides the individual movement stalls. The 95th percentile of **step frames** is the better acceptance test for future travel work.

## Where the time went

| Median per step, in ms except cell counts | Sodden in rain | Grovelands at night |
| --- | ---: | ---: |
| World and HUD LateUpdate | 58.45 → 20.72 | 56.91 → 17.79 |
| Sight | 9.32 → 1.44 | 9.75 → 1.40 |
| Light map | 0.71 → 0.91 | 1.04 → 1.32 |
| Environment pass | 10.91 → 10.16 | 10.44 → 8.34 |
| Sidebar | 1.31 → 0.75 | 1.36 → 0.73 |
| Input including turns | 3.20 → 4.37 | 3.49 → 4.61 |
| Environment cells resolved | 2000.00 → 370.00 | 2000.00 → 341.50 |

Of 80 measured movement frames, **76 switched to incremental drawing**. Four retained full repaints. Every movement frame still took more than 16.67 ms. Input and light-map medians were slightly higher in the optimized runs. The input and turn code was unchanged. The recordings cannot isolate the cause of that difference.

The CPU intervals overlap. The original full pass spent 34.86 ms painting the base cells in rain and 33.40 ms at night. The incremental path uses a different cell loop. Its time is included in Zone, so a zero in BaseCells there does not indicate free work.

- [Movement](../../../Assets/Scripts/Presentation/Rendering/ZoneRenderer.FlatStep.cs) still recomputes sight and light. The renderer compares them with what it painted last, merges the changed cells with gameplay notifications, and refreshes animated owners and neighboring joins. Only eligible Grovelands and Sodden surfaces participate. It keeps full recovery for changed decks, stair transitions, wall edits, zone switches, and competing full requests.
- [Visibility](../../../Assets/Scripts/Gameplay/World/FieldOfView.cs) stops each shadowcasting octant at the far edge of the map. The original radius of 999 still governs distance and occlusion. An 80×25 zone does not need hundreds of extra rows of out-of-bounds checks.
- [Environment rendering](../../../Assets/Scripts/Presentation/Rendering/EnvironmentSpriteRenderer.cs) stages displaced foreground tiles in memory during paired full repaints and preserves them for overlay release. [Art selection](../../../Assets/Scripts/Presentation/Rendering/FlatPixelGreyboxCatalog.cs) shares eligible terrain catalogs within one paint. Cells still resolve their own materials and ownership.
- [Sidebar rendering](../../../Assets/Scripts/Presentation/Rendering/SidebarRenderer.cs) reuses its rectangular backing when only the text changes. Damage flashes can change the tint without rebuilding every tile. Explicit invalidation and changed bounds still rebuild it.

## Next work toward 16.67 ms

1. **Time individual steps of the environment pass.** Split the [incremental neighbor loop](../../../Assets/Scripts/Presentation/Rendering/EnvironmentSpriteRenderer.cs) into catalog resolution, joins and shadows, Unity tile writes, upper-floor updates and fog uploads. Neighbor cells can still repeat a long material search. Separate tint-only changes from geometry changes before expanding the neighbor set. Test water borders, trees, moving lamps and fog after every change.
2. **Reduce the remaining full redraws.** [Door state](../../../Assets/Scripts/Gameplay/World/DoorPart.cs) caused two full invalidations in the traced 20-step night route. Rebuild sight and light first, then track the door, its neighboring art, changed visibility and changed shadows. Keep the full pass until door, lock and memory comparisons agree. For unavoidable full refreshes, measure batching writes by layer and eliminate redundant empty-tile resets.
3. **Trace first-use combat costs separately.** Split [PerformMeleeAttack](../../../Assets/Scripts/Gameplay/Combat/CombatSystem.cs) around combat dispatch, start of visual playback, material creation and resource loading. Only prewarm confirmed one-time costs. Re-test with several attack families and a real player turn.
4. **Profile graphics hardware before changing the visuals.** [Rain](../../../Assets/Scripts/Presentation/Rendering/RegionalRain.cs) and [atmosphere](../../../Assets/Scripts/Presentation/Rendering/RegionalAtmosphere.cs) both revisit exposure when the world repaints. Check whether they can share a changed-cell mask. Inspect [weather mesh uploads](../../../Assets/Scripts/Presentation/Rendering/WeatherPixels.cs), [sky texture reads](../../../Assets/Resources/RegionalSky.shader) and the [footstep loop](../../../Assets/Resources/FoliageWind.shader) at several zoom levels in a GPU capture. The idle results on this Mac give no reason to reduce lighting, vegetation or animation quality.
5. **Measure other workloads.** Test busy settlement and dungeon travel, continuous movement, doorway combat, heavy particle scenes, and slower machines. [Actor rendering](../../../Assets/Scripts/Presentation/Rendering/AnimatedEntityRenderer.FlatPixel.cs) sometimes resolves the same asset once in ValidFlatOwner and again in its caller. Count those calls in a crowd before changing the asset and visibility checks.

## Verification and scope

- Unity 6000.3.4f1 standalone release player on Apple M5, Metal, 1920×1080 window, quality level 5, VSync 1, Flat16x24, seed 65. Runs were sequential. No screen recording during timing. Results are from this Mac and these two routes. The study measures wall time and selected CPU intervals. It does not isolate GPU duration or establish performance on phones.
- Each timed run completed all 40 movement inputs at the same positions and ticks, 20 forced repaints and six direct melee calls. A separate reference run found **zero mismatches on 40 steps** across 16–18 world tilemaps per step, or 1,408,000 tile positions. It checks visible asset identity, color and transform against a fresh full repaint of the current game state. Shader output and animated object transforms are outside that check. The comparison itself forced extra full redraws and was excluded from timings.
- Unity EditMode ran 2,053 targeted cases. **2,042 passed, 8 failed and 3 were inconclusive**. The same eight failures and three inconclusive outcomes reproduced on the original lighting revision. Six tests expect the old brine atlas, one expects the healthy frog art at low health, and one expects no Peat Works relief in Overworld.12.3.0. The three allocation tests could not detect their positive control. All new regression cases passed. The original assertions remain intact.
- [Download the raw timing CSVs and comparison log](samples.zip). [Reproduction steps, scenario definitions and counter guide](../../../Tools/FrameStudy/README.md).
