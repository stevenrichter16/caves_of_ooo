# B3 motion retest

At 1× look for the hound's raised muzzle, two seeds dropping from the bill, separate moths trading height, a bat hanging by its feet and a spider handling silk with a pair of legs while six brace.

**Verdict** — No serious new movement, attachment or recovery failure found. The active spider's interaction outline still obscures most gaps in the web. Check the targeted fix in both the rainy Grove and the cave. These findings cover captured B3 `163efb2f9287e540edbd8163614c2b104b7398b3` before that fix. They are an informed critique. Only the user can approve the art.

## Recognition and changes from B2

Pixel comparison of exported 32 × 32 RGBA poses found exactly four changed actions. Each range below is local to the gesture, numbered f0–35 at 12 Hz.

| Action | Changed frames | Motion read |
|---|---|---|
| W07 Scatter seeds | f5–7, 9–34 | The bill loads f5–7 and 19–21, releases f8 and 22. First seed touches f13, rebounds f14 and rests f15. The second skirts the toe f25–26, lands farther below f27, hops one pixel f28 and rests f29. Separate five-pixel seeds are visible f22–24 and 27–30. Both clear by f35. |
| W08 Three Light Bars, Grove | f4–31 | All 36 silhouettes are eight-connected. The right feeler now meets the head throughout both folds. The light pulses still carry the gesture. |
| W10 Spinning Wheel | f5–31 | Rear pair rise f2–8. Six legs brace as the rim forms f9–16. Openings around the hub show the work f14–25. Inner silk clears through f27–31. The former bright clump during collapse is gone in the unoutlined view. Rest f34. |
| W10 Bundle a Fly | f2–29 | Warm red on gold and fluttering wings f2–11 separate the fly from the web. Feet close f9–12, then bands build f12–18. The wrapped bundle turns f19–27 and disappears behind the abdomen f28–30. Feet return f32. Continuous handoff. |

All 46 other actions match B2 pixel for pixel, including the W06 howl, W08 Courtship Spiral and W09 hang and roll. The base moth sheet also matches. All 50 opening and closing poses equal the corresponding neutral pose. The unchanged source gestures retain the reads in [the B2 review](../B2/Animator.md).

## Gameplay

- **W07** — In `07sw` and `07cv` the outline visually joins the second seed to the foot briefly. The seed touches the toe's mask f25–26 but its approach, rebound and lower resting point stay clear. I would keep this path.
- **W08** — The delayed outline is resolved in the sampled Courtship Spiral and Falling Leaf loops. At `08ce` f18, 44/44 mint pixels align with the current frame's rim, up from 9/40. The full two-loop counts are 4,388/4,388 in `08ce` (Courtship Spiral) and 2,875/2,875 in `08le` (Falling Leaf), using the B2 review's color tolerance and four-neighbor rim. In Courtship Spiral, edges can meet during the f17–19 pass. Two wing colors and trajectories remain readable. In `08ck` and `08vk` a neighbor's own wing motion adds clutter.
- **W09** — In cave `09cv`, the climb f2–5 and turn f6–9 lead to a catch f10. Heels hold f11–25 as wings fold and reopen. The grip is dark and there is no drawn branch. Two bright eyes persist in all 36 poses, making the suspended head readable. Unwind f26–31, settle f34. In `09ba` those eyes and the lit wing edge trace a continuous roll through vertical f13, upside down f18 and vertical f23, followed by a small overshoot f29–33.
- **W10** — In `10bn` the nearby border softens individual wraps but the capture and tuck remain clear. The wheel works in the main rainy take, dry `10wt` and crowded `10wk`, where the adjacent spider carries the outline. In `10ww` and `10cv` the active spider carries it. The rim fills the lattice and hides the moving toes. Recheck f14–29 and the f35→0 seam in both after limiting the rim to opaque pixels for this gesture.

For the wheel, I counted transparent pixels between the outermost drawn pixels per row within x8–23, y4–12, f17–26. Of 389 gaps, 346 in `10ww` and 347 in `10cv` carry the rim color, versus zero in `10wt`. I used ±6 per RGB channel around (105,147,124) in the Grove and (126,135,104) in the cave. From source masks the predicted mean uncovered pixels per pose are 4.2 at alpha ≥189, 15.5 at ≥206 and 26.2 at ≥246. The higher thresholds are predictions only.

## Evidence and limits

I reviewed ordered frames from `setB3/compare-1.mp4` at 1×, exact RGB crops in `B3/film`, selected enlarged `B3/special` loops and stills, plus samples from all 11 `B3/crowd` loops. Logs have all 360 ordered frames for each of five main takes, two ordered 36-frame cycles for each of 25 specials and 11 crowd takes. Sampled transitions show no stranded visitor, seed or web. Static and return stills hold body placement. Hover phase can differ. Empty stills clear the subjects.

The main takes use the standalone player at scale 1, 1280 × 800, south, tick 3610, forced study. These checks are frame-based. They do not establish real-time perception, every display refresh, ordinary triggers, interruptions or all possible neighbors and lighting.
