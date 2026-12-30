# Wildlife A · Which end leads?

At ordinary zoom the player should see the side of the animal facing the adjacent threat, then see the animal’s own working limb or jaw make the approach. The actor’s rear, the cast shadow and any grip effect must stay distinguishable from that contact.

[Recorded headings and actual A14 player crops](A14-Facing.png) · [All nine rest drawings at native size](Rest-pairs.png) · [Frog profiles](GinFrog-Profiles.png) · [Six outlines and their development](GinFrog-Development.png) · [Attack direction](Attacks.md) · [Attack key poses](Attack-Reading.png)

This is an informed artist review and an offline candidate. The player shots show A14, revision `e9de244d329cc30ac84887c0611308f791fe66c8`, at 1280 × 800, seed 65. There was no additional game run or human verdict in this review.

## What the player actually showed

The clearest failed pair is the Furrowstalker. Both captures place it at (13,4) east of the traveler at (10,4) in Overworld.11.3.0 on tick 3610. The camera sees the same cream wedge pointing right with West and East logged in turn. Lighting varies between captures, so matching RGB values would be misleading. Across the 78 pixels opaque on both source orientations, luminance correlates at 1.00 with the source and 0.05 with its reflection in both cases, to two decimals. Both heading records show horizontal scale +1.

| A14 capture under special | Recorded | Visible cue | Consequence |
| --- | --- | --- | --- |
| 01f | West | Tall Field grazer with gold lip on the right | Face it left at this heading. The smaller common drawing has the opposite source direction. |
| 02f and 02l | West and East | Pale wedge on the right, white tip above the left flank on both | Use the nose for orientation. Keep the high brush quiet as the head leads. |
| 03a | East | Both eye turrets visible beside one another | Give east and west their own side profiles. |
| 04l | West | Teeth and the projecting lower jaw face left | This is the expected side. Retest the opposite side under rain. |
| 05b and 05l | West | Pale point at lower left and amber bib at upper right | The spined head must lead west. Check the pale tail in both the dark cavern and bright haze. |

Only W02 has a matched opposing pair in this selection. South at scale +1 in the main study records describes the event setup. The original source profiles remain left for the common grazer and caiman, right for both Field grazers and the hunter, and slightly upward to the right for the gecko. All three Gin Frogs are frontal. The right and left examples in the nine-body study are source artwork and mathematical reflection, independent of the logged heading. The other four bodies have usable side cues. Keep their current silhouettes while testing correct facing.

## Gin Frog profile

The original common Gin Frog has zero opaque-mask differences on reflection. Both Marsh drawings have 32 because the body is one pixel narrower than the cell and off center. Their two eyes, centered throat and spreading hands still face the viewer. Reflection shifts that body without turning it.

Six outlines vary the eye, haunch and support. The low first drawing loses the space under the jaw. The deep third throat crowds the wrist. The fourth has two equal humps, the fifth loads too much weight onto a thin stretched limb and the sixth suggests a beak. The second keeps the front clearly higher than the folded leg. The [development board](GinFrog-Development.png) shows three painted branches followed by the three revisions. They open the stance, light the throat and separate the shortened rear toe from the wrist.

The proposed common silver-green frog stays 11 pixels high. Marsh retains the taller 13-pixel green or blue-green body, yellow stripe and warm toes. The new left and right masks differ in 70 common and 94 regional pixels. This is a geometry check. Recognition still needs an unbriefed viewer. In the approximate scene test the rear fold and single gold eye are stronger on the wet bank than under the Stump haze. The pale body remains the difficult case.

### Evidence and reproduction

- [Native anonymous player crops](Player-native.png) show frames recorded directly in A14. [Player comparison](GinFrog-Profiles.png) uses those static crops in the first column, with the proposals composited separately onto matching empty captures. They use median RGB samples per source color. Rain, haze and light can differ spatially. The simulated views cannot verify the game renderer.
- [Native neutral profiles](Step3-native.png), [opaque silhouettes](Step3-sil.png) and [grayscale](Step3-gray.png) use only the existing editable palettes. [Side rows](Sides/profiles.json) have both directions, RGBA values, origins and mask counts. Each 16 × 16 transparent PNG contains only the body. The 16 × 24 and 32 × 32 siblings include Marsh’s existing shadow. Never draw a second shadow over one.
- To rebuild the proposed profile cells and shape studies independently, run [draw_profiles.py](Sides/draw_profiles.py) using Python and Pillow. An isolated replay reproduced 18 views, ten study images and the row data byte for byte.
- The separate authoring comparison used archived player captures on the pilot worktree. The source rows come from `Tools/Live16x24/Wildlife/bodies.py`, `regional.py` and the Gin entry in `PeatWorksPalette.Copse.cs`. The archived study verified all three original rest registrations against the source atlas. The included standalone generator checks alpha, palette membership, bounds and four-way connectivity. It writes only next to itself.
- A first south-facing view can keep the original frontal art. Confirm the same side on both ends of a lateral attack, a mid-turn direction change, each regional palette, a hit, a miss and return after interruption. Check the actual player near the adjacent interaction outline, in rain and under haze. Side-profile gameplay, pacing and these transitions are unverified here.
