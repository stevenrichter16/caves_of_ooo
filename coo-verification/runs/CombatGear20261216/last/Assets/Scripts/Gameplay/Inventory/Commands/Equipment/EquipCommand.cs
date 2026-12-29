using System.Collections.Generic;
using CavesOfOoo.Core.Anatomy;
using CavesOfOoo.Core.Inventory.Planning;

namespace CavesOfOoo.Core.Inventory.Commands
{
    public sealed class EquipCommand : IInventoryCommand, IInventoryAudioItem
    {
        private static readonly EquipPlanner Planner = new EquipPlanner();

        private readonly Entity _item;
        public Entity AudioItem { get; private set; }
        private readonly BodyPart _targetBodyPart;
        private readonly System.Func<Entity, bool> _validatePreparedChoice;

        public string Name => "Equip";

        public EquipCommand(Entity item, BodyPart targetBodyPart = null)
            : this(item, targetBodyPart, null)
        {
        }

        internal EquipCommand(Entity item, BodyPart targetBodyPart, System.Func<Entity, bool> validatePreparedChoice)
        {
            _item = item;
            _targetBodyPart = targetBodyPart;
            _validatePreparedChoice = validatePreparedChoice;
        }

        public InventoryValidationResult Validate(InventoryContext context)
        {
            if (context == null || context.Actor == null)
            {
                return InventoryValidationResult.Invalid(
                    InventoryValidationErrorCode.InvalidActor,
                    "Equip requires a valid actor.");
            }

            if (context.Inventory == null)
            {
                return InventoryValidationResult.Invalid(
                    InventoryValidationErrorCode.MissingInventoryPart,
                    "Actor is missing InventoryPart.");
            }

            if (_item == null)
            {
                return InventoryValidationResult.Invalid(
                    InventoryValidationErrorCode.InvalidItem,
                    "Equip requires a valid item.");
            }

            if (!context.Inventory.Contains(_item))
            {
                return InventoryValidationResult.Invalid(
                    InventoryValidationErrorCode.NotOwned,
                    "Actor does not own this item.");
            }

            if (AlreadyEquipped(context, _item))
            {
                return InventoryValidationResult.Invalid(
                    InventoryValidationErrorCode.BlockedByRule,
                    "Item is already equipped. Unequip it before choosing another slot.");
            }

            if (_item.GetPart<EquippablePart>() == null)
            {
                return InventoryValidationResult.Invalid(
                    InventoryValidationErrorCode.MissingEquippablePart,
                    "Item is not equippable.");
            }

            if (_targetBodyPart != null && context.Body == null)
            {
                return InventoryValidationResult.Invalid(
                    InventoryValidationErrorCode.MissingBodyPart,
                    "Cannot target a body part when actor has no Body.");
            }

            return InventoryValidationResult.Valid();
        }

        public InventoryCommandResult Execute(InventoryContext context, InventoryTransaction transaction)
        {
            AudioItem=null;
            return ExecuteInternal(
                context,
                transaction,
                _item,
                _targetBodyPart,
                allowDisplacements: true,
                emitPlanFailureMessage: true,
                validatePreparedChoice: _validatePreparedChoice,
                reportPrepared: prepared=>AudioItem=prepared);
        }

