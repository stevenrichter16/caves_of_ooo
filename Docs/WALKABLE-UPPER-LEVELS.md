# Walkable Upper Levels, Bridges and Underpasses

[Building and terrain sprite handoff](BUILDING-SPRITE-HANDOFF.md) · Read before drawing or placing a building. Includes the composable parts, examples and playtest checklist.

Steven’s main priority from December 18. The first playable crossing is on the Old Road in Archway. [See both routes and the storage test](Verification/WorldVisualPass/Archway/README.md). Ground and upper floor share one view, one clock and one zone. Cave depth keeps its existing meaning.

## Four references, four uses

1. **Desert courtyards.** Sun-warmed brick holds up a well yard and a separate market. Steps arrive on clear landings. Pots, counters, awnings and homes occupy the paving above. A sandy path continues through the shadow of an arch. Leave the oasis level with the sand.
2. **Grassy enclosure.** The retaining wall follows the land in steps around a quiet field. Fence returns distinguish the safe upper route from a drop. Low grass, a well and a working yard give the two ends reasons to visit.
3. **Sodden stilt works.** Load-bearing posts stand in the water. Rope spans connect stocked platforms. A boat or wader should eventually be able to pass below the open spans. Ground water, its cost and its danger persist. Someone walking on the planks stays dry. The existing boat project remains queued.
4. **Old Road first.** Pale stone cheeks, a clearly bounded deck and a dark arch frame a continuous cobbled road. Keep the lower path visible at both ends. Stairs go up from beside the road. A fenced loading court with crates on one side and a work yard on the other give the upper crossing a purpose.

Use the proportions and circulation in the private references. Draw the materials in the game's own palette. The actual Old Road runs east–west at the sampled locations, so also test an upper crossing running north–south. Decide between that and a cross-street arch from the readability of both entrances at ordinary zoom.

## First geometry checks

[UpperLevelLayout](../Assets/Scripts/Gameplay/World/Map/UpperLevelLayout.cs) describes which surfaces exist at a coordinate. Solid support leaves only the upper surface. A span permits both. A stair connects specific neighboring cells in both directions. The player can use an ordinary step instead of aiming within the picture. Diagonal movement cannot cut through a retaining corner or between disconnected platforms.

[Tests](../Assets/Tests/EditMode/Gameplay/World/UpperLevelLayoutTests.cs) take the route over and back under, reject ambiguous stairs and try a crossing above occupied world maps. On seed 65 the tests found clear road centers at local (13,12) in (8,7) and (6,12) in (13,5). The original 430 and 442 road stones remain. Those points prove the geometry can fit. They are provisional test locations, not selected sites. There is no live bridge placement or player height change in Wink.

## Archway • first playable crossing

Fresh generation at (8,7) checks for a three-wide paved southern lane and two banks of empty, unreserved grass. The pilot skips a site that does not fit. The seed 65 lane runs south from the main junction. Walk straight under the bridge on x=43. From the western stair at (39,20) walk north twice, east eight times and south twice to reach (47,20). This works with ordinary directional movement. The eastern crate is at (48,18). Use Interact to put something inside.

Each actor or object has one anchor Cell in the same Zone. Each upper cell exists only where the immutable support plan permits one. Ground queries still resolve ground. Solid foundations retain their original grass for terrain rendering and reject ground placement. A span can hold a separate occupant on each surface. Steps connect one ground foot to one raised landing. Movement checks the destination again after callbacks. Footprints, normal melee, inventory transfers and nearby marks respect the surface. Crate spills, wreckage and combat drops inherit the owner's level.

Raised zones stay in the cache. The first stored raised zone selects save version 9, including the supports, stairs, upper occupants and exploration state. Games without raised zones still write version 8. Archway reads both. A release that reads only version 8 cannot reopen a world saved in version 9. No retrofit of visited roads.

## Access and purpose

Every raised area must be reachable from ordinary ground and have a way back. Reserve the step, approach and landing. Test the actual movement rules after population, on revisits and after loading. A step can connect two neighbors in any cardinal direction. A grassy bank can use solid support throughout. Only a bridge or an open deck needs a passable space below.

For every rise, name who uses it and what changes if the ground is flat. A useful route, harvest, refuge or work surface for a player or creature is enough. Combine uses where the place supports them. Demonstrate an AI use with an actual actor. Repair or skip placements that fail either requirement. Before allowing support removal, protect the final route or provide a second one.

**One walkable level above ground.** The player can stand on the ground or one block above it. A staircase always joins the ground to that single upper height. Never stack platforms or run stairs from one top to a higher top. When a chunk would benefit from more high ground, redesign the layout to fit separate platforms with a stretch of ordinary ground between them. Verify each platform independently for access, use and return after population and Continue.

**Every building is assembled from blocks.** Lay a footprint with real floor or ground tiles, wall sections, openings and independently placed roof sections. Reuse the individual sprites by material and role. A complete building illustration, including one divided into a fixed grid of fragments, does not meet this rule. One block can change state or disappear without erasing the other layers. The placement data supplies the shape. Test a second footprint with the same components, local damage, sight, walking and a saved edit. Apply this rule to houses, shops, workshops, shelters and infrastructure across biomes.

**Buildings on platforms.** Houses, workshops and infrastructure can stand on a raised surface. Their walls, blocks, beams and roofs may extend higher. The entrance, interior floor and usable workstations stay at platform height. No wall cap, roof, stair, ladder or other route can give the player a walkable cell above that level.

