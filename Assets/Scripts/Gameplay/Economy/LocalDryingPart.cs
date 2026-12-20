using System.Linq;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    /// <summary>The hung portion remains a real, individually owned item.
    /// A replacement must start its own drying interval.</summary>
    public sealed class DryingRackPart : Part, IDescribeState
    {
        public string LotID;
        public int ReadyAt;
        public bool Loaded => LotID != null && ParentEntity?.GetPart<InventoryPart>() is { Objects: { Count: 1 } } pack
            && pack.Objects[0].ID == LotID && pack.Objects[0].BlueprintName == "RawMeat"
            && pack.Objects[0].GetPart<PhysicsPart>()?.InInventory == ParentEntity;
        public ReaderScope Scope => ReaderScope.Both;
        public int Order => 48;
        public string DescribeState(DescribeContext context) => context.Owner != ParentEntity ? null :
            !Loaded ? ParentEntity.GetPart<InventoryPart>()?.Objects.Count > 0
                ? "Something is occupying the rack." : "The drying rack is empty."
                : WorldClock.CurrentTick >= ReadyAt
                ? "One portion is ready for the curer." : "A strip of meat hangs from the rack.";
    }

    /// <summary>Slow air drying supplies a local seller independently of
    /// the paid preservation counter. Only one portion fits on the rack.</summary>
    public sealed class LocalDryingPart : Part, IWorldAppointment
    {
        public Entity Worker, Rack;
        public int DryingTicks; // Zero only on older saves without rack storage.
        public int NextTick, Batches, FinishTick;
        string IWorldAppointment.AppointmentID => "dry." + Rack?.ID;
        int IWorldAppointment.Due => FinishTick > 0 ? FinishTick : NextTick;

        void IWorldAppointment.Review(int tick)
        {
            FinishTick = 0;
            if (tick >= NextTick) NextTick = LocalLabor.Tomorrow(tick);
            if (ParentEntity.GetPart<JourneySchedulePart>()?.StopNewDepartures == true) return;
            if (Rack?.GetPart<DryingRackPart>() is { } rack)
            {
                if (BusinessAction.Try(t => WorkRack(rack, tick, t)) && rack.ReadyAt > tick)
                    FinishTick = rack.ReadyAt;
            }
            else if (DryingTicks == 0) BusinessAction.Try(t => TryDry(tick, t));
        }

        bool WorkRack(DryingRackPart rack, int now, InventoryTransaction tx)
        {
            var pack = Worker?.GetPart<InventoryPart>();
            var storage = Rack.GetPart<InventoryPart>();
            var previous = (rack.LotID, rack.ReadyAt, Batches);
            bool Here() => rack == Rack.GetPart<DryingRackPart>() && (rack.LotID, rack.ReadyAt, Batches) == previous
                && LocalLabor.Ready(Worker, Rack, now) && CommercialExchange.Beside(Worker, Rack)
                && LocalGatheringClaims.Ground(Rack, Worker.SpatialZone) && LocalLabor.Sound(Rack)
                && Worker.GetPart<InventoryPart>() == pack && Rack.GetPart<InventoryPart>() == storage
                && rack.ParentEntity == Rack;
            if (pack == null || storage == null || DryingTicks < 1 || !Here()
                || pack.Objects.Any(i => i.BlueprintName == "DriedMeat") || !tx.TryClaimAction(Worker)
                || !tx.TryClaim(Rack, Worker, "Dry")) return false;
            void Record(string id, int ready, int count, string action)
            {
                tx.ApplyAtCommit(() => (rack.LotID, rack.ReadyAt, Batches) = (id, ready, count),
                    () => (rack.LotID, rack.ReadyAt, Batches) = previous);
                tx.AfterCommit(() =>
                {
                    ZoneRenderHooks.MarkCellDirty(Rack.SpatialZone?.GetEntityCell(Rack), "Drying");
                    if (MessageLog.CanObserve(Worker) && MessageLog.CanObserve(Rack))
                        MessageLog.Add($"The {Worker.GetDisplayName()} {action}.");
                });
            }
            bool Raw(Entity i) => i.BlueprintName == "RawMeat" && BarterDeal.Units(i) == 1 && LooseStock.IsFree(i);
            if (storage.Objects.Count == 0)
            {
                var raw = pack.Objects.FirstOrDefault(i => Raw(i) && pack.CanConsumeOne(i) && MerchantStockService.Key(Worker, i) != null);
                if (raw == null || now > int.MaxValue - DryingTicks || !CommercialExchange.MoveExact(Worker, Rack, raw, tx)) return false;
                tx.BeforeCommit(() => Here() && storage.Objects.Count == 1 && Raw(raw) && LocalLabor.Fits(storage)
                    && LocalGatheringClaims.Carried(raw, Rack, storage));
                Record(raw.ID, now + DryingTicks, Batches, "hangs the rabbit meat on the drying rack");
                return true;
            }
            var hanging = storage.Objects[0];
            if (storage.Objects.Count != 1 || !Raw(hanging) || rack.LotID != hanging.ID || now < rack.ReadyAt
                || !LocalGatheringClaims.Carried(hanging, Rack, storage) || !LocalLabor.Consume(storage, hanging, tx)) return false;
            var ration = LocalLabor.Make(Worker, "DriedMeat", tx);
            if (ration == null) return false;
            tx.BeforeCommit(() => storage.Objects.Count == 0 && Here() && LocalLabor.Fits(pack)
                && LocalGatheringClaims.Carried(ration, Worker, pack));
            Record(null, 0, Batches + 1, "takes a portion of dried meat off the rack");
            return true;
        }

        internal bool TryDry(int now, InventoryTransaction tx)
        {
            if (DryingTicks != 0 || Rack?.HasPart<DryingRackPart>() == true) return false;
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
