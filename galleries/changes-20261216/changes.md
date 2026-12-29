# Caves of Ooo · December 16, 2026

51 changes in Chicago time. The Mac build includes the first 29.

## 1. One cursor for pouring

00:10 CT · In the current Mac build

**Issue**  A flask holding four measures could fill the menu with 16 separate ways to pour.

**Fix**  Choose “Pour >>” once, point at the ground under you or any of the eight neighboring tiles, then choose the amount. “Drench yourself” stays separate.

**Example**  Pouring southeast left one measure in the flask. Drenching the traveler left no puddle.

![Drench yourself and one Pour action in the same item menu](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/PourCursor20261215/1-menu.png)

Drench yourself and one Pour action in the same item menu

![The initial selection is the ground under the traveler](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/PourCursor20261215/2-centerTrue.png)

The initial selection is the ground under the traveler

![The northwest mire refuses water without taking a turn](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/PourCursor20261215/3-blocked.png)

The northwest mire refuses water without taking a turn

![Four units aimed southeast before cancelling](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/PourCursor20261215/4-all.png)

Four units aimed southeast before cancelling

![A successful underfoot pour wets the traveler by contact](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/PourCursor20261215/5-outcome.png)

A successful underfoot pour wets the traveler by contact


## 2. Know what a dose can heal

00:20 CT · In the current Mac build

**Issue**  Drink and Apply hid the amount of health a treatment could restore.

**Fix**  The action shows the HP you can regain right now and what the treatment leaves alone.

**Example**  At 18/44 HP a tonic offered 8–26 HP. It restored 18 before the snake hit for 7. The warning made clear that bleeding could continue.

![The wounded traveler can gain 8 to 26 HP immediately](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatRecovery20261216/1-preview.png)

The wounded traveler can gain 8 to 26 HP immediately

![The tonic restored 18 HP before the snake dealt seven](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatRecovery20261216/2-aftermath.png)

The tonic restored 18 HP before the snake dealt seven

![Knitmoss shows the immediate HP range in a field satchel](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatRecovery20261216/3-choice.png)

Knitmoss shows the immediate HP range in a field satchel

![Sumpsieve names lingering gas poisoning in the same satchel](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatRecovery20261216/4-choice.png)

Sumpsieve names lingering gas poisoning in the same satchel


## 3. Tell recovery from a cure

00:25 CT · In the current Mac build

**Issue**  “You stop bleeding” right after a drink made it sound as if the tonic had stopped the bleeding.

**Fix**  The log says when bleeding stops naturally or someone shakes off a stun on their own.

**Example**  From the same starting injury, one drink was followed by natural recovery. In the other trial bleeding took another HP and continued.

![A healing tonic restores 23 HP, then bleeding stops naturally before the next hit.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/RecoveryCause20261216/1-recovery.png)

A healing tonic restores 23 HP, then bleeding stops naturally before the next hit.

![The same action from the same start leaves bleeding active at 28/44 HP.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/RecoveryCause20261216/2-recovery.png)

The same action from the same start leaves bleeding active at 28/44 HP.

![Fresh Continue still shows bleeding and the one point of bleeding damage.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/RecoveryCause20261216/3-continued.png)

Fresh Continue still shows bleeding and the one point of bleeding damage.


## 4. See who a thrown treatment can reach

00:47 CT · In the current Mac build

**Issue**  A tonic could reach three creatures while its preview said “Direct targets only.”

**Fix**  Aim shows the first visible contact and other visible people or creatures in the splash.

**Example**  Aiming at the soaked snake also named the wounded snake and the traveler. Aiming past the merchant showed he would get hit first.

![Before the fix, a broad throw claimed it would reach direct targets only.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatSightline20261216/1-east.png)

Before the fix, a broad throw claimed it would reach direct targets only.

![Aiming southeast now shows the traveler and the other snake at (59,10).](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatSightline20261216/2-body.png)

Aiming southeast now shows the traveler and the other snake at [59,10].

![A snake heals 10 HP and the traveler heals 15. The tonic reaches three targets.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatSightline20261216/3-result.png)

A snake heals 10 HP and the traveler heals 15. The tonic reaches three targets.

![The shrine is selected and Parrit is a possible bystander.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatSightline20261216/4-beside.png)

The shrine is selected and Parrit is a possible bystander.

![Moving one square past Parrit makes him first contact in the preview.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatSightline20261216/5-behind.png)

Moving one square past Parrit makes him first contact in the preview.


## 5. Keep the reason an ability failed

00:57 CT · In the current Mac build

**Issue**  A generic failure message could bury a useful explanation. Empty hotbar slots gave little guidance.

**Fix**  The specific reason stays visible. Empty slots explain how to assign an ability.

**Example**  Aiming at empty ground and cancelling gave different messages. Neither cost time, and a valid Flurry worked immediately afterward.

![Before the change, a generic rite failure followed every empty direction.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatRefusal20261216/1-empty2.png)

Before the change, a generic rite failure followed every empty direction.

![After the change, cancellation and empty ground have distinct messages.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatRefusal20261216/2-empty2.png)

After the change, cancellation and empty ground have distinct messages.

![The empty slot tells the player how to assign an ability to 3.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatRefusal20261216/3-choose3.png)

The empty slot tells the player how to assign an ability to 3.

![A valid retry spends a turn. The log shows the result and cooldown.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatRefusal20261216/4-retry.png)

A valid retry spends a turn. The log shows the result and cooldown.


## 6. Fight without moving when held

01:15 CT · In the current Mac build

**Issue**  A sundew stopped the entire move command even when the traveler meant to attack an adjacent snake.

**Fix**  If you can still act, you can strike a neighbor in place without first trying to escape the hold.

**Example**  Pressing north attacked the northern snake. In the same position, pointing northeast on the controller attacked the other snake.

![Before the change, pressing north toward the snake gave only the hold message.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatRetreat20261216/1-try2.png)

Before the change, pressing north toward the snake gave only the hold message.

![A failed retreat explains that the traveler can still act.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatRetreat20261216/2-open.png)

A failed retreat explains that the traveler can still act.

![Keyboard north leaves only the northeastern snake alive.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatRetreat20261216/3-face.png)

Keyboard north leaves only the northeastern snake alive.

![Simulated controller northeast leaves the northern snake alive.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatRetreat20261216/4-corner.png)

Simulated controller northeast leaves the northern snake alive.

![Waiting permits both snakes to act and gives the traveler a chance to react.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatRetreat20261216/5-wait.png)

Waiting permits both snakes to act and gives the traveler a chance to react.


## 7. Read the strength of an acid coating

01:26 CT · In the current Mac build

**Issue**  The description promised 5 damage every turn even as the coating weakened.

**Fix**  The item shows its starting strength. The live effect explains how it fades and tells you the cost of rinsing yourself.

**Example**  The next tick did 4 damage. The flask showed that rinsing needed two measures of water, while drenching used one.

![Focus explains the fading coating and the two-water rinse while the traveler is rooted.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatAcid20261216/1-initial.png)

Focus explains the fading coating and the two-water rinse while the traveler is rooted.

![The flask offers a two-water rinse and a separate one-water drench.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatAcid20261216/2-choice.png)

The flask offers a two-water rinse and a separate one-water drench.

![Waiting lets the acid deal four more damage.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatAcid20261216/3-wait.png)

Waiting lets the acid deal four more damage.

