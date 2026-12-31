# A second look at The Beating

Local branch `feature/beating-composition-and-feedback`. The comparison starts at [Salt and shade](../Five/README.md), revision `5ea4c1486d6132af85c227cd3036c94470d4c86b`. Terrain and lighting are at `d78b1a2c0`. Moving actors and readouts are at `1a6370e48`. The performance worktree is independent. These are review candidates.

At normal zoom find the hood and danger first, then the next dry step and the cut in the rise. A traveler should be able to say where relief starts before the HUD confirms it. With that settled, look for three different stories in the marks left by wind, water and people.

## Initial read

Three AI reviewers saw unlabeled footage or stills first. They knew the project standards and some desert context. This is informed critique. There has been no fresh human test.

- **Pixel artist** saw the giant impression as a feather or fern. In grayscale the right stair lost its top edges at night and the red hem disappeared into shade. The scorpion's pincers washed out. Crops suggested pits.
- **Animator** followed the dry edge west. In the 24 fps walk the warning trailed a moving scorpion by three cells at 41 seconds. The sting appeared to land after the hood reacted. At 23.5–25 seconds the identical masonry gave little indication which resting place offered protection.
- **Art director** remembered the tiny patch of shade on a vast shelf. The fringe and fire looked like the same stall four times. The well and people were an incentive to turn, the dry gap was clear, and the traveler was easy to find.

Baseline seed 65, Mac Metal, 1920×1080, Flat16×24, camera 14.3438. At the player's request **fog of war is off for development and testing**. In the isolated recorder set `COO_DESIGN=1` on both revisions. Check the recorder's design marker, all 2,000 ground cells and the upper sheet. [Still marks](Frames.tsv) and [close checks](Joins.tsv) use the normal camera. Label the 28.6875 surveys separately. Do not change the game's visibility rules or personal saves.

[Play](Play.tsv) uses the same save across seven takes, ending the night crossing before the lethal exchange. The [controlled paired miss](../Five/Dodge.tsv) starts separately with increased dodge and a fixed hound random stream. [Roadless stand](Stand.tsv) uses seed 314. The first ordinary-sight review predates the request. Owner disclosure tests in EditMode still exercise visibility loss in isolation.

## Priorities

1. Follow a disclosed attacker, keep the threat visible through the weather and read impact at normal speed. Preserve real action and contact timing.
2. Distinguish a protected wall return, exposed roll, crop substrate, red station hem, real steps, old screens and the material beneath them. Check other owners of each drawing.
3. Refine the six crossings together. Preserve quiet tops, the singular impression, night brine, the shore and the actual geography. Compare the same route across low light, rain and full sun.
4. Recheck in color, grayscale and smaller views. Verify movement, removal, disclosure rules, cost and the changed states separately from aesthetic judgments.

## Roadless stands

