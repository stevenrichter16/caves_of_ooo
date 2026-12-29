using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed partial class TradeFoundingTests
    {
        GatheringShiftPart OilShift => world.Parts.OfType<GatheringShiftPart>().Single(s => s.Goods == "FrogOil");

        string[] CarriedOil() => OilShift.Worker.GetPart<InventoryPart>().Objects
            .Where(i => i.BlueprintName == "FrogOil").Select(i => i.ID).ToArray();

        [Test]
        public void ReedfrogPenPlayerSalesKeepBothOilRoadsSuppliedAfterTheLastFrogDies()
        {
            Open(64, true, 50, true, renewable: true);
            clock.AdvanceClock(2 * RenewalDay - 1);
            foreach (var frog in OilShift.Source.GetPart<TendedPenPart>().Stock().ToArray())
            {
                frog.GetStat("Hitpoints").BaseValue = 0;
                CombatSystem.HandleDeath(frog, null, frog.SpatialZone);
            }
            clock.AdvanceClock(6 * RenewalDay);
            var shop = service.Home;
            int batches = shop.GetPart<LocalSupplyPart>().BatchesMade;
            int gathered = OilShift.Crop.Gathered;
            int Received(string road)
            {
                var route = Line(road);
                return CommercialHistoryPart.Ledger(route.Away, route.ServiceID, false).Count
                    + route.Away.Parts.OfType<CommercialOrderPart>().Count(o => o.Purpose == route.Use
                        && o.Phase == CommercialPhase.Accepted);
            }
            int quill = Received(TradeFounding.FirstRoad), gantry = Received(TradeFounding.OilRoad);
            var away = player.SpatialZone;
            // With the porter waiting and both local workers home, the shop can
            // have no free adjacent square. The press faces the public aisle.
            var press = shop.GetPart<LocalSupplyPart>().Station;
            var bench = press.GetPart<ProductionBenchPart>();
            var cell = Meet(press);
            var counter = shop.SpatialZone.GetEntityCell(shop);
            var here = shop.SpatialZone.GetEntityCell(player);
            FieldOfView.Compute(shop.SpatialZone, here.X, here.Y, 6);
            Assert.True(counter.IsVisible);
            Assert.True(WorldInteractionSystem.IsPileCell(cell, player));
            var action = WorldMenuLayout.Pile(cell, player).Single(a => a.Command == ProductionBenchPart.TradeCommand);
            Assert.AreSame(press, action.VisibleWorldTarget);
            Assert.AreSame(shop, bench.TradeCounter(player, shop.SpatialZone));
            counter.IsVisible = false;
            Assert.Null(bench.TradeCounter(player, shop.SpatialZone));
            counter.IsVisible = true;
            int cash = TradeSystem.GetDrams(player);
            using (MerchantStockService.BeginView(shop))
            {
                for (int i = 0; i < 4; i++)
                {
                    var gourd = scope.Factory.CreateEntity("FrogOil");
                    Assert.True(player.GetPart<InventoryPart>().AddObject(gourd));
                    Assert.True(TradeSystem.SellToTrader(player, shop, gourd));
                }
            }
            Assert.Greater(TradeSystem.GetDrams(player), cash);
            StringAssert.Contains("4 in stock", WorldMenuLayout.Target(press, cell, player)
                .Single(a => a.Command == ProductionBenchPart.TradeCommand).Hint);
            Assert.True(shop.SpatialZone.TryTransferEntityTo(player, away, 2, 2));
            Assert.Null(bench.TradeCounter(player, shop.SpatialZone));
            map.SetActiveZone(away);
            SettlementRuntime.ActiveZone = away;
            Reload();
            clock.AdvanceClock(8 * RenewalDay);
            Assert.AreEqual(gathered, OilShift.Crop.Gathered);
            Assert.AreEqual(batches + 2, service.Home.GetPart<LocalSupplyPart>().BatchesMade, Report());
            Assert.IsEmpty(CarriedOil());
            Assert.False(service.Home.GetPart<InventoryPart>().Objects.Any(i => i.BlueprintName == "FrogOil"));
            Assert.AreEqual(quill + 1, Received(TradeFounding.FirstRoad), Report());
            Assert.AreEqual(gantry + 1, Received(TradeFounding.OilRoad), Report());
        }

        string ReadOilWork(Entity owner)
        {
            var lines = new System.Collections.Generic.List<string>();
            StateReader.Collect(owner, true, owner.SpatialZone, owner.SpatialZone.GetEntityCell(owner), player, lines);
            return string.Join(" ", lines);
        }

        [Test]
        public void OilWorkFollowsThePhysicalGourdsThroughTheGateAndPress()
        {
            Open(64, true, 50, true, renewable: true);
            Assert.That(ReadOilWork(OilShift.Worker), Does.Contain("reedfrog pen").And.Contain("Dusk").And.Contain("0/2"));
            Assert.That(ReadOilWork(OilShift.Workplace), Does.Contain("end of Dark").And.Contain("2 gourds").And.Contain("lamp oil"));
            Assert.IsEmpty(CarriedOil());
            ReachPen();
            Assert.That(ReadOilWork(OilShift.Worker), Does.Contain("0/2"));
            clock.AdvanceClock(10);
            Assert.That(ReadOilWork(OilShift.Worker), Does.Contain("2/2"));
            Assert.That(ReadOilWork(OilShift.Workplace), Does.Not.Contain("Last batch"));
            Reload();
            clock.AdvanceClock(RenewalDay - 1 - clock.TickCount);
            Assert.That(ReadOilWork(OilShift.Workplace), Does.Contain("Last batch"));
            Assert.That(ReadOilWork(OilShift.Worker), Does.Contain("0/2"));
            Assert.AreEqual(1, service.Home.GetPart<LocalSupplyPart>().BatchesMade);
            clock.AdvanceClock(1);
            Assert.That(ReadOilWork(OilShift.Workplace), Does.Contain("last night").And.Not.Contain("yesterday"));
            OilShift.Crop.Closed = true;
            clock.AdvanceClock(RenewalDay);
            Assert.That(ReadOilWork(OilShift.Workplace), Does.Contain("2 nights ago"));
            Assert.AreEqual(1, service.Home.GetPart<LocalSupplyPart>().BatchesMade);
        }

        [Test]
        public void OilWorkDoesNotPromiseAnUnstaffedOrClosedPen()
        {
            Open(64, true, 50, true, renewable: true);
            OilShift.Crop.Closed = true;
            Assert.That(ReadOilWork(OilShift.Worker), Does.Contain("0/2").And.Not.Contain("Dusk"));
            OilShift.Crop.Closed = false;
            OilShift.Source.SpatialZone.RemoveEntity(OilShift.Source);
            Assert.That(ReadOilWork(OilShift.Worker), Does.Contain("0/2").And.Not.Contain("Dusk"));
            Assert.That(ReadOilWork(OilShift.Workplace), Does.Not.Contain("Last batch"));
        }

        void ReachPen()
        {
            var shift = OilShift;
            clock.AdvanceClock(shift.NextTick - clock.TickCount);
            for (int i = 0; i < 120 && shift.Worker.GetPart<JourneyPart>()?.PendingVisit < 0; i++)
            {
                Assert.IsEmpty(CarriedOil());
                clock.AdvanceClock(10);
            }
            Assert.True(shift.Worker.GetPart<JourneyPart>()?.PendingVisit >= 0);
            Assert.True(shift.Source.GetPart<TendedPenPart>().CanReach(shift.Worker));
            Assert.IsEmpty(CarriedOil());
        }

        [Test]
        public void ReedfrogPenHasOneGateAndOnlyItsLivingStockProvidesOil()
        {
            Open(64, true, 50, true, renewable: true);
            var gate = OilShift.Source;
            var pen = gate.GetPart<TendedPenPart>();
            var zone = gate.SpatialZone;
            var start = zone.GetEntityCell(gate);
            for (int depth = 0; depth < 4; depth++)
            for (int side = -2; side <= 2; side++)
            {
                if (depth != 0 && depth != 3 && System.Math.Abs(side) != 2) continue;
                var cell = zone.GetCell(start.X + depth * pen.InwardX - side * pen.InwardY,
                    start.Y + depth * pen.InwardY + side * pen.InwardX);
                Assert.True(cell.BlocksMovement());
                if (cell != start) Assert.True(cell.Objects.Any(o => o.BlueprintName == "Hedge"));
            }
            var stock = pen.Stock().ToArray();
            var spot = zone.GetEntityCell(stock[0]);
            zone.RemoveEntity(stock[0]);
            Assert.True(zone.AddEntity(scope.Factory.CreateEntity("Reedfrog"), spot.X, spot.Y));
            stock[1].GetStat("Hitpoints").BaseValue = 0;
            Assert.IsEmpty(pen.Stock());
            clock.AdvanceClock(RenewalDay - 1);
            Assert.IsEmpty(CarriedOil());
            Assert.Zero(OilShift.Crop.Gathered);
            Assert.False(OilShift.Worker.HasPart<JourneyPart>());
            Assert.True(gate.GetPart<DoorPart>().IsClosed);
        }

        [Test]
        public void ReedfrogPenSavesAnOpenGateAndReturnsTheSameGourdsToTheBench()
        {
            Open(64, true, 50, true, renewable: true);
            var funds = Money();
            var worker = OilShift.Worker.ID;
            var frogs = OilShift.Source.GetPart<TendedPenPart>().Stock().Select(f => f.ID).ToArray();
            Assert.AreEqual(2, frogs.Distinct().Count());
            Assert.AreSame(service.Home.GetPart<LocalSupplyPart>().Station, OilShift.Workplace);
            Assert.AreNotSame(OilShift.Workplace, OilShift.Source);
            Assert.True(OilShift.Source.GetPart<DoorPart>().IsClosed);
            Assert.False(BusinessAction.Try(tx => OilShift.Crop.TryGather(OilShift.Worker, 2, clock.TickCount, tx)));
            ReachPen();
            Assert.True(WorkerCalendarPart.Booked(OilShift.Worker));
            Reload();
            Assert.AreEqual(worker, OilShift.Worker.ID);
            Assert.True(OilShift.Source.GetPart<TendedPenPart>().CanReach(OilShift.Worker));
            Assert.IsEmpty(CarriedOil());
            clock.AdvanceClock(10);
            var goods = CarriedOil();
            Assert.AreEqual(2, goods.Distinct().Count());
            Assert.AreEqual(2, OilShift.Crop.Gathered);
            Assert.Zero(service.Home.GetPart<LocalSupplyPart>().BatchesMade);
            Reload();
            clock.AdvanceClock(RenewalDay - 2 - clock.TickCount);
            CollectionAssert.AreEquivalent(goods, CarriedOil());
            var zone = OilShift.Workplace.SpatialZone;
            Assert.AreSame(zone.GetEntityCell(OilShift.Workplace), zone.GetEntityCell(OilShift.Worker));
            Assert.True(OilShift.Source.GetPart<DoorPart>().IsClosed);
            Assert.False(WorkerCalendarPart.Booked(OilShift.Worker));
            Assert.False(OilShift.Worker.HasPart<GatheringVisitPart>());
            clock.AdvanceClock(1);
            Assert.AreEqual(1, service.Home.GetPart<LocalSupplyPart>().BatchesMade);
            Assert.IsEmpty(CarriedOil());
            clock.AdvanceClock(RenewalDay);
            Assert.AreEqual(4, OilShift.Crop.Gathered);
            Assert.AreEqual(2, service.Home.GetPart<LocalSupplyPart>().BatchesMade);
            CollectionAssert.AreEquivalent(frogs, OilShift.Source.GetPart<TendedPenPart>().Stock().Select(f => f.ID));
            Assert.AreEqual(funds, Money());
        }

        [TestCase("animals"), TestCase("capacity"), TestCase("closed")]
        public void ReedfrogPenMissedVisitReturnsEmptyAndRetries(string reason)
        {
            Open(64, true, 50, true, renewable: true);
            ReachPen();
            var shift = OilShift;
            var zone = shift.Source.SpatialZone;
            var animals = shift.Source.GetPart<TendedPenPart>().Stock().Select(f => (f, cell: zone.GetEntityCell(f))).ToArray();
            var pack = shift.Worker.GetPart<InventoryPart>();
            int max = pack.MaxWeight;
            if (reason == "animals") foreach (var a in animals) zone.RemoveEntity(a.f);
            if (reason == "capacity") pack.MaxWeight = 1;
            if (reason == "closed") shift.Crop.Closed = true;
            clock.AdvanceClock(RenewalDay - 1 - clock.TickCount);
            Assert.IsEmpty(CarriedOil());
            Assert.Zero(shift.Crop.RipeAt);
            Assert.Zero(shift.Crop.Gathered);
            Assert.True(shift.Source.GetPart<DoorPart>().IsClosed);
            Assert.False(WorkerCalendarPart.Booked(shift.Worker));
            var maker = service.Home.GetPart<LocalSupplyPart>();
            Assert.Zero(maker.BatchesMade);
            if (reason == "animals")
            {
                Assert.True(zone.AddEntity(animals[0].f, animals[0].cell.X, animals[0].cell.Y));
                clock.AdvanceClock(RenewalDay);
                Assert.AreEqual(1, shift.Crop.Gathered);
                Assert.AreEqual(1, CarriedOil().Length);
                Assert.Zero(maker.BatchesMade);
                Assert.True(zone.AddEntity(animals[1].f, animals[1].cell.X, animals[1].cell.Y));
            }
            pack.MaxWeight = max;
            shift.Crop.Closed = false;
            clock.AdvanceClock(RenewalDay);
            Assert.AreEqual(2, shift.Crop.Gathered);
            Assert.AreEqual(1, maker.BatchesMade);
            Assert.IsEmpty(CarriedOil());
        }

        [TestCase(true), TestCase(false)]
        public void ReedfrogPenBlockedApproachRespectsPlayerAndWalls(bool playerBlocks)
        {
            Open(64, true, 50, true, renewable: true);
            var shift = OilShift;
            var zone = shift.Source.SpatialZone;
            var approach = shift.Source.GetPart<TendedPenPart>().Approach(zone.GetEntityCell(shift.Source));
            var origin = player.SpatialZone;
            var blocker = playerBlocks ? player : scope.Factory.CreateEntity("Wall");
            if (playerBlocks)
            {
                Assert.True(origin.TryTransferEntityTo(player, zone, approach.X, approach.Y));
                map.SetActiveZone(zone);
                SettlementRuntime.ActiveZone = zone;
            }
            else Assert.True(zone.AddEntity(blocker, approach.X, approach.Y));
            clock.AdvanceClock(RenewalDay - 1);
            Assert.AreSame(zone.GetCell(approach.X, approach.Y), zone.GetEntityCell(blocker));
            Assert.AreSame(zone.GetEntityCell(shift.Workplace), zone.GetEntityCell(shift.Worker));
            Assert.Zero(shift.Crop.Gathered);
            Assert.True(shift.Source.GetPart<DoorPart>().IsClosed);
            if (playerBlocks)
            {
                Assert.True(zone.TryTransferEntityTo(player, origin, 2, 2));
                map.SetActiveZone(origin);
                SettlementRuntime.ActiveZone = origin;
            }
            else zone.RemoveEntity(blocker);
            clock.AdvanceClock(RenewalDay);
            Assert.AreEqual(2, shift.Crop.Gathered);
            Assert.AreEqual(1, service.Home.GetPart<LocalSupplyPart>().BatchesMade);
        }

        [TestCase(6), TestCase(16), TestCase(20), TestCase(1729)]
        public void ReedfrogPenWithoutAnOilServiceHasNoPhantomKeeper(int seed)
        {
            Open(seed, false, 50, true, renewable: true);
            var gate = map.GetZone(TradeFounding.Sill).GetReadOnlyEntitiesWithPart<TendedPenPart>()
                    .Single(g => g.GetPart<TendedPenPart>().Species == "Reedfrog");
            Assert.AreEqual(2, gate.GetPart<TendedPenPart>().Stock().Count());
            Assert.True(gate.GetPart<DoorPart>().IsClosed);
            Assert.False(gate.HasPart<LocalYieldPart>());
            Assert.False(world.Parts.OfType<GatheringShiftPart>().Any(s => s.Goods == "FrogOil"));
        }
    }
}
