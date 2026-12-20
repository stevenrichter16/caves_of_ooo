# Environmental sprite polish

Design the whole structure first. Decide where a traveler would walk, how the surface is supported and where water, wear or plants would collect. Then divide the artwork into the cells the game already owns.

This guide records the approach used for Honey Bank and the raised platforms. The boat landing and its working hoist set the visual target. For the reusable platforms, [Honey Bank’s terrace sheet](../ArtSource/Live16x24/HoneyBank/terraces.png) was the direct ImageGen reference.

[Compare four locations](Verification/WorldVisualPass/RaisedPlatforms/Comparison.png) · [View twelve materials](Verification/WorldVisualPass/RaisedPlatforms/Platforms.png) · [Watch the player walk over and under the bridge](Verification/WorldVisualPass/RaisedPlatforms/Crossing.mp4)

![Original art at left and polished art at right, captured at matching campaign positions](Verification/WorldVisualPass/RaisedPlatforms/Comparison.png)

## What changed

| Design decision | Earlier platforms | Polished platforms |
| --- | --- | --- |
| Starting point | Individual tile shapes, hand-pixelled sheets and procedural drawing | A complete terrace, with the top, corners, supports and front face designed together |
| Material identity | Palette, small repeating marks and simple courses | Distinct construction, joints, wear, foliage and silhouettes |
| Light | A few edge colors and flat fills | One consistent light direction, light-catching edges, shadowed joints and contact shadows |
| Detail | Similar texture density across many cells | Quiet walking space, concentrated detail along contours and joints |
| Variation | A tile or a noise pattern repeated across the surface | Texture runs across cells, with distinct treatment for outside edges and connected features |
| Standard frame | 16×48 at 16 pixels per unit | 32×96 at 32 pixels per unit, occupying the same area in the world |

The larger frame contains four times as many pixels. That gives a rope binding or a chipped corner more room. The most important cues survive at either resolution if the top, front face and ground shadow already read as three distinct shapes.

## Compose a location

1. **Capture the real place.** Record the seed, chunk, player cell, level, zoom and light. Mark stair feet, landings, span openings, usable objects and sight lines. Keep the actual player in the reference capture to judge scale.
2. **Choose a construction method.** Ask what holds the surface up. Wooden posts carry horizontal beams. Stone courses turn the corner. Roots thread between rocks. Give every material a recognizable edge even in a small silhouette.
3. **Use one light direction.** Sunlight from the upper left catches the top of the rim and the leading edge of each tread. Keep the walking surface in midtones, darken the exposed vertical face, and put the deepest shadows directly under projecting boards, between stones and at the foot of the wall.
4. **Spend detail where it explains something.** Put studs at joints, ivy in damp cracks and flowers where feet rarely pass. Leave enough quiet space for a crop, a dropped item or the player's boots to stand out. Reserve the strongest small accents for readable features.
5. **Separate scenery from state.** Bake the boards, stone and fixed trim into the structure. Draw the player, harvestable fruit, cargo, movable rope, containers and breakable parts from their current owners. If the player can take it away, the underlying surface must look complete after it disappears.

### Material examples

| Place | Detail that gives it character | Detail to protect in play |
| --- | --- | --- |
| Meadow and harvest banks | Honey-colored timber, rope, ivy, or warm fieldstone with poppies | Crop rows and stair mouths remain distinct |
| Moss and peat | Exposed roots, irregular rocks, mushrooms or cotton grass | Keep tall vegetation at the rim and leave the water outlet open |
| Courts and bridges | Beveled coping, staggered paving, upright posts and studded planks | Doorways, the opening below the span and its lower road |
| Salt and desert | Pale mineral seams, chipped sandstone and thin strata | Usable deposits and their depleted sockets |
| Heartwood | A single center of growth with radiating cracks, bark and roots | Separate trees retain separate rings even when joined by a walkway |

## Generate and prepare the art

Use the same reference image across related sheets. Match its straight-on, slightly overhead game camera, parallel sides, horizontal south face, warm highlights and crisp pixel clusters. Request transparency, isolate the pieces with generous gutters, and keep people, lettering and loose props out of the terrain sheet.

