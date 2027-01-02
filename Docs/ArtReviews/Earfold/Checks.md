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
