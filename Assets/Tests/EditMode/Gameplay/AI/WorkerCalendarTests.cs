using System;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using NUnit.Framework;
using static CavesOfOoo.Core.WorkerCalendarPart;

namespace CavesOfOoo.Tests
{
    [TestFixture]
    public sealed class WorkerCalendarTests
    {
        TurnManager previous, clock;
        Entity worker;

        [SetUp]
        public void Before()
        {
            previous = TurnManager.Active;
            clock = new TurnManager();
            worker = new Entity { ID = "worker" };
        }

        [TearDown]
        public void After() => typeof(TurnManager).GetProperty("Active").SetValue(null, previous);

        [TestCase(false)]
        [TestCase(true)]
        public void OverlapRefusesBothNestedAndIndependentClaims(bool reverse)
        {
            string first = reverse ? "watch" : "haul";
            string second = reverse ? "haul" : "watch";
            var outer = new InventoryTransaction();
            var inner = new InventoryTransaction();
            Assert.True(Available(worker, first, "yard", 30, 70));
            Assert.False(worker.HasPart<WorkerCalendarPart>());
            Assert.True(TryReserve(worker, first, "yard", 30, 70, outer));
            Assert.False(Holds(worker, first, "yard"));
            Assert.False(TryReserve(worker, first, "other", 70, 80, outer));
            Assert.False(TryReserve(worker, second, "other", 69, 80, outer));
            Assert.False(TryReserve(worker, second, "other", 69, 80, inner));
            Assert.False(TryReserve(worker, second, "other", 70, 80, inner));
            var differentWorker = new Entity { ID = "other" };
            Assert.True(TryReserve(differentWorker, second, "other", 50, 60, inner));
            inner.Commit();
            outer.Rollback();
            Assert.False(worker.HasPart<WorkerCalendarPart>());
            Assert.True(Holds(differentWorker, second, "other"));
            Assert.True(Available(worker, first, "yard", 30, 70));
        }

        [Test]
        public void LateReturnBlocksNextStartAndDuplicateOrWrongOwnerRelease()
        {
            var tx = new InventoryTransaction();
            Assert.True(TryReserve(worker, "watch", "post", 50, 100, tx));
            Assert.True(TryReserve(worker, "haul", "store", 10, 50, tx));
            tx.Commit();
            Assert.False(CanStart(worker, "haul", "store"));
            clock.AdvanceClock(10);
            Assert.True(CanStart(worker, "haul", "store"));
            clock.AdvanceClock(45);
            Assert.True(Holds(worker, "haul", "store"));
            Assert.False(CanStart(worker, "watch", "post"));
            Assert.False(Available(worker, "more", "other", 100, 150));
            var release = new InventoryTransaction();
            Assert.False(TryRelease(worker, "haul", "other", release));
            Assert.True(TryRelease(worker, "haul", "store", release));
            Assert.False(TryRelease(worker, "haul", "store", release));
            Assert.False(CanStart(worker, "watch", "post"));
            release.Rollback();
            Assert.True(Holds(worker, "haul", "store"));
            Assert.False(CanStart(worker, "watch", "post"));
            release = new InventoryTransaction();
            Assert.True(TryRelease(worker, "haul", "store", release));
            release.Commit();
            Assert.True(CanStart(worker, "watch", "post"));
            Assert.False(Holds(worker, "haul", "store"));
            Assert.True(Available(worker, "more", "other", 100, 150));
        }

        [TestCase("party")]
        [TestCase("deadline")]
        [TestCase("wallet")]
        [TestCase("veto")]
        [TestCase("settlement")]
        public void AFailedOuterActionCannotLeaveAnAppointment(string cause)
        {
            var tx = new InventoryTransaction();
            Assert.True(TryReserve(worker, "haul", "store", 0, 90, tx));
            if (cause == "party") worker.AddPart(new BrainPart { PartyLeader = new Entity() });
            if (cause == "deadline") clock.AdvanceClock(5);
            if (cause == "wallet") tx.DeferCurrencyDebit(worker, 1);
            if (cause == "veto") tx.BeforeCommit(() => false);
            if (cause == "settlement") tx.ApplyAtCommit(() => throw new InvalidOperationException(), () => { });
            Assert.Throws<InvalidOperationException>(() => tx.Commit());
            tx.Rollback();
            Assert.False(worker.HasPart<WorkerCalendarPart>());
            Assert.False(Holds(worker, "haul", "store"));
        }

        [Test]
        public void ContinueKeepsOneWorkerAndTwoDisjointWindows()
        {
            using var f = new FirstHourAmbushSaveTests.Fixture("Creature", false);
            // The native HotbarSaveFixture installs its own sample session at
            // tick 17. The two absolute windows here start at a new Dawn.
            clock = new TurnManager();
            Assert.AreEqual(0, WorldClock.CurrentTick);
            var tx = new InventoryTransaction();
            Assert.True(TryReserve(f.Actor, "later", "repair", 60, 110, tx));
            Assert.True(TryReserve(f.Actor, "first", "store", 0, 60, tx));
            tx.Commit();
            string id = f.Actor.ID;
            f.RoundTrip();
            Assert.AreEqual(id, f.Actor.ID);
            Assert.True(Holds(f.Actor, "later", "repair"));
            Assert.True(CanStart(f.Actor, "first", "store"));
            Assert.False(CanStart(f.Actor, "later", "repair"));
            Assert.False(Available(f.Actor, "overlap", "test", 30, 80));
            var release = new InventoryTransaction();
            Assert.True(TryRelease(f.Actor, "first", "store", release));
            release.Commit();
            f.RoundTrip();
            Assert.False(Holds(f.Actor, "first", "store"));
            Assert.True(Holds(f.Actor, "later", "repair"));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void LocalWatchAndFutureWorkRequireReleaseInEitherOrder(bool watchFirst)
        {
            using var f = new FirstHourAmbushSaveTests.Fixture("Creature", false);
            var duty = RoadWardenPatrolTests.Eligible(f);
            var post = RoadWardenAreaTests.Bind(f, 20);
            bool Watch() => duty.TryAssign("watch", post, post.SiteID, post.Revision, f.Zone);
            var tx = new InventoryTransaction();
            bool Trip() => TryReserve(f.Actor, "trip", "employer", 100, 200, tx);
            if (watchFirst)
            {
                Assert.True(Watch());
                Assert.False(Trip());
                Assert.True(duty.Release("watch"));
                Assert.True(Trip());
                tx.Commit();
            }
            else
            {
                Assert.True(Trip());
                Assert.False(Watch());
                tx.Rollback();
                Assert.True(Watch());
            }
        }

        [Test]
        public void ExplicitPlayerClaimDoesNotTakeControlOrCreateAnAI()
        {
            worker.SetTag("Player");
            var tx = new InventoryTransaction();
            Assert.True(TryReserve(worker, "relief", "yard", 0, int.MaxValue, tx));
            tx.Commit();
            Assert.True(CanStart(worker, "relief", "yard"));
            Assert.False(worker.HasPart<BrainPart>());
            Assert.False(worker.HasPart<GuardDutyPart>());
        }
    }
}
