# Which sari-snake took the hit?

December 16 · North Works · Private Mac player

The traveler at (40,12) saw two sari-snakes in a line north of the frost trap. After a collision the second snake moved. Reading “collision damage” and “impact damage” under the same name gave the player no way to tell which loss went with which creature. A compass direction alone would have given both snakes the same label.

![Before, the losses of 5 and 4 have identical subjects](01-before.png)

The world log now identifies **the creature in the way** and **the creature slammed** when the traveler saw the collision and both had the same name. Each loss still checks visibility. An unseen actor, a late reveal or a wall gives no extra identification. The roles refer to that collision only. They leave other attacks, stun and death wording alone.

![The snake in the way lost 5 HP and the slammed snake lost 3](02-pair.png)

## What the traveler saw

The earlier [skill trial](../CombatBonus20261216/README.md) saved the earned skill at tick 3820. I reopened that copy, supplied a cudgel, and repositioned the second existing snake for the paired cases. The hotbar and direction controls triggered the action. Damage rolls varied.

- With both snakes at 14 HP, the snake in the way lost 5. It moved to (41,11) with 9 left. The slammed snake stayed at (40,11) with 11. Starting the other snake one tile farther back allowed a step before impact. Those two losses were 6 and 5.
- Giving the second snake 1 HP led to the single remaining point of damage, death and 42 XP once. The surviving snake then lost 5. With the second snake hidden through its render setting, the game reported an obstacle and only the visible loss. A supplied wall also gave no second loss.
- With original positions, the target went back three cells. The other snake stepped into the trap and froze. Those later messages can still be hard to attribute. Escape left both snakes at 14 HP and the ability ready. A virtual stick alone left the direction pending. Confirming north with the controller button worked, with both losses at 6.

![One remaining HP, death and XP precede the impact loss](03-defeat.png)

![The hidden snake is not named or given a damage line](04-hidden.png)

## Verification and limits

The first focused run had eight failures. The final run had 407 passes, one optional contract generator skipped and no failures. Coverage included all eligible Slam items in the 36 skill and item comparisons, an observing traveler, a third neighbor, concealment, a reveal between hits, an unobserved attacker, cancellation of one loss and an obstructed push. Independent design, source and play reviews checked that the amounts belong to the right actors.

Five fresh Continue launches matched positions, HP, trap state, time, equipment and cooldowns for the pair, the longer push, the one-HP blocker, the open path and cancellation. Completed actions reached 3830 with 49 turns on the cooldown. Escape stayed at 3820 with zero. A separate copy of the existing traveler resaved at 24337, 11/43 HP, with all 32 inventory entries, gear and temper effects. Four original file hashes matched. Unity 6000.3.4f1 on Apple M5. Private player with simulated controls, no new public build or full regression. Local evidence is in ~/coo-verification/runs/CombatCrowd20261216.

The next priority is using nearby supplies at camp. Disengage is parked at ~/coo-verification/runs/CombatDisengage20261216/learn-save with initial observations in baseline.log and no runtime changes.
