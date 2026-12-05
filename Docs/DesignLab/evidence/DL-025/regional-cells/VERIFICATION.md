# Regional chart in the running game

The seed-84 Gantry character opened the map from the ground by pressing Shift+comma. The chart showed the region around the traveler. V showed all 20 × 20 cells in the compact view. V again restored the regional chart. Both runs used separate copies of the same [published Gantry start](../replay/README.md) at tick 110. The baseline used gameplay `ee83af8c0`, the regional build `92aceb575`. These are ordinary native Game view screenshots from Unity 6000.3.4f1. Inputs and projection checks were operator-directed.

| Native window | Previous cell | Regional cell | River sign before → after | Wetland sign before → after |
| --- | --- | --- | --- | --- |
| 2311 × 1173 | 89.7 × 49.5 px | 200.7 × 110.8 px | 19 × 21 → 44 × 48 px | 19 × 14 → 44 × 32 px |
| 1366 × 768 | 51.6 × 32.4 px | 115.6 × 72.5 px | 12 × 14 → 25 × 32 px | 11 × 10 → 25 × 21 px |

Cell pitch was measured between adjacent tile centers projected by the active camera. Sign dimensions are the bounding dimensions of the colored strokes in the western cell’s upper-middle and upper-right positions in the actual screenshots. The values exclude the dark sign backing. The selected cell [6,8] showed road, river and wetland, and Look included fields at both window sizes. [Wide before](before-look.png) · [Wide after](regional-look.png) · [1366 before](before-wxga-look.png) · [1366 after](regional-wxga-look.png) · [Measurements](projections.json)

- On the [first chart opening](first-open.png), Gantry occupied the central cell. Moving the traveler one step west put that cell at the center. [West in travel mode](travel-west.png)
- While inspecting [6,8], V retained the selection in the [full world at 1366 × 768](world-wxga-look.png). Resizing retained the same cell in the [wide full-world view](world-wide-look.png). Toggling back retained it in [wide regional Look](regional-look.png).
- Moving the inspection cursor seven steps west and nine north reached [0,0], aligned the frame to both world edges, and stopped there on surplus inputs. The traveler stayed in Gantry [7,8]. Escape returned to the traveler. Shift+period entered Gantry. [Northwest limit](region-edge-look.png) · [Back in travel](regional-chart.png) · [Entry](gantry-entry.png)
- On a fresh Continue, the top-left 1810 × 996 pixels of the local playfield were identical between builds, including the position of the player, roads and buildings. [Ground before](before-ground.png) · [Ground after](after-ground.png)
- On the first launch immediately after compilation, an additional Editor assembly reload interrupted provisional startup. Its ground-only frames were discarded. The recorded candidate checks began after a fresh restart with the saved character, correct active zone and tick verified. The Editor finished out of Play with the original window preset restored.
