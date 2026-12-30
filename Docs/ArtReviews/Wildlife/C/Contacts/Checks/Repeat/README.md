# C wildlife frame intervals

[All windows](Windows.csv) · [Every event and interval over 16.67 ms](Events.csv) · [Builds and conditions](Sources.json) · [Original intervals, roster and observer records](Evidence.zip)

Unity sampled early Update to early Update on the standalone player, including render and present waits. Times are milliseconds. Percentiles use nearest rank. The final column counts intervals strictly over 16.67 ms. The CSV also reports the exact 60 Hz threshold. Overlapping views of a run must be read separately.

| Build | Run | Window | Frames | Min | Median | p95 | p99 | Max | >16.67 |
| --- | --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| CBaseS | timeCAct-3-west | west-all | 841 | 7.1840 | 8.3405 | 13.0764 | 15.0560 | 49.6230 | 3 |
| CBaseS | timeCAct-3-west | west-before | 310 | 7.2171 | 8.3430 | 13.0764 | 13.5157 | 16.0222 | 0 |
| CBaseS | timeCAct-3-west | west-trigger | 5 | 13.6544 | 16.5241 | 49.6230 | 49.6230 | 49.6230 | 2 |
| CBaseS | timeCAct-3-west | west-0to300 | 167 | 7.3868 | 8.3297 | 13.6544 | 17.5686 | 49.6230 | 3 |
| CBaseS | timeCAct-3-west | west-after300 | 364 | 7.1840 | 8.3428 | 12.9907 | 13.7594 | 15.9148 | 0 |
| CBaseS | timeCAct-3-west | west-later-triggers | 4 | 13.6544 | 15.3162 | 16.6829 | 16.6829 | 16.6829 | 1 |
| CBaseS | standard2 | standard-all | 5344 | 4.9169 | 8.3350 | 10.6649 | 23.3456 | 56.3838 | 69 |
| CBaseS | standard2 | quiet | 1177 | 7.1745 | 8.3358 | 9.2893 | 13.1817 | 17.0026 | 1 |
| CBaseS | standard2 | repaint-events | 20 | 40.8571 | 41.7394 | 43.8197 | 56.3838 | 56.3838 | 20 |
| CBaseS | standard2 | wade-events | 20 | 16.6264 | 24.9623 | 33.1347 | 40.9083 | 40.9083 | 19 |
| CBaseS | standard2 | move | 40 | 16.6264 | 24.8269 | 33.1347 | 40.9083 | 40.9083 | 39 |
| CBaseS | standard2 | walk-events | 20 | 16.7351 | 24.8151 | 27.1433 | 40.2786 | 40.2786 | 20 |
| CBaseS | standard2 | melee-events | 6 | 8.1736 | 8.5755 | 40.1355 | 40.1355 | 40.1355 | 1 |
| CBaseS | standard2 | door-events | 12 | 15.6834 | 16.5530 | 16.7771 | 16.7771 | 16.7771 | 3 |
| CBaseS | standard2 | stride-events | 16 | 8.3834 | 15.9196 | 18.5576 | 18.5576 | 18.5576 | 1 |
| CBaseS | standard2 | paid-turns | 10 | 8.0121 | 16.4517 | 24.8969 | 24.8969 | 24.8969 | 3 |
| CR5 | timeCAct-3-west | west-all | 876 | 7.1346 | 8.3666 | 11.3543 | 12.2513 | 40.9555 | 4 |
| CR5 | timeCAct-3-west | west-before | 322 | 7.1346 | 8.3947 | 11.1328 | 12.0303 | 12.3685 | 0 |
| CR5 | timeCAct-3-west | west-trigger | 5 | 7.4945 | 7.9662 | 40.9555 | 40.9555 | 40.9555 | 1 |
| CR5 | timeCAct-3-west | west-0to300 | 173 | 7.4531 | 8.3502 | 11.8469 | 17.4047 | 40.9555 | 3 |
| CR5 | timeCAct-3-west | west-after300 | 381 | 7.3617 | 8.3478 | 10.7972 | 11.9744 | 16.9186 | 1 |
| CR5 | timeCAct-3-west | west-later-triggers | 4 | 7.4945 | 7.8292 | 16.1004 | 16.1004 | 16.1004 | 0 |
| CR5 | standard2 | standard-all | 5230 | 7.0982 | 8.3393 | 12.7394 | 24.1632 | 54.8393 | 90 |
| CR5 | standard2 | quiet | 1152 | 7.1963 | 8.3333 | 12.0843 | 13.3749 | 21.6594 | 4 |
| CR5 | standard2 | repaint-events | 20 | 41.1193 | 45.3503 | 46.5542 | 54.8393 | 54.8393 | 20 |
| CR5 | standard2 | wade-events | 20 | 16.5221 | 28.4346 | 36.0260 | 46.2562 | 46.2562 | 19 |
| CR5 | standard2 | move | 40 | 16.5221 | 25.0345 | 36.0260 | 46.2562 | 46.2562 | 39 |
| CR5 | standard2 | walk-events | 20 | 16.7492 | 24.7695 | 30.9430 | 36.9330 | 36.9330 | 20 |
| CR5 | standard2 | melee-events | 6 | 11.9072 | 12.9506 | 42.5674 | 42.5674 | 42.5674 | 1 |
| CR5 | standard2 | door-events | 12 | 15.7033 | 19.9662 | 21.7545 | 21.7545 | 21.7545 | 9 |
| CR5 | standard2 | stride-events | 16 | 11.7826 | 13.1699 | 17.0173 | 17.0173 | 17.0173 | 3 |
| CR5 | standard2 | paid-turns | 10 | 13.1736 | 18.4520 | 24.7671 | 24.7671 | 24.7671 | 6 |

## Westward strikes at 1280 × 800

Each standalone run starts with the Viper. The other animals each attack once later in the same process. The five staged attacks use seed 65, tick 3610, roll seed 2 and normal zoom. The direct resolver keeps the world clock fixed. The table gives the interval containing the call, followed in parentheses by its nested AttackCore time. These timers overlap. The first 300 ms group includes the entire interval that crosses 300 ms. Before collecting data the probe waits nine frames for the scene, checks its occupants and waits one more second. The first strike excludes the initial cost of preparing the artwork. The probe has no per-frame pose readback.

| Build | Run | Viper | Sari Snake | Scorpion | Magpie | Reedfrog | Unfocused samples |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| CBaseS | timeCAct-3-west | 49.6230 (32.0394) | 13.6544 (1.2365) | 16.5241 (2.4402) | 14.1083 (0.9688) | 16.6829 (1.1697) | 0 |
| CR5 | timeCAct-3-west | 40.9555 (29.4651) | 7.9662 (0.9621) | 7.6921 (0.6599) | 7.4945 (0.7867) | 16.1004 (1.0016) | 0 |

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
