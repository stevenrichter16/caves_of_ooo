# Cairn · three Grovelands cave entrances

[Watch the 24-second walk](Cairn.mp4) · [Olderdeep](old.png) · [The Deepest Cathedral](cat.png) · [Ginmere](gin.png)

The original surface entrances missed the forest art. Olderdeep still showed black tiles with crosses. At the Cathedral the pools were blue squiggles on black. All three now use the woodland floor, trees, hero, wildlife and water. The exposed ring has its own joined masonry and low, broken ends. Fitted sandstone marks the pilgrimage court. Dark seams cross the stone at Olderdeep. Ginmere has pale silt flecks on solid ground. The stones end at unseen cells.

![Olderdeep, before above and after below](shelter.png)

![Cathedral, before above and after below](pilgrim.png)

## Foreground walks

Each comparison shows the older build above the new one, at the same camera and clock. Private seed 65, starting at (7,8). Controlled map arrivals in order at ticks 39660, 39700 and 39740. The frame crops are from a 1440 × 900 window at ordinary desktop scale. The video enlarges selected areas, joins separate walks and holds some frames. The test driver set up the arrivals, time, visibility for inspection and starting positions on clear ground. Movement, climbing, opening the basket, taking food, using the cave stairs and fighting used regular game inputs. Rain came on during the walks.

| Court | Upper cells | Enter from ground | Leave at ground | Use |
|---|---:|---|---|---|
| Ginmere (2,7) | 29 combined | (21,7) and (50,6) | (14,4) and (43,5) | Hollow logs beside the brush |
| Olderdeep (4,6) | 74 combined | (2,14) and (39,19) | (13,18) and (28,22) | Sheltered baskets beyond the court |
| The Deepest Cathedral (5,4) | 65 combined | (42,23) and (39,2) | (51,19) and (30,5) | A log and a basket on opposite sides of the aisle |

At (37,4) on the pilgrim bank the basket to the west held honeycomb and ember-fruit. Took the honeycomb and saved at tick 40430. Continue matched all 2,223 visible rows and left only the fruit in the basket. Walked down to (30,5) on the other side, tick 40510.

![Above, standing beside the basket. Below, leaving by the opposite stair after Continue.](basket.png)

Walked onto the stair at (52,12) in each court, descended one floor, then returned using the up stair. The first Cathedral room underground still shows the older plain floor and dark tiles. Underground graphics remain a separate job. At Ginmere a thrown dagger hit a spore shambler for 4 damage. Stepped south as its tendril lash went west. The traveler kept 40 HP.

## What changed on fresh generation

Only the three named surface mouths participate. Keep each central court, approach lanes, the lower stair and dry routes to the map borders. Fit banks around existing supplies, separated by ground, with two stairs per bank and storage still at ground level. Where no initial layout fits, one loose container may move up to five cardinal steps within its original quadrant. Keep contents, undo rejected moves and decline unsafe rises. Leave buildings off these approaches. The [liquid study](../../../DesignLab/GROVELANDS-SEEPS.md) is a proposal only.

Across seeds 1, 17, 64, 65 and 777, all 15 populated entrances retained a reachable cave stair. Two had a single bank and 13 had a pair, totaling 28 banks and 886 upper cells. The first attempt at seed 1 Olderdeep placed no bank. The fallback now fits eight usable cells around a stocked log. Seed 65 tests also block a stair with a snake, use the alternate path, reject permanent obstructions and support removal, reload stock and test descent. Other seeds can still decline a bank. Moving creatures can occupy a step temporarily.

## Verification and cost

The initial art-only pass matched the 6,711 visible records by position and state ignoring runtime IDs across the three old layouts. Reopening a save from the older build in the final test player preserved all three flat visits, with exact comparisons of 2,183, 2,305 and 2,223 records including IDs. The 49 focused tests and the 752 broader tests passed, with 774 distinct cases across the runs.

The day and dusk atlases reuse the existing pipeline with 36 floor and 96 connected rim frames per atlas. At 16 × 24 the sheets grew from 512 × 9,936 to 512 × 10,128. No idle paints or fog uploads across 339 baseline and 340 new sampled frames.

| Instrumented segment | Windrow | Cairn |
|---|---:|---:|
| Three arrivals, median render time and writes | 33.19 ms / 6,893 | 12.49 ms / 7,080 |
| Four steps at Ginmere, mean per render | 33.09 ms / 6,746 | 10.02 ms / 207 |
| Return from inventory | 34.60 ms / 6,730 | 11.83 ms / 6,786 |

New arrivals upload fog once per court, three uploads against zero on the old fallback. Neither movement sample uploaded fog. Each step still checks 2,000 cells. Two incremental combat passes averaged 12 cells and eight writes with no fog upload. These short observations cover different rendering paths and variable local load. They do not establish a general speedup or long-term memory stability. The existing ComputeBuffer warning remains on exit.

Private records under SoddenShale20261217 include cleftBefore, cleftStone, cleftTrail, cleftBack and cleftOld. Discarded the cleftBanks trial after a Unity serialization assertion produced an empty blueprint catalog despite a successful build result. The replacement loaded 868 blueprints. Preserve the pre-change, ground-only, fresh and stocked saves.
