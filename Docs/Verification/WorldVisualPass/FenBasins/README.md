# Tendril Fen • December 18

These are foreground Unity captures from an isolated Mac test player. Seed 65, 1440 × 900, normal fog and zoom, controlled entry and clock. Both versions start from the same unvisited save at (6,3) and arrive in (7,3) at tick 39660. The first 1,369 survey records match before entering. The pairs show an actual generated zone. No objects were rearranged to make a picture.

## From one road to three banks

![Upper image before, lower image after](landing.png)

**Above** • The two largest areas of water hug the north. Two isolated wet cells remain to the south. One basket sits in the water. The southern half offers few reasons to leave the road.

**Below** • The same 272 wet cells fall into three pools of 112, 78 and 82 cells. The two speaking tendrils face dry land. A basket sits by the west harvest. The southern pair of vents stands between the water and a sheltering stand of fungi. The count of fruiting bodies is 56 in both generations. The placement of the trees, bushes and walls also changed. Ordinary rolls gave the new location two baskets and six red plants, compared with four baskets and seven red plants before.

![West approach at the same player position, before and after](shelf.png)

From a staged start at (21,13) the traveler walked north to (21,9) and opened Chat with the resident in water at (21,8). With a second staged start at (61,12), three northward steps put the traveler in speaking range at (61,9). [The second resident answered](speech.png).

![Last step onto the bank](walk.gif)

## What a player can do here

![Sari-snake, harvest and breakable shelf before and after](fight.png)

From (34,12), ordinary movement reached (29,9). The snake came up beside the traveler. [The harvest menu](gather.png) offered one or two grove-red. Harvest removed the plant beside the basket. A northward attack took the first fruiting body from eight to six health. Repeated north inputs opened a gap at (29,8) and carried the traveler through three water cells to dry ground at (29,4). The snake was still alive. The short way across cost health in the fight. You can take the dry way around.

![Two vents in daylight and in a controlled rainy night](steam.png)

From (44,14) four steps south and one west reached the east vent. The interaction menu identified a steam cloud. At the same position the clock was advanced to a rainy night at tick 45060 to check silhouettes. The daytime and night images use the same zoom.

## Continue

At tick 45060 we returned to the gap with a controlled start, saved at (29,9), closed the app and continued in a fresh process. All 2,000 recorded cells matched byte for byte. All 1,790 survey records matched as a multiset, including the missing plant and broken wall. Separately, the earlier test save at (20,4), tick 30100, retained all 1,520 survey records and the original water, harvest and basket arrangement. These were private test saves. The player's personal slot was never loaded.

![A different fen at (1,5)](iron.png)

The second location had one resident, iron on a bank and 280 wet cells. The resident was on the southern pool this time. We checked the arrival view here. Only the first location got the full conversation, harvest and combat sequence.

## Cost and limits

| View | Previous | New |
| --- | --- | --- |
| Entering the zone | 5,919 writes, 6.74 ms | 6,304 writes, 7.94 ms |
| Standing still for 2.4 seconds | 288 frames, zero zone paints or fog uploads | 289 frames, zero zone paints or fog uploads |
| Closing inventory | 6,081 writes, 4.20 ms | 6,326 writes, 5.96 ms |
| Three steps toward the west speaker | Unmeasured | Three full checks, 436 writes per step, 5.47 ms mean |
| First blow to the shelf | Unmeasured | 48 cells inspected, 22 writes, 1.45 ms, no fog upload |

One sample per condition on the development Mac. Timings cover painting, excluding generator time. The denser view cost more on entry and closing inventory. Both still check 2,000 cells. The old warning about a compute buffer on test player shutdown is still present. The changes introduce no new rendering pass, texture or per-frame layout calculation.


## Generation checks

- Before the changes, six new checks failed. Four found too few distinct basins and two found no rooted resident in the intended water. Another focused check reproduced an isolated steam vent with legal space beside it. A first step into water now tries another direction using the same patch budget.
- The first broad run passed 549 of 550. The test passed seed zero to the world manager, which deliberately chooses a new seed in that case. Its expected map used literal zero. The revised check uses the actual world seed and measures the visitor distance from real water on the finished map. Zero remains covered by the direct builder.
- The final Unity run passed **552 of 552** with no skips or inconclusive results. This includes all ten original layout cases and two more worlds, plus neighboring Grovelands, rendering, law, habitat, hazard, waysite, placement and map tests. The complete pipeline covered **40 eligible fens** in worlds 65, 64, 17, −123, 1 and 729490642. World −123 had five eligible locations and the others seven each.
- The earlier 4,000 synthetic layout trials tested geometry only. They do not exercise later population or placement passes. The checks above and the foreground sessions are separate evidence.
