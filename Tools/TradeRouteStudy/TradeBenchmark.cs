using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed partial class TradeFoundingTests
    {
        // Each seed runs in its own process. A refused founding, unlike a
        // broken invariant, is a result and must survive to the final row.
        [Test]
        public void BenchmarkEndurance()
        {
            int seed = int.Parse(Environment.GetEnvironmentVariable("STUDY_SEEDS"));
            int end = int.Parse(Environment.GetEnvironmentVariable("STUDY_DAYS"));
            bool reload = Environment.GetEnvironmentVariable("STUDY_HISTORY") != "continuous";
            Open(seed, false, 50, true, renewable: true);
            bool export = Environment.GetEnvironmentVariable("STUDY_EXPORT_SESSION") == "1";
            RecordNetwork(seed, 0, end, reload, ".", export);
            if (Environment.GetEnvironmentVariable("STUDY_TEST_RECOVERY") == "1")
                RecoverySweep(0, seed);
        }

#if UNITY_EDITOR
        // Copy this fixture and TradeRenewalStudy.cs only to a private
        // EditMode project. Input consists solely of generated study worlds.
        static IEnumerable<int> StudyWorlds() =>
            Environment.GetEnvironmentVariable("STUDY_SEEDS").Split(',').Select(int.Parse);

        [TestCaseSource(nameof(StudyWorlds))]
        public void BenchmarkUnityContinue(int seed)
        {
            string source = Path.Combine(Environment.GetEnvironmentVariable("STUDY_INPUT"), seed.ToString());
            string output = Directory.CreateDirectory(Path.Combine(
                Environment.GetEnvironmentVariable("STUDY_OUTPUT"), seed.ToString())).FullName;
            int end = int.Parse(Environment.GetEnvironmentVariable("STUDY_DAYS"));
            scope.Seed(seed);
            TraderPart.Rng = null;
            using var stream = File.OpenRead(Path.Combine(source, "benchmark.session"));
            var restored = GameSessionState.Load(new SaveReader(stream, scope.Factory));
            player = restored.Player;
            map = restored.ZoneManager;
            clock = restored.TurnManager;
            TurnManager.World = world = restored.World;
            SettlementRuntime.ActiveZone = map.ActiveZone;
            Assert.AreEqual(seed, map.WorldSeed);
            Assert.AreEqual((end - 10) * RenewalDay - 1, clock.TickCount);
            Assert.AreEqual(1, world.GetIntProperty("TradeRenewal"));
            RecordNetwork(seed, end - 10, end, false, output, false);
        }
#endif

        void RecordNetwork(int seed, int start, int end, bool reload, string output, bool export)
        {
            long opening = Money();
            StreamWriter Journal(string name) => new StreamWriter(Path.Combine(output, name + ".csv")) { AutoFlush = true };
            using var visits = Journal("routes");
            using var cash = Journal("accounts");
            using var days = Journal("worlds");
            using var stocks = Journal("stocks");
            using var intake = Journal("intake");
            intake.WriteLine("seed,day,staffed,animals,breeders,births,culled,gathered,held,preserved,gateClosed,paid,sold");
            using var pans = Journal("saltworks");
            pans.WriteLine("seed,day,staffed,brineSupplied,brineLeft,dried,ready,gathered,carried,sold,received,consumed");
            using var curing = Journal("curing");
            curing.WriteLine("seed,day,staffed,animals,breeders,births,culled,gathered,drying,dried,sold,gateClosed");
            visits.WriteLine("seed,day,service,windows,dispatch,accepted,home,used,back,backUsed,hold,seller,buyer,porter,stock,retain,target,tickets,completed,returnsDue,price,wages,returnPrice,returnWages,waitSince");
            cash.WriteLine("seed,day,role,id,wallet,spendable,escrow,weight,meals,tableIncome");
            days.WriteLine("seed,day,tick,advanceMS,zones,appointments,live,archived,drams,change,watchBookings,discounts,roasts,reclaimed,oilBatches,inkBatches,spikeBatches,oilHarvest,pulpHarvest,resinHarvest,meatHarvest,saltHarvest,fruitHarvest,fruitHeld,travelling");
            stocks.WriteLine("seed,day,owners,objects,units,changedBalances,netUnits,inputChanges,active,customerFees,unfilledTickets,cancellations,waitingRations,heldByTally");
            // Compare individual quantities by owner and blueprint. Two
            // different lots of the same product can fulfill the same role.
            Dictionary<(string owner, string goods), int> settled = null;
            var checkpoints = new[] { 0, 30, 100, 3640 }
                .Concat(Enumerable.Range(1, end / 365).Select(year => year * 365)).ToArray();
            var schedule = checkpoints.Concat(new[] { 60, 90, 102, 104, 110, 120, 1094, end })
                .Concat(Enumerable.Range(0, end / 30 + 1).Select(i => 100 + 30 * i));
            if (export || start > 0) schedule = schedule.Append(end - 10);
            foreach (var day in schedule.Where(n => n >= start && n <= end).Distinct().OrderBy(n => n))
            {
                var timer = System.Diagnostics.Stopwatch.StartNew();
                if (day > start) clock.AdvanceClock(day * RenewalDay - 1 - clock.TickCount);
                timer.Stop();
                string at = $"{seed},{day}";
                var lines = world.Parts.OfType<TradeServicePart>().ToArray();
                var swap = world.GetPart<BarterCircuitPart>();
                var customers = new HashSet<Entity>();
                var shops = lines.SelectMany(s => new[] { s.Home, s.Away }).Concat(new[] { swap?.Away, swap?.Home })
                    .Where(s => s != null).Distinct().ToArray();
                var jobs = shops.SelectMany(s => s.Parts.OfType<PaidCounterWorkPart>()).ToArray();
                var recent = shops.SelectMany(s => s.Parts.OfType<CommercialOrderPart>()).ToArray();
                var books = shops.SelectMany(s => s.Parts.OfType<CommercialHistoryPart>()).ToArray();
                int Used(string use) => use == null ? 0 : books.Where(b => b.Purpose == use).Sum(b => b.Count)
                    + recent.Count(o => o.Purpose == use && o.Phase == CommercialPhase.Accepted && o.UsedAt >= 0);
                int Accepted(string use) => use == null ? 0 : books.Where(b => b.Purpose == use).Sum(b => b.Count)
                    + recent.Count(o => o.Purpose == use && o.Phase == CommercialPhase.Accepted);
                int Paid(string use, bool wage) => use == null ? 0 : books.Where(b => b.Purpose == use).Sum(b => wage ? b.Wages : b.Purchases)
                    + recent.Where(o => o.Purpose == use && o.Phase == CommercialPhase.Accepted).Sum(o => wage ? o.Wage : o.Price);
                foreach (var spec in TradeFounding.Lines)
                {
                    string prefix = at + "," + spec.Name;
                    var line = lines.SingleOrDefault(l => l.ServiceID == spec.Name);
                    if (line != null)
                    {
                        string a = line.Use, b = line.ReturnUse;
                        var demand = ShopSupplyPart.Find(line.Away, a);
                        var job = jobs.SingleOrDefault(j => j.Use == a);
                        var stock = CommercialStock.Read(line.Home, demand.Goods);
                        int home = Accepted(a) - (line.Worker.GetPart<JourneyPart>()?.WorkID == line.LastOrderID
                            && recent.Any(o => o.OrderID == line.LastOrderID && o.Phase == CommercialPhase.Accepted) ? 1 : 0);
                        visits.WriteLine($"{prefix},{line.Windows},{line.Departures},{Accepted(a)},{home},{Used(a)},{Accepted(b)},{Used(b)},{line.Hold},"
                            + $"{line.Home.ID},{line.Away.ID},{line.Worker.ID},{stock.Ordinary},{stock.Retained},{demand.Target},{job?.Tickets},{job?.Completed},"
                            + $"{Accepted(b)-Used(b)},{Paid(a,false)},{Paid(a,true)},{Paid(b,false)},{Paid(b,true)},{line.WaitingSince}");
                    }
                    else if (swap?.RoadID == spec.Name)
                    {
                        var market = swap.Away.GetPart<BarterDemandPart>();
                        var stage = swap.Home.GetPart<ForwardStockPart>();
                        int count = stage.Returns;
                        visits.WriteLine($"{prefix},{swap.Windows},{swap.Departures},{market.Received},{count},{market.Consumed},{count},{Used(stage.Onward)},{swap.Hold},"
                            + $"{swap.Home.ID},{swap.Away.ID},{swap.Worker.ID},{Units(swap.Away,market.Offers)},{market.Retain},1,{market.Received},{market.Consumed},"
                            + $"{count-Used(stage.Onward)},0,{count*swap.Wage},0,0,{swap.WaitingSince}");
                    }
                    else
                    {
                        string hold = world.GetProperty("RoadHold:" + spec.Name, "not-enrolled");
                        visits.WriteLine($"{prefix},0,0,0,0,0,0,0,{hold},,,,,,,,,0,0,0,0,0,-1");
                    }
                }
                void RecordCash(Entity actor, string role)
                {
                    if (actor == null || !customers.Add(actor)) return;
                    var tables = actor.Parts.OfType<ArrivalMealPart>();
                    cash.WriteLine($"{at},{role},{Cash(actor)},{actor.GetPart<InventoryPart>().GetCarriedWeight()},"
                        + $"{tables.Sum(t => t.Meals)},{tables.Sum(t => t.Earned)}");
                }
                foreach (var shop in shops)
                {
                    RecordCash(shop, shop.SpatialZone.ZoneID);
                    if (shop.GetPart<LocalSupplyPart>() is { } local) RecordCash(local.Worker, local.Goods);
                }
                foreach (var line in lines) RecordCash(line.Worker, "porter");
                RecordCash(swap?.Worker, "porter");
                foreach (var seller in world.Parts.OfType<MarketSupplyPart>()) RecordCash(seller.Seller, seller.Goods);
                var kitchen = world.GetPart<FieldKitchenPart>();
                var client = world.GetPart<PreservationPart>();
                RecordCash(kitchen?.Cook, "kitchen");
                RecordCash(client?.Customer, "intake");
                var watch = world.GetPart<WatchCommissionPart>();
                if (watch != null) foreach (var guard in watch.Roster) RecordCash(guard, "watch");
                var crops = world.Parts.OfType<GatheringShiftPart>();
                var owners = customers.Concat(crops.Select(s => s.Source)).Distinct().ToArray();
                var held = new Dictionary<(string owner, string goods), int>();
                int objects = 0;
                foreach (var owner in owners)
                {
                    if (owner.GetPart<InventoryPart>() is not { } pack) continue;
                    foreach (var item in pack.Objects)
                    {
                        objects++;
                        var key = (owner.ID, item.BlueprintName);
                        held.TryGetValue(key, out int prior);
                        held[key] = prior + BarterDeal.Units(item);
                    }
                }
                if (day == 130 || (start > 0 && day == start)) settled = held;
                var reference = settled ?? held;
                int changed = 0, net = 0, absolute = 0;
                foreach (var key in reference.Keys.Union(held.Keys))
                {
                    reference.TryGetValue(key, out int before);
                    held.TryGetValue(key, out int now);
                    if (before == now) continue;
                    changed++;
                    net += now - before;
                    absolute += Math.Abs(now - before);
                }
                var tally = shops.SingleOrDefault(s => s.HasPart<ForwardStockPart>());
                var waiting = tally?.GetPart<ForwardStockPart>().Waiting;
                bool custody = waiting?.Cargo != null && waiting.Cargo.ID == waiting.LotID
                    && waiting.Cargo.GetPart<PhysicsPart>()?.InInventory == tally && BarterDeal.Units(waiting.Cargo) == 1;
                stocks.WriteLine($"{at},{owners.Length},{objects},{held.Values.Sum()},{changed},{net},{absolute},"
                    + $"{world.Parts.OfType<IWorldAppointment>().Count(a => a.Due >= 0)},{jobs.Sum(j => j.Earned)},"
                    + $"{jobs.Sum(j => j.Tickets - j.Completed)},{books.Sum(b => b.Cancellations)},{(waiting == null ? 0 : 1)},{(custody ? 1 : 0)}");
                int Harvest(string goods) => crops.Where(s => s.Goods == goods).Sum(s => s.Crop.Gathered);
                int Batches(string goods) => shops.SelectMany(s => s.Parts.OfType<LocalSupplyPart>()).Where(l => l.Goods == goods).Sum(l => l.BatchesMade);
                int fruit = crops.Where(s => s.Goods == "Starapple").Sum(s => Units(s.Source, s.Goods));
                long money = Money();
                days.WriteLine($"{at},{clock.TickCount},{timer.ElapsedMilliseconds},{map.CachedZones.Count},{world.Parts.OfType<IWorldAppointment>().Count()},"
                    + $"{recent.Length},{books.Sum(b=>b.Count)},{money},{money-opening},{watch?.Bookings ?? 0},{client?.Counter.GetPart<RepeatCustomerPart>()?.Discounts ?? 0},"
                    + $"{kitchen?.Roasts ?? 0},{kitchen?.Reclaimed ?? 0},{Batches("LampOil")},{Batches("InkVial")},{Batches("IronSpikeComponent")},"
                    + $"{Harvest("FrogOil")},{Harvest("SootrootPulp")},{Harvest("PitchpodResin")},{Harvest("RawMeat")},{Harvest("PaleSalt")},{Harvest("Starapple")},{fruit},"
                    + $"{world.GetPart<JourneySchedulePart>().Workers.Count}");
                Assert.AreEqual(opening, money, at);
                string RabbitStock(Entity keeper, int batches)
                {
                    var run = crops.SingleOrDefault(s => s.Worker == keeper && s.Goods == "RawMeat");
                    if (run?.Source.GetPart<BreedingPenPart>() is not { } rabbits)
                        return $"{at},0,0,0,0,0,0,0,{batches},";
                    var stock = run.Source.GetPart<TendedPenPart>().Stock().ToArray();
                    int heldRaw = Units(keeper, run.Goods), taken = run.Crop.Gathered;
                    int breeders = stock.Count(a => a.HasTag("Breeder"));
                    bool shut = run.Source.GetPart<DoorPart>().IsClosed;
                    Assert.AreEqual(2, breeders, at);
                    Assert.AreEqual(3 + rabbits.Births - rabbits.Culled, stock.Length, at);
                    Assert.AreEqual(rabbits.Culled, taken, at);
                    Assert.AreEqual(batches + heldRaw, taken, at);
                    return $"{at},1,{stock.Length},{breeders},{rabbits.Births},{rabbits.Culled},{taken},{heldRaw},{batches},{shut}";
                }
                var charge = client?.Counter.GetPart<PaidCounterWorkPart>();
                var sale = client == null ? null : LocalExportPart.Find(client.Counter, client.Sale);
                intake.WriteLine($"{RabbitStock(client?.Customer, client?.Batches ?? 0)},{charge?.Completed ?? 0},{sale?.Sold ?? 0}");
                if (client?.Rack != null)
                {
                    Assert.AreEqual(client.Batches, charge.Completed, at);
                    Assert.AreEqual(client.Batches, sale.Sold, at);
                    Assert.AreEqual(charge.LastLotID, sale.LastInput, at);
                }
                var gate = map.GetZone(TradeFounding.Sill).GetReadOnlyEntitiesWithPart<BreedingPenPart>()
                    .SingleOrDefault(g => g.GetPart<TendedPenPart>().Species == "DomesticRabbit");
                if (gate != null)
                {
                    var herd = gate.GetPart<BreedingPenPart>();
                    var stock = gate.GetPart<TendedPenPart>().Stock().ToList();
                    var job = world.GetPart<LocalDryingPart>();
                    int raw = gate.GetPart<LocalYieldPart>()?.Gathered ?? 0;
                    int drying = Units(job?.Rack, "RawMeat"), made = job?.Batches ?? 0;
                    int sold = job == null ? 0 : Supply.Sold;
                    int breeders = stock.Count(a => a.HasTag("Breeder"));
                    bool shut = gate.GetPart<DoorPart>().IsClosed;
                    curing.WriteLine($"{at},{(job == null ? 0 : 1)},{stock.Count},{breeders},{herd.Births},{herd.Culled},{raw},{drying},{made},{sold},{shut}");
                    Assert.AreEqual(2, breeders, at);
                    Assert.AreEqual(3 + herd.Births - herd.Culled, stock.Count, at);
                    Assert.AreEqual(herd.Culled, raw, at);
                    Assert.AreEqual(raw, made + drying + Units(job?.Worker, "RawMeat"), at);
                    Assert.AreEqual(made, sold + Units(job?.Worker, "DriedMeat"), at);
                }
                if (world.GetPart<EvaporationCyclePart>() is { } cycle)
                {
                    var pan = cycle.Source;
                    var bed = pan.GetPart<EvaporationBedPart>();
                    var receipt = swap?.Away.GetPart<BarterDemandPart>();
                    var supply = world.Parts.OfType<MarketSupplyPart>().SingleOrDefault(m => m.Goods == "PaleSalt");
                    int left = pan.GetPart<LiquidPoolPart>().Volume, ready = bed.Crusted ? 1 : 0;
                    int scraped = Harvest("PaleSalt"), carried = Units(supply?.Seller, "PaleSalt"), sold = supply?.Sold ?? 0;
                    pans.WriteLine($"{at},{(supply == null ? 0 : 1)},{bed.Supplied},{left},{bed.Dried},{ready},{scraped},{carried},{sold},{receipt?.Received ?? 0},{receipt?.Consumed ?? 0}");
                    Assert.AreEqual(bed.Supplied, left + bed.Dried * bed.Charge, at);
                    Assert.AreEqual(bed.Dried, scraped + ready, at);
                    Assert.AreEqual(scraped, sold + carried, at);
                    Assert.AreEqual(sold, receipt?.Consumed ?? 0, at);
                }
                if (export && day == end - 10)
                {
                    using var file = new FileStream(Path.Combine(output, "benchmark.session"), FileMode.CreateNew);
                    GameSessionState.Capture("benchmark", "study", map, clock, player, world: world).Save(new SaveWriter(file));
                }
                if (reload && day < end && checkpoints.Contains(day))
                {
                    Reload();
                    Assert.AreEqual(opening, Money(), at);
                }
            }
        }
    }
}
