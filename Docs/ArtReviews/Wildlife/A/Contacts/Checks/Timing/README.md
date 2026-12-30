# Batch A frame times

[All windows](Windows.csv) · [Events and late intervals](Events.csv) · [Paired differences](Pairs.csv) · [Builds and conditions](Sources.json) · [Original records](Evidence.zip) · [Offline check](recheck.py) · [File hashes](SHA256.txt)

- ABaseSThree at `92f30a11b678bcba8308e08b616c8778de9a5fc4`
- AR5 at `0f433d7c3449f85cccd460c21cc364142f9a8df6`

## Frame times

Each row summarizes one standalone run or a subset of it. The 60 FPS budget is 16.67 ms. Times span early Update to the next early Update, including render and present waits. The CSV also counts intervals strictly above 1000/60 ms. Percentiles use nearest rank. Windows overlap and should be read separately.

| Build | Run | Window | Frames | Median ms | p95 ms | p99 ms | Max ms | >16.67 ms |
| --- | --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| ABaseSThree | timeAAct-1-west | West, all | 880 | 8.3251 | 10.5230 | 12.1472 | 32.9172 | 3 |
| ABaseSThree | timeAAct-1-west | Following intervals to 300 ms | 165 | 8.3434 | 11.0753 | 16.7825 | 16.7993 | 2 |
| ABaseSThree | timeAAct-2-west | West, all | 871 | 8.3274 | 12.0476 | 13.6344 | 41.6595 | 6 |
| ABaseSThree | timeAAct-2-west | Following intervals to 300 ms | 167 | 8.3265 | 9.0070 | 17.0283 | 20.7596 | 2 |
| ABaseSThree | timeAAct-3-west | West, all | 883 | 8.3349 | 10.0778 | 12.8984 | 39.6792 | 4 |
| ABaseSThree | timeAAct-3-west | Following intervals to 300 ms | 167 | 8.3261 | 10.1346 | 16.4263 | 16.7345 | 1 |
| ABaseSThree | standard1 | All phases | 5307 | 8.3468 | 11.5911 | 23.5696 | 46.5344 | 86 |
| ABaseSThree | standard1 | Quiet | 1150 | 8.3581 | 11.8537 | 13.2095 | 17.1339 | 3 |
| ABaseSThree | standard1 | Forced repaint | 20 | 41.5917 | 42.1332 | 46.5344 | 46.5344 | 20 |
| ABaseSThree | standard1 | Walk and wade | 40 | 24.9334 | 33.6316 | 39.3911 | 39.3911 | 35 |
| ABaseSThree | standard1 | Direct melee | 6 | 12.9775 | 37.5938 | 37.5938 | 37.5938 | 1 |
| ABaseSThree | standard1 | Paid attacks | 10 | 16.9584 | 21.1316 | 21.1316 | 21.1316 | 6 |
| ABaseSThree | standard2 | All phases | 5302 | 8.3425 | 12.0147 | 24.3610 | 47.7682 | 79 |
| ABaseSThree | standard2 | Quiet | 1157 | 8.3509 | 11.9875 | 13.0730 | 17.1162 | 3 |
| ABaseSThree | standard2 | Forced repaint | 20 | 41.3944 | 42.1579 | 42.2113 | 42.2113 | 20 |
| ABaseSThree | standard2 | Walk and wade | 40 | 24.8992 | 33.3518 | 47.7682 | 47.7682 | 34 |
| ABaseSThree | standard2 | Direct melee | 6 | 9.7680 | 32.5589 | 32.5589 | 32.5589 | 1 |
| ABaseSThree | standard2 | Paid attacks | 10 | 16.8725 | 21.4520 | 21.4520 | 21.4520 | 6 |
| AR5 | timeAAct-1-west | West, all | 846 | 8.3374 | 13.0425 | 14.4929 | 25.5278 | 3 |
| AR5 | timeAAct-1-west | Following intervals to 300 ms | 163 | 8.3362 | 12.9754 | 14.4929 | 20.6120 | 1 |
| AR5 | timeAAct-2-west | West, all | 817 | 8.3559 | 13.2193 | 15.1596 | 42.4608 | 4 |
| AR5 | timeAAct-2-west | Following intervals to 300 ms | 158 | 8.3309 | 13.1644 | 20.4593 | 23.0437 | 2 |
| AR5 | timeAAct-3-west | West, all | 897 | 8.3223 | 9.0079 | 10.5452 | 33.1547 | 3 |
| AR5 | timeAAct-3-west | Following intervals to 300 ms | 171 | 8.3342 | 9.0347 | 16.9482 | 17.0401 | 2 |
| AR5 | standard1 | All phases | 5192 | 8.3369 | 13.0907 | 16.8412 | 56.4757 | 65 |
| AR5 | standard1 | Quiet | 1119 | 8.3425 | 13.0295 | 13.4032 | 16.8412 | 4 |
| AR5 | standard1 | Forced repaint | 20 | 41.7389 | 43.5957 | 56.4757 | 56.4757 | 20 |
| AR5 | standard1 | Walk and wade | 40 | 21.5458 | 33.1777 | 41.4904 | 41.4904 | 32 |
| AR5 | standard1 | Direct melee | 6 | 14.4836 | 41.3429 | 41.3429 | 41.3429 | 1 |
| AR5 | standard1 | Paid attacks | 10 | 16.4454 | 22.7413 | 22.7413 | 22.7413 | 2 |
| AR5 | standard2 | All phases | 5276 | 8.3462 | 12.0070 | 24.4997 | 57.8955 | 77 |
| AR5 | standard2 | Quiet | 1138 | 8.3632 | 12.1350 | 13.2058 | 17.9633 | 5 |
| AR5 | standard2 | Forced repaint | 20 | 41.5260 | 41.7983 | 57.8955 | 57.8955 | 20 |
| AR5 | standard2 | Walk and wade | 40 | 24.9994 | 35.0308 | 39.0371 | 39.0371 | 34 |
| AR5 | standard2 | Direct melee | 6 | 11.0650 | 41.8941 | 41.8941 | 41.8941 | 1 |
| AR5 | standard2 | Paid attacks | 10 | 16.4861 | 24.5022 | 24.5022 | 24.5022 | 4 |

