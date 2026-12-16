# Vault at North Works

A red target used to appear over empty-looking ground. The same traveler could freeze on the way to that target and still hit it.

## Play decision

At North Works the traveler can jump past a pool, try to strike the snake on the far side, or back out. Does the landing marker make those options different in a way the player can trust? A second question matters just as much. Should aiming reveal a hidden creature on visible ground?

The choice was to keep the existing red target and yellow landing, with no extra prompt for a harmless jump. Hiding a target while marking the same square blocked would still tell the player where to look. The preview now uses disclosed occupants. Confirmation checks physical occupancy, the source, the intended landing and the exact target. A stopped leap is different from one that never started. Once the trap has sprung, the traveler has committed the move. A full lock or displacement prevents the opening. A movement-only hold permits an adjacent strike.

## Setup and before

An isolated Mac player opened the earlier ArmedWater checkpoint through Continue. At tick 3820 the traveler stood at (40,12) with 29 HP, three points to spend, an armed frost lichen spring trap on water at (41,12) and two sari-snakes at (40,11) and (42,11). The traveler bought Acrobatics and Vault in Skills, leaving one point, saved and continued. No trap or status was added for the playtest. The private driver sent game inputs and recorded state. Only the concealment comparison toggled the far snake's render visibility.

Before the change the concealed square was red, the destination moved one short and confirming it led to a hit for 9 after the log already said the traveler had frozen. In another run the traveler slid back to the origin, retained poise and was told the chosen landing had been reached.

## Results on the revised player

| Action from tick 3820 | What happened | Next input |
| --- | --- | --- |
| Aim at the concealed snake | Yellow ground. Revealing it changed the same cursor to a red target plus a yellow landing. Hiding it again restored ground aim. Confirm gave a generic refusal and kept aim open. | 3820, 29 HP, no cooldown |
| Cancel with controller B | No attack. The trap remained armed and the traveler stayed put. | 3820, 29 HP, no cooldown |
| Select the visible snake at (42,11) | Landed at (41,12), triggered the trap and froze. No traveler attack contact or poise. Both snakes still had 14 HP. | 3840, 26 HP, cooldown 13 |
| Select just the trap | Froze at (41,12), no strike, no poise. | 3840, 20 HP, cooldown 13 |
| Confirm a leap over the pool with controller A | Landed at (42,12) with poise. The pursuing snake entered the intervening trap, triggered it and froze. | 3830, 29 HP, cooldown 14 |
| Select the adjacent northern snake | Exactly one player attack for 10 damage, then 2 bleeding damage. The other snake entered the trap. | 3830, 29 HP, cooldown 14 |

The charged leap starts a 15-turn cooldown. Each frozen arrival also lost the first blocked opportunity before control returned. The two intervening rounds explain the 13 remaining. A generic refusal on an occupied tile does not identify its occupant.

## Evidence and limits

![Before the fix, aiming at empty-looking grass revealed a red target and a shorter landing.](1-aim.png)
![The same hidden creature now leaves a yellow ground cursor.](2-aim.png)
![Showing the snake without moving the cursor reveals the red target and marks the trap in yellow.](3-reveal.png)
![The world log after Continue shows that the frost trap prevented the strike.](4-landing.png)
![Leaping over the trap left the traveler clear and froze a pursuer.](5-result.png)

The first run exposed a test setup issue with the liquid registry. With shipped liquids loaded, 18 of 19 initial cases failed before the fix. Root alone correctly permitted an adjacent hit. A second set reproduced four more failures, including a pre-existing freeze against an adjacent target. All 810 focused native checks across 37 fixtures passed in the end, including 29 Vault observation cases. Stationary empty and occupied previews allocated zero managed bytes in the existing 10,000-update checks. The status cases included frost, stun, paralysis, sleep, hibernation and held-breath lacquer.

Five fresh Continue comparisons checked location, health, effects, tick, cooldown, poise, trap state, the pair of snakes, inventory and worn items. The traveler copy separately matched tick 24337, 11/43 HP, position, drams, 32 pack entries and all three temper effects on item 2075. Four original save hashes matched again. Local inputs, XML, contact observations and load comparisons are in the CombatVault20261216 run directory.

Initial review caught the possibility of leaking a creature through a blocked landing marker. Follow-up review found a frozen actor could still pay for a stationary attempt. Both paths have dedicated checks. Independent source review cleared the revised lock and landing checks. Independent review of the recorded encounter confirmed the outcome and the distinction between direct and bleeding damage. The subsequent reload comparisons were checked separately.

The hero's decision mattered because the landing square determined who triggered the trap. Reuse that distinction when a move crosses several squares. Check each contact before allowing the next action.

These are isolated runs on an Apple M5 Mac. Branches reused the same save, with variable combat rolls and slips. No hardware controller, physical mouse, Intel execution, public launch or whole-game regression was verified here. No test of stealth acquisition is implied. The unrelated 102-entry gallery stays separate.
