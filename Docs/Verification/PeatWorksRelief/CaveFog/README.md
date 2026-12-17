# Shared fog below the Sodden

The surface and ordinary underground areas share a ground-fixed veil with soft edges. The cave camera casts a warmer light, so the mist compensates for that cast. It does not drift or consume game time. Unexplored cells are opaque. A visited cell outside sight shows a subdued last observation of rock, floor or basin. No creature, inventory, damage state or live liquid reading is stored. The optional Cave.SeenTerrain.v1 field uses 2,668 base64 characters per recorded 80 × 25 map. Older saves can start with the already disclosed static ground and walls. A pool needs to be seen to be remembered.

## Play on Dec 17

Isolated Unity 6000.3.4f1 Mac player, 1440 × 900, private save in world 2. Same walk from the stairs at (41,11) toward the brine and back to (40,12) on floor 2, turns 10840 through 11040. The visible records matched exactly at both ends. A distant gleaner wandered differently midway. After F5 and a fresh Continue all 147 records at the return matched irrespective of ordering. Descended to the limestone floor, walked up to the ore cache, returned upstairs and checked the edge again. Two floor-three object IDs differed between the generated runs, with matching positions. Actual play covered floors 2 and 3. Other supported cave depths were checked in the renderer.

![The near side of the brine chamber](Shore.png)
![Returning to the stairs](Trail.png)
![Downstairs in limestone](Chalk.png)
![Before saving and after Continue](KeptFog.png)

In a separate paired approach after filling a flask, cracking quartz and wading, the traveler exchanged dagger strikes with a marlback gleaner at (39,9). Combat rolls differed. The hostile silhouette remained visible and the fog stayed behind the encounter.

![Fight near the pool](Underground.png)

## Rendering cost

The same 20 full movement passes averaged 5.91 ms before cave fog, 11.51 ms in the first version and 7.98 ms after optimization. Median for the last run was 8.07 ms, maximum 9.21 ms. Counted tile writes fell from 8,134 to 4,918 per full pass. These are CPU measurements inside the environment sprite pass on this Mac, excluding most of the frame. Timing varies with system load.

Visibility is sampled once per relevant cell. Edge weights are precomputed. The drawing key skips unchanged cells and sheets. Empty overlay writes are avoided. On that walk there were 20 uploads for 20 changes of view. A changing view still submits the full sheet. Across the whole sample 11,228 fog cells changed and 51.48 ms went to fog including 1.53 ms in the upload calls. The new fog costs more than the old flat background.

Near the crate and after Continue, 152 and 149 idle frames had no environment passes. Returning from inventory restored the map once in each run without refreshing the texture. Waiting updated 71 or 90 cells, again without a fog upload. Automated isolated visibility changes repainted nine fog cells on both the surface and underground.

The focused regression group passed 1,431 tests with no failures. Three inconclusive and one skipped allocation checks lacked a working positive control. No allocation-free claim. Local evidence under ~/coo-verification/runs/BrineShelf20261217 includes wisps-suite.xml, rawBed, below, speed, lastMist, halo, mistCombat and CaveFog.html.
