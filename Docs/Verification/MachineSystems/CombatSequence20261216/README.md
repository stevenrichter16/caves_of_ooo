# The last hit comes first

A witness at Gleaners saw Perret die, a dog react and only then the blow that caused the death. The same log put a dropped item ahead of the hit on a scrabbler. The damage had already happened. Its report waited for the entire exchange to finish.

## Player decision

When a bleeding snake has one HP left, can you tell whether your action or its wound ended the fight? Test the same encounter with an immediate attack and a wait. Both should spend one turn and award credit once. In the first private build the attack read correctly but the wound still came after death. Four native counterexamples confirmed the same ordering for bleed, acid, poison and fire.

## Changes

Report damage only after mitigation, callbacks that can change the amount, and the HP floor. Report the hit before waking the sleeper, subsequent reactions, death, XP or drops. No reordering of the underlying events or existing saved log. The other options were to predict damage too early or sort unrelated messages afterward. Either can attribute a second effect to the first.

A reflected hit that kills the attacker before the HP change keeps its existing suppression. If retaliation kills the attacker later, the hit already happened and remains visible. A full veto keeps its one zero report. A periodic cause can outlive its source and retains the original observation checks. Fire on structures retains the existing hardness, spill and destruction path. No extra numbers were added to poison gas, shock or fungal infection.

## Private Mac play

- **Gleaners, tick 50 to 60.** One south step from (40,16) revealed a 5 HP hit on Perret, then the death and the dog’s reaction. Kesset dealt 5 to the scrabbler, leaving 2 HP. The final critical hit took 2, followed by death and the dropped hatchet. Continue retained the order of the last exchange.
- **The same one-HP sari-snake, two decisions.** Starting rooted at (54,17) with 16/44 HP at 3720, the traveler attacked diagonally or waited. The critical hit reported just 1 HP, as did the last bleeding tick on the wait branch. Both showed loss, death, then one 21 XP award. In both saves experience rose from 405 to 426 at 3730, stayed at 426 after fresh Continue and a further wait at 3740, and health and position matched. Fighting in place works while rooted. Waiting was just as effective for this particular wound.

![The last five damage to Perret come before the death and the dog’s reaction. Below that, Kesset’s two blows precede the scrabbler’s death and dropped hatchet.](1-exchange.png)
![The direct critical hit takes the last HP, followed by death and a single 21 XP award.](2-last.png)
![Waiting at the same square lets one point of bleeding end the fight before the same award.](3-last.png)

## Results and limits

- The first direct selection failed five of 67. Adding a heal and a late retaliation exposed seven failures in 70. The direct-only build passed 915 checks. The paired live wait exposed a second issue. The next selection failed the four numeric condition cases in 135. The final overlapping set passed 1,191. Counts are separate selections.
- Tests include a player as source and target, ordinary and party-led actors, critical text, actual loss at the HP floor, nested damage, healing, the sleeper’s wake message, hidden contacts, veto, prior reflection guards and ordinary scenery. Private Mac GameBootstrap play used existing isolated encounter checkpoints and ordinary controls. The combat rolls vary between launches. No claim of identical rolls or full regression.
- On the isolated traveler copy Continue and resave matched tick 24337, 11/43 HP, location, 705 drams, 32 inventory records and the same three existing effects. Four original file hashes matched. The private Unity 6000.3.4f1 build completed with four warnings outside the changed files. Independent design, source and recorded-play review covered this scope.
- Separate finding in the first private build at Gleaners. The scrabbler was reported as newly bleeding after its death. See witness/exchange.png in the local run. Keep real post-hit effects intact when checking onset messages. The second run had different rolls and does not establish a fix for this.

The local evidence directory is `~/coo-verification/runs/CombatSequence20261216`. See counters.xml, final.xml, ticks.xml, combined.xml, exercise.log, reload.log, matched.log and sequence-save-compatibility.json. Earlier reversed messages are in CombatPassage20261216/next-witness/observed.txt. No public package changed.
