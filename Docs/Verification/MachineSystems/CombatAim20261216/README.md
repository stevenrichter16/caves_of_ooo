# Check an adjacent creature before acting

At Morrowfast the normal stick moved a red box between two sari-snakes, but Focus still said “you” and described bleeding. The traveler needed to tell a wounded snake apart from a soaked one. Full Look already worked, at the cost of entering and leaving another mode. The smaller change is to use the existing sidebar while pointing.

The controller and the preview ask the same physical question about a tile. A wall in front of an actor blocks the choice. A visible part of a larger creature is enough without showing where its hidden center lies. The preview does not rely on draw order. It leaves permission to the selected action, so identifying a villager does not authorize striking them.

Normal pointing has its own preview. A pending direction, spell, throw, placement or deliberate Look keeps its own meaning. The renderer reads the current zone, player, origin, visible cell and live contact each time it draws. Health and the short condition labels come from the same reader used for a throw. The choice is not saved as a target.

## Private Mac play

From the same earned save used to test the direction fix, the virtual controller first pointed south, southeast and north. The first two showed the same species with different health. North was empty. Pointing and releasing left the player at 18/44, both snakes at 4 and 14 HP, and the clock at 3610. There was no contact until LB.

The first defender was the southeast snake. In this run the first hit took 11 of its 14 HP. Bleeding took another 2. The south snake stayed at 4 and the traveler finished the turn at 17. Fresh Continue at 3620 restored both snakes, including wetness and bleeding on the one at 1 HP. Pointing there again showed these changes without advancing time. A separate trial at Gleaners showed Kesset at 40/40. Ordinary LB reported no visible enemy there and left turn 70 unchanged.

![South points to a sari-snake with 4 of 14 HP.](1-wounded.png)
![Southeast points to the other snake at 14 of 14 HP and Soaked.](2-soaked.png)
![Releasing the stick restores the traveler’s own health and bleeding.](3-released.png)
![On Continue the southeast snake has 1 HP left, Soaked and bleeding.](4-again.png)
![At Gleaners, Kesset’s name and health are visible. Ordinary attack still refuses.](5-warden.png)

## Checks and limits

The initial run reproduced the missing panel in 13 of 118 checks. The wider run passed 912 of 913, including the throwing comparisons and the trial across 135 living creature variants under supplied hostility. One test searched the whole sidebar for a name that the wetness message legitimately kept in the log. The corrected setup assigns the test name after the wetness message. The release assertion still insists that the name and condition disappear.

All 846 checks on the rerun passed. Comparing test names accounted for all 913, including 67 throwing comparison cases that had passed and were not repeated. Those trials use constructed situations and do not establish ordinary acquisition. No gameplay code changed between those runs. The error would be real if the exact name remained in Focus after release, if a condition was stale under a stationary stick, or if an actor behind a blocker appeared in the preview.

Independent source and recorded-play reviews found no blocker. The first-defender observer distinguishes same-named snakes. It does not affect the encounter. Native cases cover disappearing and concealed actors, old cursors, direction changes, an exposed edge of a large body, ordinary combat and other readers. The roster test checks first-contact selection, not a screenshot of every body. No full regression, physical controller test or public package.

The private build completed with zero errors and four warnings. A separate isolated copy of the traveler’s own save loaded and resaved at turn 24337 with 11/43 HP, the same location, 705 drams, 32 inventory entries and three quench effects. Four original file hashes matched.
