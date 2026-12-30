# C · What was checked

[Game recordings](../Field/README.md) · [Main assessment](../README.md) · [Artwork](Art/README.md) · [Positions](Calibrate/README.md) · [Save results](Saves/README.md) · [Timing](Timing/README.md)

The test builds use the separate pilot branch on Unity 6000.3.4f1, Apple M5, Metal and the native Flat16x24 preset. Candidate `5e65468bc` includes the strike sheet, posture and pigment revisions, the mixed roll correction and the Magpie and Reedfrog stun changes. The pre-pass source is `98f77bee1`. Its predecessor `706c8a3c6` supplies the CR0 controls and four ordinary encounters. Their Assets, Packages and ProjectSettings agree. The second control build supplies the slope arrival, saves and uncaptured timings.

## Matched gameplay

[Results](Actions.csv) · [Active samples](Submitted.csv) · [Matched actions](Receipts.csv) · [Ordered records](Receipts.zip) · [Every route](../Routes.md) · [Unlabeled review key](../Span-CR5.csv)

Groups of five use the fixed world marks in [Routes.csv](../Routes.csv). World 65, 1280 × 800, normal camera, live combat resolver and 92 consecutive rendered samples per encounter. Trigger sample 18. A seeded roll and adjacent placement let the same action play on both revisions. The turn stays fixed. Earlier damage and poison can affect the next scene. Compare these with the [normal inputs](../Field/README.md), where the world advances freely.

- **95 pairs.** Ten bodies across five species, eight neighboring cells, 50 damaging actions, 45 misses. Each build has 8,740 timed samples. Identity-normalized records agree in order, amounts and cause for 620 records and 675 events. [Eight additional mixed actions](../Mix/README.md) agree on 60 records and 66 events against the earlier failing studies. The agreement is scoped to those inputs. The field encounters do not fix a combat roll.
- **Animation.** All 95 hit or miss decisions submitted the expected attacker at the event. The 1,664 active candidate samples agreed with the selected angle, pose, mirror and translation. The five intervals begin at 0, 60, 106, 160 and 222 ms. Release is due at 300 ms. The first recorded ordinary drawing appeared from 300.000 to 349.626 ms. The final body and transform matched the entry. Every ordinary input scene also showed all five phases.
- **Interrupted samples.** A 91.86 ms frame interval during 13S skipped phase 1. The common Viper on the bank in 11cB skipped 1 and 4. The original takes remain in the main films. [South](Repeats/again1-south/RealTime.mp4) and [bank](Repeats/again1-bank/RealTime.mp4) repeated with the same combat records. Both show the missing poses. See the [paired frames](Repeats/Takes.png), [clock](Repeats/Takes.csv), [ten results](Repeats.csv) and [201 active samples](RepeatSamples.csv). Screen capture affects pacing.
- **Contact.** The [independent projection check](Calibrate/README.md) used the foot pivot and actual transforms. At onset the opaque shapes intersect in 46 of 50 wounds. Four meet at the edge. All 45 misses have room between them. Of ten retake wounds, eight overlap, one meets at the edge and one joins only through the outline. During that last hold the hood pulls away. The first Viper can also cover too much of the traveler before the newly applied poison bends the body. A larger constant translation would make that worse.
- **Reading the columns.** The action posture describes the correction evaluated by the attacker. The active sample posture describes the traveler's visible pose. They differ when the first wound introduces poison after the traveler already rendered its pose. Estimate and distance describe the geometry before layering. Neither determines a hit. The combat log and health determine that.
- **Presentation.** [Contact sheet](../Contact.png) and [frame references](../Contact.csv) use the last displayed sample at each mark. The [quarter-speed reel](../Comparison.mp4) pairs 15 actions at 30 fps. The [direction reel](../Directions.mp4) samples 80 actions at 60 fps, with the original pace followed by quarter speed. See [pair clock](../Comparison.csv) and [direction clock](DirectionClock.csv). [Video inventory](Video.csv) records full frame counts and digests. The separate field comparisons have their own [source checks](../Field/Verified.csv).

## Ownership and state

The native body selects its strike row only from the standing sheet and known species. EnvironmentSpriteRenderer tracks the attack by actor, target, world cells and action ID. It rechecks visibility, adjacency, foreground, movement and interruption. A delayed health change cannot create contact. A lethal blow, a miss and an armor stop have different conditions. A bent-target adjustment specializes the opening of visible, nonlethal, damaging vertical and diagonal contacts with the player. Crowded or unexplored corner cells restrict that correction. This work changes five presentation files. No change to combat rules, AI, saving or world time is required.

