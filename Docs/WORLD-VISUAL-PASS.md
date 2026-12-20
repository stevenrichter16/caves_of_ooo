# World visuals • December 18 pass

[Building and terrain sprite handoff](BUILDING-SPRITE-HANDOFF.md) · Read before drawing or placing a building. Includes the composable parts, examples and playtest checklist.

Steven approved new layouts for newly generated chunks, beginning with Tendril Fen. Follow [the biome design plan](DesignLab/BIOME-LAYOUTS.md) for recognizable destinations, useful relationships, combat routes and quiet space. Preserve visited chunks, saves, protected places and working seasonal states. Record actual play and art gaps here. The seasonal gameplay queue is on hold.

## Scope

The surface grid comes from `WorldMapAuthoring.BiomeRows`. Counts include named sites. The 17 authored places and six mouths are listed separately so a shared wilderness change cannot close a site by accident. Check seed-specific lairs, road and river builders, named interiors and deeper floors separately. Earlier approved art remains the baseline.

| Biome | Chunks | Places | Mouths |
|---|---:|---|---|
| Spread | 142 | Sumphold (15,6), Tine (13,7), Gantry (7,8), Posy (5,9), Quillhold (14,9), Sill (10,10), Slip (16,11), Marrowstye (12,12), Tally (10,14) | Lampwell (12,3) |
| Grovelands | 43 | Morrowfast (3,6), Cinderhold (6,6) | the Deepest Cathedral (5,4), Olderdeep (4,6), Ginmere (2,7) |
| Sodden | 63 | the Quiet's Door (16,1), the Drowned Ledger (17,5) | Spivenor (16,4) |
| Beating | 107 | the Salt-Vault (15,15), Wellmeet (8,16), the First Tent (5,17), the Last Counter (18,18) | — |
| Overwrit | 23 | — | — |
| Stump | 22 | — | Stillleaf (2,4) |

### Surface playtest map

Coordinates start at (0,0) in the northwest. An uppercase letter is awaiting a visit in this pass. Lowercase means sampled on foot or by a controlled arrival. A sample covers only the details recorded in the log. The letters S, G, D, B, O and T follow the table order. Count the 80 by 25 cells in each chunk separately from these world addresses.

```
   00000000001111111111
   01234567890123456789
00 ggggggggSSSSSDDDDdDD
01 ggttTggSsSSSSdDDDddd
02 gTtttTgSSSSSDDdDdddD
03 gTtTtTggSSSSSDdDDddD
04 gTTtTGggSSSSSDDDDDDD
05 ggTTtTggSSSSSsDDDDDD
06 gGggGggSsSSssSSSDDDD
07 ggGTggSsssSSsSSDDDDD
08 gggggSSSSSSSSSSDDDDD
09 ooogSSSssssSSSSSDDDD
10 OoOoSSSsSSSSSSSSSDDD
11 OOOOoSSsSSSSSSSSSSSS
12 OOOOoSSSSSSSSSSSSSSb
13 ooOoSSSsSSSSSSSbbbbb
14 bBooSSSSSSSSSbbBbbBb
15 bbbbbSSSSSSSBbBBBBbb
16 BBBBBbBSBBBBBBbBbBBB
17 BBbBBBBBBBBBBBBBBBBB
18 BBBBBBBBBBBBBBBBBBBB
19 BBBBBBBBBBBBBBBBBBBB
```

### Address review after the Overwrit

[Ten Concord town concepts](DesignLab/ConcordWest/README.md) explore the Hedgerow wilderness at (9,14) west of Tally. This is a design study only. The seed 65 review count and playable coverage stay unchanged.

The playtest map above records visits. Track the **current ground graphics** and **working upper routes** separately for each address below. Start with fresh seed 65, then check alternate layouts on other seeds. Tie each verified entry to a comparison and a movement test. Retain each address until both questions are settled. Count a protected flat site explicitly and explain the exception. Preserve already visited worlds.

| Overwrit area | World addresses (x,y) | Ground comparison | Upper routes |
|---|---|---|---|
| Green Rim | (0,9) (1,9) (2,9) | [Greenfold](Verification/WorldVisualPass/Greenfold/README.md) and Lastlight, all three | Two stairs and two working beds at each address across seven seeds |
| Dry Rim | (0,13) (1,13) (2,14) | [Suncut](Verification/WorldVisualPass/Suncut/README.md) compared all three | Two flights, working soil and a lower return at each address on seven seeds |
| Pilgrimage Rim | (3,10) (4,11) (4,12) (3,13) (3,14) | [Wayside](Verification/WorldVisualPass/Wayside/README.md) compared all five | Two stairs and two working beds at each of 35 sites. The gathering and through road stay low. |
| Blank | (0–2,10) (0–1,11) (3,11) (0–3,12) (2,13) | (1,10) sampled. Preserve quiet ground across all eleven. | Deliberately flat |
| Unsaying | (2,11) | Reserved outside the ordinary builder | Protected |

The [seed 65 inventory](Verification/WorldVisualPass/Wayside/AddressReview.md) records the starting geometry for **all 377 addresses at the start of the review** in the five previously improved biomes. 434 stair pairs opened in both directions locally. Check full access, interaction and purpose on foot. Carry forward verified evidence, recheck earlier single rises and account for special builders, settlements, named sites, mouths, edges and default layouts that can bypass ordinary generation. Use the visit map above for the previous samples. Record each batch with its coordinates, generator, seed, both results and remaining gaps.

