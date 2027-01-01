# Earfold native art

From the project root, use Node 22.15 or newer. There are no packages to install.

```sh
node Tools/Earfold/render.mjs --check
node Tools/Earfold/render.mjs
node Tools/Earfold/render.mjs --check --proof /path/to/existing/scratch-directory
```

The first command checks the checked-in sheet. The second writes it. The last also draws unlit 1× and 2× working views outside Assets. Those views omit the player, live seep, trees, lighting, trail wear, HUD and visibility. Check recognition and access again in the actual game.

Edit the 80×25 footprint and the cast order in `Assets/Scripts/Gameplay/World/Generation/EarfoldPlan.cs`. The plan drives both occupancy and part selection. `shelf.mjs` describes the slopes and fan roots in cell coordinates. `cast.mjs` holds hand-placed pixels and palettes. `theatre.mjs` and `equipment.mjs` draw each connected part in native pixels before slicing. The generator rejects empty frames, orphan fittings and missing homes. It checks all three connected shelf outlines with the crests present and removed, and rejects a bright lip on open ground.

The 32-column sheet starts with independent people. Then each cell in reading order contributes its walkable floor or back of a cap, followed by a solid fitting if present. A sheet frame is 16×24, point sampled with a centred pivot and no mip maps. If changing the row count, update the importer rectangle and Earfold render tests together. A top must keep the bright lip fully over its collision cell. The crest above it is only visible while both cells and the source are visible.

The last 255 slices are reusable contact shadows. A receiver combines its own foot with the west, north and northwest footprints. Each contributes nothing, a low furnishing, a full-height shelf or a turning shoulder. The empty case has no tile. The light tips on the gills use the same visibility checks and clock as the forest atmosphere. They are separate from the art.

Re-run the Earfold EditMode cases, including the shared presentation fixture, after changing a footprint. Use a graphics device for the submitted tilemap cases. Check the walk around the long bend and the shorter turn beside Pell with the actual residents present. Keep the ordinary water source on its live material.
