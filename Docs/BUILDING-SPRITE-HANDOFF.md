# Caves of Ooo • Building and terrain sprite handoff

**Start with the footprint.** Every building in every biome is assembled from reusable wall, roof and floor or ground sprites on real cells. This applies to huts, houses, workshops, shelters and infrastructure at ground level and on raised ground. Never paint a whole building into one sprite or slice a finished illustration into tiles. An atlas may hold many independent parts.

**The quickest review** is to widen the building by a bay, then take out a roof panel and a different floor tile. The remaining parts must still fit. The opening changes cover on its own square. Removing the boards exposes the surface below them. The neighboring wall, doorway, other roof sections and stored goods keep their own state. If that requires repainting the entire house, split the design into smaller parts.

![Two real desktop shelters, first aid on the left and timber on the right](Verification/WorldVisualPass/Joinery/Shelters.png)

The white cross and medicine bundle mark first aid. The three cut log ends mark the timber store. The real supply crate sits beside each entrance. Use these as a readability check. A house in a different region should have its own materials, outline, work and approach. [See the playthrough and independent removal test](Verification/WorldVisualPass/Joinery/README.md).

![Intact shelter, one missing roof section, then one missing floor tile in a different bay](Verification/WorldVisualPass/Joinery/Blocks.png)

The left view shows the intact building. In the middle view, the missing roof section reveals the lantern and windbreak. In the right view, the missing board beside the traveler reveals shaded stone.

## Plan the place before drawing

1. Read the latest [visual ledger entry](WORLD-VISUAL-PASS.md), [formation list](DesignLab/BiomeLayouts/CHUNK-TYPES.md), [biome notes](DesignLab/BIOME-LAYOUTS.md) and [height rules](WALKABLE-UPPER-LEVELS.md). Trace the actual zone builder and check the lore, special sites and protected exits. Look at two real arrivals at normal desktop zoom. If the variation missed the recent ground art pass, update and verify that first.
2. Decide what someone does here. Sketch the approach, threshold, usable floor, object or resident, sightlines and return route. A house needs a recognizable entrance. A workshop needs a place to work and room to use it. Keep a believable empty area around the main action. Avoid implying that painted stock can be picked up. A promised service, shelter or container must actually work.
3. Draw the footprint by cell and height. Distinguish solid walls, corners, returns, openings, floor or exposed ground, roof pitches, runs, gables and eaves. Give each part its own role and anchor. Posts, thresholds, lamps and trade signs can be separate details attached to the part that supports them. Define which pieces remain after that part is removed.
4. Fit the finished footprint after population. Reserve the approach, landing and usable interaction cells. Protect existing ownership, active sites, wildlife, quest objects, water access, map exits and cave descents. Try a different legal site or omit an optional building if it cannot fit. Never force supplies into place or move an occupied container to make a composition work.

## Make the job legible at game scale

- Start with a silhouette, a clear opening and one large identifying detail. Distinguish roof pitch, wall plane and threshold through shape, light and material. Anchor the posts, show the underside of an eave, and let contact shadows meet the floor. Keep the center of the entrance clear for the player. A lantern, cross or stack of log ends should read without opening Look or zooming in.
- Use original pixel art and the local palette. Draw the change of material in the grain, joints, edges and wear. A palette swap alone cannot distinguish timber from woven cloth or masonry. Give the walking surface quieter contrast than people, threats, stairs and usable objects. Keep transparency clean, with no black rectangle, stray pixel seams, placeholder letters or identical stamped patches.
- Match courses, roof slopes, grain and outlines across shared edges. Draw ends, bends, junctions and damaged or missing neighbors. Check both interior and exterior corners. A continuous dark line through a level floor reads as an extra ridge. Keep surface markings flat. Avoid misleading painted ladders, doorways, loot and routes.
- Check midday, dusk or night, local light, weather, seasons and fog. Compare the whole view before enlarging a crop. A player should be able to point to the door, identify the job, walk in and still see their feet. Retain a cutaway or appropriate foreground occlusion where a roof would hide play. Do not alter collision to conceal a drawing error.

## One playable rise

**Ground and +1 are the two playable heights.** Walls, posts and roofs may extend above +1. Doors, interiors, workstations, items and occupants stay on the floor that supports them. No player route may climb from a platform to +2 by stairs, a wall cap, a roof or a ladder. There is no requirement for an underpass. A solid bank with one sideways transition is valid. Where a span really exists, keep its two routes, occupants, targeting, lighting and water independent.

