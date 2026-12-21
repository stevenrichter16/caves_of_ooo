using System.Collections.Generic;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    [TestFixture]
    public sealed class JourneyBindingTests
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

        internal static void Prepare(FirstHourAmbushSaveTests.Fixture f)
        {
            _ = new TurnManager();
            f.Actor.Statistics["Hitpoints"] = new Stat { Owner = f.Actor, Name = "Hitpoints", BaseValue = 100, Max = 100 };
            f.Brain.ClearGoals();
            f.Brain.Passive = true;
        }

        internal static JourneyPart Bind(FirstHourAmbushSaveTests.Fixture f, TravelPoint[] path, int[] stops = null)
        {
            var tx = new InventoryTransaction();
            Assert.True(WorkerCalendarPart.TryReserve(f.Actor, "work", "owner", WorldClock.CurrentTick, int.MaxValue, tx));
            Assert.True(JourneyPart.TryBind(f.Actor, "work", "owner", path, 7, stops, tx));
            tx.Commit();
            return f.Actor.GetPart<JourneyPart>();
        }

        internal static TurnManager Step(FirstHourAmbushSaveTests.Fixture f, int energy = 1001, int tick = 0)
        {
            var turns = new TurnManager();
            turns.RestoreSavedState(tick, false, null, new List<TurnManager.SavedTurnEntry>
            {
                new TurnManager.SavedTurnEntry { Entity = f.Actor, Energy = energy },
                new TurnManager.SavedTurnEntry { Entity = f.Player, Energy = TurnManager.ActionThreshold }
            });
            Assert.AreSame(f.Player, turns.ProcessUntilPlayerTurn());
            return turns;
        }

        sealed class Checkpoint : Part, IJourneyVisit
        {
            internal int Paid;
            internal bool Veto;
            public bool TryVisit(JourneyPart trip, int occurrence, InventoryTransaction tx)
            {
                Assert.AreEqual(occurrence, trip.PendingVisit);
                Assert.AreSame(ParentEntity, TurnManager.Active.CurrentActor);
                tx.Do(() => Paid++, () => Paid--);
                tx.BeforeCommit(() => !Veto);
                return true;
            }
        }

        [Test]
        public void ResumeOrderedRepeatAndRequireASeparateCommittedVisit()
        {
            using var f = new FirstHourAmbushSaveTests.Fixture("Creature", false);
            Prepare(f);
            TravelPoint P(int x) => new TravelPoint(f.Zone.ZoneID, x, 10);
            var path = new[] { P(20), P(21), P(20), P(21), P(22) };
            var stops = new[] { 1, 3 };
            var journey = Bind(f, path, stops);
            path[1] = P(60);
            stops[0] = 4;
            Assert.False(journey.TryAct(f.Manager, TurnManager.Active).Consumed);
            Assert.True(ZoneRetention.Retains(f.Zone));
            Assert.AreEqual(1, Step(f).GetEnergy(f.Actor));
            Assert.AreEqual(1, journey.PendingVisit);
            Assert.AreEqual(P(21), journey.Current);
            f.RoundTrip();
            journey = f.Actor.GetPart<JourneyPart>();
            Assert.True(journey.Enrolled);
            Assert.AreEqual(1, journey.LastStep.Sequence);
            Assert.AreEqual(7, journey.Revision);
            Assert.AreEqual(f.Actor.ID, journey.WorkerID);
            Assert.AreEqual(P(20), journey.Home);
            Assert.AreEqual(P(20), journey.Next);
            Assert.AreEqual(1, journey.PendingVisit);
            Assert.AreEqual(1, Step(f).GetEnergy(f.Actor));
            Assert.AreEqual(JourneyOutcome.Waiting, journey.LastStep.Outcome);
            var payments = new Checkpoint { Veto = true };
            f.Actor.AddPart(payments);
            Assert.AreEqual(1, Step(f).GetEnergy(f.Actor));
            Assert.AreEqual(0, payments.Paid);
            Assert.AreEqual(1, journey.PendingVisit);
            payments.Veto = false;
            Assert.AreEqual(1, Step(f).GetEnergy(f.Actor));
            Assert.AreEqual(1, payments.Paid);
            Assert.AreEqual(1, journey.Cursor);
            Assert.AreEqual(JourneyOutcome.Visited, journey.LastStep.Outcome);
            Assert.True(f.Actor.RemovePart(payments));
            f.RoundTrip();
            journey = f.Actor.GetPart<JourneyPart>();
            Assert.AreEqual(-1, journey.PendingVisit);
            Assert.AreEqual(1, Step(f).GetEnergy(f.Actor));
            Assert.AreEqual(P(20), journey.Current);
            var early = new InventoryTransaction();
            Assert.False(WorkerCalendarPart.TryRelease(f.Actor, "work", "owner", early));
            Assert.False(JourneyPart.TryRelease(f.Actor, "work", "owner", early));
            early.Rollback();
            Assert.AreEqual(1, Step(f).GetEnergy(f.Actor));
            Assert.AreEqual(3, journey.PendingVisit);
            Assert.AreEqual(P(21), journey.Current);
            f.Actor.AddPart(payments);
            Step(f);
            Assert.AreEqual(2, payments.Paid);
            Assert.False(journey.Arrived);
            Step(f);
            Assert.True(journey.Arrived);
            Assert.AreEqual(P(22), journey.Current);
            Assert.AreEqual(P(22), journey.LastStep.Actual);
            Assert.AreEqual(JourneyOutcome.Arrived, journey.LastStep.Outcome);
            Assert.AreEqual(8, journey.LastStep.Sequence);
            var release = new InventoryTransaction();
            Assert.True(JourneyPart.TryRelease(f.Actor, "work", "owner", release));
            release.Rollback();
            Assert.True(WorkerCalendarPart.Holds(f.Actor, "work", "owner"));
            Assert.True(journey.Enrolled);
            release = new InventoryTransaction();
            Assert.True(JourneyPart.TryRelease(f.Actor, "work", "owner", release));
            release.Commit();
            Assert.False(WorkerCalendarPart.Holds(f.Actor, "work", "owner"));
            Assert.False(f.Actor.HasPart<JourneyPart>());
            Assert.False(ZoneRetention.Retains(f.Zone));
        }

        [Test]
        public void RejectWrongWorkerMalformedWalkStolenClaimAndRollbackEverything()
        {
            using var f = new FirstHourAmbushSaveTests.Fixture("Creature", false);
            Prepare(f);
            var tx = new InventoryTransaction();
            TravelPoint P(int x) => new TravelPoint(f.Zone.ZoneID, x, 10);
            var steps = new[] { P(20), P(21) };
            bool Try(TravelPoint[] path, int[] stops = null) =>
                JourneyPart.TryBind(f.Actor, "trip", "owner", path, 1, stops, tx);
            Assert.False(Try(steps));
            Assert.True(WorkerCalendarPart.TryReserve(f.Actor, "trip", "owner", 0, 1000, tx));
            var nested = new InventoryTransaction();
            Assert.False(JourneyPart.TryBind(f.Actor, "trip", "owner", steps, 1, null, nested));
            nested.Rollback();
            Assert.False(JourneyPart.TryBind(f.Actor, "trip", "wrong", steps, 1, null, tx));
            Assert.False(Try(new[] { P(21), P(20) }));
            Assert.False(Try(new[] { P(20), P(22) }));
            Assert.False(Try(new[] { P(20), new TravelPoint(f.Zone.ZoneID, 21, 10, WalkLevel.Upper) }));
            Assert.False(Try(steps, new[] { 1, 0 }));
            Assert.False(Try(steps, new[] { 1, 1 }));
            Assert.False(Try(steps, new[] { 1, 2 }));
            Assert.True(Try(steps));
            Assert.False(Try(steps));
            Assert.False(f.Actor.GetPart<JourneyPart>().Enrolled);
            tx.Rollback();
            Assert.False(f.Actor.HasPart<JourneyPart>());
            Assert.False(f.Actor.HasPart<WorkerCalendarPart>());
        }

        [Test]
        public void AmbiguousStopProvidersCannotConsumeTheVisit()
        {
            using var f = new FirstHourAmbushSaveTests.Fixture("Creature", false);
            Prepare(f);
            var trip = Bind(f, new[] { new TravelPoint(f.Zone.ZoneID, 20, 10) }, new[] { 0 });
            var first = new Checkpoint();
            var second = new Checkpoint();
            f.Actor.AddPart(first);
            f.Actor.AddPart(second);
            Step(f);
            Assert.AreEqual(0, first.Paid + second.Paid);
            Assert.AreEqual(0, trip.PendingVisit);
            Assert.False(trip.Arrived);
            f.Actor.RemovePart(first);
            Step(f);
            Assert.AreEqual(1, second.Paid);
            Assert.True(trip.Arrived);
        }

        [Test]
        public void WaitWhenSuspendedOrDisplacedWithoutInventingProgress()
        {
            using var f = new FirstHourAmbushSaveTests.Fixture("Creature", false);
            Prepare(f);
            TravelPoint P(int x) => new TravelPoint(f.Zone.ZoneID, x, 10);
            var journey = Bind(f, new[] { P(20), P(21), P(22) });
            journey.Suspended = true;
            Step(f);
            Assert.AreEqual((20, 10), f.Zone.GetEntityPosition(f.Actor));
            journey.Suspended = false;
            Assert.True(f.Zone.MoveEntity(f.Actor, 22, 10));
            Step(f);
            Assert.AreEqual(P(20), journey.Current);
            Assert.AreEqual(P(22), journey.LastStep.Actual);
            Assert.False(journey.Arrived);
            var release = new InventoryTransaction();
            Assert.False(JourneyPart.TryRelease(f.Actor, "work", "owner", release));
            release.Rollback();
            Assert.True(WorkerCalendarPart.Holds(f.Actor, "work", "owner"));
        }

        sealed class VetoReturn : Part
        {
            public override bool HandleEvent(GameEvent e) => e.ID != "BeforeMove";
        }

        [TestCase(0)] [TestCase(1)]
        public void DisplacedPedestrianCannotBypassAVetoOrTakeALoadAlong(int offset)
        {
            using var f = new FirstHourAmbushSaveTests.Fixture("Creature", false);
            Prepare(f);
            TravelPoint P(int x) => new TravelPoint(f.Zone.ZoneID, x, 10);
            var trip = Bind(f, new[] { P(20), P(21), P(22) });
            Step(f);
            Assert.True(MovementSystem.ForceMoveTo(f.Actor, f.Zone, 21 + offset, 11));
            var veto = new VetoReturn();
            f.Actor.AddPart(veto);
            Assert.AreEqual(1, Step(f).GetEnergy(f.Actor));
            Assert.AreEqual(JourneyOutcome.Blocked, trip.LastStep.Outcome);
            Assert.True(f.Actor.RemovePart(veto));
            var load = new Entity { ID = "crate" };
            load.AddPart(new PhysicsPart { Weight = 60, Takeable = true });
            Assert.True(f.Zone.AddEntity(load, 21 + offset, 12));
            Assert.AreEqual(DragVerdict.Ok, DragSystem.TryGrab(f.Actor, load, f.Zone));
            Assert.AreEqual(1, Step(f).GetEnergy(f.Actor));
            Assert.AreEqual((21 + offset, 11), f.Zone.GetEntityPosition(f.Actor));
            Assert.AreEqual((21 + offset, 12), f.Zone.GetEntityPosition(load));
            Assert.AreSame(load, DragSystem.GetDragged(f.Actor));
            Assert.True(DragSystem.Release(f.Actor));
            if (offset != 0)
            {
                var wall = f.Manager.Factory.CreateEntity("StoneWall");
                var bystander = f.Manager.Factory.CreateEntity("Merchant");
                Assert.True(f.Zone.AddEntity(wall, 21, 11));
                Assert.True(f.Zone.AddEntity(bystander, 22, 10));
                Assert.AreEqual(1, Step(f).GetEnergy(f.Actor));
                Assert.AreEqual((22, 11), f.Zone.GetEntityPosition(f.Actor), "No corner cutting.");
                Assert.True(f.Zone.RemoveEntity(bystander));
                Assert.AreEqual(1, Step(f).GetEnergy(f.Actor));
                Assert.AreEqual(P(22), trip.LastStep.Actual);
                Assert.AreEqual(1, trip.Cursor, "Passing over a later step grants no progress.");
            }
            Step(f);
            Assert.AreEqual(P(21), trip.LastStep.Actual);
            Assert.AreEqual(1, trip.Cursor);
        }

        [TestCase(false, false)]
        [TestCase(true, false)]
        [TestCase(true, true)]
        public void DisplacedFootCarrierPaysToRejoinBeforeProgressOrHandoff(bool reload, bool stop)
        {
            using var f = new FirstHourAmbushSaveTests.Fixture("Creature", false);
            Prepare(f);
            TravelPoint P(int x) => new TravelPoint(f.Zone.ZoneID, x, 10);
            if (!f.Actor.HasPart<InventoryPart>()) f.Actor.AddPart(new InventoryPart());
            var parcel = f.Manager.Factory.CreateEntity("DriedMeat");
            Assert.True(f.Actor.GetPart<InventoryPart>().AddObject(parcel));
            var trip = Bind(f, new[] { P(20), P(21), P(22) }, stop ? new[] { 1 } : null);
            Step(f);
            Assert.AreEqual(1, trip.Cursor);
            Assert.True(MovementSystem.ForceMoveTo(f.Actor, f.Zone, 21, 11));
            if (reload) f.RoundTrip();
            trip = f.Actor.GetPart<JourneyPart>();
            var counter = new Checkpoint();
            f.Actor.AddPart(counter);
            var floor = new Entity { ID = "rough" };
            floor.SetTag("Terrain");
            floor.AddPart(new PhysicsPart());
            floor.AddPart(new WalkingFootingPart { ExtraStepEnergy = 120 });
            Assert.True(f.Zone.AddEntity(floor, 21, 10));

            Assert.AreEqual(-119, Step(f).GetEnergy(f.Actor));
            Assert.AreEqual(P(21), trip.LastStep.Actual);
            Assert.AreEqual(JourneyOutcome.Moved, trip.LastStep.Outcome);
            Assert.AreEqual(2, trip.LastStep.Sequence);
            Assert.AreEqual(1, trip.Cursor);
            Assert.AreEqual(0, counter.Paid);
            Assert.AreEqual(stop ? 1 : -1, trip.PendingVisit);
            var pack = f.Actor.GetPart<InventoryPart>();
            Assert.AreEqual(1, pack.Objects.FindAll(o => o.ID == parcel.ID && o.GetPart<PhysicsPart>().InInventory == f.Actor).Count);
            if (stop)
            {
                Step(f);
                Assert.AreEqual(1, counter.Paid);
                Assert.AreEqual(1, trip.Cursor);
            }
            Step(f);
            Assert.True(trip.Arrived);
            Assert.AreEqual(P(22), trip.LastStep.Actual);
        }
    }
}
