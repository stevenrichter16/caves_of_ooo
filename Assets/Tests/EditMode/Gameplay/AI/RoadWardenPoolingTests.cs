using System;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using NUnit.Framework;
using static CavesOfOoo.Tests.RoadWardenAppointmentTests;
using static CavesOfOoo.Tests.RoadWardenHiringTests;
using static CavesOfOoo.Tests.RoadWardenSettlementTests;

namespace CavesOfOoo.Tests
{
    [TestFixture]
    public sealed class RoadWardenPoolingTests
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

        internal static WatchQuote Joint(Yard y, params WorkPledge[] shares) => y.Board.Quote("watch", Yard.Slot, y.Worker,
            y.Area, y.Hours, 0, y.Hours.End - 1, 20, 6, shares);

        [TestCase(false, false)]
        [TestCase(true, false)]
        [TestCase(false, true)]
        [TestCase(true, true)]
        public void OneShiftOneWageStableSplitAcrossContinue(bool reverse, bool tie)
        {
            using var y = new Yard(false);
            y.Hours = new ShiftWindow(100, 3100);
            var a = Sponsor(y);
            var b = Sponsor(y, 18);
            var first = Share(a, tie ? 3 : 4, y.Hours);
            var last = Share(b, tie ? 3 : 2, y.Hours);
            var quote = reverse ? Joint(y, last, first) : Joint(y, first, last);
            Assert.True(Hire(quote));
            Assert.AreEqual(6, SharedFundingPart.Find(y.Board.ParentEntity, quote.Obligation).Total);
            Assert.AreEqual(10 - first.Amount, TradeSystem.GetDrams(a));
            Assert.AreEqual(10 - last.Amount, TradeSystem.GetDrams(b));
            Assert.AreEqual(10, WorkEscrowPart.RetailBalance(a));
            Assert.AreEqual(10, WorkEscrowPart.RetailBalance(b));
            y.F.RoundTrip();
            a = y.F.Zone.GetAllEntities().Single(e => e.ID == first.PayerID);
            b = y.F.Zone.GetAllEntities().Single(e => e.ID == last.PayerID);
            Serve(y, tie ? 2600 : 1600);
            Through(y, 3100);
            Settle(y);
            var receipt = y.Board.Find("watch").Funding;
            Assert.IsNull(receipt.Source);
            Assert.AreEqual(tie ? 1 : 2, receipt.Pool.FindSource(a).Cost);
            Assert.AreEqual(tie ? 0 : 1, receipt.Pool.FindSource(b).Cost);
            Assert.AreEqual(tie ? 1 : 3, TradeSystem.GetDrams(y.Worker));
            Assert.AreEqual(tie ? 9 : 8, TradeSystem.GetDrams(a));
            Assert.AreEqual(tie ? 10 : 9, TradeSystem.GetDrams(b));
            Assert.AreEqual(tie ? 5 : 4, a.GetPart<WorkGrantPart>().Remaining);
            Assert.AreEqual(tie ? 6 : 5, b.GetPart<WorkGrantPart>().Remaining);
            Assert.IsNull(WorkEscrowPart.Find(a, quote.Obligation));
            Assert.IsNull(WorkEscrowPart.Find(b, quote.Obligation));
        }

        [TestCase("revoke")]
        [TestCase("short")]
        [TestCase("outer")]
        public void FinalShareFailureUnwindsEveryReservation(string failure)
        {
            using var y = new Yard();
            var a = Sponsor(y);
            var b = Sponsor(y, 18);
            Assert.IsNull(Joint(y, Share(a, 4, y.Hours), Share(a, 2, y.Hours)));
            Assert.IsNull(Joint(y, Share(a, 4, y.Hours), Share(b, 1, y.Hours)));
            var quote = Joint(y, Share(a, 4, y.Hours), Share(b, 2, y.Hours));
            var tx = new InventoryTransaction();
            Assert.True(y.Board.TryHire(quote, tx));
            if (failure == "revoke") b.GetPart<WorkGrantPart>().Revoked = true;
            if (failure == "short") tx.DeferCurrencyDebit(b, 9);
            if (failure != "outer") Assert.Throws<InvalidOperationException>(() => tx.Commit());
            tx.Rollback();
            Assert.IsNull(y.Board.Scheduled(100));
            Assert.False(y.Worker.HasPart<WorkerCalendarPart>());
            Assert.False(y.Board.ParentEntity.HasPart<SharedFundingPart>());
            foreach (var payer in new[] { a, b })
            {
                Assert.IsNull(WorkEscrowPart.Find(payer, quote.Obligation));
                Assert.AreEqual(10, TradeSystem.GetDrams(payer));
                Assert.AreEqual(0, payer.GetPart<WorkGrantPart>().Used);
            }
        }

