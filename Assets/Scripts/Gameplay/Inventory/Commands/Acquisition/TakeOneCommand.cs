using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Storylets;

namespace CavesOfOoo.Core.Inventory.Commands
{
    /// <summary>Takes one loose unit while leaving its source stack in place.</summary>
    public sealed class TakeOneCommand : IInventoryCommand, IInventoryAudioItem
    {
        private readonly Entity _item, _holder, _grounded;
        private readonly string _itemId, _sourceId;
        private readonly PhysicsPart _physics;
        private readonly StackerPart _stack;
        private readonly int _quantity;
        private readonly ContainerPart _container;
        private readonly List<Entity> _contents;
        private readonly Cell _cell;

        public string Name => "TakeOne";
        public Entity AudioItem => _item;

        public TakeOneCommand(Entity item, Entity sourceContainer = null)
        {
            _item = item;
            _holder = sourceContainer;
            _grounded = sourceContainer ?? item;
            _itemId = item?.ID;
            _sourceId = _grounded?.ID;
            _physics = item?.GetPart<PhysicsPart>();
            _stack = item?.GetPart<StackerPart>();
            _quantity = _stack?.StackCount ?? 0;
            _container = sourceContainer?.GetPart<ContainerPart>();
            _contents = _container?.Contents;
            _cell = _grounded?.SpatialZone?.GetEntityCell(_grounded);
        }

        public static bool CanOffer(Entity actor, Zone zone, Entity item, Entity sourceContainer = null)
        {
            if (item?.GetPart<StackerPart>() is not { StackCount: > 1 }) return false;
            return new TakeOneCommand(item, sourceContainer).Validate(new InventoryContext(actor, zone)).IsValid;
        }

        public InventoryValidationResult Validate(InventoryContext context)
        {
            var zone = context?.Zone ?? context?.Actor?.SpatialZone;
            if (_quantity <= 1 || !SourceCurrent(context, zone, _quantity) || !HandlingService.CanLift(context.Actor, _item, out _))
                return InventoryValidationResult.Invalid(InventoryValidationErrorCode.BlockedByRule,
                    "You cannot take one from that stack.");
            return Fits(context.Inventory, UnitWeight()) ? InventoryValidationResult.Valid()
                : InventoryValidationResult.Invalid(InventoryValidationErrorCode.OverWeightLimit,
                    "One unit would put you over your carry limit.");
        }

