# Honey Bank in six styles

[Open the comparison viewer](Compare.html) · [View the six designs together](Comparison.png) · [Find the setting in Graphics](Graphics.png)

In the viewer, choose a style on the left or use 1–6. Press 0 for the original. Choose **Compare two styles**, select the left image and drag the divider. The view menu switches between a close-up, normal zoom, the crossing and the full game. Keep this folder together so the viewer can load the PNGs locally.

## Try it in the game

Use the 16×24 world view. Open **Pause → Graphics → Honey Bank**, then press Left or Right to cycle. **Default** follows the Platforms setting. Each of the six studies overrides that setting for Honey Bank only and lasts for the current session. The default, the existing polished sheet and the native 16×48 option remain available.

On seed 65, visit Hedgerow in chunk (11, 2). Climb the south stairs from local (23, 12). The hive is at (24, 6) on the upper level. Walk east along row 7 to reach the long bridge.

## Captures

Unity Play Mode ran a separate campaign in a verification copy of the game. The hero walked up the stairs using normal keyboard input. At each stop the Graphics menu controller cycled the six sheets and returned to Default. Neither the player nor the clock advanced during a comparison. The hero, scenery, lighting, hives, berry bushes, candle and baskets all came from the game. Only the terrace artwork changed.

The close-up and normal views use (23, 6) at tick 3110. The crossing uses (27, 7) at tick 3160. Each close-up is a 1024×810 crop from its [1920×1080 capture](Campaign/). Normal and crossing images are 704×558 crops at the lower zoom. The viewer also links to the corresponding uncropped screen.

| Style | Close-up | Normal zoom | Crossing | Campaign |
| --- | --- | --- | --- | --- |
| Original | [Close-up](original.png) | [Normal](Normal/original.png) | [On the bridge](Crossing/original.png) | [Full screen](Normal/Campaign/original.png) |
| Living Woodcut | [Close-up](woodcut.png) | [Normal](Normal/woodcut.png) | [On the bridge](Crossing/woodcut.png) | [Full screen](Normal/Campaign/woodcut.png) |
| Illuminated Folklore | [Close-up](folklore.png) | [Normal](Normal/folklore.png) | [On the bridge](Crossing/folklore.png) | [Full screen](Normal/Campaign/folklore.png) |
| Grotesque Pastoral | [Close-up](pastoral.png) | [Normal](Normal/pastoral.png) | [On the bridge](Crossing/pastoral.png) | [Full screen](Normal/Campaign/pastoral.png) |
| Folk Miniatures | [Close-up](miniatures.png) | [Normal](Normal/miniatures.png) | [On the bridge](Crossing/miniatures.png) | [Full screen](Normal/Campaign/miniatures.png) |
| Fossilized Fantasy | [Close-up](fossil.png) | [Normal](Normal/fossil.png) | [On the bridge](Crossing/fossil.png) | [Full screen](Normal/Campaign/fossil.png) |
| Hybrid | [Close-up](hybrid.png) | [Normal](Normal/hybrid.png) | [On the bridge](Crossing/hybrid.png) | [Full screen](Normal/Campaign/hybrid.png) |

## Production

The original [terrain cutout](../../../../ArtSource/Live16x24/HoneyBank/terraces.png) fixed the layout for six separate built-in ImageGen edits. [The source files and prompts](../../../../ArtSource/Live16x24/HoneyBank/Styles/Prompts.md) record the individual directions. The [packer](../../../../Tools/Live16x24/HoneyBank/pack-styles.cjs) aligns the bridges and stairs, samples the connected artwork with premultiplied alpha, adds a short ground shadow, then assigns each pixel to one terrain cell. To rebuild all six atlases from the project root with Node and ImageMagick 7, run `node Tools/Live16x24/HoneyBank/pack-styles.cjs`.

Each 576×864 atlas has 18 columns and 9 rows of 32×96 frames at 32 pixels per unit, with a pivot at (16, 24). The 54 supports and three side flights each use a separate frame. The south street threshold stays on its existing layer. The Unity Edit Mode run passed all 143 focused tests, including the selector, sheet dimensions, ownership, state changes and player position.
