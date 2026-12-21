# Supplying Marrowstye when salt runs short

The scribe can buy one measure of pale salt directly if the normal shipment misses its departure. One measure supplies one job. The provisioner must still walk to the pen, bring back a rabbit and work at the rack. A local merchant can make the delivery while you are away.

## How to try it

Use a new renewable world with a staffed salting rack. Seed 64 has one in Marrowstye’s supply wing. During normal service the scribe gets salt from Tally every two days. A quiet first day or a day between shipments is normal.

1. Look at the provisioner, rack or scribe after a missed shipment. The [rack notice](notice.png) names the buyer and the price. It disappears if another seller supplies the job.
2. Bring a free measure of pale salt. You can use a hand sieve on quarry sweepings. The same action also gives you two portions of silver sand.
3. Stand beside the scribe, press **C** and choose their direction. If you see the roadside starapple tree, choose **everything here** and [select the scribe](picker.png).
4. Choose **Deliver pale salt for the salting rack**. The [14 drams](payment.png) come from the scribe’s till. Ordinary retail stock stays separate from this purchase.
5. Step clear of the rack’s exit. The keeper visits the pen late in the day. If you missed the shift, the paid measure can wait for the next one.

[![The scribe offers to buy one measure for 14 drams](offer.png)](offer.png)

| At the pen | After the harvest | Back at the rack |
| --- | --- | --- |
| [![Keeper beside three rabbits](gate-detail.png)](gate.png) | [![The breeding pair remains](harvest-detail.png)](harvest.png) | [![Keeper rubbing salt into the meat](salting-detail.png)](salting.png) |

## What happened in Unity

These screenshots and the [Play Mode trace](play-mode.log) came from an isolated Unity 6000.3.4f1 project using the Flat 16×24 view. The harness paused the Tally–Wellmeet barter service before its first trip, positioned the player and supplied a sieve and a packet of quarry sweepings. The material action made the salt. The harness opened the rack menu, used the scribe’s world action through the target picker, advanced the clock between jobs and stepped ordinary turns through the walk. It restored the exchange after the first sale.

| Tick | Observed result |
| --- | --- |
| 17,000 | Tally had no surplus. The rack at (54,4) directed the player to Tessel Marn, scribe, at (55,5). |
| 17,020 | The player held salt 60715 and 50 drams. The scribe had 100 drams. |
| 17,030 | The player had 64 drams and the scribe 86. No rabbit had been taken. |
| 22,670–22,680 | The keeper reached the gate at (52,18) and took one rabbit. Raw meat 60723 entered the keeper’s pack. |
| 22,950 | The keeper was back at the rack with the same portion. The gate was closed. |
| 23,999 | The rack consumed measure 60715. One portion was sold, with zero carrier departures to Marrowstye. |
| 96,000 | Three regular deliveries followed the one local purchase. The keeper had taken four rabbits and sold four portions. |

## Disruptions and recovery

The [32-world study](counter-supply.csv) paused Wellmeet’s exchange. It put two measures in a single player stack in each staffed world and handed over one through the counter action. The player then left town. Each world reloaded before the next harvest. The study checked the exact split lot against the export record, then reopened the exchange for twelve days.

All **31 staffed worlds** kept one measure in the player’s pack and transferred 14 drams from the counter to the player. Each completed one local purchase, six resumed deliveries and seven preserved portions. Total money including escrow was unchanged. Seed 11 lacked the upstream contract and got no new job or inventory.

A separate seed-64 test sold one measure to an ordinary Marrowstye merchant at the usual retail price. The player left town. When Tally missed the shipment, the merchant walked to the scribe, received the 14 drams and the keeper used that same measure. To earn the premium yourself, bring the salt directly to the scribe during the shortage.

The [focused tests](../../../../../../Assets/Tests/EditMode/Gameplay/Economy/TradeFoundingTests.CounterBid.cs) also exercise competing sellers, a reserved measure, a replacement during a walk, a changed price, insufficient working cash and a rack removed during settlement. A merchant who loses the sale walks home with the original item. A blocked keeper waits until the player leaves the exit. An accepted lot missing from the inventory still occupies the order.

### Why the scribe checks the final buyer

In seed 64 the test interrupted the exchange for 18 days and gave the local merchant one real measure on each of days 1, 5, 9 and 13. This is test stock. The live trader must already have surplus to sell.