![Continue after rinsing shows 16 HP, two turns of roots and full wetness.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatAcid20261216/4-continued.png)

Continue after rinsing shows 16 HP, two turns of roots and full wetness.


## 8. Report the HP actually lost

01:41 CT · In the current Mac build

**Issue**  Recurring damage could claim more health than someone had left.

**Fix**  Bleeding, poison, acid and fire report the amount of health each visible hit actually removes.

**Example**  A bleeding snake had 1 HP left. Its last wound was reported as 1 damage, and the traveler received 21 XP once.

![Look confirms one HP and bleeding on the northeast snake.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatDamage20261216/1-inspect.png)

Look confirms one HP and bleeding on the northeast snake.

![Before the fix, the last point was reported as two.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatDamage20261216/2-wait2.png)

Before the fix, the last point was reported as two.

![The new log reports one point and awards 21 XP once.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatDamage20261216/3-last-point.png)

The new log reports one point and awards 21 XP once.

![After a bite and bleeding, acid took the last point. The separate death line still says something.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatDamage20261216/4-next.png)

After a bite and bleeding, acid took the last point. The separate death line still says something.

![Loading from defeat returns to six HP with roots and acid still present.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatDamage20261216/5-load-prior.png)

Loading from defeat returns to six HP with roots and acid still present.


## 9. Explain what caused a death

01:53 CT · In the current Mac build

**Issue**  Fatal corrosion could be blamed on “something,” followed by a message that the dead traveler could move again.

**Fix**  The log names the fatal condition when appropriate and suppresses recovery notices caused by death.

**Example**  A bite left 1 HP. Acid took the last point. Reloading and rinsing instead saved the traveler, although the roots still held.

![Before, a fatal acid tick was attributed to something and the dead traveler was told they could move.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatDefeat20261216/1-next.png)

Before, a fatal acid tick was attributed to something and the dead traveler was told they could move.

![A bite leaves 1 HP. Acid corrosion takes it. The traveler gets the reload controls and no recovery messages.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatDefeat20261216/2-end.png)

A bite leaves 1 HP. Acid corrosion takes it. The traveler gets the reload controls and no recovery messages.

![After reloading and rinsing, Continue retains 2 HP, bleeding, wetness and the hold. The snake is still there.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatDefeat20261216/3-continued.png)

After reloading and rinsing, Continue retains 2 HP, bleeding, wetness and the hold. The snake is still there.

![On the other retry the snake missed. Continue retains 6 HP, the unbroken hold and credit for the counterattack.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatDefeat20261216/4-continued.png)

On the other retry the snake missed. Continue retains 6 HP, the unbroken hold and credit for the counterattack.

![The living traveler becomes free. A different snake loses its final point to bleeding and pays 21 XP once.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatDefeat20261216/5-release.png)

The living traveler becomes free. A different snake loses its final point to bleeding and pays 21 XP once.


## 10. Know when a direction will cast

02:25 CT · In the current Mac build

**Issue**  The hotbar said “Aim” even when pressing a direction immediately spent a spell. Focus could keep describing the player.

**Fix**  Eight spells explain their reach and visible contacts. The controls distinguish an immediate cast from a separate confirmation.

**Example**  A reedfrog was six tiles away. Arc Bolt reached five. Firing still spent a turn, and the bolt dissipated.

![The reedfrog is six tiles southwest. Arc Bolt reaches five.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatRange20261216/1-choose.png)

The reedfrog is six tiles southwest. Arc Bolt reaches five.

![Casting now costs the turn. The bolt dissipates.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatRange20261216/2-fired.png)

Casting now costs the turn. The bolt dissipates.

![From the same spot after waiting, the frog is within reach.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatRange20261216/3-choose.png)

From the same spot after waiting, the frog is within reach.

![The hit gives five XP. The log names the spell.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatRange20261216/4-fired.png)

The hit gives five XP. The log names the spell.

![A different direction electrifies the mire.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatRange20261216/5-fired.png)

A different direction electrifies the mire.


## 11. Compare prepared outfits

02:44 CT · In the current Mac build

**Issue**  The A and B commands concealed outfit names and turn costs. A changed outfit could even be applied under an old quote.

**Fix**  Each choice names the outfit and gives its cost or the reason it cannot be used. Changes invalidate the old offer.

**Example**  At 9 HP beside a reedfrog, switching to leather armor cost one turn. Keeping the outfit already worn was free.

![Before, both commands covered the details and hid the time cost.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatEquipment20261216/1-switch.png)

Before, both commands covered the details and hid the time cost.

![The same choice now names the sets. A costs one turn. B is free.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatEquipment20261216/2-switch.png)

The same choice now names the sets. A costs one turn. B is free.

![After switching to A and restarting the game, the cards show the reverse costs.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatEquipment20261216/3-cards.png)

After switching to A and restarting the game, the cards show the reverse costs.

![With the original armor on the ground, A explains what is missing.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatEquipment20261216/4-missing.png)

With the original armor on the ground, A explains what is missing.

![Picking it up put it on, so A is already equipped.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatEquipment20261216/5-automatic.png)

Picking it up put it on, so A is already equipped.


## 12. Wake from real harm

03:09 CT · In the current Mac build

**Issue**  A new breath of sleep vapor could look like waking up and falling asleep again. An absorbed hit could also disturb sleep.

**Fix**  Vapor renews the existing sleep. A surviving sleeper wakes when damage actually takes HP.

**Example**  Two hits left a sleeping traveler at 9 HP and asleep. A reedfrog’s hit from 9 to 7 HP woke the traveler, who stayed awake through Continue.

![Before the change, the traveler repeatedly woke and fell asleep in the log while still unable to act.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatConditions20261216/1-wait1.png)

Before the change, the traveler repeatedly woke and fell asleep in the log while still unable to act.

![During renewed exposure, Focus still shows three turns, 11 HP and one sleep onset in the log.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatConditions20261216/2-wait0.png)

During renewed exposure, Focus still shows three turns, 11 HP and one sleep onset in the log.

![Two strikes cost no HP. The traveler remains asleep.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatConditions20261216/3-first.png)

Two strikes cost no HP. The traveler remains asleep.

![After the acid tick the traveler has 12 HP and is still rooted.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatConditions20261216/4-first.png)

After the acid tick the traveler has 12 HP and is still rooted.

![Look shows the nearby sleeping reedfrog, remaining sleep duration and how it can wake.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatConditions20261216/5-look.png)

Look shows the nearby sleeping reedfrog, remaining sleep duration and how it can wake.


## 13. Restore the southern dispatch yard

03:42 CT · In the current Mac build

**Issue**  Making fallen beams salvageable accidentally stopped some valid yards from appearing south of Gleaners’.

**Fix**  The yard can use a movable, salvageable beam again. Its directions also reflect whether that beam is still in the way.

**Example**  At the same entrance, the traveler could cut the beam into two timber or move it intact. Both approaches opened the way.

![With no hatchet, Haul stays available and cutting explains the missing tool.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatYard20261216/1-no-tool.png)

With no hatchet, Haul stays available and cutting explains the missing tool.

![The traveler can keep the beam or consume it for two timber.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatYard20261216/2-choice.png)

The traveler can keep the beam or consume it for two timber.

![After Continue the traveler stands where the beam was. The log shows the two timber.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatYard20261216/3-wood-open.png)

After Continue the traveler stands where the beam was. The log shows the two timber.

![The released beam gives handling advice without claiming it still blocks a doorway.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatYard20261216/4-parked.png)

