# How to recognize a place on the way back

December 18 • Surface design and implementation order

**Implemented in newly generated wilderness** • [Tendril Fen](../Verification/WorldVisualPass/FenBasins/README.md), [Fruiting Wall](../Verification/WorldVisualPass/FruitingBends/README.md), [spring Grove](../Verification/WorldVisualPass/SpringGroves/README.md), [Composting Field](../Verification/WorldVisualPass/CompostingFields/README.md), [Field Strips](../Verification/WorldVisualPass/FieldStrips/README.md), [Hedgerow](../Verification/WorldVisualPass/Hedgerow/README.md), [Old Road](../Verification/WorldVisualPass/OldRoad/README.md), [Flower Meadow](../Verification/WorldVisualPass/FlowerMeadow/README.md), [Fallow](../Verification/WorldVisualPass/Fallow/README.md), [River Meadow](../Verification/WorldVisualPass/RiverMeadow/README.md), [Open Mire](../Verification/WorldVisualPass/OpenMire/README.md), [Reed Maze](../Verification/WorldVisualPass/ReedMaze/README.md) and [Peat Cuts](../Verification/WorldVisualPass/PeatCuts/README.md). The [coverage ledger](../WORLD-VISUAL-PASS.md) distinguishes generated samples, private studies and actual play.

[View all six diagrams and their 80 × 25 grids](BiomeLayouts/README.md). The first inspired the playable bends. The remaining five are proposals.

[Track all 31 surface layout types](BiomeLayouts/CHUNK-TYPES.md) separately. A single example cannot stand in for a whole biome. Compare different arrangements within the same type as well as between types.

## What the generator already knows

The [world map](../../Assets/Scripts/Gameplay/World/Map/WorldMapAuthoring.cs) assigns regions, towns and mouths. The [surface pipeline](../../Assets/Scripts/Gameplay/World/Map/OverworldZoneManager.cs) chooses the builders and the formation. A region can already plan its own approaches, clearings and materials. Subsequent rolls for hazards, storage and inhabitants can lose the relationship between the objects. In one generated fen this left a basket partly submerged, a long empty southern verge and supplies nowhere near the harvest.

Keep the independent rolls for what belongs in the region. Give the passes enough information to agree on **where** it belongs. The order of a player's decisions matters more than a uniform count of things to do. The traveler should be able to describe a place to someone else in a sentence.

1. **At the edge** show a recognizable shape at ordinary zoom. A bend in a line of trees can lead toward a bank even if fog hides the speaker. Never reveal the destination through fog.
2. **Before committing** leave a quiet stretch of floor. Give enough room to see danger and take another line. A busy side path can be worthwhile while the main route stays easy.
3. **At the destination** group what belongs together. Ask who put the basket there, where they worked and which tile they stood on. Keep that tile reachable. A hidden cache should remain hidden.
4. **In a fight** try a retreat and a flank against a real opponent. A physical obstacle can force a turn or be broken. A decorative bush cannot promise protection from arrows. Test movement and line of fire separately.
5. **On returning** the place should still be recognizable after the player has harvested, broken a wall or taken the valuables. Give that job to the land or building silhouette.

## Grovelands • places where the Choir lives and works

Read the [grove sign](../../Lore/Codex/11_ChoirGroveSign.md) and [Rot Choir](../../Lore/Factions/01_RotChoir.md). The red growth and the invitation to walk anywhere can sit uncomfortably beside one another. A basket by the growth suggests somebody was there. It does not tell you that eating the red is safe or that the basket is yours.

