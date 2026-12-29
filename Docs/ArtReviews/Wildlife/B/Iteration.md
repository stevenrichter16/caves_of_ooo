# Field journal · Batch B

[Matched film](Comparison.mp4) · [Original gameplay](Before.mp4) · [Candidate gameplay](After.mp4) · [Source studies](Studies/README.md)

This journal records internal decisions, including failed trials. Creative approval remains with the user. The films feature controlled idles at the ordinary world scale. Each gesture lasts three seconds. Staging and sampling are separate from performance tests.

## First integrated pass

[Five parallel views](Studies/B1/Groups.mp4) · [Matched views](Studies/B1/Comparison.png) · [Profiles and values](Studies/B1/Profiles.png) · [Original crowded views](Studies/B1/Original.png) · [Candidate crowded views](Studies/B1/Neighbors.png)

Baseline `c2bdd13ec` and candidate `0bc76a02a`, including bodies at `9c4e0e241`. Full player captures use seed 65, tick 3610, normal zoom, 1280×800, South, no flip. Each subject was staged alone beside the traveler and given `WildlifeStudy=11` in a throwaway game. The 1,800 candidate samples each matched their expected sheet and frame, 00–35, at a fixed world tick. The field sequence runs at the original 12 Hz. Neither recording is a benchmark.

| Time | Subject | Zone | Traveler | Animal | What mattered |
| --- | --- | --- | --- | --- | --- |
| 00:00 | W06 Brittle Hound | 16.13.0 | 40,12 | 43,12 | Canine profile, then a call through an open jaw |
| 00:30 | W07 Sima Steward | 2.3.0 | 29,10 | 32,10 | Separate the bill from the breast and let the seeds fall from its tip |
| 01:00 | W08 Grove Lantern Moth | 6.5.0 | 37,9 | 40,9 | Continuous wings and a shower below them in rain |
| 01:30 | W09 Cave Bat | 2.3.0 | 19,8 | 22,8 | An inverted grip with the face at the lower end |
| 02:00 | W10 Giant Spider | 6.5.0 | 26,17 | 29,17 | A winding pair of legs and visible silk above planted feet |

### What a fresh viewer saw

[Unlabeled stills](Studies/B1/Unlabeled.png) · [Unlabeled clip](Studies/B1/First.mp4) · [Contact strip](Studies/B1/First.png)

A fresh reviewer viewed the stills, sampled the 12 Hz clip at 6 Hz for two cycles, then saw the contact strip before hearing the intentions. The strip uses the same reading order as the clip. The answers below preserve the ambiguity of the guesses.

| Position | First guess | Revealed action | Decision |
| --- | --- | --- | --- |
| 1 | Yellow-purple moth or butterfly beating its wings and dropping gold dust or sparks | W08 Shed Lantern Dust | Keep the clear downstroke. Check the separate courtship crossing. |
| 2 | Dark bird or butterfly turning into an upright owl or person with legs spread | W09 Roost Inversion | Reopen the silhouette. Keep eyes readable below the feet. |
| 3 | A green spider lifting a curved stinger, possibly spinning a web | W10 Spinning Wheel | Keep the green body and red mask. Test a stronger woven shape. |
| 4 | A white dog pointing right, then a sitting long-eared rabbit | W06 Salt pan howl | The long white jaws can read as ears. Change the angle and support. |
| 5 | Hunched ape or rodent with a long nose, hard to separate from the blowing cover | W07 Scatter seeds | Widen the bill and blunt the tail. Test away from the summit too. |
| 6 | Spider with a bright blob rising above it | W10 Bundle a Fly | Make the insect and wrapping stages more distinct. |
| 7 | White dog or cat looking behind | W06 Double back | Keep the glance. |
| 8 | Dark winged creature folding almost out of view | W09 Barrel Roll | Separate the rotating profile from the sustained hold. |

