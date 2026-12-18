# A starapple to come back for

In an ordinary Grovelands grove, look for a forked tree with pink blossoms. The fruit starts green in High Sun and turns red in Gathering. Stand next to the tree, press **C** toward it and choose **shake down a starapple**. The hint tells you where to look for it. Step onto the apple and press **G**. Taking the fruit leaves the timber standing. You can still chop the tree with a hatchet.

![The former grove and the same view in Gathering](before-after.png)

![One starapple drops, bounces and stays on the ground](windfall.gif)

[Private field guide](https://ooo-turning-year-7cf4.stevenaaaaaa.chatgpt.site) · [Four stages in reading order](windfall-year.png) · [Before shaking and after Continue](windfall-pair.png) · [A second harvest with a blocked landing](snake.png)

## What changed

* A sparse deterministic sample of eligible wild trees gets a [fruiting branch](../../../../Assets/Scripts/Gameplay/World/FruitingBoughPart.cs). The world seed, region coordinates and exact root choose which trees. The selector excludes authored places, the protected site, lairs and unavailable trees. A missing tree stays missing. The tree and its occupied grass must still be present. No clock change or new save format.
* A ripe branch offers one ordinary Starapple per year. This is a player-triggered fall. Walking away or skipping years makes no piles. Only clear, visible grass next to both the tree and traveler is offered. The transaction rechecks that exact spot and year and rolls back a failed drop. A floor receipt keeps the grove from unloading and regenerating the harvest. This trades some cached zone memory for persistence. Long trips through many harvested groves remain unprofiled.
* Five animated crowns share one small sheet. The falling fruit uses a one-shot tile animation and a cached sprite set per fall direction. Picking the apple up removes it through ordinary world rendering. The season boundary dirties only visible fruiting trees. The sidebar names the observed season. Remembered vine gaps use a dim forest backing without sampling live neighbors.

## Verification on December 18

The private Mac player ran in the foreground at 1440 × 900. The old player used the preceding game code. Seed 65, Grovelands wilderness at (1,1), tree at (55,9). I staged arrival in the clearing, then stepped north and used the ordinary menu, movement and inventory. I advanced the private clock to compare seasons. Flourishing was rainy. High Sun and Gathering were dry. The calendar, release app and personal save are unchanged.

* An existing grove saved by the old player at tick 2,730 initially failed to gain the new action. Binding after restoration of saved entity bodies and cell locations fixed it. All 1,519 visible survey entries matched the old save immediately after Continue. The same tree, ID 18584, blossomed and later had one red apple.
* At tick 27,140, C toward the tree offered a drop to the southeast. Shaking spent one action. The fruit landed at (56,10). F5, quit and Continue restored the same apple (20121) and picked tree at 27,150. All 1,519 sorted visible survey entries matched. These are comparisons of visible occupants and sampled properties, not entire saves.
* I walked east, picked it up, walked back and ate it through Inventory. HP rose from 26 to 31. An earlier run healed 6 HP. There was no apple on the ground in Stillness or automatically piled up the next Gathering. At 63,120, the new crop offered the original spot. Staging a sari-snake there changed the hint to west. The apple landed at (54,9) and a dagger hit the snake for 7 damage. Examine said the fruit was gone.
* Native checks first reproduced missing actions, unchanged art, numeric season names, absent vine backing and the already-visited grove failure. The final 349 selected EditMode tests passed. These include seven windfall cases and 77 save checks. No full regression, market transaction, natural multi-year walk or wildlife feeding test. The world currently offers one fruit on the same eligible trees each year. Varying yields and wildlife visits remain open.

## Rendering limits

At ordinary zoom two steps cost two full passes both times. The baseline averaged 26.07 ms per pass with 5,561 writes and the final player 25.83 ms with 5,559 writes. Including the inventory return, the three-pass averages were 26.10 and 26.16 ms. No speedup claimed. The shake still triggered one menu-return pass at 22.17 ms with 5,565 writes. The 120 frames before moving, 121 after the fruit fell and 97 after Continue had zero world paint passes and zero fog uploads. The vine backing is deliberately dim and the hard border of old Grovelands fog remains obvious. The same ComputeBuffer disposal warning appeared on exit in both old and new players. Its source remains unresolved.

Private run folders under SoddenShale20261217 include orchardOld, orchardLegacy, orchardHarvest, orchardContinue, orchard-save.xml and the orchardComplete verification player. The animation uses the actual drop at 24 fps with a brief still at each end.