The player singled out the 62 cacti at 11,16 in seed 314. Keep this discovery scarce. [The regional brief](../../../BEATING-COMPOSITION.md#roadless-cactus-stands--december-31-2026) records the requirement for exclusive resources. No harvesting or item distribution belongs to this visual pass.

The seed 314 approach follows a 36-step arc from (40,11) to (35,15). The comparison matched all 429 frames of command and simulation logs, including the encounter trace. The six new silhouettes fit the existing six slots, with waxy ribs, dry crowns and clear gaps between arms. Check the planted beds in the rain separately from wild cacti. A soil mark survives the crop that grew on it.

[Native clusters, silhouettes and values](Native.png) · [The previous and revised cacti beside the cultivated forms](Thorns.png)

## Iteration log

- **Light.** Compared three isolated builds at the same 74 marks. Took the cool slit of dawn from the first and a copper, dustier dusk from the third. A broad cloud study reduced median brightness in the rainy bay from 110 to 95. Dropped that wash. Kept high sun and the blue night. Paved streets, worked salt, open sand and brine need separate values even under one sky.
- **Regional walk.** Tested the street slipping under sand, paired lanes widening at a bay, exposed dune shoulders, an undisturbed pan, a protected wall return in the barrens and an angled mineral stain across one bank of a lens. A sharp vertical edge appeared where an older salt transition was overwritten. Compositing the bank after the shared boundary brought the mean change across column 32 down from 6.25 to 0.74 channel levels in the 16,14 wide view.
- **Informed second read.** Three AI reviewers saw 20 stills or a 1,367-frame gameplay reel. They could follow the moving warning, read the first sting and distinguish broken cords from shelter. Two mistook side access for damage to the wall. The protected cell resembled a trough at night. The same guarded room recurred in three formations. A low mint cue crossed the eyes. An old poison number covered the hood at frames 507–515 and the first missed bite caught the pack at frame 1314.
- **Focused corrections.** Put the bank cue behind the traveler in the low cutaway. Reserved a clear row above a real stair or raised floor for damage text. Both changes are visible in the replay. The first attempt at narrowing the missed bite still touched the pack. Shortening the reaching wrist as well as the muzzle opened a gap on the second pass. Kept the side cuts visibly shallower than the front stair. On the next read the exposed bedroll stayed distinct from the recess at night.

## Sand against the wall

The player called out a row of yellow dashes at the base of the guarded court. Replayed the [same room](Drifts.tsv) at 17,14, especially outer (12,17), and [walked the south face](BankWalk.tsv). These close comparisons start with the earlier candidate the player saw. The regional comparison starts at the branch revision above.

The first change gave the drift volume but looked like a little ramp. The next carried a short steep shoulder into a long shallow tail. The high point buries part of the lowest course. Its toe continues on the ground under passing feet. Pull back at a break, leave the post square, and keep the remainder of the wall visible. In the last pass I broke the little staircase of highlights. The salt case at 18,14 keeps its own flat encrustation.

Two informed reviewers preferred this profile on the matched crops. I checked isolated ends, corners and lengths of exposed wall across [31 more views](Courses.tsv). A low sun showed a second problem. The shadows formed a row of teeth, one triangle per block. Projecting the course as a continuous face with the existing four samples closed those gaps. [The GPU fixture](WallCasts.tsv) measures the result from both sides. Removing the last block frees the last four rows. Concealing the caster or receiver removes the cast. The separate [light probe](Radiance.tsv) checks the corners of the shadow, real water and an upper deck.

![The same guard room at high sun and at night](Drift.png)

[One shadow across a continuous wall at dawn and late sun](Cast.png)

## Beneath the wheel ruts

The player wants a commonplace impression of carts on earth. The evidence for older engineering should be easy to miss. See [the regional direction](../../../BEATING-COMPOSITION.md#under-the-wheel-ruts). The existing RoadStone description already mentions packed earth over old stone. No extra narrator, named civilization or new interaction was needed.

| Place | What to watch for |
| --- | --- |
| 7,17 | The cart line forks on the way to the courtyards. Bare earth and wheel wear carry the junction. |
| 19,13 | Lanes broaden at a working bay. The yard, well and patched cloth still draw the eye. |
| 6,18 and 19,12 | Short, tight joints cross the exposed stone on one approach at each place. The edges fracture before they sink back into earth. The rooms retain their existing floors. |
| 3,17 | Evenly spaced sockets and a long straight return follow a different angle from the occupied ruins. Wind changes the legibility. The marks stay put. A sand cell is still sand. |

The first road still read as yellow squares. A softer revision had too clean an edge. The last one separates the barely visible packed surface from the thinner meandering ruts. Two fixed addresses in the 13 ruin fields can show the old work. The actual run follows the seeded road, away from the room floor. The other eleven fields and twelve caravan roads do not receive that detail. [Street marks](Street.tsv) cover all 25 and repeat selected sites across dawn, high sun, sunset, night and rain. [The cart walk](OldRoadWalk.tsv) moves east at both sites.

![The common road, cut stone and buried footprint in high sun](OldRoad.png)

![The same marks after dark](OldRoadNight.png)

### Choosing the buried shape

At 3,17 I explored [six silhouettes](SixStudies.png) and developed [the buried footprint, the spiral and a woven windbreak](ThreeStudies.png). The [ImageGen study prompt](Concept/Windbreak.txt) used a [full game view](Concept/Sand-317.png) to explore [an old windbreak](Concept/Study-Linen.png). All in-game marks come from native deterministic painters. No part of the concept image was placed into the map.

One reviewer preferred the scale of the spiral. The other two found the footprint more convincing. On a small screen the spiral suggested quicksand and the weave resembled a tire track. Neither helped someone choose a step. I broke the intersection by the stair, thinned a socket beside the rocks, and left much of the eastern edge buried. Compare [four skies](Court.tsv) and the [walk west](CourtWalk.tsv), from (55,12) to (32,12). The first impression should still be of wind crossing a stretch of empty ground.

The impression uses the existing pigment texture on eligible uncoated terrain. It adds no colliders, movement cost, items, artificial shade or saved objects. World coordinates fix the cuts in place. Presentation time moves the veil. A change to a covering material can hide the old work.

## Moving bodies and nearby danger

At 16,14 the combat log records a hit at frame 95. In the capture the tail draws back on 95. The barb reaches the hood, the traveler flinches and the first damage number appears together on 96. The red warning once hung over a cell the scorpion had left. Both alert emitters now identify the owner. The drawing follows the disclosed stride and disappears on sight loss. The older location, current cell and swept area must all be disclosed. A passing dust band also leaves more contrast at pincers and feet. At 19,13 two missed bites now clear the pack on frames 151–152 and 154–155. Check the separate jaw closures in the [sampled game frames](Contact.png).

The poisoned climb was the useful surprise of the third review. In a continuous save the scorpion at 16,14 can still be the source of a dose in 19,14. At (57,21) a damage reaction jumped the traveler straight to the front stair at (57,20), skipping 44 native vertical pixels. The event now carries its existing cause through the presentation hook. A nonlethal poison reaction can share the walk or stair curve. A direct hit still has its usual contact. No turn, damage or death rule changes.

Another replay showed the numbers lingering over the destination while the boots were still down on the sand. They now rise with the visible traveler when the whole stack fits. An occupied or hidden lane keeps its fixed placement. The [matched hood crop](Hood.png) shows the low bank behind the eyes and the same poison tick on the approach. Check the [climb, descent, water and night walk](Play.tsv) together to carry the dose across zones.

## What was checked

Compare the regional [starting build](Region-Earlier.jpg) and [revised build](Region-Revised.jpg). Each survey puts 107 high-sun game views at their world coordinates, with the HUD cropped away. The gaps fall outside the Beating sample. In seed 65 the 100 wilderness addresses divide into 25 Wind Barrens, 24 Salt Pans, 14 Dune Belts, 13 Ruin Fields, 12 Brine Lenses and 12 Caravan Roads. The remaining seven addresses use other pipelines.

- **Pictures.** 494 matched pairs, including 247 whole-chunk surveys. This covers [107 Beating addresses](../Five/Region.tsv) in seed 65, repeats, two alternate seeds and the focused comparisons. Each shot uses the same time, cell, elevation, weather and camera on both sides. The gallery selects 51 pairs at ordinary zoom. The [day](Journey-day.jpg) and [night](Journey-night.jpg) regional sheets compare the original fork at `a1d5841ed` with the revised terrain. The closer wall and road sheets use the previous art study the player was commenting on.
- **Motion.** [Trace comparisons](Checks.tsv) cover 2,925 paired game frames at 24 fps. Position, level, command, clock, weather, shade, overhead protection and contact log match in each pair. Eighteen frames differ in horizontal camera easing. Fifteen span five steps following a sting. The other three follow the landing under the cloth and differ by at most a quarter cell. All 763 road frames have identical camera coordinates. The second wall take stops at 148 frames to stay ahead of the first encounter divergence.
- **Access.** [Thirty exact transitions](Seams.tsv) across five borders in both directions, at the designated line and one cell to either side. Each expedition reached the original ground cell (41,12) at 19,12 again. This was a route test with level 12, a covered head and 68 supplied tonics. The disposable trek recorder logged both levels revealed and checked the disclosure override while walking. Its ordinary-sight safeguard in the repository remains in place.
- **State.** Used [the upper routes](../../../../Tools/FrameStudy/Beating/high.tsv) in the isolated player. In the eastern salt cut the save on frame 170 and load on frame 260 agree on upper (67,15), tick 3040, after working the vein. The traveler returned to (68,16) below. The night bank walk returned to ground (23,15). Shared regression tests cover lower mining rejection, spent stock, raised work, seasonal sand and visibility loss.
- **Refresh.** Each build matched a forced repaint on 156 steps over eight walks. The comparison covered 5,162,000 submitted tilemap cells and 479,232,000 mask bytes per build. With the requested override there was only one distinct mask. This checks repaint equivalence. The GPU probes and EditMode tests cover isolated loss of sight. A full walk with changing fog on the revised build remains unverified.
- **Unity.** [The three test sets](Tests.tsv) yielded 2,806 passes from 2,816 distinct cases. [Six failures](Exceptions.tsv) in the Stump brine fixture also failed on `5ea4c1486`. It expects the Beating atlas but receives the Peat Works texture. Three allocation probes were inconclusive and one was skipped when the runtime counter failed to observe its positive control. No new failures. The passage check now verifies the actual hidden crest underneath a projected front stair, its remembered material and absence from the foreground. It had required a crest to cover the stair on the starting build.

The final Metal player build succeeded with four warnings and no errors. Repeating the 1,625 shared travel, archway and melee cases against the final source reproduced every outcome, including all three inconclusive probes. The count above includes those cases once. I checked the gallery controls at 320, 390 and 1,340 pixels wide, verified all 102 archived screenshots against the originals and decoded all eight H.264 recordings through their final frames.

## Source and boundaries

The editable art lives under [Rendering](../../../../Assets/Scripts/Presentation/Rendering/). The integer painters in `BeatingForms` feed the existing point-sampled relief and actor sheets. `BeatingRelief` selects the visible floor, object and wall joins. `BeatingImprint` builds the road, buried alignment and basin traces. The live material selects what can show through. `BeatingSky`, `BeatingLight`, `BeatingDaylight`, `BeatingBank` and `FoliageWind` use those existing samples in [Resources](../../../../Assets/Resources/). The player art, camera defaults, formation weights, save format and gameplay terrain remain intact. Merchant, cactus and wild crop selection depend on actual owners.

The guarded low outline uses the common bank depth rule. Other flat banks can benefit from the same correction. The shared particle bus carries an optional alert owner and the shared damage hook records a cause during dispatch. Existing listeners keep their signatures. Motion during poison is specific to a nonlethal walking actor in Beating wilderness. The adjacent-actor warning still respects its original visibility gate. The HUD changes do not create new damage events.

For replay use [the Beating recorder](../../../../Tools/FrameStudy/Beating/), `COO_DESIGN=1`, `COO_SYNC=1` and the relevant tab-separated marks above. Use `COO_ATLAS=1` for the additional wide surveys. For a film set `COO_MOVIE=1` and `COO_CONTACTS=1`. The paired hound clip additionally uses `COO_PAIRED_MISS=1`. The stand uses `COO_BEATING_SEED=314`. Use the ordinary starting traveler and the facing supplied by each movement sequence. Keep review flags on the disposable player only.

## Frame times

On the Apple M5, Metal, Unity 6000.3.4f1, quality 5, 1920 × 1080, seed 65 and both levels revealed, run the [eight routes](../../../../Tools/FrameStudy/Beating/timing.tsv) three times per revision in each display mode. Order was earlier, revised, revised, earlier, earlier, revised. Each standalone run had recording and the forced redraw probe disabled. The [timing report](Timing.tsv) retains cold, entry, idle, walk and movement samples by route and repetition. A moving frame changes the player coordinates or level. A cold frame is the first recorded on entering each zone before warmup. Traces must agree on position, tick, level, camera and hardware.

| Display sync | Movement frames | Median ms | p95 ms | p99 ms | Worst ms | Over 16.67 ms | Over 33.33 ms |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| On · earlier | 468 | 21.029 | 28.030 | 41.096 | 50.176 | 343 | 11 |
| On · revised | 468 | 21.784 | 30.157 | 39.080 | 45.419 | 318 | 12 |
| Off · earlier | 468 | 7.220 | 14.233 | 21.743 | 31.011 | 13 | 0 |
| Off · revised | 468 | 7.221 | 13.028 | 20.517 | 24.820 | 11 | 0 |

The revised build still misses consistent 60 FPS while walking. Under normal display sync, p95 worsened while p99 improved. The three revised trials varied considerably. The uncapped runs measure whole frames without the wait for display sync. They cannot isolate a particular shader or establish the cause of a stall. Display defaults stay unchanged. [Median section times](Sections.tsv) include nested work and cannot be added. In the uncapped run the environment section measured 1.176 ms before and 1.169 ms after. Cold entry still exceeds the budget on every route. The independent performance worktree owns scheduling and optimization.

[Four additional walks](MaterialTiming.tsv) follow the drift at 17,14, the dirt junction at 7,17, the exposed paving at 6,18 and the buried court at 3,17. [Their measurements](MaterialFrames.tsv) cover three runs per revision with display sync off. Across 255 movement frames per revision the median rose from 7.340 to 7.488 ms, p95 from 12.630 to 13.626 ms and p99 from 22.654 to 23.061 ms. Five earlier frames and six revised frames exceeded 16.67 ms. None exceeded 33.33 ms. The slowest step in both revisions occurred along the wall, at 22.962 and 26.390 ms respectively. The twelve cold entries per revision were much slower, with medians of 292.472 and 296.282 ms and peaks of 532.449 and 546.552 ms.

## Self-review

These are informed judgments on the selected scenes. A fresh human read and player approval are still open.

| Criterion | Read | Evidence and caveat |
| --- | --- | --- |
| Silhouette | 9/10 | In the roadless stand the double barrel and the fork have different outlines. A narrow slot of air separates the raised arms. |
| Native readability | 9/10 | The south wall still has a straight top and an uninterrupted corner. At the original zoom the drift gathers at the foot. The short return stays flat. |
| Anatomy | 9/10 | At the first and second missed jaw closures the reaching paw and muzzle both clear the traveler's pack. Actor baselines and equipment stay in place. |
| Motion | 9/10 | The first pose reaches the hood on the sting. A dose starts a flinch while the traveler keeps moving, including the front approach and side climb. |
| Weight | 9/10 | From the south the climb takes the full vertical distance. Both boots reach the top before the return. The drift grounds the wall without changing the path of the feet. |
| Identity | 9/10 | The old socket line cuts across the surviving masonry at an angle. Both ends disappear, leaving the ordinary ruins more legible than the older footprint. |
| Contrast | 9/10 | Wall, active salt, traveler and real openings separate under high sun and night lighting. The shallow side approach remains secondary at night. A small phone view can lose the buried joints. |
| Lore | 9/10 | Common cart ruts and two isolated fragments support the two readings without an explanation in Look. The existing RoadStone examination still mentions old stone. |
| Integration | Partial | Tests, matched captures, repeat visits, the two levels and the independent repaint check are recorded above. Six baseline failures, incomplete allocation evidence and changing-fog play remain open. |

For a first read, show the ordinary crossing, then the cut above the arch, then the wind at the stair. Hide the chapter titles. Ask what someone remembers about the ground, where they would walk and whether any detail felt unusually old. If the first answer is about an ancient highway, reduce the extent of the joints before increasing sand texture.
