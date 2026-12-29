# Autonomous trade in Caves of Ooo

**[Supplying pale salt in Marrowstye](Renewal/Marrowstye/Salt/README.md).** Follow a missed shipment, a player sale for 14 drams and the next shift at the pen. Includes a competing local merchant and a 32-world interruption study.

**[Marrowstye’s salting rack](Renewal/Marrowstye/README.md).** Follow a paid lot of pale salt from Tally through the provisioner’s trip to the pen and the sale of one preserved portion.

**[Wellmeet’s salt pan](Renewal/Wellmeet/README.md).** The pan worker walks to the brine bed for each replacement measure. The player can draw from that same brine supply. Includes Unity screenshots, closure tests and production counts.

**[Sill’s rabbit pen and drying rack](Renewal/Sill/Curing/README.md).** The meat curer supplies the dried meat that travels through Tally to pay for Wellmeet’s salt.

**[Sill’s reedfrog pen and Unity screenshots](Renewal/Sill/README.md).** New renewable worlds gather the first two oil gourds at the pen. The three-year and ten-year archives below predate this change.

**[Ten years across all 32 benchmark seeds](Renewal/Decade/README.md).** All 177 sustained services reached 1,825 outward uses each. The study includes both continuous and annual reload runs, 32 native Unity continuations and a separate recovery test for each operating service.

**[Three years across all 32 benchmark seeds](Renewal/Benchmark/README.md).** All 27 fully connected worlds sustained all six services. Each of the five partial networks sustained three. The study covers the 15 exceptions, matched runs with and without reloads, and controlled tests of the blocked approaches.

**Renewable trade follow-up · 20 December 2026.** [Current results and replay instructions](Renewal/README.md) cover ordinary new worlds, annual checkpoints, paid return freight, the two staffing surveys, integration tests and save compatibility. The original 84-iteration release report below remains the finite comparison. Its late plateau and entry behavior apply to that configuration.

**20 December 2026 · Six foot services enabled for ordinary new worlds. Performance remains experimental.** The implementation covers the [52 trade, 16 cargo and 16 Warden iterations](../../DesignLab/TRADE-ROUTE-ROADMAP.md). A qualification trial can end with a feature held back. See the decisions below before extending the network. Results come from working tree changes based on `c1435edc6` in a shared checkout.

**Final native verification passed 1,210 of 1,210 selected tests.** Unity 6000.3.4f1 ran three isolated EditMode batches of [1,142](Unity/final0.xml), [34](Unity/final1.xml) and [34](Unity/final2.xml) cases. Their names are disjoint and include all 1,159 original checks. This selection covers the new systems, affected gameplay and existing controls. It is a subset of the whole project. [Play Mode](Unity/play64.txt) used the main scene through Unity MCP with private saves and restored preferences. The editor finished outside Play Mode with a clean scene and no console errors after compilation.

## Play it

Try seed 64. At Sill, look at the provisioner and the departing porter. On the tested Unity layout, Nell travels north at the edge of Sill, crosses east through the next row of wilderness, and heads to Quillhold. In the adjacent chunk north of the player's starting area she was carrying [lamp oil east](Unity/oil64.png) and later [ink west](Unity/ink64.png). Stand beside a visible traveler and press **L** to inspect cargo and direction. Return to the counter for a dated receipt. Standing in the way can delay an actual traveler.

- **Hire a guard** from the visible Sill provisioner’s [action menu](Unity/guard64.png), when there is a suitable opening. Pay for one shift, join a funded proposal, or authorize capped repeats. A post sign can also offer relief work. See [Road Wardens](Wardens.md).
- **Run a stop** from an installed, stocked and accessible camp box. Choose **C → Offer roadside**. A hungry, injured or loaded traveler must actually have a use for the service, access, funds and time. See [roadside businesses and equipment](Roadside.md).
- **Improve external cargo** at an authorized work site. A camp bench supports a 12 lb freight box made from eight salvaged timber and four knotflax cord. Fit capacity frames or protective guards to eligible containers and supports. Fittings add weight. A strong box on a weaker sled still has to satisfy the sled limit. See [cargo](Cargo.md).
- **Leave the area.** Time on ordinary turns, rests and world travel advances the same booked work. Waiting in a menu does not make deliveries. News and reports travel too. Neither a distant death nor an unstaffed post becomes immediate player knowledge.

## What actually ran

The [seven-day Unity survey](Unity/census3.csv) includes every one of the 32 benchmark seeds and every service, including holds. The player stayed underground. Watches were allowed and each line was offered a 50-round opening budget. [The probe](../../../Tools/TradeRouteStudy/TradeNetworkStudy.cs) counts accepted outward deliveries, with returned salt counting for the barter line. The [native run](Unity/census3.xml) produced all 192 rows. Reading those rows gives the following totals.

