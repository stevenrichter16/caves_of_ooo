# The reedfrog hatch

December 18, 2026 · The Sodden · Flourishing · Private Mac playtest

![Same reeds at the same clock tick before the change and with eggs at their roots](frog-before.png)

At the Peat Works, follow the south bank of the rectangular northern pool. Watch for eggs on the old stems. After three rainy intervals little tails move in the shallows. When the eyes poke out, leave the reeds through another rainy interval. The pool itself is still harmful bog-mire.

![Eggs, tadpoles and a froglet by the traveler](frog-stages.png)

## Two ways to spend the last turn of rain

The private build loaded a copy of an older game in Overworld.17.7.0, seed 2. From (40,12) I walked eight west and three north to (32,9) at tick 3820. Facing west brought up the choice to cut kindling and lose the brood. I advanced the clock to 4250 and 5990 to see the stages without waiting through the whole season. These are real weather windows. The short clip joins those views to the last wait and four more played turns. Time between stages is compressed.

![The rain stops, a frog emerges and starts to wander](frog-hatch.gif)

* **Wait.** At 6000 a reedfrog landed at (30,9) and another at (10,9). Both moved on ordinary turns. After 20 turns they were on dry ground at (24,12) and (9,14). The western frog and the eastern frog are independent creatures. The existing reedfrog can yield oil, but I did not hunt or render one.
* **Cut.** At 5990 I chose cut kindling on the eastern stand. Only the western frog came out. The cut gave one handful of brush kindling. I built an unlit fire one cell east, fed it the handful for 5 fuel, then spent one fire-moss to light it. After Continue the fire offered rest for 6 HP and the short stubble offered no second cut.

![The cut stems on the left and the new fire on the right](frog-cut.png)

## Persistence and limits

The two outer stands are selected from actual reeds along the water. Older and newly generated layouts can have different plant positions. A survey mark on their ground prevents a second selection when reeds disappear. A stand needs intact wild stems, actual bog-mire and an open bank. After five or six completed rainy windows, depending on place and year, a paid local turn can settle a brood. A blocked bank can wait for space. No replacement of a traveler, crop, item or structure. The cap is two living reedfrogs in this area. The player can miss a year without building up future hatches.

I compared sorted visible survey rows across three Continues. All 1,192 rows matched at the last moment before emergence, all 1,194 just after it and all 1,194 after lighting the fire. They track visible entities and placement, not the whole save. Both frogs moved again after Continue. Their later random paths differed. I walked north into Overworld.17.6.0 and back to (32,9). At 6390 the empty stalks still offered no cut. One frog was visible at (21,12). The other was out of sight. At 42060, a controlled jump into the next Flourishing, eggs and the cut choice returned. At 120030, night, I placed a sari-snake south of the traveler. A normal dagger hit dealt 5 and made it bleed while the tadpoles stayed visible.

![Night combat next to the reeds](frog-fight.png)

## What the first walk caught

New frogs originally entered the turn order without the location needed to move. On the next trial, both wandered into the harmful pool and one took damage. They now receive a home cell, area and random source. Passive idle wanderers use the existing terrain risk calculation to prefer safe steps, wait when surrounded on safe ground and allow an escape from an already dangerous patch. This also applies to other passive wanderers. Forced movement, combat and liquid damage keep their own rules.

![Normal zoom on the same shore](bank.png)

The clusters are subtle at normal zoom. The close views above are nearest-neighbor crops from two zoom steps closer. The underlying rectangular pool and the grass path have not moved. The new art shares the day and dusk sheet. A witnessed splash plays once. Loaded empty reeds show spent cases. This is one local hatch. Water-level changes, connected channels and a broader migration remain open.

## Evidence and checks

In the private verification directory `SoddenShale20261217`, compare `frogControl` from the pre-nursery player against `frogLast` from `frogBank`. The starting and 11-step surveys matched at 1,180 and 1,192 visible rows. `frogSafe` played the final wait from the earlier `frogEastYoung` checkpoint. `frogAgain` continued the hatch, crossed the zone boundary and returned. `frogWarm` continued the fire. `frogJump` is the intermediate walk showing the two accidental mire contacts.

The first action check on a real generated bed failed with only Examine and Build offered. The final run passed all 530 selected EditMode cases, including all eight nursery checks. These include rollback, timing, ownership, no landing space, hidden states, safe wandering, repeated appearances, cache reuse and the population cap.

The earlier broad run passed 977 of 982. Both failures also occurred without the nursery on 9cb8957ae. One survey expected dry art even for wet saltbriar. It now checks the exact current stage and the seasonal sprite sheet on wet tips and retains the old checks for dry plants. That passed on rerun. The unrelated 3D model check still lacks models for AbandonedFieldWorkRig and PeatWorksStillCase. Three regional lookup allocation checks were inconclusive. Counting each case by its latest result across the two runs gives 1,319 passes, one failure and three inconclusive. This is a mixed revision total. The final player was tested in the foreground at 1440 × 900. The current Rainfall release and personal save were not changed.

## Rendering

In the first comparison both 11-step walks wrote 18,404 tiles and uploaded fog 11 times, with mean redraw time increasing from 6.75 to 8.63 ms. Idle views submitted no tile passes or fog uploads. One paid wait processed 433 cells and wrote 279 tiles on both builds. Returning from inventory wrote 9,935 tiles and did not upload fog. Cutting at the rain boundary processed 440 cells with 294 tile writes. Waiting for the hatch at that boundary processed 441 cells with 301 tile writes. Neither used a full pass or uploaded fog.

To check the timing difference I repeated the comparison twice, swapping which version ran first. Both runs of each version matched all 1,192 survey rows at the bank and again after 44 more steps across the rain transition. The 11-step approach took 6.66 vs 7.29 and 6.45 vs 6.85 ms per redraw. The longer walks took 6.26 vs 6.74 and 6.11 vs 6.13 ms. The first timing in each pair is the older player. The short approach was consistently slower. The longer comparison varied. No speedup is claimed.

Both longer walks had 44 full passes, two small passes, 88,018 cells and 44 fog uploads. The new version wrote 73,280 tiles compared with 73,274 before. Idle remained at zero. Movement and closing inventory still cause full refreshes. The existing ComputeBuffer disposal warning appeared on exit in both players. These are small samples with renderer instrumentation, not a GPU or long-running memory profile. Raw logs are in `frogBenchOld`, `frogBenchNew`, `frogReverseOld` and `frogReverseNew`.
