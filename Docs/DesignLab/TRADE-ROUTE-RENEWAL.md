# Renewing the trade roads

20 December 2026 · The original finite comparison used the shared trade implementation based on c1435edc6. See [assignment](TRADE-ROUTE-RENEWAL-HANDOFF.md) and [evidence](../Verification/AutonomousTrade/Renewal/README.md).

**Result.** In the [ten-year benchmark](../Verification/AutonomousTrade/Renewal/Decade/README.md), 27 worlds sustained all six services and five sustained three each. Every operating line reached 1,825 cycles and recovered from a later closure. The [evidence](../Verification/AutonomousTrade/Renewal/README.md) distinguishes the long isolated studies from Unity EditMode and Play Mode tests.

1. Trace the finite control and reproduce with three opening rounds.
2. Give an authorized worker a bounded, rate-limited physical yield. Test a veto, storage, death, location, time and Continue.
3. Close the first bilateral circuit using existing quotes and paid work. Measure each purse and both uses.
4. Introduce two productive uses of equipment, local sales and commissioned return loads. Require real work to renew each appointment. Verify the metal loop, fuel and the shared purse.
5. Reuse those contracts to return the preserved meal through Tally. Test the repeat price, custody, barter and competing player bid.
6. Exercise ordinary assembly, disruptions, reload equivalence, census, native play and active long runs. Retain the old experiment unchanged.

## R1 · Finite control

Both 50 and 3 opening rounds ended on the same sequence. At 2N days both Gantry targets were zero and visits disabled. Both buyers had spent their tickets. All producers had spent their inputs. The strainer had earned 2N records tickets but the ink maker only N lamp tickets. On the next circuit another oil, ink, meal and salt moved. Oil and salt had no further paid use. The last meal stayed at Wellmeet without pan stock. Only ink had a funded unused ticket. Two days later Quillhold refused oil on demand and so no one visited for ink. Sill had reached its ration retention floor, Wellmeet was closed and Tally had no further export. See trace50 days 100–104 and trace3 days 6–10. At day 100 Sill had 44, Quillhold 50, Gantry's customer zero and Intake's customer 12 from discounts. Smith, strainer, ink maker and curer held 500, 950, 50 and 250. The three porters held 400, 100 and 200. The handoff's steady changes match, with six more drams spent on the three watches and twelve shifted from Intake to its client.

## R2 · Local source

The existing field path cuts a field once, places overflow on the ground and sends player text. Nella's reserve is for her own two beds. A tended source instead binds an individual to an exact ground fixture. The shift can miss a day. The fixture keeps at most one ripe yield until a successful transaction. The worker uses the same calendar and claims as workshop production. An unavailable keeper, closed source, full pack, forced veto, competing booking, duplicate cut and saved cooldown passed in HarvestRequiresAccessTimeLaborSpaceAndCommit.

## R3 · Oil and ink

Seed 64 isolated quotes are 18 each way. The workshops sell for 18 and 12, then spend those fees on records and lamp time. Each receiving counter pays two for carriage and offers a two-dram serving on arrival. Both tables require actual fruit from tended boughs. On the network the ink quote is 20. The porter buys supper for four at Sill instead. A missing meal leaves the porter with the wage. BilateralWorkSurvivesBothOpeningKits passed 40 cycles, including Continue. In the pilot the five purses at days 4 and 80 were 200, 100, 0, 0, 0. R7 changes the first meal to keep a roadside fee.

## R4 · Gantry

A paid repair spends a pry on the bent catch. The kitchen worker straightens the spent iron and sells one blank to the exchange for 12. After the last repair, further spikes are roasting spits. A roast debits an actual torch measure and raw meat, then sells the cooked portion for 20. Once the case work is finished both services are needed for the kitchen. Neither a timer nor removing a customer's property can damage a case. The next equipment request follows actual use. Extra return bookings carry three pounds of metal or two of food for 10 or 18 plus two in wages each way. The smith and strainer buy them at 10 and 18. Each endpoint offers the porter food for two. Initial trial with one and three cases exposed a shifted appointment after the last repair. Re-aligning the next visit with the workday and counting the overnight roast at the next shift passed both 12-round tests.

