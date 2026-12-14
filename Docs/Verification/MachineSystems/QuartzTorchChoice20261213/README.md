# One glow-quartz at the Morrowfast forge

The old pack menu quoted the same price for the traveler’s torch and dagger. It gave no indication that one would stop lighting the traveler when its flame went out. The item actions and crafting previews now name the condition before the traveler spends a mineral and an enhancement slot. Examine uses the same condition on the finished item. A short action hint fits below the ordinary nine inventory choices. A longer hint or clipped label uses the existing larger preview and keeps room for the price.

## Two purchases from the same save

The private Mac loaded a copy of the level 4, version 8 traveler’s save and reused the four-step approach to the forge. At turn 12837 the traveler had five glow-quartz in stack 2720, a plain dagger (2708), a lit but stowed torch (42256), 43 HP and 496 drams. The original mineral source for this traveler is unknown. Selecting either target showed the applicable rule before payment. The first build's actual popup showed the material and slot cost alone.

| Choice | Observed result |
| --- | --- |
| Infuse the torch, then equip it | Four minerals remained. The same lit torch’s radius rose from 6 to 8. Continue preserved it. Extinguishing it switched its light off. A second Continue kept it in hand with 50 fuel, zero flame turns, and the enhancement still attached. |
| Infuse the dagger, then equip it | Four minerals remained. The same dagger had an enabled radius of 2. Continue preserved the dagger, the ordinary stowed torch and 496 drams. Unequipping the dagger returned its radius to zero. |
| Keep the mineral loose | The same pack menu still offered a 30-turn light at an adjacent square. Earlier Lampwell play verified the local harvest, the finite field light, and its effect on nearby terrain. [Lampwell playtest](../LampwellQuartzReach20261128/README.md) |

A traveler can put scarce quartz into the weapon they already carry for light, or spend it on more reach from a burning torch. Both choices cost the same. No separate warning or confirmation is needed. The lesson for other upgrades is to name any condition the target already imposes before the player pays.

[Original offer](before.png) · [Final torch offer](torch-offer.png) · [Final dagger offer](dagger-offer.png) · [Extinguished torch after Continue](extinguished.png) · [Equipped dagger after Continue](dagger-equipped.png)

The final private player showed nine selectable rows with the short hint, then spent one mineral on the original dagger and loaded that result through Continue. Earlier matched private runs exercised both equip branches with the identical gameplay code. The game received ordinary keyboard inputs. A read-only observer recorded light source state and radius. Ambient visibility distance and fuel burn over a long expedition were outside this comparison. Native controls include wickrush candles, preview-only selection, old-save contracts, and multi-line prices. No public app was built for this change.

Seven targeted baseline cases failed and the existing dagger description passed. All 496 final native cases passed, including the nine-row layout and the complete four-line price followed by its hint. Independent reviews checked the code, rendered choices, saved items and lighting state.
