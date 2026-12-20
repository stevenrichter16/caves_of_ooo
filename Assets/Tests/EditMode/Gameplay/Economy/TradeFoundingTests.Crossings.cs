using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed partial class TradeFoundingTests
    {
        [Test] public void DrainBeforePickupAndFinishAnActiveLoadWithoutNewPurchases()
        {
            Open(64, networkRounds: 3);
            var funds = Money();
            Assert.True(TradeOperations.SetEnabled(world, TradeFounding.FirstRoad, false));
            var spikes = Line(TradeFounding.SpikeRoad);
            clock.AdvanceClock(spikes.NextTick);
            var order = FreightStopsPart.Order(spikes.Away,spikes.LastOrderID);
            Assert.AreEqual(CommercialPhase.Reserved, order.Phase);
            Assert.True(TradeOperations.SetEnabled(world, spikes.ServiceID, false));
            Assert.IsNull(spikes.Worker.GetPart<JourneyPart>());
            Assert.IsNull(WorkEscrowPart.Find(spikes.Away,order.OrderID));
            Assert.IsNull(order.Cargo.GetPart<CommercialLotPart>());
            Assert.AreEqual(CommercialPhase.Canceled,order.Phase);
            Reload();
            clock.AdvanceClock(2 * WorldClock.DayLengthTicks);
            service = Line(TradeFounding.FirstRoad);
            Assert.AreEqual(CommercialPhase.Accepted, FreightStopsPart.Order(service.Away,service.LastOrderID).Phase);
            Assert.IsNull(FreightStopsPart.Order(service.Home,service.LastOrderID + ".home"));
            Assert.AreEqual(1,service.Departures);
            spikes = Line(TradeFounding.SpikeRoad);
            Assert.True(TradeOperations.SetEnabled(world, spikes.ServiceID, true));
            clock.AdvanceClock(3 * WorldClock.DayLengthTicks);
            Assert.AreEqual(2,spikes.Departures);
            Assert.AreEqual(CommercialPhase.Accepted,FreightStopsPart.Order(spikes.Away,spikes.LastOrderID).Phase);
            Assert.AreEqual(funds, Money());
        }

        [TestCase(false)] [TestCase(true)]
        public void ObserveBothWaysAndContinueFromAnOccupiedBorder(bool interfere)
        {
            Open(64, networkRounds:3);
            var port = service.Worker;
            var journey = port.GetPart<JourneyPart>();
            long wallet = Money();
            int crossed = 0, blocked = 0;
            string order = service.LastOrderID;
            while (clock.TickCount < 10500 && journey != null)
            {
                if (journey.Next is { } next && journey.Current.ZoneID != next.ZoneID)
                {
                    var old = journey.Current;
                    int index = journey.Cursor;
                    var zone = map.CachedZones[next.ZoneID];
                    clock.LeaveActiveZone(port);
                    player.SpatialZone.RemoveEntity(player);
                    map.SetActiveZone(zone);
                    SettlementRuntime.ActiveZone = zone;
                    if (interfere && blocked == 0)
                    {
                        Assert.True(zone.AddEntity(player,next.X,next.Y));
                        clock.AdvanceClock(10);
                        Assert.AreEqual(old, journey.Current);
                        Assert.AreEqual(index,journey.Cursor);
                        Assert.AreEqual(wallet,Money());
                        Reload();
                        service = Line(TradeFounding.FirstRoad);
                        port = service.Worker;
                        journey = port.GetPart<JourneyPart>();
                        Assert.AreEqual(old,journey.Current);
                        Assert.AreEqual(index,journey.Cursor);
                        zone = player.SpatialZone;
                        zone.RemoveEntity(player);
                        blocked++;
                    }
                    var steps = journey.Steps;
                    var place = (from y in Enumerable.Range(1,Zone.Height-2) from x in Enumerable.Range(1,Zone.Width-2)
                        where !steps.Contains(new TravelPoint(zone.ZoneID,x,y))
                            && LocalPorterPart.ClearStep(player,zone,zone.GetCell(x,y))
                        select zone.GetCell(x,y)).First();
                    Assert.True(zone.AddEntity(player,place.X,place.Y));
                    clock.AdvanceClock(10);
                    Assert.AreEqual(next,journey.Current);
                    Assert.AreSame(zone,port.SpatialZone);
                    Assert.True(clock.IsRegistered(port));
                    Assert.AreEqual(index+1,journey.Cursor);
                    Assert.AreEqual(order,journey.WorkID);
                    crossed++;
                }
                else clock.AdvanceClock(10);
                journey = port.GetPart<JourneyPart>();
            }
            Assert.AreEqual(10,crossed);
            Assert.AreEqual(interfere ? 1 : 0,blocked);
            Assert.IsNull(journey);
            Assert.AreSame(service.Home.SpatialZone,port.SpatialZone);
            Assert.AreEqual(CommercialPhase.Accepted,FreightStopsPart.Order(service.Away,order).Phase);
            Assert.AreEqual(CommercialPhase.Accepted,FreightStopsPart.Order(service.Home,order+".home").Phase);
            Assert.AreEqual(wallet,Money());
            Assert.Greater(world.GetPart<RoadWearPart>().Count,0);
        }
    }
}
