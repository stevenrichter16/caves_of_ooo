# Verification · Wildlife B attacks

[Ordinary turns](../Field/README.md) · [Staged actions](Actions.csv) · [Submitted drawings](Contacts.csv) · [Slot transfers](Persistence/Saves.md) · [Test totals](Tests.csv) · [Timing](#frame-times)

The measured build is `706c8a3c6a0cc0163bc45cafabe9f02ab31a03f6` (BR9). The source control is `fed1012d4c776d9c3f9798f773d49a6e82ad37e1` (BR0pad). Earlier D5 is the same runtime. This report distinguishes equal-decision combat, queued player controls and uncaptured timing. Results are specific to these actors and scenes.

## Decisions and visual ownership

The resolver emits a presentation notification after complete parry has been ruled out, before the hit-location and armor checks. This lets a drawing touch and rebound when nothing penetrates. The renderer tracks the visible owner and target. The game still determines energy, damage and turn timing. A single action can include two hands. Drawing count cannot be used to count wounds.

- **Matched controls.** At normal zoom with world 65 and tick 3610, compare the two horizontal hits, the west miss, the second bat habitat and the second moth form. For 21 matched encounters the [receipts](Receipts.csv) agree on 132 ordered records and 147 events. [Normalized traces](Receipts.zip) store equal pairs once. The comparison checks the same equipment, zone, marks, weather, roll, HP, energy, attack count, result and event order. [Playback clocks](TimingOfFilms.zip) belong to these captured segments.
- **Coverage.** The 88 staged actions cover five species × eight directions × two outcomes, six additional habitat controls and two armor stops. The game displayed 8,096 sampled frames including 1,583 active strike submissions. Every action showed its opening. No submitted sample disagreed with its expected cell or transform. No modeled miss overlapped the body, and no modeled withdrawal touched a second time. Two recordings skipped a timing window. See the repeats below.
- **Clock.** The normal windows start at 0, 60, 106, 160 and 222 ms. A damaging hound bite keeps pressure through 116 ms. The strike is over at 300 ms. A stopped blow uses the withdrawal drawing in the pressure window. An observer can see the return only on the next frame the game actually submits. [Directional samples](DirectionClock.csv) refer to zero-based source frames at the screen times shown. The unit of tick60000 is 1/60,000 s.
- **Armor.** The two [armor cases](../After/Armor.csv) have two valid hand rolls per action. Both fail to penetrate. The initially incorrect single-hand check was corrected against the original logs. The [clock](../After/ArmorClock.csv) and [film](../After/Armor.mp4) retain both directions. No miss indicator, injury or HP loss was expected.
- **Player controls.** Each of the five [field encounters](../Field/Actions.csv) includes an action that spent time in the game. The [seven exact matrix differences](../Field/Mark/README.md) at the end of a moth recovery are still recorded. No visible shift was detected. A walk in another cell predicts the same tiny residual. The precise path between cells is unverified.
- **Visual scope.** Staging deliberately places both actors for the direct actions. Those shots isolate a blow and spend no turn. The [input record](../Field/After.csv) includes a placed bat and moth as well as three generated residents. Neither setup establishes an encounter rate or a human recognition rate.

## Runs kept out of the main count

The first combined north and south sequences shared one traveler between two groups. Labels requested misses in the second half. The actual rolls produced damaging hits and armor stops. The spider met a traveler with one HP and ended each run. [Twenty excluded records](Excluded.csv) preserve the mismatch and the energy change. The released grid uses fresh processes for each group. Always verify the returned outcome irrespective of the route name.

The [north peck](Repeat/First.png) skipped the pressure window during a 66.6 ms interval. The [five-action repeat](Repeat/Repeat.png) showed all five phases on every subject. The [second receipt](Repeat/Actions.csv) and [active samples](Repeat/Contacts.csv) retain the 24 submitted peck frames. For this and the following horizontal strips, the columns are the frame before the trigger, onset, and samples near 58, 85, 105, 137, 180, 240 and 352 ms.

The [southwest bat](Southwest/First.png) skipped the first recoil window across a 100.6 ms gap. In the [first repeat](Southwest/Second.png) a much larger interval jumped from the opening to +508 ms. See the [second actions](Southwest/Actions.csv) and [second active samples](Southwest/Contacts.csv). These gaps occurred during full RGB readback. They cannot stand in for the frame costs below.

The [third southwest run](Southwest/Third/RealTime.mp4) recorded the [full five poses](Southwest/Third/Actions.csv) on every subject. The bat had 15 active samples. Its longest gap between active frames was 41.67 ms. All samples match the submitted pose and offset. The game submitted a resting body at +308.34 ms. Compare [nine keyframes per animal](Southwest/Third/Poses.png) with the two earlier strips. These repetitions supplement the original set. The main film keeps the original gaps.

## Drawings and imports

The profile generator verified the native assets with `python3 -B Tools/Live16x24/Wildlife/Profiles/render.py --check`. The new 448 × 192 sheet has six rows with 68 authored 32 × 32 attack drawings, including interaction space. Its cells use 16 pixels per world unit. The unused slots after each ten-drawing row have no live poses. No enlarged creature, new art scale or save field was introduced.

Regenerating the wildlife art into an empty directory reproduced the [forty PNGs](Regenerated.csv) and the behavior manifest byte for byte. The bat body changes 44 pixels and the spider 106. Their ten existing gestures each use that same standing art at both endpoints. Of the [720 frames checked](NoRetime.csv), the 40 endpoints account for the 880 and 2,120 changed pixels on the two sheets. The other 680 interiors match the baseline.

The [1,920 projections](Projection.csv) cover both traveler styles, both reflections, six animal rows, all directions, five phases and hit or miss. These test opaque masks and adjacent standing fixtures. They cannot detect a lost light tooth against a bright pack, dust or a moving hand. For those use [matched pixels](../Studies/Flight/Retest.md), [the earlier resident check](../Studies/Readouts/README.md) and [the moth counter](../Field/Mark/README.md).

## EditMode

Unity 6000.3.4f1 ran in a disposable verification clone. [Names and results](Cases.csv) include overlapping selections across checkpoints. BR9’s broad run passed 1,663 of 1,664, with one skip, no failures and no inconclusive results. The focused run passed all 376. The 129-case diagnostic run also passed.

The skipped test’s byte counter failed to see a known allocation. A second [clone-only check](WarmControl.cs.txt) measured current-thread GC.Alloc events. It saw the expected empty and allocating controls, then zero events in 100 warmed readout updates, with the same positions and health. That says nothing about allocation on the first strike or other threads.

## Reloads

The [save round trips](Persistence/Saves.md) cover ten checkpoints, ten cross-build loads and ten more after resaving in the other version. Five checkpoints were still showing contact. All 30 restored the correct owners without replaying strikes, damage or sound callbacks. The verifier observed 1,497 displayed frames after loading. It preserved tick, HP, energy, effects and targeting. Four early control moth setups did not produce the required attack. The fifth did. Actual save files stay outside the review.

## Frame times

[Standard route](Route/Standard.md) · [All scenarios](Route/Scenarios.csv) · [First hound investigation](../Studies/FirstHit/README.md)

The [separate paint check](Route/Traces.zip) compared 68 full and incremental draws across 2,312,000 tilemap cells, with **zero mismatches**. Closing both the control and candidate players produced an existing ComputeBuffer disposal warning. Save loading and the visual comparisons completed. The source of that shutdown warning is unverified.

The standard timing route ran at 1920 × 1080 on Apple M5 Metal, quality 5, sync 1, with no capture or paint comparison. The first BR9 test did **not** meet a consistent 60 FPS. Quiet views were smooth in most frames. Movement, first contact and forced repaints exceeded budget. These counts use the strict greater-than-16.67 ms column. The linked standard report separately shows late frames over exactly 1/60 s.

| Interval | D5 frames | p95 ms | p99 ms | Late | BR9 frames | p95 ms | p99 ms | Late |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Quiet views | 1,201 | 9.023 | 9.315 | 0 | 1,195 | 8.858 | 11.867 | 2 |
| Steps | 40 | 32.215 | 48.141 | 33 | 40 | 33.808 | 44.224 | 40 |
| Paid weapon turns | 10 | 25.130 | 25.130 | 6 | 10 | 21.372 | 21.372 | 6 |
| Forced repaints | 20 | 42.538 | 57.580 | 20 | 20 | 41.758 | 49.612 | 20 |
| All scenarios | 5,480 | 9.073 | 16.703 | 62 | 5,379 | 8.965 | 24.845 | 88 |

The first direct weapon hit increased from 24.83 to 38.47 ms. The five repeats stayed under 16.67 ms. Median movement increased from 17.10 to 24.97 ms. The tests use identical action positions and ticks but were recorded two hours apart. The direct wildlife timings use a separate 1280 × 800 setup.