The released beam gives handling advice without claiming it still blocks a doorway.

![The intact beam lies west of the traveler. A marlback now occupies the cleared doorway.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatYard20261216/5-whole-open.png)

The intact beam lies west of the traveler. A marlback now occupies the cleared doorway.


## 14. Explain who blocks a retreat

03:56 CT · In the current Mac build

**Issue**  Walking into a visible resident could leave you standing still with no explanation.

**Fix**  A blocked step identifies the person and points to a request to move when they can actually oblige.

**Example**  Kesset blocked the way for free. At the Tally, asking Darret to move cost a turn, and walking through cost the next.

![Kesset blocks the south step. The clock and health are unchanged.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatPassage20261216/1-refusal.png)

Kesset blocks the south step. The clock and health are unchanged.

![Darret can be asked to move.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatPassage20261216/2-request.png)

Darret can be asked to move.

![The quartermaster offers the request through Interact.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatPassage20261216/3-ask.png)

The quartermaster offers the request through Interact.

![Darret has moved and the traveler stays put.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatPassage20261216/4-passage.png)

Darret has moved and the traveler stays put.

![After Continue the traveler occupies Darret’s former square.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatPassage20261216/5-through.png)

After Continue the traveler occupies Darret’s former square.


## 15. Put the hit before the death

04:11 CT · In the current Mac build

**Issue**  A death or dropped object could appear above the hit that caused it. A later heal could distort the reported HP.

**Fix**  The log records the hit and remaining health before replies, death, drops or rewards.

**Example**  A sari-snake’s final wound appeared before death and XP. The traveler went from 405 to 426 XP once, including after Continue.

![The last five damage to Perret come before the death and the dog’s reaction. Below that, Kesset’s two blows precede the scrabbler’s death and dropped hatchet.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatSequence20261216/1-exchange.png)

The last five damage to Perret come before the death and the dog’s reaction. Below that, Kesset’s two blows precede the scrabbler’s death and dropped hatchet.

![The direct critical hit takes the last HP, followed by death and a single 21 XP award.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatSequence20261216/2-last.png)

The direct critical hit takes the last HP, followed by death and a single 21 XP award.

![Waiting at the same square lets one point of bleeding end the fight before the same award.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatSequence20261216/3-last.png)

Waiting at the same square lets one point of bleeding end the fight before the same award.


## 16. Stop announcing new wounds on the dead

04:25 CT · In the current Mac build

**Issue**  A dead scrabbler dropped a hatchet and then appeared to start bleeding.

**Fix**  Once a death is settled, the log stops announcing new conditions on that body. Other people and creatures still react.

**Example**  A fatal blow to Perret still shook the dog. A surviving wound correctly announced bleeding and the next point of damage.

![The blow kills Perret. The dog reacts, and the surviving scrabbler is still in the fight.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatOnset20261216/1-outcome.png)

The blow kills Perret. The dog reacts, and the surviving scrabbler is still in the fight.

![Perret survives the hit with 13 HP and loses another point to bleeding.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatOnset20261216/2-living-wound.png)

Perret survives the hit with 13 HP and loses another point to bleeding.

![The last point of damage appears before the death and one award of 21 XP.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatOnset20261216/3-credit.png)

The last point of damage appears before the death and one award of 21 XP.


## 17. Stop a long wait safely

04:40 CT · In the current Mac build

**Issue**  Long waits looked available during danger. The input used to stop travel could accidentally take a step or start resting.

**Fix**  The game explains why an extended wait is unavailable and treats the stop command as a complete input.

**Example**  Beside the scrabbler, both long waits were refused for free. Choosing one deliberate turn still let the fight advance.

![A long wait is blocked while an enemy is in sight. Waiting one turn is still available.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatWaiting20261216/1-danger.png)

A long wait is blocked while an enemy is in sight. Waiting one turn is still available.

![The refusal tells the player how to wait one turn at a time.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatWaiting20261216/2-ten.png)

The refusal tells the player how to wait one turn at a time.

![After Continue the scrabbler gets its turn when the traveler chooses to wait once.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatWaiting20261216/3-one.png)

After Continue the scrabbler gets its turn when the traveler chooses to wait once.

![An uninterrupted ten turns finish at the southern approach.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatWaiting20261216/4-ten.png)

An uninterrupted ten turns finish at the southern approach.

![A deliberate stop ends the long wait without a second action.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatWaiting20261216/5-stop.png)

A deliberate stop ends the long wait without a second action.


## 18. Attack the enemy you point at

04:55 CT · In the current Mac build

**Issue**  The controller highlighted the southeast snake, but LB killed the injured snake to the south.

**Fix**  Holding a direction while pressing LB now uses that adjacent target. Empty ground does not silently redirect the attack.

**Example**  The southeast snake took 6. Its southern neighbor stayed at 4 HP. Both results survived Continue.

![The red box marks the soaked snake southeast before the first attack.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatDirection20261216/1-aim.png)

The red box marks the soaked snake southeast before the first attack.

![The first hit takes six health and leaves the southeast snake with eight.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatDirection20261216/2-exchange.png)

The first hit takes six health and leaves the southeast snake with eight.

![After Continue the traveler has four health and both snakes remain.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatDirection20261216/3-continued.png)

After Continue the traveler has four health and both snakes remain.

![Kesset stays safe when ordinary LB points at a friendly warden.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatDirection20261216/4-exchange.png)

Kesset stays safe when ordinary LB points at a friendly warden.


## 19. Read the highlighted creature

05:11 CT · In the current Mac build

**Issue**  Moving the controller highlight between enemies left the traveler’s own information in Focus.

**Fix**  Focus follows the selected visible creature and returns to you when you let go.

**Example**  South showed a snake at 4/14 HP. Southeast showed a different snake at 14/14 with Soaked. Looking cost no time.

![South points to a sari-snake with 4 of 14 HP.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatAim20261216/1-wounded.png)

South points to a sari-snake with 4 of 14 HP.

![Southeast points to the other snake at 14 of 14 HP and Soaked.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatAim20261216/2-soaked.png)

Southeast points to the other snake at 14 of 14 HP and Soaked.

![Releasing the stick restores the traveler’s own health and bleeding.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatAim20261216/3-released.png)

Releasing the stick restores the traveler’s own health and bleeding.

![On Continue the southeast snake has 1 HP left, Soaked and bleeding.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatAim20261216/4-again.png)

On Continue the southeast snake has 1 HP left, Soaked and bleeding.

![At Gleaners, Kesset’s name and health are visible. Ordinary attack still refuses.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatAim20261216/5-warden.png)

At Gleaners, Kesset’s name and health are visible. Ordinary attack still refuses.


## 20. Return to the same throwable

05:30 CT · In the current Mac build

**Issue**  Cancelling quick throw opened the pack and lost your place. Similar containers were difficult to distinguish.

**Fix**  Back returns to the same item in the quick list. Labels and liquid amounts stay visible during selection and aiming.

**Example**  The first B press returned to the marked flask. The second returned to play at the same time. On another attempt the flask landed intact and was recovered.

![The southeast snake, 11/12 water, a 24-character label and the cancel control all fit.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatQuickThrow20261216/1-marked-aim.png)

The southeast snake, 11/12 water, a 24-character label and the cancel control all fit.

![Back restores the same marked flask on the second row.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatQuickThrow20261216/2-marked-back.png)

