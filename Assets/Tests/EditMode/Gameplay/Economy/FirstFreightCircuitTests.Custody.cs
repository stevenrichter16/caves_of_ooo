using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed partial class FirstFreightCircuitTests
    {
        [TestCase(false)] [TestCase(true)]
        public void LossNeverGivesTheCarrierAnExtraStepOrAnExtraParcel(bool distant)
        {
            Assert.True(BusinessAction.Try(tx => Quote(false).TryBook(map, schedule, tx)));
            clock.AdvanceClock(50);
            var order = FreightStopsPart.Order(away, Trip);
            Assert.True(order.HoldsLot(worker));
            Assert.True(BusinessAction.Try(tx => order.TryDrop(worker, tx)));
            var zone = worker.SpatialZone;
            if (distant)
            {
                Assert.True(zone.MoveEntity(order.Cargo, 3, 3));
                Assert.False(order.LooseBeside(worker));
            }
            Continue();
            var trip = worker.GetPart<JourneyPart>();
            order = FreightStopsPart.Order(away, Trip);
            int step = trip.Cursor;
            var at = trip.Current;
            long sequence = trip.LastStep.Sequence;
            for (int i = 0; i < 20 && trip.LastStep.Sequence == sequence; i++) clock.AdvanceClock(1);
            Assert.AreEqual(sequence + 1, trip.LastStep.Sequence);
            Assert.AreEqual(step, trip.Cursor); Assert.AreEqual(at, trip.Current);
            Assert.AreEqual(TurnManager.ActionThreshold, trip.LastStep.Cost);
            Assert.AreEqual(distant ? JourneyOutcome.Waiting : JourneyOutcome.Recovered, trip.LastStep.Outcome);
            Assert.AreEqual(!distant, order.HoldsLot(worker));
            Assert.Zero(TradeSystem.GetDrams(worker));
            Continue();
            Assert.AreEqual(distant ? JourneyOutcome.Waiting : JourneyOutcome.Recovered,
                worker.GetPart<JourneyPart>().LastStep.Outcome);
            if (distant)
            {
                clock.AdvanceClock(20);
                Assert.AreEqual(step, worker.GetPart<JourneyPart>().Cursor);
                order = FreightStopsPart.Order(away, Trip);
                Assert.True(WorldResourceActions.Ground(order.Cargo, worker.SpatialZone));
                Assert.AreEqual(CommercialPhase.InTransit, order.Phase);
                Assert.Zero(TradeSystem.GetDrams(worker));
                return;
            }
            clock.AdvanceClock(10500);
            Assert.IsEmpty(schedule.Workers, State());
            Assert.AreEqual(CommercialPhase.Accepted, FreightStopsPart.Order(away, Trip).Phase);
            Assert.AreEqual(2, TradeSystem.GetDrams(worker));
        }
    }
}
