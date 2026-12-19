# Stubble · Flower Meadow and Fallow

December 19 · Seed 65 · [Watch the walks](Stubble.mp4) · [Earlier flower banks](../Bellflower/README.md) · [Old crofts](../Fallow/README.md)

## A narrower shoulder

![The first soft edge on the left, the narrower shoulder on the right](Edge.png)

Steven wanted the far edges visible, then asked for a softer and slightly thinner transition. A dark strip of soil and a bright grass line used to trace the whole top. The new slope has grass at the foot, occasional roots, a broken highlight and a small shadow below the front. The final adjustment takes one pixel off the shaded band without changing the colors, the curve of the corners or any walkable square.

![Original and final at the fork, same arrival](Meadow.png)

![Across the lower flowers to the berry bank, before and after](Berries.png)

![The turn from back to side at the crescent, before and after](Shoulder.png)

## Fallow

![The old gate and the new provision bank at the same turn](Gate.png)

**Last gate (8,9).** The sack at (34,13) sits just off the old track. The small bank faces out through the opening in the hedge. The berry bush behind the tall hedge at (44,7) stays on the ground, as do the stairs down at (54,5).

![Old and new views of the same return trail below the shrine](Island.png)

**Thorn island (7,11).** The return trail comes up to the crate at (39,19). The old cut rows continue across the top. A second bank farther east holds the berry bush at (63,8). There is ordinary ground between them. The second crate, signpost, shrine, tree belts and work party retain their places.

## What is protected

Only a fresh, ordinary Fallow layout that already has a working trail can propose a rise. Hunt layouts stay flat. The fit runs after population. Existing containers and fruit keep their coordinates, contents and identities. No extra crop or supply roll. Every new foundation must be grass, clear of trails, lawns, approaches, other owners and active tile effects. A trial that cuts off any previously reachable dry ground, the way to a store or a way off the top rolls back.

Check the two stairs and both ground approaches separately on each connected top. Follow the actual movement rules both ways. Retest with a creature on a stair, the supply removed, a wall placement attempted, the support targeted and the zone read back from a save. The stocked crate has a separate save check. Continue reconstructs the access guards from the saved turf. Old visits do not run the builder.

## Recording conditions

Private foreground Mac player at normal zoom, with crops enlarged for review. Seed 65. The player used the same earlier save for each comparison. The driver set the clock and arrival, and placed the player on clear ground at the start of selected walks. The two meadows and two crofts use the same respective times of day, 39,660 for the first location and 39,700 for the second. Movement, interaction and combat use normal input.

## Generation checks

The final Unity EditMode run passed **251 of 251** in the isolated clone. It covered Fallow and Flower Meadow, the adjacent farm layouts, trail joins and wear, level and stair rules, work parties, hunt gaps, slingshots and combat momentum. The first Fallow test expected two feet in the island map. It found four. The check now requires the separate berry bank, with two flights apiece and no stair between tops. The preview also showed a corner hiding the bottom of a side stair. The final layouts leave that ground open.

| World seed | Raised / eligible crofts | Two separate banks | Cave stairs retained on raised maps | Upper cells |
| --- | ---: | ---: | ---: | ---: |
| 1 | 2 / 11 | 0 | 2 | 20 |
| 17 | 3 / 10 | 0 | 0 | 48 |
| 65 | 5 / 10 | 1 | 3 | 64 |
| 1729 | 3 / 9 | 0 | 0 | 37 |
| 88041 | 2 / 8 | 0 | 1 | 14 |
| Total | 15 / 48 | 1 | 6 | 183 |

These are sampled ordinary crofts, including work parties. Hunt assignments were checked for exclusion. The other 33 eligible crofts stayed flat. The comparison covers two meadow and two croft locations in live play, not every seed or season.

## Flower Meadow field check

Same 2,353 visible rows at the fork and 2,203 in the crescent as in Bellflower. From (52,18) walk east over the low step at (53,18), cross behind the lilac flowers and go down the front steps at (56,20). Turn at (56,21) and retrace to (52,18). All 14 moves advanced normal turns.

