# What did that hit actually cost?

At Morrowfast a bleeding sari-snake had one HP left. Was waiting a reasonable alternative to acting immediately, and could the player trust the log if the snake died? A second traveler branch still had corrosion and six HP. Both the enemy and the player could lose less health than the effect rolled.

## In the encounter

The [earlier rinse](../CombatAcid20261216/README.md) left the northeast snake at 3/14 HP. Waiting once brought it to 1/14. Before the change the next turn reported two more bleeding damage. In a separate branch a bite left the player at two HP and the final acid message reported four.

Using the private Mac player, Continue loaded the earned one-HP checkpoint at 3720. Look northeast showed the exact snake and its bleeding. Leaving Look cost nothing. Waiting to 3730 reported one last point, awarded 21 XP once and left the traveler at 16/44 HP. A fresh Continue and a further wait to 3740 preserved the result. The comparison checked the saved pack, the snake’s absence and the single award. The new run does not establish that the random roll was identical. The native checks use fixed rolls.

From the six-HP checkpoint, one replay lost two HP to a bite, three to bleeding and one to acid. Another lost three to a bite and three to acid. L after the latter defeat brought back the same six HP, acid, two turns of restraint and nearby snake. The death announcement still names “something” and effect cleanup can imply recovery after death. These are separate follow-ups.

## Shared rule

A raw roll can overstate damage after protection, a cancelled hit or death. Taking a difference around the entire action can count a second hit or healing. Use the existing committed hit amount and snapshot observability before removal. This changes the four recurring numeric messages. Fire still uses structural damage for scenery and caps the reported loss at available structural health. Raw rolls, attribution, reactions, health, hardness, drops and saves keep their rules. No new text for gas, electricity or steam. Their existing effects do not emit these numeric lines.

## Checks and limits

After correcting the test fixture’s dice expression and access to the test zone, 25 expected failures and 45 controls preceded the change. All 734 focused EditMode checks passed. They cover the four effects, partial and full protection, interruption, normal and lethal hits, stale ticks, visibility, reactions and burning scenery. Only bleeding and acid were exercised live here. Visibility uses the existing cell and render checks. Other status, death and loot messages are outside this change.

Private Unity 6000.3.4f1 Mac player on Apple M5. Zero build errors, four warnings. No public release or full regression. The isolated traveler copy continued at 24337, 11/43 HP, with location, currency, 32 carried entries and tracked equipment effects retained on resave. The four original file hashes matched. Independent source and recorded-play reviews were separate.

![Look confirms one HP and bleeding on the northeast snake.](1-inspect.png)
![Before the fix, the last point was reported as two.](2-wait2.png)
![The new log reports one point and awards 21 XP once.](3-last-point.png)
![After a bite and bleeding, acid took the last point. The separate death line still says something.](4-next.png)
![Loading from defeat returns to six HP with roots and acid still present.](5-load-prior.png)
