# W08 · The common lantern moth in dust

[Timed gameplay comparison](Replay.mp4) · [Native frames](Gameplay.png) · [4× detail](Detail.png) · [Original source study](Study.md)

**Keep the tapered line for review.** The dark body now separates the two pale wings through contact and compression. I can follow the eye toward the traveler most easily on the eastward hit. The westward hit still fades in the heaviest dust. The miss reads more clearly too, though the traveler’s chest stripe also disappears in BR9. The line alone cannot explain that improvement.

The film and native pairs show BR8 above BR9. The order is westward hit, eastward hit and westward miss. The seven stills run from the previous pose to the return to rest. In the detail, each pair has BR8 on the left and BR9 on the right. The pairs show onset, compression and release.

| Shot | BR8 captured | Original BR7 forecast | Forecast using BR8 dust | BR9 captured |
| --- | ---: | ---: | ---: | ---: |
| 08CW · west | 20.5 | 42 | 42 | 42 |
| 08CE · east | 23.5 | 73 | 51 | 62 |
| 08CM · miss | 25.5 | 95 | 75 | 82 |

The table gives the mean grayscale difference between the last two body pixels and the wing directly below at sample 18. Dust varied between recordings. The original projection matched west and overestimated east and miss. Throughout the first two poses, each BR9 sample separated the wing more strongly than any BR8 sample for that shot.

**Method.** BR8 `030df1808` and BR9 `706c8a3c6` use the [same scene](Study.md). Both hits cost the traveler 2 HP each. Both misses cost zero. I checked the HUD, lossless frames and timestamps. The silent clip aligns the event at native size and samples the recorded wall times at 60 fps. This informed review covers these three staged exchanges. A fresh recognition test remains open.

[Rebuild the comparison](gameplay.py) with the BR8 and BR9 capture folders, Pillow, zstd and FFmpeg.
