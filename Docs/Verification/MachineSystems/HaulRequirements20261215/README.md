# Can I open this, or haul it out of the way?

A chest and a stone coffer both look like boxes. The chest has storage. The stone coffer is a solid prop with a fixed lid. C and Examine used to leave a weaker traveler with no clue why Haul was missing. Now each shows the nearby load's weight and the Strength needed to move it. When the traveler can take hold, both predict the change in Speed. Once the traveler is hauling, they report the actual loss.

## On the walk through the ruins

* Reused the walk to a chest at (30,3) and the following 43 steps to a stone coffer at (73,7) in Overworld.9.16.0. The chest offered Open. The first attempt to walk west while hauling was interrupted by hostiles and left the coffer in place.
* Continued at (72,7), tick 13030. At Strength 16 the traveler could haul the 110 lb coffer with Speed falling from 100 to 56. On an isolated copy with only base Strength lowered by three, both readers said that Strength 14 was required and the traveler had 13. There was no Haul choice. Reading spent no turn. The exact threshold was exercised in native tests.
* In the stronger branch, Haul took hold for free. Moving south instead pulled coffer 118011 into (72,7). Let go restored Speed 100 without moving it again. A fresh Continue retained the coffer, the chest, the traveler at (72,8) and 19/40 HP at tick 13048. Hostiles and bleeding caused the injury.

## A short pull at Peat Works

The comparison starts at (61,8) in Overworld.17.7.0 at 3064. It uses the earlier earned locker with one supplied cargo sled. The six original items in locker 13286 include boots, a buckler and a filter hood. The locker formerly offered Throw, entered targeting and then refused even a one-cell throw. Noncarryable freight now omits it. Open and Haul remain.

| Choice | Haul weight | Strength required | Speed | Result |
| --- | --- | --- | --- | --- |
| Pull it directly | 64 lb | 8 | 95 to 70 | 14 ticks, arriving at 3078 |
| Fit the sled from the pack | 70 lb | 9 | 95 to 81 | 10 ticks to fit and 13 to move, arriving at 3087 |

Both menus quoted the same speeds before the choice. Cancelling left the clock, grip and sled untouched. Fitting costs a turn and adds six pounds. It can make a borderline load too heavy. The direct pull made more sense for this one square. The sled softened the movement penalty on the same step. We did not measure a long trip.

The initial direct comparison accidentally opened Pour by sending C twice. It was discarded and repeated from the identical start. Fitting the sled revealed another problem. The two objects shared one square. Even after choosing the locker from Everything here, the menu hid its weight. The corrected menu waits until a particular visible, nearby owner is selected before showing that owner's status. The pile and the picker stay neutral. The selected locker showed all 70 lb. After the pull and release, Continue kept both locker and sled at (61,8). Open still showed the same goods. The six item identities and quantities matched the starting save.

## Coverage and limits

The nine authored freight props are the fallen beam, stout barrel, salt-cured body, Gleaners timber pallet, stone coffer, abandoned field work rig, connected heavy frame, smith's anvil and millstone. The anvil needs Strength 18 for grip even though its weight alone would allow 15. Checks also covered the movable three-cell copper pipe, the locker, and the crate and basket configurations used in Sumphold and Morrowfast. Loaded storage counts contents where the existing rules opt in. A fixed-weight basket keeps its original behavior.

Four new tests initially failed. The first wider pass found an old test expecting a misleading second Haul action and a real preview error. The hauling floor is 20, but the traveler's Speed statistic has its own floor of 25. The preview now uses a copy of that stat. Review added hidden-owner and locked-cargo controls. The pile failure was reproduced in a native menu test before correction. The new preview grants no container access. This change does not alter handling costs, save fields, or the separate fuel display on piles.

All 957 focused Unity EditMode cases passed in 76.3 seconds on Apple M5. Independent design, source and recorded-gameplay reviews completed. Private Mac GameBootstrap at 1280 × 800, four build warnings. A copied traveler continued and resaved at 24337 with 11/43 HP, matching position, funds, 32 inventory entries and the checked equipment effects. The four production save and backup hashes matched. No public build, full regression or Intel run. Local logs, isolated comparisons and screenshots are in ~/coo-verification/runs/HaulRequirements20261215.

[The lid is fixed shut. Strength 13 falls one point short.](01-weak.png) · [At Strength 16 the coffer can move. Speed will fall from 100 to 56.](02-haul.png) · [The same locker moves at Speed 70 by hand or 81 with a sled.](03-sled.png) · [After Continue, selecting the locker shows the full 70 lb load.](04-continue.png)
