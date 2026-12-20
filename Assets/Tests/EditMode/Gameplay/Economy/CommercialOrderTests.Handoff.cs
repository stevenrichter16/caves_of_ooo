using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed partial class CommercialOrderTests
    {
        private CommercialOrderPart Delivery(int forgeUntil = -1)
        {
            var order = Book(new CommercialQuote("first", Job, seller, buyer, worker, goods, 1, 0, 10, 2, 300, forgeUntil));
            var pack = worker.GetPart<InventoryPart>();
            var old = pack.MaxWeight;
            pack.MaxWeight = 0;
            var failed = new InventoryTransaction(); Assert.False(order.TryCollect(failed)); failed.Rollback();
            Assert.AreEqual(CommercialPhase.Reserved, order.Phase);
            Assert.True(CommercialLotPart.Held(goods)); Assert.AreSame(seller, goods.GetPart<PhysicsPart>().InInventory);
            Assert.AreEqual(88, TradeSystem.GetDrams(buyer));
            pack.MaxWeight = old;
            var pick = new InventoryTransaction();
            Assert.True(order.TryCollect(pick)); pick.Commit();
            Assert.False(order.TryCollect(new InventoryTransaction()));
            Assert.AreSame(worker, goods.GetPart<PhysicsPart>().InInventory);
            Assert.Zero(WorkshopQuenchStock.Room(buyer));
            var receive = new InventoryTransaction();
            Assert.True(order.TryReceive(receive)); receive.Commit();
            Assert.AreSame(buyer, goods.GetPart<PhysicsPart>().InInventory);
            Assert.AreEqual(CommercialPhase.Accepted, order.Phase);
            Assert.AreEqual(88, TradeSystem.GetDrams(buyer));
            Assert.AreEqual(110, TradeSystem.GetDrams(seller));
            Assert.AreEqual(2, TradeSystem.GetDrams(worker));
            Assert.False(order.TryReceive(new InventoryTransaction()));
            Assert.False(WorkerCalendarPart.Holds(worker, order.OrderID, buyer.ID));
            Assert.IsNull(WorkEscrowPart.Find(buyer, order.OrderID));
            Assert.Zero(WorkshopQuenchStock.Room(buyer));
            return order;
        }

        [Test] public void PaidIntakeMakesOneRealLaterQuenchAndOpensRoom()
        {
            var order = Delivery();
            var stock = buyer.GetPart<MerchantStockPart>();
            Assert.AreEqual(0, stock.Generation);
            Assert.AreEqual(-1, order.UsedAt);
            int day = WorldClock.DayLengthTicks;
            Clock.AdvanceClock(day);
            Assert.True(MerchantStockService.Reconcile(buyer, Zone, day));
            Assert.AreEqual(-1, order.UsedAt, "Fire-moss is first by the workshop's own priority.");
            Assert.AreEqual(1, WorkshopQuenchStock.Room(buyer));
            Clock.AdvanceClock(day);
            Assert.True(MerchantStockService.Reconcile(buyer, Zone, 2 * day));
            Assert.AreEqual(2 * day, order.UsedAt); Assert.AreEqual("counter", order.ConsumedBy);
            Assert.AreEqual(2, WorkshopQuenchStock.Room(buyer));
            Assert.False(Destination.Objects.Contains(goods));
            Assert.True(stock.Specials.Any(i => i.GetPart<MeleeWeaponPart>()?.OnHitEffectsRaw?.StartsWith("Frozen,") == true));
            Assert.False(MerchantStockService.WorkDueLot(buyer, Zone, 2 * day, false));
        }

        [TestCase(true)] [TestCase(false)]
        public void OnlyTheActualForgeMaySpendThisUnitBeforeExpiry(bool forge)
        {
            int due = WorldClock.DayLengthTicks;
            var order = Delivery(due + 10);
            foreach (var other in Destination.Objects.Where(i => i != goods && WorkshopQuenchStock.MaterialOf(i) != null).ToArray())
                Assert.True(Destination.RemoveObject(other));
            Assert.AreEqual(1, WorkshopQuenchStock.Held(buyer));
            Assert.False(Destination.TryConsumeOne(goods));
            Assert.False(TradeSystem.CanBeTraded(goods, Actor, buyer, "Buy"));
            buyer.GetPart<BrainPart>().CurrentZone = Zone;
            Clock.AdvanceClock(due);
            Assert.False(MerchantStockService.WorkDueLot(buyer, Zone, due, true));
            Assert.False(MerchantStockService.WorkDueLot(buyer, Zone, due, false));
            MerchantStockService.Reconcile(buyer, Zone, due);
            Assert.AreEqual(-1, order.UsedAt); Assert.Contains(goods, Destination.Objects);
            if (forge)
            {
                Place("TinkersForge", 15, 10);
                Assert.True(MerchantStockService.WorkDueLot(buyer, Zone, due, true));
                Assert.AreEqual("forge", order.ConsumedBy);
            }
            else
            {
                Clock.AdvanceClock(10);
                Assert.True(MerchantStockService.Reconcile(buyer, Zone, due + 10));
                Assert.AreEqual("counter", order.ConsumedBy);
            }
            Assert.False(Destination.Objects.Contains(goods));
            Assert.AreEqual(3, WorkshopQuenchStock.Room(buyer));
        }

        [Test] public void ContinueInTransitRestoresExactReferencesAndOneSettlement()
        {
            var order = Book(Offer());
            var pick = new InventoryTransaction(); Assert.True(order.TryCollect(pick)); pick.Commit();
            using var stream = new MemoryStream();
            var writer = new SaveWriter(stream); writer.WriteEntityReference(buyer); writer.WriteQueuedEntityBodies();
            stream.Position = 0;
            var reader = new SaveReader(stream, Factory); var copy = reader.ReadEntityReference(); reader.ReadEntityBodies();
            var restored = copy.GetPart<CommercialOrderPart>();
            Assert.NotNull(restored);
            Assert.True(Zone.RemoveEntity(buyer)); Assert.True(Zone.RemoveEntity(worker)); Assert.True(Zone.RemoveEntity(seller));
            Assert.True(Zone.AddEntity(copy, 13, 10)); Assert.True(Zone.AddEntity(restored.Worker, 12, 10));
            Assert.True(Zone.AddEntity(restored.Seller, 11, 10));
            Assert.AreSame(restored.Worker, restored.Cargo.GetPart<PhysicsPart>().InInventory);
            var settle = new InventoryTransaction();
            Assert.True(restored.TryReceive(settle)); settle.Commit();
            Assert.False(restored.TryReceive(new InventoryTransaction()));
            Assert.AreEqual(2, TradeSystem.GetDrams(restored.Worker));
            Assert.AreEqual(110, TradeSystem.GetDrams(restored.Seller));
            Assert.Zero(WorkshopQuenchStock.Room(copy));
        }
    }
}
