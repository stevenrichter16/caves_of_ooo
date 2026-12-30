# Two Magpie actions after one wait

[Game speed](Double.mp4) · [Twelve samples at 1×](Double.png) · [Message order](DoubleEvents.csv) · [Action IDs](DoubleRolls.csv)

One wait advances the clock by 20 ticks. **Two Magpie actions resolve in one displayed frame.** The traveler loses 3 HP to three hand rolls. The game shows a single bill strike.

| Tick | What happened | Sample |
| --- | --- | --- |
| 3610 | The traveler punches east. Two hands take 2 and 1 HP from the bird, leaving 3. | 12–13 |
| 3620 | The traveler waits. Magpie’s first hand takes 1 HP and stuns the traveler. Its second hand takes another 1. | 40–41 |
| 3630 | Stun prevents the traveler from acting. Magpie gets another turn. Its left hand rolls 20 and deals 1 more damage. | 41 |
| 3640 | The wait finishes. Traveler HP has gone from 40 to 37. | 41 |

Sample 41 is Unity frame 208. The held contact gives way to `Wild strike 19 0`. The renderer submits 17 consecutive strike samples in five phases. The ordinary bird returns on sample 58, 308.9 ms later. The visible 2 over the bird belongs to the opening punch.

The [frame clock](DoubleClock.csv) and [drawings](Double-drawings.csv) identify each sample. The strip shows 12, 13, 29, 40, 41, 44, 47, 50, 54, 57, 58 and 87. [Source](Double.csv) records the build, camera and hashes. The [roll history](Double-traces.csv) separates all five rolls and their three action IDs.
