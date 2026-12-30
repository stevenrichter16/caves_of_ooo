# Batch A save and reload checks

At normal zoom, the correct animal should return at rest after a load. A second bite or swipe would misrepresent the previous turn.

**50 version 9 loads** across 10 isolated checkpoints and 2,462 consecutive display samples. No strike, damage, combat sound or wildlife cue replayed. Each hold lasted 524.187–525.589 ms. The first frame after each load and every held frame showed the expected native texture and crop. Every sampled animal had its neutral transform and no temporary pose.

[Saved turns](Saves.csv) · [Loads and resaves](Loads.csv) · [Additional attempts](Other.csv) · [Compact records](Evidence.json.gz) · [Offline checker](recheck.py) · [Digests](SHA256.txt)

## Checkpoints

The baseline was `ABaseSThree` at `92f30a11b678bcba8308e08b616c8778de9a5fc4`. The candidate was `AR4` at `656bd1f33dbcea8413dd48c62b5934f4754f149f`. Each source was loaded once locally. Two fresh players then imported it, one on each build. Each saved a new copy and loaded that copy. Both started in private sessions with seed 65, tick 3610, the unarmed traveler one cell west and a 1280 × 800 view at normal zoom.

| Animal | Origin | Before tick / traveler HP / animal HP | Candidate tick / traveler HP / animal HP |
| --- | --- | --- | --- |
| W01 ReedbackGrazer | resident | 3630 / 40 / 10 | 3630 / 40 / 10 |
| W02 Furrowstalker | resident | 3620 / 40 / 12 | 3620 / 36 / 12 |
| W03 GinFrog | resident | 3630 / 40 / 4 | 3630 / 40 / 4 |
| W04 Riverwarden | resident | 3640 / 27 / 55 | 3640 / 14 / 55 |
| W05 PrickleBrowGecko | placed | 3630 / 40 / 3 | 3630 / 38 / 6 |

The grazer moved one cell east during two waits. The Furrowstalker and Riverwarden acted while the traveler waited. The frog and gecko tests used a controller input to provoke a response. The candidate displayed the attack sheet at 4 of five checkpoints. Each session rolled its own combat outcomes. Compare each saved state with its own loads. A zero loss of HP alone cannot distinguish a miss from a blocked blow.

The load count excludes setup resets and 3 lethal attempts before the chosen saves. One additional sequence ended before a save. [Other.csv](Other.csv) records any excluded source runs, including retries in separate numbered series. AR4 pond series 1 ended before a save. After a lethal setup attempt, the second attempt recorded two frog attacks across ticks 3620 and 3630. The input failed the ready check at 3630. No slot was written and there is no settled animal HP for this attempt. The row stays in Other.csv. The comparison uses the fresh second series.

## What was checked

- The private verifier checked both slot digests, session and player markers, gzip integrity and metadata. It compared the complete sampled state before and after each save or load, including HP, energy, cell, facing, effects, goals and target references. The traveler regained input and both tiles belonged to their original actors. Each held frame retained the same tick and HP.
- Run `python3 recheck.py` here with Python 3.9 or later. It verifies the package digests, reads the anonymized event and frame records, checks the save and resave links and rebuilds the three tables. Event frames are relative to each run. Sample time is in microseconds from the first displayed frame after loading.
- The offline check covers the exported records. It cannot reopen private slots, replay Unity, validate unseen state or establish identical future random rolls. The hashes link checks on the same checkpoint. Serialized bytes can change on resave. Save contents, engine handles and personal paths stay private.
