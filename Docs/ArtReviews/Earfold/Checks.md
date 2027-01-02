# Earfold checks

Examined the game content at `50bb66d0741e05a248878528cf4325f0a2154db1` on Apple M5, Unity 6000.3.4f1, Metal, with a disposable project and isolated saves. The design source was `1a0f43e671e3ec442062b8492e19268c4c58826e`. The player's later instruction to use Unity and Unity MCP superseded the no-editor note in the design. Checked the editor connection and project identity against the isolated project. Standalone play and EditMode were run separately. No editor or study controller was added to the game.

## World

The census compared 129 deterministic seeds, 1 through 127 plus 234 and 777. Seed zero chooses its own seed and was excluded from the paired census. The source build and current build matched on 8,630 other points of interest and atlas records by coordinates, name, type, profile, layout and prominence. The 30 Fruiting Wall samples on seeds 65, 42 and 777 also matched on rise and stair count. Each new world placed Earfold once. No recorded perturbation to another site. This comparison does not attempt to equate every random object on every floor.

The hand-authored probe checks the complete cast and both bends on 65, 42 and 777. On 65 the separate dry flood from (40,12) reached 1,608 free dry tiles with the eleven residents in place, leaving no isolated walkable square. Both main walks fit a moving three by three square. Several small pockets off those walks admit a walker through a narrower neck. These include the bench end, where widening it would interfere with the empty mat. The zone edges are separate from the two openings in the shelf.

The [game tests](../../../Assets/Tests/EditMode/Gameplay/World/EarfoldTests.cs) also check profile, coordinate and depth rejection, adjacent floor access, stable IDs, death, departure, elapsed time, cold reload, attempted eviction, preservation of old camps and ledges, work suppression and crop continuity. For the long ledge, use the western pair at (0,7) and (0,6), seed 65. The occupied stair check includes (6,1), seed 42 and the original (7,5) as legacy ground. Separate compatibility runs wrote actual saves on the design commit for a visited ledge, a planted merchant camp and an unvisited site. Read all three with this build. Compared IDs and blueprints in the loaded zone and checked the map and floor again at (7,5).

## Art and lighting

Run `node Tools/Earfold/render.mjs --check`. The deterministic sheet contains 856 slices including the eleven bodies and 255 shadow configurations. There are 190 back crests. Reject a disconnected wall, bright lip in open ground or an enclosed hole in an intact crown. The last test caught three small holes at the west mat, sleeping bay and south turn. A punctured copy of the art also failed the check.

The [render cases](../../../Assets/Tests/EditMode/Presentation/Rendering/FlatPixelSoddenTravelTests.Earfold.cs) cover every owner, body, spring depletion, removal, visibility, shadows, zone changes, partial paint, sun transitions and twenty-one light settings. The same visible gill produces both the light under a cap and the light on a passing actor. The light lookup is local to the built village. A step onto an overhang, a carried or dropped object, a live spring or another occupant still takes the ordinary paint path.

## EditMode

Across the broad run and a targeted replay, 2,279 of 2,282 distinct cases passed, three were inconclusive, none were skipped and no failures remain. The [test counts](Checks.tsv) count a repeated case once, using its replay result. The first run passed 2,277. Its two failures were Morrowfast source comparisons for Farra and Edden. The isolated player checkout had omitted the original ArtSource PNGs. Restored them from Git and checked their hashes against intake. All three Morrowfast derived actor cases passed on replay. Three existing Sodden allocation tests at (15,7), (16,7) and (17,7) could not detect the test allocation itself in Unity. Their memory budget remains unverified.

Of the above total, 2,266 passed cases belong to repository fixtures, including all 25 new Earfold cases. The other thirteen are verification-only cases. Three load old saves. One compares worlds. Nine rerun the underlying existing Fruiting Wall checks in the temporary census fixture. No result here certifies unselected EditMode or PlayMode suites.

## Walking and relighting

These are standalone timings on the M5 at 1920×1080 and 120 Hz with vertical sync. Two fresh launches per revision, eight routes per launch, 28 movements per route. The control for performance is an earlier **working Earfold**, before the village-specific changes to the light pass and simple moss inspection. There was no village here at design intake. The final revision also includes two native art refinements since the intermediate build. See [individual and pooled results](Walks.tsv). Units are milliseconds. Percentiles use nearest rank. The median of a pair is their midpoint.

