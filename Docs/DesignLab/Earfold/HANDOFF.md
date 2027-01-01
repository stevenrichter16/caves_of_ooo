# Build Earfold · physical village and silent NPCs

## Assignment for the implementation agent
Create one inhabited surface village in Caves of Ooo. Build the living shelf, theatre, homes, work areas, paths, water source and people shown below. Stop when the player can walk the village and recognize who works where. Leave every resident silent.

Start a fresh implementation branch from `origin/codex/earfold-design`. The game baseline is [the second Grovelands art pass](../../ArtReviews/Grovelands/README.md) at `72ca5acc4`. Keep changes off `main`. Do not open or run Unity or use Unity MCP. Follow [project guidance](../../../AGENTS.md) and [sprite and animation standards](../../SPRITE-AND-ANIMATION-STANDARDS.md) for production art. The five studies are alternatives. Build **Earfold only**.

## What the player should see

![Earfold with its violet spiral, inhabited outer walk, east opening and southern cut](The-Early-Laugh/images/01-earfold.png)

A travelling company found shelter under a living shelf that carries sound around a bend. They stayed. The Choir grew the wall. People brought the planks, hoops, cloth and pots. Show the difference in how everything stands up. Beds tuck into the dry folds. Poles hold up the curtains. Nothing is nailed through a gill.

From the east the player sees a porter unloading canvas. Following the wall past the beds and drum frames eventually brings them to the audience. Coming through the south cut, the player reaches the front row almost immediately. The **two approaches, empty mat and ivory drum** should all read at normal zoom with the interface hidden.

Use the image for silhouette and materials. Use the plan below for travel and occupancy. The illustrations are references only. Keep the second pass's moss, peat, canopy shadows and surrounding trees. Give the continuous scalloped shelf a dark violet face, narrow apricot lip and deep ochre pleats. Keep the lip directly over solid cells. Use low fungal light, no open fires. Reserve the gold hood for the player.

## Proposed blocking plan

One 80 × 25 zone, origin at top left. Row numbers sit outside the grid. The coordinates and IDs here are proposed implementation defaults. Adjust for sprite footprints while preserving the routes and sightlines.

```text
   00000000001111111111222222222233333333334444444444555555555566666666667777777777
   01234567890123456789012345678901234567890123456789012345678901234567890123456789
00 ................................................................................
01 ................................................................................
02 ................................................................................
03 ......................###############################...........................
04 ...............#########...rrr..............bbbb.I.##########...................
05 ............#####..fffMff..................................#######..............
06 .........#####............................................bb....######..........
07 .......####....................................................bb...####........
08 ......###...................##################..............Tlll......####......
09 .....###................#####......---.......####.......................###.....
10 .....##.wwV..........####..........==D==*==.....###.............................
11 .....##............###.............========.......###...........................
12 .....##...........##................................###.........................
13 .....##..........##.o.....O..........................##.........................
14 .....##.ww.......###...............m.m.m......X....####...............#####.....
15 ......###..........###...........##.............####...............#####........
16 .......###...........###..........####.....######...............#####...........
17 ........###............##.P..........#######.................#####..............
18 .........####............................................######.................
19 ........~...###......................................######.....................
20 ..............####.............................########...ssAss.................
21 ..........kkC....#############........W##########...............................
22 ................................................................................
23 ................................................................................
24 ................................................................................
```

- `#` solid shelf, `.` open ground, `=` walkable planks, `-` linen backdrop, `*` ivory drum, `m` ordinary mats, `o` empty mat. Capitals are people.
- `f` drum frames, `r` prop counter, `b` beds, `l` loading bay, `w` wash lines, `~` seep, `k` copy desk, `s` supper stall. Symbols mark footprints. Group the materials into recognizable objects.
- Keep a three-cell route around the bends. The east opening spans rows 10–13. The south cut begins at columns 30–37. Turn slightly west past Pell to enter the seating hollow. Both ways work in reverse. Keep `(40,12)` clear.
- The **zone edges** are separate from those two openings. Leave dry perimeter paths for arrivals at arbitrary edge cells. Join the neighboring Grovelands paths using the shared seed rule. For seed 65 check west `(0,7)`, north `(61,0)`, east `(79,18)` and south `(47,24)`. Keep the adjoining cells clear too.

### Build the places people use

| Place | Physical detail and access |
| --- | --- |
| Inner stage | A single low platform on walkable ground, plain cloth between posts, freestanding drum and a front step edged in dim blue buds. Leave room at its foot. A stitched leather tongue and a pale worn oval sit under the [step](The-Early-Laugh/images/03-board.png) as art only. |
| Audience | Put a round straw mat by the warm west gill at `(20,13)`. Keep it walkable and free of spawns, dressing and assigned seats. Orrel gets a bench. Turn one visitor seat toward the audience. Preserve a clear view of [Dema and the drum](The-Early-Laugh/images/02-onion.png). |
| West and northwest | Patched freestanding linen screens, laundry lines, three sizes of hide hoop, a half-built drum and a prop bench. Keep the aisle between the drying cloth and inner wall open. |
| North and east | Recessed beds, rugs, folded blankets, shelves and hanging cloth. Put the [carrying pole and twin canvas bundles](The-Early-Laugh/images/04-porter.png) in a turnout beside the beds. |
| South apron | A striped cold supper awning, onions and crockery southeast. A [copy desk](The-Early-Laugh/images/05-bill.png) with blank leaves and ink southwest. Give the public a clear approach to the clean seep between roots. Reuse ordinary water collection if supported. |

## Population

