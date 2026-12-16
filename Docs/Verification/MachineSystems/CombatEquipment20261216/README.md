# Will the reedfrog get a turn?

The traveler has 9 of 43 HP and a reedfrog one tile east of camp position (66,15). The original Commands popup covered the two prepared cards. Both rows looked usable, even with no outfits prepared. If the set or worn items changed behind the menu, pressing an old row could spend a turn the player had never been quoted.

## Decision

A new traveler needs to know when a slot is empty. A returning traveler wants to tell which set will cost time. Someone traveling light may need a particular item back. Let the existing inventory service resolve each slot and compare the exact worn items. Show those answers in the menu being used. Keep the quick keys. Another confirmation on every swap would add a step to every routine choice. Changing the time cost of individual items would change the rules.

The command retains the displayed outfit independently from the cards. If its wearer, saved outfit or price changes, the UI refreshes without committing the switch. The real inventory transaction still owns validation, rollback and the single turn. An unavailable choice explains why. An empty saved outfit warns that it removes all worn gear. The forecast would fail if selecting a free row let the frog act or a duplicate stood in for the remembered item.

## Played comparisons

These are branches of an earned encounter in a private copy. Times are the game clock. A normal action here used ten ticks.

| Choice | Observed result |
| --- | --- |
| Open the Body slot, cancel and restore leather armor by hand. Separately search the pack for armor and use auto equip. | Both finished at 24407. Removing the armor moved AV and DV from 7 and 9 to 4 and 10. Putting it back restored both. The manual and pack results survived Continue. |
| Save A with the armor, remove it, then save B. Open Commands while B is selected. | Cancel and choosing already-worn B kept 24407. Choosing A reached 24417. The frog missed and the traveler’s static jumped to it. Continue kept the armor, 9 HP and both sets. |
| Drop the original armor. Inspect A with B selected and try it. | The row showed unavailable, named the leather armor and explained that the original was needed. Trying it kept the empty Body slot and 24417. |
| Reload with the armor on the ground and pick it up. | The pickup itself reached 24427 and automatically equipped it. Choosing A again was free. A fresh Continue kept the armor and AV 7, DV 9. |
| Remove it again, then click the paid A command. | The simulated mouse selected the row at 24427 and the clock reached 24437. A separate simulated controller cancel and confirm branch went from 24417 to 24427. |
| Save one set with the duelist’s knot and one without it. Use 2 when already wearing it, then 1 to remove it. After Continue press 2 to restore it. | The free press stayed on 24407. The two real switches reached 24417 and 24427. The temporary rank went from zero to one, back to zero, then one. The learned rank stayed zero. Separate restarts retained the off and on states. |

The original armor was 42305. The other 32 pack entries stayed the same on the armor branches. On the trinket branch the pack went from 32 to 31 entries because knot 74476 was worn. The first pickup check expected a paid switch afterward and failed. The game had already dressed the traveler. Replaying from the dropped-item save confirmed the pickup log, the worn slot, the revised price and no second charge. The lesson is to check what the earlier action already accomplished before quoting a follow-up.

![Before, both commands covered the details and hid the time cost.](1-switch.png)
![The same choice now names the sets. A costs one turn. B is free.](2-switch.png)
![After switching to A and restarting the game, the cards show the reverse costs.](3-cards.png)
![With the original armor on the ground, A explains what is missing.](4-missing.png)
![Picking it up put it on, so A is already equipped.](5-automatic.png)

## Checks and limits

A first test draft had one misspelled blueprint. After correcting it and adding controls there were 15 expected failures and 18 passes. All 33 then passed. With both number-key checks and related inventory, status, equipment, control and skill tests, the final Unity 6000.3.4f1 run passed 1,325 of 1,325, zero skips, 36.9 seconds. Tests include all eight authored items with temporary skill grants, empty outfits, matching names, a missing original with a copy in the pack, a 40-character name, stale prices, changed slots, and one-time turn and key consumption. The changed-slot and stale-price cases were controlled native tests. No menu mutation was forced in the played encounter.

Independent design, source and recorded-play review completed. The initial equipment comparisons used the preceding private Mac. The changed UI used the new private Apple M5 build, four warnings and no errors. Input was simulated through GameBootstrap. No physical controller, Deck, Intel, public build, frame-time or full regression claim. A separate traveler-copy Continue and save kept 24337, position, 11/43 HP, 705 drams, 32 carried entries and the three tracked item effects. All four original save hashes matched. No save format change.

Local records are in `~/coo-verification/runs/CombatEquipment20261216`. See `controls.xml`, `final.xml`, `new-command.log`, `extra.log`, `recovery-check.log`, `grant-check.log`, `compare-after.log` and `compat.log`. The first direct comparisons and the shared start are in `CombatRange20261216`.
