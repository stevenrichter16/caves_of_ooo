# Batch A frame times at dusk

[All windows](Windows.csv) · [Events and late intervals](Events.csv) · [Paired differences](Pairs.csv) · [Builds and conditions](Sources.json) · [Original records](Evidence.zip) · [Offline check](recheck.py) · [File hashes](SHA256.txt)

- ABaseSThree at `92f30a11b678bcba8308e08b616c8778de9a5fc4`
- AR5 at `0f433d7c3449f85cccd460c21cc364142f9a8df6`

## Frame times

Each row summarizes one standalone run or a subset of it. The 60 FPS budget is 16.67 ms. Times span early Update to the next early Update, including render and present waits. The CSV also counts intervals strictly above 1000/60 ms. Percentiles use nearest rank. Windows overlap and should be read separately.

| Build | Run | Window | Frames | Median ms | p95 ms | p99 ms | Max ms | >16.67 ms |
| --- | --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| ABaseSThree | timeAAct-4-west | West, all | 886 | 8.3363 | 9.0113 | 13.2751 | 16.5615 | 0 |
| ABaseSThree | timeAAct-4-west | Following intervals to 300 ms | 170 | 8.3307 | 8.9215 | 16.2874 | 16.4878 | 0 |
| ABaseSThree | timeAAct-5-west | West, all | 904 | 8.3302 | 8.9931 | 9.2618 | 16.6834 | 1 |
| ABaseSThree | timeAAct-5-west | Following intervals to 300 ms | 175 | 8.3301 | 9.1455 | 12.1379 | 16.6834 | 1 |
| AR5 | timeAAct-4-west | West, all | 815 | 8.3659 | 13.2073 | 15.7920 | 52.5000 | 3 |
| AR5 | timeAAct-4-west | Following intervals to 300 ms | 157 | 8.3480 | 13.1311 | 17.1504 | 17.6721 | 2 |
| AR5 | timeAAct-5-west | West, all | 905 | 8.3332 | 8.8516 | 9.1146 | 24.7772 | 1 |
| AR5 | timeAAct-5-west | Following intervals to 300 ms | 177 | 8.3332 | 8.8524 | 9.1142 | 12.9428 | 0 |

### Matched changes

Each value subtracts the same numbered control from the candidate. A positive time means a longer interval. The final column is the change in the share over 16.67 ms, in percentage points. The first grazer frame and the median of 40 paid steps are listed separately from the whole-run percentiles.

| Candidate | Run | Ran first | Δ p95 ms | Δ p99 ms | Δ first grazer ms | Δ step median ms | Δ late share |
| --- | --- | --- | ---: | ---: | ---: | ---: | ---: |
| AR5 | timeAAct-4-west | control | +4.1960 | +2.5169 | +35.9890 | — | +0.37 |
| AR5 | timeAAct-5-west | candidate | -0.1415 | -0.1472 | +8.9092 | — | -0.00 |

## Five westward attacks

Each cell gives the interval that contains the direct melee call, with the nested AttackCore time in parentheses. These clocks overlap. Each process opens with the grazer. Later attacks use different animals. The probe checks the occupants after nine frames, waits a second, then samples about 550 ms before the call and 950 ms from it. First use here excludes scene setup and initial preparation of body artwork.

| Build | Run | 01 Grazer | 02 Furrowstalker | 03 Gin Frog | 05 Gecko | 04 Riverwarden | Unfocused |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| ABaseSThree | timeAAct-4-west | 16.5110 (10.8983) | 12.8246 (0.7948) | 16.4399 (4.0686) | 12.2293 (1.2938) | 16.5615 (0.8326) | 0 |
| ABaseSThree | timeAAct-5-west | 15.8680 (10.9884) | 8.2771 (0.4671) | 13.1702 (1.5230) | 8.0926 (0.4397) | 8.3297 (0.1825) | 0 |
| AR5 | timeAAct-4-west | 52.5000 (23.2145) | 13.7846 (1.4733) | 16.6680 (5.1107) | 14.8369 (1.8760) | 16.6179 (0.9071) | 0 |
| AR5 | timeAAct-5-west | 24.7772 (10.9791) | 8.3335 (0.4389) | 8.3372 (1.5889) | 8.3387 (0.4118) | 8.3403 (0.1766) | 0 |

The staged route uses normal zoom at 1280 × 800 and world seed 65. HP follows 40 → 38 → 34 → 32 → 29 → 22 in the order above. Only the Riverwarden uses roll seed 65 and stands in shallows. The others use 2. The weapon field identifies the traveler’s primary weapon. The probe checks the visible pair, creature roster, standing region, screen positions, population and outcome.

| Baseline run | Fixed tick | Light step | Zone populations in order | Rain recorded | Weather unavailable |
| --- | ---: | ---: | --- | --- | --- |
| timeAAct-4-west | 6000 | 10/20 | 2317, 2317, 2709, 2274, 2709 | None | 05W |
| timeAAct-5-west | 6000 | 10/20 | 2317, 2317, 2709, 2274, 2709 | None | 05W |

At tick 6000 the regional grazer and Gin Frog use the intermediate light page. The timing captures the whole frame. It cannot isolate a texture upload or verify the displayed colors. Dusk has its own control.

The A route is recorded in observer.json. The three D route hashes in the build receipt describe other files. For these attacks, zero in Events.csv denotes the start of the interval containing the call. “Following intervals to 300 ms” counts subsequent frames that start before 300 ms. No per-frame pose or actual impact time was read back.

The original logs include thread finalization or ComputeBuffer disposal warnings. Sources.json records the counts per run. Their effect on the sampled intervals is unknown.

## Recheck

The run timestamps in Sources.json are UTC. A process observer periodically sampled other Unity batch work and frame studies. Activity between checks remains possible. The archive includes selected player log lines and original log digests. The checker can reproduce the tables from these records. The full private logs and player binaries remain outside this package. The standalone checker needs only Python 3.9 or later. Run it inside this folder.

~~~sh
python3 -B recheck.py
~~~
