# Low water at the Peat Works

December 18, 2026 · High Sun · private Mac player · seed 2 · Overworld.17.7.0

![The same pool at the same time in the previous and updated players](peat-before.png)

The eastern end of the north pool from the grass at 33,9. On the left, an extra step north meant a coating of bog-mire and 34 → 33 HP. On the right the same step left the traveler dry on 34 HP. This is the same bank that shelters the [spring reedfrogs](../Reedfrogs/README.md).

![Two dry spells reveal the shelf and its last brick. Rain covers the slats.](peat-water.gif)

## Try it

* In dry High Sun look for damp brown peat beside the reeds along the northern cut. One complete dry weather period exposes the near row. A second exposes the rack if the weather is still dry. Each period is 5% of the existing day. An occupied or altered pool can leave gaps.
* Walk onto the peat, face the rack with C and take the brick. A short glint marks the binding. The empty slats remain. The brick supplies 10 fuel at a campfire or can serve as a combustible brewing ingredient. The fire still needs a light.
* Go back onto grass. When rain comes or the opportunity ends, the water waits for the shelf to clear. The take action closes immediately. Returning next year only reveals what was left.

## Play evidence

Foreground GameBootstrap, 1440 × 900, standard zoom and two steps closer. A copy of a pre-feature save, private controls for clock jumps and the snake, real movement, interaction, rest and combat. The clip joins the same location over two visits. These are observations of compatible player builds. The normal Rainfall app, saves and season length are unchanged.

The local run root is `~/coo-verification/runs/SoddenShale20261217`. File names below are relative to that root. Each survey includes the visible owners at the time of capture. Equal row sets are a check on those fields, not byte comparisons of the entire saves.

* `cutBefore` used the prior frogBank build. `cutLast` repeated the route with the shelf. From 40,12 go west seven and north three. Stage ticks 14990 then 15590 and wait one ordinary turn each, reaching 15000 and 15600. The three near pools changed first, then the three outer pools. Each was a 60-unit source and ended empty without a mire coating. A subsequent step and C north offered the brick.
* Save at 15610. Pick up the brick, back onto grass and wait across 16200. All six returned to 60 with bog-mire. Build an unlit fire at 34,9, feed the brick, use one fire-moss and save. Continue at 16230 in `cutWarm` matched all 1,161 rows. Rest restored 6 HP to 40. Stepping north coated and hurt the traveler again. Moving back onto dry ground did not erase an existing coating.
* `cutWait` continued the unclaimed rack at 15610. All 1,144 rows matched. Walk one further step, wait through the onset of rain and retreat. Both rows remained dry until the traveler stepped onto grass at 16220. In year two the unclaimed brick appeared again. Walk 17 steps into 17.6.0 and 17 back. The brick remained available. The branch that spent it had an empty rack and no second take action.

## When something stays behind

![The same view after the fight with and without the new snake artwork](peat-fix.png)

In the night test a placed sari-snake fought on the exposed ground. The first death left a red percent sign. Two rendering tests reproduced missing wildlife artwork in the Works. The new snake lies flat with the same bands as a living one. Fallen local frogs now use the existing marsh remains. A second issue appeared when I picked a stoneburr seed off the pile. A body inherits its physics from PhysicalObject and lacked the Item tag, so the pool renderer lost the ground underneath it. A loose, takeable body now allows the original surface to show through. This preserves the top visible item and does not advertise what can be harvested.

![The body holds the shelf open and picking it up lets the water return](peat-clear.png)

* `cutNight` continued the same 1,161-row campfire save. A second fight dropped the seed as well as the body. I took the seed and saved at 49820 during rain. `cutRestore` matched all 1,162 rows. The slats, peat and snake appeared together. C northeast, take, 49830. All six pools returned to their own 60 units and coatings. The corpse and the exposed art cleared. A dropped item can deliberately hold the shelf open but cannot keep the dry-weather action available.
* `cutRepeat` repeated the 10-step approach, both changes, dry step, pickup and first rain in the final verification player. The affected six pools all returned. The player stayed at 34 HP.

## Boundaries

The survey marker on the existing grass and the saved Part on the original pool bind a six-cell patch once. Only the active Works reconcile the current weather. The two rows use the two preceding weather windows. No seasons of deferred production run on arrival. The held amount is unavailable to liquid actions. Refill, unsafe terrain, a changed source, an obstructed approach or a missing pool must take precedence. The transaction rechecks the live rack, visibility, rights, load and weather period. A failed transfer rolls back the claim. A taken rack stays empty permanently.

This is a common seasonal shelf at one cut. The rare Low mire event, ruins, deeper paths and other bodies of water remain open. No season pacing or species changes. This run did not prove an unattended porter crossing, every possible terrain alteration, all graphics modes, or a long memory soak. The alternate brewing use is based on the existing combustible property. The fire was the use tested in play.

[Private mobile field guide](https://ooo-turning-year-7cf4.stevenaaaaaa.chatgpt.site/#peat) · [Rain caught on the outer step](peat-retreat.png) · [Fire after the brick](peat-fire.png)

## Rendering observations

At 1440 × 900, the old and new 10-step approaches submitted 16,833 tile writes, 1,478 fog cells and 10 uploads each. Both idle observations produced zero tile passes and zero fog uploads. Initial averages varied between 6.68 ms for the older player, 6.99 for the shelf and 8.69 on a later final repeat. The single samples are too variable to claim a speedup. These counters measure renderer work, not total frame time.

| Action | Prior writes | Updated writes | Updated cells examined | Updated fog uploads |
|---|---:|---:|---:|---:|
| Wait at first edge | 272 | 282 | 438 | 0 |
| Wait at rack | 272 | 290 | 433 | 0 |
| Take brick | — | 277 | 432 | 0 |
| Water returns | — | 291 | 438 | 0 |
| Return from inventory | 10,027 | 10,027 | 2,000 | 0 |
| Step north | 2,355 | 2,355 | 2,000 | 1 |

Shelf actions reuse tiles in a shared light atlas. Idle glints use tile animation. Walking and inventory return still make full passes. The existing ComputeBuffer disposal warning appears at player exit.

I repeated the comparison in reverse order, final `cutSeries` then prior `cutControl`. The same first ten steps took 6.88 vs 7.28 ms per pass. Forty further steps took 6.45 vs 6.80 ms across 42 passes each. Both logged 66,868 writes, 5,912 fog cells and 40 uploads. All 1,160 final survey rows matched. Idle remained at zero. The slower first walk did not repeat.

## Native checks

* The first test observed 60 units instead of the expected exposed surface. The pool was a valid generation reservation. Restricting the work to original wet cells inside the cut, away from all approaches and site roles, let the test pass while preserving that reservation.
* The two new remains tests failed for a sari-snake and a reedfrog before the sprite fix. Both passed on grass and over real mire afterward. Removing source identity withdrew the art and removing the owner restored the ground.
* The final `cutWide.xml` selected 1,007 EditMode cases. 1,004 passed and none failed. The three regional authority allocation tests for 15.7, 16.7 and 17.7 were inconclusive because the counter missed its positive control. No claim of zero allocations. This was a targeted run, not the entire project.
* All eight shelf tests passed. They include a stale flask action, partially drained and refilled pools, real movement, returning water with a traveler and a load still present, interrupted transfers, a full pack, hidden or owned material, removal, cached artwork and one-use recovery across travel and years.
