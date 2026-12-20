using System;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Data;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed partial class CommercialOrderTests : FiftyWorldFixture
    {
        Entity seller, buyer, worker, goods;
        EntityFactory oldTrader, oldStock;
        const string Job = WorkshopQuenchStock.Purpose;
        InventoryPart Source => seller.GetPart<InventoryPart>();
        InventoryPart Destination => buyer.GetPart<InventoryPart>();

        [SetUp] public void Begin()
        {
            oldTrader = TraderPart.Factory; oldStock = TraderRestockSystem.Factory;
            TraderPart.Factory = null; TraderRestockSystem.Factory = Factory;
            Zone.ZoneID = "Overworld.10.10.0";
            seller = Place("Provisioner", 11, 10); buyer = Place("Weaponsmith", 13, 10);
            worker = Place("GleanersPorter", 12, 10);
            Source.MaxWeight = Destination.MaxWeight = 1000;
            TradeSystem.SetDrams(buyer, 100); TradeSystem.SetDrams(seller, 100);
            Assert.True(MerchantStockService.Reconcile(seller, Zone, 0));
            Assert.True(MerchantStockService.Reconcile(buyer, Zone, 0));
            goods = Factory.CreateEntity("FrostLichen");
            Assert.True(Source.AddRetrievedObject(goods));
            Assert.True(Destination.AddRetrievedObject(Factory.CreateEntity("FireMoss")));
            Assert.True(Destination.AddRetrievedObject(Factory.CreateEntity("SparkRoot")));
            Assert.AreEqual(1, CommercialNeed.Room(buyer, Job, goods, 0));
        }
        [TearDown] public void End()
        { TraderPart.Factory = oldTrader; TraderRestockSystem.Factory = oldStock; }

        CommercialQuote Offer(string id = "order-A", Entity lot = null, Entity porter = null)
            => new CommercialQuote(id, Job, seller, buyer, porter ?? worker, lot ?? goods, 1, 0, 10, 2, 300);

        CommercialOrderPart Book(CommercialQuote q)
        {
            Assert.True(q.Current(0));
            var tx = new InventoryTransaction();
            Assert.True(CommercialOrderPart.TryBook(q, tx, out var booking)); tx.Commit();
            Assert.AreEqual(CommercialPhase.Reserved, booking.Phase);
            Assert.AreEqual(88, TradeSystem.GetDrams(buyer));
            Assert.AreEqual(12, WorkEscrowPart.Find(buyer, q.OrderID).Amount);
            Assert.True(WorkerCalendarPart.Holds(q.Worker, q.OrderID, buyer.ID));
            Assert.Zero(WorkshopQuenchStock.Room(buyer));
            return booking;
        }

        [TestCase(false)] [TestCase(true)]
        public void LastOpeningHasOneWinnerAndExpiryRefundsOnce(bool reverse)
        {
            var other = Place("GleanersPorter", 12, 11);
            var second = Factory.CreateEntity("FireMoss"); Assert.True(Source.AddRetrievedObject(second));
            var a = Offer(); var b = Offer("order-B", second, other);
            Assert.True(a.Current(0)); Assert.True(b.Current(0));
            var first = reverse ? b : a; var last = reverse ? a : b;
            var winner = Book(first);
            Assert.False(last.Current(0));
            Assert.False(TradeSystem.CanBeTraded(winner.Cargo, Actor, seller, "Buy"));
            Assert.False(Source.TryConsumeOne(winner.Cargo));
            Assert.Throws<InvalidOperationException>(() => winner.Cargo.CloneForStack());
            Assert.False(winner.TryCancel(new InventoryTransaction()));
            Assert.True(CommercialLotPart.Held(winner.Cargo));
            Clock.AdvanceClock(300);
            var expire = new InventoryTransaction();
            Assert.True(winner.TryCancel(expire)); expire.Commit();
            Assert.False(winner.TryCancel(new InventoryTransaction()));
            Assert.AreEqual(100, TradeSystem.GetDrams(buyer));
            Assert.AreEqual(1, WorkshopQuenchStock.Room(buyer));
            Assert.False(CommercialLotPart.Held(winner.Cargo));
            Assert.False(WorkerCalendarPart.Holds(first.Worker, first.OrderID, buyer.ID));
        }

        [Test] public void IndependentNestedClaimForTheSameJobCannotWinDuringConsent()
        {
            var other = Place("GleanersPorter", 12, 11);
            var second = Factory.CreateEntity("FireMoss"); Assert.True(Source.AddRetrievedObject(second));
            int attempts = 0;
            seller.AddPart(new ConsentProbe { Attempt = () =>
            {
                attempts++;
                Assert.Zero(WorkshopQuenchStock.Room(buyer));
                var nested = new InventoryTransaction();
                Assert.False(CommercialOrderPart.TryBook(Offer("B", second, other), nested, out _));
                nested.Rollback();
            }});
            Book(Offer()); Assert.AreEqual(1, attempts);
        }

        [Test] public void SplitIsExactAndRollbackRestoresEverything()
        {
            var stack = goods.GetPart<StackerPart>() ?? new StackerPart { MaxStack = 10 };
            if (stack.ParentEntity == null) goods.AddPart(stack);
            stack.StackCount = 3;
            var q = Offer();
            Assert.True(q.Current(0));
            var tx = new InventoryTransaction();
            Assert.True(CommercialOrderPart.TryBook(q, tx, out var booking));
            Assert.AreNotSame(goods, booking.Cargo); Assert.AreEqual(2, stack.StackCount);
            var lot = booking.Cargo.GetPart<StackerPart>();
            Assert.AreEqual(1, lot.StackCount);
            Assert.False(stack.CanStackWith(booking.Cargo)); Assert.False(lot.CanSplit());
            Assert.Zero(lot.MergeFrom(goods));
            tx.BeforeCommit(() => false);
            Assert.Throws<InvalidOperationException>(tx.Commit); tx.Rollback();
            Assert.AreEqual(3, stack.StackCount); Assert.False(Source.Objects.Contains(booking.Cargo));
            Assert.AreEqual(100, WorkEscrowPart.Spendable(buyer));
            Assert.IsNull(buyer.GetPart<CommercialOrderPart>());
            Assert.True(q.Current(0));
        }

        [Test] public void ConsentCannotSubstituteOtherTermsOrAnotherWorker()
        {
            var quote = Offer();
            seller.AddPart(new ConsentProbe { Attempt = () => worker.GetPart<InventoryPart>().MaxWeight = 0 });
            var tx = new InventoryTransaction();
            Assert.True(CommercialOrderPart.TryBook(quote, tx, out _));
            Assert.Throws<InvalidOperationException>(tx.Commit);
            tx.Rollback();
            Assert.AreEqual(100, WorkEscrowPart.Spendable(buyer));
            Assert.AreEqual(1, WorkshopQuenchStock.Room(buyer));
            Assert.False(CommercialLotPart.Held(goods));
            Assert.False(WorkerCalendarPart.Holds(worker, quote.OrderID, buyer.ID));
        }

        private sealed class ConsentProbe : Part
        {
            public Action Attempt;
            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID == "StartTrade") Attempt();
                return true;
            }
        }
    }
}
