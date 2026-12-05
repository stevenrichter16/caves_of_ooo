# The Spread, one surface chunk at a time

Open the chart at Gantry and the 142 chunks of the Spread form the outline of the region. Each occupies its actual position and represents an 80 × 25 surface. The amber fill and underline show where you stand. In Look, a cyan outline marks the chunk you are inspecting. Both marks fit on the same cell. **V** opens the full overworld, including the neighboring regions. [Regional sheet](spread-region.png) · [Look one cell west](spread-look.png) · [Both highlights on Gantry](same-cell.png) · [Full overworld](full-overworld.png)

The darker hatching is uncharted ground. Bright terrain comes from the explored tiles in the character’s saved surface chunks. Walking brings roads, water, field rows, trees and other ground into the drawing at their local positions. The chart can show up to three survey marks over a chunk, and Look lists every qualifying factor. Opening the chart reads the ground already available to the character. It does not generate the rest of the region. [Gantry ground](gantry-ground.png) · [Narrow window in Look](spread-narrow-look.png)

## A walk west of Gantry

The builder used ordinary controls on seed 84, geography edition 2, starting from a disposable copy of the turn-110 Gantry save. After walking three steps west on the ground and reopening the chart, the same chunk showed strips of field and a stretch of road behind its marks. The comparison enlarges two 60 × 37 pixel crops from the native 1366 × 768 frames fourfold. The entire crop matched pixel for pixel after Save and Continue at turn 190. [Before walking](west-before-walking.png) · [Ground view](west-ground.png) · [After walking](west-after-walking.png) · [After Continue](west-continued.png) · [First-person journal](PLAY.txt)

![The same chart cell before and after exploring the ground](west-chunk-comparison.png)

Two northward steps on the chart reached Cinderhold, switching to the Grovelands sheet. At its edge, Look stayed at Cinderhold. The builder switched to the overworld and inspected the adjacent Spread cell. Switching back returned inspection to Cinderhold. [Grovelands sheet](grovelands-region.png) · [Look at the edge](grovelands-boundary.png) · [Inspect across the border](overworld-across-boundary.png) · [Return to the regional sheet](return-to-grovelands.png)

## Reproduce

Use gameplay commit `ac52671799c72b2a3660e36108bf0cf44bcbd299` and the published seed-84 Gantry start. Continue, then press **Shift+,** on the surface. Press **L**, then **Left** to inspect the western chunk. **Esc** returns to travel. Move left and press **Shift+.** to enter the occupied chunk. Walk three steps west, open the chart again, then save with **F5** and Continue. **F1** opens help. [Disposable replay start and instructions](../replay/README.md)

The region follows its own bounds and the available window. At 1366 × 768, the Spread cells measured about 60 × 38 screen pixels. At 1024 × 768 they measured 51 × 32, with the same Look target retained. The Unity EditMode run recorded 271 passes and zero failures. Six allocation tests were inconclusive because the runtime counter could not detect their positive control. This outing used builder-directed play. [Native test results](unity-ac5267179-clean.xml.gz)
