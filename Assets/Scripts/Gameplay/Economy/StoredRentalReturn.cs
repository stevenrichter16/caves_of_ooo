using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>The quoted handoff of one loan directly from accessible personal storage.</summary>
    internal sealed class StoredRentalReturn
    {
        internal readonly Entity Item;
        private readonly Entity renter, lessor, holder;
        private readonly Zone zone;
        private readonly Cell origin, counter;
        private readonly InventoryPart inventory, rack;
        private readonly ContainerPart container;
        private readonly List<Entity> packItems, rackItems, contents;
        private readonly PhysicsPart physics;
        private readonly StackerPart stack;
        private readonly RentalPart loan;
        private readonly string itemId, holderId, lessorId, lessorBlueprint, blueprint, display;
        private readonly int paid, refund, weight;

        private StoredRentalReturn(Entity renter, Entity lessor, Entity item, Entity holder, ContainerPart container, Zone zone)
        {
            this.renter = renter; this.lessor = lessor; this.holder = holder; this.container = container; this.zone = zone;
            Item = item;
            inventory = renter.GetPart<InventoryPart>(); rack = lessor.GetPart<InventoryPart>();
            packItems = inventory.Objects; rackItems = rack.Objects; contents = container.Contents;
            origin = zone.GetEntityCell(renter); counter = zone.GetEntityCell(lessor);
            physics = item.GetPart<PhysicsPart>(); stack = item.GetPart<StackerPart>(); loan = item.GetPart<RentalPart>();
            itemId = item.ID; holderId = holder.ID; lessorId = lessor.ID; lessorBlueprint = lessor.BlueprintName; blueprint = item.BlueprintName;
            display = item.GetDisplayName(); paid = loan.InkPaid; refund = RentalSystem.GetRefund(paid);
            weight = InventoryPart.GetItemWeight(item);
        }

        internal static StoredRentalReturn Find(Entity renter, Entity lessor, Entity item, Zone zone)
        {
            var holder = item?.GetPart<PhysicsPart>()?.InInventory;
            if (holder == null || holder == renter || holder == lessor || renter == lessor
                || lessor?.GetPart<InventoryPart>()?.Objects == null || string.IsNullOrEmpty(lessor.BlueprintName)
                || item.GetPart<RentalPart>() is not { InkPaid: >= 0 } loan || loan.ParentEntity != item
                || loan.LessorBlueprintName != lessor.BlueprintName || !CarriedStorage.CanWithdraw(renter, holder, item, zone, out _))
                return null;
            var quote = new StoredRentalReturn(renter, lessor, item, holder, holder.GetPart<ContainerPart>(), zone);
            return quote.Current() ? quote : null;
        }

        private bool Matches(Entity other) => other == Item || other?.ID == itemId;

        private bool Current() => renter.GetPart<InventoryPart>() == inventory && inventory.Objects == packItems
            && rack.ParentEntity == lessor && rack != inventory && lessor.GetPart<InventoryPart>() == rack
            && rack.Objects == rackItems && rack.EquippedItems != null
            && lessor.ID == lessorId && lessor.BlueprintName == lessorBlueprint
            && zone.GetEntityCell(renter) == origin && zone.GetEntityCell(lessor) == counter
            && (lessor.HasTag("Creature") ? SecondExplorationActions.Willing(renter, lessor, zone) : SecondExplorationActions.Near(renter, lessor, zone))
            && holder.ID == holderId && holder.GetPart<ContainerPart>() == container && container.Contents == contents
            && Item.ID == itemId && Item.BlueprintName == blueprint && Item.GetPart<PhysicsPart>() == physics
            && Item.GetPart<StackerPart>() == stack && (stack == null || stack.StackCount == 1)
            && Item.GetPart<RentalPart>() == loan && Item.Parts.Count(part => part is RentalPart) == 1 && loan.ParentEntity == Item
            && loan.InkPaid == paid && loan.LessorBlueprintName == lessorBlueprint
            && InventoryPart.GetItemWeight(Item) == weight && !rack.Objects.Any(Matches)
            && !rack.EquippedItems.Values.Any(Matches) && rack.FindEquippedBodyPart(Item) == null
            && CarriedStorage.CanWithdraw(renter, holder, Item, zone, out _)
            && !packItems.Any(other => other != holder && other?.GetPart<ContainerPart>()?.Contents?.Any(Matches) == true)
            && !MaterialProcessStock.ListedInGroundedContainer(zone, Item, holder);

        private bool Ready() => Current() && RentalSystem.GetInk(renter) >= 0 && RentalSystem.GetInk(renter) <= int.MaxValue - refund
            && (rack.MaxWeight < 0 || (long)rack.GetCarriedWeight() + weight <= rack.MaxWeight);

        private bool Stage(InventoryTransaction transaction)
        {
            if (!Ready())
            {
                if (Current()) MessageLog.Add($"{lessor.GetDisplayName()} can't accept that return right now.");
                return false;
            }
            if (!transaction.TryClaim(renter, renter, "ReturnRental") || !transaction.TryClaim(lessor, renter, "ReturnRental")
                || !transaction.TryClaim(holder, renter, "ReturnRental") || !transaction.TryClaim(Item, renter, "ReturnRental"))
                return false;
            InventoryTransferSnapshot source = null, destination = null;
            bool removedMarker = false;
            transaction.BeforeCommit(Ready);
            transaction.ApplyAtCommit(() =>
            {
                if (!Ready()) throw new InvalidOperationException("The loan or its storage changed.");
                source = InventoryTransferSnapshot.Capture(container, Item);
                destination = InventoryTransferSnapshot.Capture(rack, Item);
                if (!source.Apply(() => container.RemoveItem(Item)) || !destination.Apply(() => rack.AddRetrievedObject(Item))
                    || !WorldResourceActions.Carried(lessor, Item))
                    throw new InvalidOperationException("The counter could not receive that loan.");
                removedMarker = Item.RemovePart(loan);
                if (!removedMarker) throw new InvalidOperationException("The rental marker changed.");
                inventory.RefreshHandlingCarryPenalty();
            }, () =>
            {
                if (removedMarker && !Item.Parts.Contains(loan)) Item.AddPart(loan);
                destination?.Restore();
                source?.Restore();
                inventory.RefreshHandlingCarryPenalty();
            });
            transaction.DeferInkCredit(renter, refund);
            transaction.AfterCommit(() =>
            {
                MessageLog.Add($"You return {display} and recover {refund} Ink.");
                Diag.Record("trade", "Returned", renter, lessor,
                    new { itemName = display, itemId, refund, inkAfter = RentalSystem.GetInk(renter) });
            });
            return true;
        }

        internal RouteWorkMenu.Entry WorldChoice(Func<bool> atCounter) => new RouteWorkMenu.Entry
        {
            Actor = renter, Zone = zone, Cell = counter, Claims = new[] { Item, holder },
            Key = $"ReturnRental|{Uri.EscapeDataString(itemId)}|{Uri.EscapeDataString(holderId)}",
            Label = $"(+{refund} Ink) return {display}",
            Hint = $"Hand this exact loan over from {holder.GetDisplayName()} for the displayed Ink refund.",
            Before = () => atCounter() && Current(), After = () => atCounter() && Ready(), Apply = Stage
        };

        internal bool Return()
        {
            var transaction = new InventoryTransaction();
            try
            {
                if (!transaction.TryClaimAction(renter) || !Stage(transaction)) return false;
                transaction.Commit();
                return true;
            }
            catch (InvalidOperationException) { MessageLog.Add("The loan or its storage changed. Check the return again."); return false; }
            finally { transaction.Rollback(); }
        }
    }
}
