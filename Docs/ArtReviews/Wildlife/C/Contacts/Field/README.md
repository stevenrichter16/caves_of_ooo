# C · Five encounters after player input

[Before at game speed](Before.mp4) · [Candidate at game speed](After.mp4) · [Quarter speed](Paired.mp4) · [Native crops](Turns.png) · [3× inspection](Turns-close.png)

At ordinary zoom, follow the part that reaches toward the traveler. Watch for the earlier punch, a nearby bird and any wound that outlasts contact. These are informed observations. The artwork remains under review.

| Subject | Before | Candidate | What to look for |
| --- | --- | --- | --- |
| W11 Viper | 0.176 s · Miss | 0.208 s · Miss | The short neck dip stops just clear of the glove. The head lifts over the coil and the traveler holds position. |
| W12 Sari Snake | 3.017 s · 2 melee + 1 bleed | 3.067 s · 1 melee + 16 Sky Sari | The snake reaches the hood from the upper right. The visible 1 belongs to its bite. Sky Sari also deals 16 on that frame. |
| W13 Scorpion | 4.092 s · Miss | 4.092 s · 3 melee + 3 poison | The hook drops in front of the claws and rises. The traveler then doubles over. The sting and poison both resolve on the attack frame. |
| W14 Magpie | 6.442 s · 2 melee | 6.475 s · 2 melee | Both punches stun the bird. Its cyan body returns to normal color before the bill strikes. The new counter is critical and takes the same 2 HP. |
| W15 Reedfrog | 7.908 s · 2 melee | 7.941 s · Armor stop | The punch misses in both runs. The frog opens its mouth against the withdrawing glove. Armor stops the return blow in the candidate. |

Times mark the animal’s first attack in each film. Damage figures give HP lost by the traveler. World 65 starts at tick 3610 in a fresh standalone Unity player per scene. The recorder sets the entry and tick, then queues normal controls. The first three animals approach or strike on waits. The traveler tries a punch east in the final two scenes and waits for a reply. The Sari Snake appears on entry and moves from (43,7) to (40,10). The other four animals are generated residents.

Combat rolls are independent. 5 of 5 pairs have the same [input sequence](Match.csv). [Before](Before.csv) and [candidate](After.csv) list the zones, cells, camera, control times, health and separate damage sources.

## Other observations

- The [matched Magpie detail](Magpie.md) shows the same four inputs and two lost turns on both sides. The control becomes a cyan b. The candidate keeps its body and returns to ordinary color 49.915 ms after the removal message. The [floating text](Label.png) remains until the first frame after the counter starts in both films.
- The [openings table](Openings.csv) records the controls and encounters without a reply. Reedfrog starts at 5 HP. Losing even 1 HP puts it below its 90% flee threshold. After [two waits](Waits.png), both animals move without attacking. Their routes vary. The [source rows](Waits.csv) show Magpie and Reedfrog, each with control above candidate.
- The [other attacks](Alternate.csv) appear in [table order](Other-attacks.png) with [sample times](Other-attacks.csv). Column two marks the attack. Held contact remains on screen during the logged attack in paid-billfight, paid-billfight-3, paid-billfight-4, paid-billfight-5, paid-billfight-8, paid-billfight-11. No strike drawing appears. A wounded body remains in place of a strike drawing in paid-billfight-7.
- In [one additional wait](Double.md), two Magpie actions resolve on one screen frame after the traveler is stunned. The [full take](Double.mp4) shows a single bill strike.
- [Earlier runs](Prior.md) show interrupted attacks and a cyan cue that outlasted stun.

## Checking the footage

5 of 5 candidate encounters submitted the new drawing on the attack frame. 5 of 5 sampled all five timing intervals. In 5 takes an ordinary drawing returned after 308.5–316.7 ms. [Notes](Notes.csv) records the remaining differences.

The [timing table](Actions.csv) measures the delay from the last queued input. [Individual rolls](Traces.csv) retain the order of each strike within one action. Direct loss excludes subsequent effects. The [drawing table](Contacts.csv) includes 97 active candidate samples. The native crops show what remains visible around the pack.

Control builds `706c8a3c6`, `98f77bee1`. Candidate builds `5e65468bc`. The [source checks](Sources.csv) compare generated and entry rosters. The silent 1280 × 800 films keep every submitted frame within each shot. All shots retained the 1× camera. Source RGB hashes and all 534 + 546 decoded timestamps matched. Each Unity time rounds to 1/60,000 second. The last frame holds for one median sample interval per take. Readback affects pacing. [Verification](Verified.csv) records the checks.

The [paired replay](Paired.csv) samples the latest recorded frame every 1/120 second and plays at 30 fps. Zero marks the animal’s attack. [Playback checks](Replay-check.csv) compare decoded luminance in the 1× and 6× crops across all 360 frames. The [nine samples per shot](Turns.csv) alternate before and candidate rows. The last column shows recovery.

| Window | Frame and timestamp | Input and log | Rolls |
| --- | --- | --- | --- |
| Before | [Clock](BeforeClock.csv) | [Events](BeforeEvents.csv) | [Actions](BeforeRolls.csv) |
| Candidate | [Clock](AfterClock.csv) | [Events](AfterEvents.csv) | [Actions](AfterRolls.csv) |
