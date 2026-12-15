# Choose the fuel first

When I have the resin selected, can I decide whether to use it for a coating or put it on one particular fire? In the earlier Sill save I could spread a package of oil or pour the contents of a flask on the ground, even though feeding the fire was only available through the fire itself. The older Workshop pack had the same gap on timber and resin.

The selected item now offers one row per visible, usable fire in reach. It shows direction, cost and actual gain. The hint includes overflow, whether the coals need lighting and any predictable extra flame time. The fire menu remains the quick way to compare fuels or load several pieces of wood. Neither method adds a new ignition source. An extra fuel submenu on the selected item would ask a question the traveler already answered.

## Play comparisons

* At Sill at 27767, the earned lamp oil offered 15 fuel north. One package went into fire 90474, leaving one package and all four loose measures. From the same start, tonic flask 7165 offered three measures for three fuel. It retained one, with both packages intact. Both ended at 27777 on cold coals, matched the [earlier fire-menu branches](../VentCamp20261215/README.md) and survived fresh Continue.
* At the Workshop at 4260, a resin beside the south fire offered five fuel. Four resin remained at 4270. The fire had 14 after half a unit burned, against nine in the previous waiting control. The estimated time was 28 versus 18 turns. Continue kept the result. This comparison used waiting, without a separate resin payment from the fire.
* Back from the timber offer kept both stacks, fuel and time. Feeding south spent one of eight from stack 2267 and left all ten in 2287. The same fire had 19 fuel and 38 estimated turns at 4270. The tracked fields matched the earlier C payment on fresh Continue.
* Alternatively I built an unlit fire east. The pack showed east and south. Paying east from the grouped selection left seven and ten timber. Showing individual stacks with G and selecting the second instead left eight and nine. Both branches reached 4280 with ten fuel and no flame to the east, while the south fire only burned its ordinary half unit, from nine to 8.5. Both survived fresh Continue. I did not choose south with both present.
* From the same Workshop start I walked 26 steps to (41,9). I put the eight-piece stack in box 2731 west at 4520. The hearth to the east accepted one stored timber. Its fuel went from zero to ten at 4530. Continue kept the unlit hearth, seven in the box and all ten in the pack.

## A failure that fresh items missed

The first 834 passing checks missed the older timber in the Workshop. It retained older description text and a shorter list of recipe permissions. Recipe validation compared both to the current blueprint. The new tests reproduced both the missing pack offer and the missing box offer. The first correction fixed the pack, but the box still rechecked a crafting template after selection. A timber fuel payment now uses its quoted snapshot throughout. Only the original description and recipe list may differ from the blueprint. Changing either during a transaction still invalidates the snapshot. No save rewrite, new fields or broader crafting permissions.

## Bounds

The first native run failed eleven expected cases out of 22. Three older reader assertions in 132 prompted restoring the C instructions. Then 834 passed. The older timber fixtures failed twice in 28, then the box failed in 836. The final focused run passed all 836. It covers all four stable combustible ingredients, the volatile spore exception, five oil vessel types, timber, permanent versus finite fires, hidden or broken fires, wrong or changed custody, replacement, cancellation, limited room and late fuel changes. Oil vessel tests set the contents directly. Actual liquid payment used a tonic flask. The Workshop had supplied equipment and elevated health.

Private GameBootstrap players on Apple M5, Unity 6000.3.4f1. The oil and resin comparisons preceded the timber correction. The last private build took 17.5 seconds with four warnings and zero errors. Separate traveler-copy Continue and resave retained tick 24337, HP 11/43, location, currency, 32 carried entries and the tracked temper and effect markers. All four production files matched. Independent source and recorded-play review completed. No full regression, performance benchmark or public build.

The useful test was the same choice with an older stack and a second destination. Freshly created materials alone missed the save-dependent failure. Keep the actual selected object and recheck its state at payment.

[One package adds 15 fuel at Sill](lamp.png) · [Three measures of oil from this flask add three fuel](flask.png) · [Spend a resin or save it for another use](resin.png) · [Select the ten-piece stack and choose east or south](two-fires.png) · [Continue keeps ten fuel on the unlit east fire](continued.png)
