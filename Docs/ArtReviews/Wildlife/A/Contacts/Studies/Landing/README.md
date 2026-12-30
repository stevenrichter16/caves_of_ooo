# W02 and W05 · The first landing

[Watch at normal and quarter speed](Return.mp4) · [Native poses](Poses.png) · [With an illustrative outline](Rim.png) · [Larger](Rim-2.png) · [Silhouette and value study](Shape-4.png)

At gameplay size, follow the Furrowstalker’s cream muzzle from the boot down to its folded paw. On the Pricklebrow Gecko, follow the bright eye and amber throat away from the hood. The pale tail bends behind the falling head.

**Source study.** The first release in AR3 went directly from a vertical or diagonal bite to the same lateral crouch. In the earlier northbound pounce, the fox turned to face left and landed on all four feet at once. The lower gecko folded so far that the player could lose its head in the surrounding dust. The new pose carries the nose back along the same line while one foot reaches down. The raised brow stays clear of the elbow. The first draft left a single empty pixel by several neighbors. The tighter final drawing leaves at least two.

## Read the comparison

The film holds each view for one second at speed and two seconds in a shorter, slowed window. The first pair of small views shows the earlier and new native poses. Each enlarged panel adds a sample rim. The Peat Works reaction is illustrative and lasts 140 ms here. The scene excludes live weather, dynamic neighbors, HUD and audio.

On the [native sheet](Poses.png), each pair has the earlier approach above the revision. Read down for N, S, NW, SE, NE and SW. NW and SE use an open corner. NE and SW use the tucked approach. The five columns show reach, pressure, release, gather and pivot or settle. Only the middle column changes. The [eight drawings](Shape.png) run N, S, NW and SW across each animal’s row. Read the color group, grayscale and solid silhouette from left to right.

The new release is visible from 106 to 160 ms for ordinary hits. An armor stop enters it at 60 ms, skipping the clamp. The first 25 cels, misses, lateral release, gather, pivot and standing sprites are unchanged. Cels 25–28 start at the cell’s regular centered pivot. Only the eastern diagonals mirror.

## Track both steps

The [motion ledger](Motion.csv) measures in native pixels. For each turn it tracks three centers of mass using the solid silhouette, the eye marks, and either the cream muzzle or the bright throat. Every row compares the step from pressure to release and the step from release to gather. The larger of those two displacements shrank for all 60 measurements.

| Feature | Largest earlier step | Largest revised step |
| --- | ---: | ---: |
| Solid body | 12.24 px | 9.01 px |
| Eye | 15.52 px | 9.43 px |
| Muzzle or throat | 16.73 px | 10.42 px |

For the upward fox the cream muzzle previously traveled 14.43 px then 2.24 px. It now travels 6.96 px then 8.53 px. The gecko’s eye on an open southeast attack went from 15.52 px then 1 px to 9.43 px then 6.08 px. A shorter step can still look abrupt, particularly on the broad diagonals. Test the low gecko spine and the tilt of the muzzle in moving cloud at normal zoom.

Recheck the [two atlas rows](Cels.png), placement ledger and margins against the pilot worktree containing the 29-column sheet. Run [Verify.py](Verify.py) with Python 3 and Pillow.

~~~sh
python3 -B Verify.py "$COO_MAIN"
~~~

All eight release drawings are connected with a transparent margin. In both orientations, the nearest pixel of the 31 tested native bodies or eight standing and hurt traveler masks in any adjacent cell was at least three steps away, counting diagonal steps. The lower diagonal also clears the tested number box. The check does not place a number on the attacker above a directly southern target. The game can withhold that number. These are projected measurements and informed self-review. Compare the separate Unity footage for actual timing and visibility.
