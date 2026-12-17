# Nearby silhouettes and the action hint

The sidebar used to claim the one tile it described. Its grey corners displaced the outline even though the player had simply walked closer. Removed the corner renderer and its target exclusion. The sidebar still describes the menu action. Look and aiming keep their separate cursors. The outline reuses the actual sprite and only updates its transform when the position, rotation or scale changes.

![One step east of the same crate, before and after](Crate.png)

On Dec 17 the isolated Unity Mac player loaded an earned private save under the Sodden, world 2, floor 2, at (41,11). Walked to the crate at (48,10) from the west, used C and east, backed out, walked around the north side and repeated from the east. The paired captures show the same zoom at (49,10), tick 10950. The visible cell surveys match here, including after closing the menu. The earlier west approach had a distant roaming enemy in a different position.

At the crate 152 idle frames caused zero environment passes. Opening inventory and returning restored the world once. Waiting one turn updated 71 of 2000 cells. These three samples had no fog uploads. This counts environment work, not every camera draw. Both runs used an isolated development package with the cave fog in progress.

The focused Unity run passed 111 tests including left and right crate approaches with the real sidebar query, menu suppression, returning to play, losing sight, reuse of the idle transform, and the existing proximity and fog cases. Local evidence is under ~/coo-verification/runs/BrineShelf20261217 in grey, halo and rim-first.xml.
