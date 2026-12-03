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

## Water supply for the 42-HP Duelist

This EditMode room recreates the historical Duelist’s 42 HP, strength 16, toughness 14, two unspent points, one clean measure, twelve brine, portable camp still and lit torch with 42 fuel. Each route enters the same two 60-unit acid pools. At the next chance to act, the traveler has 36 HP and a 25-unit coating. Every successful rinse spends two clean measures from one flask, immediately lowers the coating to 5 and leaves the traveler wet. Two paid turns later, all four travelers have zero acid and 36 HP. Waiting also clears the coating at this exposure. [Supply test results](supply-tests.xml.gz)

| Preparation | Paid actions including both pool entries and follow-up | Clean in flask | Brine in flask | Torch fuel left | Skill points left |
| --- | ---: | ---: | ---: | ---: | ---: |
| Keep the original supplies and wait | 4 (40 ticks) | 1 | 12 | 42 | 2 |
| Buy Hydromancy and Conjure Water, cast, fill, then rinse | 6 (60 ticks) | 10 | 12 | 42 | 0 |
| Fill from an existing fresh pool, then rinse | 5 (50 ticks) | 10 | 12 | 42 | 2 |
| Set down the still and torch, pour out the single clean measure, distil, then rinse | 8 (80 ticks) | 0 | 8 | 34.9 | 2 |

Both fresh pools started with 120 measures. Filling the partly full flask took eleven and left 109 in the original pool. The still needed an empty receiver and consumed four brine and five fuel to make two clean measures. The grounded torch also burned during the trial. Each branch saved and reloaded the final clock, health, learned skill, flask contents and torch fuel. The staged field gives a traveler lawful ground for the still and puts the ordinary fresh source within reach in its own comparison. It measures preparation cost once those conditions are met. [Supply test results](supply-tests.xml.gz)

## A timed shock on a separate 46-HP actor

This controlled actor starts at **46 HP** with two clean measures already in one flask, twelve brine, a 50-fuel torch and zero electrical resistance. One acid entry leaves a 36-unit coating. Rinsing immediately removes twenty and saves 3 HP during the following acid turn. The room supplies one pulse to a dry copper pipe on the fourth paid input. Every traveler standing on it takes the same immediate 4 damage. Rinsing and waiting leaves body moisture at 0.98 when the pulse lands. Casting Drying Breeze for that same turn removes the wetness. Both travelers bought the same two skills before entering. [Shock test results](shock-tests.xml.gz)

| Route | Subsequent lightning damage | Settled HP at the dry exit | Elapsed ticks | Clean / skill points left |
| --- | --- | ---: | ---: | --- |
| Rinse, wait, cross the pipe wet | 4 + 4 | 31 | 80 | 0 / 0 |
| Rinse, cast Drying Breeze, cross the pipe dry | 2 | 37 | 80 | 0 / 0 |
| Wait through acid, cross the pipe dry | 2 | 34 | 80 | 2 / 2 |
| Rinse, take the path around the pipe | 0 | 43 | 40 | 0 / 2 |
| Leave the acid immediately, go around the pipe | 0 | 40 | 40 | 2 / 2 |
| Walk around both the acid and the pipe | 0 | 46 | 40 | 2 / 2 |

On the pipe, wetness raised the initial electrical charge from 1 to 2 and duration from 2 to 3. All three direct routes recorded a skipped scheduler turn and reached the settled endpoint after seven paid inputs. All three bypasses had reached the same exit by the pulse and took no electrical damage. The safe approach kept full health and both points. The imposed pulse tests what drying changes when a hit occurs at a known time. [Shock test results](shock-tests.xml.gz)

## Where the hazards occurred in the saved world

A separate survey read the seed-65, version-31 save at tick 7300. Across its ten cached local zones and atlas it found three acid-coated cells, all at Brine Camp, and zero cells with positive charge. The local maps had no persistent source with positive charge and no placed Stormbinder or Vault Sentinel. The camp’s western armor crate had a dry approach. On a disposable copy, the survey also generated six depths below each of three existing stairs. Of those eighteen projected floors, two had acid and two others had Stormbinders. No surveyed floor paired the hazards. The projection used managed generation and a calibrated zone hash. Its stock and combat were not observed in native play. Other seeds, routes and later actor movement remain open. [Field survey, inventory and generation limits](../acid-field-survey.json)
