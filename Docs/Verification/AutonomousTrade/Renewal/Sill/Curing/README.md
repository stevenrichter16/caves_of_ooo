# Sill’s rabbit pen and meat curer

[Design notes](../../../../../DesignLab/TRADE-ROUTE-RENEWAL.md#r12--sills-rabbit-pen-and-drying-rack) · [Reedfrog pen](../README.md) · [Test results](tests.csv)

## Watch it in a new game

In seed 64, look for the second hedge enclosure just southeast of the reedfrogs. The curer wears purple. Leave the ground directly in front of the gate open. The yellow figure just to the right of the approach is the player. The gate and the hedges obstruct sight, so stepping to another side changes which rabbits you can see.

| The gate opens | The curer steps inside | The breeding pair remains |
| --- | --- | --- |
| [![The gate opens](open-detail.png)](open.png) | [![Three adult rabbits](before-detail.png)](before.png) | [![The middle rabbit has been taken](after-detail.png)](after.png) |

| The curer closes the gate | Strips hang over the worker | A smaller rabbit appears the following evening |
| --- | --- | --- |
| [![Walking back](closed-detail.png)](closed.png) | [![Meat on the rack](drying-detail.png)](drying.png) | [![The new kit](nursery-detail.png)](nursery.png) |

Open any image for the full game screen and message log. The [approach](approach.png) and [finished portion](finished.png) are also available.

These are Unity 6000.3.4f1 Play Mode frames from a private project and save location. The capture harness moved the observer between the pen and shop, advanced the clock between appointments and stepped ordinary turns for the walk. The NPCs, path, animals and inventory came from the running game. The player never directed the worker or supplied goods. In the [recorded sequence](play-mode.log), the curer left at tick 9,000, took the rabbit at 9,250, returned by 9,490, hung the meat at 10,400 and retrieved a dried serving at 11,500. The first birth occurred at 21,000. Times and pen locations can vary with travel, demand and local conditions.

## What the checks found

- **Healthy production.** The [32-world comparison](network.csv) includes 320 [pen observations](curing.csv). Over 130 days, all 31 staffed pens supplied 65 portions each. All 2,015 sales matched individual rabbits taken, raw portions gathered and portions dried. Seed 11 dispatched one opening shipment to Tally. Danger on the road to Wellmeet kept that market from opening. Sill had three rabbits and no curer there.
- **Recovery.** The [pen closure study](rabbit-closure.csv) withheld access for six days, saved, reloaded and reopened for twelve. Staffed pens sold zero during closure and six each afterward. The [separate route study](recovery.csv) interrupted each operating service in turn for 30 days. All 177 recovered their previous cadence of 15 uses over the last 30 days of each recovery window.
- **Why some shops stalled.** The counter used to count a reserved return meal as free stock. The curer needed a sale to pay for that meal. Excluding committed lots fixed one stall. In three other towns an idle carrier occupied the only usable path. Those carriers now make a short, scheduled walk to clear the aisle. Saving while a carrier is waiting preserves both workers' positions and responsibilities.
- **Danger.** In [another Play Mode observation](retreat.log), a soot gremlin frightened the worker away from the route. No meat appeared. The former return rule allowed only a single adjacent step. Two regression cases displace the worker five tiles before or after harvesting, reload, and require a walk back to the same step, one completed sale and a closed gate. In a [later live run](rejoined.log) the curer fled a soot gremlin while carrying the meat, reached (47, 0), waited, then walked back to (53, 6) at tick 9,590. The worker resumed step 27, reached home at 9,820 and [hung the portion on the rack](after-retreat.png).
- **Longer runs.** [Four seeds](three-years.csv) reached day 1,095 with 548 dried portions per worker and 547 completed downstream uses per ration route. This includes three cramped shop layouts. The last day ends with the next portion on sale and two breeding animals in the pen. Account balances, active services and previously observed shortages matched at all 180 checkpoints. Total drams stayed constant in every simulation.

## Automated coverage

The [test receipts](tests.csv) include 92 passing NUnitLite cases and 77 distinct passing Unity EditMode cases. Unity ran 75 cases, then ran 40 of those journey cases again alongside two new displacement cases. Both runners passed all 13 curing cases. The checks cover identity through save and load, a late transaction veto, an interrupted or substituted drying portion, a paid player delivery during the walk, breeder loss and return, an unstaffed pen and recovery on both legs of the trip.

For native EditMode, filter by `Curing;ReedfrogPen;JourneyBindingTests;JourneyOwnershipTests;JourneyCrossingTests;JourneyEnvironmentTests;JourneyTimeTests;LocalSupplyTests`. The Play Mode captures used a private copy with separate product and save identifiers. A duplicate color constant in unrelated, in-progress archway art was renamed in that copy alone for compilation.

## Reproduce the checks

The study runs the gameplay code in private .NET worlds using the recorded Unity address hashes. Each command prints the location of its journals. Replace the directory names below with those paths.

```sh
python3 -B Tools/TradeRouteStudy/network.py --benchmark --days 130 --jobs 6 --test-recovery
python3 -B Tools/TradeRouteStudy/network.py --benchmark --days 1095 --seeds 64,16,20,1729 --jobs 3
python3 -B Tools/TradeRouteStudy/network.py --release --method RabbitShortage --unity-addresses Docs/Verification/AutonomousTrade/34/editor-addresses.csv
control=Docs/Verification/AutonomousTrade/Renewal/Sill/Curing/opening-controls.csv
python3 -B Tools/TradeRouteStudy/verify_sill.py "$first_directory" --curing --control "$control"
python3 -B Tools/TradeRouteStudy/verify_sill.py "$second_directory" --curing --control "$control"
```

The healthy and recovery studies were recorded separately. The comparison maps owner IDs consistently and checks the older [benchmark](../../Benchmark/README.md) against every sampled account and route. Explicit changes are the removed opening stock for both keepers and the corresponding raw harvest counts. The meat harvest column includes every town. The Sill column counts this worker alone.

Four seeds started 500 drams above the historical archive. To isolate this difference, the [day-zero controls](opening-controls.csv) use the same working tree and the pre-pen trade sources and blueprint file from `6857721e3` in a private copy. Seeds 5, 9, 20 and 1729 already showed the difference before the rabbit work. Seed 64 was an unchanged control. Only starting totals use those controls. Every checkpoint still requires zero currency change.
