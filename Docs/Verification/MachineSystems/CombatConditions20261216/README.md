# Sleep, renewed exposure and waking

## What a traveler can tell

An adjacent reedfrog stops moving. Is there time to retreat, or does a wound let it act again? A traveler short of supplies can wait or leave. Someone passing through the mist needs to know that another breath can prolong sleep. A returning player should be able to use a duration without assuming an uninterrupted safe window. Look now tells the player how sleep ends and what can prolong it.

Repeated exposure used to remove sleep before checking the new dose. The old log said “You wakes up.” and “You falls asleep from the gas.” three times in one capture with the traveler still blocked. A rejected breath could erase existing sleep. The same message about gas appeared after the Still Heart spell. Also, pre-damage notification could declare a target awake before the game knew that it lost any health, yet the expired effect could still block the next action.

A text change alone would hide a real disagreement. The shared sleep effect now refreshes in place, retains the stronger duration and reports onset and recovery only to observers. Both current sources use it. Damage breaks the exact sleep present before the hit on actual HP loss to a survivor. Other active conditions keep their own rules. A fatal hit cannot announce recovery. There is no new action, bonus turn or save format.

## Play comparison

Private Mac player using the normal GameBootstrap, game keys, scene captures, Quick Save and fresh processes for Continue. The marsh and sundew encounters came from prior play. For reproducibility the private driver placed one sleep vapor cloud or applied initial sleep, as identified below. No item, attack roll, damage, enemy decision or resulting state was prescribed. The trials show what happens after exposure. They do not establish acquisition of a natural cloud or a new spell casting route. Separate runs can have different enemy rolls. A wait during sleep can span 20 ticks because the game also advances a skipped turn. The results do not measure the relative safety of waiting and retreating.

| Situation | What happened in play |
| --- | --- |
| Repeated breaths in a quiet spot | At (73,8) with 11 HP the cloud put the traveler to sleep. Continue retained three turns at 24357. Another wait still showed three at 24377, then two at 24397, then awake at 24417. One onset, one recovery and no HP loss. The skipped action message remained accurate. |
| A hit with no HP loss | At (66,15), two hits against the sleeping traveler failed to penetrate. HP stayed at 9 and Continue showed four turns left. The traveler's passive static still fired later. Sleep expired once and a fresh Continue kept the traveler awake at 24467. |
| Sleep vapor beside the reedfrog | The frog took the traveler from 9 HP to 7. Sleep ended and stayed off on Continue. A new breath and another real hit took the traveler to 6 and caused another real wake. The log reports recovery just before the incoming damage line. |
| Acid while rooted | Both trials began at (54,17) on 3700 with 16 HP and three turns of restraint. With or without initial sleep the acid took 4 HP on the first wait. At 3710 both had 12 HP and two turns of restraint. Only the sleeping traveler woke. Continue kept that state. Another wait on the sleep branch reached 3720, 8 HP and one turn of restraint. Enemy reactions varied, so the comparison is limited to the observed costs and state. |
| Look and defeat | Look east showed a 5/5 sleeping reedfrog with five turns remaining at 24407. Looking and canceling took no time. The following action took its last 5 HP. There was one 5 XP award and no wake message. Continue kept the result at 24417. |

One isolated copy of the player's normal save was continued and resaved separately. The tracked fields matched at 24337 with 11/43 HP, 705 drams, 32 carried entries and all three tracked effects on item 2075. All four original file hashes matched. The normal profile was never launched for the trial.

![Before the change, the traveler repeatedly woke and fell asleep in the log while still unable to act.](1-wait1.png)
![During renewed exposure, Focus still shows three turns, 11 HP and one sleep onset in the log.](2-wait0.png)
![Two strikes cost no HP. The traveler remains asleep.](3-first.png)
![After the acid tick the traveler has 12 HP and is still rooted.](4-first.png)
![Look shows the nearby sleeping reedfrog, remaining sleep duration and how it can wake.](5-look.png)

## Coverage and limits

The initial run had 13 failures and 40 passes. Two more pairs of failing tests reproduced the reviewer's examples in both turn phases. When a wake listener removed another status, and separately when it removed the ticking status itself, a live list index could visit an effect twice. Each phase now visits an ordered snapshot when multiple effects are present. Removed effects are skipped. A newly applied effect cannot retroactively tick in the current pass. Zero or one effect uses no snapshot.

The final focused Unity run is compared with the original source below. It covers timing on the owner's turn and other turns, vetoed exposure, weaker and indefinite sleep, hidden sleepers, canceled, zero, fatal and surviving hits, bleeding in both orders, independent stun, two removal patterns at both boundaries, Still Heart, status readers, save round trips, animal audio, turns and combat. The sound check now uses actual HP loss in place of calling the early damage callback. No other gas was switched to this stacking rule. In particular, ordinary stun stacks by addition.

The falsifying observation was a wake line while still continuously asleep, a second damage tick, or a new free turn. Recheck both the log and actual ability to act whenever a status refreshes. Next, investigate the old generated store fixture before changing any map rules. No full regression, public packaging, hardware controller run, Intel run or new performance benchmark.

### Verification

Unity 6000.3.4f1 recorded 748 passes out of 751 in 17.7 seconds of tests, including all 36 sleep cases, 34 animal rest audio cases, 63 consuming rite cases and 19 turn timing cases. The three failures also occurred with all eight files restored to the exact pre-change revision in the isolated project. That control passed 11 of 14 TrapJammingContentTests. For seeds 64 and 1729 the tests could not find an expected trap in the first southern store, at lines 93 and 108. They failed before an interaction. This remains a separate generation or setup investigation. Only the isolated clone was used to rerun the original code.

Private logs and test results live in `~/coo-verification/runs/CombatConditions20261216`. Compare `red.xml`, `mutations.xml`, `repeat.xml`, `baseline.xml` and `checked.xml`. Independent source review confirmed both removal cases and the original turn timing. The independent play review checked the visible cues, retained results, passive reaction and time limits. The private driver added only the starting condition to these encounters. No harness file is shipped.
