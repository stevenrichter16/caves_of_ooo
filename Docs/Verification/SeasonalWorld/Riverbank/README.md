# A flask from the north bank

At Sill, walk the north bank in dry High Sun. Look for orange clay on a low shelf and use **C** toward its center. An empty scoop means someone already took this deposit. The interaction still has the generic pool title “puddle of water.”

![The old river and spent silver sand pocket at left, new river and pocket at right](bank-then-now.png)

![Same position at higher water, low water, and once the clay is gone](bank-states.png)

![Three seconds of the exposed edge and two seconds after gathering](bank.gif)

The loop joins two real views around the action. Ripples move while turns stand still. The game decides when the shelf appears or empties. Rain and other seasons cover this edge. It remains a water cell throughout. There is no change to current, collision, volume, or the route just to expose clay.

## A choice with a use nearby

![Two choices for the same patch in the C menu](bank-options.png)

* Pick out one fire clay by hand. Carry one pound west eight steps, then north five, to the working forge at 37,14. From 38,14, fire a tonic flask. With just one clay, the larger flask is disabled. The small one holds four measures.
* Take the three-pound mixture instead. In inventory, look for **dry clay spoil**. Screen it with a hand sieve. Two fire clay make a twelve-measure clay flask at the same forge. The coarse grit can be kept or left behind. The player can wait to process this load.
* Both choices spend the same one-time supply. It cannot be farmed by waiting for next year. This bend is a small extra source for a passing traveler. No recipe, route, or request requires this patch.

![Actual game log excerpts from sieving, firing and filling the new flask](bank-receipts.png)

## What was played

Private foreground Mac player, 1440 × 900, seed 65 at Sill. The older private save already had a spent silver sand pocket at 42,18. From 42,17 the traveler walked four steps east and two south. The new shelf is at 46,20. The calendar was controlled. Flourishing at tick 6840 and High Sun at 18780 are within 0.5% of a day of one another in local lighting. The bank was viewed at ordinary zoom and two steps closer. No change to release timing.

* The first walk produced the tonic flask. A visual follow-up corrected the dry pocket’s backing color. The final build repeated the hand gather, spent menu and Examine. The river still held 120 measures.
* A pre-change save at 46,19 loaded in the new build with all 1,451 surveyed entries matching. A hand sieve was supplied in this test copy. The C menu took one mixture at tick 18810. After F5, exit and Continue, all 1,451 entries matched again, both gathering choices were absent and one mixture remained in the pack. These comparisons cover the survey fields, not every saved byte.
* At tick 24000 in Gathering, **screen and pack both** produced two clay and one grit. The traveler walked the same thirteen steps and fired a clay flask, then walked back. In the next dry High Sun at 54180 there was still no clay. Filling that flask from this cell took the pool from 120 to 108. The flask read 12/12. We staged a sari-snake at 47,19. A normal dagger attack dealt six damage and the empty bank and water remained visible.

![A staged snake flashes red beside the scooped-out bank](bank-fight.png)

## Cost and limits

| Same walk | Idle Unity frames | Terrain writes and fog uploads while idle | Mean per pass for two walking steps | Mean including inventory return | Writes per full pass |
|---|---:|---:|---:|---:|---:|
| Before | 111 | 0 | 17.48 ms | 18.77 ms | 4,828 |
| After | 120 | 0 | 20.60 ms | 20.47 ms | 4,828 |

The heavier gather's animation ran for another 220 observed idle frames without a terrain write or fog upload. The time comparison is a small sample and was slower on the final run. Movement, menu return and harvesting still cause full passes. The hand gather returned through a single 20.89 ms full pass. No speedup claimed. The seasonal change itself requests the exposed cell and two neighbors on a change of exposure. The small cached sheet animates without rebuilding textures. Old and new Mac players both logged a ComputeBuffer disposal warning at exit. No long-run memory test.

Only this Sill reach was played. Other seeds can shift the source along the reach. Incompatible banks do not get an invented replacement. Weather closure, full-pack drops and rollback were checked in tests. A full weather cycle in ordinary unassisted play, additional seeds on screen, and access to a particular player's personal save were not part of this run.

The private run folder is `~/coo-verification/runs/SoddenShale20261217`. See `shoalOld`, `shoalField`, `shoalWalk`, `shoalPack`, `shoalBack` and `shoal-verify.py`. [Private field guide](https://ooo-turning-year-7cf4.stevenaaaaaa.chatgpt.site) includes the short video and previous chapters.

## Checks

The initial targeted run passed 225/225. The wider run, `shoalWorld.xml`, passed 422/425. Three repair tests still assumed the old day length. Updated only their checks to use half a day for a mine pump and fourteen hours for the survey line, including the turn before expiry and leaving the area. The game already uses these durations. All 54 river and site tests then passed in `shoalClock.xml`. There were 425 distinct passing cases across runs. The last run covered just the two affected suites.
