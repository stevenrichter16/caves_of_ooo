# B3 pixel-art retest

Independent informed critique of `163efb2f9287e540edbd8163614c2b104b7398b3` against B2. At 1×, follow each falling husk separately from the toes, the spider's leg tips moving along silk, the fly turning into a parcel and the two lit antennae joining the moth's head.

**W10 • Spinning Wheel.** The new web is clearer in the main film, at dusk and beside another spider. The dark openings survive f14–26 and the rim recedes at f28 without B2's bright cap. Capping the crouch keeps the fangs on atlas row 22, level with the foremost toes. All six foot sites stay opaque. The right front foot still merges into the face edge in silhouette during the deepest crouch.

**Highest remaining issue • nearby outline.** The interaction rim in `10ww` fills the web openings again. At f21 the strand at atlas (15,4) and open pixel (15,5) have rounded luma 124 and 40 in the main film, 124 and 133 on both adjacent repeats, 138 and 129 in the cave. Within x8–23, y4–12, the four-neighbor test in `NearbyOutline.shader` covers 49 of 69 transparent pixels. Try keeping just the wheel's translucent threads below the shader's 0.74 cutoff, e.g. alpha 184 maximum. Leave the body, leg tips and global shader intact. This would reduce that count to 15 in a mask calculation. Retest the strand brightness and nearby recognition in play.

**W10 • Bundle a Fly.** The wider pale V and warm center at f6–11 make the catch easier to follow. The fly shifts one pixel left and one down f11→12, then pale bands replace the warm center. The small ivory parcel reads through f19–27. In `10bn` the rim merges part of the fly and legs as the wrapping begins. The player is one cell east but visually elevated above the spider.

**W07 • Scatter seeds.** Two drops read without a danger signal. The final anchors converge horizontally at local (1,12) and (2,17), with two clear rows between the settled husks. The bright toe fusion is gone. At f25 trailing ink still touches the claw at local (4,14) and (4,15), and f26 has diagonal contact at (3,16). The nearby rim makes this contact more obvious. A mask-only check found three separate 8-connected shapes on both frames by dropping just the trailing ink pixel at f25 and moving the second husk to (2,16) at f26. Lower priority than the web.

**W08 • Three Light Bars.** Both stems now join the body. All 36 Grove frames of this gesture have one 8-connected component, correcting splits at f8–18 and f26–30. The stems are subtle, luma 17–19 against 32–37 in sampled rain frames. The paired lights and wing silhouette remain legible. The common sheet is unchanged.

**Night.** At tick 9010 and light 20, both seed paths remain visible despite a gust across the first release. The wheel retains contrast, with the same f21 strand at 124 and gap at 45 or 41. Dark legs recede before the green knees. The night moth clip covers dust. The lit antenna gesture, fly capture and nearby rim at night remain unverified.

**Evidence.** Sequential frame inspection at 1×, selected enlargements, grayscale and atlas masks. Checked all 36 frames of each of these four B3 film gestures and the common moth's first gesture, both 36-frame repeats in `special/{07sw,10ww,10bn}`, `crowd/10wk` and `night/{07m,08m,10m}`, plus first repeats of `07st,07cv,10wt,10cv`. Sampled 24 frames of `setB3/compare-1.mp4` and 40 subject crops from `compare-3.mp4`. Frames are zero-based at 12 Hz. No continuous playback, Unity run or in-game test of these proposed edits.

Signed • B2 pixel-art reviewer, 29 December 2026
