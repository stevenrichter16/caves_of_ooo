# Wildlife C contact checks

At normal zoom the animal, impact and any second miss must read separately. This informed technical review uses saved frames, source and EditMode output. Recognition and approval remain separate.

## Mixed contacts

**CR3 left a full-width dash across the traveler when a Magpie or Reedfrog missed with one fist and met armor with the other.** Both inherit two default hands. CR4 covers their four catalog rows. Matching actions retained the same rolls, penetrations and damage.

| Direct cases at 1× | CR2 | CR3 | CR4 | Damage |
| --- | --- | --- | --- | --- |
| Viper 11LM and Scorpion 13LM, 13RM, 13RO | Center 16 | Lower 8 | Lower 8 | 4, 4, 1, 1 |
| Magpie and Reedfrog 14LM, 14RM, 15LM, 15RM | — | Center 16 | Lower 8 | 0, 0, 0, 0 |

[Contact records](Contacts.csv) measure dash width at sample 18, tick 3610. The reader matches regional RGB within two levels per channel at center and 11 pixels below. All eight CR4 marks occupy 8 × 2 pixels below center. Seed 1011 landed twice and appears separately.

Input-driven controls also show a center bar with 1 damage. CBaseS Magpie missed left and hit right on tick 3620. Frame 673 already shows ready tick 3630. **BR9 CaveBat has the same overlap** at frame 180, outside the C change. Ordinary miss particles carry no action ID. Concurrent attackers at one target could share a lane. No misattribution was established here.

## State and cost

- [Nine Viper traces](Bent.csv) matched independent pixel calculations. Horizontal adjustments were zero. CR3 south held (+2, −10) through three impact samples. Compression can include burning. These traces cover poison.
- The strike requires visible, explored owners and adjacent same-level cells. Interrupted ownership cancels it. Hidden corners suppress diagonal reach. Damage must match actor, target, frame, zone and action. Later bleed stays separate.
- The Magpie test passed for native art, cyan stun, removal, counter and a cyan decoy. [Input traces](Daze.csv) show CR0 glyph fallback on frames 220–261. None of the listed CR3 or CR4 Magpie challenges triggered stun. Live Magpie recovery remains unverified.
- [CR4 Reedfrog](Reedfrog.csv) retained cyan after stun ended at frame 228. A 16 × 21 sample centered on (376, 52) contains 79 pixels with blue exceeding red by over 30 through frame 251, versus five at frame 170. The next move began at 252. The tint remained visible for about 416 ms after release.
- [Results](Tests.csv) include the corrected CR1 clock fixture. All 84 CR3 focused cases recur in the broader selection with 1,909 passes and one ignored allocation probe. [The 43 omitted CR2 cases](Coverage.csv) match Reedfrog. CR4 passed 1,913 with the same one ignored and all eight mixed-order tests passing.
- Standard movement exceeded 16.67 ms on 39/40 steps in both CBaseS and CR2. Median and p95 were 24.99 and 33.71 ms versus 24.96 and 33.47 ms. Focus was unrecorded. Focused west trials skip bent reach and initial row preparation. Each Magpie now checks stun during body updates. No CR3 or CR4 timing conclusion follows.

[Builds](Builds.csv) · [Source hashes](Source.csv) · [Input hashes](Inputs.csv) · [Reader](measure.py)

CBaseSight and CR3Sight receipts verify three rendering hashes before and after tracing. The instrumented CombatSystem hashes match. CR4 adds changed files and dependencies. CR2 source was unavailable. Timing and save probes match across CBaseS, CR2, CR3 and CR4 after revision substitution. Candidate reloads require separate evidence. With the private measurement root in `LAB`, Pillow and zstd, run `python3 -B measure.py CR4` to regenerate the tables except frozen source hashes.
