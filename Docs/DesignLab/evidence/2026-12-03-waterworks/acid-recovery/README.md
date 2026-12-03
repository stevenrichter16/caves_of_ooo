# Brine Camp armor and the cost of stepping into acid

The ordinary seed-65 Duelist recovered the original leather armor at full health with both skill points unspent. Three natural acid pools occupied the north side of Brine Camp. The western crate could be reached on dry ground. The traveler knew the crate and the terrain in advance. [Native report](ordinary-field.json.gz) · [Armor in its original crate](acid-original-armor-row.png)

| Moment | What happened |
| --- | --- |
| Cinderhold, tick 7300 | The traveler began with 42/42 HP, five drams, one measure of clean water and twelve brine. |
| Brine Camp, tick 7500 | The original crate and three 60-unit acid pools were present. No local tile source supplied electrical charge. The traveler saved the arrival. [Arrival save](campaign-cutbank-acid-arrival.sav.gz) · [Metadata](campaign-cutbank-acid-arrival.json) |
| Western crate, tick 7880 | The player selected leather armor 12578 from crate 12566. The other items kept their quantities and owners. |
| Cinderhold, tick 8080 | The same armor was in the pack after F5/F6. The trip took 42 paid local actions and 18 atlas steps. Across those 60 actions the recorder observed no acid coating, Wet or electrical charge on the traveler at any settled action boundary. The player retained 42/42 HP, both points and all five drams. [Return save](campaign-cutbank-acid-home.sav.gz) · [Metadata](campaign-cutbank-acid-home.json) |

## A separate replay from the same arrival

The driver reloaded the camp arrival, walked beside pool 12551 and deliberately stepped into it at (22,6). At tick 7680 the Duelist had 39 HP and an acid coating of 30. Neither original flask offered a rinse. One held a single clean measure and the other held brine. The next paid step reached dry ground at (23,7), removed the coating through ordinary end-of-turn processing, and left the traveler at 39 HP. The pool still contained 60. The driver restored the earlier successful armor return from its saved bytes. [Field replay and action windows](ordinary-field.json.gz) · [After leaving the acid](acid-probe-outcome.png)

The native run passed all seven checks with zero unexpected errors at tested source `ac408f1a4`. This room supplies real acid contact if the traveler chooses it. The public armor supplies no reason to accept that contact or a later shock.
