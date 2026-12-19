# Walkable Upper Levels, Bridges and Underpasses

Steven’s main priority from December 18. The first playable test should let a traveler go under an arch, go up the far steps, carry something back over the same road and see a second traveler pass beneath. Ground and upper floor share one view, one clock and one zone. Cave depth keeps its existing meaning.

## Four references, four uses

1. **Desert courtyards.** Sun-warmed brick holds up a well yard and a separate market. Steps arrive on clear landings. Pots, counters, awnings and homes occupy the paving above. A sandy path continues through the shadow of an arch. Leave the oasis level with the sand.
2. **Grassy enclosure.** The retaining wall follows the land in steps around a quiet field. Fence returns distinguish the safe upper route from a drop. Low grass, a well and a working yard give the two ends reasons to visit.
3. **Sodden stilt works.** Load-bearing posts stand in the water. Rope spans connect stocked platforms. A boat or wader should eventually be able to pass below the open spans. Ground water, its cost and its danger persist. Someone walking on the planks stays dry. The existing boat project remains queued.
4. **Old Road first.** Pale stone cheeks, a clearly bounded deck and a dark arch frame a continuous cobbled road. Keep the lower path visible at both ends. Stairs go up from beside the road. A fenced loading court with crates on one side and a work yard on the other give the upper crossing a purpose.

Use the proportions and circulation in the private references. Draw the materials in the game's own palette. The actual Old Road runs east–west at the sampled locations, so also test an upper crossing running north–south. Decide between that and a cross-street arch from the readability of both entrances at ordinary zoom.

## First geometry checks

[UpperLevelLayout](../Assets/Scripts/Gameplay/World/Map/UpperLevelLayout.cs) describes which surfaces exist at a coordinate. Solid support leaves only the upper surface. A span permits both. A stair connects specific neighboring cells in both directions. The player can use an ordinary step instead of aiming within the picture. Diagonal movement cannot cut through a retaining corner or between disconnected platforms.

[Tests](../Assets/Tests/EditMode/Gameplay/World/UpperLevelLayoutTests.cs) take the route over and back under, reject ambiguous stairs and try a crossing above occupied world maps. On seed 65 the tests found clear road centers at local (13,12) in (8,7) and (6,12) in (13,5). The original 430 and 442 road stones remain. Those points prove the geometry can fit. They are provisional test locations, not selected sites. There is no live bridge placement or player height change in Wink.

## Next playable increment

- Give the zone a sparse collection of upper cells and one authoritative address per entity. The existing two-coordinate lookup should keep resolving ground. Verify two bodies, two floor items and a container can share a column on separate levels without duplicate turn entries, nearby marks, pickup or collision.
- Thread the resolved destination through MovementSystem, BeforeMove, Zone placement and footprints. Recheck support and occupancy after callbacks. The same edge rules should guide NPCs, pursuit and path previews. Keep doors, forced motion, retreat and diagonal checks meaningful. First block unsafe removal of an occupied support until a consistent falling or recovery rule can move every occupant and item exactly once.
- Store the layout, connections, level and observation state with the zone. An older save loads on the ground. Test Continue on both surfaces and reload after pickup and support changes. Keep familiar chunks intact. Generate on eligible fresh maps only, preserving access points, reservations and protected places.
- Draw the upper plane one wall high. Test the front face, arch shadow, stair treads and deck edges against the grid in both orientations. Cut away only the occluding part as the traveler enters the underpass. Keep the walk readable in motion and never expose unseen occupants through the cutaway. Check Look, light, ranged lines, melee reach and item selection separately above and below.
- In the isolated foreground game, walk both ways, pass an NPC, pick up and return cargo, fight and retreat. Repeat at night and in rain. Compare small changes, idle, fog and movement against flat maps before enabling fresh placement.

Resume [world layout coverage](WORLD-VISUAL-PASS.md) after this work. Causeway in the Sodden is the next queued layout. Housing construction, seasonal development and the craftable mire boat remain separate.