After seeing the intent, the viewer could identify the left-facing bird as the summit cloud cleared. The nape and pointed rear feathers still pointed in the wrong direction for that reader. The bat’s pale lower points suggested legs. The head was easier to follow in flight than at the grip. The hound’s head at rest and backward glance gave the most reliable canine cues.

### What passed technically

- The first ownership test failed for the new bodies before registration. An intermediate check treated red as a proxy for brightness. The old cyan hound eye has red 130 against a lid at 133. Switching to weighted RGB luma preserved the old icon and tested the actual contrast. All 281 focused cases passed.
- Separate export matched all 26 textures, 100 behaviors, 5,400 standard and 360 compact poses. The first broadened balloon thread crossed the left boundary at 08. It was corrected before this build. Both moth sheets and the other four B sheets now have to fit inside the central 16×24 in the [verifier](../../../../Tools/Live16x24/Wildlife/verify.py).
- Across six B sheets including the common moth, zero shared alpha pixels in 316,800 aligned static-neighbor cases and 6,220,800 independently phased same-sheet pairs. This is a geometric check. It cannot detect an overlap between a moth and its own painted visitor. The independent animator found that crossing at 17–19.
- Checked two cycles each in 11 three-animal arrangements and 13 traveler contacts. For the original crowded strips the pre-B player was `b475fdee7`. Its six B assets match the starting revision. At the spider’s northeast corner the player could not enter (30,16). The revised route puts the player at (30,17) beside the spider. No terrain was cleared.
- In ordinary seed 65 play at tick 3610, a hound at 7.18.0 (34,13), a steward at 2.7.2 (48,4) and a spider at 8.11.0 (74,13) each performed one complete unforced idle after 38, 43 and 68 body steps respectively. They returned to rest in place with no study property. The moth and bat use explicitly staged encounters.
- The first full Unity run had no compilation errors or failed cases. Of 2,130 cases, 2,126 passed, one skipped and three were inconclusive. The thread allocation counter missed its positive control. The separate warmed run passed all 108 checks. Both the baseline and this capture logged an unreleased ComputeBuffer at player shutdown. Allocation tests cover managed allocations during play.
- [Visibility and replacement](Sheets/Return.png). All five stopped on loss of sight and restarted at the opening pose after the one-step gap. Clearing the study restored the actual rendering owner. The Grove moth uses an unnamed tile, so the check verifies its 16-pixel wing texture and identity directly. A natural seed 64 spider at 8.12.0 (51,13) survived an isolated save and load with the same ID, tile, position and tick and no study property.

## Second gameplay review

[Unlabeled view](Studies/B2/zero.png) · [First clip](Studies/B2/a.mp4) · [Detail](Studies/B2/one.png) · [Revised comparison](Studies/B2/Comparison.png) · [Adjacent actors](Studies/B2/Neighbors.png)

The second player used `73434454c` with art from `4899afeea`. The [independent director](Studies/B2/Director.md) recorded three sets of observations before learning the answers. The first was a small still. The second was an ordered inspection of the 72 frames of the unlabeled clip. The third was the contact strip and its enlargement. A continuous human viewing remains untested.

| Subject | What the next viewer saw | What changed next |
| --- | --- | --- |
| W06 | Rabbit, cat or fox in the still. A small canine sitting and howling in motion. An open red mouth and the rightward angle held up in detail. | Keep the steeper muzzle. The backward turn reads. A gust passes the tongue during Heat pant. |
| W07 | A brown bird facing left. The head lift suggested pecking or calling. The two crumbs became clear in detail. | Separate the husks from the toes. The 1× failure matters more than the enlarged successes. |
| W08 | A moth or butterfly drops pale flecks. The heading stays ambiguous. | Keep the paired bars and downstroke. Mend the right feeler and test an actual visit. |
| W09 | A bat in flight turns upside down, folds and opens. A second turn in dust is harder to read. | Keep the gripped silhouette and warm eyes. There is no visible perch over open ground. |
| W10 | Beetle or spider in the still. A spider spreads a web in motion. The fly first looked like a short thread. | Separate the working tips, enlarge the warm flying body and bind the parcel earlier. |