When fitting a building, account for its solid footprint before proving access. Walk from ground to the door, use the interior, then return to ground. Check the routes around the building and to every other usable part of the platform after population and Continue. Keep an exit available when a door closes or an occupant stands in the way.

**Follow the terrain.** A bank can run the length of a field, turn around a grove or take up most of a chunk. Give a small isolated rise a reason for its separation. Prefer a hillside that follows an existing route, a working yard or a shoreline. Look at each variation separately. Keep enough usable low ground to get around the bank.

Water may occupy the top. Where an exposed lip meets a lower body of water, give the landing its own splash and outward ripples. Animate the visible current while standing still. Change the water supply only through play. Check the case where one end is out of sight, frozen, contaminated or empty.

## Pursuit • the Old Road

[Watch the chase and compare the two floors](Verification/WorldVisualPass/Pursuit/README.md). Press **L** to look at the current floor, then **Tab** where the road and deck are both visible. The cursor and Focus panel switch together. Enter cannot reach through the floor. The snake can leave the road, climb a stair and fight on the deck. The road remains a separate way through.

Search nodes now include the floor. A hunter remembers the last floor it observed. Path costs sample the intended surface. Controller previews and routes use stair links and check the landing. Save summaries follow the actual file version. Failed pickups restore the item to its originating cell, including the floor.

## Clearcast • combat across a shared column

[Watch the throw and see the two routes](Verification/WorldVisualPass/Clearcast/README.md). A throw stays on the thrower’s floor. A stone support or a gap ends the flight at the near edge. Aim, first contact, the landing and pickup must agree. **L** and **Tab** still let you inspect the other visible floor. Use the stairs to attack someone there. An ordinary retriever can follow those same stairs to fetch an item and bring it back.

The upper floor has no separate persistent gas or elemental field grid yet. Payloads that require those fields are refused on top before launch. Keep independent lighting, sight, weather, spell effects and support changes on the list as the work moves into other biomes.

## Thresh • A working bank in the Spread

[See the grain bank and the harvest](Verification/WorldVisualPass/Thresh/README.md). On a fresh visit to Field Strips at **(7,10) on seed 65**, follow the wagon lane west to (28,12). Walk north over the timber steps. Stand at (28,8) and interact east with the gold ears to gather emberwheat. There is a sack to the west at (25,8). Keep going west along row 7 for another way down. The old loading point and the stairs underground stay on the lower side.

A bank uses solid earth. Its two approaches each change floor in one ordinary cardinal step. The generator looks for existing beds on a two-yard holding and trades one cut patch for a ripe one. Only spare storage can move up. The last store and any sack that a path leads to must stay put. Fields with assigned grazers keep their established work. A failed check leaves the field flat. Previously visited farms retain their saved layout.

## Trestle • Causeways over live mire

[Walk both floors and see the two layouts](Verification/WorldVisualPass/Trestle/README.md). A long wet reach has opposing passing bays. Two shorter flights use a dry island to change direction. A clear stair on each bank leads to a dry deck. A loaded sack from the existing population can move out of the lane onto a bay. Creatures can pursue across the deck. The same coordinates below still hold bog mire, and a longer route skirts the water.

Fresh ordinary Causeways qualify after population. Each span cell must have real, traversable mire below, and each stair must have clear, dry footing. Reject the whole deck if a bay, dry landing, map connection, focal point or cave entrance is unreachable. Keep the dry approaches reserved on load. The short loose duckboards can break down to grass. The supporting stairs and deck stay protected. Stored worlds keep their original terrain.

## Highcut • a working peat rim in Bog Face

Fresh ordinary Bog Face can have a solid peat shelf above a dry lane. A long cut steps down to the west. A recessed cut turns east over a pair of pools. Both have front steps and a second, lateral stair. The lower lane stays open. Walking across the upper turf offers another approach to the flank along with a chance to collect a dried peat brick for brewing. The brick sits in a single woven basket on a reed mat. Removing the contents or carrying off the basket leaves the mat in place.

After population the zone checks both landings, all upper cells, existing dry connections and the cave stairs. Failed placements keep their flat footing. Permanent blockers are refused at the stair approaches. Ordinary banks beside the shelf can still be cut. The solid rim remains protected. Saved ground markers preserve the surface and the mat on Continue without changing the format. Old visits keep their layout.

See [Highcut and the two routes](Verification/WorldVisualPass/Highcut/README.md) for real play, dry access checks, combat and the cost of rendering the new views.

## Deadfall • salvage in the Drowned Copse

The Drowned Copse has two fresh wilderness layouts. A crooked timber walk connects the near bank to a raised grassy knoll with salvaged timber. A short flight at the other work site reaches a deck between two stands of dead trees. The player can recover a hatchet from the stage, take the stacked timber and use the tool to harvest an actual snag below. These loose objects use normal weight, pickup and persistence. Removing them leaves the route open. The game uses ordinary shallow water under every span here.

Both stair landings must connect to the low lane even when the upper route is excluded. The populated map also checks both flights, every upper cell, prior dry travel, all four exits, the focal point and cave access. In the first design some side steps ended on little islands. Testing both floors together had missed this. The corrected layout extends dry ground from the lateral stair to the low lane. Permanent barriers remain forbidden on the working surface and its approaches. Ordinary occupants can still block, fight or follow temporarily.

See [the two walks and matched views](Verification/WorldVisualPass/Deadfall/README.md). Keep previously visited copses as they were.

## Saltwind • working salt shelves in the Beating

