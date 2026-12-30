# Informed pixel-art critique · crowded diagonal attacks

At normal zoom, the player should be able to trace a single animal's moving part to the traveler and see who took damage, even with a creature beside the point of contact. The [native guesses](First.md) were recorded before viewing the 2× sheet and the game footage. This is an informed review. No changes or retests of proposed fixes were made.

**The most consequential misread is in the crowded southeast shots.** The scorpion stands directly over the traveler. Its claws sit alongside the strike and the usual damage number is unreadable in all five cases. The short, dark Riverwarden strike can look like a hit from the scorpion. The gecko can look like it stops in the dust. In the northwest shots it is easiest to credit the stationary upper frog for the lower animal's movement, especially when both are frogs.

## Gameplay evidence

[Open NW](../Release/After/nw/RealTime.mp4) · [Crowded NW](../Release/Crowds/tight-nw/RealTime.mp4) · [Open SE](../Release/After/se/RealTime.mp4) · [Crowded SE](../Release/Crowds/tight-se/RealTime.mp4)

The attacker starts below-right in NW and above-left in SE. The traveler recoils. The new log entry and HP change identify the traveler as the person hurt each time. The neighboring frog and scorpion stay in their own positions. The apparent contact is low at the boot or shin in NW and high at the hood in SE. The log names the head for all except the Riverwarden, which names the feet. The visual point alone does not establish anatomical hit location.

![Five pairs of native crops](Pairs.png)

The rows follow the animals in the table, NW then SE for each. Left five images show the open encounter, right five show the crowded one. Each group gives the previous frame, first contact, final held frame, first release and a settled pose 24 frames after contact. [4× first contacts](Contact.png) and [1× grayscale](Value.png) use one column per animal and four rows in order of open NW, crowded NW, open SE and crowded SE.

| Attacker and traveler HP | First contact | First release, open / crowded NW | First release, open / crowded SE |
| --- | ---: | ---: | ---: |
| Reedback Grazer, 40 → 38 | 18 | 23 / 24 | 23 / 24 |
| Furrowstalker, 38 → 34 | 110 | 116 / 113 | 116 / 116 |
| Gin Frog, 34 → 32 | 202 | 208 / 208 | 208 / 208 |
| Riverwarden, 29 → 22 | 294 | 298 / 298 | 298 / 297 |
| Pricklebrow, 32 → 29 | 386 | 392 / 390 | 392 / 389 |

Frames are zero-based within each film. Each scene is a separate segment. The HP sequence restarts between the last two. The ordinary stance changes directly to full reach on the first displayed attack frame. Holds last about 108–134 ms by presentation timestamps. Crowded SE frames 294–296 span 108 ms before release and 386–388 span 133 ms. This leaves the first pose to explain most of the action.

## Priorities for a focused retest

1. **Keep damage attributable to the traveler.** The five open SE numbers are 2, 4, 2, 7 and 3. At the same positions in crowded SE I see the scorpion throughout. In the central 11 × 15 pixels of each badge, 110, 119, 71, 66 and 147 pixels change by at least 40 luma levels on first contact in the open shots. Each crowded shot has zero such changes there. This establishes the lost cue on screen. Layer order and deliberate suppression are both unverified. Test a free position on the traveler's right, with a short pointer anchored at the hood, and keep both neighbors unobscured. Compare against all five open scenes.
2. **Keep the gecko's head visible through dust.** At 386–388 in crowded SE only the blue rear and tapering tail survive strongly. The pale face at the hood joins the scorpion's left claw. At 386 in open NW the face also fades, while a conspicuously rectangular brown patch remains under the vacated stance. Along screen row 320, luma is near 105 across x481–490 and about 136–137 at x478 and x493. Check where dust is attenuated. Test following the moving opaque head and trunk, leaving exposed ground under the old pose dusty. Keep the angled rest and separate tail.
3. **Separate the Gin Frog's fist from its mouth and the other frog.** At 202–207 in crowded NW, the upper frog's foot, lower frog's brow and the rising arm form one pale cluster. The front-facing eyes survive in the open shot. My native reads of the sideways reach were tongue or hand, while the gameplay log explicitly names a left fist. Leave the eye pair in place. Try a dark notch below the cheek, an elbow projecting one pixel farther out and a compact, squared end wider than its wrist. Keep one dark row at the top of the moving brow where the two frogs touch. Check the original sideways cases 3 and 10 as well as both diagonals.
4. **Preserve the Riverwarden's jaw.** At 294–297 in crowded NW, the upper frog hides much of the jaw root. At 294–296 in crowded SE, the dark face nearly disappears between the water and the scorpion. Two outline edges survive but a closing mouth is hard to infer. Try one connected light cluster on the lower jaw with a dark slit above it. Carry the cluster through the hold and close the slit on release. Confirm that the slit remains visible against reeds and water.
5. **Protect the clearer field silhouettes.** The Grazer's planted legs and gold neck survive 18–23 in crowded NW, but the tip runs into the bright frog rim. Try a dark upper edge just along the muzzle. The Furrowstalker's russet tail and spring survive at 110–112 in crowded NW. Its pale paw joins the frog's foot, then detaches at 113. Test a one-pixel dark boundary above the paw, preserving reach. Native cases 12 and 15 could be simple turns. Compare a short forward-facing nose or paw held clear of the traveler before recovery, without changing the outcome or timing.

## Limits

I inspected local decoded frames from the 1280 × 800 movies, including the HUD at contact, all frames as native crops, grayscale and nearest-neighbor enlargements. This is frame-based evidence. Uninterrupted real-time playback, engine state, precise sprite masks, performance, input timing and other facings remain unverified. The proposed pixel changes are review suggestions only.