### Matched changes

Each value subtracts the same numbered control from the candidate. A positive time means a longer interval. The final column is the change in the share over 16.67 ms, in percentage points. The first grazer frame and the median of 40 paid steps are listed separately from the whole-run percentiles.

| Candidate | Run | Ran first | Δ p95 ms | Δ p99 ms | Δ first grazer ms | Δ step median ms | Δ late share |
| --- | --- | --- | ---: | ---: | ---: | ---: | ---: |
| AR5 | timeAAct-1-west | control | +2.5195 | +2.3457 | -7.3894 | — | +0.01 |
| AR5 | timeAAct-2-west | control | +1.1717 | +1.5252 | +0.8013 | — | -0.20 |
| AR5 | timeAAct-3-west | candidate | -1.0699 | -2.3532 | -6.5245 | — | -0.12 |
| AR5 | standard1 | control | +1.4996 | -6.7284 | — | -3.3876 | -0.37 |
| AR5 | standard2 | candidate | -0.0077 | +0.1387 | — | +0.1002 | -0.03 |

## Five westward attacks

Each cell gives the interval that contains the direct melee call, with the nested AttackCore time in parentheses. These clocks overlap. Each process opens with the grazer. Later attacks use different animals. The probe checks the occupants after nine frames, waits a second, then samples about 550 ms before the call and 950 ms from it. First use here excludes scene setup and initial preparation of body artwork.

