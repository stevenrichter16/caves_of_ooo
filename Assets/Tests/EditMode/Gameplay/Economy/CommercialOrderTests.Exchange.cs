using System;
using System.IO;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed partial class CommercialOrderTests
    {
        private byte[] PlayerState()
        {
            using var stream = new MemoryStream();
            var writer = new SaveWriter(stream);
            writer.WriteEntityReference(Actor); writer.WriteQueuedEntityBodies();
            NarrativeStatePart.Current?.Save(writer);
            return stream.ToArray();
        }

        [TestCase(0, true)] [TestCase(-900, false)] [TestCase(900, false)]
        public void NpcTenderAndTransferLeavePlayerStateAlone(int standing, bool absent)
        {
            Assert.True(Zone.MoveEntity(buyer, 12, 11));
            var reputation = PlayerReputation.GetAll();
            var previous = NarrativeStatePart.Current;
            try
            {
                if (absent) Assert.True(Zone.RemoveEntity(Actor));
                NarrativeStatePart.Current = Actor.GetPart<NarrativeStatePart>() ?? new NarrativeStatePart();
                PlayerReputation.Set("Villagers", standing);
                var before = PlayerState();
                var rep = PlayerReputation.GetAll();
                var tx = new InventoryTransaction();
                int price = CommercialExchange.Price(seller, goods, 1);
                Assert.AreEqual(TradeSystem.GetItemValue(goods, 1), price);
                Assert.True(CommercialExchange.TryPurchase(seller, buyer, Job, goods, 1, price, tx, out var received));
                tx.Commit();
                Assert.AreSame(goods, received);
                Assert.AreSame(buyer, received.GetPart<PhysicsPart>().InInventory);
                Assert.AreEqual(100 + price, TradeSystem.GetDrams(seller));
                Assert.AreEqual(100 - price, TradeSystem.GetDrams(buyer));
                Assert.Zero(WorkshopQuenchStock.Room(buyer));
                CollectionAssert.AreEqual(before, PlayerState());
                CollectionAssert.AreEquivalent(rep, PlayerReputation.GetAll());
            }
            finally { PlayerReputation.Restore(reputation); NarrativeStatePart.Current = previous; }
        }

        [TestCase(true)] [TestCase(false)]
        public void IndependentPurchaseFromBeforeTradeCannotTakeThisUnit(bool accept)
        {
            Assert.True(Zone.MoveEntity(buyer, 12, 11));
            TradeSystem.SetDrams(Actor, 1000);
            int calls = 0;
            buyer.AddPart(new CounterProbe { Check = () =>
            {
                calls++;
                Assert.False(TradeSystem.BuyFromTrader(Actor, seller, goods));
                return accept;
            }});
            int price = CommercialExchange.Price(seller, goods, 1);
            var tx = new InventoryTransaction();
            Assert.AreEqual(accept, CommercialExchange.TryPurchase(seller, buyer, Job, goods, 1, price, tx, out _));
            if (accept) tx.Commit(); else tx.Rollback();
            Assert.AreEqual(1, calls);
            Assert.AreSame(accept ? buyer : seller, goods.GetPart<PhysicsPart>().InInventory);
            Assert.AreEqual(1000, TradeSystem.GetDrams(Actor));
            Assert.AreEqual(100 + (accept ? price : 0), TradeSystem.GetDrams(seller));
        }

        [Test] public void RefuseWrongTenderDistanceStalePriceAndAnEnemy()
        {
            int price = CommercialExchange.Price(seller, goods, 1);
            bool Buy(int offer)
            {
                var tx = new InventoryTransaction();
                try { return CommercialExchange.TryPurchase(seller, buyer, Job, goods, 1, offer, tx, out _); }
                finally { tx.Rollback(); }
            }
            Assert.False(Buy(price)); Assert.True(Zone.MoveEntity(buyer, 12, 11));
            Assert.False(Buy(price + 1));
            string original = seller.GetTag("Faction");
            seller.SetTag("Faction", "TentRight");
            Assert.AreEqual(TenderKind.Barter, Tender.For(seller));
            Assert.False(Buy(price)); seller.SetTag("Faction", original);
            Assert.True(Buy(price));
            buyer.GetPart<BrainPart>().SetPersonallyHostile(seller, false);
            Assert.False(Buy(price));
            Assert.AreEqual(100, TradeSystem.GetDrams(buyer)); Assert.Contains(goods, Source.Objects);
        }

        sealed class CounterProbe : Part
        {
            internal Func<bool> Check;
            public override bool HandleEvent(GameEvent e) => e.ID != "BeforeTrade" || Check();
        }
    }
}
