# What will Evasive Roll clear?

At (59,9) two sari-snakes can reach the traveler, who is already bleeding. Is one turn and a 60-turn cooldown worth spending if the problem you care about is poison?

The old details ended their priority list with “others.” The first trial logged “You stop bleeding.” and “You rolls free of bleeding!” Then a fresh bite reopened the wound. All four conditions were back at the next input. When nothing could be removed, the old preview gave no warning.

## Decision

Show the actual choice before spending the turn. A first-time player can read it in Abilities, an experienced player can cycle to the shortcut, and a traveler without supplies can see when a roll would accomplish nothing. A longer list would still require remembering the current conditions and their order. A confirmation would interrupt every use. The new line also appears in skill details before learning. The cooldown, exact priority order, first remaining negative condition, stationary self-target and physical grip rules are unchanged.

The prediction was that a traveler who wants to escape roots would hold the roll if it would only cure hobbling. If the preview promised movement, failed to match the actual effect removed, or implied protection from another hit, the information would be misleading. The encounter tests the information available for this decision. It does not measure how often human players make it.

## Private Mac play

The checkpoints, enemies and old wound came from play. The isolated test driver supplied the skill, bound it to 3 and added selected conditions to compare cases. Ordinary keyboard input opened Abilities, inspected details, backed out, activated the skill and tried again. The selected hotbar text was captured in the live UI readout. The pictures show the game menus and world camera.

| Starting condition and action | What happened |
| --- | --- |
| Bleeding, corrosion, hobbling and poison. Cycle to slot 3, inspect, back out and press 3. | The three readers agreed on bleeding. One message confirmed removal. The southeast snake hit the traveler’s right hand and caused fresh bleeding. The traveler ended at 13 HP. |
| Same start. Activate with Enter in Abilities. | Bleeding cleared and stayed gone. The southern snake missed and Rejoinder killed it. The traveler ended at 16 HP. Different attack rolls account for the difference. |
| Stun and bleeding during an open input turn | The roll cleared the stun. Bleeding remained. This does not demonstrate availability before the game yields input. |
| Hobbling and roots | Hobbling cleared. Focus still showed four turns of roots. |
| Corrosion alone | Corrosion cleared. The traveler remained at 40 HP. A separate native test left all 21 units of a physical acid coating in place. |
| No eligible condition | The refusal explained why. The clock stayed at 2260, HP at 40 and cooldown at zero. |

Reading and backing out were free. Each success advanced the clock ten ticks and left the traveler in place with 59 turns on the cooldown after the first turn. Another press during cooldown did not spend another turn. After Continue, the detailed forecast in the wounded branch still named bleeding. The branch where neither snake landed a fresh wound named poison next. Both showed the remaining cooldown. The forecast reflects current conditions. These trials did not wait 59 more turns for a second successful roll.

![The selected ability says it would clear bleeding.](1-before-menu.png)
![Details explain that the traveler stays in place and another hit can bring the condition back.](2-before.png)
![Bleeding clears, the southeast snake hits, and a fresh bleed appears.](3-use.png)
![The roll clears hobbling. Focus still shows four turns of roots.](4-use.png)
![Nothing to clear. The refusal costs no turn or cooldown.](5-before.png)

## Verification and limits

Five new native checks failed on the old implementation with 26 controls passing. A first correction passed 56 checks. Independent review caught the distinction between corrosion and an acid coating. Three further failures demonstrated the misleading coating claim, duplicate recovery text and a hidden actor’s own exit line. An action can now supply one observed report while the chosen effect still runs its cleanup. This is scoped to that effect instance. There is no change to the ordinary removal cause or save format.

The final focused run passed 616 cases with no failures. Only the opt-in saved-part reference generator was skipped. The automated build guard initially stopped on that skip. I verified its identity, all six new tests, the saved-part checks and exact source matches before building separately. The Apple M5 private build completed in 19.562 seconds with four warnings. Native controls covered all 21 current negative effect types, including the NPC-only shaken state, and checked the difference between a real grip and a removable condition. They do not establish that each effect is obtainable on the traveler in ordinary play.

Six separate Continue loads compared position, clock, HP, nearby actor readouts, carried items, worn equipment, statuses and cooldown. A repeat input after each load preserved its refusal or cooldown. A separate copy of the traveler’s save kept tick 24337, 11/43 HP, location, 705 drams, 32 inventory entries and all three effects on item 2075 after Continue and re-save. All four production file hashes matched. Independent source and recorded-play reviews covered the change. Raw evidence is in `~/coo-verification/runs/CombatRoll20261216`. No public app rebuild, full regression or new hardware claim.

Next check the input after the trap at North Works. Separate the original paid move from the first lost action and compare subsequent input while frozen.
