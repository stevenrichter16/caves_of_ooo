# Grotesque Pastoral II

[Compare the two designs](Compare.html) or [view all ten in the campaign](Comparison.png). **Split** lets you drag between the first and second passes. Switch on **Grayscale** to judge silhouettes and contrast without the palette. The view selector offers a detail crop and 2× and 3× game screens.

Use the **16×24** world view and choose **Pause → Graphics → Platforms → Pastoral II**. From Original, press Left once. Press Left again to see the first Pastoral study, or Right from Pastoral II to return to Original. The [menu](Graphics.png) resets to Original at the beginning of each session. Honey Bank keeps its separate selector.

## Ten campaign sites

The game captures use the regular player sprite in Unity Play Mode. An isolated seed 65 campaign placed the player at the same stair as the [first pass](../README.md). The gallery uses the 3× camera crops. Full game screenshots show the entire field of view and the HUD. Weather, moving water and temporary messages can differ between captures.

| Site and full game view | Biome | Surface chunk | Design |
| --- | --- | --- | --- |
| [Flower Meadow](Campaign/meadow-Pastoral.png) | Spread | (9, 1) | Two giant blossoms joined by a lotus leaf |
| [Fallow Banks](Campaign/harvest-Pastoral.png) | Spread | (8, 1) | Antlered harvest nests joined by a straw crossing |
| [Sporewalk](Campaign/spore-Pastoral.png) | Grovelands | (7, 4) | A red mushroom cap with a pleated underside |
| [Loamyard](Campaign/loam-Pastoral.png) | Grovelands | (6, 2) | The sleeping backs of segmented grubs |
| [Mire Causeway](Campaign/causeway-Pastoral.png) | Sodden | (18, 2) | A fish skull cradled by a backbone |
| [Salt Shelf](Campaign/salt-Pastoral.png) | Beating | (15, 13) | A fluted shell beneath a crown of salt |
| [Firebreak](Campaign/fire-Pastoral.png) | Beating | (18, 15) | A walkway between a fossil’s ribs |
| [Sprayfall](Campaign/spray-Pastoral.png) | Stump | (3, 1) | A waterfall flowing from a stone tortoise |
| [Skycup](Campaign/sky-Pastoral.png) | Stump | (3, 2) | A shattered stump dripping amber |
| [Pilgrimage Rim](Campaign/rim-Pastoral.png) | Overwrit | (4, 11) | A path across a recumbent stone effigy |

## How the art fits

The [four source sheets and prompts](../../../../../ArtSource/Live16x24/RaisedPlatforms/Pastoral/Forms/Prompts.md) supply whole forms, including separate short bridges. [ArchwayArt.Pastoral.cs](../../../../../Assets/Scripts/Presentation/Rendering/ArchwayArt.Pastoral.cs) fits a drawing to each connected bank. Narrow paths follow the width of each row. The renderer slices the result into 32×96 frames, with a second frame above the exposed edge for tall features. The owning tile controls exploration, lighting and the road cutaway. Sprayfall uses the existing pool location and waterfall animation.

No change to collision, movement, save data, terrain generation or player artwork. The ornate outlines can extend beyond a playable cell. The ten captures show one seed, so shapes on other seeds may stretch differently.

[Flower Meadow after the climb](OnFoot.png) shows the player on the upper surface in Unity. All 155 targeted Edit Mode tests passed. The [platform checks](../../../../../Assets/Tests/EditMode/Presentation/Rendering/RaisedPlatformPreviewTests.cs) cover both Pastoral settings, their bounds and stair connections, crown ownership, menu cycling and the fallback on other sites. The viewer was checked on desktop and at phone width.
