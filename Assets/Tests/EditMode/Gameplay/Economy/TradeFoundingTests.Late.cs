using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Diagnostics;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed partial class TradeFoundingTests
    {
        [Test] public void PrivateFreightTraceRecordsCommittedHoldsAndRefundsOnlyOnce()
        {
            Open(64, networkRounds: 3);
            var spikes = Line(TradeFounding.SpikeRoad);
            clock.AdvanceClock(spikes.NextTick - clock.TickCount - 1);
            bool enabled = Diag.IsChannelEnabled("freight");
            var existing = Diag.Snapshot(Diag.BufferCapacity).Select(e => e.TraceId).ToHashSet();
            try
            {
                Diag.SetChannel("freight", true);
                clock.AdvanceClock(1);
                var order = FreightStopsPart.Order(spikes.Away, spikes.LastOrderID);
                Assert.IsFalse(BusinessAction.Try(tx => { Assert.True(order.TryCancel(tx, false)); return false; }));
                Assert.AreEqual(CommercialPhase.Reserved, order.Phase);
                Assert.True(TradeOperations.SetEnabled(world, spikes.ServiceID, false));
                Assert.True(TradeOperations.SetEnabled(world, spikes.ServiceID, false));
                var trace = Diag.Snapshot(Diag.BufferCapacity).Where(e => !existing.Contains(e.TraceId)
                    && e.Category == "freight" && e.ActorId == spikes.Worker.ID).ToArray();
                Assert.AreEqual(1, trace.Count(e => e.Kind == "Window"));
                Assert.AreEqual(2, trace.Count(e => e.Kind == "Order"));
                Assert.AreEqual(1, trace.Count(e => e.Kind == "Order" && e.PayloadJson.Contains("Canceled")
                    && e.PayloadJson.Contains(order.LotID) && e.PayloadJson.Contains(order.OrderID)));
            }
            finally { Diag.SetChannel("freight", enabled); }
        }

        [TestCase(false)] [TestCase(true)]
        public void LateCarrierDeliversOnlyAlreadyCollectedGoodsAfterContinue(bool returning)
        {
            Open(64, networkRounds: 4);
            var id = service.LastOrderID;
            var funds = Money();
            var courier = service.Worker;
            var stops = courier.GetPart<FreightStopsPart>();
            var stage = returning ? FreightStopStage.Returning : FreightStopStage.Outbound;
            while (clock.TickCount < 9000 && stops.Stage != stage) clock.AdvanceClock(10);
            Assert.AreEqual(stage, stops.Stage);
            var load = returning ? stops.Return : stops.Outward;
            Assert.AreEqual(CommercialPhase.InTransit, load.Phase);
            var lot = load.LotID;
            courier.GetPart<JourneyPart>().Suspended = true;
            clock.AdvanceClock(stops.Deadline - clock.TickCount + 40);
            Assert.AreEqual(stage, stops.Stage);
            Assert.AreEqual(load.Cost, WorkEscrowPart.Find(load.Buyer, load.OrderID).Amount);
            Reload();
            service = Line(TradeFounding.FirstRoad);
            courier = service.Worker;
            Assert.AreEqual(id, courier.GetPart<JourneyPart>().WorkID);
            courier.GetPart<JourneyPart>().Suspended = false;
            Assert.True(TradeOperations.SetEnabled(world, service.ServiceID, false));
            while (clock.TickCount < 35000 && courier.HasPart<JourneyPart>()) clock.AdvanceClock(10);
            var outward = FreightStopsPart.Order(service.Away, id);
            var back = FreightStopsPart.Order(service.Home, id + ".home");
            load = returning ? back : outward;
            Assert.AreEqual(CommercialPhase.Accepted, load.Phase);
            Assert.AreEqual(lot, load.LotID);
            Assert.Greater(load.ReceivedAt, load.Deadline);
            Assert.IsNull(WorkEscrowPart.Find(load.Buyer, load.OrderID));
            Assert.IsFalse(WorkerCalendarPart.Holds(courier, id, service.Away.ID));
            Assert.IsFalse(courier.HasPart<JourneyPart>());
            if (!returning) Assert.IsNull(back);
            Assert.AreEqual(outward.Wage + (back?.Wage ?? 0), TradeSystem.GetDrams(courier));
            Assert.AreEqual(funds, Money());
        }

        [Test] public void ExpiredExchangeBeforePickupReleasesBothLotsEvenWhenOfferIsWithdrawn()
        {
            Open(64, networkRounds: 3);
            var funds = Money();
            var swap = world.GetPart<BarterCircuitPart>();
            clock.AdvanceClock(swap.NextTick);
            var duty = swap.Worker.GetPart<ExchangeDutyPart>();
            Assert.AreEqual(ExchangeStage.Reserved, duty.Stage);
            swap.Worker.GetPart<JourneyPart>().Suspended = true;
            swap.Away.GetPart<BarterDemandPart>().Export = null;
            swap.Paused = true;
            Reload();
            swap = world.GetPart<BarterCircuitPart>();
            duty = swap.Worker.GetPart<ExchangeDutyPart>();
            Assert.IsFalse(duty.Ready(swap.Home));
            clock.AdvanceClock(swap.NextTick - clock.TickCount);
            Assert.AreEqual(ServiceHold.Paused, swap.Hold);
            Assert.AreEqual(1, swap.Departures);
            Assert.IsFalse(swap.Worker.HasPart<ExchangeDutyPart>());
            Assert.IsFalse(swap.Worker.HasPart<JourneyPart>());
            Assert.IsFalse(WorkerCalendarPart.Holds(swap.Worker, duty.ID, swap.Home.ID));
            Assert.IsNull(WorkEscrowPart.Find(swap.Home, duty.ID));
            Assert.IsFalse(duty.Given.HasPart<CommercialLotPart>());
            Assert.IsFalse(duty.Taken.HasPart<CommercialLotPart>());
            Assert.AreSame(swap.Home, duty.Given.GetPart<PhysicsPart>().InInventory);
            Assert.AreSame(swap.Away, duty.Taken.GetPart<PhysicsPart>().InInventory);
            Assert.AreEqual(funds, Money());
        }

        [Test] public void RepeatedRefundsStayClosedAndDoNotCountAsSales()
        {
            Open(64, networkRounds: 3);
            var line = Line(TradeFounding.SpikeRoad);
            var funds = Money();
            string first = null;
            for (int i = 0; i < 12; i++)
            {
                clock.AdvanceClock(line.NextTick - clock.TickCount);
                Assert.AreEqual(i + 1, line.Departures, line.Hold.ToString());
                first ??= line.LastOrderID;
                Assert.True(TradeOperations.SetEnabled(world, line.ServiceID, false));
                Assert.True(TradeOperations.SetEnabled(world, line.ServiceID, true));
            }
            Reload();
            line = Line(TradeFounding.SpikeRoad);
            var book = CommercialHistoryPart.Ledger(line.Away, line.ServiceID, false);
            Assert.AreEqual(3, book.Cancellations);
            Assert.AreEqual(0, book.Count + book.Wages + book.Units + book.Purchases);
            Assert.True(book.Closed(first));
            Assert.IsNull(FreightStopsPart.Order(line.Away, first));
            Assert.AreEqual(funds, Money());
        }

        [Test] public void DeathBeforePickupReleasesUncollectedCargoAfterSchedulerWithdrawal()
        {
            Open(64, networkRounds: 3);
            var line = Line(TradeFounding.SpikeRoad);
            clock.AdvanceClock(line.NextTick);
            var order = FreightStopsPart.Order(line.Away, line.LastOrderID);
            Assert.AreEqual(CommercialPhase.Reserved, order.Phase);
            var worker = line.Worker;
            CombatSystem.HandleDeath(worker, null, worker.SpatialZone);
            clock.AdvanceClock(20);
            Assert.IsFalse(world.GetPart<JourneySchedulePart>().Workers.Contains(worker));
            Assert.True(TradeOperations.SetEnabled(world, line.ServiceID, false));
            Assert.AreEqual(CommercialPhase.Canceled, order.Phase);
            Assert.IsNull(WorkEscrowPart.Find(line.Away, order.OrderID));
            Assert.IsFalse(order.Cargo.HasPart<CommercialLotPart>());
            Assert.AreSame(line.Home, order.Cargo.GetPart<PhysicsPart>().InInventory);
            Assert.IsFalse(worker.HasPart<JourneyPart>());
            Assert.IsFalse(WorkerCalendarPart.Holds(worker, order.DutyID, order.EmployerID));
            Assert.AreSame(line.Worker, worker);
        }
    }
}
