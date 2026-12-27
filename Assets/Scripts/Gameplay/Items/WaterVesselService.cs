using System;
using System.Linq;
using CavesOfOoo.Concerns;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Core.Inventory.Commands;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>Transactional water transfer; no arbitrary-liquid ingestion or mixing.</summary>
    public static class WaterVesselService
    {
        /// <summary>The fill command that names one source (the interact menu of a well or pool offers it): this prefix and the source's escaped ID. The plain "FillWaterskin" takes the first source beside you.</summary>
        public const string FillSourcePrefix = "FillWaterskin|";
        public const string DrinkFlaskCommand = "DrinkFlaskWater";

        internal static string CarrierName(Entity vessel)
            => StorageLabels.WithMark(vessel, InventoryPart.GetUnitDisplayName(vessel));

        internal static string FillMessage(Entity vessel, int amount, string liquid, int level, int capacity, int? leftInPool = null)
        {
            string fill = $"You fill the {CarrierName(vessel)}. (+{amount} {liquid}, {level}/{capacity})";
            if (!leftInPool.HasValue) return fill;
            return fill + (leftInPool == 0 ? " The pool is empty."
                : $" {LiquidVesselService.Measures(leftInPool.Value)} left in the pool.");
        }

        // A pool takes precedence over a well on the same object. A spring or
        // ordinary unlimited well can supply the space left in this carrier.
        static int DrawAmount(int room, LiquidPoolPart pool, WellPart well)
            => pool != null ? Math.Min(room, pool.Volume)
                : well != null && well.Stock > 0 ? Math.Min(room, well.Stock) : room;

        /// <summary>Whether a command is one this service runs: drinking, the plain fill, or the fill that names a source.</summary>
        public static bool IsWaterCommand(string command) => command == "FillWaterskin" || command == "DrinkWaterskin" || command != null && command.StartsWith(FillSourcePrefix, System.StringComparison.Ordinal);

        /// <summary>
        /// The fill row of the interact (C) menu of a cell that holds fresh water you could draw (a well, cistern, spring or pool of water beside you or under you): "fill the waterskin from the pond", run by the waterskin in the
        /// pack, naming exactly that source. Nothing for a skin that is full, not carried alone, an actor who cannot act, or water that is not fresh, drawable and unmixed (the same test the plain fill uses).
        /// </summary>
        internal static void AddCellActions(Entity actor, Entity vessel, Zone zone, Cell cell, InventoryActionList actions)
        {
            var skin = vessel?.GetPart<WaterskinPart>();
            if (actions == null || cell == null || skin == null || !WorldResourceActions.ActorCurrent(actor, zone) || actor.GetPart<StatusEffectsPart>()?.IsActionBlocked() == true
                || !WorldResourceActions.Carried(actor, vessel) || skin.Capacity <= 0 || skin.Charges < 0 || skin.Charges >= skin.Capacity) return;
            foreach (var source in cell.Objects.ToArray())
            {
                if (!WorldResourceActions.DisclosedGroundOccupant(source, zone, cell)
                    || !IsFreshSource(actor, zone, source)) continue;
                var pool = source.GetPart<LiquidPoolPart>();
                int amount = DrawAmount(skin.Capacity - skin.Charges, pool, source.GetPart<WellPart>());
                string name = InventoryPart.GetUnitDisplayName(vessel);
                string hint = $"Draw {amount} water into the {name} ({skin.Charges + amount}/{skin.Capacity}).";
                if (pool != null) hint += $" {pool.Volume - amount} left in the source.";
                actions.AddActionWithHint("FillWater", $"fill the {name} from the {source.GetDisplayName()} ({skin.ToolMenuState()})",
                    FillSourcePrefix + Uri.EscapeDataString(source.ID), hint, '\0', 19, false, ActionTime.OneAction)
                    .InGroup(ToolGroups.Fill).AtVisibleEntity(zone, source);
            }
        }

        internal static bool RecipientCurrent(Entity actor, Entity vessel, Zone zone, out WaterskinPart skin)
        {
            skin = vessel?.GetPart<WaterskinPart>();
            return WaterUserCurrent(actor, zone)
                && WorldResourceActions.Carried(actor, vessel) && skin?.ParentEntity == vessel
                && skin.Capacity > 0 && skin.Charges >= 0 && skin.Charges <= skin.Capacity;
        }
        public static bool TryAct(Entity actor, Entity vessel, Zone zone, string command, InventoryTransaction transaction = null)
        {
            zone = zone ?? actor?.SpatialZone;
            if (command == DrinkFlaskCommand) return TryDrinkFlask(actor, vessel, zone, transaction);
            if (!IsWaterCommand(command)) return false;
            if (!RecipientCurrent(actor, vessel, zone, out var skin))
                return Reject(actor, vessel, command, "invalid_participant", "You cannot use that water carrier in its current state.");
            var participants = BindParticipants(actor, vessel, zone);
            int before = skin.Charges, capacity = skin.Capacity;
            bool gourd = vessel.BlueprintName is "DrawgourdShell" or "RaingourdCup" or "SunbladderShell";
            bool own = transaction == null; transaction ??= new InventoryTransaction();
            try
            {
                if (!transaction.TryClaim(actor, actor, command) || !transaction.TryClaim(vessel, actor, command))
                    return Reject(actor, vessel, command, "in_progress", $"The {CarrierName(vessel)} is already in use.");
                Func<int, bool> recipient = expected => RecipientCurrent(actor, vessel, zone, out var current) && current == skin
                    && participants() && skin.Capacity == capacity && skin.Charges == expected;
                if (command != "DrinkWaterskin")
                {
                    if (before == capacity) return Reject(actor, vessel, command, "full", $"The {CarrierName(vessel)} is already full.");
                    Entity source = command == "FillWaterskin" ? FindSource(actor, zone) : NamedSource(actor, zone, command.Substring(FillSourcePrefix.Length));
                    if (source == null) return Reject(actor, vessel, command, "no_fresh_water", "Stand beside a well, cistern, or pool of fresh water to fill it.");
                    if (!transaction.TryClaim(source, actor, command)) return Reject(actor, vessel, command, "source_in_use", "That water is already being drawn.");
                    var pool = source.GetPart<LiquidPoolPart>(); var well = source.GetPart<WellPart>(); var spring = source.GetPart<TileStateSourcePart>();
                    var sourcePhysics = source.GetPart<PhysicsPart>(); var sourceCell = zone.GetEntityCell(source); string sourceId = source.ID;
                    int volume = pool?.Volume ?? 0, stock = well?.Stock ?? -1;
                    int amount = DrawAmount(capacity - before, pool, well);
                    transaction.Do(null, () =>
                    {
                        skin.Charges = WaterQuantityUndo.Restore(skin.Charges, amount, skin.Capacity);
                        if (pool != null) pool.Volume = WaterQuantityUndo.Restore(pool.Volume, -amount);
                        else if (well != null && stock > 0) well.Stock = WaterQuantityUndo.Restore(well.Stock, -amount, endlessAllowed: true);
                    });
                    skin.Charges += amount;
                    if (pool != null) pool.Volume -= amount;
                    else if (well != null && stock > 0) well.Stock -= amount;
                    Func<bool> currentSource = () => recipient(before + amount) && IsFreshSource(actor, zone, source, false)
                        && source.ID == sourceId && zone.GetEntityCell(source) == sourceCell && source.GetPart<PhysicsPart>() == sourcePhysics
                        && source.GetPart<LiquidPoolPart>() == pool && source.GetPart<WellPart>() == well && source.GetPart<TileStateSourcePart>() == spring
                        && (pool != null ? pool.Volume == volume - amount : well == null || well.Stock == stock - (stock > 0 ? amount : 0));
                    transaction.BeforeCommit(currentSource);
                    var audio = WorldAudioUtility.Take(actor, vessel, zone, WorldAudioCue.WaterFill, source, false, currentSource);
                    transaction.AfterCommit(() => audio?.Publish());
                    transaction.AfterCommit(() => LiquidVesselService.PublishCommittedPoolDraw(zone, source, pool, sourceCell));
                    if (pool != null && (gourd || vessel.BlueprintName == "Waterskin"))
                        transaction.AfterCommit(() => EntityVisualHooks.EmitTool(actor, zone, sourceCell,
                            gourd ? ToolGesture.FillGourd : ToolGesture.FillSkin, gourd ? vessel.BlueprintName : null));
                    transaction.AfterCommit(() => Diag.Record("event", "WaterskinFilled", actor, vessel, new { source = source.BlueprintName, amount, remaining = before + amount }));
                    int? left = pool != null && WorldResourceActions.DisclosedGroundOccupant(source, zone, sourceCell)
                        ? volume - amount : (int?)null;
                    transaction.AfterCommit(() => MessageLog.Add(FillMessage(vessel, amount, "water", before + amount, capacity, left)));
                }
                else
                {
                    if (before == 0) return Reject(actor, vessel, command, "empty", $"The {CarrierName(vessel)} is empty.");
                    transaction.Do(null, () => skin.Charges = WaterQuantityUndo.Restore(skin.Charges, -1, skin.Capacity));
                    skin.Charges--;
                    if (!StageDrink(actor, vessel, zone, transaction, () => recipient(before - 1), "WaterskinDrunk",
                        before - 1, $"You drink from the {CarrierName(vessel)}. ({before - 1}/{capacity} left)")) return false;
                    if (gourd)
                        transaction.AfterCommit(() => EntityVisualHooks.EmitTool(actor, zone, zone.GetEntityCell(actor),
                            ToolGesture.DrinkGourd, vessel.BlueprintName));
                }
                if (own) transaction.Commit(); return true;
            }
            finally { if (own) transaction.Rollback(); }
        }

        internal static void AddFlaskDrink(Entity actor, Entity vessel, Zone zone, InventoryActionList actions)
        {
            if (actions == null || !FlaskCurrent(actor, vessel, zone, out var flask, single: false)
                || flask.Volume == 0) return;
            string display = $"drink water ({flask.Volume}/{flask.Capacity})";
            if (vessel.GetPart<StackerPart>() is { StackCount: > 1 })
            {
                string reason = new SeparateOneCommand(vessel).Validate(new InventoryContext(actor, zone)).IsValid
                    ? "Choose Separate one before drinking." : "Drinking requires one loose flask.";
                actions.AddDisabled("DrinkWater", display, "stacked-flasks", reason, 'd', 20);
            }
            else
                actions.AddActionWithHint("DrinkWater", display, DrinkFlaskCommand,
                    "Use one unit of fresh water to relieve one layer of parch.", 'd', 20, time: ActionTime.OneAction);
        }

        private static bool WaterUserCurrent(Entity actor, Zone zone)
            => WorldResourceActions.ActorCurrent(actor, zone) && HydrationReliefReceipt.ValidContext(actor)
                && actor.GetPart<StatusEffectsPart>()?.IsActionBlocked() != true;

        private static bool FlaskCurrent(Entity actor, Entity vessel, Zone zone, out LiquidVesselPart flask, bool single = true)
        {
            flask = null;
            return WaterUserCurrent(actor, zone) && vessel != null && actor.GetPart<InventoryPart>() is { } pack
                && pack.Objects?.Contains(vessel) == true && pack.EquippedItems != null
                && !pack.EquippedItems.Values.Any(owner => owner?.ID == vessel.ID)
                && !LocalPorterReservationPart.Blocks(vessel) && !ConcernItems.IsConsignment(vessel)
                && !MaterialProcessService.IsProtected(vessel) && !ContainedLiquidSourcePart.IsRecoveryCustodyProtected(vessel)
                && LiquidTransferActions.Vessel(actor, vessel, out flask, single)
                && (flask.Volume == 0 || flask.LiquidId == "water");
        }

        private static Func<bool> BindParticipants(Entity actor, Entity vessel, Zone zone)
        {
            var inventory = actor.GetPart<InventoryPart>();
            var actorCell = zone.GetEntityCell(actor);
            var physics = vessel.GetPart<PhysicsPart>();
            var actorPhysics = actor.GetPart<PhysicsPart>();
            string actorId = actor.ID, vesselId = vessel.ID;
            return () => actor.GetPart<InventoryPart>() == inventory && vessel.GetPart<PhysicsPart>() == physics
                && actor.GetPart<PhysicsPart>() == actorPhysics && actor.ID == actorId && vessel.ID == vesselId
                && zone.GetEntityCell(actor) == actorCell;
        }

        private static bool TryDrinkFlask(Entity actor, Entity vessel, Zone zone, InventoryTransaction transaction)
        {
            if (!FlaskCurrent(actor, vessel, zone, out var flask) || flask.Volume == 0)
                return Reject(actor, vessel, DrinkFlaskCommand, "invalid_flask", "You need one loose flask with fresh water.");
            var participants = BindParticipants(actor, vessel, zone);
            var stack = vessel.GetPart<StackerPart>();
            int remaining = flask.Volume - 1, capacity = flask.Capacity;
            string liquid = remaining == 0 ? "" : "water";
            bool own = transaction == null;
            transaction ??= new InventoryTransaction();
            try
            {
                if (!transaction.TryClaim(actor, actor, DrinkFlaskCommand) || !transaction.TryClaim(vessel, actor, DrinkFlaskCommand))
                    return Reject(actor, vessel, DrinkFlaskCommand, "in_progress", "That flask is already in use.");
                transaction.Do(() =>
                {
                    flask.Volume = remaining;
                    flask.LiquidId = liquid;
                }, () =>
                {
                    // Refund only our unit to the same vessel while it can still
                    // hold water. A callback can legitimately replace the liquid or Part.
                    if (vessel.GetPart<LiquidVesselPart>() != flask || flask.ParentEntity != vessel
                        || (flask.LiquidId != "water" && (flask.LiquidId != "" || flask.Volume != 0))
                        || flask.Volume < 0 || flask.Volume >= flask.Capacity) return;
                    flask.Volume = WaterQuantityUndo.Restore(flask.Volume, -1, flask.Capacity);
                    flask.LiquidId = "water";
                });
                bool Current() => FlaskCurrent(actor, vessel, zone, out var current) && current == flask && participants()
                    && vessel.GetPart<StackerPart>() == stack && flask.Capacity == capacity
                    && flask.Volume == remaining && flask.LiquidId == liquid;
                if (!StageDrink(actor, vessel, zone, transaction, Current, "FlaskWaterDrunk", remaining,
                    $"You drink water from the flask. ({remaining}/{capacity} water remains)")) return false;
                if (own) transaction.Commit();
                return true;
            }
            finally { if (own) transaction.Rollback(); }
        }

        private static bool StageDrink(Entity actor, Entity vessel, Zone zone, InventoryTransaction transaction,
            Func<bool> current, string eventName, int remaining, string message)
        {
            if (!HydrationReliefReceipt.TryApply(actor, 1, transaction, out var relief)) return false;
            transaction.BeforeCommit(current);
            var audio = WorldAudioUtility.Take(actor, vessel, zone, WorldAudioCue.WaterDrink, null, false, current);
            transaction.AfterCommit(() => audio?.Publish());
            transaction.AfterCommit(() => Diag.Record("event", eventName, actor, vessel, new { remaining, parchedRelieved = relief.Relieved > 0 }));
            transaction.AfterCommit(() => MessageLog.Add(message));
            return true;
        }

        /// <summary>The fresh water the plain fill would draw from right now, or null. For describing the fill row truthfully.</summary>
        internal static Entity FreshSourceBeside(Entity actor, Zone zone) => FindSource(actor, zone);

        private static Entity FindSource(Entity actor, Zone zone)
        {
            if (zone?.GetEntityCell(actor) == null) return null;
            foreach (var source in zone.GetReadOnlyEntities()) if (IsFreshSource(actor, zone, source)) return source;
            return null;
        }

        /// <summary>The source an escaped ID names, when it is still fresh water beside the actor; otherwise null.</summary>
        private static Entity NamedSource(Entity actor, Zone zone, string escapedId)
        {
            var source = WorldResourceActions.ExactGround(zone, escapedId);
            return source != null && IsFreshSource(actor, zone, source) ? source : null;
        }

        /// <summary>Whether <paramref name="source"/> is fresh water the actor could draw right now: beside (or under) the actor, not a creature or a carried thing, and a pool of unmixed water with some left, a usable well with water, or a spring.</summary>
        internal static bool IsFreshSource(Entity actor, Zone zone, Entity source, bool requireWater = true)
        {
            if (source == null || !WorldResourceActions.ActorCurrent(actor, zone)) return false;
            if (SpatialQuery.Distance(zone, actor, source) > 1 || source.HasTag("Creature")
                || source.GetPart<PhysicsPart>()?.Takeable == true
                || source.GetPart<PhysicsPart>()?.InInventory != null
                || source.GetPart<PhysicsPart>()?.Equipped != null) return false;
            // A pool supplies quantity, not permission to bypass its well's
            // structural fault, source condition or existing water refusal.
            var well = source.GetPart<WellPart>();
            if (well != null && (!WellDrinkingService.SourceAvailable(well, zone, requireWater) || TentRightOath.RefusesWater(actor, zone))) return false;
            // A finite pool takes precedence over terrain's renewing coating.
            var pool = source.GetPart<LiquidPoolPart>();
            if (pool != null) return pool.ParentEntity == source && pool.LiquidId == "water" && (!requireWater || pool.Volume > 0) && LiquidSourcePhase.CanDrawWater(zone, source) && LiquidSourceSafety.IsUnmixedSource(zone, source, "water");
            if (well != null) return true;
            // Vapor can wet the tile. Direct filling needs liquid to draw.
            var material = source.GetPart<MaterialPart>();
            if (material?.MaterialID == "Steam" || material?.HasMaterialTag("Vapor") == true) return false;
            var spring = source.GetPart<TileStateSourcePart>();
            return spring?.ParentEntity == source && spring.Coating == "water" && spring.CoatingTurns > 0
                && LiquidSourcePhase.CanDrawWater(zone, source) && LiquidSourceSafety.IsUnmixedSource(zone, source, "water");
        }
        private static bool Reject(Entity actor, Entity vessel, string command, string reason, string message)
        {
            MessageLog.Add(message);
            Diag.Record("event", command == DrinkFlaskCommand ? "FlaskDrinkRejected" : "WaterskinRejected",
                actor, vessel, new { command, reason });
            return false;
        }
    }
}
