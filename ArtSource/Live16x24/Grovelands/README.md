# Grovelands bank studies

The supporting faces and turf here are the basis of the in-game banks. The [whole-surface study](Floors.md) is archived. Keep the open centers of the original turf.

At play zoom the traveler should see a low bank, its material and its safe entrance. A person on the ground must never mistake an arch in a solid face for a traversable span.

## Walkable tops

The traveler, stair treads, bridge and usable objects should be the first legible shapes. [GroveSurfaces](../../../Assets/Scripts/Presentation/Rendering/ArchwayArt.GroveSurfaces.cs) gives each connected solid bank a material. [LivingBanks](../../../Assets/Scripts/Presentation/Rendering/ArchwayArt.LivingBanks.cs) blends it into the original moss at the same scale from one end to the other. The upper grid, occupancy and visibility stay in the game systems.

- A zone ID and a stable traversal of solid supports choose one of four variations for each material. Spans break the run. The painter never consults current items, occupants, harvest state or camera visibility.
- Spring turf carries low leaves. The fen has cool moss, reeds and slate. The fruiting wall has a russet lip with young caps. Broken furrows flank the working row in compost.
- Each entry in `FieldMarks` pairs a ground color with a small pixel drawing. A space preserves the turf, `.` deepens it, `o` gives the local color and `+` picks out light. Use even row lengths. The current groups are 9–11 pixels wide and 4–7 pixels high. Keep the strong marks off the walkable center, stair landings and bridge approaches. Tiny banks may have no room for them.
- To check a revision, run `ArchwayArtTilesetTests`. Inspect the 2.0.0 and 3.8.0 stairs, the 7.3.0 fen on both levels and the 6.2.0 beds under the player. Look at the corners, then compare the undisturbed center as one end grows. The [whole-surface packer](../../../Tools/Live16x24/Grovelands/pack-floors.cjs) writes only to the archive.

## Source

The reference is [a native gameplay crop of the paired compost banks](paired-plots.png) at seed 65 in Overworld.6.2.0 on `b66234273`. The original [six studies](six-banks.png) were generated with ImageGen. The sheet is concept art. It contains no gameplay masks or player sprites.

### ImageGen prompt

> Create a single studio pixel-art concept board for my original Caves of Ooo RPG using this in-game shot as a reference for gameplay perspective, color key and block scale. Six distinct sculptural solutions for low raised walkable terraces in an ancient living mycelial forest called the Grovelands. Two columns and three rows of separate rectangular miniature landscapes, aligned horizontal top edge facing the viewer, clean air between, solid deep desaturated forest-green background, no writing or numbers. Straight top-down 3/4 retro orthographic RPG perspective, parallel vertical sides like reference. Each terrace is a low single step, quiet matte walkable top about 75 percent, sculptural low south wall about 25 percent, actual 16-bit pixel art, art-directed controlled clusters, crisp stepped edges, deeper shadow nestled under the rim. Upper left dappled light, mossy muted jade, antique gold rootwood, deep teal, aubergine, cream glints. This world is beautiful and subtly unsettling. Each of the six examples must be built differently, different silhouettes, asymmetrical detailing at joints and corners. Top left a holy spring terrace held by intertwining arching tawny buttress roots around a dark green hollow. Top right a wet peat bank with low horizontal dark stone tongues, hanging mossy reed strands, a thin blue waterline. Middle left an outcrop of huge overlapping mulberry and russet bracket fungi with a pale streak of delicate gills holding up mossy turf. Middle right a compact compost bed with layered dark folded umber loam, exposed little bone fragments and a seam of white fungal threads. Lower left an ancient shell with fluted root ridges guarding a mineral shelf, lower right a terrace bound together by sinuous living pale lichen stitches over dark bark. Each has ONE small clear four-tread inset stair at one end. Tops quiet and mostly bare, a small number of details at the sides and edge. No actor, baskets, text, UI or lettering, no chequerboard, no isometric diamonds, no photorealism, no smooth vector illustration, no bloom.

## Selection

| Structure | What survives at 16 pixels per cell | Use |
| --- | --- | --- |
| Root arch | One legible sweep with a deep hollow | Spring. Keep the underside dark and closed, without painted water. |
| Reed fringe | Hanging moss breaks the flat silhouette above shelves of wet rock | Fen. Leave real timber spans to the bridge renderer. |
| Gill fan | Pale descending lines under a dark russet cap | Fruiting wall. Catch one fan on the longer faces. |
| Churned loam | Nested dark folds, shell and filament | Compost. Separate the bright stitched pouch from the darker layer below. |
| Fluted shell | Ridges survive. The crystal reads as loot on a short edge. | Use the ribs on root returns. Crop away the crystal. |
| Lichen stitch | Strong diagonal crossing of two pale strands | Reuse as a secondary seam in long beds. |

## Rebuild

Run `node Tools/Live16x24/Grovelands/pack-banks.cjs` at the repository root with ImageMagick 7 available as `magick`. The registered strips are sampled from the locked board. Repacking uses no network or random drawing. Commit `Assets/Resources/Sprites/Live16x24/UpperPlatforms/living-banks.png` with its import settings.

The 160 × 144 sheet has four strips in the order spring, fen, shelf and compost. Each strip has a 112 × 24 principal face, a 48 × 24 return and two 80 × 12 turf samples underneath. The painter registers the face across contiguous solid tiles, flips an entire run together, reserves side joins and cuts a fresh run at every opening. Hand-painted wear, the moss lip, mask, shadows and step perspective are applied at native resolution. The original 16 × 48 sheet supplies edges, stair profiles, thresholds, isolated pillars and a fallback if the strips are unavailable. Only the default style uses the new materials.

### Play checks

- Use the two levels of the 7.3.0 fen separately. A ground traveler should cut away the wooden span. An upper traveler should walk on it.
- Compare the 2.0.0 eastern stair with the more crowded 4.7.0 stair. Keep the cut clear of both rear tree bases and front tree crowns.
- Compare red growth at (28,11) and (29,11) in 6.5.0 after dark. The native night palette should be applied once on both levels.
- In 6.2.0 the two plots share a stair language and the soil differs. A searched pocket must leave its real underlying row. All temporary wind, body and water effects keep their own systems.
