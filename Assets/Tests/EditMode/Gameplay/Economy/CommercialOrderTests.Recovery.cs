using System;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Data;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed partial class CommercialOrderTests
    {
        CommercialOrderPart Collected()
        {
            var order = Book(Offer());
            Done(tx => order.TryCollect(tx));
            Assert.True(order.HoldsLot(worker));
            return order;
        }

        static void Done(Func<InventoryTransaction, bool> command)
        {
            var tx = new InventoryTransaction();
            try { Assert.True(command(tx)); tx.Commit(); }
            finally { tx.Rollback(); }
        }

        static void Refused(Func<InventoryTransaction, bool> command)
        {
            var tx = new InventoryTransaction();
            try { Assert.False(command(tx)); }
            finally { tx.Rollback(); }
        }

        CommercialOrderPart ContinueClaim()
        {
            var map = WorldLocationContext.For(Zone) ?? OverworldZoneManager.CreateDetached(Factory, 64);
            map.SetActiveZone(Zone);
            var state = GameSessionState.Capture("recovery", "test", map, Clock, Actor, world: TurnManager.World);
            var restored = HotbarSaveFixture.RoundTrip(state);
            TurnManager.World = restored.World;
            Actor = restored.Player;
            Clock = restored.TurnManager;
            Zone = SettlementRuntime.ActiveZone = restored.ZoneManager.ActiveZone;
            buyer = Zone.GetReadOnlyEntities().Single(e => e.ID == buyer.ID);
            var order = buyer.GetPart<CommercialOrderPart>();
            worker = order.Worker; seller = order.Seller; goods = order.Cargo;
            return order;
        }

        void Pending(CommercialOrderPart order)
        {
            Assert.AreEqual(CommercialPhase.InTransit, order.Phase);
            Assert.AreEqual(order.OrderID, order.Cargo.GetPart<CommercialLotPart>().OrderID);
            Assert.AreEqual(12, WorkEscrowPart.Find(buyer, order.OrderID).Amount);
            Assert.AreEqual(88, TradeSystem.GetDrams(buyer));
            Assert.AreEqual(100, TradeSystem.GetDrams(seller));
            Assert.AreEqual(0, TradeSystem.GetDrams(worker));
            Assert.Zero(WorkshopQuenchStock.Room(buyer));
            Refused(tx => order.TryReceive(tx));
            Refused(tx => order.TryCancel(tx, false));
        }

        [TestCase(false, false)] [TestCase(true, false)] [TestCase(false, true)] [TestCase(true, true)]
        public void ContinueWithLooseLotLetsExactlyOneRescuerAcquireAndReturnIt(bool reverse, bool death)
        {
            var order = Collected();
            string a = Place("GleanersPorter", 12, 9).ID;
            string b = Place("GleanersPorter", 12, 11).ID;
            string lot = goods.ID;
            if (death) CombatSystem.HandleDeath(worker, null, Zone);
            else Done(tx => order.TryDrop(worker, tx));
            Assert.True(ZoneRetention.Retains(Zone));
            Assert.True(WorldResourceActions.Ground(goods, Zone));
            order = ContinueClaim();
            Assert.AreEqual(lot, goods.ID);
            Assert.AreSame(goods, Zone.GetReadOnlyEntities().Single(e => e.ID == lot));
            var first = Zone.GetReadOnlyEntities().Single(e => e.ID == (reverse ? b : a));
            var last = Zone.GetReadOnlyEntities().Single(e => e.ID == (reverse ? a : b));
            Assert.True(order.LooseBeside(first)); Assert.True(order.LooseBeside(last));
            var tx1 = new InventoryTransaction();
            try
            {
                Assert.True(order.TryRecover(first, buyer, tx1));
                Refused(tx => order.TryRecover(last, seller, tx));
                Assert.False(order.TryRecover(last, buyer, tx1));
                tx1.Commit();
            }
            finally { tx1.Rollback(); }
            Assert.AreSame(first, order.RecoveredBy);
            Assert.False(order.HoldsLot(last)); Assert.IsNull(Zone.GetEntityCell(goods));
            Refused(tx => order.TryRecover(last, seller, tx));
            Refused(tx => order.TryReturnToCounter(first, seller, tx));
            Pending(order);
            if (death)
            {
                Refused(tx => order.TryReturnToWorker(first, tx));
                Done(tx => order.TryReturnToCounter(first, buyer, tx));
                order = ContinueClaim();
                Assert.AreSame(buyer, order.StoredAt); Assert.True(order.HoldsLot(buyer));
                Assert.False(Destination.TryConsumeOne(goods));
                Pending(order);
            }
            else
            {
                Done(tx => order.TryReturnToWorker(first, tx));
                Assert.IsNull(order.RecoveredBy); Assert.True(order.HoldsLot(worker));
                Done(tx => order.TryReceive(tx));
                Refused(tx => order.TryReceive(tx));
                Assert.AreEqual(2, TradeSystem.GetDrams(worker));
                Assert.AreEqual(110, TradeSystem.GetDrams(seller));
                Assert.AreEqual(0, TradeSystem.GetDrams(first)); Assert.AreEqual(0, TradeSystem.GetDrams(last));
                Assert.AreSame(buyer, goods.GetPart<PhysicsPart>().InInventory);
            }
        }

        [Test] public void TheftIsPhysicalPossessionWithoutTradeOrTitleAndCanBeRecoveredAfterAnotherDrop()
        {
            var order = Collected();
            Done(tx => order.TryDrop(worker, tx));
            var thief = Place("GleanersPorter", 12, 9);
            Assert.True(InventorySystem.Pickup(thief, goods, Zone));
            Assert.True(order.HoldsLot(thief)); Assert.IsNull(order.RecoveredBy);
            Assert.False(TradeSystem.CanBeTraded(goods, thief, seller, "Sell"));
            Assert.False(thief.GetPart<InventoryPart>().TryConsumeOne(goods));
            Refused(tx => order.TryReturnToWorker(thief, tx));
            Refused(tx => order.TryRecover(worker, buyer, tx, order.DutyID, order.EmployerID));
            Pending(order);
            Done(tx => order.TryDrop(thief, tx));
            Refused(tx => order.TryRecover(worker, buyer, tx));
            Refused(tx => order.TryRecover(worker, buyer, tx, order.DutyID, seller.ID));
            Done(tx => order.TryRecover(worker, buyer, tx, order.DutyID, order.EmployerID));
            Done(tx => order.TryReceive(tx));
            Assert.AreEqual(0, TradeSystem.GetDrams(thief));
            Assert.AreEqual(3, order.CustodyRevision);
        }

        [TestCase("AfterDrop")] [TestCase("AfterPickup")] [TestCase("BeforePickup")]
        public void RejectedPartialLotTransferKeepsIndependentMoveAndDoesNotRecreateSource(string stage)
        {
            var stack = goods.GetPart<StackerPart>() ?? new StackerPart { MaxStack = 10 };
            if (stack.ParentEntity == null) goods.AddPart(stack);
            stack.StackCount = 3;
            var order = Collected();
            var unit = order.Cargo;
            var helper = Place("GleanersPorter", 12, 9);
            bool dropping = stage == "AfterDrop";
            if (!dropping) Done(tx => order.TryDrop(worker, tx));
            int before = order.CustodyRevision;
            bool moved = false;
            (dropping ? worker : helper).AddPart(new RecoveryProbe { Stage = stage, Attempt = () =>
            {
                if (stage == "AfterPickup")
                {
                    Assert.True(helper.GetPart<InventoryPart>().RemoveObject(unit));
                    Assert.True(Zone.AddEntity(unit, 14, 11));
                }
                else Assert.True(Zone.MoveEntity(unit, 14, 11));
                moved = true;
            }});
            Refused(tx => dropping ? order.TryDrop(worker, tx) : order.TryRecover(helper, buyer, tx));
            Assert.True(moved); Assert.AreEqual(before, order.CustodyRevision);
            Assert.AreSame(Zone.GetCell(14, 11), Zone.GetEntityCell(unit));
            Assert.IsNull(unit.GetPart<PhysicsPart>().InInventory);
            Assert.AreSame(unit, Zone.GetReadOnlyEntities().Single(e => e.ID == unit.ID));
            foreach (var actor in new[] { worker, helper, seller, buyer })
                Assert.False(actor.GetPart<InventoryPart>().Objects.Contains(unit));
            Assert.True(Source.Objects.Contains(goods)); Assert.AreEqual(2, stack.StackCount);
            Assert.AreEqual(1, BarterDeal.Units(unit));
            Pending(order);
        }

        [Test] public void ARescuerDyingMidPickupLeavesOneLotOnTheOriginalCell()
        {
            var order = Collected();
            Done(tx => order.TryDrop(worker, tx));
            var helper = Place("GleanersPorter", 12, 9);
            var cell = Zone.GetEntityCell(goods);
            helper.AddPart(new RecoveryProbe { Stage = "AfterPickup",
                Attempt = () => CombatSystem.HandleDeath(helper, null, Zone) });
            Refused(tx => order.TryRecover(helper, seller, tx));
            Assert.True(CombatSystem.IsDeathHandled(helper));
            Assert.AreSame(cell, Zone.GetEntityCell(goods));
            Assert.False(helper.GetPart<InventoryPart>().Objects.Contains(goods));
            Assert.IsNull(order.RecoveredBy);
            Pending(order);
        }

        [Test] public void BoxSpillPreservesTheSameClaimAndDoesNotPayASecondWorker()
        {
            var box = Box();
            var order = CollectInto(box);
            Assert.AreEqual(DestroyVerdict.Destroyed, DestructionSystem.Destroy(box, Actor, Zone, "impact"));
            var helper = Place("GleanersPorter", 11, 11);
            Assert.True(order.LooseBeside(helper));
            Done(tx => order.TryRecover(helper, seller, tx));
            Done(tx => order.TryReturnToCounter(helper, seller, tx));
            Assert.AreSame(seller, order.StoredAt);
            Assert.True(Source.Objects.Contains(goods)); Assert.False(Destination.Objects.Contains(goods));
            Assert.Zero(TradeSystem.GetDrams(helper));
            Pending(order);
        }

        private sealed class RecoveryProbe : Part
        {
            public string Stage;
            public Action Attempt;
            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID == Stage) Attempt();
                return true;
            }
        }
    }
}
