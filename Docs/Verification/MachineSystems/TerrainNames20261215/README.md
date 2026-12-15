# Reading the ground in the world log · December 15

## Finding

At the Beating wall, C called the square “the sand” while Examine logged “a sand.” In the Spread the same disagreement produced “a grass.” A larger issue became visible on opening F2. With 27 wrapped rows, the player saw just the last six words of the description. Finding the shelter cue meant paging back. Both pages also claimed the same entry range.

The selected world subject now uses one sentence in C and the short world description. Terrain uses the definite article unless the name already begins with a determiner or a capital. Generic item descriptions retain their existing articles. The change leaves prose, stack counts, cooking state, hints and visibility checks in place. Earlier saved messages retain their original text.

The log opens with recent context. Within each bounded window, pages use the same boundaries in both directions. When a short first page would hold just one tick heading, its first line of text stays with it. Each page reports the raw entries it displays. A long entry can still span pages. Reducing spacing on tall pages restored the top border at the tested resolution.

## Live comparison

* From the same earlier checkpoint at (60,4), the traveler examined the northeast square without stepping into it. F2 opened with “You see the sand.”, the shade cue and the terrain description on one screen. The visible range was 937–951. Older showed the camp box entry 936. Newer and End both brought back the same page. The bedroll to the north retained “a bedroll.” Saving and continuing retained the position, 12850, 32/40 HP and two Parched stacks. Repeating the observation did not spend a turn.
* A separate earlier controlled Workshop walk in the Spread had reached (11,10). C underfoot and the new F2 entry now agreed on “the grass.” Reading left 4310 and 343/400 HP unchanged. No new travel, work or character progression is claimed for these reader checks.

## Verification

The first run had 10 expected failures and 97 passing controls. Later tests caught the unchanged range label and a card taller than the tested gameplay area. All 394 focused cases passed on the final source. Coverage included the 111 concrete terrain, wall and floor definitions, named surfaces, ordinary stacks, generic versus world campfire text, multiple history windows at five page heights, resize, appending and restoring. No change to what the game records or to the 16-entry read limit. A partial page at a very narrow width might still contain a wrapped header.

Independent source and recorded-play review. Private Apple silicon GameBootstrap with keyboard controls at 1280 × 800. No broader resolution or full regression claim. A separate production-save copy continued and resaved at 24337, 11/43 HP with 32 carried entries, unchanged location, drams and tracked effects. All four production save files matched their hashes. Raw evidence in ~/coo-verification/runs/TerrainNames20261215. No public rebuild.

## Design lesson

An accurate clue only helps when players can recover it. Test the line after it wraps and after returning to the log. A duplicate row, missing warning, changed quantity or time cost would invalidate this result.

[Before, F2 opened on the last six words of the description.](01-tail.png) · [After, the sand, shade warning and description appear together.](02-sand.png) · [Older shows entry 936, with 15 newer entries.](03-previous.png) · [In the Spread the log now says “You see the grass.”](04-grass.png)
