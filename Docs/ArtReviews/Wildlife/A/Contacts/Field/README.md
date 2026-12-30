# When the animals choose to act

[Before](Before.mp4) · [After](After.mp4) · [Event-aligned replay at quarter speed](Paired.mp4) · [Native crops](Native.png) · [Compare starts and outcomes](Pairs.csv)

Each take starts in a private Unity session at tick 3610, in the 1280 × 800 Flat16x24 view, zoom 1 and orthographic size 21.25. The main film uses world 65. The traveler starts one cell west of the animal. Four animals are residents and the gecko is placed. The controls send real Input System events for the wait key and, where needed, a controller strike to the east. There is no forced idle or attack in these takes. Locations and controls are set up for study. The actions consume turns. Rolls, decisions, turn counts and outcomes can differ.

The original player is `92f30a11b`. The main comparison is AR4 `656bd1f33`. The [wet pursuit](../Water/README.md) is a separate AR5 correction. The clips keep the original presentation timestamps within a shot and remove zone loading between shots. The synchronized replay aligns the first animal attack, or the first wait for the grazer. It holds recorded frames without blending. Use the full-screen films for the field of view, action log and status cues.

| After film | Setup and what happened |
| --- | --- |
| 0.000 s · Reedback Grazer | In 11.8.0 the traveler waits twice at (62,16). The animal steps east. Neither session shows an attack or damage. The controlled shove is a resolver study. |
| 1.591 s · Furrowstalker | In 12.6.0 the hunter at (55,4) attacks of its own accord. It misses in the first build. In the second it hits for 4 and shows the pounce for 15 samples, starting on the event. |
| 3.054 s · Gin Frog | The traveler at (21,14) challenges the resident in 17.0.0. Armor stops both replies. The hand reaches the coat, the wrist starts to fold early and the frog returns to its frontal pose. |
| 4.962 s · Riverwarden | In 2.7.2 the resident at (22,14) seizes for 18 in the first run. The second session gives an ordinary bite for 24. The animal releases to its original body at the first displayed sample after 308 ms. |
| 7.279 s · Pricklebrow Gecko | In 2.3.0 the traveler at (41,11) hits and stuns the gecko. It misses two opportunities, recovers and hits armor. **The diving Sky-Sari deals all 30 damage.** Both attacks arrive on the same displayed frame. The gecko alone dealt 2 in the earlier film. |

## Cases that change the reading

[Original attempts](BeforeChallenge.mp4) · [Later attempts](AfterChallenge.mp4) · [After events](AfterChallengeEvents.csv) · [All attack owners](Acts.csv)

The films keep the challenges that ended before an answer and those where another pose won the same frame. The first four earlier frog approaches include three kills and one unanswered challenge. In the first later approach, six inputs pass without a reply. The second produced the main film's contact. An earlier challenge removed the gecko. In the first four later gecko counters, the player's existing melee contact or the wounded animal's pose still occupies the body. The third counter does 2 damage even though the gecko cannot show a fresh bite. A fifth misses as the Sky-Sari kills the traveler. The sixth is the main comparison. This is a real continuity problem in quick exchanges. Showing an old strike after the wound clears would also give a false time of impact.

[Original water routes](BeforeWater.mp4) · [AR4 water routes](AfterWater.mp4) · [Event order](AfterWaterEvents.csv) · [Frame ownership](AfterWaterClock.csv)

The first two routes begin at the same 2.7.2 position. In the first AR4 take two misses precede damage for 26 and 14. In the next a miss precedes 30 damage, Seize and Strain. The last two routes start at (70,13) in 2.1.0 on seed 64. In the first of those, a 24-point Seize leaves 16 HP. Drowning deals 4 and a separate bite deals 12 on the same displayed frame. In the last, the traveler escapes twice. AR4 loses the actual body during pursuit. [The correction](../Water/Step.png) was tested with fresh rolls. Across the recorded actions, no submitted contact sheet overlaps an unbroken grip in the same sample.

## Reading the records

The index next to each movie lists shots, exact inputs, seeds, starts, outcomes and frame offsets. Its matching Clock table identifies each displayed sprite, sampled tick, HP and time. Events orders the actual callbacks, and Rolls groups each combat action by origin. A shift on the clock can cover multiple simulation events. `otherSubjectLoss` covers non-melee damage from that actor such as drowning. `otherActorsLoss` covers a separate attacker. The attack-level [ledger](Acts.csv) counts samples up until the next attack. A blank attack sample can indicate an occupied body or grip. It is never evidence of a miss by itself.

[Return to the review](../README.md)
