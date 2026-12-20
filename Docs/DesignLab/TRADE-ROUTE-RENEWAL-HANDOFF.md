# Next agent handoff · Keep trade running after the opening supplies run out

**Project** Caves of Ooo · **Priority** First follow-up to the 84-iteration trade roadmap · **20 December 2026**

## Assignment

Implement and verify sustained autonomous trade on the **existing six services**. The player should be able to spend years underground and return to merchants still working, carriers moving real goods and customers paying for useful work. A genuine shortage, unsafe road or missing worker should still interrupt trade. Once the cause clears, eligible work should resume without player intervention.

**Start with a diagnostic run.** Identify the first missed purchase, production batch and customer job on each line, including the exact condition that failed. Then implement one complete economic loop at a time. Keep the existing 50-round setup as a finite comparison. Raising that number would only move the cutoff.

This is a handoff for new work. No renewal code has been implemented or tested in this investigation. The [existing handoff](TRADE-ROUTE-HANDOFF.md) covers the broader project. Follow the [composition principles](../SYSTEMS-DESIGN-PRINCIPLES.md) and [trade composition guide](TRADE-ROUTE-COMPOSITION.md). Preserve unrelated edits and untracked files in the shared checkout.

**Workspace check.** The two handoffs were published separately from the six-service implementation. Several links below point into that working copy. Before running the baseline, check for `Assets/Scripts/Gameplay/Economy/TradeFounding.Network.cs`, `Tools/TradeRouteStudy/network.py` and `Docs/Verification/AutonomousTrade/52/editor-inputs/`. If absent, use the original trade workspace or a checkout containing that work. The figures below describe that implementation.

## How much of the economy to simulate

**Abstract ordinary local activity. Simulate the people, objects and consequences the player can affect.** A player following a porter should see the same cargo arrive that left the shop. A player spending a year underground should find a working road, or a credible reason why traffic stopped. Neither experience requires a daily routine for every household.

| Activity | What the simulation owns |
|---|---|
| Routine local gathering | A suitable source, limited yield per work period, available labor, safe access and storage. The individual hunting or gathering trip can be abstracted. |
| Workshops and shops | Physical ingredients and outputs, eligible workers, working equipment, capacity, prices and spendable money. Use the existing recipes and inventory rules. |
| Local consumption | A selected business or settlement can represent many customers. Charge real stock against operating time, completed work or a measured consumption rate. |
| Local income | A finite business or settlement fund can pay for authorized work and purchases. Keep individual wallets, receipts and obligations. |
| Intertown trade | Preserve actual routes, carriers, elapsed travel, capacity, cargo protection, handoffs and payment. Keep hazards, theft, injury, delays, Road Warden shifts and roadside services consequential. |
| Player activity | Honor supplies sold by the player, property, reservations, contracts and changes to equipment or access. Keep player-run businesses interactive. Persist the consequences when the player leaves. |

Leave household budgets, individual meals for every resident, general taxation, inflation, global price balancing and complete extraction chains outside this assignment. Schedule work only for participating sites and actors. Avoid ticking every resident or loading wilderness zones to calculate local yields.

### Worked example at Sill

```text
Eligible wetland work     →  2 physical FrogOil  →  oil press and worker
                                                          ↓
Quillhold lamp session    ←  actual delivery     ←  1 physical LampOil
          ↓
Recorded consumption and payment allow the next eligible order
```

The wetland is a proposed source to validate against the world. One successful work period could supply the two gourds used by the existing recipe. The source owns the yield limit. Both oil roads draw from the same stock. Check the combined demand before tuning the rate. If a player supplies the missing inputs, count them before authorizing another harvest. If a physical gathering site already represents that yield, both paths must draw from one allowance.

An unsafe source stops new harvesting. A broken press stops processing. Existing oil can still ship while it lasts. A blocked road leaves the goods with their current owner. As storage fills, work slows or stops. When access returns, resume on the next eligible appointment without awarding production for blocked days.

### What creates the next need

| Need | Evidence for another order |
|---|---|
| Lighting and records | Operating lamps consume fuel. Completed administrative or commercial work consumes ink. |
| Food and preservation | A bounded local meal rate consumes actual rations. A new preservation batch requires raw meat, available salt and room for the output. |
| Repairs and refueling | Equipment use creates wear or empty fuel capacity. A different eligible customer may also bring a genuine job. |
| Road security | Traffic and known threats may inform a watch proposal. Existing consent, budgets, calendars and grant limits still govern hiring. |

Count outstanding requests, reserved cargo and unused deliveries before ordering again. A missed meal or closed business must not accumulate years of orders. Keep recovery possible when a workshop needs an input to start its first job.

### Local operating funds

