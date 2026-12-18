# The perch run at Sill

December 18 · Spread · Flourishing · seed 65 · [Clips and controls](https://ooo-turning-year-7cf4.stevenaaaaaa.chatgpt.site/#run)

## The player’s choice

On the north bank near the middle of Sill, walk to 46,19 and look south. The perch are moving west against the current. You can leave with a meal this turn or set something here for your next visit. Bring both tools and you can do both. The village has a fishing shore, with no general right to set up camp on other people’s land.

![Old bank on the left, new run on the right in the same weather](run-old.png)

* **Cast.** Carry a knotflax cast net and press C toward the water. You get one lake perch. The others dive along the entire bend. The normal one-day net recovery exceeds the remaining time in this run under the current calendar.
* **Set a trap.** Use C on open land along the run, or set down the kit from the pack. Both the woven trap and the larger weir can fish. Leave it half a day of active fishing time. A tail at the lip means you can take a catch. Fish in deep water still enter a trap.
* **Come back late.** Time outside Flourishing adds nothing. The trap keeps its progress and anything already caught. In High Sun the same spot can yield clay. It can bear frost lichen in Stillness.

![Perch swim as the player stands still. The cast clears the run.](run-perch.gif)

![Reading the bank and selecting the net](run-cast.png)

![Late placement and the reason the trap will wait](run-late.png)

## Which fish and which water

Sill’s fishing and the nets come from [the geography](../../../../Lore/History/02_Geography.md), [local food](../../../../Lore/History/08_MaterialCulture.md) and [the Sill telling](../../../../Lore/Codex/12_SariStory_Sill.md). The lake perch is a gameplay choice using the existing ordinary freshwater food, distinct from the Stump’s cutlass perch. The site, season and catches are design decisions. The rare Great spawning, predators drawn to the run and a rod remain separate proposals.

The previous save holds individual WaterPuddle owners with the river’s FlowsEast tag. The 13-cell gravel reach centers on its existing clay shelf. The active net, the trap and Look use FishPond. The structural search preserves the shelf through ice, draining and seasonal changes. Ordinary puddles, poured pools, films and cells outside the bank cannot stand in. The usual minimum connected size still applies. The season is checked for a cast or a placement. A trap can still reconcile earlier elapsed time when the run is closed. Elapsed fishing time is the difference between two prefix counts, independent of the number of intervening years. There is no per-turn fish production on an unloaded map.

This uses existing FishStock and trap save fields, capacity, daily recovery, net depth, carrying checks, stock transfer and inventory rollback. The tail depicts the currently obtainable catch. Previewing it does not reserve a fish. Multiple traps remain subject to the existing competition for any last fish at collection. A change to the water that leaves no adjacent drawable pool blocks fishing. This does not reconstruct the historic duration of a drained pool. No seasonal change to the release clock.

## What happened in the game

Foreground Unity desktop player, private test profile, camera at normal zoom and two steps closer. The clock, fishing equipment, fire-moss and timber were supplied for the study. Rain followed the seed. Normal commands placed the trap, caught the fish, built and fueled the fire, cooked, moved, fought and saved. The GIFs are cropped recordings. The second joins three widely separated clock changes.

![Just before and exactly at the catch turn](run-flag.png)

![A tail appears, the run ends and later starts again with one fish kept](run-basket.gif)

* **Early placement.** Set at tick 38,500. Nothing at 44,490. An ordinary wait reached 44,500, showing one tail and one fish for collection. The turn from 47,990 to 48,000 exposed the clay. High Sun Continue kept exactly one. The turn from 76,790 to 76,800 replaced the frost lichen with swimming perch. Another Continue still showed one.
* **Two fish, one source.** Cast at 76,800. Owner 9699 had five out of six left and the trap still offered one. Took that one at 76,810. Four remained, one two-fish stack in the pack, no tail. After Continue, built a fire, fed one timber, lit the coals with one fire-moss and cooked one. After another Continue, one raw and one roasted perch remained. The empty trap came up and the player walked across its former footprint.
* **Late placement.** Set at 42,870, cast at 42,880. The menu correctly predicted the catch would come next year. Saved at 42,890, continued, skipped the rest of the season, then checked the trap in High Sun, Stillness and the first turn of Flourishing. No catch. At 77,660 it still held nothing. A normal wait to 77,670 completed the remaining 870 ticks.
* **Fight and travel.** Staged a sari-snake on the school at 46,20. The actor took visual priority. Two dagger hits did six and eight damage. The player waded south into 10.11.0 then walked back. The trap still offered one perch. Taking it reduced the recovered stock to five and removed the offer. Placement no longer warns of a sky-sari dive where the arrival rule only spawns ground snakes.

![High Sun, Stillness and the next run](run-bank.png)

![Before casting, after casting, after collecting from the trap](run-weir.png)

![One fish to roast and one to keep](run-cook.png)

![The snake covers the school and the first hit flashes red](run-snake.png)

## Checks and costs

The initial six new cases failed on the old game. Two additional issues reproduced in play and in tests before the second art and warning pass. The final suite includes hidden water, removal, ice, a depleted supply, a stale command, both trap kinds, refused boxes, elapsed time, read-only basket art and the arrival warning.

The private evidence directory is `~/coo-verification/runs/SoddenShale20261217`. Five sorted visible-zone surveys matched exactly across fresh launches. Contents and the stock were read separately because the survey alone cannot verify them.

| Before | Continue | Rows |
|---|---|---:|
| runGold/saved | runQuiet | 1,452 |
| runFirstDay/saved | runHighBack | 1,451 |
| runHighBack/year | runSpringBack | 1,451 |
| runSpringBack/fish | runSupper | 1,451 |
| runSupper/supper | runDinnerBack | 1,453 |

One shared sheet has 32 frames. The tilemap animates the visible groups between turns. The animation never changes the stock. The basket tiles are cached by size and catch state. Actors, fog, ice and hazardous surface effects retain priority. The carried-tool redraw contract is separate from inventory receipts. The net marks the local change and the existing school comparison clears affected cells.

| 1440 × 900 probe | Earlier | Final |
|---|---|---|
| One idle second in rain | 113 Unity frames, no environment passes | 121 Unity frames, no environment passes |
| Four steps west and four east | 17.86 ms, 4,829 writes per pass | 17.99 ms, 4,829 writes per pass |
| Inventory return | 19.89 ms, 4,832 writes | 22.71 ms, 4,832 writes |
| Single wait | 1.87 ms, 1,703 writes | 1.88 ms, 1,693 writes |
| First net cast | 17.81 ms, 2,000 cells, 4,840 writes | 2.80 ms, 225 cells, 2,104 writes |

The first four comparisons use runPrior and runGold with the same save, clock, movement and rain. The cast compares the working first draft in runProof against runGold at 42,880. The turn that raised the tail cost 192 cells and 1,576 writes. The transition to clay cost 230 cells and 1,929 writes. No fog uploads in these samples. Timing covers the measured environment pass only. Full movement and inventory refreshes remain, UI return was slower in this sample and the existing ComputeBuffer disposal warning appeared on exit. No sustained memory or device benchmark. Old private save and generated test worlds covered. A full new-character trip without supplies and the longer-calendar trials remain open.

Final isolated Unity EditMode selection in `runWide.xml` passed 1,380 of 1,380 cases across 100 fixtures, including all 11 new cases. It included the Stump fishing and trap timing checks, Tine, Sill water and settlement, sky-sari arrival, cooking, inventory, placement and several visual and save suites. No inconclusive or skipped cases. Other working-copy camp and inventory edits were present during play and tests and are excluded from this change. The player’s Rainfall app and personal saves were left alone.
