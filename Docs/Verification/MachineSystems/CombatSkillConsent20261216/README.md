# How much armor actually changed?

December 16, 2026 · Frost trap at (41,12) · Private Mac player

A sari-snake at (40,11) had 14 HP and 0 AV. The traveler stood directly south of it. Rend Armor claimed the snake’s armor cracked. Look claimed it lost protection. It still had 14 HP and 0 AV.

![Before the change the combat log reported armor cracking on an unarmored snake](01-before.png)

## What the traveler can tell

The skill description gives the limit of 6 AV, duration of six turns and absence of direct damage. The log reports the immediate loss. Look shows current armor beside the penalty and its remaining duration. The second snake can reach the frost trap on the turn spent using the skill. A player saving the skill for a better target can cancel without advancing either snake.

![The northern snake was already at zero. The floating notice gives the condition and the log explains why armor stayed at zero](02-zero.png)

![The same species with 2 AV supplied. The log reports a loss of two and Look shows zero](03-low.png)

![On top of an earlier penalty, the new effect leaves one armor and nine turns on the clock](04-stacked.png)

A deliberate use against zero armor still places the effect. It can affect armor acquired during those turns. A refusal to accept the effect leaves the player free to act. A completed hit with a refused secondary condition still costs the action.

![The controlled refusal leaves the other snake where it started and the traveler free to act](05-refusal.png)

## Private evidence

An isolated copy of ArmedWater supplied the encounter, two living snakes, the trap and the traveler at tick 3820. Test setup supplied the skill and equipped a hatchet except in the missing-gear control. Only the first row below used the snake’s original armor with a successful cast. The other protection values, prior stack and refusal listener were supplied separately. The refusal is a controlled case. No shipped blocker for this particular effect was found.

| Northern snake before | Result after ordinary controls |
| --- | --- |
| 0 AV | 0 AV, three stacks, five turns left |
| 2 AV | 0 AV, three stacks, five turns left |
| 9 AV under one existing stack, effective 7 | 1 AV, four stacks, nine turns left |
| 9 AV with a refusal listener | 9 AV, tick 3820, ready. Release the refusal and retry once for 3 AV |
| 9 AV, mouse hotbar and simulated gamepad | North preview at (40,11) before confirmation, then 3 AV |

Successful actions advanced to tick 3830 with 29 turns left on the cooldown after the first turn. The selected snake kept its 14 HP. Enemy movement and the traveler’s injuries varied between runs. Fresh Continue matched the recorded positions, HP, protection, stacks, duration, cooldown and equipped items on each of the first three branches. Escape, empty ground and missing equipment kept the initial observation unchanged. The shared player grammar now says “You need” for the requirement messages found across thirteen skills. Named NPCs retain the third person.

The first review distinguished a pure effect from a paid hit. A second review found the first version of Look still left current protection ambiguous. Reading the actual range used by the equipment screen fixed that problem. The same status rules cover repeated applications, including passive and rite sources. The tests cover mixed hit locations, an equipment change during the penalty, hidden subjects, defeat, stacked refusal and a secondary refusal. Live input covered the active and representative status cases. No physical controller, natural veto, every passive source in play, full regression or public package is claimed.

The floating text initially still said “Shattered armor” over the unarmored snake. Its name now matches the penalty in Look. A final replay and reload of the zero case, plus Continue on the previous four-stack save, verified the wording-only revision. The first three groups of new tests showed eight, six and three failures respectively before their fixes. Final focused run on Apple M5, Unity 6000.3.4f1, 708 passed and one opt-in skip. A separate private copy of the traveler continued and resaved at tick 24337, 11/43 HP, with its 32 inventory entries, gear and temper effects intact. Four original file hashes matched. Run evidence is under ~/coo-verification/runs/CombatSkillConsent20261216. The useful distinction for future checks is the amount actually changed versus the ongoing effect’s maximum.
