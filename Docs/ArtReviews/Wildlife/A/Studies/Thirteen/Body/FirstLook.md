# Which way does the little blue animal face?

At gameplay size I looked for the kind of animal, which end leads, how it bears weight and whether it threatens, follows or ignores its neighbor. I read the project's standards and wildlife roster first, so I knew the possible species. The columns, action order and intended differences were undisclosed. I recorded these impressions from the [native row](three-up.png) and then the [site comparisons](three-up-sites.png) before looking at the clip or enlarged art.

## First impressions, left to right

| Column | Native row | Beside the traveler and in a group |
| --- | --- | --- |
| 1 | A little blue crested lizard looking right, with a long low tail on the left. Alert but resting. I see a low rear support and have to hunt for the forefoot. | It faces away from the traveler. I see three animals in a row, almost nose to tail. The feet disappear most readily at night. |
| 2 | A perched, almost froglike reptile. More upright, with a bright yellow mark at the right end and two legs set apart. Ready to spring. | The strongest sense of standing on its own feet. It looks off to the right, away from the person. Three together look poised to move as a group. |
| 3 | The flattest little lizard. Head right, tail left, crouched or creeping. Its dark underside could be a single strip against the ground. | It looks wary. In the dark I lose which limb is carrying the front. The row reads as a train of animals going right. |
| 4 | Another low, right-facing crested lizard. Calm, with a bent leg below the shoulder. Very hard to distinguish from 1 at this size. | I see three separate backs but very little space between one nose and the next tail. No obvious confrontation with the traveler. |

The repeated shape and the warm speck on the right helped me locate the face. The pale points above the head could be horns or ears. I would call the animal a gecko from the roster. The stills alone do not tell me what it is doing with its neighbors.

## After the reveal

**Test Gleam (4) beside the current Trail (2) for the PrickleBrow Gecko.** I would trade some leg separation for Gleam's long, low profile. I recognized a lizard at rest, and I can trace a single tail out of the back when it uncoils. Trail's upper hook competes with the moving tail. My preference between Gleam and Bay is slight.

I compared the [four gestures](four-up.mp4) in frame order, then checked the [enlarged color, silhouette and grayscale rows](three-up-view-detail.png). The warm speck I noticed first is under the jaw. The separate pale eye sits higher and stays on the right in all four. All four occupy the same 16 × 13 pixel bounds at rest. The apparent length comes from the slope of the back.

| Rank | Column and name | What carries through the movement |
| --- | --- | --- |
| 1 | 4 · Gleam | The dark line supports the pale brow point. The small blue glint at the rump leads into a low back. The quieter cheek leaves the eye clear. The lower forefoot reaches out distinctly during the leap. The bent limb above it is harder to see at night. |
| 2 | 1 · Bay | Almost the same outline. I count six changed pixels between Bay and Gleam at rest. Bay's bright pixel on the upper forefoot helps at night, but the extra glint on its snout competes with the eye. Keep Bay as the fallback if Gleam loses the foot in play. |
| 3 | 2 · Trail, A11 | Best separation between the two supports, especially while crouched. The hook above the rump and the high head make a second bulky shape. When the tail sweeps out below that hook I can read two tails. The compact curl below it makes the animal look especially upright. |
| 4 | 3 · Delta2 | The back reads low, but the highest pale point joins its base only at a corner. The forefoot turns up into a thin horizontal bar beneath the throat. Against dark soil I have trouble seeing where it plants during the lure. |

## What to check in motion

I read the gestures as a fly following a tail, a rightward snap, a curl underneath and a downward snap. The third was the hardest to name. The middle animal owns the moving tail. The fly's owner is less obvious. No neighbor appears to be hit.

Frames below count from zero across the 12-second, 12 Hz comparison. Pixel coordinates start at the upper left of the resting animal's visible bounds. The three animals in the last row share a baseline.

- **Compact Tail Lure, frames 83 and 92** (6.92 and 7.67 seconds). In all four, the pale tip at (4, 11) touches the dark return above at (4, 10). It meets its own blue shaft only diagonally at (3, 12). The curl briefly closes and the tip looks like a heel. Test the tip one pixel lower at (4, 12), comparing frames 82–84 and 91–93. At 92, the fly’s colored pixels sit in column 0, two pixels from the left neighbor’s forefoot at −2 and four from the pale tip at 4. The left animal could be reaching for it. If the ambiguity survives, test a one-pixel shift of the fly toward the tip on that beat.
- **Beetle Stalk and compact Beetle Stalk, frames 50–53 and 122–125.** The beetle rises six pixels in each approach, three on the last step. The first red tongue pixels appear at 53 and 125 (4.42 and 10.42 seconds). The forward leap sells a chase. In the downward catch the beetle seems to rise into the mouth by itself. Try leaving it lower for the last step and extending the tongue to it, keeping the catch time. Retain the single swallow. The beetle is gone at 58 and 130.
- **Open Tail Lure, frames 7–27.** The fly tracks the pale tip while the feet stay set. Preserve this. The long sweep is easier to follow than the tight curl. At frame 12 Gleam's two foot highlights remain in place, but the smaller raised limb loses Bay's glint. Compare the same frame in dark ground before changing that limb.

Each column returns to its own starting pose at frames 35, 71, 107 and 143. This is a source comparison over supplied backgrounds. I inspected decoded frames and their timing, without a continuous real-time Unity replay. Actual gameplay, interaction outlines, other gestures and transitions remain unverified here. This is an independent recommendation. The user retains approval.
