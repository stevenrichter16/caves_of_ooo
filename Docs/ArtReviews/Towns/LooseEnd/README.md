# Loose End

At walking zoom the blue cloth should lead back to its source. The small yellow traveler has a route through each band. Only the racks stand up. The reddish rows are living material underfoot.

Fresh 4.8.0 in the Grovelands, seed 65. Started at 77103fe43. Playable blockout 5ede609c1 and first native page a8b727e37. [Reference and first read](Study.md). Position the normal camera at (17,7), (46,10) and (58,12), tick 3010. Return to the looms at 9010. Use Flat16x24 and the full HUD. The additional wide view uses seed 234.

[Four looms](Homes.png) · [Four drying grounds](Racks.png)

## People and work

| Person | Local cell | Reference |
| --- | --- | --- |
| Eska | 15,5 | Mending bench |
| Shuttle weaver | 13,10 | Loom |
| Outfitter | 17,15 | Shears |
| Pattern copyist | 15,20 | Copy desk |
| Colourist’s apprentice | 43,4 | First row |
| Barrow hand | 44,8 | Cart shafts |
| Winder | 54,9 | Spindles |
| Rack warden | 64,12 | Drying ground |
| Nima | 56,15 | Loose end |
| Lamp wrapper | 54,18 | Last row |

The fieldbook names Eska and Nima. I chose eight further work poses for the physical settlement. Everyone keeps a silent post, including the warden. Four crocks use the ordinary water system. The loom, bowls, hire gear and beds show where people work and live. No new commercial or narrative interactions.

## Checks and corrections

Three independent agent reviews and my informed self-review are separate from player approval. The first viewers followed the wheel ruts to the cart and remembered the star cloth. One read the strips as barriers. Another mistook a worker for a pot. Walking behind the racks also put the boots on the cloth. I wore both tracks through the four rows, broke up the ends into different strands, changed the workers’ silhouettes, added rush mats and opened a soft cutaway on both sides of the cloth join. The rails stay fixed. The hem moves with the same continuous gust on the cloth and its proximity outline. Rain can still compete with the smallest patterns.

Use [these walks](Routes.tsv) for the standalone probe. The initial night route struck a tree and was rejected. The repeat uses the clear strip south of the third shed. Compare identical inputs, marks, cost and level. Do not include recording or forced redraws in timing.

## Verification

At f9ef36de3 the private Unity 6000.3.4f1 Metal EditMode run passed 341 cases, including a verification-only map witness. Filter on LooseEnd, GroveVillage, Earfold, LoamyardTests, GrovelandsRegionalTests, InstallationCoverageCensusTests, NearbyInteractionCues, FlatPixelGrovelandsMaterialsTests and PlaceProfileTests. Compared 8,630 other POI and atlas records from 1–127, 234 and 777 against the pre-Loose End reference, plus rise and stair count on 30 samples from 42, 65 and 777. All matched. Excluded seed zero because it resolves dynamically. The in-memory legacy test loaded the old raised field on a map without this settlement.

In the private Mac player, start at (40,12), walk to (15,6) and inspect Eska. Examine only. From (11,6) the crock at (11,5) gave Draw Water and Examine, with 40 drams. Pass behind the rack at (62,14) and save at (58,13). F6 after eight more steps restored the ten residents, position and tick 1040. Total of 111 steps including the detour. The private harness starts in town. An ordinary new game still starts elsewhere.

The separate standalone uses Apple M5 Metal at 1920 by 1080, sync 1, default camera 14.3438. With the same probe the seven unchanged routes agreed with a8b727e37 on position, command, level, tick, weather and camera throughout 4,760 deterministic frames. Timed routes store start camera only. Pixel mode and recording are excluded from timing.

[Two isolated timed walks](Frames.tsv). Rows below pool the runs. Time in milliseconds. The first command after the tick changes counts as a movement frame.

| Sample | Frames | Median | p95 | p99 | Worst | Over 16.67 | Over 33.33 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| First entry | 2 | 303.839 | 308.375 | 308.375 | 308.375 | 2 | 2 |
| Idle | 5765 | 8.326 | 8.873 | 9.137 | 16.863 | 1 | 0 |
| Whole walks | 12532 | 8.333 | 9.128 | 16.729 | 65.555 | 159 | 4 |
| Movement | 448 | 16.545 | 22.327 | 25.289 | 48.439 | 158 | 3 |

The three movement misses over 33.33 ms were the first commands on mender twice and hem once. No movement sample required a full repaint. The longest frame overall fell between accepted commands. This misses a consistent 60 FPS target. In a separate render pass all 128 pairs of cached and forced Metal frames matched across 265,420,800 pixels, 3,200,000 cell comparisons and 393,216,000 fog bytes. The inherited shutdown warning about a ComputeBuffer remains.
