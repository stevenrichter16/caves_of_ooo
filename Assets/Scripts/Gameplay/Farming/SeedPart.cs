using System;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Data;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// A plantable seed item. Declares a "Plant" inventory action
    /// (TonicPart's exact GetInventoryActions/InventoryAction event
    /// shape — zero InventoryUI changes needed; unknown commands route
    /// through PerformInventoryActionCommand's default path). Planting
    /// spawns <see cref="CropBlueprint"/> into the actor's current cell
    /// when the cell has exposed Plantable terrain and no existing crop, then
    /// consumes one seed (StackerPart-aware).
    /// See <c>Docs/CROPS-WATERING-GRIMOIRE.md §2.2</c>.
    /// </summary>
    public class SeedPart : Part, IInventoryActionReceiptOwner
    {
        public override string Name => "Seed";
        const string AdjacentPrefix = "PlantSeedAt|";

        /// <summary>
        /// Global factory — set once by GameBootstrap, read at plant
        /// time. Mirrors the CorpsePart.Factory /
        /// MaterialReactionResolver.Factory convention. Tests that leave
        /// this null hit the graceful `no_factory` reject path.
        /// </summary>
        public static EntityFactory Factory;

        /// <summary>Crop blueprint spawned on planting. Blueprint param.</summary>
        public string CropBlueprint = "";

        /// <summary>Opt-in seeds require an existing saved CultivatedSoil
        /// marker. Legacy seeds retain the ordinary Plantable-ground rule.</summary>
        public bool RequireCultivatedSoil;

        // Planting records just the seed and the new crop. A refusal must
        // not undo independent damage or other inventory changes.
        public bool OwnsInventoryReceipt(string command) => ParentEntity?.GetPart<SeedPart>() == this
            && (command == "PlantSeed" || command?.StartsWith(AdjacentPrefix, StringComparison.Ordinal) == true);

        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID == "GetInventoryActions")
            {
                // The world-action menu fires this same event on
                // zone-resident items (WorldInteractionSystem.GatherActions),
                // so a seed lying on the ground would otherwise offer a
                // dead "Plant" row. Planting is defined only for a
                // carried seed — DoPlant's not_carried gate is the
                // enforcement; this keeps the row out of the menu.
                var actions = e.GetParameter<InventoryActionList>("Actions");
                if (actions != null && IsCarried(e.GetParameter<Entity>("Actor")))
                {
                    var actor = e.GetParameter<Entity>("Actor") ?? ParentEntity.GetPart<PhysicsPart>()?.InInventory;
                    var zone = e.GetParameter<Zone>("Zone") ?? actor?.SpatialZone;
                    var standing = WorldResourceActions.ActorCurrent(actor, zone) ? zone.GetEntityCell(actor) : null;
                    var (code, reason) = GroundRefusal(zone, standing, false);
                    if (reason != null)
                    {
                        var blocked = actions.AddDisabled("Plant", "plant here", code, reason, 'p', 20);
                        // Explain a blocked spot once, even with many seed types.
                        if ((code == "flooded" || code == "covered") && RouteWorkMenu.Visible(standing))
                            blocked.AtCell(standing.X, standing.Y).Shared = true;
                    }
                    else
                        actions.AddActionWithHint("Plant", "plant here", "PlantSeed",
                            "Plant one seed where you're standing.", 'p', 20, false, ActionTime.Free)
                            .AtCell(standing.X, standing.Y).InGroup(ToolGroups.Plant);

                    // An adjacent bed is a different, one-turn action. The player
                    // sees a direction while the command still targets that cell.
                    if (standing == null) return true;
                    for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++)
                    {
                        if (dx == 0 && dy == 0) continue;
                        var bed = zone.GetCell(standing.X + dx, standing.Y + dy, standing.Level);
                        if (!CanPlantAt(zone, bed, true)) continue;
                        string bearing = SoundingRodPart.Bearing(dx, dy);
                        actions.AddActionWithHint("PlantAdjacent", "plant in the bed to the " + bearing,
                            AdjacentPrefix + Uri.EscapeDataString(zone.ZoneID) + "|" + bed.X + "|" + bed.Y,
                            "Plant one seed in this prepared bed.", '\0', 19, false, ActionTime.OneAction)
                            .AtCell(bed.X, bed.Y).InGroup(ToolGroups.Plant);
                    }
                }
                return true;
            }

            if (e.ID == "InventoryAction")
            {
                string command = e.GetStringParameter("Command");
                if (command != "PlantSeed" && command?.StartsWith(AdjacentPrefix, StringComparison.Ordinal) != true) return true;

                var actor = e.GetParameter<Entity>("Actor");
                if (actor == null) return true;

                if (!DoPlant(actor, e)) return true;
                e.Handled = true;
                return false;
            }

            return true;
        }

        /// <summary>A visible bed beside the actor that only standing water spoils, and a seed
        /// in the pack: say so once instead of showing nothing (Docs/SYSTEMIC-DEPTH.md §S21).</summary>
        internal static void AddFloodedRefusal(System.Collections.Generic.List<InventoryAction> rows, Cell cell, Entity actor)
        {
            var zone = cell?.ParentZone;
            if (rows == null || !WorldResourceActions.ActorCurrent(actor, zone) || !RouteWorkMenu.Visible(cell)
                || SpatialQuery.DistanceToCell(zone, actor, cell.X, cell.Y) != 1
                || zone.GetEntityCell(actor).Level != cell.Level || !CultivatedSoilPart.IsFlooded(zone, cell)
                || cell.HasObjectWithPart<CropPart>()) return;
            var pack = actor.GetPart<InventoryPart>();
            if (pack == null || !pack.Objects.Exists(item => item?.HasPart<SeedPart>() == true && pack.CanConsumeOne(item))) return;
            rows.Add(new InventoryAction("PlantAdjacent", "plant in this bed", InventoryAction.DisabledCommandPrefix + "bed-flooded", '\0', 0)
                { DisabledCode = "bed-flooded", DisabledReason = "The bed is flooded. Nothing can be planted under standing water." });
        }

        // Shared by the pack, the cell menu, guided planting and the final
        // payment check. Never inspect an unseen neighbor to suggest a bed.
        internal bool CanPlantAt(Zone zone, Cell cell, bool preparedBedRow)
            => GroundRefusal(zone, cell, preparedBedRow).reason == null;

        private (string code, string reason) GroundRefusal(Zone zone, Cell cell, bool adjacent, Entity planted = null)
        {
            if (zone == null || cell == null || cell.ParentZone != zone)
                return ("no_cell", "There is no ground here to plant in.");
            if (adjacent && !RouteWorkMenu.Visible(cell))
                return ("out_of_sight", "Move where you can see that spot.");
            if (BarrenGroundRules.IsBarren(cell))
                return ("barren", "This ground is barren. Choose another spot.");
            bool plantable = false;
            foreach (var ground in cell.Objects)
                if (ground.HasTag("Terrain") && ground.HasTag("Plantable")) { plantable = true; break; }
            if (!plantable) return ("not_plantable", "The ground here is too hard to plant in.");
            foreach (var obj in cell.Objects)
                if (obj != planted && obj.HasPart<CropPart>())
                    return ("already_planted", "Something is already growing here.");
            // Ordinary seeds skip tilling, but still need access to the soil. Moisture alone is fine.
            if (cell.HasObjectWithPart<LiquidPoolPart>())
                return ("flooded", "This spot is flooded. Plant on the bank.");
            if (FieldworkActions.SoilCovered(cell))
                return ("covered", "The soil is covered. Choose an open spot to plant.");
            if ((RequireCultivatedSoil || adjacent) && CultivatedSoilPart.ExactBed(zone, cell) == null)
                return ("not_cultivated", "This seed needs tilled soil. Use a hoe or choose a prepared bed.");
            return (null, null);
        }

        private bool DoPlant(Entity actor, GameEvent e)
        {
            // Anti-exploit gate: the seed must be in the ACTOR's inventory.
            // The world-action menu dispatches InventoryAction directly on
            // zone-resident items (InputHandler.ExecuteWorldActionSelection),
            // where consumption via InventoryPart.RemoveObject silently
            // no-ops — without this gate one dropped seed planted
            // infinitely. Audit finding SM7-F1 (2026-07-25).
            var carrierInv = actor.GetPart<InventoryPart>();
            if (carrierInv == null || !carrierInv.CanConsumeOne(ParentEntity))
            {
                bool empty = carrierInv?.Objects?.Contains(ParentEntity) == true;
                Reject(actor, empty ? "empty_stack" : "not_carried", empty ? "There is no seed left to plant." : "You aren't carrying that seed.");
                return false;
            }

            Zone zone = e.GetParameter<Zone>("Zone") ?? SettlementRuntime.ActiveZone;
            if (zone == null)
            {
                Reject(actor, "no_zone", "There is no ground here to plant in.");
                return false;
            }

            var pos = zone.GetEntityPosition(actor);
            var actorCell = zone.GetEntityCell(actor);
            bool adjacent = e.GetStringParameter("Command")?.StartsWith(AdjacentPrefix, StringComparison.Ordinal) == true;
            if (adjacent)
            {
                var fields = e.GetStringParameter("Command").Split('|');
                if (fields.Length != 4 || WorldResourceActions.Decode(fields[1]) != zone.ZoneID
                    || !int.TryParse(fields[2], out int x) || !int.TryParse(fields[3], out int y)
                    || !WorldResourceActions.ActorCurrent(actor, zone) || SpatialQuery.DistanceToCell(zone, actor, x, y) > 1) return false;
                pos = (x, y);
            }
            if (pos.x < 0)
            {
                Reject(actor, "actor_not_in_zone", "There is no ground here to plant in.");
                return false;
            }

            Cell cell = actorCell == null ? null : zone.GetCell(pos.x, pos.y, actorCell.Level);
            var (code, reason) = GroundRefusal(zone, cell, adjacent);
            if (reason != null)
            {
                Reject(actor, code, reason);
                return false;
            }

            // Factory initialization can invoke gameplay. Capture both the seed
            // and its intended bed before creating anything, and recheck them.
            if (Factory == null)
            {
                Reject(actor, "no_factory", "The seed refuses to take root.");
                return false;
            }
            var seed = ParentEntity;
            var seedPhysics = seed?.GetPart<PhysicsPart>();
            var stack = seed?.GetPart<StackerPart>();
            string seedId = seed?.ID, blueprint = CropBlueprint;
            bool requireSoil = RequireCultivatedSoil;
            int count = stack?.StackCount ?? 1;
            bool needsBed = requireSoil || adjacent;
            var bed = needsBed ? CultivatedSoilPart.ExactBed(zone, cell) : null;
            bool SiteCurrent(Entity plantedCrop = null) =>
                WorldResourceActions.ActorCurrent(actor, zone) && zone.GetEntityCell(actor) == actorCell
                && actor.GetPart<InventoryPart>() == carrierInv && carrierInv.ParentEntity == actor
                && RequireCultivatedSoil == requireSoil && CropBlueprint == blueprint
                && GroundRefusal(zone, cell, adjacent, plantedCrop).reason == null
                && (!needsBed || (ReferenceEquals(SettlementRuntime.ActiveZone, zone)
                    && bed != null && CultivatedSoilPart.ExactBed(zone, cell) == bed));

            bool Current(Entity plantedCrop = null)
            {
                if (seed == null || seed.ID != seedId || seed.GetPart<SeedPart>() != this || ParentEntity != seed
                    || !SiteCurrent(plantedCrop)
                    || !carrierInv.CanConsumeOne(seed) || seed.GetPart<StackerPart>() != stack
                    || (stack?.StackCount ?? 1) != count || seed.GetPart<PhysicsPart>() != seedPhysics
                    || seedPhysics == null || seedPhysics.ParentEntity != seed || seedPhysics.InInventory != actor
                    || seedPhysics.Equipped != null || seed.SpatialZone != null
                    || SpatialQuery.DistanceToCell(zone, actor, cell.X, cell.Y) > 1) return false;
                return true;
            }
            if (!Current()) { Reject(actor, "source_changed", "The seed or planting place is no longer available."); return false; }
            var transaction = e.GetParameter<InventoryTransaction>("InventoryTransaction");
            bool own = transaction == null;
            transaction ??= new InventoryTransaction();
            try
            {
                if (!transaction.TryClaim(seed, actor, "PlantSeed") || !transaction.TryClaim(actor, actor, "PlantSeed"))
                { Reject(actor, "in_progress", "That seed is already being planted."); return false; }
                Entity crop = string.IsNullOrEmpty(blueprint) ? null : Factory.CreateEntity(blueprint);
                if (crop == null) { Reject(actor, "unknown_blueprint", "The seed refuses to take root."); return false; }
                var planted = crop?.GetPart<CropPart>();
                var cropPhysics = crop?.GetPart<PhysicsPart>();
                if (!Current() || crop == null || crop.BlueprintName != blueprint || string.IsNullOrEmpty(crop.ID)
                    || crop.SpatialZone != null || !crop.HasTag("Crop") || crop.HasTag("Item") || crop.HasTag("Creature")
                    || crop.HasTag("Solid") || planted == null || planted.ParentEntity != crop
                    || planted.GrowthStage != 0 || planted.TicksInStage != 0 || planted.MoistureTicks != 0
                    || cropPhysics == null || cropPhysics.ParentEntity != crop || cropPhysics.Solid || cropPhysics.Takeable
                    || cropPhysics.InInventory != null || cropPhysics.Equipped != null)
                { Reject(actor, "invalid_crop_or_source_changed", "The seed refuses to take root."); return false; }
                bool placed = false, restored = false;
                Action restore = () =>
                {
                    if (restored) return;
                    restored = true;
                    if (placed && crop.SpatialZone == zone) zone.RemoveEntity(crop);
                    ZoneRenderHooks.MarkCellDirty(pos.x, pos.y, "PlantRollback");
                };
                transaction.Do(null, restore);
                if (!zone.AddEntity(crop, pos.x, pos.y, cell.Level))
                { restore(); Reject(actor, "placement_refused", "The seed cannot take root here."); return false; }
                placed = true;
                if (!CropTime.Reconcile(planted, zone, WorldClock.CurrentTick))
                { restore(); Reject(actor, "invalid_crop_clock", "The seed cannot take root here."); return false; }
                // An observer may change the bed or spend a different unit
                // from this stack. Leave its changes intact on refusal by
                // collecting only after the original seed and site still match.
                transaction.BeforeCommit(() => Current(crop) && crop.SpatialZone == zone
                    && zone.GetEntityCell(crop) == cell && cell.Objects.Contains(crop)
                    && crop.GetPart<CropPart>() == planted && planted.ParentEntity == crop);
                InventoryTransferSnapshot payment = null;
                transaction.ApplyAtCommit(() =>
                {
                    if (!Current(crop)) throw new InvalidOperationException("The seed or planting place changed.");
                    payment = InventoryTransferSnapshot.Capture(carrierInv);
                    if (!payment.Apply(() => carrierInv.TryStageConsumeOne(seed, transaction)))
                        throw new InvalidOperationException("The seed is no longer available to plant.");
                }, () => payment?.Restore());
                ZoneRenderHooks.MarkCellDirty(pos.x, pos.y, "CropPlanted");
                transaction.AfterCommit(() =>
                {
                    GuidedLesson.Accomplish(actor, GuidedLesson.Plant);
                    MessageLog.Add($"{actor.GetDisplayName()} plants {InventoryPart.GetUnitDisplayName(seed)}.");
                    if (Diag.IsChannelEnabled("crop")) Diag.Record("crop", "CropPlanted", actor: actor, target: crop,
                        payload: new { cropBlueprint = blueprint, x = pos.x, y = pos.y });
                });
                if (own) transaction.Commit();
                return true;
            }
            finally { if (own) transaction.Rollback(); }
        }

        private void Reject(Entity actor, string reason, string message)
        {
            MessageLog.Add(message);
            if (Diag.IsChannelEnabled("crop"))
                Diag.Record("crop", "PlantRejected", actor: actor,
                    payload: new { reason = reason, cropBlueprint = CropBlueprint });
        }

        /// <summary>Offer planting only for a positive unit carried by the supplied
        /// actor. Actorless queries may resolve a verified actual carrier.</summary>
        private bool IsCarried(Entity actor)
        {
            if (actor != null) return actor.GetPart<InventoryPart>()?.CanConsumeOne(ParentEntity) == true;
            var carrier = ParentEntity?.GetPart<PhysicsPart>()?.InInventory;
            return carrier?.GetPart<InventoryPart>()?.CanConsumeOne(ParentEntity) == true;
        }
    }
}
