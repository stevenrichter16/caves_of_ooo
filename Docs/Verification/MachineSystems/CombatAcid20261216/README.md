# What the acid warning means

At Morrowfast the traveler had 16 HP, two sari-snakes in reach and three turns left in a wine-leaf sundew. Was it worth spending a turn and two measures of water to rinse off the acid? The [earlier playtest](../CombatRetreat20261216/README.md) showed five damage a turn in Focus, yet the next hit was four on all three paid branches.

## What the player can know

The first hit used full strength. Between that hit and the next, the coating usually falls from 1 to 0.95. Base damage is one plus the rounded-down product of strength and four, so five becomes four. Fresh application can skip a decay step. A new exposure can strengthen the coating. Acid protection can prevent or weaken initial exposure and can change damage afterward. A live warning promising the current amount again next turn would be unreliable.

An item’s effect preview now gives the starting base damage to organic targets and explains that acid weakens. It reads the same value used by the effect. The live description explains decay and, for the player, gives the clean water cost. It reveals no hidden resistances and offers no rinse command on a hostile or object. A nearby visible companion can still receive a rinse under the ordinary targeting rules.

A newcomer can compare waiting with the water cost. A prepared traveler can act from the flask. A traveler with no clean water still knows that the effect weakens. The test was whether following the cue actually stopped direct corrosion, spent the stated water and left unrelated dangers intact. A disappearing restraint or a second acid hit after successful treatment without renewed exposure would contradict that.

## What happened in play

Both branches began on the same square (54,17) at tick 3700, after the first five damage, with 16/44 HP and 11 water in flask 9873. Two sari-snakes stood north and northeast.

| Action | Tick | HP | Water | Condition |
| --- | --- | --- | --- | --- |
| Open the flask, highlight Rinse and back out | 3700 | 16/44 | 11 | Rooted 3, corroding |
| Wait | 3710 | 12/44 | 11 | Rooted 2, corroding |
| Rinse from the flask | 3710 | 16/44 | 9 | Rooted 2, soaked |

Waiting produced a logged four acid damage. Rinsing stopped the direct coating, left the traveler fully wet and allowed the snakes to act. The enemies missed in these runs. A counterattack dropped the north snake on each branch. The northeast snake ended at 8/14 after waiting and 3/14 after rinsing. Reactions varied, so the direct acid message and the water and status changes are the useful comparison. Rinsing does not guarantee a safe turn.

After separate fresh launches, Continue retained each paid branch’s location, HP, remaining snake, restraints and coating or wetness. A second save confirmed the same carried identities, quantities and flask volume. No new materials or adjusted stats were supplied to this encounter.

The rinse treats direct corrosion. Deposited liquid acid is separate. One rinse removes at most 20 measures of that liquid and leaves the target wet. See [the earlier rinse checks](../DewRinse20261215/README.md) for the distinction from pouring a single measure on yourself.

## Verification

Seventeen expected failures and 116 passing controls before the change. An intermediate run exposed three incorrect test assumptions about resistance already present on contact. The corrected tests cover prevention and dampening separately from protection acquired after exposure. The source review also caught a rinse suggestion on targets the player cannot treat. Only the player gets the instruction.

All 615 focused EditMode cases passed. The focused tests include initial strength thresholds, resistance before and after exposure, organic and nonorganic targets, fresh and established coatings, item descriptions, rinse options and status interactions. The live checks used keyboard input in a private Apple silicon Mac player from Unity 6000.3.4f1 on Apple M5. The build reported four warnings and no errors. Protected and vulnerable variants were tested natively. No full regression, public Mac replacement or save format change.

An isolated copy of the traveler continued at tick 24337 and retained HP 11/43, location, currency, 32 pack entries and tracked equipment effects when resaved. The four protected original save hashes still matched. Independent reviews covered the source and recorded gameplay. For other recurring effects, compare the reported injury with actual HP loss separately from what the effect could have dealt.

![Focus explains the fading coating and the two-water rinse while the traveler is rooted.](1-initial.png)
![The flask offers a two-water rinse and a separate one-water drench.](2-choice.png)
![Waiting lets the acid deal four more damage.](3-wait.png)
![Continue after rinsing shows 16 HP, two turns of roots and full wetness.](4-continued.png)