## R5 · South

The curer dries meat on a rack and keeps the open bid. The pan crew work a brine pan. The provisioner sells the dried batch to Intake for the actual preservation fee, including the repeat price, with both sides funded in advance. Intake sells to Tally for 12, Tally to Sill for 7, Sill to its curer for 5. Every paid leg and the barter return pay two in wages. Each receiving cash counter can sell the arriving worker one serving for two. The dedicated inbound lot in Tally only closes on collection by the next carrier. The exact batch reached the end buyer two circuits later in the 16-cycle test with two opening rounds. Intake held 88, with one 12-dram export ready. No Wellmeet drams changed hands.

## R6 · Integration and persistence

The ordinary new-game branch in [GameBootstrap](../../Assets/Scripts/Presentation/Bootstrap/GameBootstrap.cs) passes `renewable: true` alongside the existing 50 opening rounds. The generic [enrollment call](../../Assets/Scripts/Gameplay/Economy/TradeFounding.Network.cs) still allows the finite experiment. Only [founding](../../Assets/Scripts/Gameplay/Economy/TradeFounding.Renewal.cs) chooses settlements, roles, recipes, visit prices and return contracts. A failed founding approach stays visible in the normal hold record. The kitchen can run just the fuel line. A spike-only buyer can recycle the repair tools, then runs out of genuine repair work if no cooking line exists.

The same save graph carries fixture locations, stock, assigned people, exact lots, calendar dates and counters. The world marker records composition, without triggering enrollment. A pre-renewal save can contain repaired cases with no surviving metal, charges already spent, suppressed services and live orders with different terms. Recreating those goods, reassigning money or authorizing a new commission on load would change ownership. Continue leaves those worlds finite. The legacy control reloads the first order and an exhausted two-round world, attempts a duplicate enrollment and advances again. Existing renewable worlds resume the graph even with a missed appointment or blocked approach.

## R7 · Paid stops and player property

In the pilot the three carriers spent all wages on arrival. They could not reliably buy from a player along the road. Each now keeps enough from earned wages for the maximum fee allowed by their own roadside policy. A first meal can be declined. On seed 64 that leaves Nell four drams, Bram two and Minn two. In the isolated two-price test the corresponding five purses are 200, 98, 2, 0 and 0. A later roadside purchase can cost a table a sale. An absent or unaffordable meal has no effect on the preceding delivery.

A commercial account has one [earned stock entry](../../Assets/Scripts/Gameplay/Economy/EarnedStockPart.cs) per supplied product. Entry and ordinary merchant reconciliation cannot refill these purses or generate the same staples. Specialties and unrelated retail remain available. A unit committed to an existing buyer, the exact salt for the next exchange and the last uneaten barter meal stay out of the public shelf and stack merges. Other ordinary units of the same type can sell. The player can still fill Sill's advertised request and take the five drams that would otherwise go to the curer. A real removal of necessary material or sustained loss of income can still cost future trade.

## Building another local business

All files below live in [Gameplay/Economy](../../Assets/Scripts/Gameplay/Economy). The [tests](../../Assets/Tests/EditMode/Gameplay/Economy/TradeFoundingTests.Renewal.cs) include isolated assembly and whole-network cases.

