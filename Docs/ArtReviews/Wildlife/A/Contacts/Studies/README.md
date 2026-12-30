# Where the action reads

[Watch the latest uncaptioned cut](Seeing4/1.mp4) · [Check the native strip](Seeing4/2.png) · [Enlarge the strip](Seeing4/3.png) · [Return to the review](../README.md)

Five animals start in their restored poses. At normal zoom, try to identify what reaches the traveler and what happens to the traveler. The film samples native Unity crops for one second each at 60 Hz. No retiming of game events, interpolation or copied contact markers. The crop leaves the HUD outside the frame. The [sample list](Span-AR4.csv) distinguishes the presentation clock from the age of the actual submitted drawing.

## Start without the key

[Uncaptioned source performances](First/NoKey/1.mp4) · [Strip 1](First/NoKey/2.png) · [Strip 2](First/NoKey/3.png) · [Strip 3](First/NoKey/4.png)

These earlier studies compare three attacks for each animal on a plain ground. The [labeled drawings](First/Candidates.png), [silhouettes](First/Candidates-silhouette.png), [details](First/Candidates-detail.png) and [permutation](First/Key.csv) reveal the order. The reviewers had read the required production notes. Their first impressions were independent and unkeyed, with prior knowledge of the roster. They reviewed decoded frames. None is a user approval or a timed human recognition trial.

| Row in the study | Code indices left to right | What survived |
| --- | --- | --- |
| 1 · Pricklebrow Gecko | 2, 0, 1 | The first reader favored the high spring for its open jaw. I kept the planted nip in the middle. It places the hinge against the bib and the brow stays above the mouth. The spring could pass for a headbutt. |
| 2 · Furrowstalker | 2, 1, 0 | The third pose leaves the ground with the cream wedge first. The first had a clearer bite in isolation. The low drag suggested digging. |
| 3 · Reedback Grazer | 0, 2, 1 | The brace drives a blunt muzzle on bent knees. In the other two the nostrils compete with the eye or the raised jaw suggests a call. |
| 4 · Riverwarden | 1, 0, 2 | The middle take opens a dark wedge between tooth rows. A scoop made a continuous bright stripe. The angled strike looked like a shove. |
| 5 · Gin Frog | 0, 1, 2 | The high third hand was easiest to name on a clear ground. The first gesture aims a lower web at the traveler, where the high hand looked like a wave. This choice still needs work. In profile the pack hides the web and in a diagonal view it can read as a tongue. |

[First independent pixel read](PixelRead/First.md) · [Grazer alternatives](Grazer/README.md) · [Hunter and gecko alternatives](Hunt/README.md) · [Water animals](Bank/README.md)

## What changed in the player

1. **AR0 to AR1.** At the original event the traveler bent while the animal often stayed at rest. Commit `c1654a632` introduced the first attack sheet. [First play cut](Seeing1/1.mp4) and [clock](Span-AR1.csv). Read the [pixel notes](PixelRead/Seeing1.md), [animator's first read](MotionRead/First.md) and [critique](MotionRead/Review.md), then the [director's first read](DirectorRead/First.md) and [critique](DirectorRead/Report.md). The [old](GinDownAR0.png) and [first new](GinDownAR1.png) downward frog views show why reading the traveler alone is insufficient. The next correction kept a stunned body visible and canceled its interrupted attack.
2. **AR2 and AR3.** The [tucked jaws](Tucked/README.md) and [folded wrist](Bank/Neighbors.png) gave space to a bystander. A narrow jaw looked like a tether in open ground. The [broader diagonal](Corners/README.md) is allowed only with both side cells visible and free. [Third cut](Seeing3/1.mp4) and [clock](Span-AR3.csv). Compare [pixel impressions](FreshPixels/First.md) and [informed review](FreshPixels/Review.md) with [motion impressions](FreshMotion/First.md) and [motion review](FreshMotion/Review.md). The four full-screen films under [Release](Release) are AR3 evidence.
3. **AR4.** A sudden side turn made the animal lose its head on release. The [raised grazer neck](Neck/README.md), [hunter and gecko landing studies](Landing/README.md) and [matched recovery plate](ReleaseBeat.png) test the first drop. The [ledger](ReleaseBeat.csv) preserves the actual sample times. The [dust study](Dust4.png) and [times](Dust4.csv) cover the exposed gecko. These are different weather samples. The [fourth first read](FinalRead/First.md) and [follow-up](FinalRead/Retest.md) identify both the gain in recoil direction and the new wing-like gecko shape.

Source studies document the work at their respective dates. For example, the [early bank drawing code](Bank/pool.py) predates the final release cels. Use the [current atlas](../Checks/Atlas.png) and [latest films](../Watch.html) for the submitted work.

## Answer key for the 16 gameplay cases

The direction goes from the attacking animal to the traveler. Zero-based frame 20 in each one-second edit is the event. The hit reach is already present at that instant. No anticipatory cue was added.

| Case | Attacker and direction | What to check |
| --- | --- | --- |
| 01, 12, 15 | Gecko, grazer, hunter · west | Misses. A gap, short mark near the boot and no flinch. The gecko can look as if it only turned. |
| 02, 11, 16 | Riverwarden · north, southeast, east | The recovered snout clears the hood earlier in 11. A dark vertical neck in 02 can suggest a snake. |
| 03, 06, 10, 14 | Gin Frog · west, south, east, northwest | The fist does damage in all four. No numeral appears in 06. The full [HUD and log](../Checks/Hood/Contact.png) show why 06 differs from 01, 12 and 15. |
| 04, 08 | Grazer · northwest, west | The muzzle stays aimed toward the boot before the head lowers. |
| 05, 09 | Furrowstalker · east, north | The tail and spring read better in 05. The pale leading edge in 09 joins the boot. |
| 07, 13 | Gecko · southeast, west | Compare the new flare below the hood on 28–32 with the long, low profile in 13. The angled resting drawing survives in both. |

## Proposals for the next player pass

The following drawings are outside the game. Both preserve the A14 resting pixels and the recorded cadence. No performance or gameplay results are assigned to them.

- [Webbed fist](Web/README.md) and [trial drawing code](Web/pool.py). Raising the clenched knuckles while keeping the elbow down exposes 12 and 7 pixels in the east reach and press where the current drawing exposes 3 and 3. A higher swat missed one of the standing silhouettes, and a low hook missed a hurt pose. The reach in the open diagonal may still resemble a wave. Test the web against the leaning cloak, then the boot, from both sides.
- [Low tail](LowTail/README.md) and [trial drawing code](LowTail/pounce.py). The two upper points on the gecko's first drop splayed eleven pixels apart. Camera sampling also held this drawing for 83.324 ms in the southeast edit. Stagger the front pads and narrow the tips to seven pixels. Check the cost of losing fourteen opaque pixels in the shoulder and the extra travel of the eye on the way down. Compare the same frame in dust with both neighboring spaces occupied.
