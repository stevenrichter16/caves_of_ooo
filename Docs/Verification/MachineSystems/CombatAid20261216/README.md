# What will one dose do for them?

At Sill, Kesset has 13 of 20 HP. At Cinderhold, Brinna’s porter has 9 of 28 and a delivery to finish. Can a traveler tell when to spend a tonic and when a meal might be enough?

Kesset’s old offer listed one tonic. Details said she looked wounded. The porter’s offer said 4d6+4. His 19 missing HP made the upper end of that roll impossible. The new rows give the immediate change for the selected person. One line below the selection shows the turn, any flask or other vessel returned, and relevant limits such as continued bleeding.

## What changed in play

- **Sill.** The traveler’s own Drink action at 40/40 said HP was full. Opening C north put a seven HP gain on Kesset’s treatment instead. F1 showed the same amount. Reading and cancelling held the clock at 2260. Confirming spent one turn. At 2270 she had 20/20, the traveler had 40/40, one dose remained in stack 2706 and the traveler kept an empty four-unit tonic flask. After Continue she no longer needed a healing dose.
- **Cinderhold.** From the same encounter at 7540, the porter could regain 3 to 12 HP from dried meat, 4 to 13 from a salt-cured perch, or 8 to 19 from a tonic. Inspecting the tonic in the pack gave the same range and his current HP. Closing it preserved the items, positions, HP and time. Both paid alternatives advanced the clock to 7550.
- **After Continue.** On the final two replays the tonic restored 18 HP (27/28) and the perch restored 8 HP (17/28). The porter had moved one square with the same cargo. A fresh launch and resave preserved the corresponding health and the traveler’s exact inventory, including the empty flask after the tonic or the untouched tonic after the meal. An earlier test of these choices rolled 19 and 4. Only the range is promised.
- **The shipment.** Both saves at 7550 had porter 33122 carrying stack 30805, three fire-moss. Brinna held seven drams for the seller and four for the fare. After 36 waits, both saves at 7910 showed delivery to Brinna 33101 with seven drams ready, zero held and five still in the traveler’s purse. No payment was collected in this run. In the tonic replay, Brinna’s stock had refreshed at 7900. Stack 30805 had two left and a new flame-quenched long sword 33217 was in her inventory. In the perch replay, her last refresh was still 6700 and the stack held all three. These are observations from the saved inventory. Neither treatment is required for delivery and there is no evidence that the remedy determines the stock.

![Before the fix, Kesset’s offer showed the item count and no amount of healing.](1-offer.png)
![At 13/20 HP one tonic will give Kesset exactly seven HP.](2-offered.png)
![Compare the three different healing ranges for the same working porter.](3-choice.png)
![The inventory also shows the porter’s current health, the turn cost and the empty tonic flask.](4-inspect.png)
![The traveler treats Kesset and keeps the empty flask.](5-after.png)

## Why show the gain on the action?

A new traveler can tell that one tonic will finish the smaller job. An experienced traveler can weigh the last tonic against a cheaper meal. Keeping the amount in Details alone would force a separate trip through each item. One consequence that would invalidate this design is quoting health after the entire turn. Healing is immediate and somebody else may act next.

The health calculation tries the minimum and maximum on copies of the recipient’s health stat. Real doses and shared healing use the same cap and modifiers. Reading never draws a random result. The menu still checks permission, actual need and the selected supply. A sick civilian and a companion can accept different remedies. A meal left for future use has no known recipient and keeps its full range.

## Scope and verification

- Replayed an earned calm checkpoint from [Sill](../SillCivilianAid20261128/README.md). The [Cinderhold setup](../CareVessel20261213/README.md) supplied an injured porter, a stocked box, food and a tonic. Booking, walking to meet him, inspection, treatment, waiting and delivery used the game controls. Neither outcome measures how often workers get hurt. Dried meat was previewed in play. A companion and the wider item set were tested in EditMode.
- Independent review identified a writing ink vial as a valid container for a brewed dose. The quote now uses the same recorded shell as Examine and the return transaction. An invalid dose gives the reason again when Details is opened. This uses the newly checked action so a stale selection cannot quote an old patient. A second source review found no remaining blocker.
- The first focused run reproduced 34 failures in 58 checks. A later vessel check reproduced 20 in 68. Opening Details on an invalid dose reproduced one in 37. These runs overlap. The final focused run passed all 1,644 checks, including 35 aid preview cases. Coverage includes 22 shareable healing items, five supported return vessels, mixed effects, health penalties, full health, stale actions and the disabled reader. One earlier expectation for “empty flask” was refined to the actual “empty tonic flask.”
- The porter received both treatments through C with keyboard input on separate runs. The pack branch covered inspection and cancellation. At Sill the controller’s south button confirmed care and a separate mouse click on the offer did the same. The first mouse attempt looked for the wrong label type and sent no click. After correcting only the private input driver, one click healed seven HP. The controller and mouse were virtual input devices. An independent reviewer checked the screenshots, outcomes, delivery logs and stock accounting.
- Traveler compatibility was checked through an isolated Continue and resave. Tick 24337, position, zone, 11/43 HP, purse, 32 pack entries with identities and counts, and the saved item’s temper count and three effects matched. The four original save file hashes were unchanged.
- Private Mac player on Apple M5. The build reported four warnings and no errors. No public package, full regression, Intel run, performance measurement or physical controller certification is included here.

The local run folder is `~/coo-verification/runs/CombatAid20261216`. The starting questions are in `first-question.txt` and `first-design.txt`. See `proof-*.log`, `click.log`, `custody-verified.log`, `direction-save-compatibility.json` and `final.xml` for the final comparisons. `next-question.txt` and `next-design.txt` start the next encounter.