| Biome | Addresses to check | Previously sampled | Ground graphics review | Playable height review |
|---|---:|---:|---|---|
| [Grovelands](Verification/WorldVisualPass/Wayside/AddressReview.md#grovelands) | 43 | 39 | [Seven Tendril Fens](Verification/WorldVisualPass/Stillwater/README.md), [thirteen Groves](Verification/WorldVisualPass/Bough/README.md), [eleven Fruiting Walls](Verification/WorldVisualPass/Bract/README.md), [six Composting Fields](Verification/WorldVisualPass/Windrow/README.md) and [three cave mouths](Verification/WorldVisualPass/Cairn/README.md) compared at desktop zoom. [Woven Doll and Cinderhold](Verification/WorldVisualPass/Bower/README.md) compared. [Morrowfast](Verification/WorldVisualPass/Spindle/bridge.png) compared. | 43 revisited. The protected grove at (1,6) stays flat. Opening inventory had 19 raised and 24 flat. |
| [Spread](Verification/WorldVisualPass/Wayside/AddressReview.md#spread) | 142 | 16 | [Four northern farms](Verification/WorldVisualPass/Holloway/README.md), [the fork and the timber shed](Verification/WorldVisualPass/Waypost/README.md), [two crofts and the kitchen garden](Verification/WorldVisualPass/Thornstep/README.md), [dispensary and cave walk](Verification/WorldVisualPass/Larkspur/README.md), [river and crofts](Verification/WorldVisualPass/Rillway/README.md), [kitchen and watering stop](Verification/WorldVisualPass/Bridleway/README.md), [carriage yards and hive bank](Verification/WorldVisualPass/Sheafgate/README.md), [farms and river routes](Verification/WorldVisualPass/Haywater/README.md), [Lampwell](Verification/WorldVisualPass/Lamplight/README.md), [Pollen](Verification/WorldVisualPass/Pollen/README.md) | Thirty raised areas at twenty-six addresses. 116 addresses remain. |
| [Sodden](Verification/WorldVisualPass/Wayside/AddressReview.md#sodden) | 63 | 12 | Pending | 19 raised and 44 flat on seed 65. Play review pending. |
| [Beating](Verification/WorldVisualPass/Wayside/AddressReview.md#beating) | 107 | 24 | Pending | 88 raised and 19 flat on seed 65. Play review pending. |
| [Stump](Verification/WorldVisualPass/Wayside/AddressReview.md#stump) | 22 | 9 | Pending | 18 raised and 4 flat on seed 65. Play review pending. |

### December 19 • Stillwater, the Grovelands review

[Seven Tendril Fen comparisons, stair routes and field checks](Verification/WorldVisualPass/Stillwater/README.md). The earlier ground pass was visible at each location. Five flat layouts now have usable height, and both earlier rises were revisited. A lone voice stays in the water. Separate banks have real harvests and their own exits. The opening inventory keeps its original counts.

### December 19 • Bough, all thirteen Groves

[Ground comparisons, access checks and the walk](Verification/WorldVisualPass/Bough/README.md). The updated terrain was already present. Eight early rises and five flat sites were revisited. The chambers at (1,0) and (7,0) use the lair builder. The fresh approach cache now has two stairs of its own, away from the descent. The sequential player visit found 16 banks across 13 sites. The generation checks covered 63 ordinary groves and two lair approaches.

### December 19 • Bract, all eleven Fruiting Walls

[All eleven comparisons, the routes and a pursuit](Verification/WorldVisualPass/Bract/README.md). The woodland floor and walls were present. Blooming caps and dry brush still showed text glyphs. Check their new damage frames and grass beneath them on earlier visits too. Five old rises and six flat addresses were revisited. Fresh seed 65 play yielded 14 shelves, 211 support cells and a stocked cache on each shelf. At (0,6) a sari-snake came up the front stair after the player, who took glimmer-brine, saved above and left by the side stair after Continue. Keep the initial survey counts separate from this run.

### December 19 • Windrow, all six Composting Fields

[Compare the fields, walk both stairs and repair the wells](Verification/WorldVisualPass/Windrow/README.md). The original terrain was present. The allotment at (2,6) still needed legible wells, repair supplies and rain collectors. Checked the new art on the old site before changing fresh generation. Four earlier raised fields and two flat ones now have eight working banks with 221 upper cells between them on seed 65. All eight were crossed on foot. The search above and below, spent row, old flat layout and repaired wells survived their respective checks. All 30 populated fields across five seeds had an accessible working bed. Keep the original inventory unchanged.

### December 19 • Cairn, the three Grovelands cave entrances

[Compare the three courts, open a basket and return from below](Verification/WorldVisualPass/Cairn/README.md). The Deepest Cathedral (5,4), Olderdeep (4,6) and Ginmere (2,7) had missed the woodland overhaul. First restored the ground, stonework, canopy and actors on the existing plans. Then added fresh supply banks. Crossed all six on foot on seed 65 and used each lower descent both ways. The older save kept three flat courts. First underground floors still need separate visual work, including the Cathedral's bare floor and dark placeholder tiles.

### December 19 • Bower, Cinderhold and the Woven Doll

[See the receiving yard, weapon rack and protected grove](Verification/WorldVisualPass/Bower/README.md). In Cinderhold (6,6) the existing mine settlement ground already rendered. Ten stocked yards fit on six fresh seeds. On seed 65, take the east stair, take or leave a tool on the rack and come down beside the office. Ground workshops and haul roads remain in use. The Woven Doll (1,6) now has woodland ground and a small bound figure. It stays flat. The Morrowfast (3,6) arrival is a reference only.

### December 20 • Pollen

[The two meadows and two fallows at (8–11,4)](Verification/WorldVisualPass/Pollen/README.md) gained a crescent with antidote and cave supplies, a sorting room over the hedge lane, a grain crossing beside the oven and a working hive bank. All four locations kept their existing lower routes. The ground review corrected the hand mill, oven and meadow stock before raising the banks. Across five seeds, 16 of 53 candidate visits already had upper routes. Four gained new ones, all on seed 65. The remaining 33 still need other plans. Continue at Field Strips (12,4), then the hedges and fields on row five. Keep the open western site at (9,14) reserved.

### December 20 • Lamplight

[Entrance comparison, supply court and walk](Verification/WorldVisualPass/Lamplight/README.md). Lampwell (12,3) is a named sinkhole in the Spread. The lip now follows exposed rock, the steps have twin lights and the ground keeps its old vegetation and pipe works. On seed 65 the broad layout gives the traveler three ways onto 88 raised cells east of the hole. The road to the descent stays dry underneath. The bridge links an oil house and a place to rest and retrieve antidote. The previous visit keeps the open field.

### December 20 • Haywater

[Compare the four locations and the restored descents](Verification/WorldVisualPass/Haywater/README.md). On seed 65, the mill orchard at (8,3), camp crossing at (9,3), timber landing at (10,3) and twin rises at (11,3) have 205 upper cells with twelve flights. Existing meadow saves also regain the visible cave ladders. The new plans fit four of 221 eligible Field Strips and River Meadow entries sampled across seeds 1, 17, 64, 65 and 777. All four fits were on 65. Other sites retained earlier layouts or remained flat. The next review starts with Lampwell (12,3), then Flower Meadow (8,4) and the two fallows at (9,4) and (10,4). Keep named sites distinct from ordinary terrain. The address review covers 21/142 in the Spread and 43/43 in the Grovelands. Of the 377 entries, 313 remain.

### December 20 • Sheafgate

[See the two comparisons](Verification/WorldVisualPass/Sheafgate/README.md). The Old Road spill at (10,2) has separate approaches to a working timber store and first-aid stop. The bank at (11,2) crosses the living thorn beside a bee orchard and turns over the footpath. These are ten new stair pairs. Across five seeds, 2 of 92 eligible spills and ordinary hedges gained a layout. Thirty had earlier upper routes and 60 remain flat. On seed 65, 17 of 142 Spread addresses and 43 of 43 Grovelands addresses have been reviewed. Of the original 377, 317 still need review. Next check the field strips at (8,3) and the river meadows at (9,3) and (10,3).

### December 20 • Bridleway and the south fork

[Walk both crossings](Verification/WorldVisualPass/Bridleway/README.md). The Spread has a raised kitchen garden at Hedgerow (8,2) and an enclosed oil store and watering stop at Old Road (9,2). Seven stairways serve those two crossings. The five-seed Spread sample had two new layouts, three earlier rises and 29 flats among 34 ordinary roads and wayside kitchens. The remaining flats need their own survey. Reviewed 15 of 142 Spread addresses and 43 of 43 Grovelands on seed 65. Of the original 377, 319 remain. Next check Old Road (10,2) and Hedgerow (11,2). Reserve the Concord town site at (9,14).

### December 20 • Rillway, spring water and two harvests

[Walk the crossings and watch the pool run dry](Verification/WorldVisualPass/Rillway/README.md). In River Meadow (12,1) take the high route between the farm and the opposite shore, or pass underneath to reach the reeds. In Fallow (7,2) the berry stand and hive walk each cross living hedges. Repaired the ground lane before raising either. These three areas have nine flights. The five-seed survey still has 21 eligible flat maps that need other plans. Reviewed 13 of 142 Spread addresses and 43 of 43 Grovelands on seed 65. Of the original 377, 321 remain. Next inspect Hedgerow (8,2) and Old Road (9,2), including the existing road route.

### December 20 • Larkspur, field medicine and a cave walk

[Compare the flowering bank, hedge crossing and cave approach](Verification/WorldVisualPass/Larkspur/README.md). The meadow (10,1) keeps the loading bay, forage and main path low beside a two-door dispensary. Fallow (11,1) has a supply route across a standing hedge to the cave. Checked existing ground first and corrected a blocked new descent before adding the walk. Earlier visits keep their original links. Eleven of 142 Spread addresses reviewed. 323 of the original 377 remain. Next inspect River Meadow (12,1) and Fallow (7,2).

### December 20 • Thornstep, crop and garden crossings

[Walks, art comparisons and tests](Verification/WorldVisualPass/Thornstep/README.md). At (8,1), lift the harvest over the hedge and leave the living cover and prey below. At (9,1), the berry bank connects to a working water supply over the farm approach. The cave and occupied house remain accessible. Hunt and kitchen encounters needed plant art on their original unmarked objects. All 24 qualifying sites across the five sampled seeds accepted a working rise. Recheck each actual address before giving it play credit.

Enclose intact rooms on all sides, including corners. Use framed working doors and leave the approaches free. Keep openings for deliberate ruins and damaged buildings. The updated [building instructions](BUILDING-SPRITE-HANDOFF.md) supersede the earlier open plans.

Walked the second hedge crossing at (12,6) beside the cave. Nine of 142 Spread addresses reviewed. 325 of the original 377 across regions remain. Next inspect Flower Meadow (10,1) and Fallow (11,1). Protect the forage encounter and cave.

### December 20 • Waypost, rooms with town walls

[See the infirmary and the other rooms](Verification/WorldVisualPass/Waypost/README.md). Steven retired the peaked storefront, including multipart versions. Use the [current building handoff](BUILDING-SPRITE-HANDOFF.md) for all future structures. The infirmary has a bed, usable chair, supplies and three entrances. The same change reached the timber store, grain barn, orchard kitchen, Morrowfast produce room and summit shelters. Preserve saved collision and cover. Historical Joinery and Holloway pictures show earlier art.

### December 19 • Waypost, the Old Road fork and the broken gate

[Walks, comparisons and checks](Verification/WorldVisualPass/Waypost/README.md). On seed 65 the stop at (12,0) bridges both arms of a paved junction. The timber shed at (7,1) connects two sides of a hedge and stocks exactly what the remote wicket needs. Both retain their active ground routes. The existing paving, hedges and field tracks had the recent art. Replaced the placeholder at the hinge before adding the crossing. A rejected fifth bay exposed a ground pocket behind a strongbox. Check the entire reachable ground outside the new foundations on future passes.

Six of 142 Spread addresses reviewed, 328 of the original 377 across regions still to review. Next inspect Fallow (8,1) and Flower Meadow (9,1), protecting the hunt and cave. Old Road forks and mills are conditional. Review other forms separately.

### December 19 • Holloway, northern Spread revision

[Compare the farms and follow the grain](Verification/WorldVisualPass/Holloway/README.md). Revisited the same four seed 65 addresses after feedback on the isolated Gleanbank platforms. Fresh generation now fits a working barn and field crossing over a cart lane, a shortcut over a living hedge, a crate aisle by the wreck, a cook's orchard and a grain terrace with a short descent to cooling coals. Removed the catch-all mound around spare loads. Keep the lower routes, gatherable resources, inhabitants and the physical state of equipment in the plan from the start. A crate or a change of height alone is not a reason to build a new terrace.

All 267 targeted checks passed. Only 2/87 sampled Field Strips encounters fit these two specific plans across five seeds. Develop further job-specific forms for other layouts. Coverage remains 4/142 in the Spread, with 330/377 addresses left across the review. Next check the Old Road at (12,0), then (7,1), (8,1) and (9,1). A revisit does not add another address.

### December 19 • Gleanbank, northern Spread farms

[Watch the five walks, harvest and pursuit](Verification/WorldVisualPass/Gleanbank/README.md). Seed 65, (8,0) through (11,0). The kitchen symbols were replaced and checked before adding height. The western grazer kept both ground rows. Two packing yards sit across the road from each other. A third fits beside the wayside hedge. The eastern field has a working upper harvest beside the brine, with the cave and other ripe row below. Both Continue comparisons matched. The 245 focused checks passed.

Four of 142 Spread addresses reviewed in play. Of the original 377 addresses, 330 remain. Continue with Old Road (12,0), Hedgerow (7,1), Fallow (8,1) and Flower Meadow (9,1). The original address inventory records the starting geometry.

### December 19 • Spindle, Morrowfast's produce porch

[Compare the bridge, use the crate and cross the porch under pursuit](Verification/WorldVisualPass/Spindle/README.md). Fresh Morrowfast (3,6) has a covered sorting floor between the river and the courier lane. The gate, counter, original buildings, bridge and garden remain on the ground. The player walked both stairs in both directions. A sari-snake followed up the east stair and down the south one. Continue kept an older visit flat.

The Grovelands review covers 43 of 43 addresses on seed 65. Of the initial 377 addresses, 334 remain. Start with the two Field Strips and intervening Hedgerows in the north of the Spread. Check all 142 Spread addresses, then the Sodden, Beating and Stump. [Ideas for intermittent liquid spurts](DesignLab/GROVELANDS-SEEPS.md) are design notes only.

## Review queue

[Designs for each surface chunk type](DesignLab/BiomeLayouts/CHUNK-TYPES.md) cover six Spread, six Beating, six Sodden, four Grovelands, five Stump and four Overwrit layouts. Keep a separate record of within-type variations, actual visits, and named locations. The first thirteen fresh layout passes cover Tendril Fen, Fruiting Wall, spring Grove, Composting Field, Field Strips, Hedgerow, Old Road, Flower Meadow, Fallow, River Meadow, Open Mire, Reed Maze and Peat Cuts. The remaining proposals need their own comparisons.

- **Spread**. Furrows, meadows, wet margins and the scale of farms against towns.
- **Grovelands**. The surface review is recorded by address. Preserve orchard shade, vine gaps, usable water and the protected Woven Doll. The three cave interiors still have separate art work pending.
- **Sodden**. Recheck vine runs, boardwalk joins, peat edges, shallow pools and rainy settlement silhouettes.
- **Beating**. Recheck sand steps, salt pans, protected sites and sun-bleached paths around camps.
- **Overwrit**. Use faint traces and restrained contrast while keeping threats legible. Read the lore first.
- **Stump**. Separate the slopes, wood and mineral surfaces. Check root joins, shadows and vertical transitions.
- **Underworld and interiors**. Follow the actual exits at each mouth. Track the rooms, caves, lairs, wall damage and fog separately from their surface entrances.

Keep matched gameplay images, the seed, controlled setup, action and result, and idle, local and full paint measurements. Use the same camera in the comparisons. Check both living and cleared states, nearby silhouettes, visibility boundaries and return travel.

## Field notes

The ordinary Spread catalog has 127 candidate addresses before runtime checks. Its exclusions include named sites, five opening areas and saved lairs. This is the scope of the shared renderer, not a count of playtests.

### December 18 • The Spread, worked fields

[Comparison images and verification](Verification/WorldVisualPass/Fields/README.md)

- Seed 65 at (12,7), (7,10) and (7,13). A grazer used to appear as a small letter g. Crops and cut rows looked much alike, with the same three stalks and an abrupt rectangle of dirt. The new art uses a low, reed-backed animal, three swaying amber heads, varied cut stalks, connected soil and worn grass at the outside edge. The traveler and snakes use their existing detailed bodies here.
- Flat water in the fields used to look like blue strokes drawn over undisturbed grass. Keep the shallow edge on every side, with the surface under the actor. Borrow the existing water-level artwork and keep mixed coatings and other states legible.
- After a grazer fed, preparing its spent row exposed two yellow marks over the new crop. The bed now shows the tilled soil, then the seeds, which stay visible after watering. Replayed on the same tile after Continue.
- The broad view still shows the generator's repetitive rectangular planting layout. Crop placement and all yields are unchanged. Check dry lanes and tree silhouettes at a field boundary, especially the sparse stand at (7,10). The new Gathering seed draft is separate and paused.

### December 18 • Grovelands in rain

[Orchard comparisons and verification](Verification/WorldVisualPass/Grovelands/README.md)

- Seed 65 in (1,1), (5,1) and (6,1). Eight tree shapes, small crowns in crowded spaces and boughs that taper around actors and neighboring trunks. Keep the actual apple stage and dapple when a full canopy would break at fog. Here and in the Spread, join compatible shallow bog and brine surfaces. Keep the drinking seep separate.
- The ordinary woodland selector starts with 37 candidate addresses. It excludes two named places, three mouths and the protected Woven Doll scene at (1,6), then checks current map and lair eligibility. No named or underground site is counted by this pass.
- The first comparison at (6,1) showed the line of identical tiny grass tufts and isolated pieces of vine running through the trees. Look at the repeated purple caps, edges of the wet ground and the route across the grove at (5,1) as well. Keep the sparse central openings walkable. The orchard study does not cover settlements, deeper floors or all seasons.
- In the same (1,1) fight, Continue and two separate pickups now reveal a venom gland, coiled snake, then bare grass. The before/after strip is in the study above. At that point the direct pickup rebuilt the full view. The understory pass below revisits that cost. No additional chunk credited.

### December 18 • Grovelands underfoot

[Hedge, paths, rain, combat, Continue and performance](Verification/WorldVisualPass/Understory/README.md)

- Nine of 400 surface chunks sampled so far, including six of the 43 Grovelands addresses. Seed 65 added (6,2), (6,3) and (7,3). Revisited (5,1), (6,1) and the pickup in (1,1). No new settlement, lair or depth credit.
- Connected vine walls break open as the player cuts through. Ferns replace repeated tufts, violet shelves show their gills and worn soil follows the existing approaches. Mendleaf folds during exposed rain. A harvested plant stayed absent through Continue and a controlled weather change. No new travel, harvesting or weather rules.
- Direct pickup still checks the whole view for changing visibility. Reusing unchanged ground cut recorded writes from 4,950 to 231 at (56,12) in (1,1). The timing did not improve. A bump attack, harvest and return from inventory still do substantial full work. Profile these cases before attempting further reuse.
- The columns in (6,3) still read as stakes. Check the straight rows, bare seep and small red silhouettes before moving on to the Grovelands sites. Other phases of plant life, seasonal changes and most neighboring locations remain unsampled.

### December 18 • Springs and planting beds

[Formation comparisons, clips and results](Verification/WorldVisualPass/GroveFormations/README.md)

- Ten of 400 surface chunks sampled so far. Seven of the 43 Grovelands addresses. Seed 65 added (6,4) and revisited (6,2), (6,3) and (7,3). The new grove is the second sample of the column ring and seep. No additional town, lair or underground credit.
- Look for light moving up the violet folds, the flowing thread of the spring, raised burgundy spoons on the sundew and separate red lobes on the harvestable growth. Compost strands join without a gap when a pocket is searched. The former seed and sprout glyphs for sourmantle and choirwick now show the plants in soil. Grove signs have a rooted foot. Fallen beams use the cut timber sprite.
- Replayed the same old save in the foreground. Searched an empty pocket, hit a sari-snake, drank one measure, gathered grove-red, sourmantle and choirwick, and took root and acid from a sundew. The two dry runs agree at all nine shared survey points. The isolated Canopy release still predates this work.
- 722/722 checks passed. Idle animations needed zero zone paints or fog uploads. Two harvest samples cut writes by about 95% but took slightly longer to paint. Across 40 paints per build on a separate repeated route, the mean changed from 4.91 to 5.32 ms. Keep checking the cost of scanning unchanged cells.
- Next, (7,3) is a Tendril Fen. Start at (29,10) with the flat teal edge and check tendrils at (20,3) and (61,8). FormationSelector predicts Fruiting Wall at (7,4) and (7,5). Those two are unvisited. Keep the special grove (1,6) separate.

### December 18 • Tendril Fen and Fruiting Wall

[Game captures, performance and limitations](Verification/WorldVisualPass/TendrilFen/README.md)

- Seed 65 now has 14 of 400 surface addresses sampled, including 11 of 43 in the Grovelands. Added (7,4), (1,5), (6,5) and (7,5). Revisited the ford and two speakers in (7,3). The two towns, entrances and deeper floors remain separate visits.
- The mossy shallow rim follows visible banks on all four sides. The Choir tendril has a fluted throat, ripples on water and roots on soil. Adjacent violet shelves grow along a continuous cord. A gap shows both broken ends. Mineral vents and Choir iron have distinct shapes.
- In real play, crossed the shallows, spoke to a tendril, fought a sari-snake, broke through shelves and vines, and harvested Choir iron. Reopened a private old save and a second F5 save in the fen. The same 1,520 survey rows survived Continue at the second location. The player's save and the existing Canopy app were left alone.
- The initial 747 checks passed. A real hit revealed a stale damaged shelf. The follow-up passed 383 overlapping checks. A new strike showed the split at 4 of 8 HP. No zone redraw or fog upload during 508 idle frames beside the speaking tendril. Five circuits measured 4.80 and 4.39 ms average paint time with the same full and local counts. Moving creatures differed. Keep profiling returns from inventory.
- Next inspect town paths and local workshop and building details at Morrowfast and Cinderhold. Preserve the protected grove at (1,6). Keep alternate layout mockups out of the generator pending review.

### December 18 • Grovelands layouts and town arrivals

[Four proposed layouts beside the original chunks](Verification/WorldVisualPass/GrovelandsLayouts/README.md)

- Counted 16 of 400 surface addresses sampled, including 13 of 43 Grovelands. The two new samples were controlled arrivals at Morrowfast (3,6) and Cinderhold (6,6). Both still show older ground and building shapes, broad empty streets and simpler figures. Cinderhold has an obvious letter near the north side of the crossing. Inspect its owner before replacing it. No town art or layouts changed.
- Four exploratory alternatives at (7,3), (7,4), (6,5) and (6,2) keep the object counts, water counts and four approaches. These are private arrangements in the running game. World generation is unchanged. Do not count moved props as new playtest coverage. The revised fen, broken shelves and grove merit a closer look. The field still needs a stronger identity.
- Next, compare Morrowfast and Cinderhold at walking scale, especially roof and wall joins, the approach to each workshop and the difference between residents and fittings. Use distinct local materials. Keep the proposals separate from changes to production art.

### December 18 • The three banks of Tendril Fen

[Generated layouts, two conversations, harvest, combat and Continue](Verification/WorldVisualPass/FenBasins/README.md)

- Fresh wilderness fens share a plan across water, living shelves, vegetation and later object placements. The west and east residents in seed 65 at (7,3) can both be approached on dry ground. A cut through the western shelf let the traveler escape a sari-snake across the pool. At (1,5) the speaker lived on the southern bank and the north held iron. The water and shapes come from the game. No profile or save migration.
- Existing travel, ownership, harvest, dialogue and combat rules apply. The new player-facing choices come from placement. A clock-controlled wet night kept paths and vents legible. Fresh and old saves retained the two different layouts. Idle caused zero world paints. Closing inventory and entering still do full checks and were costlier in this sample.
- This revisits two previously sampled addresses. Keep the playtest tally at 16/400, including 13/43 Grovelands. Count generated samples separately. The earlier private mockups for Fruiting Wall, Grove and Composting Field remain proposals. See the biome plan for the next pass.

### December 18 • Next surface layouts

[Six placement studies](DesignLab/BiomeLayouts/README.md) accompany [the region plan](DesignLab/BIOME-LAYOUTS.md). They illustrate one distinct family in each biome. The diagram check reaches all four edges and comes within two steps of each annotated place on each grid. These count as zero extra played zones. Implement Fruiting Wall next, using the prior (7,4) observation, then compare Grove and Composting Field. Check the resulting shapes in neighboring chunks before porting successful rules to other regions.

### December 18 • Fruiting Wall on foot

[Two neighboring layouts, a breach, a chase and Continue](Verification/WorldVisualPass/FruitingBends/README.md) · [The idea behind each of the six diagrams](DesignLab/BiomeLayouts/README.md)

- New wilderness walls at (7,4) and (7,5) now have sheltered bends and staggered steps respectively. Preserve the through route, leave room to get around stand ends and give hollow logs and mosshulks suitable nearby ground. The seed 65 traveler broke through toward a stocked log and in another trial escaped a mosshulk around the end of a smaller wall. Earlier and changed test saves kept their respective layouts. The final arrival matched the initial (7,4) board. Later wandering varied.
- Sampling stays at 16/400 surface addresses, including 13/43 Grovelands. No new town coverage. Idle produced zero paints. Walking and full views still check 2,000 cells and were slower in this comparison. The hollow log and the mosshulk need stronger silhouettes.
- Next, try the two incomplete arcs at the spring grove in (6,5). Keep dry access to the sign, spring and speaker and a separate camp. Compare another grove before committing to the pattern. Follow with the composting field, town approaches and the remaining biomes.

## Spring Grove • two ways to arrive at the water

[Comparison, chase, conversation and Continue](Verification/WorldVisualPass/SpringGroves/README.md)

- (6,5) has two broken arcs with a way behind the growth. (6,4) has an open aisle, a readable sign approach and a separate camp. Drew water, read the note, fought a snake and took a harvest and honeycomb. Found an actual speaker at (4,7) and spoke from the bank while a snake crossed the water.
- Seed 65 now has 24/400 surface addresses sampled, 21/43 Grovelands. Eight new controlled arrivals at (0,5), (1,7), (4,7), (0,3), (0,2), (1,0), (2,0) and (7,0). The last group exposed two stair sites with missing artwork at (1,0) and (7,0). Check their entrances separately before Composting Field.
- 626 Unity checks passed. Four private cold loads matched, including an old grove. Idle frames stayed quiet. More material was drawn on entry and on movement, with all 2,000 cells still checked. Keep full paints, log and hulk readability on the list.

## Grovelands lair entrances • surface only

[Both rooms, foreground walk and Continue](Verification/WorldVisualPass/GroveEntrances/README.md)

- Seed 65 (1,0) and (7,0) have their native grass, vine walls and fog back. These are two of the already sampled addresses, so counts stay at 24/400 and 21/43 Grovelands. Same steps, actors, stair positions and older save. No descent coverage yet. Entering a room cost more than drawing text. Idle stayed at zero.
- Give the stairs a proper silhouette next. The green arrow disappears into the grass. Then compare a cross aisle with a working square at Composting Field, including a trip across the beds. The broader check turned up six failures in regional peat and hazard expectations. Keep these visible until resolved.

### December 18 • Grovelands lair stairs and chambers

[Entrance, both floors and walk](Verification/WorldVisualPass/GroveSteps/README.md)

- Revisited (1,0) on an old surface save and an old lower-floor save. A dark opening leads down and bright treads lead up. Actual Grovelands lairs keep connected vine walls, fog and a separate root floor below ground. Walked the middle room, reached the bottom and returned. No additional surface sample.
- 395 checks passed. Idle terrain and fog quiet. Movement still checks 2,000 cells and the new view costs more time per step than the old glyph view. Other entrances and named depths need their own visits.

### December 18 • Composting Field

[Cross aisle, working square, snake fight, basket and search](Verification/WorldVisualPass/CompostingFields/README.md)

- Four of 31 surface types have first layout passes. All four Grovelands wilderness types now have distinct alternatives. Morrowfast, Cinderhold, special places and depths have separate review tracks. Keep the Woven Doll site protected.
- New samples at (0,4), (4,0) and (4,8), plus another visit to (6,2). Seed 65 reaches 27/400 and 24/43 Grovelands. Long, low beds leave a crossing lane. Staggered beds open into a wider square. The old plot avoids the busiest approach. Containers favor row ends. Real actors can still move through.
- 670 tests passed, including 23 generated fields across four seeds. Fought on the bed, opened a basket, searched a find and checked Continue. All 2,000 records matched on each of three reloads, one with the earlier field. Short idle sample clean. Three walking paints averaged 5.19 ms vs 4.60. Keep full-paint cost and the small mosshulk silhouette on the list.

### December 18 • Water on peat and competing hazards

- Followed up the six existing failures from GroveEntrances. The tests expected raw grass after the map had already painted regional ground. They also required an extra water symbol over a visible pool. A private check recorded both the source tile and actual three map layers for all 12 combinations of region and fixture. Updated the regression tests only. The game already paints water using the connected floor in the Grovelands and a separate foreground in the Sodden.
- Require the original grass or stone in the source, the right painted surface and the separate warning over ice, oil, mixed liquids or charge. Checked clearing oil returns the pool, removing a fixture restores the water fallback and missing corner art retains the oil warning. Unchanged player code. Private bankSensed and bankGate under SoddenShale20261217. Unity ran 70 regional fixture and 765 Sodden travel cases. 832 passed, zero failed. Three allocation counters missed the positive control and remain inconclusive. This was an instrumented paint check. It does not establish visibility at every zoom or light level.

### December 18 • What the entrance symbols belong to

- At Cinderhold (6,6), the seed 65 view and visible-cell survey agree. The P at (39,8) is the **mine pump** and the red % at (66,12) is **fire-moss**. These need their own art. The pump is solid and has a landing basket. Show only the condition the player can already see. Check access to the iron washings with the existing repair states. Fire-moss is walkable. Check the three-piece harvest and the emptied spot.
- Keep the worker's line to the smith distinct from the public route between the well and the office. Compare a passerby cutting across town with a player going from the pump to the workshop. Respect the actual porch and delivery positions in each generated plan.
- At Morrowfast (3,6), use the two guards and the oath arch to orient the player on the way north. Check a second walk between Pell's shop on the west side and Sella in the south. The stone paving, puddles and lifted roofs come from an authored scene with persistent owners. Verify each door before changing the ground around it. No settlement layout has changed in this pass.

### December 18 • Cinderhold yard and Morrowfast approaches

[Two yard layouts, matched views, walk, checks and Morrowfast proposal](Verification/WorldVisualPass/CinderholdYard/README.md)

- **Cinderhold (6,6)** now has a first town pass. In two fresh worlds, walked north past the mine pump in dry weather and south through the loading yard in rain. One put the workshop door at (54–56,9), the other at (56–58,9). Both leave the well and main road accessible. Sari-snake combat, visible repair needs, a harvest with one piece left on the road and three Continue comparisons. Still need a live working pump, washings, a closer look at other workers and the office and a longer memory check.
- **Morrowfast (3,6)** has a new loading stencil shared with Cinderhold. Surveyed the current layout and walked the north gate and both routes to Sella. The layout study is a proposal. Next visit each entrance and inspect the two bridge signs, arch, cistern, stalls, lighting, black edges, roofs and full redraw cost. Preserve the authored scene. The two walks to the pickup menu took 33 and 37 steps with over 6,300 writes per step. Repeat from the west-bank save at (21,14).
- Unity 584 passed. Idle samples quiet. New Cinderhold street writes were lower during movement, higher on entry and menu return. All steps still checked the full map. Keep the site pass separate from type counts. Four of 31 wilderness types have initial layouts, with seed 65 still at 27/400 surface samples and 24/43 Grovelands. The seed 2 revisit counts separately.

### December 18 • Morrowfast and the next two field designs

[Market, approach, rooms, cistern removal and checks](Verification/WorldVisualPass/MorrowfastMarket/README.md) • [Compare two field plans](DesignLab/BiomeLayouts/spread-fields.png)

- **Morrowfast (3,6)** has a full-size cistern, separate produce and food stalls, public arch, guards, handcart, loading posts, planters and furnishings. The paving, wheel marks and lighter trail reflect existing walks. All five doors were opened and entered. Both walks from the west bank reached Sella. A removed cistern left its own bucket behind after Continue. This fixed place keeps the original routes and residents.
- **Checks**. 726 of 727 cases passed together, including all 27 new ones. The focused rerun passed 28 of 28, including the corrected guesthouse case. The idle view was quiet. Removing the cistern repainted 51 cells. Movement reuses many writes but still checks a full 2,000 cells and transfers fog. Revisit at night. No combat trial here. The release called Canopy predates the pass.
- **Coverage** remains 4 of 31 surface types with an initial generation pass. No new addresses beyond the existing seed 65 sample. Named settlements are counted separately. Next implement two arrangements within FieldStrips. Start with the straight crossing at (12,7) and offset yards at (7,10), then (7,13) as a countercheck. Measure harvest counts, real carrier access, visibility and escapes. Protect the special frontage at (11,8).

### December 18 • Three layouts within Field Strips

[Before and after, real play and timing](Verification/WorldVisualPass/FieldStrips/README.md) · [Next two hedge proposals](DesignLab/BiomeLayouts/spread-hedges.png)

- **Spread, seed 65.** Wheel tracks cross the long field at (12,7), stagger between two yards at (7,10) and fork around short beds at (7,13). Observed 212, 147 and 209 rows respectively. All seven ripe cells retained their positions. New hazards stay off crops. Trees carrying the timber action no longer make a whole shelter group disappear. An independent roll keeps the choice of species stable when a pool stops growing early.
- **Walks.** Cut one sheaf while a sari-snake attacked, opened a crate from both sides of the hedge and found a dagger, a hatchet and five coins. A scrabbler fought behind the hedge on the earlier build. Checked the fork, the spent row and a pre-change field with Continue. Nella remained at (11,8). All three field addresses were already in the regional sample. The protected seedkeeper plot is a separate control.
- **Checks.** 403 of 403 tests passed in the selected Unity groups, with 172 field plans checked across six seeds. No idle redraw or fog upload and no movement upload. All moves still inspect 2,000 cells. New east and west walks measured 5.05 and 4.09 ms per paint, up from 4.37 and 3.56. Profile this before adding another layer. See report for samples and remaining gaps.
- **Coverage** reaches 5 of 31 wilderness types with first generation passes. Next check the proposed shared gate and long corner within Hedgerow. Confirm assignment and special sites before changes. Keep (12,11) and its opening kitchen separate. The hedge sketches are proposals.

### December 18 • Two paths through a Hedgerow

[Matched views, pursuit, real loot, reload and timing](Verification/WorldVisualPass/Hedgerow/README.md)

- **Seed 65.** At (7,9) the cart track cuts between two enclosures. Turning south before the snake followed kept all 26 HP. Coming from the west with the snake a step behind proved fatal on the return. At (9,7) an open north path passes a recessed yard. The sack went out of sight from the north and reappeared at the far turn. Took four gold and returned along the inside path after Continue. The older save kept all 2,291 visible records.
- **Coverage.** Six of 31 surface types have first generation passes. Two new samples bring the survey to 29 of 400, including 24 of 43 Grovelands. Collector trips keep their original terrain and population rolls. Other eligible Hedgerows use tall thorn screens only at key turns. Each screen blocks the player's and pursuer's sight while it stands.
- **Checks.** 626 selected Unity tests passed before the last height and trail revision. 182 passed on that revision, with both routes checked in 155 plans across six seeds. All 123 sampled containers and 135 plants remained approachable. Taking gold repainted 41 cells. Movement still checks 2,000 cells and now changes fog more often. Short samples rose from 2.17 to 4.60 ms east and 2.38 to 4.18 west. Profile the full traversal and transitions. Long memory checks and wet and night views are open.
- **Next.** Compare two OldRoad arrangements, an old field entrance and a pull-off with two ways out. (8,7) and (13,5) match the formation selector. Verify assignments, special sites, actual crossings and traffic before sketching them. Keep road speed, real stock, exchanges and return paths.

### December 18 • The old road

[Matched approaches, the wagon turn in motion, fights, saves and timings](Verification/WorldVisualPass/OldRoad/README.md)

- **Seed 65.** At (8,7) a broken field gate leads from cart ruts to a footpath. Continue put the pursuer back beside the player with the spark-root still in the sack. At (13,5) the road has a southern pull-off. The hedge hid the crate from the road and the sack from the yard. Taking three gold and dried meat left the sack empty on reload. Both circuits worked in the foreground player.
- **Coverage.** Seven of 31 surface types now have a first pass. Two more visits bring the survey to 31 of 400, including 24 of 43 Grovelands. The 872 original stones matched by coordinate. Earlier saves keep their ground and supplies.
- **Checks.** All 403 selected tests passed. Across six seeds, 89 roads kept two ways into the detour and access to 365 sampled objects. Opening the sack caused no repaint. Taking both stacks checked 86 cells. Movement still checks 2,000 cells per step. Four steps averaged 2.96 ms east and 2.99 ms west, up from 2.12 and 2.10. The new screens changed fog on each step. Profile before adding further work. Live rain and extended memory checks remain open.
- **Next.** Compare FlowerMeadow at (7,7) and (9,9). Both match the formation selector. Verify seed 65 eligibility, existing flower avenues and crescent hollows, resident and encounter claims and actual crossings first. Preserve flowers, hazards, access and older saves. Check the gap between two banks of blooms against a broad sweep around a clearing. Keep the opening gardens and named places separate.

### December 18 • The bell banks

[Two meadow comparisons, the walking loop, clearing the tree and the sack](Verification/WorldVisualPass/FlowerMeadow/README.md)

- **Seed 65.** (7,7) was already cached with temporary conjured flowers. It counts as a visit only. At (9,9) I walked both arms past the sign, fought a snake, cut down the tree and walked through the gap after Continue. At (10,9) I fought a second snake, took meat from the sack and finished the 80-step circuit around the grove. The empty sack and full pack persisted. Four save surveys matched, including the pre-change meadow.
- **Coverage.** Eight of 31 surface types have a first pass. The survey now covers 34 of 400 addresses, including 24 of 43 Grovelands. All 547 selected Unity tests passed. Across six seeds, 73 meadows kept all 19,298 natural flowers and access to 320 sampled objects. The opening gardens remain separate.
- **Timings.** Idle had no redraw. Cutting the tree checked 56 cells and taking the meat checked 47. Movement still checks 2,000 per step. The eastward sample rose from 2.15 to 2.83 ms per paint and westward from 2.57 to 3.13. The other player was open for the revised timing. Isolate the full scan and compare under equal load before extending the painter.
- **Next.** Check Fallow at (8,9) and (7,11). Both match the selector. Confirm seed 65 assignments, hunt and work-gang owners, active sites and existing broken hedges. Compare one strip of straight furrows fading into scrub with a center thicket and a broad escape route. Protect the opening worksite at (11,9).

### December 18 • The broken crofts

[The gate, the thorn island, pursuit and the hedge opening](Verification/WorldVisualPass/Fallow/README.md)

- **Last gate (8,9)**. From Sill travel two chunks west and one north. The gate track runs past the sack. A sari-snake followed me between the broken rows. I defeated it, cut an opening and stepped through. The final blow restored sight from a standstill, increasing visible cells from 1,333 to 1,525. The gap stayed open on Continue.
- **Thorn island (7,11)**. The upper walk took me past another snake and a scrabbler. I followed the other side back to the crate, left dried meat for a dagger and verified both on Continue. These two addresses rolled work party assignments. Short hunt walks at (12,6) and (8,1) matched the original hunter, grazer and cover. The old save kept both visited fields unchanged.
- **Coverage**. Nine of 31 surface types have a first pass. Seed 65 now has 38 of 400 sampled addresses, including 24 of 43 Grovelands. The 692 selected tests passed before the added hedge damage work. Six seeds produced 61 lane and 20 loop layouts with 331 reachable supplies and landmarks. Opening sites and the Woven Doll remain separate.
- **Costs**. At matched load the two hunt walks went from 2.26 to 2.40 and 2.20 to 2.44 ms per movement paint. Each step still checks 2,000 cells. No fog uploads on either hunt walk. The new sight screens at the two other fields caused real visibility changes and four fog uploads per four steps. See the evidence for timings, limitations and the corrected stationary visibility case.
- **Hedge damage**. The standing Spread hedge now uses the cave wall damage bands at the first hit and at 75%, 50%, 25% and 10% remaining. I walked through the broken tall section and tested a low section, both at (8,9). Continue preserved the cut at 6 HP and all 2,176 visible records. The 223 selected damage and regression checks passed, then 37 focused tests passed on the final silhouettes. Final matched hunt walks averaged 2.37 and 2.29 ms, with the same survey data and write counts as the baseline. The test sets overlap.
- **Next**. The sixth Spread type is RiverMeadow. Check (8,6) and (11,6) against actual seed 65 assignments, existing bank encounters, reeds, fishing and usable water first. Keep Sill and Marrowstye separate. Compare a clear fishing bank inside a reed bend with a grassy spur and two casting positions. Check water level on all sides, filling, retreat and Continue.

### December 18 • River Meadow • [reed bends and two inlets](Verification/WorldVisualPass/RiverMeadow/README.md)

- **Coverage**. Ten of 31 surface types now have first passes, including all six ordinary Spread types. Seed 65 has 40 of 400 addresses sampled, including 24 of 43 in the Grovelands. Six seeds produced 80 eligible banks and 58 real finite draw points. None of these checks counts a visit to Sill, Marrowstye or a special encounter.
- **What changed**. At (8,6) a worn route leads uphill from the stone basin to a strongbox. At (11,6) follow the bank east past two inlets to the river shrine. Steven rejected the ladder of little loops. Every new river trail now has two usable destinations or a real way out. No tiny square loops occurred in the new walks.
- **On foot**. Used the actual foreground player. Killed a sari-snake and two vipers, survived poison, walked the path in both directions, entered the shallows and drew the last three drinks into a flask. There is no stocked fish school here. Test a real catch at Sill separately. A live wet film initially obscured the empty basin, so the empty rim has distinct wet and dry states. The 19-step shrine walk averaged 2.22 ms per paint, with 2,000 cells checked per move and no fog uploads.
- **Verification**. The 767 selected checks passed. Continue matched all 2,182 old and 2,184 new survey records. The final wet-magpie fix passed its targeted test. Its broader follow-up passed 173 of 174 checks. The seed 64 Rotling at (0,0) is missing in the same test on baseline a68d88cbc. The wet bird is visible in the rain and the flask filled at both banks.
- **Next**. Audit earlier footpaths before continuing into the Sodden. Flower Meadow (9,9) has a little square at local (23,8) in the archived seed 65 survey. Inspect it and the endpoints on foot. Check (10,9), the earlier croft paths and field access. Keep useful forks and flanks. Then compare Open Mire at (14,3) and (17,3) against actual district and site assignments.

### December 18 • Waymark • footpath review of Flower Meadow and Fallow

[Four real approaches, pursuit, crate exchange and steps in two lights](Verification/WorldVisualPass/Footpaths/README.md)

- Revisited seed 65 at (9,9), (10,9), (8,9) and (7,11). The offering path joins cart to shrine. The grove path meets stump, sack and steps. Fallow keeps its gate and real flanks around the stand. New paths have lighter bends and no little square at (23,8). Plain stairs have visible treads and yellow cloth. No new coverage credited. First passes stay at 10/31 and seed 65 stays at 40/400 with 24/43 Grovelands.
- 735 selected EditMode tests passed including 154 layouts across six seeds. Continue matched the prior 1,996 rows, preserved the earlier 96-tile trail and matched 2,093 rows after the exchange. Two counterhits and a retreat at the crate. A snake killed the test character before the dish on a separate walk. Test recorder stopped on a query after death. Full cart-to-shrine walk and descent still open.
- No paints or fog uploads over 412 observed idle frames. Four-step timings mixed. No reduction in the 2,000 cells checked on movement. Crate exchange and return checked 80 cells with no fog upload.
- **Next**. Check FieldStrips and Hedgerow paths for blind ends or double tracks. Keep damage bands and cover intact. Recheck actual farm entrances on OldRoad. Then check OpenMire (14,3) and (17,3) against district assignments and protected places.

### December 18 • Headland • farm tracks and OldRoad entrances

[Seven matched approaches, combat and the walk to the sack](Verification/WorldVisualPass/FarmTracks/README.md)

- Seed 65 revisits only. FieldStrips at (12,7), (7,10), (7,13), Hedgerow at (7,9), (9,7) and OldRoad at (8,7), (13,5). Coverage stays at 40/400, 24/43 Grovelands and 10/31 first layout passes. Fresh marks use real crossings and stock. Wheel lines clear trees and ripe rows. Both hedge routes survive. At the wagon stop the sack now rests at (33,15). The earlier masks survive Continue.
- 773 selected tests passed. The finished routes were checked in 172 fields, 155 hedgerows and 89 ordinary roads across six seeds. The shared gate fight ended with the snake dead. Walked 18 steps to take the fire-moss. Matched 1,877 gate records and 2,249 western yard records from the old save. The new save matched 1,635 after the fight and transfer, including the empty sack.
- Both desktop samples saw no paints or fog uploads over 718 idle frames. Movement still checks 2,000 cells. Arrival timings increased slightly and walking timings were mixed. Taking the fire-moss checked 26 and wrote 22 without uploading fog. No long memory soak. Other seeds have automated checks only.
- **Next**. OpenMire (14,3) and (17,3). Check actual world, named places, districts and special ownership first. Inspect both dry routes and level water edges. Keep the Peat Works rectangular pools.

### December 18 • The Sodden, Open Mire

[Two crossing plans, matched views, breach, walking clips and measurements](Verification/WorldVisualPass/OpenMire/README.md)

- First pass 11/31. Seed 65 sampled 42/400 including 2/63 Sodden, 24/43 Grovelands and 16/142 Spread. The Sodden has 14 eligible ordinary OpenMire locations on this map. Only (14,3) and (17,3) were visited. The district, named sites, caves below the mouths and other locations still need separate reviews.
- (14,3) joins three high patches. (17,3) has an inner arm and an outer bank. Real connected peat shelters the dry grass. Reeds stay beside native water and no path is painted. The first version left 18 of 41 stairs off the dry routes across five fixed seeds. With the placement filter all 41 were reachable in 73 populated chunks.
- Walked both. Fought the snake, took fire-moss, broke peat, waded, retreated, reached the stairs and returned along the other bank at (17,3). Old and revised visits and the breach persisted. The standing bank still looks intact until it breaks. Idle stayed quiet. With the new occlusion, movement did more writes and still checked 2,000 cells. Two broader failures reproduced on 679b572a6, with four allocation checks inconclusive. See the comparison notes.
- Next check ReedMaze at (13,1) and (14,2) against the actual map. Both were unvisited ordinary rolls on seed 65. Keep the Drowned Ledger, Spivenor and district out. Try offset gaps through reeds and a long clear diagonal. Make exits and threats readable without drawing paths. Watch for submerged cave entrances.

### December 18 • The Sodden, Reed Maze

[Two layouts, normal zoom comparisons, combat, cutting, harvest and Continue](Verification/WorldVisualPass/ReedMaze/README.md)

- First pass 12/31. Seed 65 sampled 44/400 including 4/63 Sodden, 24/43 Grovelands and 16/142 Spread. Visited two of fourteen ordinary Reed Maze surfaces. No new named place, mouth interior or district coverage.
- (13,1) follows alternating inlets past a woven blind. (14,2) has a diagonal between channels, two screens and openings toward both edges. No painted trail. Kept the reeds walkable. Varied the flowers after reviewing the first bank at player scale.
- Fought a sari-snake at each site. Harvested two timber with a supplied hatchet, broke through the northern screen, looted the basket and walked to the stairs and back. Continue preserved an older map and both sides of the cut. All 119 targeted checks passed, including dry routes to 34/34 stairs across 70 populated zones. Extra sight changes increased writes during the second walk. Idle stayed quiet.
- Next compare ordinary PeatCuts (19,1) and (16,2) on seed 65. Both showed uncached wilderness with no district or POI. Recheck ownership. Keep the actual Peat Works (17,7) rectangular pools intact. Separate a cut peat face from the level surface of water. Check the route from a work area back to the bank.

### December 18 • The Sodden, Peat Cuts and nighttime foliage

[Layouts, walks, damage, canopy and blink comparisons](Verification/WorldVisualPass/PeatCuts/README.md)

- First pass 13/31. Seed 65 sampled 46/400 including 6/63 Sodden, 24/43 Grovelands and 16/142 Spread. The first two of the ordinary cuttings were (19,1) with a broad face and (16,2) with short cuts and a return bank. No regional coverage credit for brief foliage checks. No named site, district or cave redesign.
- Replaced repeated trenches on fresh visits. Added a short board crossing with stored timber, a dry way back and five damage states on ordinary exposed peat. Across 34 populated chunks on five seeds, all 12 cave stairs were dry and reachable without the planks. Verified the previous generation, the new cuttings, a breach and a watching tree on Continue. Fought, cut, crossed both ways, emptied the basket, harvested timber and broke the board at the landing.
- At night sparse blinking eyes sit in visible crowns in all six surface regions, including the local low vegetation on the Beating and Overwrit. Forward branches overlap walkers while the trunk stays back. Walked under the trees at both cuttings and in the Grovelands. Removing the snag clears the eyes, shadow and wood. No new playable level, entity or save field. Two isolated blink captures had zero map paints and fog uploads in 1,001 and 941 Unity frames.
- Final 163 targeted checks passed. The broader run had three inconclusive allocation counters. Four-step means on the two cuts went from 4.72 and 4.66 ms on the old terrain to 6.35 and 5.83 ms with the new terrain and foliage. Movement still checks 2,000 cells. Night Continue matched all 1,692 visible rows.
- Next compare Causeway (17,1) and (18,2). Recheck ordinary wilderness, district and site ownership. Try one raised route with pullouts against a crossing made of two island stops. Inspect damaged boards, surface below, dark rectangles on loose planks, access to dry ground, combat and escape. Keep the rectangular Peat Works pools and ordinary level water. A playable upper surface on walls was discussed only.

### December 18 • Wink • character eyes and foreground cover

[Watch the faster blink](Verification/WorldVisualPass/Blink/QuickWink.mp4) · [Gameplay, foliage, timing and limits](Verification/WorldVisualPass/Blink/README.md) · [Walkable Upper Levels, Bridges and Underpasses](WALKABLE-UPPER-LEVELS.md)

- The player requested two successive halvings of eyelid duration. The traveler's blink is now 47.5 ms. Other matching visible faces, the grazing animal, wet magpie and night glances use the same fourfold change. Walk, combat and death poses take precedence. Front branches use 84% opacity over an actor. The trunk stays behind.
- Sampled existing seed 65 locations at (19,1), (3,6) and (7,3). The two first layout counts stay at 13/31 surface types and 46/400 surveyed locations. At (19,1) a dagger killed the snake and Continue matched all 1,784 visible rows. Wink showed zero map passes and fog uploads over 1,207 idle capture frames. Four moves cost 820 writes and 7.35 ms per pass versus 810 and 6.27 ms in Turves. NPC positions differed after walking. No change to the 2,000 checks per move.
- **New priority from Steven.** Walkable Upper Levels, Bridges and Underpasses supersedes the Causeway queue. Five geometry tests cover a continuous underpass, upper crossing, stairs, boundaries and the actual populated Old Road layouts at (8,7) and (13,5). This is a tested layout model. No live generation or saved map changed. Next give each body and item one authoritative surface and prove independent occupancy above and below. Keep Causeway, seasons, housing and the mire boat queued.

### December 18 • Archway • first playable Old Road bridge

[Walk under and over](Verification/WorldVisualPass/Archway/Passage.gif) · [Before, after, storage and saves](Verification/WorldVisualPass/Archway/README.md) · [Next steps for upper levels](WALKABLE-UPPER-LEVELS.md)

- Fresh Old Road only at (8,7) when both banks fit. Seed 65 retains its 430 paving stones. Three empty crates sit above the road verge. Two stairs and the open span share the zone with the lower road. No new surveyed location or layout type. Coverage remains 13/31 and 46/400. The separate (13,5) road stays flat.
- Passed beneath and above, shared (43,18) with a live sari-snake, stored two dried meat, saved, broke the crate, recovered the stack and fought after descending. Continue matched 2,092 visible rows while stocked and 2,093 after removal and combat. The first observed spill was lost to a foundation and then invisible on the paving. Both issues were fixed and replayed. Confirmed the step sequence again in one continuous 21-move walk.
- First three matched steps cost 251 writes per pass against 244 and 3.68 ms against 3.24 ms in Wink. No idle map pass or fog upload. Movement still checks 2,000 cells. Further work includes level-aware pursuit, Look, ranged lines, sight, lighting and support changes. Keep Causeway, seasons, housing and the craftable mire boat queued.

### December 19 • Pursuit • Old Road stairs and shared coordinates

[Watch the pursuit](Verification/WorldVisualPass/Pursuit/Pursuit.mp4) · [Matched views, floor selection, pickup and saves](Verification/WorldVisualPass/Pursuit/README.md)

- Seed 65 at (8,7). A sari-snake climbed on turn six and attacked on turn ten. L then Tab showed the two occupants of (43,18). After Continue the fight ended on the deck. Controller cues matched the descent and return. Picking up a heavy body no longer moves it through the floor on refusal.
- 791 targeted tests passed. Continue matched 2,089 rows in the fight, 2,094 on the lower landing and 2,089 after the refused pickup. New saves report the same version in the summary and both binary fields.
- Ten waits increased from 528 to 645 writes and 1.56 to 1.80 ms per render pass with a moving enemy. Idle and Look had no map passes or fog uploads. Walking still checks 2,000 cells. See the verification note for measurement limits.
- Every raised area needs a way up and back plus a demonstrated use for the player or another creature. Next check ranged lines, sight, shelter and support before adding working terraces. Coverage stays at 13/31 formations and 46/400 locations. Causeway remains queued.

### December 19 • Clearcast • Old Road combat and retrieval

[Watch both throws and both routes](Verification/WorldVisualPass/Clearcast/Clearcast.mp4) · [Matched aiming, pickup, damage and saves](Verification/WorldVisualPass/Clearcast/README.md)

- At (8,7) on seed 65, a dagger aimed west across the bridge used to target a snake underneath it. It now lands on the west court. Once the snake climbed the stairs, a second throw dealt 7 damage. A separate throw from the lower road landed under the arch and was recovered after Continue.
- 1,406 isolated checks passed. Three saves matched 2,090, 2,086 and 2,092 visible rows on Continue. The matched throw changed 68 tiles before and 65 after. Walking still checks 2,000 cells per step. Idle map passes and fog uploads stayed at zero. Persistent gas and elemental fields remain ground-only.
- No new generation or survey addresses in this pass. Initial generation coverage stays at 13 of 31 types and 46 of 400 seed 65 addresses. Steven requested other chunks and biomes next. Start with the [Field Strips farmyards](Verification/WorldVisualPass/FieldStrips/README.md) at (7,10), then compare the Sodden Causeways at (17,1) and (18,2). Test real harvest and storage on a rounded rise, a working lower lane and clear two-way routes after population. Keep the existing cave approach, lower ripe row and protected locations clear.

### Dec 19 • Combat Momentum takes priority

Steven moved [Combat Momentum](COMBAT-MOMENTUM.md) ahead of the next raised farm. The first TwoYards experiment is parked outside the release. Revisit the sack and the blocked approach when FieldStrips resumes. No new geography shipped here. The existing Old Road bridge and a flat Grovelands save were used for combat and Continue checks. Coverage stays at 13 of 31 types and 46 of 400 seed 65 addresses. Follow FieldStrips with the Sodden Causeway and other biomes.

### December 19 • Thresh • A working field above the wagon lane

[Watch the route and harvest](Verification/WorldVisualPass/Thresh/Thresh.mp4) · [Compare both yards, the crop and the sacks](Verification/WorldVisualPass/Thresh/README.md)

- Spread, Field Strips, two-yard variant. Fresh seed 65 (7,10) has a solid turf bank with a south flight from the wagon lane and a lateral step from the west. One existing ripe patch and a spare sack moved up. Cutting the grain leaves visible stubble. The track still leads to the lower store.
- The player harvested a sheaf as a sari-snake climbed the steps, fought on top, stored three sheaves including two from the pack, saved, recovered them, walked both stairways and delivered the grain below. Both saves matched 2,249 visible rows on Continue. The visited flat farm retained all 2,250.
- All 294 targeted checks passed. The generator raised four of 92 populated two-yard layouts across six seeds. Other placements were seed 65 (10,5) and seed 817 (9,6) and (11,15). Only (7,10) had a foreground walk. The sample adds no new surface type or survey address. Coverage remains 13 of 31 types and 46 of 400 seed 65 addresses.
- Arrival writes rose from 6,975 to 7,041. No idle map passes. Lower travel still checked 2,000 cells each step. No dedicated farmer task was added. Sight, lighting and weather remain partly shared.
- Next visit the Sodden Causeway at (17,1) and (18,2). Give a dry upper crossing a real use over wet ground, with dry approaches, safe returns and a route through the water below where appropriate. Follow with other biomes.

### December 19 • Trestle, the Sodden Causeway

- [Foreground crossing, before and after, combat and wading](Verification/WorldVisualPass/Trestle/README.md). Seed 65 (17,1) has a long span with opposing passing bays. Two shorter crossings change direction on a dry island at (18,2). Dry landings, real pools below, a loose sack off the lane when available and a longer route around the water. Earlier flat saves retain their boards.
- First layout pass now covers 14/31 surface types. Seed 65 sampled 48/400 addresses including 8/63 Sodden, 24/43 Grovelands and 16/142 Spread. All 19 eligible Causeways on five fixed seeds had dry access to every bay, map connection and eight cave entrances after population. Keep named locations and district work separate.
- At (18,2) a snake climbed after the player. The player fought in the bay, took a speed tonic, continued on top, broke a loose apron board and returned across the dry deck at 41 HP. Wading below dropped health to 38. Continue restored the player below and another three steps left 35 HP. Keep structural supports protected.
- Four strikes on a loose board wrote 36 tiles each, down from 588 by reusing unchanged visible pool surfaces. All 237 final targeted checks passed. Five unrelated failures and three inconclusive checks reproduced in the prior release. No idle map passes or extra fog uploads. Full arrivals took longer and movement still checks 2,000 cells. See the comparison notes.
- Next compare Bog Face at (18,1) and (17,2) before moving to other regions. Try an accessible work shelf over a dry low path where it changes how someone can gather or escape. Keep buried finds hidden.

### December 19 • Highcut, Sodden Bog Face

- [Matched views, both walks, the fight and Continue](Verification/WorldVisualPass/Highcut/README.md). Fresh seed 65 (18,1) has a long working rim above a dry lane. At (17,2) two faces meet around recessed steps above two pools. Each has a side stair and a woven basket of dried peat on the upper route. Ordinary low banks remain cuttable. Buried finds stay hidden.
- First pass now covers 15/31 surface types. Seed 65 sampled 50/400 addresses including 10/63 Sodden, 24/43 Grovelands and 16/142 Spread. Keep named and district sites separate. Five seeds yielded 35/35 ordinary shelves with tested dry routes, including 16 cave entrances. All 286 targeted tests passed.
- Walked both ways at both sites. A snake pursued the player up the recessed steps. The player took a brewing ingredient, fought on the shelf, left by the east steps, fought a bandfrog, cut a passage, walked through and saved back on the shelf. Continue restored the opening, the empty basket and the player’s brick. Three visible comparisons matched including the prior flat visit.
- Matched movement cost rose from 666 to 725 writes per step. Full arrivals also cost more. Taking the brick checked 78 cells and wrote 99 tiles with no fog upload. No idle map passes. The current renderer still checks 2,000 cells on movement.
- Next compare Drowned Copse at (17,0) and (18,3), then move into the Beating at Salt Pan. Look for a real salvage destination or working stage near the drowned trunks while preserving a lower route. Keep special sites safe.

### December 19 • Deadfall, Sodden Drowned Copse

- [Matched views, two walks, harvest and Momentum levels](Verification/WorldVisualPass/Deadfall/README.md). Seed 65 (17,0) has a plank walk to a raised grassy knoll. At (18,3) a woodcutter’s stage stands over plain shallow water. Each side flight now reaches the low lane without relying on the upper crossing. The original island landings failed that check across all five seeds.
- All six ordinary Sodden surface types have had a first layout pass. Overall 16/31 types and 52/400 sampled seed 65 addresses, including 12/63 Sodden, 24/43 Grovelands and 16/142 Spread. Special sites and the remaining individual visits stay separate. Across five seeds 38/38 eligible copses passed, with 801 span cells and 17 cave entrances. All 382 targeted tests passed.
- Both layouts were walked in both directions. The player fought on the knoll, took timber, recovered a hatchet on the stage in a separate walk, chopped a low tree and went under the stage. Five Continue comparisons matched including the old flat visit. On the knoll walk, Melee and Short Blades each reached their own first permanent level. Both bonuses persisted through 108 waits and Continue.
- New arrivals cost more. Three matched steps wrote 426 tiles per step against 453 previously, with no fog uploads. No idle map passes. The tree harvest still checked 2,000 cells. Preserve independent dry approach checks for future crossings.
- Next try the Beating’s Salt Pan. Verify fresh eligible sites before committing to (15,13) and (18,13). Keep the center exposed and the salt deposits usable. Compare a western shelf and separated outcrops. Protect special sites and the existing stepped sand ledges.

### December 19 • Saltwind, Beating Salt Pan

- [Daytime comparisons, night return and combat](Verification/WorldVisualPass/Saltwind/README.md). First Beating layout pass at seed 65 (15,13) and (18,13). Use nearby deposits to shape a shared bench or put the most distant pair on separate outcrops. Keep both low and raised mining, existing mineral counts, saved visits, glare, the open center and named locations. The salt workers’ trays, shards and veins retain their world coordinates.
- All 736 targeted tests passed. Five seeds, 115/117 eligible pans raised, 36 split, 165 upper deposits and 66 reachable cave entrances. Two remained flat. A reserve now keeps all original salt deposits including one previously lost at seed 64 (1,14). Confirmed five Continue comparisons. The player harvested from all three example shelves. Day and night fights included deaths. A night retry crossed the western outcrop both ways, with the snake and sky-sari following up onto the shelf.
- More arrival writes and longer draws. Three east steps averaged 143 to 137 writes and 8.50 to 9.82 ms. Still 2,000 checks per walking turn and no idle redraws. Keep the nearly straight bedding, protected sites, open crossings and low mining routes.
- First passes now cover 17/31 surface types. Seed 65 sampled 54/400 addresses including 2/107 Beating, 12/63 Sodden, 24/43 Grovelands and 16/142 Spread. Next compare Ruin Field at (19,12) and (13,14), with (14,15) as another candidate. Test actual shade and access to the low streets. Keep other sites, remaining generators and cave work queued.

### December 19 • Portico, Beating Ruin Field

- [The broken court and twin arches](Verification/WorldVisualPass/Portico/README.md) at seed 65 (19,12) and (13,14). Walked both stairs at both sites, took the dried meat, fought on top, returned to the street, checked Continue on the vault, street and older flat visit. The darker paving shelters from glare and dives. Existing doors, brush and weak walls remain on the low street.
- All 677 targeted checks passed. Five seeds, 39/64 ordinary sites raised, 17 single and 22 twin. All 20 cave entrances on those sites reached on the low street. A separate stair layer keeps ground actors visible. Additional arrival writes, the same 549 writes per matched east step, 2,000 checks each and no idle redraw. The existing ComputeBuffer warning remains.
- First passes now cover 18/31 surface types. Seed 65 sampled 56/400 addresses including 4/107 Beating, 12/63 Sodden, 24/43 Grovelands and 16/142 Spread. The map above now also marks both Saltwind visits. Next compare Dune Belt at (0,14), (19,14) and (3,15). Keep named and protected sites separate.

### December 19 • Windward, Beating Dune Belt

- [The pass, long slope and lee](Verification/WorldVisualPass/Windward/README.md) at seed 65 (0,14), (19,14) and (3,15). Compared all three in daylight. Walked both sides of the pass, found shade under the awning, harvested two bones, returned after Continue and climbed back at night. In a separate run the awning tore and fell after six hits. Its shadow cleared and the other stairs still worked. The third arrival included a fatal encounter with a sky-sari on low ground.
- On five seeds 66 of 68 ordinary sites carried 53 single and 13 paired layouts. Each of 79 separate ridges had two stairs. All 36 cave entrances on those sites remained reachable below. Tested a merchant ducking under the cloth and a marked dive meeting new cover. Old visits stayed flat. The three arrival paints cost more writes. Matched movement still checked 2,000 cells and wrote 612 per step. No idle map passes. The existing ComputeBuffer warning on exit remains.
- First passes cover 19/31 surface types. Seed 65 sampled 59/400 addresses including 7/107 Beating, 12/63 Sodden, 24/43 Grovelands and 16/142 Spread. Next compare Caravan Road stops beside working lanes. No named site or deeper floor counted here.
- The map now also marks the six recorded Trestle, Highcut and Deadfall visits. They were already included in the totals above.

### December 19 • Waystation, Beating Caravan Road

- [Before and after, both walks and the refill](Verification/WorldVisualPass/Waystation/README.md). Seed 65 (19,13) has a shaded court with a single drink above the cistern. Walked up from the road, fought a snake, drank the water, saw Melee and Short Blades reach 30/100, and reloaded. In separate attempts the side stair led to the cistern, where the player emptied it into a flask or topped up the skin. The exposed approaches were lethal several times.
- At (2,15) the player entered the freight court from the west, took the bandage, descended east and reached the road. Continue restored the empty basket. Took it too and walked out again. The old flat approach still loads. Compared three more staged arrivals at (14,14), (13,15) and (16,16). The first stayed flat. Named sites are excluded.
- Five fixed seeds, 43/59 ordinary roads raised in the final 981 passing checks. 27 water courts and 16 freight courts. Two stairs per court, all 19 cave entrances on those maps reachable below. The focused run placed 44 on those same seeds. The cause of the variation is unconfirmed. The first art pass hid part of a cairn and overlapped a post. The placement check now protects the rear margin. Visible additions took more arrival writes. Matched movement wrote 232 then 233 tiles per step, still 2,000 checks, no idle map paints. The existing ComputeBuffer warning remains.
- First passes now cover 20/31 surface types. Seed 65 sampled 64/400 addresses including 12/107 Beating, 12/63 Sodden, 24/43 Grovelands and 16/142 Spread. Compare Wind Barrens next, including fuel gaps and actual escape from fire. Keep settlements and deeper visits separate.

### December 19 • Firebreak, Beating Wind Barrens

- [Six matched visits and the retreat](Verification/WorldVisualPass/Firebreak/README.md). Seed 65 at (16,13), (17,14), (0,15), (1,15), (18,15), (19,15). The fourth visit stayed flat. At (18,15) lit two bushes, climbed to (46,5), then descended east to (55,6) with 41 HP. A separate run harvested one bone on top, reloaded and came back down with 40 HP. At (19,15) the same tactic failed under attack at night.
- Five seeds, 115 of 122 ordinary sites raised, 38 paired and 77 single, 63 ground cave entrances on raised sites. Two stairs and one harvest per shelf. No extra paths. Ground fire spread and heat on a shelf are separate. Three steps still checked 2,000 cells each, 304 then 274 writes per step. Arrival costs vary. No idle paints. The existing ComputeBuffer exit warning remains.
- The two focused Caravan Road runs agreed on all 59 ground populations and 44 raised courts. The wider run changed ground occupants on 35 roads and placed 43 courts. Check fresh placement inputs at seed 1 (10,18), 17 (6,19) and 64 (9,18) before changing any populated world. Old visits stay intact.
- First passes cover 21/31 surface types. Seed 65 sampled 70/400 including 18/107 Beating, 12/63 Sodden, 24/43 Grovelands and 16/142 Spread. Brine Lens is next.

### December 19 • Strandline, Brine Lens and walking height

- [Six arrivals, a harvest and the lower pool](Verification/WorldVisualPass/Strandline/README.md). Seed 65 at (17,13), (16,14), (4,15), (5,16), (14,16), (2,17). Kept the first site's finite crust. At (4,15) a counterstrike killed a snake, the player harvested two salt, reloaded above the spent vein, took the east steps and drew four brine into the emptied tonic flask. Pool held 86 after reload.
- Five seeds yielded 18 arcs and 33 tongues in 55 ordinary sites, two flights each and 22 cave stairs. Keep dry routes around the three pools. A standing actor's feet now sit eight pixels inside the raised surface. Replayed Wind Barrens (18,15), including the bird and both stairs. Test static snake shadows and fog, animated footsteps and far-side overlap.
- All 89 focused checks passed after correcting a ground-only Salt Pan rendering assertion. Earlier landing run had 229 passes and one skipped allocation counter. Walking still checks 2,000 cells. The three measured eastward steps were slower with fewer writes. The exit warning persists.
- First passes cover 22/31 types. Seed 65 sampled 76/400 including 24/107 Beating, 12/63 Sodden, 24/43 Grovelands and 16/142 Spread. Revisit Tendril Fen next. Keep goals for the remaining types and named sites.

### December 19 • Mossreach, Tendril Fen and stair placement

- [Both side descents, timber and stone stairs, conversation and harvest](Verification/WorldVisualPass/Mossreach/README.md). Four solid treads widen at the foot. The traveler turns away when climbing the near face. Animated steps, contact shadows, resting actors, eyelids and cues follow the surface. Creatures without walk frames still move tile to tile.
- Seed 65 (7,3) has two planks over the west fork and a speaking tendril on top. Asked about the Choir, harvested two grove-red, saved, reloaded, crossed and descended the far stairs. Walked over a quiet vent and hit a snake on low ground. At (0,8) one bank rises without a bridge. Matched five other flat arrivals, plus the old flat save at (7,3). Replayed the Beating at (16,14) and (4,15) to check left and right descents.
- Five seeds gave 12 rises in 35 ordinary Fens. Eleven single banks, one crossing and five cave stairs on raised maps. Both flights and the other voice in the water must stay accessible. Leave the Woven Doll alone. All 138 focused checks passed. Nine hazard presentation failures in a wider run also failed on clean 609a830ff. One skipped measurement. Three eastward steps averaged 375 then 372 writes. Still 2,000 checks per step and the ComputeBuffer warning on quit.
- First passes cover 22/31 surface types. Sampled 80/400 addresses at seed 65 including 28/43 Grovelands, 24/107 Beating, 12/63 Sodden and 16/142 Spread. The map now includes the six Strandline visits and the four new Fen visits. Fruiting Wall is next.

### December 19 • Sporewalk, Fruiting Wall and recessed stairs

- [Compare timber and stone, walk the stairs and open a raised log](Verification/WorldVisualPass/Sporewalk/README.md). The lower two steps widen into solid cliff where available. Side flights still carry travelers in either direction.
- Five populated seed sweeps placed a useful shelf at 23 of 55 wilderness walls. All 23 had two working entrances. Keep the ground route through the breakable stand and the log behind it. Reject a shelf that strands a patch of ground, blocks a stair, covers a route or has no usable log.
- Seed 65 revisited the bends at (7,4) and (7,5). The wider comparison included (3,0), (6,0), (6,1), (0,6), (5,6), (0,7), (5,7), (3,8) and (3,9). Count (6,1) only once. These are camera samples, with on-foot trials at selected sites.
- Sampled 88/400 addresses, including 36/43 Grovelands, 16/142 Spread, 12/63 Sodden and 24/107 Beating. First passes still cover 22/31 surface types. Spring Grove is the next upper level study. Keep the spring and speakers reachable.

### December 19 • Springwell and Forkshot

- [Compare the banks, walk both stairs and fire across the clearing](Verification/WorldVisualPass/Springwell/README.md). A raised harvest at (6,5), a longer aisle at (6,4) and a lower speaking place at (4,7). The seep and all four approaches remain on the ground. No new path paint.
- Fresh ordinary groves on seeds 1, 17, 64, 65 and 777 gave 46 banks in 63 populated sites, each with two stairs. Three carried a speaking tendril, 21 included storage, 16 were in young aisles and 21 cave entrances remained accessible in raised maps. Visits and population order affect the fit.
- Added seed 65 arrivals (1,8) and (2,8). Now 90/400 sampled, with 38/43 Grovelands, 16/142 Spread, 12/63 Sodden and 24/107 Beating. The other nine grove comparisons revisit known places. First passes cover 22/31 surface types.
- [Slingshots](SLINGSHOTS.md) took priority during this pass. Next terrain study is Composting Field. Keep the old fields and the Woven Doll site protected.

### December 19 • Loamyard

- [Compare the Composting Fields and walk the separate platforms](Verification/WorldVisualPass/Loamyard/README.md). Each rise sits one block above ground. Separate beds have their own stairways and stand across a ground lane from one another. Keep this height limit throughout the world.
- In five seeds, 22 of 30 ordinary fields supported a raised search bed. Five of those also supported a separate packing bed. Dry exits and ten cave entrances stayed accessible. Unsuitable fields stay flat.
- Sampled (2,6) during layout review. Seed 65 coverage now stands at 91/400 with 39/43 Grovelands, 16/142 Spread, 12/63 Sodden and 24/107 Beating. First passes cover 22/31 surface types. Next compare the shared gate and long corner in Hedgerow.

### December 19 • Headgate

- [Compare the shared gate and long corner](Verification/WorldVisualPass/Headgate/README.md). A packing bank beside the loading spur and a separate tool or berry bank each rise one block. Intervening paths stay on the ground. Five seeds gave 54 raised holdings across 122 eligible sites. Eleven supported two separate banks. Twenty-seven cave stairs remained on the ground in the raised holdings.
- Revisited Loamyard (6,2). The dark edge under its compost made a level planting row look like another ledge. Soil now breaks up into the turf on the same walkable surface. The lower face still casts a shadow.
- Seed 65 coverage stays at 91/400, including 39/43 Grovelands, 16/142 Spread, 12/63 Sodden and 24/107 Beating. These were revisits. Initial passes cover 22/31 surface types. Next return to Flower Meadow (9,9) and (10,9).

### December 19 • Bellflower

- [Flower Meadow slopes and both walks](Verification/WorldVisualPass/Bellflower/README.md). At the fork (9,9), the sign and offering dish share a rise above the path. In the crescent (10,9), stairs reach the sack. Each has a separate berry hill. Both keep the active ground walk. Across five seeds, 13 of 77 ordinary meadows took a rise, three had two separate ones and all six cave entrances in those fields stayed on the ground.
- Steven asked for clearly visible slopes around the far and side edges. Carry the bright grass crest, roots and darker foot around those bends and leave the walking plane level. Dusk still tints high flowers darker than ground flowers. The 105-test run passed. Vipers used both stairs. Three reloads matched 2,206, 2,203 and 2,359 surveyed entries. Arrivals cost more and harvesting still checks the whole map.
- Seed 65 coverage remains 91/400 including 39/43 Grovelands, 16/142 Spread, 12/63 Sodden and 24/107 Beating. Both sites were revisits. First passes cover 22/31 types. Next check Fallow at (8,9) and (7,11).

### December 19 • Stubble

- [Softer meadow slopes and the Fallow walks](Verification/WorldVisualPass/Stubble/README.md). Steven requested softer edges and then a slightly thinner band. Preserve the narrow shaded grass around the far side and the corners, with interrupted roots, a level top and clear stair openings. Keep that treatment for new grassy slopes.
- Last gate (8,9) holds the original provision sack on a small bank. On thorn island (7,11) a crate and a berry bush have separate rises at the same height with ground between them. Across five seeds, 15 of 48 eligible crofts gained a bank, one had two, and six cave stairs stayed reachable. The 251 final checks passed.
- Revisited (9,9), (10,9), (8,9) and (7,11). No new seed 65 addresses. Still 91/400 including 39/43 Grovelands, 16/142 Spread, 12/63 Sodden and 24/107 Beating. First layout passes cover 22/31 types. Next check River Meadow at (8,6) and (11,6).

### December 19 • Willowbank, River Meadow in the Spread

- [Desktop comparison and walk](Verification/WorldVisualPass/Willowbank/README.md). At the reed bend (8,6) a long berry bank follows the shore. A small pool on its lip feeds the river. The strongbox remains on a separate bank facing the trail. At the inlets (11,6) the shrine has an approach from the old path and a side exit. A separate working strip carries the stocked crate. Both visits used the original seed 65 addresses.
- Each rise stays one block high. Two dry approaches per walk. A creature can retreat to the stone. New generation tries existing stops first and then an exposed stretch of river to serve as an alternate route with water. Across five seeds 12 of 65 eligible visits fit, four had two walks and three had falling water. Four cave stairs stayed accessible.
- Six real drams in the upper pool, one down every twelve player turns. Visible movement continues between turns. Separate water inventory below, permanent river independent of that inventory. A carried flask can collect either supply on the corresponding floor. No new fish stocks. A south-facing lip is the only supported fall so far.
- Matched runs had no idle map passes or fog uploads. Some extra initial rendering cost, especially at the bend. Walking still checks 2,000 cells. See the comparison for timings, copies of the original views and the current limits.
- Still 91/400 seed 65 locations sampled, 22/31 initial surface types. Next is Cascade Gorge in the Stump. Use lengths and silhouettes that follow terrain, including broad surfaces and complete layout revisions. Revisit existing single and isolated rises in each biome. An island needs an actual reason for being separate. Keep both the lower network and each upper activity accessible.

### Cascade Gorge · Sprayfall

- [Ground graphics, routes and checks](Verification/WorldVisualPass/Sprayfall/README.md). First visited seed 65 at (2,1) and (3,1). The older Stump material pass was still active. Replaced the visible floor, cliff, ledge and water treatment before placing raised terrain. Fog retains observed materials. The mountain palette changes from rust and quartz to cool violet at night.
- The longer outside shore carries a spring. A fallen trunk crosses a second pool on the same single upper level. Wildlife keeps the lower basin. Tested 33 fresh ordinary foothill maps across three seeds, four approaches per pair. Cave stairs stay on dry ground.
- Running total 93/400 surface locations sampled and 23/31 variation types visited. Check graphics first in Grainfield and Buttress Ridge, then the two summit types and Overwrit. Revisit earlier single rises for function, shape and variety. Willowbank is a reference for usefulness only.

### Stump slopes · Heartwood

- [Ground comparisons and mining trip](Verification/WorldVisualPass/Heartwood/README.md). Seed 65 at (2,2), (4,2) and (4,5). These three ordinary slopes had the older material treatment. Checked western and eastern Grainfield and Buttress Ridge in the running player before and after updating ground art. The three surveys matched 6,796 visible records. Checked height separately after that.
- Two separate one-block workings per map. The grain runs across the field. At Buttress Ridge the roots narrow toward the traveler. Each carries four actual veins. Four more stay by the lower crossing. The ascent and a second route out work before a single piece is mined.
- All 21 populated maps in seven tested seeds kept both climbs to each working and ground access to all 11 cave descents. These are first passes. The seed 65 survey now covers 96/400 locations and 25/31 variation types. Check Summit Scrub and Rim Forest next, then Overwrit. Revisit isolated rises across earlier biomes. Keep protected sites and old visits intact.

### Stump summit · Skycup

- [Scrub and forest floor comparisons, buildings and water](Verification/WorldVisualPass/Skycup/README.md). First seed 65 visits to north, east and south Summit Scrub at (3,2), (4,3) and (3,4), plus Rim Forest at (2,3). Ground first, then separate water and shelter ledges. Older flat visits retain the terrain configuration. The connected brine on eastern Grainfield now has a shoreline.
- All four ordinary summit addresses at seven seeds had a pair of useful rises, each with two flights. The lower routes kept all 11 cave descents. Shelter roofs and breakable walls rise above the platform. The player stays on the ground or the single upper floor.
- Sampled 100/400 surface addresses and 27/31 variation types. Next check Overwrit’s three rims on foot, including the last inhabited approach. Keep the Blank empty. Revisit the early isolated rises after Overwrit. Named sites, caves and the remaining individual addresses still need separate review.

### Summit building sprites · Joinery

- [Sprite handoff](BUILDING-SPRITE-HANDOFF.md) and [live assembly, damage and restart evidence](Verification/WorldVisualPass/Joinery/README.md). All future buildings need independently reusable wall, roof and floor or ground pieces. Each new summit shelter now has three wall blocks, nine boards and nine roof sections. One old visit kept its original shade provider and all 2,219 survey records.
- Walked into the aid shelter at (3,4), took its bandage and broke one roof section and a different floor tile. The 2,234 surveyed rows matched after a full restart. Walked out by the side steps. Climbed to the timber store at (2,3), took the timber and walked down the other way. Tests covered 28 populated maps across seven seeds and a wider porch.
- The same four summit locations were revisited. Totals remain 100/400 seed 65 locations and 27/31 surface types sampled. Next check the ground art in the three Overwrit rim variations. Preserve the Blank and protected sites. Review earlier detached rises and legacy buildings when returning to each variation.

### Overwrit · Lastlight

- [Ground comparisons, walk, damage and checks](Verification/WorldVisualPass/Lastlight/README.md). The prior pass missed the three inhabited rims. Removed black backings under plants and cave stairs. The northern and eastern Green Rim at (0,9) and (2,9) show the last shoots of the grove. Dry Rim at (1,13) and (2,14) uses a thin sandy shoulder and twig fans. Pilgrimage Rim at (3,10), (4,11) and (4,12) faces the Spread. The gathering keeps its two benches, unlettered stone and Margincress. The Blank at (1,10) is an unchanged control.
- Seed 65 has now been sampled at 108/400 addresses and at least once in each of the 31 surface types. The map above also catches up with the nine Stump visits recorded in Sprayfall, Heartwood and Skycup. These counts include controlled arrivals. Most individual addresses and special layouts still need review.
- Next try a harvest bank on fresh Green Rim. Preserve old visits, the quiet interior, gathering and reserved Unsaying. Test actual use, ordinary climbs and descents, the remaining lower route, cave stairs, edits and Continue. Follow with Dry Rim and Pilgrimage Rim, then revisit the early isolated rises.

### Overwrit · Greenfold

- [Three working banks, film, controls and verification](Verification/WorldVisualPass/Greenfold/README.md). On seed 65 the cave at (0,9) keeps its low approach below the high Hollowchime bed. The planting ground at (1,9) takes carried seed. At (2,9) the Greybladder bank bends along the east edge. Harvested there, loaded the save, picked up both items, descended and took the seed to (1,9). Planted, watered and walked down the far side. Travel between locations was staged.
- All 21 populated Green Rim checks over seven seeds fitted two usable beds and two routes. The nine wild pairs stayed in place horizontally. The other twelve gained open soil. Nine cave descents remained reachable. Existing visits retain their saved layouts. Keep the Blank, Unsaying and gathering intact.
- Adding (1,9) brings the running total to 109/400 sampled locations, including 9/23 in the Overwrit. The 31/31 count is surface types sampled. See the [address review](#address-review-after-the-overwrit) for the distinct graphics and height checks still needed. Next inspect (0,13) before adding useful height on Dry Rim, then cover Pilgrimage Rim and revisit all five earlier biomes.

### Overwrit · Suncut

- [Matched Dry Rim views, walks and tests](Verification/WorldVisualPass/Suncut/README.md). Inspected (0,13) first and compared all three Dry Rim addresses with the existing Lastlight ground. The western fan, middle crop terrace and curved shoulder now join two low approaches. Harvested Absentmint at (1,13), collected the seed after Continue, descended, fought on the lower route and walked to the old cave stair. Planted and watered that seed at (0,13). Travel between chunks was staged.
- Across seven seeds, all 21 placements had two usable flights, a shorter crossing with diagonal movement and two growing beds. All 12 descents stayed reachable. Old flat and Greenfold visits retained their terrain. The western arrival took more render time. Both versions had zero idle map passes and fog uploads.
- Visits to (0,13), (3,13) and (3,14) bring the running total to 112/400, including 12/23 Overwrit. Both southern Pilgrimage Rim addresses have the new ground. Next check all five Pilgrimage Rim layouts for useful routes. Preserve the gathering at (4,12), the Blank and the Unsaying. Then [review every address](#address-review-after-the-overwrit) across the five earlier biomes, tracking ground and playable height separately.

### Overwrit · Wayside

- [Five comparisons, walking film, save checks and timings](Verification/WorldVisualPass/Wayside/README.md). Compared the Pilgrimage Rim at all five addresses. Kept the last two road columns, the gathering and its approaches low. At (3,14), the Binderroot pair sits across the entry road. Harvested below, walked the seed up, planted it, watered it and returned both ways after Continue. At (4,12) harvested above the gathering, descended the front flight and broke the waymarker in the isolated player. Loaded the changed site and walked out. Crossed (4,11) by day and returned at night. The two remaining addresses have automated movement checks.
- Across seven seeds all 35 terraces had two growing beds and two working flights. All 14 descents remained accessible. The original quiet interior remains flat and the Unsaying stays reserved. All eleven inhabited rim addresses have initial comparisons and height checks. The playtest map is unchanged at 112/400. Generated surveys are tracked separately.
- [Seed 65 address review](Verification/WorldVisualPass/Wayside/AddressReview.md). All 377 earlier addresses now have an opening inventory. There were 169 with an upper surface, including 48 with more than one separate section, and 208 flat. All 434 stair pairs were locally clear in both directions. The inventory does not count as an on-foot review or a visual pass. Begin with the seven Grovelands Tendril Fens. Five generated flat. Compare the ground and the two earlier rises at (7,3) and (0,8) against the flat locations at (0,0), (5,0), (0,1), (5,1) and (1,5). Then review the rest of the Grovelands and the other four biomes, including sites with their own builders.
