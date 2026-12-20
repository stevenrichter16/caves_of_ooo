using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    public sealed partial class CommercialOrderPart
    {
        public int CollectedAt = -1, ReceivedAt = -1;
        public int ForgeUntil = -1, UsedAt = -1;
        public string ConsumedBy;

        // The window limits new pickups. A standing circuit that actually
        // left with this load still owes its buyer delivery after a delay.
        bool WithinTerms()
        {
            if (WorldClock.CurrentTick < Deadline) return true;
            return Phase == CommercialPhase.InTransit && CollectedAt >= 0 && CollectedAt < Deadline
                && Worker?.GetPart<FreightStopsPart>() is { } stops && stops.DutyID == DutyID
                && stops.Deadline == Deadline && (stops.Outward == this || stops.Return == this)
                && Worker.GetPart<JourneyPart>() is { } trip && trip.WorkID == DutyID && trip.OwnerID == EmployerID
                && TurnManager.World?.Parts.Exists(p => p is TradeServicePart line && line.Worker == Worker
                    && line.LastOrderID == DutyID && line.Home == stops.Home && line.Away == stops.Away) == true;
        }

        private bool ReadyForHandoff(Entity counter, Entity holder) =>
            Intact(holder) && WorkerCalendarPart.MayWork(Worker, DutyID, EmployerID, Phase == CommercialPhase.InTransit)
            && WithinTerms() && CommercialExchange.Beside(Worker, counter)
            && CommercialExchange.Willing(Worker, counter) && CommercialExchange.Willing(Seller, Buyer)
            && MerchantStockService.CounterAvailable(counter) && !Worker.HasTag("Player")
            && Worker.GetPart<StatusEffectsPart>()?.IsActionBlocked() != true;

        internal bool TryCollect(InventoryTransaction tx)
        {
            if (tx == null || transitioning || Phase != CommercialPhase.Reserved
                || !ReadyForHandoff(Seller, Seller) || !Bookable() || !tx.TryClaim(Cargo, Worker, "Collect")
                || !tx.TryClaim(Worker, Worker, "Collect") || !tx.TryClaim(Seller, Worker, "Collect")) return false;
            Entity parcel = Cargo;
            int now = WorldClock.CurrentTick;
            tx.Do(() => transitioning = true, () => transitioning = false);
            if (!(ExternalBox == null ? CommercialExchange.MoveExact(Seller, Worker, parcel, tx)
                : MoveBoxedLot(tx, loading: true))) return false;
            tx.BeforeCommit(() => transitioning && Phase == CommercialPhase.Reserved
                && Cargo == parcel && ReadyForHandoff(Seller, ExternalBox ?? Worker)
                && (ExternalBox != null || LocalPorterPart.FitsWeight(Worker, parcel, InventoryPart.GetItemWeight(parcel), true, out _))
                && !Seller.GetPart<InventoryPart>().Objects.Contains(parcel));
            foreach (var part in Seller.Parts)
                if (part is ConsignmentPart forward && forward.Outgoing == Purpose && !forward.TryRelease(this,tx))
                    return false;
            var mark = parcel.GetPart<CommercialLotPart>();
            tx.BeforeCommit(() => mark != null && mark == parcel.GetPart<CommercialLotPart>());
            tx.ApplyAtCommit(() => mark.MayChangeHands = true, () => mark.MayChangeHands = false);
            tx.ApplyAtCommit(() => { CollectedAt = now; Phase = CommercialPhase.InTransit; transitioning = false; },
                () => { CollectedAt = -1; Phase = CommercialPhase.Reserved; transitioning = true; });
            FreightTrace.Sale(tx, this, CommercialPhase.Reserved);
            return true;
        }

        // Release local duty at this receipt. A circuit can retain its booking
        // through the independent leg home, even with an empty pack.
        internal bool TryReceive(InventoryTransaction tx, bool releaseDuty = true)
        {
            if (tx == null || transitioning || Phase != CommercialPhase.InTransit
                || !ReadyForHandoff(Buyer, ExternalBox ?? Worker) || !tx.TryClaim(Cargo, Buyer, "Receive")
                || !tx.TryClaim(Worker, Worker, "Receive") || !tx.TryClaim(Buyer, Worker, "Receive")
                || ExternalBox != null && !CargoAssignmentPart.Claim(this, tx, false)) return false;
            Entity parcel = Cargo;
            int now = WorldClock.CurrentTick;
            tx.Do(() => transitioning = true, () => transitioning = false);
            if (!CommercialLotPart.TryRelease(parcel, OrderID, tx)
                || !TradeSystem.CanBeTraded(parcel, Worker, Buyer, "Sell")
                || ExternalBox == null && MerchantStockService.Key(Worker, parcel) != Signature
                || CommercialNeed.Room(Buyer, Purpose, parcel, now, OrderID) < Units
                || !(ExternalBox == null ? CommercialExchange.MoveExact(Worker, Buyer, parcel, tx)
                    : MoveBoxedLot(tx, loading: false) && CargoSpacePart.Close(this, tx))
                || ExternalBox == null && releaseDuty && !WorkerCalendarPart.TryRelease(Worker, DutyID, EmployerID, tx)
                || WorkEscrowPart.Find(Buyer, OrderID) is not { } held
                || !held.TryClose(Cost, Seller, Price, Worker, Wage, tx)) return false;
            tx.BeforeCommit(() => transitioning && Phase == CommercialPhase.InTransit && Cargo == parcel
                && LotID == parcel.ID && BarterDeal.Units(parcel) == Units
                && MerchantStockService.Key(Buyer, parcel) == Signature
                && (ExternalBox == null ? !Worker.GetPart<InventoryPart>().Objects.Contains(parcel)
                    : !ExternalBox.GetPart<ContainerPart>().Contents.Contains(parcel))
                && Buyer?.ID == BuyerID && Seller?.ID == SellerID && Worker?.ID == WorkerID
                && WorkerCalendarPart.Holds(Worker, DutyID, EmployerID)
                && WithinTerms() && CommercialExchange.Beside(Worker, Buyer)
                && CommercialExchange.Willing(Worker, Buyer) && CommercialExchange.Willing(Seller, Buyer)
                && MerchantStockService.CounterAvailable(Buyer) && TradeSystem.AllowsTraderItem(Buyer, parcel, false));
            tx.ApplyAtCommit(() => { ReceivedAt = now; Phase = CommercialPhase.Accepted; transitioning = false; },
                () => { ReceivedAt = -1; Phase = CommercialPhase.InTransit; transitioning = true; });
            ArrivalMealPart.Offer(Buyer, Worker, Purpose, OrderID, tx);
            FreightTrace.Sale(tx, this, CommercialPhase.InTransit);
            return true;
        }

        // Use one physical holder, keeping the marked item distinct even when
        // the destination already contains an otherwise compatible stack.
        bool MoveBoxedLot(InventoryTransaction tx, bool loading)
        {
            var box = ExternalBox.GetPart<ContainerPart>();
            var pack = (loading ? Seller : Buyer)?.GetPart<InventoryPart>();
            var item = Cargo;
            if (box == null || pack == null || item.GetPart<PhysicsPart>()?.InInventory != (loading ? Seller : ExternalBox)
                || loading && !CargoAssignmentPart.Claim(this, tx, true)) return false;
            var debit = loading ? InventoryTransferSnapshot.Capture(pack) : InventoryTransferSnapshot.Capture(box);
            tx.Do(null, debit.Restore);
            if (!debit.Apply(() => loading ? pack.RemoveObject(item) : box.RemoveItem(item))) return false;
            var credit = loading ? InventoryTransferSnapshot.Capture(box, item) : InventoryTransferSnapshot.Capture(pack, item);
            tx.Do(null, credit.Restore);
            if (!credit.Apply(() => loading ? box.AddReservedLot(this) : pack.AddRetrievedObject(item))
                || !credit.ClaimChanges(tx, Worker, "BoxedLot")) return false;
            credit.WatchChangedOwners(tx);
            return true;
        }

        internal static CommercialOrderPart Unspent(Entity owner, Entity item)
        {
            if (owner == null || item == null) return null;
            foreach (var p in owner.Parts)
                if (p is CommercialOrderPart record && record.ParentEntity == owner && record.Cargo == item
                    && record.LotID == item.ID && record.Phase == CommercialPhase.Accepted
                    && record.Purpose == WorkshopQuenchStock.Purpose && record.UsedAt < 0) return record;
            return null;
        }

        internal static bool RequiresForge(Entity item) =>
            Unspent(item?.GetPart<PhysicsPart>()?.InInventory, item) is { } receipt
                && receipt.ForgeUntil > WorldClock.CurrentTick;

        internal bool TryStageUse(int tick, string action, InventoryTransaction tx)
        {
            if (UsedAt >= 0 || tick < ReceivedAt || ForgeUntil > tick && action != "forge") return false;
            tx.Do(() => { UsedAt = tick; ConsumedBy = action; }, () => { UsedAt = -1; ConsumedBy = null; });
            tx.BeforeCommit(() => Phase == CommercialPhase.Accepted && UsedAt == tick && ConsumedBy == action);
            return true;
        }
    }
}
