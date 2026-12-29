# Grovelands environment study

[Compare 14 Play Mode views](Compare.html) · [Six-view sheet](Grovelands.png) · [Art sources and prompts](../../../../../ArtSource/Live16x24/GrovelandsPolish/README.md)

In the flat 16 × 24 world view, open **Pause → Graphics → Grovelands** and switch from **Original** to **Polished**. The setting is local to this game session. The biome keeps its usual geometry and existing player. The new sprites use 32 × 48 px per cell with the same world size and pivot. Other biomes, platform art, creatures, inventory art and fog retain their own renderers. Specialized objects outside the new sheet fall back to their existing visuals.

## Reviewing the changes

Choose **Compare** and drag the divider to reveal the original on the left. The **Full screen** control includes the existing HUD. The original and polished links open each unmodified 1920 × 1080 capture.

The views use the actual Unity Play Mode renderer, world seed 65, a verification copy of the project and an isolated save. The capture harness placed the existing player at the listed locations in generated zones, selected time and zoom, and switched the setting through the pause menu controller. It kept the location and simulation clock fixed within each pair. Ambient animation frames can differ. No props were staged for the comparisons.

| View | Overworld zone | Player cell | Tick | Screens |
| --- | --- | --- | --- | --- |
| Flowering wood | 6.1.0 | 29, 8 | 3010 | [Original](Unity/forest-old.png) · [Polished](Unity/forest-new.png) |
| Water’s edge | 0.8.0 | 32, 17 | 3010 | [Original](Unity/pool-old.png) · [Polished](Unity/pool-new.png) |
| Mycelial grove | 6.4.0 | 37, 13 | 3010 | [Original](Unity/crossing-old.png) · [Polished](Unity/crossing-new.png) |
| Fruiting wall | 5.7.0 | 49, 12 | 3010 | [Original](Unity/wall-old.png) · [Polished](Unity/wall-new.png) |
| Composting field | 4.8.0 | 36, 9 | 3010 | [Original](Unity/beds-old.png) · [Polished](Unity/beds-new.png) |
| Tendril Fen | 0.8.0 | 22, 16 | 3010 | [Original](Unity/tendril-old.png) · [Polished](Unity/tendril-new.png) |
| Understory | 6.3.0 | 24, 5 | 3010 | [Original](Unity/canopy-old.png) · [Polished](Unity/canopy-new.png) |
| Grove seep | 6.5.0 | 36, 10 | 3010 | [Original](Unity/grove-old.png) · [Polished](Unity/grove-new.png) |
| Vine thicket | 7.4.0 | 33, 10 | 3010 | [Original](Unity/shelves-old.png) · [Polished](Unity/shelves-new.png) |
| Field margin | 6.2.0 | 10, 18 | 3010 | [Original](Unity/field-old.png) · [Polished](Unity/field-new.png) |
| Southern bank | 7.3.0 | 14, 6 | 3010 | [Original](Unity/caps-old.png) · [Polished](Unity/caps-new.png) |
| Worn track | 4.7.0 | 44, 11 | 3010 | [Original](Unity/spring-old.png) · [Polished](Unity/spring-new.png) |
| Wider view | 6.1.0 | 29, 8 | 3010 | [Original](Unity/wide-old.png) · [Polished](Unity/wide-new.png) |
| After dark | 6.1.0 | 29, 8 | 9010 | [Original](Unity/dusk-old.png) · [Polished](Unity/dusk-new.png) |

## Verification

The 337 selected Unity Edit Mode tests passed with no skips. Coverage included the Grovelands material, windfall, and art switch tests, the graphics and inventory menu tests, world presentation launch, raised platforms and Honey Bank. The new tests cover palette switching and disposal, matching frame timing and bounds, plus harvesting a compost cache to expose the existing row. Repacking the source sheets produced a byte-identical atlas.

Play Mode checks covered a selection of surface locations in one seed. The separately controlled raised platforms and selected seasonal effects such as falling fruit keep their original art. This study did not test a packaged player or every weather and damage combination.