Start with existing purses and paid exchanges. Where several local activities need a shared payer, give the fund a named owner, a finite allocation from an identified balance, authorized purposes and a spending limit. For example, a local business can buy a meal from the Intake provisioner for a working crew. The purchase transfers drams to the provisioner, consumes a real ration and creates room for another batch. Record who funds the next purchase through local sales or agreed fees.

Check the balance of each town as well as each actor. Moving money between Gantry residents alone cannot replace the drams Gantry pays to suppliers elsewhere. Test a sale or paid service to visitors, or a return shipment with a real buyer. Keep the closed run free of external income. If future design introduces trade with an unmodeled economy, cap and record both inflows and outflows separately and measure their net effect. Never cover a shortfall by resetting a wallet.

## What the previous run established

Seed 64, player underground, watches enabled, Unity surface inputs replayed in the isolated C# runner. All six services completed 50 cycles apiece by day 100. A few additional orders went through. **The exact stopping day and the first cause per service remain unmeasured.**

| End of day | Paid outward dispatches | Ink received and used on return | Salt returns | Paid units used | Drams including escrow |
|---|---:|---:|---:|---:|---:|
| 30 | 75 | 15 | 15 | 90 | 17,360 |
| 100 | 250 | 50 | 50 | 300 | 17,360 |
| 365 | 253 | 51 | 51 | 302 | 17,360 |
| 730 and 1,095 | 253 | 51 | 51 | 302 | 17,360 |

Five outward services settle in drams. The sixth barters rations for salt. The ink return is a second paid order on the Quillhold trip. Two accepted paid units remained unused at the plateau. The 27 cached zones stayed constant. A zero count of traveling workers at a checkpoint also occurs on healthy days between trips. Measure **changes in completed work per service**.

Sources include the [release findings](../Verification/AutonomousTrade/README.md), [compact history](../Verification/AutonomousTrade/52/editor-inputs/compact.csv), [full history](../Verification/AutonomousTrade/52/editor-inputs/full.csv) and [test report](../Verification/AutonomousTrade/52/editor-inputs/long.xml). Use this pair for comparison. Earlier runs used different inputs and starting balances.

## Reproduce before changing behavior

Run from the repository root. The command prints a private working directory containing the results.

```sh
python3 -B Tools/TradeRouteStudy/network.py --seeds 64 --soak \
  --unity-addresses Docs/Verification/AutonomousTrade/34/editor-addresses.csv
```

[network.py](../../Tools/TradeRouteStudy/network.py) runs the short surveys with and without watches. Its [Endurance test](../../Tools/TradeRouteStudy/TradeEndurance.cs) separately fixes seed 64, 50 rounds and watches on, even if the survey flags change. It **asserts eventual inactivity**. Keep that control and add a separate renewal fixture and runner selection. Register new test sources in the runner's explicit source list. Keep the archived evidence intact.

Use [Open and Reload](../../Assets/Tests/EditMode/Gameplay/Economy/TradeFoundingTests.cs) and [Report and Money](../../Assets/Tests/EditMode/Gameplay/Economy/TradeFoundingTests.Network.cs). Advance the real clock. Sample each two-day window from day 90 through at least day 120, then through the last change. Record the first refusal and the first persistent refusal separately. Capture local failures as well as `TradeServicePart.Hold`. A shop showing no demand may already have an unusable delivery.

For each window log service, direction, merchant and worker IDs, departure, acceptance, use, homecoming, current lot, stock and retained units, input counts, customer tickets and completions, next due tick, wallet, spendable balance, escrow and reason for delay. Reconcile live receipts with archived counts. Retain failed rows. Use test-only observations so diagnostics disclose no distant events to the player.

## Where the economy stops

[GameBootstrap.cs](../../Assets/Scripts/Presentation/Bootstrap/GameBootstrap.cs) calls [TradeFounding.Enroll](../../Assets/Scripts/Gameplay/Economy/TradeFounding.Network.cs) for ordinary new worlds with `rounds: 50`. This sets initial resources and some job limits. There is no universal day-100 shutdown. The following files live in [Gameplay/Economy](../../Assets/Scripts/Gameplay/Economy).