Place **11 human actors**. Six named locals, four workers and one visiting patron are enough to show a working day. Use the existing `Villagers` faction for this pass. Prefix each suffix below with `Earfold` for stable, unique IDs. Dress to the role. Keep hands, silhouettes and work props distinct at gameplay size.

| Key | ID suffix | Home | Identity and visual cue |
| --- | --- | --- | --- |
| D | Dema | 37,10 | Elder and performer. Burgundy hood, grey forelock, cream apron. Face the seats. |
| P | Pell | 26,17 | Pell of the Fold, Dema’s daughter. Teal hood, ticket roll. Stand beside the inside turn. |
| O | Orrel | 26,13 | Dema’s husband. Muted violet on the bench, facing the stage. |
| I | Ilt | 49,4 | Blanket seller. Folded bedding over one arm. |
| T | Tav | 60,8 | Porter. Olive hood and pale shoulder sash beside the pole. |
| V | Vett | 10,10 | Washer. Rolled sleeves, linen over one arm. |
| M | DrumMaker | 22,5 | Hide apron, hoop at hand. |
| C | Copyist | 12,21 | Ink-stained cuff, turned toward the desk. |
| A | Cook | 60,20 | Striped apron among the bowls. |
| W | Warden | 38,21 | Short mantle at the east jamb of the south cut. |
| X | Patron | 46,14 | Visitor from Posy. Plum scarf, facing the audience. |

Keep Pell distinct from Morrowfast’s Pell Dry Hem. Leave Iven in Cinderhold and Esset in Quillhold. Historical figures and the Choir have no actor here. Never spawn an extra gold-hooded traveller.

**Hard stop on interactions.** No authored or generic conversation, greetings, barks, player responses, lore text, clue examinations, memory, quests, incidents, performances or audio cues. No merchant inventory, ticket charges, rental, copying, meal, lodging or rehearsal mechanics. The counters and equipment are physical props. Do not implement *The Early Laugh* or any of the three proposed services. No script reading is needed for this pass.

## Integration notes

1. **Site.** For new worlds add one authored `Village`, profile `Earfold`, at `Overworld.7.5.0` in [WorldMapAuthoring](../../../Assets/Scripts/Gameplay/World/Map/WorldMapAuthoring.cs). This Tier 3 Grovelands cell is currently the Fruiting Wall surveyed as *The far ledges* in [seed 65](../../Verification/FrameStudy/Forest/Region/Sites.tsv). Check [POI placement](../../../Assets/Scripts/Gameplay/World/Generation/WorldGenerator.cs) and [atlas selection](../../../Assets/Scripts/Gameplay/World/Generation/GrovelandsAtlas.cs) for displaced sites. Preserve existing saves, including old wilderness and other POIs at these coordinates. No new road or river.
2. **Composition.** In [CreateVillagePipeline](../../../Assets/Scripts/Gameplay/World/Map/OverworldZoneManager.cs) require the exact surface ID, village type and profile together. Follow Morrowfast’s dedicated builder and early return. One deterministic plan should own collision, decoration, spawn reservations and access. Bypass the generic well, huts, traders, quests and random residents. Preserve local Grove Law and surrounding forest. [Grovelands terrain](../../../Assets/Scripts/Gameplay/World/Generation/GrovelandsCompositionPlan.cs) normally expects wilderness. Check [site admission](../../../Assets/Scripts/Presentation/Rendering/FlatPixelSiteAdmission.cs) and [materials](../../../Assets/Scripts/Presentation/Rendering/FlatPixelGrovelandsMaterialsCatalog.cs) for that assumption. Scope any exception to Earfold.
3. **People.** Use [MorrowfastContent](../../../Assets/Scripts/Gameplay/World/MorrowfastContent.cs) for the baked creature, render identity and passive, staying brain pattern. Give each actor a stable resident ID, settlement ownership and a checked home cell. Verify each destination is unoccupied and has an adjacent standing cell before placement. Disable wandering. Omit `ConversationPart` entirely, since a blank conversation ID can still offer chat. Omit traders and quest beacons. Check [regional guidance](../../../Assets/Scripts/Gameplay/Conversations/RegionalGuidance.cs) before and after visiting. A cached silent village can disappear from leads. Prevent spurious job offers without adding speech or changing other villages.

## Acceptance and return

- [ ] Generate seed 65 and at least two other seeds. Confirm one Earfold, the intended profile and no unrelated site changes. A wrong profile, another coordinate or a different depth must never select this builder.
- [ ] With all eleven actors present, check dry four-way paths from every edge to the centre, both entries, the step, mats, water and a free cell beside each worker. Verify three-cell clearance along the main bends, accounting for final prop collision. No hidden barrier at a lip or screen.
- [ ] Visit, leave, advance time, reload and force zone eviction. Check stable identities, no duplicate or resurrected residents, no arrivals on the special mat, no default population, no talk, trade or quest affordances.
- [ ] Extend [place profile tests](../../../Assets/Tests/EditMode/Gameplay/World/PlaceProfileTests.cs). [FruitingWallLayoutTests](../../../Assets/Tests/EditMode/Gameplay/World/FruitingWallLayoutTests.cs) checks the long stand here and [SporewalkTests](../../../Assets/Tests/EditMode/Gameplay/World/SporewalkTests.cs) checks alternate routes around occupied steps. Preserve both wilderness assertions with a verified equivalent wilderness fixture. Add separate village tests.
- [ ] Return the branch and commit, changed paths, a map of actual placement, verification results and outstanding risks. Run available non-Unity checks. Explicitly flag unrun engine tests and any unverified gameplay visuals. Keep the deliverable limited to this village, its physical infrastructure, silent NPCs and associated tests.
