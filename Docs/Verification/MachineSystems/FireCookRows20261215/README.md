# Choose food at the fire

Can I see how much supper I would cook before spending a stack? The old fire menu counted the options, then omitted the quantities. With a single food it said “cook this stack over campfire [lake perch]” whether there was one perch or a pair.

With one choice, show the item name and its count right away. With more, show one **cook >>** row. Opening it lists the actual foods and amounts. With nothing cookable, omit the action. This avoids an extra input for a lone food and lets a traveler spot the smaller meal when saving fish for later.

![One cooking entry alongside the other campfire actions](many.png)
![The hearthbulb and lake perch have separate counts](choices.png)
![After cooking the bulb the pair of perch is available directly](pair.png)
![A burning cart offers the same direct action](cart.png)

## Matched private Mac play

Reused the December 13 Sumphold checkpoint with the original foods. Walked four steps from (64,18) to (67,14) and opened C northeast on campfire 22655 at (68,13). The same save at 8820 supplied the old menu and both new branches. This checks the actions at the fire, not fresh fishing or farming.

| Choice | Result |
| --- | --- |
| Open cook >>, go back or cancel | The fire menu returned. Time stayed at 8820. The original hearthbulb, two perch, two dried meats and tonic stayed in the pack. |
| Cook the bulb | At 8830 the pack held one roasted hearthbulb. The menu became cook [lake perch x2]. |
| Continue, then cook the perch | At 8840 the pack held the roasted bulb and two roasted perch. Cook disappeared. A second Continue retained the same output IDs and counts. |
| From the same beginning, cook the perch first | At 8830 both fish were roasted and the menu offered cook [hearthbulb x1]. |
| Compare the same cart at (62,2) before and after it caught fire | No cooking at 2500. At 2510 it offered cook [raw meat x1]. At 2520 the one meat was cooked. Normal harm continued during that action. |
| Cook over a placed hearth | The menu named one emberwheat sheaf. At 4290 the pack held one toasted emberwheat. The first test script expected the shorter name and stopped before confirming. Retried from 4280 using the actual item name. |

The earlier [cart](../BurningCartCooking20261127/README.md) and [hearth](../SillHearthField20261127/README.md) visits established those starting conditions. This pass used the saved states and normal game inputs. It verifies whole stacks on main. Separate uncommitted portion controls were left untouched and are outside this result.

## Checks and limits

The independent design challenge identified a risk of losing distinct stacks or heat sources to duplicate labels. Group by exact food and cooking command. Keep the original action and source. Named marks survive, and choices sharing a tile can show their heat source. If choosing one row ever consumes the adjacent stack or quietly switches fires, the design fails.

Initial focused run passed 28 of 36. The wider run passed 518 of 519. A synthetic burning object did not qualify for cooking. The final test uses two genuine burning carts, establishes that both are eligible, extinguishes one and verifies that its row refuses while the other still works. Final Unity 6000.3.4f1 EditMode run passed 519 of 519 in 19 fixtures. All seven foods were checked at counts one and four on a campfire and burning cart. Existing cooking coverage exercises the four authored fire types, a burning cart and working ovens. Marked stacks and already cooked meat are separate controls.

Independent source and recorded gameplay review confirmed the menu and quantity results. The additional hearth retry completed afterward. The Sumphold fire still reports zero turns of flame while cooking is available. Older campfires use a different readiness rule from built fires. That separate display issue remains open. The lesson is to show the amount in each real stack rather than a count of menu options.

Private GameBootstrap player on Apple M5, build succeeded with four warnings. The isolated traveler copy survived Continue and resave at tick 24337 with the same location, 11/43 HP, 705 drams, 32 carried entries and saved temper effects. All four production hashes matched. No public package, full regression, hardware timing, Intel or Deck claim. See ~/coo-verification/runs/FireCookRows20261215 for baseline.log, before.log, final.xml, suppers.log, decide.log, camp-and-cart.log, hearth.log and suppers-compat.log. Gallery sheet 79.