| Build | Run | 01 Grazer | 02 Furrowstalker | 03 Gin Frog | 05 Gecko | 04 Riverwarden | Unfocused |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| ABaseSThree | timeAAct-1-west | 32.9172 (22.1446) | 8.0878 (0.4365) | 16.4105 (3.7886) | 8.2401 (0.6856) | 14.1186 (0.6703) | 0 |
| ABaseSThree | timeAAct-2-west | 41.6595 (23.7001) | 8.0114 (0.8968) | 16.5158 (4.8272) | 12.1890 (1.2280) | 16.6804 (0.5393) | 0 |
| ABaseSThree | timeAAct-3-west | 39.6792 (23.7602) | 16.3242 (1.7668) | 13.4443 (3.6509) | 14.6523 (1.9050) | 16.9483 (0.6524) | 0 |
| AR5 | timeAAct-1-west | 25.5278 (11.6820) | 14.4212 (1.3540) | 16.4660 (4.2216) | 14.8396 (1.5823) | 7.7676 (0.2083) | 0 |
| AR5 | timeAAct-2-west | 42.4608 (24.6004) | 14.3874 (1.5851) | 22.8339 (5.0708) | 14.8613 (1.3200) | 16.1812 (0.6641) | 0 |
| AR5 | timeAAct-3-west | 33.1547 (20.3737) | 7.8409 (1.1123) | 16.3465 (4.8475) | 7.7281 (1.5618) | 14.7827 (0.3652) | 0 |

The staged route uses normal zoom at 1280 × 800 and world seed 65. HP follows 40 → 38 → 34 → 32 → 29 → 22 in the order above. Only the Riverwarden uses roll seed 65 and stands in shallows. The others use 2. The weapon field identifies the traveler’s primary weapon. The probe checks the visible pair, creature roster, standing region, screen positions, population and outcome.

| Baseline run | Fixed tick | Light step | Zone populations in order | Rain recorded | Weather unavailable |
| --- | ---: | ---: | --- | --- | --- |
| timeAAct-1-west | 3610 | 0/20 | 2317, 2317, 2709, 2274, 2709 | 03W, 04W | 05W |
| timeAAct-2-west | 3610 | 0/20 | 2317, 2317, 2709, 2274, 2709 | 03W, 04W | 05W |
| timeAAct-3-west | 3610 | 0/20 | 2317, 2317, 2709, 2274, 2709 | 03W, 04W | 05W |

The A route is recorded in observer.json. The three D route hashes in the build receipt describe other files. For these attacks, zero in Events.csv denotes the start of the interval containing the call. “Following intervals to 300 ms” counts subsequent frames that start before 300 ms. No per-frame pose or actual impact time was read back.

## Standard route

All 13 phases run at 1920 × 1080. The probe uses seed 65 and three zoom steps after transitions. Quiet combines start, shore, rain, night and crowd. Move isolates 20 wades at the shore and 20 walks in the grove. Each advances the clock by ten ticks. Direct melee is six player attacks against a Gin Frog. Dagger and sword each account for five paid inputs against a hostile Gin Frog. The deliberate full repaint test has 20 invalidations. Event offsets start at each phase boundary.

The checker compares zone order, player coordinates, ticks, active view counts and event tallies. Standard logs do not record foreground focus, full rosters, per-frame weather or the identity of any counterattacker. The probe accepts background input. A movement hitch alone cannot establish an attack cost.

None of the recorded walk or wade steps registered time in AttackCore.

The original logs include thread finalization or ComputeBuffer disposal warnings. Sources.json records the counts per run. Their effect on the sampled intervals is unknown.

## Recheck

The run timestamps in Sources.json are UTC. A process observer periodically sampled other Unity batch work and frame studies. Activity between checks remains possible. The archive includes selected player log lines and original log digests. The checker can reproduce the tables from these records. The full private logs and player binaries remain outside this package. The standalone checker needs only Python 3.9 or later. Run it inside this folder.

~~~sh
python3 -B recheck.py
~~~