| Service | Actual use | Seeds delivering | Deliveries | Completed home trips |
|---|---|---:|---:|---:|
| Sill → Quillhold | Lamp oil for the copy office, ink back for Sill records | 28 | 112 | 112 |
| Cinderhold → Gantry | Spikes for field case repairs | 32 | 128 | 128 |
| Sill → Gantry | Oil for torch refueling | 28 | 84 | 84 |
| Sill → Tally | Dried meat held for forwarding | 32 | 125 | 123 |
| Tally ↔ Wellmeet | Exchange that ration for salt, return it to Tally | 31 | 93 | 93 |
| Tally → Marrowstye | The same salt for paid preservation at Intake | 31 | 93 | 93 |
| **Total** | **182 of 192 service and world combinations** | | **635** | **633** |

All six delivered in 27 worlds. Four delivered in each of the other five, above the proposed minimum of three. Seven distinct towns participated across the network. Seeds 6, 16, 20 and 1729 held the two oil roads for danger. Seed 11 held Wellmeet for danger and lacked its dependent preservation leg. No seed was dropped. There were 542 accepted paid outward deliveries, 112 separate ink receipts and 93 paid barter returns. Two ration carriers still owed a trip home at the cutoff. The sum of physical creature purses and escrow changed by zero in every world. Individual accounts did change.

The runs use real generated endpoints and a bounded search through eligible terrain. Each direction needs a legal crossing under its own load. Different platforms can generate different intermediate ground. The default standalone runner's [counter comparison](34/CounterSpace.md) is separate. To repeat the private study using captured Unity surface inputs, run the following from the project root.

```sh
python3 -B Tools/TradeRouteStudy/network.py --unity-addresses Docs/Verification/AutonomousTrade/34/editor-addresses.csv --soak
```

The script builds in a private temporary folder. It runs worlds both with and without staffing, then compares full and compact history on seed 64. It does not open the editor or use a player's saves.

The final pair matched the native trade results for every seed and line. Twenty-seven worlds connected all seven settlements, four connected six, and one connected five. All 28 eligible opening watch desks booked three shifts each after the placement correction. Four worlds had no eligible Sill approach. The unstaffed control booked zero watches. The staffing comparison measures ordinary traffic. The separate encounter tests cover attacks, missed relief and interrupted service.

Use `python3 -B Tools/TradeRouteStudy/verify.py` to audit the recorded results, or add `--replay` followed by the folder the study printed. The [checker](../../../Tools/TradeRouteStudy/verify.py) tests the original 32 seeds, six lines, seven endpoints, order counts, downstream supply, money, history parity and native case coverage. It compares trade outcomes across staffing settings, excluding elapsed time and the number of guard bookings. The survey linked above preceded the final guard site correction. The [unattended](52/editor-inputs/absent.csv) and [staffed](52/editor-inputs/watches.csv) comparisons use Unity's 400 surface inputs. The in-game generator is unchanged by that replay.

## What the final review caught

- A late pickup must release a reservation. A timely pickup followed by a delay still owes delivery. Tests cover both directions after Continue, a death before collection, an expired barter offer and repeated refunds. [Late service tests](../../../Assets/Tests/EditMode/Gameplay/Economy/TradeFoundingTests.Late.cs) also verify that rolling back a cancellation leaves no completed sale in diagnostics.
- A displaced foot carrier can spend one checked move to regain the saved step. A nonplayer pedestrian occupying the route causes an initial 120-tick yield. Where authorized, the traveler may then spend up to four extra steps to reconnect within the next six on the same side of a crossing. An unsuccessful search waits 600 ticks before another search. Every direct step still retries. A player blocking a landing retains control. See [travel](Journey.md) and [the tests](../../../Assets/Tests/EditMode/Gameplay/Economy/FirstFreightCircuitTests.Detour.cs).
- Entering a town no longer tops up finite worker or customer purses. The regular merchant rules still apply to real merchants. The original control and [role checks](34/WorkPurses.md) distinguish both paths.
- A guard booked while on duty now plans from the prior job's agreed return. Departure still requires the guard to be there. The [interactive test](Unity/play64.txt) used a real menu choice, player escrow, a second save and offscreen check-in.
- Seed 17 exposed a gap between passable and safe ground. A soot gremlin could see a proposed post at (42, 2). The initial [combined run](Unity/releaseE.xml) passed 1,158 of 1,159 cases. The failed case remains in the suite. Site selection now checks the post, relief, exit and withdrawal corner. A private replay found the post at (40, 2) by the same approach. An unsafe area can still decline a desk.

## Implementation map

