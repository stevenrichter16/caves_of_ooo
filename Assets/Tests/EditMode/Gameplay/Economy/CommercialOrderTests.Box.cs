using System;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed partial class CommercialOrderTests
    {
        Entity Box(bool support = false, int boards = 0, int x = 12, int y = 11)
        {
            var box = Place("FreightBox", x, y);
            if (boards > 0)
            {
                var timber = Factory.CreateEntity("SalvagedTimber");
                timber.GetPart<StackerPart>().StackCount = boards;
                Assert.True(box.GetPart<ContainerPart>().AddItem(timber, worker));
            }
            if (support)
            {
                var sled = Place("CargoSled", x, y);
                var link = sled.GetPart<CargoSledPart>();
                sled.GetPart<PhysicsPart>().Takeable = false;
                link.Connection = 4; link.Load = box;
                box.AddPart(new SledLoadPart { Sled = sled, Connection = 4 });
                Authorize(sled, worker, CargoUse.Haul);
                Assert.True(CargoSledSupport.Paired(box, sled));
            }
            Authorize(box, worker, CargoUse.Haul | CargoUse.Deposit | CargoUse.Withdraw);
            return box;
        }

        void Authorize(Entity host, Entity porter, CargoUse rights)
        {
            var permit = host.GetPart<CargoPermitPart>();
            if (permit == null) host.AddPart(permit = new CargoPermitPart { Principal = seller });
            Assert.True(permit.Assign(seller, porter, rights, 500));
        }

        CommercialQuote Extra(Entity box, Entity porter, string id, out Entity customer)
        {
            customer = Place("Weaponsmith", 11, 9);
            customer.GetPart<InventoryPart>().MaxWeight = 1000;
            TradeSystem.SetDrams(customer, 100);
            Assert.True(MerchantStockService.Reconcile(customer, Zone, 0));
            var next = Factory.CreateEntity("FrostLichen");
            Assert.True(Source.AddRetrievedObject(next));
            var terms = new CommercialQuote(id, Job, seller, customer, porter, next, 1, 0, 10, 2, 300);
            return FreightCircuit.InBox(terms, box, seller);
        }

        CommercialOrderPart CollectInto(Entity box)
        {
            var q = FreightCircuit.InBox(Offer(), box, seller);
            Assert.NotNull(q);
            var order = Book(q);
            var tx = new InventoryTransaction();
            Assert.True(order.TryCollect(tx));
            tx.Commit();
            Assert.AreSame(box, order.ExternalBox);
            Assert.AreSame(box, goods.GetPart<PhysicsPart>().InInventory);
            Assert.False(box.GetPart<ContainerPart>().RemoveItem(goods));
            Assert.False(worker.GetPart<InventoryPart>().Objects.Contains(goods));
            Assert.False(Source.Objects.Contains(goods));
            Assert.True(CommercialLotPart.Matches(box, goods, order.Signature, order.OrderID, 1));
            return order;
        }

        void ResumeBox(ref Entity box, ref CommercialOrderPart order)
        {
            using var stream = new MemoryStream();
            var writer = new SaveWriter(stream);
            writer.WriteEntityReference(buyer); writer.WriteQueuedEntityBodies();
            stream.Position = 0;
            var reader = new SaveReader(stream, Factory);
            var copy = reader.ReadEntityReference(); reader.ReadEntityBodies();
            var positions = new[] { buyer, seller, worker, box, box.GetPart<SledLoadPart>()?.Sled }
                .Where(entity => entity != null).ToDictionary(entity => entity.ID, entity => Zone.GetEntityCell(entity));
            var zone = new Zone(Zone.ZoneID);
            Zone = SettlementRuntime.ActiveZone = zone;
            buyer = copy;
            order = buyer.GetPart<CommercialOrderPart>();
            box = order.ExternalBox;
            worker = order.Worker; seller = order.Seller; goods = order.Cargo;
            foreach (var entity in new[] { buyer, seller, worker, box, box.GetPart<SledLoadPart>()?.Sled })
            {
                if (entity == null) continue;
                var at = positions[entity.ID];
                Assert.True(Zone.AddEntity(entity, at.X, at.Y));
            }
        }

        [TestCase("book")] [TestCase("aboard")] [TestCase("paid")]
        public void BoxedReceiptKeepsTheActualStackAndPaysOnceWithNoFreePackSpace(string save)
        {
            worker.GetPart<InventoryPart>().MaxWeight = 0;
            Assert.False(Offer().Current(0));
            var box = Box(true, 15);
            var offer = FreightCircuit.InBox(Offer(), box, seller);
            Assert.NotNull(offer);
            var order = Book(offer);
            Assert.AreEqual(15, CargoCapacityRules.Measure(box, worker).Used);
            if (save == "book") ResumeBox(ref box, ref order);
            var pickup = new InventoryTransaction();
            Assert.True(order.TryCollect(pickup)); pickup.Commit();
            Assert.AreEqual(16, CargoCapacityRules.Measure(box, worker).Used);
            Assert.AreSame(box, goods.GetPart<PhysicsPart>().InInventory);
            Assert.False(box.GetPart<ContainerPart>().RemoveItem(goods));
            Assert.False(worker.GetPart<InventoryPart>().Objects.Contains(goods));
            if (save == "aboard") ResumeBox(ref box, ref order);
            int log = MessageLog.Count;
            Assert.AreEqual(DragVerdict.Ok, DragSystem.TryGrab(worker, box, Zone));
            Assert.True(MovementSystem.TryMove(worker, Zone, 0, -1));
            Assert.True(DragSystem.Release(worker));
            Assert.AreEqual(log, MessageLog.Count);
            Assert.AreSame(Zone.GetCell(12, 10), Zone.GetEntityCell(box));
            Assert.True(CargoSledSupport.Paired(box, box.GetPart<SledLoadPart>().Sled));
            var settle = new InventoryTransaction();
            Assert.True(order.TryReceive(settle)); settle.Commit();
            if (save == "paid") ResumeBox(ref box, ref order);
            Assert.False(order.TryReceive(new InventoryTransaction()));
            Assert.AreEqual(CommercialPhase.Accepted, order.Phase);
            Assert.AreSame(buyer, goods.GetPart<PhysicsPart>().InInventory);
            Assert.AreEqual(1, Destination.Objects.Count(entry => entry == goods));
            Assert.AreEqual("SalvagedTimber", box.GetPart<ContainerPart>().Contents.Single().BlueprintName);
            Assert.AreEqual(15, CargoCapacityRules.Measure(box, worker).Used);
            Assert.AreEqual(88, TradeSystem.GetDrams(buyer));
            Assert.AreEqual(110, TradeSystem.GetDrams(seller));
            Assert.AreEqual(2, TradeSystem.GetDrams(worker));
            Assert.True(WorkerCalendarPart.Holds(worker, order.DutyID, order.EmployerID));
            var release = new InventoryTransaction();
            Assert.True(worker.GetPart<CargoAssignmentPart>().TryRelease(release)); release.Commit();
            Assert.False(WorkerCalendarPart.Booked(worker));
            Assert.False(box.HasPart<CargoLeasePart>());
            Assert.False(box.GetPart<SledLoadPart>().Sled.HasPart<CargoLeasePart>());
        }

        [Test] public void CanceledSecondLotCannotFreeOccupiedEquipmentOrItsAppointment()
        {
            var box = Box(true);
            var order = CollectInto(box);
            var q = Extra(box, worker, "second", out var secondBuyer);
            Assert.NotNull(q);
            var reserve = new InventoryTransaction();
            Assert.True(CommercialOrderPart.TryBook(q, reserve, out var extra)); reserve.Commit();
            Assert.AreEqual(order.DutyID, extra.DutyID);
            Assert.AreEqual(2, box.Parts.OfType<CargoSpacePart>().Count());
            var cancel = new InventoryTransaction();
            Assert.True(extra.TryCancel(cancel, false)); cancel.Commit();
            Assert.False(extra.TryCancel(new InventoryTransaction(), false));
            Assert.AreEqual(100, TradeSystem.GetDrams(secondBuyer));
            Assert.AreEqual(order.OrderID, box.Parts.OfType<CargoSpacePart>().Single().OrderID);
            Assert.AreSame(goods, box.GetPart<ContainerPart>().Contents.Single());
            Assert.False(WorkerCalendarPart.Available(worker, "new", secondBuyer.ID, 0, 300));
            Assert.False(worker.GetPart<CargoAssignmentPart>().TryRelease(new InventoryTransaction()));
            Assert.False(CargoPermitPart.Allows(box.GetPart<SledLoadPart>().Sled, seller, CargoUse.Couple));
            Assert.False(CargoPermitPart.Allows(box, seller, CargoUse.Haul));
            var delivery = new InventoryTransaction();
            Assert.True(order.TryReceive(delivery)); delivery.Commit();
            var done = new InventoryTransaction();
            Assert.True(worker.GetPart<CargoAssignmentPart>().TryRelease(done)); done.Commit();
            Assert.True(WorkerCalendarPart.Available(worker, "new", secondBuyer.ID, 0, 300));
            Assert.True(CargoPermitPart.Allows(box, seller, CargoUse.Haul));
        }

        [TestCase(false)] [TestCase(true)]
        public void SharedCapacityAndSledHaveOneWinnerEvenAcrossRollback(bool abort)
        {
            var box = Box(true, 15);
            var a = FreightCircuit.InBox(Offer(), box, seller);
            var b = Extra(box, worker, "other", out var secondBuyer);
            Assert.NotNull(a); Assert.NotNull(b);
            var pending = new InventoryTransaction();
            Assert.True(CommercialOrderPart.TryBook(a, pending, out var order));
            Assert.False(CommercialOrderPart.TryBook(b, pending, out _));
            var nested = new InventoryTransaction();
            Assert.False(CommercialOrderPart.TryBook(b, nested, out _)); nested.Rollback();
            if (abort) pending.Rollback(); else pending.Commit();
            Assert.AreEqual(abort ? 100 : 88, TradeSystem.GetDrams(buyer));
            Assert.AreEqual(100, TradeSystem.GetDrams(secondBuyer));
            if (abort)
            {
                var retry = new InventoryTransaction();
                Assert.True(CommercialOrderPart.TryBook(b, retry, out _)); retry.Commit();
                Assert.AreEqual(88, TradeSystem.GetDrams(secondBuyer));
            }
            else
            {
                Assert.IsNull(FreightCircuit.InBox(new CommercialQuote("retry", Job, seller, secondBuyer,
                    worker, b.Source, 1, 0, 10, 2, 300), box, seller));
                var competitor = Place("GleanersPorter", 11, 11);
                Authorize(box, competitor, CargoUse.Haul | CargoUse.Deposit | CargoUse.Withdraw);
                Authorize(box.GetPart<SledLoadPart>().Sled, competitor, CargoUse.Haul);
                Assert.AreEqual(DragVerdict.Rooted, DragRules.CanDrag(competitor, box));
                Assert.IsNull(Extra(box, competitor, "third", out _));
                Assert.False(order.TryCollect(new InventoryTransaction()));
                Assert.AreSame(seller, goods.GetPart<PhysicsPart>().InInventory);
            }
        }

        [TestCase(false)] [TestCase(true)]
        public void TwoAuthorizedWorkersCannotBothReserveTheSameSled(bool reverse)
        {
            var box = Box(true);
            var rival = Place("GleanersPorter", 11, 11);
            // The owner and a delegated worker can each use both parts.
            foreach (var host in new[] { box, box.GetPart<SledLoadPart>().Sled })
            {
                var permit = host.GetPart<CargoPermitPart>();
                Assert.True(permit.ChangeOwner(seller, worker));
                Assert.True(permit.Assign(worker, rival, CargoUse.Haul | CargoUse.Deposit | CargoUse.Withdraw, 400));
            }
            var a = FreightCircuit.InBox(Offer(), box, worker);
            var b = FreightCircuit.InBox(Offer("rival", goods, rival), box, worker);
            Assert.NotNull(a); Assert.NotNull(b);
            var first = reverse ? b : a;
            var last = reverse ? a : b;
            var order = Book(first);
            Assert.AreSame(first.Worker, box.GetPart<CargoLeasePart>().Worker);
            Assert.AreSame(first.Worker, box.GetPart<SledLoadPart>().Sled.GetPart<CargoLeasePart>().Worker);
            Assert.AreEqual(DragVerdict.Rooted, DragRules.CanDrag(last.Worker, box));
            var cancel = new InventoryTransaction();
            Assert.True(order.TryCancel(cancel, false)); cancel.Commit();
            Assert.False(last.Current(0));
            var release = new InventoryTransaction();
            Assert.True(first.Worker.GetPart<CargoAssignmentPart>().TryRelease(release)); release.Commit();
            Assert.True(last.Current(0));
        }

        [Test] public void StalePermitAndFailedReceiptCannotMoveAFundedLot()
        {
            var box = Box();
            var expired = FreightCircuit.InBox(Offer(), box, seller);
            Assert.NotNull(expired);
            Authorize(box, worker, CargoUse.Haul | CargoUse.Deposit | CargoUse.Withdraw);
            Assert.False(expired.Current(0));
            var order = CollectInto(box);
            var tx = new InventoryTransaction();
            Assert.True(order.TryReceive(tx));
            box.GetPart<ContainerPart>().Locked = true;
            Assert.Throws<InvalidOperationException>(tx.Commit); tx.Rollback();
            Assert.True(CommercialLotPart.Matches(box, goods, order.Signature, order.OrderID, 1));
            Assert.AreEqual(CommercialPhase.InTransit, order.Phase);
            Assert.AreEqual(12, WorkEscrowPart.Find(buyer, order.OrderID).Amount);
            Assert.AreEqual(0, TradeSystem.GetDrams(worker));
            box.GetPart<ContainerPart>().Locked = false;
            var retry = new InventoryTransaction();
            Assert.True(order.TryReceive(retry)); retry.Commit();
            Assert.AreEqual(2, TradeSystem.GetDrams(worker));
            Assert.False(order.TryReceive(new InventoryTransaction()));
        }

        [TestCase(false)] [TestCase(true)]
        public void DestroyingTheBoxRetractsAStagedCommercialHandoffBeforeSpilling(bool duringDelivery)
        {
            var box = Box();
            var order = duringDelivery ? CollectInto(box) : Book(FreightCircuit.InBox(Offer(), box, seller));
            var tx = new InventoryTransaction();
            try
            {
                Assert.True(duringDelivery ? order.TryReceive(tx) : order.TryCollect(tx));
                Assert.AreEqual(DestroyVerdict.Destroyed, DestructionSystem.Destroy(box, Actor, Zone, "impact"));
                Assert.Throws<InvalidOperationException>(tx.Commit);
            }
            finally { tx.Rollback(); }
            Assert.True(CommercialLotPart.Held(goods));
            Assert.False(Destination.Objects.Contains(goods));
            Assert.False(worker.GetPart<InventoryPart>().Objects.Contains(goods));
            Assert.IsEmpty(box.GetPart<ContainerPart>().Contents);
            Assert.AreEqual(duringDelivery, Zone.GetCell(12, 11).Objects.Contains(goods));
            Assert.AreEqual(!duringDelivery, Source.Objects.Contains(goods));
            Assert.AreEqual(0, TradeSystem.GetDrams(worker));
            Assert.AreEqual(100, TradeSystem.GetDrams(seller));
            Assert.AreEqual(12, WorkEscrowPart.Find(buyer, order.OrderID).Amount);
        }
    }
}
