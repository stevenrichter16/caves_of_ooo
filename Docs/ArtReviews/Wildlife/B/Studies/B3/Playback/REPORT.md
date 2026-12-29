# B3 wildlife verification

**Two rendering faults resolved in captured play. One visual concern remains.** B2 `73434454c` and B3 `163efb2f9` were compared at ordinary zoom. These are informed technical and visual checks. The user retains creative approval.

## W08 · Windfall feeding

[Matched feeding frames](Feeding.png) · [Timing data](feeding.csv) · [Source samples](feeding-samples.csv)

A staged fresh starapple at (41,9) in Overworld.6.5.0 triggered real feeding by the moth at (40,9). Two Wait inputs took the clock from 27610 to 27630. Both B3 routes logged one sip, no movement and an edible apple. The following changes occurred while the tick held at 27630, before the study's explicit repaint.

| Route | B2 at the end | B3 recovery after first observed Fed | Later motion |
| --- | --- | --- | --- |
| 08n · Unforced | One-shot row 5 and dust still installed | +851 ms, original looping row 4 and static dust | Six substantial wing changes |
| 08s · Forced idle 2 | Same stall | +852 ms, study frame 36 and static dust | Frames 37–42 in sequence |

A substantial change affected at least 20 of the moth's 16×24 pixels by more than 40 levels in any RGB channel between consecutive display samples after +860 ms. Neither B2 run met that threshold. Cleanup removed the study property and retained hover, dust and the same tick. Times are sampled, with the real feeding event occurring between display samples.

## Interaction outline

[Matched poses 17–20](Rim.png) · [Owner and removal](Cleanup.png) · [Display-frame observations](probe.csv) · [RGB counts](rim.csv)

The B3 probe compared the active cue's sprite with the submitted tile at the same cell on each display frame after the first sample. Across the five cases below, **zero mismatches** occurred in 355 transitions and 3,179 held frames. No cue went missing. The full 25-shot set had 15 in-range cases with zero mismatches in 1,065 transitions and 9,551 holds. All 7,072 observed frames across the ten out-of-range cases correctly lacked a cue at the subject.

| Clip | Action | B2 current edge observed | B3 current edge observed |
| --- | --- | --- | --- |
| 08ce | Courtship Spiral | 0 / 2,892 | 2,892 / 2,892 |
| 08le | Falling Leaf | 0 / 1,612 | 1,612 / 1,612 |
| 09me | Midge Catch | 84 / 2,136 | 2,136 / 2,136 |
| 06sw | Scorpion sidestep | 0 / 1,404 | 1,404 / 1,404 |
| 10ww | Spinning Wheel | 0 / 700 | 696 / 696 |

The first four source strips match byte for byte. The wheel artwork changed too. Each 72-sample capture retains the first displayed frame at each 12 Hz step. I compared transparent pixels where only the current pose predicts an edge under the shader's four-neighbor alpha threshold of 189. A green-minus-red value more than 18 levels above median unobstructed background suggests rim color. Grass and weather can mimic this color. The sprite-identity probe supplies the independent timing check.

All five shots kept the recorded owner, tick and entity version through both loops. Clearing the study restored the base body. Removal cleared both body and rim. The four outline regressions failed against B2 and passed in the B3 focused run, which passed 119 of 119 without skips. Coverage includes all eight sip directions, lost sight, covered fruit, replacement and zone exit.

## W10 · Readability still in progress

[Wheel comparison](Wheel.png) · [Native B3 cycle](B3-10ww-native.png) · [Measurements](wheel.csv)

At three cells, strands cross an open center. Beside the player, the synchronized outline thickens them into a pale canopy over the working legs in poses 15–27. In the same B3 action at tick 3610, the 18×10 region above the body had a median 121 pixels over green level 120 beside the player versus 54 at three cells. The shape remains attached. A later art pass could test more open silk or exclude thin decorative strands from the rim while retaining the creature's interaction cue.

The captures establish appearance and event timing. They do not measure frame pacing. Both B2 and B3 nectar players logged the same thread-finalization and ComputeBuffer cleanup warnings at shutdown.