- Every high area must be accessible from reachable ground and back with normal movement. No required item, ability or special alignment. Check every usable section after adding walls, closing doors, populating creatures, changing objects and loading the save. Keep access clear of permanent blockers. Check approaches and alternate ways out with an occupant in the way.
- Both heights need a purpose for the player, NPCs, creatures or environment. Use ordinary actions such as trade, harvest, storage, shelter, cover or a working watercourse. Add buildings only where they belong. A chunk may have several separate rises with ordinary ground between. Shape and size are free. Redesign the layout if that improves play. Reserve small isolated islands for uses that benefit from separation. Vary routes and silhouettes within a biome. [Willowbank](Verification/WorldVisualPass/Willowbank/README.md) demonstrates a useful relationship between levels. Invent a different one for the next place. Leave protected quiet areas and the Blank alone.
- Follow soft contours on natural hills. Give *every* edge, including the far side and inside bends, a narrow, softly shaded slope distinguishable from the ground below. Keep a slightly stronger grounding shadow at the base of actual banks, piers and supports. Preserve the nearly straight stepped sand ledges of the Beating. See [Bellflower](Verification/WorldVisualPass/Bellflower/README.md).
- Recess front stairs into the face. Show a lit tread and shaded riser on each step. Keep the landing flush. Check uphill and downhill from the front, left and right, with a player and a creature. Feet and contact shadows should move together and meet the tread. Avoid ladder rungs or a character sliding in front of the wall. See [Sporewalk](Verification/WorldVisualPass/Sporewalk/README.md).

## How Joinery works in the current code

These are implementation details of the summit example. The number of bays, palette, shelter shape and durability can change for other buildings.

