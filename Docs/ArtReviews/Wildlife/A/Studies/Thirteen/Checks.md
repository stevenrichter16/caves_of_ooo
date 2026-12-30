# A13 · Replaying the older art on the shared renderer

The 1280×800 Unity player used seed 65, 16×24 world cells, 16 pixels per unit and a one-to-one screen scale. The [matched film](Comparison.mp4) uses the same five stations and populations as the original. Each staged actor held the cell three places east of the traveler through 360 submitted drawings at tick 3610. Each selector cleared. The [unlabeled lineup](Sheets/Unlabelled.png), [silhouettes](Sheets/Profiles.png) and [comparison](Sheets/Comparison.png) come from these takes.

- All 1,800 hero poses, four 360-pose alternate sets, 17 focused sequences, seven crowded sequences and five twilight sequences were complete. The earlier A11 grazer crowd gap did not recur. Each short sequence ran 72 poses.
- The [visibility test](Sheets/Return.png) advanced each staged actor to step 89. Repainting kept the step. Hiding produced no active pose. The next visible selection began at 72 after one grace step. Removing the selector released the drawing at the same tick. A Sima Steward occupied the replacement cell in all five cases.
- Ten original actors survived the control and candidate save rounds. Five actors acquired natural weapons on loading, with identical changes on the original control. No further changes occurred during the idle or on the next save and reload. Only [the comparison table](SaveChecks.csv) is included.
- The first bank player stopped responding after the map transition and before a frame was recorded. A sample caught the rendering thread waiting. The cause is undetermined. Exclude that run and the queued restart. Carry all six bank gestures, ordinary intervals, approaches and timing to the next player.
- The [movement critique](Motion/Critique.md) concerns the identical art recorded for A11. Timing a sequence of captured poses at 12 Hz says nothing about display frame time. The separate performance checks belong to [the current build](../../Checks.md).

The numbering jumps from A11 because an interrupted retake was parked on the earlier batch change. It contributes no frames or measurements.
