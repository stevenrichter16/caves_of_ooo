# Larger cells for regional travel

The chart opens on a roughly **9 × 9 region** around the traveler. Press **V** for the whole **20 × 20 world**, and V again to see larger cells around the same selection. **L** inspects terrain. Keyboard Look can pan beyond the first region; Escape returns the view to the traveler.

![The same selected cell from three 1366 × 768 screenshots at one pixel scale](same-cell-same-scale.png)

Each panel is an unscaled 222 × 148 crop centered on the same selected cell. The regional change is in the camera framing. Its 96 × 48 detailed tile art and the share of the tile occupied by each symbol are unchanged.

| Gantry, same mixed cell at 1366 × 768 | Actual cell size |
| --- | --- |
| [Previous detailed chart](before-wxga-look.png) | 52 × 32 screen pixels |
| [Regional chart](regional-wxga-look.png) | 116 × 73 screen pixels |
| [Full world with the same cell selected](world-wxga-look.png) | All 400 world cells visible |

On the regional chart the river mark grew from 12 × 14 to 25 × 32 visible pixels. The wetland mark grew from 11 × 10 to 25 × 21. In a same-cell comparison, one simulated reader saw the three signs in both frames and was more confident identifying tracks, reeds and stacked waves in the larger frame. Watercourse versus standing water was still uncertain from the silhouette alone. Look names every qualifying terrain type, including fields when the other three marks take the display slots. [Reader’s words](SYMBOL-READING.txt)

Gameplay source `92aceb57592bafed8f5f36595545a50e9f8b061a`. One cell still represents one 80 × 25 ground chunk. At 2311 × 1173 the cells grew from 90 × 49 to 201 × 111 screen pixels. All 84 focused Unity checks passed. The same saved Gantry ground view matched pixel for pixel in the tested playfield. [First open](first-open.png) · [Widescreen region](regional-look.png) · [Widescreen overview](full-world.png) · [Native evidence](VERIFICATION.md) · [Test results](unity-92aceb575-clean.xml.gz)
