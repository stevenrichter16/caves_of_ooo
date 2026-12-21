using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    public sealed partial class FreightStopsPart : IJourneyCustody
    {
        internal CommercialOrderPart Load => Stage == FreightStopStage.Outbound ? Outward
            : Stage == FreightStopStage.Returning ? Return : null;

        bool IJourneyCustody.Interrupted(JourneyPart trip)
        {
            if (Stage != FreightStopStage.Outbound && Stage != FreightStopStage.Returning) return false;
            var order = Load;
            if (order == null || order.Worker != ParentEntity || trip.WorkID != order.DutyID
                || order.Phase != CommercialPhase.InTransit || order.Cargo == null) return true;
            // A cheap presence check every step. Receipt and recovery run the
            // full, more expensive check of condition, signature and payment.
            var holder = order.ExternalBox ?? ParentEntity;
            var item = order.Cargo;
            return item.ID != order.LotID || item.GetPart<CommercialLotPart>()?.OrderID != order.OrderID
                || item.GetPart<PhysicsPart>()?.InInventory != holder || item.SpatialZone != null
                || BarterDeal.Units(item) != order.Units
                || (order.ExternalBox == null ? holder.GetPart<InventoryPart>()?.Objects.Contains(item) != true
                    : holder.GetPart<ContainerPart>()?.Contents.Contains(item) != true);
        }

        bool IJourneyCustody.TryRecover(JourneyPart trip, InventoryTransaction tx)
        {
            var order = Load;
            return trip.WorkID == DutyID && trip.ParentEntity == ParentEntity && order != null
                && order.DutyID == DutyID && order.Worker == ParentEntity && order.ExternalBox == null
                && order.LooseBeside(ParentEntity)
                && order.TryRecover(ParentEntity, order.Buyer, tx, trip.WorkID, trip.OwnerID);
        }
    }
}