A useful starting prompt for a new material family is below. The [actual platform prompts](../ArtSource/Live16x24/RaisedPlatforms/Prompts.md) and [Honey Bank prompts](../ArtSource/Live16x24/HoneyBank/Prompts.md) preserve the specific variants.

> Use the supplied terrace as the style and perspective reference. Draw four isolated rectangular raised terraces in a regular two-by-two grid on transparent ground. Keep the upper edge horizontal and both sides parallel. Give the open walkable top about three quarters of the visible height and the south retaining face the remainder. Use warm sunlight from the upper left, crisp pixel clusters, dark joints and restrained wear. Keep the middle quiet. Concentrate character around the edges. Leave clear gutters. Omit stairs, actors, loose objects and text.

Generate front and side stairs separately. The four treads must read in the direction of travel. Align the first and last treads with the existing lower and upper cells. Check side stairs from both directions. A long vertical post can look like a wall when its tread is too narrow.

Keep the original sheets in `ArtSource`. From the repository root, run the appropriate packer with Node and ImageMagick 7.

```sh
node Tools/Live16x24/HoneyBank/pack.cjs
node Tools/Live16x24/RaisedPlatforms/pack.cjs
```

[Honey Bank](../Tools/Live16x24/HoneyBank/README.md) is a fixed composition. Its packer aligns the artwork with a known layout and gives projecting posts and shadows extra transparent space. The [reusable platform packer](../Tools/Live16x24/RaisedPlatforms/pack.cjs) instead registers the crown, rear edge, front lip and foot of each slab. Update those measurements if a source changes. A visually similar replacement can have different pixel boundaries.

## Fit the existing game

- The world grid is 16×24. A regular 16×48 frame has 6 pixels of clearance above a 24-pixel top and an 18-pixel front face. The pivot is (8, 12) from the lower left. The 32×96 version doubles those measurements and the pixels per unit together. Tall portico vaults need extra headroom.
- Keep point filtering, avoid mipmaps and compression, and retain alpha. The current [preview renderer](../Assets/Scripts/Presentation/Rendering/ArchwayArt.PlatformPreview.cs) reads an uncompressed, readable RGBA32 atlas and builds a second sheet for the active zone.
- Sample connected interiors in world space. Draw a cap only on an exposed edge. Use the actual support layout to choose solids, spans, corners and flights. A whole tree gets one set of rings. The first marsh pass repeated clipped reeds across the floor, so the open center now comes from a separate crop.
- Let the existing renderer own fog, time of day, actors, room covers, damaged awnings and the bridge cutaway. A stair cheek becomes visible only when the adjacent stair is known. Preserve the original threshold and the road below a span. See the [upper-level handoff](WALKABLE-UPPER-LEVELS-HANDOFF.md).
- When working at native size, simplify the least important marks first. Keep a clear highlight, a dark riser and a distinct landing. Combine tiny petals into clusters, retain a few legible fasteners and check that a dark seam survives the reduction. Inspect the result at the game's usual zoom.

## Review in the campaign

In the 16×24 view, use **Pause → Graphics → Platforms** to compare Original and Polished. The preview resets to Original on restart. Honey Bank retains its dedicated artwork. Keep the original resources available while testing new material families.

1. Compare the same camera, time and player position. Start at normal zoom. Check the whole silhouette, then look closely at repeated patches, seams, stray pixels and clipped plants.
2. At seed 65, chunk (8, 7), climb from (39, 20), cross on row 18 and descend to (47, 20). Walk north under column 43 and check the deck fades. Save on the bridge, switch art, reload and walk off.
3. Check irregular shapes, mirrored stairs, one-cell ledges, hidden neighbors, interior doors and occupied platforms. At Honey Bank, harvest a hive and change basket contents. Keep the actual interactions, movement costs and saves unchanged.
4. Retain matched screenshots, a short traversal clip, source sheets, prompts and the import script. Record test failures separately from visual observations. [Campaign locations and verification notes](Verification/WorldVisualPass/RaisedPlatforms/README.md) provide a repeatable starting set.

The same approach applies to a building, a cave entrance or a piece of furniture. Start with its structure and gameplay role, make the material and light consistent across the whole object, then split it into the pieces that need to move, disappear or change independently.
