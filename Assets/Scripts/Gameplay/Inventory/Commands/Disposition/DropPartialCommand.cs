namespace CavesOfOoo.Core.Inventory.Commands
{
    public sealed class DropPartialCommand : IInventoryCommand
    {
        private readonly Entity _item;
        private readonly int _count;

        public string Name => "DropPartial";

        public DropPartialCommand(Entity item, int count)
        {
            _item = item;
            _count = count;
        }

        public InventoryValidationResult Validate(InventoryContext context)
        {
            if (context == null || context.Actor == null)
            {
                return InventoryValidationResult.Invalid(
                    InventoryValidationErrorCode.InvalidActor,
                    "Partial drop requires a valid actor.");
            }

            if (context.Zone == null)
            {
                return InventoryValidationResult.Invalid(
                    InventoryValidationErrorCode.InvalidZone,
                    "Partial drop requires a valid zone.");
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
                    "Partial drop requires a valid item.");
            }

            if (_count <= 0)
            {
                return InventoryValidationResult.Invalid(
                    InventoryValidationErrorCode.BlockedByRule,
                    "Drop count must be positive.");
            }

            if (LocalPorterReservationPart.Blocks(_item))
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
            if (!transaction.TryClaim(_item, actor, Name))
                return InventoryCommandResult.Fail(InventoryCommandErrorCode.ExecutionFailed, "Item transfer is already in progress.");

            var stacker = _item.GetPart<StackerPart>();
            if (stacker == null || _count >= stacker.StackCount)
            {
                // Fallback to normal drop behavior.
                return new DropCommand(_item).Execute(context, transaction);
            }

            var cell = zone.GetEntityCell(actor);
            if (cell == null)
            {
                return InventoryCommandResult.Fail(
                    InventoryCommandErrorCode.ExecutionFailed,
                    "Actor has no valid position to drop items.");
            }

            var source = InventoryTransferSnapshot.Capture(context.Inventory);
            transaction.Do(apply: null, undo: source.Restore);
            Entity split = null;
            if (!source.Apply(() => (split = stacker.SplitStack(_count)) != null))
            {
                return InventoryCommandResult.Fail(
                    InventoryCommandErrorCode.ExecutionFailed,
                    "Could not split stack for partial drop.");
            }

            context.Inventory.RefreshHandlingCarryPenalty();
            if (!zone.AddEntity(split, cell.X, cell.Y, cell.Level))
            {
                MessageLog.Add("There is no room to drop that here.");
                DispositionDiagnostics.Record(context, _item, Name, _count, zone.ZoneID, "ground_placement_refused");
                return InventoryCommandResult.Fail(InventoryCommandErrorCode.ExecutionFailed,
                    "Ground placement refused.");
            }
            transaction.Do(
                apply: null,
                undo: () => zone.RemoveEntity(split));
            if (split.BlueprintName == "PeatlanternCup")
                transaction.AfterCommit(() => EntityVisualHooks.EmitTool(actor,zone,cell,ToolGesture.PlaceLantern));

            MessageLog.Add($"{actor.GetDisplayName()} drops {split.GetDisplayName()}.");
            DispositionDiagnostics.Record(context, _item, Name, _count, zone.ZoneID);
            return InventoryCommandResult.Ok();
        }
    }
}
