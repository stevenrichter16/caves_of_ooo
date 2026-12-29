using System;
using System.Collections.Generic;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Data;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>One carried stack becomes the same quantity of cooked food atomically.</summary>
    public static class CookingService
    {
        // New opt-in stored-heat cooking contract; legacy authored stations ignore it.
        public const float MinimumFiniteCookingTemperature = 150f;
        internal const string NoReadyFire = "No usable fire within reach.";
        private const string CookAtPrefix = "CookAt|";
        private const string PortionPrefix = "CookPortion|";

        internal static bool IsPortion(string command) => command?.StartsWith(PortionPrefix, StringComparison.Ordinal) == true;

        internal static string Portion(string command, int carried, int chosen) => $"{PortionPrefix}{carried}|{chosen}|{command}";

        public static bool TryCook(Entity actor, Entity food, Zone zone, EntityFactory factory, InventoryTransaction transaction = null)
            => TryCook(actor, food, zone, factory, transaction, null);

        internal static bool TryCook(Entity actor, Entity food, Zone zone, EntityFactory factory,
            InventoryTransaction transaction, string command)
            => TryCook(actor, food, zone, factory, transaction, command, null, out _);

        // The caller may transfer cooked to its final owner before committing the same transaction.
        internal static bool TryCookOneAt(Entity actor, Entity food, Zone zone, Entity station,
            EntityFactory factory, InventoryTransaction tx, out Entity cooked)
        {
            cooked = null;
            return station != null && tx != null && !tx.ActionCommitted
                && TryCook(actor, food, zone, factory, tx, null, station, out cooked);
        }

        private static bool TryCook(Entity actor, Entity food, Zone zone, EntityFactory factory,
            InventoryTransaction transaction, string command, Entity exactStation, out Entity cooked)
        {
            cooked = null;
            bool exact = exactStation != null;
            string cookName = exact && actor != null && !actor.HasTag("Player") ? actor.GetDisplayName() : null;
            bool Fail(string reason, string message) => Reject(actor, food, reason,
                cookName == null ? message : cookName + " cannot cook right now.");
            if (CombatSystem.IsDeathHandled(actor) || (actor?.GetStat("Hitpoints") is Stat hp && hp.Value <= 0))
                return Fail("actor_dead", "You cannot cook while dead.");
            var inventory = actor?.GetPart<InventoryPart>();
            var recipe = food?.GetPart<CookablePart>();
            var stack = food?.GetPart<StackerPart>();
            var foodPhysics = food?.GetPart<PhysicsPart>();
            int carriedCount = stack?.StackCount ?? 1;
            int count = exact ? 1 : carriedCount;
            bool portion = IsPortion(command);
            if (portion)
            {
                var choice = command.Split(new[] { '|' }, 4);
                if (exact || choice.Length != 4 || !int.TryParse(choice[1], out int offered) || offered != carriedCount
                    || offered < 2 || !int.TryParse(choice[2], out count) || (count != 1 && count != offered)
                    || (choice[3] != "Cook" && !IsCookAt(choice[3])))
                    return Fail("changed_portion", "The stack changed. Choose how much to cook again.");
                command = choice[3];
            }
            int remaining = carriedCount - count;
            if (!CurrentFood(actor, food, inventory, recipe, stack, foodPhysics) || string.IsNullOrEmpty(recipe.Into)
                || carriedCount <= 0 || carriedCount > (stack?.MaxStack ?? 1))
                return Fail("unavailable_food", "You must carry a usable stack of raw food.");
            if (factory == null) return Fail("no_factory", "That food cannot be prepared right now.");
            bool selected = IsCookAt(command);
            StationProof source;
            if (exact) source = zone == null ? null : new StationProof(exactStation, zone);
            else source = selected ? FindSelectedFire(actor, zone, command) : FindStation(actor, zone, command == null);
            bool FireCurrent() => selected ? source.SelectedCurrent(actor, zone) : source.Current(actor, zone);
            if (source == null || (exact && !source.Current(actor, zone)))
                return Fail("no_fire", selected || exact ? "That fire is no longer usable." : NoReadyFire);
            Entity station = source.Owner;
            bool boundSource = selected || source.RequiresBoundSource || exact || portion;
            bool own = transaction == null;
            transaction ??= new InventoryTransaction();
            try
            {
                if (!transaction.TryClaim(actor, actor, "Cook") || !transaction.TryClaim(food, actor, "Cook")
                    || boundSource && !transaction.TryClaim(station, actor, "Cook"))
                    return Fail("in_progress", "That food is already being prepared.");
                bool FoodConsumed() => food.GetPart<CookablePart>() == recipe && recipe.ParentEntity == food
                    && food.GetPart<PhysicsPart>() == foodPhysics && foodPhysics.ParentEntity == food
                    && foodPhysics.Equipped == null && food.SpatialZone == null && food.GetPart<StackerPart>() == stack
                    && (stack == null || stack.StackCount == remaining)
                    && (remaining > 0 ? inventory.Objects.Contains(food) && foodPhysics.InInventory == actor
                        : !inventory.Objects.Contains(food) && foodPhysics.InInventory == null);
                var audio = WorldAudioUtility.TakeStation(actor, station, zone, WorldAudioCue.CookPrepare,
                    () => FireCurrent() && actor.GetPart<InventoryPart>() == inventory && FoodConsumed());
                string into = recipe.Into;
                var products = new Entity[count];
                for (int i = 0; i < count; i++)
                {
                    products[i] = factory.CreateEntity(into);
                    var output = products[i];
                    var outputPhysics = output?.GetPart<PhysicsPart>();
                    if (output?.GetPart<FoodPart>() == null || (output.GetPart<StackerPart>()?.StackCount ?? 1) != 1
                        || outputPhysics?.InInventory != null || outputPhysics?.Equipped != null
                        || (exact && (outputPhysics?.ParentEntity != output || output.SpatialZone != null)))
                        return Fail("invalid_output", "That recipe has no usable cooked food.");
                }
                // Part initialization can call gameplay. Recheck before consuming anything.
                if (!CurrentFood(actor, food, inventory, recipe, stack, foodPhysics)
                    || (stack?.StackCount ?? 1) != carriedCount || carriedCount > (stack?.MaxStack ?? 1) || recipe.Into != into
                    || CombatSystem.IsDeathHandled(actor) || (actor.GetStat("Hitpoints") is Stat currentHp && currentHp.Value <= 0)
                    || !FireCurrent())
                    return Fail("source_changed", "The food or cooking place is no longer available.");
                var receipt = InventoryTransferSnapshot.Capture(inventory, products);
                bool restored = false;
                Action restore = () =>
                {
                    if (restored) return;
                    restored = true;
                    receipt.Restore();
                };
                transaction.Do(null, restore);
                bool applied = receipt.Apply(() =>
                {
                    if (remaining > 0)
                    {
                        if (!inventory.TryStageConsumeOne(food, transaction)) return false;
                    }
                    else
                    {
                        if (!inventory.RemoveObject(food)) return false;
                        if (stack != null) stack.StackCount = 0;
                    }
                    foreach (var output in products)
                        if (!(exact ? inventory.AddRetrievedObject(output) : inventory.AddCraftedUnit(output, out _)))
                            return false;
                    return inventory.MaxWeight < 0 || inventory.GetCarriedWeight() <= inventory.MaxWeight;
                });
                if (!applied || !receipt.ClaimChanges(transaction, actor, "Cook"))
                { restore(); return Fail("capacity_or_transfer", "You cannot carry the cooked result; the raw food is unchanged."); }
                if (boundSource)
                {
                    bool StationCurrent() => FireCurrent()
                        && inventory.ParentEntity == actor && actor.GetPart<InventoryPart>() == inventory;
                    if (!FireCurrent())
                    {
                        restore();
                        return Fail("source_changed", "That fire is no longer usable.");
                    }
                    if (exact)
                    {
                        Entity result = products[0];
                        var resultStack = result.GetPart<StackerPart>();
                        string resultId = result.ID;
                        transaction.BeforeCommit(() => StationCurrent() && FoodConsumed()
                            && !CombatSystem.IsDeathHandled(actor) && !(actor.GetStat("Hitpoints") is Stat health && health.Value <= 0)
                            && result.ID == resultId && result.GetPart<StackerPart>() == resultStack
                            && (resultStack?.StackCount ?? 1) == 1);
                    }
                    else
                    {
                        receipt.WatchChangedOwners(transaction);
                        transaction.BeforeCommit(StationCurrent);
                    }
                }
                transaction.AfterCommit(()=>audio?.Publish());
                if (station.BlueprintName == "CampHearth")
                {
                    var hearth = zone.GetEntityCell(station);
                    transaction.AfterCommit(() => EntityVisualHooks.EmitTool(actor, zone, hearth, ToolGesture.CookMeal, food.BlueprintName));
                }
                transaction.AfterCommit(() => Diag.Record("event", "FoodCooked", actor, food,
                    new { from = food.BlueprintName, into, count, station = station.BlueprintName }));
                transaction.AfterCommit(() => GuidedLesson.Accomplish(actor, GuidedLesson.Supper));
                string cook = cookName == null ? "You cook " : cookName + " cooks ";
                transaction.AfterCommit(() => MessageLog.Add(cook + count + " " + InventoryPart.GetUnitDisplayName(food)
                    + (boundSource ? " over " + station.GetDisplayName() : "") + "."));
                if (own) transaction.Commit();
                if (exact) cooked = products[0];
                return true;
            }
            finally { if (own) transaction.Rollback(); }
        }
        private static bool CurrentFood(Entity actor, Entity food, InventoryPart inventory,
            CookablePart recipe, StackerPart stack, PhysicsPart physics)
        {
            return actor != null && food != null && inventory != null && inventory.ParentEntity == actor
                && ReferenceEquals(inventory, actor.GetPart<InventoryPart>()) && inventory.CanConsumeOne(food)
                && recipe != null && recipe.ParentEntity == food && ReferenceEquals(recipe, food.GetPart<CookablePart>())
                && ReferenceEquals(stack, food.GetPart<StackerPart>()) && (stack == null || stack.ParentEntity == food)
                && physics != null && physics.ParentEntity == food && ReferenceEquals(physics, food.GetPart<PhysicsPart>())
                && physics.InInventory == actor && physics.Equipped == null && food.SpatialZone == null;
        }

        /// <summary>Read the same local heat sources used when cooking commits.</summary>
        public static List<Entity> StationsBeside(Entity actor, Zone zone)
        {
            var found = new List<Entity>();
            if (actor == null || zone?.GetEntityCell(actor) == null) return found;
            foreach (var source in AuthoredBeside(actor, zone)) found.Add(source.Owner);
            foreach (var source in ImprovisedBeside(actor, zone)) found.Add(source.Owner);
            return found;
        }

        internal static IEnumerable<Entity> AuthoredFiresAt(Entity actor, Zone zone, Cell contact)
        {
            if (!WorldResourceActions.ActorCurrent(actor, zone) || contact?.ParentZone != zone
                || !VisibleContact(actor, contact)) yield break;
            foreach (var fire in contact.Occupants)
                if (fire.HasPart<CampfirePart>() && WorldResourceActions.DisclosedGroundOccupant(fire, zone, contact)
                    && new StationProof(fire, zone).Current(actor, zone)) yield return fire;
        }

        private static IEnumerable<StationProof> AuthoredBeside(Entity actor, Zone zone)
        {
            foreach (var entity in zone.GetReadOnlyEntitiesWithPart<CampfirePart>())
            {
                var source = new StationProof(entity, zone);
                if (source.Current(actor, zone)) yield return source;
            }
            foreach (var entity in zone.GetReadOnlyEntitiesWithPart<OvenSitePart>())
            {
                if (entity.HasPart<CampfirePart>()) continue;
                var source = new StationProof(entity, zone);
                if (!source.Improvised && source.Current(actor, zone)) yield return source;
            }
        }

        private static StationProof FindStation(Entity actor, Zone zone, bool allowImprovised)
        {
            if (actor == null || zone?.GetEntityCell(actor) == null) return null;
            foreach (var source in AuthoredBeside(actor, zone)) return source;
            if (allowImprovised)
                foreach (var source in ImprovisedBeside(actor, zone)) return source;
            return null;
        }

        internal static bool IsCookAt(string command) => command?.StartsWith(CookAtPrefix, StringComparison.Ordinal) == true;

        internal static string CookAt(Zone zone, Entity source)
        {
            var cell = zone.GetEntityCell(source);
            return CookAtPrefix + Uri.EscapeDataString(zone.ZoneID) + "|" + cell.X + "|" + cell.Y + "|" + Uri.EscapeDataString(source.ID);
        }

        private static StationProof FindSelectedFire(Entity actor, Zone zone, string command)
        {
            var fields = command.Split('|');
            if (fields.Length != 5 || WorldResourceActions.Decode(fields[1]) != zone?.ZoneID
                || !int.TryParse(fields[2], out int x) || !int.TryParse(fields[3], out int y)
                || zone?.GetCell(x, y, zone.LevelOf(actor)) is not Cell cell) return null;
            string id = WorldResourceActions.Decode(fields[4]);
            if (string.IsNullOrEmpty(id)) return null;
            Entity target = null;
            foreach (var entity in cell.Objects)
            {
                if (entity.ID != id) continue;
                if (target != null) return null;
                target = entity;
            }
            if (target == null) return null;
            var source = new StationProof(target, zone);
            return source.SelectedCurrent(actor, zone) ? source : null;
        }

        private static IEnumerable<StationProof> ImprovisedBeside(Entity actor, Zone zone)
        {
            if (!WorldResourceActions.ActorCurrent(actor, zone)) yield break;
            var seen = new HashSet<Entity>();
            foreach (var origin in zone.GetOccupiedCells(actor))
            {
                if (origin == null) continue;
                for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    var cell = zone.GetCell(origin.X + dx, origin.Y + dy);
                    if (cell?.IsVisible != true || !cell.Explored) continue;
                    foreach (var entity in cell.Occupants)
                    {
                        if (entity.HasPart<CampfirePart>() || !seen.Add(entity) || !entity.HasEffect<BurningEffect>()) continue;
                        var source = new StationProof(entity, zone);
                        if (source.Improvised && source.Current(actor, zone)) yield return source;
                    }
                }
            }
        }

        internal static bool HasCookingHeat(Entity owner)
        {
            var fire = owner?.GetPart<CampfirePart>();
            if (fire == null) return false;
            if (!fire.FiniteCooking) return true;
            float fuel = owner.GetPart<FuelPart>()?.FuelMass ?? 0;
            float heat = owner.GetPart<ThermalPart>()?.Temperature ?? 0;
            return !float.IsInfinity(fuel) && fuel > 0 && !float.IsInfinity(heat) && heat >= MinimumFiniteCookingTemperature;
        }

        internal static bool VisibleContact(Entity actor, Cell cell)
            => cell?.IsVisible == true && cell.Explored
                && SpatialQuery.DistanceToCell(cell.ParentZone, actor, cell.X, cell.Y) <= 1;

        // Capture the chosen source before output factories run. A different
        // adjacent station, replacement part, or moved source cannot inherit its permission.
        private sealed class StationProof
        {
            internal readonly Entity Owner;
            readonly Cell anchor;
            readonly CampfirePart campfire;
            readonly OvenSitePart oven;
            readonly RepairableSiteState workingSite;
            readonly PhysicsPart physics;
            readonly FuelPart fuel;
            readonly ThermalPart thermal;
            readonly bool finite;
            readonly BurningEffect burn;
            readonly MaterialPart material;
            readonly DestructiblePart structure;
            readonly RenderPart render;

            internal bool Improvised => campfire == null && workingSite == null;
            internal bool RequiresBoundSource => campfire == null;

            internal StationProof(Entity owner, Zone zone)
            {
                Owner = owner; anchor = zone.GetEntityCell(owner);
                campfire = owner.GetPart<CampfirePart>(); physics = owner.GetPart<PhysicsPart>();
                fuel = owner.GetPart<FuelPart>(); thermal = owner.GetPart<ThermalPart>();
                if (campfire == null)
                {
                    oven = owner.GetPart<OvenSitePart>();
                    workingSite = oven?.WorkingSite(zone);
                }
                finite = campfire != null && campfire.FiniteCooking;
                if (Improvised)
                {
                    burn = owner.GetEffect<BurningEffect>();
                    material = owner.GetPart<MaterialPart>();
                    structure = owner.GetPart<DestructiblePart>();
                    render = owner.GetPart<RenderPart>();
                }
            }

            internal bool Current(Entity actor, Zone zone)
            {
                if (zone == null || actor == null || actor.SpatialZone != zone || zone.GetEntityCell(actor) == null
                    || Owner.SpatialZone != zone || anchor == null || anchor.ParentZone != zone
                    || !ReferenceEquals(anchor, zone.GetEntityCell(Owner)) || !anchor.Objects.Contains(Owner)
                    || !ReferenceEquals(campfire, Owner.GetPart<CampfirePart>()) || physics == null || physics.ParentEntity != Owner
                    || !ReferenceEquals(physics, Owner.GetPart<PhysicsPart>()) || physics.InInventory != null || physics.Equipped != null
                    || !ReferenceEquals(fuel, Owner.GetPart<FuelPart>()) || (fuel != null && fuel.ParentEntity != Owner)
                    || !ReferenceEquals(thermal, Owner.GetPart<ThermalPart>()) || (thermal != null && thermal.ParentEntity != Owner)
                    || SpatialQuery.Distance(zone, actor, Owner) > 1) return false;
                if (workingSite != null)
                    return ReferenceEquals(oven, Owner.GetPart<OvenSitePart>()) && oven.ParentEntity == Owner
                        && ReferenceEquals(workingSite, oven.WorkingSite(zone)) && DisclosedTo(actor, zone);
                if (Improvised) return BurningSceneryCurrent(actor, zone);
                return campfire.ParentEntity == Owner && campfire.FiniteCooking == finite && HasCookingHeat(Owner);
            }

            internal bool SelectedCurrent(Entity actor, Zone zone)
            {
                if (!Current(actor, zone)) return false;
                return RequiresBoundSource || DisclosedTo(actor, zone);
            }

            private bool DisclosedTo(Entity actor, Zone zone)
            {
                if (!WorldResourceActions.ActorCurrent(actor, zone)) return false;
                foreach (var contact in zone.GetOccupiedCells(Owner))
                    if (VisibleContact(actor, contact) && WorldResourceActions.DisclosedGroundOccupant(Owner, zone, contact)) return true;
                return false;
            }

            private bool BurningSceneryCurrent(Entity actor, Zone zone)
            {
                float flame = thermal?.GetEffectiveFlameTemperature() ?? float.NaN;
                if (!WorldResourceActions.Nearby(actor, Owner, zone) || Owner == actor || physics.Takeable
                    || Owner.HasTag("Creature") || Owner.HasPart<BrainPart>() || Owner.HasPart<CorpsePart>()
                    || render?.ParentEntity != Owner || !ReferenceEquals(render, Owner.GetPart<RenderPart>()) || !render.Visible
                    || burn == null || burn.Owner != Owner || !ReferenceEquals(burn, Owner.GetEffect<BurningEffect>())
                    || burn.Duration < Effect.DURATION_INDEFINITE || burn.Duration == 0
                    || !Finite(burn.Intensity) || burn.Intensity <= 0 || Owner.HasEffect<SmolderingEffect>()
                    || material?.ParentEntity != Owner || !ReferenceEquals(material, Owner.GetPart<MaterialPart>())
                    || !Finite(material.Combustibility) || material.Combustibility <= 0
                    || !ReferenceEquals(structure, Owner.GetPart<DestructiblePart>())
                    || structure != null && (structure.ParentEntity != Owner || structure.Gone || structure.IsDestroyed)
                    || !Finite(flame) || !Finite(thermal.Temperature)
                    || thermal.Temperature < Math.Max(MinimumFiniteCookingTemperature, flame)
                    || fuel != null && (!Finite(fuel.FuelMass) || fuel.FuelMass <= 0)) return false;
                foreach (var cell in zone.GetOccupiedCells(Owner))
                    if (VisibleContact(actor, cell)) return true;
                return false;
            }
            static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
        }
        private static bool Reject(Entity actor, Entity food, string reason, string message)
        { MessageLog.Add(message); Diag.Record("event", "CookingRejected", actor, food, new { reason }); return false; }
    }
}
