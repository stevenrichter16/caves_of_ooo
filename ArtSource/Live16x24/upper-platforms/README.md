# Upper Platform 16×48 Pixel-Art Tilesets & Creative Shapes

Hand-crafted pixel-art sprite sheets for raised chunk platforms (`ArchwayArt`).
Edit any PNG directly in Aseprite, LibreSprite, Pyxel Edit, or any pixel editor —
saving over the PNG under `Assets/Resources/Sprites/Live16x24/UpperPlatforms/`
updates the in-game raised platforms automatically via `ArchwayArt.Tilesets.cs`.

## Shipped Sheets (160×144 px — 10 columns × 3 rows of 16×48 tiles)

- `Assets/Resources/Sprites/Live16x24/UpperPlatforms/upper-spread-meadow.png`
  Used by Flower Meadow (`Bellflower`), Fallow (`Stubble`), and Grain Bank chunks.
- `Assets/Resources/Sprites/Live16x24/UpperPlatforms/upper-grovelands-moss.png`
  Used by Grovelands Compost Beds (`Loamyard`), Spring Grove (`Springwell`), Fruiting Wall (`Sporewalk`), and Tendril Fen (`Mossreach`).
- `Assets/Resources/Sprites/Live16x24/UpperPlatforms/upper-sodden-peat.png`
  Used by Sodden Bog Face (`PeatRim`) and Drowned Copse knolls.
- `Assets/Resources/Sprites/Live16x24/UpperPlatforms/upper-beating-sandstone.png`
  Used by Beating Salt Shelves (`SaltShelf`), Strandline, Dune Ridges (`DunePass`), and Wind Barrens Ironstone (`Firebreak`).

## Tile Grid Reference (16×48 px per tile)

Inside each 16×48 cell:
- Top `6 px` (`y = 0..5` in pixel editor): headroom / subtle north ground shadow
- Middle `24 px` (`y = 6..29`): walkable raised top deck (`Lift = 18 px` above lower ground)
- Bottom `18 px` (`y = 30..47`): front cliff face (or bridge underside + pass-under shadow)

### Row 0 (`y = 0..47`)
| Col | Tile | Purpose |
|---|---|---|
| 0 | `NW` | North-west rounded outer corner |
| 1 | `N` | North shaded back slope |
| 2 | `NE` | North-east rounded outer corner |
| 3 | `W` | West sunlit side edge |
| 4 | `CenterA` | Flat interior deck A |
| 5 | `CenterB` | Flat interior deck B (biome detail variation) |
| 6 | `E` | East shaded side edge |
| 7 | `SW` | South-west outer corner + curved cliff bevel |
| 8 | `S_A` | South front cliff face A |
| 9 | `SE` | South-east outer corner + shaded cliff bevel |

### Row 1 (`y = 48..95`)
| Col | Tile | Purpose |
|---|---|---|
| 0 | `S_B` | South front cliff face B (variation) |
| 1 | `InnerNW` | Concave north-west inner corner |
| 2 | `InnerNE` | Concave north-east inner corner |
| 3 | `FrontStair` | Recessed front stair cut into south cliff |
| 4 | `FrontStairL` | Left cliff cheek beside a front stair |
| 5 | `FrontStairR` | Right cliff cheek beside a front stair |
| 6 | `WestStair` | West-side 3/4 stair flight (climbs rightward) |
| 7 | `EastStair` | East-side 3/4 stair flight (climbs leftward) |
| 8 | `WestStairJoin` | Worn landing join on west edge of deck |
| 9 | `EastStairJoin` | Worn landing join on east edge of deck |

### Row 2 (`y = 96..143`) — Creative Shapes, Narrow Ridges, Pillars & Elevated Bridges
| Col | Tile | Purpose |
|---|---|---|
| 0 | `Pillar` | Isolated 1×1 rounded knoll / mesa outcrop |
| 1 | `RidgeH` | 1-tile-deep horizontal narrow ridge / cliff balcony |
| 2 | `RidgeW` | West rounded nose of a 1-tile-deep horizontal ridge |
| 3 | `RidgeE` | East rounded nose of a 1-tile-deep horizontal ridge |
| 4 | `SpineV` | 1-tile-wide vertical finger / narrow causeway spine |
| 5 | `SpineN` | North semicircular tip of a 1-tile-wide finger |
| 6 | `SpineS` | South sculpted cliff prow of a 1-tile-wide finger |
| 7 | `InnerSW` | Concave south-west inner bay corner (U-bays, rings, zig-zags) |
| 8 | `InnerSE` | Concave south-east inner bay corner |
| 9 | `BridgeSpan` | Elevated pass-under timber/stone bridge span (`UpperSupport.Span`) |

## Creative Platform Shape Variations

See `creative-shapes-gallery-3x.png`, per-biome plates (`shapes-*-3x.png`), standalone 1× transparent PNG stamps under `variations/`, and the reusable C# stamp catalog `Assets/Scripts/Gameplay/World/Map/UpperPlatformShapes.cs`:

1. `TinySteppingKnoll` (1×1 Pillar + Side Stair)
2. `NarrowLookoutRidge` (5×1 Narrow Shelf + Front Stair)
3. `PromontoryFinger` (1×4 Vertical Spine + Cliff Prow)
4. `CompactTerrace` (3×3 Classic Mesa)
5. `TwinMesaSkybridge` (Twin 3×3 Mesas + Elevated Pass-Under Bridge Span)
6. `HorseshoeCourtyard` (U-Shaped Amphitheater + Dual Stairs)
7. `RingAtollHollow` (Hollow Ring Platform with Sunken 2×2 Pit)
8. `SwitchbackEscarpment` (Stepped Zig-Zag Ridge + Arched Span)
9. `CrossBastionKeep` (4-Wing Bastion + Central Prow)
10. `SteppingArchipelago` (Multi-Size Outcrops + Elevated Bridge)
11. `CrescentOverlook` (Sweeping Crescent Arc Terrace)
12. `GrandCausewayBastion` (Wide Flared Fortified Causeway)

## Rebuilding Previews

Run `python3 Tools/Live16x24/build_upper_platforms.py` to regenerate the base PNGs,
4× tileset sheets, 3× creative shape galleries, and standalone 1× variation stamps.
