# Paths through the wood

At play size, find the traveler and the next opening. Can you see where
the ground has worn thin, and still find the way when the trail disappears?

[Interactive comparison](Trails.zip) · [Walk the wood](Trails.mp4) ·
[Cross the boundary](Boundary.mp4) · [All measurements](Samples.zip)

The [five landmark trees](Anchors/README.md) use these trails as their
baseline. The new comparisons keep fog on and include the Bell Tree
warning from either side of the sight boundary.

Extract the comparison and open **Trails.html** offline. Select **Trails**
on the map and choose **Compare**. Look at the player view first, then
switch to **Full chunk** to see how the openings fit together. **Night**
shows the same places after dark. The [site list](Sites.tsv) gives the
coordinates of all 35 wilderness locations on seed 65.

![Five paired Unity views of an open nave, a faint trace, a return around shelves, a cart lane and a bend](Branches.jpg)

## What to look for

| Where | At normal zoom |
|---|---|
| 0.5.0 · The long nave | Two ranks of columns lead to the spring across an uninterrupted floor of moss. |
| 7.5.0 · The far ledges | A footfall vanishes in shadow. Pick it up again at the shelves. |
| 7.4.0 · The outer shelves | The short trail curves around the outside of the fungus. Both ends lie inside the clearing. |
| 1.1.0 · The cart lane | The heaviest wear sits between the two working plots. It stops short of the trees. |
| 3.9.0 · The south bend | The broad entrance narrows as it turns east between the raised banks. |

Every exit still has a dry approach. The first pass put road texture
across almost all of that ground. Separating wear from access let the
landmarks carry more of the navigation. Seven clearings have no trail,
three have only a local track, eleven have one worn entrance, eleven
join two entrances and three have a fork. Other seeds can also carry
two independent bends in one clearing.

The plan retains the four local formations, twelve layouts and two
isolated elders on this seed. The [design notes](../../../../GROVELANDS-COMPOSITION.md)
explain the regional rules and save behavior. Previously generated
unmarked floors and authored locations keep their own treatment.

## In play

The interactive comparison and the sheet above start at `e1dc9f55e`,
the first regional composition. The [daylight](Day.jpg) and
[night](Night.jpg) boards start earlier at `7a93e8c36`, before the
overhaul. Both compare against `0010494db`. All 140 view records match
on location, position, view and time. Fog lifts only in the survey.
The [daylight atlas](Atlas.jpg) and [night atlas](NightAtlas.jpg)
show all 35 layouts.

The [seven walks](Trails.tsv) use the game's player, normal sight and
movement inputs. Each shot begins at its own starting point. There are
135 moves and four attacks at the end of the night walk. The
[continuous crossing](Boundary.tsv) starts at 6.3.0, enters 7.3.0 at
frame 133, climbs onto the bridge at 304 and returns to ground at 475.
Both films use the 1456 × 904 play area from a 1920 × 1080 Unity player,
cropped at gameplay scale, recorded separately from timings at 24 fps.

[Matched steps](Steps.jpg) show the early bank occlusion and fruit draw
order beside the fixes at 2×. The [one-step study](OneStep/README.md)
compares the proximity treatments. The game uses B. The mint edge at the
base of a visible neighbor indicates proximity, including diagonals.
The ring under the traveler and the reach of actions stay unchanged.

## Checks

- **Travel.** Of 3,053 matched locations across 84 seeds, 268 had a
  missing bank or failed the approach or interaction checks before the
  overhaul. None did after it. A further 7,858 locations across 216 other
  seeds and 877 native Mac locations passed. The larger standalone
  surveys used recorded Unity zone hashes. A repeat of 290 locations
  after the trail revision matched all 21 physical summary fields.
- **Sight.** Across 5,720 matched entrance samples, median visibility
  in a clipped 39 × 17 window rose from 84% to 92%. Samples with less
  than half visible fell from 335 to 12. This isolates obstruction using
  a long sight radius. The normal sight boards show what the player sees.
- **Edges.** All 920 shared boundaries in 871 locations across 24 seeds
  agreed on traffic. All 36 pairs on seed 65 matched at pixel level at
  a pressure of 178/255 or above. Worn cores measured 11, 17, 29 or 45
  native pixels across. About 0.5% of core pixels feathered outside the
  reserved opening. All stayed within one adjoining cell.
- **Tests.** The targeted Unity run had 2,077 passes and zero failures.
  Three Sodden allocation tests were inconclusive because the counter
  missed the positive control. The standalone recorded-hash run passed
  187 of 187. Five Bower Depot cases failed in both earlier stock .NET
  runs and passed with Unity and its recorded hashes. See `tests.tsv`
  in the measurements for individual results.

## Frame pacing

[How to reproduce](../../../../../Tools/FrameStudy/README.md#regional-walks)
· [Raw frames, checks and summaries](Samples.zip)

Apple M5, Metal, Unity 6000.3.4f1, Flat16x24, quality 5, VSync 1,
1920 × 1080. Three launches per formation, each with 28 moves by day
and again at night. Walk includes intervals between inputs. Step
includes just the 672 frames that changed cell in each revision. All
day and night camera traces matched across the three builds.

| Pass | Walk FPS | Walk p95 ms | Walk p99 ms | Step p50 ms | Step p95 ms | Steps over 16.67 ms | Over 33.33 ms |
|---|---:|---:|---:|---:|---:|---:|---:|
| Before | 112.7 | 9.301 | 25.044 | 24.629 | 30.358 | 551 | 15 |
| First layout | 111.9 | 9.236 | 25.164 | 24.823 | 33.742 | 582 | 53 |
| Revised trails | 113.3 | 9.223 | 24.984 | 22.239 | 33.258 | 483 | 30 |

The average leaves room above 60 FPS, but movement still misses the
16.67 ms budget. These are sessions on an active desktop. Treat small
differences cautiously. One earlier baseline attempt deviated from the
route and is stored separately from the accepted samples.

The fruiting wall at 7.5.0 accounts for 21 of the 30 revised steps
over 33.33 ms. Its median tilemap writes per step went from 89 before
the overhaul to 603.5 on the first layout and 604 on the revised trails.
The corresponding environment times were 3.72, 11.85 and 10.15 ms.
That spike was already present with the first layout. Keep this route
as a stress case for visibility changes around the shelves.

The brush runs when a location's ground is prepared. Across five warm
passes of all 35 locations, the wear stage alone took 1.41 ms at the
median and 3.89 ms at p95. That measurement excludes the rest of entry
and the cost of presenting the completed ground.

**Review scope.** This was an informed self-review. At the original
zoom, the upper bank now clears the moving hood and the narrow western
trail is faintest in the shade at 7.5.0. The shelves make the next
opening visible there. The floor is easiest to read by day. Untested
conditions include independent blind recognition, every weather state
and visual coverage of all 300 seeds. The guide and survey views are
review tools. Neither ships with the gameplay change.
