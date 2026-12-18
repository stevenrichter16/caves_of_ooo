# Grovelands • walking through a living hedge

December 18, 2026. Desktop Unity at 1440 × 900. The comparisons use seed 65 in an isolated Mac player. The hedge comparison has the old view above the new one. The wider landscape comparisons put the old view on the left. The gameplay images are straight crops, with nearest-neighbor enlargement for some details. Rain, time and arrivals were controlled. The player walked, attacked, opened the action menu, harvested, saved and continued through the game's own input.

## What matters on foot

The Grovelands generator keeps broad approaches open for travel, then places trees, walls and bushes in thicker vegetation. The formation builder also plants lines of solid fruiting bodies. The starting screen showed low rope shapes at the edge of a clearing, identical three-blade tufts, small purple twists and green quotation marks. Those stand for a destructible obstacle, a walkable bush, a second solid obstacle and a harvestable healing plant. The ground gave little indication of how the openings fit together.

- [Composition plan](../../../../Assets/Scripts/Gameplay/World/Generation/GrovelandsCompositionPlan.cs) and [composition builder](../../../../Assets/Scripts/Gameplay/World/Generation/Builders/GrovelandsCompositionBuilder.cs) supply the old approach and canopy pattern. The background treatment interpolates corners across actual disclosed grass. Nothing in the plan can create, clear, detect or reveal a wall, plant, resource, road, service or hazard. The paths are a record of wear, never a routing guarantee.
- [The sign at the grove-edge](../../../../Lore/Codex/11_ChoirGroveSign.md) leaves the grove open to walkers and distinguishes the seep and the red growth. [Objects](../../../../Assets/Resources/Content/Blueprints/Objects.json) describes violet shelves over ochre, and mendleaf closing when it rains. Preserve the distinct red harvestable and usable water.
- The art study used the live hedge at (19,9) in (6,1). The input and brief are in briarMedia in the private run SoddenShale20261217. The study image is exec-2e96bf6f-1510-4298-87a9-27cd43ab0b53.png in the thread. Its thin meandering trail and detailed shelf gills were useful for color and scale. The playable version draws its own 16 × 24 forms and follows the actual reserved approaches. A first build still looked like fence posts, had regular lines of leaf litter on boundaries, and spent too much time asking Unity which texture each grass tile used.

## What changed

On eligible woodland grass, adjoining tiles share corner values for cool moss, grass and worn soil. The renderer caches the pattern for the zone and world seed. Existing cover, water and special ground keep priority. Bushes use eight fern shapes with wind poses. The fruiting bodies have eight shelf shapes. The braid uses the known neighboring walls and existing damage stages. A cut leaves two live ends around the opening. Exposed mendleaf closes in rain. A weather change can refresh those visible plants while the player stands still.

![The same hedge at two steps of zoom before and after](grove.png)

At (19,9) in (6,1), walk north into the live wall at (19,8). Its 14 HP fall through 13, 8, 3 and 1. One more blow removes the middle. Walk through, open inventory, return and zoom out. The opening and the shadow beyond it changed with sight. The GIF starts with real-time fern motion, then condenses captured stages of the fight and walk.

![Time-compressed cut and crossing](cut.gif)

At normal zoom, the broader strip of exposed earth follows the original approach. The blue brine pool retains its straight edges. The pipes and trees stay in place.

![Dry grove at (28,9) in (6,1)](dry.png)

![Rainy north beds in (6,2), with marks replaced by folded plants](north.png)

At (41,7) in (6,2), use C, north, Enter on the plant at (41,6). The game awarded one mendleaf sprig. Save and Continue. The three views below show five plants, four after harvest and Continue in another shower, and four opening in the dry. The missing plant was the one immediately above the player. The controlled time change also changed the light.

![Rain, harvest, dry air](mendleaf.png)

A controlled approach put the player at (37,8) by a naturally present sari-snake. A dagger strike north dealt 11 damage, leaving 3 HP. The pale outline and hit flash stayed visible in the rain.

![Threat and hit in the wet clearing](strike.png)

![The route past the columns in (6,3)](southern.png)

![Fruiting bodies along the water in (7,3)](bend.png)

## Replay and limits

The prior reference was crownProduct at 169f350fd. The new foreground player was briarFinal. Both used the private save crownChopped. No player save, preference or release was replaced. The Canopy desktop release predates this work.

