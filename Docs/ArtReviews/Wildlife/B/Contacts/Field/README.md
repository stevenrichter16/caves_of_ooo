# Five encounters after a player input

[Before](Before.mp4) · [After](After.mp4) · [Paired at quarter speed](Paired.mp4) · [1× keyframes](Turns.png) · [3× inspection](Turns-close.png)

Watch who acts after the traveler waits or swings. A short marker under the target can belong to the player’s missed punch even as the animal lands its own blow.

The standalone game used world 65, tick 3610 and a 1× camera at 1280 × 800. The recorder brought the traveler to the test cell, then queued the indicated controls through the game input path. Hound, bird and spider are generated residents. The Grove moth and bat were placed for repeatable encounters. These tests cover combat and its display after setup. They do not measure natural spawn rates or pursuit from a distant tile.

| Animal | Zone and animal cell | Input | Control HP loss | BR9 HP loss | What to look for in BR9 |
| --- | --- | --- | ---: | ---: | --- |
| Brittle Hound | 7.18.0 (34,13) | Wait | 15 | 0 | Both hands miss. The muzzle folds back with a gap. |
| Sima Steward | 2.7.2 (48,4) | Force attack east | 2 | 10 | The punch misses. The resident strikes west before the first marker clears. |
| Grove moth | 6.5.0 (38,9) | Force attack east, then wait | 2 | 0 | The punch misses. The moth reaches the body but armor stops it. |
| Cave Bat | 2.3.0 (20,8) | Wait | 1 | 1 | One bite misses. The other hits the arm. The pair reads as one attack. |
| Giant Spider | 8.11.0 (74,13) | Wait | 3 | 9 | The fangs do 4 and 1 at tick 3619. Poison adds 4 at 3620. The floating numbers alone cannot account for it all. |

Each input cost ten ticks. Combat rolls are independent between takes. In the first three BR9 moth attempts the traveler killed, stunned or injured the moth before the required counter. Attempt four yielded an actual return strike. The save test has its own independent rolls. For equal decisions use the [controlled playback](../Comparison.mp4).

The [control](Before.csv) contains 452 consecutive frames across the five scenes. [BR9](After.csv) contains 399. Each segment uses its actual game clock. All 851 source frames were hashed as continuous streams per scene and every encoded presentation timestamp matched the [first clock](BeforeClock.csv) or [second clock](AfterClock.csv). Readback changes pacing. These are visual recordings. Quarter-speed panels sample the last displayed frame with the attack aligned to zero. See the [pairing table](Paired.csv), [control events](BeforeEvents.csv) and [BR9 events](AfterEvents.csv).

All five [attacks](Actions.csv) submitted each phase. The [105 active samples](Contacts.csv) include [seven tiny transform differences](Failures.csv) on the moth, starting at local sample 55. The [pixel investigation](Mark/README.md) distinguishes a numerical difference from a visible shift. The earlier [resident and stacked readout study](../Studies/Readouts/README.md) documents the larger marker, poison and a counter obscured by the player’s own pose.
