# A visitor to a fallen starapple

During Gathering in a wild Grovelands clearing, press C toward a fruiting tree and shake it. Look for a yellow drop on the fallen apple. If a lantern-moth is already nearby, stand aside and give it a few turns. It may land beside the apple and sip. Pale dust settles on the skin. The apple keeps its ordinary food and cooking uses.

![A fall, two steps and a sip in a private Mac playtest](moth.gif)

## What changes the outcome

* The real apple carries one drop until someone takes it, a moth drinks it or that Gathering ends. The apple remains edible. Shaking a tree never creates a moth. Ordinary groceries and fruit already lying in older saves get no new bait.
* A free, passive lantern-moth checks for fresh windfalls when it would otherwise wander. Threats, orders and other duties come first. A moth uses its own sight, a clear line and a reachable place to stop beside the fruit. It moves at most one step per action, rechecking the source every turn. A second moth cannot take another sip.
* There is no pursuit of an item in a pack. Taking a windfall retires the drop on commit, even if the item is put back. A failed pickup preserves it. The observer sees a feeding message and animation only if both participants are visible. The dust on a visible apple is a clue to a past visit.
* The creature's description gives it three bars of grove-light across each wing. The new sprites use pale bars on violet and gold wings. Only the idle wingbeat can loop. The sip turns toward the actual landing square. All eight approaches fit inside the moth’s square. Every drop and mote stays inside the apple's square. The marks have no gameplay light radius, combat effect or extra sale value.

![The older moth and new striped wings in the same clearing](moth-before.png)

## Private Mac check

Seed 65, wilderness at (1,1), tree at (55,9), camera at 1440 × 900. The private player continued a copy of a world from before the original windfall feature. I advanced the season and placed a native grove lantern-moth on clear grass three cells south of the traveler. This seed had none in that clearing. The game handled the animal’s actions. There was no change to the population table. The comparison is of the sprites at the first fall. Only the new test visitor was explicitly bound to the active zone, so the older screenshot cannot establish a movement difference.

* The action menu directed the fall southeast. At tick 27150 the apple was at (56,10). Two ordinary waits brought the visitor from (55,13) through (55,12) to (55,11). A third spent the drop at tick 27180. F5, quit and Continue were checked on each side of that turn. Both comparisons matched all 1,521 surveyed rows. The screen checks below distinguish fresh and spent fruit, since position alone cannot do that.
* I continued at 27170 and examined the apple. Taking it through C before the sip moved it to the pack. The moth wandered onto the empty square. Two more waits produced no feeding message and the fruit stayed in the pack.
* I continued the other save at 27180. The dust was still visible and Examine said the fruit was good. I used Eat one here. The fruit disappeared, the mark cleared and HP rose from 26 to 31.
* In a controlled second Gathering at 85% of the day, it rained. The moth occupied the previous landing spot, so the new fruit fell west of the tree. The moth blocked an attempted step south, then came around to feed. Like any other creature, it can briefly cover the item underfoot. In a separate daylight pass with a staged snake to the east the fruit again fell west. The dagger hit for 4. The moth did not feed during that attack. On an earlier pass the hit was 7 and the animal reached the new fruit that turn.

![Fresh drop, feeding, then wing dust](moth-visit.png)

![Taking it first leaves an empty square the moth can wander onto](moth-taken.png)

![Examine after Continue](moth-state.png)

![Eating the apple healed 5 HP](moth-eat.png)

![A later Gathering in rain at night](moth-night.png)

## Cost and limits

The 1440 × 900 comparison used the same old save, controlled calendar, two movement inputs, inventory return and zoom. Observations are renderer counters from individual runs. Timings include noise.

| Check | Before at 1440642ba | New player |
|---|---|---|
| Idle before movement | 120 frames, no writes | 121 frames, no writes |
| Two movement passes | 5,559 writes per pass, mean 24.11 ms | 5,561 writes per pass, mean 26.05 ms |
| Movement and inventory return together | 3 full passes, mean 24.90 ms | 3 full passes, mean 26.05 ms |
| Shake and return from menu | 5,569 writes, 23.91 ms | 5,569 writes, 23.06 ms |

The two approach passes in the new build touched 51 and 79 cells for 549 and 820 writes. The feeding pass touched 77 cells for 806 writes in 1.57 ms. This includes the other actors. The next 241 idle frames recorded no terrain paints, writes or fog uploads. No fog uploads appeared in the measured sequence. Those numbers do not measure all fog or GPU work. Movement and menu return still run full 2,000-cell passes. There is no measured overall speedup.

The renderer caches wings on a shared sheet, creates each directional sprite set only when used and releases the owned sprites, textures and event subscription on disposal. During a season change only visible, still-fresh windfalls from the outgoing Gathering need their bead cleared. The existing hard Grovelands fog edge and shutdown warning about a ComputeBuffer remain open. A native test checks hidden feeding. This run did not observe a naturally occurring encounter or measure a long-session memory trend.

## Checks

* The initial scheduled-turn test expected the animal to approach from distance two. Without the change, it wandered to distance three. The final focused run passed 182 of 182 cases, including 30 windfall cases covering all eight approaches, two visitors, taking first, rollback, standing orders, danger, hidden visits, blocked contact and expiry.
* The broader run before the final sprite allocation change passed 805 of 808. Two Grovelands lair reward tests exceeded existing value bands. Repeating the budget suite on the preceding 1440642ba code gave the same values at tiers 1 and 3, 40 and 46.98046875. That baseline also missed the Sodden tier 2 equipment rate at 0.79296875 against 0.8. No reward rules or test limits changed. The Grovelands map allocation probe could not detect its positive control and remains inconclusive.
* Private run names under SoddenShale20261217 are nectarBefore, nectarField, nectarTaken, nectarAte, nectarRed, nectarReg, nectarBase and nectarFinal. The footage combines consecutive action captures and omits pauses for saving and inspection. The public-facing Mac package has not been replaced.