        public InventoryCommandResult Execute(InventoryContext context, InventoryTransaction transaction)
        {
            var validation = Validate(context);
            if (!validation.IsValid) return InventoryCommandResult.ValidationFailure(validation);
            var actor = context.Actor;
            var zone = context.Zone ?? actor.SpatialZone;
            var pack = context.Inventory;
            var packObjects = pack.Objects;
            var actorCell = zone.GetEntityCell(actor);
            int weight = UnitWeight();
            bool Current(int quantity) => zone.GetEntityCell(actor) == actorCell && pack.Objects == packObjects
                && SourceCurrent(context, zone, quantity) && UnitWeight() == weight;
            bool CanStart() => Current(_quantity) && HandlingService.CanLift(actor, _item, out _) && Fits(pack, weight);

            if (!transaction.TryClaim(_item, actor, Name) || _holder != null && !transaction.TryClaim(_holder, actor, Name))
                return Fail("transfer_in_progress", "That stack is already being moved.");
            if (_holder == null && (!PickupCommand.Notify("BeforePickup", actor, actor, _item) || !CanStart()
                || !PickupCommand.Notify("BeforeBeingPickedUp", _item, actor, _item)))
                return Fail("pickup_cancelled", "Pickup was cancelled or the stack changed.");
            if (!CanStart()) return Fail("source_changed", "The stack changed. Select it again.");

            // Clone before spending the unit so Part initialization cannot authorize an old selection.
            var unit = _item.CloneForStack();
            var unitStack = unit.GetPart<StackerPart>();
            if (unitStack?.ParentEntity != unit || unit.GetPart<PhysicsPart>() is not { Takeable: true } unitPhysics
                || unitPhysics.ParentEntity != unit || unitPhysics.Solid || unitPhysics.InInventory != null || unitPhysics.Equipped != null
                || unit.SpatialZone != null || unit.BlueprintName != _item.BlueprintName || string.IsNullOrEmpty(unit.ID)
                || unit.ID == _itemId || !EligibleLooseStock(unit) || !unitStack.CanSplit()
                || !StorageLabels.SameStackLabel(_item, unit) || !CanStart() || !transaction.TryClaim(unit, actor, Name))
                return Fail("source_changed", "The stack changed. Select it again.");
            unitStack.StackCount = 1;
            if (InventoryPart.GetItemWeight(unit) != weight)
                return Fail("weight_changed", "The unit's weight changed. Select the stack again.");

            var gathering = LocalGatheringClaims.CaptureTake(actor, _item, zone, _holder);
            var progress = ConnectedSpreadProgress.CaptureTransfer(actor, _item, zone, _holder);
            var clay = new ConnectedClayProvenance.Snapshot(_item);
            transaction.Do(null, () =>
            {
                _stack.StackCount = _quantity;
                clay.Restore(_item);
                unitStack.StackCount = 0;
            });
            _stack.StackCount--;
            ConnectedClayProvenance.Split(_item, unit, 1);
            if (progress != null)
            {
                progress.ClayUnits &= ConnectedClayProvenance.Mask(unit, progress.Key);
                progress.Quantity = 1;
            }

            var receiving = InventoryTransferSnapshot.Capture(pack, unit);
            transaction.Do(null, receiving.Restore);
            Entity received = null;
            // Old/custom stacks can match the usual merge rules while carrying a
            // different unit weight. Keep this unit separate to preserve its mass.
            bool preserveWeight = pack.Objects.Any(candidate => candidate?.GetPart<StackerPart>() is { StackCount: > 0 } other
                && other.StackCount < other.MaxStack && Math.Max(0, HandlingService.GetWeight(candidate)) != weight
                && !MerchantStockService.ProtectsMerge(actor, candidate, unit) && other.CanStackWith(unit));
            if (!receiving.Apply(() =>
                {
                    if (!preserveWeight) return pack.AddCraftedUnitWithinCapacity(unit, out received);
                    received = unit;
                    return pack.AddRetrievedObject(unit);
                }))
                return Fail("weight_limit", "One unit would put you over your carry limit.");
            if (!receiving.ClaimChanges(transaction, actor, Name))
                return Fail("destination_in_progress", "The stack in your pack is already being moved.");
            if (!Current(_quantity - 1) || !WorldResourceActions.Carried(actor, received, single: false))
                return Fail("source_changed", "The stack changed. Select it again.");
            receiving.WatchChangedOwners(transaction);
            transaction.BeforeCommit(() => Current(_quantity - 1) && !clay.Changed(_item, 1)
                && WorldResourceActions.Carried(actor, received, single: false) && Fits(pack, 0));

            LocalGatheringClaims.RecordTake(gathering, transaction, unit);
            ConnectedSpreadProgress.RecordTransfer(progress, transaction);
            transaction.AfterCommit(() =>
            {
                ThrowingRules.OnStackChanged(_item);
                PickupCommand.Notify("Taken", unit, actor, unit);
                if (_holder == null) PickupCommand.Notify("AfterPickup", actor, actor, unit);
                string from = _holder == null ? "" : $" from the {_holder.GetDisplayName()}";
                MessageLog.Add($"You take one {InventoryPart.GetUnitDisplayName(unit)}{from}.");
                AcquisitionDiagnostics.Record(context, unit, Name, _holder?.ID ?? zone.ZoneID, 1);
            });
            return InventoryCommandResult.Ok();

            InventoryCommandResult Fail(string reason, string message) =>
                AcquisitionDiagnostics.Refuse(context, _item, Name, _holder?.ID ?? zone.ZoneID, reason, message);
        }

