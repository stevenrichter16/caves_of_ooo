# Gantry map comparisons

The west and north views use ordinary chart Look on copies of each traveler's pristine Gantry save. The cursor moved from the traveler to the adjacent cell. Both characters stayed inside Gantry at game tick 110. The four frames use gameplay revision `ee83af8c0`. These are directed comparisons. The players’ own decisions appear in their journals. [Save identities and checksums](../technical/release-starters.tsv)

| Seed | Gantry (7,8) | West (6,8) | North (7,7) |
| --- | --- | --- | --- |
| 84 | [Chart](84-start-chart.png) · [After Continue](84-saved-start.png) | River, wetland, fields, road. The three visible signs leave fields to Look. [West](84-west-look.png) | Wetland, woodland, road. [North](84-north-look.png) |
| 137 | [Chart](137-start-chart.png) · [Ground](137-start-ground.png) | Woodland, road. [West](137-west-look.png) | River, woodland, road. [North](137-north-look.png) |

At seed 84, a directed ground check on the preceding gameplay revision found a cut emberwheat row in the western field and a harvestable stalk in the northern cell. The latter had too few crop tiles to qualify for a field sign. [Western row in Look](../controls/84-west-field-look.png) · [Northern stalk in Look](../controls/84-sparse-crop-look.png) · [Harvest message](../controls/84-sparse-harvest-result.png)

## Cinderhold save and Continue

Wayfarer A chose to stop at the campfire. The coordinator used F5, closed Play, and chose Continue from the new title screen. The same character returned at tick 900 with 40/40 HP. The player supplied their recollection before receiving another frame. [After F5](84-rest-before.png) · [First frame after Continue](84-rest-after.png) · [Tick and save receipts](../technical/release-84-journey.json)