On a fresh Salt Pan the original veins determine the shape of the limestone. Nearby exposures can share a continuous shelf. Distant ones can sit across the open floor from each other. The player can work the nearer low deposits or climb for the outer ones. Ordinary glare and pursuit still apply. Each raised area has two stairways and a working side at the original mineral coordinates. The ground route must independently reach both stair landings, all four exits, the focal point and the cave stairs.

Mining leaves a visible socket and a walkable tile. Excess goods fall on the source floor. A failed transaction can put the original vein back without allowing ordinary construction across the walking surface. Sand foundation markers persist on Continue. Prior visits, non-pan layouts, named locations and protected sites keep their existing geography.

See [the matched Salt Pan views, work, combat and return](Verification/WorldVisualPass/Saltwind/README.md).

## Portico • shelter in Ruin Field

A broken sun court turns from a side entrance towards steps down to the south. A longer arcade links two side stairs below twin arches. Both stand off the central ruin and leave the low streets, existing breaches and doorways intact. Bare pavement offers no protection. Walk to the darker paving directly beneath a surviving arch for shade and cover from dives. Each court starts with a single ration of dried meat. Taking it leaves the shelter usable.

Only fresh ordinary sites with room for the stairs, clear approaches and a connected street qualify. The exposed court shares the desert glare. The vault interrupts exposure without curing existing thirst. Its cover, the bare sand under each support, reserved stair approaches and any remaining goods survive Continue. Older visits stay flat.

See [the Ruin Field comparison and walk](Verification/WorldVisualPass/Portico/README.md).

## Windward · Dune Belt

Look for steps cut into the end of a dune or a second set facing south. A single long crest carries a pegged awning. In a narrow pass, the opposite spur can also carry bones to harvest. The sand between the two stays open. The rim follows the original wind-shaped ridge, including its long straight stretches, shallow bends and taper.

The nine cells under the cloth give shade and cover from a diving sky-sari on the crest. Stepping out exposes the traveler again. The awning can tear and be destroyed. The two cuts in each ridge stay accessible after the cloth or the bones are gone. The original ground routes and all previously visited sites stay as they were.

See [the Dune Belt comparisons and walks](Verification/WorldVisualPass/Windward/README.md).

## Waystation · Caravan Road

At an ordinary roadside stop, look for a red sail strung between stone columns. The short stair faces out from the platform and a side stair turns toward a nearby well or cistern. A waterskin on the upper court holds a single drink. Carry it back to the source to refill it if water remains. The source, its existing stock and the approach to its mouth stay on the ground.

On a dry stretch, a longer freight court links two side stairs. Its blue-green sail shelters one end while a woven basket holds a knotflax bandage at the other. Either sail protects nine upper tiles from glare and dives. Cloth can tear or be destroyed. Both stairs stay available after the supplies and sail are gone. Taking the goods does not replenish them. The court grants no guest rights.

Both layouts leave the full road and its passing bay open. Only new ordinary visits with clear landings, access to every upper tile and a way back to all the original ground exits qualify. A crowded stop can remain flat.

See [the Caravan Road visits and walks](Verification/WorldVisualPass/Waystation/README.md).

## Firebreak · Wind Barrens

On new ordinary visits, a long hook of ironstone shelters brush inside the bend. Two narrower spurs leave an open crossing between them. The windward end has side steps to bare sand. The other flight is cut into the southern face. Every shelf holds harvestable sun-bleached bones. Walk from a burning patch to the shelf, cross and descend on the far side. The rock gives no shade or protection against a dive.

Only place the rise after the ground exits, cave mouths and both stair landings pass a walking check. Keep the bare runouts clear of solid construction. Resolve heat radiated by burning objects and heat passed along a material tag on the source floor. Other fields, light and fog still share some coordinates.

See [the fire, the walk and the harvest](Verification/WorldVisualPass/Firebreak/README.md).

## Strandline · Brine Lens

Keep three separate brine basins, an exposed dry band in the middle and an outside route. A crescent follows the receding edge of one northern pool. A sand tongue extends from the southern pool into the gap. Each carries one finite vein of pale salt. The salt trade gives the climb a purpose. The pool remains brine. Preserve the High Sun plate at (17,13), named places, previews and existing visits.

Reserve room for one outcrop before scatter. Recheck the occupied site after placement, including dry approaches to the four exits, the focal clearing, the cave mouth and both stairs. Start the walking check with the vein still blocking its cell. If the top does not connect or the new bank strands dry ground, try another position or leave the land flat. Use the existing salt work and rollback rules. A saved marker on the supporting sand preserves the shore after the last salt is removed.

### Feet, steps and shadows

The front of a raised tile sits 18 pixels above its base. Place feet eight pixels farther onto the horizontal surface and plant a small contact shadow there. Keep the item's own pivot. Give the stair foot its own elevation on the lower treads. Animated walkers transfer weight over four steps in 0.22 seconds. The game clock, path cost and cell occupancy are unchanged. A visible solid bank can overlap a ground walker on its far side. Keep independent span occupants and the cutaway under a bridge.

Generation checks run on the first visit. Reuse the salt atlas, shadow sprite and actors. Store static body offsets with their tiles and only update them on replacement. The existing animation loop moves the feet without running another terrain pass.

See [the shoreline, walking comparison and salt run](Verification/WorldVisualPass/Strandline/README.md).

## Mossreach · a speaking bank

