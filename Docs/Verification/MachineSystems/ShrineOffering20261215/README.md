# What will the shrine take?

At a worn stone near the river, the traveler had two drams and two sari-snakes close by. **Donate** used to give no price or indication of what the offering did. At another shrine, choosing that word spent five drams immediately. Neither Examine page explained the exchange.

Both shrine types now show **Donate 5 drams**. The hint and Examine say that Stoneskin reduces damage by 1 per hit for 150 turns. A short purse gets the exact shortfall. An existing blessing changes the hint to explain that a further offering adds another layer. The player can compare protection with keeping the money, then decide in the same menu. A second confirmation would slow down every repeat visit.

[Short by three](01-short.png) · [Examine the stone](02-reader.png) · [Exactly enough](03-funded.png) · [Repeat after Continue](04-again.png)

## Field comparison

The original walks used the private Mac player, movement, C, Examine, Back and Donate. The comparisons continued from isolated saves made at the two stones during those walks. See ../BreakPreview20261215/offer.log in the local run archive.

* **River shrine 17554** at (50,15) in Overworld.12.9.0. C southeast from (49,14) showed the three missing drams and the benefit. Pressing the donation shortcut with two drams kept both, 19/44 HP, no Stoneskin and tick 4380. Examine showed the terms before the story.
* **Shrine 12506** at (19,6) in Overworld.8.16.0. C northeast from (18,7) showed the same price. One donation took the purse from 50 to 45. Fresh Continue showed the repeat hint. A second donation took it to 40. A second Continue retained two distinct 150-turn effects with reduction 1 each. No action advanced the clock from 3250.

## Boundaries

This uses the existing damage event and effect duration. Direct health changes outside that event can still hurt the traveler. The blessing does not heal. The menu never adds time or a fee to an unsuccessful visit. A failure after a blessing starts must remove just that new effect. The existing wallet transaction settles once on success. Neither a shrine charge counter nor a new save field was needed.

## Exact-price control and interruptions

On a separate copy of the river visit, only the purse changed, from two drams to five. The paid choice went from five to zero at 4380. Continue preserved one layer with 150 turns and reduction 1. Two ordinary waits left 149 turns and 10/44 HP. The first wait logged a hit for zero, and the next included damage and bleeding. These rolls show that the traveler remains vulnerable. They cannot measure the reduction against a matched hit.

The initial 69 tests had 18 failures, including money taken after a refusal. The narrow rerun passed 69 of 69. Tests cover both sanctuary blueprints, a non-shrine, short and exact purses, changed reach, repeated donations, a rejected effect, and a throwing inventory observer. The source review checked the staged debit and removing only the new blessing. The independent gameplay review checked the images, cancellation, payments, distinct layers and Continue. No claim of testing the whole duration, arbitrary scripted changes to effect parameters or combined damage reduction in live combat.

The broad run passed 825 of 825. Four additional tests covered loss of the new layer or money spent elsewhere before settlement on both shrine types. All 829 passed on the same runtime. A private copy of the current traveler kept tick 24337, position (73,8) in Overworld.16.2.0, 11/43 HP, 705 drams, 32 carried entries and three temper effects through Continue and a fresh save. Four production hashes matched. Only the isolated Apple silicon player was built, with four warnings and no errors. No full suite, public rebuild or Intel execution. Gallery sheet 76 and ~/coo-verification/runs/ShrineOffering20261215 contain the pictures, native XML, shrine.log, riverfunds.log and safe-save-compatibility.json.

A useful check for the next visit is whether repeating an action has a different effect from the first one. Here the second payment adds protection. Its preview should say so while the traveler can still back out.
