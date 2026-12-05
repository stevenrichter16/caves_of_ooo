using System.Linq;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Storylets;

namespace CavesOfOoo.Core
{
    /// <summary>The player's last witnessed transfer at Turnbank. Reading it never opens the sack.</summary>
    internal static class TurnbankKeyMemory
    {
        private const string Property = "Turnbank.LastKeyReturn.v1";

        internal static bool LastLeftInSack(Entity player, string worldKey, string zoneID)
        {
            return SpreadDiscoveryNotes.ValidWorldKey(worldKey) && SpreadDiscoveryNotes.CanonicalSurface(zoneID)
                && SpreadDiscoveryNotes.BoundedText(player?.ID, 128)
                && player.GetProperty(Property) == Witness(player, worldKey, zoneID);
        }

        private static string Witness(Entity player, string worldKey, string zoneID)
            => worldKey + "|" + zoneID + "|" + player.ID;

        internal static void WatchTransfer(InventoryContext context, InventoryTransaction transaction, Entity sack, Entity key, bool deposit)
        {
            if (sack.BlueprintName != "Sack" || sack.GetProperty(SpreadWayhouseBuilder.RoleKey) != "key-sack") return;
            var player = context.Actor;
            var zone = context.Zone ?? player.SpatialZone;
            var manager = WorldLocationContext.For(zone);
            string worldKey = manager?.Exploration?.WorldKey;
            if (!SpreadDiscoveryNotes.ValidWorldKey(worldKey) || !SpreadDiscoveryNotes.BoundedText(player.ID, 128)
                || player != StoryletPart.LocalPlayer || !player.HasTag("Player")) return;

            var cell = zone.GetEntityCell(sack);
            if (cell == null || !ReferenceEquals(sack, OnlyFixture(cell, "Sack", "key-sack"))) return;
            var anchor = TurnbankVisit.AnchorAt(zone, cell.X - 12, cell.Y - 2);
            var doorCell = zone.GetCell(cell.X + 3, cell.Y + 2);
            var door = OnlyFixture(doorCell, "VillageDoor", "door");
            var contents = sack.GetPart<ContainerPart>();
            string witness = Witness(player, worldKey, zone.ZoneID);
            string cut = "turnbank:" + manager.WorldSeed + ":" + zone.ZoneID;
            if (anchor == null || door == null || contents == null || !CanWitness() || !Owned(inSack: !deposit)) return;

            transaction.AfterCommit(() =>
            {
                if (!CanWitness() || !Owned(inSack: deposit)) return;
                if (deposit) player.Properties[Property] = witness;
                else if (player.GetProperty(Property) == witness) player.Properties.Remove(Property);
            });

            bool CanWitness()
            {
                return player == StoryletPart.LocalPlayer && player.HasTag("Player")
                    && player.GetStatValue("Hitpoints") > 0 && player.GetPart<StatusEffectsPart>()?.IsActionBlocked() != true
                    && player.GetPart<InventoryPart>() == context.Inventory && context.Inventory?.ParentEntity == player
                    && WorldResourceActions.Nearby(player, sack, zone)
                    && WorldLocationContext.For(zone) == manager && manager.Exploration?.WorldKey == worldKey
                    && Witness(player, worldKey, zone.ZoneID) == witness
                    && TurnbankVisit.AnchorAt(zone, cell.X - 12, cell.Y - 2) == anchor
                    && zone.GetEntityCell(sack) == cell && OnlyFixture(cell, "Sack", "key-sack") == sack && sack.GetPart<ContainerPart>() == contents
                    && contents.ParentEntity == sack && !contents.IsLocked
                    && zone.GetEntityCell(door) == doorCell && OnlyFixture(doorCell, "VillageDoor", "door") == door && WorldResourceActions.Ground(door, zone)
                    && door.GetPart<DoorPart>() is DoorPart front && front.ParentEntity == door && front.QuarterTurns == 1
                    && door.GetPart<LockPart>() is LockPart ward && ward.ParentEntity == door && ward.KeyId == cut
                    && key.BlueprintName == "IronKey" && key.GetProperty(SpreadWayhouseBuilder.RoleKey) == "key"
                    && key.GetPart<KeyPart>() is KeyPart bit && bit.ParentEntity == key && bit.KeyId == cut;
            }

            bool Owned(bool inSack)
            {
                var pack = context.Inventory;
                var physical = key.GetPart<PhysicsPart>();
                if (string.IsNullOrEmpty(key.ID) || key.SpatialZone != null || physical?.ParentEntity != key
                    || !physical.Takeable || physical.Equipped != null || (key.GetPart<StackerPart>()?.StackCount ?? 1) != 1
                    || pack.EquippedItems.Values.Any(e => e?.ID == key.ID) || pack.FindEquippedBodyPart(key) != null) return false;
                var owner = inSack ? contents.Contents : pack.Objects;
                var other = inSack ? pack.Objects : contents.Contents;
                return physical.InInventory == (inSack ? sack : player) && owner.Contains(key)
                    && owner.Count(e => e?.ID == key.ID) == 1 && !other.Any(e => e?.ID == key.ID);
            }
        }

        private static Entity OnlyFixture(Cell cell, string blueprint, string role)
        {
            if (cell == null) return null;
            Entity match = null;
            foreach (var entity in cell.Objects)
            {
                string actualRole = entity.GetProperty(SpreadWayhouseBuilder.RoleKey);
                if (entity.BlueprintName != blueprint && actualRole != role) continue;
                if (match != null || entity.BlueprintName != blueprint || actualRole != role) return null;
                match = entity;
            }
            return match;
        }
    }
}
