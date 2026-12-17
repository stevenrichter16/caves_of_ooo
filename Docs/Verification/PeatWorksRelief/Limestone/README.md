# Limestone under the Sodden

The ordinary third and fourth limestone floors in the wetland now have chalk ridges, a darker mineral floor, paired stalagmites and an ore pocket. The traveler, stairs, contact shadows, damage bands and collapse use the upper cave's drawing rules. Four uneven ridge profiles replace the first draft's repeated upright bars. The rock keeps its profile as it splits. The visible wall and its Examine portrait come from the same tile. No change to loot, terrain generation, hardness, pathing or save format.

## What was played

On Dec 17, two isolated launch runs loaded the same world 2 save on floor 3 at (41,11), turn 10890. At (41,9) the player opened the menu for the ore cache directly north and backed out. The outline returned. From (40,4) the player walked north repeatedly into the wall at (40,3). The wall had 35 HP. Each strike took one point. The captured states were 34, 33, 25, 17, 8 and 3 HP, then rubble, then a step into the opening. The visible records at all ten recorded checkpoints matched before and after. F5 and a fresh Continue at turn 11330 gave the same 72 local records. The player walked back past the cache and climbed into sandstone on floor 2. Floor 4 coverage was automated.

![The stairs and the chamber](Hall.png)
![Openable ore cache and stalagmite](Pocket.png)
![Wall with 17 of 35 HP left](Crack.png)
![Rubble after the last strike](Breach.png)
![Standing in the breach](Passage.png)

## Rendering check

In the 1440 × 900 Unity Mac player, the eight walking passes averaged 2.70 ms before and 1.92 ms after. The renderer reused the existing terrain selection during each pass. The added detail used more tile writes, about 1,049 per walking pass versus 958. The first 34 hits averaged 0.415 ms after versus 0.394 ms before. They used incremental updates with no fog upload. The break redrew the map once and uploaded fog once for the newly disclosed area. An 86-frame idle sample produced zero environment passes. These are short CPU samples for environment sprites, not whole-frame timings. Unity logged a ComputeBuffer cleanup warning at shutdown in the earlier baseline as well as the new run. The source of that warning remains unverified.

Local comparisons under ~/coo-verification/runs/BrineShelf20261217 use ivoryBefore, ivoryFinal and ivoryLoad. The initial ivory-first.xml recorded nine expected failures for absent limestone relief, outlines of adjoining walls and damage changes.

The final ridges-native.xml group passed 390 checks with no failures. One allocation check was skipped because its positive control failed.
