using System;
using CavesOfOoo.Core.Inventory;
namespace CavesOfOoo.Core
{
    internal static class CultivationPreparationService
    {
        internal static void AddActions(Entity actor, CropPart crop, Zone zone, InventoryActionList actions)
        {
            if (actions == null || !Current(actor, crop, zone)) return;
            var owner = crop.ParentEntity; var cell = zone.GetEntityCell(owner);
            if (FreshCrop(crop)) foreach (var item in actor.GetPart<InventoryPart>().Objects)
                if (item.BlueprintName == "InertSludge" && PreparationActions.Carried(actor, item))
                    actions.AddActionWithHint("CompostCrop" + item.ID, "compost (1 sludge, once)", "CompostCrop|" + PreparationActions.Escaped(item),
                        $"From seed to ripe in {2L * CompostedLength(crop.TicksPerStage)} moist rounds instead of {2L * crop.TicksPerStage}. You still need water.", '\0', 17);
            if (crop.GrowthStage == 2 && crop.SeedYieldCount > 0 && !string.IsNullOrEmpty(crop.SeedYieldBlueprint))
            {
                bool claimed = LocalGatheringClaims.WarningFor(actor, owner, zone) != null;
                actions.AddActionWithHint("HarvestCropSeeds", "harvest: 3x seeds, no produce" + CropPart.ReserveLabel(claimed), "HarvestCropSeeds",
                    "Cut the plant for triple seed on this tile. No produce." + CropPart.ReserveHint(claimed), '\0', 16);
            }
            if (crop.GrowthStage < 0 || crop.GrowthStage >= 2) return;
            var at = zone.GetEntityCell(actor);
            for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++)
            {
                var destination = zone.GetCell(cell.X + dx, cell.Y + dy);
                if (!CanTransplant(actor, crop, zone, destination)) continue;
                // Search around the crop, but describe the bed from the traveler, as planting does.
                string where = destination == at ? "underfoot"
                    : SoundingRodPart.Bearing(destination.X - at.X, destination.Y - at.Y) + " of you";
                actions.AddActionWithHint("TransplantCrop" + destination.X + "," + destination.Y,
                    "move to the bed " + where, "TransplantCrop|" + destination.X + "|" + destination.Y,
                    "The crop keeps its growth and moisture when moved.", '\0', 15);
            }
        }
        internal static bool Handle(GameEvent e, CropPart crop)
        {
            string command = e.GetStringParameter("Command");
            if (command == null || !(command == "HarvestCropSeeds" || command.StartsWith("CompostCrop|", StringComparison.Ordinal) || command.StartsWith("TransplantCrop|", StringComparison.Ordinal))) return false;
            var actor = e.GetParameter<Entity>("Actor"); var zone = PreparationActions.ZoneFor(e, actor); var tx = e.GetParameter<InventoryTransaction>("InventoryTransaction");
            if (e.GetParameter<bool>("PreparationAttempted")) return false; e.SetParameter("PreparationAttempted", true);
            if (tx == null || !Current(actor, crop, zone) || actor.GetPart<StatusEffectsPart>()?.IsActionBlocked() == true
                || !CropTime.Reconcile(crop, zone, WorldClock.CurrentTick) || !Current(actor, crop, zone))
                return PreparationActions.Reject(actor, crop.ParentEntity, command, "crop_unavailable");
            if (command == "HarvestCropSeeds") return CropYieldService.TryRelease(crop, zone, actor, tx, seedsOnly: true);
            if (command.StartsWith("CompostCrop|", StringComparison.Ordinal))
                return Compost(actor, crop, zone, WorldResourceActions.ExactCarried(actor, command.Substring(12)), tx, command);
            var parts = command.Split('|');
            return parts.Length == 3 && int.TryParse(parts[1], out int x) && int.TryParse(parts[2], out int y)
                ? Transplant(actor, crop, zone, zone.GetCell(x, y), tx, command)
                : PreparationActions.Reject(actor, crop.ParentEntity, command, "invalid_destination");
        }
        static bool Current(Entity actor, CropPart crop, Zone zone) => crop?.ParentEntity != null && PreparationActions.CurrentActor(actor, zone)
            && CropTime.IsCurrentOwner(crop, zone) && crop.HarvestAtMaturity && WorldResourceActions.Nearby(actor, crop.ParentEntity, zone)
            && zone.GetEntityCell(crop.ParentEntity).IsVisible && crop.ParentEntity.GetPart<RenderPart>()?.Visible == true
            && CultivatedSoilPart.IsCultivated(zone, zone.GetEntityCell(crop.ParentEntity));
        // The simulation rounds each of the two stages up separately.
        static int CompostedLength(int rounds) => (int)(((long)rounds * 3 + 3) / 4);
        static bool FreshCrop(CropPart crop) => !crop.Composted && crop.GrowthStage == 0 && crop.TicksInStage == 0
            && crop.GrowthWetTickRemainder == 0 && crop.TicksPerStage > 3;
        static bool Compost(Entity actor, CropPart crop, Zone zone, Entity sludge, InventoryTransaction tx, string command)
        {
            if (!FreshCrop(crop) || sludge?.BlueprintName != "InertSludge" || !PreparationActions.Begin(actor, sludge, zone, tx, command)
                || !tx.TryClaim(crop.ParentEntity, actor, command)) return PreparationActions.Reject(actor, crop.ParentEntity, command, "fresh_crop_or_sludge_required");
            int before = crop.TicksPerStage; bool composted = crop.Composted; var pack = actor.GetPart<InventoryPart>();
            var receipt = InventoryTransferSnapshot.Capture(pack); bool restored = false;
            Action restore = () => { if (!restored) { restored = true; crop.TicksPerStage = before; crop.Composted = composted; receipt.Restore(); } }; tx.Do(null, restore);
            if (!receipt.Apply(() => { if (!pack.TryConsumeOne(sludge)) return false; crop.TicksPerStage = CompostedLength(before); crop.Composted = true; return true; })
                || !receipt.ClaimChanges(tx, actor, command)) { restore(); return PreparationActions.Reject(actor, crop.ParentEntity, command, "compost_transfer"); }
            PreparationActions.Complete(tx, actor, crop.ParentEntity, command, "You work inert sludge around the fresh crop. It still needs water."); return true;
        }
        static bool Claimed(Zone zone, Cell cell)
        {
            foreach (var owner in zone.GetReadOnlyEntities())
                if (owner.GetPart<LocalGatheringClaimPart>() is LocalGatheringClaimPart claim && claim.Bound(zone) && claim.OwnsBed(zone, cell)) return true;
            return false;
        }
        static bool CanTransplant(Entity actor, CropPart crop, Zone zone, Cell destination)
        {
            if (!Current(actor, crop, zone) || crop.GrowthStage < 0 || crop.GrowthStage >= 2 || destination == null || destination.ParentZone != zone
                || !destination.IsVisible || !destination.Explored || !CultivatedSoilPart.IsCultivated(zone, destination)
                || destination.HasObjectWithPart<CropPart>() || !destination.IsPassable()
                || FieldworkActions.SoilCovered(destination)) return false;
            var from = zone.GetEntityCell(crop.ParentEntity); var at = zone.GetEntityCell(actor);
            return destination != from && Math.Abs(destination.X - at.X) <= 1 && Math.Abs(destination.Y - at.Y) <= 1
                && Math.Abs(destination.X - from.X) <= 1 && Math.Abs(destination.Y - from.Y) <= 1
                && !Claimed(zone, from) && !Claimed(zone, destination);
        }
        static bool Transplant(Entity actor, CropPart crop, Zone zone, Cell destination, InventoryTransaction tx, string command)
        {
            if (!CanTransplant(actor, crop, zone, destination) || !tx.TryClaim(actor, actor, command) || !tx.TryClaim(crop.ParentEntity, actor, command))
                return PreparationActions.Reject(actor, crop.ParentEntity, command, "empty_nearby_unclaimed_bed_required");
            var owner = crop.ParentEntity; var from = zone.GetEntityCell(owner); int index = from.Objects.IndexOf(owner); bool moved = false;
            Action restore = () =>
            {
                if (!moved) return; moved = false;
                if (owner.SpatialZone == zone) zone.RemoveEntity(owner);
                if (owner.SpatialZone == null && zone.AddEntity(owner, from.X, from.Y))
                { from.Objects.Remove(owner); from.Objects.Insert(Math.Min(index, from.Objects.Count), owner); }
                ZoneRenderHooks.MarkCellDirty(from, "TransplantRollback"); ZoneRenderHooks.MarkCellDirty(destination, "TransplantRollback");
            };
            tx.Do(null, restore);
            if (!zone.RemoveEntity(owner)) return PreparationActions.Reject(actor, owner, command, "source_changed"); moved = true;
            if (!zone.AddEntity(owner, destination.X, destination.Y)) { restore(); return PreparationActions.Reject(actor, owner, command, "destination_changed"); }
            // Only the receiving bed must be clear. Older saves can have a
            // young crop under a fixture, and it must still be possible to move it out.
            tx.BeforeCommit(() => zone.GetEntityCell(owner) != destination || !FieldworkActions.SoilCovered(destination));
            tx.AfterCommit(() => { ZoneRenderHooks.MarkCellDirty(from, "CropTransplanted"); ZoneRenderHooks.MarkCellDirty(destination, "CropTransplanted"); });
            PreparationActions.Complete(tx, actor, owner, command, "You transplant the young crop with its growth and moisture intact."); return true;
        }
    }
}
