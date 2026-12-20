using System;
using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;
using static CavesOfOoo.Tests.JourneyBindingTests;

namespace CavesOfOoo.Tests
{
    [TestFixture]
    public sealed class JourneyCrossingTests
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

        sealed class Probe : Part
        {
            internal Func<Cell, bool> Check;
            internal bool Lethal;
            internal int Before, After, Entered;
            internal Zone EndZone;
            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID == "BeforeMove")
                {
                    Before++;
                    return Check?.Invoke(e.GetParameter<Cell>("TargetCell")) ?? true;
                }
                if (e.ID == "AfterMove") After++;
                if (e.ID == "EntityEnteredCell")
                {
                    Entered++;
                    if (Lethal)
                    {
                        var traveler = e.GetParameter<Entity>("Actor");
                        traveler.GetStat("Hitpoints").BaseValue = 0;
                        CombatSystem.HandleDeath(traveler, null, ParentEntity.SpatialZone);
                    }
                }
                if (e.ID == "EndTurn") EndZone = e.GetParameter<Zone>("Zone");
                return true;
            }
        }

        static (Zone destination, JourneyPart trip, Entity parcel, Probe mover, Probe ground) Arrange(
            FirstHourAmbushSaveTests.Fixture f, int dx = 1, int dy = 0)
        {
            Prepare(f);
            var z = f.Zone;
            string neighbor = WorldMap.GetAdjacentZoneID(z.ZoneID, dx, dy);
            var destination = new Zone(neighbor);
            f.Manager.SetActiveZone(destination);
            f.Manager.SetActiveZone(z);
            int x = dx == 1 ? Zone.Width - 1 : 20, y = dy == 1 ? Zone.Height - 1 : 10;
            int enterX = dx == 1 ? 0 : x, enterY = dy == 1 ? 0 : y;
            Assert.True(z.MoveEntity(f.Actor, x, y));
            var parcel = new Entity { ID = "flask" };
            parcel.SetTag("Item");
            parcel.AddPart(new PhysicsPart { Weight = 1, Takeable = true });
            if (!f.Actor.HasPart<InventoryPart>()) f.Actor.AddPart(new InventoryPart());
            Assert.True(f.Actor.GetPart<InventoryPart>().AddObject(parcel));
            var foot = new Entity { ID = "footing" };
            foot.SetTag("Terrain");
            foot.AddPart(new PhysicsPart());
            foot.AddPart(new WalkingFootingPart { ExtraStepEnergy = 120 });
            var ground = new Probe();
            foot.AddPart(ground);
            Assert.True(destination.AddEntity(foot, enterX, enterY));
            var mover = new Probe();
            f.Actor.AddPart(mover);
            f.Actor.AddPart(new ThrowingStatePart());
            var plan = TravelPlanner.Plan(f.Manager, f.Actor, new[] { z.ZoneID, destination.ZoneID },
                new[] { new TravelPoint(z.ZoneID, x, y) }, new[] { new TravelPoint(destination.ZoneID, enterX, enterY) });
            Assert.True(plan.Success);
            Assert.AreEqual(2, plan.Steps.Count);
            var trip = Bind(f, plan.Steps.ToArray());
            return (destination, trip, parcel, mover, ground);
        }

        [TestCase(1, 0)]
        [TestCase(0, 1)]
        public void CrossingPublishesOneCompleteLandingWithPossessionsAndSignedCost(int dx, int dy)
        {
            using var f = new FirstHourAmbushSaveTests.Fixture("Creature", false);
            var (destination, trip, parcel, mover, ground) = Arrange(f, dx, dy);
            bool coherent = false;
            int observations = 0;
            var state = f.Actor.GetPart<ThrowingStatePart>();
            state.RelocationCommitted = () =>
            {
                observations++;
                coherent = f.Actor.SpatialZone == destination && f.Zone.GetEntityCell(f.Actor) == null
                    && destination.GetEntityCell(f.Actor) != null && f.Brain.CurrentZone == destination;
            };
            var turns = Step(f);
            Assert.True(coherent);
            Assert.AreEqual(1, observations);
            Assert.AreSame(destination, f.Actor.SpatialZone);
            Assert.AreSame(destination, mover.EndZone);
            Assert.AreSame(f.Zone, f.Manager.ActiveZone);
            Assert.False(f.Zone.GetEntitiesWithTag("Creature").Contains(f.Actor));
            Assert.True(destination.GetEntitiesWithTag("Creature").Contains(f.Actor));
            Assert.AreSame(f.Actor, parcel.GetPart<PhysicsPart>().InInventory);
            Assert.AreEqual(1, f.Actor.GetPart<InventoryPart>().Objects.Count(p => p == parcel));
            Assert.AreEqual(1, state.MovementRevision);
            Assert.AreEqual((1, 1, 1), (mover.Before, mover.After, ground.Entered));
            Assert.True(Noise.Recent(f.Actor, 0));
            Assert.True(trip.Arrived);
            Assert.AreEqual(JourneyOutcome.Arrived, trip.LastStep.Outcome);
            Assert.AreEqual(1120, trip.LastStep.Cost);
            Assert.AreEqual(-119, trip.RemainingEnergy);
            Assert.False(turns.IsRegistered(f.Actor));
            Assert.True(trip.HasStoredEnergy);
            Assert.True(ZoneRetention.Retains(destination));
            Assert.False(f.Manager.WorldMap.Visited.Cast<bool>().Any(v => v));
        }

        [TestCase("veto")]
        [TestCase("occupy")]
        [TestCase("suspend")]
        [TestCase("duplicate")]
        [TestCase("exception")]
        public void RejectedLandingPreservesMembershipAndASecondAttemptCanCross(string failure)
        {
            using var f = new FirstHourAmbushSaveTests.Fixture("Creature", false);
            var (destination, trip, parcel, mover, ground) = Arrange(f);
            var blocker = new Entity { ID = failure == "duplicate" ? f.Actor.ID : "late" };
            blocker.SetTag("Creature");
            mover.Check = landing =>
            {
                if (failure == "occupy") destination.AddEntity(blocker, landing.X, landing.Y);
                if (failure == "duplicate") destination.AddEntity(blocker, 4, 12);
                if (failure == "suspend") trip.Suspended = true;
                if (failure == "exception") throw new InvalidOperationException();
                return failure != "veto";
            };
            var state = f.Actor.GetPart<ThrowingStatePart>();
            Noise.Mark(f.Actor);
            int stamp = f.Actor.GetIntProperty(Noise.Property);
            var turns = Step(f);
            Assert.AreEqual(1, turns.GetEnergy(f.Actor));
            Assert.True(turns.IsRegistered(f.Actor));
            Assert.AreEqual(JourneyOutcome.Blocked, trip.LastStep.Outcome);
            Assert.AreEqual(0, trip.Cursor);
            Assert.False(trip.HasStoredEnergy);
            Assert.AreEqual((79, 10), f.Zone.GetEntityPosition(f.Actor));
            Assert.AreSame(f.Zone, f.Actor.SpatialZone);
            Assert.AreSame(f.Zone, f.Brain.CurrentZone);
            Assert.AreSame(f.Zone, mover.EndZone);
            Assert.IsNull(destination.GetEntityCell(f.Actor));
            Assert.AreEqual(0, state.MovementRevision);
            Assert.AreEqual(stamp, f.Actor.GetIntProperty(Noise.Property));
            Assert.AreSame(f.Actor, parcel.GetPart<PhysicsPart>().InInventory);
            Assert.AreEqual((1, 0, 0), (mover.Before, mover.After, ground.Entered));
            if (blocker.SpatialZone != null) Assert.True(destination.RemoveEntity(blocker));
            mover.Check = null;
            trip.Suspended = false;
            Step(f);
            Assert.AreEqual((2, 1, 1), (mover.Before, mover.After, ground.Entered));
            Assert.True(trip.Arrived);
        }

        [Test]
        public void DeathAfterCommitDropsTheOriginalParcelOnlyAtTheLanding()
        {
            using var f = new FirstHourAmbushSaveTests.Fixture("Creature", false);
            var (destination, trip, parcel, mover, ground) = Arrange(f);
            ground.Lethal = true;
            Step(f);
            Assert.True(CombatSystem.IsDeathHandled(f.Actor));
            Assert.IsNull(f.Zone.GetEntityCell(f.Actor));
            Assert.IsNull(destination.GetEntityCell(f.Actor));
            Assert.IsNull(f.Zone.GetEntityCell(parcel));
            Assert.AreSame(destination.GetCell(0, 10), destination.GetEntityCell(parcel));
            Assert.AreEqual((1, 1, 1), (mover.Before, mover.After, ground.Entered));
            Assert.True(trip.LastStep.Relocated);
            Assert.IsNull(trip.LastStep.Actual);
        }

        [Test]
        public void UnsupportedGripHasNoRemovalOrRelocationSideEffects()
        {
            using var f = new FirstHourAmbushSaveTests.Fixture("Creature", false);
            var (destination, trip, parcel, mover, ground) = Arrange(f);
            f.Actor.Statistics["Strength"] = new Stat { Name = "Strength", Owner = f.Actor, BaseValue = 16, Max = 30 };
            var load = new Entity { ID = "chest" };
            load.AddPart(new PhysicsPart { Weight = 60, Takeable = true });
            Assert.True(f.Zone.AddEntity(load, 78, 10));
            Assert.AreEqual(DragVerdict.Ok, DragSystem.TryGrab(f.Actor, load, f.Zone));
            var grip = f.Actor.GetPart<DragPart>();
            var turns = Step(f);
            Assert.True(turns.IsRegistered(f.Actor));
            Assert.AreSame(grip, f.Actor.GetPart<DragPart>());
            Assert.AreSame(load, DragSystem.GetDragged(f.Actor));
            Assert.AreSame(f.Actor, DragSystem.GetDragger(load));
            Assert.AreEqual(0, f.Actor.GetPart<ThrowingStatePart>().MovementRevision);
            Assert.AreEqual((0, 0, 0), (mover.Before, mover.After, ground.Entered));
            Assert.AreEqual(0, trip.Cursor);
            Assert.IsNull(destination.GetEntityCell(f.Actor));
            Assert.AreSame(f.Actor, parcel.GetPart<PhysicsPart>().InInventory);
        }
    }
}
