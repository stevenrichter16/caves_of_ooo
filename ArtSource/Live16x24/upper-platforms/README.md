# Upper Platform 16×48 Pixel-Art Tilesets

Hand-crafted pixel-art sprite sheets for raised chunk platforms (`ArchwayArt`).
Edit any PNG directly in Aseprite, LibreSprite, Pyxel Edit, or any pixel editor —
saving over the PNG under `Assets/Resources/Sprites/Live16x24/UpperPlatforms/`
updates the in-game raised platforms automatically via `ArchwayArt.Tilesets.cs`.

## Shipped Sheets (160×96 px — 10 columns × 2 rows of 16×48 tiles)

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
- Bottom `18 px` (`y = 30..47`): front cliff face + soft ground contact shadow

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

## Rebuilding Previews

Run `python3 Tools/Live16x24/build_upper_platforms.py` to regenerate the base PNGs
and 4× zoomed preview mockups (`ArtSource/Live16x24/upper-platforms/`).
