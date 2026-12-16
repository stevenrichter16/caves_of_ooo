# When a charge hits a frost trap

At North Works, a sari-snake stood one square beyond a spring trap loaded with frost lichen. Would the traveler still land a hit if the trap froze them on the way?

## Choice and scope

Charging directly risks a landing hazard. A nearby enemy can be engaged without taking another step. A traveler with Vault can try the longer landing described in the [previous encounter](../CombatVault20261216/README.md). Keeping the action free after a real step would let the traveler trigger a trap at no cost. Treating every movement restriction as a full lock would remove a legitimate stationary attack. The test therefore distinguishes an attempted charge from movement already made and a root from a full lock.

The baseline reopened the earlier ArmedWater checkpoint at tick 3820. The traveler spent two earned points in Skills for Cudgel and Charging Strike. It appeared in slot 3. For a matched approach, the private driver swapped the dagger for one catalogued item, left the buckler equipped and moved the existing eastern snake from (42,11) to (42,12). The weapon and enemy position were supplied in the isolated game. We did not test obtaining that equipment. No extra frost, artificial damage or invented trap was supplied.

## Before

Two charges slipped away and claimed the space was empty. On the third, the traveler remained at (41,12) after the frost trap sprang and the log reported a freeze. The game still awarded 9 direct damage and 4 momentum damage. The 14 HP snake had 1 left. No new movement check ran because the very next cell held the victim. The adjacent control hit normally but emitted no attack cue.

## After

- Charging east with each of two items, a cudgel and an Old World pipe, sprang the trap. The traveler froze and the log said “Your charge stops before you can strike.” The first run ended at (42,13) and the second at (41,12). Neither recorded a player attack. Both snakes still had 14 HP. Each run reached tick 3840 with 28 turns of cooldown after the charge and one lost frozen opportunity. Enemies could still act.
- North, the adjacent snake took 10 damage and the remaining 4 from momentum. One attack was recorded. The traveler earned 42 XP. The second snake stepped into the same trap and froze. South, the traveler moved three squares and the log reported that the charge finished without a strike. Both runs reached tick 3830 with 29 turns of cooldown.
- Cancelling with the controller back button or trying with the original equipment left the traveler at (40,12) at tick 3820, with no cooldown and the trap still armed. The latter attempt explained which equipment was missing.

Independent gameplay review found a separate ordering problem in the north log. The last four points appear after death and XP. The amount is right, but the order obscures the cause. Follow up at the point where damage is actually applied, including the other skills sharing that helper.

## Checks and limits

![The earned skill in slot 3 with one point remaining](1-learned.png)
![At North Works a trap freezes the traveler and stops the strike](2-report.png)
![The northern snake takes ten damage and the final four, with the momentum line still appearing after XP](3-report.png)
![The game explains which equipment the skill requires and leaves the turn unspent](4-result.png)

The first 13 new cases failed before the change. They checked the attack roll even on a miss, six full-action blocks, a lock on the last approach step, a slip, a pre-existing freeze, rooted and clear comparisons and the equipped item family. The candidate scan checked the eight authored carriers at runtime through their melee attributes, including two inherited variants. A later review led to two further failing cases. A rooted traveler got a second, incorrect warning about space and a blocked bonus claimed five damage. Both now use the result of the actual event.

All 515 focused native checks passed, including 15 new cases. Independent design and source review covered the missed interruption, movement refusal and damage accounting. The private Mac build succeeded with four warnings. After fresh Continue, five branches matched for the recorded traveler, trap and snake states, cooldowns and carried and equipped items. These were the two eastward charges, north, south and cancellation. The missing-equipment case was checked before reload only.

A separate copy of the existing traveler was loaded and saved again. Tick 24337, location, 11/43 HP, drams, 32 inventory entries and the three original temper effects matched. The four original save file hashes matched again.

Testing used a private Mac player on Apple M5 hardware and virtual inputs. Hit and slip rolls can vary across runs. Full regression, a public package, Intel, physical controller, mouse and arbitrary crafted combinations remain outside this proof. Non-hostile consent and hidden contacts during a charge are a separate check. The lesson for other compound actions is to check again between steps even when a later step would normally enforce the same rule.
