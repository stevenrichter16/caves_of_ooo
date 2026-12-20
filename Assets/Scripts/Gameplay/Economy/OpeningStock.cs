using System;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Data;

namespace CavesOfOoo.Core
{
    /// <summary>One grant of physical goods at new-world enrollment. The budget
    /// belongs to a business, shared across every service using this shelf.</summary>
    internal readonly struct OpeningStock
    {
        private readonly string zoneId, role, goods;
        private readonly int exports, budget;

        internal OpeningStock(string zoneId, string role, string goods, int exports, int budget)
        {
            this.zoneId = zoneId; this.role = role; this.goods = goods;
            this.exports = exports; this.budget = budget;
        }

        internal static readonly OpeningStock SillOil =
            new OpeningStock("Overworld.10.10.0", "Provisioner", "LampOil", 1, 1);

        internal bool Allocate(EntityFactory factory, Entity owner)
        {
            if (factory == null || string.IsNullOrEmpty(goods) || string.IsNullOrEmpty(role)
                || string.IsNullOrEmpty(zoneId) || exports < 1 || budget < 0
                || owner?.BlueprintName != role || owner.SpatialZone?.ZoneID != zoneId
                || string.IsNullOrEmpty(owner.GetProperty(TraderRestockSystem.StockOrigin))) return false;
            string stamp = "OpeningStock:" + goods;
            if (owner.GetIntProperty(stamp, -1) != -1) return false;
            var before = CommercialStock.Read(owner, goods);
            if (before.Owner != owner || before.Ordinary < before.Retained) return false;
            int needed = Math.Max(0, exports - before.Available);
            if (needed > budget) return false;

            // Factory callbacks may independently mutate the shelf. Validate
            // first, then publish only an exact, nonmerging admission.
            var staged = new Entity[needed];
            for (int i = 0; i < needed; i++)
            {
                var unit = factory.CreateEntity(goods);
                if (unit == null || unit.BlueprintName != goods || BarterDeal.Units(unit) != 1
                    || unit.GetPart<PhysicsPart>()?.InInventory != null || unit.SpatialZone != null) return false;
                staged[i] = unit;
            }
            var current = CommercialStock.Read(owner, goods);
            if (owner.SpatialZone?.ZoneID != zoneId || owner.BlueprintName != role
                || current.Owner != owner || current.Ordinary != before.Ordinary
                || current.Retained != before.Retained || owner.GetIntProperty(stamp, -1) != -1) return false;
            var pack = owner.GetPart<InventoryPart>();
            var receipt = InventoryTransferSnapshot.Capture(pack, staged);
            bool done = false;
            try
            {
                if (!receipt.Apply(() => Array.TrueForAll(staged, pack.AddRetrievedObject))) return false;
                var after = CommercialStock.Read(owner, goods);
                if (after.Owner != owner || after.Available < exports
                    || after.Ordinary != (long)current.Ordinary + needed) return false;
                owner.SetIntProperty(stamp, needed);
                return done = true;
            }
            finally { if (!done) receipt.Restore(); }
        }
    }
}
