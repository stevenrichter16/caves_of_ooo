# Standard route · 1920 × 1080

[All windows](Scenarios.csv) · [Action times](Events.csv) · [Revision and observation windows](Builds.json) · [Raw samples](Traces.zip)

The two builds used the same 13 scenarios, seed, movement routes, input sequences and hardware. The 40 steps and ten paid combat inputs matched by position and world tick. Durations are in milliseconds. The late count uses 1,000/60 ms with no rounding. Groups overlap and should be read separately.

| Scene | D5 samples | Median | p99 | Late | BR9 samples | Median | p99 | Late |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Quiet views | 1,201 | 8.33 | 9.24 | 0 | 1,201 | 8.32 | 9.28 | 1 |
| Walk and wade | 40 | 16.58 | 40.74 | 16 | 40 | 24.93 | 44.79 | 39 |
| First direct strike | 1 | 25.28 | 25.28 | 1 | 1 | 38.42 | 38.42 | 1 |
| Next five strikes | 5 | 8.10 | 9.00 | 0 | 5 | 14.00 | 14.45 | 0 |
| Paid weapon turns | 10 | 16.69 | 23.69 | 5 | 10 | 16.72 | 24.96 | 8 |
| Door toggles | 12 | 16.31 | 17.10 | 3 | 12 | 16.77 | 22.52 | 10 |
| Forced repaints | 20 | 32.97 | 33.79 | 20 | 20 | 41.70 | 55.07 | 20 |
| All scenarios | 5,509 | 8.33 | 16.56 | 49 | 5,407 | 8.33 | 22.79 | 81 |

The quiet views cover the start, shore, rain, night and crowd. The all-scenarios row counts each recorded interval once. Forced repaints deliberately redraw the entire view. They are a stress case.

The camera comparison ran separately. The checker validated each incremental result against the corresponding full paint within the same player. Art changes between versions were expected. Timing samples exclude comparison and video capture.

The first direct strike is cold in this scenario. AttackCore includes Damage. Zone includes catalog work. Those times overlap and must not be added together. This trial does not assign time to specific JIT operations, GPU effects or individual sprites.
