using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed partial class TradeFoundingTests
    {
        [TestCase("retrieved")] [TestCase("gone")] [TestCase("recall")]
        public void ASearchUsesTheLastSightingAndItsOwnFundedReturn(string mode)
        {
            Open(64);
            var carrier = service.Worker;
            var sponsor = service.Home;
            var original = FreightStopsPart.Order(service.Away, service.LastOrderID);
            var site = carrier.GetPart<JourneyPart>().Current;
            var zone = carrier.SpatialZone;
            Assert.True(WayReportsPart.TryObserve(sponsor, site, WayFinding.Seen, carrier, out var report));
            Assert.True(report.MayRelay);
            var lot = original.Cargo;
            CombatSystem.HandleDeath(carrier, null, zone);
            Assert.AreSame(zone, lot.SpatialZone);
            if (mode == "gone") Assert.True(zone.RemoveEntity(lot));
            var rescue = scope.Factory.CreateEntity("GleanersPorter");
            var square = TradePosts.Stances(sponsor).First(p => LocalPorterPart.ClearStep(rescue, zone, zone.GetCell(p.X, p.Y)));
            Assert.True(zone.AddEntity(rescue, square.X, square.Y));
            rescue.GetPart<BrainPart>().CurrentZone = zone;
            rescue.GetPart<BrainPart>().ClearGoals();
            TradeSystem.SetDrams(sponsor, 1);
            TradeSystem.SetDrams(rescue, 0);
            var job = SearchCommissionPart.Post(sponsor, original, service.RoadID, 3, mode == "recall" ? 1 : 1000);
            Assert.NotNull(job);
            Assert.False(job.Hire(rescue));
            Assert.AreEqual(SearchOutcome.Vacancy, job.Outcome);
            Assert.IsNull(rescue.GetPart<JourneyPart>());
            TradeSystem.SetDrams(sponsor, 10);
            Assert.True(job.Hire(rescue));
            Assert.AreEqual(7, TradeSystem.GetDrams(sponsor));
            Assert.AreEqual(0, TradeSystem.GetDrams(rescue));
            Assert.IsNull(SearchCommissionPart.Post(sponsor, original, service.RoadID, 3, 1000));
            string key = job.ID;
            Reload();
            job = SearchCommissionPart.Find(world, key);
            clock.AdvanceClock(300);
            var agent = job.Agent;
            Assert.AreEqual(SearchOutcome.Returned, job.Outcome,
                $"at {agent.GetPart<JourneyPart>()?.Cursor}, aim {agent.GetPart<SearchAimPart>()?.Returning}, latest {agent.GetPart<JourneyPart>()?.LastStep.Outcome}");
            Assert.AreEqual(mode == "recall" ? SearchOutcome.Recalled :
                mode == "gone" ? SearchOutcome.Checked : SearchOutcome.Recovered, job.Finding);
            Assert.AreEqual(3, TradeSystem.GetDrams(agent));
            Assert.AreEqual(7, TradeSystem.GetDrams(job.Sponsor));
            Assert.AreEqual(0, TradeSystem.GetDrams(service.Worker));
            Assert.IsNull(agent.GetPart<JourneyPart>());
            Assert.IsNull(WorkEscrowPart.Find(job.Sponsor, key));
            Assert.AreEqual(20, WorkEscrowPart.Find(service.Away, service.LastOrderID).Amount);
            Assert.AreEqual(CommercialPhase.InTransit, job.Order.Phase);
            Assert.AreEqual(mode == "retrieved", job.Order.StoredAt == job.Sponsor);
            Assert.False(job.Hire(agent));
            Assert.IsEmpty(world.GetPart<JourneySchedulePart>().Workers);
        }
    }
}
