# Wellmeet’s pale salt

In a new renewable world, look for the small drying pan on open sand near the counter that handles Tally’s barter. In seed 64 it is at **10,21** on the west side of Wellmeet. Watch at dusk after dried meat has arrived. The keeper in the straw hat walks out, works from the rim and carries the salt back to the exchange. The yellow-cloaked figure in these screenshots is the player.

## Watching the first harvest

[![Brine at dawn](brine-detail.png)](brine.png)
[![The keeper reaches the dry crust](ready-detail.png)](ready.png)
[![The keeper uses the scraper](scrape-detail.png)](scrape.png)
[![Returning to the counter](return-detail.png)](return.png)
[![The worker at the counter](exchange-detail.png)](exchange.png)

Each detail links to the full Unity Play Mode frame. The [full counter view](exchange.png) shows both events in the game log. These are actual game captures in Flat 16×24 mode. The isolated editor used a fresh world, moved the observer to Wellmeet and later into the shop, and advanced the clock between scenes. The normal game turn handler drove the walk. The observer never placed the worker, supplied a meal, or created a batch of salt.

| World tick | Observed in the [turn log](play-mode.log) |
| ---: | --- |
| 18,000 | The keeper sets off from the weighing table at 16,19. |
| 18,210 | The keeper has walked 19 steps around the tent and stands at 10,20. The crust is intact. |
| 18,220 | Scraping takes its own turn. The first measure enters the keeper’s pack. |
| 18,410 | The keeper finishes the return walk at 16,19. |
| 23,990 | The worker and trader are visible. No sale has completed. |
| 24,000 | The closing review at tick 23,999 has traded exactly one measure for one meal. |

## Checks that matter in play

- **Who supplied the salt?** An eight-day control in seed 64 sold four measures while the old keeper harvested zero. A new renewable keeper starts empty. The counter still holds the stock for the first exchange. A test follows the exact new item through saving at the rim, saving on the way home, delivery and the next porter’s return to Tally.
- **Can I interfere?** Yes. An empty flask can take the same brine the pan needs. Drawing the full charge two days running yields eight measures of brine, keeps the meal waiting and prevents both batches. A third charge supplies the first sale. Drinking wells are independent. Scraping the commercial crust is the keeper’s job. The test uses the ordinary inventory action for the flask.
- **What if the route is blocked?** A wall or the player standing on the work tile holds the keeper at the shop. A frozen or mixed pool cannot produce. A lost meal can cause an empty walk home. If the worker already has salt it stays in their pack until the original payment is available. A spare retail meal cannot replace it.
- **What stops a stockpile?** At most one crust can wait on the bed. The worker takes at most one measure per outstanding delivery and never starts a second trip with one in the pack. The natural seep charges at dawn only when the previous crust has been scraped. High sun consumes four measures per crust. The weather display does not set the drying rate.

## Evidence

The benchmark uses private .NET simulations of the game code with recorded Unity surface addresses. Native Unity tests and Play Mode captures are separate. The [network comparison](network.csv) covers 32 worlds through day 130. All 31 staffed pans supplied 65 measures apiece. The [pan journal](saltworks.csv) records the brine consumed, crusts left in place, units carried, sales and meals at 320 checkpoints. Seed 11’s dangerous approach left the exchange unstaffed, with one deposit and zero sales.

Each [pan closure](pan-closure.csv) blocked scraping for six days, saved and reloaded the closed world, then reopened it for twelve days. Each staffed counter held one actual delivery and made zero sales during closure. All 31 completed six exchanges each after reopening. Separate [road closures](recovery.csv) interrupted each of 177 operating services. Each regained 15 uses in its last 30 recovery days. The wider road closures ran before extracting the common gathering site class. The full 130-day network comparison ran again after extraction.

The verifier compares route decisions, account identities, quantities and money to the [historical benchmark](../Benchmark/README.md) with the [previous day-zero controls](../Sill/Curing/opening-controls.csv). It accounts for the extra seep appointment, the removal of the opening salt kit, and the old worker’s spare salt on odd days after day 100. The Sill changes remain part of the comparison. In healthy worlds the following balances must hold at every sample.

- Brine admitted equals liquid left plus four times the number of dried batches.
- Dried batches equal the number scraped plus zero or one uncollected crust.
- Measures scraped equal measures carried plus measures sold.
- Each sale consumes one delivered meal. No drams change hands for the barter.

## Three years across all 32 seeds

The [three-year comparison](three-years.csv) covers 1,440 [pan observations](three-years-saltworks.csv) over 35,040 simulated world-days. All 27 fully connected worlds sustained all six services. Five partial networks sustained three apiece. Total drams changed by zero in each world. All 31 staffed pans followed the same schedule.

| Day | Trades per staffed pan | Crusts dried | Crusts waiting | Brine consumed |
| ---: | ---: | ---: | ---: | ---: |
| 365 | 182 | 183 | 1 | 732 |
| 730 | 365 | 365 | 0 | 1,460 |
| 1,095 | 547 | 548 | 1 | 2,192 |

Across these 31 worlds, 16,957 meals paid for 16,957 measures of salt. Seed 11 used four measures of brine to form its single uncollected crust. Including that pan, the 32 worlds consumed 67,956 measures of brine. Sales did not slow after the old opening kit would have run out. The odd-day difference is the alternate-day delivery schedule.

**Why seed 17 differed from the old archive.** On days 365 and 1,095 Sill had four dried portions, one of which was an accepted supper awaiting use. The old shop counted that supper toward its three saleable portions. The curer now makes and sells one replacement, which moves five drams from the shop to the curer and two units of weight to the shop. The [control replay](counter-control.csv) uses the compiled build with the rabbit pen but before changing salt production. Across its 45 checkpoints it matches the new build on all route rows, curing records and non-salt accounts after mapping entity IDs. The verifier predicts the purchase from the old return ledger and checks both wallets, both spendable balances, shop weight, shelf count and meat harvested. A one-dram error deliberately introduced into an in-memory copy of that record failed verification.

## Regression tests

The [test ledger](tests.csv) lists the individual results. The Unity 6000.3.4f1 Edit Mode run passed 132 tests covering harvesting, wells, barter, pool drawing, terrain and wet tiles. After extracting the common gathering site class, five of these tests passed again in Unity, including Continue for all three worksites and a player drawing brine while the drinking wells retain their stock. The private gameplay runner passed 44 cases, including the 32-world shortage study. The suites overlap.

## Replay

Each command prints its own temporary output directory. Use those paths for the directory variables below.

```sh
python3 -B Tools/TradeRouteStudy/network.py --worksite-tests
python3 -B Tools/TradeRouteStudy/network.py --benchmark --days 130 --jobs 5 --test-recovery
python3 -B Tools/TradeRouteStudy/network.py --benchmark --days 1095 --jobs 6
python3 -B Tools/TradeRouteStudy/network.py --release --method SaltPanShortage --unity-addresses Docs/Verification/AutonomousTrade/34/editor-addresses.csv
control=Docs/Verification/AutonomousTrade/Renewal/Sill/Curing/opening-controls.csv
python3 -B Tools/TradeRouteStudy/verify_sill.py "$short" --curing --wellmeet --control "$control" --summary network.csv
python3 -B Tools/TradeRouteStudy/verify_sill.py "$long" --curing --wellmeet --control "$control" --summary three-years.csv
```

[Source of the focused tests](../../../../../Assets/Tests/EditMode/Gameplay/Economy/TradeFoundingTests.SaltPan.cs) · [Design and reuse](../../../../DesignLab/TRADE-ROUTE-RENEWAL.md#r13--wellmeets-salt-pan)