1. Bind a fixed installation to a named keeper and a product with `LocalYieldPart`. Give its `GatheringShiftPart` a first visit, cadence and stock limit. The fixture holds the next ripe tick. Multiple attempts see the same allowance. A partial harvest spends that period, and missed periods never bank. Supply goes into the worker's pack or the physical pantry. The game checks the installed object's position and condition, the keeper's rights, neighborhood danger, calendar and carrying capacity.
2. Use `LocalSupplyPart` and `LocalRecipe` for a workshop. For a simple conversion, `LocalDryingPart` illustrates checking the rack and debiting an exact input before crediting a batch. `LocalLabor` shares the inventory snapshots, weight and calendar checks. The new sources are tended plots at participating businesses. An existing public wild pitchpod, a waysite oil cache, a cellar bed and Nella's reserve keep their own harvest rights. Abstract gathering does not spend those sites' yields. No new wilderness is searched.
3. Use a paid counter job against a completed batch or actual equipment capacity. `CounterSchedulePart.SingleTicket` prevents an idle backlog. `FieldKitchenPart` checks the actual pry or spit, meat and measured torch fuel. It opens one matching request on committed use. The service, batch, fee, consumption and commissioning are checked inside the owning inventory transaction. A failed independent table sale cannot unwind a successful freight handoff.
4. Bind `LocalExportPart` to a buyer, maker and product. It buys one actual batch at that counter. Add a distinct `ShopSupplyPart` and history for the return purpose, with a maximum price, load and the usual wage. The walk is checked under its return load, even when an empty return is possible. `ConsignmentPart` lets a further carrier collect that same batch. `LocalPurchasePart` makes the final paid transfer or consumption. Only a completed purchase or authorized collection closes an accepted receipt.
5. Schedule just the participants through `IWorldAppointment`. The assigned source, completed batches and settled sales own progress. The scheduler never manufactures catch-up work. Use `TradeOperations.SetEnabled` to close one line and `JourneySchedulePart.StopNewDepartures` for the global control. A stopped line can leave other local work running until a real space, funds or input constraint binds. Existing cargo and independent grants retain their authority.

### Moving a business into the playable town

Use this checklist before adding another site. The [Marrowstye field notes](../Verification/AutonomousTrade/Renewal/Marrowstye/README.md) show why a healthy unattended simulation is only one of the checks.

1. **Trace the first replacement.** Find both the founding pack and the recurring source. Count opening units, cash, recipe inputs, shelf space and who owns the next shipment. Remove a placeholder reserve only when founding the new renewable business. Preserve the finite control, old saves and legitimate working capital.
2. **Walk the whole job.** Use `WorksitePlots` to reserve a reachable approach and return path clear of other businesses, stops and entrances. Bind the real source and workplace. Require a visit, a sound fixture and room for a whole yield. A failed placement should leave the business waiting. Test a busy crossing in both directions.
3. **Follow each unit.** Check the keeper, animal or plant, seeds, carried inputs, work in progress, paid lot and finished stock. Recheck conditions before commit. Roll back a veto and emit visible work cues only after success. Test a player taking an input, a full shelf and an interrupted delivery. Let ordinary appointments recover after reopening.
4. **Stay for the second sale.** Visit in Play Mode with the player clear of the work and delivery cells. Step real turns through departure, collection and return. Stay through a sale, restocking and another delivery. Record positions, goals, stock, paid batches and the carrier's next departure. If a carrier waits, check both parties for seating, wandering or a blocked stop before changing production rates. Underground runs skip some civilian decisions. If a departure reports `Passage`, record the blocked tile and its occupant at the decision tick in both directions. Check another window once the tile clears. A clock jump between appointments does not give bystanders the normal number of turns to move.
5. **Check both sides of a save.** Reload mid-trip, during a shortage and from a pre-change world. Read the participants again from the restored world. Compare with a control at the same ticks. Use private saves and an isolated project with a unique product name. Use a graphics device for texture checks and capture both the approach and the committed work in the game view.
6. **Verify the network.** Compare all benchmark seeds, including unstaffed sites. Separate legitimate idle time from missed appointments. Reconcile gross harvest against use and inventory at each checkpoint, then compare deliveries, wages, escrow, wallets and total money. Keep the commands and evidence beside the town's field notes.

## Funding at steady operation

There is no extra treasury. The following is a two-day circuit after the first returns and one-off watches have settled. Each row nets to zero. The preservation discount lowers both the provisioner's payment and the price of that same finished batch.

| Counter | Income | Spending |
|---|---|---|
| Sill | Oil 36, records 18, ration 7, returned food 18 + 5, porter meals 8 | Two production fees 36, curer 5, delivered ink 22, lunch 20, supper 9 |
| Quillhold | Ink 20, lighting 12 | Ink production 12, delivered oil 20 |
| Cinderhold | Spikes 10, blanks 10, meal 2 | Smith 10, delivered blank 12 |
| Gantry | Equipment jobs 32, return goods 28, meals 4 | Delivered inputs 32, kitchen goods 32 |
| Tally | Salt 12, preserved meal 7, meals 6 | Landed ration 9, barter wage 2, returned preserved meal 14 |
| Intake | Preservation fee 14 or 13, export 12, meal 2 | Finished batch 14 or 13, delivered salt 14 |
| Wellmeet | One ration | One salt measure |

