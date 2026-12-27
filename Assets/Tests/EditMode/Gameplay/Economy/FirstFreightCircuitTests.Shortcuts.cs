using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed partial class FirstFreightCircuitTests
    {
        // Find a real, clear parallel lane on this seed. A shorter offer
        // remains optional until it has carried distinct paid consignments.
        TravelPoint[] LongWay(out TravelPoint shortOnly)
        {
            for (int i=1;i<outward.Length-1;i++)
            {
                var a = outward[i-1]; var b = outward[i]; var c = outward[i+1];
                if (a.ZoneID != c.ZoneID || a.X != c.X && a.Y != c.Y) continue;
                foreach (int side in new[] {-1,1})
                {
                    TravelPoint Beside(TravelPoint p) => new TravelPoint(p.ZoneID,p.X+(a.X==c.X?side:0),
                        p.Y+(a.Y==c.Y?side:0));
                    var bypass = new[] {Beside(a),Beside(b),Beside(c)};
                    if (bypass.Any(p => outward.Contains(p))) continue;
                    var longWay = outward.Take(i).Concat(bypass).Concat(outward.Skip(i+1)).ToArray();
                    var check = new WalkComparison(map,worker,longWay,outward,outward.Last(),
                        new WalkRules { ExtraWeight = 1 });
                    if (!check.Usual.Success || check.Usual.ExposedVisits != 0 || check.Preferred == check.Usual
                        || !FreightCircuit.Walkable(longWay.Reverse().ToArray(),map,worker,0)) continue;
                    shortOnly = b;
                    return longWay;
                }
            }
            Assert.Fail("No parallel lane");
            shortOnly = default; return null;
        }

        [Test]
        public void PostedNoticeAllowsOnlyAuthorizedLocalBypassAndStillRequiresAnOpenLaneAtDeparture()
        {
            LongWay(out var blocked);
            var road = new EstablishedRoad("old",64,WalkPlan.PolicyVersion,outward,outward.Reverse().ToArray());
            var line = new TradeServicePart { RoadID = "old", ServiceID = "posted", Home = home,
                Away = away, Worker = worker, Use = Lighting, NextTick = WorldClock.DayLengthTicks, ReturnWeight = 1 };
            TurnManager.World.AddPart(line);
            var q = ShopSupplyPart.Find(away,Lighting).Request(Trip,home,worker,2,line.NextTick);
            Assert.NotNull(q);
            var zone = map.CachedZones[blocked.ZoneID];
            var page = scope.Factory.CreateEntity("GantryManifestCopy");
            var wall = scope.Factory.CreateEntity("Wall");
            wall.ID = "concern:fortification";
            Assert.True(zone.AddEntity(wall,blocked.X,blocked.Y));
            line.AllowDiversion = true;
            Assert.Null(line.SelectCircuit(q,map,road), "A wall is not a posted notice");
            zone.RemoveEntity(wall);
            page.ID = "concern:gantry.manifest:read";
            Assert.True(zone.AddEntity(page,blocked.X,blocked.Y));
            line.AllowDiversion = false;
            Assert.Null(line.SelectCircuit(q,map,road), "The operator must permit diversion");
            line.AllowDiversion = true;
            var trip = line.SelectCircuit(q,map,road);
            Assert.NotNull(trip);
            Assert.False(trip.There.Contains(blocked));
            CollectionAssert.AreEqual(outward.Where(p => p.ZoneID != blocked.ZoneID),
                trip.There.Where(p => p.ZoneID != blocked.ZoneID));
            Assert.AreEqual(outward.First(),trip.There.First());
            Assert.AreEqual(outward.Last(),trip.There.Last());
            Assert.LessOrEqual(trip.There.Count,outward.Length+4);
            CollectionAssert.AreEqual(outward,road.Outward);
            CollectionAssert.Contains(zone.GetCell(blocked.X,blocked.Y).Objects,page);
            var bypass = trip.There.First(p => !outward.Contains(p));
            Assert.True(zone.AddEntity(wall,bypass.X,bypass.Y));
            var tx = new InventoryTransaction();
            Assert.False(trip.TryBook(map,schedule,tx));
            tx.Rollback();
            Assert.AreEqual(1,CommercialStock.Read(home,"LampOil").Available);
            Assert.IsEmpty(schedule.Workers);
            Assert.IsNull(away.GetPart<WorkEscrowPart>());
        }

        [TestCase(true)]
        [TestCase(false)]
        [Category("TradeWear")]
        public void TwoCompletedLoadedJourneysOnOneRevisionConfirmAnOptionalWay(bool wearEnabled)
        {
            var longer = LongWay(out var shortOnly);
            var classic = new EstablishedRoad("old",64,WalkPlan.PolicyVersion,longer,longer.Reverse().ToArray());
            var roads = new EstablishedRoadPart();
            var world = TurnManager.World;
            world.AddPart(roads);
            Assert.True(roads.Add(classic));
            Assert.True(roads.Add(new EstablishedRoad("lane",64,WalkPlan.PolicyVersion,outward,classic.Home)));
            world.AddPart(new RoadWearPart { Disabled = !wearEnabled });
            world.AddPart(new ShortcutBookPart());
            var line = new TradeServicePart { RoadID = "old", AlternateRoadID = "lane", AllowDiversion = true,
                Home = home, Away = away, Worker = worker, Use = Lighting,
                NextTick = 1, Interval = 2 * WorldClock.DayLengthTicks, ServiceID = "verify" };
            world.AddPart(line);
            ShopSupplyPart.Find(away, Lighting).Target = 6;
            for (int i=0; i<4; i++)
                Assert.True(home.GetPart<InventoryPart>().AddRetrievedObject(scope.Factory.CreateEntity("LampOil")));
            int first = TradeSystem.GetDrams(worker);
            var history = world.GetPart<RoadWearPart>();
            Assert.AreEqual(0,history.Count);
            for (int round=1; round<=3; round++)
            {
                if (round == 2) line.RoadRevision = 2;
                clock.AdvanceClock(line.NextTick-clock.TickCount+600);
                var trip = worker.GetPart<JourneyPart>();
                Assert.NotNull(trip, line.Hold.ToString());
                var duty = worker.GetPart<FreightStopsPart>();
                Assert.AreEqual(outward.Length-1,duty.Counter);
                Assert.AreEqual(trip.Cursor,duty.ProvenThere);
                Assert.Greater(trip.Cursor,0);
                int held = history.Count;
                if (round == 1)
                {
                    Continue();
                    world = TurnManager.World;
                    history = world.GetPart<RoadWearPart>();
                    Assert.AreEqual(held,history.Count);
                    roads = world.GetPart<EstablishedRoadPart>();
                    line = world.GetPart<TradeServicePart>();
                    duty = worker.GetPart<FreightStopsPart>();
                    trip = worker.GetPart<JourneyPart>();
                    Assert.AreEqual(trip.Cursor,duty.ProvenThere);
                    Assert.AreEqual(0,world.GetPart<ShortcutBookPart>().Count);
                }
                clock.AdvanceClock(10000);
                Assert.True(trip.Arrived,State());
                var book = world.GetPart<ShortcutBookPart>();
                Assert.AreEqual(round==1?1:2,book.Count);
                duty.ConfirmLoadedWalk(worker, trip);
                Assert.AreEqual(round==3?1:0,book.Verified);
                Assert.AreEqual(0,duty.ProvenHome,"An empty return earns no confirmation");
                Assert.AreEqual(first + round*2,TradeSystem.GetDrams(worker));
            }
            Assert.AreEqual(wearEnabled,history.Count > 0);
            Assert.True(roads.TryGet("old",out classic));
            line.AlternateRoadID = null;
            var q = ShopSupplyPart.Find(away,Lighting).Request("check",home,worker,2,line.NextTick);
            Assert.NotNull(q);
            var selected = line.SelectCircuit(q,map,classic);
            Assert.NotNull(selected);
            CollectionAssert.AreEqual(outward,selected.There);
            var wall = scope.Factory.CreateEntity("Wall");
            Assert.True(map.CachedZones[shortOnly.ZoneID].AddEntity(wall,shortOnly.X,shortOnly.Y));
            CollectionAssert.AreEqual(longer,line.SelectCircuit(q,map,classic).There);
            wall.SpatialZone.RemoveEntity(wall);
            line.RoadRevision = 3;
            CollectionAssert.AreEqual(longer,line.SelectCircuit(q,map,classic).There);
        }
    }
}
