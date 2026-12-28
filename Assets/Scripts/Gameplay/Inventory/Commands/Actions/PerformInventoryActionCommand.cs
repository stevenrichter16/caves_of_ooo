using System.Collections.Generic;

namespace CavesOfOoo.Core.Inventory.Commands
{
    public sealed class PerformInventoryActionCommand : IInventoryCommand
    {
        private readonly Entity _item;
        private readonly Cell _worldToolCell;
        // An optional, invocation-local channel for a short reply from an action.
        // The part that owns the transaction supplies its actual committed outcome.
        internal System.Action<string> OnConfirmation { get; set; }
        // Optional reader for an explicit world-menu read. The owning part
        // supplies a snapshot only after the command has committed.
        internal System.Action<AnnouncementDocument> OnReading { get; set; }
        // "Craft with" can select a second physical copy, or a secondary
        // ingredient rather than the item that supplied the menu row.
        internal Entity SelectedGearIngredient { get; set; }
        private readonly string _actionCommand;
        private readonly CarriedConsumableUse _storedConsumable;

        private readonly ReadableDocumentPart.StoredRead _storedRead;

        internal PerformInventoryActionCommand(Entity item, ReadableDocumentPart.StoredRead read)
            : this(item, "ReadDocument") => _storedRead = read;

        public string Name => "PerformInventoryAction";

        public PerformInventoryActionCommand(Entity item, string actionCommand, Cell worldToolCell = null)
        {
            _worldToolCell = worldToolCell;
            _item = item;
            _actionCommand = actionCommand;
        }

        internal PerformInventoryActionCommand(CarriedConsumableUse storedConsumable)
            : this(storedConsumable.Item, storedConsumable.Command)
        {
            _storedConsumable = storedConsumable;
        }

        public InventoryValidationResult Validate(InventoryContext context)
        {
            if (context == null || context.Actor == null)
            {
                return InventoryValidationResult.Invalid(
                    InventoryValidationErrorCode.InvalidActor,
                    "Perform action requires a valid actor.");
            }

            if (_item == null)
            {
                return InventoryValidationResult.Invalid(
                    InventoryValidationErrorCode.InvalidItem,
                    "Perform action requires a valid item.");
            }

            if (string.IsNullOrEmpty(_actionCommand))
            {
                return InventoryValidationResult.Invalid(
                    InventoryValidationErrorCode.BlockedByRule,
                    "Action command is empty.");
            }

            // A carried/equipped alias is not a valid action source. Reject it
            // before snapshot rollback can try to unequip it into its own stack.
            var inventory = context.Inventory;
            if (inventory?.Objects.Contains(_item) == true
                && (_item.GetPart<PhysicsPart>()?.Equipped != null
                    || inventory.EquippedItems.ContainsValue(_item)
                    || inventory.FindEquippedBodyPart(_item) != null))
            {
                return InventoryValidationResult.Invalid(InventoryValidationErrorCode.InvalidItem,
                    "The item's carried and equipped locations disagree.");
            }

            return _storedConsumable == null || _storedConsumable.CanPay(context)
                ? InventoryValidationResult.Valid()
                : InventoryValidationResult.Invalid(InventoryValidationErrorCode.BlockedByRule,
                    "The selected item or its storage changed.");
        }

