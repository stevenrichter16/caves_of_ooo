# W05 · Which support reads at 1×?

At normal zoom I want to see the low blue gecko sink onto two distinct feet and the near hand rise past the cheek. **Keep Split for a gameplay test.** It preserves Gleam’s resting outline, keeps the longer support gap through the crouch and makes the elbow bend easier to follow. This is an informed offline comparison. User approval and live testing remain open.

[Native pair](Pair.mp4) · [All trials](Trials.mp4) · [Six poses with measurements](Wrist.png) · [Sequence at 1×](Sequence.png) · [Other sites](LureSites.mp4)

A14 is on the left of the native pair. Split is on the right. The controls are recorded Unity samples. The trials replace changed source pixels over matched A14 gameplay. The [method](METHOD.md) identifies the captures and how colors were estimated.

## The six openings

Each number counts clear native pixels in the reviewer's 44 × 41 crop. The first three checks use y27, the strike uses y24 and the two elbow checks use y22.

| Source | Shed 11 | Lure 11 | Stalk 11 | Strike 17 | Scratch 11 | Scratch 14 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| A13 Trail | 4 | 4 | 4 | 5 | 2 | 2 |
| A14 Gleam | 2 | 1 | 1 | 3 | 0 | 0 |
| Trim | 3 | 3 | 3 | 3 | 2 | 2 |
| Upright | 4 | 4 | 4 | 5 | 2 | 2 |
| Split | **4** | **4** | **4** | **4** | **2** | **2** |

**Split.** Both outer toe marks stay on the floor. The inner wrist rolls up one row, leaving x27–30 open below it and x28 open on the row above. This stays true for all 44 crouch poses. The extra pixel above breaks up the dark line along the belly. The hand in Scratch follows the original path. Hiding the top two pixels of the far arm exposes x29–30 through the bend at poses 11 and 14. The moving arm naturally covers one of those spots between strokes. The return matches A14 again by pose 28.

On strike 17 the sky-blue wrist sits at crop x33, inside Trail’s old x30–34 gap. Split removes one dark point inside the rear ankle. The resulting x29–32 opening gains a pixel toward the tail and keeps the cyan wrist where the A14 contact test expects it. This change lasts only one twelfth of a second. The broader crouch is the stronger reason to test Split.

**Trim.** Viable fallback. It changes 239 pixels and preserves the toe, eye and contact tests. The inner pad still fills one column of the opening and the strike is unchanged. At 1× I can separate its supports less readily than Split’s.

**Upright.** Reject. The five-pixel strike gap costs the wrist highlight at poses 17–21. The higher wrist covers a bright far toe at body (17,12) on pose 22. In a hypothetical side-by-side test with a resting gecko immediately to the right, strike 17 overlaps two extra pixels. The real crowded branch remains intact.

## What changed in Split

| Open action | Changed poses | RGBA changes across poses | Most in any one pose |
| --- | --- | ---: | ---: |
| Shed Skin | 5–14 | 60 | 6 |
| Tail Lure | 4–28 | 175 | 7 |
| Beetle Stalk | 6–14 and 17 | 64 | 7 |
| Scratch an Itch | 8–27 | 29 | 2 |
| Total | 65 | 328 | 7 |

[Proposed sheet](Proposed.png) · [Pose audit](verification.txt) · [Toe and patch audit](audit_patch.txt) · [Transitions](details.txt) · [Every pose](changes.csv)

The A14 source reproduced all 432 W05 exports exactly. I checked the proposal against all ten normal and both compact strips. The six unrelated actions, all 72 compact cels and the standing body are unchanged. The 24 endpoints, held poses, distinct pose counts, bounds, eye and blink path, layer contact, decorations, tongue, beetle and fly paths all match A14. All 1,240 final toe samples in the four relevant actions match. The shed still releases on 26, the beetle meets the tongue on 17 and reaches the lip on 21. Compact lure peaks 11 and 20 keep the corrected tip at body (4,15). All 5,184 ordered compact pairs retain at least one empty pixel, including diagonals.

## Remaining judgment

On the brown field the new gap gives a clear break between the supports. On the darker site the four ground pixels at pose 11 have estimated luma 5–6 out of 255, compared with 104–110 on the field. The raised light wrist does more of the work there. The compact control still looks crowded. It repeats the actual A14 capture on both sides. None of the gesture changes addresses the loose shed strand's resemblance to the tail. Scratch still risks reading as a nod at first glance. These are pose and sequence observations from the supplied controls and simulated comparisons. Actual gameplay recognition of Split, crowded selection, HUD clarity and real-time human preference remain unverified. No Unity run or game edits were made for this study.


## Second reading

A separate reviewer saw the paired trials before the key, after reading the project instructions. They favored the right side for its two supports and could follow both the insect and the curled tail. At normal size they did not infer a scratch from the last action. The elbow is easier to follow at enlargement. That distinction matters for the next player check. Mask the caption and show a single scratch before replaying the four actions in sequence.

For [Dig](../Dig/README.md), the same reviewer could follow the first pull on grass with Clod and preferred the unchanged paw tip. In Reach the raised pale end resembled the muzzle at 06, 11 and 16. Neither trial resolved the movement in standing wheat. These were preliminary observations from the offline comparisons. No gameplay result or user judgment is implied.
