# Back into the reeds

December 17, 2026. The same private version 8 save approached the reed maze from the oil cut on the west. These are crops from foreground Mac gameplay at 1440 × 900, one zoom step in. Each pair shows the previous build at left and the new build at right, except the last which checks Continue.

## A continuous crossing

The traveler came up from floor 1 at (63,13) into the flooded wood, made it south to the oil cut, and reached (79,6) on turn 9480. Walking east into Overworld.17.6.0 previously changed the traveler, frogs, water, reeds and fog all at once. The same art now carries across the border. The bandfrog at (0,4) is two steps north of the traveler.

![Turn 9490 at the west bank](Entry.png)

Six steps east the traveler took mire damage. The edge still follows the existing rectangular water cells. Neither the footing nor the distance across the water changed.

![Crossing the shallows at (6,6)](Rushes.png)

Four more steps east brought the traveler to the vine wall. The frog took different actions in the two walks. Only the position of the traveler, time and terrain match here. The wall just south is still too hard to tell apart from passable reeds. The cell at (10,7) shows the wall and the adjacent cells select reeds over the same kind of obstacle. The next pass should show the barrier and its state without hiding occupants.

![The bandfrog closes in on the second walk](MazeEast.png)

## Combat and Continue

Walking south hit the vine wall for one point and the adjacent bandfrog bit back. I saved here, hit the frog with the dagger for four points and dropped to 6 HP in the exchange. Continue restored the saved moment before the dagger attack. The traveler had 14/40 HP, the frog one cell west had 9 HP, and the wall was at 13/14. The fog boundary held.

![Immediately before saving and after Continue at turn 9600](Returning.png)

## Scope and cost

The shared art now covers ordinary Open Mire, Reed Maze, Peat Cuts and Bog Face in addition to the earlier flooded wood. The maze received this gameplay check. The other three were generated in renderer tests. Raised causeways retain their previous treatment pending a board and crossing pass. The new rule excludes named sites and saved lairs. It changes no generation, movement, combat or save rules.

Across the ten eastward steps after the crossing the environment pass averaged 29.71 ms before and 9.32 ms after. Average tile writes increased from 5,410 to 6,456 with the added layers. Each movement changed visibility and uploaded fog once. The wall hit also crossed a light change at turn 9600, so it is not an isolated damage cost. It took one full pass and no fog upload. Closing inventory took one pass with no upload. Idle samples of 121 and 118 frames and another 116 after Continue had no environment draws or uploads. These are short samples of this renderer on this Mac, not frame times. Both builds logged a ComputeBuffer disposal warning at shutdown. Its origin remains unclear.

The private evidence folder is ~/coo-verification/runs/SoddenShale20261217. Reeds.html contains the full frames. Compare returnDay with reedFinal and reedLoad. The initial banks-first run failed the ten new positive cases and passed the three exclusion controls. The wider run found ten checks expecting the original frog sheet even where the regional art now applies. The original species assets are still checked at the catalog. Tests also check the regional frame for each of the three frogs, the exact matching portrait, wetness, three damage flashes, removal and stale footprints.

The final banks-final.xml run passed 623 checks with zero failures. Three regional allocation checks were inconclusive because the counter missed the deliberate allocation.