The smith buys back the blank. The strainer buys records and lunch. The ink maker buys lighting and the curer buys supper. Gantry's customer earns the two fees back from the exchange. The provisioner pays for preservation and sells the resulting ration. The eleven paid legs circulate 22 drams of wages through the tables in a healthy circuit. New exports require a real buyer, and the same money cannot fund a second booking while in escrow. Changes to capacity, prices, wages or worker needs warrant rechecking the individual purses and outstanding consignments.

## R8 · A missed connection

The first sweep closed each service for thirty days in a single three-round economy. [The last closure failed](../Verification/AutonomousTrade/Renewal/before-pickup.csv). While Tally could not ship salt, its next outgoing consignment and the arriving rations fell out of step. After reopening, the next salt arrived while the previous finished batch still occupied Intake's export space. No room for a batch meant no use of salt. No use of salt meant no new outward purchase and therefore no porter to take the old batch home.

A buyer with dedicated return terms may now hire the same worker for just the pickup when the outward shipment has no demand or no surplus. This option requires the actual lot and an open, affordable request. The booking reserves it and holds its full price and wage. The worker walks out empty on the existing road and must collect and return before earning the fee. The collection uses the normal window, worker calendar, load checks, signed return order, custody and cancellation path. It does not earn an outward receipt or incremental outward departure. Pausing before collection returns the money and releases the intact lot. [The repeated sweep](../Verification/AutonomousTrade/Renewal/recovery.csv) recovered all fourteen observed counts, including every downstream use, across all six closures.

## R9 · Three years across all 32 benchmark seeds

The original endurance fixture requires six working services. The [benchmark fixture](../../Tools/TradeRouteStudy/TradeBenchmark.cs) records every scheduled line, including failed founding and a dependent line with no counter. It follows the 50-round economy through 1,095 days, with five session round trips per seed and a separate continuous run. All measured outcomes matched. Every sustained line completed 15 new outward and return uses in each of 33 full 30-day intervals after day 100. The [report and individual ledgers](../Verification/AutonomousTrade/Renewal/Benchmark/README.md) account for all 192 combinations.

Nine roads could not open safely. Intake lacked its prerequisite in one world. Four smiths finished their 50th repair, recovered the last blank and had no further work because Gantry lacked fuel. One Tally counter held a paid ration awaiting a barter outlet. In [paired founding tests](../Verification/AutonomousTrade/Renewal/Benchmark/approaches.csv), moving a single hostile before enrollment allowed all six services to reach 80 outward uses by day 160 in each affected seed. The untouched controls reproduced the original failure chains. These results support keeping the current danger, demand and consignment rules.

## R10 · Ten years and late interruptions

The [3,650-day study](../Verification/AutonomousTrade/Renewal/Decade/README.md) repeated all 32 worlds twice. Output alternated with the position of each anniversary in the two-day schedule. Every two-year interval between anniversaries had exactly 365 outward uses and 365 return uses per sustained line. The number of units held by each participant and production site matched by product at all even checkpoints from day 130 onward. Identical total wealth alone would have missed a transfer between owners or depletion of one particular ingredient.

The [independent audit](../../Tools/TradeRouteStudy/verify_decade.py) checks the prior three-year journals, physical work, fees, ongoing costs, holdings, currency and the final ten days of all 32 worlds replayed in Unity. The continuous runs then experienced [177 temporary closures](../Verification/AutonomousTrade/Renewal/Decade/effects.csv). The interruption sequence retained lost sales and obligations. Every operating service recovered its two-day cadence without added capital or materials. The original 15 exceptions persisted for the same reasons as in R9.

## R11 · Sill’s reedfrog pen

