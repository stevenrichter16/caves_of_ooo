# W02 · Furrowstalker

At normal zoom the player should see the near paw dig and pull soil back, then in a separate action see the paw rise and wipe behind the ear. The far paw should visibly carry the animal’s weight in both gestures.

**R is my pick for a player test.** The [digging board](Dig.png) and [washing board](Wash.png) show the original in row 0, three alternatives in A–C and the proposed pair in R. Top rows show all 36 frames at source scale. The middle groups show each stroke at 4×. The phase labels describe R. The [value and silhouette board](Value.png) isolates the original and R.

## What changed

| Study | Dig for grubs | Wash behind the ears |
| --- | --- | --- |
| 0 | The tail and advancing nose drew attention away from the rake. | The amber fingertips blended into the ear. It was easy to see a stretch. |
| A | The low rake made the toe easier to find, but the long reach resembled a lower jaw. | Lifting straight up kept the far foot braced. The wrist looked like a second upright ear. |
| B | Pulling the head back made the scoop abrupt and obscured the jaw. | The front arc covered the light muzzle at the top. |
| C | The shorter reach still merged with the throat on later lifts. | The rear arc protected the muzzle. The long straight forearm drew attention beside the cheek. |
| R | A dark row separates the lifted toes from the muzzle. The bright toe travels back along the ground as the dirt moves. | The elbow folds near the body. Two cream pixels and an amber pad trace the ear, then drop toward the lip. |

Frame numbers start at 00 and run at 12 Hz. On Dig the paw lifts on 06, 11 and 16, plants on 07, 12 and 17, pulls on 08, 13 and 18, and tucks on 09, 14 and 19. The original sneeze and recovery from 24 onward remain intact. On Wash the paw travels one pixel across the ear on 11–12, 19–20 and 27–28. It starts down on 13, 21 and 29. The dust burst starts near the ear with a slightly shorter throw.

## Scope and remaining checks

The [pixel checks](Checks.txt) found 51 changed frames of 360. Both actions retain their palettes and original return to rest. The [value study](Value.png) shows the blocked forms. In a [second reading](W02SecondLook.md) the reviewer advanced both gestures and identified the ambiguous toes on the lift.

These comparisons are informed source critique over an estimated A11 field. The native generator in `Tools/Live16x24/Wildlife/pack.py` at `e9de244d3` carries R. The current films on the [review page](../../../README.md) identify the integrated version separately.
