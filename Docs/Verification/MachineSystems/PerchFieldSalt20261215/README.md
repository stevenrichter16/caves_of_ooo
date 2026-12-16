# Pack the catch without a fire

At the Stump I could select the pale-salt after taking a fish from a trap. Its menu offered Examine, storage, labeling and Drop. Only the fish mentioned curing. The same general instruction appeared when I had the salt but lacked a second fish and when I had two fish but lacked the salt. An extra recipe was unnecessary. The missing choice was on an ingredient already in my hand.

Open a carried pale-salt to choose the pair. Open a fish to start with that catch instead. The existing recipe lists the missing quantities. A fresh lake perch and a fresh cutlass perch can be combined. If both species are available in pairs, ordinary lake perch come first. Each species pairing gets one row, with personal marks in the hint. Picking a particular marked fish still works from that fish. A reserved or frozen ingredient cannot be spent. Glacier salt continues to serve its separate purpose.

The point is packing light. Two raw fish give two chances to eat, each healing 2d4. Roasting at a fire preserves both portions and leaves the salt for another use. Curing trades the pair and a pale-salt for one 1 lb meal that heals 3d4+1. It takes one action without a fire. There is no spoilage timer. I would keep the salt if I needed food immediately or wanted the separate servings. I would reconsider the extra entry if it concealed a special catch or made the ingredient list appear twice in Recipes.

![At the Stump, pale-salt asks for one more fresh perch.](1-read.png)
![At Sumphold the pair of lake perch is ready, but one pale-salt is missing.](2-read.png)
![On the road, the salt menu names the pair and the one-pound result.](3-choice.png)
![The same pair can be cured from the fish, even where a fire is unavailable.](4-choice.png)
![After Continue, the pack weighs two pounds less and carries the cured meal.](5-packed.png)

## What happened in the private Mac player

The Stump checkpoint was unmodified. At tick 8470 the salt beside the trap now asks for **1 more fresh perch**. At Sumphold, tick 8820, two lake perch beside a fire ask only for **1 pale-salt**. Turning back preserved each pack. A separate cold-proofing loadout tested glacier salt, with no fish curing offered.

For a matched comparison I copied the earlier arrival at the Morrowfast approach, Overworld.3.6.0 at tick 8550. The copy increased the count on lake perch 71588 from one to two. The original pale-salt 42025 and everything else stayed as found. The east step was blocked, so all three branches walked west from (39,10) to (38,10). Cooking was unavailable there. Nobody sold or processed anything for the traveler.

| Starting point at 8560 | What changed |
| --- | --- |
| Select the pale-salt | Back kept the time and ingredients. Selecting **salt 2 lake perch** then spent the two fish and one salt at 8570. The new meal 71590 took the pack from 35 to 33 lb. |
| Select the fish | Back kept the same supplies. **Salt perch for the road** made the same one meal in one action. |
| Eat a raw fish | At 8570 the traveler had 14/40 HP, one lake perch and the pale-salt. |

A fresh Continue after curing kept meal 71590 and 6/40 HP at 8570. Eating it raised HP to 14/40 at 8580. A second Continue kept that health and no meal. Both meals happened to heal eight here. The raw fish was quicker for someone hurt right now, and left another portion. The advantage of curing was the weight saved on the way. The lesson for other recipes is to show the exact shortfall from either ingredient, and to compare the choice against doing the easy thing immediately.
## Checks and boundaries

- The initial fixture had a compile error in a collection assertion. After correcting that assertion, ten new failures reproduced the missing salt entry and shortage text alongside seven passing controls. The first implementation passed 579 focused checks.
- Review flagged a second window after the ingredients were staged. All six new probes initially committed the meal. The first guard passed the three reservation cases. Three attempted freezes on dry goods never took hold, and a revised verb failed an existing Recipes wording check. The final run declares the wet material tag on those three fixtures so the ordinary freezing rule accepts the effect, retains the “Use” instruction and checks a callback on each fish and the salt. The independent freeze or reservation survives while the payment rolls back.
- The final 586 focused EditMode checks passed, including 24 curing cases, the two authored species, mixed and split stacks, personal marks, exact salt ownership, the no-fish and missing-salt cases, cooked and cured food, unrelated glacier salt, smaller stacks, late refusals, recipe quantities and the existing fire menu. The existing fish Examine guide still states the general recipe. The item actions give the exact shortfall. The unpublished portion work was excluded from this test project.
- Unity 6000.3.4f1 on Apple M5. The real GameBootstrap player used keyboard input in a private Mac build. No new public package, controller, Intel, Deck, frame-time, full regression or natural second catch claim. The mixed and named pairs were tested natively.
- Independent design, source and recorded gameplay review found no outstanding blocker after the callback checks. The small pack font remains noticeable. An isolated Continue and resave matched tick 24337, Overworld.16.2.0 (73,8), 11/43 HP, 705 drams, all 32 carried entries and the three tracked temper effects. All four normal save and backup hashes matched.
- Full run records under `~/coo-verification/runs/PerchFieldSalt20261215`. See failing.xml, callbacks.xml, final.xml, checked.xml, checked-build.log (four warnings), paired.log, road-live.log, costs-final.log and final-save-compatibility.json. An early comparison used an unrelated checkpoint from an imported helper. The final comparison names the exact Stump save and matches all three shortage and exception packs.