In a new renewable world, the oil strainer starts with no raw oil. The provisioner's finished opening stock stays in the shop. The old 50-round setup supplied 200 raw gourds, which would have hidden the new work for the first 100 days. Finite study worlds retain their opening kits. Continue restores the saved installations, stock and assignments. It never plants a second pen in a saved town.

1. **Site and stock.** `Stockyard.Place` fits a 5 × 4 enclosure plus a clear perimeter outside buildings, claims, elevated work and published trade routes. Physical hedges surround one operable field gate. `TendedPenPart` records the species and inward direction. Two individual reedfrogs belong to this pen. An unsafe trade approach can leave the pen without a keeper. If a staffed site cannot fit safely, there is no substitute supply at the bench.
2. **Work.** A `GatheringShiftPart` with a separate `Workplace` asks the existing worker calendar and journey schedule for a round trip. The worker leaves at dusk if the next batch needs oil, approaches from outside, opens the gate, steps onto its threshold, gathers, shuts a gate they opened when clear, and walks back. A waiting carrier can occupy the only cardinal shop exit. An opted-in local walker may take one ordinary diagonal step beside that carrier. The passage checks the intervening ground and the actual landing, honors a movement veto, and cannot skip a required stop. The porter stays put.
3. **Harvest.** The gate must be open and the worker present on it. The yield transaction claims the source, worker, individually identified living stock in reach, and output. Each frog provides at most one measure. The pen has one day's recovery after a successful harvest and never banks missed days. A missing frog reduces the yield. Full packs, closed sites and absent animals can turn a visit into an empty return. No frog is killed or replaced. Sill keeps a domestic variety with oil on its skin. Ordinary wild-frog hunting still works.
4. **Processing.** The keeper carries the same items home. Only a funded counter order using the real bench can consume two and deliver one lamp oil. A nearby observer sees the gourd gesture and committed work messages. Leaving Sill keeps the same worker, itinerary, stock and clock. Player collection from the living pen and use of the private press are outside this iteration.

For another business, bind a yield to its own local installation with `Tend`, set `Workplace` to its worker's home station and set the actual supply limit, quantity and period. A plain destination supports gathering without livestock. For animals, use `Stockyard.Place` and opt into `FillGourd` only for a liquid product. Put the recipe, species and trade prices in the town's setup. Travel, calendar, ownership checks, storage and renewal stay shared.

See the [Play Mode sequence, recovery tests and replay instructions](../Verification/AutonomousTrade/Renewal/Sill/README.md).

## R12 · Sill’s rabbit pen and drying rack

The meat curer in a new renewable town starts with an empty pack. The shop retains its ordinary opening rations. Previously the curer held up to 50 further portions and an invisible local source filled the raw slot. Other towns keep their existing recipes. Loading an older game keeps its saved stock, stations, people and appointments. Finite study worlds keep their original supplies.

**Raising rabbits.** Sill fits a second gated hedge pen using the same placement and travel rules as the reedfrog run. Two of its three rabbits are breeding adults. One mature rabbit is available for the first order. At a later daily check a living pair can raise a single kit on an open grass tile. Growth takes one full day. The pen cannot accumulate more animals during a closure. A missing breeder stops production until a pair is present again. A pen with no local business has no shift, births or sales.

**Filling the order.** At the start of Dark, the curer checks the counter, their pack and the rack. A paid return meal reserved for a customer cannot fill an open shelf slot. A player can still fill the funded request for five drams. A sale that fills the need before the curer acts at the pen saves the animal. After a successful harvest, the worker has one real portion to carry home. Only the mature surplus animal leaves the pen. A rejected inventory transaction leaves it in place.

**Working at the rack.** The curer hangs the portion at tick 10,400 of a 12,000-tick day. The rack stores its identity and drying deadline. At the earliest, the curer can take the dried portion down 1,100 ticks later. A broken rack, an absent worker or a missing portion interrupts work. Moving another piece of meat into the rack cannot inherit elapsed time. The shop can buy the ration at 11,999. Under steady demand the curer sells one portion every two days. A player may observe both stages, affect access or inventory and fill the shop's bid. The private rack has no new player crafting action.

