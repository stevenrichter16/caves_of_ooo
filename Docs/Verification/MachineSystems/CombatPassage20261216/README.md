# A blocked step during a fight

Can the player tell who is in the way and whether that person can help? A silent stop looked like a missed input. Automatically trading places would have moved a bystander into danger. A blanket suggestion would have sent the player looking for an action Kesset does not have.

**Decision.** Explain an otherwise silent, free refusal using the actual blocker at the visible contact square. Check the same eligibility and safe destination the companion and resident menus use. Do not query an entire menu, move anyone, reveal a hidden obstacle or predict that a later request must succeed. Specific messages remain in charge. Repeating the step does not fill the log. No save fields changed.

## Real encounters in the private Mac player

- **Gleaners.** The earlier south step in CombatYard20261216/next-block was silent. From that same adjacent checkpoint the keyboard and a separate virtual stick and trigger both reported Kesset Rillpost at (39,19). A repeat with Down added no second line. Interact offered chat and examine. Cancel left (39,18), tick 70 and 40 HP. After Continue a north step reached (39,17) at 80.
- **Tally.** From the earlier station-resumed checkpoint a southwest step into Darret Colwick named the quartermaster and suggested Interact. At tick 5520 both people were still in place. The actual request moved Darret from (56,19) to (55,18) at 5530. After a new launch and Continue the traveler stepped from (57,18) into (56,19) at 5540. Health and money held. This is a reason to ask here and take a different way around Kesset.
- **Hostile control.** Facing a marlback scrabbler in the southern yard, an east step gave ordinary combat, tick 497 to 507 and 40 to 34 HP after retaliation. No bystander message appeared.

![Kesset blocks the south step. The clock and health are unchanged.](1-refusal.png)
![Darret can be asked to move.](2-request.png)
![The quartermaster offers the request through Interact.](3-ask.png)
![Darret has moved and the traveler stays put.](4-passage.png)
![After Continue the traveler occupies Darret’s former square.](5-through.png)

## Checks and limits

The initial 67 checks produced seven failures including a missing-log assertion that needed a null-safe comparison. The focused rerun passed 67/67. The overlapping final selection passed 534/534. One case generated 117 solid visible living creature variants neutral to the test player. Other checks include contacts obscured by another sprite, hidden and unseen cells, large footprints, invalid bodies, warning and active enforcement, free repeated inputs, changing space, and a recruited companion and resident with changing availability. Companion and exceptional cases are native tests. Physical controller hardware and the full regression were outside this pass.

Private Unity 6000.3.4f1 GameBootstrap build, four warnings outside the changed files. The isolated traveler’s Continue and resave matched tick 24337, location, 11/43 HP, 705 drams, 32 inventory records and three existing effects. All four original files matched their starting hashes. Independent design, source and recorded-play reviews found no blocker. No public package changed.

Local evidence lives in ~/coo-verification/runs/CombatPassage20261216, including red.xml, green.xml, final.xml, exercise.log, the private encounter captures and passage-save-compatibility.json. In another encounter the log announced two deaths before explaining the final hits. See next-witness/observed.txt. The lesson for that check is to preserve the underlying action and change only what the player needs to understand it.
