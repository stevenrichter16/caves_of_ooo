# A proposed waterworks crossing

The collector trial left two durable purchases with little practical advantage over ordinary equipment. This alternative asks what happens when a traveler can change the water itself. A flooded service crossing would have a short wet path beside live metal and a dry break in a separate circuit. One traveler could dry a temporary film and cross on foot. Another could supply water across the break to release a service door. An untrained traveler could wait, walk around, risk the shock, or bring water in a flask.

The first comparison measures the production water and charge systems in a controlled room. A distant charge reaching a tile is evidence for electricity crossing a gap. An actual moving or unlocked door and a worthwhile reason to reach it need separate evidence. If one flask or a short wait makes the proposed investments interchangeable in practice, keep the normal alternatives and reconsider the room.

## Ordinary starting character

The original seed-65 Duelist reached Cinderhold at tick 7300 with 42/42 HP, five drams, a previously purchased torch and two earned skill points. The save and companion were recovered from the isolated field-verification archive. Their byte hashes match the published November observations. The save uses format 8 and carries version 31 of the exploration plan. It can witness ordinary purchases in the current binary. It does not demonstrate that a newly authored site was generated in that older world. [Earlier Cinderhold journey](../../../Verification/MachineSystems/CinderholdTorchDrying20261127/README.md) · [Earlier observation and hashes](../../../Verification/MachineSystems/CinderholdTorchDrying20261127/observations.json) · [Original save](source/Quick.sav.gz) · [Native metadata](source/Quick.json)

## Native purchase results

The same level-three Duelist bought either Conjure Water or Drying Breeze with the two points earned before this run. At Cinderhold (39,11), both powers initially required Hydromancy. Buying the discipline cost one point and made either power available for the remaining point. The Duelist saved that decision with F5. Before the second purchase, the driver restored the exact common save and metadata and loaded them with F6. [Common one-point save](purchases/campaign-hydro-common.sav.gz) · [Common metadata](purchases/campaign-hydro-common.json)

| Second purchase | Field Manual after purchase | Native checkpoint |
| --- | --- | --- |
| Conjure Water | Owned in slot 3, ready, 0 SP. Drying Breeze still cost 1 SP. | [Screen](purchases/hydro-owned-Hydromancy_ConjureWater.png) · [Save](purchases/campaign-hydro-water.sav.gz) · [Metadata](purchases/campaign-hydro-water.json) |
| Drying Breeze | Owned in slot 3, ready, 0 SP. Conjure Water still cost 1 SP. | [Screen](purchases/hydro-owned-Hydromancy_DryingBreeze.png) · [Save](purchases/campaign-hydro-dry.sav.gz) · [Metadata](purchases/campaign-hydro-dry.json) |

Each purchase survived a separate F5/F6 with the same item identities, equipment, original two hotbar bindings, five drams and 42/42 HP. The clock stayed at tick 7300 and player energy stayed at 1000. The report records all nine checks passed, zero failures, zero unexpected errors and zero completed player turns. All three retained binaries and their metadata match the six SHA-256 values in its save observations. These purchases establish access to the spells on this traveler. Casting, water movement, circuit operation and crossing outcomes remain separate observations. [Full native report for ec23334e022d4562ae6561724137c038](purchases/native-report.json.gz)


## What a traveler gains over ordinary equipment

In the short crossing, all travelers started with 46 HP. One square on the direct path held a four-turn film of water and an initial charge. With a live feeder beside it, the same square could be charged again while wet. The bypass stayed dry. Player actions advanced the game scheduler, including lost opportunities to move while incapacitated. [Fixture at tested source](../../../../Assets/Tests/EditMode/Gameplay/World/DesignLabHydromancyCrossingTests.cs) · [Complete Unity result and action log](crossing-tests.xml.gz)

| Supply | Way across | Inputs | Elapsed ticks | HP on arrival |
| --- | --- | ---: | ---: | ---: |
| Initial charge only | Walk straight through | 4 | 50 | 39 |
| Initial charge only | Wait once, then cross | 3 | 30 | 46 |
| Initial charge only | Cast Drying Breeze, then cross | 3 | 30 | 46 |
| Live feeder | Walk straight through | 4 | 50 | 25 |
| Live feeder | Wait once, then cross | 4 | 50 | 32 |
| Live feeder | Wait until the film dries, then cross | 6 | 60 | 46 |
| Live feeder | Walk the dry bypass | 4 | 40 | 46 |
| Live feeder | Cast Drying Breeze, then cross | 3 | 30 | 46 |

Drying Breeze removed the film immediately. The cast initially left the existing charge in place. The traveler crossed safely after the spell's paid turn settled. A single wait did just as well when power was supplied only once. With a live feeder the spell saved one input over walking the dry bypass. [Action log](crossing-tests.xml.gz)

In the separate circuit, the traveler started two cells west of a dry break. A single supplied pulse could reach the downstream copper pipe only through the break. Ordinary pouring required one step toward the break. The broad tonic and the spell could both reach it from the starting cell. The isolated control pipe stayed quiet in all four cases. [Circuit and liquid cases](crossing-tests.xml.gz)

| Action | Elapsed ticks | Stock spent | Water left in the break | Peak downstream charge |
| --- | ---: | --- | --- | ---: |
| Leave it dry for one turn | 10 | None | None | 0 |
| Conjure Water | 10 | None | 120-unit pool | 1 |
| Step and pour | 20 | One unit from the flask | One-unit pool | 1 |
| Throw a water tonic | 10 | One tonic | Film with five turns remaining at observation | 1 |

The reaction consumed the charge before the end of the update. Conjuring saved a consumable compared with the tonic and one action compared with the adjacent pour. Each of the three wet bridges powered the pipe. This trial supplied the room, feeder, stock, test actor and leveling XP. It measured a single circuit pulse and an empty crossing. There was no service door, store pickup or later use of saved water in this trial. All 12 new cases and the 66 selected existing liquid, propagation and tile-state cases passed at `547c6887a`. [Native result](crossing-tests.xml.gz)


## Field decision

The original Duelist made a dry road tile conductive with one measure from a twelve-measure brine flask. After restoring the source, the traveler reached and repaired Tine’s weir while keeping both skill points and all five drams. Two merchants gained four perch each. These findings retired the proposed service door as the investment comparison. [Complete journey](peat-to-tine/README.md) · [Starting inventory, public stock and quoted prices](starting-supplies.json)

Brine Camp provided a second ordinary recovery. The traveler brought its original leather armor home at full health on dry ground. Deliberately entering and leaving one real acid pool cost three HP. On staged crossings, ordinary fresh water replaced a cast and drying changed a later electric hit, while a safe bypass preserved health and supplies. The saved terrain and bounded underground survey supplied no trip that needed the combined sequence. This retired the proposed acid recovery. [Journey, saved outcomes and two controlled comparisons](acid-recovery/README.md) · [Field survey](acid-field-survey.json)
