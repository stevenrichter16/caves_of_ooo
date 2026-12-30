# C wildlife frame intervals

[All windows](Windows.csv) · [Every event and interval over 16.67 ms](Events.csv) · [Builds and conditions](Sources.json) · [Original intervals, roster and observer records](Evidence.zip)

Unity sampled early Update to early Update on the standalone player, including render and present waits. Times are milliseconds. Percentiles use nearest rank. The final column counts intervals strictly over 16.67 ms. The CSV also reports the exact 60 Hz threshold. Overlapping views of a run must be read separately.

| Build | Run | Window | Frames | Min | Median | p95 | p99 | Max | >16.67 |
| --- | --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| CBaseS | timeCAct-1-west | west-all | 899 | 7.5357 | 8.3314 | 8.7546 | 9.1910 | 41.6010 | 3 |
| CBaseS | timeCAct-1-west | west-before | 334 | 7.6215 | 8.3282 | 8.7528 | 8.9416 | 9.1910 | 0 |
| CBaseS | timeCAct-1-west | west-trigger | 5 | 7.5631 | 7.8036 | 41.6010 | 41.6010 | 41.6010 | 2 |
| CBaseS | timeCAct-1-west | west-0to300 | 174 | 7.5631 | 8.3358 | 8.9275 | 17.0294 | 41.6010 | 3 |
| CBaseS | timeCAct-1-west | west-after300 | 391 | 7.5357 | 8.3309 | 8.7116 | 9.1609 | 9.2342 | 0 |
| CBaseS | timeCAct-1-west | west-later-triggers | 4 | 7.5631 | 7.7578 | 17.0294 | 17.0294 | 17.0294 | 1 |
| CBaseS | timeCAct-2-west | west-all | 902 | 7.4244 | 8.3247 | 9.1294 | 9.2536 | 33.3594 | 2 |
| CBaseS | timeCAct-2-west | west-before | 333 | 7.4244 | 8.3286 | 9.1229 | 9.2537 | 9.2683 | 0 |
| CBaseS | timeCAct-2-west | west-trigger | 5 | 7.6613 | 7.6966 | 33.3594 | 33.3594 | 33.3594 | 1 |
| CBaseS | timeCAct-2-west | west-0to300 | 180 | 7.5059 | 8.3292 | 9.1265 | 16.8012 | 33.3594 | 2 |
| CBaseS | timeCAct-2-west | west-after300 | 389 | 7.4503 | 8.3226 | 9.1401 | 9.2358 | 9.4528 | 0 |
| CBaseS | timeCAct-2-west | west-later-triggers | 4 | 7.6613 | 7.6917 | 8.0963 | 8.0963 | 8.0963 | 0 |
| CBaseS | standard1 | standard-all | 5408 | 6.6758 | 8.3342 | 9.0015 | 21.4439 | 50.0769 | 76 |
| CBaseS | standard1 | quiet | 1196 | 7.0150 | 8.3313 | 8.9888 | 9.6136 | 21.4581 | 1 |
| CBaseS | standard1 | repaint-events | 20 | 41.0167 | 41.3501 | 46.5217 | 50.0769 | 50.0769 | 20 |
| CBaseS | standard1 | wade-events | 20 | 16.6642 | 24.8945 | 33.7077 | 45.2617 | 45.2617 | 19 |
| CBaseS | standard1 | move | 40 | 16.6642 | 24.9901 | 33.7077 | 45.2617 | 45.2617 | 39 |
| CBaseS | standard1 | walk-events | 20 | 20.3363 | 25.0001 | 29.5996 | 41.5907 | 41.5907 | 20 |
| CBaseS | standard1 | melee-events | 6 | 7.8744 | 12.4710 | 41.6196 | 41.6196 | 41.6196 | 1 |
| CBaseS | standard1 | door-events | 12 | 16.1300 | 16.6443 | 21.4439 | 21.4439 | 21.4439 | 5 |
| CBaseS | standard1 | stride-events | 16 | 11.9191 | 13.0125 | 16.7511 | 16.7511 | 16.7511 | 3 |
| CBaseS | standard1 | paid-turns | 10 | 12.4934 | 16.6894 | 21.3889 | 21.3889 | 21.3889 | 6 |
| CR5 | timeCAct-1-west | west-all | 872 | 6.9655 | 8.3345 | 10.8971 | 13.8028 | 49.0666 | 5 |
| CR5 | timeCAct-1-west | west-before | 318 | 6.9655 | 8.3361 | 11.8047 | 13.4831 | 16.7917 | 1 |
| CR5 | timeCAct-1-west | west-trigger | 5 | 8.3379 | 14.9751 | 49.0666 | 49.0666 | 49.0666 | 2 |
| CR5 | timeCAct-1-west | west-0to300 | 170 | 7.4790 | 8.3356 | 11.3446 | 16.8028 | 49.0666 | 4 |
| CR5 | timeCAct-1-west | west-after300 | 384 | 7.1889 | 8.3316 | 9.1775 | 13.0849 | 13.7512 | 0 |
| CR5 | timeCAct-1-west | west-later-triggers | 4 | 8.3379 | 11.7101 | 16.8028 | 16.8028 | 16.8028 | 1 |
| CR5 | timeCAct-2-west | west-all | 869 | 7.3762 | 8.3596 | 11.5552 | 13.6253 | 41.7949 | 2 |
| CR5 | timeCAct-2-west | west-before | 317 | 7.3762 | 8.4095 | 11.8787 | 13.1238 | 16.0717 | 0 |
| CR5 | timeCAct-2-west | west-trigger | 5 | 7.9426 | 13.5977 | 41.7949 | 41.7949 | 41.7949 | 1 |
| CR5 | timeCAct-2-west | west-0to300 | 174 | 7.5054 | 8.3474 | 10.0565 | 16.5769 | 41.7949 | 1 |
| CR5 | timeCAct-2-west | west-after300 | 378 | 7.4554 | 8.3370 | 11.2848 | 12.1211 | 17.0720 | 1 |
| CR5 | timeCAct-2-west | west-later-triggers | 4 | 7.9426 | 10.9930 | 16.4241 | 16.4241 | 16.4241 | 0 |
| CR5 | standard1 | standard-all | 5256 | 7.0069 | 8.3345 | 12.6534 | 24.7033 | 50.0950 | 79 |
| CR5 | standard1 | quiet | 1157 | 7.2217 | 8.3377 | 11.9036 | 13.3893 | 16.6948 | 1 |
| CR5 | standard1 | repaint-events | 20 | 40.7587 | 41.7837 | 50.0709 | 50.0950 | 50.0950 | 20 |
| CR5 | standard1 | wade-events | 20 | 16.0467 | 25.0083 | 33.2338 | 37.0930 | 37.0930 | 18 |
| CR5 | standard1 | move | 40 | 16.0467 | 24.8662 | 33.2338 | 40.9325 | 40.9325 | 38 |
| CR5 | standard1 | walk-events | 20 | 19.8146 | 24.8462 | 25.7836 | 40.9325 | 40.9325 | 20 |
| CR5 | standard1 | melee-events | 6 | 8.2724 | 15.5028 | 41.5096 | 41.5096 | 41.5096 | 1 |
| CR5 | standard1 | door-events | 12 | 16.4707 | 16.9420 | 23.9109 | 23.9109 | 23.9109 | 9 |
| CR5 | standard1 | stride-events | 16 | 7.4158 | 15.7292 | 17.4130 | 17.4130 | 17.4130 | 3 |
| CR5 | standard1 | paid-turns | 10 | 16.4255 | 16.6986 | 24.9048 | 24.9048 | 24.9048 | 6 |

