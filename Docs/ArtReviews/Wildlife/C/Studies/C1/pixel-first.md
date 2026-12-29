# C1 pixel review • independent first read

The gameplay test for me is whether I can name the animal, facing, gesture and affected space before I know the context. I looked only at AGENTS.md, the required standards and then 00.png followed by 01.mp4 before writing this section. I read the native still first. I then stepped through all 360 native frames in order as ten contact sheets, 36 frames per interval at 12 Hz. This covers each source frame but does not establish real-time perception. Slots below are zero-based, left to right, and gesture numbers refer to three-second intervals.

- **0** Tiny dim green thing with a yellow vertical mark. First thought was a grasshopper or mantis. When its outline goes up to the left in 5 it seems more like a little bird with a wing, bill facing right. It pecks or bows right in 0, bends back left in 2 and 3, flutters or fans in 4–5 and crouches again toward the end. Body and most of the head disappear against gray. Least sure of this one.
- **1** Curled little brown snake or sleeping rodent. The head faces left and its lifting and craning in 1 and 7 look very snake-like. It hunkers down in 0 and 5, pulls in its bottom loop in 3–4, sways or rocks in 6. Several of the small turns or tucks are difficult to name.
- **2** Green frog facing me, unambiguous. Lifts something near its left side on screen in 0 and 5, flattens and shuts eyes in 1, stands or puffs up in 2, opens mouth in 3, seems to wipe or roll in 4, flicks a red tongue up-right in 6 and winks in 9. Puffed throat versus standing is hard to distinguish.
- **3** Rust-red beetle, crab or other armored bug. A symmetric stack of bands and many legs. I'd guess seen from above with head toward the top, though the ends are hard to tell apart. Feet shuffle, tuck together or spread, an upper feeler or claw sweeps left in 7, and the body contracts toward the middle at the end. Hard to say which part moved in 0.
- **4** Green coiled snake facing left. Rears and shows a tongue to the left in 0, seems to turn its face toward me in 1, curls up to rest in 2, lowers in 3, scans in 4, waves a tail in 5 and rises tall again in 9. Strongest readable action with the frog.

All five stayed in their own space. I saw no movement into another tile, transfer of an object or indication of lasting danger. The two tongue flicks read as local gestures. These are source views, so I cannot judge the gameplay grid or actual interaction yet.

## Enlarged, still blind

I then viewed 02.png, sampled 03.mp4 at native frame indices 1, 7, 13, 19, 25 and 31 of each 36-frame interval, then viewed 04–08 in that order. I checked a grayscale and solid-mask diagnostic of the two still rows, excluding likely shadow colors from the flattened background. The mask is an estimate, especially at the feet. The seven columns of 04–08 are poses 0–6, rows 0–9. These sheets cut off the lower one to three rows of the resting animals, so for the feet I relied on 00 and the movies.

1. **Panel 0, bird, most urgent.** The black mask immediately looks like a small long-tailed bird. The ordinary art loses that shape. On the gray field its bill and legs have approximate 8-bit luma 75 and its wing fill 76 against background 72. At row 0 poses 2–5 a floating cream spot survives the peck. At row 5 poses 2–5 the light wing stripe finally anchors the gesture. Try the existing lighter brown on the two-pixel bill, carry a two-pixel lighter green edge from crown to nape and run a connected three-pixel midtone over the folded wing. Keep the breast the brightest mass. If the idle is locked, compare a separately authorized variant first.
2. **Panel 1, likely snake.** A low heavy head and folded return on the floor read well in outline until the little gap closes. Row 5 poses 3–5 bury the mouth against the brown coil. The tiny red tip against brown looks like part of the eye or tail. Pull the muzzle and attached fork up one pixel at peak and leave a one-pixel dark break between the golden lower jaw and the lower coil. This also makes the difference from the green, upright snake easier to keep.
3. **Panel 2, frog.** Wide front, gold eyes, pale belly and split toes are clear. Row 4 poses 2–5 lose both eye humps and the hands go green on green. The head looks crumpled. Preserve one dark stroke along the inside of each forearm and offset the two hand crests by one pixel vertically, letting one brow stay visible into the wipe. Preserve the strong mouth opening in row 3.
4. **Panel 3, scorpion seen from above facing down.** I reversed the ends at native size. The dark outer mask connects the sting to the top of the carapace in rest, leaving a handle shape. At row 0 poses 2–5 the lower point of the curl lies against the upper limb. Keep a one-pixel clear field between stinger and limbs except at intentional contact. Tilt the last two light pixels inward like a point, keep the two bright down-facing eyes and give each pincer an actual dark notch when open. Follow the sweep in row 7, which reads best.
5. **Panel 4, snake.** The front stripe and forked red tongue separate it immediately from the brown one. In row 2 poses 3–5 the eye is very hard to find. Jaw and front coil make one bright spotted rim. Preserve the round tucked contour, add a one-pixel dark separator under two of the jaw pixels and group the two strongest lights at the snout instead of the coil. Distinguish rows 3 and 6 by opening space in the raised neck of one of them. Keep the excellent extension in row 0.

