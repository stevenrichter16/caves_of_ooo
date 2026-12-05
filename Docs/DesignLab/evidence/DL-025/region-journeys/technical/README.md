# Regional and full-world terrain charts

Gameplay build `45071c532cf466a3415f54c70552da6be38560e9` added a full-world terrain chart to the regional sheet and compact overworld. The sheets share the same chart addresses. The native and managed figures below belong to this build.

| Verification | Result |
| --- | --- |
| Unity EditMode, 594 cases | 586 passed. Both parameter cases of `ActualWeaponsmithStockCanBeBoughtOnlyWithPaymentAndRefills` expected positive stock and got zero, the same failures recorded at the independent `7bbde1b69` baseline. Six per-biome allocation tests were inconclusive because their counter could not detect its positive control. [Candidate XML](unity-45071c532-clean.xml.gz) · [Baseline XML](../../technical/unity-7bbde1b69-clean.xml.gz) |
| Managed geography, 30 cases | All 30 passed. The selection covers matching shared road and river edges, walking actual paving from Sill to Gantry, terrain after Continue and reversed visit order, generated terrain against signs, the single-puddle control, and Grovelands composition. [Managed XML](managed-geography.xml.gz) |

## Matching the crossings to the chart

Subtract 30 from the old world-map zone column and 3 from its row to get the chart address. These offsets only place the 20 × 20 map inside its backing zone. Local on-foot coordinates belong to a different 80 × 25 grid. The three control cases below passed on this build. [Coordinate conversion](https://github.com/stevenrichter16/caves_of_ooo/blob/45071c532cf466a3415f54c70552da6be38560e9/Assets/Scripts/Gameplay/World/Map/WorldMap.cs#L396) · [Crossing test and seed cases](https://github.com/stevenrichter16/caves_of_ooo/blob/45071c532cf466a3415f54c70552da6be38560e9/Assets/Tests/EditMode/Presentation/Rendering/StoneFordPresentationTests.cs#L11)

| Seed | Old zone cell → current chart cell | Ground and prior play |
| --- | --- | --- |
| 84 | [36,10] → [6,7], northwest of Gantry | A genuine stone ford. One simulated traveler freely chose it on `588d0fe3c`. On `ee83af8c0`, a visitor asked to find a ford followed the pale paving, read “stone ford” underfoot and stepped onto packed road on the far bank. [Free recognition](../../player-84/view-007.png) · [Directed crossing](../../route-recheck/v-009.png) · [Far bank](../../route-recheck/v-011.png) · [Visitor’s words](../../ROUTE-RECHECK.txt) |
| 84 | [36,11] → [6,8], west of Gantry | The neighboring road touches water. The earlier corrected chart removed the crossing claim. Current Look lists river, wetland, fields and road. [Earlier west-cell check](../../../spread-map-expansion/final-checks/seed-84/08-release-grazing-west-look.png) · [Current western cell](seed-84/west-in-look.png) |
| 137 | [37,10] → [7,7], north of Gantry | A riverside road. In the earlier native check, local inspection beside the water read packed road. Current chart Look continues to show the road and river. [Cached surface inspection](../../candidate/137-cached-road-look.png) · [Current northern cell](seed-137/north-in-look.png) |

## What the earlier outings establish

On seed 84 the directed food-seeking visitor compared west and north. West had 308 crop-row tiles. Three other signs occupied the artwork, but Look listed fields and the visitor harvested there. North had two crop-row tiles, below the threshold of 40. The visitor found the two ripe stalks and left them standing. The choice was theirs within the assigned comparison. [Western Look](../../fields-exercise/view-004.png) · [Harvest](../../fields-exercise/view-012.png) · [Northern stalks](../../fields-exercise/view-014.png) · [First-person field journal](../../fields-exercise/journal.txt)

Between the earlier `ee83af8c0` journeys and `45071c532`, the gameplay-source changes are confined to input, help, camera and rendering. The geography generators, collision, ford eligibility and saved edition reader retain the earlier implementations. The earlier compatibility check matched 80 edition-1 plan/material signatures across eight seeds including unseen neighbors, and read copies of edition-0 and edition-1 saves without changing their hashes. [Gameplay source comparison](https://github.com/stevenrichter16/caves_of_ooo/compare/ee83af8c00fb7630e65119134ed23b51e3e20810...45071c532cf466a3415f54c70552da6be38560e9) · [Saved-edition checks](../../technical/compatibility.txt)

Those observations establish what is on the ground, what an earlier traveler recognized, and how the saved editions reproduce it. This candidate changes how a traveler can discover and compare destinations across a regional border. Evidence for choosing that view, deciding where to go, recognizing terrain on foot and using it on a return belongs to the new journeys. [Registered comparison](../README.md) · [Seed-84 terrain chart](seed-84/world-terrain.png) · [Seed-137 terrain chart](seed-137/world-terrain.png)

## Changes after the first journeys

The revised map explanation on `789988052` passed 271 of 277 native cases, with the same six inconclusive allocation-counter cases. The paired unfamiliar reader picked west on 84 and north on 137, and described following the bank after entering. Their answers give no fixed corner for the water. [Native results](unity-789988052-clean.xml.gz) · [Readers in their own words](../CHART-VISITOR.txt)

The seed-84 crossing and its riverside control were also exercised on this version. The directed visitor found and traversed the ford. The builder separately checked the road and water next to one another in the neighboring cell. [Native crossing and control](../FORD.md)

On `0b07fb57a`, the harvest cue and the world-map shortcut changed. The 653-case native run passed 645, with the same two weaponsmith stock failures and six inconclusive allocation-counter cases. The 77 managed interaction tests passed. A separate unfamiliar visitor at the northern edge of the Spread used Shift+V, L and Up to find Cinderhold without spending a travel turn. The regional margin remained blank. [Native XML](unity-0b07fb57a-clean.xml.gz) · [Managed XML](managed-interaction-0b07fb57a.xml.gz) · [Route choice and controls](../edge-reader/PLAYER.txt) · [Town found](../edge-reader/view-004.png)

On `0aff9d993`, the 654-case native run returned 646 passes, the two baseline weaponsmith failures, and six allocation-counter inconclusives. The regression for surveying the farm from Cinderhold passed. Rendering reads existing explored surfaces. The generation and save formats are identical to the earlier route comparison. The Mac build was verified for x86_64 and arm64 and installed as the Wilderness Pilot. [Native XML](unity-0aff9d993-clean.xml.gz) · [Paired foot-of-the-fire captures](campfire-charts/README.md)

On `5f5ac3b2b` the gate ran 658 cases. The five terrain, chart-key and readout regression cases passed, including both Look and travel and both generation variants for an unvisited or cached surface. The gate total was 650 passes, two established weaponsmith failures and six inconclusive allocation probes. [Native XML](unity-5f5ac3b2b-clean.xml.gz) · [Ground recognition with ordinary input](../BANK.md).

On `d1a927bd9`, changing the terrain shortcut label kept the native gate at 650 passed, the same two baseline failures and six inconclusive out of 658. The actual directed watercourse search opened the full terrain chart on its second input and reached the river on its first ground entry. [Native XML](unity-d1a927bd9-clean.xml.gz) · [Search decisions](../watercourse/PLAYER.txt).


On `7012acae02e1c359be0e92c2f2026459be005da6`, all 30 merchant pickup cases passed, along with 14 navigation discovery cases, the three map Look cases, all four ford presentation cases and the five ordinary loading-verge placement scenarios. Across the complete gate, 680 of 688 passed. The two pre-existing weaponsmith stock-refill cases failed and six allocation instrumentation cases were inconclusive. The old board and changed hint were also read in an actual seed-84 save. The same live selection survived resizing to 1024 × 768 and ordinary descent still used the traveler’s cell. The signed universal desktop player was installed. The two frozen outing-50 backup hashes matched after installation. [Final native XML](unity-7012acae0-clean.xml.gz) · [Board, screenshots and resizing](return-controls/README.md) · [Two new Gantry starts](../release-replay/README.md).