        public InventoryCommandResult Execute(InventoryContext context, InventoryTransaction transaction)
        {
            var actor = context.Actor;
            var zone = context.Zone;
            if (_storedConsumable != null && !_storedConsumable.TryClaim(context, transaction)
                || _storedRead != null && !_storedRead.Claim(context, transaction))
                return InventoryCommandResult.Fail(InventoryCommandErrorCode.ExecutionFailed,
                    "The selected item or its storage is already in use.");

            // Native water commands own quantity/effect deltas. A skin action
            // moves no custody; blanket stats/item restoration would erase an
            // independent injury or pull a forced drop back into the pack.
            var well = _item.GetPart<WellPart>();
            bool wellStatReceipt = WellDrinkingService.IsDrinkCommand(_actionCommand) && well?.ParentEntity == _item;
            bool skinReceipt = WaterVesselService.IsWaterCommand(_actionCommand) && _item.GetPart<WaterskinPart>()?.ParentEntity == _item;
            bool coolingReceipt = LiquidVesselService.OwnsCoolingReceipt(_item,_actionCommand);
            bool bakeReceipt = LiquidSettlingPart.OwnsBakeReceipt(_item,_actionCommand);
            bool wellFlaskReceipt = WellFlaskFilling.OwnsReceipt(_item,_actionCommand);
            bool rainReceipt = RainCollectorPart.OwnsReceipt(_item, _actionCommand);
            bool oilFuelReceipt = VesselTorchRefueling.OwnsReceipt(_item, _actionCommand);
            bool partReceipt = false, notifyAfterCommit = false;
            foreach (var part in _item.Parts)
                if (part?.ParentEntity == _item && part is IInventoryActionReceiptOwner owner && owner.OwnsInventoryReceipt(_actionCommand))
                {
                    partReceipt = true;
                    notifyAfterCommit = owner is IPostCommitInventoryActionNotification notification
                        && notification.NotifyAfterCommit(_actionCommand);
                    break;
                }
            var snapshot = _storedConsumable != null || skinReceipt || coolingReceipt || bakeReceipt
                || wellFlaskReceipt || rainReceipt || oilFuelReceipt || partReceipt || PortableKindling.IsPackCommand(_actionCommand)
                ? null : CaptureSnapshot(context, _item, wellStatReceipt);
            if (snapshot != null)
            {
                transaction.Do(
                    apply: null,
                    undo: () =>
                    {
                        if (!transaction.HasItemActionRollback(_item, _actionCommand))
                            RestoreSnapshot(context, snapshot);
                    });
            }

            // Fire BeforeInventoryAction on actor (can veto).
            var before = GameEvent.New("BeforeInventoryAction");
            before.SetParameter("Actor", (object)actor);
            before.SetParameter("Item", (object)_item);
            before.SetParameter("Command", _actionCommand);
            if (!actor.FireEventAndRelease(before))
            {
                return InventoryCommandResult.Fail(
                    InventoryCommandErrorCode.ExecutionFailed,
                    $"Inventory action '{_actionCommand}' was cancelled.");
            }

            // Exact loose-material actions also work on pre-existing save Parts.
            // They retain the same before/after veto and transaction boundary.
            bool nativeUtility = CombatUtilityActions.IsCommand(_actionCommand);
            bool handled;
            if (_storedConsumable != null)
                handled = _storedConsumable.TryStage(context, transaction);
            else if (nativeUtility)
                handled = CombatUtilityActions.TryAct(actor, _item, zone, _actionCommand, transaction, SelectedGearIngredient);
            else
            {
                // Fire InventoryAction on the item.
                var actionEvent = GameEvent.New("InventoryAction");
                actionEvent.SetParameter("Actor", (object)actor);
                actionEvent.SetParameter("Item", (object)_item);
                actionEvent.SetParameter("Command", _actionCommand);
                if (_worldToolCell != null) actionEvent.SetParameter("WorldToolCell", (object)_worldToolCell);
                if (_storedRead != null) actionEvent.SetParameter("StoredRead", (object)_storedRead);
                if (OnConfirmation != null) actionEvent.SetParameter("OnConfirmation", (object)OnConfirmation);
                if (OnReading != null) actionEvent.SetParameter("OnReading", (object)OnReading);
                // Native Parts may join this command's receipt rather than commit
                // a nested transaction before AfterInventoryAction has succeeded.
                actionEvent.SetParameter("InventoryTransaction", (object)transaction);
                if (zone != null)
                    actionEvent.SetParameter("Zone", (object)zone);

                // Listeners may set actionEvent.Handled — read before release.
                handled = !_item.FireEvent(actionEvent) || actionEvent.Handled;
                actionEvent.Release();
            }
            if (!handled)
            {
                return InventoryCommandResult.Fail(
                    InventoryCommandErrorCode.ExecutionFailed,
                    $"Inventory action '{_actionCommand}' failed.");
            }

            void Notify()
            {
                var after = GameEvent.New("AfterInventoryAction");
                after.SetParameter("Actor", (object)actor);
                after.SetParameter("Item", (object)_item);
                after.SetParameter("Command", _actionCommand);
                actor.FireEventAndRelease(after);
            }
            if (notifyAfterCommit) transaction.AfterCommit(Notify);
            else Notify();

            return InventoryCommandResult.Ok();
        }