- **Tendril Fen** now has dry tongues at the speaking banks, red stands beside the water and broken hooks of fruiting bodies. Existing hazard rolls can make a hot bank. The quiet road joins the entrances. Speakers, harvests, ore and stock vary. Two sampled fens still have similar triangular silhouettes. Compare more addresses before making this pattern a regional default.
- **Fruiting Wall** now alternates deep bends and stepped shelves. A player can follow the road, turn a corner to shake a pursuer or break through toward a sheltered log. In [the playtest](../Verification/WorldVisualPass/FruitingBends/README.md) cutting through saved a walk while circling a smaller stand broke a mosshulk's pursuit. The [original study](../Verification/WorldVisualPass/GrovelandsLayouts/ribs.png) remains available. Check the log and creature at ordinary zoom again when improving their silhouettes.
- **Spring grove.** The [study](../Verification/WorldVisualPass/GrovelandsLayouts/grove.png) led to [two playable layouts](../Verification/WorldVisualPass/SpringGroves/README.md). A mature grove wraps the water in two broken arcs. A young grove leaves a long aisle through the trees. The red patch lies off the road, the sign marks the opposite approach and the camp has its own clearing. Leave a dry place to talk when a resident appears.
- **Composting field.** The [draft](../Verification/WorldVisualPass/GrovelandsLayouts/bedsview.png) became [two playable layouts](../Verification/WorldVisualPass/CompostingFields/README.md). Cross between long rows in (6,2) or step into an open working square in (0,4). Trees run along the sides or behind the beds. Look for baskets near working ends and logs at the older plot. A fallen beam may mark a break when it has room. Walk on the dark rows and search a visible find once.
- **Cinderhold.** [Two approaches to the workshop](../Verification/WorldVisualPass/CinderholdYard/README.md) are in new towns. Look for the crate tucked against a short stone divider. One lane runs behind the pump. The other skirts the loading yard. The street by the well stays open in both.
- **Morrowfast.** [Gate, cistern and awnings](../Verification/WorldVisualPass/MorrowfastMarket/README.md) are in the desktop game. The two guards frame the north walk. The ruts go past Pell and turn under the cistern. Take the red stall from its side or follow the grass track to its back. All five doorways were walked. This village keeps its fixed ground plan. Preserve the protected Woven Doll clearing at (1,6).

## Spread • trace how the harvest gets home

Read [Sill, Gantry and Tally](../../Lore/History/02_Geography.md) and the [carriage contract](../../Lore/Codex/06_ConcordCarriageContract.md). Start where field strips meet an old road.

### Three ways through the same kind of field

[Original field sketches](BiomeLayouts/spread-fields.png) · [First walks](../Verification/WorldVisualPass/FieldStrips/README.md) · [Revised tracks through the fields, hedges and road stops](../Verification/WorldVisualPass/FarmTracks/README.md). The edge marks in the sketches came from the seed 65 border calculations in [SpreadCompositionPlan](../../Assets/Scripts/Gameplay/World/Generation/SpreadCompositionPlan.cs). The three arrangements below are in the game on fresh, eligible fields.

- **Loading lane at (12,7).** The east and west exits line up. Head straight across if you want to see trouble coming. The only short branch goes to the sack above the eastern end. Slip behind the L-shaped hedge to the south. The grazer and the traveler both want ripe grain.
- **Two farmyards at (7,10).** The west exit is five squares below the east one. Curve above the western copse and follow the wheel marks through the middle, or go around the backs of the hedges. Two sacks sit beside the ripe grain in the western yard. Trees by the middle crossing break up the view.
- **Upper haul at (7,13).** Follow the wheel line past the crate beside the ripe crop. Step off toward the sack at the eastern bend. You can cut across the open middle. A snake can too.

Wheel tracks show use. They grant no extra speed. Real stock rolls decide what turns up. Wet ground and copper runs give the crops room. Keep Nella’s working frontage at (11,8) and the original positions and amounts of ripe grain. Never rearrange visited fields.

### Two ways through a hedgerow

[Original plan](BiomeLayouts/spread-hedges.png) · [On foot in seed 65](../Verification/WorldVisualPass/Hedgerow/README.md)

- **Shared gate at (7,9).** Follow cart tracks between two enclosures. Turn south along the far screen. Pass the sack on the way to the south exit, or head west to return around the tall hedge.
- **Long corner at (9,7).** The northern trail runs along the crown. The inside route passes around a bend and into the working yard. The woven screen can hide someone standing just a few steps away. An open gap and a real wicket play different roles here.

The routes join real border crossings. Original timber stands, supplies, ownership and encounter permissions take priority. The kitchen at (12,11) and the collector's return keep their previous layouts. Test a different angle after taking down a screen. Check again after saving and coming back.

### The old carriageway

[Two walks in seed 65](../Verification/WorldVisualPass/OldRoad/README.md)

- **The abandoned field gate at (8,7)** opens off the north shoulder. Wheel marks pass the sack and widen at the turn. Follow the narrow trail back east or cut through the gap between hedge ends. A few taller thorns hide movement on the other side.
- **The pull-off at (13,5)** has a longer stop for wagons south of the road. Its eastern approach swings out toward the shrine where the verge is clear. The sack sits beside the eastern turn. The hedge hides part of the yard.
- The road keeps every original stone and crossing. Fresh ordinary roads with widely separated north and south crossings get the field entrance. Closer crossings favor a stopping place. A short or crowded stretch can accept a smaller yard. An unsafe one stays open.

