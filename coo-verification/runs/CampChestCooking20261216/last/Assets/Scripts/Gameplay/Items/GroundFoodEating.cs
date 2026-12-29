using System;
using System.Globalization;
using System.Linq;
using CavesOfOoo.Concerns;
using CavesOfOoo.Core.Anatomy;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Storylets;

namespace CavesOfOoo.Core
{
    internal enum ConsumptionOrigin { Pack, Ground, CarriedStorage }

    internal interface IFoodServing
    {
        string ServingKey();
        void ApplyPaidServing(Entity actor, Zone zone, Random rng, ConsumptionOrigin origin);
    }

    internal static class FoodServing
    {
        internal static bool ValidHealing(string dice) => string.IsNullOrEmpty(dice) || DiceRoller.TryGetHealingRange(dice, out _, out _);

        internal static string Key(params object[] fields) => string.Join("|", fields.Select(field =>
            Uri.EscapeDataString(Convert.ToString(field, CultureInfo.InvariantCulture) ?? "")));
    }

    /// <summary>Consume one physical portion where it lies, through the normal food effects.</summary>
    internal static class GroundFoodEating
    {
        private const string Action = "EatGroundFood";
        private const string Prefix = Action + "|";

        internal static bool IsCommand(string command) => command?.StartsWith(Prefix, StringComparison.Ordinal) == true;

        internal static void AddChoice(Entity actor, Part food, InventoryActionList actions)
        {
            if (actions == null) return;
            var zone = actor?.SpatialZone;
            string quote = Quote(actor, food, zone, out _, out _, out _);
            if (quote != null)
                actions.AddActionWithHint(Action, "eat one here", quote, "Eat one portion without putting it in your pack.",
                    'e', 20, time: ActionTime.OneAction).AtVisibleEntity(zone, food.ParentEntity);
        }

        internal static bool TryStage(Part food, GameEvent e, string command)
        {
            var actor = e.GetParameter<Entity>("Actor");
            var zone = e.GetParameter<Zone>("Zone") ?? actor?.SpatialZone;
            var transaction = e.GetParameter<InventoryTransaction>("InventoryTransaction");
            var item = food.ParentEntity;
            var expected = Quote(actor, food, zone, out var cell, out int quantity, out var claim);
            if (expected == null || command != expected || transaction == null
                || !transaction.TryClaimAction(actor) || !transaction.TryClaim(actor, actor, Action)
                || !transaction.TryClaim(item, actor, Action)) return false;

            var physics = item.GetPart<PhysicsPart>();
            var stack = item.GetPart<StackerPart>();
            var parts = item.Parts.ToArray();
            var actorCell = zone.GetEntityCell(actor);
            bool removed = false;
            bool Current() => item.GetPart<PhysicsPart>() == physics && item.GetPart<StackerPart>() == stack
                && item.Parts.SequenceEqual(parts)
                && zone.GetEntityCell(actor) == actorCell && zone.GetEntityCell(item) == cell
                && command == Quote(actor, food, zone, out _, out _, out var currentClaim)
                && currentClaim?.Claim == claim?.Claim && currentClaim?.Marker == claim?.Marker;
            transaction.BeforeCommit(Current);
            transaction.ApplyAtCommit(() =>
            {
                if (quantity == 1 && !(removed = zone.RemoveEntity(item)))
                    throw new InvalidOperationException("The food is no longer on the ground.");
                if (stack != null) stack.StackCount = quantity - 1;
            }, () =>
            {
                if (stack != null) stack.StackCount = quantity;
                if (removed) zone.AddEntity(item, cell.X, cell.Y);
            });

            var rng = e.GetParameter<Random>("Random");
            transaction.AfterCommit(() =>
            {
                if (!removed) ThrowingRules.OnStackChanged(item);
                if (!CombatSystem.IsDeathHandled(actor) && actor.GetStatValue("Hitpoints") > 0)
                    ((IFoodServing)food).ApplyPaidServing(actor, zone, rng, ConsumptionOrigin.Ground);
                ZoneRenderHooks.MarkCellDirty(cell, "GroundFoodEaten");
            });
            // Any uneaten portions remain in their original gathering reserve.
            if (quantity == 1) LocalGatheringClaims.RecordTake(claim, transaction);
            return true;
        }

