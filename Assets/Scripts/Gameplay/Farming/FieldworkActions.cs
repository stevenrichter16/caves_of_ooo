using System;
using CavesOfOoo.Core.Inventory;
namespace CavesOfOoo.Core
{
    internal static class FieldworkActions
    {
        internal const string TillCommand = "TillSoil";
        internal const int TillReach = 1;

        // A standing fixture occupies the soil even when you can walk through it.
        // A dropped kit (including a packed hearth) is just a loose item.
        internal static bool CoversSoil(Entity owner) =>
            owner.GetPart<InstallablePart>()?.State == InstallablePart.Installed
            || (PlacementCheck.ReservesGround(owner) && owner.GetPart<PhysicsPart>()?.Takeable == false);

        internal static bool SoilCovered(Cell cell)
        {
            foreach (var owner in cell.Occupants)
                if (CoversSoil(owner)) return true;
            return false;
        }

        internal static bool CanUseHoe(Entity actor, Entity tool, Zone zone) =>
            WorldResourceActions.ActorCurrent(actor, zone)
            && actor.GetPart<StatusEffectsPart>()?.IsActionBlocked() != true
            && WorldResourceActions.Carried(actor, tool, single: false)
            && tool.GetPart<HoePart>()?.ParentEntity == tool
            && !tool.HasEffect<BrokenEffect>() && !RepairablePart.BlocksFunction(tool);

        internal static Entity FindHoe(Entity actor, Zone zone)
        {
            var pack = actor?.GetPart<InventoryPart>();
            if (pack != null)
                foreach (var item in pack.Objects)
                    if (item?.HasPart<HoePart>() == true && CanUseHoe(actor, item, zone)) return item;
            return null;
        }

        internal static Entity TillableSoil(Entity actor, Zone zone, Cell cell)
        {
            if (!WorldResourceActions.ActorCurrent(actor, zone) || cell == null || cell.ParentZone != zone
                || zone.GetCell(cell.X, cell.Y) != cell || !cell.IsVisible || !cell.Explored
                || cell.BlocksMovement(actor) || BarrenGroundRules.IsBarren(cell))
                return null;
            var origin = zone.GetEntityCell(actor);
            if (Math.Max(Math.Abs(cell.X - origin.X), Math.Abs(cell.Y - origin.Y)) > TillReach) return null;

            Entity soil = null;
            foreach (var occupant in cell.Occupants)
            {
                if (occupant == actor || occupant.HasTag(WorldInteractionSystem.WorldMetadataTag)) continue;
                if (soil != null || !occupant.HasTag("Terrain") || !occupant.HasTag("Plantable")
                    || occupant.HasPart<CultivatedSoilPart>() || occupant.HasPart<CropPart>()
                    || occupant.HasPart<LiquidPoolPart>() || occupant.HasTag("Item") || occupant.HasTag("Creature")
                    || occupant.GetPart<PhysicsPart>() is not { Takeable: false, Solid: false }
                    || !WorldResourceActions.Ground(occupant, zone) || zone.GetEntityCell(occupant) != cell)
                    return null;
                soil = occupant;
            }
            return soil;
        }

        internal static bool Till(Entity actor, Entity tool, Zone zone, Cell cell)
        {
            if (!CanUseHoe(actor, tool, zone) || TillableSoil(actor, zone, cell) is not { } soil) return false;
            var tx = new InventoryTransaction();
            try
            {
                if (!tx.TryClaimAction(actor) || !tx.TryClaim(tool, actor, TillCommand) || !tx.TryClaim(soil, actor, TillCommand)
                    || !CanUseHoe(actor, tool, zone) || TillableSoil(actor, zone, cell) != soil)
                    return false;
                var bed = new CultivatedSoilPart();
                tx.Do(() => soil.AddPart(bed), () => soil.RemovePart(bed));
                tx.AfterCommit(() =>
                {
                    RoadWearPart.EraseGrass(cell);
                    ZoneRenderHooks.MarkCellDirty(cell, "SoilTilled");
                    MessageLog.Add("You till the soil. It is ready for seed.");
                });
                tx.AfterCommit(() => EntityVisualHooks.EmitTool(actor, zone, cell, ToolGesture.Till));
                tx.Commit();
                return true;
            }
            finally { tx.Rollback(); }
        }

