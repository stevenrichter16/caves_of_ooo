using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed partial class TradeFoundingTests
    {
        // Search the published walk itself. Do not clear ground or move a
        // counter, and exercise the real kit and inventory actions.
        Entity RoadBox(JourneyPart trip)
        {
            var box = scope.Factory.CreateEntity("CampBox");
            var bench = scope.Factory.CreateEntity("CampBench");
            var pack = player.GetPart<InventoryPart>();
            Assert.True(pack.AddObject(box));
            Assert.True(pack.AddObject(bench));
            var posts = service.Worker.GetPart<FreightStopsPart>();
            var route = trip.Steps.ToHashSet();
            foreach (var step in trip.Steps.Skip(posts.Counter + 1))
            {
                if (HeldPlaceZones.Classify(map, step.ZoneID) != HeldPlaceZoneClass.WildSurface) continue;
                var zone = map.CachedZones[step.ZoneID];
                var ground = new PlacementCheck.PlacementBatch(map, zone);
                bool Suitable(Entity kit, int x, int y) => !route.Contains(new TravelPoint(zone.ZoneID, x, y))
                    && ground.Evaluate(x, y, new PlacementSpec { GroundClass = PlacementCheck.OpenGround, Solid = kit == box }, kit).Ok;
                for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                for (int side = -1; side <= 1; side += 2)
                for (int end = -1; end <= 1; end += 2)
                {
                    int x = step.X + dx, y = step.Y + dy;
                    int bx = x + side, by = y + end;
                    if (!Suitable(box, x, y) || !Suitable(bench, bx, by)) continue;
                    var stance = new[] { zone.GetCell(x, by), zone.GetCell(bx, y) }
                        .FirstOrDefault(c => LocalPorterPart.ClearStep(player, zone, c));
                    if (stance == null) continue;
                    player.SpatialZone.RemoveEntity(player);
                    map.SetActiveZone(zone); SettlementRuntime.ActiveZone = zone;
                    Assert.True(zone.AddEntity(player, stance.X, stance.Y));
                    for (int a = x - 2; a <= x + 2; a++)
                    for (int b = y - 2; b <= y + 2; b++)
                        if (zone.GetCell(a, b) is { } nearby) nearby.IsVisible = nearby.Explored = true;
                    void Place(Entity kit, int px, int py)
                    {
                        string tail = "|" + px + "|" + py + "|" + kit.ID;
                        var choice = InventorySystem.GetActions(player, kit).Single(row => row.Command != null
                            && row.Command.StartsWith("SetDown|") && row.Command.EndsWith(tail));
                        Assert.True(InventorySystem.PerformAction(player, kit, choice.Command, zone));
                    }
                    Place(box, x, y);
                    Place(bench, bx, by);
                    var boards = scope.Factory.CreateEntity("SalvagedTimber");
                    boards.GetPart<StackerPart>().StackCount = 4;
                    Assert.True(pack.AddObject(boards));
                    Assert.True(InventorySystem.PutInContainer(player, box, boards));
                    TestContext.WriteLine($"Box {zone.ZoneID} ({x},{y}), bench ({bx},{by}) beside ({step.X},{step.Y})");
                    return box;
                }
            }
            Assert.Fail("Found no permitted place beside the generated journey.");
            return null;
        }

        [TestCase(2, false)]
        [TestCase(5, false)]
        [TestCase(2, true)]
        public void RoadsideOnGeneratedCorridor(int fee, bool cancel)
        {
            Open(64);
            var worker = service.Worker;
            var box = RoadBox(worker.GetPart<JourneyPart>());
            string id = box.ID;
            int initial = TradeSystem.GetDrams(player);
            RoadsideTests.Post(player, box, "Timber", fee);
            if (cancel) RoadsideTests.Post(player, box, "Timber", -1);
            player.SpatialZone.RemoveEntity(player);
            map.SetActiveZone(map.CachedZones["Overworld.10.10.1"]);
            SettlementRuntime.ActiveZone = map.ActiveZone;
            Assert.True(map.ActiveZone.AddEntity(player, 2, 2));
            Reload();
            worker = service.Worker;
            box = map.CachedZones.Values.SelectMany(z => z.GetReadOnlyEntities()).Single(e => e.ID == id);
            clock.AdvanceClock(WorldClock.DayLengthTicks);
            int paid = !cancel && fee == 2 ? 2 : 0;
            Assert.AreEqual(4 - paid, TradeSystem.GetDrams(worker));
            Assert.AreEqual(initial + paid, TradeSystem.GetDrams(player));
            Assert.AreEqual(4 - paid, BarterDeal.Units(box.GetPart<ContainerPart>().Contents.Single()));
            Assert.AreEqual(paid, worker.GetPart<InventoryPart>().Objects.Where(e => e.BlueprintName == "SalvagedTimber").Sum(BarterDeal.Units));
            Assert.IsFalse(worker.HasPart<JourneyPart>());
            if (paid == 2) StringAssert.Contains("2 drams", box.GetProperty("RoadsideReceipt"));
            if (fee == 5) Assert.AreEqual("price declined", box.GetPart<RoadsideOfferPart>().Refusal);
            Assert.AreEqual(1, service.Home.GetPart<PaidCounterWorkPart>().Completed);
            Assert.AreEqual(1, service.Away.GetPart<PaidCounterWorkPart>().Completed);
        }

        [Test]
        public void RoadTimberNeverTreatsUnmarkedBoardsAsShopStock()
        {
            Open(64, true, 50, true, renewable: true);
            var worker = service.Worker;
            var boards = scope.Factory.CreateEntity("SalvagedTimber");
            boards.GetPart<StackerPart>().StackCount = 2;
            Assert.True(worker.GetPart<InventoryPart>().AddObject(boards));
            var duty = worker.GetPart<FreightStopsPart>();
            Assert.IsEmpty(RoadTimber.OnRoad(worker, duty));
            worker.Properties.Remove("RoadTimber.Request"); // a save from before shop orders
            Reload();
            clock.AdvanceClock(service.NextTick - clock.TickCount);
            Assert.AreEqual(2, service.Departures, Report());
            worker = service.Worker;
            duty = worker.GetPart<FreightStopsPart>();
            Assert.False(RoadTimber.Requested(worker, duty));
            Assert.False(RoadTimber.Interested(worker, duty));
            Assert.IsEmpty(RoadTimber.OnRoad(worker, duty));
            Assert.That(RoadTimber.AtCounter(service.Home), Does.Contain("already had wood"));
            Assert.That(worker.GetPart<InventoryPart>().Objects.Any(i => i.ID == boards.ID));
            Assert.IsNull(CommercialStock.Read(service.Home, "SalvagedTimber").FindLot(1));
        }

        [Test]
        public void RoadTimberReachesTheCounterOnReturnAndOnlyEmptyShelvesRequestMore()
        {
            Open(64, true, 50, true, renewable: true);
            var carrier = service.Worker;
            Assert.True(RoadTimber.Requested(carrier, carrier.GetPart<FreightStopsPart>()));
            Assert.That(RoadTimber.AtCounter(service.Home), Does.Contain("I asked for two"));
            int shopPurse = TradeSystem.GetDrams(service.Home);
            TradeSystem.SetDrams(service.Home, 2);
            Assert.That(RoadTimber.AtCounter(service.Home), Does.Contain("short of coin"));
            TradeSystem.SetDrams(service.Home, shopPurse);
            var box = RoadBox(carrier.GetPart<JourneyPart>());
            var zone = box.SpatialZone;
            string id = box.ID;
            int purse = TradeSystem.GetDrams(player);
            RoadsideTests.Post(player, box, "Timber", 2);
            LeaveVisitor(map.CachedZones["Overworld.10.10.1"]);
            int Steps() => service.Worker.GetPart<JourneyPart>()?.Cursor ?? -1;
            // Preserve the actual lot through the second half of the walk.
            for (int n = 0; n < 1200 && Steps() >= 0 && TradeSystem.GetDrams(player) == purse; ++n) clock.AdvanceClock(10);
            Assert.AreEqual(purse + 2, TradeSystem.GetDrams(player), Report());
            Assert.That(RoadTimber.OnRoad(carrier, carrier.GetPart<FreightStopsPart>()), Does.Contain("Hauling"));
            Assert.That(RoadTimber.AtCounter(service.Home), Does.Contain("I asked for two").And.Not.Contain("I bought"),
                "The provisioner hasn't heard about the roadside sale.");
            var lot = carrier.GetPart<InventoryPart>().Objects.Single(i => i.BlueprintName == "SalvagedTimber").ID;
            Assert.IsNull(CommercialStock.Read(service.Home, "SalvagedTimber").FindLot(1));
            var tick = clock.TickCount;
            Reload();
            clock.AdvanceClock(WorldClock.DayLengthTicks - tick);
            var shop = service.Home;
            carrier = service.Worker;
            Assert.IsFalse(carrier.HasPart<JourneyPart>(), Report());
            var boards = CommercialStock.Read(shop, "SalvagedTimber").FindLot(2);
            Assert.NotNull(boards, $"pack {carrier.GetProperty("RoadTimber.Lot")} · store {RoadTimber.AtCounter(shop)} · {Report()}");
            Assert.AreEqual(lot, boards.ID);
            Assert.True(TradeSystem.GetTraderStock(shop).Contains(boards));
            Assert.AreEqual(5, TradeSystem.GetDrams(carrier), "4 wages - 2 at the box + 3 from the shop");
            Assert.That(RoadTimber.AtCounter(shop), Does.Contain("I bought two").And.Contain("wood on hand"));
            Assert.False(RoadTimber.Unload(carrier, shop));
            Assert.AreEqual(5, TradeSystem.GetDrams(carrier));
            Assert.AreEqual(purse + 2, TradeSystem.GetDrams(player));
            box = map.CachedZones[zone.ZoneID].GetReadOnlyEntities().Single(e => e.ID == id);
            Assert.AreEqual(2, BarterDeal.Units(box.GetPart<ContainerPart>().Contents.Single()));
            Assert.That(box.GetProperty("RoadsideReceipt"), Does.Contain("2 drams"));
            clock.AdvanceClock(service.NextTick - clock.TickCount);
            Assert.AreEqual(2, service.Departures, Report());
            Assert.False(RoadTimber.Interested(carrier, carrier.GetPart<FreightStopsPart>()));
            // Once the carrier has left, use the vacated stance before
            // another worker takes it. Do not remove an NPC to get access.
            clock.AdvanceClock(100);
            Meet(shop);
            TradeSystem.SetDrams(player, 100);
            Assert.True(TradeSystem.BuyFromTrader(player, shop, boards, out string why), why);
            Assert.That(RoadTimber.AtCounter(shop), Does.Contain("boot marks"));
            LeaveVisitor(map.CachedZones["Overworld.10.10.1"]);
            clock.AdvanceClock(service.NextTick - clock.TickCount);
            Assert.AreEqual(3, service.Departures, Report());
            Assert.True(RoadTimber.Requested(carrier, carrier.GetPart<FreightStopsPart>()));
        }
    }
}