Each run checked the seed, route, start camera and weather against the control, plus every accepted step, coordinate, elevation and tick. The timed CSV only supplies the camera at the start of each route. A separate deterministic playback checks its movement frame by frame. The same probe hash was used throughout (`3ba5c7a4b909dd79115b8424883b773e8d53c8567161cb3c7f7376f07de749f7`). Camera size 14.3438, Flat16x24, HUD and ordinary sight. Each player ran alone. Excluded all movie, pixel comparison and forced-paint work from the frame totals.

Entry counts the first presented study frame in each fresh player, before the idle warm-up. It excludes the launch to the game picker. Later route changes are internal reframes. A movement frame is the first frame with the new cell and turn. Idle, total walk, movement frames and the three light changes on each dusk walk are shown separately. Movement and light samples are subsets of the walk.

[Forced redraws](Repaint.tsv) agreed across 5,544,000 tile comparisons on 224 moves. A separate Metal check compared the cached result to the forced result at 160 time boundaries and 240 samples along the route. Across 829,440,000 pixel pairs there were no changed or unstable pixels. Each sample also checked the map layers and fog. This establishes equivalence to that revision's full repaint at those samples. The visual and collision checks above are independent.

| Revision | Phase | Frames | Median | p95 | p99 | Worst | Over 16.67 | Over 33.33 |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 60eb9ac26 | First entry | 2 | 340.735 | 357.811 | 357.811 | 357.811 | 2 | 2 |
| 50bb66d07 | First entry | 2 | 324.908 | 325.038 | 325.038 | 325.038 | 2 | 2 |
| 60eb9ac26 | Idle | 5764 | 8.328 | 9.023 | 9.379 | 16.871 | 1 | 0 |
| 50bb66d07 | Idle | 5761 | 8.328 | 9.085 | 9.425 | 14.364 | 0 | 0 |
| 60eb9ac26 | Whole walk | 12375 | 8.333 | 9.428 | 22.252 | 75.249 | 294 | 8 |
| 50bb66d07 | Whole walk | 12394 | 8.335 | 9.521 | 21.779 | 44.230 | 277 | 1 |
| 60eb9ac26 | Movement | 448 | 16.779 | 24.864 | 74.795 | 75.249 | 293 | 8 |
| 50bb66d07 | Movement | 448 | 16.775 | 23.297 | 25.235 | 44.230 | 275 | 1 |
| 60eb9ac26 | Dusk thresholds | 6 | 74.890 | 75.249 | 75.249 | 75.249 | 6 | 6 |
| 50bb66d07 | Dusk thresholds | 6 | 21.828 | 22.685 | 22.685 | 22.685 | 5 | 0 |

[The camera comparison](Camera.tsv) matched at all 5,440 frames. The two players agreed on all 224 movements, positions, levels, ticks, weather, viewport sizes, world camera coordinates and zoom values in that separate replay.

The big change was the tail of the distribution. At ticks 6055, 6155 and 6255 on the rainy apron the old player repainted all 2,000 cells. The new pass changed light on the cached surface and all six replays were under 23 ms. The median step was essentially unchanged. The 44.23 ms outlier was the first movement at (74,11), tick 3020. Its turn processing alone took 10.84 ms, with 7.15 ms measured inside the zone renderer. The first trip onto the seep at (8,19), tick 9270 also reached 33.13 ms. The repeat launch peaked at 30.31 ms.

**Still short of a locked 60 fps.** The 16.67 ms threshold falls very close to two display refreshes. Count all misses, even narrow ones. An intermediate revision at `a18d43e1d` recorded only 142 misses in 448 steps. The final art-only changes were followed by 275. Launch variability is large. These data support a reduction in large stalls. They are weak evidence for a change in the median. Neither the frame rate of the movie nor this test on one Mac predicts performance on a different device.

The console still reports the out-of-bounds legacy sprite rectangle on `sinkhole-lip.png` during import. It is also present on the design source. Some private players emitted a ComputeBuffer disposal warning at process exit. The same message appears in pre-village play studies. The resource owner behind that message has not been isolated.
