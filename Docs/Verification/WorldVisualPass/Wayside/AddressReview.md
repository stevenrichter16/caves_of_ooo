# Surface review · opening inventory

[World map and progress](../../../WORLD-VISUAL-PASS.md#address-review-after-the-overwrit) · December 19 · Seed 65

The earlier five biomes have 377 surface addresses. **169 generated an upper surface. 208 generated flat.** Those numbers measure geometry in one run. Only the ground comparisons and on-foot checks can close these rows. Keep the underlying visit map intact.

Each row came from a fresh detached world at seed 65, with normal population, in the isolated desktop Unity project. The inventory used the Pilgrimage Rim work on top of `64614233f`. It called `GetZone` once for each requested address, independently of the previous address. A later visit in a long-lived world can differ, especially around lairs and occupied approaches. This is a starting inventory for the review.

- **Layout** gives the ordinary formation selector where the address is eligible for the biome composition, including the Stump band. Named sites, mouths and known special builders take precedence. Check the final builder for seed-specific overrides and encounter variants.
- **Down** counts entities with StairsDown. **Top** counts supported upper cells, including any occupied or blocked cells. **Sections** counts groups of supports joined along a cell edge. Walls and doors can divide a section further.
- **Open / stairs** counts pairs with clear endpoints where the actual movement rule leads from the foot to the top and back. All 434 pairs passed that local check. A pair still needs a route from the surrounding map to every usable upper cell, a return after changes, and a reason to go there.
- **Ground** and **Play** record follow-up reviews. The geometry columns retain the opening measurements. For each comparison and route test, record seed, evidence and an explicit decision on any protected exception. Keep all active visits in their saved shape. Flat addresses need review before deciding whether to add a rise. Address-specific work should also check existing heights for usefulness and access.

| Biome | Raised | Flat | Multiple sections | Stair pairs |
|---|---:|---:|---:|---:|
| [Grovelands](#grovelands) | 19 | 24 | 2 | 42 |
| [Spread](#spread) | 25 | 117 | 7 | 64 |
| [Sodden](#sodden) | 19 | 44 | 3 | 44 |
| [Beating](#beating) | 88 | 19 | 18 | 212 |
| [Stump](#stump) | 18 | 4 | 18 | 72 |

## Grovelands

[Stillwater](../Stillwater/README.md) revisited seven Tendril Fens. Each Play entry gives the number of banks crossed on foot in the sequential player visit. The original geometry columns remain as recorded before this pass. [Bough](../Bough/README.md) covers the 13 Grove addresses, including two confirmed lairs. [Bract](../Bract/README.md) covers the 11 Fruiting Walls. [Windrow](../Windrow/README.md) covers the six Composting Fields. [Cairn](../Cairn/README.md) covers all three named cave mouths. [Bower](../Bower/README.md) covers Cinderhold and the protected Woven Doll. [Spindle](../Spindle/README.md) completes the review of Morrowfast. All 43 Grovelands addresses have a ground comparison and a play decision. The Woven Doll stays flat.

| Address | Layout or site | Down | Top | Sections | Open / stairs | Ground | Play |
|---|---|---:|---:|---:|---:|---|---|
| (0,0) | TendrilFen | 0 | 0 | 0 | 0 / 0 | [Compared](../Stillwater/north.png) | [1 walked](../Stillwater/README.md#foreground-walks) |
| (1,0) | Grove · Lair | 1 | 0 | 0 | 0 / 0 | [Compared](../Bough/a10.png) | [1 walked](../Bough/README.md#foreground-walks) |
| (2,0) | Grove | 0 | 10 | 1 | 2 / 2 | [Compared](../Bough/b20.png) | [2 walked](../Bough/README.md#foreground-walks) |
| (3,0) | FruitingWall | 0 | 8 | 1 | 2 / 2 | [Compared](../Bract/a30.png) | [2 walked](../Bract/README.md#foreground-walks) |
| (4,0) | CompostingField | 1 | 26 | 1 | 2 / 2 | [Compared](../Windrow/a40.png) | [1 walked](../Windrow/README.md#foreground-walks) |
| (5,0) | TendrilFen | 0 | 0 | 0 | 0 / 0 | [Compared](../Stillwater/head.png) | [1 walked](../Stillwater/README.md#foreground-walks) |
| (6,0) | FruitingWall | 0 | 0 | 0 | 0 / 0 | [Compared](../Bract/b60.png) | [1 walked](../Bract/README.md#foreground-walks) |
| (7,0) | Grove · Lair | 1 | 0 | 0 | 0 / 0 | [Compared](../Bough/c70.png) | [1 walked](../Bough/README.md#foreground-walks) |
| (0,1) | TendrilFen | 1 | 0 | 0 | 0 / 0 | [Compared](../Stillwater/west.png) | [2 walked](../Stillwater/README.md#foreground-walks) |
| (1,1) | CompostingField | 0 | 24 | 1 | 2 / 2 | [Compared](../Windrow/b11.png) | [1 walked](../Windrow/README.md#foreground-walks) |
| (5,1) | TendrilFen | 1 | 0 | 0 | 0 / 0 | [Compared](../Stillwater/pond.png) | [2 walked](../Stillwater/README.md#foreground-walks) |
| (6,1) | FruitingWall | 0 | 0 | 0 | 0 / 0 | [Compared](../Bract/c61.png) | [1 walked](../Bract/README.md#foreground-walks) |
| (0,2) | Grove | 1 | 0 | 0 | 0 / 0 | [Compared](../Bough/d02.png) | [1 walked](../Bough/README.md#foreground-walks) |
| (6,2) | CompostingField | 0 | 48 | 2 | 4 / 4 | [Compared](../Windrow/c62.png) | [2 walked](../Windrow/README.md#foreground-walks) |
| (0,3) | Grove | 0 | 10 | 1 | 2 / 2 | [Compared](../Bough/e03.png) | [1 walked](../Bough/README.md#foreground-walks) |
| (6,3) | Grove | 1 | 10 | 1 | 2 / 2 | [Compared](../Bough/f63.png) | [1 walked](../Bough/README.md#foreground-walks) |
| (7,3) | TendrilFen | 1 | 14 | 1 | 2 / 2 | [Compared](../Stillwater/fork.png) | [2 walked](../Stillwater/README.md#foreground-walks) |
| (0,4) | CompostingField | 1 | 44 | 2 | 4 / 4 | [Compared](../Windrow/d04.png) | [2 walked](../Windrow/README.md#foreground-walks) |
| (5,4) | the Deepest Cathedral | 1 | 0 | 0 | 0 / 0 | [Compared](../Cairn/cat.png) | [2 walked](../Cairn/README.md#foreground-walks) |
| (6,4) | Grove | 1 | 12 | 1 | 2 / 2 | [Compared](../Bough/g64.png) | [1 walked](../Bough/README.md#foreground-walks) |
| (7,4) | FruitingWall | 1 | 8 | 1 | 2 / 2 | [Compared](../Bract/d74.png) | [1 walked](../Bract/README.md#foreground-walks) |
| (0,5) | Grove | 1 | 12 | 1 | 2 / 2 | [Compared](../Bough/h05.png) | [1 walked](../Bough/README.md#foreground-walks) |
| (1,5) | TendrilFen | 1 | 0 | 0 | 0 / 0 | [Compared](../Stillwater/deep.png) | [2 walked](../Stillwater/README.md#foreground-walks) |
| (6,5) | Grove | 1 | 8 | 1 | 2 / 2 | [Compared](../Bough/i65.png) | [1 walked](../Bough/README.md#foreground-walks) |
| (7,5) | FruitingWall | 1 | 7 | 1 | 2 / 2 | [Compared](../Bract/e75.png) | [2 walked](../Bract/README.md#foreground-walks) |
| (0,6) | FruitingWall | 0 | 0 | 0 | 0 / 0 | [Compared](../Bract/f06.png) | [2 walked](../Bract/README.md#foreground-walks) |
| (1,6) | Woven Doll | 0 | 0 | 0 | 0 / 0 | [Compared](../Bower/doll.png) | Protected flat |
| (2,6) | CompostingField | 1 | 0 | 0 | 0 / 0 | [Compared](../Windrow/e26.png) | [1 walked](../Windrow/README.md#foreground-walks) |
| (3,6) | Morrowfast | 0 | 0 | 0 | 0 / 0 | [Compared](../Spindle/bridge.png) | [1 walked](../Spindle/README.md) |
| (4,6) | Olderdeep | 1 | 0 | 0 | 0 / 0 | [Compared](../Cairn/old.png) | [2 walked](../Cairn/README.md#foreground-walks) |
| (5,6) | FruitingWall | 0 | 0 | 0 | 0 / 0 | [Compared](../Bract/g56.png) | [1 walked](../Bract/README.md#foreground-walks) |
| (6,6) | Cinderhold | 0 | 0 | 0 | 0 / 0 | [Compared](../Bower/cinder.png) | 1 walked |
| (0,7) | FruitingWall | 0 | 0 | 0 | 0 / 0 | [Compared](../Bract/h07.png) | [1 walked](../Bract/README.md#foreground-walks) |
| (1,7) | Grove | 0 | 0 | 0 | 0 / 0 | [Compared](../Bough/j17.png) | [1 walked](../Bough/README.md#foreground-walks) |
| (2,7) | Ginmere | 1 | 0 | 0 | 0 / 0 | [Compared](../Cairn/gin.png) | [2 walked](../Cairn/README.md#foreground-walks) |
| (4,7) | Grove | 0 | 0 | 0 | 0 / 0 | [Compared](../Bough/k47.png) | [2 walked](../Bough/README.md#foreground-walks) |
| (5,7) | FruitingWall | 1 | 0 | 0 | 0 / 0 | [Compared](../Bract/i57.png) | [1 walked](../Bract/README.md#foreground-walks) |
| (0,8) | TendrilFen | 1 | 8 | 1 | 2 / 2 | [Compared](../Stillwater/tail.png) | [2 walked](../Stillwater/README.md#foreground-walks) |
| (1,8) | Grove | 0 | 10 | 1 | 2 / 2 | [Compared](../Bough/l18.png) | [2 walked](../Bough/README.md#foreground-walks) |
| (2,8) | Grove | 1 | 12 | 1 | 2 / 2 | [Compared](../Bough/m28.png) | [1 walked](../Bough/README.md#foreground-walks) |
| (3,8) | FruitingWall | 0 | 8 | 1 | 2 / 2 | [Compared](../Bract/j38.png) | [1 walked](../Bract/README.md#foreground-walks) |
| (4,8) | CompostingField | 1 | 0 | 0 | 0 / 0 | [Compared](../Windrow/f48.png) | [1 walked](../Windrow/README.md#foreground-walks) |
| (3,9) | FruitingWall | 1 | 9 | 1 | 2 / 2 | [Compared](../Bract/k39.png) | [1 walked](../Bract/README.md#foreground-walks) |

## Spread

| Address | Layout or site | Down | Top | Sections | Open / stairs | Ground | Play |
|---|---|---:|---:|---:|---:|---|---|
| (8,0) | FieldStrips | 0 | 0 | 0 | 0 / 0 | [Compared](../Holloway/west.png) | [1 walked](../Holloway/README.md) |
| (9,0) | Hedgerow | 1 | 11 | 1 | 2 / 2 | [Compared](../Holloway/crossing.png) | [2 walked](../Holloway/README.md) |
| (10,0) | Hedgerow | 0 | 0 | 0 | 0 / 0 | [Compared](../Holloway/kitchen.png) | [1 walked](../Holloway/README.md) |
| (11,0) | FieldStrips | 1 | 0 | 0 | 0 / 0 | [Compared](../Holloway/east.png) | [1 walked](../Holloway/README.md) |
| (12,0) | OldRoad | 1 | 0 | 0 | 0 / 0 | [Compared](../Waypost/road.png) | [Both levels](../Waypost/README.md) |
| (7,1) | Hedgerow | 0 | 0 | 0 | 0 / 0 | [Compared](../Waypost/shed.png) | [Both levels](../Waypost/README.md) |
| (8,1) | Fallow | 0 | 0 | 0 | 0 / 0 | [Compared](../Thornstep/ground.png) | [Harvest crossing](../Thornstep/README.md) |
| (9,1) | FlowerMeadow | 1 | 0 | 0 | 0 / 0 | [Compared](../Thornstep/bells.png) | [Garden and lane](../Thornstep/README.md) |
| (10,1) | FlowerMeadow | 0 | 0 | 0 | 0 / 0 | [Compared](../Larkspur/herbs.png) | [Dispensary](../Larkspur/README.md) |
| (11,1) | Fallow | 1 | 0 | 0 | 0 / 0 | [Compared](../Larkspur/croft.png) | [Cave and hedge crossing](../Larkspur/README.md) |
| (12,1) | RiverMeadow | 1 | 0 | 0 | 0 / 0 | [Compared](../Rillway/river.png) | [Spring and farm crossing](../Rillway/README.md) |
| (7,2) | Fallow | 1 | 0 | 0 | 0 / 0 | [Gate corrected](../Rillway/gate.png) | [Berry stand and hive walk](../Rillway/README.md) |
| (8,2) | Hedgerow | 1 | 0 | 0 | 0 / 0 | [Compared](../Bridleway/garden.png) | [Grain, berries and two crossings](../Bridleway/README.md) |
| (9,2) | OldRoad | 0 | 0 | 0 | 0 / 0 | [Compared](../Bridleway/road.png) | [Loading shed and watering stop](../Bridleway/README.md) |
| (10,2) | OldRoad | 0 | 0 | 0 | 0 / 0 | [Compared](../Sheafgate/road.png) | [Twin carriage yards](../Sheafgate/README.md) |
| (11,2) | Hedgerow | 0 | 0 | 0 | 0 / 0 | [Compared](../Sheafgate/honey.png) | [Hive beds and two crossings](../Sheafgate/README.md) |
| (8,3) | FieldStrips | 1 | 0 | 0 | 0 / 0 | [Compared](../Haywater/Mill.png) | [Mill orchard](../Haywater/README.md) |
| (9,3) | RiverMeadow | 1 | 0 | 0 | 0 / 0 | [Compared](../Haywater/Camp.png) | [Drovers’ crossing](../Haywater/README.md) |
| (10,3) | RiverMeadow | 1 | 0 | 0 | 0 / 0 | [Compared](../Haywater/Beam.png) | [Timber landing](../Haywater/README.md) |
| (11,3) | FieldStrips | 0 | 0 | 0 | 0 / 0 | [Compared](../Haywater/Shed.png) | [Harvest station and hedge walk](../Haywater/README.md) |
| (12,3) | Lampwell | 1 | 0 | 0 | 0 / 0 | [Compared](../Lamplight/Rim.png) | [Lamp house and recovery court](../Lamplight/README.md) |
| (8,4) | FlowerMeadow | 1 | 0 | 0 | 0 / 0 | [Compared](../Pollen/Crescent.png) | [Forage and cave supplies](../Pollen/README.md) |
| (9,4) | Fallow | 0 | 0 | 0 | 0 / 0 | [Compared](../Pollen/Loft.png) | [Trapper’s room and hedge gate](../Pollen/README.md) |
| (10,4) | Fallow | 0 | 0 | 0 | 0 / 0 | [Compared](../Pollen/Kitchen.png) | [Grain and the kitchen crossing](../Pollen/README.md) |
| (11,4) | FlowerMeadow | 0 | 0 | 0 | 0 / 0 | [Compared](../Pollen/Honey.png) | [Hive bank and croft](../Pollen/README.md) |
| (12,4) | FieldStrips | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
| (8,5) | Hedgerow | 1 | 0 | 0 | 0 / 0 | Pending | Pending |
| (9,5) | FieldStrips | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
| (10,5) | FieldStrips | 1 | 52 | 1 | 2 / 2 | Pending | Pending |
| (11,5) | Hedgerow | 1 | 13 | 1 | 2 / 2 | Pending | Pending |
| (12,5) | Hedgerow | 0 | 19 | 1 | 2 / 2 | Pending | Pending |
| (13,5) | OldRoad | 1 | 0 | 0 | 0 / 0 | Pending | Pending |
| (7,6) | Hedgerow | 1 | 11 | 1 | 2 / 2 | Pending | Pending |
| (8,6) | RiverMeadow | 0 | 120 | 2 | 4 / 4 | Pending | Pending |
| (9,6) | FieldStrips | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
| (10,6) | FieldStrips | 1 | 0 | 0 | 0 / 0 | Pending | Pending |
| (11,6) | RiverMeadow | 0 | 72 | 2 | 4 / 4 | Pending | Pending |
| (12,6) | Fallow | 1 | 0 | 0 | 0 / 0 | [Compared](../Thornstep/hunt.png) | [Hedge return](../Thornstep/README.md) |
| (13,6) | FlowerMeadow | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
| (14,6) | OldRoad | 1 | 0 | 0 | 0 / 0 | Pending | Pending |
| (15,6) | Sumphold | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
| (6,7) | Fallow | 0 | 7 | 1 | 2 / 2 | Pending | Pending |
| (7,7) | FlowerMeadow | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
| (8,7) | OldRoad | 0 | 46 | 1 | 2 / 2 | Pending | Pending |
| (9,7) | Hedgerow | 0 | 24 | 2 | 4 / 4 | Pending | Pending |
| (10,7) | Hedgerow | 1 | 0 | 0 | 0 / 0 | Pending | Pending |
| (11,7) | OldRoad | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
| (12,7) | FieldStrips | 1 | 0 | 0 | 0 / 0 | Pending | Pending |
| (13,7) | Tine | 1 | 0 | 0 | 0 / 0 | Pending | Pending |
| (14,7) | RiverMeadow | 1 | 0 | 0 | 0 / 0 | Pending | Pending |
| (5,8) | Fallow | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
| (6,8) | RiverMeadow | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
| (7,8) | Gantry | 1 | 0 | 0 | 0 / 0 | Pending | Pending |
| (8,8) | FieldStrips | 1 | 0 | 0 | 0 / 0 | Pending | Pending |
| (9,8) | Hedgerow | 1 | 0 | 0 | 0 / 0 | Pending | Pending |
| (10,8) | Hedgerow | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
| (11,8) | FieldStrips | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
| (12,8) | OldRoad | 1 | 0 | 0 | 0 / 0 | Pending | Pending |
| (13,8) | Hedgerow | 1 | 0 | 0 | 0 / 0 | Pending | Pending |
| (14,8) | Fallow | 1 | 7 | 1 | 2 / 2 | Pending | Pending |
| (4,9) | Hedgerow | 1 | 0 | 0 | 0 / 0 | Pending | Pending |
| (5,9) | Posy | 1 | 0 | 0 | 0 / 0 | Pending | Pending |
| (6,9) | OldRoad | 1 | 0 | 0 | 0 / 0 | Pending | Pending |
| (7,9) | Hedgerow | 0 | 33 | 2 | 4 / 4 | Pending | Pending |
| (8,9) | Fallow | 1 | 7 | 1 | 2 / 2 | Pending | Pending |
| (9,9) | FlowerMeadow | 0 | 36 | 2 | 4 / 4 | Pending | Pending |
| (10,9) | FlowerMeadow | 1 | 29 | 2 | 4 / 4 | Pending | Pending |
| (11,9) | Fallow | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
| (12,9) | RiverMeadow | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
| (13,9) | FieldStrips | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
| (14,9) | Quillhold | 1 | 0 | 0 | 0 / 0 | Pending | Pending |
| (15,9) | Hedgerow | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
| (4,10) | Fallow | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
| (5,10) | Hedgerow | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
| (6,10) | OldRoad | 1 | 0 | 0 | 0 / 0 | Pending | Pending |
| (7,10) | FieldStrips | 1 | 52 | 1 | 2 / 2 | Pending | Pending |
| (8,10) | Hedgerow | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
| (9,10) | RiverMeadow | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
| (10,10) | Sill | 1 | 0 | 0 | 0 / 0 | Pending | Pending |
| (11,10) | Hedgerow | 1 | 0 | 0 | 0 / 0 | Pending | Pending |
| (12,10) | FlowerMeadow | 1 | 0 | 0 | 0 / 0 | Pending | Pending |
| (13,10) | FieldStrips | 1 | 0 | 0 | 0 / 0 | Pending | Pending |
| (14,10) | Hedgerow | 1 | 0 | 0 | 0 / 0 | Pending | Pending |
| (15,10) | Fallow | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
| (16,10) | FieldStrips | 1 | 0 | 0 | 0 / 0 | Pending | Pending |
| (5,11) | FieldStrips | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
| (6,11) | RiverMeadow | 1 | 67 | 1 | 2 / 2 | Pending | Pending |
| (7,11) | Fallow | 1 | 36 | 2 | 4 / 4 | Pending | Pending |
| (8,11) | FlowerMeadow | 1 | 0 | 0 | 0 / 0 | Pending | Pending |
| (9,11) | OldRoad | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
| (10,11) | OldRoad | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
| (11,11) | FlowerMeadow | 1 | 0 | 0 | 0 / 0 | Pending | Pending |
| (12,11) | Hedgerow | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
| (13,11) | Hedgerow | 1 | 0 | 0 | 0 / 0 | Pending | Pending |
| (14,11) | FieldStrips | 1 | 0 | 0 | 0 / 0 | Pending | Pending |
| (15,11) | FieldStrips | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
| (16,11) | Slip | 1 | 0 | 0 | 0 / 0 | Pending | Pending |
| (17,11) | RiverMeadow | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
| (18,11) | OldRoad | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
| (19,11) | FlowerMeadow | 1 | 10 | 1 | 2 / 2 | Pending | Pending |
| (5,12) | FieldStrips | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
| (6,12) | Hedgerow | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
| (7,12) | Hedgerow | 1 | 0 | 0 | 0 / 0 | Pending | Pending |
| (8,12) | OldRoad | 1 | 0 | 0 | 0 / 0 | Pending | Pending |
| (9,12) | FlowerMeadow | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
| (10,12) | FlowerMeadow | 1 | 10 | 1 | 2 / 2 | Pending | Pending |
| (11,12) | OldRoad | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
| (12,12) | Marrowstye | 1 | 0 | 0 | 0 / 0 | Pending | Pending |
| (13,12) | Fallow | 0 | 7 | 1 | 2 / 2 | Pending | Pending |
| (14,12) | FieldStrips | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
| (15,12) | FieldStrips | 1 | 0 | 0 | 0 / 0 | Pending | Pending |
| (16,12) | Hedgerow | 1 | 11 | 1 | 2 / 2 | Pending | Pending |
| (17,12) | Hedgerow | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
| (18,12) | FlowerMeadow | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
| (4,13) | Hedgerow | 1 | 11 | 1 | 2 / 2 | Pending | Pending |
| (5,13) | Fallow | 1 | 0 | 0 | 0 / 0 | Pending | Pending |
| (6,13) | FlowerMeadow | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
| (7,13) | FieldStrips | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
| (8,13) | RiverMeadow | 1 | 0 | 0 | 0 / 0 | Pending | Pending |
| (9,13) | Hedgerow | 1 | 11 | 1 | 2 / 2 | Pending | Pending |
| (10,13) | Hedgerow | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
| (11,13) | RiverMeadow | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
| (12,13) | OldRoad | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
| (13,13) | FieldStrips | 1 | 0 | 0 | 0 / 0 | Pending | Pending |
| (14,13) | Fallow | 1 | 0 | 0 | 0 / 0 | Pending | Pending |
| (4,14) | Hedgerow | 1 | 11 | 1 | 2 / 2 | Pending | Pending |
| (5,14) | RiverMeadow | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
| (6,14) | FieldStrips | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
| (7,14) | FlowerMeadow | 1 | 0 | 0 | 0 / 0 | Pending | Pending |
| (8,14) | Fallow | 1 | 0 | 0 | 0 / 0 | Pending | Pending |
| (9,14) | Hedgerow | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
| (10,14) | Tally | 1 | 0 | 0 | 0 / 0 | Pending | Pending |
| (11,14) | Fallow | 1 | 0 | 0 | 0 / 0 | Pending | Pending |
| (12,14) | FieldStrips | 1 | 0 | 0 | 0 / 0 | Pending | Pending |
| (5,15) | OldRoad | 1 | 0 | 0 | 0 / 0 | Pending | Pending |
| (6,15) | Hedgerow | 1 | 0 | 0 | 0 / 0 | Pending | Pending |
| (7,15) | Hedgerow | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
| (8,15) | FieldStrips | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
| (9,15) | FieldStrips | 1 | 0 | 0 | 0 / 0 | Pending | Pending |
| (10,15) | FieldStrips | 1 | 0 | 0 | 0 / 0 | Pending | Pending |
| (11,15) | FieldStrips | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
| (7,16) | RiverMeadow | 0 | 0 | 0 | 0 / 0 | Pending | Pending |

## Sodden

| Address | Layout or site | Down | Top | Sections | Open / stairs | Ground | Play |
|---|---|---:|---:|---:|---:|---|---|
| (13,0) | OpenMire | 1 | 0 | 0 | 0 / 0 | Pending | Pending |
| (14,0) | PeatCuts | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
| (15,0) | BogFace | 0 | 148 | 1 | 2 / 2 | Pending | Pending |
| (16,0) | ReedMaze | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
| (17,0) | DrownedCopse | 0 | 70 | 1 | 2 / 2 | Pending | Pending |
| (18,0) | OpenMire | 1 | 0 | 0 | 0 / 0 | Pending | Pending |
| (19,0) | ReedMaze | 1 | 0 | 0 | 0 / 0 | Pending | Pending |
| (13,1) | ReedMaze | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
| (14,1) | ReedMaze | 1 | 0 | 0 | 0 / 0 | Pending | Pending |
| (15,1) | OpenMire | 1 | 0 | 0 | 0 / 0 | Pending | Pending |
| (16,1) | the Quiet's Door | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
| (17,1) | Causeway | 1 | 39 | 1 | 2 / 2 | Pending | Pending |
| (18,1) | BogFace | 1 | 152 | 1 | 2 / 2 | Pending | Pending |
| (19,1) | PeatCuts | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
| (12,2) | OpenMire | 1 | 0 | 0 | 0 / 0 | Pending | Pending |
| (13,2) | ReedMaze | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
| (14,2) | ReedMaze | 1 | 0 | 0 | 0 / 0 | Pending | Pending |
| (15,2) | DrownedCopse | 1 | 31 | 1 | 2 / 2 | Pending | Pending |
| (16,2) | PeatCuts | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
| (17,2) | BogFace | 1 | 150 | 1 | 2 / 2 | Pending | Pending |
| (18,2) | Causeway | 1 | 53 | 2 | 4 / 4 | Pending | Pending |
| (19,2) | OpenMire | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
| (13,3) | PeatCuts | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
| (14,3) | OpenMire | 1 | 0 | 0 | 0 / 0 | Pending | Pending |
| (15,3) | Causeway | 1 | 54 | 2 | 4 / 4 | Pending | Pending |
| (16,3) | ReedMaze | 1 | 0 | 0 | 0 / 0 | Pending | Pending |
| (17,3) | OpenMire | 1 | 0 | 0 | 0 / 0 | Pending | Pending |
| (18,3) | DrownedCopse | 0 | 36 | 1 | 2 / 2 | Pending | Pending |
| (19,3) | ReedMaze | 1 | 0 | 0 | 0 / 0 | Pending | Pending |
| (13,4) | DrownedCopse | 1 | 35 | 1 | 2 / 2 | Pending | Pending |
| (14,4) | OpenMire | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
| (15,4) | ReedMaze | 1 | 0 | 0 | 0 / 0 | Pending | Pending |
| (16,4) | Spivenor | 1 | 0 | 0 | 0 / 0 | Pending | Pending |
| (17,4) | OpenMire | 1 | 0 | 0 | 0 / 0 | Pending | Pending |
| (18,4) | PeatCuts | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
| (19,4) | BogFace | 1 | 166 | 1 | 2 / 2 | Pending | Pending |
| (14,5) | BogFace | 0 | 142 | 1 | 2 / 2 | Pending | Pending |
| (15,5) | PeatCuts | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
| (16,5) | DrownedCopse | 0 | 30 | 1 | 2 / 2 | Pending | Pending |
| (17,5) | the Drowned Ledger | 1 | 0 | 0 | 0 / 0 | Pending | Pending |
| (18,5) | ReedMaze | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
| (19,5) | OpenMire | 1 | 0 | 0 | 0 / 0 | Pending | Pending |
| (16,6) | OpenMire | 1 | 0 | 0 | 0 / 0 | Pending | Pending |
| (17,6) | ReedMaze | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
| (18,6) | ReedMaze | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
| (19,6) | DrownedCopse | 0 | 35 | 1 | 2 / 2 | Pending | Pending |
| (15,7) | ReedMaze | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
| (16,7) | BogFace | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
| (17,7) | PeatCuts | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
| (18,7) | OpenMire | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
| (19,7) | Causeway | 1 | 0 | 0 | 0 / 0 | Pending | Pending |
| (15,8) | BogFace | 1 | 131 | 1 | 2 / 2 | Pending | Pending |
| (16,8) | ReedMaze | 1 | 0 | 0 | 0 / 0 | Pending | Pending |
| (17,8) | DrownedCopse | 0 | 34 | 1 | 2 / 2 | Pending | Pending |
| (18,8) | OpenMire | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
| (19,8) | ReedMaze | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
| (16,9) | OpenMire | 1 | 0 | 0 | 0 / 0 | Pending | Pending |
| (17,9) | Causeway | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
| (18,9) | BogFace | 0 | 119 | 1 | 2 / 2 | Pending | Pending |
| (19,9) | PeatCuts | 1 | 0 | 0 | 0 / 0 | Pending | Pending |
| (17,10) | Causeway | 0 | 52 | 2 | 4 / 4 | Pending | Pending |
| (18,10) | DrownedCopse | 0 | 60 | 1 | 2 / 2 | Pending | Pending |
| (19,10) | OpenMire | 1 | 0 | 0 | 0 / 0 | Pending | Pending |

## Beating

| Address | Layout or site | Down | Top | Sections | Open / stairs | Ground | Play |
|---|---|---:|---:|---:|---:|---|---|
| (19,12) | RuinField | 0 | 21 | 1 | 2 / 2 | Pending | Pending |
| (15,13) | SaltPan | 0 | 41 | 1 | 2 / 2 | Pending | Pending |
| (16,13) | WindBarrens | 1 | 59 | 2 | 4 / 4 | Pending | Pending |
| (17,13) | BrineLens | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
| (18,13) | SaltPan | 0 | 56 | 2 | 4 / 4 | Pending | Pending |
| (19,13) | CaravanRoad | 1 | 18 | 1 | 2 / 2 | Pending | Pending |
| (0,14) | DuneBelt | 0 | 161 | 2 | 4 / 4 | Pending | Pending |
| (1,14) | SaltPan | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
| (13,14) | RuinField | 0 | 30 | 1 | 2 / 2 | Pending | Pending |
| (14,14) | CaravanRoad | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
| (15,14) | SaltPan | 1 | 57 | 1 | 2 / 2 | Pending | Pending |
| (16,14) | BrineLens | 0 | 26 | 1 | 2 / 2 | Pending | Pending |
| (17,14) | WindBarrens | 1 | 34 | 1 | 2 / 2 | Pending | Pending |
| (18,14) | SaltPan | 1 | 48 | 2 | 4 / 4 | Pending | Pending |
| (19,14) | DuneBelt | 0 | 100 | 1 | 2 / 2 | Pending | Pending |
| (0,15) | WindBarrens | 0 | 37 | 1 | 2 / 2 | Pending | Pending |
| (1,15) | WindBarrens | 1 | 0 | 0 | 0 / 0 | Pending | Pending |
| (2,15) | CaravanRoad | 1 | 27 | 1 | 2 / 2 | Pending | Pending |
| (3,15) | DuneBelt | 0 | 118 | 1 | 2 / 2 | Pending | Pending |
| (4,15) | BrineLens | 0 | 28 | 1 | 2 / 2 | Pending | Pending |
| (12,15) | DuneBelt | 1 | 103 | 1 | 2 / 2 | Pending | Pending |
| (13,15) | CaravanRoad | 0 | 18 | 1 | 2 / 2 | Pending | Pending |
| (14,15) | RuinField | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
| (15,15) | the Salt-Vault | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
| (16,15) | SaltPan | 1 | 29 | 1 | 2 / 2 | Pending | Pending |
| (17,15) | SaltPan | 1 | 28 | 1 | 2 / 2 | Pending | Pending |
| (18,15) | WindBarrens | 0 | 59 | 2 | 4 / 4 | Pending | Pending |
| (19,15) | WindBarrens | 0 | 31 | 1 | 2 / 2 | Pending | Pending |
| (0,16) | WindBarrens | 1 | 0 | 0 | 0 / 0 | Pending | Pending |
| (1,16) | WindBarrens | 1 | 28 | 1 | 2 / 2 | Pending | Pending |
| (2,16) | SaltPan | 0 | 55 | 2 | 4 / 4 | Pending | Pending |
| (3,16) | SaltPan | 0 | 53 | 2 | 4 / 4 | Pending | Pending |
| (4,16) | RuinField | 1 | 30 | 1 | 2 / 2 | Pending | Pending |
| (5,16) | BrineLens | 1 | 26 | 1 | 2 / 2 | Pending | Pending |
| (6,16) | DuneBelt | 0 | 55 | 1 | 2 / 2 | Pending | Pending |
| (8,16) | Wellmeet | 1 | 0 | 0 | 0 / 0 | Pending | Pending |
| (9,16) | WindBarrens | 1 | 37 | 1 | 2 / 2 | Pending | Pending |
| (10,16) | WindBarrens | 0 | 31 | 1 | 2 / 2 | Pending | Pending |
| (11,16) | WindBarrens | 1 | 34 | 1 | 2 / 2 | Pending | Pending |
| (12,16) | SaltPan | 1 | 52 | 2 | 4 / 4 | Pending | Pending |
| (13,16) | SaltPan | 1 | 26 | 1 | 2 / 2 | Pending | Pending |
| (14,16) | BrineLens | 1 | 26 | 1 | 2 / 2 | Pending | Pending |
| (15,16) | RuinField | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
| (16,16) | CaravanRoad | 0 | 18 | 1 | 2 / 2 | Pending | Pending |
| (17,16) | DuneBelt | 1 | 115 | 1 | 2 / 2 | Pending | Pending |
| (18,16) | WindBarrens | 1 | 37 | 1 | 2 / 2 | Pending | Pending |
| (19,16) | WindBarrens | 0 | 59 | 2 | 4 / 4 | Pending | Pending |
| (0,17) | SaltPan | 1 | 19 | 1 | 2 / 2 | Pending | Pending |
| (1,17) | DuneBelt | 1 | 55 | 1 | 2 / 2 | Pending | Pending |
| (2,17) | BrineLens | 0 | 33 | 1 | 2 / 2 | Pending | Pending |
| (3,17) | WindBarrens | 1 | 0 | 0 | 0 / 0 | Pending | Pending |
| (4,17) | CaravanRoad | 1 | 0 | 0 | 0 / 0 | Pending | Pending |
| (5,17) | the First Tent | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
| (6,17) | WindBarrens | 0 | 48 | 2 | 4 / 4 | Pending | Pending |
| (7,17) | RuinField | 1 | 30 | 1 | 2 / 2 | Pending | Pending |
| (8,17) | SaltPan | 1 | 45 | 2 | 4 / 4 | Pending | Pending |
| (9,17) | DuneBelt | 0 | 64 | 1 | 2 / 2 | Pending | Pending |
| (10,17) | DuneBelt | 1 | 62 | 1 | 2 / 2 | Pending | Pending |
| (11,17) | SaltPan | 1 | 29 | 1 | 2 / 2 | Pending | Pending |
| (12,17) | WindBarrens | 1 | 37 | 1 | 2 / 2 | Pending | Pending |
| (13,17) | BrineLens | 0 | 28 | 1 | 2 / 2 | Pending | Pending |
| (14,17) | SaltPan | 0 | 16 | 1 | 2 / 2 | Pending | Pending |
| (15,17) | CaravanRoad | 1 | 18 | 1 | 2 / 2 | Pending | Pending |
| (16,17) | RuinField | 0 | 21 | 1 | 2 / 2 | Pending | Pending |
| (17,17) | WindBarrens | 1 | 59 | 2 | 4 / 4 | Pending | Pending |
| (18,17) | DuneBelt | 0 | 96 | 1 | 2 / 2 | Pending | Pending |
| (19,17) | SaltPan | 0 | 29 | 1 | 2 / 2 | Pending | Pending |
| (0,18) | SaltPan | 1 | 41 | 2 | 4 / 4 | Pending | Pending |
| (1,18) | CaravanRoad | 0 | 18 | 1 | 2 / 2 | Pending | Pending |
| (2,18) | WindBarrens | 0 | 34 | 1 | 2 / 2 | Pending | Pending |
| (3,18) | BrineLens | 1 | 28 | 1 | 2 / 2 | Pending | Pending |
| (4,18) | DuneBelt | 1 | 171 | 2 | 4 / 4 | Pending | Pending |
| (5,18) | SaltPan | 0 | 25 | 1 | 2 / 2 | Pending | Pending |
| (6,18) | RuinField | 0 | 21 | 1 | 2 / 2 | Pending | Pending |
| (7,18) | WindBarrens | 1 | 31 | 1 | 2 / 2 | Pending | Pending |
| (8,18) | SaltPan | 1 | 25 | 1 | 2 / 2 | Pending | Pending |
| (9,18) | CaravanRoad | 0 | 27 | 1 | 2 / 2 | Pending | Pending |
| (10,18) | CaravanRoad | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
| (11,18) | SaltPan | 1 | 57 | 2 | 4 / 4 | Pending | Pending |
| (12,18) | BrineLens | 0 | 28 | 1 | 2 / 2 | Pending | Pending |
| (13,18) | WindBarrens | 1 | 48 | 2 | 4 / 4 | Pending | Pending |
| (14,18) | SaltPan | 1 | 18 | 1 | 2 / 2 | Pending | Pending |
| (15,18) | DuneBelt | 0 | 75 | 1 | 2 / 2 | Pending | Pending |
| (16,18) | WindBarrens | 1 | 59 | 2 | 4 / 4 | Pending | Pending |
| (17,18) | RuinField | 0 | 30 | 1 | 2 / 2 | Pending | Pending |
| (18,18) | the Last Counter | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
| (19,18) | Abandoned Counter A | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
| (0,19) | BrineLens | 0 | 33 | 1 | 2 / 2 | Pending | Pending |
| (1,19) | RuinField | 0 | 21 | 1 | 2 / 2 | Pending | Pending |
| (2,19) | Tenth Fire | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
| (3,19) | SaltPan | 1 | 51 | 2 | 4 / 4 | Pending | Pending |
| (4,19) | WindBarrens | 0 | 37 | 1 | 2 / 2 | Pending | Pending |
| (5,19) | WindBarrens | 0 | 31 | 1 | 2 / 2 | Pending | Pending |
| (6,19) | CaravanRoad | 0 | 27 | 1 | 2 / 2 | Pending | Pending |
| (7,19) | DuneBelt | 1 | 114 | 1 | 2 / 2 | Pending | Pending |
| (8,19) | BrineLens | 1 | 28 | 1 | 2 / 2 | Pending | Pending |
| (9,19) | RuinField | 0 | 21 | 1 | 2 / 2 | Pending | Pending |
| (10,19) | RuinField | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
| (11,19) | BrineLens | 1 | 33 | 1 | 2 / 2 | Pending | Pending |
| (12,19) | SaltPan | 0 | 28 | 1 | 2 / 2 | Pending | Pending |
| (13,19) | SaltPan | 1 | 27 | 1 | 2 / 2 | Pending | Pending |
| (14,19) | WindBarrens | 1 | 31 | 1 | 2 / 2 | Pending | Pending |
| (15,19) | WindBarrens | 1 | 0 | 0 | 0 / 0 | Pending | Pending |
| (16,19) | DuneBelt | 0 | 75 | 1 | 2 / 2 | Pending | Pending |
| (17,19) | CaravanRoad | 0 | 18 | 1 | 2 / 2 | Pending | Pending |
| (18,19) | RuinField | 1 | 30 | 1 | 2 / 2 | Pending | Pending |
| (19,19) | Abandoned Counter B | 0 | 0 | 0 | 0 / 0 | Pending | Pending |

## Stump

| Address | Layout or site | Down | Top | Sections | Open / stairs | Ground | Play |
|---|---|---:|---:|---:|---:|---|---|
| (2,1) | CascadeGorge | 0 | 103 | 2 | 4 / 4 | Pending | Pending |
| (3,1) | CascadeGorge | 1 | 120 | 2 | 4 / 4 | Pending | Pending |
| (4,1) | CascadeGorge | 0 | 94 | 2 | 4 / 4 | Pending | Pending |
| (1,2) | CascadeGorge | 0 | 109 | 2 | 4 / 4 | Pending | Pending |
| (2,2) | Grainfield | 0 | 136 | 2 | 4 / 4 | Pending | Pending |
| (3,2) | SummitScrub | 1 | 108 | 2 | 4 / 4 | Pending | Pending |
| (4,2) | Grainfield | 0 | 137 | 2 | 4 / 4 | Pending | Pending |
| (5,2) | CascadeGorge | 1 | 98 | 2 | 4 / 4 | Pending | Pending |
| (1,3) | CascadeGorge | 0 | 108 | 2 | 4 / 4 | Pending | Pending |
| (2,3) | RimForest | 0 | 121 | 2 | 4 / 4 | Pending | Pending |
| (3,3) | Root | 1 | 0 | 0 | 0 / 0 | Pending | Pending |
| (4,3) | SummitScrub | 1 | 90 | 2 | 4 / 4 | Pending | Pending |
| (5,3) | CascadeGorge | 1 | 105 | 2 | 4 / 4 | Pending | Pending |
| (1,4) | CascadeGorge | 0 | 106 | 2 | 4 / 4 | Pending | Pending |
| (2,4) | Stillleaf | 1 | 0 | 0 | 0 / 0 | Pending | Pending |
| (3,4) | SummitScrub | 0 | 142 | 2 | 4 / 4 | Pending | Pending |
| (4,4) | CascadeGorge | 1 | 112 | 2 | 4 / 4 | Pending | Pending |
| (2,5) | CascadeGorge | 1 | 96 | 2 | 4 / 4 | Pending | Pending |
| (3,5) | Felling Site | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
| (4,5) | ButtressRidge | 1 | 88 | 2 | 4 / 4 | Pending | Pending |
| (5,5) | CascadeGorge | 0 | 118 | 2 | 4 / 4 | Pending | Pending |
| (3,7) | Southern root spur · multi-cell pilot | 0 | 0 | 0 | 0 / 0 | Pending | Pending |
