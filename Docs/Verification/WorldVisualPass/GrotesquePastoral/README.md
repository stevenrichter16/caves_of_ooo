# Grotesque Pastoral · raised platforms

[Open the interactive comparison](Compare.html) or [see all ten in one image](Comparison.png). Select **Split** and drag across a platform to compare it with Original. The arrow keys change locations. Keys 1 through 9 select the first nine sites and 0 opens Pilgrimage Rim. The full game views include the HUD.

## In the game

Use the **16×24** world view and choose **Pause → Graphics → Platforms → Pastoral**. Press Left twice from Original. Press Right twice to return. Press Left once from Original for the [second pass](Forms/README.md). The [Graphics menu](Graphics.png) applies the change to the current zone. Each new session starts on Original. The setting leaves saves alone. [Honey Bank](../HoneyBankStyles/README.md) has its own separate art selector.

The ten designs cover all six surface biomes of the Felling campaign. Pastoral uses each site's existing zone marker, so the same art follows that platform family on other seeds. Other platform families keep their usual art. Pilgrimage Rim is on the inhabited edge of the Overwrit. The open grey ground and muted stone there are deliberate.

## Where to look

These are seed 65 surface chunks at depth zero. The player coordinates identify the foot of the staircase in the matched captures. Each name links to its full game screen.

| Platform | Biome | Chunk | Player cell | Detail | Baseline |
| --- | --- | --- | --- | --- | --- |
| [Flower Meadow](Campaign/meadow-Pastoral.png) | Spread | (9, 1) | (45, 21) | Rose bells and knotted roots | [Original](Campaign/meadow-Original.png) |
| [Fallow Banks](Campaign/harvest-Pastoral.png) | Spread | (8, 1) | (54, 23) | Seed husks and tuber walls | [Original](Campaign/harvest-Original.png) |
| [Sporewalk](Campaign/spore-Pastoral.png) | Grovelands | (7, 4) | (61, 20) | Shelves of peach gills | [Original](Campaign/spore-Original.png) |
| [Loamyard](Campaign/loam-Pastoral.png) | Grovelands | (6, 2) | (47, 16) | Pale bulbs in braided mycelium | [Original](Campaign/loam-Original.png) |
| [Mire Causeway](Campaign/causeway-Pastoral.png) | Sodden | (18, 2) | (33, 15) | Swamp orchids and wet driftwood | [Original](Campaign/causeway-Original.png) |
| [Salt Shelf](Campaign/salt-Pastoral.png) | Beating | (15, 13) | (30, 16) | Rose crystals and ivory salt | [Original](Campaign/salt-Original.png) |
| [Firebreak](Campaign/fire-Pastoral.png) | Beating | (18, 15) | (40, 18) | Fossil ribs in sandstone | [Original](Campaign/fire-Original.png) |
| [Sprayfall](Campaign/spray-Pastoral.png) | Stump | (3, 1) | (26, 13) | Blue bells and silver roots | [Original](Campaign/spray-Original.png) |
| [Skycup](Campaign/sky-Pastoral.png) | Stump | (3, 2) | (44, 16) | Amber drops and fossil wood | [Original](Campaign/sky-Original.png) |
| [Pilgrimage Rim](Campaign/rim-Pastoral.png) | Overwrit | (4, 11) | (71, 18) | Fading briars and pale bells | [Original](Campaign/rim-Original.png) |

## Art and verification

The design starts with [Honey Bank’s Grotesque Pastoral sheet](../../../../ArtSource/Live16x24/HoneyBank/Styles/pastoral.png). Swollen roots, gills, bulbs and ribs follow the exposed faces. The tops stay open so the existing player, crops, deposits and pickups remain readable. The renderer fits the ornament to each ledge, folds a single motif around short tips and leaves room at stairs. Skycup has one growth pattern per connected stump. The causeway uses driftwood on the span and peat on the landing.

[Four ImageGen source sheets, prompts and packing instructions](../../../../ArtSource/Live16x24/RaisedPlatforms/Pastoral/Prompts.md) accompany the [separate atlas](../../../../Assets/Resources/Sprites/Live16x24/raised-platforms-pastoral.png). The renderer uses point sampling at 32 pixels per unit with 32×96 platform frames. The underlying walk grid, upper floor connections, structures and props come from the game.

The gallery uses Unity Play Mode captures from an isolated campaign. A capture helper moved the existing player to each stair and used the Graphics menu to switch styles without changing the camera, player cell or game tick. [Campaign](Campaign/) has the 2× screens and [Closer](Closer/) has the 3× screens. Detail views are crops of the latter. The artwork in each screen is the game output. [Flower Meadow after climbing the stair](OnFoot.png) shows the player on the upper level.

All 154 targeted Edit Mode tests passed. The [platform tests](../../../../Assets/Tests/EditMode/Presentation/Rendering/RaisedPlatformPreviewTests.cs) check the campaign sites, sprite sizes, pivots, support and stair bounds, the original art fallback and the menu cycle. The comparison was checked at phone and desktop widths. Repacking both atlases reproduced their PNGs byte for byte.