        private static ActionSnapshot CaptureSnapshot(InventoryContext context, Entity item, bool wellStatReceipt)
        {
            if (context?.Actor == null || item == null)
                return null;

            return new ActionSnapshot
            {
                ActorStats = wellStatReceipt ? null : CaptureActorStats(context.Actor),
                ItemState = CaptureItemState(context, item)
            };
        }

        private static Dictionary<string, Stat> CaptureActorStats(Entity actor)
        {
            var snapshot = new Dictionary<string, Stat>();
            if (actor?.Statistics == null)
                return snapshot;

            foreach (var kvp in actor.Statistics)
                snapshot[kvp.Key] = new Stat(kvp.Value);

            return snapshot;
        }

        private static ItemStateSnapshot CaptureItemState(InventoryContext context, Entity item)
        {
            var stacker = item.GetPart<StackerPart>();
            var physics = item.GetPart<PhysicsPart>();
            var inventory = context.Inventory;
            bool carried = inventory != null && inventory.Objects.Contains(item);

            return new ItemStateSnapshot
            {
                Item = item,
                StackCount = stacker?.StackCount,
                WasCarriedByActor = carried,
                CarriedIndex = carried ? inventory.Objects.IndexOf(item) : -1,
                EquippedState = UnequipCommand.CaptureEquippedState(context, item),
                InInventoryOwner = physics?.InInventory,
                EquippedOwner = physics?.Equipped,
                Equippable = item.GetPart<EquippablePart>(),
                AppliedEquipBonuses = item.GetPart<EquippablePart>()?.AppliedEquipBonuses,
                AppliedEquipSkillBonuses = item.GetPart<EquippablePart>()?.AppliedEquipSkillBonuses
            };
        }

        private static void RestoreSnapshot(InventoryContext context, ActionSnapshot snapshot)
        {
            if (context?.Actor == null || snapshot == null)
                return;

            RestoreItemState(context, snapshot.ItemState);
            // Stat rollback and the corresponding equipment receipt must describe
            // the same contribution after a nested equip/unequip action fails.
            var itemState = snapshot.ItemState;
            if (itemState?.Equippable != null && itemState.Item.GetPart<EquippablePart>() == itemState.Equippable)
            {
                var equippable = itemState.Equippable;
                var restored = CavesOfOoo.Skills.SkillModifiers.Replace(context.Actor,
                    CavesOfOoo.Skills.SkillModifiers.Parse(equippable.AppliedEquipSkillBonuses),
                    CavesOfOoo.Skills.SkillModifiers.Parse(itemState.AppliedEquipSkillBonuses));
                equippable.AppliedEquipSkillBonuses = CavesOfOoo.Skills.SkillModifiers.Format(restored);
                equippable.AppliedEquipBonuses = itemState.AppliedEquipBonuses;
            }
            // Skill setup/teardown can itself affect stats (for example Dodge).
            // Restore raw values last so those effects are not counted twice.
            RestoreActorStats(context.Actor, snapshot.ActorStats);
            context.Inventory?.RebaseHandlingCarryPenalty();
        }

