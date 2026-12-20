# Sill’s reedfrog pen

[Design and integration notes](../../../../DesignLab/TRADE-ROUTE-RENEWAL.md#r11--sills-reedfrog-pen) · [Earlier three-year reference](../Benchmark/README.md) · [Comparison script](../../../../../Tools/TradeRouteStudy/verify_sill.py)

See also [the rabbit pen, meat curer and drying rack](Curing/README.md) for the following iteration.

## Watch the keeper

Start a **new game** with seed 64. In Sill, look east of the provisioner's shop around dusk. Stand beside the gate approach, leaving space for the worker to walk through. The player is yellow. The strainer wears teal. The lower frog goes out of sight behind the closed gate.

| The worker approaches | The gate opens | The keeper gathers oil |
| --- | --- | --- |
| [![Walking to the pen](approach-detail.png)](approach.png) | [![Gate open](open-detail.png)](open.png) | [![Gourd in hand](gather-detail.png)](gather.png) |

| Reaching for a frog | Closing the gate | Returning to work |
| --- | --- | --- |
| [![Gathering](reach-detail.png)](reach.png) | [![Leaving the pen](closed-detail.png)](closed.png) | [![At the press](press-detail.png)](press.png) |

Click a detail for the complete 1920 × 1080 frame. These are Unity 6000.3.4f1 Play Mode captures with the game's flat 16 × 24 art, taken in an isolated project and save location. The harness advanced the clock to the shift, placed the player at (48, 4), stepped ordinary game turns, then moved the observer to (44, 6) after the worker returned. The worker, gate, stock and production order were controlled by the game throughout.

The [captured travel trace](play-mode.log) starts in the player's original zone. The work itself is in Sill, Overworld.10.10.0.

| Tick | Observed event |
| --- | --- |
| 6,000 | The strainer leaves the press at (45, 5) with zero oil. |
| 6,160 | The worker opens the gate while standing at (48, 5). |
| 6,170 | The worker stands on the threshold at (49, 5). No oil has been credited. |
| 6,180 | The harvest commits two measures. |
| 6,200 | The worker has stepped back outside and closed the gate. |
| 6,350 | The worker is back at the press. |
| 11,999 | The shop buys one batch. The worker's two raw gourds are gone. The [next frame](press.png) shows the transaction in the log. |

## What changed during testing

The first placement pass treated every person at a shop exit as a permanent wall. Seeds 12, 17 and 224401440 exposed the problem. Site selection can now anticipate departing carriers. Real travel still checks the occupied cells.

A different failure appeared after interrupting the harvest. A porter waiting for lamp oil could block the strainer's only cardinal exit indefinitely. A local gatherer can now take a checked diagonal step around a cooperating porter when the neighboring floor is safe. Neither participant is teleported. A wall or player on the actual approach still stops departure. The regression tests also save on the open threshold, save after collection, check item identities at the press, and remove one or both frogs.

## Simulation results

- In the [32-world run](network.csv), the 28 operating workshops gathered 260 measures each and produced 130 batches each in 130 days. The same four worlds as the earlier benchmark, seeds 6, 16, 20 and 1729, could not establish safe oil services. All four still had a gated pen and two frogs. No substitute worker, oil or income appeared.
- The [interruption journal](recovery.csv) records 177 closures. For each active route, turn off departures for 30 days, reload at day 10, reopen, allow 20 days for recovery, reload and measure another 30 days. Every service that had been operating before the shock regained 15 uses over that last interval. The shocks run consecutively in the same world.
- The [three-year run](three-years.csv) covers seed 64 and all three tricky shop layouts. Each workshop made 1,095 batches from 2,190 measures. All six lines in each world matched their earlier activity through the odd-day cutoff. The account and routing comparisons passed at 180 checkpoints. Currency change was zero in both runs.
- In the [separate pen-closure study](pen-closure.csv), all 32 pens retained two animals. After six days without collection, a save and reload, and twelve days of restored access, the 28 keepers had each gathered 24 measures and made 12 batches. Unstaffed pens produced zero. No money was created or destroyed. The game did not pay back missed harvests.

## Automated tests

The [test receipts](tests.csv) list 60 passing Unity EditMode cases and 27 passing NUnitLite cases. Both runners include the same 11 pen cases. Native coverage also includes the journey, crossing, calendar, time, environment and workshop tests. The broader .NET cases include the 200-day observer comparison, disrupted customer orders, payment, kitchen operation, paused trade, an empty outbound trip, and the pre-existing finite controls.

For the isolated Unity EditMode batch, select these test filters.

```text
ReedfrogPen;JourneyBindingTests;JourneyOwnershipTests;JourneyCrossingTests;JourneyEnvironmentTests;JourneyTimeTests;LocalSupplyTests
```

## Reproduce the runs

These commands describe the frog-only revision `424a0f269`. The [current instructions](Curing/README.md#reproduce-the-checks) verify both pens.

From the repository root, run the following commands. Each network run prints its own temporary directory. Substitute those paths in the two comparisons.

```sh
python3 -B Tools/TradeRouteStudy/network.py --benchmark --days 130 --jobs 6 --test-recovery
python3 -B Tools/TradeRouteStudy/verify_sill.py <first-directory>
python3 -B Tools/TradeRouteStudy/network.py --benchmark --days 1095 --seeds 64,12,17,224401440 --jobs 2
python3 -B Tools/TradeRouteStudy/verify_sill.py <second-directory>
python3 -B Tools/TradeRouteStudy/network.py --method ReedfrogShortage --unity-addresses Docs/Verification/AutonomousTrade/34/editor-addresses.csv
```

The .NET runner uses the recorded Unity surface address hashes. The comparison maps changed entity numbers consistently across all owners and checkpoints. It checks all posted routes and account fields against the pre-pen archive, adjusting the oil worker's carried mass for the missing opening stock. It independently requires two raw measures per batch from day one, unchanged currency, and the same world counters apart from raw harvest and timings. The earlier ten-year journals describe the previous supply model.