The [stationary status study](../Cue/README.md) isolates release without a step. The [earlier technical review](Review3/README.md) records the original weaknesses, mixed actions and the first test omissions. Its open question about an actual Magpie recovery now has a [paid-turn retest](../Field/Magpie.md). The floating event label can still outlast the stun. Distinct turns resolved in one displayed frame can produce only one visible peck. A held exchange can take precedence over an attack drawing.

## Full redraw

The [separate comparison](Paint/README.md) found zero tilemap mismatches on 68 steps in each build. The two runs exposed different numbers of maps for 15 wading steps. Both had matching local and full paints in each of those states. The checks exclude the popup maps. They do not certify the pixels of every attacker.

## Save compatibility

[Results](Saves/README.md) · [Attempts](Retries.csv) · [Submitted frames](Saves/Frames.csv) · [Exact load sequence](Saves/Holds.csv)

Ten isolated v9 Quick checkpoints followed a real enemy attack. All five CR5 checkpoints showed the new attack sheet on entry to the save operation. Ten same-build loads, ten imports in opposite builds and ten reloads after a fresh save preserved the owners, zone, tick, health, status and recorded state. All 1,488 submitted frames after loading used a legal ordinary pose and neutral transform. The Scorpion can still move its tail. No player save files are part of the review.

The first candidate session produced four valid encounters and a wounded Reedfrog which fled. Later attempts also lost the counter when the frog took damage, or when an injured Magpie failed to reply within six presses. These trials stopped before producing the intended checkpoint. Keep their observations separate from a load failure. Series 6 produced a healthy frog's counter. Series 8 produced the other four attacks in a fresh session. The [export record](Saves/Actions.csv) identifies every surviving source. Only full successful sessions enter the comparison.

## EditMode tests

[Names and outcomes](Tests/Cases.csv) · [Filters and digests](Tests/Runs.csv) · [Exceptions](Tests/Exceptions.csv) · [Recovered cases](Tests/Rechecked.csv)

The final isolated run matched **1,960** cases, including 53 with WildlifeContact in the name. **1,959 passed, 0 failed, 0 inconclusive, 1 ignored.** The allocation counter could not detect a known allocation. Zero allocations remain unverified.

The first two failures involved night forms of Viper and Reedfrog where the fixture intended daylight. Paint had replaced the observation clock. Setting the clock after constructing the test scene restored the intended starting condition. All 30 then passed. A broader later filter lost 43 Reedfrog cases. The final selection includes and passes all 43. A single Magpie stun case became four parameterized cases for the bird and the three frog bodies.

## Recheck the retained evidence

From the unpacked Checks folder, Python 3 can re-evaluate the control tables, timing and saves. The calibration reader also uses Pillow. The readers check archived observations. Only a player run can reproduce live behavior.

```sh
python3 -B control_check.py
python3 -B recheck.py Saves Timing
python3 -B Calibrate/verify.py
```

## Frame times

[Detailed windows](Timing/README.md) · [Matched steps](Matched.txt) · [First sight probe](FirstSight/README.md) · [Full paint](Paint/README.md) · [Reverse order](Repeat/README.md)

**60 FPS remains open.** Across the normal uncaptured runs, 333 of 26,497 intervals exceeded 16.67 ms. The movement rows below are subsets of the full standard windows. Times are milliseconds from early Update to early Update. Percentiles use nearest rank. No screen recording, diagnostic status observer or extra paint in these trials.