| Service | What must continue | First files to inspect |
|---|---|---|
| Sill → Quillhold → Sill | Two frog oil per lamp oil. Two sootroot pulp and one pitchpod resin per ink. Workers buy lamp time and records after production. Sill also supplies Gantry. | `TradeFounding.cs`, `LocalRecipe.cs`, `LocalSupplyPart.cs`, `CounterSchedulePart.cs` |
| Cinderhold → Gantry | One recovered iron blank and a retained hammer at a working anvil. Each repair requires an eligible customer case. | `TradeFounding.Gantry.cs`, `FieldEquipmentOrderPart.cs` |
| Sill → Gantry | The same equipment buyer pays for actual torch capacity. Each equipment line closes its own target and sets its appointment to −1 after the final ticket. | `EquipmentAppointmentPart` in `FieldEquipmentOrderPart.cs`, `PaidCounterWorkPart.cs` |
| Sill → Tally | A local curer sells a physical ration for 5 drams. Tally forwards the delivered lot. Preserve the player's existing supply opportunity. | `TradeFounding.Markets.cs`, `MarketSupplyPart.cs`, `MarketRequestPart.cs` |
| Tally → Wellmeet → Tally | Exchange that ration for salt. The pan worker consumes the received meal when supplying the next salt. Tally pays the carrier. | `TradeFounding.South.cs`, `BarterCircuitPart.cs`, `ForwardStockPart*.cs` |
| Tally → Marrowstye Intake | A customer supplies raw meat and pays to preserve it with the delivered salt. The dried meat stays in their inventory. Account for tickets, cash, raw meat and a real use for the output. | `PreservationPart.cs`, `RepeatCustomerPart.cs`, `ShopSupplyPart.cs` |

### Follow the money

The total stayed constant while purchasing power moved. Here is a **calculation to verify against actual receipts** for one steady two-day round with all six services, both Sill exports of oil, the same Sill counter selling rations, full fees and no incidental spending. Opening inventory and discounts can change the observed timing and amounts.

| Actor | Expected change in drams | Explanation |
|---|---:|---|
| Gantry equipment buyer | −32 | 12 for a repair and 20 for fuel. The exchange spends both fees on landed goods. |
| Intake customer | −14 | Preservation costs 14 before repeat discounts. The counter owes 14 landed. |
| Sill counter | −3 | Oil sales cover production. Records earn 17 against 22 for delivered ink. Rations earn 7 against 5 paid to the curer. |
| Quillhold counter | −1 | Ink earns 20 against 12 for production. Lamp work earns 11 against 20 for delivered oil. |
| Tally counter | +1 | Salt earns 12 against 9 for rations and 2 for the barter trip. |
| Local producers and curer | +35 | Oil worker retains 19 after buying records, ink worker 1 after lighting, smith 10 and curer 5. |
| Carriers | +14 | Five paid outward legs, one ink return and the barter circuit each earn 2. |

The sum is zero. **Replacing ingredients alone still leaves four recurring deficits.** Test a funded way back from each surplus. For example, have earners purchase supplies they actually consume or commission equipment services from the people who need income. Where the payer and seller live in different towns, price and book a real return load or arrange a visit. Include the extra wage and carrying capacity in the calculation. Prove the exchange can start with available cash even when the next outward order is held.

## Recommended implementation sequence

These are proposed slices. Keep each independently testable and record its evidence before widening the rollout.

