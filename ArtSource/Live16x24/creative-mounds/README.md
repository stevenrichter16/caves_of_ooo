# Unexpected Creative Mounds — Caves of Ooo (`16×24` Live Scale)

Non-generic, high-character raised platform ("mound") concepts drawn from surreal real-world geology, weird ecology, and *Caves of Ooo*'s post-collapse worldbuilding — breaking away from standard RPG rounded dirt-and-grass hills.

All assets are saved non-destructively here (none of the existing sheets under `Assets/Resources/Sprites/Live16x24/UpperPlatforms/` were overwritten).

## 1. Eight Bespoke Multi-Tile Mound Setpieces (`stamps/`, `112×96` native 1× RGBA PNGs)

See `unexpected-mounds-gallery-3x.png` for the full 4×2 showcase with the live `16×24` Traveler sprite for scale:

1. **Gilled Bracket-Shelf** (`stamps/01-gilled-bracket-shelf.png`) — *Grovelands / Rot Choir*
   - Colossal overlapping polypore shelf-fungus fans cantilevering outward in scalloped lobes, velvety stippled plum/ochre cap deck, dew-dimple & tiny golden pin-mushrooms, radial pleated ivory underside gills with glowing amber spore beads, and stepped mini-bracket fungal climb pegs.
2. **Basalt Organ-Pipes** (`stamps/02-basalt-organ-causeway.png`) — *Stump / Volcanic Rim*
   - Inspired by Giant's Causeway & Devil's Tower: staggered hexagonal volcanic basalt columns with 3-facet vertical fluting, moss-wedged 60° hex mosaic walkable plateau, turquoise mineral seams, and naturally sheared stepped column stairs.
3. **Travertine Brine-Pool** (`stamps/03-travertine-brine-cauldron.png`) — *Beating / Brine Lens*
   - Inspired by Pamukkale sinter terraces & Mono Lake tufa towers: frozen-waterfall white mineral curtains over rust ironstone ribs, cradling a glowing turquoise thermal brine pool spilling over into a lower splash sub-basin, plus calcified sinter flow-steps.
4. **Sunken Brass Cistern-Hull** (`stamps/04-sunken-brass-cistern.png`) — *Overwrit / Ruin Field*
   - Half-buried Old-World riveted bronze pressure vessel with verdigris drips, louvered intake grate, red-needle pressure dial, jutting copper exhaust pipe, wildflowers bursting from an ajar inspection hatch, and welded iron handrail steps.
5. **Leviathan Carapace** (`stamps/05-leviathan-carapace-mound.png`) — *Sodden Bog*
   - Giant fossilized scute carapace half-submerged in dark bog water: interlocking Voronoi bone-and-amber scutes, sculpted dorsal bone spikes, curving inward-sweeping fossil ribs along the wet waterline, and stepped armored tail-plates.
6. **Banyan Root-Vault** (`stamps/06-banyan-root-vault.png`) — *Spring Grove*
   - Inspired by Angkor strangler figs & Meghalaya living root bridges: an elevated mossy island hoisted aloft on a hollow gothic arcade of braided strangler-roots revealing glinting bog water & glowing spores underneath, a sunken spring-eye basin on top, and anchored root stairs.
7. **Cathedral Termite-Kiln** (`stamps/07-cathedral-termite-kiln.png`) — *Wind Barrens*
   - Inspired by Australian magnetic termite cathedrals & Djenné clay architecture: fluted terracotta buttress walls pierced by dark breathing-vent slits (one faintly glowing with inner updraft ember), sculpted skyline chimney turrets, kiln-vent grates, and carved clay trench stairs.
8. **Split-Geode Uplift** (`stamps/08-split-geode-uplift.png`) — *Skycup Summit*
   - Cracked chalk-limestone outcrop fractured open across the front cliff face with a banded chalcedony/agate rind framing an asymmetric glittering druzy amethyst crystal cavern, cleaved Voronoi quartz-slab deck, rim crystal spires, and stepped amethyst block stairs.

## 2. Four Drop-In Modular `16×48` Weird-Mound Tilesets (`tilesets/`, `160×144` px)

100% plug-and-play compatible with `ArchwayArt.Tilesets.cs` (10 columns × 3 rows of `16×48` tiles — all 30 slots including pillars, narrow ridges, vertical spines, inner bays, recessed/side stairs, and pass-under skybridges). See `modular-weird-mounds-preview-3x.png` and per-sheet `*-sheet-3x.png` plates:

- `tilesets/mound-bracket-shelf.png` — drop over `upper-grovelands-moss.png` (or wire as a new biome key)
- `tilesets/mound-basalt-prisms.png` — drop over `upper-sodden-peat.png` or `upper-spread-meadow.png`
- `tilesets/mound-travertine-brine.png` — drop over `upper-beating-sandstone.png`
- `tilesets/mound-brass-cistern.png` — ideal for Overwrit / Ruin Field / Waystation raised decks

## Rebuilding

```bash
python3 Tools/Live16x24/build_creative_mounds.py
python3 Tools/Live16x24/build_creative_mound_tilesets.py
```
