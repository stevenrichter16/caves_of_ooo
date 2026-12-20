using System.Linq;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    /// <summary>Reserves one exact physical item or stack. No references to a
    /// remote zone. Only an order with matching identity may release the mark.</summary>
    public sealed class CommercialLotPart : Part
    {
        public string OrderID;
        // Permission for ordinary pickup and drop begins with actual dispatch.
        // Trading, splitting and consumption still require release of the mark.
        public bool MayChangeHands;
        internal static bool Movable(Entity item) => item?.GetPart<CommercialLotPart>() is { MayChangeHands: true } mark
            && mark.ParentEntity == item && !string.IsNullOrEmpty(mark.OrderID) && !item.HasPart<LocalPorterReservationPart>();
        public override bool HandleEvent(GameEvent e) => e.ID != "CanBeTraded";

        internal static bool Held(Entity item) => item != null &&
            (item.HasPart<CommercialLotPart>() || CommercialOrderPart.RequiresForge(item));

        internal static bool Boxed(Entity holder, Entity item, CommercialLotPart mark)
        {
            if (mark == null || mark.ParentEntity != item || holder?.HasPart<CargoLeasePart>() != true
                || holder.GetPart<ContainerPart>()?.Contents is not { } items || !items.Contains(item)
                || items.Count(entry => entry?.ID == item.ID) != 1) return false;
            foreach (var part in holder.Parts)
                if (part is CargoSpacePart space && space.OrderID == mark.OrderID
                    && FreightStopsPart.Order(space.Buyer, space.OrderID) is { } order
                    && order.ExternalBox == holder && order.Cargo == item && CargoSpacePart.Find(order) == space)
                    return true;
            return false;
        }

        internal static bool Matches(Entity holder, Entity item, string key, string allocation, int units)
        {
            var mark = item?.GetPart<CommercialLotPart>();
            return mark != null && mark.ParentEntity == item && mark.OrderID == allocation
                && (holder?.GetPart<InventoryPart>() is { } pack && pack.Objects.Contains(item)
                    && pack.Objects.Count(other => other?.ID == item.ID) == 1 || Boxed(holder, item, mark))
                && key != null && BarterDeal.Units(item) == units
                && MerchantStockService.LotKey(holder, item, mark) == key;
        }

        internal static bool TryIsolate(Entity owner, Entity source, string key, string allocation,
            int units, InventoryTransaction tx, out Entity cargo)
        {
            cargo = null;
            if (source == null || string.IsNullOrEmpty(allocation) || units < 1 || key == null
                || MerchantStockService.Key(owner, source) != key
                || !tx.TryClaim(source, owner, "ReserveGoods")) return false;
            var pack = owner.GetPart<InventoryPart>();
            Entity target = source;
            int before = BarterDeal.Units(source);
            if (units > before) return false;
            if (units < before)
            {
                var stack = source.GetPart<StackerPart>();
                if (stack == null || !stack.CanSplit()) return false;
                var split = InventoryTransferSnapshot.Capture(pack);
                tx.Do(null, split.Restore);
                if (!split.Apply(() => (target = stack.SplitStack(units)) != null)
                    || target == source || stack.StackCount != before - units
                    || !StackPayloadIdentity.Same(source, target)
                    || !tx.TryClaim(target, owner, "ReserveGoods")) return false;
                var add = InventoryTransferSnapshot.Capture(pack, target);
                tx.Do(null, add.Restore);
                if (!add.Apply(() => pack.AddRetrievedObject(target))
                    || MerchantStockService.Key(owner, target) != key) return false;
            }

            var mark = new CommercialLotPart { OrderID = allocation };
            tx.Do(() => target.AddPart(mark), () => target.RemovePart(mark));
            cargo = target;
            return Matches(owner, target, key, allocation, units);
        }

        internal static bool TryRelease(Entity lot, string allocation, InventoryTransaction tx)
        {
            var mark = lot?.GetPart<CommercialLotPart>();
            if (mark == null || mark.ParentEntity != lot || mark.OrderID != allocation
                || !tx.TryClaim(lot, lot.GetPart<PhysicsPart>()?.InInventory, "ReleaseGoods")) return false;
            tx.Do(() => lot.RemovePart(mark), () => lot.AddPart(mark));
            return !Held(lot);
        }
    }
}
