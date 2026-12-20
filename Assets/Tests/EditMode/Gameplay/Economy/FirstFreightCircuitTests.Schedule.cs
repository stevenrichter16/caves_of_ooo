using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed partial class FirstFreightCircuitTests
    {
        const int Day = WorldClock.DayLengthTicks;
        TradeServicePart OpenService()
        {
            var roads = new EstablishedRoadPart();
            TurnManager.World.AddPart(roads);
            Assert.True(roads.Add(new EstablishedRoad("lantern", 64, WalkPlan.PolicyVersion, outward, back)));
            var service = new TradeServicePart { ServiceID = "first", RoadID = "lantern", NextTick = 20,
                Interval = 2 * Day, Home = home, Away = away, Worker = worker, Use = Lighting,
                ReturnUse = Records, ReturnWeight = 1 };
            TurnManager.World.AddPart(service);
            return service;
        }

        [Test] public void IdleClockWakesAWindowAndAnUnusedDeliveryFillsDemand()
        {
            var service = OpenService();
            clock.AdvanceClock(19);
            Assert.AreEqual(0, service.Windows);
            clock.AdvanceClock(1);
            Assert.AreEqual(1, service.Departures, service.Hold.ToString());
            Continue();
            service = TurnManager.World.GetPart<TradeServicePart>();
            Assert.AreSame(worker, service.Worker);
            clock.AdvanceClock(Day);
            Assert.IsEmpty(schedule.Workers);
            Assert.True(home.GetPart<InventoryPart>().AddRetrievedObject(scope.Factory.CreateEntity("LampOil")));
            clock.AdvanceClock(5 * Day);
            Assert.AreEqual(4, service.Windows);
            Assert.AreEqual(1, service.Departures);
            Assert.AreEqual(ServiceHold.NoDemand, service.Hold);
            Assert.AreEqual(4, TradeSystem.GetDrams(worker));
        }

        [Test] public void PaymentAndExactUnitSettleTogetherAndFirstNewOrderNeedsEarnedCash()
        {
            var service = OpenService();
            var customer = scope.Factory.CreateEntity("GleanersPorter");
            TradeSystem.SetDrams(customer, 9);
            var loc = TradePosts.Stances(away).First(s => !outward.Contains(s) && !back.Contains(s)
                && away.SpatialZone.AddEntity(customer, s.X, s.Y));
            var business = new PaidCounterWorkPart { Customer = customer, Use = Lighting, Tickets = 1, Fee = 8 };
            away.AddPart(business);
            service.ReturnUse = null;
            TradeSystem.SetDrams(away, 8);
            clock.AdvanceClock(Day);
            var delivered = FreightStopsPart.Order(away, service.LastOrderID);
            Assert.AreEqual(CommercialPhase.Accepted, delivered.Phase);
            Assert.AreEqual(0, TradeSystem.GetDrams(away));
            var tx = new InventoryTransaction();
            Assert.True(business.TryServe(clock.TickCount, tx));
            tx.Rollback();
            Assert.AreEqual(-1, delivered.UsedAt);
            Assert.AreSame(away, delivered.Cargo.GetPart<PhysicsPart>().InInventory);
            Assert.AreEqual(0, TradeSystem.GetDrams(away));
            Assert.True(BusinessAction.Try(t => business.TryServe(clock.TickCount, t)));
            Assert.AreEqual(delivered.LotID, business.LastLotID);
            Assert.AreEqual(clock.TickCount, delivered.UsedAt);
            Assert.AreEqual(1, TradeSystem.GetDrams(customer));
            Assert.AreEqual(8, TradeSystem.GetDrams(away));
            Assert.True(home.GetPart<InventoryPart>().AddRetrievedObject(scope.Factory.CreateEntity("LampOil")));
            clock.AdvanceClock(2 * Day);
            Assert.AreEqual(2, service.Departures, service.Hold.ToString());
            Assert.AreEqual(0, TradeSystem.GetDrams(away));
            Assert.False(BusinessAction.Try(t => business.TryServe(clock.TickCount, t)));
            Assert.AreEqual(1, business.Completed);
        }
    }
}
