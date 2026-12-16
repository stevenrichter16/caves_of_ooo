# Is the reedfrog close enough?

In a mire near the traveler's camp, Arc Bolt said “Direction keys  Aim.” Pressing a direction immediately committed it. A clear line with no target spent a turn, and the player learned the cost after the fact. Even next to a reedfrog the old Focus panel described the traveler. A hit said “You jolts reedfrog.”

## Decision and alternatives

Would the player cast, wait for the frog to come closer, or turn toward the mire instead? A separate confirmation could prevent a mistaken cast but adds another step to every familiar action. Automatically withholding empty casts would change the game. Keep the controls and put the information in Focus while choosing. The hotbar distinguishes a direction key that casts immediately from the controller's aim and confirmation. Vault keeps its own cursor.

An early version listed only reachable contacts. The same visible creature disappeared from the list one tile outside the spell's range, leaving the player to guess why. The final version puts reachable contacts first and labels farther visible creatures “too far.” It doesn't list distant scenery. If the player must count an unobstructed diagonal by hand, if fog changes disclose a hidden creature, or if previewing a line spends anything, the forecast has failed.

## Which spells share the rule?

- Arc Bolt, Quench, Kindle, Ice Lance, Acid Spray and Calm stop at first contact. An empty cast that travels still spends a turn and starts its cooldown. The five damaging spells use the spell name in the player's impact report.
- Ember Spit needs a contact. Its empty attempt is free. Caustic Draw needs corrosion on the first eligible target. Both preview the same geometry with their own requirements.
- Rime Grip can freeze water. A piercing line can reach multiple targets. These and other powers with different rules do not inherit this forecast. Ordinary directional activations still get the corrected keyboard hint. A refused ability can still be free.

The shared line walk checks creatures before scenery within the same cell, then checks whether the cell stops the cast. A preview never records an effect path or applies damage. It stops at unexplored or unseen cells and ignores undisclosed occupants. It uses the visible edge of a large body, as ordinary throws do. The log and effects use the real cast resolved at commit. A visible forecast cannot promise that nothing hidden will intervene.


## Two choices from the same camp

These are separate branches of one walk. The second starts after waiting with the spell ready. It does not follow the first branch's missed cast.

| What the traveler did | What happened | What fresh Continue kept |
| --- | --- | --- |
| At (74,10) on 24367, press 4, cancel, then cast southwest with the reedfrog six tiles away. | Escape was free. The committed spell dissipated. The frog stepped closer. | On 24377 the same frog was alive at (69,15). |
| Instead wait one turn. At (74,10) on 24377 cast southwest with the same frog five tiles away. | The warning disappeared. Arc Bolt dealt 5 damage. The frog died and XP rose from 524 to 529. | On 24387 the frog remained dead. |
| At (73,8) on 24337 aim northwest, cancel, then aim again and confirm. | The first visible contact was mire two tiles away. It became electrified. | On 24347 the pool at (71,6) retained its electrical effect. |

Each cast used ten ticks and left six turns of cooldown. After restarting the private player, an immediate retry gave the remaining time without spending a turn. The traveler's position and inventory stayed intact. The simulated stick could aim without committing. Cancel used B. The committed input combined a direction and right trigger. A simulated mouse click on the Arc Bolt hotbar slot at (66,15) showed a reedfrog one tile east and two peat banks. Escape restored normal play on 24407. Mouse activation and cancellation were checked. No mouse-directed cast was attempted.

![The reedfrog is six tiles southwest. Arc Bolt reaches five.](1-choose.png)
![Casting now costs the turn. The bolt dissipates.](2-fired.png)
![From the same spot after waiting, the frog is within reach.](3-choose.png)
![The hit gives five XP. The log names the spell.](4-fired.png)
![A different direction electrifies the mire.](5-fired.png)

## Review and verification

Independent design and source review found that an exposed edge of a large body could be missed if its center was in fog. Two cases reproduced it. The shared visibility rule now checks the occupied tile. Independent play review flagged the missing explanation at six tiles and checked the final comparison. The lesson for other previews is to show a visible near miss and explain why it falls short.

The first focused run had 17 failures and 35 passing controls. Two more failed on the large body and nine failed on the distance change. The final Unity 6000.3.4f1 EditMode run passed all 1,356 focused cases with zero skips in 43.8 seconds. This includes visibility, same-cell order, stale targets, blocking, keyboard, pointer and controller hints. All eight powers were covered in tests. Actual GameBootstrap play used Arc Bolt. I found no separate playable ammunition consumer in the current content, so no ammunition behavior was verified.

Private Apple M5 Mac build only, four build warnings and no errors. The screenshots show the scene and sidebar. Hotbar text is in the input records. There was no public package update, full regression, physical controller, Deck, Intel or performance test. An isolated Continue and save retained the traveler's 24337 clock, location, 11/43 HP, 705 drams, 32 carried entries and three tracked item effects. The four original save hashes matched. No save format change. Records are in `~/coo-verification/runs/CombatRange20261216`, including `final.xml`, `final-play.log` and `compat.log`.