| Revision | Run | Window | Frames | Median | p95 | p99 | Peak | Over 16.67 |
| --- | --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Control | West 1 | 1280 × 800 | 899 | 8.331 | 8.755 | 9.191 | 41.601 | 3 |
| Control | West 2 | 1280 × 800 | 902 | 8.325 | 9.129 | 9.254 | 33.359 | 2 |
| Control | Full route 1 | 1920 × 1080 | 5408 | 8.334 | 9.002 | 21.444 | 50.077 | 76 |
| Control | Movement 1 | 1920 × 1080 | 40 | 24.990 | 33.708 | 45.262 | 45.262 | 39 |
| CR5 | West 1 | 1280 × 800 | 872 | 8.334 | 10.897 | 13.803 | 49.067 | 5 |
| CR5 | West 2 | 1280 × 800 | 869 | 8.360 | 11.555 | 13.625 | 41.795 | 2 |
| CR5 | Full route 1 | 1920 × 1080 | 5256 | 8.335 | 12.653 | 24.703 | 50.095 | 79 |
| CR5 | Movement 1 | 1920 × 1080 | 40 | 24.866 | 33.234 | 40.932 | 40.932 | 38 |
| Control | West 3 | 1280 × 800 | 841 | 8.341 | 13.076 | 15.056 | 49.623 | 3 |
| Control | Full route 2 | 1920 × 1080 | 5344 | 8.335 | 10.665 | 23.346 | 56.384 | 69 |
| Control | Movement 2 | 1920 × 1080 | 40 | 24.827 | 33.135 | 40.908 | 40.908 | 39 |
| CR5 | West 3 | 1280 × 800 | 876 | 8.367 | 11.354 | 12.251 | 40.956 | 4 |
| CR5 | Full route 2 | 1920 × 1080 | 5230 | 8.339 | 12.739 | 24.163 | 54.839 | 90 |
| CR5 | Movement 2 | 1920 × 1080 | 40 | 25.035 | 36.026 | 46.256 | 46.256 | 39 |

The first Viper attack remained the largest direct spike in the initial pairs. AttackCoreMs is nested inside the attack timer. It measures the synchronous resolver, including the event dispatch, and does not isolate the cost of one animal drawing. These are single events in fresh players. Later actions share warmed code paths.

| Build | West run | Viper interval | Resolver | Zone | Other four over 16.67 |
| --- | --- | ---: | ---: | ---: | ---: |
| CBaseS | 1 | 41.601 | 24.752 | 7.436 | 1 |
| CBaseS | 2 | 33.359 | 20.614 | 6.612 | 0 |
| CR5 | 1 | 49.067 | 29.042 | 9.445 | 1 |
| CR5 | 2 | 41.795 | 28.313 | 8.549 | 0 |
| CBaseS | 3 | 49.623 | 32.039 | 8.992 | 1 |
| CR5 | 3 | 40.956 | 29.465 | 8.715 | 0 |

In the first standard pair, 39 of 40 control steps and 38 of 40 candidate steps exceeded budget. Median movement took 24.990 and 24.866 ms. All six dense wades exceeded budget in zone work alone. The nested zone medians on those six were 19.635 and 19.220 ms. The input and zone timers together exceed budget on 18 and 17 steps. Other work, GPU and presentation time contribute to the remaining interval. No movement event in these windows recorded a melee attack or an increase in collection count.

The first route's overall p95 increased from 9.002 to 12.653 ms. Quiet p95 rose from 8.989 to 11.904 ms. Full repaint missed budget in all 20 trials on both builds. The lower movement median does not establish a speedup. Keep the first activation and the long movement tail separate. Focus was recorded for the west studies. The regular standard observer has no focus data. It samples competing players and batch builds periodically.

### Reverse-order retest

CR5 ran first for both the westward attacks and [the second movement comparison](Reverse.txt). This time the first Viper interval was 40.956 ms on CR5 and 49.623 ms on CBaseS. The resolver alone took 29.465 and 32.039 ms. The slower first attack changed sides. A consistent build-specific penalty remains unproven. Every fresh launch across both groups missed the target at that first attack.

CR5 movement took a median 25.035 ms with 39 of 40 steps over 16.67 ms. The control took 24.827 ms with 39 over. None of the 80 steps in the separate [instrumented pair](FirstSight/README.md) selected or prepared a C strike. Work on the long movement frames should investigate input, repeated zone work, the dense wades and presentation delay. Do not reduce the art or skip poses to mask that cost.

Overall route p95 remained higher on CR5 in the repeat, 12.739 versus 10.665 ms. Even the quiet samples show the same direction at 12.084 versus 9.289 ms. In the first pair CR5 had three more late intervals. In the repeat the difference rose to 21. The precise cause remains unresolved. Measure the same executable in alternating launches with per-phase zone, CPU and present timing before attributing the difference to one change. The C-specific selection timers alone cannot explain it.

The full [retest archive](Repeat/README.md) also rechecks with the following command from the Checks folder.

```sh
python3 -B recheck.py Repeat
```
