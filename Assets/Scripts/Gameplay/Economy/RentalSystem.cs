using System;
using System.Collections.Generic;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Core.Inventory.Commands;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// Weapon rental: a renter pays Ink to a lessor NPC for temporary
    /// possession of a weapon. The weapon is flagged with a
    /// <see cref="RentalPart"/> until <see cref="TryReturn"/> hands it
    /// back at the same lessor (matched by blueprint name) for a
    /// partial Ink refund.
    ///
    /// Mirrors <see cref="TradeSystem"/>'s shape: Ink is an IntProperty
    /// on the entity (<see cref="INK_PROP"/>), and rental cost reuses
    /// <see cref="TradeSystem.GetBuyPrice"/> so faction standing and Ego
    /// modify rental price the same way they modify a normal purchase.
    ///
    /// Ink is *separate* from Drams; the player can have one without
    /// the other. Drams are gameplay-earned, Ink is content-granted
    /// (quest reward, dialogue gift). See Docs/WEAPON-RENTAL-SYSTEM.md.
    /// </summary>
    public static class RentalSystem
    {
        public const string INK_PROP = "Ink";

        /// <summary>Rental cost = ceil(BuyPrice * RENTAL_FRACTION).</summary>
        public const double RENTAL_FRACTION = 0.25;

        /// <summary>Refund = floor(InkPaid * REFUND_FRACTION) on return.</summary>
        public const double REFUND_FRACTION = 0.50;

        // ── Ink wallet ────────────────────────────────────────────────

        public static int GetInk(Entity entity)
        {
            if (entity == null) return 0;
            return entity.GetIntProperty(INK_PROP, 0);
        }

        /// <summary>Set Ink, clamped at 0. Mirrors <see cref="TradeSystem.SetDrams"/>.</summary>
        public static void SetInk(Entity entity, int amount)
        {
            if (entity == null) return;
            entity.SetIntProperty(INK_PROP, Math.Max(0, amount));
        }

        /// <summary>Add (or subtract) Ink. Result is clamped at 0.</summary>
        public static void AddInk(Entity entity, int delta)
        {
            if (entity == null) return;
            SetInk(entity, GetInk(entity) + delta);
        }

        // ── Predicates ────────────────────────────────────────────────

        /// <summary>An item is rentable if it carries the "Rentable"
        /// tag and a <see cref="CommercePart"/> (so a buy price exists
        /// to scale rental cost from). Items whose <see cref="StackerPart"/>
        /// can accept merges (<c>MaxStack &gt; 1</c>) are rejected:
        /// <see cref="InventoryPart.AddObject"/> auto-merges stacks
        /// (line 60-77) and the merge consumes the source entity,
        /// which would orphan the <see cref="RentalPart"/> on the
        /// consumed reference and leave the merged stack silently
        /// un-flagged. Note that the base <c>Item</c> blueprint adds a
        /// default <c>Stacker</c> (MaxStack=99), so EVERY weapon
        /// inherits one — a Rentable blueprint MUST override
        /// <c>Stacker.MaxStack = 1</c> for this gate to pass. Cold-eye-3
        /// caught the inheritance trap.</summary>
        public static bool IsRentable(Entity item)
        {
            if (item == null) return false;
            if (!item.HasTag("Rentable")) return false;
            if (item.GetPart<CommercePart>() == null) return false;
            var stacker = item.GetPart<StackerPart>();
            if (stacker != null && stacker.MaxStack > 1) return false;
            return true;
        }

        public static bool IsRented(Entity item)
        {
            return item != null && item.GetPart<RentalPart>() != null;
        }

        // ── Pricing ───────────────────────────────────────────────────

        /// <summary>
        /// Rental cost in Ink. Computed from the renter's perspective
        /// against the lessor (faction standing applies). Returns 0 for
        /// items without a CommercePart so callers can use a single
        /// branchless `if (cost &lt;= 0) ...` guard.
        /// </summary>
        public static int GetRentalCost(Entity item, Entity renter, Entity lessor)
        {
            int buyPrice = TradeSystem.GetBuyPrice(item,
                TradeSystem.GetTradePerformance(renter), lessor);
            if (buyPrice <= 0) return 0;
            return (int)Math.Ceiling(buyPrice * RENTAL_FRACTION);
        }

        internal static int GetRefund(int inkPaid) => (int)Math.Floor(inkPaid * REFUND_FRACTION);

        internal static Entity FindRackLoan(Entity lessor, string blueprint)
            => string.IsNullOrEmpty(blueprint) ? null
                : lessor?.GetPart<InventoryPart>()?.Objects.Find(item => item?.BlueprintName == blueprint);

        // Snapshot in ordinary return order. Equipped items can be indexed by
        // more than one slot, but the counter accepts each physical loan once.
        internal static List<Entity> FindLoansToReturn(Entity renter, Entity lessor)
        {
            var result = new List<Entity>();
            var inventory = renter?.GetPart<InventoryPart>();
            if (inventory == null || lessor == null) return result;

            var seen = new HashSet<Entity>();
            foreach (var item in inventory.Objects) AddLoan(item);
            foreach (var item in inventory.EquippedItems.Values) AddLoan(item);
            return result;

            void AddLoan(Entity item)
            {
                if (item?.GetPart<RentalPart>() is RentalPart loan && loan.LessorBlueprintName == lessor.BlueprintName
                    && seen.Add(item)) result.Add(item);
            }
        }

        // ── Rent / return ─────────────────────────────────────────────

        /// <summary>
        /// Renter pays Ink to lessor; item moves from lessor's inventory
        /// to renter's, and a <see cref="RentalPart"/> records the
        /// transaction. Returns false (with a player-visible MessageLog
        /// reason) on any precondition failure; on failure no state is
        /// mutated.
        ///
        /// Preconditions checked in order:
        ///   1. non-null actors and item, both have InventoryPart
        ///   2. item is rentable (tag + CommercePart)
        ///   3. item is not already rented
        ///   4. renter has enough Ink
        ///   5. inventory transfer succeeds (weight check on renter side)
        /// </summary>
        public static bool TryRent(Entity renter, Entity lessor, Entity item)
        {
            if (renter == null || lessor == null || item == null) return false;

            var lessorInv = lessor.GetPart<InventoryPart>();
            var renterInv = renter.GetPart<InventoryPart>();
            if (lessorInv == null || renterInv == null) return false;

            if (!IsRentable(item))
            {
                MessageLog.Add($"{item.GetDisplayName()} isn't for rent.");
                return false;
            }

            if (IsRented(item))
            {
                // Defensive: stock should never contain rented items,
                // but if a save-game corruption surfaces one, refuse
                // rather than double-charge.
                MessageLog.Add($"{item.GetDisplayName()} is already rented out.");
                return false;
            }

            int cost = GetRentalCost(item, renter, lessor);
            int renterInk = GetInk(renter);
            if (renterInk < cost)
            {
                MessageLog.Add($"You need {cost} ink to rent that. You have {renterInk}.");
                return false;
            }

            if (!TryMoveLoan(lessorInv, renterInv, item, returning: false)) return false;

            SetInk(renter, renterInk - cost);

            var rental = new RentalPart
            {
                InkPaid = cost,
                LessorBlueprintName = lessor.BlueprintName,
            };
            item.AddPart(rental);

            MessageLog.Add($"You rent {item.GetDisplayName()} for {cost} ink.");

            if (Diag.IsChannelEnabled("trade"))
            {
                Diag.Record(
                    category: "trade", kind: "Rented",
                    actor: renter, target: lessor,
                    payload: new
                    {
                        itemName = item.GetDisplayName(),
                        itemId = item.ID,
                        cost,
                        inkAfter = GetInk(renter),
                    });
            }
            return true;
        }

        /// <summary>
        /// Renter hands back a rental to the same lessor. Refund is
        /// <c>floor(InkPaid * REFUND_FRACTION)</c>. Returns false (no
        /// state change) if the item isn't a rental or if the lessor's
        /// blueprint name doesn't match the one recorded on the
        /// <see cref="RentalPart"/>.
        ///
        /// Mirrors <see cref="TryRent"/>'s precondition order so a
        /// reader scanning both methods sees the same shape.
        /// </summary>
        public static bool TryReturn(Entity renter, Entity lessor, Entity rentalItem)
        {
            if (renter == null || lessor == null || rentalItem == null) return false;

            var lessorInv = lessor.GetPart<InventoryPart>();
            var renterInv = renter.GetPart<InventoryPart>();
            if (lessorInv == null || renterInv == null) return false;

            var rental = rentalItem.GetPart<RentalPart>();
            if (rental == null)
            {
                MessageLog.Add($"{rentalItem.GetDisplayName()} isn't a rental.");
                return false;
            }

            if (rental.LessorBlueprintName != lessor.BlueprintName)
            {
                MessageLog.Add($"That isn't {lessor.GetDisplayName()}'s to take back.");
                return false;
            }

            int refund = GetRefund(rental.InkPaid);

            if (!TryMoveLoan(renterInv, lessorInv, rentalItem, returning: true)) return false;
            rentalItem.RemovePart(rental);

            AddInk(renter, refund);

            MessageLog.Add($"You return {rentalItem.GetDisplayName()} and recover {refund} ink.");

            if (Diag.IsChannelEnabled("trade"))
            {
                Diag.Record(
                    category: "trade", kind: "Returned",
                    actor: renter, target: lessor,
                    payload: new
                    {
                        itemName = rentalItem.GetDisplayName(),
                        itemId = rentalItem.ID,
                        refund,
                        inkAfter = GetInk(renter),
                    });
            }
            return true;
        }

        private static bool TryMoveLoan(InventoryPart source, InventoryPart destination, Entity item, bool returning)
        {
            if (source == destination || destination.Objects.Contains(item)) return false;
            var actor = source.ParentEntity;
            using var action = ActionResolutionGuard.Enter();
            var transaction = new InventoryTransaction();
            try
            {
                if (!transaction.TryClaim(item, actor, returning ? "ReturnRental" : "RentItem")) return false;
                if (returning && InventorySystem.IsEquipped(actor, item))
                {
                    var context = new InventoryContext(actor, actor.SpatialZone);
                    if (!new UnequipCommand(item, emitSuccessMessage: false).Execute(context, transaction).Success)
                    {
                        MessageLog.Add($"You can't release {item.GetDisplayName()} right now.");
                        return false;
                    }
                }

                // Restore the original list position and owner even when recruitment
                // has made the old load too heavy for a new purchase or return.
                var beforeRemoval = InventoryTransferSnapshot.Capture(source, item);
                transaction.Do(null, beforeRemoval.Restore);
                if (!beforeRemoval.Apply(() => source.RemoveObject(item))) return false;

                var beforeReceipt = InventoryTransferSnapshot.Capture(destination, item);
                transaction.Do(null, beforeReceipt.Restore);
                if (!beforeReceipt.Apply(() => destination.AddRetrievedObject(item)))
                {
                    MessageLog.Add(returning ? $"{destination.ParentEntity.GetDisplayName()} can't accept that right now."
                        : $"You can't carry {item.GetDisplayName()}: too heavy!");
                    return false;
                }
                transaction.Commit();
                return true;
            }
            finally
            {
                if (!transaction.IsCommitted) transaction.Rollback();
            }
        }
    }
}
