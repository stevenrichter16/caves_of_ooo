using System;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using NUnit.Framework;
using static CavesOfOoo.Tests.RoadWardenAppointmentTests;

namespace CavesOfOoo.Tests
{
    [TestFixture]
    public sealed class RoadWardenHiringTests
    {
        TurnManager previous;
        [SetUp]
        public void Start() { previous = TurnManager.Active; FactionManager.Initialize(); }
        [TearDown]
        public void Stop()
        {
            FactionManager.Reset();
            typeof(TurnManager).GetProperty("Active").SetValue(null, previous);
        }

        internal static Entity Sponsor(Yard y, int x = 17, int funds = 10, int limit = 6)
        {
            var payer = new Entity { ID = "merchant-" + x, BlueprintName = "Creature" };
            payer.SetTag("Creature");
            payer.SetTag("Faction", "Watch");
            payer.AddPart(new PhysicsPart());
            payer.AddPart(new BrainPart { CurrentZone = y.F.Zone });
            payer.Statistics["Hitpoints"] = new Stat { Owner = payer, Name = "Hitpoints", BaseValue = 100, Max = 100 };
            Assert.True(y.F.Zone.AddEntity(payer, x, 8));
            TradeSystem.SetDrams(payer, funds);
            payer.AddPart(new WorkGrantPart
            {
                GrantID = "approval", Purpose = GuardContractPart.Purpose, Expires = 24000,
                Limit = limit, PerJob = limit
            });
            return payer;
        }

        internal static WorkPledge Share(Entity payer, int amount, ShiftWindow hours)
            => payer.GetPart<WorkGrantPart>().Offer(payer, GuardContractPart.Purpose, hours, amount);

        internal static WatchQuote Offer(Yard y, Entity payer, int amount = 6, string id = "watch")
            => y.Board.Quote(id, Yard.Slot, y.Worker, y.Area, y.Hours, 0, 110, 20, Share(payer, amount, y.Hours));

        internal static bool Hire(WatchQuote offer)
        {
            var tx = new InventoryTransaction();
            try
            {
                if (offer == null || !offer.Contract.TryHire(offer, tx)) return false;
                tx.Commit();
                return true;
            }
            finally { if (!tx.IsCommitted) tx.Rollback(); }
        }

        internal static WatchQuote OtherPost(Yard y, Entity payer, int amount)
        {
            var z = y.F.Zone;
            var board = new Entity { ID = "gate", BlueprintName = "Crate" };
            var contract = new GuardContractPart();
            board.AddPart(contract);
            Assert.True(z.AddEntity(board, 24, 12));
            var worker = Sponsor(y, 26, 0);
            worker.RemovePart(worker.GetPart<WorkGrantPart>());
            worker.AddPart(new GuardDutyPart());
            worker.Statistics["Speed"] = new Stat { Name = "Speed", Owner = worker, BaseValue = 100, Max = 1000 };
            Assert.True(PatrolArea.TryBind("gate", 1, z, worker, new[] { z.GetCell(25, 10) },
                z.GetCell(25, 11), z.GetCell(25, 9), out var area));
            var quote = contract.Quote("other", "gate", worker, area, y.Hours, 0, 110, 20, Share(payer, amount, y.Hours));
            Assert.NotNull(quote);
            return quote;
        }

