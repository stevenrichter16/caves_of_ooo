# Peat Cuts • two ways to bring the timber home

December 18 · [Surface plan](../../../DesignLab/BiomeLayouts/CHUNK-TYPES.md) · [World ledger](../../../WORLD-VISUAL-PASS.md)

[Sumphold](../../../../Lore/History/02_Geography.md#L69) is a town of boat builders and peat cutters. Out in the cuttings a short board crossing, a basket of reclaimed wood and the end of an old bank should tell you where someone worked. A row of flowering reeds should show which cut they left alone.

## Field plan

Both ordinary seed 65 arrivals showed three long strips, interrupted by the access routes. Try a single broad working face at (19,1) and staggered short cuts around a dry return at (16,2). Give the short boards wet ground to cross and real work at one end. Prove there is a way out without them. Keep the Causeway as the only edge-to-edge board route. Keep district (17,7), the Drowned Ledger, Spivenor, other protected sites and saved terrain out of generation. Use existing bog bodies, destructible banks, liquid, tools and storage. No footpath marks.

## Performance plan

Keep route selection in generation. Reuse the current bank and reeds, select a cached damage sprite from visible HP and leave undisclosed cells alone. Check render work at rest, moving, opening the basket and cutting peat. Compare the same arrivals in the old and new builds. Check the old bank on Continue.

## Choosing the working side

![Plans for the broad face above and the staggered workings below](plan.png)

These are 80 × 25 terrain plans before the other builders run. Teal shows mire, brown the raised peat, gold the reeds, yellow the boards and red the loading basket. Pale green reserves dry routes against later placements. Both greens appear as ordinary turf. The light block near the basket is standing timber. The occasional pink spot represents an ordinary Bog-Taken body left beside a real bank.

| What the field check showed | Design choice |
|---|---|
| Two unvisited, high-water PeatCuts rolls on seed 65. Seven ordinary locations in total. Peat Works (17,7) also rolls PeatCuts but belongs to its district. | Use only the ordinary composition builder. Keep the other district cells, protected mouths, named places and existing saves on their own paths. |
| (19,1) has both side arrivals above center. The north bank stretches across most of the width. | Keep a broad flooded working face in the north. The short crossing lands at a basket. There is room to turn back from the two older cuts to the south. |
| (16,2) has two lower side arrivals. Previously the center was hemmed in by rows of peat above and below. | Stagger five shorter workings. Go around the ends or head south past the tree and across the boards. Leave a dry shelf on the older upper cut. |
| Some old trenches ended in a single hazardous cell where a route sliced the edge. | Put the trenches down first. Find dry routes to the four entries, both ends of the crossing, the work tree and the center without cutting through liquid. Reserve those routes before adding the reeds. |
| A cave roll can count a pool as passable. In the original five-seed check, five stairs landed on mire. | Exclude the reserved wet and working cells from the cave roll. Keep the stair clear for later placements. |
| All 10 HP of standing peat used one intact frame. | Put the existing continuous bank underneath the torn root mat. Select the wound from the visible wall's damage band. Keep fog memory independent of current HP. Leave the district crop layer intact. |

## Baseline and scope

The first 13 checks on the old build gave 12 failures and one pass. The long bank length already met the broad threshold. Short banks, a loaded crossing, grouped plants and visible damage needed work. The previous terrain test ruled out every plank outside a Causeway. Its Peat Cuts case now requires a short, straight, contiguous crossing clear of the map edges. The other types keep their existing test. The cuttings use the regular portable basket and its normal storage operation, with one piece of salvaged timber. The field has no special harvest or combat rules.

## Dry access checks

The terrain and bank run passed all 143 selected tests. Each populated surface had a stocked basket at the boards. A separate four-way flood excluded every plank, all blocked cells and every liquid pool. It reached the basket, all four gates, the focal cell and all stair landings. The first flood allowed the boards to check their own accessibility.

| World seed | Ordinary zones | Stairs | On liquid before | On liquid after |
|---|---:|---:|---:|---:|
| 1 | 7 | 5 | 2 | 0 |
| 17 | 6 | 1 | 0 | 0 |
| 64 | 7 | 3 | 2 | 0 |
| 65 | 7 | 1 | 1 | 0 |
| 777 | 7 | 2 | 0 | 0 |

The separate generation study used the seven ordinary addresses from seed 65 and plan inputs 0 through 3,199. Of 22,400 plans, 12,070 had the broad northern cut and 10,330 had shorter workings. No isolated rush, disconnected dry cell, inaccessible work tree, isolated water end, obstructed approach or missing gate was found. Wet area ranged from 262 to 506 cells. This study did not reroll protected sites or populate the zones. Runtime tests used five fixed nonzero seeds and looked up each map independently.

Visibility checks cover all five damage bands, sprite reuse, hidden changes, the removal of the last standing section and the unchanged district fog. Peat caps keep their own display. The new marks appear on visible damaged banks in ordinary Sodden wilderness. No saved terrain is rebuilt.

## Matched foreground play

Seed 65, desktop player at 1440 × 900. The test copy started from the same isolated save. We staged map arrivals and the time of day. Each comparison uses identical local coordinates (40,12), camera, zoom and game tick. Above is the original generation at 89d34502a. Below is the final player. Both locations are high water. The counts cover the full zone, including cells outside the visible crop.

**(19,1) at tick 39,660.** The narrow strip at the top became one deep trench with a clear crossing. Two shorter banks leave a wide southern exit. The 233 mire cells became 471. Reeds went from 36 to 141 and peat from 103 to 114.

![Northern crossing before and after](bend.png)

**(16,2) at tick 39,700.** The southern landing is visible just below the tree. In the upper center the dry shelf at the end of the cut gives you somewhere to stand against the bank. Mire went from 261 cells to 462, reeds from 33 to 83 and banks from 134 to 98.

![Staggered cuttings before and after](reach.png)

**The tree at (19,1).** In the first draft the two rows above the tree were water, so only the base showed. Moving the tree inland two cells gave it a full crown. The basket still sits next to the planks.

![First draft and revised tree](setback.png)

## Breaking the bank and bringing timber back

On Continue at (16,2) the player started at (44,12) and zoomed in one step. Two steps west brought a sari-snake into reach. A merchant joined the fight. The dagger hit for six, the merchant struck again, and bleeding finished the snake. The player advanced to level two. The clip skips the announcement and menus.

![Approach, fight and step into the cut](gap.gif)

At (43,15) the bank dropped from 10 to 6, 4 and 3 HP before it gave way. The first pass left the split almost invisible against the old roots. The revised cuts expose pale fibers and clods of peat. With the last hit the view opened and the player could stand in the gap. The next step south would enter the mire.

![Same spot before the first and after the final strike](opening.png)

The player opened a second section at (42,15), took one timber from the basket at (46,14), and crossed south. Carry weight rose from 20 to 21 lb of 22. Seven steps from (47,13) reached the opposite bank. Walking around the east end took 25 steps back to the same start. The player finished on grass without a new coating and with 41 HP.

![Seven steps across the loaded crossing](crossing.gif)

The player left the bank immediately east of the bridge standing at 1 HP. The upper view shows tick 40,350, the save point. The lower view shows a controlled clock jump to 46,260 in rain at night. No crop or clock change was applied to the real save.

![Normal zoom in daylight and rain at night](light.png)

## Work at the north landing

In a separate player run at (19,1) the player fought a sari-snake, then stood at (33,12). Chop was unavailable without the tool. Only for this run the test driver supplied a hatchet and raised pack capacity. Chopping yielded two timber. The tree and shadow disappeared and the player stepped onto the old root at (33,11). The basket at (35,9) still held its own timber.

![Northern landing before and after the chop](tree.png)

Seven steps took the load north from (36,10) to (36,3). After testing the lip of the cut the player walked back around the western end via (6,3) and (6,9). The final step onto the grass at (36,10) left the player at 41 HP.

![Normal zoom across the northern trench](north.gif)

**Damage strip.** Look immediately below the player in each crop. From left to right the bank has 10, 9, 7, 4, 2, 1 and 0 HP. These are different sections in both walks. Real attacks can skip a band. A standing section still blocks movement at 1 HP.

![Full, nicked, below three quarters, half, quarter, tenth and gone](bands.png)

## What Continue preserved

Each pair shows the save above its reload in a fresh process. The original visit retained the old cuttings (1,273 survey rows matched). The new unbroken crossing matched 1,641 rows. After cutting, all 1,485 rows matched, including grass at (42,15) and (43,15), 1 HP on (48,15) and a loaded pack still weighing 21 lb. The comparisons used the complete multiset of visible survey records. The weight came from the separate pack readout.

![Visit saved before generation changed and its Continue](prior.png)

![New cut and one remaining HP at save and Continue](saved.png)

The reopened basket was empty after the pickup. After reloading, the player broke the southernmost board at (47,17). Its health went from 8 to 4 to 2 to gone. The grass beneath it returned. There is no visible partial damage on the boards yet. The Causeway pass should examine that.

![Walkable duckboard and exposed grass after the last strike](boards.png)

## Night visitors

Only the visible part of the living scene can watch. The selection uses the world address and the root square. A step, a reload or a tree falling nearby cannot move the eyes to a different tree. They are scenery and have no light, turn, interaction or loot. Darkness is the final quarter of the game day. At dawn and in memory they disappear.

| Region | Approximate frequency | Color |
|---|---|---|
| Grovelands | 1 in 12 trees | Straw yellow |
| Spread | 1 in 9 trees | Honey |
| Stump | 1 in 10 trees | Ice blue |
| Sodden | 1 in 5 tall snags or trees | Mist green |
| Beating | 1 in 6 trees where present, 1 in 14 dry brush or saltbriar | Copper |
| Overwrit | 1 in 6 trees where present, 1 in 18 patches of new growth | Lilac |

The two open regions use their own low growth so the effect can appear where there is no woodland. Short drowned stumps have no crown. One pair uses two small points in shadow, with a second pixel catching light in each eye. The lids narrow and close briefly every five to eight seconds. Only the animation changes during a pause between turns.

## Passing under a tree

The tall trunk and distant branches stay behind the player. Hang the near branches and leaves forward, letting the player's silhouette show through the occupied square. Keep the trunk's collision, targeting, inventory and saves unchanged. Do not invent a branch for a hidden root or let a remembered tree watch. The new layers cache their last tile and alpha, including the empty state. The shared atlas gained 20 slots for bank damage and 18 to separate the rear middle band from the near limbs. A small independent sheet supplies the three eye poses.

**A walk through the Grovelands.** Seed 65 at (7,3). The test player started at (47,20), two squares west of the crown. The driver placed the player and set the clock, then ordinary movement carried the player through the leaves and back. The clips are pixel-doubled crops of the closer game camera. The blink loop is a short excerpt around one blink, so it repeats more often than in play.

![Night in the Grovelands](gaze.png)

![One blink as the foliage moves](blink.gif)

![Past the crown with the trunk behind](branches.gif)

**The snag at the broad cutting.** The upper view is the intermediate build where the middle section of the trunk still crossed the player. The lower view splits off the wood. Same root (33,11), camera, weather and step on both walks. The player can stand on (33,10). The root remains solid.

![Early and final overlap with the same middle branch](wood.png)

![Walking east and back in the wet cuttings](tendrils.gif)

On a separate staged night the driver supplied a hatchet and pack space again. Chop took the tree, the hanging moss and the eyes off the map, yielded two timber and left the square passable. The reedfrog and snake were still on the bank.

![Darkness before and after harvesting the watching tree](fallen.png)

**Normal camera.** The two rows show (19,1) and (16,2), respectively. Each step from left to right takes the player into the same column as the snag. The first fight on the right belongs to the merchant, frog and snake. Rain and the hit flash are live. These crops were enlarged twofold.

![Normal zoom before and during each crossing](crowns.png)

**Across the six regions.** Read left to right. The top row is Grovelands (7,3) and Spread (10,9). The middle is Sodden (19,1) and Stump (2,3). The bottom is Beating (17,17) and Overwrit (1,11). The camera was moved in one step. These are enlarged crops of real plants on seed 65, with staged positions and dark clocks. The muted ground in Stump and Overwrit is their existing regional art. The projections have different contrast there. These spot checks do not count as six new layout passes.

![Night foliage in every surface biome](habitats.png)

A time jump at (7,3) from the dark band into dawn changed the nearby fruit and its shelter as well as the eyes. The same position had eyes again the following night. For a separate Continue check in (19,1) the player saved at (31,10) at tick 45,650. All 1,692 visible records matched after restarting. The eyes returned on the same snag. Ambient animation can restart in a different pose.

## Cost in the desktop player

Seed 65 at 1440 × 900. Same save, normal camera, start, clock and four steps per arrival. The original geometry differs. The two versions of the new geometry matched on all 1,808 and 1,608 visible rows at arrival. A few animals ended their turns on different squares. Times are instrumented environment pass means, not frame times.

| Location and version | Arrival ms / writes | Walk ms / writes per step | Fog cells over four steps |
|---|---:|---:|---:|
| Broad, previous terrain | 10.13 / 5,482 | 4.72 / 478 | 350 |
| Broad, new terrain | 11.54 / 6,735 | 6.16 / 812 | 402 |
| Broad, new terrain and foliage | 11.85 / 6,731 | 6.35 / 810 | 402 |
| Staggered, previous terrain | 8.68 / 4,923 | 4.66 / 717 | 615 |
| Staggered, new terrain | 8.94 / 5,762 | 5.54 / 732 | 586 |
| Staggered, new terrain and foliage | 9.52 / 5,749 | 5.83 / 736 | 586 |

The new scenes cost more to draw in these short samples. There is no demonstrated speedup. Each arrival uploads fog once. Movement still inspects 2,000 cells per step and uploads once per step with real sight changes. Both daylight idle samples stayed at zero map passes, writes and fog uploads for each version. At night 1,001 idle frames under the snag and 941 beside the broad crown had zero map paints and fog uploads while the eyes blinked. This measures map work, not GPU cost of the animated layers.

The first hit on a bank resolved 797 cells with 395 writes in 9.21 ms and no fog upload. Opening the gap changed 80 fog cells and made one upload in a 6.29 ms pass. The basket pickup resolved 777 cells with 417 writes in 10.79 ms without a fog upload. Twelve menu cancellations left the clock unchanged and gave no map paints over 725 frames. Mean process resident size after the first and second six was 793,520 and 793,546 KiB. Those interactions used the terrain build. In the later foliage build a night chop used a 5.74 ms pass with 651 writes and no fog upload. These are short checks. No long duration leak measurement. The existing ComputeBuffer disposal warning remains at player shutdown.

## Verification scope

The wider foliage and Sodden run passed 771 of 775 checks. One check still required a ground decoration where the near branch now lives. We updated it to check the visible branch, player and opacity on their own layers, with no branch left after the root leaves sight. The three allocation counter checks for regional lookups at (15,7), (16,7) and (17,7) were inconclusive because the counter missed its own control. The final targeted run passed 163 of 163, including the corrected check, the water behind the upper branch, both orderings against the player, animation poses, day and night, fog, removal, access and terrain. Across these two runs the last result per distinct test was 895 passes and three inconclusive. This was a targeted selection.
