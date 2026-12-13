# An earned seamleaf harvest can be sold, drunk or thrown

The western allotment outside Morrowfast already grows a crop with three practical uses. Its ripe seamleaf plant gave this traveler two sprigs and one seed. Sella Kettle at the Second Bowl bought one sprig for two drams or sold an empty tonic flask for eight. The first option left cash in hand. The second let the traveler keep making medicine while there were sprigs to bottle.

## What the same harvest bought

| Choice | What happened in the Mac player |
| --- | --- |
| Sell a sprig | Sella paid two drams for one of the two sprigs. Continue kept the sold unit on her shelf, one sprig and the seed in the pack, and purses of 52 and 198 drams. |
| Brew and drink | The traveler bought Sella’s flask, went to Crafting → Brew and bottled one sprig without a still. After a dirt gnome and a sky-sari injured the traveler in Wellmeet, the traveler retreated to Morrowfast at 6/40 HP. Drinking raised HP to 12 in one action. Waiting from the same safe checkpoint left HP at 6. Continue kept all 42 drams and an empty four-unit tonic flask. The remaining sprig filled the returned flask, and another Continue kept the second tonic and the seed. |
| Throw the brewed dose | In a separate branch the traveler saw a soot gremlin hit Vellin Sedgefold in Sill. His arcanist’s bedside menu showed 17/20 HP. The traveler threw the original mending tonic toward his square. The dose splashed three targets and the log named one healed patient. After Continue, Vellin had 20/20 HP. The traveler had one sprig and the seed left, with no loose flask. |

The first purchase used flask 9249. Brewing made tonic 9283 and saved its bottle type. Drinking returned empty tonic flask 14713. Reusing it made tonic 14714. Throwing was tested from the branch that still had 9283. Two ordinary healing tonics from the starting pack stayed in their original stack throughout. All inputs, movement, shopping, brewing and use on these branches came through ordinary game controls in a private Apple M5 Mac player.

The original inventory description told the player the dose healed 2d4 and could be thrown. It left out the difference that mattered when choosing between those uses. Examine now names the empty vessel drinking will return and explains the cost of throwing. It gets the name from the saved vessel type without creating an item. A coating still explains its forge use. Prepared food and topical treatments retain their own instructions.

[Harvest](harvest.png) · [Sella’s price](sale.png) · [Tonic description](tonic.png) · [Vellin after Continue](patient.png) · [Saved observations](observations.json)

## Where the evidence ends

The first crop was already ripe on arrival. Planting a new seamleaf crop, earning the original seeds, operating an alchemy still and supplying a newly invented customer were outside this trial. The safe branch matters. Drinking while still in reach of the sky-sari ended in death. Its subsequent Continue loaded the earlier save with the dose still in the pack. That failed branch contributed no healing or vessel-persistence evidence.

The existing splash already lets a traveler help an ordinary bystander. Giving a sealed dose to a willing patient through a conversation or first-aid action is a separate interaction. This trial supports explaining the cost of an existing choice before adding a bespoke buyer or another recipe.

## Verification

The design question was whether someone arriving with a pair of fresh sprigs would have a reason to keep one after learning Sella's price. The test compared a counter sale with buying a reusable flask, and then compared drinking with throwing. If the second sprig could not refill the returned flask, the eight-dram purchase would have been less useful than the description suggested.

The final old-code run reproduced eight missing or misleading bottle descriptions across 19 native reader cases. The updated reader passed all 125 selected reader, crop, brewing and throwing cases. That total includes all 78 crop and delivery cases from the earlier selection. An independent source review checked the delivery and throw rules, and a separate gameplay review checked the actual sales, health changes, returned vessel and saved outcomes.

On the final private build, Examine displayed the 2d4 healing and both bottle outcomes together on the first page. A separate replay from 6/40 HP rolled three healing and returned flask 14712. A fresh Continue at tick 2400 retained 9/40 HP, the flask, one sprig and 42 drams.