        private bool SourceCurrent(InventoryContext context, Zone zone, int expectedQuantity)
        {
            var actor = context?.Actor;
            var pack = context?.Inventory;
            if (pack?.ParentEntity != actor || pack?.Objects == null || actor.GetPart<InventoryPart>() != pack
                || !WorldResourceActions.ActorCurrent(actor, zone) || actor.GetPart<StatusEffectsPart>()?.IsActionBlocked() == true
                || WorldLocationContext.For(zone) is OverworldZoneManager manager && manager.ActiveZone != zone
                || _cell == null || zone.GetEntityCell(_grounded) != _cell || _grounded.ID != _sourceId
                || !WorldResourceActions.DisclosedGroundOccupant(_grounded, zone, _cell)
                || !DestructionSystem.IsWithinStrikeReach(actor, _grounded, zone) || _grounded.HasPart<DraggedPart>()
                || string.IsNullOrEmpty(_itemId) || _item.ID != _itemId || _stack?.ParentEntity != _item
                || _item.GetPart<StackerPart>() != _stack || _stack.StackCount != expectedQuantity || !_stack.CanSplit()
                || _item.Parts.Count(part => part is StackerPart) != 1 || _item.Parts.Count(part => part is PhysicsPart) != 1
                || _item.GetPart<PhysicsPart>() != _physics || _physics?.ParentEntity != _item || !_physics.Takeable
                || _physics.Solid || _physics.Equipped != null || !EligibleLooseStock(_item)
                || pack.Objects.Any(entry => SameItem(entry)) || pack.EquippedItems.Values.Any(entry => SameItem(entry))
                || pack.FindEquippedBodyPart(_item) != null) return false;

            if (_holder == null)
                return _physics.InInventory == null && _cell.Objects.Count(SameItem) == 1;

            return _container?.ParentEntity == _holder && _holder.GetPart<ContainerPart>() == _container
                && _holder.Parts.Count(part => part is ContainerPart) == 1
                && _contents != null && _container.Contents == _contents
                && !_container.IsLocked && _container.AllowsCleanAccess && _container.RepairAccessFailure(actor, zone) == null
                && !_holder.HasPart<ContainedLiquidSourcePart>() && !LocalPorterReservationPart.Blocks(_holder)
                && !_holder.HasPart<DeliveryStoragePart>() && !_holder.HasPart<PublicCargoStoragePart>()
                && !_holder.HasPart<MerchantPickupHandoffPart>() && !_holder.HasPart<LocalShipmentReceiverPart>()
                // These authored containers hold exact inputs or the one finished meal of a posted batch.
                && _holder.BlueprintName is not ("ConnectedKitchenEscrow" or "ConnectedKitchenPickup")
                && _contents.Contains(_item) && _contents.Count(SameItem) == 1
                && _physics.InInventory == _holder && _item.SpatialZone == null;
        }

        private bool SameItem(Entity other) => other == _item || other?.ID == _itemId;

        private int UnitWeight() => Math.Max(0, HandlingService.GetWeight(_item));

        private static bool Fits(InventoryPart pack, int incomingWeight)
            => pack.MaxWeight < 0 || (long)pack.GetCarriedWeight() + incomingWeight <= pack.MaxWeight;

        private static bool EligibleLooseStock(Entity item)
        {
            // Keep trade restrictions on the split unit. Only physical access,
            // individual identity and per-item state can prevent the split itself.
            if (item.HasTag("QuestItem") || item.HasTag("Quest") || item.HasTag("Unique") || item.HasTag("Essential")
                || item.HasTag("Owned") || item.HasTag("NoTake") || LocalPorterReservationPart.Blocks(item)
                || item.Properties.ContainsKey("QuestID") || item.Properties.ContainsKey("OwnerID") || item.Properties.ContainsKey("Owner")
                || item.BlueprintName == "GoldCoin" || item.HasTag("Currency") || item.HasTag("Rentable")
                || item.HasTag("Creature") || item.HasTag("RegionalSituationCargo")
                || item.HasPart<RentalPart>() || item.HasPart<RegionalCargoPart>() || item.HasPart<StillleafRegisterPart>()
                || item.HasPart<QuestStarter>() || item.HasPart<CompleteObjectiveOnTaken>() || item.HasPart<ReserveYieldPart>()
                || item.HasPart<ContainerPart>() || item.HasPart<InventoryPart>() || item.HasPart<SpatialFootprintPart>()
                || item.HasPart<ContainerLoadPart>() || item.HasPart<CargoSledPart>() || item.HasPart<SledLoadPart>()
                || item.HasPart<PackableFixturePart>() || item.HasPart<GrimoireChargePart>() || item.HasPart<KeyPart>()
                || item.HasPart<LiquidVesselPart>() || item.HasPart<WaterskinPart>() || item.HasPart<FlintStrikerPart>()
                || item.Properties.ContainsKey("KitchenBatch.Station")
                || item.GetPart<LightSourcePart>()?.Enabled == true
                || item.GetPart<StatusEffectsPart>()?.EffectCount > 0) return false;
            return true;
        }
    }
}
