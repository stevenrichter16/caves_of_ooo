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