        internal static bool CanClear(Entity actor, CropPart crop, Zone zone) => crop != null && crop.ParentEntity?.GetPart<CropPart>() == crop
            && WorldResourceActions.Nearby(actor, crop.ParentEntity, zone) && CropTime.IsCurrentOwner(crop, zone)
            && crop.GrowthStage >= 0 && crop.GrowthStage < 2 && CultivatedSoilPart.IsCultivated(zone, zone.GetEntityCell(crop.ParentEntity));
        internal static bool Clear(Entity actor, CropPart crop, Zone zone, InventoryTransaction tx)
        {
            if (!CanClear(actor, crop, zone) || !CropTime.Reconcile(crop, zone, WorldClock.CurrentTick) || !CanClear(actor, crop, zone)) return WorldResourceActions.Reject(actor, crop?.ParentEntity, "ClearCrop", "invalid_or_changed_young_crop");
            bool own = tx == null; tx ??= new InventoryTransaction();
            try
            {
                var owner = crop.ParentEntity; var cell = zone.GetEntityCell(owner); int index = cell.Objects.IndexOf(owner);
                if (!tx.TryClaim(actor, actor, "ClearCrop") || !tx.TryClaim(owner, actor, "ClearCrop")) return false;
                var gathering = LocalGatheringClaims.CaptureHarvest(actor, owner, zone); bool removed = false;
                tx.Do(null, () =>
                {
                    if (removed && owner.SpatialZone == null && zone.AddEntity(owner, cell.X, cell.Y, cell.Level))
                    { cell.Objects.Remove(owner); cell.Objects.Insert(Math.Min(index, cell.Objects.Count), owner); }
                    ZoneRenderHooks.MarkCellDirty(cell, "CropClearRollback");
                });
                if (!zone.RemoveEntity(owner)) return false; removed = true;
                tx.AfterCommit(() =>
                {
                    if (gathering != null && !gathering.Allowed) gathering.Claim.RecordBreach(actor, zone, cell, "clear");
                    ZoneRenderHooks.MarkCellDirty(cell, "CropCleared"); MessageLog.Add("You clear the young crop. No seed or produce is recovered.");
                });
                if (own) tx.Commit(); return true;
            }
            finally { if (own) tx.Rollback(); }
        }
        internal static bool CanPrepare(Entity actor, FieldHarvestPart row, Zone zone)
        {
            var owner = row?.ParentEntity;
            if (owner == null || zone == null) return false;
            var cell = zone.GetEntityCell(owner);
            return row?.Harvested == true && owner.GetPart<FieldHarvestPart>() == row && WorldResourceActions.Nearby(actor, owner, zone)
                && owner.HasTag("Terrain") && !owner.HasTag("Solid") && !owner.HasTag("Creature") && !owner.HasTag("Item")
                && !owner.GetPart<PhysicsPart>().Takeable && !owner.GetPart<PhysicsPart>().Solid && !owner.HasPart<CultivatedSoilPart>()
                && !BarrenGroundRules.IsBarren(cell) && !cell.HasObjectWithPart<LiquidPoolPart>() && !cell.HasObjectWithPart<CropPart>() && cell.IsPassable();
        }
        internal static bool Prepare(Entity actor, FieldHarvestPart row, Zone zone, InventoryTransaction tx)
        {
            if (!CanPrepare(actor, row, zone)) return WorldResourceActions.Reject(actor, row?.ParentEntity, "PrepareFieldBed", "invalid_or_unavailable_stubble"); bool own = tx == null; tx ??= new InventoryTransaction();
            try
            {
                var owner = row.ParentEntity;
                if (!tx.TryClaim(actor, actor, "PrepareFieldBed") || !tx.TryClaim(owner, actor, "PrepareFieldBed")) return false;
                var soil = new CultivatedSoilPart(); bool tagged = owner.HasTag("Plantable");
                tx.Do(null, () => { owner.RemovePart(soil); if (!tagged) owner.Tags.Remove("Plantable"); });
                if (!tagged) owner.SetTag("Plantable"); owner.AddPart(soil);
                tx.AfterCommit(() => { ZoneRenderHooks.MarkCellDirty(zone.GetEntityCell(owner), "FieldPrepared"); MessageLog.Add("You prepare the cut stubble for planting. Its grain is already spent."); });
                if (own) tx.Commit(); return true;
            }
            finally { if (own) tx.Rollback(); }
        }
    }

    public sealed class HoePart : Part, IDescribeUse
    {
        public override string Name => "Hoe";
        internal const string AimCommand = "AimHoe";
        public ReaderScope Scope => ReaderScope.Both;
        public int Order => 40;

        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID != "GetInventoryActions") return true;
            var actor = e.GetParameter<Entity>("Actor");
            if (FieldworkActions.CanUseHoe(actor, ParentEntity, PreparationActions.ZoneFor(e, actor)))
                e.GetParameter<InventoryActionList>("Actions")?.AddActionWithHint("TillSoil", "Till soil…", AimCommand,
                    "Choose a patch of ground. The cursor stays open after tilling.", '\0', 20, false, ActionTime.Free);
            return true;
        }

        public void DescribeUse(DescribeContext context, UseGuide guide)
        {
            guide.How.Add("Carry the hoe and choose Till soil in the C menu on nearby grass.");
            guide.How.Add("Use the hoe from your pack to till several tiles. Aim with the mouse or direction keys and press Enter to till.");
        }
    }
}
