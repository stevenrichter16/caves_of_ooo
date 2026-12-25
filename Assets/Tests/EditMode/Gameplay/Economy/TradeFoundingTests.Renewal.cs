using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed partial class TradeFoundingTests
    {
        const int RenewalDay = WorldClock.DayLengthTicks;

        [Test]
        public void HarvestRequiresAccessTimeLaborSpaceAndCommit()
        {
            Open(64, networkRounds: 1);
            var shop = service.Home;
            var maker = shop.GetPart<LocalSupplyPart>();
            var worker = maker.Worker;
            var pack = worker.GetPart<InventoryPart>();
            var shift = TradeFounding.Tend(world, maker.Station, worker, "frog run", "FrogOil", 2);
            var crop = shift.Crop;
            clock.AdvanceClock(2 * RenewalDay - 1);
            Assert.AreEqual(2, maker.BatchesMade);
            Assert.Zero(crop.Gathered);
            bool Pick() => BusinessAction.Try(t => crop.TryGather(worker, 2, clock.TickCount, t));
            Assert.False(BusinessAction.Try(t => crop.TryGather(shop, 2, clock.TickCount, t)));
            int capacity = pack.MaxWeight;
            pack.MaxWeight = 1;
            Assert.False(Pick());
            pack.MaxWeight = capacity;
            crop.Closed = true;
            Assert.False(Pick());
            crop.Closed = false;
            var hp = worker.GetStat("Hitpoints");
            int health = hp.BaseValue;
            hp.BaseValue = 0;
            Assert.False(Pick());
            hp.BaseValue = health;
            var zone = worker.SpatialZone;
            var spot = zone.GetEntityCell(worker);
            zone.RemoveEntity(worker);
            Assert.False(Pick());
            Assert.True(zone.AddEntity(worker, spot.X, spot.Y));
            Assert.True(BusinessAction.Try(t => WorkerCalendarPart.TryReserve(worker, "other", shop.ID,
                clock.TickCount, clock.TickCount + 100, t)));
            Assert.False(Pick());
            Assert.True(BusinessAction.Try(t => WorkerCalendarPart.TryRelease(worker, "other", shop.ID, t)));
            var funds = Money();
            Assert.False(BusinessAction.Try(t =>
            {
                Assert.True(crop.TryGather(worker, 2, clock.TickCount, t));
                t.BeforeCommit(() => false);
                return true;
            }));
            Assert.AreEqual(funds, Money());
            Assert.Zero(crop.RipeAt);
            Assert.Zero(crop.Gathered);
            Assert.IsEmpty(pack.Objects);
            Assert.True(Pick());
            Assert.False(BusinessAction.Try(t => crop.TryGather(worker, 4, clock.TickCount, t)));
            Reload();
            shift = world.GetPart<GatheringShiftPart>();
            Assert.AreEqual(2, shift.Crop.Gathered);
            Assert.AreEqual(3 * RenewalDay - 1, shift.Crop.RipeAt);
            clock.AdvanceClock(3 * RenewalDay);
            Assert.Greater(shift.Crop.Gathered, 2);
            Assert.Greater(service.Home.GetPart<LocalSupplyPart>().BatchesMade, 2);
        }

        [Test]
        public void BilateralWorkSurvivesBothOpeningKits()
        {
            Open(64);
            TradeFounding.RenewFirst(world, service);
            var funds = Money();
            int[] Balances() => new[]{ service.Home, service.Away, service.Worker,
                service.Home.GetPart<LocalSupplyPart>().Worker, service.Away.GetPart<LocalSupplyPart>().Worker }
                .Select(WorkEscrowPart.Spendable).ToArray();
            clock.AdvanceClock(4 * RenewalDay - 1);
            var opening = Balances();
            CollectionAssert.AreEqual(new[] { 200, 98, 2, 0, 0 }, opening);
            Reload();
            clock.AdvanceClock(76 * RenewalDay);
            Assert.AreEqual(40, service.Departures, Report());
            foreach (var counter in new[] { service.Home, service.Away })
            {
                Assert.AreEqual(40, counter.GetPart<PaidCounterWorkPart>().Completed);
                Assert.AreEqual(counter == service.Away ? 39 : 40, counter.GetPart<ArrivalMealPart>().Meals, counter.BlueprintName);
            }
            Assert.AreEqual(funds, Money());
            CollectionAssert.AreEqual(opening, Balances());
        }
        string WorkStatus()
        {
            var kitchen = world.GetPart<FieldKitchenPart>();
            string Info(Entity e) => e.ID + " " + TradeSystem.GetDrams(e) + " " + e.GetPart<InventoryPart>().GetCarriedWeight() + "/" + e.GetPart<InventoryPart>().MaxWeight;
            return Report() + "\n" + string.Join("\n", world.Parts.OfType<TradeServicePart>().Where(s => s.ReturnUse != null).Select(s =>
                $"{s.Use} {Info(s.Home)} > {Info(s.Away)} exports {LocalExportPart.Find(s.Away, s.ReturnUse)?.Sold} sales {world.Parts.OfType<LocalPurchasePart>().FirstOrDefault(p => p.Purpose == s.ReturnUse)?.Bought} tables {string.Join(",", s.Away.Parts.OfType<ArrivalMealPart>().Select(m => m.Meals))}")) +
                $"\nmetal {kitchen.Reclaimed} meals {kitchen.Roasts} cook {Info(kitchen.Cook)} " + string.Join(",", kitchen.Counter.Parts.OfType<PaidCounterWorkPart>().Select(j => j.Completed + "/" + j.Tickets));
        }

        [TestCase(1), TestCase(3)]
        public void EquipmentWorkAndActualReturnLoads(int rounds)
        {
            Open(64, networkRounds: rounds);
            TradeFounding.RenewWorkshops(world);
            var total = Money();
            for (int i = 1; i <= 12; i++)
            {
                clock.AdvanceClock(2 * RenewalDay - (i == 1 ? 1 : 0));
                var kitchen = world.GetPart<FieldKitchenPart>();
                var report = WorkStatus();
                Assert.AreEqual(total, Money());
                Assert.AreEqual(i > rounds ? i - 1 : i, kitchen.Reclaimed, report);
                // Gantry oil arrives during the second day.
                Assert.AreEqual(i - 1, kitchen.Roasts, report);
                foreach (var order in world.Parts.OfType<LocalPurchasePart>())
                    Assert.AreEqual(i - 1, order.Bought, report);
                if (i == 2) Reload();
            }
        }

        [Test]
        public void BothFoodMarketsTradeTheExactPreservedUnit()
        {
            Open(64, true, 2, true, renewable: true);
            var money = Money();
            string previous = null, earlier = null;
            for (int i = 1; i <= 16; i++)
            {
                clock.AdvanceClock(2 * RenewalDay - (i == 1 ? 1 : 0));
                var job = world.GetPart<PreservationPart>();
                var table = LocalExportPart.Find(job.Counter, job.Sale);
                var dinner = world.Parts.OfType<LocalPurchasePart>().Single(p => p.Goods == "DriedMeat");
                string report = WorkStatus() + $" served {job.Batches} sold {table.Sold} eaten {dinner.Bought}";
                Assert.AreEqual(money, Money(), report);
                Assert.AreEqual(i, job.Batches, report);
                Assert.AreEqual(i, table.Sold);
                Assert.AreEqual(i / 4, job.Counter.GetPart<RepeatCustomerPart>().Discounts);
                Assert.AreEqual(88, TradeSystem.GetDrams(job.Counter), report);
                if (i > 2) Assert.AreEqual(earlier, dinner.LastLot, report);
                earlier = previous;
                previous = table.Lot.ID;
                if (i == 3) Reload();
            }
        }
        [Test]
        public void RetailCanSellAnotherServingWithoutTakingACommissionedLot()
        {
            Open(64, true, 2, false, renewable: true);
            clock.AdvanceClock(2 * RenewalDay - 1);
            var work = world.GetPart<PreservationPart>();
            var counter = work.Counter;
            var serving = LocalExportPart.Find(counter, work.Sale).Lot;
            Meet(counter);
            var purse = Money();
            Assert.True(EarnedStockPart.Committed(counter, serving));
            Assert.False(TradeSystem.GetTraderStock(counter).Contains(serving));
            Assert.False(TradeSystem.BuyFromTrader(player, counter, serving));
            var extra = scope.Factory.CreateEntity(serving.BlueprintName);
            Assert.True(counter.GetPart<InventoryPart>().AddObject(extra));
            Assert.AreEqual(1, BarterDeal.Units(serving));
            Assert.True(TradeSystem.GetTraderStock(counter).Contains(extra));
            Assert.True(TradeSystem.BuyFromTrader(player, counter, extra, out var reason), reason);
            Assert.AreEqual(purse, Money());
            Reload();
            clock.AdvanceClock(4 * RenewalDay);
            Assert.AreEqual(serving.ID, world.Parts.OfType<LocalPurchasePart>().Single(p => p.Goods == "DriedMeat").LastLot);
        }

        [TestCase("interruption"), TestCase("scarcity"), TestCase("supply"), TestCase("legacy"), TestCase("veto")]
        public void RenewableControls(string trial)
        {
            Open(64, true, 2, true, renewable: trial != "legacy");
            var total = Money();
            var spike = Line(TradeFounding.SpikeRoad);
            var schedule = world.GetPart<JourneySchedulePart>();
            if (trial == "legacy")
            {
                Reload();
                Assert.IsNull(world.GetPart<FieldKitchenPart>());
                clock.AdvanceClock(14 * RenewalDay - 1);
                var count = Line(TradeFounding.FirstRoad).Departures;
                Reload();
                Assert.False(TradeFounding.Enroll(map, clock, world, true, 50, true));
                Assert.IsNull(world.GetPart<GatheringShiftPart>());
                clock.AdvanceClock(4 * RenewalDay);
                Assert.AreEqual(count, Line(TradeFounding.FirstRoad).Departures);
            }
            if (trial == "interruption")
            {
                Assert.True(TradeOperations.SetEnabled(world, spike.ServiceID, false));
                clock.AdvanceClock(6 * RenewalDay - 1);
                Assert.Zero(spike.Departures);
                Assert.AreEqual(ServiceHold.Paused, spike.Hold);
                Assert.True(TradeOperations.SetEnabled(world, spike.ServiceID, true));
                clock.AdvanceClock(2 * RenewalDay);
                Assert.AreEqual(1, spike.Departures);
                schedule.StopNewDepartures = true;
                int count = service.Departures;
                clock.AdvanceClock(60 * RenewalDay);
                Assert.AreEqual(count, service.Departures);
                Assert.AreEqual(1, spike.Departures);
                schedule.StopNewDepartures = false;
                Assert.True(world.GetPart<EstablishedRoadPart>().TryGet(spike.RoadID, out var road));
                var at = road.Outward[15];
                var wall = scope.Factory.CreateEntity("Wall");
                Assert.True(map.GetZone(at.ZoneID).AddEntity(wall, at.X, at.Y));
                clock.AdvanceClock(4 * RenewalDay);
                Assert.AreEqual(ServiceHold.Passage, spike.Hold, WorkStatus());
                Assert.AreEqual(1, spike.Departures);
                Reload();
                spike = Line(TradeFounding.SpikeRoad);
                var zone = map.GetZone(at.ZoneID);
                zone.RemoveEntity(zone.GetCell(at.X, at.Y).Objects.Single(i => i.ID == wall.ID));
                clock.AdvanceClock(2 * RenewalDay);
                Assert.AreEqual(2, spike.Departures, WorkStatus());
                clock.AdvanceClock(12 * RenewalDay);
                Assert.AreEqual(8, spike.Departures, WorkStatus());
                Assert.Greater(world.GetPart<FieldKitchenPart>().Roasts, 4, WorkStatus());
            }
            if (trial == "scarcity")
            {
                var maker = spike.Home.GetPart<LocalSupplyPart>();
                var pack = maker.Worker.GetPart<InventoryPart>();
                var tool = pack.Objects.Single(i => i.BlueprintName == "Warhammer");
                Assert.True(pack.RemoveObject(tool));
                var crop = world.Parts.OfType<GatheringShiftPart>().Single(s => s.Goods == "FrogOil").Crop;
                crop.Closed = true;
                clock.AdvanceClock(8 * RenewalDay - 1);
                Assert.Zero(maker.BatchesMade);
                Assert.AreEqual(ServiceHold.NoSurplus, spike.Hold);
                Assert.AreEqual(ServiceHold.NoSurplus, service.Hold);
                Assert.Zero(crop.Gathered);
                Assert.True(pack.AddRetrievedObject(tool));
                var blank = pack.Objects.First(i => i.BlueprintName == "RecoveredIronBlank");
                var reserved = new CommercialLotPart { OrderID = "protected" };
                blank.AddPart(reserved);
                clock.AdvanceClock(RenewalDay);
                Assert.Zero(maker.BatchesMade);
                blank.RemovePart(reserved);
                crop.Closed = false;
                var oil = service.Home.GetPart<LocalSupplyPart>();
                var bench = oil.Station;
                var cell = bench.SpatialZone.GetEntityCell(bench);
                bench.SpatialZone.RemoveEntity(bench);
                int made = oil.BatchesMade;
                clock.AdvanceClock(3 * RenewalDay);
                Assert.AreEqual(made, oil.BatchesMade);
                Assert.True(oil.Worker.SpatialZone.AddEntity(bench, cell.X, cell.Y));
                Assert.True(bench.ApplyEffect(new BrokenEffect()));
                clock.AdvanceClock(2 * RenewalDay);
                Assert.AreEqual(made, oil.BatchesMade);
                Assert.True(bench.RemoveEffect<BrokenEffect>());
                Reload();
                clock.AdvanceClock(12 * RenewalDay);
                Assert.Greater(Line(TradeFounding.FirstRoad).Departures, 4, WorkStatus());
                Assert.Greater(world.GetPart<FieldKitchenPart>().Roasts, 3, WorkStatus());
            }
            if (trial == "supply")
            {
                clock.AdvanceClock(Supply.NextTick - WorldClock.BandLengthTicks);
                int wallet = TradeSystem.GetDrams(player);
                var unit = scope.Factory.CreateEntity("DriedMeat");
                Assert.True(player.GetPart<InventoryPart>().AddObject(unit));
                Meet(Supply.Buyer);
                Assert.True(Respond(SupplyAction("accept")));
                Assert.True(Respond(SupplyAction("deliver")));
                Assert.AreEqual(wallet + 5, TradeSystem.GetDrams(player));
                clock.AdvanceClock(Supply.NextTick - clock.TickCount);
                Assert.AreEqual(1, Supply.Sold);
                Assert.Zero(TradeSystem.GetDrams(Supply.Seller));
                var counter = world.GetPart<PreservationPart>().Counter;
                int before = TradeSystem.GetDrams(counter);
                TradeSystem.SetDrams(counter, 0);
                TraderRestockSystem.RestockZone(counter.SpatialZone, clock.TickCount);
                Assert.Zero(TradeSystem.GetDrams(counter));
                TradeSystem.SetDrams(counter, before);
                // Unrelated residents have their own retail rules.
                total = Money();
                Reload();
                Assert.AreEqual(player.ID, Supply.Buyer.GetPart<MarketRequestPart>().LastProviderID);
                Assert.AreEqual(wallet + 5, TradeSystem.GetDrams(player));
            }
            if (trial == "veto")
            {
                clock.AdvanceClock(2 * RenewalDay - 1);
                var kitchen = world.GetPart<FieldKitchenPart>();
                var food = LocalExportPart.Find(kitchen.Counter, kitchen.FoodExport);
                var torch = kitchen.Cook.GetPart<InventoryPart>().Objects.First(i => i.HasPart<FuelPart>()).GetPart<FuelPart>();
                var hp = torch.FuelMass;
                var work = kitchen.Counter.Parts.OfType<PaidCounterWorkPart>().Single(j => j.Use == kitchen.Heating);
                int tickets = work.Tickets;
                int cash = TradeSystem.GetDrams(kitchen.Counter);
                TradeSystem.SetDrams(kitchen.Counter, 0);
                Assert.False(BusinessAction.Try(t => kitchen.Roast(clock.TickCount, t)));
                TradeSystem.SetDrams(kitchen.Counter, cash);
                Assert.False(BusinessAction.Try(t =>
                {
                    Assert.True(kitchen.Roast(clock.TickCount, t), WorkStatus());
                    t.BeforeCommit(() => false);
                    return true;
                }));
                Assert.AreEqual(hp, torch.FuelMass);
                Assert.AreEqual(tickets, work.Tickets);
                Assert.Zero(food.Sold);
                Assert.Zero(kitchen.Roasts);
                Assert.True(BusinessAction.Try(t => kitchen.Roast(clock.TickCount, t)));
                Assert.False(BusinessAction.Try(t => kitchen.Roast(clock.TickCount, t)));
                Assert.AreEqual(1, food.Sold);
            }
            Assert.AreEqual(total, Money());
        }
        [TestCase(true), TestCase(false)]
        public void OneLocalCropWithOrWithoutAnObserver(bool present)
        {
            Open(64, true, 1, false, renewable: true);
            foreach (var line in TradeFounding.Lines)
                Assert.True(TradeOperations.SetEnabled(world, line.Name, false));
            GatheringShiftPart Oil() => world.Parts.OfType<GatheringShiftPart>().Single(s => s.Goods == "FrogOil");
            var shift = Oil();
            world.Parts.OfType<CounterSchedulePart>().Single(c => c.Client == shift.Worker).Paused = true;
            if (present)
            {
                // Stand beside the approach without blocking the keeper.
                var zone = shift.Source.SpatialZone;
                var at = zone.GetEntityCell(shift.Source);
                var pen = shift.Source.GetPart<TendedPenPart>();
                var approach = pen.Approach(at);
                var spot = zone.GetCell(approach.X + pen.InwardY, approach.Y - pen.InwardX);
                Assert.True(LocalPorterPart.ClearStep(player, zone, spot));
                Assert.True(player.SpatialZone.TryTransferEntityTo(player, zone, spot.X, spot.Y));
                map.SetActiveZone(zone);
                SettlementRuntime.ActiveZone = zone;
                at.IsVisible = at.Explored = true;
            }
            var pack = shift.Worker.GetPart<InventoryPart>();
            Assert.Zero(shift.Crop.Gathered);
            // One supplied gourd fills half of tomorrow's order.
            Assert.True(pack.AddRetrievedObject(scope.Factory.CreateEntity("FrogOil")));
            long money = Money();
            int zones = map.CachedZones.Count;
            clock.AdvanceClock(shift.NextTick - clock.TickCount);
            Assert.Zero(shift.Crop.Gathered);
            Assert.True(shift.Worker.HasPart<JourneyPart>());
            clock.AdvanceClock(RenewalDay / 3);
            Assert.False(shift.Worker.HasPart<JourneyPart>());
            Assert.AreEqual(1, shift.Crop.Gathered);
            Assert.AreEqual(2, pack.Objects.Count(i => i.BlueprintName == "FrogOil"));
            Reload();
            var crop = Oil().Crop;
            Assert.AreEqual(1, crop.Gathered);
            Assert.False(BusinessAction.Try(t => crop.TryGather(Oil().Worker, 4, clock.TickCount, t)));
            if (present)
            {
                var underground = map.CachedZones["Overworld.10.10.1"];
                Assert.True(player.SpatialZone.TryTransferEntityTo(player, underground, 2, 2));
                map.SetActiveZone(underground);
                SettlementRuntime.ActiveZone = underground;
            }
            clock.AdvanceClock(200 * RenewalDay);
            Assert.AreEqual(1, crop.Gathered);
            Assert.AreEqual(money, Money());
            Assert.AreEqual(zones, map.CachedZones.Count);
        }

        sealed class SeatAtOnce : System.Random
        {
            public override int Next(int n) => 0;
        }

        [TestCase(true, true)]
        [TestCase(true, false)]
        [TestCase(false, true)]
        [TestCase(false, false)]
        public void AWaitingFieldOrderKeepsTheMerchantNearTheCustomer(bool hired, bool seated)
        {
            var room = new Zone("Overworld.7.8.0");
            var shop = scope.Factory.CreateEntity("Merchant");
            var buyer = FieldEquipmentOrderPart.Prepare(scope.Factory, 0, 1, 20);
            var seat = scope.Factory.CreateEntity("Chair");
            Assert.True(room.AddEntity(buyer, 9, 10));
            Assert.True(room.AddEntity(shop, seated ? 22 : 10, 10));
            Assert.True(room.AddEntity(seat, 22, 10));
            TurnManager.World = world = new Entity { ID = "work" };
            var service = new PaidCounterWorkPart { Use = TradeFounding.LampRefill, Customer = buyer, Tickets = 1, Fee = 20 };
            shop.AddPart(service);
            world.AddPart(new EquipmentAppointmentPart { Kind = FieldWorkKind.Refill,
                Merchant = shop, Customer = buyer, Use = service.Use, NextTick = hired ? 11999 : -1 });
            var brain = shop.GetPart<BrainPart>();
            brain.CurrentZone = room;
            brain.Staying = true;
            brain.StartingCellX = 10;
            brain.StartingCellY = 10;
            brain.Rng = new SeatAtOnce();
            brain.ClearGoals();
            brain.PushGoal(new BoredGoal());
            var chair = seat.GetPart<ChairPart>();
            if (seated)
            {
                chair.Occupant = shop;
                chair.Occupied = true;
                Assert.True(shop.ApplyEffect(new SittingEffect(seat)));
            }
            brain.PeekGoal().TakeAction();
            Assert.AreEqual(!hired, chair.Occupied);
            if (seated && hired)
            {
                Assert.False(shop.HasEffect<SittingEffect>());
                Assert.AreEqual(22, room.GetEntityCell(shop).X);
                if (brain.PeekGoal() is BoredGoal) brain.PeekGoal().TakeAction();
                Assert.IsInstanceOf<MoveToGoal>(brain.PeekGoal());
            }
        }

        [Test]
        public void ExamineSeparatesARefillFromTheFuelLeftAfterLunch()
        {
            Open(64, true, 3, true, renewable: true);
            string Read(bool full)
            {
                var kitchen = world.GetPart<FieldKitchenPart>();
                var order = kitchen.Cook.GetPart<FieldEquipmentOrderPart>();
                return order.DescribeState(new DescribeContext { Owner = kitchen.Cook, Full = full });
            }
            Assert.That(Read(true), Does.Contain("lamp oil").And.Contain("merchant"));
            Assert.That(Read(false), Does.Not.Contain("lamp oil"));
            Assert.That(Read(true), Does.Not.Contain("roast"));
            clock.AdvanceClock(RenewalDay * 2 + 100);
            var k = world.GetPart<FieldKitchenPart>();
            var paid = k.Counter.Parts.OfType<PaidCounterWorkPart>().Single(p => p.Use == k.Heating);
            Assert.AreEqual(1, paid.Completed, WorkStatus());
            Assert.AreEqual(1, k.Roasts, WorkStatus());
            Reload();
            Assert.That(Read(true), Does.Contain("Torch fuel 0/").And.Contain("1 refill").And.Contain("1 roast"));
            Assert.That(Read(false), Does.Not.Contain("roast"));
        }

        [TestCase("equipment")]
        [TestCase("intake")]
        [TestCase("seller")]
        public void ACustomerStartsWellAndADoseOnlyReplacesLostHealth(string role)
        {
            Open(64, true, 3, true, renewable: true);
            var clients = role == "equipment" ? new[] { world.GetPart<FieldKitchenPart>().Cook }
                : role == "intake" ? new[] { world.GetPart<PreservationPart>().Customer }
                : world.Parts.OfType<MarketSupplyPart>().Select(s => s.Seller).ToArray();
            Assert.IsNotEmpty(clients);
            foreach (var buyer in clients)
            {
                var tile = Meet(buyer);
                var hp = buyer.GetStat("Hitpoints");
                void Dose()
                {
                    var flask = scope.Factory.CreateEntity("HealingTonic");
                    ThrowPayloadResolver.Resolve(player, flask, buyer.SpatialZone, tile, buyer, tile,
                        true, new System.Random(88), "customer-care");
                }
                Assert.AreEqual(20, hp.Value);
                Dose();
                Assert.AreEqual(20, hp.Value, buyer.GetDisplayName());
                Assert.AreEqual(20, hp.Max);
                hp.BaseValue -= 3;
                Dose();
                Assert.AreEqual(20, hp.Value);
            }
        }

        [Test]
        public void KitchenNeedsTheOriginalPryAndLeavesTheRepairedCaseIntact()
        {
            Open(64, true, 1, false, renewable: true);
            var kitchen = world.GetPart<FieldKitchenPart>();
            var pack = kitchen.Cook.GetPart<InventoryPart>();
            clock.AdvanceClock(RenewalDay - 1);
            var box = pack.Objects.Single(i => i.HasPart<ContainerPart>());
            var contents = box.GetPart<ContainerPart>();
            var pry = pack.Objects.Single(i => i.BlueprintName == "IronSpikeComponent");
            Assert.False(contents.IsLocked);
            Assert.AreEqual(pry.ID, box.GetPart<RepairablePart>().RepairCauseID);
            var token = scope.Factory.CreateEntity("Starapple");
            contents.AddItem(token);
            Assert.True(contents.Contents.Contains(token));
            var guard = new CommercialLotPart { OrderID = "reserved" };
            pry.AddPart(guard);
            clock.AdvanceClock(2 * RenewalDay);
            Assert.Zero(kitchen.Reclaimed);
            Assert.True(pack.Objects.Contains(pry));
            pry.RemovePart(guard);
            Reload();
            clock.AdvanceClock(10 * RenewalDay);
            kitchen = world.GetPart<FieldKitchenPart>();
            Assert.Greater(kitchen.Reclaimed, 1, WorkStatus());
            pack = kitchen.Cook.GetPart<InventoryPart>();
            var saved = pack.Objects.Single(i => i.ID == box.ID);
            Assert.False(saved.GetPart<ContainerPart>().IsLocked);
            Assert.AreEqual(token.ID, saved.GetPart<ContainerPart>().Contents.Single().ID);
            Assert.AreEqual(pry.ID, saved.GetPart<RepairablePart>().RepairCauseID);
        }

        [TestCase(true), TestCase(false)]
        public void AWaitingReturnCanHireAnEmptyOutwardWalk(bool cancel)
        {
            Open(64, true, 3, true, renewable: true);
            long money = Money();
            clock.AdvanceClock(20 * RenewalDay - 1);
            Assert.True(TradeOperations.SetEnabled(world, TradeFounding.IntakeRoad, false));
            clock.AdvanceClock(30 * RenewalDay);
            Assert.True(TradeOperations.SetEnabled(world, TradeFounding.IntakeRoad, true));

            // Observe the first commissioned pickup on the stranded chain.
            TradeServicePart pickup = null;
            for (int i = 0; i < 12 && pickup == null; i++)
            {
                var next = new[] { Line(TradeFounding.RationRoad), Line(TradeFounding.IntakeRoad) }
                    .OrderBy(l => l.NextTick).First();
                int departures = next.Departures;
                clock.AdvanceClock(next.NextTick - clock.TickCount);
                if (next.Worker.GetPart<FreightStopsPart>() is not { PickupOnly: true }) continue;
                Assert.AreEqual(departures, next.Departures);
                pickup = next;
            }
            Assert.NotNull(pickup, WorkStatus());
            var stops = pickup.Worker.GetPart<FreightStopsPart>();
            var sale = stops.Return;
            Assert.IsNull(stops.Outward);
            Assert.AreEqual(CommercialPhase.Reserved, sale.Phase);
            Assert.AreSame(pickup.Away, sale.Cargo.GetPart<PhysicsPart>().InInventory);
            Assert.AreEqual(sale.Cost, WorkEscrowPart.Find(pickup.Home, sale.OrderID).Amount);
            string key = sale.OrderID, lot = sale.LotID;
            Reload();
            pickup = Line(pickup.ServiceID);
            sale = FreightStopsPart.Order(pickup.Home, key);
            Assert.AreEqual(lot, sale.LotID);
            Assert.AreSame(sale, pickup.Worker.GetPart<FreightStopsPart>().Return);
            if (cancel)
            {
                Assert.True(TradeOperations.SetEnabled(world, pickup.ServiceID, false));
                Assert.AreEqual(CommercialPhase.Canceled, sale.Phase);
                Assert.AreSame(pickup.Away, sale.Cargo.GetPart<PhysicsPart>().InInventory);
                Assert.False(sale.Cargo.HasPart<CommercialLotPart>());
                Assert.True(TradeOperations.SetEnabled(world, pickup.ServiceID, true));
            }
            clock.AdvanceClock(2 * RenewalDay - 1);
            Assert.IsNull(WorkEscrowPart.Find(pickup.Home, key));
            if (!cancel)
            {
                Assert.AreEqual(CommercialPhase.Accepted, sale.Phase);
                Assert.Greater(sale.ReceivedAt, sale.CollectedAt);
            }
            int before = world.GetPart<PreservationPart>().Batches;
            clock.AdvanceClock(20 * RenewalDay);
            Assert.GreaterOrEqual(world.GetPart<PreservationPart>().Batches, before + 8, WorkStatus());
            Assert.AreEqual(money, Money());
        }
    }
}