| Start here | What to carry forward |
| --- | --- |
| [BuildingBlocks.cs](../Assets/Scripts/Gameplay/World/Map/BuildingBlocks.cs) | The recipe places independent owners. Keep saved role values stable and append new ones. A rear row of StoneWall blocks, Floor boards and CampAwning panels make the open porch. Posts follow the supporting boards. The emblem follows its gable. |
| [Zone.Skycup.cs](../Assets/Scripts/Gameplay/World/Map/Zone.Skycup.cs) | Validate terrain, provision actual cover and storage, place at the right level, and roll back partial installation. The caller owns placement. Try the same components at another size. |
| [ArchwayArt.BuildingBlocks.cs](../Assets/Scripts/Presentation/Rendering/ArchwayArt.BuildingBlocks.cs) and [sheet setup](../Assets/Scripts/Presentation/Rendering/ArchwayArt.cs) | Create reusable material tiles once. A desktop cell is 16 × 24 pixels. This sheet uses 16 × 48 frames at 16 pixels per unit, point filtering and a pivot 12 pixels above the frame bottom. A tall section may project one row back. The 18-pixel lift belongs to upper presentation. Never apply it twice. |
| [EnvironmentSpriteRenderer.UpperLevel.cs](../Assets/Scripts/Presentation/Rendering/EnvironmentSpriteRenderer.UpperLevel.cs) | Draw boards or masonry, posts, overhead sections and trade details separately. An actor or dropped item sharing the tile must leave the structural owners intact. Clear stale layers after removal, fog or zone changes. The current upper building maps are enabled for Skycup and [Morrowfast's produce porch](Verification/WorldVisualPass/Spindle/README.md). Wire and test the appropriate renderer when adding another region or a ground building. |
| [DestructionSystem.cs](../Assets/Scripts/Gameplay/World/DestructionSystem.cs) and [ShadePart.cs](../Assets/Scripts/Gameplay/Items/ShadePart.cs) | Each new roof section protects its own square, including from a dive. Refresh on the first hit, at half HP and on removal, even when the player stands still. Floor and roof can break independently. A bare platform is still walkable. |
| [SkycupTests.cs](../Assets/Tests/EditMode/Gameplay/World/SkycupTests.cs) | Compare the normal 3 × 3 porch with a 5 × 4 assembly. Assert owners, layer selection, visibility, local damage, cover, safe routes and save round trips. Extend these checks for new roles and footprints. |

### Worked example • Summit Scrub (3,4), seed 65

Read each column as a world coordinate. Each row below the windbreak contains one floor owner **and** one roof owner on the same playable cell. The parts can overlap on screen without sharing health. The side posts belong to the outside boards. They leave the opening walkable.

| Row | x = 47 | x = 48 | x = 49 |
| --- | --- | --- | --- |
| y = 14, windbreak | Stone wall | Stone wall | Stone wall |
| y = 15, back | Boards + left pitch | Boards + gable with cross | Boards + right pitch |
| y = 16, interior | Boards + open bay | Boards + open bay | Boards + open bay |
| y = 17, threshold | Sill + eave | Sill + eave | Sill with bundle + eave |

The bandage crate at (46,16) is a separate container. Start at (47,19), climb toward the cross and stand at (47,16). Use **C** and aim west to open the crate. Aim north to damage the left pitch. Aim east and choose **everything here** to target the middle floor instead of its panel. Changes at those two addresses produce the three pictures above.

New summit shelters use separate physical pieces. Older visited Skycup saves retain the original shade provider. Their display uses the reusable pieces without rewriting the stored layout or granting new objects. Respect old flat visits as well. This example does not establish that every legacy building in the world has been converted.

## Keep the surroundings honest

- **Paths and water.** Join actual destinations, entrances, stairs and border crossings. Remove pointless loops, doubled lines and ladder patterns. Flat water meets land on all sides with a thin damp shore and shallows. Preserve rectangular Peat Works pools. Use a vertical face only at a real drop. An upper flow must draw from real liquid and hit a lower body of water. Animate the approach, fall, impact and spreading ripples. Test dry, frozen, hidden and reloaded states. Never duplicate liquid in the foundation. [Sprayfall](Verification/WorldVisualPass/Sprayfall/README.md) shows the motion.
- **Foliage and wear.** Keep camera-facing branches and leaves in front of actors, trunks behind. Check uncut crowns at sprite and screen edges. Preserve the existing 84% canopy over actors and the sparse biome-specific blinking eyes in visible leaves at night. Blink only eyes actually visible on living sprites. Preserve the [47.5 ms blink](Verification/WorldVisualPass/Blink/README.md). Standing hedges show the first nick and 75%, 50%, 25% and 10% damage stages. Maintain joins, fog and Look after a break.
- **Visibility and controls.** Both the supporting square and the visible owner must be disclosed. Guard any neighboring row used by tall art. A hidden roof, item, light, eye or sign must never reveal a location. Retain separate Look and aiming cursors. Keep thin nearby silhouettes for visible non-player actors, containers and equippable gear within two steps, including diagonals and underfoot. One mark per pile. Use the tiny ground ellipse only if the shape cannot be outlined. No overhead badge, grey corners or marks on terrain, plants, ordinary loot or building scenery.
- **Time and cost.** Ambient animation can run while idle. Only game time changes supply, rewards and other simulation state. Cache the sheet and redraw changed cells and affected neighbors. Preserve legitimate full refreshes for lighting, visibility, mode or zone changes. Measure idle, a stationary hit, walking, UI return and arrival against a matched baseline. Record writes, timings, fog uploads and any remaining full scans. Check that old sprites and textures are released.

## Review before calling a pass complete

- [ ] Save a matched before view. Record seed, zone, clock, weather, camera, build and any staged starting positions. Treat concepts as references only.
- [ ] Verify generation on multiple seeds. Walk in from both directions, climb, use the building, leave, approach with a creature and check every exit. Test a blocked landing and a missing piece. Inspect the actual normal-zoom desktop player.
- [ ] Break or change one part, check the visible consequence and neighboring state, save, exit the process and Continue. Compare with the saved state and load a pre-change visit. Check UI targeting and visibility at the edge of fog. Exercise the relevant automated suites in an [isolated clone](../Tools/CloneVerification/README.md). Leave the primary Editor and personal saves alone.
- [ ] Record what was sampled, walked, changed and still untested separately in the [ledger](WORLD-VISUAL-PASS.md). Include matched stills, a readable close view and a short playable clip of the action and consequence. Label staging and keep images readable on a phone. Link relative repository paths so another checkout works.
- [ ] Stage the verified source, Unity metadata, tests, handoff and evidence by explicit path. Keep unrelated drafts out. Check the diff and remote main hash. Follow the [local Mac release procedure](NEW-SESSION-HANDOFF-2026-12-18.md#local-verification-and-delivery) and verify the published app.

**Next area at this handoff** · Check the Overwrit ground in Pilgrimage Rim, Green Rim and Dry Rim before proposing construction. Preserve the Blank. Use the latest ledger entry for progress after this pass.
