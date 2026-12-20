# Holloway · the northern Spread, revisited

[Watch the field walks](Holloway.mp4) · [Earlier Gleanbank pass](../Gleanbank/README.md)

These are the same four seed 65 farms. Each pair shows Gleanbank first, then the revision, cropped at native scale. The isolated desktop player used the same origin save, staged daylight at tick 39660 and controlled arrivals. The field, kitchen and hedge placements come from normal fresh generation. No personal save was used.

## (8,0) · Cart lane and threshing barn

![The old sack mound and the new threshing floor above the lane](west.png)

The stair at (60,14) leads to the loading floor. The north wall backs five bays of real planks and canopy panels. An empty woven basket accepts items under cover. A farm dog, an empty waterskin, a cistern and the original sack share the work area. Continue across the two planks over the wagon lane to the south crop rows, then leave at (72,20). The lower lane still runs straight through. Both of the grazer's assigned rows stay below. The barn occupies 71 solid upper cells including the fields, plus two span cells.

## (9,0) · The hedge crossing

![A bridge over the hedge and a second route beside the overturned cart](crossing.png)

The north crate now sits beside an east–west shortcut. Cross from (37,7) to (46,7) without cutting the hedge at (40,7). The boards also clear the far side so the hedge can be worked from below. Removing the hedge opens a second way through. Farther south, a packing aisle follows the inside edge of the hedge from the crate to the east stair. Its stairs are at (48,17) and (56,19). The cart and sack stay on the ground.

## (10,0) · Orchard kitchen

![The old wayside oven and the new orchard kitchen](kitchen.png)

Walk up from the public road at (19,11) to stand between the cook and the oven. The same merchant keeps their inventory and can leave the kitchen. The existing masonry supports a counter with separate floor and roof sections. The orchard has four actual berry bushes and a three-draw cistern. The west stair at (10,8) leads back into the field. The bed, chair, freight crate and steam vents stay below. The connected town kitchen and its shipment jobs are excluded.

## (11,0) · Wheat, salt and heat

![A grain row with distinct approaches to coals, brine and the road](east.png)

The 32-cell terrace follows the wheat and draws back from the brine pool. Come up from (42,11), harvest from (39,7), then take six steps to (37,3) by the cooling coals. The east flight at (45,6) serves the pool. The second ripe row, hatchet and cave mouth remain on lower ground. The generator checks the exact grain selected by the cooking encounter. Its route must fit the eight-step cooking limit and the sixty-pass budget from all four entrances. If the fit fails, the ordinary terrain stays in place.

## Field notes

![Crossing the loading lane on the bridge, then passing below](routes.png)

Two trips in (8,0). At the barn the game offered storage in the basket and pickup on the skin. The lower trip passes through the same coordinates as the crossing. In a separate test, the two squares held different actors at the same time.

![The player over the hedge and in the southern aisle](hedge.png)

The two yards in (9,0) have different jobs. The northern one supplies a shortcut over a sight blocker. The southern one is the simpler of the two. It links the crate to the east end of the hedge, with the scattered wreckage kept on the low side.

![Cooking coals with a finite burn time and the harvested grain](coals.png)

The eastern terrace produced one sheaf. I walked it down the west steps and cooked it on the ground with about 48 turns of heat remaining. In a second branch, Continue restored the cut row and the grain in the pack. The visible surveys matched exactly across all 2,323 rows. I walked down, staged arrival in the adjoining chunk and cooked it in the upstairs oven. I could also talk and trade with the wayside cook there. I opened the conversation and checked the offer, without completing a purchase.

The first live counter visit caught two problems. Following an explicit cooking command looked for the target on the ground. After correcting that, the canopy tied with the oven for display priority, hiding the fixture while it could still be used. The kitchen now assigns the canopy to the structural layer. Checks cover the selected owner on generation and reload.

![The oven and the cook, then a sari-snake on the orchard path](counter.png)

![The sheaf goes into the upstairs oven](oven.png)

The corrected counter was also checked in a fresh generation of the same farm. I cooked another sheaf and asked the cook about the oven. The game offered trade. A staged sari-snake at (10,9) took five damage from a thrown dagger and followed me up the west stair to (13,8). A separate marlback scrabbler already in the chunk reached and killed the cook during the fight. The cook left food on the serving square. The new kitchen is a working stop exposed to local wildlife. Merchant survival deserves further play across other seeds.

![Before and after picking fruit and drinking three times](garden.png)

The lower right bush loses its fruit after gathering. The original three charges run out and the blue water disappears. A fourth draw was rejected in the automated test. Continue restored all 1,941 visible rows from this dry orchard, including the spent bush. Only Examine remained available at the cistern. I left down the west stair.

## Scope and checks

All 267 selected Unity EditMode tests passed in the isolated fourth verification project. The four northern farms, in order, have 71, 36, 45 and 32 foundation squares, plus the two crossings above existing ground. The checks include all eleven stair pairs with normal movement, a temporarily occupied foot and a return route, saved upper positions, attempted permanent blockers, protected foundations, removing individual building sections, sight, cooking, residents and the three real charges of water. The cart lane and canopy have separate collision and cover checks.

| Survey | Generated | Raised | Limits |
|---|---:|---:|---|
| Last Gleanings and Cooling Work Patch on Field Strips, seeds 1, 17, 64, 65, 777 | 87 | 2 | Both fits were on 65. Other fields still need a wider range of jobs and routes. |
| Hedgerow yard survey, seeds 1, 17, 65, 1729, 88041 | 122 | 53 | 16 paired sites. This includes earlier yards, which still need individual review. |

The survey counts measure fit in the generators. Only the four addresses above were walked for this revision. The prior Gleanbank harvest save matched all 2,324 visible rows. The west stair was still at (37,9) and worked on foot. Existing visits keep their previous layouts. In particular, an old Gleanbank farm will not grow a building when loaded. The new layouts apply when an unvisited chunk is first generated.

## Desktop rendering

The same origin, camera and four arrival points were replayed in the earlier Gleanbank player and the final isolated player. The first build of this revision supplied the barn, crossing and coal clips. The orchard clips and these final measurements follow the canopy correction and the concurrent tool animation update. Walks use movement keys between staged arrivals. The enemy by the orchard stair was introduced for the pursuit test. Menu and result frames are held for readability.

| Observation | Gleanbank | Holloway |
|---|---:|---:|
| Map draws and fog uploads over 671 idle frames | 0 / 0 | 0 / 0 |
| Writes per step on the eastern lane, four steps | 366 | 354 |
| Average measured map time per step | 5.63 ms | 4.97 ms |
| Harvest writes and map time | 304 / 5.15 ms | 304 / 5.32 ms |
| Inventory return writes and map time | 7,203 / 6.31 ms | 7,203 / 6.73 ms |
| Arrival writes, west to east | 7,302 / 6,665 / 6,561 / 7,351 | 7,447 / 6,697 / 6,737 / 7,303 |

Each arrival uploaded fog once. Movement, harvest and returning from inventory uploaded none. Each still checked 2,000 cells per draw. Some arrivals cost more. These short samples do not establish a speedup. The existing ComputeBuffer warning appeared at shutdown. This was not a long memory soak.
