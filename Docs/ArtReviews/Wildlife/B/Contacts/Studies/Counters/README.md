# Two spider bites in one frame

[Real-time gameplay](Exchanges.mp4) · [1× crops](AtScale.png) · [4× details](Details.png) · [Event order](Events.csv) · [Resolver controls](Controls.csv)

In the film the spider appears at 0.000 and 1.087 s, the steward at 2.145 and 3.196 s, the moth at 4.271 s. Silent, 1280×800. All 468 presentation timestamps checked against the recorded Unity clock within each take.

## What reads at normal zoom

In this informed review I see one lunge and one recoil in each spider take. In [BR6 frame 217](Frame217.png), only **3** floats above the traveler. The side log accounts for the full loss. [BR7 frame 209](Frame209.png) shows **1** and **4** around the paralysis label. The steward's bill reaches the traveler, but a gray dash covers the bird's face through contact. The BR3 moth appears to pull short.

## What resolved

One wait at tick 3610 gave the resident spider two turns. Paralysis skipped the traveler's action at 3620. The player had control again at 3630. In each take both bites resolved on the same Unity frame.

| Tick | BR6 · 3855ebfc5 | BR7 · 143423cd2 |
| --- | --- | --- |
| 3619 | Fangs 3, HP 37 | Fangs 1, HP 39 |
| 3620 | Poison 2, HP 35 | No loss |
| 3628 | Fangs 3, HP 32 | Fangs 4, HP 35 |

BR6 had two natural impacts totaling 6 and three damage events totaling 8. Sum only `playerHPLoss` for HP accounting. Poison keeps its inflictor. The second attack replaces the first pose before rendering. Only the final outcome drives the spider drawing. The two takes each play cels 0–4 once and return to base after 325.0 and 308.6 ms. BR6 filled its three readout slots with 3, Poisoned and Paralyzed. Later values could only be read in the log.

**Steward.** The player's fist missed. The bird hit back that frame. The 16×4 fist miss marker fills x478–493, y146–149 from top left through extension and clamp. HP falls immediately. The traveler holds Attack for at least 60 ms before Hurt can start.

| Take | HP lost | First Hurt | First clear sample |
| --- | ---: | ---: | ---: |
| BR3 · 937dd7700 | 2 | 75.0 ms | 150.0 ms |
| BR6 | 6 | 66.4 ms | 166.3 ms |
| BR7 | 1 | 66.6 ms | 158.3 ms |

**Moth.** BR3 paid-check-1 was a staged Grove moth. The fist missed 433.2 ms earlier. The moth then reached armor without penetrating. HP stayed 40, with no Hurt. Cels 5 and 6 incorrectly showed a miss. BR7 emits contact after the miss and full parry exits. A westward armor stop should show 0 then 2, skipping the clamp. A later damage event must match action, owner, target and frame. In [two BR7 retries](Moth.png) the player killed the moth or left it at 1 HP. It retreated five cells in the second. Neither take showed a false strike in 303 samples. The third BR7 challenge returned a damaging hit for 1 HP. This verifies a hit, leaving the paid armor stop open.

## Controls and limits

BR7's 21 staged exchanges covered 1,932 samples. All 14 damaging actions opened on 0 with Hurt and all seven natural misses on 5 without Hurt. All returned to base. Hound 06E jumped from 41.7 to 108.4 ms, skipping cel 1 despite two real impacts. The resident hound and staged bat also missed in paid play, even though `misses` was zero. That field counts a separate wildlife event.

Seed 65, Flat16x24 at 1×. West toward the traveler. Spider at Overworld.8.11.0 (74,13), steward at 2.7.2 (48,4), moth in rain at 6.5.0 (38,9). Setup travel was staged. In Events.csv, zero is the creature attack. Display rows record transitions and selected samples. Raw RGB hashes and combat messages checked. The player logged thread and ComputeBuffer cleanup warnings at shutdown. Recording prevents a clean performance comparison. Audio playback and a BR7 paid armor stop remain unverified.

**Retest.** Move the fist miss cue off the striking bird while keeping its recipient clear. Test consecutive hit then miss and miss then hit on one frame. The latest attack currently wins. Preserve turn costs and the complete log.

Code reviewed at `143423cd2` includes `CombatSystem.cs` lines 351–386 and 1401–1419, `EnvironmentSpriteRenderer.WildlifeStrikes.cs` lines 33–70 and 260–265, `AnimatedEntityRenderer.FlatPixel.cs` lines 384–409 and `AsciiFxRenderer.cs` lines 456–491.

The script names in this review refer to private studies. The shipped candidate is reproducible from the wildlife generators in the pilot branch.
