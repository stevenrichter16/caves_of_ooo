using System.Linq;
using CavesOfOoo.Concerns;
using CavesOfOoo.Core.Anatomy;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Storylets;

namespace CavesOfOoo.Core
{
    /// <summary>Common checks for unclaimed supplies. The caller must also
    /// prove the intended holder, location and permission to use the stock.</summary>
    internal static class LooseStock
    {
        internal static bool ListedInGroundedInventory(Zone zone, Entity item, Entity permittedPackOwner = null)
        {
            string id = item.ID;
            bool Matches(Entity entry) => entry == item || !string.IsNullOrEmpty(id) && entry?.ID == id;
            bool ListedInBody(BodyPart slot)
            {
                if (slot == null) return false;
                if (Matches(slot.Equipped)) return true;
                if (slot.Parts != null)
                    foreach (var child in slot.Parts)
                        if (ListedInBody(child)) return true;
                return false;
            }

            foreach (var owner in zone.GetReadOnlyEntitiesWithPart<InventoryPart>())
            {
                var pack = owner.GetPart<InventoryPart>();
                if ((owner != permittedPackOwner && pack?.Objects?.Any(Matches) == true) || pack?.EquippedItems?.Values.Any(Matches) == true
                    || ListedInBody(owner.GetPart<Body>()?.GetBody())) return true;
            }
            return false;
        }

        internal static bool IsFree(Entity item, InventoryTransaction payment = null)
            => !item.HasPart<ContainerPart>() && IsUnclaimed(item, payment);

        // Does not certify the contents or condition of a vessel.
        internal static bool IsUnclaimed(Entity item, InventoryTransaction payment = null) => item.HasTag("Item")
            && !item.HasTag("Creature") && !item.HasTag("Terrain") && !item.HasTag("Corpse")
            && !item.HasTag("Owned") && !item.HasTag("NoTake") && !item.HasTag("Quest") && !item.HasTag("QuestItem")
            && !item.HasTag("RegionalSituationCargo") && !item.HasPart<RegionalCargoPart>() && !ConcernItems.IsConsignment(item)
            && !item.HasPart<QuestStarter>() && !item.HasPart<CompleteObjectiveOnTaken>()
            && !item.Properties.ContainsKey("Owner") && !item.Properties.ContainsKey("OwnerID")
            && !item.Properties.ContainsKey("QuestID")
            && !item.HasPart<InventoryPart>() && !item.HasPart<SpatialFootprintPart>()
            && !item.HasPart<DraggedPart>() && item.GetPart<DestructiblePart>()?.Gone != true
            && !LocalPorterReservationPart.Blocks(item)
            && (!MaterialProcessService.IsProtected(item) || payment != null && MaterialProcessService.OwnsConsumption(item, payment))
            && !ContainedLiquidSourcePart.IsRecoveryCustodyProtected(item);

    }
}
