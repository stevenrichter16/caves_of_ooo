# Knotflax at Morrowfast

The same stand on the private save before and after the change. From left to right these show early flexible stems, ripe seed heads and dormant straw.

![Original three symbols](old.png)

![Three stages of the same stand moving in the wind](knotflax.gif)

[Still image](now.png) · [Phone gallery](https://ooo-turning-year-7cf4.stevenaaaaaa.chatgpt.site)

We used the foreground Mac game at 1440 × 900 and returned to an existing field in a private copy of world 65. Travel, standing position and clock advances were controlled. The existing plant at (60,7) kept its identity. The enlarged comparison uses real frames at ticks 3,600, 15,120 and 27,120. The two shorter breeze cycles repeat in the four-second comparison. The original and revised early surveys match. This tests the current seasonal schedule. It adds no days and changes no yields.

At the next ripe phase the player used C toward the stand, chose “gather ripe seed heads (1 bundle)” and received one knotflax seed-head bundle. The plant left grass behind. All 1,406 surveyed entries matched after a fresh Continue at tick 51,140. The traveler walked away and returned. We did not cut the alternative early cord in this run.

![The stand before gathering and the empty ground afterward](harvest.png)

Nine poses share a single 48 × 72 pixel texture. The game selects a stage from the existing visible harvest opportunity. Unity plays the wind animation on that tile. The observed idle intervals of 133 and 97 frames had zero environment writes and zero fog uploads. This measures terrain work, not GPU animation cost. Closing the action menu to gather still caused a full refresh. A buffer disposal warning also persisted on player exit. Older nearby fixtures still show text symbols.

The animation check failed on the old glyph. After the first playtest exposed double tinting we corrected the color handling, replayed and passed all 79 targeted checks. Private run data in SoddenShale20261217 includes flaxBefore, flaxNew, flaxFinal, flaxReload and flax-final.xml.
