using System;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using NUnit.Framework;
using static CavesOfOoo.Tests.RoadWardenAppointmentTests;
using static CavesOfOoo.Tests.RoadWardenHiringTests;

namespace CavesOfOoo.Tests
{
    [TestFixture]
    public sealed class RoadWardenSettlementTests
    {
        TurnManager old;
        Entity world;
        [SetUp] public void Start()
        {
            old = TurnManager.Active;
            world = TurnManager.World;
            TurnManager.World = null;
            FactionManager.Initialize();
        }
        [TearDown] public void Stop()
        {
            FactionManager.Reset();
            TurnManager.World = world;
            typeof(TurnManager).GetProperty("Active").SetValue(null, old);
        }

        internal static void Through(Yard y, int until)
        {
            TurnManager.Active.AdvanceClock(until - WorldClock.CurrentTick);
            y.Board.ObserveLocal(y.F.Zone);
        }

        internal static void Serve(Yard y, int arrival = 40, string id = "watch")
        {
            var tx = new InventoryTransaction();
            Assert.True(y.Board.TryDepart(id, y.Worker, tx));
            tx.Commit();
            y.Act(10); y.Act(20); y.Act(30); y.Act(arrival);
            Through(y, Math.Max(arrival, y.Hours.Start));
            Assert.True(y.Board.Find(id).Serving);
        }

        internal static void Settle(Yard y, bool cancel = false)
        {
            var tx = new InventoryTransaction();
            Assert.True(cancel ? y.Board.TryCancel("watch", tx) : y.Board.TrySettle("watch", tx));
            Assert.False(y.Board.TrySettle("watch", tx));
            Assert.False(y.Board.TryCancel("watch", new InventoryTransaction()));
            tx.Commit();
            Assert.False(y.Board.TryCancel("watch", new InventoryTransaction()));
        }

