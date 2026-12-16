# One ground-pour selector

A traveler carrying four water in a tonic flask saw sixteen pour rows at the bank. Each accepted tile had two quantities. The choice depends on location, and asking the quantity first would slow the common one-unit action. Choose Pour once, point at the ground, then confirm. Tab, the secondary mouse button or Y toggles one and all. At one unit the redundant switch disappears. An initial neutral position over the traveler preserves access to the ground underfoot.

The test was whether a player could distinguish ground contact from intentional self-treatment, check a questionable surface without spending, and leave with the exact same flask on cancel. Losing the destination, obscuring quantity-specific warnings or silently selecting another counted flask would invalidate this approach. Keep an already targeted C interaction direct.

## What happened at the bank

An earned, private GameBootstrap save at (16,12), tick 3060, provided flask 10346, water source 10327 with 66 and mire 8822 with 60. The old menu offered one or four on this square and seven neighbors. In the new menu the arrow keys visited all eight neighbors. The northwest mire rejected confirmation and the next diagonal input could not go past reach. Switching to all then cancelling returned to the same flask menu, still at 3060 with all four units.

| Choice from that start | Flask after | Result at tick 3070 and after fresh Continue |
| --- | --- | --- |
| One southeast | 3 | One unit in a new puddle at (17,13). |
| One underfoot | 3 | One unit on (16,12), wet traveler and a liquid coating. |
| Drench yourself | 3 | Wet traveler, no new puddle. |
| All west | 0 | Water source rose from 66 to 70. Mire stayed at 60. |

![Drench yourself and one Pour action in the same item menu](1-menu.png)
![The initial selection is the ground under the traveler](2-centerTrue.png)
![The northwest mire refuses water without taking a turn](3-blocked.png)
![Four units aimed southeast before cancelling](4-all.png)
![A successful underfoot pour wets the traveler by contact](5-outcome.png)

## Combat rotation

At Morrowfast, separate copies started bleeding at (59,9) with 18/44 HP and two adjacent sari-snakes. West gave a clear refusal at the clay-lined well, still 3610 and 18 HP. Moving north ended at (59,8) on 3620 with 16 HP, both snakes following. Waiting ended on 3620 at (59,9) with 17 HP. The logs attributed two and one damage respectively to bleeding. A different outcome on a random damage roll is not a different turn cost. No movement change.

## Checks and limits

Initial UI tests recorded 27 failures and eight passing controls. Review caught a missing destination in the formatted sidebar. A focused test reproduced that failure. The final 716 focused EditMode checks passed, including every combination of five authored vessel types and 30 liquid definitions in the selector, all nine destinations, counted items, stale contents, visibility, cooling, drinking and drenching. The combinations test projects existing commands in controlled open space. It does not assert that every vessel naturally fills from every liquid source. The same original command still validates and pays at confirmation. Keep the map selection independent from storage, fill and creature actions.

Private Apple silicon build only. Isolated copy of the traveler retained tick 24337, HP 11/43, 32 carried entries, location, currency and tracked effects. No public Mac replacement, new save format, full regression, physical controller or hardware performance claim. The local run folder is ~/coo-verification/runs/PourCursor20261215. Movement evidence is in the sibling CombatTarget20261215/motion.log.

The private player's simulated D-pad moved north. Y showed all four and B reopened the flask menu with the clock and quantities intact. C on east grass still offered its own pre-targeted pour. Keyboard confirmations were played. Mouse confirmation was inspected in source only. Independent source and recorded-gameplay reviews found no remaining blocker. The log's “1 of water” wording could still be improved. All four protected save hashes matched after testing.
