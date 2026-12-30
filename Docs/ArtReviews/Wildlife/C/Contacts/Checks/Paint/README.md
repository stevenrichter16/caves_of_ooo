# Comparing a local update with a full redraw

[Results and log digests](Results.csv) · [All checked steps](Steps.csv) · [Reproducible evidence](Samples.zip) · [Return to the technical review](../README.md)

This isolated route compares the current tilemaps to a synchronous full RenderZone in the same state. World and camera follow the 1920 × 1080 FrameStudy run. Extra work in this mode excludes these runs from timing.

Both players passed all 68 comparisons. The control checked 2,576,000 tilemap cells. The candidate checked 2,516,000. Neither logged a mismatch. The difference comes from the transition from 17 to 19 layers on wade 3 in the control and wade 18 in the candidate. This probe records the number of available maps and whether they match a repaint within each step. It cannot attribute a change in layer creation time to a particular system.

The expected order per build is 20 wades, 20 walks, 12 door toggles and 16 pack moves. Each map has 80 × 25 cells. The check includes the grid’s current child tilemaps, including nested layers, and excludes the two popup maps. It compares the sprite or tile identity, color and transform. The number of maps can change between steps. The test checks changes within a build. It does not require two different versions of a drawing to share the same colors. It does not exercise every species or the appearance of an attack.

To recheck, extract the archive. It includes the project reader, the complete phase data and just the comparison lines from each player log. The original logs stay outside the package. From the extracted folder run both commands with Python 3.

```sh
python3 -B report.py --check-paint CBaseS/paint.log CBaseS
python3 -B report.py --check-paint CR5/paint.log CR5
```
