# Haywater

[Watch the walks](Haywater.mp4) · [Address review](../Wayside/AddressReview.md#spread)

Seed 65, Spread row 3. Each comparison shows the earlier game above and the current game below. These are crops from the 1440 × 900 desktop player at its usual scale. The private player loaded a test save, set daylight, entered each zone and positioned the traveler on open ground for the comparisons. Travel between locations and the starting positions of walks were staged. Steps on the routes use normal movement.

## Ground before height

Both river cave entrances already existed. The renderer checked for reeds and draw stones in a meadow, then returned before it could select the approved ladder. A standing traveler could pass the entrance without seeing it. The field descent now resolves before that branch. Hidden and reskinned stairs still fail the material check. No entrance changed position.

![River bend descent, same saved world and camera](Descent.png)
![Eastern descent, same saved world and camera](EastDescent.png)

The original visits at (8,3), (9,3), (10,3) and (11,3) were saved before the patch. After the separate ground pass, Continue reproduced 2,350, 2,176, 2,161 and 2,254 entity survey rows at matched player coordinates. The pictures show the actual difference in that old save. The newer farm and river layouts below only apply on fresh generation.

## Mill orchard · (8,3)

![Orchard and millstone](Mill.png)

The oven, berries, chair and cistern follow the end of a crop strip. The first oven resolved to a generic pickup because the base blueprint only supplies scenery. This site now grants the same cooking action as a field kitchen. An ordinary oven elsewhere gains no new behavior. The approved field oven and millstone have dedicated day and night frames in the existing terrain atlas. The way down beside the millstone is close to the road. The east steps come out toward the cave. Last Gleanings keeps its original ripe rows and grazer.

## Drovers’ crossing · (9,3)

![Camp and river route](Camp.png)

![Take an empty skin, fill it at the spring and leave as the flow stops](Spring.gif)

The bedroll, note, sack and fire stay on the bank. From camp, turn south toward the far reeds or east toward the water. The far end has a dry landing. The spring beside the east branch and its outlet below share six recoverable drams.

## Timber landing · (10,3)

![Timber and the new landing](Beam.png)

The hatchet is upstairs, the beam below. The outlet falls into the real channel beside a short timber pier. A previous fit closed the square east of the beam. The upper stair now starts one tile further east so the work area opens north as well. The draw stone remains at (33,15).

## Harvest station · (11,3)

![Grain plot, hedge crossing and rest stop](Shed.png)

The two rises share the working lane. The western span leads across standing thorn to the harvest. At the east end the room has connected stone walls, two side doors and a door opening onto the front apron. Timber, rush matting and flags separate the bed, chair and storage. The cistern and empty skin stay outside. A wider corner keeps the square behind the cistern reachable. The brine, pipe and cooling work remain below.

## What the player changed

At (10,3) the traveler climbed the northwest steps, took and equipped the hatchet, descended and cut the fallen beam for two pieces of salvaged timber. The first playable version projected a plank over the beam. The version pictured here shifts the plank row toward the reeds and leaves both the beam and the ground immediately north of it visible.

At (9,3) the traveler took a wickrush candle on the way to the far bank, descended there, turned around and climbed back. The second arm led to the empty skin and a raised spring. The traveler filled the skin and left by the east steps. The stream and splash ceased on the last transfer.

| Observed moment | Raised pool | Recoverable in the river | In the new skin |
|---|---:|---:|---:|
| Arrival | 6 | 0 | 0 |
| After filling | 1 | 2 | 3 |
| East steps | 0 | 3 | 3 |

The filled skin and the river hold the same six drams between them. Flow uses the existing game clock. The waterfall and moving water are presentation. The real source and receiver are separate entities on separate levels.

## Conditions and limits

The checks covered 221 completed eligible Field Strips and River Meadow entries on seeds 1, 17, 64, 65 and 777. The four new fits all occurred on 65. A camp requires a fire, sack, bedroll and an uninterrupted crossing. A timber landing needs a draw point, a fallen beam and a receiving channel. A mill needs the standing crop margin. The paired farm needs a long hedge, cart track, existing crop strip and pipe. If these elements or the final routes do not fit, the generator leaves the existing population alone.

| Seed 65 | Walkable areas | Upper cells including fixtures | Flights |
|---|---:|---:|---:|
| Mill orchard | 1 | 29 | 2 |
| Camp | 1 | 46 | 3 |
| Timber | 1 | 41 | 3 |
| Harvest station | 2 | 89 | 4 |

The tests walk both ways, put a snake at each foot to force another return, reject support removal and try wall placement after loading. They check all original reachable dry ground outside the foundations, edge exits, cave stairs, wall destruction, the oven’s cooking service before and after Continue, and suppression of hidden staircase art. All walking stays on the ground or one level above it.

The footage follows several verification visits. The river and harvest-station walks were recorded before the final oven correction. On the final build the player continued in the harvest station, revisited both rivers and also made a fresh four-location pass.

The player entered the raised room through the east door and saved at (47,5) on the upper level. Continue reproduced all 2,316 survey rows. The front door led onto the apron. On the other rise, a normal harvest put one emberwheat sheaf in the pack and left stubble. Returning to the rivers showed that the fallen beam was gone and the spring and plunge pool still held zero and three drams respectively.

In a separate fight on the ground, the player threw the recovered hatchet at a viper. The throw dealt three damage and bleeding dealt one more. A missed follow-up left the traveler open to a four-point bite. The test clock then advanced to night at the rest stop. The traveler climbed the east steps, walked to the cot and selected sleep until dawn. Game time advanced from tick 45,440 to 48,000 and health rose from 36 to 40.

On a fresh daylight pass, the player harvested one sheaf at (11,3), entered (8,3) through the test driver, climbed the southern steps, picked three wild berries, cooked the sheaf at the oven, then walked down the east steps and onto the cave entrance at (72,9). This tested the transfer of a real ingredient between work sites. It did not test the overland journey between the two zones.

## Rendering observations

Matched daylight entrances, steps and inventory return used the original and final isolated players. The timing column measures reported render work in milliseconds. The scene and number of active actors can change between visits. Arrival includes newly visible surfaces and the first entry can include cold setup.

| Operation | Writes per pass, earlier → final | Time, earlier → final | Fog uploads |
|---|---:|---:|---:|
| Mill entry | 7,375 → 7,455 | 21.36 → 35.68 | 1 → 1 |
| Camp entry | 6,696 → 6,804 | 5.72 → 10.82 | 1 → 1 |
| Timber entry | 6,632 → 6,730 | 5.78 → 7.15 | 1 → 1 |
| Harvest station entry | 6,976 → 7,287 | 8.14 → 11.42 | 1 → 1 |
| Four walking steps at (11,3) | 315 → 315 | 5.70 → 6.08 | 0 → 0 |
| Return from inventory | 6,980 → 6,972 | 7.20 → 7.78 | 0 → 0 |

Each version had zero tile passes and zero fog uploads in 604 idle frames across the four locations. The final berry harvest made 347 writes, cooking made 346, and neither uploaded fog. Movement and these local actions still examined 2,000 cells. The counters do not measure every GPU cost. Arrival was slower on this run. Repeated profiling and narrowing the broad scan are still open.

The terrain atlas has two additional occupied frames with no increase in its dimensions. The river equipment sheet uses one additional frame for the hatchet. No new per-frame redraw loop was introduced. The pre-existing ComputeBuffer disposal warning occurred once at exit in both the baseline and subsequent players. This pass did not establish long-session memory behavior.

## Verification scope

The 75-second video combines foreground test sessions and uses brief holds on outcomes. The night clock, starting positions and travel between maps are controlled. Inventory, climbing, attacks, gathering, cooking, water transfer and sleeping use normal actions. The two approaches to a flight are checked systematically in movement tests. The video shows selected routes.

The final player reloaded the four pre-change visits again. All 8,941 recorded rows matched. These comparisons cover entity and material surveys at matching coordinates. They do not compare every byte in a save. A first visit in an unexplored zone is needed to see a new rise. The old meadow stair fix also applies to earlier worlds.

The 306-case regression run passed 305 cases on its first run. The remaining check assumed every field bank had two or three flights. The revised Gleanbank test preserves that limit for older layouts, requires exactly two for the mill and four for the paired work sites, and checks for live harvestable berries at the mill. All 13 Gleanbank cases passed on rerun. The final set has 306 passing results. An earlier mill test started one square farther east and is excluded from this count.
