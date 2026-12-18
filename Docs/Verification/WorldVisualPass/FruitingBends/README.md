# Finding a way through Fruiting Wall

December 18 • Seed 65 • Private Mac player with the real game and isolated saves

A hollow log sits beyond the mushrooms. Walk around the corner for a look, break through to the log, or save that corner for the fight on the way out. The road stays open if you want to pass by.

## What changed

![Old straight stands above, new bends below](center.png)

**At (7,4), looking from (40,12) at tick 39660.** The first image has 36 fruiting bodies in 12 separate groups, all straight or single. The lower image has 44 bodies in five continuous bends. The largest has 11 tiles, the smallest six. [Closer view of the approach.](corners.png)

![Old scattered lines above and new steps below](wall.png)

**At (7,5) at tick 39690.** The old growth formed 11 groups of 26 bodies in total. The first draft looked too much like the previous chunk. [Compare the first draft with the revised steps.](revision.png) The final version has five bends and 44 bodies. Two steps north from the middle worked normally.

These comparisons use the same starting test save, camera, world seed and time. Arrivals were controlled. Generation placed the objects. The two neighboring areas have the same number of stands here. Their silhouettes differ. A larger sample should check how quickly players recognize the repeating shapes.

The new plan reserves paths and space to get around the ends of each stand. A log favors a sheltered spot with at least three clear sides when placed. A basket or sack favors the edge of a path. A mosshulk can start near cover, away from the crossing and other hulks. The population and stock tables are unchanged. New floor availability changes later placement outcomes. For example, the first comparison has one log and two hulks above, four logs and one hulk below. No particular contents or encounter are guaranteed. This applies to fresh wilderness generation only.

## Two choices in play

![Before and after breaking the wall below a log](through2.png)

**Cut through.** The traveler left the road to the west, evaded a sari-snake and hit the wall north of (31,11) by walking into it. The tile went from 8 HP to 7, 4, 3 and finally broke. [Walk through the breach](walk.gif) to (31,9). The ordinary interaction menu opened the hollow log to the north. [It contained a mendleaf sprig, a leather binding and 13 gold coins.](goods.png)

![Turn by turn retreat around the lower wall](chase.gif)

**Keep the corner.** Attacking the nearby mosshulk head-on in one controlled encounter failed to penetrate. It stunned the traveler, dealt 23 damage and killed the traveler before a retreat. In another trial the traveler started farther back at (23,23), waited and moved west to (20,23). From there the clip shows 17 gameplay captures at four per second with a final hold. The traveler went north, west around the tip and east onto the road. The hulk lost sight, saw the traveler again, then lost sight a second time. It stopped at (17,19) as the traveler reached (24,18) with 41 of 41 HP. Different starting positions matter. This demonstrates a possible escape, without promising that every pursuer will stop there.

[Start and finish](escape2.png) · [Controlled rain at night](night.png)

The fight and breach are from the first version of (7,4). After varying the neighboring stands, a fresh visit to (7,4) matched all 2,000 initial board cells and all 1,842 survey records. After three steps the hulk had wandered to a different position in the replay. The fight was not replayed turn for turn.

## Saving and returning

- A cold Continue after the breach restored (31,9) at tick 39840. All 1,615 surveyed records and 2,000 board cells matched in both subsequent loads, including the final test player. Reopening the log showed the same three stacks.
- A separate cold Continue with the earlier straight walls at (37,12) kept all 1,750 surveyed records and 2,000 board cells in the first upgraded test player. No migration or new save fields. These checks cover test saves only.
- The test player used the foreground desktop window at 1440 × 900. No personal save or installed release was used. The final verification build succeeded with four warnings. A pre-existing ComputeBuffer cleanup warning appeared on quit.

## Automated checks

620 of 620 targeted Unity checks passed in the final run. [Fruiting Wall tests](../../../../Assets/Tests/EditMode/Gameplay/World/FruitingWallLayoutTests.cs) included 44 naturally selected wilderness walls across seeds 65, 64, 17 and −123. The tests checked open approaches, four or more bends, reachable logs and hulk spacing after the other builders ran. The four sets contained 85 logs and 16 hulks in total. A separate test forced a pair of hulks to exercise their spacing even when the regional roll produced none. The focused factory can warn about missing loot tables. Contents were checked in the running game.

The first tests exposed the straight growth. A follow-up sample exceeded the tree budget. Thinning the outer stands fixed that failure. A separate shape-only sweep helped tune the geometry. The check of the neighboring turns was added after seeing the repeated bends on screen.

## Drawing cost

The placement work happens on creation. This is one matched view on the development Mac. The times measure the world renderer's work, not total generation time or whole-frame performance.

| Action | Previous | Revised |
|---|---|---|
| Entry | 5,534 writes in 6.44 ms | 5,854 writes in 7.20 ms |
| Idle for 289 frames | No paints or fog uploads | No paints or fog uploads |
| Close inventory | 5,534 writes in 4.09 ms | 5,854 writes in 4.96 ms |
| Three west steps, mean per paint | 330 writes in 3.83 ms | 336 writes in 4.47 ms |

Every movement paint still checked 2,000 cells and uploaded fog once. The first hit on the shelf in the breach trial checked 50 cells, wrote 24 in 1.38 ms and uploaded no fog. Full views and walking cost more in this sample. Keep measuring them. At normal zoom the log still looks like a thin bar and the hulk looks small for the danger it poses.