In a fresh ordinary Tendril Fen with multiple rooted voices, the Choir can reach up through the moss at the tip of a bank. The existing speaker occupies the upper surface one cell inland. The other voice stays in the water. The red growth on the lifted turf keeps its identity, harvest and position. No new harvest or resident is rolled. A broken shoreline can carry a short plank span between two banks. Leave the original water below each board.

Fit the rise after the last population pass. Keep the four dry exits, all previously reachable low ground outside the supports, the cave entrances and a dry place to talk next to every voice. Check continuity on the upper floor with the speaker occupying its cell. Both stairs have to work in both directions, with a clear start, landing and return. Preserve the ground marker for Continue. When the fit fails, leave the terrain and population alone.

### Stillwater · fitting the other banks

[Stillwater field checks](Verification/WorldVisualPass/Stillwater/README.md) cover all seven ordinary Tendril Fen addresses on seed 65. A lone rooted speaker stays in its pool. Where more than one speaks, try to bring one to the moss. If the water has no room for a speaking bank, build around existing grove-red. Every separate rise must offer a reachable speaker or a real harvest when created. Let it stay picked afterwards.

Begin at the western entrance and keep all four dry routes. A creature at the middle of the road can keep its square. Grow connected turf along the shore, giving back strips that would trap low ground or cut off access to a resident. Prefer a short board crossing with a dry root on each side. A second stand can rise elsewhere when both proposals still pass together. Check each section independently with two working flights, then check the remaining ground again with the full layout in place.

This runs only on initial population. The existing ground marker, positions, support types and stair pairs describe the whole result for Continue. The upper limit is still one playable step. No placement modifies the water supply, adds loot or spends a turn.

## Sporewalk · Fruiting Wall

A mature stand can shelter a hollow log high on a turf shelf. The low road, the entire living wall and a strip beside it remain clear of foundations. A straight run with a log tucked behind its middle is worth cutting through. Keep that log where it is. Other logs can settle within four dry steps of their first position on a fresh visit. Each log keeps its identity and existing contents. No extra storage or stock is rolled.

A rise follows the outer bend with a walkable row alongside the log. At each end check for a forward flight and a side flight. Keep two usable stairs, an open approach at both ends, a clear turn on the upper floor, and a place to open the log on that floor. The regular logs, caves, exits and every previously reachable spot outside the supports must remain accessible from below. Restore the protected grass and routes on Continue. Keep existing visits flat.

### Bract · returning to every Fruiting Wall

[Bract](Verification/WorldVisualPass/Bract/README.md) updates the placement rules above for fresh visits. Follow the nearest living bend with a broad curve or a stepped aisle. Shorter turns fit the narrow ends. Use the actual ground left after growth, hazards, wildlife, supplies and descents. Leave the crossing lanes, a gap along the living face, a cache behind the straight breach and the supplies beside a bedroll down below. An existing stocked log, sack or basket can move up to four dry steps. A crowded turn gets one more search up to seven dry steps. Keep the first sheltered log down even then. Supply a second bank only when there is another stocked site at a Manhattan distance of at least 17 cells and at least three stores in the area. Keep ground between the banks. Each has two clear stair flights and room to turn past them. Prove the cache can be used and every open top cell reached on its own floor. Test all ground paths again with the stock in place.

Check the descent before fitting any height. Where population blocked a fresh mouth, move the same marker to clear reachable grass within four cells and update the two coordinates on its connection together. Only do this for a matched surface link whose cave is still ungenerated. Keep an existing cave and its return point intact. If the route cannot be verified, omit the rise. Preserve the visits in older worlds, including their flat layouts and narrower log shelves.

## Feet on recessed stairs

The four front treads now occupy the face of the bank and the first few pixels of the landing. The lower tile contributes a short contact shadow. Each tread has a highlighted edge and a shaded riser. On a wide cliff, the lower two treads open into the neighboring solid faces. At a corner they stop at the edge. Keep the original face available for fog until the stair itself is discovered. The end grain of timber and the seams of stone stay distinct. The hooded traveler shows the pack on the way up and faces the camera on the way down. The reverse walk uses the same foot positions. Keep ordinary turn costs and preserve the side steps at both ends of lateral climbs.

See [the recessed steps and the log walk](Verification/WorldVisualPass/Sporewalk/README.md) and the [earlier flared staircase](Verification/WorldVisualPass/Mossreach/README.md).

## Springwell · Spring Grove

In an ordinary new grove a short shelf of turf can carry a real harvest, a harvest and its basket, or an existing speaker. The younger colonies favor a long aisle. Older stands can turn the front lip towards the clearing. Roots shade only the base. A west stair can meet a recessed front stair or a second side approach.

The four paths, drinking places, sign, camp and cave stairs stay below. Population finishes first. The trial raises occupants at their existing coordinates, retains a lower harvest, checks unobstructed approaches and routes on both levels, then commits only a useful connected surface. A failed trial leaves the grove flat. Existing groves stay as visited. [Walk the two stairways and pick the red growth](Verification/WorldVisualPass/Springwell/README.md).

### Bough · returning to all the groves

[Thirteen Grove addresses](Verification/WorldVisualPass/Bough/README.md) include two lair chambers on seed 65. Decide after population. Follow a long aisle between young columns, curve around a mature sanctuary, or extend a spur into a reclaiming thicket. Leave enough flat ground around the drinking place, the four approaches and at least one red growth. Preserve camp supplies beside a bedroll. Keep the north edge back from low objects that a raised surface would hide. In a tight patch, try shifting the aisle sideways. If that fails, let one existing edge plant move at most four cells to clear grass. Restore its original position whenever placement fails.

