using System;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed partial class TradeFoundingTests
    {
        static int Units(Entity who, string goods) => who?.GetPart<InventoryPart>()?.Objects
            .Where(i => i.BlueprintName == goods).Sum(i => BarterDeal.Units(i)) ?? 0;
        static string Cash(Entity who) => who == null ? ",,," :
            $"{who.ID},{TradeSystem.GetDrams(who)},{WorkEscrowPart.Spendable(who)},{WorkEscrowPart.RetailBalance(who) - TradeSystem.GetDrams(who)}";

        [TestCase(3), TestCase(50)]
        public void FiniteTrace(int rounds)
        {
            Open(64, true, rounds, true);
            long money = Money();
            using var log = new StreamWriter($"trace{rounds}.csv");
            log.WriteLine("day,line,leg,dispatch,accepted,used,home,archived,lastLot,price,stock,retain,target,hold,due,localDue,batches,tickets,completed,earned,oil,pulp,resin,blank,raw,dried,salt,seller,sellerWallet,sellerFree,sellerEscrow,buyer,buyerWallet,buyerFree,buyerEscrow,porter,porterWallet,porterFree,porterEscrow,supplier,supplierWallet,supplierFree,supplierEscrow,client,clientWallet,clientFree,clientEscrow");
            for (int d = 0; d <= rounds * 2 + 24; d += 2)
            {
                if (d > 0) clock.AdvanceClock(d * WorldClock.DayLengthTicks - 1 - clock.TickCount);
                Assert.AreEqual(money, Money());
                var markets = world.Parts.OfType<MarketSupplyPart>();
                foreach (var s in world.Parts.OfType<TradeServicePart>())
                    foreach (bool back in s.ReturnUse == null ? new[] { false } : new[] { false, true })
                    {
                        var seller = back ? s.Away : s.Home;
                        var buyer = back ? s.Home : s.Away;
                        string key = back ? s.ReturnUse : s.Use;
                        var demand = ShopSupplyPart.Find(buyer, key);
                        var stock = CommercialStock.Read(seller, demand.Goods);
                        var job = buyer.Parts.OfType<PaidCounterWorkPart>().SingleOrDefault(j => j.Use == key);
                        var maker = seller.GetPart<LocalSupplyPart>();
                        var market = markets.SingleOrDefault(m => m.Goods == demand.Goods);
                        var supplier = market?.Seller ?? maker?.Worker;
                        var rows = buyer.Parts.OfType<CommercialOrderPart>().Where(o => o.Purpose == key && o.Phase == CommercialPhase.Accepted).ToArray();
                        int past = CommercialHistoryPart.Ledger(buyer, s.ServiceID, back).Count;
                        int accepted = past + rows.Length;
                        int home = accepted - (s.Worker.GetPart<JourneyPart>()?.WorkID == s.LastOrderID && rows.Any(o => o.DutyID == s.LastOrderID) ? 1 : 0);
                        int? due = world.Parts.OfType<EquipmentAppointmentPart>().FirstOrDefault(a => a.Use == key)?.NextTick
                            ?? world.Parts.OfType<CounterSchedulePart>().FirstOrDefault(a => a.Use == key)?.NextTick
                            ?? (job == null ? market?.NextTick : world.GetPart<PreservationPart>().NextTick);
                        var client = job?.Customer;
                        var last = rows.LastOrDefault();
                        log.WriteLine($"{d},{s.ServiceID},{key},{(back ? accepted : s.Departures)},{accepted},{past + rows.Count(o => o.UsedAt >= 0)},{home},{past},{last?.LotID},{last?.Price},{stock.Ordinary},{stock.Retained},{demand.Target},{s.Hold},{s.NextTick},{due},{market?.Sold ?? maker?.BatchesMade},{job?.Tickets},{job?.Completed},{job?.Earned},{Units(supplier, "FrogOil")},{Units(supplier, "SootrootPulp")},{Units(supplier, "PitchpodResin")},{Units(supplier, "RecoveredIronBlank")},{Units(client, "RawMeat")},{Units(client ?? supplier, "DriedMeat")},{Units(supplier, "PaleSalt")},{Cash(seller)},{Cash(buyer)},{Cash(s.Worker)},{Cash(supplier)},{Cash(client)}");
                    }
                var swap = world.GetPart<BarterCircuitPart>();
                var pan = markets.Single(m => m.Price == 0);
                var offer = swap.Away.GetPart<BarterDemandPart>();
                var stage = swap.Home.GetPart<ForwardStockPart>();
                log.WriteLine($"{d},{swap.RoadID},exchange,{swap.Departures},{offer.Received},{offer.Consumed},{stage.Returns},0,{stage.LastReturnedID},0,{Units(swap.Away, offer.Offers)},{offer.Retain},1,{swap.Hold},{swap.NextTick},{pan.NextTick},{pan.Sold},{offer.Received},{offer.Consumed},0,,,,,,,{Units(pan.Seller, "PaleSalt")},{Cash(swap.Away)},{Cash(swap.Home)},{Cash(swap.Worker)},{Cash(pan.Seller)},,,,");
            }
        }
        // Shorten the opening kit and check actual late use on every
        // seed, including partial networks. Keep the held rows visible.
        [Test, Timeout(1800000)]
        public void RenewalRange()
        {
            using var log = new StreamWriter("range.csv") { AutoFlush = true };
            log.WriteLine("seed,service,day,used,returnUsed,hold,drams,change");
            foreach (int seed in Environment.GetEnvironmentVariable("STUDY_SEEDS").Split(',').Select(int.Parse))
            {
                Open(seed, false, 3, true, renewable: true);
                long total = Money();
                foreach (int day in new[] { 6, 30, 60 })
                {
                    clock.AdvanceClock(day * RenewalDay - 1 - clock.TickCount);
                    var swap = world.GetPart<BarterCircuitPart>();
                    foreach (var line in TradeFounding.Lines)
                    {
                        int used = 0, back = 0;
                        string hold = world.GetProperty("RoadHold:" + line.Name, "not-enrolled");
                        int Uses(Entity buyer, string use, bool home)
                        {
                            var book = CommercialHistoryPart.Ledger(buyer, line.Name, home);
                            return (book?.Count ?? 0) + buyer.Parts.OfType<CommercialOrderPart>().Count(r =>
                                r.Phase == CommercialPhase.Accepted && r.UsedAt >= 0 && r.Purpose == use);
                        }
                        if (world.Parts.OfType<TradeServicePart>().SingleOrDefault(l => l.ServiceID == line.Name) is { } service)
                        {
                            used = Uses(service.Away, service.Use, false);
                            if (service.ReturnUse != null) back = Uses(service.Home, service.ReturnUse, true);
                            hold = service.Hold.ToString();
                        }
                        else if (swap?.RoadID == line.Name)
                        {
                            used = swap.Away.GetPart<BarterDemandPart>().Consumed;
                            back = swap.Home.GetPart<ForwardStockPart>().Returns;
                            hold = swap.Hold.ToString();
                        }
                        log.WriteLine($"{seed},{line.Name},{day},{used},{back},{hold},{total},{Money()-total}");
                    }
                    Assert.AreEqual(total, Money(), $"seed {seed}, day {day}");
                }
            }
        }

        [Test]
        public void SaltPanShortage()
        {
            using var log = new StreamWriter("pan-closure.csv") { AutoFlush = true };
            log.WriteLine("seed,staffed,closedDays,deliveriesWaiting,closedSales,reopenedDays,supplied,dried,ready,gathered,sold,consumed,departures,change");
            foreach (int seed in Environment.GetEnvironmentVariable("STUDY_SEEDS").Split(',').Select(int.Parse))
            {
                Open(seed, false, 50, true, renewable: true);
                long funds = Money();
                Entity Source() => world.GetPart<EvaporationCyclePart>().Source;
                var crop = Source().GetPart<LocalYieldPart>();
                var line = world.GetPart<BarterCircuitPart>();
                int staffed = line == null ? 0 : 1;
                Assert.AreEqual(crop != null, line != null);
                if (crop != null) crop.Closed = true;
                clock.AdvanceClock(6 * RenewalDay - 1);
                var receipt = line?.Away.GetPart<BarterDemandPart>();
                int waiting = receipt?.Received ?? 0;
                Assert.AreEqual(staffed, waiting, $"seed {seed}");
                Assert.Zero(receipt?.Consumed ?? 0);
                Assert.Zero(crop?.Gathered ?? 0);
                Assert.AreEqual(1, Source().GetPart<EvaporationBedPart>().Dried);
                Reload();
                crop = Source().GetPart<LocalYieldPart>();
                line = world.GetPart<BarterCircuitPart>();
                receipt = line?.Away.GetPart<BarterDemandPart>();
                if (crop != null)
                {
                    Assert.True(crop.Closed);
                    Assert.True(CommercialStock.Read(line.Away, receipt.Wants).Offers(receipt.LastReceived, 1));
                    crop.Closed = false;
                }
                clock.AdvanceClock(12 * RenewalDay);
                var bed = Source().GetPart<EvaporationBedPart>();
                int made = crop?.Gathered ?? 0, eaten = receipt?.Consumed ?? 0, trips = line?.Departures ?? 0;
                int sold = world.Parts.OfType<MarketSupplyPart>().SingleOrDefault(s => s.Goods == "PaleSalt")?.Sold ?? 0;
                log.WriteLine($"{seed},{staffed},6,{waiting},0,12,{bed.Supplied},{bed.Dried},{(bed.Crusted ? 1 : 0)},{made},{sold},{eaten},{trips},{Money()-funds}");
                Assert.AreEqual(bed.Supplied, bed.Dried * bed.Charge + Source().GetPart<LiquidPoolPart>().Volume);
                Assert.AreEqual(bed.Dried, made + (bed.Crusted ? 1 : 0));
                Assert.AreEqual(made, sold);
                Assert.AreEqual(sold, eaten);
                Assert.AreEqual(trips, eaten);
                if (staffed == 1) Assert.That(sold, Is.InRange(6, 7), $"seed {seed}");
                else Assert.Zero(sold);
                Assert.AreEqual(funds, Money());
            }
        }

        [Test]
        public void IntakeCounterSupply()
        {
            using var log = new StreamWriter("counter-supply.csv") { AutoFlush = true };
            log.WriteLine("seed,staffed,window,hold,lot,retained,playerEarned,counterPaid,localSales,resumedDepartures,batches,change");
            foreach (int seed in Environment.GetEnvironmentVariable("STUDY_SEEDS").Split(',').Select(int.Parse))
            {
                Open(seed, false, 50, true, renewable: true);
                TradeServicePart Line() => world.Parts.OfType<TradeServicePart>()
                    .SingleOrDefault(s => s.ServiceID == TradeFounding.IntakeRoad);
                if (Line() == null)
                {
                    Assert.IsNull(world.GetPart<PreservationPart>());
                    log.WriteLine($"{seed},0,,unavailable,,0,0,0,0,0,0,0");
                    continue;
                }

                var counter = Line().Away;
                var total = Money();
                var away = player.SpatialZone;
                var stack = scope.Factory.CreateEntity("PaleSalt");
                stack.GetPart<StackerPart>().StackCount = 2;
                Assert.True(player.GetPart<InventoryPart>().AddObject(stack));
                Assert.True(TradeOperations.SetEnabled(world, TradeFounding.SaltRoad, false));
                clock.AdvanceClock(Line().NextTick);
                int tick = clock.TickCount;
                var hold = Line().Hold;
                Assert.AreEqual(ServiceHold.NoSurplus, hold, $"seed {seed}");
                int wallet = TradeSystem.GetDrams(player), till = TradeSystem.GetDrams(counter);
                Meet(counter);
                var row = WorldInteractionSystem.GatherActions(counter, player)
                    .SingleOrDefault(a => a.Command.StartsWith("CounterBid|", StringComparison.Ordinal));
                Assert.NotNull(row, $"seed {seed}");
                var action = new CavesOfOoo.Core.Inventory.Commands.PerformInventoryActionCommand(counter, row.Command);
                Assert.True(InventorySystem.ExecuteCommand(action, player, counter.SpatialZone).Success, $"seed {seed}");
                int earned = TradeSystem.GetDrams(player) - wallet, paid = till - TradeSystem.GetDrams(counter);
                Assert.AreEqual(14, earned);
                Assert.AreEqual(earned, paid);
                Assert.AreEqual(1, Units(player, "PaleSalt"));
                string lot = ForwardStockPart.Unused(counter, Line().Use).LotID;
                Assert.AreNotEqual(stack.ID, lot);
                Assert.True(counter.SpatialZone.TryTransferEntityTo(player, away, 2, 2));
                map.SetActiveZone(away);
                SettlementRuntime.ActiveZone = away;
                Reload();
                clock.AdvanceClock(2 * RenewalDay - clock.TickCount);
                var work = world.GetPart<PreservationPart>();
                Assert.AreEqual(lot, LocalExportPart.Find(work.Counter, work.Sale).LastInput, $"seed {seed}");
                Assert.Zero(Line().Departures);
                Assert.True(TradeOperations.SetEnabled(world, TradeFounding.SaltRoad, true));
                clock.AdvanceClock(12 * RenewalDay);
                int local = work.Counter.GetPart<CounterBidPart>().Purchases;
                log.WriteLine($"{seed},1,{tick},{hold},{lot},{Units(player, "PaleSalt")},{earned},{paid},{local},{Line().Departures},{work.Batches},{Money() - total}");
                Assert.AreEqual(1, local);
                Assert.AreEqual(6, Line().Departures, $"seed {seed}");
                Assert.AreEqual(7, work.Batches, $"seed {seed}");
                Assert.AreEqual(total, Money());
            }
        }

        [Test]
        public void IntakeOutletRecovery()
        {
            Open(64, true, 50, true, renewable: true);
            Assert.True(TradeOperations.SetEnabled(world, TradeFounding.SaltRoad, false));
            long total = Money();
            using var log = new StreamWriter("backlog.csv") { AutoFlush = true };
            log.WriteLine("seed,day,localMeasures,localSpent,localMerchant,scribe,tally,curer,sill,meals,batches,freight,sillDepartures,barter,tallyShelf,sillShelf,rack,change");
            PreservationPart Work() => world.GetPart<PreservationPart>();
            Entity Merchant() => Work().Counter.SpatialZone.GetReadOnlyEntities().Single(e => e.BlueprintName == "Merchant");
            int Drams(Entity person) => TradeSystem.GetDrams(person);
            int Waiting(Entity person, string use) => ForwardStockPart.Unused(person, use) == null ? 0 : 1;
            TradeServicePart Route(string id) => world.Parts.OfType<TradeServicePart>().Single(s => s.ServiceID == id);

            // Four independent offers during an eighteen-day break. Leave
            // rejected units with the trader. Normal service resumes on day 19.
            for (int day = 1; day <= 730; day++)
            {
                if (day == 19) Assert.True(TradeOperations.SetEnabled(world, TradeFounding.SaltRoad, true));
                if (day is 1 or 5 or 9 or 13)
                    Assert.True(Merchant().GetPart<InventoryPart>().AddRetrievedObject(scope.Factory.CreateEntity("PaleSalt")));
                clock.AdvanceClock(RenewalDay);
                if (day is 18 or 120 or 365) Reload();
                if (day > 40 && day % 30 != 0 && day != 365 && day != 730) continue;
                var work = Work();
                var bid = work.Counter.GetPart<CounterBidPart>();
                var outlet = world.Parts.OfType<LocalPurchasePart>().Single(p => p.Purpose == "market.supper");
                var salt = Route(TradeFounding.IntakeRoad);
                var food = Route(TradeFounding.RationRoad);
                var swap = world.GetPart<BarterCircuitPart>();
                int full = LocalExportPart.Find(work.Counter, work.Sale).Full ? 1 : 0;
                log.WriteLine($"64,{day},{bid.Purchases},{bid.Spent},{Drams(Merchant())},{Drams(work.Counter)},"
                    + $"{Drams(salt.Home)},{Drams(outlet.Client)},{Drams(outlet.Counter)},{outlet.Bought},{work.Batches},"
                    + $"{salt.Departures},{food.Departures},{swap.Departures},{Waiting(salt.Home, work.Sale)},"
                    + $"{Waiting(outlet.Counter, outlet.Purpose)},{full},{Money()-total}");
                Assert.AreEqual(total, Money());
                if (day < 18) continue;
                Assert.AreEqual(2, bid.Purchases);
                Assert.AreEqual(2, Units(Merchant(), "PaleSalt"));
                Assert.AreEqual((day - 18) / 2, salt.Departures);
                Assert.AreEqual(bid.Purchases + salt.Departures, work.Batches);
            }
        }

        [Test]
        public void IntakeShortage()
        {
            using var log = new StreamWriter("intake-closure.csv") { AutoFlush = true };
            log.WriteLine("seed,staffed,blocked,closedDays,waitingSalt,closedHarvest,closedBatches,reopenedDays,births,culled,held,preserved,sold,change");
            foreach (int seed in Environment.GetEnvironmentVariable("STUDY_SEEDS").Split(',').Select(int.Parse))
            {
                Open(seed, false, 50, true, renewable: true);
                var funds = Money();
                PreservationPart Job() => world.GetPart<PreservationPart>();
                GatheringShiftPart Shift() => world.Parts.OfType<GatheringShiftPart>().SingleOrDefault(s => s.Worker == Job()?.Customer);
                int staffed = Job() == null ? 0 : 1;
                Assert.AreEqual(staffed > 0, Shift()?.Source.HasPart<BreedingPenPart>() == true, $"Missing or orphaned pen in seed {seed}");
                bool closePen = seed % 2 == 0;
                void Close(bool closed)
                {
                    if (staffed == 0) return;
                    if (closePen) Shift().Crop.Closed = closed;
                    else Assert.True(TradeOperations.SetEnabled(world, TradeFounding.IntakeRoad, !closed));
                }
                Close(true);
                clock.AdvanceClock(6 * RenewalDay - 1);
                Assert.AreEqual(funds, Money());
                Reload();
                var work = Job();
                var shift = Shift();
                var stock = shift?.Source.GetPart<BreedingPenPart>();
                int waiting = work != null && ForwardStockPart.Unused(work.Counter, work.Purpose) != null ? 1 : 0;
                int closedHarvest = shift?.Crop.Gathered ?? 0, closedBatches = work?.Batches ?? 0;
                Assert.AreEqual(closePen ? staffed : 0, waiting, $"seed {seed}");
                Assert.Zero(closedHarvest);
                Assert.Zero(closedBatches);
                Assert.Zero(stock?.Births ?? 0);
                Assert.Zero(Units(work?.Customer, "RawMeat"));
                Close(false);
                clock.AdvanceClock(12 * RenewalDay);
                int held = Units(work?.Customer, "RawMeat"), batches = work?.Batches ?? 0;
                int sold = work == null ? 0 : LocalExportPart.Find(work.Counter, work.Sale).Sold;
                string blocked = staffed == 0 ? "none" : closePen ? "pen" : "salt";
                log.WriteLine($"{seed},{staffed},{blocked},6,{waiting},{closedHarvest},{closedBatches},12,{stock?.Births ?? 0},{stock?.Culled ?? 0},{held},{batches},{sold},{Money() - funds}");
                Assert.AreEqual(6 * staffed, batches, $"seed {seed}");
                Assert.AreEqual(batches + held, stock?.Culled ?? 0);
                Assert.AreEqual(batches, sold);
                Assert.AreEqual(funds, Money());
            }
        }

        [Test]
        public void RabbitShortage()
        {
            using var log = new StreamWriter("rabbit-closure.csv") { AutoFlush = true };
            log.WriteLine("seed,keepers,closedDays,closedSales,reopenedDays,animals,births,culled,rawGathered,dried,sold,departures,gateClosed,change");
            foreach (int seed in Environment.GetEnvironmentVariable("STUDY_SEEDS").Split(',').Select(int.Parse))
            {
                Open(seed, false, 50, true, renewable: true);
                var funds = Money();
                Entity Gate() => map.GetZone(TradeFounding.Sill).GetReadOnlyEntitiesWithPart<BreedingPenPart>()
                    .Single(g => g.GetPart<TendedPenPart>().Species == "DomesticRabbit");
                var keeper = world.GetPart<LocalDryingPart>() != null;
                var crop = Gate().GetPart<LocalYieldPart>();
                Assert.AreEqual(keeper, crop != null);
                if (keeper) crop.Closed = true;
                clock.AdvanceClock(6 * RenewalDay - 1);
                int closed = keeper ? Supply.Sold : 0;
                Assert.Zero(closed);
                Assert.Zero(Gate().GetPart<BreedingPenPart>().Culled);
                Reload();
                var gate = Gate();
                crop = gate.GetPart<LocalYieldPart>();
                if (keeper)
                {
                    Assert.True(crop.Closed);
                    crop.Closed = false;
                }
                clock.AdvanceClock(12 * RenewalDay);
                var pen = gate.GetPart<TendedPenPart>();
                var herd = gate.GetPart<BreedingPenPart>();
                int stock = pen.Stock().Count(), made = world.GetPart<LocalDryingPart>()?.Batches ?? 0;
                int sold = keeper ? Supply.Sold : 0, gathered = crop?.Gathered ?? 0;
                int departures = world.Parts.OfType<TradeServicePart>().FirstOrDefault(s => s.ServiceID == TradeFounding.RationRoad)?.Departures ?? 0;
                bool shut = gate.GetPart<DoorPart>().IsClosed;
                log.WriteLine($"{seed},{(keeper ? 1 : 0)},6,{closed},12,{stock},{herd.Births},{herd.Culled},{gathered},{made},{sold},{departures},{shut},{Money() - funds}");
                Assert.AreEqual(2, pen.Stock().Count(a => a.HasTag("Breeder")));
                Assert.AreEqual(3 + herd.Births - herd.Culled, stock);
                Assert.AreEqual(herd.Culled, gathered);
                Assert.AreEqual(gathered, made);
                Assert.AreEqual(made, sold);
                if (keeper) Assert.That(sold, Is.InRange(5, 6), $"seed {seed}");
                else Assert.Zero(sold);
                Assert.True(shut, $"seed {seed}");
                Assert.AreEqual(funds, Money(), $"seed {seed}");
            }
        }

        [Test]
        public void ReedfrogShortage()
        {
            using var log = new StreamWriter("pen-closure.csv") { AutoFlush = true };
            log.WriteLine("seed,keepers,animals,gatheredClosed,batchesClosed,gatheredAfter,batchesAfter,doorClosed,change");
            foreach (int seed in Environment.GetEnvironmentVariable("STUDY_SEEDS").Split(',').Select(int.Parse))
            {
                Open(seed, false, 50, true, renewable: true);
                var funds = Money();
                Entity Gate() => map.GetZone(TradeFounding.Sill).GetReadOnlyEntitiesWithPart<TendedPenPart>()
                    .Single(g => g.GetPart<TendedPenPart>().Species == "Reedfrog");
                GatheringShiftPart Shift() => world.Parts.OfType<GatheringShiftPart>().SingleOrDefault(s => s.Goods == "FrogOil");
                int Batches() => world.Parts.OfType<TradeServicePart>().FirstOrDefault(s => s.ServiceID == TradeFounding.FirstRoad)
                    ?.Home.GetPart<LocalSupplyPart>()?.BatchesMade ?? 0;
                int expected = service == null ? 0 : 1;
                Assert.AreEqual(expected, Shift() == null ? 0 : 1, $"seed {seed}");
                if (Shift() is { } shift) shift.Crop.Closed = true;
                clock.AdvanceClock(6 * RenewalDay - 1);
                int closed = Shift()?.Crop.Gathered ?? 0, made = Batches();
                Assert.Zero(closed);
                Assert.Zero(made);
                Reload();
                if (Shift() is { } resumed)
                {
                    Assert.True(resumed.Crop.Closed);
                    resumed.Crop.Closed = false;
                }
                clock.AdvanceClock(12 * RenewalDay);
                var gate = Gate();
                int stock = gate.GetPart<TendedPenPart>().Stock().Count();
                int harvest = Shift()?.Crop.Gathered ?? 0;
                bool shut = gate.GetPart<DoorPart>().IsClosed;
                log.WriteLine($"{seed},{expected},{stock},{closed},{made},{harvest},{Batches()},{shut},{Money() - funds}");
                Assert.AreEqual(2, stock, $"seed {seed}");
                Assert.True(shut, $"seed {seed}");
                Assert.AreEqual(funds, Money(), $"seed {seed}");
                Assert.AreEqual(24 * expected, harvest, $"seed {seed}");
                Assert.AreEqual(12 * expected, Batches(), $"seed {seed}");
            }
        }

        // One continuous economy. Lost sales and inventory from each shock
        // stay with the same owners when the next service is interrupted.
        [Test]
        public void RenewalRecovery()
        {
            Open(64, true, 3, true, renewable: true);
            RecoverySweep(20);
        }

        // Reuse the original intervention sequence on a mature network.
        // Freeze eligibility before the first closure. The external audit
        // compares the list to every working line at the benchmark cutoff.
        void RecoverySweep(int leadDays, int? benchmarkSeed = null)
        {
            long money = Money();
            using var log = new StreamWriter("recovery.csv") { AutoFlush = true };
            string prefix = benchmarkSeed.HasValue ? benchmarkSeed + "," : "";
            log.WriteLine((benchmarkSeed.HasValue ? "seed," : "") + "closed,day,drams,oil,ink,spikes,fuel,rations,barter,meals,salt,blanks,lunch,preserved,supper,roasts,reclaimed");
            int[] Snapshot(string closed, int days)
            {
                if (days > 0) clock.AdvanceClock(days * RenewalDay - (clock.TickCount == 0 ? 1 : 0));
                var shops = world.Parts.OfType<TradeServicePart>()
                    .SelectMany(s => new[] { s.Home, s.Away }).Distinct().ToArray();
                int Used(string purpose) => purpose == null ? 0 : shops.Sum(shop =>
                    shop.Parts.OfType<CommercialHistoryPart>().Where(b => b.Purpose == purpose).Sum(b => b.Count)
                    + shop.Parts.OfType<CommercialOrderPart>().Count(r => r.Purpose == purpose
                        && r.Phase == CommercialPhase.Accepted && r.UsedAt >= 0));
                var swap = world.GetPart<BarterCircuitPart>();
                var cook = world.GetPart<FieldKitchenPart>();
                var counts = new[] { Used(TradeFounding.Lamp), Used(TradeFounding.Records),
                    Used(TradeFounding.CaseRepair), Used(TradeFounding.LampRefill), Used(TradeFounding.Rations),
                    swap?.Home.GetPart<ForwardStockPart>().Returns ?? 0, swap?.Away.GetPart<BarterDemandPart>().Consumed ?? 0,
                    Used(TradeFounding.Preserve), Used(cook.MetalExport), Used(cook.FoodExport),
                    Used(world.GetPart<PreservationPart>()?.Sale), Used("market.supper"), cook.Roasts, cook.Reclaimed };
                log.WriteLine($"{prefix}{closed},{(clock.TickCount + 1) / RenewalDay},{Money()},{string.Join(",", counts)}");
                Assert.AreEqual(money, Money());
                return counts;
            }
            int[] main = { 0, 2, 3, 4, 5, 7 };
            int[] before = Snapshot("none", leadDays);
            var working = world.Parts.OfType<TradeServicePart>().Where(s => s.Hold == ServiceHold.None)
                .Select(s => s.ServiceID).ToList();
            if (world.GetPart<BarterCircuitPart>() is { } exchange) working.Add(exchange.RoadID);
            for (int i = 0; i < TradeFounding.Lines.Length; i++)
            {
                string line = TradeFounding.Lines[i].Name;
                if (benchmarkSeed.HasValue && !working.Contains(line)) continue;
                Assert.True(TradeOperations.SetEnabled(world, line, false));
                Snapshot(line, 10);
                Reload();
                var held = Snapshot(line, 20);
                Assert.AreEqual(before[main[i]], held[main[i]], line);
                Assert.True(TradeOperations.SetEnabled(world, line, true));
                var warm = Snapshot("open", 20);
                Reload();
                var stable = Snapshot("open", 30);
                // The benchmark retains missed recoveries for diagnosis.
                // Its audit checks the expected work for each topology.
                if (!benchmarkSeed.HasValue)
                    for (int j = 0; j < stable.Length; j++)
                        Assert.AreEqual(15, stable[j] - warm[j], line + " use " + j + " " + WorkStatus());
                before = stable;
            }
        }

        [Test]
        public void RenewalEndurance()
        {
            string mode = Environment.GetEnvironmentVariable("STUDY_HISTORY") ?? "compact";
            int end = int.Parse(Environment.GetEnvironmentVariable("STUDY_DAYS") ?? "1095");
            bool compact = mode != "full";
            bool reload = mode != "continuous";
            using var log = new StreamWriter(mode + ".csv") { AutoFlush = true };
            using var ledger = new StreamWriter(mode + "-accounts.csv") { AutoFlush = true };
            using var routes = new StreamWriter(mode + "-routes.csv") { AutoFlush = true };
            routes.WriteLine("day,service,departures,accepted,home,used,pricePaid,wages,returnAccepted,returnUsed,returnPaid,returnWages,hold");
            using var sources = new StreamWriter(mode + "-sources.csv") { AutoFlush = true };
            log.WriteLine("day,advanceMS,bytes,zones,appointments,active,drams,live,archived,oil,ink,spikes,fuel,rations,barter,meals,salt,blanks,lunch,preserved,supper,discounts,roasts,reclaimed");
            ledger.WriteLine("day,role,id,wallet,spendable,escrow,weight");
            sources.WriteLine("day,source,worker,goods,harvested,held,ripeAt,served,tableRevenue");
            Open(64, true, 50, true, renewable: true);
            var total = Money();
            int zones = map.CachedZones.Count;
            TradeServicePart[] Lines() => world.Parts.OfType<TradeServicePart>().ToArray();
            Entity[] Shops() => Lines().SelectMany(l => new[] { l.Home, l.Away }).Distinct().ToArray();
            if (!compact)
                foreach (var c in Shops())
                    foreach (var b in c.Parts.OfType<CommercialHistoryPart>().ToArray()) c.RemovePart(b);
            var checkpoints = new[] { 0, 30, 100, 365, 730, 1095, 1825, 2190, end };
            int[] previous = null;
            foreach (int d in checkpoints.Concat(Enumerable.Range(0, end / 30 + 1).Select(i => 100 + 30 * i))
                .Where(i => i <= end).Distinct().OrderBy(i => i))
            {
                var timer = System.Diagnostics.Stopwatch.StartNew();
                if (d != 0) clock.AdvanceClock(d * RenewalDay - 1 - clock.TickCount);
                timer.Stop();
                var lines = Lines();
                var shops = Shops();
                var books = shops.SelectMany(s => s.Parts.OfType<CommercialHistoryPart>()).ToArray();
                var recent = shops.SelectMany(s => s.Parts.OfType<CommercialOrderPart>()).ToArray();
                int Used(string use) => books.Where(b => b.Purpose == use).Sum(b => b.Count)
                    + recent.Count(o => o.Purpose == use && o.UsedAt >= 0 && o.Phase == CommercialPhase.Accepted);
                var swap = world.GetPart<BarterCircuitPart>();
                var cook = world.GetPart<FieldKitchenPart>();
                int[] work = new[] { Used(TradeFounding.Lamp),Used(TradeFounding.Records),
                    Used(TradeFounding.CaseRepair),Used(TradeFounding.LampRefill),Used(TradeFounding.Rations),
                    swap.Home.GetPart<ForwardStockPart>().Returns,swap.Away.GetPart<BarterDemandPart>().Consumed,
                    Used(TradeFounding.Preserve),Used(cook.MetalExport),Used(cook.FoodExport),
                    Used(world.GetPart<PreservationPart>().Sale),Used("market.supper") };
                int Accepted(string use) => books.Where(b => b.Purpose == use).Sum(b => b.Count)
                    + recent.Count(o => o.Purpose == use && o.Phase == CommercialPhase.Accepted);
                int Paid(string use, bool wages) => books.Where(b => b.Purpose == use).Sum(b => wages ? b.Wages : b.Purchases)
                    + recent.Where(o => o.Purpose == use && o.Phase == CommercialPhase.Accepted).Sum(o => wages ? o.Wage : o.Price);
                foreach (var line in lines)
                {
                    string a = line.Use, b = line.ReturnUse;
                    int home = Accepted(a) - (line.Worker.GetPart<JourneyPart>()?.WorkID == line.LastOrderID
                        && recent.Any(r => r.OrderID == line.LastOrderID && r.Phase == CommercialPhase.Accepted) ? 1 : 0);
                    routes.WriteLine($"{d},{line.ServiceID},{line.Departures},{Accepted(a)},{home},{Used(a)},{Paid(a, false)},{Paid(a, true)},{Accepted(b)},{Used(b)},{Paid(b, false)},{Paid(b, true)},{line.Hold}");
                }
                var offer = swap.Away.GetPart<BarterDemandPart>();
                routes.WriteLine($"{d},{swap.RoadID},{swap.Departures},{offer.Received},{work[5]},{offer.Consumed},0,{work[5] * swap.Wage},{work[5]},{work[7]},0,0,{swap.Hold}");
                long bytes = 0;
                if (checkpoints.Contains(d))
                {
                    using var file = new MemoryStream();
                    GameSessionState.Capture("renew", "trade", map, clock, player, world: world).Save(new SaveWriter(file));
                    bytes = file.Length;
                }
                int active = world.Parts.OfType<IWorldAppointment>().Count(a => a.Due >= 0);
                long drams = Money();
                int discounts = world.GetPart<PreservationPart>().Counter.GetPart<RepeatCustomerPart>().Discounts;
                log.WriteLine($"{d},{timer.ElapsedMilliseconds},{bytes},{map.CachedZones.Count},{world.Parts.OfType<IWorldAppointment>().Count()},{active},{drams},{recent.Length},{books.Sum(b => b.Count)},{string.Join(",", work)},{discounts},{cook.Roasts},{cook.Reclaimed}");
                void Account(string role, Entity actor) => ledger.WriteLine($"{d},{role},{Cash(actor)},{actor.GetPart<InventoryPart>().GetCarriedWeight()}");
                foreach (var shop in shops.Concat(new[] { swap.Away }))
                {
                    Account(shop.SpatialZone.ZoneID, shop);
                    if (shop.GetPart<LocalSupplyPart>() is { } local) Account(local.Goods, local.Worker);
                }
                foreach (var w in lines.Select(l => l.Worker).Append(swap.Worker).Distinct())
                    Account(w.GetDisplayName().Split(',')[0], w);
                foreach (var m in world.Parts.OfType<MarketSupplyPart>()) Account(m.Goods, m.Seller);
                Account("kitchen", cook.Cook);
                Account("intake", world.GetPart<PreservationPart>().Customer);
                foreach (var guard in world.GetPart<WatchCommissionPart>().Roster) Account("watch", guard);
                foreach (var shift in world.Parts.OfType<GatheringShiftPart>())
                {
                    var c = shift.Crop;
                    var tables = shift.Worker.Parts.OfType<ArrivalMealPart>().Where(t => t.Pantry == shift.Source).ToArray();
                    int served = tables.Sum(t => t.Meals);
                    if (shift.Goods == "Starapple")
                    {
                        Assert.AreEqual(c.Gathered, served + Units(shift.Source, shift.Goods));
                        Assert.AreEqual(tables.Sum(t => t.Price * t.Meals), tables.Sum(t => t.Earned));
                        Assert.LessOrEqual(Units(shift.Source, shift.Goods), shift.Limit);
                    }
                    sources.WriteLine($"{d},{shift.Source.ID},{shift.Worker.ID},{shift.Goods},{c.Gathered},{Units(c.StoreOnSite ? shift.Source : shift.Worker, c.Goods)},{c.RipeAt},{served},{tables.Sum(t => t.Earned)}");
                }
                Assert.AreEqual(total, drams);
                Assert.AreEqual(zones, map.CachedZones.Count);
                if (compact) Assert.LessOrEqual(recent.Length, 110);
                if (d > 0 && d % 2 == 0)
                {
                    Assert.True(work.Take(8).All(v => v == d / 2), WorkStatus());
                    Assert.AreEqual(0, world.GetPart<JourneySchedulePart>().Workers.Count);
                    Assert.AreEqual(d / 8, discounts);
                    foreach (var s in lines)
                    {
                        Assert.AreEqual(d / 2, s.Departures);
                        Assert.AreEqual(d / 2, Accepted(s.Use));
                        Assert.AreEqual(Accepted(s.Use) * s.Wage, Paid(s.Use, true));
                        Assert.AreEqual(Accepted(s.ReturnUse) * s.Wage, Paid(s.ReturnUse, true));
                    }
                    Assert.AreEqual(d / 2, swap.Departures);
                    var strainer = service.Home.GetPart<LocalSupplyPart>();
                    Assert.AreEqual(d, strainer.BatchesMade);
                    foreach (var shift in world.Parts.OfType<GatheringShiftPart>())
                    {
                        if (shift.Goods == "Starapple") continue;
                        int used = shift.Goods switch
                        {
                            "FrogOil" => 2 * strainer.BatchesMade,
                            "SootrootPulp" => 2 * service.Away.GetPart<LocalSupplyPart>().BatchesMade,
                            "PitchpodResin" => service.Away.GetPart<LocalSupplyPart>().BatchesMade,
                            "PaleSalt" => work[6],
                            _ => shift.Worker == cook.Cook ? cook.Roasts : shift.Worker == Supply.Seller
                                ? world.GetPart<LocalDryingPart>().Batches : work[7]
                        };
                        int starting = shift.Goods switch
                        {
                            "FrogOil" or "PaleSalt" => 0,
                            "SootrootPulp" => 100,
                            "RawMeat" when shift.Worker == cook.Cook || shift.Worker == Supply.Seller => 0,
                            _ => 50
                        };
                        int drying = shift.Workplace?.HasPart<DryingRackPart>() == true ? Units(shift.Workplace, shift.Goods) : 0;
                        Assert.AreEqual(starting + shift.Crop.Gathered, used + drying + Units(shift.Worker, shift.Goods), shift.Goods);
                    }
                    var smith = Line(TradeFounding.SpikeRoad).Home.GetPart<LocalSupplyPart>();
                    Assert.AreEqual(50 + work[8], smith.BatchesMade + Units(smith.Worker, "RecoveredIronBlank"));
                    Assert.AreEqual(work[2], cook.Reclaimed + Units(cook.Cook, "IronSpikeComponent"));
                    if (d >= 30) CollectionAssert.AreEqual(new[] { d / 2 - 1, d / 2 - 1, d / 2 - 2, d / 2 - 2 }, work.Skip(8), WorkStatus());
                }
                if ((d - 100) % 30 == 0)
                {
                    if (previous != null) for (int i = 0; i < work.Length; i++) Assert.AreEqual(15, work[i] - previous[i], WorkStatus());
                    previous = work;
                }
                if (reload && d < end && checkpoints.Contains(d))
                {
                    Reload();
                    Assert.AreEqual(total, Money());
                }
            }
        }
    }
}
