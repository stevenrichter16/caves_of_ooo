# How much water is left? · December 15

## A traveler stopping in the Beating

Can I fill this flask and still leave a drink for later? The old menu showed the amount that would fit in a vessel. A small opening can hide a larger reserve. With no empty vessel, the drink offered no count. When it disappeared, the old description still said there was water.

A nearby traveler can now read the reserve before acting. C and Examine use the same quantity. An owned pool takes precedence over well stock even at zero. A structural fault or ice may block access without emptying a supply. Infinite wells get no invented count. The old default cistern description is recognized at display time. Authored replacements and stored text survive. No water, timing, refill or save rule changed.

## Two choices at the same source

An older private expedition reached the wayside cistern in Overworld.17.13.0. From the [previous walk](../BeatingFloor20261215/README.md) at (76,16), the traveler interacted northwest with cistern 15068 at (75,15). The pre-change walk drained the source and reproduced the stale description. These checks reused the same save at 2770, with no Parched stacks, 16/40 HP, an empty flask and a full flask of brine.

* **Drink here.** The menu went from three to two to one to empty. Three free drinks left the time and flasks unchanged. Both the drink and the draw disappeared. A fresh Continue showed an empty cistern.
* **Take the water.** Starting again at three, filling flask 9873 used one action. A scorpion hit for two while the clock advanced to 2780. The traveler had 14/40 HP. After Continue, the pack showed 3/12 water and 12/12 brine in separate flasks. The same cistern remained empty.
* **Return on an older save.** Continue from the already empty pre-change branch also reported no water. The description no longer promises a drink. No special conversion was required.

One choice let the traveler stay still without giving the scorpion a turn. The other put three units in the pack to take away. A count that merely tracked free space in the flask would hide that difference. Show what remains at the source separately from what fits in the destination.

## Checks and limits

Ten expected failures and 51 passing controls before the change. All 330 focused native cases passed. An added test initially expected a document in four cases where the game correctly withheld it. The final test expressly requires no document for those hidden or mismatched subjects. The family includes the well, cistern, drovers’ trough, grove seep, tank brocchinia and the two repair wells. Coverage includes exhausted pools with positive spare stock, inaccessible sources, invalid ownership, old and custom descriptions and viewer disclosure.

Independent source and recorded-play reviews completed. Private Apple silicon GameBootstrap player with ordinary controls. The live comparison covered the cistern only. It did not measure thirst relief, replenishment or later use of the bottled water. A separate traveler copy continued and resaved at 24337 with 11/43 HP, 32 carried entries, the same location, drams and checked effects. Four production save hashes matched. No public build or full regression in this check. Raw results and screenshots are in ~/coo-verification/runs/CisternReadout20261215.

[The covered cistern holds three units. Drink here or fill a flask.](01-full.png) · [After two drinks, only one unit remains for the flask.](02-last-drink.png) · [On a separate visit from the same save, the flask kept 3/12 water. The brine stayed separate.](03-bottled.png) · [After Continue, Examine says the cistern is empty.](04-dry.png)