**Clearing the shop.** If a waiting carrier at the same counter blocks the only path, the two workers can book a short walk aside and a gathering trip together. The idle carrier actually moves, waits off the route and goes back. Each person pays normal action costs. The planning preview gives no permission to step through anyone. A local worker displaced by danger must walk back to the interrupted step before advancing the saved itinerary. The closed gate still requires an approach and an opening action.

**Reuse.** Pass a positive growth interval to `Stockyard.Place` to opt into `BreedingPenPart`. Leave it at zero for living yields such as frog oil. The pen owns the breeding stock and maturation rules. The gathering shift can use a counter and finished product to limit collection to open demand. `DryingRackPart` records physical custody and time, while `LocalDryingPart` owns the meat recipe. The existing sale, ownership, calendar, player request and freight systems still settle the work.

[Play Mode sequence, benchmark comparisons and recovery tests](../Verification/AutonomousTrade/Renewal/Sill/Curing/README.md)

## R13 · Wellmeet’s salt pan

In a new renewable world the Wellmeet counter still opens with a measure for the scales and a first export. The worker starts empty. The previous 50 measures in the worker’s pack let the exchange run for about 100 days without a single harvest. Finite controls keep their opening kits. Continue loads the installations and inventories already in the save.

**Walk to work.** A pan occupies a three-by-three patch of unused sand. The worker stands on the dry lip beside the pool. The pen and pan builders share `WorksitePlots`, which checks the approach, leaves a walk around the site and protects published roads and reserved cells. A town without a viable connection can have a pan with no worker. If a staffed site cannot fit, the local hold records the failure. No replacement salt appears at the counter.

**Evaporate.** A separate brackish seep supplies up to four measures of brine at dawn. The player can take that liquid with a flask. At high sun a full, unfrozen, unmixed charge loses four measures and leaves one harvestable crust. That crust stops the seep from filling the bed again. The town’s drinking wells have separate stock. The day bands govern drying, with no additional weather model. The pool owns its wet coating, so an empty pan stops wetting the tile without clearing unrelated spills.

**Pay for one batch.** At dusk the keeper leaves the weighing table only when the counter holds the actual meal received from Tally. The keeper checks again on arrival. Scraping costs an action and puts one measure in the worker’s pack. A failed inventory transaction restores the crust. At closing time the returned worker hands the measure to the counter in exchange for that meal. The same measure becomes the next export. Taking the meal before the scrape can cost a trip. Taking it on the return walk leaves the worker holding the salt. A different retail meal cannot settle that contract.

**Add another tended site.** Derive a part from `GatheringSitePart` for the stance, available yield and transaction that uses the underlying resource. The pen requires stepping through a gate. The bed can be worked from the approach itself. `GatheringVisitPart` handles the journey, and `LocalYieldPart` handles the timed output and load. Use a separate world appointment for natural changes that continue without a worker. A barter supplier can opt into demand checks with the same market and product references the curer uses for a paid bid.

[Play Mode screenshots, tests and benchmark evidence](../Verification/AutonomousTrade/Renewal/Wellmeet/README.md)

## R14 · Marrowstye’s salting rack

**When a delivery arrives.** The Intake provisioner starts with the original purse and no raw meat. The first opportunity to leave is 1,600 ticks before the end of a day. If a paid measure of pale salt is at the counter and there is room for the next consignment, the provisioner walks to the pen. A spare retail measure cannot replace a missing shipment. If the order changes on the way out, the keeper can come home empty. There is room for one raw portion.

**At the pen.** The existing rabbit nursery keeps two breeders and one surplus animal. After a harvest, a new kit can appear at the next daily check and needs another day to mature. On suitable bare outdoor ground the stockyard can lay six grass tiles inside its enclosure when founded. The existing placement rules protect roads, doors, interiors and reserved space. Lost turf stays lost. The nursery needs grass on its actual nest.

**Back at the counter.** The keeper must reach their own working rack beside the merchant. One real portion and the paid salt go into one serving of dried meat. The fee, discount, sale and use of that salt receipt settle together. The carrier collects the resulting lot for Tally. The salting action is visible only after a successful transaction. This is a paid preservation job with a single processing action. Sill’s separate air-drying recipe still has its own drying interval.