### The bell banks

[The original flower banks](../Verification/WorldVisualPass/FlowerMeadow/README.md) and [the revised footpaths](../Verification/WorldVisualPass/Footpaths/README.md)

- **The offering path at (9,9)** starts by the cart and strongbox. It passes the token dish and the flowering tree on the way to the river shrine. Leave the low ground below the tree open. The player can cut south across grass without following a second worn route.
- **The crescent at (10,9)** has a hollow stump at one end and steps down at the other. Take the upper route past the mauve flowers or go below the grove for the sack. The paths rejoin east of the trees.
- Existing plants, prepared stock, hazards and protected openings have first claim. The game keeps the natural flower count and assigns wind only to selected sprays. The temporary conjured gardens have their own behavior.

### Fallow • tracks through the thorns

- **The gate at (8,9)** has a way in from the west. Follow the sack up through the hedge break. The tall hedge cuts off the initial view toward the stairs.
- **The stand at (7,11)** shelters rows of old trees. A worker can carry supplies between the crates, or follow the hedge around the trees to head for the stairs. The middle stays open to a quick retreat.

### River Meadow • where the path leads

[Walk the two banks](../Verification/WorldVisualPass/RiverMeadow/README.md). At (8,6) the small stone basin sits in the bend. At (11,6) you can follow the dry trail from the draw point in the west to the shrine beyond the inlets. Only the stone pocket has water to draw. The adjacent meadow channel does not carry fish stock.

**Steven’s footpath review, December 18.** Give each trail a reason to exist. Stand at both ends and check what is there. A path should lead to something people use or through an actual entrance. Leave a good view or an optional flank unmarked. Watch for little square loops where two runs touch. See the [meadow and fallow](../Verification/WorldVisualPass/Footpaths/README.md) and [farm and roadside](../Verification/WorldVisualPass/FarmTracks/README.md) comparisons.

### Further field studies

- **Field strips and hedgerow.** A hedge ends in a dogleg opening onto a cart-width turning space. Shorten the last rows nearest the turn. A legal sack or basket goes beside the cut ends and a crate at the road end, if rolled. Keep the middle of the turning space empty. An enemy at the gap can be bypassed behind the near hedge or drawn across the open headland. Check harvesting, loading and the walk back under load.
- **Old road and fallow.** Let a kink in old stone point to an abandoned field entrance. Interrupted paired hedges frame bare soil. Leave the far third open. A walker can see an exposed shortcut and a longer flank. Reflect a second entrance across the road only when there is a neighboring farm to serve.
- **River meadow and flower meadow.** Let reeds mark an inlet opening onto one clear bank. Pull the blooms into drifts against that bend. Keep a broad unplanted strip for sightlines. Follow the bend to water or go behind the reed belt. Check casting and filling from shore. At Sill line the public approach up with the actual fishing bank.

## Sodden • the shortest crossing and the old work bank

Read [Sumphold and the Drowned Ledger](../../Lore/History/02_Geography.md). Keep the rectangular cut pools and straight faces of raised peat. Flat mire keeps its level shoreline.

- **Peat cuts and causeway.** Two long cuts end at different points. Run a short spur off the duckboards toward a dry working shelf. Cluster loose timber and any legal storage at the head of the cut. The far cut has wet reeds and no active landing. The gap between cuts is a dry retreat around a threat on the boards. Check ordinary travel without forcing a soaking, a loaded crossing, then an actual collection and retreat.
- **Drowned copse and reed maze.** A line of dead trees enters the mire and reappears at a second patch of high ground. Reed walls break at different depths. Open a sightline diagonally between the breaks. Give a frog the wet margin, never the only arrival cell. Leave open mire between the stands.
- **Open mire and bog face.** Keep a broad expanse of water. A single offset peat ledge and its dry return identify the shore from either direction. Place the occasional sheltered bank behind the ledge. Leave the protected settlements and buried history to their own builders. No crossing depends on a future boat.

The [Open Mire walk](../Verification/WorldVisualPass/OpenMire/README.md) compares two new crossings. Follow the linked rises toward the short cut face, or follow a broad shore around the flood. Keep the land legible through the waterline alone.

