using System.Linq;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    /// <summary>Slow air drying supplies a local seller independently of
    /// the paid preservation counter. Only one portion fits on the rack.</summary>
    public sealed class LocalDryingPart : Part, IWorldAppointment
    {
        public Entity Worker, Rack;
        public int NextTick, Batches;
        string IWorldAppointment.AppointmentID => "dry." + Rack?.ID;
        int IWorldAppointment.Due => NextTick;
        void IWorldAppointment.Review(int tick)
        {
            NextTick = LocalLabor.Tomorrow(tick);
            if (ParentEntity.GetPart<JourneySchedulePart>()?.StopNewDepartures != true)
                BusinessAction.Try(t => TryDry(tick, t));
        }

        internal bool TryDry(int now, InventoryTransaction tx)
        {
            var pack = Worker?.GetPart<InventoryPart>();
            var raw = pack?.Objects.FirstOrDefault(i => i.BlueprintName == "RawMeat" && LooseStock.IsFree(i)
                && pack.CanConsumeOne(i) && MerchantStockService.Key(Worker, i) != null);
            bool Here() => LocalLabor.Ready(Worker, Rack, now) && CommercialExchange.Beside(Worker, Rack)
                && LocalGatheringClaims.Ground(Rack, Worker.SpatialZone) && LocalLabor.Sound(Rack);
            if (raw == null || pack.Objects.Any(i => i.BlueprintName == "DriedMeat") || !Here()
                || !tx.TryClaimAction(Worker) || !tx.TryClaim(Rack, Worker, "Dry")
                || !LocalLabor.Consume(pack, raw, tx)) return false;
            var ration = LocalLabor.Make(Worker, "DriedMeat", tx);
            if (ration == null) return false;
            int prior = Batches;
            tx.BeforeCommit(() => Here() && Batches == prior && LocalGatheringClaims.Carried(ration, Worker, pack));
            tx.ApplyAtCommit(() => Batches++, () => Batches = prior);
            return true;
        }
    }

    /// <summary>Resell an exact paid delivery. The first receipt closes
    /// only on physical collection, so a canceled booking cannot use it.</summary>
    public sealed class ConsignmentPart : Part, IForwardSource
    {
        public string Incoming, Outgoing;
        string IForwardSource.ExportPurpose => Outgoing;
        Entity IForwardSource.AvailableLot => ForwardStockPart.Unused(ParentEntity, Incoming)?.Cargo;

        internal bool TryRelease(CommercialOrderPart outbound, InventoryTransaction tx)
        {
            var arrival = ForwardStockPart.Unused(ParentEntity, Incoming);
            return arrival != null && arrival.Cargo == outbound.Cargo && arrival.LotID == outbound.LotID
                && arrival.TryStageUse(WorldClock.CurrentTick, outbound.OrderID, tx);
        }
    }
}
