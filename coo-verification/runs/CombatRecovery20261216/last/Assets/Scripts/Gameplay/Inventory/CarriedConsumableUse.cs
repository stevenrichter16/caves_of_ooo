using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Core.Inventory.Commands;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>Spend one food portion or medicine dose from its carried container.</summary>
    internal sealed class CarriedConsumableUse
    {
        readonly Entity actor, vessel;
        readonly Zone zone;
        readonly Cell origin;
        readonly InventoryPart pack;
        readonly ContainerPart holder;
        readonly List<Entity> contents;
        readonly PhysicsPart physics;
        readonly StackerPart stack;
        readonly TonicPart tonic;
        readonly CureTonicPart cure;
        readonly string cureEffect;
        readonly (string healing, string effect, string message, bool drink, string shell, bool noTrade) payload;
        internal string Hint => serving == null ? tonic?.SelfUseHint(actor) : null;
        readonly string itemId, vesselId;
        readonly int units;
        readonly IFoodServing serving;
        readonly Part[] foodParts;
        readonly string foodKey;
        internal const string EatCommand = "EatStoredFood";

        internal Entity Item { get; }
        internal string Command => serving == null ? TonicPart.ApplyCommand : EatCommand;
        internal string OrdinaryCommand => serving != null && serving is not TonicPart ? "Eat" : TonicPart.ApplyCommand;
        internal string Label => (serving != null ? "Eat one " : payload.drink ? "Drink one " : "Apply one ")
            + InventoryPart.GetUnitDisplayName(Item) + " (one action)";

        CarriedConsumableUse(Entity actor, Entity vessel, Entity item, Zone zone, TonicPart tonic,
            IFoodServing serving, string foodKey)
        {
            this.actor = actor;
            this.vessel = vessel;
            this.zone = zone;
            this.tonic = tonic;
            Item = item;
            origin = zone.GetEntityCell(actor);
            pack = actor.GetPart<InventoryPart>();
            holder = vessel.GetPart<ContainerPart>();
            contents = holder.Contents;
            physics = item.GetPart<PhysicsPart>();
            stack = item.GetPart<StackerPart>();
            units = stack?.StackCount ?? 1;
            itemId = item.ID;
            vesselId = vessel.ID;
            this.serving = serving;
            this.foodKey = foodKey;
            if (serving != null) foodParts = item.Parts.ToArray();
            else
            {
                cure = item.GetPart<CureTonicPart>();
                cureEffect = cure?.CureEffect;
                payload = ReadPayload();
            }
        }

        (string, string, string, bool, string, bool) ReadPayload()
            => (tonic.Healing, tonic.Effect, tonic.Message, tonic.Drink, tonic.EmptyVesselBlueprint, Item.HasTag("NoTrade"));

        static bool IsDirectMedicine(Entity item, TonicPart tonic)
        {
            if (tonic == null || tonic.GetType() != typeof(TonicPart) || tonic.ParentEntity != item
                || item.Parts.Count(part => part is TonicPart) != 1 || tonic.Duration != 0
                || tonic.IsPreparedFood || !string.IsNullOrEmpty(tonic.StatBoost)
                || item.HasPart<FoodPart>() || item.HasPart<StatusTonicPart>() || item.HasPart<BrewItemPart>())
                return false;

            var cure = item.GetPart<CureTonicPart>();
            if (cure == null)
                return (string.IsNullOrEmpty(tonic.Effect) || tonic.Effect == "Healing")
                    && DiceRoller.TryGetHealingRange(tonic.Healing, out _, out _);

            return cure.GetType() == typeof(CureTonicPart) && cure.ParentEntity == item
                && item.Parts.Count(part => part is CureTonicPart) == 1 && cure.HasDefinedTarget
                && string.IsNullOrEmpty(tonic.Healing) && string.IsNullOrEmpty(tonic.Effect);
        }

        internal static CarriedConsumableUse Offer(Entity actor, Entity vessel, Entity item, Zone zone)
        {
            if (item == null || !CarriedStorage.CanWithdraw(actor, vessel, item, zone, out _)) return null;
            var tonic = item.GetPart<TonicPart>();
            var food = item.Parts.OfType<IFoodServing>().FirstOrDefault();
            if (food is Part foodPart && foodPart.ParentEntity == item && item.Parts.Count(part => part is IFoodServing) == 1
                && FoodAvailable(actor, vessel, item) && food.ServingKey() is string key)
            {
                var meal = new CarriedConsumableUse(actor, vessel, item, zone, null, food, key);
                return meal.NoOtherCopy() ? meal : null;
            }
            if (!IsDirectMedicine(item, tonic)) return null;
            var offer = new CarriedConsumableUse(actor, vessel, item, zone, tonic, null, null);
            return offer.NoOtherCopy() ? offer : null;
        }

        private static bool FoodAvailable(Entity actor, Entity vessel, Entity item)
            => actor.GetStatValue("Hitpoints") > 0 && !LocalPorterReservationPart.Blocks(vessel)
                && !MaterialProcessService.IsProtected(vessel) && GroundFoodEating.IsLooseEdibleStock(item)
                && item.GetPart<ReserveYieldPart>() is not { Released: false };

        internal InventoryCommandResult Execute()
            => InventorySystem.ExecuteCommand(new PerformInventoryActionCommand(this), actor, zone);

        bool ExactContainer() => vessel.ID == vesselId && vessel.GetPart<ContainerPart>() == holder
            && holder.ParentEntity == vessel && holder.Contents == contents;

        bool ExactItem() => Item.ID == itemId && Item.GetPart<PhysicsPart>() == physics
            && physics.ParentEntity == Item && physics.Equipped == null && Item.SpatialZone == null
            && Item.GetPart<StackerPart>() == stack && (stack == null || stack.ParentEntity == Item);

        bool NoOtherCopy()
        {
            bool Matches(Entity item) => item == Item || item?.ID == itemId;
            return !pack.Objects.Any(Matches) && !pack.EquippedItems.Values.Any(Matches)
                && pack.FindEquippedBodyPart(Item) == null && !zone.GetReadOnlyEntities().Any(Matches)
                && !pack.Objects.Where(owner => owner != vessel)
                    .Any(owner => owner?.GetPart<ContainerPart>()?.Contents?.Any(Matches) == true)
                && !zone.GetReadOnlyEntitiesWithPart<ContainerPart>()
                    .Any(owner => owner != vessel && owner.GetPart<ContainerPart>().Contents?.Any(Matches) == true)
                && (serving == null || !GroundFoodEating.ListedInGroundedInventory(zone, Item));
        }

        bool InHolder() => physics.InInventory == vessel
            && contents.Count(item => item == Item || item?.ID == itemId) == 1 && contents.Contains(Item);

        bool Ready(InventoryContext context)
            => context.Actor == actor && context.Zone == zone && context.Inventory == pack
                && actor.GetPart<InventoryPart>() == pack && CarriedStorage.ActorCurrent(actor, zone)
                && zone.GetEntityCell(actor) == origin && ExactContainer() && ExactItem()
                && CarriedStorage.TryBrowse(actor, vessel, out var current) && current == holder
                && PayloadCurrent() && NoOtherCopy();

        private bool PayloadCurrent()
            => serving != null
                ? FoodAvailable(actor, vessel, Item) && Item.Parts.SequenceEqual(foodParts)
                    && ((Part)serving).ParentEntity == Item && serving.ServingKey() == foodKey
                : Item.GetPart<TonicPart>() == tonic && IsDirectMedicine(Item, tonic)
                    && Item.GetPart<CureTonicPart>() == cure && cure?.CureEffect == cureEffect
                    && ReadPayload() == payload;

        internal bool CanPay(InventoryContext context)
            => Ready(context) && InHolder() && (stack?.StackCount ?? 1) == units
                && CarriedStorage.CanWithdraw(actor, vessel, Item, zone, out _);

        internal bool TryClaim(InventoryContext context, InventoryTransaction transaction)
            => CanPay(context) && transaction.TryClaimAction(actor)
                && transaction.TryClaim(actor, actor, Command)
                && transaction.TryClaim(vessel, actor, Command)
                && transaction.TryClaim(Item, actor, Command);

        internal bool TryStage(InventoryContext context, InventoryTransaction transaction)
        {
            if (!CanPay(context)) return false;
            if (serving != null) return StageFood(context, transaction);
            if (!tonic.TryPrepareEmptyVessel(zone, out var empty) || !CanPay(context)) return false;
            int index = contents.IndexOf(Item);
            bool final = units == 1;
            if (final)
            {
                if (!holder.RemoveItem(Item)) return false;
            }
            else stack.StackCount--;

            transaction.Do(null, () =>
            {
                if (actor.GetPart<InventoryPart>() == pack) pack.RefreshHandlingCarryPenalty();
            });
            transaction.Do(null, () =>
            {
                if (!ExactContainer() || !ExactItem() || actor.GetPart<InventoryPart>() != pack
                    || !NoOtherCopy()) return;
                if (!final && InHolder())
                {
                    if (stack.StackCount >= 0 && stack.StackCount < stack.MaxStack) stack.StackCount++;
                }
                else if (final && Detached() && (holder.MaxItems < 0 || contents.Count < holder.MaxItems))
                {
                    contents.Insert(Math.Min(index, contents.Count), Item);
                    physics.InInventory = vessel;
                }
            });

            bool Paid() => Ready(context) && (final ? Detached() : InHolder() && stack.StackCount == units - 1)
                && !LocalPorterReservationPart.Blocks(Item) && !MaterialProcessService.IsProtected(Item)
                && !ContainedLiquidSourcePart.IsRecoveryCustodyProtected(Item);
            transaction.BeforeCommit(Paid);
            transaction.AfterCommit(() =>
            {
                pack.RefreshHandlingCarryPenalty();
                Diag.Record("event", "ItemUnitConsumed", actor: actor, target: Item,
                    payload: new { blueprint = Item.BlueprintName, quantityBefore = units, quantityAfter = units - 1 });
                TonicPart.ReturnEmptyVessel(pack, empty);
                tonic.ApplyPaidStoredUse(actor, zone);
            });
            return Paid();
        }

        private bool StageFood(InventoryContext context, InventoryTransaction transaction)
        {
            int index = -1;
            bool removed = false;
            // Complete the exact payment only once inventory observers have finished.
            // An observer can move the meal or change its quantity independently.
            transaction.BeforeCommit(() => CanPay(context));
            transaction.ApplyAtCommit(() =>
            {
                if (units > 1) stack.StackCount--;
                else
                {
                    index = contents.IndexOf(Item);
                    if (!(removed = holder.RemoveItem(Item)))
                        throw new InvalidOperationException("The selected food left its storage.");
                }
            }, () =>
            {
                if (units > 1) stack.StackCount = units;
                else if (removed)
                {
                    contents.Insert(index, Item);
                    physics.InInventory = vessel;
                }
            });
            transaction.AfterCommit(() =>
            {
                pack.RefreshHandlingCarryPenalty();
                Diag.Record("event", "ItemUnitConsumed", actor: actor, target: Item, payload: new
                {
                    blueprint = Item.BlueprintName, quantityBefore = units, quantityAfter = units - 1, storage = vessel.ID
                });
                if (!CombatSystem.IsDeathHandled(actor) && actor.GetStatValue("Hitpoints") > 0)
                    serving.ApplyPaidServing(actor, zone, null, ConsumptionOrigin.CarriedStorage);
            });
            return true;
        }

        bool Detached() => physics.InInventory == null && (stack?.StackCount ?? 1) == units
            && !contents.Any(item => item == Item || item?.ID == itemId);
    }
}
