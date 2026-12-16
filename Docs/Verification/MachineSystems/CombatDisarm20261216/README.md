# What fell when the scrabbler was disarmed?

At Gleaners’ dispatch yard a marlback scrabbler used a dagger and a “digging rake.” Even the first test plan assumed these were two carried items. Only the dagger could drop. The other attack came from its foreclaws. Both scrabbler and guard claw names now match that anatomy. Existing unmodified names are repaired when loading, preserving the original blueprint, item, damage and any custom display name.

The skill explains that it knocks one held melee weapon onto the target’s tile. The log names the item dropped. The traveler can try to pick it up immediately or retreat if another hit looks too risky. Disarm still leaves natural attacks and any other held weapon available. It grants no extra turn or guaranteed safety.

![Before, the dagger fell and the same hand attacked with a “digging rake.”](1-before.png)
![The field manual explains what can still attack after Disarm.](2-book.png)
![The dagger hits the ground. The scrabbler then deals 5 damage with a digging claw.](3-claws.png)
![After Continue, the adjacent pile offers one dagger.](4-pick.png)
![Taking the dagger costs another turn. The scrabbler lands a 2 HP claw hit.](5-reply.png)

## What happened in play

- At tick 497 the traveler had 40 HP. The scrabbler immediately east had 9 HP. The original save had no spare skill points. In a separate private branch we supplied one ordinary cudgel and two points, then spent them on Cudgel and Disarm through Skills. Both versions loaded the same learned checkpoint. The second field manual check went back through the purchase screen.
- Escape kept time, equipment and cooldown unchanged. Pressing 7 and choosing east dropped dagger 5071 on the scrabbler’s tile at (63,16). At 507 the traveler had 35 HP and cooldown 49. The old and new branches rolled separately. Bleeding on just one branch does not mean the effect changed.
- Fresh Continue kept that dagger on the ground. C, east, Take item and Enter added it to the existing dagger stack 2708. The traveler now had two daggers and 33 HP at tick 517. Another Continue retained this result. The first check expected two separate identities after pickup. The repeat checked normal merging, stack quantity, the original stack and the empty ground instead.
- A controlled extra hatchet in the scrabbler’s right hand stayed equipped when the dagger dropped and after Continue. We saw a claw reply. This comparison verifies retention of the other item, not a hit with it.

## Checks and limits

The initial native selection had four expected failures and six passing controls. The final EditMode run passed 630 with the optional saved-part generator skipped. It included both claw variants, old and custom names, single and double equipment and unarmed refusal. Independent review challenged the assumption of two tools, checked the source and inspected recorded play. Three outcome reloads matched, and a separate copy of the existing traveler kept turn 24337, 11/43 HP, 705 drams, 32 pack entries, seven worn items and the three effects. All four original save hashes matched.

This was a presentation fix in the private Apple M5 Mac player at 1280 × 800. No public package, performance claim, Intel or Deck run or full regression. No change to combat odds or the transfer procedure. A separate check remains for interrupted transfers if an equipment event moves the target before the item lands. Records are in `~/coo-verification/runs/CombatDisarm20261216`.
