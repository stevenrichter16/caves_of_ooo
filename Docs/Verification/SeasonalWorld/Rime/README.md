# Frost lichen at Sill

December 18 · The Spread · Stillness

Stand on the grass immediately above the silver fronds. Press **C** toward the water and pick one frost lichen. If you see buds, you have a choice. Pick one now, or wait until the second Stillness shower ends for a chance to pick twice. Picking now cuts off the buds. You can leave the bank alone for the entire year without losing access to any everyday source.

![Dry High Sun clay and Stillness lichen at the same bend](rime-seasons.png)

![The same Stillness bank before and after this change](rime-change.png)

## The rare frost bloom

In the second year of this world the tips had tiny buds. Ordinary movement and turns resolved the last stretch of the rain. The flowers opened at the weather boundary. Picking stripped the flowers, leaving one silver frond. Saving, quitting and continuing let me take exactly one more. Both units stacked in the pack.

![The message on a budding plant](rime-guide.png)

![Buds, flowers and clipped stems](rime-bloom.png)

![Rain ends, the buds open, and the traveler takes the two fronds separately](rime.gif)

The [plant](../../../../Assets/Scripts/Gameplay/World/RiverFrostLichenPart.cs) lives on the existing river pool beside Sill. Its growth requires the same real, visible wet bank as the [clay shelf](../../../../Assets/Scripts/Gameplay/World/RiverClayShelfPart.cs). A depleted clay deposit can still support fronds. No new pool, item recipe, extra simulation clock or unloaded work is needed. A seeded choice makes roughly one year in eight a budding year here. The second completed shower in that Stillness opens intact buds. The pool stores the year picked and whether one frond is left. Unvisited years do not accumulate. The picking command checks the current growth, owner, location, usable pack space and proximity. Rolling back the transfer restores the plant. The North Works patches and other recipes are unchanged.

## Freeze the shallows

With a frond in the pack, press **C** again toward the water and select **Freeze wet ground**. Existing cold reactions consume one frond and make the square slippery. You can keep the reagent through a change of season instead. It also has the existing brewing and spring trap uses.

![A cracked sheet, broken pieces and the cut bank after thawing](rime-thaw.png)

![The actual ice lasted another three player turns across Continue](rime-ice.gif)

In the first private build a freeze consumed the permanent coating. When the ice expired, 120 measures remained in the pool but the uncovered tile showed a text glyph and stopped supporting clay or lichen. A [river ice marker](../../../../Assets/Scripts/Gameplay/World/RiverIcePart.cs) now keeps the source identity across Continue. Expiry of the real coating or a heat reaction can uncover the same positive-volume river without changing its quantity. A deliberate clear, missing pool, changed liquid, dry source or temporary spill cannot restore a permanent river. Only live, unmixed river ice in the supported water renderer uses the new ice art. The three visible stages follow the existing coating duration. The drawing code gives no permission to cross a blocked tile.

## What good is a little ice?

I placed a native sari-snake on the wet square for a controlled encounter. Freezing the ground with one of those two fronds caught it at 14 HP. A dagger hit dealt 9. The river was clear again three turns after the freeze. The snake was still frozen at 5 HP. A second hit dealt 2. I stepped west and back and the snake thawed. The game tracked ice on the ground and cold on the animal separately.

![Same snake on water and on the frozen square](rime-combat.png)

![Five HP left, still frozen over water](rime-hit.png)

## Verification

Private foreground Mac player at 1440 × 900, isolated older world 65, Sill 46,19 facing south. The clock was advanced to selected seasons and rain windows. The last six turns of the second shower, the choices, the drops in temperature, ice decay and movement were in play. No lichen was supplied. The world set the weather, yield and duration. Clips combine cropped gameplay at two zoom steps above normal, cutting menus and loading. The phone guide also carries H.264 copies.

| Saved point | Entries matching after Continue | Independent check |
|---|---:|---|
| Older build, no lichen component, 33200 | 1,450 | Fresh fronds and a working pick action |
| Ice, 33220 | 1,450 | Three turns later the bank was bare with 120 measures |
| First pick of a bloom, 70810 | 1,454 | One further picking, a stack of two, then no picking action |

Entry comparisons sort the visible entity and terrain survey. They do not establish byte identity or cover unseen state. No personal saves or player-facing builds were used. The [native tests](../../../../Assets/Tests/EditMode/Presentation/Rendering/RiverFrostLichenTests.cs) also exercise denial, stale choices, rollback, capacity, changed sources, visibility, missed years, seasonal storage, normal expiry and heat.

The last private build took the early branch at 68580. The traveler got one frond. At 70800, after the second rain, no further picking was available. Returning through the inventory at night showed bare stems and one frond in the pack. The river menu now names the shallows and uses the ordinary ground readout for slippery ice and turns left.

## Rendering and limits

The controller retains the default full refresh for other commands. A committed lichen pick opts in to marking the source and its two visible neighbors through the existing renderer callback. Lighting, movement, fog, actor changes and the normal turn can independently request more work. The three connected sprites, the four plant states and the three ice stages share the local shoreline sheet. A hidden bank cannot show a fresh flower on a visible neighbor. The built-in tile animation can move the tips between turns without changing the count.

| Same private seed, bank, camera and keys | Before | Final |
|---|---|---|
| Normal zoom, idle | 118 frames, no writes or fog uploads | 105 frames, no writes or fog uploads |
| Step west and return | Two full paints, 4,824 writes each, 18.83 ms mean | Two full paints, 4,824 writes each, 18.00 ms mean |
| Include opening and closing inventory | Three full paints, 18.57 ms mean | Three full paints, 19.27 ms mean |
| Pick one at the closer zoom | First lichen build, 2,000 cells, 4,824 writes, 17.66 ms | 189 cells, 1,559 writes, 2.05 ms |

The first three rows use the old player as baseline. A second pre-optimization pick took 17.97 ms. The matched pick surveys agreed on 1,450 entries and the earlier winter surveys agreed on 1,451. Picking a budding plant in the final build repainted 208 cells, 1,784 writes, 1.89 ms. A later 172 idle frames recorded no writes or fog uploads. These are short renderer samples including concurrent turn changes. They do not establish general frame-rate gains. Movement and UI return still repaint the full Sill view. The pre-existing ComputeBuffer disposal warning appeared at player exit. No leak attribution or long-run memory claim.

The private evidence is under SoddenShale20261217. See rimeOld, rimeField, rimeCheck, rimeBack, rimeLast, rimePerf and rime-report.py. The first five new tests failed on the missing opportunity and art. The first ice test harness omitted the reaction step. With that corrected, both thaw branches failed before the repair. The subsequent 114 and 180 case passes overlap. A first compile attempt on the ice art also needed a Unity math namespace correction.

The wider private run passed 589 of 591. Two older wall tests expected the old wording for solid stone and vine walls despite the walking action introduced in 6e8dfa775. Updated only those expectations to check the current walking instruction and one turn per hit, retaining the checks against promising rubble or a harvest. The hitching post still checks for multiple strikes. The follow-up passed 100 of 100, including all 16 lichen tests, both wall cases and the wall movement tests. Together rimeWide.xml and rimeWall.xml have 601 distinct passing cases using the latest result per full test name. This is a focused regression set. The release app and season length have not changed.
