using System;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using NUnit.Framework;
using static CavesOfOoo.Tests.JourneyBindingTests;

namespace CavesOfOoo.Tests
{
    public sealed class WayReportsTests
    {
        FirstHourAmbushSaveTests.Fixture scene;
        TurnManager prior;
        Entity world;
        Entity Traveler => scene.Actor;
        TravelPoint At(int x, int y = 10) => new TravelPoint(scene.Zone.ZoneID, x, y);
        Entity Place(int x, int y, string name = "GleanersPorter")
        {
            var e = scene.Manager.Factory.CreateEntity(name);
            Assert.True(scene.Zone.AddEntity(e, x, y));
            return e;
        }

        [SetUp]
        public void Begin()
        {
            prior = TurnManager.Active;
            world = TurnManager.World;
            TurnManager.World = null;
            FactionManager.Initialize();
            scene = new FirstHourAmbushSaveTests.Fixture("GleanersPorter", false);
            Prepare(scene);
        }

        [TearDown]
        public void End()
        {
            scene.Dispose();
            FactionManager.Reset();
            TurnManager.World = world;
            typeof(TurnManager).GetProperty("Active").SetValue(null, prior);
        }

        sealed class Assignment : Part, ISearchWork
        {
            internal bool Permit;
            internal int Signed;
            public bool TryCheck(SearchAimPart aim, InventoryTransaction tx) => Permit;
            public bool TryCheckIn(SearchAimPart aim, InventoryTransaction tx)
            {
                tx.Do(() => Signed++, () => Signed--);
                return true;
            }
        }

        (JourneyPart trip, SearchAimPart aim, Assignment task) Appoint(Entity target, TravelPoint[] path)
        {
            var aim = new SearchAimPart { WorkID = "work", SubjectID = target.ID, Counter = Place(19,10) };
            var task = new Assignment();
            Traveler.AddPart(aim);
            Traveler.AddPart(task);
            var full = path.Concat(path.Reverse().Skip(1)).ToArray();
            return (Bind(scene, full, new[] { path.Length-1, full.Length-1 }), aim, task);
        }

        [Test]
        public void LocalReportsPreserveSourceCorrectionAndDeliveryThroughContinue()
        {
            var witness = Place(21,9);
            var relay = Place(22,9);
            var target = Place(24,10);
            Assert.True(WayReportsPart.TryObserve(witness, At(24), WayFinding.Seen, target, out var first));
            Assert.True(WayReportsPart.TryShare(witness, relay, first.ID));
            Assert.False(WayReportsPart.TryShare(relay, Traveler, first.ID), "Too far");
            Assert.True(WayReportsPart.TryShare(witness, Traveler, first.ID));
            Assert.True(scene.Zone.MoveEntity(relay, 20,9));
            Assert.False(WayReportsPart.TryShare(relay, Traveler, first.ID), "Same source");
            Assert.True(scene.Zone.MoveEntity(target, 25,10));
            Step(scene, tick: 5);
            Assert.True(WayReportsPart.TryObserve(witness, At(25), WayFinding.Seen, target, out var update));
            Step(scene, tick: 15);
            Assert.True(WayReportsPart.TryShare(witness, Traveler, update.ID));
            string subject = target.ID;
            scene.RoundTrip();
            var local = Traveler.GetPart<WayReportsPart>();
            Assert.AreEqual(2, local.Records.Count);
            var latest = local.Latest(WayFinding.Seen, subject);
            Assert.AreEqual(first.ID, latest.Corrects);
            Assert.AreEqual(first.SourceID, latest.SourceID);
            Assert.AreEqual(5, latest.Observed);
            Assert.AreEqual(15, latest.Delivered);
            Assert.AreEqual(At(25), latest.At);
            Assert.IsNull(scene.Player.GetPart<WayReportsPart>());
        }

        [Test]
        public void SurveyIsBoundedAndPrivateOrStaleNewsCannotTravel()
        {
            var witness = Place(20,9);
            var target = Place(25,10);
            Assert.False(WayReportsPart.TryObserve(witness, At(25,11), WayFinding.Seen, target, out _));
            Assert.True(WayReportsPart.TryObserve(witness, At(25), WayFinding.Seen, target, out var secret, false));
            Assert.False(WayReportsPart.TryShare(witness, Traveler, secret.ID));
            Assert.True(WayReportsPart.TryObserve(witness, At(25), WayFinding.Seen, target, out var publicFact));
            Assert.AreEqual(4, WayReportsPart.Survey(witness, Enumerable.Range(21,7).Select(x => At(x,9))));
            Assert.False(WayReportsPart.TryObserve(witness, At(60), WayFinding.Open, null, out _));
            Assert.False(WayReportsPart.TryShare(witness, scene.Player, publicFact.ID));
            Step(scene, tick: WorldClock.DayLengthTicks);
            Assert.False(WayReportsPart.TryShare(witness, Traveler, publicFact.ID));
            Assert.IsNull(Traveler.GetPart<WayReportsPart>());
        }

