# Two tonic flasks at Sill’s Larder

Kesset Driftbent offered Elm two empty four-unit tonic flasks at nine drams apiece. Each purchase removed one row. Elm filled one at the village well, kept its mate empty, and returned to buy the first replacement pair. The shop supplied two more only after a second full interval. The last saved visit has six distinct flasks, four in Elm’s pack and two on Kesset’s shelf. [Opening offer](candidate/shelf.png) · [Final return](candidate/final-reopen.png)

## Same saved visit, two signed players

Both runs began from copies of Elm’s archived seed-84 save at tick 1450. Elm stood on (45,6), beside Kesset, with 50 drams and 40/40 HP. On `c72f4a2a6`, the ordinary Trade screen listed 12 goods including a liquid flask, one lamp oil and a water tonic. There were zero tonic flasks. The developer left the menu without purchasing. Saving showed no completed consignment. On `cfb9806a2`, the same interaction displayed 16 goods including two individual tonic-flask rows, three lamp oil and two daily specials. [Starting save](../../DL-025/region-journeys/harvest-replay/elm-sill/d712f418808244cf9d9006e7986fa4b7/) · [Baseline shelf](baseline/view-004.png) · [Candidate shelf](candidate/shelf.png) · [Signed builds and starting checksum](runtime.json)

## Sales, use and replenishment

| Game tick | Observed at the counter or well | Elm / Kesset drams |
| --- | --- | --- |
| 1450 | Opening pair 20345 and 20346, each empty. The two confirmations projected 41 drams and then 32. Both sales transferred one vessel apiece. | 50 / 200 → 41 / 209 → 32 / 218 |
| 1450, fresh Continue | Elm still had both original flasks. Reopening Trade showed none for sale. | 32 / 218 |
| 1570 | The well’s fill action put four water in 20345. Flask 20346 stayed empty. | 32 / 218 |
| 1750 | Elm returned to the shop and opened Trade exactly 300 ticks after the original lot. Both sale rows were absent. | 32 / 218 |
| 1760 | One ordinary wait later, Kesset offered two empty flasks, 20357 and 20358. Elm bought both for 18 drams. | 32 / 218 → 14 / 236 |
| 2060 | After thirty more ordinary waits, Elm opened the shop exactly 300 ticks after its first refill. All four purchased vessels remained in the pack. The shelf was empty of tonic flasks. | 14 / 236 |
| 2070, then fresh Continue | The next wait and shop opening produced 20367 and 20368. A full quit and Continue preserved both merchant IDs, all four purchased IDs and the four units of water in 20345. | 14 / 236 |

[First quote](candidate/quote-one.png) · [First payment](candidate/paid-one.png) · [Second quote](candidate/quote-two.png) · [Second payment](candidate/paid-two.png) · [Paid shelf after Continue](candidate/continued-shelf.png) · [Fill at the well](candidate/well-menu.png) · [Water drawn](candidate/filled-one.png)

[First boundary](candidate/boundary-shelf.png) · [First refill](candidate/first-refill.png) · [Four purchased flasks](candidate/second-cycle-paid.png) · [Second boundary](candidate/second-boundary.png) · [Second refill](candidate/second-refill.png)

## Replay and verification

The developer knew the shop, route and timing rule and used ordinary keyboard commands in a private signed Mac standalone. These paired visits measure the shop transaction and elapsed game time. Unfamiliar-player discovery remains untested. The program used a temporary copy of the same private save slot for each build. A separate read-only inspection of the native quicksaves recorded the IDs, owners, liquid volumes, purses and stock timestamps above. The daily specials stayed in generation zero throughout. [Baseline inputs](baseline/PLAYER.txt) · [Candidate inputs](candidate/PLAYER.txt) · [Saved receipts and checksums](saved-receipts.json)

Three candidate checkpoints can be copied individually into a disposable development profile. The first starts with the paid original vessels. The second starts with both purchases and one full vessel on the strict 300-tick boundary. The last starts with the four owned and two saleable flasks after a full Continue. [Paid pair](replay/paid/d712f418808244cf9d9006e7986fa4b7/) · [First boundary](replay/boundary/d712f418808244cf9d9006e7986fa4b7/) · [Final Continue](replay/final-continue/d712f418808244cf9d9006e7986fa4b7/)

The original managed provisioner fixture passed 2 of 51 cases. The corrected fixture passed all 60, including separate owners, the unit price, exact boundaries, filled and reserved goods, and rollback when the second fresh flask was invalid. Six managed consignment fixtures passed 294 of 294 selected cases. Two Unity trade UI cases require the native runner. [Original provisioner results](baseline.xml.gz) · [Corrected managed results](final-managed.xml.gz)
