# Raised platform preview

In the **16×24** world view, use **Pause → Graphics → Platforms → Polished**. Switch back to **Original** at any time, including on an upper floor. The setting starts on Original each session. Honey Bank keeps its dedicated art in both modes.

The [Graphics menu](Graphics.png) and [full campaign view](Campaign.png) were captured from Unity Play Mode in an isolated seed 65 game. The comparison and gallery use crops of those game cameras. Each pair was captured at one position without moving the player between settings.

## Review

- [Original on the left and polished on the right](Comparison.png) shows the southern bridge, Thornstep, Sporewalk and the wheelwright's court.
- [Material gallery](Platforms.png) shows the following twelve campaign locations in reading order. Coordinates are the overworld chunk, at depth zero.

| Left | Center | Right |
| --- | --- | --- |
| Headgate (7, 9) | Salt shelf (15, 13) | Waystation (19, 13) |
| Loamyard (6, 2) | Skycup (3, 2) | Firebreak (18, 15) |
| Causeway (18, 2) | Willowbank (8, 6) | Sprayfall (3, 1) |
| Wheelwright (10, 2) | Meadow (9, 1) | Harvest (8, 1) |

[Watch the crossing](Crossing.mp4) in chunk (8, 7). The player starts on the west stair at (39, 20), climbs and crosses at row 18, descends to (47, 20), then walks north under the span at column 43. The lift, lower road, cutaway, camera and turn updates are the campaign's own.

## Art and ownership

The [source sheets and prompts](../../../../ArtSource/Live16x24/RaisedPlatforms/Prompts.md) are separate from the original tiles. The [packer](../../../../Tools/Live16x24/RaisedPlatforms/pack.cjs) registers twelve materials and four sets of stair treads. The [preview renderer](../../../../Assets/Scripts/Presentation/Rendering/ArchwayArt.PlatformPreview.cs) builds the selected zone's sprites at 32 pixels per unit with the original world bounds. It leaves the layout, occupants, doors, loot, awning states and save data under their existing owners.

[Tests](../../../../Assets/Tests/EditMode/Presentation/Rendering/RaisedPlatformPreviewTests.cs) cover the twelve reusable shapes, both orientations, four biome families, real campaign sites and a return to Original after saving on the bridge.

## Verification notes

Across the broad run and the final focused rerun, 409 of 420 distinct Edit Mode cases passed, including all ten preview cases. A separate run in a copy with this change removed reproduced all 11 failures with the same test names and assertion messages. Nine concern acid and hazard markers in FlatPixelCausewayUpperTests, one concerns the seed 65 Gleanbank stair count, and one concerns the background height of the main pause menu after leaving Graphics. Those existing issues are unchanged.

The 40 paired campaign captures covered the following chunks in seed 65. The Play Mode walkthrough exercised both walking levels on the southern bridge. Other sites received a visual comparison, with interaction coverage from the Edit Mode suites.

| Chunk | Player cell | Chunk | Player cell |
| --- | --- | --- | --- |
| (8, 7) | (39, 20) | (8, 6) | (28, 15) |
| (2, 2) | (39, 6) | (3, 2) | (44, 16) |
| (8, 2) | (46, 16) | (10, 2) | (32, 5) |
| (7, 4) | (61, 20) | (9, 1) | (45, 21) |
| (10, 1) | (44, 11) | (12, 1) | (7, 14) |
| (7, 9) | (52, 19) | (8, 1) | (54, 23) |
| (8, 0) | (60, 14) | (7, 1) | (60, 9) |
| (17, 1) | (8, 9) | (18, 1) | (39, 10) |
| (17, 0) | (21, 6) | (7, 3) | (21, 12) |
| (6, 2) | (47, 16) | (3, 1) | (26, 13) |
| (15, 13) | (30, 16) | (19, 13) | (41, 8) |
| (0, 14) | (43, 19) | (19, 12) | (25, 17) |
| (18, 15) | (40, 18) | (7, 2) | (15, 6) |
| (9, 2) | (50, 16) | (8, 9) | (35, 15) |
| (9, 0) | (46, 7) | (10, 0) | (10, 8) |
| (11, 0) | (42, 11) | (11, 1) | (11, 23) |
| (12, 0) | (46, 10) | (18, 2) | (33, 15) |
| (18, 3) | (40, 10) | (17, 2) | (40, 8) |
| (18, 13) | (15, 20) | (2, 15) | (44, 18) |
| (0, 3) | (23, 15) | (5, 4) | (38, 23) |
