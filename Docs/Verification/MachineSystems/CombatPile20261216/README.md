# Inspect a nearby drop before committing a turn

The traveler has 11 of 44 HP and is bleeding. A soaked sari-snake stands over the flask at (60,10). The traveler is one step northwest at (59,9). Is it worth taking the flask now? That should be answerable from the same pile where the game already offers it.

The old menu offered F1 Info. Pressing it left the identical list and no details. The pickup reader required the traveler to stand on the item even though C could take it from the neighboring tile. Walking into the snake would attack. Picking up an item just to identify it would cost a turn. A first-time player can now use Info, a returning traveler can look for a personal label, and someone traveling light can compare weight or leave it. The counterexample to guard against is following the former item after it moves to another reachable tile.

## Who can inspect what

The menu retains the opening actor and offered cell. Current reach, zone, visibility, exact ground membership and item ownership govern what the reader may show. A refused lift does not itself forbid inspection. A stale row cannot reveal a name, icon, quantity or weight. Standalone queries keep their underfoot rule. The existing storage reader remains separate.

Review exposed a second issue. Between choosing a row and receiving it, another action can move or hide the object. Four tests reproduced a transfer despite such a change, including Take All. Menu pickup now carries its original cell through the command’s callbacks and rechecks the real ground source. An explicitly invisible item no longer contributes to the count in the first place. This does not grant a new way to reach distant items.

## Play from the same saved encounter

- With the keyboard, C and southeast selected the pile. Enter opened the one-item list. The row showed liquid flask (11/12 water), one pound and a pack at 20/150 lb. F1 opened the flask’s notes. Escape returned to the list. Cancelling left the time at 3620, the traveler at 11/44 HP and the snake at 13/14. Continue reopened into play with flask 9873 still in its original cell. The same list could be opened again.
- From the same 3620 save, C and southeast located the pile. On a virtual gamepad, A opened the list, LT + RT opened Info and B returned to the row. No cost so far. A took the flask at 3630. The snake hit for 3 and bleeding took 3 more, leaving 5 HP. A fresh Continue restored that result, both tonics on stack 2706 and the original flask in the pack with all 11 water.

![The visible southeast pile now identifies 11 of 12 water and the one-pound load before taking it.](1-pile.png)
![F1 opens the selected flask’s field notes, including its contents.](2-info.png)
![B returns to the same pickup choice after LT plus RT opens Info.](3-back.png)
![The pickup takes a turn. The snake hits and a separate bleeding tick follows.](4-after.png)
![After Continue the throw menu lists both tonics and the recovered flask with 11 water.](5-again.png)

## Evidence and scope

The first native pass reproduced 18 failures in 38 selected cases, with the underfoot control working. The first fix passed 302 cases. Independent review prompted five more failing controls for changed sources and hidden counts. The final focused run passed all 703 cases, including every one of the 384 visible, positive-quantity takeable blueprints found by the fixture. The nine-position and heavy-load cases used a flask. The callback failures and swaps were controlled tests. The paid and cancelled diagonal examples used real GameBootstrap controls, including a keyboard to choose the direction on both branches.

A separate copy of the original traveler’s save survived Continue and resave with the same 24337 time, 11/43 health, 705 drams, location, 32 pack entries and three temper effects. The four original save hashes still matched. The private Apple Silicon build succeeded with four warnings. There was no public package, full regression, physical gamepad, Steam Deck, Intel or performance run.

Independent review checked the design and the revised source, including the post-callback checks. Independent gameplay review confirmed free inspection, separate paid recovery and both Continue outcomes. The useful distinction here is between seeing an offered item and paying to acquire it. Recheck the actual object at each step, including after an event that can move it.

Local evidence is under ~/coo-verification/runs/CombatPile20261216. See red.xml, green.xml, retained.xml, reviewed.xml, reviewed-build.log, keyboard.log, pad.log and direction-save-compatibility.json. The previous F1 failure is in CombatQuickThrow20261216/next-try.log. The next check is the automatic counter in the two-snake encounter.