        [TestCase("full", 100, 6)]
        [TestCase("late", 50, 3)]
        [TestCase("none", 0, 0)]
        [TestCase("cancel", 50, 3)]
        [TestCase("before", 0, 0)]
        [TestCase("split", 34, 2)]
        public void PayByUnionOfQualifyingTimeAndRoundOnce(string kind, int ticks, int earned)
        {
            using var y = new Yard(false);
            var payer = Sponsor(y);
            var offer = y.Board.Quote("watch", Yard.Slot, y.Worker, y.Area, y.Hours, 0, 150, 20, Share(payer, 6, y.Hours));
            Assert.True(Hire(offer));
            Assert.AreEqual(0, TradeSystem.GetDrams(y.Worker));
            bool depart = kind != "none" && kind != "before";
            bool cancel = kind == "before" || kind == "cancel";
            if (depart) Serve(y, kind == "late" ? 150 : 40);
            if (kind == "split")
            {
                Through(y, 116);
                Assert.True(y.Worker.ApplyEffect(new AsleepByGasEffect()));
                y.Board.ObserveLocal(y.F.Zone);
                Through(y, 182);
                Assert.True(y.Worker.RemoveEffect<AsleepByGasEffect>());
                y.Board.ObserveLocal(y.F.Zone);
            }
            int end = kind == "before" ? 0 : kind == "cancel" ? 150 : 200;
            Through(y, end);
            y.Board.ObserveLocal(y.F.Zone);
            Settle(y, cancel);
            var agreement = y.Board.Find("watch");
            Assert.AreEqual(ticks, agreement.ServiceTicks);
            Assert.AreEqual(earned, agreement.Funding.Earned);
            Assert.AreEqual(earned, TradeSystem.GetDrams(y.Worker));
            Assert.AreEqual(10 - earned, TradeSystem.GetDrams(payer));
            Assert.AreEqual(6 - earned, payer.GetPart<WorkGrantPart>().Remaining);
            Assert.IsNull(WorkEscrowPart.Find(payer, offer.Obligation));
            Assert.IsNull(y.Board.Scheduled(end));
            Assert.False(y.Worker.GetPart<GuardDutyPart>().HasActiveDuty);
            Assert.AreEqual(depart, WorkerCalendarPart.Holds(y.Worker, "watch", "yard"));
            y.F.RoundTrip();
            agreement = y.Board.Find("watch");
            Assert.True(agreement.Closed && agreement.Funding.Closed);
            Assert.AreEqual(earned, agreement.Funding.Earned);
            Assert.False(y.Board.TryCancel("watch", new InventoryTransaction()));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void FailedSettlementKeepsPayAndDutyUnchanged(bool throwDuringWrite)
        {
            using var y = new Yard(false);
            var payer = Sponsor(y);
            var quote = Offer(y, payer);
            Assert.True(Hire(quote));
            Serve(y);
            Through(y, 150);
            var tx = new InventoryTransaction();
            Assert.True(y.Board.TryCancel("watch", tx));
            Assert.False(y.Board.TryCancel("watch", tx));
            if (throwDuringWrite) tx.ApplyAtCommit(() => throw new InvalidOperationException(), () => { });
            else tx.BeforeCommit(() => false);
            Assert.Throws<InvalidOperationException>(() => tx.Commit());
            tx.Rollback();
            Assert.AreEqual(6, WorkEscrowPart.Find(payer, quote.Obligation).Amount);
            Assert.AreEqual(4, TradeSystem.GetDrams(payer));
            Assert.AreEqual(6, payer.GetPart<WorkGrantPart>().Used);
            Assert.AreEqual(0, TradeSystem.GetDrams(y.Worker));
            Assert.True(y.Board.Scheduled(150).Serving);
            Assert.True(y.Worker.GetPart<GuardDutyPart>().HasActiveDuty);
            Assert.False(y.Board.Find("watch").Funding.Closed);
            Through(y, 200);
            Settle(y);
            Assert.AreEqual(6, TradeSystem.GetDrams(y.Worker));
        }

        [TestCase(true, false)]
        [TestCase(false, true)]
        [TestCase(true, true)]
        public void IndependentLiabilitiesSurviveContinueAndCanOnlyBeCollectedOnce(bool full, bool absent)
        {
            using var y = new Yard(false);
            var payer = Sponsor(y);
            var quote = Offer(y, payer);
            Assert.True(Hire(quote));
            Serve(y);
            Through(y, 150);
            if (full) TradeSystem.SetDrams(y.Worker, int.MaxValue);
            if (absent) Assert.True(y.F.Zone.RemoveEntity(payer));
            Settle(y, true);
            y.F.RoundTrip();
            var receipt = y.Board.Find("watch").Funding;
            payer = receipt.Payer;
            Assert.AreEqual(3, receipt.Earned);
            Assert.AreEqual(full ? 3 : 0, receipt.WageDue);
            Assert.AreEqual(absent, receipt.Source.RefundDue);
            Assert.AreEqual(absent ? 6 : 3, payer.GetPart<WorkGrantPart>().Used);
            Assert.AreEqual(absent ? 4 : 7, TradeSystem.GetDrams(payer));
            Assert.AreEqual(7, WorkEscrowPart.RetailBalance(payer));
            Assert.AreEqual(full ? int.MaxValue : 3, TradeSystem.GetDrams(y.Worker));
            Assert.False(y.Board.TryCollect("watch", new Entity { ID = payer.ID }, new InventoryTransaction()));
            if (absent)
            {
                Assert.AreEqual(3, WorkEscrowPart.Find(payer, quote.Obligation).Amount);
                Assert.True(y.F.Zone.AddEntity(payer, 17, 8));
            }
            if (full) TradeSystem.SetDrams(y.Worker, 0);
            foreach (var beneficiary in new[] { payer, y.Worker })
            {
                if (beneficiary == payer ? !absent : !full) continue;
                var tx = new InventoryTransaction();
                Assert.True(y.Board.TryCollect("watch", beneficiary, tx));
                Assert.False(y.Board.TryCollect("watch", beneficiary, tx));
                tx.Rollback();
                tx = new InventoryTransaction();
                Assert.True(y.Board.TryCollect("watch", beneficiary, tx));
                tx.Commit();
                Assert.False(y.Board.TryCollect("watch", beneficiary, new InventoryTransaction()));
            }
            Assert.IsNull(WorkEscrowPart.Find(payer, quote.Obligation));
            Assert.False(receipt.Source.RefundDue);
            Assert.AreEqual(0, receipt.WageDue);
            Assert.AreEqual(3, TradeSystem.GetDrams(y.Worker));
            Assert.AreEqual(7, TradeSystem.GetDrams(payer));
            Assert.AreEqual(3, payer.GetPart<WorkGrantPart>().Used);
        }

        [Test]
        public void DeathStopsQualifyingTimeAndPreservesEarnedWage()
        {
            using var y = new Yard(false);
            var payer = Sponsor(y);
            Assert.True(Hire(Offer(y, payer)));
            Serve(y);
            Through(y, 150);
            CombatSystem.HandleDeath(y.Worker, null, y.F.Zone);
            y.Board.ObserveLocal(y.F.Zone);
            Through(y, 200);
            Settle(y);
            Assert.AreEqual(7, TradeSystem.GetDrams(payer));
            Assert.AreEqual(3, y.Board.Find("watch").Funding.WageDue);
            Assert.False(y.Board.TryCollect("watch", y.Worker, new InventoryTransaction()));
            var state = GameSessionState.Capture("death", "death", y.F.Manager, TurnManager.Active, y.F.Player, 0);
            y.F.Zone = HotbarSaveFixture.RoundTrip(state).ZoneManager.ActiveZone;
            var receipt = y.Board.Find("watch").Funding;
            Assert.True(CombatSystem.IsDeathHandled(receipt.Worker));
            Assert.AreEqual(3, receipt.WageDue);
            Assert.False(y.Board.TryCollect("watch", receipt.Worker, new InventoryTransaction()));
        }

        [TestCase(300)]
        [TestCase(301)]
        public void MerchantFloorIncludesUnreturnedFundsButNeverEnrolsGuard(int tick)
        {
            using var y = new Yard(false);
            var payer = Sponsor(y, funds: 100);
            payer.SetTag("Faction", "Villagers");
            y.Worker.SetTag("Faction", "Villagers");
            TraderRestockSystem.RestockZone(y.F.Zone, 0);
            Assert.True(Hire(Offer(y, payer)));
            Serve(y);
            Through(y, 200);
            Through(y, tick);
            TraderRestockSystem.RestockZone(y.F.Zone, tick);
            Assert.AreEqual(94, TradeSystem.GetDrams(payer));
            Assert.AreEqual(100, WorkEscrowPart.RetailBalance(payer));
            Settle(y);
            TraderRestockSystem.RestockZone(y.F.Zone, tick + 301);
            Assert.AreEqual(100, TradeSystem.GetDrams(payer));
            Assert.AreEqual(6, TradeSystem.GetDrams(y.Worker));
        }
    }
}
