# Wildlife D frame times

[Window counts](Windows.csv) · [Contact frames](Contacts.csv) · [Scenes and probe hashes](Sources.json) · [Raw intervals and rosters](Rows.zip)

Each standalone player ran at 1280×800, Flat16x24, normal zoom, with VSync. FrameStudy timed early Update to early Update, including presentation waits. The timed windows used no screen capture. The observer checked player focus and sampled for competing Unity activity. Brief overlaps and other system loads can escape detection.

| Build | Commit | Series |
| --- | --- | --- |
| D0timed | `59c83db895283bae47368bbe3f83fdc8a126ab32` | 1 |
| D5 | `1c3007a6ce2f594773fbe8a0d4ed228a304a6f93` | 1 |

The D0 film baseline predates the Batch A restoration. A comparison to a later pilot build can include those shared renderer changes.

## Five resident windows and five staged actions

The generated residents remained in place at tick 3610. Each observation followed setup and one second of warmup. Three 12-second windows share one summit camera with all three summit subjects visible. The marsh and Glasspane sites each have one 12-second window. The pool gives the summit three times the duration of either other site. These are whole-scene measurements.

The west route stages one creature east of the traveler for a direct melee resolution using seed 2. No paid turn or autonomous attack is inferred from this fixture. The window includes about 550 ms before and 950 ms after the trigger. The 300 ms subset includes each interval that begins within 300 ms of the trigger. The first trigger can include one-time setup. The other four each introduce a different species.

Times are in milliseconds. The median uses the midpoint. Percentiles use nearest rank. The 60 FPS budget counts intervals strictly greater than 1000/60 ms at the recorded precision. The CSV also gives counts above 16.667, 16.67, 20 and 1000/30 ms. A short sample can hide intermittent misses.

| Build | Window | Frames | FPS | Median | p95 | p99 | Peak | Over budget | Over 20 ms |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| D0timed | Summit, three windows | 4317 | 119.86 | 8.324 | 9.003 | 9.356 | 23.674 | 2 | 1 |
| D5 | Summit, three windows | 4317 | 119.89 | 8.323 | 8.912 | 9.296 | 18.114 | 2 | 0 |
| D0timed | Marsh in rain | 1440 | 119.92 | 8.321 | 8.984 | 9.362 | 16.916 | 1 | 0 |
| D5 | Marsh in rain | 1439 | 119.84 | 8.322 | 9.025 | 9.399 | 14.355 | 0 | 0 |
| D0timed | Glasspane site | 1441 | 120.00 | 8.320 | 8.962 | 9.140 | 9.272 | 0 | 0 |
| D5 | Glasspane site | 1441 | 120.00 | 8.332 | 8.777 | 9.072 | 9.344 | 0 | 0 |
| D0timed | All resident windows | 7198 | 119.90 | 8.323 | 8.987 | 9.320 | 23.674 | 3 | 1 |
| D5 | All resident windows | 7197 | 119.90 | 8.325 | 8.893 | 9.296 | 18.114 | 2 | 0 |
| D0timed | Whole west windows | 895 | 118.55 | 8.331 | 8.842 | 12.855 | 32.837 | 4 | 1 |
| D5 | Whole west windows | 899 | 119.07 | 8.327 | 8.945 | 9.465 | 41.422 | 3 | 1 |
| D0timed | First 300 ms of each west action | 172 | 113.97 | 8.338 | 11.812 | 16.709 | 32.837 | 3 | 1 |
| D5 | First 300 ms of each west action | 176 | 116.04 | 8.328 | 8.977 | 16.704 | 41.422 | 2 | 1 |
| D0timed | Five trigger frames | 5 | — | 13.056 | 32.837 | 32.837 | 32.837 | 2 | 1 |
| D5 | Five trigger frames | 5 | — | 8.303 | 41.422 | 41.422 | 41.422 | 1 | 1 |
| D0timed | Four later triggers | 4 | — | 13.053 | 16.709 | 16.709 | 16.709 | 1 | 0 |
| D5 | Four later triggers | 4 | — | 8.286 | 8.308 | 8.308 | 8.308 | 0 | 0 |

## The actual trigger frames

These are individual frames. The zero-based event row matches both attack timers. The resolver section is contained in the frame and can overlap other section timers. A whole-frame delay can have causes outside combat.

| Build | Actor | Row | Traveler HP | Whole frame, ms | Resolver, ms | Over budget |
| --- | --- | ---: | --- | ---: | ---: | --- |
| D0timed | SkySari | 65 | 40 → 19 | 32.837 | 20.158 | Yes |
| D5 | SkySari | 65 | 40 → 19 | 41.422 | 23.263 | Yes |
| D0timed | BrocchiniaSentinel | 67 | 19 → 17 | 13.050 | 0.464 | No |
| D5 | BrocchiniaSentinel | 66 | 19 → 17 | 8.303 | 0.361 | No |
| D0timed | SummitSinger | 66 | 17 → 15 | 13.056 | 0.591 | No |
| D5 | SummitSinger | 66 | 17 → 15 | 8.268 | 0.528 | No |
| D0timed | MawToad | 67 | 15 → 9 | 16.709 | 3.060 | Yes |
| D5 | MawToad | 67 | 15 → 9 | 8.308 | 2.257 | No |
| D0timed | GlasspaneFrog | 66 | 9 → 7 | 12.855 | 1.094 | No |
| D5 | GlasspaneFrog | 67 | 9 → 7 | 7.754 | 2.456 | No |