The priority is panel 0's value separation, followed by panel 3's tail silhouette. These are diagnostic suggestions. No game assets were changed and no approval is implied.

## Informed second read and actual game crops

After recording both blind sections, I read the decision library, director’s workflow, backlog, behavior manifest and C field brief. The order is W14 Magpie, W12 Sari Snake, W15 Reedfrog, W13 Scorpion and W11 Viper. I checked the corrected 04–08 sheets. Their lower edges now show the feet and coil shadows. The cropping concern applies only to the earlier presentation.

For field-C1 I inspected 00, all 360 frames of the 12 Hz movie 01 in temporal contact sheets, 02, six samples of the first interval of 03 and the five 04–08 keyframe sheets. This is an informed review of actual terrain crops. The native frame review is complete. Real-time perception, the full HUD, adjacent interaction outlines, ordinary triggers, alternate bodies, night lighting and post-fix results remain unverified here. Coordinates below are 0-based within the 16×24 native cell. Frame numbers refer to the first 36-frame action of each atlas. I checked the C1 source pixels at those frames.

### W12 Sari Snake

The broad hooked profile at rest is differentiated from Wardline. I compared the 16×24 top-left South idle0 alpha masks used by FlatPixelStumpFaunaCatalog with the new body. The old Sari and Wardline differ at just 2 of 384 positions. C1 resting Sari differs from Wardline at 71. The new wedge of open ground under the cheek is the most useful difference. Retain that rest and the lower center of gravity relative to W11.

The read fails at the bottom of Stone bask, row 0 poses 3–5. As the chin drops the left end of the near roll projects just as far as the face. At source frame 18 the whole bottom of the muzzle joins the roll. The pale jaw and pale scales run parallel and the outer silhouette reads as a curled mammal or a rock. This happens even before the dust. During Scale rub, row 6 poses 2–5, dust also washes over the eye and outline.

Test a 2×2 recess at x0–1, y19–20 for the widest roll during landing. Retain the chin seam x2–4 y19. Drop the four near-coil highlights x4–7 y20 one value so the jaw owns the strongest light. Ease into the recess with the neighboring wide poses. Keep the head low, red pit and right shoulder intact. Compare the same Stone bask and dust-covered Scale rub against rest and Wardline in silhouette, then in normal color. This addresses the first-read identity issue more directly than a larger eye.

### W15 Reedfrog

The body and planted far leg remain recognizable in wet grass. The near-side rise in Oil rub read as a wave. The upper web and hip glint sit at eye height at poses 2–3. On Reedfrog-Marsh source frames 13 and 23 the white marks at x1–2 y12–13 are as bright as the near eye and compete for attention in the rain. There is already a dark separator at x3. Keep it. Place the oil glint around y16–18 and let it appear behind the web as it descends. Hold the knee at one height through the downward stroke so the palm alone draws the short path. Do not widen the brow or raise the hand farther. Compare against Hind web stretch, which should keep the taller silhouette. The distinct eyes, feet and mouth opening elsewhere are strong.

### W11 Viper

Taste the breeze reads correctly, including the left-facing fork above the stripe of path. At Viper-Field frame 13 the fork is high left at x1–4 y1–3, while the taper is down right near x15 y19. I never mistook the tail for a second head. Preserve the extension and staggered flicks. The head hiding in row 2 is intentional for Thread the loop. My earlier blind suggestion to keep the eye visible should apply only before entry and on reappearance. The bigger opportunity is to move the emerging snout a further pixel beyond the rim so the through-motion reads instead of sleep.

### W14 and W13

On grass the Magpie's outline separates better than on the neutral gray, though the lowest bill still disappears. A restrained brighter bill tip at probe contact is a more focused test than a new bird body. On sand the Scorpion's separated pincers improve the read. Stinger polish looks local and harmless, with the tip hard to follow in blowing sand. Preserve deliberate foot contact. A single-pixel gap immediately before and after could clarify where it touches. No animal suggested a strike at a neighbor, a dropped item or a new hazard in these views.

These notes contain observations and proposed retests only. No repository files changed.
