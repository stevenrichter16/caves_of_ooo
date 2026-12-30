# Wildlife C · Fourth field test

[Matched gameplay](../../Comparison.mp4) · [Native field still](Field/00.png) · [Ordered field samples](Field/01.mp4) · [Enlarged samples](Field/03.mp4) · [Native source](Neutral/00.png) · [Source sequence](Neutral/01.mp4)

At 1×, locate the threat before the body moves. Where are the eyes, the working feet and the end of the tongue? Look for an actual connection to the animal’s own body or to the ground. Keep the animal’s cell and the traveler’s cell separate.

## What survived a new first look

Three independent AI readers began with unlabeled files. They inspected native frames in order, with different sampling intervals. These are qualitative observations. There was no continuous human recognition study.

[Field first read](art4-first.md) · [Motion first read](motion4-first.md) · [Neutral first read](neutral4-first.md) · [Field diagnosis](art4-review.md) · [Motion diagnosis](motion4-review.md) · [Neutral diagnosis](neutral4-review.md) · [Technical assessment](Technical.md)

| Subject | First impressions and result |
| --- | --- |
| [Viper](Field/08.png) | All three saw a snake. Two readers followed the lift and tongue without a cue. The field reader used the long pale throat. The [olive form](../../Variants.mp4) is fainter in blowing sand. Keep the field lift. In gesture eight the snout leads the turn with the tongue tucked. The motion guide now points to the snout. |
| [Sari Snake](Field/05.png) | Both field readers saw a snake at rest. The source reader still considered a seated animal. [Eight postures](Stone/README.md) led to a higher eye and a bowed throat. [Recorded summit comparison](Stone/Summit.png) shows the benefit and limit of this change. Litter test still loses its fork against the foreground loop. |
| [Scorpion](Field/07.png) | Both field readers saw a scorpion. The source reader followed the hook as a head until extension. [Paired knee movement](Sting/README.md) preserved the position of the claws and shell. In the field the back leg on the right remains hidden for part of the opening. Raising both palms under blowing sand suggested sinking to one reader. |
| [Magpie](Field/04.png) | All three saw a bird. One named a magpie in motion and another suggested it on enlargement. Keep the double peck and counterweight of the train. The [wet transition](Wet.png) replaces the motion with the existing tucked bird. The cheek scratch is less specific than the call and peck. |
| [Reedfrog](Field/06.png) | All three identified the frontal frog. [Two unequal strokes and longer contacts](Drum/README.md) held the head still. The neutral reader saw the foot beat. Both field readers missed or misidentified it. A visible hand comes down on top of a similar green toe. Preserve the [tongue clearance](Hood.png) and test a dark row at both palm releases. |

## Two different kinds of overlap

The [adjacent crops](Adjacent.png) come from real 1280×800 player captures. The rim stayed synchronized with the working limbs. Its brightness can still obscure an opening. At the Magpie’s first and second peck the rim fills the exposed ground between the toe and bill. The bill still travels down and the toe stays planted. Keep the two contacts.

On the left side of the Reedfrog at the end of the long rub, the hand and toe already have similar values away from the traveler. Beside the traveler they reach the same green at local (2,21) and (2,22) on frames 17–18. At 25–26 the second stroke leaves a dark separator. Change the first hand path. Increasing the contrast of the entire animal would also change a successful face.

## Visibility under cloud

The [paired render](Stone/Summit.png) uses the two actual first sightings at (43,7) and the staged films at (42,11). Both sightings waited 67 samples for Mantle the jaw. The earlier build used the same spot, seed, tick, camera, lighting and population. Cloud placement advances with elapsed time. Do not treat the two weather layers as pixel-aligned.

For each rendered pose, sample the absolute change in 8-bit Rec. 709 luma across every horizontal and vertical opaque-to-clear edge of the source mask. The median per pose is a local contrast estimate. In C3 and C4 respectively, the median across the 36 Scale rub poses was 17.9 and 44.7. At film frame 230 it was 15.9 and 27.1. The revised head remains visible for more of the shot. The exact contributions of weather, mask and drawing cannot be separated from these takes alone.

The [new cloud case](../../../../../../Assets/Tests/EditMode/Presentation/Rendering/FlatPixelSoddenTravelTests.Atmosphere.cs) checks current ownership at the summit. [The implementation](../../../../../../Assets/Scripts/Presentation/Rendering/RegionalAtmosphere.cs) reuses the existing mask for the visible, living owner. The drawing does not dirty the cloud texture on each pose. The shader change is explanatory text.

[Player verification](../../Checks.md) · [All fifty timings](../../Motion.md) · [Assessment](../../README.md). C4 is a production candidate. Only the user can approve it.
