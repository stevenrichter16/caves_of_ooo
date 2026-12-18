# The Spread • worked fields

December 18, 2026. Desktop Unity player, 1440 by 900. The after pictures are captures of the foreground game in an isolated Mac verification profile. The player's save, release application and primary Unity session were not used.

## Same field before and after

![Pre-dawn field, old on the left and revised on the right](rows.png)

A controlled clock and approach put a traveler at (48,8) in Overworld.12.7.0, seed 65, tick 27120. The generated grazer, its meal and the other crop rows were already present in the old save. The camera was two zoom steps above normal. The same 2,255 survey records loaded before and after the art change. The artwork reuses the surface palette, dawn transition and tile animation machinery. The grass and soil variants depend only on position. The renderer never draws a grain head on a prepared bed or invents a harvest in an empty field.

![After two waits the grazer eats, then the traveler walks toward the stubble](graze.gif)

Both waits and the two steps are real turns. The nose and wheat move between turns. A wait can advance the grazer's meal. Animation alone cannot. After the second wait (48,5) was spent while (39,7) was intact. We checked the prepare-bed action on the cut row. Save and Continue after grazing matched all 2,255 survey records. The grazer remained fed. This compares the surveyed state, not every byte in a save.

![Standing wheat and the same bed after harvest](cut.png)

For the second patch we advanced the private clock to daytime and positioned the traveler at (39,8). Harvest gave one emberwheat sheaf. Approaching the wild sari-snake brought up the close silhouette and combat ended in a kill. The spent rows stayed cut after visiting (7,13), (7,10) and returning via controlled world map transitions. The other fields were viewed at normal zoom.

## After the grazer leaves

![Old planted row, empty prepared bed, planted bed and watered bed](bed.png)

The first view shows the problem. The spent row kept its high drawing layer when prepared and covered a newly planted seed with two yellow marks. The next three views show the fix on the same tile, (48,5). After Continue we prepared the ground, planted emberwheat and watered it from the flask. The seed is still visible on the darker wet soil. Only the prepared stubble draws at floor level. The standing and cut rows keep their original layers in the save. Compare `grainLook/planted` with `grainSeed/prepare`, `grainSeed/planted` and `grainSeed/wet`.

## Ground-level water

![The same pair of brine pools before and after connecting them](brine.png)

The brine comparison uses the same two physical sources at (34,13) and (34,14) from (35,13) with the same clock and camera. A wandering viper outside the crop differed between visits. Walking onto the first pool applied Briny, walking south kept the water beneath the traveler and leaving revealed the surface. Skimming with a dagger gave brine crust. Water and crust remain separate resources. The pool still had 90 units.

![The same field bog before and after, in daylight](bog.png)

In Overworld.7.10.0 the four tiles at (55–56,16–17) used to carry separate blue marks over exposed grass. They now form a single shallow bog. The two visits are ten ticks apart with the same camera. All four sources held 70 units. Movement, supply and access rules are unchanged.

![The traveler in brine at left and bog water at right](wade.png)

The two water types retain their own in-game responses. The actor stayed visible walking into each, with Briny on the left and Wet on the right. We walked out again in both cases. Screenshots are from the verification profiles `grainBack` and `grainFen`.

## Rendering cost

Matched private field walks at the pre-dawn light change follow, from `grainScout` and `grainLook`. Times measure the environment pass, not a whole game frame. Sample sizes are small. Compare the kind of work done, especially at the light transition, before comparing speed.

| Input | Old passes | New passes | Old / new tile writes per pass | Old / new mean ms |
|---|---|---|---|---|
| One second idle | 0 | 0 | 0 / 0 | — |
| Wait twice through grazing | 2 local | 1 full and 1 local | 502 / 3,131 | 1.03 / 3.50 |
| Walk north twice | 2 full | 2 full | 7,005 / 260 | 29.00 / 4.25 |
| Return from inventory | 1 full | 1 full | 7,005 / 6,977 | 29.69 / 6.16 |

The field now follows the surface light transition, which invalidated the palette on the pre-dawn wait. An isolated daytime wait touched 45 cells with 39 writes. The three-step brine crossing visited 2,000 cells each step with 254 writes per pass and no fog upload. Three world transitions uploaded fog three times. Returning from inventory still repaints the shared canvas. Idle samples had no environment paints, tile writes or fog uploads. The pre-existing ComputeBuffer warning on player exit appeared before and after. No long-session memory comparison was done.

The same camera in `grainLook` confirmed the grass, ripe row and grazer portraits through Look and Examine. The old save again matched all 2,255 surveyed records.

The temporary workspace is `SoddenShale20261217` in the local verification runs. Compare `grainScout`, `grainShow`, `grainMatch` and `grainBack`. Captures are cropped and nearest-neighbor enlarged where needed. The film uses game frames at 10 fps and holds briefly at the end. No save schema or farming rules changed in this patch.

## Checks and revisions

The first broad EditMode run (`grainWide`) recorded 1,306 passes, 13 failures and three inconclusive cases. The old checks expected the original turf or wheat sheet to be the final desktop tile. We still check the catalog’s original material selection and now check the new atlas, frame range, dimensions and collision separately. The game’s Examine path must show the same grass as the ground beneath a traveler or flowers. It first needs the exact visible floor to be authorized. A second issue was the brine test fixture relying on liquid definitions from a previous test. It now loads and restores the shipped definitions. A Sodden-specific copse rule is kept outside the shared material check.

`fieldFocus` passed 316 of 318. `fieldGreen` passed all 287 selected cases after initializing the liquid definitions. It reran all 13 original failures. Counting the latest result by full case name across these three runs gives 1,331 distinct passes, zero unresolved failures and three inconclusive allocation cases. The counter missed its positive control. This is not a rerun of the entire broad suite at the last revision.

After the planting fix, `fieldBedGreen` passed all 411 focused checks, including the prepared, planted and watered bed, with no skips. Counting the latest result for each distinct test across the four runs gives 1,384 passes and the same three inconclusive allocation checks.
