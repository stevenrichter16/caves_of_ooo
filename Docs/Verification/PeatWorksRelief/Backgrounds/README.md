# Ground behind the Sodden sprites

17 December 2026 · Mac player · 1440 × 900

The thin openings around the vine wall were transparent. In a cell with no separate floor, the renderer showed the legacy character background through them. Under normal light a vine's dark green became nearly black. A solid edge sharing a pool could also prevent selection of a floor while leaving its hazard mark. Removing black from the artwork would have missed both problems.

## The player's view

Spivenor, the same private save at (40,12), tick 10160. Both frames use the level shorelines from 74b50fdab. Compare the ends of the two vertical vines against the tree, the ground below the rim, and the two blue mire marks. The dark blue area on the left is fog.

![Ground behind the western vine wall and the stone lip](RimAndVines.png)

The inside of the bend now shows turf. The empty L above the boardwalk uses the neighboring marsh palette without adding flowers or harvestable grass. The gaps at the bottom remain out of sight.

![Vine corners and the clearing above the boardwalk](LowerCorner.png)

## Other places

Greatdew on the causeway at (37,3). The left frame predates the shoreline change as well. Both opening surveys contain the same 262 object records.

![The flowering plant on the causeway](Greatdew.png)

Frost vents beside the player in the fourth cave at (54,19). The vent positions and the terrain below them match. Wandering creatures can differ across replays.

![Three frost vents in the limestone](FrostVents.png)

## Rendering rules

- The visible, unskinned background in the upgraded areas takes its material from the local palette. The marsh uses bare turf, the boatyard uses packed earth, and caves use muted stone. A physical floor, water, or a chosen custom color still wins. Ordinary wall and grass character colors are recognized using the existing appearance checks.
- Ground selection stays separate from the sprite, independent hazard marks, collisions, liquid supply and fog memory. A charged cave tile keeps a distinct, quieter backing beneath its mark. A test caught the first pass painting it like an ordinary floor.
- A large shared surface refresh keeps a previous background only while the same map and tile are active and the displaced base and tint are unchanged. The environment pass still checks actual light, transform, foreground, cover and visibility. Changed base colors replace the old restoration record. No new per-frame scan, texture, world entity or save field.

## Checks

The atlas audit ran the actual painters before texture upload. It checked 7,557 nonempty 16 × 24 frames, including 4,879 day and night surface frames, 100 actor poses, 570 sandstone, 760 limestone, 568 shale and 680 pool frames. None contained a pixel with alpha at least 240 and all RGB channels at most 10. This checks for baked-in black. Screen captures and the ground layer tests are needed to catch compositing errors.

The generated-zone check examined 15,951 cells with an overlay or decoration in 19 layouts. It covered 104 named top objects and cells with decoration alone. It checked for missing tiles, the legacy glyph backing and nearly black tints. The sample includes the seven upgraded landmark or town layouts, six ordinary Sodden formations and six underground levels. It does not exercise every world seed, lighting combination or player modification.

The Mac runs used the isolated Eastbank Glass profile. At normal zoom the central 1,040 × 600 area in Spivenor went from 7,803 to zero pixels with all channels at most 10. The initial full terrain surveys matched. After walking east, opening and closing the pack, striking a tree and stepping through, Continue restored (53,11) at tick 10490 and all 505 visible records, ignoring enumeration order. In the reeds a strike put the vine wall at 12/14 HP. A nearby bandfrog attacked and the player hit it in return. The player stepped onto and off a frost vent, struck a shale wall (39/40 HP) and returned from menus. The 14 launches covered 13 distinct locations in world 2. The additional visits included Peat Works, Cutbank Crossing, the shelter, Sumphold, the oil cut, flooded woodland, Quiet’s Door and sandstone. All 63 sampled world views had zero near-black pixels in that central region. This is a diagnostic for these views only. It excludes HUD, outer edges and open menus. It does not prohibit dark outlines or unexplored fog.

## Work per redraw

The private Mac build succeeded with four warnings. Single runs on this Mac. The counters cover the environment renderer, excluding other game and frame costs. Creature movements and the number of cells refreshed varied slightly.

| Action | Prior build | First ground fix | Final ground fix |
| --- | --- | --- | --- |
| Eleven steps, writes per pass | 5,332 | 5,334 | 5,328 |
| Eleven steps, mean ms | 14.27 | 15.64 | 14.93 |
| Five strikes, writes per pass | 152 | 463 | 132 |
| Five strikes, mean ms | 13.48 | 13.98 | 17.67 |

The first ground fix briefly repainted the old background on every dirty vine cell. A controlled unchanged run of 36 walls required 144 counted writes and now stays within 36. The active set averaged 593 cells per strike in the prior build, 594 during the first fix and 611 in the final run. The five strikes in the final build reused 4,376 layer entries with zero fog uploads. Across 17 sampled idle intervals in 13 launches, 1,605 Unity frames had zero environment passes and zero fog uploads. Pack return still performs a full refresh. Fewer writes did not demonstrate a faster frame. The existing ComputeBuffer disposal warning persists on Mac player shutdown.

The first background checks failed in 14 cases, including one empty location fixture which was corrected to use a generated map. The first broad pass caught the charged sandstone issue. The final run in `backdrop-final.xml` recorded 1,176 passes, zero failures, three inconclusive results and one skip. The four unresolved checks depend on an allocation counter that missed a known allocation. The total includes six one-off texture checks from the isolated copy. The 31 permanent background checks passed.

The private comparison gallery and records are in `~/coo-verification/runs/SoddenShale20261217`. See `Backdrops.html`, `BackdropSheets.cs`, `live_floors.py`, the test XML, `rimWalk`, `bankWalk`, `soilWalk`, `soilLoad`, `soilReeds`, `soilBoard`, `soilFrost`, `soilRock` and the `soil_*` location visits. The one-off atlas probe ran in the verification copy only.
