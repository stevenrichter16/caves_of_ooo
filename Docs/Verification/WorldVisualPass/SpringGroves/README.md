# Spring groves • December 18

The water is the landmark. A traveler who sees the curved ends of the columns can turn inward to drink, follow the red growth toward a harvest, or circle outside through the trees. A young grove leaves a longer straight view down its middle. The gaps give pursuers a way through as well.

## Same two places, two designs

Each pair shows the previous build above the new layout. Both are foreground GameBootstrap captures at the ordinary desktop zoom. The private player used seed 65, a controlled clock and map arrivals, the same camera and the same starting save. The main menu release on the desktop predates this work.

| Mature grove at (6,5), tick 39660 | Young fringe at (6,4), tick 39690 |
| --- | --- |
| ![Broken arcs around a spring](arcs.png) | ![Long central aisle with side openings](aisle.png) |

The [first aisle draft and revision](shoulder.png) show why the ends needed trees and the rows needed wider gaps. The [wet evening](rain.png) is staged at tick 45060. The current purple columns are the existing living material. No new type of wall or collision was added.

## What actually happened

- **Find water and a place to sleep.** At (6,4) I walked to the seep. With a full flask I could drink but could not draw water. I poured one measure onto grass and drew one from the seep. [The menu went from 40 to 39](measure.png). I followed the open approach to the [sign](sign.png), then found a basket with honeycomb, a bedroll and a [note about speaking tendrils](note.png). [Walk from the spring to camp](walk.gif).
- **Fight and harvest.** After Continue at (6,5) a sari-snake was next to the water. Three dagger attacks dealt 8, 5 and 1 damage. The traveler lost 2 HP and gained 42 XP. [The hit](exchange2.png) · [Last attack](dagger.gif). I walked around the columns to pick [one grove-red](harvest2.png), then took honeycomb from a neighboring woven basket. The harvest patch and basket were close enough to find on the same short trip.
- **Follow a clue.** Neither comparison grove rolled a speaker in its new layout. At (4,7) a resident was standing beyond the spring. I walked fourteen steps east, then one north. A snake followed and got wet crossing the seep. I opened [the conversation](greeting.png) from dry ground and asked what the tendril was. [The chase](chase.gif) uses consecutive turn captures with a hold at the end. Arrivals and time of day were controlled. The creatures, loot, combat and interactions came from play.

## Checks and limits

Only fresh ordinary Grove generation uses the plan. Camp, basket contents, residents and other population still depend on the game's own rolls. Changing the available ground can change those outcomes. Named sites, lairs and previously visited chunks keep their own layouts.

- Six new cases first failed. The final Unity selection passed 626/626. The four seed checks found 49 ordinary spring groves, 49 camps and seven speakers. Two targeted layouts exercised two speakers each. A separate 4,000-case planner sweep checked space for the sign and resident positions. It did not build or play 4,000 chunks.
- Four cold Continue comparisons matched all 2,000 surveyed cells per chunk and all surveyed records. These covered the older grove (1,591 records), the new grove before combat (1,819), the harvested grove (1,762), and the camp with a 39-measure spring (1,550). The camp basket still held honeycomb. The emptied basket in the other grove opened for storage. Only private copies were used.
- A matched (6,5) sample reported no world redraws or fog uploads across 289 idle frames before and 278 after. Entry rose from 5,004 writes in 6.71 ms to 5,854 in 7.31 ms. Closing inventory rose from 3.70 to 4.19 ms. Three steps averaged 236 writes in 3.15 ms before and 287 in 3.39 ms after. Each still checked all 2,000 cells and uploaded fog. A hit checked 57 cells and wrote 24 in 1.47 ms. Harvest checked 2,000 and wrote 238 in 3.79 ms. Neither uploaded fog. This is one comparison, with more visible material in the revised scene. Full refreshes remain expensive. The existing buffer disposal warning still appears on exit.
- Eight additional controlled arrivals included two stair sites rendered as text at (1,0) and (7,0). Count them separately from ordinary spring groves. The [coverage log](../../../WORLD-VISUAL-PASS.md) tracks follow-up.
