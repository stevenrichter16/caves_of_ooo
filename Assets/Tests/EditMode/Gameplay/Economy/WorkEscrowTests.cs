using System;
using System.IO;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Data;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class WorkEscrowTests : FiftyWorldFixture
    {
        private Entity payer;
        private EntityFactory oldTrader, oldStock;
        [SetUp] public void Begin()
        {
            oldTrader = TraderPart.Factory; oldStock = TraderRestockSystem.Factory;
            TraderPart.Factory = null; TraderRestockSystem.Factory = Factory;
            Zone.ZoneID = "Overworld.10.10.0";
            payer = Place("Provisioner");
            TradeSystem.SetDrams(payer, 100);
            TraderRestockSystem.RestockZone(Zone, 0);
        }
        [TearDown] public void End()
        { TraderPart.Factory = oldTrader; TraderRestockSystem.Factory = oldStock; }

        [TestCase(300)] [TestCase(301)]
        public void NeverTopUpRefundableFundsEvenAcrossContinue(int when)
        {
            var tx = new InventoryTransaction();
            Assert.True(WorkEscrowPart.TryHold(payer, "ink", 12, tx));
            Assert.AreEqual(88, WorkEscrowPart.Spendable(payer));
            Assert.AreEqual(100, WorkEscrowPart.RetailBalance(payer));
            tx.Commit();
            using var stream = new MemoryStream();
            var writer = new SaveWriter(stream); writer.WriteEntityReference(payer); writer.WriteQueuedEntityBodies();
            stream.Position = 0;
            var read = new SaveReader(stream, Factory); var saved = read.ReadEntityReference(); read.ReadEntityBodies();
            Assert.True(Zone.RemoveEntity(payer)); Assert.True(Zone.AddEntity(saved, 11, 10));
            TraderRestockSystem.RestockZone(Zone, when);
            Assert.AreEqual(88, TradeSystem.GetDrams(saved));
            Assert.AreEqual(100, WorkEscrowPart.RetailBalance(saved));
            var refund = new InventoryTransaction();
            var hold = WorkEscrowPart.Find(saved, "ink");
            Assert.True(hold.TryClose(12, null, 0, null, 0, refund));
            Assert.False(hold.TryClose(12, null, 0, null, 0, refund));
            refund.Commit();
            TraderRestockSystem.RestockZone(Zone, 301);
            Assert.AreEqual(100, TradeSystem.GetDrams(saved));
            Assert.IsNull(WorkEscrowPart.Find(saved, "ink"));
            Assert.False(hold.TryClose(12, null, 0, null, 0, new InventoryTransaction()));
        }

        [TestCase(35, 70)] [TestCase(70, 35)]
        public void NestedHoldsSeeEachOtherButIndependentSettlementSurvivesOuterRollback(int first, int next)
        {
            var outer = new InventoryTransaction(); var other = new InventoryTransaction();
            Assert.True(WorkEscrowPart.TryHold(payer, "A", first, outer));
            Assert.False(WorkEscrowPart.TryHold(payer, "A", 1, other));
            Assert.False(WorkEscrowPart.TryHold(payer, "B", next, other));
            Assert.True(WorkEscrowPart.TryHold(payer, "B", next - 5, other));
            Assert.Zero(WorkEscrowPart.Spendable(payer)); other.Commit(); outer.Rollback();
            Assert.AreEqual(first, TradeSystem.GetDrams(payer));
            Assert.AreEqual(100, WorkEscrowPart.RetailBalance(payer));
            Assert.IsNull(WorkEscrowPart.Find(payer, "A"));
            Assert.AreEqual(next - 5, WorkEscrowPart.Find(payer, "B").Amount);
        }

        [Test] public void FailedSettlementCanRetryAndWageDoesNotMakeAVillagerARetailer()
        {
            var worker = Place("Villager", 13, 10);
            // The ordinary Villager blueprint actually owns VillagerStock. Compare
            // a resident employed solely for this job to a resident with a shop.
            Assert.True(worker.RemovePart(worker.GetPart<TraderPart>()));
            var trader = Place("Villager", 14, 10);
            TradeSystem.SetDrams(trader, 2);
            TradeSystem.SetDrams(worker, 0);
            Assert.False(worker.HasPart<TraderPart>());
            var tx = new InventoryTransaction();
            Assert.True(WorkEscrowPart.TryHold(payer, "haul", 12, tx)); tx.Commit();
            var hold = WorkEscrowPart.Find(payer, "haul");
            var failed = new InventoryTransaction();
            Assert.True(hold.TryClose(12, Actor, 10, worker, 2, failed));
            failed.BeforeCommit(() => false);
            Assert.Throws<InvalidOperationException>(failed.Commit); failed.Rollback();
            Assert.AreEqual(12, hold.Amount); Assert.Zero(TradeSystem.GetDrams(worker));
            var accepted = new InventoryTransaction();
            Assert.True(hold.TryClose(12, Actor, 10, worker, 2, accepted)); accepted.Commit();
            TraderRestockSystem.RestockZone(Zone, 301);
            Assert.AreEqual(2, TradeSystem.GetDrams(worker));
            Assert.AreEqual(100, TradeSystem.GetDrams(trader));
            Assert.IsNull(WorkEscrowPart.Find(payer, "haul"));
        }
    }
}