- The paired runs briarBefore and briarShow start with 1,641 matching records in (1,1). The controlled arrivals follow (5,1) in rain, (6,1) in rain then dry at tick 18,060, (6,2) at 19,200, (6,3) and (7,3). Normal movement included three steps north, the break and crossing, and steps east, south and west in the new areas.
- Compared disclosed cell records sorted without transient IDs. Matches include the opening (1,742), rainy (1,768), dry (1,581), hedge approach (1,231), garden (1,562), columns (1,210) and bend (1,889). A Mosshulk or Shambler wandered differently in some intermediate captures. These checks cover the sampled scene, not every internal simulation state.
- Continue in briarTestRain matched all 1,561 sorted records including IDs from briarShow after saving at tick 19,220. With the camera fixed, set dry, wet and dry regional windows at 26,290, 26,460 and 27,060. The last two clock changes had no forced scene refresh. Each transition evaluated 19 cells, recorded 28 writes and zero fog uploads. A 121-frame idle sample between them had zero zone paints.
- Inspect the remaining regular dashes near the compost and the stake-like columns by the seep. The worn strips still look broad and some shelf groups line up very regularly. Named sites, lairs, deeper floors, all weather combinations and long sessions remain outside this check.

## Desktop measurements

These are single matched captures of the renderer counters. A write is a recorded rendering operation. The figures exclude other Unity work, including animated overlays. Neither frame rate nor a general speed improvement follows from them.

| Event | Cells before → after | Writes before → after | Average ms before → after | Fog uploads before → after |
|---|---|---|---|---|
| Initial idle | 0 → 0 | 0 → 0 | 0 → 0 | 0 → 0 |
| Arrival in (5,1) | 2,000 → 2,000 | 5,442 → 5,442 | 4.48 → 6.31 | 1 → 1 |
| First cut | 2,000 → 2,000 | 5,163 → 5,166 | 2.49 → 4.10 | 0 → 0 |
| Final cut | 2,000 → 2,000 | 5,203 → 5,203 | 2.67 → 4.07 | 1 → 1 |
| Step through | 2,000 → 2,000 | 3,157 → 3,173 | 8.58 → 10.26 | 1 → 1 |
| Return from inventory | 2,000 → 2,000 | 5,577 → 5,577 | 2.25 → 2.96 | 0 → 0 |
| Arrival in (6,2) | 2,000 → 2,000 | 4,884 → 4,884 | 5.61 → 8.02 | 1 → 1 |
| Harvest using C | 2,000 → 2,000 | 4,639 → 4,639 | 2.62 → 4.64 | 0 → 0 |
| Direct corpse pickup | 2,000 → 2,000 | 4,950 → 231 | 3.06 → 3.36 | 0 → 0 |
| Six alternating steps, per paint | 2,000 → 2,000 | 1,114 → 1,123 | 4.61 → 4.08 | 1 → 1 |
| One turn waiting | 56 → 63 | 12 → 16 | 3.00 → 3.37 | 0 → 0 |

The last three rows come from the matched briarPickOld and briarPick replay in (1,1). Picking up a venom gland through the pile menu, then the corpse directly, left grass at (56,12) in both. Direct pickup now preserves eligible floor tiles but still honors any stronger reset, checks visibility and updates the final tint. An extra 401-frame idle capture of the moving ferns had zero zone paints or fog uploads. Several full passes measured slower. Profile those separately, especially the camera change and ground reset on menu return. The pre-existing ComputeBuffer disposal warning on exit remains open.

## Verification

Unity EditMode briarGate finished with 657 passes, zero failures, skips or inconclusives and zero compile errors. This is a targeted selection. It includes the seven new understory cases covering connected edges in both palettes, damage and neighbor removal, distinct solid and walkable forms, floor and water separation, pickup reuse, shelter, weather and harvest. The first wider run caught the new vine sheet shifting existing join columns. Aligning the first intact join to column zero restored that contract. Regression coverage includes the opening, fields, fog, rain, marshes, sand, drops and Grovelands.

Private evidence is under SoddenShale20261217 in the verification runs folder. The only current comparison player needed for the next pass is briarFinal. The four held seasonal draft files matched their archived copies when this comparison closed.
