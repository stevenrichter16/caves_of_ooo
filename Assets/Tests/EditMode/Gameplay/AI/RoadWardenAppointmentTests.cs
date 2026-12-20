using System;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using NUnit.Framework;
using static CavesOfOoo.Tests.JourneyBindingTests;

namespace CavesOfOoo.Tests
{
    [TestFixture]
    public sealed class RoadWardenAppointmentTests
    {
        TurnManager prior;
        Entity oldWorld;
        [SetUp]
        public void Before()
        {
            prior = TurnManager.Active;
            oldWorld = TurnManager.World;
            TurnManager.World = null;
            FactionManager.Initialize();
        }
        [TearDown]
        public void After()
        {
            FactionManager.Reset();
            TurnManager.World = oldWorld;
            typeof(TurnManager).GetProperty("Active").SetValue(null, prior);
        }

        internal sealed class Yard : IDisposable
        {
            internal FirstHourAmbushSaveTests.Fixture F = new FirstHourAmbushSaveTests.Fixture("Creature", false);
            internal Entity Worker => F.Actor;
            internal GuardContractPart Board => F.Zone.GetAllEntities().Single(e => e.ID == "yard").GetPart<GuardContractPart>();
            internal PatrolArea Area;
            internal ShiftWindow Hours = new ShiftWindow(100, 200);
            internal const string Slot = "track";

            internal Yard(bool walk = true)
            {
                Prepare(F);
                RoadWardenPatrolTests.Eligible(F);
                Worker.Statistics["Speed"] = new Stat { Name = "Speed", Owner = Worker, BaseValue = 100, Max = 1000 };
                var board = new Entity { ID = "yard", BlueprintName = "Crate" };
                board.AddPart(new GuardContractPart());
                Assert.True(F.Zone.AddEntity(board, 16, 10));
                var z = F.Zone;
                var post = z.GetCell(22, 10);
                Assert.True(PatrolArea.TryBind("yard", 1, z, Worker, walk ? new[] { post, z.GetCell(23, 10) } : new[] { post },
                    z.GetCell(22, 11), z.GetCell(22, 9), out Area));
            }

            internal WatchJourney Plan(ShiftWindow window, int departure) =>
                WatchJourney.Plan(Board.ParentEntity.ID, Worker, F.Zone, Area, window, departure, window.Start + 10, 20);

            internal bool Admit(string id, ShiftWindow window, int departure, InventoryTransaction tx)
                => Board.TryAppoint(id, Slot, Area, Worker, window, window.Start + 10, Plan(window, departure), tx);

            internal void Start()
            {
                var tx = new InventoryTransaction();
                Assert.True(Admit("a", Hours, 0, tx));
                tx.Commit();
                tx = new InventoryTransaction();
                Assert.True(Board.TryDepart("a", Worker, tx));
                tx.Commit();
            }

            internal void Act(int tick)
            {
                Assert.AreEqual(1, Step(F, tick: tick).GetEnergy(Worker));
                Board.ObserveLocal(F.Zone);
            }

            public void Dispose() => F.Dispose();
        }