Back restores the same marked flask on the second row.

![After Continue, Look finds the liquid flask on the same cell as the soaked snake.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatQuickThrow20261216/3-look.png)

After Continue, Look finds the liquid flask on the same cell as the soaked snake.

![From the same starting position, the healing tonic warns about both bystanders.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatQuickThrow20261216/4-aim.png)

From the same starting position, the healing tonic warns about both bystanders.

![The dose reaches three targets. The traveler receives 15 HP and a snake receives 10.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatQuickThrow20261216/5-after.png)

The dose reaches three targets. The traveler receives 15 HP and a snake receives 10.


## 21. Examine an adjacent pile

05:41 CT · In the current Mac build

**Issue**  You could pick up a flask under a nearby snake, but its fill was missing and F1 required standing on that square.

**Fix**  The pickup list and Details use the exact offered pile. Hidden, moved or out-of-reach items are rejected.

**Example**  From beside the snake, the traveler checked that the flask still held 11/12 water before taking it.

![The visible southeast pile now identifies 11 of 12 water and the one-pound load before taking it.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatPile20261216/1-pile.png)

The visible southeast pile now identifies 11 of 12 water and the one-pound load before taking it.

![F1 opens the selected flask’s field notes, including its contents.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatPile20261216/2-info.png)

F1 opens the selected flask’s field notes, including its contents.

![B returns to the same pickup choice after LT plus RT opens Info.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatPile20261216/3-back.png)

B returns to the same pickup choice after LT plus RT opens Info.

![The pickup takes a turn. The snake hits and a separate bleeding tick follows.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatPile20261216/4-after.png)

The pickup takes a turn. The snake hits and a separate bleeding tick follows.

![After Continue the throw menu lists both tonics and the recovered flask with 11 water.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatPile20261216/5-again.png)

After Continue the throw menu lists both tonics and the recovered flask with 11 water.


## 22. Tell two attackers apart

06:06 CT · In the current Mac build

**Issue**  Two snakes with the same name made a counterattack look like another hit on the original target.

**Fix**  The log distinguishes nearby attackers when necessary. Thrown impacts also appear before the reactions they cause.

**Example**  The traveler hit southeast for 5. The southern snake missed, and Rejoinder killed that second snake for 4.

![Before the change both snakes had the same name in the log. The second missed and took four damage.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatReply20261216/1-response.png)

Before the change both snakes had the same name in the log. The second missed and took four damage.

![Scrolling back after Continue reveals the hit southeast and the miss, Rejoinder and defeat to the south.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatReply20261216/2-history.png)

Scrolling back after Continue reveals the hit southeast and the miss, Rejoinder and defeat to the south.

![The flask hits southeast. Each incoming attack names a different direction.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatReply20261216/3-response.png)

The flask hits southeast. Each incoming attack names a different direction.

![With just one attacker left, the new miss and seven-damage response use its short name.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatReply20261216/4-response.png)

With just one attacker left, the new miss and seven-damage response use its short name.

![The flask deals one last point to the southeast snake before its death and the award of 21 XP.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatReply20261216/5-impact.png)

The flask deals one last point to the southeast snake before its death and the award of 21 XP.


## 23. Explain Shank and Flurry

06:13 CT · In the current Mac build

**Issue**  Flurry implied three guaranteed effects. Shank left it unclear which conditions count.

**Fix**  Both skill readers explain the three attempts and what qualifies for Shank’s extra penetration.

**Example**  The first two Flurry attempts missed. A wounded or soaked snake alone gave no Shank bonus. Bleeding and confusion counted.

![The old description promised three stacks and listed the same cooldown twice.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatSkillTerms20261216/1-flurry.png)

The old description promised three stacks and listed the same cooldown twice.

![The revised entry explains that each attempt can miss.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatSkillTerms20261216/2-flurry.png)

The revised entry explains that each attempt can miss.

![The revised entry distinguishes bleeding from missing HP and Soaked.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatSkillTerms20261216/3-shank.png)

The revised entry distinguishes bleeding from missing HP and Soaked.

![After Continue, the description and remaining cooldown appear together.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatSkillTerms20261216/4-after.png)

After Continue, the description and remaining cooldown appear together.


## 24. Ask before hitting a bystander

06:33 CT · In the current Mac build

**Issue**  Choosing a direction for a close-range skill could kill a friendly character without warning.

**Fix**  The prompt names the person and skill before you commit. Cancelling preserves the turn, while a hostile target still gets the immediate action.

**Example**  Cancelling Flurry at Sill left Dovrin at 20/20 HP. After Continue the traveler could trade with him.

![At Sill, the question names Flurry and Dovrin Ternfold before anything happens.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatCourtesy20261216/1-question.png)

At Sill, the question names Flurry and Dovrin Ternfold before anything happens.

![After cancelling and using Continue, Dovrin still trades. His last receipt is for one gladroot seed.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatCourtesy20261216/2-trade.png)

After cancelling and using Continue, Dovrin still trades. His last receipt is for one gladroot seed.

![The simulated controller offers B to cancel and A to commit Shank.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatCourtesy20261216/3-question.png)

The simulated controller offers B to cancel and A to commit Shank.

![The Tally traveler cancels Follow Through, then asks Darret to step aside.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatCourtesy20261216/4-after.png)

The Tally traveler cancels Follow Through, then asks Darret to step aside.

![Against the hostile southern snake, Flurry acts immediately and the other snake responds.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatCourtesy20261216/5-end.png)

Against the hostile southern snake, Flurry acts immediately and the other snake responds.


## 25. Check the first person within reach

06:43 CT · In the current Mac build

**Issue**  Lunge could hit a friendly person in the way without warning, even at a distance.

**Fix**  The game checks the first person the attack would actually reach and asks before striking a bystander.

**Example**  Cancelling kept Darret at 30/30 and the skill ready. The traveler could then ask him to step aside.

![Lunge names the quartermaster before the traveler commits.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatReach20261216/1-question.png)

Lunge names the quartermaster before the traveler commits.

![After Continue the traveler asks Darret to step aside.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatReach20261216/2-aside.png)

After Continue the traveler asks Darret to step aside.

![Two squares west, the controller prompt offers Attack and Cancel.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatReach20261216/3-question.png)

Two squares west, the controller prompt offers Attack and Cancel.

![A deliberate two-square Lunge and the next bleed tick.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatReach20261216/4-result.png)

A deliberate two-square Lunge and the next bleed tick.

![Now hostile, Darret can be targeted without a second warning.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatReach20261216/5-second.png)

Now hostile, Darret can be targeted without a second warning.


## 26. Show who set off a trap

07:08 CT · In the current Mac build

**Issue**  A snake could seem to freeze before the spring trap had even fired.

**Fix**  The log identifies the visible entrant and trap contents before reporting the effects. Unseen contacts stay hidden.

**Example**  After a southward step, the northeast snake moved onto the trap. The ice and spent trap were still there after Continue.

![Before the fix, freezing came first and the log named neither direction.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatLanding20261216/1-cast.png)

Before the fix, freezing came first and the log named neither direction.

![After the player walks south, the northeast snake steps into the trap.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatLanding20261216/2-outcome.png)

After the player walks south, the northeast snake steps into the trap.

![A controlled eastward cast brings the eastern snake into the trap.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatLanding20261216/3-outcome.png)

A controlled eastward cast brings the eastern snake into the trap.

![An adjacent target cannot move closer. The second snake triggers the trap and slips away.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatLanding20261216/4-outcome.png)

