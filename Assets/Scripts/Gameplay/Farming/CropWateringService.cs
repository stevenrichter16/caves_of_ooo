using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Concerns;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>Water from a carried measure on prepared soil or a spell's splash.
    /// Moisture stays with the crop. Neither path creates a pool or a coating.</summary>
    public static class CropWateringService
    {
        public const int MoisturePerUnit = 40;
        internal const int SplashRounds = 10;
        const string Prefix = "WaterCrop|";

        const string PackPrefix = "WaterFromVessel|";
        internal static bool IsPackCommand(string command) => command?.StartsWith(PackPrefix, StringComparison.Ordinal) == true;

        static long UsefulRounds(long remaining, int moisture)
            => Math.Min(remaining, MoisturePerUnit) - Math.Min(remaining, moisture);

        static string Benefit(long remaining, long added) => added == 0 ? "Enough water already to reach harvest."
            : $"One measure adds {added} growing {(added == 1 ? "round" : "rounds")}. "
                + (remaining <= MoisturePerUnit ? "That will last until harvest." : "Check again when the soil dries.");

        // Roots occupy a single anchor. Reject ambiguous plantings.
        static Entity SingleCrop(Cell cell)
        {
            Entity owner = null;
            foreach (var item in cell.Objects)
            {
                if (item?.HasPart<CropPart>() != true) continue;
                if (owner != null) return null;
                owner = item;
            }
            return owner;
        }

        // A vessel preview must never reconcile the clock or reveal an unseen plant.
        static Entity VisibleCrop(Zone zone, Cell cell)
        {
            if (cell?.IsVisible != true || !cell.Explored) return null;
            var owner = SingleCrop(cell);
            return WorldResourceActions.DisclosedGroundOccupant(owner, zone, cell) ? owner : null;
        }

        // Only use the disclosed, changed root count returned by Splash.
        // The water film is a separate result and can evaporate immediately.
        internal static void ReportSplash(int watered)
        {
            if (watered > 0)
                CombatHistory.Add(CombatChange.Ground, "Watered " + watered + (watered == 1 ? " crop" : " crops"), "Soil");
        }

        // A splash is a top-up, never a supply of drinkable water or a draw
        // on the bed's weather allowance. A hidden plant cannot turn an empty
        // shot into a paid cast. Once committed, the water reaches it too.
        internal static int Splash(Zone zone, List<Cell> cells,
            int rounds, bool committed)
        {
            int watered = 0;
            List<CropPart> unseen = null;
            foreach (var cell in cells)
            {
                // Planted roots live on the anchor. Reconcile may replace a
                // maturing plant, so finish selecting before changing its cell.
                var crop = SingleCrop(cell)?.GetPart<CropPart>();
                if (crop == null) continue;
                if (WorldResourceActions.DisclosedGroundOccupant(crop.ParentEntity, zone, cell))
                {
                    if (TopUp(crop)) watered++;
                }
                else
                {
                    unseen ??= new List<CropPart>();
                    unseen.Add(crop);
                }
            }
            if ((committed || watered > 0) && unseen != null)
                foreach (var crop in unseen) TopUp(crop);
            return watered;

            bool TopUp(CropPart crop)
            {
                if (!CropTime.IsCurrentOwner(crop, zone)
                    || !CropTime.Reconcile(crop, zone, WorldClock.CurrentTick)
                    || !CropTime.IsCurrentOwner(crop, zone) || crop.GrowthStage >= 2) return false;
                var (remaining, moisture, _) = CropTime.WaterUntilHarvest(crop);
                if (moisture >= rounds || moisture >= remaining) return false;
                crop.ApplyWater(rounds);
                return true;
            }
        }

        static string PackChoice(Entity actor, Entity vessel, Zone zone, Entity owner, int units,
            out long remaining, out long added)
        {
            remaining = added = 0;
            if (owner == null || CropInvalid(actor, owner, zone, out var crop) != null || crop.GrowthStage == 2) return null;
            var cell = zone.GetEntityCell(owner);
            var from = zone.GetEntityCell(actor);
            var bed = CultivatedSoilPart.ExactBed(zone, cell);
            if (bed == null || string.IsNullOrEmpty(bed.ParentEntity.ID)) return null;
            var projected = CropTime.WaterUntilHarvest(crop);
            remaining = projected.Remaining;
            added = UsefulRounds(remaining, projected.Moisture);
            if (added <= 0) return null;
            return PackPrefix + Uri.EscapeDataString(owner.ID) + "|" + Uri.EscapeDataString(vessel.ID)
                + "|" + Uri.EscapeDataString(zone.ZoneID ?? "") + "|" + Uri.EscapeDataString(bed.ParentEntity.ID)
                + FormattableString.Invariant($"|{from.X}|{from.Y}|{cell.X}|{cell.Y}|{units}|{remaining}|{projected.Moisture}");
        }

        static readonly (int X, int Y, string Name)[] Directions =
        {
            (0, 0, "here"), (0, -1, "north"), (1, -1, "northeast"), (1, 0, "east"), (1, 1, "southeast"),
            (0, 1, "south"), (-1, 1, "southwest"), (-1, 0, "west"), (-1, -1, "northwest")
        };

        internal static void AddPackActions(Entity actor, Entity vessel, Zone zone, InventoryActionList rows)
        {
            if (rows == null || actor == null || zone?.GetEntityCell(actor) is not Cell from
                || VesselInvalid(actor, vessel, out var skin, out var liquid) != null) return;
            foreach (var direction in Directions)
            {
                var owner = VisibleCrop(zone, zone.GetCell(from.X + direction.X, from.Y + direction.Y, from.Level));
                if (owner == null) continue;
                var choice = PackChoice(actor, vessel, zone, owner, skin?.Charges ?? liquid.Volume, out long remaining, out long added);
                if (choice == null) continue;
                string rounds = added == 1 ? "round" : "rounds";
                rows.AddActionWithHint("WaterFromVessel",
                    $"water {owner.GetDisplayName()} {direction.Name} (1 water, +{added} growing {rounds})",
                    choice, Benefit(remaining, added), '\0', 19, time: ActionTime.OneAction);
            }
        }

        internal static bool TryFromPack(Entity actor, Entity vessel, Zone zone, string command, InventoryTransaction tx)
        {
            if (tx == null || !IsPackCommand(command) || zone == null) return false;
            var fields = command.Split('|');
            var owner = fields.Length == 12 ? WorldResourceActions.ExactGround(zone, fields[1]) : null;
            if (owner == null || VesselInvalid(actor, vessel, out var skin, out var liquid) != null
                || VisibleCrop(zone, zone.GetEntityCell(owner)) != owner
                || PackChoice(actor, vessel, zone, owner, skin?.Charges ?? liquid.Volume, out _, out _) != command)
                return Reject(actor, owner, vessel, "stale-choice");
            return Water(actor, owner, zone, vessel, tx, command);
        }

        /// <summary>Recognizes the crop's exact-vessel selection command.</summary>
        public static bool IsCommand(string command) => command != null && command.StartsWith(Prefix, StringComparison.Ordinal);

        /// <summary>Pure menu projection: neither the clock nor old moisture is
        /// reconciled while browsing. Each row names one physical carried owner.</summary>
        public static void AddActions(Entity actor, Entity owner, Zone zone, InventoryActionList actions)
        {
            if (actions == null || CropInvalid(actor, owner, zone, out var crop) != null || crop.GrowthStage == 2
                || CultivatedSoilPart.ExactBed(zone, zone.GetEntityCell(owner)) == null) return;
            var (remaining, moisture, _) = CropTime.WaterUntilHarvest(crop);
            if (remaining == 0 || moisture >= MoisturePerUnit) return;
            long added = UsefulRounds(remaining, moisture);
            string benefit = Benefit(remaining, added);
            string optional = added == 0 ? " · optional top-up" : "";
            Entity useless = null; string why = null; bool offered = false;
            foreach (var vessel in actor.GetPart<InventoryPart>().Objects)
            {
                string invalid = VesselInvalid(actor, vessel, out var skin, out var liquid);
                if (invalid == "empty" || invalid == "not-water") { if (useless == null) { useless = vessel; why = invalid; } continue; }
                if (invalid != null) continue;
                offered = true;
                int available = skin != null ? skin.Charges : liquid.Volume;
                string name = StorageLabels.WithMark(vessel, vessel.GetDisplayName());
                actions.AddActionWithHint("WaterCrop", $"water with {name} (1 of {available}){optional}",
                    Prefix + Uri.EscapeDataString(vessel.ID), benefit, '\0', 19);
            }
            // A dry crop and a vessel that cannot help: say why, once (Docs/SYSTEMIC-DEPTH.md §S21).
            if (offered || useless == null || moisture > 0) return;
            string held = InventoryPart.GetUnitDisplayName(useless);
            actions.AddDisabled("WaterCrop", "water the crop", "no-water", why == "empty" ? "Your " + held + " is empty."
                : "Your " + held + " holds " + useless.GetPart<LiquidVesselPart>().LiquidId.Replace('_', ' ') + ", not water.", '\0', 19);
        }

        /// <summary>Reconciles old elapsed time, then joins the caller's receipt
        /// for one new unit of water. A failed new action never undoes old growth.</summary>
        public static bool TryWater(Entity actor, Entity owner, Zone zone, string command, InventoryTransaction transaction = null)
        {
            if (!IsCommand(command)) return false;
            Entity vessel = null;
            string[] fields = command.Split('|');
            if (fields.Length != 2 || string.IsNullOrEmpty(fields[1])) return Reject(actor, owner, vessel, "invalid-selection");
            string id;
            try { id = Uri.UnescapeDataString(fields[1]); }
            catch (UriFormatException) { return Reject(actor, owner, vessel, "invalid-selection"); }
            if (string.IsNullOrEmpty(id) || (vessel = FindVessel(actor, id)) == null)
                return Reject(actor, owner, vessel, "vessel-unavailable");
            return Water(actor, owner, zone, vessel, transaction, null);
        }

        static bool Water(Entity actor, Entity owner, Zone zone, Entity vessel, InventoryTransaction transaction, string packChoice)
        {
            string id = vessel.ID;
            string invalid = CropInvalid(actor, owner, zone, out var crop)
                ?? VesselInvalid(actor, vessel, out _, out _);
            if (invalid != null) return Reject(actor, owner, vessel, invalid);
            var cell = zone.GetEntityCell(owner);
            var bed = CultivatedSoilPart.ExactBed(zone, cell);
            if (bed == null) return Reject(actor, owner, vessel, "unprepared-bed");

            // This interval predates the paid action. It may publish a legacy
            // harvest and remove the owner, so it must precede both snapshots
            // and transfer claims (legacy yield owns its own transaction).
            if (!CropTime.Reconcile(crop, zone, WorldClock.CurrentTick)) return Reject(actor, owner, vessel, "invalid-crop");
            invalid = CropInvalid(actor, owner, zone, out var current)
                ?? VesselInvalid(actor, vessel, out _, out _);
            if (invalid != null || current != crop || zone.GetEntityCell(owner) != cell || FindVessel(actor, id) != vessel)
                return Reject(actor, owner, vessel, invalid ?? "changed-owner");
            if (crop.GrowthStage == 2) return Reject(actor, owner, vessel, "ripe");
            if (crop.MoistureTicks >= MoisturePerUnit) return Reject(actor, owner, vessel, "already-watered");
            VesselInvalid(actor, vessel, out var skin, out var liquid);

            bool own = transaction == null;
            transaction ??= new InventoryTransaction();
            try
            {
                if (!transaction.TryClaim(actor, actor, "WaterCrop") || !transaction.TryClaim(owner, actor, "WaterCrop")
                    || !transaction.TryClaim(vessel, actor, "WaterCrop")) return Reject(actor, owner, vessel, "in-progress");
                int waterBefore = skin?.Charges ?? liquid.Volume;
                int capacity = skin?.Capacity ?? liquid.Capacity;
                int moistureBefore = crop.MoistureTicks;
                int stage = crop.GrowthStage, progress = crop.TicksInStage, length = crop.TicksPerStage;
                var from = zone.GetEntityCell(actor);
                bool disclosed = WorldResourceActions.DisclosedGroundOccupant(owner, zone, cell);
                long covered = UsefulRounds(CropTime.WaterUntilHarvest(crop).Remaining, moistureBefore);
                int tick = WorldClock.CurrentTick;
                // AfterInventoryAction may still veto, move the actor or spend
                // water independently. Neither new field is visible until both settle.
                transaction.BeforeCommit(() => WorldClock.CurrentTick == tick && zone.GetEntityCell(actor) == from
                    && zone.GetEntityCell(owner) == cell && CultivatedSoilPart.ExactBed(zone, cell) == bed
                    && (!disclosed || WorldResourceActions.DisclosedGroundOccupant(owner, zone, cell))
                    && CropInvalid(actor, owner, zone, out var live) == null && live == crop
                    && crop.GrowthStage == stage && crop.TicksInStage == progress && crop.TicksPerStage == length
                    && crop.MoistureTicks == moistureBefore && vessel.ID == id
                    && VesselInvalid(actor, vessel, out var currentSkin, out var currentLiquid) == null
                    && currentSkin == skin && currentLiquid == liquid && (skin?.Charges ?? liquid.Volume) == waterBefore
                    && (skin?.Capacity ?? liquid.Capacity) == capacity
                    && (packChoice == null || VisibleCrop(zone, cell) == owner
                        && PackChoice(actor, vessel, zone, owner, waterBefore, out _, out _) == packChoice));
                StageMoisture(transaction, actor, owner, zone, crop, "CropHandWater", atCommit: true);
                void SetWater(int amount)
                {
                    if (skin != null) skin.Charges = amount;
                    else { liquid.Volume = amount; liquid.LiquidId = amount == 0 ? "" : "water"; }
                }
                transaction.ApplyAtCommit(() => SetWater(waterBefore - 1), () => SetWater(waterBefore));
                transaction.AfterCommit(() => Diag.Record("crop", "HandWatered", actor, owner,
                    new { vesselId = vessel.ID, unitsSpent = 1, remaining = waterBefore - 1, moistureBefore, moistureAfter = MoisturePerUnit }));
                transaction.AfterCommit(() =>
                {
                    string benefit = "";
                    if (disclosed && WorldResourceActions.DisclosedGroundOccupant(owner, zone, cell))
                        benefit = covered == 0 ? " Already enough water for harvest."
                            : $" Water for {covered} more growing {(covered == 1 ? "round" : "rounds")}.";
                    MessageLog.Add("You water the " + owner.GetDisplayName() + " with the "
                        + StorageLabels.WithMark(vessel, vessel.GetDisplayName()) + "." + benefit
                        + " (" + (waterBefore - 1) + " water left)");
                });
                if (own) transaction.Commit();
                return true;
            }
            finally { if (own) transaction.Rollback(); }
        }

        // Both manual sources settle earlier time before staging the same top-up.
        internal static void StageMoisture(InventoryTransaction transaction, Entity actor, Entity owner, Zone zone,
            CropPart crop, string renderReason, Action afterMoistureUndo = null, bool atCommit = false)
        {
            var cell = zone.GetEntityCell(owner);
            var render = owner.GetPart<RenderPart>();
            int before = crop.MoistureTicks;
            string background = render?.BackgroundColor;
            void Apply()
            {
                crop.MoistureTicks = MoisturePerUnit;
                if (render != null) render.BackgroundColor = CropPart.WET_SOIL_BG;
            }
            void Undo()
            {
                var current = owner.GetPart<CropPart>();
                if (current != crop)
                {
                    // This top-up is no longer part of the physical crop.
                    afterMoistureUndo?.Invoke();
                    if (render != null && owner.GetPart<RenderPart>() == render && render.BackgroundColor == CropPart.WET_SOIL_BG
                        && current?.MoistureTicks == 0)
                    {
                        render.BackgroundColor = background;
                        if (CropTime.IsCurrentOwner(current, zone) && zone.GetEntityCell(owner) == cell)
                            ZoneRenderHooks.MarkCellDirty(cell, renderReason + "Rollback");
                    }
                    return;
                }
                if (crop.MoistureTicks != MoisturePerUnit) return;
                crop.MoistureTicks = before;
                if (render != null && owner.GetPart<RenderPart>() == render && render.BackgroundColor == CropPart.WET_SOIL_BG)
                    render.BackgroundColor = background;
                afterMoistureUndo?.Invoke();
                if (CropTime.IsCurrentOwner(crop, zone) && zone.GetEntityCell(owner) == cell)
                    ZoneRenderHooks.MarkCellDirty(cell, renderReason + "Rollback");
            }
            if (atCommit) transaction.ApplyAtCommit(Apply, Undo);
            else transaction.Do(Apply, Undo);
            transaction.AfterCommit(() =>
            {
                if (CropTime.IsCurrentOwner(crop, zone) && zone.GetEntityCell(owner) == cell)
                {
                    ZoneRenderHooks.MarkCellDirty(cell, renderReason + "ed");
                    EntityVisualHooks.EmitInteraction(actor, owner, zone);
                }
            });
        }

        internal static string CropInvalid(Entity actor, Entity owner, Zone zone, out CropPart crop)
        {
            crop = owner?.GetPart<CropPart>();
            if (actor == null || zone == null) return "actor-unavailable";
            var inventory = actor?.GetPart<InventoryPart>();
            var actorCell = zone?.GetEntityCell(actor);
            var actorPhysics = actor?.GetPart<PhysicsPart>();
            if (actor == null || !actor.HasTag("Player") || inventory?.ParentEntity != actor || actorCell == null
                || actor.SpatialZone != zone || !actorCell.Objects.Contains(actor)
                || actorPhysics == null || actorPhysics.ParentEntity != actor || actorPhysics.InInventory != null
                || actorPhysics.Equipped != null) return "actor-unavailable";
            if (CombatSystem.IsDeathHandled(actor) || actor.GetStatValue("Hitpoints", 0) <= 0) return "actor-dead";
            if (actor.GetPart<StatusEffectsPart>()?.IsActionBlocked() == true) return "actor-blocked";
            if (!CropTime.IsCurrentOwner(crop, zone)) return "crop-unavailable";
            if (SpatialQuery.Distance(zone, actor, owner) > 1) return "out-of-reach";
            if (!CultivatedSoilPart.IsCultivated(zone, zone.GetEntityCell(owner))) return "unprepared-bed";
            if (crop.GrowthStage < 0 || crop.GrowthStage > (crop.HarvestAtMaturity ? 2 : 1)
                || crop.MoistureTicks < 0 || crop.TicksInStage < 0 || crop.TicksPerStage <= 0) return "invalid-crop";
            return CropTime.ValidClockStamp(crop, WorldClock.CurrentTick) ? null : "invalid-crop";
        }

        static Entity FindVessel(Entity actor, string id)
        {
            var inventory = actor?.GetPart<InventoryPart>();
            if (inventory == null || string.IsNullOrEmpty(id)) return null;
            Entity found = null;
            foreach (var item in inventory.Objects)
            {
                if (item?.ID != id) continue;
                if (found != null) return null;
                found = item;
            }
            return found;
        }

        static string VesselInvalid(Entity actor, Entity vessel, out WaterskinPart skin, out LiquidVesselPart liquid)
        {
            skin = vessel?.GetPart<WaterskinPart>(); liquid = vessel?.GetPart<LiquidVesselPart>();
            if (skin == null && liquid == null) return "invalid-vessel";
            if (!WorldResourceActions.Carried(actor, vessel) || !vessel.GetPart<PhysicsPart>().Takeable
                || LocalPorterReservationPart.Blocks(vessel) || ConcernItems.IsConsignment(vessel)
                || MaterialProcessService.IsProtected(vessel) || ContainedLiquidSourcePart.IsRecoveryCustodyProtected(vessel))
                return "vessel-unavailable";
            if (vessel.Parts.Count(part => part is WaterskinPart || part is LiquidVesselPart) != 1) return "invalid-vessel";
            if (skin != null)
                return skin.ParentEntity != vessel || skin.Capacity <= 0 || skin.Charges < 0 || skin.Charges > skin.Capacity
                    ? "invalid-vessel" : skin.Charges == 0 ? "empty" : null;
            if (liquid.ParentEntity != vessel || liquid.Capacity <= 0 || liquid.Volume < 0 || liquid.Volume > liquid.Capacity
                || (liquid.Volume == 0 && !string.IsNullOrEmpty(liquid.LiquidId))) return "invalid-vessel";
            if (liquid.Volume == 0) return "empty";
            return liquid.LiquidId == "water" ? null : "not-water";
        }

        static bool Reject(Entity actor, Entity owner, Entity vessel, string reason)
        {
            Diag.Record("crop", "HandWaterRejected", actor, owner, new { vesselId = vessel?.ID, reason });
            string message = reason switch
            {
                "actor-dead" => "You cannot tend crops while dead.",
                "actor-blocked" => "You cannot tend crops while unable to act.",
                "out-of-reach" => "Stand beside the planted crop to water it.",
                "unprepared-bed" => "Hand watering needs a planted crop on prepared, unflooded soil.",
                "ripe" => "That crop is already ripe and needs no more water.",
                "already-watered" => "That crop already has enough water.",
                "empty" => "That water vessel is empty.",
                "not-water" => "Only clean water can tend this crop.",
                "stale-choice" => "The bed or water supply changed. Choose a crop again.",
                "in-progress" => "That crop or vessel is already in use.",
                "vessel-unavailable" => "You must still carry the selected water vessel.",
                _ => "You cannot water that crop with this selection."
            };
            MessageLog.Add(message);
            return false;
        }
    }
}
