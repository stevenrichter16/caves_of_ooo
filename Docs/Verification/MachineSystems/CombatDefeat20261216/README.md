# What ended the fight at Morrowfast?

## The decision after loading

The traveler had 6 HP, a sari-snake within reach, acid on their skin and their feet stuck in a sundew. Would spending two measures of water help, or had a bite ended the fight? The log had said “You are killed by something!” and then “You can move again.” The same cleanup even told an observer that a dead snake had stopped bleeding.

A list of active conditions would leave the player guessing. A separate recap would add a step. Use the hit that actually causes death, in the existing log. A nearby visible attacker keeps its name. Otherwise a fatal tick of blood loss, poison, acid corrosion, fire, poison gas, electric shock or fungal infection can identify the cause. An unseen victim gets no new announcement. Other damage retains its own reporting, including the old fallback for unknown direct damage. No change to combat rolls, damage, killer identity, XP, drops or save format.

Effect removal already knows when its owner died. Use that reason just for the effect’s own exit message. Reversing a penalty, releasing a light, sending a removal event and genuine consequences of death still happen. A surviving traveler should still see a successful cure or the end of a hold.

## What would disprove this?

If a nearby attacker disappeared from the record, a hidden creature was exposed, a reaction inherited the wrong cause, a cure went silent or loading changed the starting state, the change would be misleading. A traveler who can afford the rinse should be able to try it on the next attempt. It cannot protect them from the snake.

## What happened in play

These are earned Morrowfast checkpoints. Each branch starts in a private Mac player running GameBootstrap. The saves were copied separately. Movement, turns, damage and inventory actions used the ordinary game controls through the input driver. The combat rolls differ between attempts.

- Start at (54,17), tick 3710, with 6/44 HP, 104 drams, 11 water, two turns of Rooted, acid and a snake immediately north. On two waits it missed and the traveler survived with 2 HP and acid still active. In the next two trials it hit, leaving one or three HP. Each lethal tick now says “You are killed by acid corrosion!” and reports the corresponding loss. The cloak, dagger and buckler still fall. There is no announcement of a cure or freedom.
- From defeat, simulated controller A and keyboard L each loaded the prior checkpoint. Both matched health, place, time, conditions, nearby snake and carried inventory. The old save still contains earlier history, including a snake drying off. The change does not rewrite old logs.
- Use the flask instead. Rinsing stopped the acid and left 9 water and one turn of Rooted at 3720. In the first retry a bite and bleeding left 2 HP. On the other the snake missed and a counterattack killed it, leaving 6 HP. Fresh Continue and a second save of each outcome matched the recorded state, including nearby snakes, inventory identities, stacks and volumes. The different rolls rule out a guaranteed survival claim.
- In a separate encounter at 3720 a living traveler waited for the hold to expire. “You can move again” appeared. The visible snake lost its last HP to bleeding and awarded 21 XP once. Nothing said the dead snake had stopped bleeding, dried off or recovered from confusion.

## Checks and limits

Unity 6000.3.4f1 on Apple M5. Before the change, 42 failures reproduced the issues and 88 controls passed. The wider focused run passed 1,426 of 1,426 with no skips. It exercised all seven causes, hidden and remote sources, unseen victims, coexisting conditions, a nested lethal reaction, direct damage, 30 exit messages on external removal and death, stat reversal and removal events. Independent design, source and recorded-play reviews found no blocker. Native checks cover more effects than the actual two encounters.

A separately isolated copy of the traveler's save continued and saved at 24337 with the same zone, cell, 11/43 HP, drams, 32 inventory entries and three effects on the tempered item. The four original files retained their SHA-256 hashes. Private build only, with four build warnings and no errors. No new public package, physical controller, Intel, Deck, performance benchmark or whole-game regression. Local records are in ~/coo-verification/runs/CombatDefeat20261216.

For the next check, separate the player’s action from the reaction it triggers. Testing just the final HP would have missed both the misleading attribution and the real cost of the alternative.

## Screenshots

![Before, a fatal acid tick was attributed to something and the dead traveler was told they could move.](1-next.png)
![A bite leaves 1 HP. Acid corrosion takes it. The traveler gets the reload controls and no recovery messages.](2-end.png)
![After reloading and rinsing, Continue retains 2 HP, bleeding, wetness and the hold. The snake is still there.](3-continued.png)
![On the other retry the snake missed. Continue retains 6 HP, the unbroken hold and credit for the counterattack.](4-continued.png)
![The living traveler becomes free. A different snake loses its final point to bleeding and pays 21 XP once.](5-release.png)