An adjacent target cannot move closer. The second snake triggers the trap and slips away.

![After Continue, F2 shows the trap, freezing, the slip and the missed action in order.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatLanding20261216/5-slip.png)

After Continue, F2 shows the trap, freezing, the slip and the missed action in order.


## 27. See the whole spell path

07:41 CT · In the current Mac build

**Issue**  Aiming Undertow could show the traveler’s tile instead of who would move. A line of enemies was hard to read.

**Fix**  Line spells preview visible contacts, distinguish a target that cannot move closer and warn when casting on bare ground spends a turn.

**Example**  Undertow distinguished the adjacent snake from one two steps away. Rail Spike showed both snakes standing in line.

![Undertow distinguishes north at one step, with no pull, from east at two.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatLine20261216/1-look3.png)

Undertow distinguishes north at one step, with no pull, from east at two.

![The eastern snake lands on the frost trap. The northern one still gets a turn.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatLine20261216/2-outcome.png)

The eastern snake lands on the frost trap. The northern one still gets a turn.

![Rail Spike shows two different sari-snakes in the east line.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatLine20261216/3-look4.png)

Rail Spike shows two different sari-snakes in the east line.

![In Sill, Dovrin and the vine wall behind him are both visible.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatLine20261216/4-look3.png)

In Sill, Dovrin and the vine wall behind him are both visible.

![Oilmark warns that casting on open ground takes a turn.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatLine20261216/5-look6.png)

Oilmark warns that casting on open ground takes a turn.


## 28. Quote healing for the actual patient

08:12 CT · In the current Mac build

**Issue**  Offering help could show only a dice roll or leave the amount out entirely.

**Fix**  The interaction menu, pack and Details show how much this patient could recover, capped at their missing HP.

**Example**  At 13/20 HP, Kesset could recover 7. Brinna’s porter at 9/28 could recover 4–13 from perch or 8–19 from a tonic.

![Before the fix, Kesset’s offer showed the item count and no amount of healing.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatAid20261216/1-offer.png)

Before the fix, Kesset’s offer showed the item count and no amount of healing.

![At 13/20 HP one tonic will give Kesset exactly seven HP.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatAid20261216/2-offered.png)

At 13/20 HP one tonic will give Kesset exactly seven HP.

![Compare the three different healing ranges for the same working porter.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatAid20261216/3-choice.png)

Compare the three different healing ranges for the same working porter.

![The inventory also shows the porter’s current health, the turn cost and the empty tonic flask.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatAid20261216/4-inspect.png)

The inventory also shows the porter’s current health, the turn cost and the empty tonic flask.

![The traveler treats Kesset and keeps the empty flask.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatAid20261216/5-after.png)

The traveler treats Kesset and keeps the empty flask.


## 29. Show the cost of changing gear

08:37 CT · In the current Mac build

**Issue**  Ordinary equipment changes had no time cue. Empty slots offered removal, and a changed occupant could be displaced without approval.

**Fix**  The pack, Equipment and controller commands show free changes. If the item changes, the prompt defaults to keeping it.

**Example**  Changing one item beside a scrabbler left the traveler at 40 HP. Switching a prepared outfit took a turn and the scrabbler dealt 6.

![Replacing the left-hand item by hand costs no turn.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatGear20261216/1-confirm.png)

Replacing the left-hand item by hand costs no turn.

![The controller menu names the occupied slot and the time cost.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatGear20261216/2-commands.png)

The controller menu names the occupied slot and the time cost.

![The pack shows the timing beside each placement choice.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatGear20261216/3-item.png)

The pack shows the timing beside each placement choice.

![The two prepared outfits show different costs.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatGear20261216/4-cost.png)

The two prepared outfits show different costs.

![The scrabbler acted after the outfit change and the traveler has 34 HP.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatGear20261216/5-changed.png)

The scrabbler acted after the outfit change and the traveler has 34 HP.


## 30. Name the body part that was hit

08:59 CT · Tested in a private Mac build

**Issue**  A bare-handed scrabbler could be hit “in the handwear.” A single foot could be described as several feet.

**Fix**  The log names the physical body part while keeping the side of a specific limb.

**Example**  A scrabbler took a hit on the hands. A helmwood frog took one on the fore-right foot. Both still lost 1 HP.

![Before, the scrabbler is hit in the handwear.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatContact20261216/1-result.png)

Before, the scrabbler is hit in the handwear.

![The same first hit lands on the hands and leaves 8 HP.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatContact20261216/2-result.png)

The same first hit lands on the hands and leaves 8 HP.

![Before, a single foot is called fore-right feet.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatContact20261216/3-result.png)

Before, a single foot is called fore-right feet.

![The frog takes 1 damage on the fore-right foot.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatContact20261216/4-result.png)

The frog takes 1 damage on the fore-right foot.

![A hit on the left hand still names the side and deals 8.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatContact20261216/5-result.png)

A hit on the left hand still names the side and deals 8.


## 31. Describe what a pursuer senses

09:11 CT · Tested in a private Mac build

**Issue**  Pursuit messages could name hidden prey and promise a search that the hunter never made.

**Fix**  The log reports when a visible hunter loses or regains sight or sound, without telling you where hidden prey went.

**Example**  A scrabbler kept moving after Continue while the unseen quarry moved elsewhere. Its destination stayed private.

![The scrabbler loses sight of the traveler at the gap.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatPursuit20261216/1-cross.png)

The scrabbler loses sight of the traveler at the gap.

![Before, a concealed target is named in the last line.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatPursuit20261216/2-waited.png)

Before, a concealed target is named in the last line.

![After, the hidden encounter adds no pursuit line.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatPursuit20261216/3-waited.png)

After, the hidden encounter adds no pursuit line.

![The visible encounter identifies Copperstripe.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatPursuit20261216/4-waited.png)

The visible encounter identifies Copperstripe.

![A controlled sound hunter loses the stationary traveler.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatPursuit20261216/5-still.png)

A controlled sound hunter loses the stationary traveler.


## 32. Let each hunter hear a footstep

09:40 CT · Tested in a private Mac build

**Issue**  The same noisy step could go unheard simply because of when the next enemy turn fell.

**Fix**  Each pale hunter in earshot gets one chance to react to the sound before it fades.

**Example**  In a controlled comparison, both hunters moved closer after a bare step. Waiting or landing on felt kept them still. Stepping off the felt drew them in.

![Before the fix the stalker stayed four rows above the traveler’s starting row despite a bare step.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatHearing20261216/1-after.png)

Before the fix the stalker stayed four rows above the traveler’s starting row despite a bare step.

![The same northwest step now brings the pale stalker closer.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatHearing20261216/2-after.png)

The same northwest step now brings the pale stalker closer.

![Focus shows a hush strip under the traveler. The matriarch stays still.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatHearing20261216/3-after.png)

Focus shows a hush strip under the traveler. The matriarch stays still.

![After Continue the traveler steps east onto grass. The matriarch moves closer.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatHearing20261216/4-follow.png)

After Continue the traveler steps east onto grass. The matriarch moves closer.

![The faster traveler reaches felt before the stalker acts. It stays at the starting post.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatHearing20261216/5-felt.png)

The faster traveler reaches felt before the stalker acts. It stays at the starting post.


## 33. Protect unseen bystanders

09:45 CT · Tested in a private Mac build