Try a separate second bank only when it carries a harvest, a conversation or stocked storage. Validate both together. Every walkable part needs a route to both stairs and every interaction needs a reachable neighbor on its own floor. Keep the land between banks open. Repeat the dry ground search after installing the whole layout. Drop the proposal if any remaining dry tile loses its connection.

On a fresh Grove lair approach, move the existing cache to a root bank outside the reserved routes. The cave entrance stays below. The chamber has no seep. Leave deeper floors, reward generation and existing visits alone. Continue uses the saved supports and the marker on the grass beneath them.

## Loamyard · Composting Field

A field can have a search bed and a separate packing bed across the aisle. Both rise exactly one block. Take either flight down, cross the clearing at ground level and climb the other platform. In the open square the stair can turn in before the end of the planted row to leave loading space. The front flight sits inside the bank. Each separate rise has its own pair of stairs.

A packing bed uses a nearby field basket, which can shift up to three cells to the row head with its contents intact. Camp baskets stay where they were. Without a suitable packing site, the field can still keep the search bed on its own.

The chance and value of a find are unchanged. Every rise starts with something to search above and below. After searching, the row stays in place and the route still works. A trial must preserve the exits, cave access, lower work sites and all previously reachable dry ground outside the bank. Occupied or unsuitable fields can stay level. [Compare the layouts and walk the banks](Verification/WorldVisualPass/Loamyard/README.md).

A [later art correction](Verification/WorldVisualPass/Headgate/README.md) blends the compost into the turf. A level row underfoot should have no vertical face or continuous dark line along its front. Keep the contact shadow at the actual base of the bank.

### Windrow · returning to every Composting Field

[Windrow](Verification/WorldVisualPass/Windrow/README.md) gives the row a wider turning space where the ground behind it permits. Leave the next planted line clear. The front strip can narrow around a resident or plant between two full-width landings. Recheck both stairs and all previously reachable dry cells outside the proposed foundations before keeping a change. Use a compact bed where a wider turn would cut off a route.

If every planted row with a find would cover an approach, split a bed or take the last search off the ground, try the nearest other whole row. Move one existing, unsearched cache onto that planted line. Its chance and yield travel with it. Keep the original crop under the old spot. This only happens at first generation. Keep the eastern repair yard at (2,6) clear for its wells, gate, notice, crops and the Morrowfast delivery basket. A basket for an expedition cannot become packing stock.

### Cairn · supplies outside the Grovelands cave mouths

[Three stone courts](Verification/WorldVisualPass/Cairn/README.md) share a ground-level ring and an east descent. Leave the four approach lanes open. Only fit upper banks around real supplies on the outside of the court. Reserve both stairways of each bank, retain a container below and keep a clear walk from the court to the cave. The Cathedral follows the pilgrimage aisle. Olderdeep has a turning shelter belt. Ginmere bends around the brush.

If no bank fits, try one loose container up to five cardinal steps away on the same side of both axes. Its contents travel with it. Keep the original spot when a candidate fails. Never change a previously generated layout. See the [liquid studies](DesignLab/GROVELANDS-SEEPS.md) for possible future interactions beyond these approaches.

### Bower · Cinderhold receiving yards

[Walk the receiving yard and move the hatchet](Verification/WorldVisualPass/Bower/README.md). Look for existing outdoor stock after the settlement fills. Bend the north yard around the office. The other yard turns beside the inn. Each needs its own two stairs, clear approaches and a stocked container. Allow one, both or neither. Leave the doors, workshop, mine pump, well square, porter stop and both haul lanes on reachable ground. Authored fixtures stay where the settlement put them. Never add cargo just to justify a platform.

A rack with its last tool removed shows its empty pegs immediately. The first deposit fills it again. Keep the shelf usable after it empties and across saves. The protected Woven Doll grove stays at grade.

### Spindle · Morrowfast's west-bank produce porch

[See the two exits, storage, spill and pursuit](Verification/WorldVisualPass/Spindle/README.md). On fresh visits the player can sort supplies under the awning, carry a raw hearthbulb down to Pell's ground counter or take the river stair to leave by the bridge. Only the open turf upstream of the courier lane can support the porch. Preserve all 2,000 terrain owners and reservations. Exclude the scene's anchors, footprints and bridge supports. Confirm each stair reaches every free square after installing the walls, roof, boards and crate. Keep both the surface and the terrain beneath it protected. Leave previously visited towns in their saved shape.

## Headgate · Hedgerow

A sack or crate can anchor a raised packing yard beside the cart track. Walk up from the side to unload and turn towards the field to come down the inset front steps. A separate patch can hold an existing berry bush or a hatchet, with the original ground lane between the two banks. Keep the high thorn screen, gate, crossings and harvest claims intact. The lower road still works when the sack is empty and every upper area has two stairways of its own. [See the shared gate and the long corner](Verification/WorldVisualPass/Headgate/README.md).

## Bellflower · Flower Meadow

The trail through the flowering fork touches a set of front steps. The bank carries the original sign and dish. An east stair leads back to the field. In the crescent the trail ends at a side stair by a provision sack, with a separate descent towards the lilac flowers. A second rise can carry a berry bush in either layout. The flowering tree, hollow stump and routes through the grove remain on the ground. [Compare the two walks](Verification/WorldVisualPass/Bellflower/README.md).

