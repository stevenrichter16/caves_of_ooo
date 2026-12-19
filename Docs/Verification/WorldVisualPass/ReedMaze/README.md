# Reed Maze • through the rushes

December 18 • [Sodden design](../../../DesignLab/BIOME-LAYOUTS.md) · [Coverage](../../../WORLD-VISUAL-PASS.md)

[Sumphold](../../../../Lore/History/02_Geography.md#L69) sits on raised ground in the boat builders’ and peat cutters’ country. The local hunter’s blind already uses a woven vine wall. A broken return on a woven screen, pale old timber and a dry place beside the channel suggest the same people worked here. They also give the player something to recognize on the way back.

## Choosing a crossing

![The four fingers above, the diagonal below](plan.png)

Before population, 80 × 25. Gold marks passable rushes, teal is bog mire, rust is a woven screen and cream is wood. Light green keeps later placements off the crossing. Both greens draw as ordinary grass.

| Seed 65 | First walk | New plan |
|---|---|---|
| (13,1) receding water | A sliver of water below the arrival, scattered stems and three disconnected-looking pieces of shoreline | Round four inlets in turn. Two open patches beside their ends give you room to turn back. Find the L-shaped screen and the standing snag beside the inner bend. |
| (14,2) high water | The central gap passed isolated rectangles and a single wet cell. | From the western opening follow one diagonal across two banks. The long view passes between staggered screens. Cut north or south across the break in each channel. |

## What the generator actually does

| Point to check | Finding and response |
|---|---|
| Real ownership | The seed 65 map and actual arrival log agree on two ordinary uncached ReedMaze surfaces. Exclude POIs, mouths, named places and district overrides. This samples two of fourteen ordinary locations. |
| Visibility | Reeds are passable vegetation. Use real woven vine walls where the view should close. Keep work space around the harvestable DeadTree. No hidden cover rule or trail marks. |
| Cave placement | Passability admits wading. The original dry flood missed 10 of 34 cave stairs. Use the existing cave filter for reserved cells only when the live composition plan is OpenMire or ReedMaze. |
| Artwork | Plain cattails also appear at old sites and the working nursery has its own stages. Mark new clumps only. Keep the nursery, existing stands, interrupted walls and original art selection intact. |

## Same arrivals at normal zoom

Foreground desktop player, 1440 × 900, isolated seed 65. In each pair the older build (599a092a1) is above the revision. Both runs started from the same test save. We staged the clock and the two map arrivals. These are matching crops at (40,12). Population rolls can move when the ground changes.

**Four inlets, (13,1), tick 39,660.** The short tongue of water below the player gave way to dry working space. A snag and a six-section screen mark the return. The zone went from 224 to 295 reed tiles and 408 to 328 mire tiles.

![Before and after at the bend](bend.png)

**Long crossing, (14,2), tick 39,700.** Look between the opposing screens. The banks follow the crossing, with room to step aside around the basket. There are 335 reed tiles and 429 mire tiles, up from 301 and 373.

![Before and after between channels](reach.png)

**One more pass on the bank.** The first draft looked cultivated from above. Varying the roots, height, lean and density of the plumes broke up the rows. The two new shapes share a palette with the existing cattails. Upper image is the rejected first draft at the same time and place as the revision below.

![South bank flowering stems before and after thinning](plumes.png)

## Walks and consequences

**(14,2)** Started from Continue at (44,12), one zoom step closer. A sari-snake struck back and caused bleeding. The second attack killed it and triggered level two. Two steps east brought the player to the short screen. Fourteen ordinary Break actions opened (46,11). The clip skips menus and some blows. The last frame is the player walking into the opening.

![Fight, cut and step through](breach.gif)

Read left to right for 14, 13, 10, 7, 3, 1 and 0 HP. On the last hit the remaining section gained its own end and sight opened over the water.

![Seven stages from intact through removal](wall.png)

![Same camera on each side of the last strike](cut.png)

Back at (46,12) the player headed west to the woven basket at (34,11), took one gold coin (31 to 36 drams), walked another 24 steps west onto the stairs at (10,12) and returned east 36 steps to the opening. The clip follows the first twelve steps. The walk stayed on dry land. The cave below is outside this sample.

![West from the screen to the basket](trail.gif)

**(13,1)** In a separate run, four steps west brought the snake adjacent. Three attacks ended the fight. Six steps west and two south reached the tree. Chop was disabled without a hatchet. For this harvest only the test driver supplied a hatchet and raised the pack limit. One normal chop yielded two salvaged timber. The tree and shadow cleared together. The player stepped onto grass at (30,15).

![Tree before and after harvest](timber.png)

**Light check.** Back on the long crossing at ordinary zoom. Tick 40,670 above and a controlled jump to 46,260 below. The second view includes rain. The save predates the clock change.

![Day and rainy night from the same opening](light.png)

## Verification and cost

- 119 targeted Unity tests passed. Five fixed seeds (1, 17, 64, 65, 777) produced 70 ordinary Reed Maze zones. Dry four-way travel from the center reached all four exits, the focal point and 34 of 34 down stairs. The older build missed ten. A dry placement filter alone still let a viper occupy (31,9) on seed 17 in (13,2). Reserve the stair for the rest of generation. Movement and pursuit remain unchanged once play starts.
- Separately, the plan alone ran for seeds 0 through 2,399 at the fourteen addresses eligible on seed 65. Of 33,600 plans, 10,916 took the diagonal. Each had 236–535 wet cells and 195–474 reeds. No isolated dry ground, lone reeds, one-cell water ends, obstructed approaches or trees without a dry working side remained. This sweep kept addresses fixed. It excluded population and did not reroll site ownership.
- The tests cover sprite reuse, hidden cells, removal, channels, cave entries, earlier Sodden layouts and district integration. This was a targeted suite. Only the two seed 65 locations above were played.

**Matched player counters.** Each column pair reports old → new. Times are milliseconds per recorded world paint, writes are per paint, fog cells and uploads are totals for the interval. Each arrival painted once. Each walk painted four times, checking 2,000 cells per step. The paint timer measures renderer work. It does not measure the whole frame or input latency.

| Interval | Mean ms | Writes | Fog cells | Uploads |
|---|---:|---:|---:|---:|
| (13,1) arrival | 12.64 → 13.03 | 10,052 → 9,169 | 2,000 → 2,000 | 1 → 1 |
| Four steps west | 7.28 → 7.10 | 866 → 851 | 15 → 468 | 2 → 4 |
| (14,2) arrival | 10.61 → 12.01 | 10,521 → 9,821 | 2,000 → 2,000 | 1 → 1 |
| Four steps east | 7.80 → 8.65 | 798 → 1,300 | 0 → 776 | 0 → 4 |

At rest both builds had zero world paints, writes or fog uploads across 102–103 engine frames at each stop. Moving past real sight blockers increased fog work and the second walk grew more expensive. These short samples cannot establish a speedup. At close zoom the first strike was incremental (876 cells checked, 490 writes, 15.78 ms, no upload). The break refreshed visibility (134 fog cells, one upload). Taking the coin and returning to play was incremental (880 cells, 498 writes, 17.86 ms, no upload). Felling the tree cost 955 writes and no fog upload. The next idle check recorded no paints in 109 frames.

Twenty precomputed art slots fit the existing 512 × 8,304 sheet (5,536 slots per light endpoint). No extra atlas row or runtime sprite creation is required for the clumps. The existing ComputeBuffer disposal warning on exit remains. No long-duration memory profile was taken.

**Continue.** Compared the multiset of survey rows across fresh player processes, including coordinates, identities, HP and displayed owners. Matched 2,704 rows from the old build, 2,339 before the cut and 2,323 after the cut. The old stair stayed in place on the older map. The new opening remained clear at (46,11). These samples do not validate every save field. Each pair shows the save above its reload.

![Previously visited bank in the old build and after Continue](preserved.png)

![New flowers, sedges and bank after cutting, then after Continue](resumed.png)
