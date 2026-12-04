using System.Linq;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Storylets;

namespace CavesOfOoo.Core
{
    public sealed partial class PlaceSiteObjectPart
    {
        const string BondCommand = "GantrySand:bond";
        const string WithdrawCommand = "GantrySand:withdraw";

        // The normal saved InventoryPart owns the exact sack. The marker distinguishes
        // an actual agreement from other inventory content on a damaged or edited site.
        public string BondedSandId;

        static bool IsBondCommand(string command) => command == BondCommand || command == WithdrawCommand;

        bool OriginalScales(Zone zone, OverworldZoneManager world)
        {
            var owner = ParentEntity;
            if (Place != "Wellmeet" || SiteId != "Scales" || zone?.ZoneID != "Overworld.8.16.0"
                || world?.ActiveZone != zone || !world.CachedZones.TryGetValue(zone.ZoneID, out var current) || current != zone
                || world.SettlementManager != SettlementManager.Current || owner?.BlueprintName != "PanScales"
                || owner.GetPart<PlaceSiteObjectPart>() != this || !WorldResourceActions.Ground(owner, zone)
                || owner.GetPart<DestructiblePart>()?.Gone == true || owner.GetPart<RenderPart>()?.Visible != true
                || owner.GetPart<InstallationMarkerPart>() is not { InstallationId: "wellmeet-pan-scales", Origin: "Generated", RetainZone: true })
                return false;
            foreach (var body in zone.GetReadOnlyEntitiesWithPart<PlaceSiteObjectPart>())
                if (body != owner && body.GetPart<InstallationMarkerPart>()?.InstallationId == "wellmeet-pan-scales") return false;
            return true;
        }

        // Rendering only needs the weight physically present on these pans. Keep
        // the cross-zone authority check on price quotes and transfer actions.
        bool ShowsBondedWeight()
        {
            if (string.IsNullOrEmpty(BondedSandId)) return false;
            var box = ParentEntity?.GetPart<InventoryPart>();
            return box?.Objects.Count == 1 && box.Objects[0]?.ID == BondedSandId
                && box.Objects[0].GetPart<PhysicsPart>()?.InInventory == ParentEntity;
        }

        internal Entity BondedParcel(Zone zone)
        {
            if (string.IsNullOrEmpty(BondedSandId)) return null;
            var world = WorldLocationContext.For(zone);
            if (!OriginalScales(zone, world)) return null;
            var definition = GantrySandTerms.Job;
            string instance = RegionalSituations.InstanceId(definition, world.WorldSeed);
            var parcel = RegionalSituations.CarriedCargo(ParentEntity, definition, instance);
            return parcel?.ID == BondedSandId && WorldResourceActions.Carried(ParentEntity, parcel)
                && RegionalSituations.CarriedCargo(StoryletPart.LocalPlayer, definition, instance) == null
                && RegionalSituations.IsOriginalCargo(world, ParentEntity, parcel, definition, instance) ? parcel : null;
        }

        bool ReachableScales(Entity actor, Zone zone, OverworldZoneManager world)
            => actor != null && actor == StoryletPart.LocalPlayer && OriginalScales(zone, world)
                && RouteWorkMenu.ActorReady(actor, zone) && WorldResourceActions.Nearby(actor, ParentEntity, zone)
                && RouteWorkMenu.Visible(zone.GetEntityCell(ParentEntity));

        Entity OfferedParcel(Entity actor, Zone zone, OverworldZoneManager world)
        {
            if (!string.IsNullOrEmpty(BondedSandId) || !GantrySandTerms.BacksFive(actor)
                || !world.SettlementManager.TryGetExistingSite(zone.ZoneID, SiteId, out var site)
                || site.Stage != RepairStage.Fouled || ParentEntity.GetPart<InventoryPart>()?.Objects.Count > 0)
                return null;
            var request = GantrySandTerms.AcceptedRequest(world, actor);
            return request == null ? null : GantrySandTerms.OriginalCargo(world, actor, request);
        }

        void AddBondRow(Entity actor, Zone zone, InventoryActionList rows)
        {
            if (Place != "Wellmeet" || SiteId != "Scales") return;
            var world = WorldLocationContext.For(zone);
            if (!ReachableScales(actor, zone, world)) return;
            if (BondedParcel(zone) != null)
                rows.AddActionWithHint("WithdrawGantrySand", "withdraw the sealed filter-sand parcel", WithdrawCommand,
                    "Return the same sack to your pack, or set it at your feet if full. Other repairs keep working.", 'w', 21, false, ActionTime.OneAction);
            else if (OfferedParcel(actor, zone, world) != null)
                rows.AddActionWithHint("BondGantrySand", "bond the sealed shipment as a counterweight", BondCommand,
                    "The Exchange accepts the sealed six-pound sack. Leave it on the pans for working market rates, or withdraw it for delivery.", 'b', 21, false, ActionTime.OneAction);
        }