## Westward strikes at 1280 × 800

Each standalone run starts with the Viper. The other animals each attack once later in the same process. The five staged attacks use seed 65, tick 3610, roll seed 2 and normal zoom. The direct resolver keeps the world clock fixed. The table gives the interval containing the call, followed in parentheses by its nested AttackCore time. These timers overlap. The first 300 ms group includes the entire interval that crosses 300 ms. Before collecting data the probe waits nine frames for the scene, checks its occupants and waits one more second. The first strike excludes the initial cost of preparing the artwork. The probe has no per-frame pose readback.

| Build | Run | Viper | Sari Snake | Scorpion | Magpie | Reedfrog | Unfocused samples |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| CBaseS | timeCAct-1-west | 41.6010 (24.7519) | 7.7120 (1.3476) | 7.8036 (0.9811) | 7.5631 (0.9317) | 17.0294 (1.4032) | 0 |
| CBaseS | timeCAct-2-west | 33.3594 (20.6136) | 7.6613 (1.7047) | 8.0963 (0.5269) | 7.6868 (1.0003) | 7.6966 (0.6512) | 0 |
| CR5 | timeCAct-1-west | 49.0666 (29.0421) | 8.3379 (1.3773) | 14.9751 (1.4410) | 8.4451 (0.4053) | 16.8028 (2.0024) | 0 |
| CR5 | timeCAct-2-west | 41.7949 (28.3134) | 13.5977 (2.2865) | 7.9426 (1.2684) | 8.3882 (0.4358) | 16.4241 (1.9965) | 0 |

The attack manifest is the literal C route in observer.json, verified by its SHA-256 digest. The older D route hashes in the build metadata describe different files. DTime runs through FieldWork with no recording or comparison.

## Standard route at 1920 × 1080

All 13 phases are included. The five quiet windows are start, shore, rain, night and crowd. Movement isolates the 20 paid wades and 20 paid walks, each advancing the clock by ten ticks. The dagger and sword each spend five world turns. Direct melee is a separate six-strike test. No focus counter was recorded here. IgnoreFocus accepts inputs in the background. It does not establish foreground status.

## Checks

Per-run source records include probe digests, observer intervals, setup and completed outcomes. A process observer sampled competing Unity sessions periodically. It cannot rule out activity between checks. A long interval alone does not identify a cause. Events.csv gives zero-based row numbers. Its offset is measured from the start of the trigger interval for a direct animal attack, or the start of that phase for the standard route.

- CBaseS at `98f77bee1e109a49821146b3f955f703e1082c62`
  - 6000.3.4f1 Apple M5 Apple M5 Metal 1280x800 quality=5 sync=1 target=-1 clockHz=10000000 mode=Flat16x24 compare=False
  - 6000.3.4f1 Apple M5 Apple M5 Metal 1920x1080 quality=5 sync=1 target=-1 clockHz=10000000 mode=Flat16x24 compare=False
- CR5 at `5e65468bc0ad99cc5ef0005b50eac7cc8d319a80`
  - 6000.3.4f1 Apple M5 Apple M5 Metal 1280x800 quality=5 sync=1 target=-1 clockHz=10000000 mode=Flat16x24 compare=False
  - 6000.3.4f1 Apple M5 Apple M5 Metal 1920x1080 quality=5 sync=1 target=-1 clockHz=10000000 mode=Flat16x24 compare=False