        [TestCase(false)]
        [TestCase(true)]
        public void WalkInServeWithdrawRestAndReleaseOnlyAtHome(bool resume)
        {
            using var y = new Yard();
            y.Start();
            var f = y.F;
            var booking = y.Board.Find("a");
            Assert.AreEqual(4, booking.Journey.Checkpoint);
            y.Act(10);
            if (resume)
            {
                f.RoundTrip();
                booking = y.Board.Find("a");
                Assert.AreEqual(1, y.Worker.GetPart<JourneyPart>().Cursor);
                Assert.AreSame(y.Board.ParentEntity, y.Worker.GetPart<WatchVisitPart>().Ledger);
            }
            y.Act(20); y.Act(30);
            Assert.AreSame(y.Area.Relief(f.Zone), f.Zone.GetEntityCell(y.Worker));
            y.Act(40);
            Assert.AreSame(y.Area.Visit(f.Zone, 0), f.Zone.GetEntityCell(y.Worker));
            Assert.False(booking.Serving);
            TurnManager.Active.AdvanceClock(60);
            y.Board.ObserveLocal(f.Zone);
            Assert.True(booking.Serving);
            y.Act(110);
            Assert.AreSame(y.Area.Visit(f.Zone, 1), f.Zone.GetEntityCell(y.Worker));
            TurnManager.Active.AdvanceClock(90);
            y.Board.ObserveLocal(f.Zone);
            Assert.AreEqual(100, booking.ServiceTicks);
            Assert.False(booking.Serving);
            Assert.False(y.Worker.GetPart<GuardDutyPart>().HasActiveDuty);
            y.Act(210);
            Assert.AreSame(y.Area.Visit(f.Zone, 0), f.Zone.GetEntityCell(y.Worker));
            Assert.AreEqual(210, booking.Journey.RestingSince);
            y.Act(220);
            Assert.AreEqual(JourneyOutcome.Waiting, y.Worker.GetPart<JourneyPart>().LastStep.Outcome);
            y.Act(230);
            Assert.AreEqual(JourneyOutcome.Visited, y.Worker.GetPart<JourneyPart>().LastStep.Outcome);
            y.Act(240);
            Assert.AreSame(y.Area.Exit(f.Zone), f.Zone.GetEntityCell(y.Worker));
            var partial = new InventoryTransaction();
            Assert.False(y.Board.TryReleaseReturned("a", y.Worker, partial));
            partial.Rollback();
            y.Act(250); y.Act(260); y.Act(270);
            Assert.AreEqual((20, 10), f.Zone.GetEntityPosition(y.Worker));
            Assert.True(WorkerCalendarPart.Holds(y.Worker, "a", "yard"));
            var release = new InventoryTransaction();
            Assert.True(y.Board.TryReleaseReturned("a", y.Worker, release));
            release.Commit();
            Assert.False(WorkerCalendarPart.Holds(y.Worker, "a", "yard"));
            Assert.True(booking.Journey.Returned);
            Assert.False(y.Worker.HasPart<JourneyPart>());
        }

        [TestCase("escort", false)]
        [TestCase("escort", true)]
        [TestCase("patrol", false)]
        [TestCase("patrol", true)]
        [TestCase("care", false)]
        [TestCase("care", true)]
        [TestCase("companion", false)]
        [TestCase("companion", true)]
        public void RejectOtherWorkInBothAdmissionOrders(string role, bool watchFirst)
        {
            using var y = new Yard();
            var tx = new InventoryTransaction();
            bool Watch() => y.Admit("a", y.Hours, 0, tx);
            bool Other()
            {
                if (role == "companion") return y.F.Brain.SetPartyLeader(y.F.Player);
                if (role == "patrol") return y.Admit("b", new ShiftWindow(200, 300), 110, tx);
                // These fixture roles use the very same exclusive time claim.
                return WorkerCalendarPart.TryReserve(y.Worker, role, "other", 230, 260, tx);
            }
            if (watchFirst)
            {
                Assert.True(Watch());
                Assert.False(Other());
                Assert.False(y.Worker.ApplyEffect(new RecruitedEffect(y.F.Player)));
            }
            else
            {
                Assert.True(Other());
                Assert.False(Watch());
            }
            tx.Rollback();
            Assert.IsNull(y.Board.Find("a"));
            Assert.IsNull(y.Board.Find("b"));
            Assert.False(y.Worker.HasPart<WorkerCalendarPart>());
        }

        [Test]
        public void FutureJobRechecksReleaseAndActualRemainingTravelTime()
        {
            using var y = new Yard();
            var tx = new InventoryTransaction();
            Assert.True(y.Admit("first", y.Hours, 0, tx));
            Assert.True(y.Admit("later", new ShiftWindow(350, 450), 300, tx));
            tx.Commit();
            TurnManager.Active.AdvanceClock(300);
            Assert.False(WorkerCalendarPart.CanStart(y.Worker, "later", "yard"));
            var delayed = new InventoryTransaction();
            Assert.False(y.Board.TryDepart("later", y.Worker, delayed));
            delayed.Rollback();
            var release = new InventoryTransaction();
            Assert.True(WorkerCalendarPart.TryRelease(y.Worker, "first", "yard", release));
            release.Commit();
            Assert.True(WorkerCalendarPart.CanStart(y.Worker, "later", "yard"));
            TurnManager.Active.AdvanceClock(50);
            var late = new InventoryTransaction();
            Assert.False(y.Board.TryDepart("later", y.Worker, late));
            late.Rollback();
            Assert.False(y.Worker.HasPart<JourneyPart>());
        }
    }
}
