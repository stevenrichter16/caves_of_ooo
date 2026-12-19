# Walkable Upper Levels, Bridges and Underpasses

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

## Next playable increment

- Use the same step rules in pursuit, travel previews and pathfinding. Test a creature using both stairs to follow or intercept the player, choosing the correct target when two bodies share a column. Retest doors, retreat, forced motion and diagonal checks.
- Give Look, ranged attacks, visibility and local lighting explicit level rules. The pilot shares the visible column and interpolates ground light at the deck. Check occlusion, fog memory, cover and weather under the span. Compare movement on the same seed while reducing changed tile writes and the full grid scan.
- Try a north–south crossing at a separate eligible site and a real working court. Resolve loss of support before enabling destruction of occupied platforms. Then extend to accessible wall tops and stilt works with rope spans, wet feet below and dry cargo above.

Resume [world layout coverage](WORLD-VISUAL-PASS.md) after this work. Causeway in the Sodden is the next queued layout. Housing construction, seasonal development and the craftable mire boat remain separate.