        internal static InventoryCommandResult ExecuteInternal(
            InventoryContext context,
            InventoryTransaction transaction,
            Entity item,
            BodyPart targetBodyPart,
            bool allowDisplacements,
            bool emitPlanFailureMessage,
            bool emitSuccessMessage = true,
            System.Func<Entity, bool> validatePreparedChoice = null,
            System.Action<Entity> reportPrepared = null,
            IReadOnlyList<BodyPart> exactParts = null)
        {
            if (context == null || context.Actor == null || context.Inventory == null)
            {
                return InventoryCommandResult.Fail(
                    InventoryCommandErrorCode.ExecutionFailed,
                    "Equip context is invalid.");
            }

            if (item == null)
            {
                return InventoryCommandResult.Fail(
                    InventoryCommandErrorCode.ExecutionFailed,
                    "Equip item is null.");
            }

            var actor = context.Actor;
            // Nested auto-equip callers enter here without this command's Validate.
            // Equipment is still owned, but must not occupy a second slot merely
            // because Inventory.Contains also includes already-worn items.
            if (AlreadyEquipped(context, item))
                return InventoryCommandResult.Fail(InventoryCommandErrorCode.ExecutionFailed,
                    "Item is already equipped. Unequip it before choosing another slot.");
            if (!transaction.TryClaim(item, actor, "Equip"))
                return InventoryCommandResult.Fail(InventoryCommandErrorCode.ExecutionFailed, "Item transfer is already in progress.");
            var equippable = item.GetPart<EquippablePart>();
            if (equippable == null)
            {
                return InventoryCommandResult.Fail(
                    InventoryCommandErrorCode.ExecutionFailed,
                    "Item is not equippable.");
            }

            Entity itemToEquip = item;
            var sourceStacker = item.GetPart<StackerPart>();
            if (sourceStacker != null && sourceStacker.StackCount > 1)
            {
                itemToEquip = sourceStacker.RemoveOne();
                if (itemToEquip == null)
                    return InventoryCommandResult.Fail(InventoryCommandErrorCode.ExecutionFailed, "The item stack cannot be separated safely.");
                transaction.TryClaim(itemToEquip, actor, "Equip"); // A fresh split belongs to this same transaction.
                var splitItem = itemToEquip;
                transaction.Do(
                    apply: null,
                    undo: () => RestoreSplitStack(context, sourceStacker, splitItem));

                equippable = itemToEquip.GetPart<EquippablePart>();
                if (equippable == null)
                {
                    return InventoryCommandResult.Fail(
                        InventoryCommandErrorCode.ExecutionFailed,
                        "Split stack item is missing EquippablePart.");
                }
            }

            var beforeEquip = GameEvent.New("BeforeEquip");
            beforeEquip.SetParameter("Actor", (object)actor);
            beforeEquip.SetParameter("Item", (object)itemToEquip);
            beforeEquip.SetParameter("Slot", equippable.Slot);
            if (!actor.FireEventAndRelease(beforeEquip))
            {
                return InventoryCommandResult.Fail(
                    InventoryCommandErrorCode.ExecutionFailed,
                    "Equip was cancelled.");
            }
            if (AlreadyEquipped(context, itemToEquip))
                return InventoryCommandResult.Fail(InventoryCommandErrorCode.ExecutionFailed,
                    "The item was equipped while preparing this action.");

            // An explicit external slot/replacement picker can reject stale
            // anatomy or displacements after veto callbacks, before any gear
            // moves. Ordinary auto/planned equip keeps its existing behavior.
            if (validatePreparedChoice != null && !validatePreparedChoice(itemToEquip))
                return InventoryCommandResult.Fail(InventoryCommandErrorCode.ExecutionFailed,
                    "The selected equipment placement changed.");

            bool equipped = context.Body != null
                ? TryEquipBodyPartAware(
                    context,
                    transaction,
                    itemToEquip,
                    targetBodyPart,
                    allowDisplacements,
                    emitPlanFailureMessage,
                    exactParts)
                : TryEquipLegacy(context, transaction, itemToEquip, equippable, allowDisplacements);

            if (!equipped)
            {
                return InventoryCommandResult.Fail(
                    InventoryCommandErrorCode.ExecutionFailed,
                    "Equip failed.");
            }

            var equippedState = UnequipCommand.CaptureEquippedState(context, itemToEquip);
            transaction.Do(
                apply: null,
                undo: () =>
                {
                    // Forced injury/death may already have completed removal.
                    // Its independently settled ownership must survive rollback.
                    if (InventorySystem.IsEquipped(actor, itemToEquip))
                        UnequipCommand.TryForceUnequip(context, itemToEquip, equippedState);
                });

            EquipBonusUtility.ApplyEquipBonuses(actor, equippable, apply: true);
            transaction.Do(
                apply: null,
                undo: () =>
                {
                    // This undo precedes the ownership undo above. If AfterEquip
                    // already forced the item off, Body also removed its bonuses.
                    if (InventorySystem.IsEquipped(actor, itemToEquip))
                        EquipBonusUtility.ApplyEquipBonuses(actor, equippable, apply: false);
                });

            if (emitSuccessMessage)
                MessageLog.Add($"{actor.GetDisplayName()} equips {itemToEquip.GetDisplayName()}.");

            var afterEquip = GameEvent.New("AfterEquip");
            afterEquip.SetParameter("Actor", (object)actor);
            afterEquip.SetParameter("Item", (object)itemToEquip);
            afterEquip.SetParameter("Slot", equippable.Slot);
            actor.FireEventAndRelease(afterEquip);

            // A post-event may complete a forced removal (for example, injury).
            // That operation already cleared ownership and reversed bonuses.
            // Preserve it without rolling back this completed equip or applying
            // a late enhancement to gear that is now carried or on the ground.
            if (!InventorySystem.IsEquipped(actor, itemToEquip))
                return InventoryCommandResult.Ok();

            // Item-enhancement on-equip hook (E.2.1). Iterates the item's
            // IItemEnhancement Parts and calls each one's OnEquipped.
            // Fires AFTER the AfterEquip event so enhancements that need
            // post-equip state (final stats, slot occupied) see a settled world.
            //
            // E.4.2 cold-eye Finding #1 fix: wrap in transaction.Do so a
            // subsequent rollback unfires the enhancement (concrete
            // enhancements' AppliedBonus eager-flag makes the undo
            // idempotent — calling OnUnequipped after OnEquipped subtracts
            // exactly what was added).
            ItemEnhancementDispatch.DispatchOnEquip(actor, itemToEquip);
            transaction.Do(
                apply: null,
                undo: () => ItemEnhancementDispatch.DispatchOnUnequip(actor, itemToEquip));

            reportPrepared?.Invoke(itemToEquip);
            return InventoryCommandResult.Ok();
        }