The [pixel specialist](Studies/B2/Pixel.md) and [animator](Studies/B2/Animator.md) separately examined the submitted frames. The reports preserve their individual priorities. They refer to the B2 files and source trials in [the sketchbook](Studies/README.md#second-pass-in-the-player). Neither judged the later B3 player.

### What the camera exposed

In the first summit take the cloud could hide a bat wing or reverse the apparent direction of the bird. The second pass reduces cloud strength locally for disclosed bats and stewards in the summit. It reuses an existing exposure channel. The owner is checked again at every observation. Two negative tests preceded 24 passing checks. The director saw no rectangular cutoff in the replay. A soft darker opening remains in thick dust. Wind can still cross the eye line, and both wing tips can fade before the eyes.

All 6,952 B2 indexed observations matched across the reel, variants, crowded and adjacent views, night, enlarged detail and ordinary idles. The player completed 24 heading checks and 13 encounter records. The broad suite had 2,441 passes, one skip and three inconclusive allocation controls out of 2,445. All 108 warmed checks passed separately. Two defects survived those checks.

1. The outline next to the player followed the previous pose. In Courtship Spiral on the first display frame of each pose, all 1,636 tested pixels unique to the old outline carried mint color and none of 2,892 unique to the current outline did. The recorder did not sample the intervening held frames. Four new regression cases failed against this build. They check the actual tile and outline on both moth turns, the hound sidestep and the bat lunge.
2. A genuine sip interrupted the moth correctly, then left its wings stopped until a repaint. Both a selected gesture and an ordinary one stayed on feeding row 5 more than 1.3 seconds after the sip. This had no visible effect on the ten forced idle clips.

## Return to flight

[Matched visit and slow replay](Windfall.mp4) · [Adjacent moments](Sheets/Windfall.png)

At revision `163efb2f9`, the renderer changes in `36b3349f6` use one body submission per display frame and retire visible feeding tiles through targeted cell updates. A hidden, moved or replaced endpoint loses ownership. Consuming the sip interrupts the idle watch. One moth finishing a meal cannot maroon the previous visitor. The trigger, food rules, AI, turn counters and save fields are unchanged. All 119 focused checks passed, including the four previous outline failures.

A study-only harness placed the moth at (40,9) and a Starapple at (41,9) in its post-fall state, zone 6.5.0, seed 65. The player at (37,9) waited twice. The ordinary AI chose the meal at tick 27630, up from 27610. No feeding callback was injected in gameplay. The live capture was unpaced and the film resamples by elapsed time at 24 Hz. Each comparison starts at the first visible transfer, with two pre-roll frames. In each take there was exactly one meal, no change of cell and an edible apple left behind.

| Route | B2 after the meal | B3 before any forced repaint |
| --- | --- | --- |
| Ordinary, no study | Entered on atlas frame 297. The final 430 ms check found no changed pixels exceeding 40 levels in any color channel. | Entered on frame 45. The normal hover tile returned at 851 ms. Five distinct changes of four or more pixels occurred in that window. |
| Selected Shed Lantern Dust, study 2 | Entered on frame 45. The directional visit row persisted. | Entered on frame 45. The gesture restarted on 36 at 852 ms. It reached 42 with the game tick still fixed. |

The pixel check covers 0.91 to 1.34 seconds after the visible transfer in a 16×24 cell. The study field was cleared after observation. The independent repaint at the end confirmed a normal hover, a static dust mark, no new meal, the same tick and no study property. These staged meals demonstrate a real decision path. They do not measure the chance of finding the moth or a fallen fruit in an unmodified world.

## Third gameplay review

[Matched reel](Comparison.mp4) · [New profiles](Sheets/Profiles.png) · [First view](Studies/B3/zero.png) · [Unlabeled clip](Studies/B3/a.mp4) · [Reveal](Studies/B3/one.png) · [Independent account](Studies/B3/Director.md) · [Pixel retest](Studies/B3/Pixel.md) · [Playback measurements](Studies/B3/Playback/REPORT.md)

A new reviewer saw a right-facing canid sit back and howl, a moth scatter gold and a spider spin a web above its back. The bird first suggested a peck. In detail two tan flecks came from the bill. The small insect still read as a burst to that viewer at native size. The reviewer saw a possible wrap after enlargement. An informed pixel pass could follow the warm fly and its pale wings at 06–11. These are different results. The full-size first read is the limit on claiming recognition.

The dusty summit take first suggested a bat or winged bug. The same reviewer followed the eyes under the folded wings and a separate sideways roll in the cave. The support is faint even there. The summit contact remains a test of a hard background. The cave is a useful second test of the two actions in a darker setting.

At the first glint on the bird’s second drop there is now a dark divide between the seed and the claw. At 25–26 a thin dark edge still touches. The cream colors remain separate. The Grove feelers connect in all 36 poses. In the web the pale fangs stay level with the front toes. The new wheel reads in the main take, but its negative spaces fill in beside the player. The [close view](Studies/B3/Playback/Wheel.png) explains why this case needed its own correction.

All 1,065 observed pose changes and 9,551 held frames in the 15 in-range takes matched the current outline sprite. There were no cues in 7,072 out-of-range observations. On the courtship crossing at 18, all 44 observed mint pixels fit the new pose. The earlier version matched 9 of 40. This measures alignment, separate from whether a correct outline masks fine detail.

The full third pass used build `163efb2f9`. It passed 2,451 of 2,455 cases. One case skipped and three were inconclusive when allocation controls failed to register. All 108 separate warmed checks passed. Only four of the 50 featured gestures changed from B2. Comb the Feelers and Lantern Fold on the Grove sheet still match the original baseline byte for byte.

## Web beside the traveler

[Two habitats in motion](Silk.mp4) · [Matched moments](Sheets/Silk.png) · [Animator’s third pass](Studies/B3/Animator.md) · [Independent outline retest](Studies/B3/Contour.md)

Six new regression cases reproduced the outline problem. Revision `52d2df405` uses the upper two rows of the registered GiantSpider atlas to identify Spinning Wheel. For this action the nearby outline samples almost opaque texels (0.99). Translucent silk is still drawn. The legs keep the mint edge. Other actions retain the 0.74 cutoff. The renderer updates its existing material property block as the sprite changes. It adds no mesh, pass, atlas or draw. All 27 source textures match B3.

In the two loops beside the player, the number of open positions inside the strands through poses 17–26 rose from 42–43 to 262 of 389 in the rainy Grove and cave. In the upper part alone, 193 of 214 gaps stayed clear, up from 26. The unoutlined dry Grove control retained all 389. The reviewer found a one-frame touch between the toe’s outline and the hood at pose 09. The bodies never overlap. At 10–27 a pixel of ground separates hood and silk. The hub is still dense. Keep the braced stance.

Of 12 additional takes of 72 body poses each, ten carried an outline. Its sprite matched on all 710 observed changes and 6,295 held display frames. The other two had no outline in 1,371 observations. Tremor Test, Bundle a Fly and Silk Drop kept their own fine edges. These are separate takes. An Edit Mode test covers the property change when switching actions. All 337 focused cases and 108 separately warmed checks passed.

## Matching the route

The first baseline player visited all ten animals in sequence. The candidate used only the last five stops. Although the labels, player, subjects, light, tick and camera matched, two background summit residents occupied different cells. The original build was recorded again on the same five-stop route. The films and comparison strips at the top of this page use this corrected control. All five recorded resident lists, positions and facing now match. Atmospheric details such as rain can still vary. Earlier study plates remain historical evidence of the art iterations.

Both full films contain 1,800 ordered poses over 150 seconds. The comparison uses the same frames at the same 12 Hz. The player reset the study setting after every animal. The full films show B3 outside interaction range. The change from B3 to B4 is visible only in the nearby web test. The final in-context sequence includes the B4 retest.
