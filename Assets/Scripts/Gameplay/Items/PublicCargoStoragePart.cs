using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    /// <summary>Authorizes use of an adjacent, movable public stock crate.</summary>
    public sealed class PublicCargoStoragePart : Part, IDescribeState, IDescribeUse, IPostCommitInventoryActionNotification
    {
        public override string Name => "PublicCargoStorage";
        public const int CargoLimit = 24;
        const string Timber = "SalvagedTimber";
        const string TakeUnit = "TakePublicCargoUnit|";
        public ReaderScope Scope => ReaderScope.Both;
        public int Order => 24;

        public void DescribeUse(DescribeContext context, UseGuide guide)
        {
            if (ParentEntity.HasPart<CargoWreckPart>()
                || !CargoPermitPart.Allows(ParentEntity, context?.Viewer, CargoUse.Open)) return;
            guide.How.Add("Stand beside the box and press C to open or haul it. Let go before moving goods or working on the box.");
            guide.Notes.Add("Make a sled at a forge from an iron spike, two salvaged timber and two knotflax cord. Carry it to the box and choose Fit sled beneath.");
            if (ParentEntity.HasPart<CargoFittingsPart>()) guide.Notes.Add(CargoWorkService.Instructions);
        }

        public string DescribeState(DescribeContext context)
        {
            var container = ParentEntity?.GetPart<ContainerPart>();
            int packed = PackedWeight();
            if (container == null || packed < 0 || container.IsLocked
                || !CargoPermitPart.Allows(ParentEntity, context?.Viewer, CargoUse.Open)) return null;
            if (ParentEntity.HasPart<CargoWreckPart>()) return $"Wrecked cargo box. Recover the remaining {packed} lb of goods.";
            string kind = ParentEntity.HasPart<CargoPermitPart>() ? "Restricted cargo box" : "Public cargo crate";
            return $"{kind}. {packed}/{CargoCapacityRules.Limit(ParentEntity)} lb of goods, {container.Contents.Count}/{container.MaxItems} entries. "
                + "Open from beside it to take goods, or take one board from an eligible timber stack. "
                + "Put loose goods in from your pack. Set the crate down before transferring anything.";
        }

        public bool OwnsInventoryReceipt(string command) => ParentEntity?.GetPart<PublicCargoStoragePart>() == this
            && command?.StartsWith(TakeUnit, StringComparison.Ordinal) == true;

        public bool NotifyAfterCommit(string command) => OwnsInventoryReceipt(command);

        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID == "GetInventoryActions" && ParentEntity != null)
            {
                var actor = e.GetParameter<Entity>("Actor");
                var zone = PreparationActions.ZoneFor(e, actor);
                RouteWorkMenu.Rows(ParentEntity, actor, zone, e.GetParameter<InventoryActionList>("Actions"), UnitChoices(actor, zone), true);
            }
            if (e.ID != "InventoryAction" || !OwnsInventoryReceipt(e.GetStringParameter("Command"))
                || !RouteWorkMenu.Act(ParentEntity, e)) return true;
            e.Handled = true;
            return false;
        }

        IEnumerable<RouteWorkMenu.Entry> UnitChoices(Entity actor, Zone zone)
        {
            if (!CanReach(actor, zone)) yield break;
            var owner = ParentEntity;
            var container = owner.GetPart<ContainerPart>();
            var contents = container.Contents;
            var entries = contents.ToArray();
            var pack = actor.GetPart<InventoryPart>();
            var from = zone.GetEntityCell(actor);
            var at = zone.GetEntityCell(owner);
            var ownerIdentity = RouteWorkMenu.Identity(owner);
            var access = CargoPermitPart.Snapshot(owner);
            int packed = PackedWeight();
            if (packed < 0) yield break;
            var factory = WorldLocationContext.For(zone)?.Factory ?? HarvestablePart.Factory;
            var template = MaterialProcessTemplate.Capture(factory, Timber);
            if (template == null) yield break;

            foreach (var stock in entries)
            {
                if (stock?.BlueprintName != Timber || !CanWithdraw(actor, stock, zone)
                    || stock.GetPart<StackerPart>() is not { StackCount: > 1 } stack || stack.StackCount > stack.MaxStack
                    || !stack.CanSplit() || !HandlingService.CanLift(actor, stock, out _)
                    || !StorageLabels.TryRead(stock, out var label) || template.Snapshot(stock) is not { } payload) continue;
                int count = stack.StackCount;
                int weight = HandlingService.GetWeight(stock);
                if (weight <= 0 || !CarriedStorage.FitsCombinedLoad(pack, weight)) continue;
                var stockIdentity = RouteWorkMenu.Identity(stock);
                Entity unit = null;
                InventoryUnitOutputReceipt destination = null;

                bool Context() => ParentEntity == owner && ownerIdentity() && access() && container.Contents == contents
                    && zone.GetEntityCell(owner) == at && zone.GetEntityCell(actor) == from && actor.GetPart<InventoryPart>() == pack
                    && contents.SequenceEqual(entries) && CanWithdraw(actor, stock, zone) && payload.Matches()
                    && StorageLabels.TryRead(stock, out var currentLabel) && currentLabel.Equals(label);
                bool Before() => Context() && stack.StackCount == count && stack.CanSplit() && PackedWeight() == packed
                    && HandlingService.CanLift(actor, stock, out _) && CarriedStorage.FitsCombinedLoad(pack, weight);
                bool After() => Context() && stack.StackCount == count - 1 && PackedWeight() == packed - weight
                    && destination?.Current() == true && template.Matches(destination.Recipient)
                    && StorageLabels.SameStackLabel(stock, destination.Recipient) && CarriedStorage.FitsCombinedLoad(pack, 0);

                yield return new RouteWorkMenu.Entry
                {
                    Actor = actor, Zone = zone, Cell = at, Key = TakeUnit + stock.ID,
                    Claims = new[] { stock }, Label = $"take one {InventoryPart.GetUnitDisplayName(stock)} ({weight} lb)",
                    Hint = $"Take one board and leave {count - 1} in this stack. One action.",
                    Before = Before, After = After,
                    Apply = tx =>
                    {
                        unit = stock.CloneForStack();
                        unit.GetPart<StackerPart>().StackCount = 1;
                        if (!Before() || !template.Matches(unit) || !StorageLabels.SameStackLabel(stock, unit)
                            || !PreparationActions.Fresh(unit, Timber) || unit.ID == actor.ID || unit.ID == owner.ID
                            || contents.Concat(pack.Objects).Concat(pack.EquippedItems.Values).Any(item => item?.ID == unit.ID)
                            || zone.GetReadOnlyEntities().Any(item => item.ID == unit.ID)) return false;

                        tx.Do(() => stack.StackCount--, () =>
                        {
                            // Only refund a board the destination receipt could retract. A later move or lock stays in effect.
                            if (!stockIdentity() || destination is { RetractedUnit: false }) return;
                            stack.StackCount = WaterQuantityUndo.Restore(stack.StackCount, -1, stack.MaxStack);
                            stock.GetPart<PhysicsPart>()?.InInventory?.GetPart<InventoryPart>()?.RefreshHandlingCarryPenalty();
                        });
                        return InventoryUnitOutputReceipt.TryPlace(pack, actor, unit, tx, TakeUnit, out destination);
                    },
                    Publish = () =>
                    {
                        ThrowingRules.OnStackChanged(stock);
                        var taken = GameEvent.New("Taken");
                        taken.SetParameter("Actor", actor);
                        taken.SetParameter("Item", unit);
                        unit.FireEventAndRelease(taken);
                        MessageLog.Add($"You take one board from the {owner.GetDisplayName()}.");
                    }
                };
            }
        }

        internal bool CanReach(Entity actor, Zone zone)
        {
            var owner = ParentEntity;
            if (!PreparationActions.CurrentActor(actor, zone) || actor.GetPart<StatusEffectsPart>()?.IsActionBlocked() == true
                || !WorldResourceActions.Ground(owner, zone) || owner.GetPart<PublicCargoStoragePart>() != this
                || owner.Parts.Count(part => part is PublicCargoStoragePart) != 1 || SecondExplorationActions.Special(owner)
                || owner.HasPart<DeliveryStoragePart>() || owner.HasPart<ContainedLiquidSourcePart>() || owner.HasPart<InstallationMarkerPart>()
                || LocalPorterReservationPart.Blocks(owner) || DragSystem.IsBeingDragged(owner)
                || owner.GetPart<PhysicsPart>() is not { Takeable: false } physics
                || !physics.Solid && !owner.HasPart<CargoWreckPart>()
                || owner.GetPart<ContainerPart>() is not { IsLocked: false, MaxItems: > 0 } container
                || (owner.GetPart<CargoProfilePart>() is { } profile ? !profile.Valid : container.MaxItems > 8)
                || container.ParentEntity != owner || container.Contents == null
                || owner.GetPart<ContainerLoadPart>()?.ParentEntity != owner
                || owner.GetPart<HandlingPart>() is not { Weight: > 0 } handling || handling.ParentEntity != owner
                || owner.GetPart<RenderPart>() is not { Visible: true } render || render.ParentEntity != owner
                || zone.GetReadOnlyEntities().Count(entity => entity.ID == owner.ID) != 1) return false;

            var manager = WorldLocationContext.For(zone);
            if (manager != null && manager.ActiveZone != zone) return false;
            var from = zone.GetEntityCell(actor);
            var at = zone.GetEntityCell(owner);
            if (actor.HasTag("Player") && (!at.IsVisible || !at.Explored)) return false;
            int dx = Math.Abs(from.X - at.X), dy = Math.Abs(from.Y - at.Y);
            return dx <= 1 && dy <= 1 && (dx == 0 || dy == 0
                || !zone.GetCell(from.X, at.Y).BlocksMovement(actor) || !zone.GetCell(at.X, from.Y).BlocksMovement(actor));
        }

        internal string RefuseDeposit(Entity actor, Entity item, Zone zone)
        {
            if (ParentEntity.HasPart<CargoWreckPart>()) return "Recover the remaining stock before leaving the wreck.";
            if (!CargoPermitPart.Allows(ParentEntity, actor, CargoUse.Deposit)) return "You do not have permission to load this crate.";
            if (!CanReach(actor, zone)) return "Stand beside the unlocked cargo crate after letting go of it.";
            if (!PreparationActions.Carried(actor, item) || !LooseGoods(item) || item.ID == actor.ID || item.ID == ParentEntity.ID)
                return "The cargo crate takes loose goods you are carrying.";
            var contents = ParentEntity.GetPart<ContainerPart>().Contents;
            if (contents.Any(entry => entry?.ID == item.ID) || zone.GetReadOnlyEntities().Any(entry => entry.ID == item.ID))
                return "That item's custody has changed.";
            int packed = PackedWeight();
            return packed >= 0 && CargoCapacityRules.Measure(ParentEntity, actor, item).Fits
                ? null : $"The cargo crate holds up to {CargoCapacityRules.Limit(ParentEntity)} lb of goods. Separate a smaller stack first.";
        }

        internal bool CanWithdraw(Entity actor, Entity item, Zone zone)
        {
            if (!CargoPermitPart.Allows(ParentEntity, actor, CargoUse.Withdraw | CargoUse.Open)
                || !CanReach(actor, zone) || !LooseGoods(item) || item.ID == ParentEntity.ID || item.ID == actor.ID
                || item.SpatialZone != null || item.GetPart<PhysicsPart>() is not { } physics
                || physics.ParentEntity != item || physics.InInventory != ParentEntity || physics.Equipped != null) return false;
            var pack = actor.GetPart<InventoryPart>();
            return ParentEntity.GetPart<ContainerPart>().Contents.Count(entry => entry == item || entry?.ID == item.ID) == 1
                && ParentEntity.GetPart<ContainerPart>().Contents.Contains(item)
                && !pack.Objects.Concat(pack.EquippedItems.Values).Any(entry => entry?.ID == item.ID)
                && !zone.GetReadOnlyEntities().Any(entry => entry.ID == item.ID);
        }

        internal bool WatchTransfer(Entity actor, Entity item, Zone zone, InventoryTransaction tx, bool deposit)
        {
            int packed = PackedWeight();
            int weight = WeightOfStack(item);
            CargoUse action = deposit ? CargoUse.Deposit : CargoUse.Withdraw | CargoUse.Open;
            var permit = ParentEntity.GetPart<CargoPermitPart>();
            int revision = permit?.Revision ?? 0;
            long expected = packed + (deposit ? (long)weight : -(long)weight);
            int limit = CargoCapacityRules.Limit(ParentEntity);
            var unchanged = CargoFittingsPart.Snapshot(ParentEntity);
            if (packed < 0 || weight < 0 || expected < 0 || deposit && expected > limit
                || !tx.TryClaim(ParentEntity, actor, "MoveCargo") || !tx.TryClaim(actor, actor, "MoveCargo")) return false;
            if (!deposit) CargoCustody.ClearWreckWhenEmpty(ParentEntity, zone, tx);
            var owner = ParentEntity;
            var container = owner.GetPart<ContainerPart>();
            var load = owner.GetPart<ContainerLoadPart>();
            var contents = container.Contents;
            var at = zone.GetEntityCell(owner);
            var from = zone.GetEntityCell(actor);
            var pack = actor.GetPart<InventoryPart>();
            var packItems = pack.Objects;
            tx.BeforeCommit(() => ParentEntity == owner && owner.GetPart<CargoPermitPart>() == permit
                && (permit?.Revision ?? 0) == revision && CargoPermitPart.Allows(owner, actor, action) && CanReach(actor, zone) && zone.GetEntityCell(actor) == from
                && zone.GetEntityCell(owner) == at && owner.GetPart<ContainerPart>() == container && container.Contents == contents
                && owner.GetPart<ContainerLoadPart>() == load && actor.GetPart<InventoryPart>() == pack && pack.Objects == packItems
                && unchanged() && (!deposit || CargoCapacityRules.Limit(owner) == limit && CargoCapacityRules.Measure(owner, actor).Fits)
                && PackedWeight() == expected && (deposit
                    ? !pack.Objects.Contains(item) && !pack.EquippedItems.ContainsValue(item) && item.SpatialZone == null
                    : !contents.Contains(item) && CarriedStorage.FitsCombinedLoad(pack, 0)));
            return true;
        }

        private int PackedWeight()
        {
            var container = ParentEntity?.GetPart<ContainerPart>();
            if (container?.Contents == null || container.Contents.Count > container.MaxItems || !container.Contents.All(LooseGoods)) return -1;
            int weight = ParentEntity.GetPart<ContainerLoadPart>()?.Weight(0) ?? int.MaxValue;
            return weight == int.MaxValue ? -1 : weight;
        }

        internal static bool LooseGoods(Entity item) => item != null && !CommercialLotPart.Held(item)
            && !CargoFittingsPart.Installed(item) && !item.HasPart<CargoPermitPart>() && !SecondExplorationActions.Special(item) && item.HasTag("Item")
            && !item.HasTag("Currency") && !item.HasPart<ContainerPart>() && !item.HasPart<RentalPart>() && !item.HasPart<SpatialFootprintPart>()
            && !item.HasPart<InstallationMarkerPart>() && !LocalPorterReservationPart.Blocks(item) && WeightOfStack(item) >= 0;

        internal static bool AcceptsStartingTimber(Entity item, int boards)
        {
            if (!PreparationActions.Fresh(item, Timber) || !LooseGoods(item) || item.HasPart<BrainPart>()
                || item.GetPart<PhysicsPart>() is not { Takeable: true, Solid: false }
                || item.GetPart<StackerPart>() is not { StackCount: 1 } stack
                || boards <= 0 || boards > stack.MaxStack || item.Parts.Any(part => part?.ParentEntity != item)) return false;
            int weight = WeightOfStack(item);
            return weight > 0 && (long)weight * boards <= CargoLimit;
        }

        private static int WeightOfStack(Entity item)
        {
            int units = item?.GetPart<StackerPart>()?.StackCount ?? 1;
            long weight = (long)HandlingService.GetWeight(item) * units;
            return units > 0 && weight >= 0 && weight < int.MaxValue ? (int)weight : -1;
        }
    }
}