        [TestCase(false, false)]
        [TestCase(false, true)]
        [TestCase(true, false)]
        [TestCase(true, true)]
        public void TenDramsAndThreeDramCapAllowOnlyOnePost(bool nested, bool reverse)
        {
            using var y = new Yard();
            var payer = Sponsor(y, limit: 3);
            var first = Offer(y, payer, 3);
            var second = OtherPost(y, payer, 3);
            if (reverse) (first, second) = (second, first);
            var tx = new InventoryTransaction();
            Assert.True(first.Contract.TryHire(first, tx));
            if (nested) Assert.False(second.Contract.TryHire(second, tx));
            else Assert.False(Hire(second));
            Assert.AreEqual(7, WorkEscrowPart.Spendable(payer));
            Assert.AreEqual(0, payer.GetPart<WorkGrantPart>().Remaining);
            tx.Rollback();
            Assert.AreEqual(3, payer.GetPart<WorkGrantPart>().Remaining);
            Assert.AreEqual(10, WorkEscrowPart.Spendable(payer));
            Assert.True(Hire(first));
            Assert.False(Hire(second));
            Assert.AreEqual(7, TradeSystem.GetDrams(payer));
            Assert.AreEqual(3, payer.GetPart<WorkGrantPart>().Used);
            Assert.IsNull(second.Contract.Scheduled(100));
        }

        [Test]
        public void TownSpendsOnlyFromDesignatedAccountWithCurrentSigner()
        {
            using var y = new Yard();
            var account = Sponsor(y);
            var clerk = Sponsor(y, 18);
            var mayor = Sponsor(y, 19);
            var grant = account.GetPart<WorkGrantPart>();
            var town = new TownAccountPart { TownID = "ford" };
            account.AddPart(town);
            WorkPledge With(Entity signer, int amount) => grant.Offer(signer, GuardContractPart.Purpose, y.Hours, amount);
            Assert.IsNull(With(account, 6));
            Assert.IsNull(With(clerk, 6));
            var seal = new TownSignerPart { Signer = clerk, GrantID = grant.GrantID };
            account.AddPart(seal);
            account.AddPart(new TownSignerPart { Signer = mayor, GrantID = grant.GrantID });
            Assert.IsNull(Joint(y, With(clerk, 3), With(mayor, 3)));
            var quote = Joint(y, With(clerk, 6));
            var tx = new InventoryTransaction();
            Assert.True(y.Board.TryHire(quote, tx));
            seal.Revoked = true;
            Assert.Throws<InvalidOperationException>(() => tx.Commit());
            tx.Rollback();
            Assert.IsNull(With(clerk, 6));
            Assert.False(Hire(quote));
            Assert.True(Hire(Joint(y, With(mayor, 6))));
            Assert.AreEqual(4, TradeSystem.GetDrams(account));
            Assert.AreEqual(10, TradeSystem.GetDrams(mayor));
            Assert.AreEqual(10, TradeSystem.GetDrams(clerk));
            Assert.False(y.Board.ParentEntity.HasPart<SharedFundingPart>());
            Serve(y);
            Through(y, 200);
            Settle(y);
            Assert.AreEqual(6, TradeSystem.GetDrams(y.Worker));
            Assert.AreEqual(6, grant.Used);
        }

        [Test]
        public void RepairersCanUseSameFundingAndDelayedRefundWithoutPatrol()
        {
            using var y = new Yard();
            var a = Sponsor(y);
            var b = Sponsor(y, 18);
            var artisan = Sponsor(y, 19, 0);
            var pillar = new Entity { ID = "forge-pillar" };
            const string repair = "Repair";
            WorkPledge RepairShare(Entity payer)
            {
                var grant = payer.GetPart<WorkGrantPart>();
                grant.Purpose = repair;
                return grant.Offer(payer, repair, y.Hours, 3);
            }
            var shares = new[] { RepairShare(a), RepairShare(b) };
            Assert.IsNull(Joint(y, shares));
            var bid = WorkBid.Propose(artisan, repair, y.Hours, 6, shares);
            var tx = new InventoryTransaction();
            var receipt = bid.TryReserve(pillar, "fix", artisan, tx);
            Assert.NotNull(receipt);
            tx.Commit();
            Assert.False(artisan.HasPart<GuardDutyPart>());
            Assert.False(pillar.HasPart<GuardContractPart>());
            Assert.True(y.F.Zone.RemoveEntity(b));
            tx = new InventoryTransaction();
            Assert.True(receipt.TrySettle(4, tx));
            tx.Commit();
            Assert.AreEqual(4, TradeSystem.GetDrams(artisan));
            Assert.AreEqual(8, TradeSystem.GetDrams(a));
            Assert.AreEqual(7, TradeSystem.GetDrams(b));
            Assert.AreEqual(8, WorkEscrowPart.RetailBalance(b));
            Assert.True(y.F.Zone.AddEntity(b, 18, 8));
            tx = new InventoryTransaction();
            Assert.True(receipt.TryCollect(b, tx));
            tx.Commit();
            Assert.AreEqual(8, TradeSystem.GetDrams(b));
            Assert.AreEqual(2, b.GetPart<WorkGrantPart>().Used);
            Assert.False(receipt.TrySettle(4, new InventoryTransaction()));
        }
    }
}