        bool TransferBond(Entity actor, Zone zone, string command, InventoryTransaction tx)
        {
            var world = WorldLocationContext.For(zone);
            if (tx == null || !ReachableScales(actor, zone, world)) return false;
            bool depositing = command == BondCommand;
            var scales = ParentEntity;
            var parcel = depositing ? OfferedParcel(actor, zone, world) : BondedParcel(zone);
            var pack = actor.GetPart<InventoryPart>();
            if (parcel == null || pack == null || !tx.TryClaimAction(actor) || !tx.TryClaim(actor, actor, command)
                || !tx.TryClaim(scales, actor, command) || !tx.TryClaim(parcel, actor, command)) return false;

            var box = scales.GetPart<InventoryPart>();
            if (box == null)
            {
                if (!depositing) return false;
                box = new InventoryPart();
                tx.Do(() => scales.AddPart(box), () => scales.RemovePart(box));
            }

            var origin = zone.GetEntityCell(actor);
            var stand = zone.GetEntityCell(scales);
            var from = depositing ? pack : box;
            var to = depositing ? box : pack;
            var sourceReceipt = InventoryTransferSnapshot.Capture(from, parcel);
            tx.Do(null, sourceReceipt.Restore);
            if (!sourceReceipt.Apply(() => from.RemoveObject(parcel))) return false;

            bool ground = !depositing && pack.MaxWeight >= 0
                && (long)pack.GetCarriedWeight() + InventoryPart.GetItemWeight(parcel) > pack.MaxWeight;
            // A reaction can physically move this exact parcel before the outer
            // command commits. Remove its new membership before the two scoped
            // receipts restore it; otherwise the other pack keeps a stale alias.
            void ClearRedirectedCustody()
            {
                var holder = parcel.GetPart<PhysicsPart>()?.InInventory;
                if (holder != null && holder != from.ParentEntity && (ground || holder != to.ParentEntity))
                    holder.GetPart<InventoryPart>()?.RemoveObject(parcel);
                var actualZone = parcel.SpatialZone;
                if (actualZone != null && (!ground || actualZone != zone)) actualZone.RemoveEntity(parcel);
            }

            if (ground)
            {
                tx.Do(null, () =>
                {
                    ClearRedirectedCustody();
                    if (zone.GetEntityCell(parcel) != null) zone.RemoveEntity(parcel);
                });
                if (!zone.AddEntity(parcel, origin.X, origin.Y)) return false;
            }
            else
            {
                var destinationReceipt = InventoryTransferSnapshot.Capture(to, parcel);
                tx.Do(null, () =>
                {
                    ClearRedirectedCustody();
                    destinationReceipt.Restore();
                });
                if (!destinationReceipt.Apply(() => to.AddRetrievedObject(parcel))) return false;
                destinationReceipt.WatchChangedOwners(tx);
            }

            var previous = BondedSandId;
            var job = GantrySandTerms.Job;
            string instance = RegionalSituations.InstanceId(job, world.WorldSeed);
            tx.BeforeCommit(() => ReachableScales(actor, zone, world) && zone.GetEntityCell(actor) == origin
                && zone.GetEntityCell(scales) == stand && scales.GetPart<InventoryPart>() == box
                && BondedSandId == previous && !from.Objects.Contains(parcel)
                && (!depositing || GantrySandTerms.BacksFive(actor) && GantrySandTerms.AcceptedRequest(world, actor) is { } request
                    && GantrySandTerms.OriginalCargo(world, scales, request) == parcel && Site.Stage == RepairStage.Fouled)
                && (depositing || RegionalSituations.IsOriginalCargo(world, actor, parcel, job, instance)
                    && (ground ? WorldResourceActions.Ground(parcel, zone) && zone.GetEntityCell(parcel) == origin
                        : WorldResourceActions.Carried(actor, parcel))));
            tx.ApplyAtCommit(() => BondedSandId = depositing ? parcel.ID : null, () => BondedSandId = previous);
            tx.AfterCommit(() => MessageLog.Add(depositing
                ? "You set the sealed shipment on the pans. The Exchange stands by its weight. The market uses the working scales."
                : ground ? "You lift the sealed shipment from the scales and lower it at your feet. The bond ends."
                    : "You lift the same sealed shipment from the scales and stow it. The bond ends."));
            return true;
        }
    }
}