**Reusing the changes.** A caller of `LocalAccount` can supply a `canWork` check. It runs during tentative placement, before the worker is committed to a particular counter tile. Use the same plot search for the check and construction. Seed 18 exposed a stance that was free but had no exit. Testing the next legal stance allowed the keeper to work without moving anyone or opening a wall. A `GatheringShiftPart` can specify a delivery purpose and an export purpose to wait for an actual input and an open return slot. `LocalLabor.AtStation` checks that the worker and working fixture share a tile. Existing saves keep their prior assignments. The finite comparison still issues the original portions.

[Visit Marrowstye and reproduce the tests](../Verification/AutonomousTrade/Renewal/Marrowstye/README.md)

## R15 · When Marrowstye runs short of pale salt

In a new renewable world, a missed departure from Tally can leave the salting rack short of one measure. The scribe will pay up to **14 drams** to whoever brings it to the counter. The usual supplier earns 12 and the carrier earns 2. A direct seller does both jobs. The scribe keeps enough cash to buy the finished portion and the provisioner still needs the processing fee.

**Finding the job.** Examine the rack, the keeper or the scribe. The rack and keeper name the buyer. Stand beside the scribe and press **C**, then choose their direction. If the roadside starapple tree comes up first, choose **everything here** and select the scribe. Choose **Deliver pale salt for the salting rack**. Ordinary shelf sales leave the salt in retail stock. To supply the rack, use the delivery action. Screening quarry sweepings with a hand sieve is one way to obtain a measure.

**Who can fill it.** An independent local trader with an uncommitted surplus and a safe walk can take the offer. The trader keeps possession on the way, can lose the sale to another supplier and must walk back. The first successful handover settles the offer. There is no advance payment, exclusive claim or charge for walking away. Each new departure window gets a fresh decision. A missed trip with a previous order still outstanding cannot authorize a second purchase.

**What the salt changes.** One purchase lets the provisioner use the ordinary shift, gate, rabbit herd and salting rack. Keep the exit beside the rack clear. Replacing an input leaves the rest of the economy intact. A prolonged interruption at Wellmeet can stop Sill’s curer from earning money. Once the curer cannot buy supper, the next portion waits on the shelf. The scribe checks outstanding return orders through Tally to the final buyer before spending more. A portion waiting in Sill still occupies the order even when the shelves in Tally and Marrowstye look empty.

### Reusing the purchase rule

- Start with a dedicated, protected, one-unit shop input and a paid counter job. The gathering shift names the same input and has a separate export purpose. Its workplace, worker, market and sale must agree. The buyer needs a drams account and an existing freight service. Its return job must be a dedicated, protected purchase. Each onward consignment specifies the next return purpose. An open bid needs free space at every receiver in that chain.
- Attach one `CounterBidPart` to the buyer. Supply the service ID, input purpose and the two names used on screen. The job defines the goods and the landed price limit. The bid uses the smaller of that limit and the normal contract price plus carrier wage. Optional `CounterBidNoticePart` instances can point visitors to the buyer from the worker and installation.
- `TradeServicePart` reports missed windows. `SupplyVisitPart` uses the regular journey scheduler and the trader’s calendar. The player and the visiting trader use the same transaction. Both need a free, tradeable unit in hand. Local traders also respect their reserve, regional value, duties and actual willingness to trade.
- Both kinds of sale supply a `PurchaseReceiptPart`. A `CommercialOrderPart` gains the same rights on freight acceptance. Only freight counts toward road deliveries, wages and arrival meals. The buyer keeps the last local receipt and cumulative purchase and spending totals. An unused or missing paid lot keeps its slot through Continue.
- Test real interactions on crowded tiles. Include the route through the target picker, a competing seller, a late veto, a save during the walk, a blocked workplace exit and a full return chain. Follow the purchased unit into the finished lot and count actual freight separately.

[Player walkthrough, screenshots, disruption study and regression checks](../Verification/AutonomousTrade/Renewal/Marrowstye/Salt/README.md)