        private static string Quote(Entity actor, Part food, Zone zone, out Cell cell, out int quantity,
            out LocalGatheringClaims.Receipt claim)
        {
            cell = null;
            quantity = 0;
            claim = null;
            var item = food?.ParentEntity;
            if (string.IsNullOrEmpty(actor?.ID) || !WorldResourceActions.Nearby(actor, item, zone)
                || actor.GetStatValue("Hitpoints") <= 0
                || actor.GetPart<StatusEffectsPart>()?.IsActionBlocked() == true
                || WorldLocationContext.For(zone) is OverworldZoneManager manager && manager.ActiveZone != zone
                || food is not IFoodServing serving || !item.Parts.Contains(food)
                || item.Parts.Count(part => part is IFoodServing) != 1
                || !IsLooseEdibleStock(item) || item.GetPart<PhysicsPart>() is not { Takeable: true, Solid: false }) return null;
            cell = zone.GetEntityCell(item);
            if (!WorldResourceActions.DisclosedGroundOccupant(item, zone, cell) || cell.Objects.Count(entry => entry?.ID == item.ID) != 1)
                return null;
            string payload = serving.ServingKey();
            if (payload == null || MaterialProcessStock.ListedInGroundedContainer(zone, item)
                || ListedInGroundedInventory(zone, item)) return null;
            if (item.GetPart<ReserveYieldPart>() is { Released: false })
            {
                claim = LocalGatheringClaims.CaptureTake(actor, item, zone);
                if (claim?.Allowed != true) return null;
            }
            var stack = item.GetPart<StackerPart>();
            quantity = stack?.StackCount ?? 1;
            if (quantity <= 0 || stack != null && stack.ParentEntity != item) return null;

            var origin = zone.GetEntityCell(actor);
            return Prefix + FoodServing.Key(actor.ID, item.ID, zone.ZoneID, WorldLocationContext.For(zone)?.Exploration?.WorldKey,
                origin.X, origin.Y, cell.X, cell.Y, quantity, payload);
        }

        internal static bool ListedInGroundedInventory(Zone zone, Entity item)
        {
            string id = item.ID;
            bool Matches(Entity entry) => entry == item || !string.IsNullOrEmpty(id) && entry?.ID == id;
            bool ListedInBody(BodyPart slot)
            {
                if (slot == null) return false;
                if (Matches(slot.Equipped)) return true;
                if (slot.Parts != null)
                    foreach (var child in slot.Parts)
                        if (ListedInBody(child)) return true;
                return false;
            }

            foreach (var owner in zone.GetReadOnlyEntitiesWithPart<InventoryPart>())
            {
                var pack = owner.GetPart<InventoryPart>();
                if (pack?.Objects?.Any(Matches) == true || pack?.EquippedItems?.Values.Any(Matches) == true
                    || ListedInBody(owner.GetPart<Body>()?.GetBody())) return true;
            }
            return false;
        }

        internal static bool IsLooseEdibleStock(Entity item, InventoryTransaction payment = null) => item.HasTag("Item")
            && !item.HasTag("Creature") && !item.HasTag("Terrain") && !item.HasTag("Corpse")
            && !item.HasTag("Owned") && !item.HasTag("NoTake") && !item.HasTag("Quest") && !item.HasTag("QuestItem")
            && !item.HasTag("RegionalSituationCargo") && !item.HasPart<RegionalCargoPart>() && !ConcernItems.IsConsignment(item)
            && !item.HasPart<QuestStarter>() && !item.HasPart<CompleteObjectiveOnTaken>()
            && !item.Properties.ContainsKey("Owner") && !item.Properties.ContainsKey("OwnerID")
            && !item.Properties.ContainsKey("QuestID")
            && !item.HasPart<ContainerPart>() && !item.HasPart<InventoryPart>() && !item.HasPart<SpatialFootprintPart>()
            && !item.HasPart<DraggedPart>() && item.GetPart<DestructiblePart>()?.Gone != true
            && !LocalPorterReservationPart.Blocks(item)
            && (!MaterialProcessService.IsProtected(item) || payment != null && MaterialProcessService.OwnsConsumption(item, payment))
            && !ContainedLiquidSourcePart.IsRecoveryCustodyProtected(item);

    }
}