The [Reed Maze walks](../Verification/WorldVisualPass/ReedMaze/README.md) use the open ends of four inlets or one long diagonal between channels. The rushes let you walk and see through them. The woven screens block sight. Leave space to work the snag and turn back before the water.

The [Peat Cuts comparison](../Verification/WorldVisualPass/PeatCuts/README.md) places a basket of timber at the end of a short crossing. Walk around the broad northern pool or between staggered smaller workings. The high grass lip breaks into exposed roots as the peat gives way. The dry return stays open even when the planks are lost.

## Beating • recognize a stop from its shade

Use the [Tent-Right oath](../../Lore/Codex/04_TentRightOath.md) and [Wellmeet](../../Lore/History/02_Geography.md). Keep the long views and almost straight sand ledges.

- **Caravan road and ruin field.** Let a broken courtyard face away from the exposed approach. A remaining corner frames an existing cistern. Two separated columns mark the road side. The quiet approach lets a traveler choose the short route through the gap or circle behind the wall. Verify that the approach still reaches the cistern and that actual shade agrees with what the picture promises. Avoid implying a host or safe water at an abandoned stop.
- **Brine lens and salt pan.** Use a pale salt shelf to interrupt a broad empty pan. Where present, concentrate crust and exposed salt along the retreating waterline. Leave a clean standing tile on the dry side. Keep a broad arc around brine. Test reaching the vein, deciding which liquid to collect and backing out.
- **Dune belt and wind barrens.** Offset two ledges so a distant notch frames one dry brush cluster or a broken column. The sheltered side offers a turn, the exposed flat offers early warning. Resist adding more objects to a horizon that works.

## Stump • use the grain to find a way up

Read [the geography](../../Lore/History/02_Geography.md) alongside the [band-specific formations](../../Assets/Scripts/Gameplay/World/Generation/Builders/StumpFormationBuilder.cs). Protect the descent and story sites.

- **Buttress ridge and grainfield.** Use two unequal ribs that part before the exit. View an exposed mineral seam from the gap. Give the actual working tile a second way out. Broad bare grain beyond the ribs lets the player judge the next fight. Walk the long return around a ridge after mining.
- **Cascade gorge.** Spray pools widen toward the drop, with a quiet dry bend where the cascade first comes into view. Cluster water-dependent life by the spray. Keep a dry route behind the stone shoulder and a clear descent approach. Check that local fauna can reach their habitat.
- **Rim forest and summit scrub.** End the last substantial trees before an open traverse. Use one off-center stone dome as the bearing. Put tank plants in separate rock pockets. Check that the traveler can skirt one pocket without waking or trapping everything in the next. Preserve the summit's isolation.

## Overwrit • steer by what stops

Read [The Overwrit](../../Lore/Design/THE-OVERWRIT.md) and the [mystery ledger](../../Lore/MYSTERY-LEDGER.md). Preserve the difference between the rim and the Blank.

- **Pilgrimage rim.** The bend of the road and the last ordinary roadside furniture should indicate the turn away. Let the last growth follow that curve and then end. Keep two approaches along the inhabited side and an unobstructed sightline into the quiet.
- **Green and dry rims.** End a hedge abruptly on one, a line of dry stone on the other. Put sparse regrowth against the surviving side. A pair of separated shoulders outside the Blank offers a flank. No message or marker should explain the absence.
- **Blank.** Keep the smooth field. Test the visibility of subtle existing traces, actors and exits at different light levels. No new cache, encounter or objective to fill the silence.

## Rules for the next implementation

Work on one formation family at a time. Compare two neighbor arrivals before changing generation. Sketch the desired silhouette and the dry positions needed to use each object. Choose from existing legal sites, reserve access, then let the later passes rank legal alternatives. If a relationship cannot fit, omit the optional detail. Never force stock, relocate an occupied container, change ownership or overwrite a protected object. Keep the ordinary fallback when a region supplies no preference.

Check finished chunks across seeds after populations, hazards and waysites. Walk in from more than one direction. Use an object, take a hit or break cover, leave and return. Compare a cold Continue on a changed chunk and on an older save. Measure idle, local changes, full views and fog. Record where two scenes still look too alike. Track towns, cave mouths, interiors and depths separately from surface wilderness. Do not count a design or automated sample as a walked location.
