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

            // Initializers can complete independent work. Do not include those
            // changes in the receipt for this command's later quantity debit.
            StackerPart.PreparedSplit prepared;
            try { prepared = stacker.PrepareSplit(_count); }
            finally
            {
                if (context.Inventory.ParentEntity == actor && actor.GetPart<InventoryPart>() == context.Inventory)
                    context.Inventory.RefreshHandlingCarryPenalty();
            }
            if (prepared.Unit == null || _item.GetPart<StackerPart>() != stacker
                || context.Inventory.ParentEntity != actor || actor.GetPart<InventoryPart>() != context.Inventory
                || zone.GetEntityCell(actor) != cell || !Validate(context).IsValid)
                return InventoryCommandResult.Fail(InventoryCommandErrorCode.ExecutionFailed,
                    "The item or its owner changed while preparing the partial drop.");

            var source = InventoryTransferSnapshot.Capture(context.Inventory);
            transaction.Do(apply: null, undo: source.Restore);
            var split = prepared.Unit;
            if (!transaction.TryClaim(split, actor, Name))
                return InventoryCommandResult.Fail(InventoryCommandErrorCode.ExecutionFailed,
                    "The prepared item is already being transferred.");
            if (!source.Apply(prepared.Apply))
            {
                return InventoryCommandResult.Fail(
                    InventoryCommandErrorCode.ExecutionFailed,
                    "Could not split stack for partial drop.");
            }

            context.Inventory.RefreshHandlingCarryPenalty();
            if (!zone.AddEntity(split, cell.X, cell.Y))
            {
                MessageLog.Add("There is no room to drop that here.");
                DispositionDiagnostics.Record(context, _item, Name, _count, zone.ZoneID, "ground_placement_refused");
                return InventoryCommandResult.Fail(InventoryCommandErrorCode.ExecutionFailed,
                    "Ground placement refused.");
            }
            transaction.Do(
                apply: null,
                undo: () => zone.RemoveEntity(split));

            MessageLog.Add($"{actor.GetDisplayName()} drops {split.GetDisplayName()}.");
            DispositionDiagnostics.Record(context, _item, Name, _count, zone.ZoneID);
            return InventoryCommandResult.Ok();
        }
    }
}
