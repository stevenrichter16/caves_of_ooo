# Where the strike costs time

[Frame groups](Summary.csv) · [Selected intervals](Trace.csv) · [Text review](Details.txt) · [Exact observer changes, traces and reader](Probe.zip) · [File digests](Files.csv)

Two private players instrumented the same code paths on control `98f77bee1` and CR5 `5e65468bc`. This separate test starts before the ordinary timing window. The control can identify the ten profiles and has no C strike row. The candidate identifies the same bodies and prepares the resources. Registration includes row construction. Those clocks overlap. Selection includes a bent-target adjustment where applicable.

## First appearance and downward attacks

Both players placed the same five combatants on the same southward route at 1280 × 800. The resident lists, starting health and outcomes agree. Four setup intervals account for five first appearances. The Viper and Magpie shared the first. The actor table reports each first hit separately.

| CR5 encounter | Registration during setup, ms | Nested preparation, ms | Selection on attack frame, ms |
| --- | ---: | ---: | ---: |
| Field Viper | 0.5282 | 0.2211 | 0.6551 |
| Sari Snake | 0.0250 | 0.0239 | 0.0188 |
| Scorpion | 0.0267 | 0.0249 | 0.3397 |
| Magpie | Already counted with Viper | Already prepared | 0.0044 |
| Marsh Reedfrog | 0.0300 | 0.0259 | 0.0059 |

No row was created during the five attacks. The first Viper interval took 45.0291 ms with the control observer and 47.3289 ms with the candidate observer. In the candidate, selection ran on 40 measured frames. The angle helper ran 13 times, including repeated selections in one frame. A call can produce zero displacement. Counts of static body updates can include the same animal more than once.

## Movement and first use

Across all 40 steps per build the observer registered no C body update, row preparation, attack selection or angle correction. That also holds for all 5,214 control and 5,377 candidate measured intervals on the standard route. The same observer did see 45 C attack selections across 40 intervals on the candidate south route. A zero on the standard route says that route never exercised these paths. It cannot quantify their cost in a fight.

## Interpreting the probe

The instrumentation changes compilation, allocation and timing. The probe uses a buffer and writes after collection. Focus indicates the end of each sampled interval. The register timer begins before the row lookup. The inner timer starts after entry to the preparation method. It excludes any compilation before the first instruction. The measurements do not isolate total wildlife, GPU, texture lifetime or input cost. [Ordinary timings](../README.md#frame-times) are reported separately.

Unpack the archive and run the following command with Python 3. It checks the interval indices, frequency, first-use masks, elapsed times and event joins against the original per-scene tables.

```sh
python3 -B read.py CBaseSight/timeCAct-1-south CR5Sight/timeCAct-1-south CBaseSight/standard1 CR5Sight/standard1
```
