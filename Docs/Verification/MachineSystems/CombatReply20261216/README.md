# Which snake did I hit?

At Morrowfast the traveler has 18 of 44 HP and is bleeding. A sari-snake to the south has 4 HP. Its soaked neighbor to the southeast has 14. One flask can hit one snake. Why did the other one die?

In the earlier [quick throw](../CombatQuickThrow20261216/README.md), the flask took one HP from the southeast snake. The one to the south missed the traveler and the automatic Rejoinder killed it for four damage. The reward was 21 XP. The action had one price. The game logged the skill but called both creatures “sari-snake” every time.

## Choice and rule

We repeated this with an ordinary wait before changing the code. South hit for 11. Southeast missed. The reply took four HP from the southeast snake, leaving ten. The contact recording and the final HP identified the attacker. The message alone did not. In a second run both missed and a reply took ten HP from the snake struck by the flask. These are different rolls from the same checkpoint.

A first encounter should make the cause of each hit clear. A returning traveler needs to know which threat remains before trying to leave. Someone who carries no throwables needs the same answer after waiting. Showing a direction on every line crowds the narrow log. A new message to explain each counter makes the actual hit scroll away sooner. A direction helps when a second visible nearby creature has the same name.

The shared reader applies to direct player melee, parries, physical throws and related death messages. It considers the actual participants and visible occupied cells. The second actor can be neutral. Several cells of the same creature count as one owner. A concealed contact in this exchange gets no name, direction, equipment description, body location or remaining HP. This change does not assign bearings to distant actors or rewrite every effect, loot message or third-party fight.

Rejoinder still requires a miss and an eligible equipped item, then a chance roll. A successful parry follows the separate Riposte rule. Neither gets an extra action. The throw now reports the HP actually taken before any recovery, defeat or reward can obscure it. A launched throw still counts if a reaction defeats its source.

## What happened in the private Mac player

The comparison used ordinary controls in GameBootstrap from isolated saved encounters. A read-only observer recorded who attempted each attack. It did not choose the outcome. These are separate rolls, not a deterministic replay.

- **One deliberate wait.** The southern snake missed. There was no counter. The other snake hit for five and bleeding took three. The traveler went from 18 HP to 10. Both snakes retained their original HP.
- **Point southeast and press LB.** The chosen snake went from 14 HP to 9. The southern snake missed. Rejoinder took its last four HP, then the southeast snake bled for one and hit back. The survivor had 8 HP. The traveler finished at 14 HP, 405 XP and tick 3620. Continuing from that save and scrolling up seven rows revealed the full exchange without spending another turn. The regular sidebar can scroll the first lines out of view.
- **Throw southeast from the same start.** The water flask took one HP from the soaked snake. Both snakes hit back, for six each. A separate bleed took one. The traveler ended at 5 HP and the flask landed under the southeast snake with 11 of 12 water. There was no Rejoinder here.
- **Wait with just one opponent.** From the earlier quick-throw save the sole snake missed and received seven damage in reply, leaving it with 6 HP. Bleeding took three from the traveler. The new events need no direction. The log retains older messages as originally written.
- **Try to finish a snake with a throw.** Northeast at (55,16), the preview warned that a wine-leaf sundew would intervene. Three trials struck the plant for zero. The flask landed at the traveler's feet with nine water. The snake died of bleeding. This is an interception control and would have been misleading evidence of a lethal throw.
- **Try with an open path.** From the earned [aim check](../CombatAim20261216/README.md), the southeast snake had one HP left. The quick throw hit it for one, then the death appeared, then 21 XP. The southern snake still had four HP and hit the traveler for four. The flask landed at (60,10) with 11 water.

All eight paid branches took ten ticks each. Each was saved and continued in a fresh process. The recorded tick, HP, surviving snake identities, positions, HP, XP, currency, traveler cell, pack identities, amounts and flask location agreed across the two saves. On the aimed melee and direct lethal throw branches XP rose from 384 to 405 and stayed there. Inspect tracking records in the local run folder `~/coo-verification/runs/CombatReply20261216`, including `matched.json`, `fresh.log`, `last.log`, `direct.log` and individual contact and scene files.

Three follow-up runs used Shank against the soaked snake, Shank against a bleeding, confused snake, and Flurry against the injured southern snake. Escape before each cast left the same turn and pack. Shank named the selected opponent. Flurry missed twice, then hit its selected target for four. Each cast took one action. Continue retained nine turns of cooldown for Shank and 34 for Flurry. These outcomes do not measure how many conditions gave a bonus. See `next-skill.log`.

![Before the change both snakes had the same name in the log. The second missed and took four damage.](1-response.png)
![Scrolling back after Continue reveals the hit southeast and the miss, Rejoinder and defeat to the south.](2-history.png)
![The flask hits southeast. Each incoming attack names a different direction.](3-response.png)
![With just one attacker left, the new miss and seven-damage response use its short name.](4-response.png)
![The flask deals one last point to the southeast snake before its death and the award of 21 XP.](5-impact.png)

## Checks and limits

- The first run exposed eight failures in the old messages and one test object that could not be thrown. Making that object takeable reproduced the ninth failure on the actual incoming command. Six controls remained green.
- The broader run passed 1,877 of 1,878. Its one incorrect expectation omitted the ordinary bleed roll on the fixture's Cutting hit. Matched tests now check all three rolls and the same HP loss with and without the extra actor.
- Four further failures exposed the concealed location, a healed hit reported as zero and a lethal throw reported after death. There are controls for failed penetration, veto, nested damage, killing the thrower during impact and keeping the projectile on the ground.
- The grammar suite expected visible names from a test map without any visible cells. Its twenty original assertions now run with explicit sight. The HP fixture also declares the observed cells. No expected messages were loosened.
- The final run passed 1,905 of 1,905 focused native cases. The results include every case in the earlier runs, verified by full test names. One case runs a forced miss with a matching visible neighbor across the 135 eligible creature blueprints. This is a naming check across the roster. It does not imply that every creature can perform a counter.
- No changes to saved data, chance rolls, hit chances, equipment eligibility, turn costs or item disposition. These checks cover a private Mac player with keyboard and virtual controller and isolated saves. They do not cover the entire regression suite, a physical controller or a new public package.

The private Unity 6000.3.4f1 build completed with four warnings and zero errors. The focused results are in `combined.xml`. Independent source review caught the disclosure of hidden location and HP before the final run. Source and recorded-play reviewers found no remaining blocker in the revised behavior. A separate copy of the traveler's save continued and saved again at tick 24337, 11/43 HP and 705 drams with the same 32 inventory entries and all three recorded temper effects. The four original file hashes matched.

The most useful check here was comparing first contact with the actual cause of death. A correct final HP total alone could have hidden either error.
