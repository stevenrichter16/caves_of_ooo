using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;
using static CavesOfOoo.Tests.TravelPartyTests;

namespace CavesOfOoo.Tests
{
    [TestFixture]
    public sealed partial class CarriedReportTests
    {
        Entity world;
        TurnManager turns;
        Zone prior;
        [SetUp] public void Start()
        {
            turns = TurnManager.Active;
            world = TurnManager.World;
            prior = SettlementRuntime.ActiveZone;
            TurnManager.World = null;
            FactionManager.Initialize();
        }
        [TearDown] public void Stop()
        {
            FactionManager.Reset();
            TurnManager.World = world;
            SettlementRuntime.ActiveZone = prior;
            typeof(TurnManager).GetProperty("Active").SetValue(null, turns);
        }

        static Entity Person(Caravan party, Zone zone, int x, int y)
        {
            var actor = party.Scene.Manager.Factory.CreateEntity("GleanersPorter");
            Assert.True(zone.AddEntity(actor, x, y));
            actor.GetPart<BrainPart>().CurrentZone = zone;
            return actor;
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ARealCourierOutrunsTwoCopiesOfAnOlderAccountWithoutRefreshingIt(bool save)
        {
            using var party = new Caravan(0);
            var witness = Person(party, party.Home, Zone.Width - 2, 11);
            var subject = Person(party, party.Home, Zone.Width - 4, 10);
            var listener = Person(party, party.Beyond, 1, 11);
            var here = new TravelPoint(party.Home.ZoneID, Zone.Width - 4, 10);
            Assert.True(WayReportsPart.TryObserve(witness, here, WayFinding.Seen, subject, out var first));
            Assert.False(WayReportsPart.TryShare(witness, listener, first.ID));
            for (int i = 0; i < 2; i++)
            {
                var worker = party.Workers[i];
                Assert.True(WayReportsPart.TryShare(witness, worker, first.ID));
                worker.AddPart(new CarryReportPart { Listener = listener, Earliest = 30, ReportID = first.ID });
            }
            TurnManager.Active.AdvanceClock(1);
            Assert.True(party.Home.MoveEntity(subject, Zone.Width - 4, 11));
            var there = new TravelPoint(party.Home.ZoneID, Zone.Width - 4, 11);
            Assert.True(WayReportsPart.TryObserve(witness, there, WayFinding.Seen, subject, out var update));
            Assert.AreEqual(first.ID, update.Corrects);
            Assert.True(WayReportsPart.TryShare(witness, party.Workers[2], update.ID));
            party.Workers[2].AddPart(new CarryReportPart { Listener = listener, ReportID = update.ID });
            TurnManager.Active.AdvanceClock(9);
            Assert.IsNull(listener.GetPart<WayReportsPart>()?.Latest(WayFinding.Seen, subject.ID));
            TurnManager.Active.AdvanceClock(10);
            Assert.AreEqual(20, listener.GetPart<WayReportsPart>().Find(update.ID).Delivered);
            Assert.IsNull(listener.GetPart<WayReportsPart>().Find(first.ID));
            string listenerID = listener.ID;
            if (save)
            {
                party.Resume();
                listener = party.Beyond.GetAllEntities().Single(e => e.ID == listenerID);
            }
            TurnManager.Active.AdvanceClock(10);
            var local = listener.GetPart<WayReportsPart>();
            Assert.AreEqual(update.ID, local.Latest(WayFinding.Seen, subject.ID).ID);
            Assert.AreEqual(1, local.Find(update.ID).Observed);
            Assert.AreEqual(30, local.Find(first.ID).Delivered);
            Assert.AreEqual(2, local.Records.Count);
            Assert.AreEqual(1, local.Records.Select(r => r.SourceID).Distinct().Count());
            Assert.AreEqual(0, TradeSystem.GetDrams(listener));
            Assert.False(WayReportsPart.TryShare(party.Workers[0], listener, first.ID));
            TurnManager.Active.AdvanceClock(WorldClock.DayLengthTicks);
            Assert.False(local.Find(update.ID).Fresh);
            Assert.False(WayReportsPart.TryShare(listener, party.Workers[1], update.ID));
            party.CheckCustody();
        }
    }
}