        [TestCase(false)]
        [TestCase(true)]
        public void SearchChangesUnderwayOrAtAHeldStopOnlyAfterNewsReachesTheSearcher(bool held)
        {
            var target = Place(24,13);
            var bundle = scene.Manager.Factory.CreateEntity("LampOil");
            Assert.True(Traveler.GetPart<InventoryPart>().AddObject(bundle));
            var (trip, aim, task) = Appoint(target, new[] { At(20),At(21),At(22),At(23) });
            Step(scene);
            if (held)
            {
                Step(scene); Step(scene); Step(scene);
                Assert.AreEqual(3, trip.PendingVisit);
            }
            var here = trip.Current;
            var witness = Place(here.X,9);
            Assert.True(WayReportsPart.TryObserve(witness, At(24,13), WayFinding.Seen, target, out var heard));
            Assert.False(aim.TryRedirect(heard));
            Assert.True(WayReportsPart.TryShare(witness, Traveler, heard.ID));
            Assert.True(aim.TryRedirect(Traveler.GetPart<WayReportsPart>().Find(heard.ID)));
            Assert.True(scene.Zone.MoveEntity(target, 50,10));
            Step(scene);
            Assert.AreEqual(here, trip.Current, "Decision takes a turn");
            Assert.AreEqual(WalkResponse.Redirect, aim.Response);
            var redirected = trip.Steps[trip.RequiredVisits[0]];
            Assert.AreEqual(12, redirected.Y, "Approach the report, never track the unseen target");
            Assert.AreSame(Traveler, bundle.GetPart<PhysicsPart>().InInventory);
            Assert.False(aim.TryRedirect(Traveler.GetPart<WayReportsPart>().Find(heard.ID)));
            task.Permit = true;
            for (int i=0; i<32 && !trip.Arrived; i++) Step(scene);
            Assert.True(trip.Arrived);
            Assert.AreEqual(At(20), trip.Current);
            Assert.True(aim.CheckedIn);
            Assert.AreEqual(1, task.Signed);
            Assert.AreSame(Traveler, bundle.GetPart<PhysicsPart>().InInventory);
        }

        [Test]
        public void SmallObstacleReconnectsWithoutDroppingTheScheduledVisit()
        {
            var (trip, aim, task) = Appoint(Place(28,10), new[] { At(20),At(21),At(22),At(23),At(24) });
            var wall = Place(21,10,"Wall");
            Step(scene);
            Assert.AreEqual(0, trip.Cursor);
            Assert.AreEqual(WalkResponse.Reconnect, aim.Response);
            Assert.AreEqual(At(24), trip.Steps[trip.RequiredVisits[0]]);
            Assert.AreEqual(6, trip.RequiredVisits[0]);
            Assert.False(trip.Steps.Take(6).Contains(At(21)));
            scene.Zone.RemoveEntity(wall);
            task.Permit = true;
            for (int i=0; i<16 && !trip.Arrived; i++) Step(scene);
            Assert.True(trip.Arrived);
            Assert.AreEqual(1, task.Signed);
        }

        [Test]
        public void NewlyHostileApproachRetreatsAndWaitsForClearance()
        {
            var (trip, aim, task) = Appoint(Place(28,10), new[] { At(20),At(21),At(22),At(23),At(24) });
            Step(scene);
            scene.Brain.SightRadius = 2;
            var threat = Place(23,10);
            threat.SetTag("Faction", "OutlandRaiders");
            Assert.True(FactionManager.IsHostile(threat, Traveler));
            Step(scene);
            Assert.AreEqual(WalkResponse.Retreat, aim.Response);
            Assert.AreEqual(At(21), trip.Current);
            Step(scene);
            Assert.AreEqual(At(20), trip.Current);
            Step(scene);
            Assert.AreEqual(At(20), trip.Current);
            Assert.False(trip.Arrived);
            Assert.AreEqual(0, task.Signed);
            scene.Zone.RemoveEntity(threat);
            task.Permit = true;
            for (int i=0; i<16 && !trip.Arrived; i++) Step(scene);
            Assert.True(trip.Arrived);
            Assert.AreEqual(1, task.Signed);
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void RecallWhileHomeUnderwayOrHoldingChecksInOnce(int advance)
        {
            var (trip, aim, task) = Appoint(Place(25,10), new[] { At(20),At(21),At(22) });
            for (int i=0; i<advance; i++) Step(scene);
            Assert.True(aim.Recall());
            Assert.False(aim.Recall());
            for (int i=0; i<6 && !trip.Arrived; i++) Step(scene);
            Assert.True(trip.Arrived);
            Assert.AreEqual(At(20), trip.Current);
            Assert.AreEqual(1, task.Signed);
            Assert.True(aim.Recalled && aim.Returning && aim.CheckedIn);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void InformedWorkerRechecksTheNewShortcutWhileOlderRoadStillWorks(bool reopen)
        {
            var witness = Place(20,9);
            var target = Place(28,10);
            var wall = Place(22,10,"Wall");
            var (trip, aim, _) = Appoint(target, new[] { At(20), At(21), At(21,11), At(22,11),
                At(23,11), At(23), At(24) });
            Assert.True(WayReportsPart.TryObserve(witness, At(22), WayFinding.Blocked, null, out var closed));
            scene.Zone.RemoveEntity(wall);
            Assert.True(WayReportsPart.TryObserve(witness, At(22), WayFinding.Open, null, out var opened));
            Assert.AreEqual(closed.ID, opened.Corrects);
            Assert.True(WayReportsPart.TryShare(witness, Traveler, opened.ID));
            var actual = scene.Manager.Factory.CreateEntity("LampOil");
            Assert.True(Traveler.GetPart<InventoryPart>().AddObject(actual));
            if (!reopen) Assert.True(scene.Zone.AddEntity(wall,22,10));
            Step(scene);
            Assert.AreEqual(reopen ? 4 : 6, trip.RequiredVisits[0]);
            Assert.AreEqual(reopen ? WalkResponse.Shortcut : WalkResponse.None, aim.Response);
            Assert.AreEqual(reopen ? 0 : 1, trip.Cursor);
            Assert.AreEqual(At(24), trip.Steps[trip.RequiredVisits[0]]);
            Assert.AreSame(Traveler, actual.GetPart<PhysicsPart>().InInventory);
        }
    }
}
