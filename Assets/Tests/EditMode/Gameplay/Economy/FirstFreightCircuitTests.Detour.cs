using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed partial class FirstFreightCircuitTests
    {
        // An empty outward walk is already in Collecting. A return order at
        // the actual counter uses the same stage, but has no outward walk left.
        [TestCase(true, false)]
        [TestCase(true, true)]
        [TestCase(false, false)]
        [Category("TradeDiversion")]
        public void DetourToCollectWithoutInventingAnOutwardSale(bool flexible, bool cancel)
        {
            var q = ShopSupplyPart.Find(home, Records).Request(Trip, away, worker, 2, WorldClock.DayLengthTicks);
            Assert.NotNull(q);
            var circuit = FreightCircuit.Inspect(q, map, outward, back, Records, 1, pickupOnly: true);
            Assert.NotNull(circuit);
            var tx = new InventoryTransaction();
            Assert.True(circuit.TryBook(map, schedule, tx, flexible));
            tx.Commit();
            int seam = Enumerable.Range(1, outward.Length - 1).First(i => outward[i-1].ZoneID != outward[i].ZoneID);
            var point = outward[seam];
            var post = scope.Factory.CreateEntity("GantryManifestCopy");
            Assert.True(map.CachedZones[point.ZoneID].AddEntity(post, point.X, point.Y));
            var trip = worker.GetPart<JourneyPart>();
            var duty = worker.GetPart<FreightStopsPart>();
            var sale = duty.Return;
            var cargo = sale.LotID;
            Assert.AreEqual(CommercialPhase.Reserved, sale.Phase);
            while (clock.TickCount < 5000 && trip.Cursor < seam-1) clock.AdvanceClock(1);
            Assert.AreEqual(seam-1, trip.Cursor, State());
            Assert.AreEqual(FreightStopStage.Collecting, duty.Stage);
            Assert.IsNull(duty.Outward);
            if (cancel)
            {
                tx = new InventoryTransaction();
                Assert.True(sale.TryCancel(tx, expiredOnly: false));
                tx.Commit();
            }
            while (clock.TickCount < 5000 && trip.LastStep.Outcome != JourneyOutcome.Blocked) clock.AdvanceClock(1);
            Assert.AreEqual(JourneyOutcome.Blocked, trip.LastStep.Outcome, State());
            Assert.AreEqual(seam-1, trip.Cursor);
            Assert.AreEqual(0, duty.ProvenThere);
            Assert.AreSame(away, sale.Cargo.GetPart<PhysicsPart>().InInventory);
            if (!flexible)
            {
                clock.AdvanceClock(200);
                Assert.AreEqual(seam-1, trip.Cursor, State());
                Assert.AreEqual(point, trip.Next);
                Assert.True(post.SpatialZone.RemoveEntity(post));
            }
            else
            {
                Assert.AreEqual(WalkResponse.Divert, duty.Response, State());
                Assert.AreNotEqual(point, trip.Next);
                Assert.AreEqual(outward.Last(), trip.Steps[duty.Counter]);
                Assert.AreEqual(trip.RequiredVisits[1], duty.Counter);
                CollectionAssert.AreEqual(outward.Take(seam), trip.Steps.Take(seam));
                var steps = trip.Steps.ToArray();
                Continue();
                trip = worker.GetPart<JourneyPart>();
                CollectionAssert.AreEqual(steps, trip.Steps);
                Assert.True(worker.GetPart<FreightStopsPart>().PickupOnly);
            }
            clock.AdvanceClock(10000);
            Assert.IsEmpty(schedule.Workers, State());
            sale = FreightStopsPart.Order(home, Trip);
            Assert.NotNull(sale);
            Assert.AreEqual(cargo, sale.LotID);
            Assert.AreEqual(cancel ? CommercialPhase.Canceled : CommercialPhase.Accepted, sale.Phase);
            Assert.AreSame(cancel ? away : home, sale.Cargo.GetPart<PhysicsPart>().InInventory);
            Assert.AreEqual(cancel ? 0 : 2, TradeSystem.GetDrams(worker));
            Assert.IsNull(WorkEscrowPart.Find(home, Trip));
            Assert.IsNull(FreightStopsPart.Order(away, Trip));
            Assert.AreSame(home.SpatialZone, worker.SpatialZone);
        }

        [TestCase(false, false)]
        [TestCase(true, false)]
        [TestCase(true, true)]
        [Category("TradeDiversion")]
        public void SameClosedLandingKeepsEveryAppointment(bool flexible, bool viaSave)
        {
            var tx = new InventoryTransaction();
            Assert.True(Quote().TryBook(map, schedule, tx, flexible));
            tx.Commit();
            int seam = Enumerable.Range(1, outward.Length-1)
                .First(i => outward[i-1].ZoneID != outward[i].ZoneID);
            var point = outward[seam];
            var obstacle = scope.Factory.CreateEntity("Wall");
            Assert.True(map.CachedZones[point.ZoneID].AddEntity(obstacle, point.X, point.Y));
            var trip = worker.GetPart<JourneyPart>();
            int oldRevision = trip.Revision;
            while (clock.TickCount < 5000 && trip.LastStep.Outcome != JourneyOutcome.Blocked)
                clock.AdvanceClock(1);
            Assert.AreEqual(JourneyOutcome.Blocked, trip.LastStep.Outcome, State());
            Assert.AreEqual(seam-1, trip.Cursor);
            Assert.AreEqual(outward[seam-1], trip.Current);
            Assert.AreEqual(outward.Last(), trip.Steps[trip.RequiredVisits[1]]);
            Assert.AreEqual(outward.First(), trip.Steps.Last());
            Assert.AreEqual(oldRevision, trip.Revision);
            var duty = worker.GetPart<FreightStopsPart>();
            Assert.AreEqual(trip.RequiredVisits[1], duty.Counter);
            Assert.AreEqual(CommercialPhase.InTransit, duty.Outward.Phase);
            Assert.AreSame(worker, duty.Outward.Cargo.GetPart<PhysicsPart>().InInventory);
            if (flexible)
            {
                Assert.AreEqual(WalkResponse.Divert, duty.Response);
                Assert.AreNotEqual(point, trip.Next);
                var amended = trip.Steps.ToArray();
                if (viaSave) Continue();
                CollectionAssert.AreEqual(amended, worker.GetPart<JourneyPart>().Steps);
            }
            else
            {
                CollectionAssert.AreEqual(outward.Concat(back.Skip(1)), trip.Steps);
                clock.AdvanceClock(200);
                Assert.AreEqual(seam-1, trip.Cursor);
                Assert.AreEqual(CommercialPhase.InTransit, duty.Outward.Phase);
                obstacle.SpatialZone.RemoveEntity(obstacle);
            }
            clock.AdvanceClock(10000);
            Assert.IsEmpty(schedule.Workers, State());
            Assert.AreEqual(CommercialPhase.Accepted, FreightStopsPart.Order(away, Trip).Phase);
            Assert.AreEqual(CommercialPhase.Accepted, FreightStopsPart.Order(home, Trip + ".home").Phase);
            Assert.AreEqual(4, TradeSystem.GetDrams(worker));
            Assert.AreEqual("Overworld.10.10.1", player.SpatialZone.ZoneID);
        }

        [Test]
        [Category("TradeDiversion")]
        public void OccupiedLandingYieldsThenTakesTheOriginalWay()
        {
            var tx = new InventoryTransaction();
            Assert.True(Quote(false).TryBook(map, schedule, tx, true));
            tx.Commit();
            var point = outward[2];
            var bystander = scope.Factory.CreateEntity("Villager");
            Assert.True(map.CachedZones[point.ZoneID].AddEntity(bystander, point.X, point.Y));
            clock.AdvanceClock(100);
            var trip = worker.GetPart<JourneyPart>();
            Assert.AreEqual(1, trip.Cursor, State());
            Assert.AreEqual(WalkResponse.Yield, worker.GetPart<FreightStopsPart>().Response);
            Assert.AreEqual(point, trip.Next);
            bystander.SpatialZone.RemoveEntity(bystander);
            clock.AdvanceClock(10000);
            Assert.IsEmpty(schedule.Workers);
            Assert.AreEqual(2, TradeSystem.GetDrams(worker));
        }

        [TestCase("pet")]
        [TestCase("save")]
        [TestCase("player")]
        [TestCase("fixed")]
        [TestCase("closed")]
        [Category("TradeDiversion")]
        public void ALongPedestrianStopPermitsOnlyALocalAuthorizedReconnect(string mode)
        {
            var tx = new InventoryTransaction();
            Assert.True(Quote().TryBook(map, schedule, tx, mode != "fixed"));
            tx.Commit();
            // Choose a straight stretch with a legal, clear parallel lane on
            // the generated map. The worker reaches it under ordinary orders.
            int seam = Enumerable.Range(1, outward.Length - 1).First(i => outward[i].ZoneID != outward[0].ZoneID);
            bool Room(int i)
            {
                var p = outward[i];
                if (p.ZoneID != outward[seam].ZoneID || outward[i+5].ZoneID != p.ZoneID
                    || outward[i-1].Y != p.Y || outward[i+1].Y != p.Y || p.Y < 2 || p.Y >= Zone.Height-2) return false;
                var lane = Enumerable.Range(i-1, 3).Select(n => new TravelPoint(p.ZoneID, outward[n].X, p.Y-1)).ToArray();
                return TravelPlanner.CanStep(map, worker, outward[i-1], lane[0])
                    && TravelPlanner.CanStep(map, worker, lane[0], lane[1])
                    && TravelPlanner.CanStep(map, worker, lane[1], lane[2])
                    && TravelPlanner.CanStep(map, worker, lane[2], outward[i+1]);
            }
            int index = Enumerable.Range(seam + 4, outward.Length - seam - 9).First(Room);
            var point = outward[index];
            var zone = map.CachedZones[point.ZoneID];
            var trip = worker.GetPart<JourneyPart>();
            while (trip.Cursor < index-1 && clock.TickCount < 5000) clock.AdvanceClock(1);
            Assert.AreEqual(point, trip.Next, State());
            var observer = mode == "player" ? point : (from y in Enumerable.Range(2, Zone.Height-4)
                from x in Enumerable.Range(2, Zone.Width-4)
                let p = new TravelPoint(zone.ZoneID, x, y)
                where !outward.Contains(p) && !back.Contains(p) && System.Math.Abs(x-point.X) > 10
                    && LocalPorterPart.ClearStep(player, zone, zone.GetCell(x, y))
                select p).First();
            Assert.True(player.SpatialZone.TryTransferEntityTo(player, zone, observer.X, observer.Y));
            map.SetActiveZone(zone);
            SettlementRuntime.ActiveZone = zone;
            clock.EnterActiveZone(worker, zone);
            if (mode != "player")
            {
                var pet = scope.Factory.CreateEntity("PetDog");
                Assert.True(zone.AddEntity(pet, point.X, point.Y));
                clock.EnterActiveZone(pet, zone);
            }
            if (mode == "closed")
            {
                var here = trip.Current;
                foreach (var dir in TravelGround.Directions)
                {
                    var at = zone.GetCell(here.X + dir.x, here.Y + dir.y);
                    if (at == zone.GetCell(point.X, point.Y) || !LocalPorterPart.ClearStep(worker, zone, at)) continue;
                    Assert.True(zone.AddEntity(scope.Factory.CreateEntity("Wall"), at.X, at.Y));
                }
            }
            clock.AdvanceClock(100);
            Assert.True(clock.IsRegistered(worker));
            Assert.AreEqual(index-1, trip.Cursor, State());
            Assert.AreEqual(point, trip.Next);
            if (mode == "save") Continue();
            trip = worker.GetPart<JourneyPart>();
            var stops = worker.GetPart<FreightStopsPart>();
            clock.AdvanceClock(80);
            if (mode == "closed")
            {
                int retry = stops.NextSurvey;
                Assert.Greater(retry, clock.TickCount + 400);
                clock.AdvanceClock(240);
                Assert.AreEqual(retry, stops.NextSurvey);
                Assert.AreEqual(WalkResponse.Yield, stops.Response);
                Assert.IsNull(worker.GetPart<WayReportsPart>()?.Latest(WayFinding.Blocked));
                Assert.True(zone.RemoveEntity(zone.GetCell(point.X, point.Y).Occupants.Single(e => e.BlueprintName == "PetDog")));
                clock.AdvanceClock(10);
                Assert.AreEqual(point, trip.Current, "The direct step must ignore the later survey deadline.");
                return;
            }
            if (mode == "fixed" || mode == "player")
            {
                clock.AdvanceClock(600);
                Assert.AreEqual(index-1, trip.Cursor, State());
                Assert.AreEqual(point, trip.Next);
                CollectionAssert.AreEqual(outward.Concat(back.Skip(1)), trip.Steps);
                return;
            }
            Assert.AreEqual(WalkResponse.Reconnect, stops.Response, State());
            Assert.Greater(trip.Cursor, index-1);
            Assert.AreEqual(outward.Last(), trip.Steps[trip.RequiredVisits[1]]);
            Assert.AreEqual(trip.RequiredVisits[1], stops.Counter);
            Assert.AreEqual(CommercialPhase.InTransit, stops.Outward.Phase);
            Assert.AreSame(worker, stops.Outward.Cargo.GetPart<PhysicsPart>().InInventory);
            Assert.IsNull(worker.GetPart<WayReportsPart>()?.Latest(WayFinding.Blocked));
            Assert.IsNull(worker.GetPart<BrainPart>().Target);
            Assert.True(map.ActiveZone.GetCell(point.X, point.Y).Occupants.Any(e => e.BlueprintName == "PetDog"));
            clock.AdvanceClock(10000);
            Assert.IsEmpty(schedule.Workers, State());
            Assert.AreEqual(CommercialPhase.Accepted, FreightStopsPart.Order(away, Trip).Phase);
            Assert.AreEqual(CommercialPhase.Accepted, FreightStopsPart.Order(home, Trip + ".home").Phase);
            Assert.AreEqual(4, TradeSystem.GetDrams(worker));
        }
    }
}
