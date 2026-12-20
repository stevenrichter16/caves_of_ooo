using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class JourneyOwnershipTests
    {
        TurnManager prior;
        Entity world;

        [SetUp]
        public void Before()
        {
            prior = TurnManager.Active;
            world = TurnManager.World;
            TurnManager.World = null;
            FactionManager.Initialize();
        }

        [TearDown]
        public void After()
        {
            FactionManager.Reset();
            TurnManager.World = world;
            typeof(TurnManager).GetProperty("Active").SetValue(null, prior);
        }

        static void PlaceFooting(Zone zone, int amount, string id)
        {
            var ground = new Entity { ID = id };
            ground.SetTag("Terrain");
            ground.AddPart(new PhysicsPart());
            ground.AddPart(new RenderPart());
            ground.AddPart(new WalkingFootingPart { ExtraStepEnergy = amount });
            Assert.True(zone.AddEntity(ground, 21, 10));
        }

        [TestCase(false, false)]
        [TestCase(false, true)]
        [TestCase(true, false)]
        [TestCase(true, true)]
        public void PlayerDepartureHandsOffOneSignedBalanceAcrossContinue(bool soft, bool saveAway)
        {
            using var f = new FirstHourAmbushSaveTests.Fixture("Creature", false);
            JourneyBindingTests.Prepare(f);
            var home = f.Zone;
            var actor = f.Actor;
            var player = f.Player;
            var manager = f.Manager;
            TravelPoint Point(int x) => new TravelPoint(home.ZoneID, x, 10);
            var trip = JourneyBindingTests.Bind(f, new[] { Point(20), Point(21), Point(22) });
            if (soft)
            {
                PlaceFooting(home, 300, "mud");
                PlaceFooting(home, 500, "deep");
            }
            var turns = JourneyBindingTests.Step(f, soft ? 1001 : 1900);
            int expected = soft ? -499 : 900;
            Assert.AreEqual(expected, turns.GetEnergy(actor));
            Assert.AreEqual(1, trip.LastStep.Sequence);
            Assert.AreEqual(Point(21), trip.Current);
            Assert.AreEqual(soft ? 500 : 0, trip.LastStep.Footing);
            var away = new Zone("Overworld.1.0.0");
            Assert.True(home.TryTransferEntityTo(player, away, 2, 2));
            turns.LeaveActiveZone(actor);
            turns.LeaveActiveZone(actor);
            manager.SetActiveZone(away);
            Assert.False(turns.IsRegistered(actor));
            Assert.True(trip.HasStoredEnergy);
            Assert.AreEqual(expected, trip.RemainingEnergy);
            turns.AddEntity(actor);
            Assert.False(turns.IsRegistered(actor), "An inactive worker has no second queue entry.");
            manager.UnloadZone(home.ZoneID);
            Assert.AreSame(home, manager.CachedZones[home.ZoneID]);

            void Continue()
            {
                string id = actor.ID;
                var saved = HotbarSaveFixture.RoundTrip(GameSessionState.Capture("journey", "handoff", manager, turns, player));
                manager = saved.ZoneManager;
                turns = saved.TurnManager;
                player = saved.Player;
                home = manager.CachedZones[home.ZoneID];
                away = manager.CachedZones[away.ZoneID];
                actor = home.GetReadOnlyEntities().Single(e => e.ID == id);
                trip = actor.GetPart<JourneyPart>();
                Assert.AreSame(player, turns.CurrentActor);
                Assert.True(turns.WaitingForInput);
                Assert.AreEqual(1, trip.LastStep.Sequence);
                Assert.AreEqual(Point(21), trip.Current);
                Assert.AreEqual(Point(22), trip.Next);
            }

            if (saveAway) Continue();
            Assert.False(turns.IsRegistered(actor));
            Assert.True(trip.HasStoredEnergy);
            Assert.AreEqual(expected, trip.RemainingEnergy);
            Assert.True(away.TryTransferEntityTo(player, home, 2, 2));
            manager.SetActiveZone(home);
            var brain = actor.GetPart<BrainPart>();
            var random = brain.Rng;
            turns.EnterActiveZone(actor, home);
            turns.EnterActiveZone(actor, home);
            Assert.AreSame(random, brain.Rng);
            if (!saveAway) Continue();
            Assert.AreEqual(1, turns.Entities.Count(e => e == actor));
            Assert.False(trip.HasStoredEnergy);
            Assert.AreEqual(0, trip.RemainingEnergy);
            Assert.AreEqual(expected, turns.GetEnergy(actor));
            Assert.AreEqual(1, trip.LastStep.Sequence);
            Assert.AreEqual(0, turns.TickCount);
            Assert.AreSame(home, actor.GetPart<BrainPart>().CurrentZone);
            Assert.AreSame(home.GetCell(21, 10), home.GetEntityCell(actor));
        }
    }
}