        private static void RestoreActorStats(Entity actor, Dictionary<string, Stat> snapshot)
        {
            if (actor?.Statistics == null || snapshot == null)
                return;

            var removeKeys = new List<string>();
            foreach (var key in actor.Statistics.Keys)
            {
                if (!snapshot.ContainsKey(key))
                    removeKeys.Add(key);
            }

            for (int i = 0; i < removeKeys.Count; i++)
                actor.Statistics.Remove(removeKeys[i]);

            foreach (var kvp in snapshot)
            {
                if (!actor.Statistics.TryGetValue(kvp.Key, out var stat) || stat == null)
                {
                    actor.Statistics[kvp.Key] = new Stat(kvp.Value) { Owner = actor };
                    continue;
                }

                stat.BaseValue = kvp.Value.BaseValue;
                stat.Bonus = kvp.Value.Bonus;
                stat.Penalty = kvp.Value.Penalty;
                stat.Boost = kvp.Value.Boost;
                stat.Min = kvp.Value.Min;
                stat.Max = kvp.Value.Max;
            }
        }

        private static void RestoreItemState(InventoryContext context, ItemStateSnapshot snapshot)
        {
            if (context?.Actor == null || context.Inventory == null || snapshot?.Item == null)
                return;

            var inventory = context.Inventory;
            var item = snapshot.Item;
            var stacker = item.GetPart<StackerPart>();
            var physics = item.GetPart<PhysicsPart>();

            if (stacker != null && snapshot.StackCount.HasValue)
                stacker.StackCount = snapshot.StackCount.Value;

            if (snapshot.WasCarriedByActor)
            {
                var equippedNow = UnequipCommand.CaptureEquippedState(context, item);
                if (equippedNow.HasLocation)
                    UnequipCommand.TryForceUnequip(context, item, equippedNow);

                if (!inventory.Objects.Contains(item))
                {
                    int insertAt = snapshot.CarriedIndex;
                    if (insertAt < 0 || insertAt > inventory.Objects.Count)
                        insertAt = inventory.Objects.Count;
                    inventory.Objects.Insert(insertAt, item);
                    inventory.RefreshHandlingCarryPenalty();
                }
                else if (snapshot.CarriedIndex >= 0)
                {
                    int currentIndex = inventory.Objects.IndexOf(item);
                    if (currentIndex != snapshot.CarriedIndex)
                    {
                        inventory.Objects.RemoveAt(currentIndex);
                        int insertAt = snapshot.CarriedIndex;
                        if (insertAt < 0 || insertAt > inventory.Objects.Count)
                            insertAt = inventory.Objects.Count;
                        inventory.Objects.Insert(insertAt, item);
                        inventory.RefreshHandlingCarryPenalty();
                    }
                }

                if (physics != null)
                {
                    physics.InInventory = context.Actor;
                    physics.Equipped = null;
                }

                return;
            }

            if (snapshot.EquippedState != null && snapshot.EquippedState.HasLocation)
            {
                UnequipCommand.TryForceRestore(context, item, snapshot.EquippedState);
                return;
            }

            if (inventory.Objects.Contains(item))
                inventory.RemoveObject(item);

            var equippedNowFinal = UnequipCommand.CaptureEquippedState(context, item);
            if (equippedNowFinal.HasLocation)
                UnequipCommand.TryForceUnequip(context, item, equippedNowFinal);

            if (physics != null)
            {
                physics.InInventory = snapshot.InInventoryOwner;
                physics.Equipped = snapshot.EquippedOwner;
            }
        }

        private sealed class ActionSnapshot
        {
            public Dictionary<string, Stat> ActorStats;
            public ItemStateSnapshot ItemState;
        }

        private sealed class ItemStateSnapshot
        {
            public Entity Item;
            public int? StackCount;
            public bool WasCarriedByActor;
            public int CarriedIndex;
            public UnequipCommand.EquippedStateSnapshot EquippedState;
            public Entity InInventoryOwner;
            public Entity EquippedOwner;
            public EquippablePart Equippable;
            public string AppliedEquipBonuses;
            public string AppliedEquipSkillBonuses;
        }
    }
}