1. **Trace the first stalls.** Add the per-window report above. Repeat with a small opening allotment for fast tests. Show which constraints occur first and which emerge only after another is relieved. Check actual buyer and worker balances against the calculation.
2. **Prove one renewable input.** Start with the [Sill example](#worked-example-at-sill). Resolve routine gathering at a scheduled local work period. Check source rights, conditions, labor and capacity before committing physical inputs through inventory transactions. Exercise failed work, recovery and a full pack. Reuse [gathering claims](../../Assets/Scripts/Gameplay/World/LocalGatheringClaims.cs) and [harvest mechanics](../../Assets/Scripts/Gameplay/Farming/FieldHarvestService.cs) where applicable. Verify suitable sources before adding any. Give salvage an actual material origin.
3. **Close the oil and ink loop.** Supply both recipes. Add earned spending through useful goods or services. Reconcile both merchants, producers, porter and any [local operating funds](#local-operating-funds) over repeated cycles. Use the isolated circuit's actual quote, which can differ from the network ink price of 20. Confirm the circuit outlives its opening inputs with stable spendable balances.
4. **Restore Gantry demand.** Tie a new order to real equipment use, fuel consumption, wear or another authorized customer. Reopen the matching target, ticket and appointment together, once. Preserve repaired cases and their contents. Never break a case on a timer. Fund the customer through paid work or sales. Verify spike and oil competition for one purse and shared Sill supply.
5. **Close the southern chain.** Supply the curer, salt pans and raw meat through eligible work. Sell or consume the preserved output, pay the appropriate owner and renew only earned requests. Track the exact ration, barter meal, returned salt and finished batch. Include the repeat discount and check the Intake counter's reserve. Wellmeet remains barter-only.
6. **Integrate and measure.** Enable the tested composition in ordinary new games. Save source state, next eligible tick, job identity and outstanding obligations. For existing worlds, test a one-time, idempotent attachment to eligible saved actors, including an already exhausted world. Preserve opted-out services and in-flight orders. If safe migration cannot be established, retain the old behavior for those saves and document that limit. Never rerun founding on Continue.

### Component boundaries

Use these proposed names to discuss responsibilities. Check for existing owners first and add only missing capabilities. A workshop, camp or village should be able to use a single capability without enrolling in a road.

| Proposed capability | Responsibility and existing integration |
|---|---|
| `ResourceSourcePart` | Describe the local resource, site, access rights and conditions that permit work. |
| `HarvestCapacityPart` | Own the shared yield limit, last committed harvest and next eligible period. |
| `LocalIndustryPart` | Connect a worker, facility and input order to existing production such as `LocalSupplyPart` and `LocalRecipe`. |
| `ConsumptionPart` | Debit eligible stock or fuel once for actual use and report the amount consumed. |
| `RecurringNeedPart` | Translate use or a new customer job into bounded unmet demand. Consult `ShopSupplyPart` and existing appointments before opening a request. |
| `OperatingFundPart` | Authorize a limited spend from an identified purse. Reuse grants and escrow where possible. |
| `IncomeSourcePart` | Identify a payer, terms and evidence of work or sale. Settle through the existing payment transaction exactly once. |

```text
Local source + authorized worker  →  physical inputs  →  existing recipe
                                                            ↓
Earned purchase  ←  useful output  ←  paid local job  ←  delivered lot
       ↓                                    ↑
Income for the seller              fresh need + spendable funds
```

Keep source availability, labor scheduling, consumption, demand and payment separate. Connect them through committed receipts. Founding selects participants and terms. Individual parts should work with another town or product without checking a road ID. Use `IWorldAppointment` and the existing worker calendar for unattended work. [SettlementMealPatronPart](../../Assets/Scripts/Gameplay/Economy/SettlementMealPatronPart.cs) illustrates local consumption but only acts in loaded settlements. A player visit cannot be required for renewal.

Use `BusinessAction.Try`, `InventoryTransaction`, inventory snapshots, claims, precommit validation and deferred transfers. Check `WorkEscrowPart.Spendable` for purchases and `RetailBalance` for reconciliation. Protect reserved lots, player property, work grants and Warden pay. Avoid recurring purse floors, free counter stock, remote inventory moves and repeated opening grants. Apply backpressure when storage is full or a previous delivery remains unused. Keep appointments and receipt history bounded.

## Acceptance and handback

- **Sustained work.** On healthy seed 64, preserve the first 50 cycles per service in 100 days. Demonstrate new completed cycles and downstream uses on every service in each subsequent 30-day window through day 1,095. Report actual cadence against the two-day timetable, including ink use and barter returns. Explain missed windows. Check for steadily declining balances, stockpiles or unpaid obligations that merely defer failure.
- **Conservation.** In a closed run, reconcile purses, funds and committed escrow to the opening total at every checkpoint. Count each dram once. `Money()` already includes committed escrow on creature purses. Extend it for any separately held balances and exclude spending permissions backed by money already counted. Attribute every new input to its source and every payout to a payer. Test insufficient cash, a missing tool, a dead or booked worker, reserved goods, full storage, an unavailable source and a failed commit. No charge, duplicate output or earned ticket on rollback.
- **Local activity.** Compare the same quiet work period while the player is present and away. Verify that entering, leaving or reloading cannot award a second yield. Test a player supply sale, shared source exhaustion, a closed workshop and a long time skip. Inspect actual stock and outstanding orders. A quiet period should cost work proportional to scheduled activity without generating extra travel zones.
- **Disruption and recovery.** Pause a single service through `TradeOperations.SetEnabled`, then test `JourneySchedulePart.StopNewDepartures`. Respect existing cargo and paid work. Block a road, restore it and observe recovery without a burst of missed orders. Repeat the short seed census with watches on and off. Include unsafe approaches such as seeds 6 and 11. Keep legitimate holds visible.
- **Persistence and cost.** Compare uninterrupted and reloaded runs before exhaustion, with a pending order, after exhaustion and during recovery. Compare compact and full histories at days 30, 100, 365, 730 and 1,095. Track active appointments, cached zones, live orders, save bytes and advance time. The previous late years were idle, so use an active interval for performance comparisons.
- **Native verification.** Run affected Unity EditMode tests and a private new-game and Continue smoke test. Unity MCP is authorized. Verify the target project and editor state before using it. Preserve player saves, preferences and unrelated scene work. Distinguish native results from isolated runner results.

Deliver a new evidence folder under `Docs/Verification/AutonomousTrade/`, reproducible commands, per-service results, before-and-after account balances, remaining holds and save compatibility notes. Link it from the verification index. Report the longest **observed** healthy run and any unresolved resource or funding dependency.
