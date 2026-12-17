# Sumphold boatyard · December 17, 2026

## What changed in play

The traveler used to change shape and lose the dark hood outline at the edge of the district. The route from Cutbank through the dressing shelter into Sumphold now keeps the same traveler and the same rules for fading terrain out of sight. The new town uses warmer packed earth, worn paths leading to doors, sandstone with copper trim and a braided floor inlay. Daylight brings out the shallow canal edges. At dusk the lamps pick out the way back to the stairs. The new boards come from the current walkways, including under a visible traveler. The dirt and stone wear is decorative. Collision, travel, encounters and the rectangular pools are unchanged.

A peat cutter carries a spade under a sloping yellow hat. The resident merchant wears indigo and brass. A traveling trader keeps the tall pack. The well can show an empty supply. A bound book, an open hull and descending steps distinguish the toll rolls, boat frame and cellar entrance at walking distance. The last art pass on this build thinned the paved areas, added the inlay and distinguished the sari-snakes from mud.

## Matched Mac screenshots

World 2, Unity 6000.3.4f1, Mac player at 1440 × 900, private test profile. Both walks began with Continue on the same version 8 save in Cutbank at turn 5630. We sent movement through the normal input system in GameBootstrap. The local comparison starts from the pre-pass build at e0355df33 with the existing local changes. NPC movement and combat rolls vary.

| Scene | Before | After | What to look for |
| --- | --- | --- | --- |
| Canal at dawn, 40,16 | [Before](water-before.png) | [After](water-after.png) | Grassy bank, toll book, boots on the path, well ahead |
| Shop, 39,8 | [Before](room-before.png) | [After](room-after.png) | Indigo coat, worn approach and teal floor pattern in the visible room |
| West boatyard at dusk, 17,15 | [Before](slip-before.png) | [After](slip-after.png) | Stairs, campfire, lamp, peat cutter and the two boardwalks |
| Same dock one zoom closer | [Before](boat-before.png) | [After](boat-after.png) | Crossbeams, hull ribs and the gap beside the steps |
| Southern map edge, 40,24 | [Before](fight-before.png) | [After](fight-after.png) | Both snakes and the damage and bleeding indicators above the hotbar |

## What we exercised

- Walked west into the dressing shelter and north into Sumphold. Followed the landing to the shop, went west, saved, looked around, descended at 18,15 and returned. Both walks finished at 17,15 at turn 6740 with 40 HP. A fresh process continued the return autosave at turn 6720 and walked onto the boards again. The private save contained the optional 2,000-byte Sumphold material map. Its 214 unknown entries stayed unclassified. The old save had no such key.
- Staged two ordinary sari-snakes at 39,23 and 41,23 in an isolated save. Replayed northwest and northeast attacks from that save in both builds. The last build showed 1 bleed damage on the retreating snake and 12 damage from Rejoinder on the other. One further hit killed the second snake. Its body sprite and the temporary labels cleared, leaving remains. This checks legibility at the lower edge and cleanup. It says nothing about natural encounter frequency or balance.
- Native tests exercise changing the active town, occupied boards, an empty well, charge and an item over water, explicit appearance overrides, visibility, removal, saved fog and release of animated poses. The initial run failed 18 of 62 tests. The first iteration caught a missing reed variant. The final Unity suite passed 1,261 tests with zero failures. Three allocation checks were inconclusive and one was skipped because the counter missed a known allocation.
- The Apple M5 environment paint counter for the stretch from arrival to the west dock sampled 43 full redraws before (mean 33.48 ms, maximum 42.09 ms) and 43 full plus 8 partial redraws after (mean 11.24 ms, maximum 18.99 ms). The earlier approach across the previous areas took 11.31 ms on average before and 12.28 ms after, with a 119.69 ms maximum after. Different workloads and a concurrent test run limit these comparisons. These timings cover the environment renderer only.

## Remaining gaps

Some townspeople still use the older narrow bodies, especially beside a merchant. Multiple local traders can look identical. Check the quartermaster, families and work areas at the other end of town next. The two-snake test covers one edge of the map. It leaves crowded encounters at the other edges open. The private Mac build completed with four warnings and zero errors. The normal player save and release build were outside this run.
