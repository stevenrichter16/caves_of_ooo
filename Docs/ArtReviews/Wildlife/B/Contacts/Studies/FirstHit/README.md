# First hound attack

The jaws should close on the traveler once at normal zoom and release smoothly. Preserve contact, turn and recovery. This review adds no recognition verdict.

**The first hit took 5.45 ms longer on BR8 and 4.65 ms longer on BR9 than the two-control mean.** Existing timers leave 4.81 and 3.81 ms unexplained. The melee core alone took 28.48 and 27.97 ms. A sprite change cannot establish 60 Hz here.

## Recorded player timings

[Intervals.csv](Intervals.csv) includes 20 direct triggers and every interval over 1/60 s. The hound went first in each process. A single-core compiler [overlapped BR9 startup](BR9Clock.csv) and finished 19 s before inventory, ahead of sampling.

| First west hit, ms | BR0pad.1 | BR0pad.2 | BR8.1 | BR9.1 |
|---|---:|---:|---:|---:|
| Entire frame | 41.5981 | 41.4689 | 46.9805 | 46.1857 |
| Attack | 28.9388 | 28.7871 | 28.6215 | 28.0680 |
| Zone LateUpdate | 6.9657 | 6.9338 | 7.8352 | 8.5976 |
| Input and actor updates | 0.1075 | 0.1428 | 0.1225 | 0.1117 |
| Outside these timers | 5.5861 | 5.6052 | 10.4013 | 9.4084 |

Inside Zone, PostRender rose from 0.737 ms to 1.634 and 1.708 ms. Its nested ResolveCell calls for nine cells rose from 0.365 ms to 1.126 and 1.177 ms. Those totals bound work inside the calls. Writes doubled to eight.

Body submission can run separately or with nearby outlines. First tile rendering, scheduling and present wait could contribute. BR8 also recorded 19.773 ms 13 frames later with zero writes. Collection counters stayed level at contact. GPU readings are delayed.

[Cadence](Cadence.csv) shows only 33.04 and 24.96 ms between the ends of the attack frame and next tile-write frame. These counters cover all tiles. Separate filmed receipts confirm the opening cel on the attack frame, twice on BR8 and once on BR9 before closure. Readback affects cadence. Actual display exposure remains unverified.

## Reversible trial

WildlifeStrikeArt prepares the row on sight. BeginStrike requires a ready tile. [horizontal.patch](Diagnostics.zip) skips the [773-byte ContactCel method](SelectorIL.csv) for three level hit poses. A first miss or angled attack could still pay compilation cost. No art, rolls, events or save fields change.

[check.py](check.py) matched 2,912 cel indices and bitwise XYZ offsets across 13 rows, seven phases, eight directions, both outcomes and both mirror states. Both patches compiled together offline with Roslyn C# 9 and cached BR9 references. These were offline checks. Extract both patch files beside the scripts to repeat them. Only the horizontal change entered the subsequent [detached player measurements](../../Checks/README.md#frame-times).

## Retest

1. Alternate fresh unfilmed launches. Match M5 Metal, quality 5, sync 1, 1280×800, seed 65, Overworld.16.13.0 at tick 3610, hound (41,12), traveler (40,12), attack seed 2, HP 40 → 33 and energy 1000. Compare trigger, neighbors, p95, p99 and frames over 16.67 ms. Repeat with a miss or angled hit first.
2. For diagnosis, apply [observer.patch](Diagnostics.zip) after DTime injection on both disposable builds. Refresh probe fingerprints. Split intervals at Zone entry and the existing end-of-frame callback. BodyLate measures independent submission. Affordance includes outlines. Cel nests in StrikeFrame. Expect zero RowBuild at contact.
3. Verify paid input, both hand rolls, bleeding, event order and local and cross-build reloads. Replay both sides, misses, stopped blows, the 116 ms clamp boundary and 300 ms return. Require repeatable improvement without extra probes.

Run `python3 -B split.py timings9`, `python3 -B cadence.py timings9 BR8 BR9` and `python3 -B check.py SOURCE PLAYER_MANAGED` with .NET 10 for the last check.