| Iterations | Where to inspect | Ownership and checks |
|---|---|---|
| 01–04 | [Generation history](PROGRESS.md), [survey](Survey.md) | Order-independent shop selection, eligibility, geometry, controls and permanent generation boundaries. |
| 05–10 | [Commerce record](PROGRESS.md), [finite purses](34/WorkPurses.md) | Seller stock, real buyer need, opening goods, price, consent, claim, escrow, settlement and use. |
| 11–16 | [Planning](Survey.md), [journeys](Journey.md), [time](TravelTime.md) | A bound worker owns visits and action costs. Crossing, active ownership, status and elapsed work share an itinerary. |
| 17–22 | [First circuit](PROGRESS.md), [live save and return](Unity/play64.txt) | Fixed towns, committed bends, fresh-world appointments, oil and ink funded separately, paid local production. |
| 23–28 | [Adaptation](PROGRESS.md), [recovery](Recovery.md) | Yield, reconnect, permitted detours, observations, care, loss, exact custody and paid search. |
| 29–34 | [Assembly](../../../Assets/Scripts/Gameplay/Economy/TradeFounding.Network.cs), [survey rows](Unity/census3.csv) | Independent appointments share real workers and inventory. Nell serves three staggered windows from Sill. Bram and Minn have separate work. |
| 35–40 | [Roadside](Roadside.md) | Optional paid visits, storage, treatment, box stock, access and local improvements. |
| 41–46 | [People and news](Journey.md) | Party travel, individual permission, witnessed reports, memory, local response and optional market work. |
| 47–50 | [Wear](../../../Assets/Scripts/Gameplay/World/Travel/RoadWearPart.cs), [repeat work tests](../../../Assets/Tests/EditMode/Gameplay/Economy/TradeFoundingTests.Longevity.cs) | Physical passage, verified shortcuts, fading evidence and a one-dram discount every fourth eligible preservation job with a reserve and maximum gap. |
| 51 | [Morrowfast trial](51/Morrowfast.md) | Held. The trial could spend its opening cord. It could not establish a recurring supply and a certified route. |
| 52 | [Costs](52/Costs.md), [compacted](52/editor-inputs/compact.csv) and [full](52/editor-inputs/full.csv) histories | Bounded closed receipts, cancellation counts, original obligations, replay protection and three-year comparison. |
| C01–C14 | [Equipment and custody](Cargo.md), [crossings](CargoCrossings.csv) | The box, frame, support, grip, authority, cargo and repair each retain their own identity. A paid move checks the whole assembly. |
| C15–C16 | [Comparison](Cargo.md), [local equipment market](Roadside.md) | Automatic intertown sled work stays off. Five pack trips took 450 ticks, five upgraded runs 590 and ten plain runs 1,150. Fittings, repairs and player hauling remain available. |
| W01–W11 | [Appointments and pay](Wardens.md) | Actual patrol area, fit, arrival, service time, shared grants, caps and refunds. |
| W12–W16 | [Encounters and joint trial](Wardens.md) | Local lawful response, offscreen encounters, renewal, relief and a bounded joint trial with fitted freight. Protection depends on physical attendance. |

## Operational limits

[GameBootstrap](../../../Assets/Scripts/Presentation/Bootstrap/GameBootstrap.cs) has independent new-world controls `EstablishTradeRoads` and `HireRoadWardens`. Continue restores existing state. Existing saves without roads are left alone. The ordinary build-choice menu defers new trade generation while a save can be continued. A new world still pays for generation before play. Scenario starts with a pending scenario skip enrollment.

Use [TradeOperations.SetEnabled](../../../Assets/Scripts/Gameplay/Economy/TradeOperations.cs) to stop or reopen a particular service. Cancel uncollected stock against its original escrow. An already loaded carrier still has to finish the paid delivery or enter recovery. A future return purchase can be declined. The world schedule can hold new departures while continuing outstanding work. Existing watches remain separate commitments. Keep save readers, cargo recovery and valid repairs available.

Developer-only `Diag.SetChannel("freight", true)` records order transitions after commit, service windows, barter, watch decisions and physical journey steps in the existing bounded diagnostics buffer. Disable it after inspection. Normal play reads local evidence. Do not expose the private trace through public messages.

**Resources eventually run out.** The [long test](52/editor-inputs/long.xml) kept the player away through days 6, 30, 100, 365, 730 and 1,095. At day 100 all six had completed 50 cycles. Both histories retained 27 zones and 17,360 drams. At day 365 there were 253 paid outward dispatches, 51 barter returns, 302 used paid units and two accepted units still unused. New work had stopped. Balances and saves stayed stable to year three. The paired raw sizes were 54,744,207 and 55,493,124 bytes. History compaction cannot replace missing clients, materials, cash or workers.

**The provisional performance goals were missed.** The [native matched measurements](Unity/nativecosts.csv) used seeds 64, 1 and 10 in an isolated batch editor with no graphics. All three had six active services. World setup to first turn took 10.49–11.78 s with trade, compared with 0.56–0.74 s off. One service took 4.14–6.16 s. Full runs took 3.42–3.57 s for a single seven-day advance. The 95th percentile of sampled ordinary turns was 4.06–5.07 ms. Raw captures were 54–59 MB before the game's gzip step. Save capture took 220–254 ms and reload took 1.73–2.08 s. Mono reported zero allocation counts in this probe. Use the [separate 45-process comparison](52/Costs.md) for managed allocation data. Concurrent jobs and the editor affect timings.

The largest remaining cost is the number of real zones retained. A future optimization should bind a smaller representation only where it preserves generated ownership, actors, hazards, exact inventory, calendar order, save compatibility and the transition back to the visible map. Keep these measurements as the control.
