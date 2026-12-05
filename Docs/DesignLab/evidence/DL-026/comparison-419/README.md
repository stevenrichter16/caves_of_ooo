# Seed 419 · the clay-patched pump

A traveler with two fire clay and zero drams could recover the crew’s hatchet by either passage. The northern round trip preserved all 40 HP and used up the patch. The straight crosscut cost 12 HP and left time for another descent. Both routes began from the same native save at the service ladder. [Choice frame](clay/05-gallery.png) · [Checkpoint receipts](receipts.json)

| From the same ladder at tick 60 | Direct crosscut both ways | Northern drift both ways |
| --- | --- | --- |
| What the traveler did | Examined the plate, lacked a wedge, stepped on it once | Walked the northern passage to the crib and retraced it |
| HP on return | 28/40 | 40/40 |
| Town return | Tick 460, with 180 ticks left on the patch | Tick 700, after the tick-640 deadline |
| Next descent | Pump offered its dry ladder | Water blocked another descent |
| Tool and crib | One hatchet carried, empty crib, plate spent | Same hatchet carried, empty crib, plate still armed |

The dry branch saved underground at tick 690, quit the app, and used Continue. The inactive town still recorded its scheduled expiry at tick 640. On ascent the collar cracked, the traveler reached town, and the next descent was refused. Those timings came from walking, opening the crib, and taking the tool. No waits advanced the deadline. [Before stepping](clay/06-plate.png) · [After the hit](clay/07-hit.png) · [Short return](clay/12-short-pump.png) · [Dry return after Continue](drift/05-continued.png) · [Refused descent](drift/06-reflood.png)

## What a merchant would change

Dovrin Rillpost stocked one hatchet for 35 drams and one salvaged timber for 9. The traveler still had zero drams, and Dovrin explicitly refused the timber purchase. The traveler sold a watering grimoire for 10 and bought that timber for 9. After F5, quit and Continue, the pack held the gallery hatchet, the purchased timber, and one dram. The smith had the sold grimoire and 299 drams. Gathering timber in the field was outside this comparison. [Prices](drift/10-buy-axe.png) · [Refusal](drift/12-refused.png) · [Purchase](drift/15-bought-timber.png) · [Continued inventory](drift/18-continued-items.png)

## Setup and replay

This was a source-informed controlled comparison on the signed Mac standalone at gameplay commit `431040ba9b2b123ef38ab6217b516e1b7b4ced04`. An offline fixture staged a fresh seed-419 world map with an unequipped 40-HP traveler on the Cinderhold cell, two fire clay, and zero drams. The standalone supplied its ordinary farming items and recipe book on first Continue. The town and gallery first generated during native play. The controlled start belongs to the disposable private profile `b4253e0891f24c8fa9bbf39c50c58991`.

Each directory under [replay](replay) contains one complete Quick save pair in its original game-ID folder. For replay in a disposable private profile, choose one checkpoint while the private app is closed, then Continue. The `town` save precedes the repair, `fork` is the matched choice, and `below-after-deadline` is the underground return at tick 690. Position, HP, pack and merchant ownership, crib, trap, site and compressed save hashes are in the receipts. The gallery item ID is 6362 on both branches. The sold book is 2721 and the purchased timber is 5169. [Crosscut inputs and decisions](clay/PLAYER.txt) · [Northern route and market inputs](drift/PLAYER.txt)
