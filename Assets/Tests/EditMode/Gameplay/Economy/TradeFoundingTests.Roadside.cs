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
    }
}