Every exposed side should read as a slope at normal zoom, including the back edge. Follow both the outer corners and the inside bends. Steven preferred the softer grass with a slightly narrower shoulder. Use scattered roots, broken highlights and a little shadow where the turf meets the ground. Keep stair openings clear. Avoid drawing a border inside the top, including on flat objects such as compost rows.

## Stubble · Fallow

At the last gate, climb from the side to the provisions and leave through the gap in the hedge. On the thorn island, the return trail meets a longer bank with a crate. The berry bush can sit on a second low rise with two stairs of its own. The shrine, work party and live hedge screens remain on the lower level. The cut straw follows the old furrows and has no new harvest. [Compare the slopes and walks](Verification/WorldVisualPass/Stubble/README.md).

## Willowbank · River Meadow

[See the river walk and both layouts](Verification/WorldVisualPass/Willowbank/README.md). On fresh visits, follow the reed bend up to the berries or the old trail to the strongbox. At the paired inlets, the offering stone is up the steps. A wounded scribe can take the same route. The dry cargo walk has a separate way down. Each bank has two flights.

The high pool has six drams. One flows over the lip every twelve player turns in the active zone and becomes available in the plunge pool below. Collect it at either end with a flask. An empty upper pool stops flowing. The permanent river surface itself grants no refills. Cold or a mixture can stop the flow. The lower wet terrain and its original bank draw point remain independent. This first crossing handles water over a single south-facing lip into a permanent river. Other liquids and free pouring above ground remain open work.

## Cascade Gorge · Sprayfall

Check each region in the live game before adding a new upper level. If the recent lighting and terrain pass missed that region, finish its ground art first. For example, Cascade Gorge had a special wet wall in one chunk and an older material sheet for ordinary stone. Neither put the foothills through the same daylight, fog and moving-water pass as the other updated regions.

Use Willowbank as a standard for usefulness. Give each variation its own silhouette, circulation and activity. In the gorge the three native pools determine where to climb. Retain the unequal basins, fishable water, wildlife, cave mouths and dry travel around them. Existing visits keep their terrain.

[See the gorge before and after](Verification/WorldVisualPass/Sprayfall/README.md). A long quartzite shelf carries a small, drawable spring. A split trunk crosses a different pool. The traveler can stay dry on the wood, while the lower pool remains a fish and wildlife habitat. Both routes have two ways back to the ground. The base and top share 40 drams of water at the outlet, with a dram falling every twelve player turns from the initial twelve held above.

## Stump slopes · Heartwood

[See the ground pass, both silhouettes and a mining trip](Verification/WorldVisualPass/Heartwood/README.md). Grainfield stretches along petrified wood. A long narrow ridge takes the traveler through from end to end. A second, broader cut turns toward an exposed front stair. The eastern field has a dogleg and a wider front terrace. The western field favors the straight crossing. At Buttress Ridge the roots splay away from the crossing. Each shortens wherever the dry lane would otherwise be pinched. Use a flank to get above the working face or step up from the toe.

Keep a full seam at ground level close to the crossing. Work the other two from above. Each remains four harvestable pieces of Tepuibone, with a way around the ore before it is cut. A full pack leaves the stone in the socket where it was mined. Walk onto a worked socket or come back for it later. Each deposit belongs to one floor and one inventory transaction. Reserve both ways out before population and validate again afterwards. A saved slope retains its original geometry.

## Stump summit · Skycup

[Ground comparisons, shelters and walks](Verification/WorldVisualPass/Skycup/README.md). The exposed shelf keeps a real tank-brocchinia, with a side flight at each end. The second shelf carries a stone windbreak, overhead shelter and supplies, reached from the front or side. In the forest, the shingled store holds timber. Scrub travelers find a bandage. Each zone keeps its ground-level refuges and through routes.

Use buildings where they earn their footprint. A house, workshop, wall or other infrastructure can stand above the first rise when it fits the place. Keep the door, work and any walkable interior on that same upper floor. Check the full route with the structure in place. Its roof, wall caps and any higher storey have no walking cells.

## Building from reusable blocks

Follow the [building handoff](BUILDING-SPRITE-HANDOFF.md). As of December 19, build top-down rooms using the connected town walls and floor layouts. Furnish for the local work. Leave the rooms visible under independent cutaway cover. The early Joinery storefront and overhead trade emblem are retired.

## Next playable places

1. **Overwrit.** [Lastlight](Verification/WorldVisualPass/Lastlight/README.md) covers the ground first. All three inhabited margins have an initial height pass. Keep the Blank, the Unsaying, existing visits and the gathering at (4,12) intact. A rise must belong to the inhabited side.
   - **Green Rim.** [Greenfold](Verification/WorldVisualPass/Greenfold/README.md) follows the living margin. Wild plants, their cultivated soil and patch record move to the same coordinates above. Empty turf can offer two beds for a seed from elsewhere without adding wild stock. Keep both stair approaches, the walk below and every descent accessible. Harvest, seed placement, irrigation, dropped yields and rollback must resolve the actual floor. A marked foundation below the bank may retain its original inert ground only.
   - **Dry Rim.** [Suncut](Verification/WorldVisualPass/Suncut/README.md) fits a pale shelf above the southern margin, clear of reserved approaches. The center pair on seed 65 grows Absentmint. The outlying terraces accept seeds carried in. Test both side flights and the row in front of each lower landing to avoid hiding stairs. Verify the choice of crossing or staying on low ground with diagonal movement as well as cardinal steps.
   - **Pilgrimage Rim.** [Wayside](Verification/WorldVisualPass/Wayside/README.md) keeps the through road and the open gathering low. Both stairs reach the growing beds. Leave a wild pair together on low ground when the road runs through the patch. Put the empty beds on the high side where a player can plant the harvested seed.