        sealed class Consent : Part
        {
            internal Func<bool> Decide;
            internal int Requests;
            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID != "BeforeWatchHire") return true;
                Requests++;
                return Decide();
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void QuoteCreatesNoClaimAndCompetingHiresLeaveOnePayer(bool reverse)
        {
            using var y = new Yard();
            var a = Sponsor(y);
            var b = Sponsor(y, 18);
            var first = reverse ? b : a;
            var second = reverse ? a : b;
            var nestedAccepted = false;
            var other = Offer(y, second, id: "other");
            var probe = new Consent { Decide = () => { nestedAccepted = Hire(other); return true; } };
            first.AddPart(probe);
            var quote = Offer(y, first);
            Assert.NotNull(quote);
            Assert.NotNull(other);
            Assert.IsNull(y.Board.Scheduled(100));
            Assert.AreEqual(0, probe.Requests);
            Assert.False(y.Worker.HasPart<WorkerCalendarPart>());
            Assert.AreEqual(10, WorkEscrowPart.Spendable(first));
            Assert.AreEqual(0, first.GetPart<WorkGrantPart>().Used);
            Assert.True(Hire(quote));
            Assert.False(nestedAccepted);
            Assert.AreEqual(1, probe.Requests);
            Assert.False(Hire(other));
            Assert.AreEqual(4, TradeSystem.GetDrams(first));
            Assert.AreEqual(10, TradeSystem.GetDrams(second));
            Assert.AreEqual(6, WorkEscrowPart.Find(first, quote.Obligation).Amount);
            Assert.AreEqual(6, first.GetPart<WorkGrantPart>().Used);
            Assert.AreEqual("watch", y.Board.Scheduled(100).ID);
            Assert.True(WorkerCalendarPart.Holds(y.Worker, "watch", "yard"));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ContendingPostsCannotSpendOneApprovalTwice(bool reverse)
        {
            using var y = new Yard();
            var payer = Sponsor(y);
            var first = Offer(y, payer);
            var second = OtherPost(y, payer, 6);
            if (reverse) (first, second) = (second, first);
            bool nested = false;
            payer.AddPart(new Consent { Decide = () => { nested = Hire(second); return true; } });
            Assert.True(Hire(first));
            Assert.False(nested);
            Assert.False(Hire(second));
            Assert.AreEqual(4, TradeSystem.GetDrams(payer));
            Assert.IsNull(second.Contract.Scheduled(100));
            Assert.False(second.Worker.HasPart<WorkerCalendarPart>());
            Assert.IsNull(WorkEscrowPart.Find(payer, second.Obligation));
        }

        [TestCase("stale")]
        [TestCase("veto")]
        [TestCase("revocation")]
        [TestCase("debit")]
        [TestCase("outer")]
        public void FailedHireLeavesNoSlotWorkerHoldOrDebit(string reason)
        {
            using var y = new Yard();
            var payer = Sponsor(y);
            var grant = payer.GetPart<WorkGrantPart>();
            var offer = Offer(y, payer);
            if (reason == "stale") grant.PerJob--;
            payer.AddPart(new Consent { Decide = () => {
                if (reason == "revocation") grant.Revoked = true;
                return reason != "veto";
            } });
            var tx = new InventoryTransaction();
            bool staged = y.Board.TryHire(offer, tx);
            if (reason == "stale" || reason == "veto") Assert.False(staged);
            else
            {
                Assert.True(staged);
                if (reason == "debit") tx.DeferCurrencyDebit(payer, 5);
                if (reason != "outer") Assert.Throws<InvalidOperationException>(() => tx.Commit());
            }
            tx.Rollback();
            Assert.IsNull(y.Board.Find("watch"));
            Assert.IsNull(y.Board.Area);
            Assert.False(y.Worker.HasPart<WorkerCalendarPart>());
            Assert.AreEqual(10, TradeSystem.GetDrams(payer));
            Assert.AreEqual(0, grant.Used);
            Assert.IsNull(WorkEscrowPart.Find(payer, offer.Obligation));
        }

        [Test]
        public void ContinuePreservesFundedAppointmentAndExactPurse()
        {
            using var y = new Yard();
            var payer = Sponsor(y);
            var quote = Offer(y, payer);
            Assert.True(Hire(quote));
            y.F.RoundTrip();
            var saved = y.Board.Find("watch").Funding;
            Assert.AreNotSame(payer, saved.Payer);
            Assert.AreSame(y.Worker, saved.Worker);
            Assert.AreSame(y.F.Zone, saved.Payer.SpatialZone);
            Assert.AreEqual(4, WorkEscrowPart.Spendable(saved.Payer));
            Assert.AreEqual(6, WorkEscrowPart.Find(saved.Payer, quote.Obligation).Amount);
            Assert.AreEqual(6, saved.Payer.GetPart<WorkGrantPart>().Used);
            Assert.True(WorkerCalendarPart.Holds(y.Worker, "watch", "yard"));
            var depart = new InventoryTransaction();
            Assert.True(y.Board.TryDepart("watch", y.Worker, depart));
            depart.Commit();
            Assert.True(y.Worker.GetPart<JourneyPart>().Enrolled);
        }

        [Test]
        public void TruceDoesNotTurnAnEnemyIntoAWillingEmployee()
        {
            using var y = new Yard();
            var payer = Sponsor(y);
            y.Worker.SetTag("Faction", "Watch");
            payer.GetPart<BrainPart>().SetPersonallyHostile(y.Worker);
            Assert.True(payer.ApplyEffect(new UnderTheClothEffect()));
            Assert.False(FactionManager.IsHostile(y.Worker, payer));
            Assert.IsNull(Offer(y, payer));
            Assert.AreEqual(10, WorkEscrowPart.Spendable(payer));
        }
    }
}
