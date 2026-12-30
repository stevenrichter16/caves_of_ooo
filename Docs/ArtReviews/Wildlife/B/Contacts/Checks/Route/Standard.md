# Standard route · 1920 × 1080

[All windows](Scenarios.csv) · [Action times](Events.csv) · [Revision and observation windows](Builds.json) · [Raw samples](Traces.zip)

The two builds used the same 13 scenarios, seed, movement routes, input sequences and hardware. The 40 steps and ten paid combat inputs matched by position and world tick. Durations are in milliseconds. The late count uses 1,000/60 ms with no rounding. Groups overlap and should be read separately.

| Scene | D5 samples | Median | p99 | Late | BR9 samples | Median | p99 | Late |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Quiet views | 1,201 | 8.32 | 9.31 | 0 | 1,195 | 8.33 | 11.87 | 2 |
| Walk and wade | 40 | 17.10 | 48.14 | 34 | 40 | 24.97 | 44.22 | 40 |
| First direct strike | 1 | 24.83 | 24.83 | 1 | 1 | 38.47 | 38.47 | 1 |
| Next five strikes | 5 | 8.31 | 8.37 | 0 | 5 | 13.49 | 13.56 | 0 |
| Paid weapon turns | 10 | 16.71 | 25.13 | 6 | 10 | 16.68 | 21.37 | 6 |
| Door toggles | 12 | 8.31 | 15.70 | 0 | 12 | 21.73 | 22.23 | 10 |
| Forced repaints | 20 | 41.74 | 57.58 | 20 | 20 | 41.69 | 49.61 | 20 |
| All scenarios | 5,480 | 8.33 | 16.70 | 63 | 5,379 | 8.33 | 24.84 | 88 |

The quiet views cover the start, shore, rain, night and crowd. The all-scenarios row counts each recorded interval once. Forced repaints deliberately redraw the entire view. They are a stress case.

The camera comparison ran separately. The checker validated each incremental result against the corresponding full paint within the same player. Art changes between versions were expected. Timing samples exclude comparison and video capture.

The first direct strike is cold in this scenario. AttackCore includes Damage. Zone includes catalog work. Those times overlap and must not be added together. This trial does not assign time to specific JIT operations, GPU effects or individual sprites.
