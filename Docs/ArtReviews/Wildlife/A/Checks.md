# Wildlife A · Player checks

[Full gameplay](After.mp4) · [Recorded changes](Studies/Fourteen/Changes.mp4) · [A13 control](Studies/Thirteen/Checks.md) · [Save samples](Studies/Fourteen/Contract/SaveChecks.csv)

## Build and filming

The original game is `c2bdd13ec`. The latest candidate is `e9de244d3` on `art/wildlife-pilot`. A13 used the same code as the candidate and A11 artwork. The A14 drawing changes affect four textures only. All players ran independently of the user's normal saves and checkout. The game was Unity 6000.3.4f1 on Apple M5 with Metal at quality 5 and Flat16x24.

All main shots are in the standalone game at 1280×800, zoom 1, seed 65 and tick 3610. The staged animal starts facing south and stands three cells east of the traveler. The table lists cell coordinates. The field and marsh actors use their regional sheets. The marsh frog is on the bank. The Riverwarden is in the water.

| Slot | Zone | Traveler | Animal | Sheet |
| --- | --- | --- | --- | --- |
| W01 | 11.3.0 | 23,14 | 26,14 | ReedbackGrazer-Field |
| W02 | 11.3.0 | 14,12 | 17,12 | Furrowstalker |
| W03 | 16.8.0 | 33,6 | 36,6 | GinFrog-Marsh |
| W04 | 16.8.0 | 29,6 | 32,6 | Riverwarden |
| W05 | 2.3.0 | 39,11 | 42,11 | PrickleBrowGecko |

The `WildlifeStudy` selector cycles all ten gestures. Each body presents 360 consecutive poses. The films follow the submitted step clock at 12 Hz. Tick, cell and zone version stayed fixed, all 1,800 sheet selections matched and all selectors cleared. On this player the final drawing reverted to the standing tile on all five. The original player’s last receipts still name step 359. The filming rig captures ordered drawings. Use separate unrecorded runs to measure GPU and input performance.

## Actual food and targets

[Corrected trial](Studies/Fourteen/Crop/Evidence.md) · [Earlier recording and rejected setup](Studies/Thirteen/Field/Evidence.md)

A staged animal with food nearby still uses its normal AI and paid waits. First we verified a whole forced idle with no transfer. We repeated the test with the selector off.

- Both A14 grazers at (27,14) left the reserve at (25,14) standing and harvested the row at (28,14) on the second paid wait. The earlier test placed a ripe row over another crop, invoking a fallback drawing. The correction moved the staging one cell west.
- Both roadside hunters at (23,12) left the meat and tracked a Magpie. Those attempts failed as feeding tests. On repeating at (36,10) and (43,13), the two forced and two ordinary trials all showed the food response twice and consumed only the meal on the third paid turn. The actor's idle did not consume anything by itself.

## Old saves and assets

All ten original animals retained their canonical saved state after the old file was read, held during an idle, saved again, reopened and observed again. Five matched the original bytes immediately. The other five initialized a natural weapon on first load. The original player's own load produced the identical change. Ten actors showed and released an ordinary action after reload. The [table](Studies/Fourteen/Contract/SaveChecks.csv) contains test results with the original and loaded sizes. It excludes save data and internal entity identifiers.

[Regenerating the sheets](Studies/Fourteen/Contract/Import.txt) confirmed all 40 textures and the 150-gesture manifest. Across the cast, 9,000 regular and 360 compact slices were checked. All animation endpoints returned to the corresponding rest. The [independent check](Studies/Fourteen/Contract/Technical.md) also checked the spacing of every pair of compact gecko poses. It caught all 15 deliberate pixel errors in the [negative tests](Studies/Fourteen/Contract/failures.txt). Older sheet edges and the artistic judgments remain separate questions.

## Automated checks

The A13 wide suite passed 2,616 of 2,620 Edit Mode cases. One was skipped and three were inconclusive. The runtime allocation counter missed a known allocation. On the A14 drawing changes, 784 of 785 focused tests passed and the same allocation control skipped. No test failed. A separate run on the final art used a Unity profiler event counter and warmed paths. All 114 checks passed. These observations cover the test cases. They do not establish a frame rate.

## Remaining camera checks

The [seventeen focused views and seven crowd shots](Studies/Fourteen/README.md) ran on the new player. The four alternate sheets, bank, ordinary idle intervals, moving neighbors, wound, owner visibility, map return and timing are tracked separately as the cameras finish. These rows remain in progress.
