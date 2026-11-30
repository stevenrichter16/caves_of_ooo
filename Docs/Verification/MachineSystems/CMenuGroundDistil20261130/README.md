# Ground work and brine output choices in the C menu

Two usable choices now share one row for setting down a kit, laying a
device, planting a seed or spreading a material. A single usable action
stays on the first menu. Blocked options still explain what is missing.

A still offers one distillation row per pair of flasks. The two results
are **2 water** and **1 water + crust**. The selected option shows the
inputs and destination. F1 names that exact recipe. Fixed stills with
multiple ready recipes group them under **Distil brine**. Camp stills
show the row under **Process mire and brine**.

## Mac playtest

The test used a private fork of the earned Peat Works camp save. An
empty flask, a hush strip and frog oil were supplied to complete the
choices. The camp, its torch, the brine and the traveler’s position
came from the existing save.

| Action | Observed result |
| --- | --- |
| Open and back out of the device and material menus | Tick 5170, with the starting supplies and fuel intact. |
| Choose the hush strip | Tick 5180. Hush strip 15193 became laid strip 15195 at (42,3). The cord, oil and sand stayed in the pack. |
| Choose the crust result, read F1 and return | The same option remained highlighted, with its specific cost and yield. |
| Confirm the distillation | Tick 5190. Flask 10242 went from 12 to 8 brine, flask 15192 received 1 water and crust 15196 appeared at the traveler’s feet. The torch spent 5 fuel plus its normal burn. |
| Quit and choose Continue in a fresh launch | Both flasks, the laid strip, the crust and the torch fuel matched the saved state at 5190. |

The signed universal Mac app was built from `a92374602` with no errors
and four warnings. Play ran on Apple Silicon. The launch checks preserved
866 normal save files, restored both preference domains and checked
the retained Mac apps. Independent review confirmed the screenshots,
the selected recipe and the saved results. The material group was
browsed in the app. Planting, kit placement and the fixed still were
covered by native EditMode checks.

The focused run passed 314 of 317 checks. All three failures reproduced
with identical messages on `6da58f2a4`. They cover the placement hint’s
capitalization, the fire warning when moving a box and a still reader
fixture. All new C-menu checks passed.

[Ground menu](01-ground.png) · [Device choices](02-devices.png) ·
[Brine output choices](03-brine.png) · [Exact observations](observations.json)