The first implementation checked the rack alone. Sill's curer paid for the first supper but could earn no more without selling another ration. Tally passed the next portion on to Sill and appeared ready for another purchase. The third and fourth portions eventually filled the other two shelves. After the exchange reopened, the carriers spent departure windows collecting finished food while the incoming salt waited. Charging for every trip and honoring the occupied shelves was correct. Financing more production against the same unsold food caused the slowdown.

| Seed 64 after 730 days | [Rack alone](before-outlet-check.csv) | [Full chain of orders](backlog.csv) |
| --- | ---: | ---: |
| Direct purchases | 4 | 2 |
| Drams paid to the local merchant | 56 | 28 |
| Salt freight departures after reopening | 178 | 356 |
| Portions sold by the provisioner | 182 | 358 |
| Change in total money | 0 | 0 |

In the [shorter comparison](outlet-comparison.csv), the slowdown first appeared with three purchases. The current rule follows the actual paid orders from Marrowstye through Tally to Sill. It also checks inbound freight. During the retest the merchant kept two unsold measures and Sill kept its unpaid supper. When normal trade resumed, the curer sold a ration and paid for the waiting food. The route made every scheduled departure after reopening, including after saves on days 18, 120 and 365. The number two is an outcome of this test. There is no two-sale limit.

## Healthy service and save compatibility

The [1,095-day run](three-years.csv) covered all 32 seeds and 1,440 observation points. The 31 staffed Marrowstye businesses each preserved 547 portions, totaling 16,957. The same 177 of 192 services sustained their prior cadence and all six ran in 27 worlds. No world gained or lost money. This healthy run tested the new receipt type before the final checks for unsold return stock. The interruption studies above exercise those checks.

The first comparison against the original archive detected 500 more drams at world creation in seeds 5, 9, 20 and 1729. Rebuilding the current workspace with these salt changes removed reproduced all four differences. The audit uses those independent [opening balances](openings.csv) and still checks every account, shipment and later money total. The [previous Marrowstye study](../three-years.csv) matches every other summary field.

A private seed-64 save made by the earlier rack prototype at day 130 loaded and continued through day 140. The scribe kept the previous job without a new bid. All [62 rows in nine journals](continue.csv) matched the previous run at those two checkpoints, excluding execution time. No player save was used.

The [test ledger](tests.csv) lists individual cases, including overlapping checks. The worksite regression ran 110 tests before the final outlet check. The final focused run included ten counter tests, the multi-seed interruption study and a separate replay of the two-year backlog. All ten counter tests passed in both .NET and Unity EditMode. The two-year replay reproduced the same ledger byte for byte.

## Checks against main

The historical journals and screenshots above came from a development workspace that also contained other town prototypes. Those prototypes are separate from this change. To check the Marrowstye code in isolation, we replayed the salt interruption with all 32 seeds on a clean checkout. Every column in the [original results](counter-supply.csv) matched apart from newly generated lot IDs. The [730-day journal](backlog.csv) matched byte for byte. A 130-day comparison in seeds 64, 18 and 11 verified 30 checkpoints. Each staffed keeper made 65 portions. Seed 11 had no contract. Total money stayed constant in all three worlds.

## Reproduction

Run these commands from the project root. The runner writes private worlds and prints each output directory. Save the last path as the shell variable `study` for the audit.

```sh
python3 -B Tools/TradeRouteStudy/network.py --worksite-tests
python3 -B Tools/TradeRouteStudy/network.py --release --method IntakeCounterSupply \
  --unity-addresses Docs/Verification/AutonomousTrade/34/editor-addresses.csv
python3 -B Tools/TradeRouteStudy/network.py --release --method IntakeOutletRecovery --seeds 64 \
  --unity-addresses Docs/Verification/AutonomousTrade/34/editor-addresses.csv
python3 -B Tools/TradeRouteStudy/network.py --benchmark --days 1095 --jobs 5
python3 -B Tools/TradeRouteStudy/verify_sill.py "$study" --curing --wellmeet --intake --summary "$study/summary.csv"
```

In Unity, run EditMode tests matching `IntakeBid`. The [design notes](../../../../../DesignLab/TRADE-ROUTE-RENEWAL.md#reusing-the-purchase-rule) describe how to opt another business into direct purchases. Existing saves retain the jobs and equipment that were present when saved.
