# A jaw survives the water

[Before the fix](Before.mp4) · [After the fix](After.mp4) · [Watch the step](Step.png) · [Other nine attempts](Other.mp4) · [Read the original diagnosis](First.md)

At normal zoom, the broad jaw and eye should still belong to the animal the traveler escaped. In the old film a single letter takes their place. In the new film the blue head follows the traveler across the same stretch of water. Watch the cell to the traveler’s right at the moment of escape.

Both films are real player sessions in 2.1.0 on seed 64, starting at tick 3610. The traveler spends turns beside a resident. The rolls are independent. [Keyframes](Step.csv) follow the actor, including the camera change on death. The sheet enlarges the recorded pixels twice. It compares events, so successive columns need not be equally spaced in time.

| Moment | AR4 · `656bd1f33` | AR5 · `0f433d7c3` |
| --- | --- | --- |
| Seize | At sample 76 the hit takes 14 HP. | At sample 63 the hit takes 36 HP. |
| Escape at tick 3650 | At 100 the animal moves from (71,13) to (70,13). It turns into a letter while still visible and moving. | At 91 the same step begins. The tinted animal remains visible. Both steps start with a 16 px offset. |
| The next turn | At 125 the animal takes another 19 HP. The letter persists through a second grip, another escape and a second step. | At 116 the animal takes the remaining 4 HP. The jaw appears on that frame, withdraws and gives way to the same animal. The view shifts on death. |
| Submitted tiles | 133 glyphs in 233 samples, including 32 during the second grip. | No glyphs in 161 samples, including 16 attack drawings. |

The [full sample record](Frames.csv) covers the original control, the defect and ten corrected takes. In those ten, all 1,820 samples show the right owner, with 1,647 native body submissions and 173 follow-through submissions. Three takes cross wet ground after release. In the [other film](Other.csv) see take 4 at 9.758 s for lethal contact and 9 at 26.970 s for a miss after release. None reproduces the second live grip on wet ground. That specific sequence still needs a test. There is no observed frame with simultaneous grip and independent follow-through. The control never makes this wet step.

## Scope of the correction

A valid WetEffect can own the blue tint even after the water coat is gone. AR5 recognizes this case for the canonical Riverwarden and asks for a repaint on drying. The status color stays visible. The focused fixtures cover movement, removal of the coat before drying, loss of wet status, an unrelated blue effect and the old variant. No save data or damage rules changed.

[Before events](BeforeEvents.csv) · [After events](AfterEvents.csv) · [Other rolls](OtherRolls.csv) · [Save record](Loads.csv)

The save retest uses the separate resident in 2.7.2 on seed 65. Two local loads, four loads after relaunch and four across builds preserve the respective state and native body. There is no repeated attack in 554 samples. Three control loads and 168 samples also appear in the [five-animal study](../Checks/Saves/README.md). Together these give **57 distinct loads and 2,848 samples**. The retest does not establish persistence in the middle of a wet escape.

[Return to the field](../Field/README.md) · [Batch report](../README.md)