        private static bool AlreadyEquipped(InventoryContext context, Entity item) =>
            item?.GetPart<PhysicsPart>()?.Equipped != null
            || context.Inventory.EquippedItems.ContainsValue(item)
            || context.Inventory.FindEquippedBodyPart(item) != null;

        private static bool TryEquipBodyPartAware(
            InventoryContext context,
            InventoryTransaction transaction,
            Entity item,
            BodyPart targetBodyPart,
            bool allowDisplacements,
            bool emitPlanFailureMessage,
            IReadOnlyList<BodyPart> exactParts = null)
        {
            var actor = context.Actor;
            var inventory = context.Inventory;

            // BeforeEquip may have changed anatomy or independently filled a
            // slot. Build against that settled state, including no-displacement
            // checks and selection of another free slot when one remains.
            var plan = Planner.Build(actor, item, targetBodyPart, exactParts);
            if (!plan.IsValid)
            {
                if (emitPlanFailureMessage && !string.IsNullOrEmpty(plan.FailureReason))
                    MessageLog.Add(plan.FailureReason);
                return false;
            }

            if (!allowDisplacements && plan.Displacements.Count > 0)
                return false;

            var claimedParts = plan.ClaimedParts;
            if (claimedParts.Count == 0)
                return false;

            if (plan.Displacements.Count > 0)
            {
                // Preserve slot order. Removing one item can change a later slot,
                // so callbacks must never authorize a new occupant's removal.
                var approved = new Entity[claimedParts.Count];
                for (int i = 0; i < claimedParts.Count; i++)
                    approved[i] = claimedParts[i]._Equipped;
                var unequipped = new HashSet<Entity>();
                for (int i = 0; i < approved.Length; i++)
                {
                    var existing = approved[i];
                    if (existing == null || !unequipped.Add(existing)) continue;
                    if (claimedParts[i]._Equipped != existing) return false;
                    if (!new UnequipCommand(existing).Execute(context, transaction).Success)
                        return false;
                }

                var body = actor.GetPart<Body>();
                if (body == null || body != plan.Body) return false;
                var live = body.GetParts();
                foreach (var slot in claimedParts)
                    if (slot._Equipped != null || !live.Contains(slot)) return false;
            }

            if (claimedParts.Count == 1)
                inventory.EquipToBodyPart(item, claimedParts[0]);
            else
                inventory.EquipToBodyParts(item, claimedParts);

            return true;
        }

        private static bool TryEquipLegacy(
            InventoryContext context,
            InventoryTransaction transaction,
            Entity item,
            EquippablePart equippable,
            bool allowDisplacements)
        {
            var inventory = context.Inventory;
            string slot = equippable.Slot;

            var existing = inventory.GetEquipped(slot);
            if (existing != null)
            {
                if (!allowDisplacements)
                    return false;

                var unequipResult = new UnequipCommand(existing).Execute(context, transaction);
                if (!unequipResult.Success)
                    return false;
            }

            inventory.Equip(item, slot);
            return true;
        }

        private static void RestoreSplitStack(
            InventoryContext context,
            StackerPart sourceStacker,
            Entity splitItem)
        {
            if (sourceStacker == null || splitItem == null)
                return;

            var splitStacker = splitItem.GetPart<StackerPart>();
            if (splitStacker == null || splitStacker.StackCount <= 0)
                return;

            // A forced injury/death can move this unit out of the transaction's
            // inventory while AfterEquip runs. Preserve that independent result:
            // merging it back would duplicate the carried unit and zero its body
            // on the ground (or steal it from a different native owner).
            var physics = splitItem.GetPart<PhysicsPart>();
            if (splitItem.SpatialZone != null
                || (physics?.InInventory != null && physics.InInventory != context?.Actor)
                || (physics?.Equipped != null && physics.Equipped != context?.Actor))
                return;

            if (context?.Inventory != null)
            {
                var equippedState = UnequipCommand.CaptureEquippedState(context, splitItem);
                if (equippedState.HasLocation)
                    UnequipCommand.TryForceUnequip(context, splitItem, equippedState);

                context.Inventory.RemoveObject(splitItem);
            }

            sourceStacker.StackCount += splitStacker.StackCount;
            splitStacker.StackCount = 0;
            context?.Inventory?.RefreshHandlingCarryPenalty();
        }
    }
}