**Issue**  A miss could reveal a hidden creature’s name. A hit could also reveal its injured hand and exact HP.

**Fix**  Combat reports include only what is visible about each participant. When both are hidden, there is no direct contact message.

**Example**  A scrabbler’s attack used to reveal Copperstripe and 9 remaining HP. With Copperstripe concealed, only the visible action is reported.

![Before the fix, even the scrabbler’s miss named an invisible creature.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatWitness20261216/1-impact.png)

Before the fix, even the scrabbler’s miss named an invisible creature.

![The visible scrabbler attacks something. The target’s name and health stay private.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatWitness20261216/2-impact.png)

The visible scrabbler attacks something. The target’s name and health stay private.

![With both actors in view the same hit names Copperstripe, with five damage and seven HP left.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatWitness20261216/3-impact.png)

With both actors in view the same hit names Copperstripe, with five damage and seven HP left.

![With the attacker hidden the defender remains visible. Only the new bottom message describes this contact.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatWitness20261216/4-impact.png)

With the attacker hidden the defender remains visible. Only the new bottom message describes this contact.

![When neither creature is visible no new hit appears. The previous history stays intact.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatWitness20261216/5-impact.png)

When neither creature is visible no new hit appears. The previous history stays intact.


## 34. Put out a neighbor’s fire directly

10:14 CT · Tested in a private Mac build

**Issue**  A burning neighbor’s menu offered food and a ground pour, while direct help was buried in the pack.

**Fix**  “Put out fire” appears on the person. You can choose a suitable supply and see how long the burn has left.

**Example**  At Sill, Kesset stayed at 13 HP with either water or fire clay. Clay left the scribe dry, while water left them wet.

![A neighboring scribe has a turn of fire left. With only water the direct rescue sits beside the ground pour.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatDouse20261216/1-rescue-menu.png)

A neighboring scribe has a turn of fire left. With only water the direct rescue sits beside the ground pour.

![The list offers fire clay, a flask and a waterskin. Fire clay adds no water.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatDouse20261216/2-supplies.png)

The list offers fire clay, a flask and a waterskin. Fire clay adds no water.

![Highlighting the flask shows the cost and the risk of greater electrical damage.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatDouse20261216/3-water-highlight.png)

Highlighting the flask shows the cost and the risk of greater electrical damage.

![Kesset is no longer burning. The log records one measure of water and the wetness warning.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatDouse20261216/4-after.png)

Kesset is no longer burning. The log records one measure of water and the wetness warning.

![Waiting out the last turn caused another fire hit and charring.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatDouse20261216/5-after.png)

Waiting out the last turn caused another fire hit and charring.


## 35. Make Stay stop a chase

10:35 CT · Tested in a private Mac build

**Issue**  A recruit could agree to stay and keep chasing. A stationary recruit could also take repeated bites without defending themselves.

**Fix**  Stay stops pursuit and search. A recruit attacked by a visible enemy in contact can defend in place on their next turn.

**Example**  Kesset stopped moving after the order. When a nearby snake bit, the scribe could answer without starting another chase.

![Before the change, Kesset has walked right up to the snake after promising to stay.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatOrders20261216/1-turn2.png)

Before the change, Kesset has walked right up to the snake after promising to stay.

![Stay keeps Kesset beside the traveler for both waits.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatOrders20261216/2-held.png)

Stay keeps Kesset beside the traveler for both waits.

![After Follow, Kesset walks west with the traveler.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatOrders20261216/3-walking.png)

After Follow, Kesset walks west with the traveler.

![Kesset defends on the same tile after Continue. The snake can still bite again.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatOrders20261216/4-answer.png)

Kesset defends on the same tile after Continue. The snake can still bite again.

![From the same saved bite, the attacker moves away and Kesset holds position.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatOrders20261216/5-answer.png)

From the same saved bite, the attacker moves away and Kesset holds position.


## 36. Stop a fire that has gone out

10:51 CT · Tested in a private Mac build

**Issue**  Water could reduce a fire below zero and the spent flame could still damage the traveler.

**Fix**  An exhausted flame ends, including on loading an old save. Stronger fires and hot steam still have their own effects.

**Example**  Wading saved 1 HP over waiting and kept all three measures of water. Drenching cost one measure, saved 2 HP and spared Kesset the steam.

![The traveler steps east into water. Burning ends at 39 HP and hot steam remains.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatQuench20261216/1-after.png)

The traveler steps east into water. Burning ends at 39 HP and hot steam remains.

![Waiting twice in the starting square leaves 38 HP and one turn of fire.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatQuench20261216/2-later.png)

Waiting twice in the starting square leaves 38 HP and one turn of fire.

![Drench yourself spends one water. The traveler stays at 40 HP without steam.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatQuench20261216/3-after.png)

Drench yourself spends one water. The traveler stays at 40 HP without steam.

![The stronger fire survives the step into water. Burning, wet and steam are all visible.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatQuench20261216/4-after.png)

The stronger fire survives the step into water. Burning, wet and steam are all visible.

![Kesset still has four turns of fire. The nearby traveler can spend one water to help.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatQuench20261216/5-rescue-menu.png)

Kesset still has four turns of fire. The nearby traveler can spend one water to help.


## 37. Distinguish thawing from being ready

11:08 CT · Tested in a private Mac build

**Issue**  “You thaws” was awkward, and a notice could reveal an unseen recovery or imply that all restrictions had ended.

**Fix**  The log names the specific condition that ended and checks whether you can observe it.

**Example**  The traveler thawed but remained paralyzed. Kesset’s thaw was visible nearby and silent when out of sight.

![The blocked step leaves the traveler in place. The log says “You thaw.”](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatThaw20261216/1-turn.png)

The blocked step leaves the traveler in place. The log says “You thaw.”

![The same recovery while Focus still shows two turns of paralysis.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatThaw20261216/2-turn.png)

The same recovery while Focus still shows two turns of paralysis.

![Kesset Lowbank loses an action and thaws in view.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatThaw20261216/3-turn.png)

Kesset Lowbank loses an action and thaws in view.

![Kesset thaws outside sight without a new notice. Earlier history remains.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatThaw20261216/4-turn.png)

Kesset thaws outside sight without a new notice. Earlier history remains.

![The traveler stirs from hibernation.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatThaw20261216/5-next.png)

The traveler stirs from hibernation.


## 38. Show what Evasive Roll removes

11:24 CT · Tested in a private Mac build

**Issue**  With several harmful conditions, it was hard to tell which would clear or whether the skill had worked.

**Fix**  The hotbar, Abilities and Details identify the current choice. The log names what cleared before the next hit.

**Example**  The roll cleared bleeding. A southeast snake then landed another hit that started a new bleed.

![The selected ability says it would clear bleeding.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatRoll20261216/1-before-menu.png)

The selected ability says it would clear bleeding.

![Details explain that the traveler stays in place and another hit can bring the condition back.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatRoll20261216/2-before.png)

Details explain that the traveler stays in place and another hit can bring the condition back.

![Bleeding clears, the southeast snake hits, and a fresh bleed appears.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatRoll20261216/3-use.png)

Bleeding clears, the southeast snake hits, and a fresh bleed appears.

![The roll clears hobbling. Focus still shows four turns of roots.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatRoll20261216/4-use.png)

The roll clears hobbling. Focus still shows four turns of roots.

![Nothing to clear. The refusal costs no turn or cooldown.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatRoll20261216/5-before.png)