| Bellflower / final pass | Writes per paint | Mean paint ms | Fog cells | Fog uploads |
| --- | ---: | ---: | ---: | ---: |
| Fork arrival | 7497 / 7497 | 10.80 / 11.55 | 2000 / 2000 | 1 / 1 |
| Three steps east | 462 / 462 | 3.21 / 3.25 | 127 / 127 | 3 / 3 |
| Inventory return | 7470 / 7470 | 5.02 / 4.55 | 0 / 0 | 0 / 0 |
| Crescent arrival | 6933 / 6933 | 5.98 / 6.26 | 2000 / 2000 | 1 / 1 |
| Three steps west | 294 / 287 | 2.94 / 3.00 | 15 / 15 | 2 / 2 |

The matched idle intervals had 601 and 609 frames respectively, with no cell paints or fog uploads. The grass is drawn into the existing cached tile atlas. The new shading has no idle work.

## Fallow field check

Matched 2,170 visible records at the gate and 2,087 on the island by location, kind and body state before and after, ignoring instance numbers from separate generations. The private comparison uses the flat generator from the previous release. The recorded run includes both sides of each bank, an inventory round trip and a staged late light check at 46,260 ticks on the berry bank.

| Flat / final pass | Writes per paint | Mean paint ms | Fog cells | Fog uploads |
| --- | ---: | ---: | ---: | ---: |
| Gate arrival | 6769 / 6786 | 6.66 / 14.63 | 2000 / 2000 | 1 / 1 |
| Three steps east | 376 / 375 | 3.75 / 4.85 | 227 / 227 | 3 / 3 |
| Inventory return | 6959 / 6955 | 4.02 / 4.60 | 0 / 0 | 0 / 0 |
| Island arrival | 6468 / 6505 | 5.10 / 8.09 | 2000 / 2000 | 1 / 1 |
| Three steps west | 293 / 297 | 3.04 / 3.68 | 277 / 277 | 3 / 3 |

Both idle samples had 608 frames with no map paints or fog uploads. The raised maps cost more to enter in this sample, particularly the small gate. Timings varied with other work on the machine. No speedup is established. A step still checks 2,000 cells. The existing shutdown warning about a ComputeBuffer remains.

![Too heavy, making room and returning to the crate](Swap.png)

**Crate.** From (38,17), walk east twice then south twice to the square beside the crate. The four-pound dagger was two pounds over the carrying limit. The first attempt left it in place. Store two pieces of dried meat, take the dagger, save on the bank. Continue restored all 2,089 visible rows and the same two pieces of meat. Walk east to (46,19), back up and out to (38,17). Storage did not need a map paint or fog upload.

![Berries on the bush and after picking](Harvest.png)

**Fruit.** From (60,7), cross the west stair and face south at (63,7). The bush yielded one wild berry. The fruit disappeared while the leaves remained. That turn checked the full map, made 553 writes and did not upload fog. Walk to (69,7) and return to (60,7). At dusk, the crest is fainter against the stubble.

![Sack before and after taking the contents](Sack.png)

**Gate.** A fresh walk from (31,13) up the west side reached the sack. Dried meat and four coins came out. The purse went from 31 to 51 drams. The sack flattened. All 2,181 visible rows matched after Continue. I walked down the front stair into the gap at (35,16) and saw a sari-snake on the other stair. Back on top, the snake missed. A counter hit for nine, then a dagger hit for five. The player gained 42 XP, reached level two and walked west off the bank to (31,13).

![The snake on the stair, on the top, and the aftermath](Encounter.png)

**Existing world.** Continue from the old flat thorn island matched all 2,087 visible records. The route to the crate still crossed the original field at ground level.

**Harvest reload.** All 1,756 visible rows matched on return. The harvested bush stayed bare. The eastward crossing from (60,7) to (69,7) remained open.
