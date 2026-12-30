# Standard route · 1920 × 1080

[All windows](Scenarios.csv) · [Action times](Events.csv) · [Revision and observation windows](Builds.json) · [Raw samples](Traces.zip)

The two builds used the same 13 scenarios, seed, movement routes, input sequences and hardware. The 40 steps and ten paid combat inputs matched by position and world tick. Durations are in milliseconds. The late count uses 1,000/60 ms with no rounding. Groups overlap and should be read separately.

| Scene | D5 samples | Median | p99 | Late | BR9 samples | Median | p99 | Late |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Quiet views | 1,200 | 8.33 | 8.89 | 0 | 1,201 | 8.32 | 9.28 | 1 |
| Walk and wade | 40 | 24.98 | 40.20 | 40 | 40 | 24.93 | 44.79 | 39 |
| First direct strike | 1 | 37.92 | 37.92 | 1 | 1 | 38.42 | 38.42 | 1 |
| Next five strikes | 5 | 12.84 | 12.99 | 0 | 5 | 14.00 | 14.45 | 0 |
| Paid weapon turns | 10 | 16.70 | 24.46 | 7 | 10 | 16.72 | 24.96 | 8 |
| Door toggles | 12 | 20.66 | 21.24 | 12 | 12 | 16.77 | 22.52 | 10 |
| Forced repaints | 20 | 41.76 | 54.69 | 20 | 20 | 41.70 | 55.07 | 20 |
| All scenarios | 5,403 | 8.33 | 21.31 | 86 | 5,407 | 8.33 | 22.79 | 81 |

The quiet views cover the start, shore, rain, night and crowd. The all-scenarios row counts each recorded interval once. Forced repaints deliberately redraw the entire view. They are a stress case.

The camera comparison ran separately. The checker validated each incremental result against the corresponding full paint within the same player. Art changes between versions were expected. Timing samples exclude comparison and video capture.

The first direct strike is cold in this scenario. AttackCore includes Damage. Zone includes catalog work. Those times overlap and must not be added together. This trial does not assign time to specific JIT operations, GPU effects or individual sprites.