Nothing to clear. The refusal costs no turn or cooldown.


## 39. Charge one turn for a blocked action

11:42 CT · Tested in a private Mac build

**Issue**  A deliberate wait or step while frozen could give enemies an extra turn.

**Fix**  Each blocked input now costs one opportunity. A movement key is not replayed automatically on recovery.

**Example**  After the trap, the first press advanced the clock from 3840 to 3850. Previously it jumped to 3860.

![The spring trap freezes the traveler. A snake also starts a bleed. Focus shows about eight turns of cold.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatLock20261216/1-0-step.png)

The spring trap freezes the traveler. A snake also starts a bleed. Focus shows about eight turns of cold.

![One wait later, the bleed costs three HP, both snakes miss, and the cold display drops to about seven turns.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatLock20261216/2-2-wait.png)

One wait later, the bleed costs three HP, both snakes miss, and the cold display drops to about seven turns.

![Continuing the earlier frozen save at a different landing. One wait leaves 69 percent cold.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatLock20261216/3-0-wait.png)

Continuing the earlier frozen save at a different landing. One wait leaves 69 percent cold.

![Controlled thaw with the snakes paused. The first press finishes the thaw at (42,13).](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatLock20261216/4-8-south.png)

Controlled thaw with the snakes paused. The first press finishes the thaw at (42,13).

![Only the fresh south press moves to (42,14).](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatLock20261216/5-9-south.png)

Only the fresh south press moves to (42,14).


## 40. Stop reactions when the attacker falls

11:55 CT · Tested in a private Mac build

**Issue**  Fire and frost could claim more hits after Rejoinder had already killed an attacker. A fully resisted effect could look successful.

**Fix**  Fire, frost, shock and acid replies stop when a participant falls. Each visible response reports its own actual loss.

**Example**  A snake had 4 HP. Fire took 3, then frost took the last 1. A second snake resisted fire and took only the cold damage.

![Frost Retort learned from the Skills screen. The traveler spent the last of four earned points.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatRetort20261216/1-learned.png)

Frost Retort learned from the Skills screen. The traveler spent the last of four earned points.

![Before the fix, Rejoinder earned the kill and then both effects claimed another hit.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatRetort20261216/2-result.png)

Before the fix, Rejoinder earned the kill and then both effects claimed another hit.

![Same miss and lethal Rejoinder. The reward is followed by the other snake’s action, with no extra retorts.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatRetort20261216/3-result.png)

Same miss and lethal Rejoinder. The reward is followed by the other snake’s action, with no extra retorts.

![After the first death, the other snake misses. Rejoinder and both elements hit the survivor.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatRetort20261216/4-result.png)

After the first death, the other snake misses. Rejoinder and both elements hit the survivor.

![Controlled heat immunity. Fire deals no damage. Frost deals three to the same southeast snake.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatRetort20261216/5-result.png)

Controlled heat immunity. Fire deals no damage. Frost deals three to the same southeast snake.


## 41. Make Vault respect the landing

12:17 CT · Tested in a private Mac build

**Issue**  A hidden creature could get a red outline. Landing on a trap could freeze the traveler and still let the follow-up strike happen.

**Fix**  The cursor protects hidden targets. The game checks that you reached the intended spot and can still act before granting the follow-up.

**Example**  Vaulting over the trap let a pursuer trigger it. A different landing put the traveler on the trap and interrupted the strike.

![Before the fix, aiming at empty-looking grass revealed a red target and a shorter landing.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatVault20261216/1-aim.png)

Before the fix, aiming at empty-looking grass revealed a red target and a shorter landing.

![The same hidden creature now leaves a yellow ground cursor.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatVault20261216/2-aim.png)

The same hidden creature now leaves a yellow ground cursor.

![Showing the snake without moving the cursor reveals the red target and marks the trap in yellow.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatVault20261216/3-reveal.png)

Showing the snake without moving the cursor reveals the red target and marks the trap in yellow.

![The world log after Continue shows that the frost trap prevented the strike.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatVault20261216/4-landing.png)

The world log after Continue shows that the frost trap prevented the strike.

![Leaping over the trap left the traveler clear and froze a pursuer.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatVault20261216/5-result.png)

Leaping over the trap left the traveler clear and froze a pursuer.


## 42. Stop a charge when movement fails

12:30 CT · Tested in a private Mac build

**Issue**  A frozen traveler could finish a charge attack. Momentum damage could be reported even when it was resisted.

**Fix**  The game checks your position and ability to act after each step and reports only momentum damage that lands.

**Example**  At North Works the northern charge connected. The eastern charge hit a frost trap and stopped short of the snake.

![The earned skill in slot 3 with one point remaining](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatCharge20261216/1-learned.png)

The earned skill in slot 3 with one point remaining

![At North Works a trap freezes the traveler and stops the strike](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatCharge20261216/2-report.png)

At North Works a trap freezes the traveler and stops the strike

![The northern snake takes ten damage and the final four, with the momentum line still appearing after XP](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatCharge20261216/3-report.png)

The northern snake takes ten damage and the final four, with the momentum line still appearing after XP

![The game explains which equipment the skill requires and leaves the turn unspent](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatCharge20261216/4-result.png)

The game explains which equipment the skill requires and leaves the turn unspent


## 43. Separate the damage that finished a fight

12:50 CT · Tested in a private Mac build

**Issue**  Skill bonuses could appear after XP, exceed the target’s remaining HP or include a separate reaction.

**Fix**  Four skills and two material bonuses report their actual damage in order. Slam also distinguishes a creature blocking movement from a wall.

**Example**  Backstab dealt 8, then took the last 6 HP. The snake died and awarded 42 XP once. Ground Pound showed two separate losses of 3 and 2.

![Before the fix the log claims 12 more after death despite only 2 HP remaining](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatBonus20261216/1-report.png)

Before the fix the log claims 12 more after death despite only 2 HP remaining

![After the fix the log shows 8 plus the last 6, then death and 42 XP](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatBonus20261216/2-report.png)

After the fix the log shows 8 plus the last 6, then death and 42 XP

![In another fight bleeding takes the last 2 HP](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatBonus20261216/3-report.png)

In another fight bleeding takes the last 2 HP

![Two sari-snakes collide and take separate losses](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatBonus20261216/4-report.png)

Two sari-snakes collide and take separate losses

![Ground Pound shows two separate losses before their stuns](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatBonus20261216/5-report.png)

Ground Pound shows two separate losses before their stuns


## 44. Ask before charging into someone

13:56 CT · Tested in a private Mac build

**Issue**  A charge could hit Darret without warning or kill a snake the traveler had never seen.

**Fix**  A visible bystander prompts confirmation before movement. A hidden obstruction can stop the charge without revealing who is there.

**Example**  In the rental yard, cancelling cost nothing. The traveler could then ask Darret to step aside instead.

![North Works before the fix](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatApproach20261216/1-unseen-before.png)

North Works before the fix

![Confirmation in the rental yard](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatApproach20261216/2-confirm.png)

Confirmation in the rental yard

![Ask Darret to move](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatApproach20261216/3-ask.png)

Ask Darret to move

![Blocked direction with no strike](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatApproach20261216/4-unseen-after.png)

Blocked direction with no strike

![Charging Strike in the field manual](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatApproach20261216/5-skill.png)

Charging Strike in the field manual


## 45. Explain what Ward Gleam cleaned

14:08 CT · Tested in a private Mac build

