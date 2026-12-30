# Common lantern moth · Private contact trial

[Real-time comparison](Replay.mp4) · [Without numbers](NoNumbers.png) · [Native frames](Gameplay.png) · [4× detail](Detail.png) · [Drawing study and patch](Study.md)

**The westward hit is clearer. Keep the eastward hit open.** The pale forefoot now reaches the traveler from the right with a dark underside. Both wing spots remain separate through compression. From the left, the eye is clearer but the traveler’s pack still hides the tip. At normal size the near wing can still look like dust. A fresh viewer should identify the attacker and point of contact in the eastward shot before selection.

The film and strips show BR9 `706c8a3c6` above the private trial `eeebb4768`, in order of west hit, east hit and west miss. Each enlarged pair has the trial on the right. The crops without numbers retain the actual traveler reaction.

| At the event | BR9 | Forecast | Trial |
| --- | ---: | ---: | ---: |
| West eye against its underside | 0 | 56 | 61 |
| West forefoot tip | 19 | 55.5 | 67.5 |
| East eye against its underside | 1 | 92 | 55 |
| East visible wrist | 80 | 99 | 60 |
| West miss wrist | 24 | 102 | 62 |

Values compare neighboring vertical pixels on a 0–255 grayscale at sample 18. Dust varies across runs. Both hits still take 2 HP each. The miss leaves daylight between the forefoot and the traveler and takes zero HP.

**Evidence.** World seed 65, tick 3610, Overworld.2.3.0. The moth is at (20, 8). Combat seeds are 2 for hits and 14 for the miss. I checked the HUD and lossless 1280 × 800 frames. The [comparison script](gameplay.py) verifies the six raw streams and aligns the silent replay to the attack at 60 fps. The trial miss has a 366.6 ms recording gap from sample 33 to 34. The replay holds the last recorded pose through that interval. Exact recovery timing remains unverified.

This is informed review of a private study. [The patch](Nightline.patch) preserves every alpha mask and all Grove pixels. No production choice follows from this comparison.

## Retest and disposition

[Full trial](Plain.mp4) · [Second take](Repeat/RealTime.mp4) · [Independent read](Read.md) · [Repeated poses](Repeat/Poses.png)

The first [miss](Actions.csv) jumped from a lifted pose to +608.25 ms on the first submitted frame past the 300 ms release. The [repeated miss](Repeat/Actions.csv) submitted all five windows over 21 active frames and showed the body at +308.36 ms. The largest active interval in that miss was 50.002 ms. Neither the turn duration nor the drawings changed between takes. The second take isolates the gap to that recording.

The unkeyed reader distinguished a cream moth or butterfly, two landings and a short pass without the numbers. The darker underside helped westward contact. The same reader slightly preferred BR9 on the opposite hit and the miss. Keep the patch in the study. Test one continuous, wider forepart against the pack under matched dust before promoting any version. No idle or Grove changes.
