# Can I wait beside a friend while Berserk?

December 16, 2026 · Private Mac player · GameBootstrap

**Yes. Berserk raises Strength by 5 and reduces dodge by 2 for five turns. You still choose your actions.** Kesset Lowbank stood next to the traveler. Waiting and stepping southeast never caused an attack on her. This says nothing about the safety of the ground, other effects or nearby enemies.

## What changed

Look used to say the traveler would lash out at anything nearby. A cautious player could reasonably avoid Berserk around a companion. The actual effect changed two stats. Look now shows the remaining time, applicable modifiers and the fact that attacks stay voluntary. A missing equipment requirement gets a direct prompt. Creature messages check visibility when the effect starts and when it ends.

![Before, Look suggests the player could strike the companion](01-before.png)

![After, Focus shows the time, both changes and no forced attacks](02-control.png)

Adding compulsory attacks would have changed the cost of helping a friend. Leaving the text alone would have made players test that risk on the friend. The smallest useful test was to compare waiting with and without Berserk, then repeat the same movement after saving. A forced hit, different timer after Continue or stacked bonus would contradict this conclusion.

## What happened in play

The starting point was the earlier [Kesset order test](../CombatOrders20261216/README.md) in Overworld.10.10.0 at tick 2280. It includes a recruited scribe on Stay and a nearby electrified sari-snake. The isolated setup supplied the skill and hotbar slot 3, and changed the equipped dagger to a hatchet for the main comparison. Controls after setup used the running game. The comparison branch waited instead of activating. No manual changes to the game clock, companion or target selection were needed.

| Player decision | Tick | Strength | Dodge | Berserk remaining | Cooldown |
| --- | ---: | ---: | ---: | ---: | ---: |
| Before acting at (37,9) | 2280 | 16 | 11 | 0 | 0 |
| Activate, Look, close and retry | 2290 | 21 | 9 | 5 | 99 |
| Wait beside Kesset at (38,9) and save | 2300 | 21 | 9 | 4 | 98 |
| Continue and step to (38,10) | 2310 | 21 | 9 | 3 | 97 |
| Wait three times | 2340 | 16 | 11 | 0 | 94 |
| Wait and save again | 2350 | 16 | 11 | 0 | 93 |

The ability sets a 100-turn cooldown. The first action advances it once. Looking and attempting to cast during cooldown cost nothing. The comparison traveler took the same path with 16 Strength, 11 dodge and no cooldown throughout. In both cases Kesset held her spot at 13 HP. Recorded contacts showed no attack by the traveler. The nearby snake took damage from its existing condition.

![After Continue, the traveler chose a diagonal step and three turns remain](03-step.png)

![Dodge returns to 11 and the log reports the end of the frenzy once](04-expiry.png)

## A rejected cast must leave a choice

In the earlier build a controlled refusal at 2280 placed Berserk on cooldown and advanced to 2290 without changing either stat. Berserk, Hibernate and Hearthwarm now check whether the caster actually received the effect before spending the action. Hearthwarm also waits for acceptance before showing a successful cast on the chosen cell. This rule covers actions whose sole outcome is the effect. A completed move or an attack with a secondary effect still costs its action.

![A deliberately declined Berserk leaves the traveler free to act](05-refusal.png)

A test-only listener refused each effect. All three trials stayed at 2280 with no cooldown and one clear explanation. Turning off the listener allowed an immediate successful retry. Berserk and Hearthwarm reached 2290. Hibernate was active with nine turns remaining at the 2300 observation. Canceling Hearthwarm targeting was free. No normal source of these three refusals was established.

## Evidence and limits

- Keyboard activation, a simulated pointer click on the hotbar and simulated controller selection gave the same first decision. A second equipped variant also worked. A missing requirement kept the turn. Native coverage includes Hatchet, Battleaxe and BreacherCleaver. These were supplied cases, with no claim about natural acquisition, physical controllers or every loadout.
- At North Works the setup placed a hostile marlback breacher and moved two snakes aside. In the close encounter the breacher chose Berserk on its own. Strength rose from 24 to 29 and dodge fell from 9 to 7. On the following action in the final trial, a hit cost the traveler 18 HP and dislodged the buckler. The same buckler (2704) remained on the ground at (40,12) through Continue. In a separate visibility comparison the setup applied a one-turn frenzy at (43,12). Both messages appeared in the open. A wall at (42,12) hid both, even though the creature later stepped into view. The hidden case tested reporting, not the AI decision.
- Fresh Continue on the final build checked an active save from before the fix, a new active save, the expired state, the breacher's active state and the previously concealed breacher after expiry. The earlier trial also reloaded the no-cast branch. Positions, party, cooldowns, observed stats and held item identities and quantities matched. The isolated traveler copy loaded and re-saved at tick 24337, 11/43 HP with 32 carried entries. Location, cash, worn items and the three existing temper effects matched. All four protected original file hashes matched. No save format changes.
- Before fixes there were 16 failures in 50 focused cases, one more in four visibility cases and two in 54 grammar cases. The retained run passed 724 cases with one opt-in save contract generator skipped. Coverage included missing attributes, indefinite refreshes, effect refusal, boundaries of sight, active skills, spells, cooldowns and save contracts. Independent design, source and playback review found no outstanding blocker.
- Apple M5, Unity 6000.3.4f1. Final private build reported 18.881 seconds, four warnings and no errors. No full regression, performance benchmark, Intel run or public Mac update. The last public Mac remains at fbe40f122. Detailed run records are in the local CombatFrenzy20261216 verification folder.

**Next check.** When an endangered person accepts guest-right, the immediate protection, player feedback and credit for the job should all describe the same agreement. Check who actually receives it and when. An offer alone proves nothing.
