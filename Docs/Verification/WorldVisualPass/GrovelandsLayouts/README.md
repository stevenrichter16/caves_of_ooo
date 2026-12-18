# Four Grovelands layout studies

Seed 65 • private foreground Unity mockups • December 18

**Current layout above, proposed layout below.** Each pair uses the same player location, clock and camera within one run. Follow the wide links for more of the surrounding land. These are actual staged playfields. They have no effect on new games or existing saves.

The biggest improvement comes from composition. A player can see which direction leads to a useful object, take a direct path, or step off it to explore an alcove. Adding more pickups would obscure whether the change in placement worked.

## 1. Tendril Fen at (7,3)

[Wide comparison](fordDesk.png)

![A split channel and the proposed southern pool](braid.png)

**Keep the landing and southern water.** The first layout puts almost all the water north of a long open road. A basket sits in the water. Both speaking tendrils stand in the shallows. The revised banks bring a narrow tongue of land within speaking distance, with the red growth near its entrance. Two vents and a second body of water give the southern walk a purpose. Leave a broad route between the banks.

The draft moves 173 of the 272 water cells. It also loses some of the looping shape of the old northern channel. I would restore more of that fork in a generation experiment. Two residents should feel like neighbors along one old watercourse.

![A step to the bank and the actual chat choice](visit.png)

A first arrangement stranded one speaker. Another left a basket on a tiny island and a log on the approach. In the final arrangement, from a controlled start at (21,10), the player stepped north and could use Chat with the speaker at (21,8) from dry land. Both tendrils and all four baskets have dry approach space.

## 2. Fruiting Wall at (7,4)

[Wide comparison](shelfDesk.png)

![From three parallel racks to staggered stands of fungi, sheltering a side path](ribs.png)

**Keep the broken curves.** The original produces three evenly spaced racks in several parts of the same chunk. I tried long right angles. They looked built and screened off too much of the west. The shorter bends in this version make separate pockets on opposite sides of the path. The sack in the lower pocket is visible from the road. The two mosshulks start apart, away from the main line, instead of sharing the far corner. The sari-snake remains among the northern growth. Leave enough view into each pocket to decide whether to enter.

From a staged position at (35,12) I struck the cuttable section with a movement key. The [separate combat test](../TendrilFen/README.md) shows the new damage and clearance states on the original map. I would test this mockup further for enemy pursuit around the two corners.

## 3. The spring grove at (6,5)

[Wide comparison](ringDesk.png)

![An open ring around the water with interrupted arches of living columns](grove.png)

**Keep the open ring.** The outside trees follow the curve of the 19 columns. The speaker now stands beside the southern approach. The water, eastern sign and camp stay where they were. I moved the red growth west of the seep and the snake out of the entrance. That makes the water and the speaker the first things a visitor sees. It also puts more danger on the west flank. Standing beside the seep still offered water, with 40 units remaining.

For variation, keep at least two broad interruptions in the circle. Different stands should be able to feel young, mature or overgrown without rotating the roads away from the neighboring chunk.

## 4. Composting Field at (6,2)

[Wide comparison](bedsDesk.png)

![The old scattered lines of compost and the proposed sheltered rows](bedsview.png)

**Try the windbreaks, keep refining the beds.** These are supposed to be eerily straight. The [formation builder](../../../../Assets/Scripts/Gameplay/World/Generation/Builders/GrovelandsFormationBuilder.cs) deliberately makes them traversable. The proposal gathers the low strips into smaller plots on each side of the route. It puts a fallen beam at the west end and the basket near the eastern plot. The camp, crops and buried cache stay put. The shamblers are split between growing areas. I stepped east and back in the center.

This is the weakest draft. The trees lend scale, but some compost still looks like a short fence. I would try a broad, dark soil bed beneath the straight runs and compare it with this one before committing to that arrangement.

## How the comparison was checked

An isolated verification player moved existing objects in memory. The runtime game and generator were unchanged. The studies used the latest terrain art for both frames. We controlled arrival and daylight and preserved normal fog. The comparison uses each layout's real view, so moving an obstruction can change visibility. Neither the private driver's relocation commands nor a new layout ship in the game.

Each layout has 80 × 25 cells. I compared all 2,000 positions before and after, including the underlying water, occupant types and reserved approaches. Each pair has identical totals by object type and water count. All four edge approaches in every layout connect back to the player's position on a simple four-direction dry path. This check ignores moving creatures, treats ordinary water as unavailable and leaves special coatings to their own rules. It establishes basic connectivity. A porter with a particular load may still have to avoid danger or pick another route.

| Sample | Occupant records excluding grass | Water cells | Largest empty interior square, in tiles per side | Connected edge approaches |
|---|---:|---:|---:|---:|
| Fen | 247 | 272 | 11 → 7 | 4 → 4 |
| Fruiting Wall | 300 | 0 | 10 → 8 | 4 → 4 |
| Spring grove | 396 | 1 | 10 → 7 | 4 → 4 |
| Composting Field | 458 | 3 | 7 → 7 | 4 → 4 |

The empty-square measurement excludes the outer two rows and columns. It looks for unoccupied ground without water or another coating and treats the player as an occupant. A smaller square is useful in these particular gaps. Do not optimize the world for this number. Sightlines, clear roads and occasional quiet ground matter.

The evidence is in the private SoddenShale20261217 run under boardMap, boardLayout, boardTwo, boardWalk and boardProof. The final four images come from boardProof. The earlier boardMap arrival survey includes two other wilderness chunks and the two town approaches. No town layout was moved. Test additional seeds, route safety, persistence and offscreen behavior before considering any production generation change.
