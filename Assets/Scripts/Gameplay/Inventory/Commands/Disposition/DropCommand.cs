namespace CavesOfOoo.Core.Inventory.Commands
{
    public sealed class DropCommand : IInventoryCommand, IInventoryAudioItem
    {
        private readonly Entity _item;
        // A forced loss shares the physical transfer and rollback with Drop.
        // Only a voluntary drop makes a request of the owner or fires AfterDrop.
        private readonly System.Func<bool> _contact;
        public Entity AudioItem => _item;

        public string Name => "Drop";

        public DropCommand(Entity item)
        {
            _item = item;
        }

        internal DropCommand(Entity item, System.Func<bool> forcedContact) : this(item)
        {
            _contact = forcedContact ?? throw new System.ArgumentNullException(nameof(forcedContact));
        }

        public InventoryValidationResult Validate(InventoryContext context)
        {
            if (context == null || context.Actor == null)
            {
                return InventoryValidationResult.Invalid(
                    InventoryValidationErrorCode.InvalidActor,
                    "Drop requires a valid actor.");
            }

            if (context.Zone == null)
            {
                return InventoryValidationResult.Invalid(
                    InventoryValidationErrorCode.InvalidZone,
                    "Drop requires a valid zone.");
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
                    "Drop requires a valid item.");
            }

            if (LocalPorterReservationPart.Blocks(_item) && !CommercialLotPart.Movable(_item))
                return InventoryValidationResult.Invalid(InventoryValidationErrorCode.BlockedByRule, "That box is reserved for a delivery.");
            if (!context.Inventory.Contains(_item))
            {
                return InventoryValidationResult.Invalid(
                    InventoryValidationErrorCode.NotOwned,
                    "Actor does not own this item.");
            }

            if (context.Zone.GetEntityCell(context.Actor) == null)
            {
                return InventoryValidationResult.Invalid(
                    InventoryValidationErrorCode.BlockedByRule,
                    "Actor has no valid position to drop items.");
            }

            return InventoryValidationResult.Valid();
        }

        public InventoryCommandResult Execute(InventoryContext context, InventoryTransaction transaction)
        {
            var actor = context.Actor;
            var zone = context.Zone;
            var inventory = context.Inventory;
            if (!transaction.TryClaim(_item, actor, Name))
                return InventoryCommandResult.Fail(InventoryCommandErrorCode.ExecutionFailed, "Item transfer is already in progress.");

            var cell = zone.GetEntityCell(actor);
            bool StillHere() => cell != null && zone.GetEntityCell(actor) == cell
                && actor.GetPart<InventoryPart>() == inventory
                && _item.SpatialZone == null && (_item.GetPart<StackerPart>()?.StackCount ?? 1) > 0
                && (_contact == null || _contact());
            if (!StillHere()) return Interrupted();

            // If equipped, unequip first and register rollback to re-equip.
            var equippedState = UnequipCommand.CaptureEquippedState(context, _item);
            if (_contact != null && !equippedState.HasLocation) return Interrupted();
            if (equippedState.HasLocation)
            {
                var unequipResult = new UnequipCommand(_item, emitSuccessMessage: false).Execute(context, transaction);
                if (!unequipResult.Success)
                {
                    return InventoryCommandResult.Fail(
                        InventoryCommandErrorCode.ExecutionFailed,
                        "Unable to unequip item before drop.");
                }
            }

            if (_contact == null)
            {
                if (!StillHere()) return Interrupted();
                var beforeDrop = GameEvent.New("BeforeDrop");
                beforeDrop.SetParameter("Actor", (object)actor);
                beforeDrop.SetParameter("Item", (object)_item);
                if (!actor.FireEventAndRelease(beforeDrop))
                    return InventoryCommandResult.Fail(InventoryCommandErrorCode.ExecutionFailed, "Drop was cancelled.");
            }

            var physics = _item.GetPart<PhysicsPart>();
            if (!StillHere() || !inventory.Objects.Contains(_item) || physics?.Equipped != null
                || physics?.InInventory != null && physics.InInventory != actor)
                return Interrupted();

            var source = InventoryTransferSnapshot.Capture(inventory);
            bool marked = _item.HasPart<CommercialLotPart>();
            bool relocated = false;
            transaction.Do(apply: null, undo: () =>
            {
                if (relocated) source.RestoreExcept(new System.Collections.Generic.HashSet<Entity> { _item });
                else source.Restore();
            });
            if (!source.Apply(() => inventory.RemoveObject(_item)))
            {
                return InventoryCommandResult.Fail(
                    InventoryCommandErrorCode.ExecutionFailed,
                    "Item is not in inventory.");
            }

            if (!zone.AddEntity(_item, cell.X, cell.Y, cell.Level))
            {
                if (_contact == null) MessageLog.Add("There is no room to drop that here.");
                DispositionDiagnostics.Record(context, _item, Name, _item.GetPart<StackerPart>()?.StackCount ?? 1,
                    zone.ZoneID, "ground_placement_refused");
                return InventoryCommandResult.Fail(InventoryCommandErrorCode.ExecutionFailed,
                    "Ground placement refused.");
            }
            transaction.Do(
                apply: null,
                undo: () =>
                {
                    relocated = marked && (zone.GetEntityCell(_item) != cell || physics?.InInventory != null
                        || physics?.Equipped != null);
                    if (!relocated) zone.RemoveEntity(_item);
                });

            if (_item.BlueprintName == "PeatlanternCup")
                transaction.AfterCommit(() => EntityVisualHooks.EmitTool(actor,zone,cell,ToolGesture.PlaceLantern));
            if (_contact == null)
            {
                MessageLog.Add($"{actor.GetDisplayName()} drops {_item.GetDisplayName()}.");
                var afterDrop = GameEvent.New("AfterDrop");
                afterDrop.SetParameter("Actor", (object)actor);
                afterDrop.SetParameter("Item", (object)_item);
                actor.FireEventAndRelease(afterDrop);
            }

            DispositionDiagnostics.Record(context, _item, Name, _item.GetPart<StackerPart>()?.StackCount ?? 1, zone.ZoneID);

            return InventoryCommandResult.Ok();
        }

        private static InventoryCommandResult Interrupted() =>
            InventoryCommandResult.Fail(InventoryCommandErrorCode.ExecutionFailed, "The drop was interrupted.");
    }
}