2. **After the Overwrit.** Begin with the seven Tendril Fens in the [seed 65 inventory](Verification/WorldVisualPass/Wayside/AddressReview.md#grovelands). Revisit every address in the Grovelands, Spread, Sodden, Beating and Stump. Track the [ground and upper route checks](WORLD-VISUAL-PASS.md#address-review-after-the-overwrit) independently. Verify the graphics on each layout first. Then fill gaps in useful, accessible upper levels, including isolated early rises and places that use a different builder. Preserve protected sites and old visits.

Every connected top needs a useful activity or route and a discoverable round trip from reachable ground. Test ordinary movement to every usable part and back after population. Keep approaches and exits clear, including after edits, revisits and Continue. If access or purpose fails, repair the layout or leave it flat. Keep supports protected until their loss can be handled safely. Housing construction, seasonal development and the craftable mire boat stay queued.

### Gleanbank · northern Spread farms

[Four farm comparisons and walks](Verification/WorldVisualPass/Gleanbank/README.md). On fresh eligible Field Strips, wait for the encounter to claim its grain before fitting a headland. Last Gleanings keeps both rows assigned to a grazer on the ground. A sack can anchor a loading bank. A free ripe row can anchor a working harvest terrace. Leave existing Thresh plots alone. Preserve owner identity, contents, x and y, tread, cave access and all other reachable dry ground. Check the aisle, both approaches and the return from every walkable top cell after placement. If any check fails, put the same objects back.

Hedgerows can fit a narrow store along the hedge beside the cart lane. An independent southern yard can coexist across the road. Keep both stairs for each store and keep the reserved hedge opening clear. Restore the material and construction guards from the underlying turf on Continue. The screen uses the existing Headgate surface. The field uses the existing grain and storage sprites.

### Holloway · revision to Gleanbank

[See the four field comparisons](Verification/WorldVisualPass/Holloway/README.md). A lone sack or crate is a poor reason for a rise. For new layouts, explain the route, activity or behavior that would be lost by flattening the land. Use working resources, physical states, residents, animals and infrastructure where they make sense together. A store beside a real crossing, a cistern near an empty waterskin, or an oven reached before its fuel expires gives the player a reason to return.

On these farms, the cart lane stays walkable below the grain bridge, a traveler can cross an intact hedge and a cook can serve the field above the public lane. All buildings use separate structural owners. Gleanbank's generic crop and sack rectangle and standalone narrow crate strip are retired from new generation. Old material markers remain readable. Only lift the actual target row when the cooling encounter has accepted it. Keep all four approach budgets. Resolve explicit cooking targets on the actor's physical floor and preserve the target ID.

### Waypost · two crossings on a bend and a timber run

[The northern fork and the joiner's yard](Verification/WorldVisualPass/Waypost/README.md). Look for the road that leads to a real job. An injured traveler can step off the northern carriageway for a tonic and fresh water, then take the high route over both arms of the junction. The lower roads and the cave remain usable. A timber yard can answer a buckled gate elsewhere in the chunk. Its two usable pieces are the same salvaged timber the repair consumes. They do not replenish when returning to the zone.

Check the ground outside the footprint too. The initial five-bay store trapped a square between a wall, a hedge and a strongbox. Compare the full set of previously reachable ground squares after placement, excluding only the solid foundations. Reject the plan on any other lost ground. The finished four-bay version leaves that approach open. Supports protect the route independently of whether every board or roof panel survives.

### Thornstep · harvest over thorns and a working flower garden

[Play and route checks](Verification/WorldVisualPass/Thornstep/README.md). At (8,1) the surviving crop grows inside a closed row of thorns. A picker can cross the hedge to the packing apron, reach the existing crate below and return without cutting a hole in the hunt cover. At (9,1) the public lane runs under a timber crossing. Pick berries on one side, take the empty skin to the cistern on the other and descend near the farmhouse. Every stair connects ground to the same single elevation.

When an anchored layout cannot fit, trace the local hedge or living flower stand. Fit the run between clear landings and carry it across a real hedge where a return landing is possible. No work may strand a previously reachable ground cell outside the supports. Check all four exits, the arrival, every cave descent, every usable upper tile and the approach to each fixture. Commit the surface markers only after the last check succeeds. A visited map keeps its geometry.

Build intact interiors behind walls on every side. A functioning door needs two jambs, an interior, an approach and a threshold clear of floor blocks or loose gear. A missing wall is appropriate in a ruin or a damaged structure. The [building handoff](BUILDING-SPRITE-HANDOFF.md) covers these rules.

### Larkspur · field medicine and cave supplies

[Comparisons, walks and checks](Verification/WorldVisualPass/Larkspur/README.md). After all earlier Spread layouts have had first choice, test an unused forage meadow or Fallow cave against the actual populated map. At (10,1) put a two-door dispensary around the low freight recess. At (11,1) cross two living hedge cells and turn toward the descent. Keep the goods on real upper cells. The shelf distinguishes an antidote, other contents and empty boards. The barrel distinguishes full and empty. Reuse the bank material and the town wall and door system. On tighter sites select clear verges near real forage or a cave, with three legal landings and contours taken from flowers or thorns. Retain the existing floor when no plan fits.

Resolve obstructed new Fallow cave mouths before recording the connection. All exits and every formerly reachable low cell outside the foundation must remain connected on foot without the upper route. The upper work, including doors and stairs, is tested on the built footprint before acceptance. Refused plans restore lifted plants and remove their own props and supports. Read the floor marker on Continue and protect approaches again. Never run the fitter again on a loaded visit.

### Rillway • working routes across water and hedges

[Footage, comparisons and tests](Verification/WorldVisualPass/Rillway/README.md). Try the new sites only on fresh, ordinary River Meadow and Fallow maps left open by the earlier builders. Find the channel, farm, hive or tree belt in the populated zone. Preserve existing hedge cells under the walk. Keep a low gap in the bank for reeds, a second passage under the farm approach and every formerly connected low cell outside solid fill. Check an independent set of reachable upper cells for each separated work area before accepting the plan. Each has three approaches and can lose a passage temporarily to an occupant.

Use the existing finite water transfer at the river and restore its marker on Continue. On a dual Fallow map each side still has playable low destinations, including the old hive under the cave mouth. The upper apiary and berry crops yield ordinary items. Removing the harvest leaves the route open. Avoid fitting these plans into crofts without the corresponding work or through a protected site.

### Bridleway • a kitchen garden and a drovers’ yard

[Walk both routes](Verification/WorldVisualPass/Bridleway/README.md). Check the actual population before proposing either layout. In a Hedgerow wayside kitchen, find the pairing of the cook and oven, a crate by a woven hedge and a worn lane. Carry the garden over the standing hedge, then turn above the lane. Keep the original stop, cave descent and low routes. At an ordinary Old Road turnout, follow the three paving rows down the south fork. Put the enclosed storehouse next to the cart track and the other landing beside the hitching post and working spring. The skin starts empty. Bringing it to the trough makes the return trip useful.

Check the dry route from the western entry, including every formerly reachable low cell outside the new fill. Check the connected upper floor again after furnishings and crops. Reserve the full approaches and protect the supports. Save the material on the foundations so Continue reconstructs the same access and art without running a generator. Keep the original arch at (8,7) and the proposed western trading town at (9,14) out of this pass.

### Pollen • crossings for meadow and croft work

[Follow the four routes](Verification/WorldVisualPass/Pollen/README.md). In the two meadows, look for actual berries and a nearby viper or an existing hive and a clear margin. Keep the cave trail and older foraging sites low. In fallow land the sorting room needs an open hedge gate across the lane from a strongbox. Skip a committed worksite. Use separate wall blocks, floor tiles, cutaway panels and doors. The kitchen spans living hedge beside a real mill, oven and cook. Side stairs make the short crossing useful even when the south lane is clear.

Fit only after earlier plans and population. Refuse a blocked apron, inaccessible furnishing, isolated return or loss of a dry route. Keep the surface and its stair approaches reserved, including after reload. The marker lives on solid support. Reopening a previous flat visit does not run the placement again.

### Lamplight • outfit a descent

[Lampwell at (12,3)](Verification/WorldVisualPass/Lamplight/README.md) keeps a straight choice at the mouth. Stay on the ground to reach the cave. Take the stairs to find light and medicine. On an open approach, two limestone courts share a high crossing over the lane. A narrower site can fit the oil house with the antidote shelf on its front porch. Both plans use the same town walls, two operable doors, individual floor squares and removable shade panels. Only the ground and the first rise carry actors.

Start with the populated mouth and its actual down stair. Reject a foundation on a reservation, fixture, coating, tree or occupant. Keep every previously reachable dry square outside the foundation connected to that stair. Check both ends of every flight and the furnished interior before accepting a plan. The material marker on the supporting grass restores access protections on load. A failed fit leaves the original ground alone.

### Haywater • two work sites and two river routes

[Haywater field notes and walks](Verification/WorldVisualPass/Haywater/README.md) cover the two Field Strips and two River Meadows north of the Spread’s interior. The orchard hugs a working millstone and leaves the grazer’s original grain alone. On a cooling plot, a short span carries harvested grain across a living hedge. A separate walled rest stop serves the same lane. Each building square uses the shared town and cave parts. The three doors meet open floor on one side and the raised yard on the other.

At a drovers’ camp the crossing reaches the opposite shore. At a fallen beam the landing wraps around the work area with a tool on the upper face and two approaches to the timber below. Check the dry tile beside the beam as well as the beam itself. A foundation there can leave the tile visible but unreachable. Both river variants use the existing finite spring and plunge pool. Only a plank span can cross a reserved water cell. All stairs land on a solid bank.

### Sheafgate • two aprons on a carriage road and a hive bank

[Walk the yards and the clover bank](Verification/WorldVisualPass/Sheafgate/README.md). Follow the active cargo at a spill to the north branch. Keep all three paving rows open to traffic. Give the workshop and the outdoor first-aid stop their own entrances from the road and the verges. Work from the bite back to the remedy. A traveller stepping onto the eastern apron needs the shelf within reach on that step. Keep the resting mat and furniture clear of that line. Use the wheel on the bin as a permanent marker and show what is left inside. The shop has three hinged doors, fitted walls, three kinds of floor and separate cover panels.

At a hive in the berry patch, leave the existing forage in place. Check for a living hedge between the plants and the field, then look for a worn route east of the plants. Short spans can cross the thorns and the trail in different directions. Reach the uncut field on foot at both heights. Preserve the independent passage beneath the eastern boards. Check the original hive and the new ones separately after harvest and Continue.