**Issue**  Charred armor recovered silently while acid kept hurting its wearer. A later cast could simply say “Nothing to cleanse.”

**Fix**  Ward Gleam identifies the marks it removed from equipped gear. It explains when personal corrosion needs a two-water rinse.

**Example**  The log named the cleaned leather armor. The torch in the pack stayed charred and the traveler still needed to deal with the acid.

![Silent gear recovery](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatGleam20261216/1-before.png)

Silent gear recovery

![Leather armor cleared while personal corrosion remains](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatGleam20261216/2-after.png)

Leather armor cleared while personal corrosion remains

![Free refusal and water cost](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatGleam20261216/3-personal.png)

Free refusal and water cost

![Three marks cleared with a single cast](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatGleam20261216/4-gear.png)

Three marks cleared with a single cast

![Ward Gleam in the field manual](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatGleam20261216/5-manual.png)

Ward Gleam in the field manual


## 46. Let Calm buy time to retreat

14:30 CT · Tested in a private Mac build

**Issue**  A recruit could chase a calmed snake or treat an old bleeding wound as a new attack and break the spell.

**Fix**  Recruits who see the peace respect it during pursuit and defense. They can still respond to another threat.

**Example**  Kesset stayed at 9 HP and the calmed snake at 14. A second hostile snake could still draw a response.

![Stay, with the original bite, the successful cast and both remaining bleed ticks.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatPeace20261216/1-stay.png)

Stay, with the original bite, the successful cast and both remaining bleed ticks.

![The traveler and Kesset move west while the smith stays with the snake.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatPeace20261216/2-follow.png)

The traveler and Kesset move west while the smith stays with the snake.

![Yevven misses, then breaks Calm with a hit for three.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatPeace20261216/3-witness.png)

Yevven misses, then breaks Calm with a hit for three.

![Arc Bolt deals five and the snake is stunned.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatPeace20261216/4-bolt.png)

Arc Bolt deals five and the snake is stunned.


## 47. Account for lingering damage

14:39 CT · Tested in a private Mac build

**Issue**  Arc Bolt reported 5 damage but the snake lost 7 HP. Gas and fungal damage could also pass silently.

**Fix**  The log now reports each later loss from shock, lingering gas or active fungal infection when it happens.

**Example**  The bolt dealt 5. Shock accounted for the other 2 HP. Stun separately explained why the snake missed its action.

![The world log shows the bolt, shock and missed action in order](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatAftershock20261216/1-arc.png)

The world log shows the bolt, shock and missed action in order

![Two separate waits each cost 2 HP from gas poisoning](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatAftershock20261216/2-gas.png)

Two separate waits each cost 2 HP from gas poisoning

![The first wait changes the symptoms and both waits show an injury](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatAftershock20261216/3-fungus.png)

The first wait changes the symptoms and both waits show an injury


## 48. Break a grapple when contact breaks

15:04 CT · Tested in a private Mac build

**Issue**  A stunned strangler could keep squeezing. A creature pushed away could walk back and resume the old hold.

**Fix**  The hold ends on separation or when the holder loses the ability to act. A failed escape explains what you can still do.

**Example**  Jet Blast freed the traveler when the strangler had room to move. With a wall behind it, the grip held and cost another 4 HP.

![Before, the stunned strangler still squeezed the traveler.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatGrip20261216/1-before.png)

Before, the stunned strangler still squeezed the traveler.

![After, the traveler is free when the strangler loses its action.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatGrip20261216/2-stun.png)

After, the traveler is free when the strangler loses its action.

![With a wall behind the strangler, Jet Blast drenches it and the traveler still loses 4 HP.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatGrip20261216/3-blocked.png)

With a wall behind the strangler, Jet Blast drenches it and the traveler still loses 4 HP.

![The Riverwarden held the traveler in water. The report separates drowning damage from a missed bite.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatGrip20261216/4-water.png)

The Riverwarden held the traveler in water. The report separates drowning damage from a missed bite.


## 49. Explain damage after leaving the mire

15:14 CT · Tested in a private Mac build

**Issue**  The log stopped at first contact even when mire kept draining HP on dry ground. It could also identify an unseen spill source.

**Fix**  An active coating reports each visible loss or gain without giving away hidden identities.

**Example**  Continue restored the traveler at 37 HP with mire still on them. The next two turns each showed 1 damage. Drying ended the losses.

![Earlier log ends at the initial coating despite four missing HP.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatCoating20261216/1-before.png)

Earlier log ends at the initial coating despite four missing HP.

![The same walk shows the coating causing damage on four successive turns.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatCoating20261216/2-mire.png)

The same walk shows the coating causing damage on four successive turns.

![Continue preserved two more losses. The log then recorded the coating wearing off.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatCoating20261216/3-dry.png)

Continue preserved two more losses. The log then recorded the coating wearing off.

![The controlled pool restores only the missing point.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatCoating20261216/4-recovery.png)

The controlled pool restores only the missing point.


## 50. See which hand leads an attack

15:34 CT · Tested in a private Mac build

**Issue**  An empty left hand and a dagger on the right looked straightforward. The fist led, and the dagger had only a 15% chance to swing.

**Fix**  Equipment, automatic placement and manual selection show the main swing, the chance of a second swing and any hand used only for support.

**Example**  Choosing the left hand made the dagger lead for 6 damage. The other fist added 1. A two-handed item gave the supporting hand no extra attack.

![Before, the empty left hand gave no hint it would attack first.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatHands20261216/1-before.png)

Before, the empty left hand gave no hint it would attack first.

![The left fist leads. The right dagger has a 15% chance to swing.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatHands20261216/2-roles.png)

The left fist leads. The right dagger has a 15% chance to swing.

![Choose a slot shows both attack roles before the change.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatHands20261216/3-choose.png)

Choose a slot shows both attack roles before the change.

![The left dagger dealt 6 and the right fist added 1.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatHands20261216/4-contact.png)

The left dagger dealt 6 and the right fist added 1.

![One hand supports the greatsword. Only the right hand attacks.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatHands20261216/5-support.png)

One hand supports the greatsword. Only the right hand attacks.


## 51. Know what Disarm removes

15:50 CT · Tested in a private Mac build

**Issue**  The combat log called a marlback’s claws a digging rake. It sounded like the creature had another tool after it dropped its dagger.

**Fix**  Disarm names the item that fell. Scrabblers and guards now have clearly named claws, even in older saves.

**Example**  The scrabbler dropped its dagger and struck back for 5 damage with a claw. After Continue, picking up the dagger gave the traveler two in the pack and cost another turn.

![Before, the dagger fell and the same hand attacked with a “digging rake.”](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatDisarm20261216/1-before.png)

Before, the dagger fell and the same hand attacked with a “digging rake.”

![The field manual explains what can still attack after Disarm.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatDisarm20261216/2-book.png)

The field manual explains what can still attack after Disarm.

![The dagger hits the ground. The scrabbler then deals 5 damage with a digging claw.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatDisarm20261216/3-claws.png)

The dagger hits the ground. The scrabbler then deals 5 damage with a digging claw.

![After Continue, the adjacent pile offers one dagger.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatDisarm20261216/4-pick.png)

After Continue, the adjacent pile offers one dagger.

![Taking the dagger costs another turn. The scrabbler lands a 2 HP claw hit.](/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CombatDisarm20261216/5-reply.png)

Taking the dagger costs another turn. The scrabbler lands a 2 HP claw hit.

