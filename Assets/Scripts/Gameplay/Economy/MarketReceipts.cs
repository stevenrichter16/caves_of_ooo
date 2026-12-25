using System.Collections.Generic;

namespace CavesOfOoo.Core
{
    /// <summary>A traveler's record of exchanges they completed in person. Historical
    /// receipts are snapshots, so reading them never queries a distant counter.</summary>
    public static class MarketReceipts
    {
        public const int Capacity = 12;
        private const string Slot = "TradeReceipt.";
        private const string Cursor = "TradeReceiptNext";

        // The notebook holds the last purchase and sale of each named good, up to
        // 32 distinct entries. Trading the same fish daily never crowds out the tools.
        private const int PriceCapacity = 32;
        private static readonly string[] PriceGoods = new string[PriceCapacity];
        private static readonly string[] PriceTerms = new string[PriceCapacity];

        static MarketReceipts()
        {
            for (int i = 0; i < PriceCapacity; i++)
            {
                PriceGoods[i] = "MarketPrice.Good." + i;
                PriceTerms[i] = "MarketPrice.Terms." + i;
            }
        }

        // Capture the selected goods before a transfer can absorb a stack.
        // The notebook still compares prices using the unmarked unit name.
        internal static string Goods(Entity item, int count, bool pieces = false)
        {
            if (count == 1 && item.BlueprintName == "TimberWallPanel") return BarterDeal.PanelName(item);
            if (count > 1 && pieces) return count + " × " + item.GetDisplayName(false);
            if (count > 1 || item.GetPart<StackerPart>() is { } stack && count != stack.StackCount)
                return count + " " + StorageLabels.WithMark(item, InventoryPart.GetUnitDisplayName(item));
            return StorageLabels.ChoiceName(item);
        }

        internal static string Drams(int amount) => amount == 1 ? "1 dram" : $"{amount} drams";

        private static string Good(string name, bool buying) => (buying ? "buy " : "sell ") + name;

        public static string LastPrice(Entity traveler, string itemName, bool buying)
        {
            if (traveler == null || string.IsNullOrEmpty(itemName)) return null;
            string good = Good(itemName, buying);
            for (int i = 0; i < PriceCapacity; i++)
            {
                string observed = traveler.GetProperty(PriceGoods[i]);
                if (observed == null) break;
                if (observed == good) return traveler.GetProperty(PriceTerms[i]);
            }
            return null;
        }

        private static void WritePrice(Entity owner, string good, string terms)
        {
            string newest = good;
            for (int i = 0; i < PriceCapacity; i++)
            {
                string previous = owner.GetProperty(PriceGoods[i]);
                string previousTerms = owner.GetProperty(PriceTerms[i]);
                owner.Properties[PriceGoods[i]] = good;
                owner.Properties[PriceTerms[i]] = terms;
                if (previous == null || previous == newest) break;
                good = previous;
                terms = previousTerms;
            }
        }

        private static int Next(Entity owner)
        {
            int next = owner.GetIntProperty(Cursor);
            return next >= 0 && next < Capacity ? next : 0;
        }

        internal static void Remember(Entity traveler, Entity counter, string exchange,
            string itemName = null, bool buying = false, int units = 0, int drams = 0)
        {
            var zone = traveler?.SpatialZone;
            if (zone == null || !traveler.HasTag("Player") || counter == traveler
                || !WorldResourceActions.Nearby(traveler, counter, zone)) return;

            string name = counter.GetProperty("LocalPersonalName", counter.GetDisplayName());
            var (x, y, depth) = WorldMap.FromZoneID(zone.ZoneID);
            string place = "";
            if (x >= 0 && y >= 0)
            {
                string settlement = depth == 0 ? WorldLocationContext.For(zone)?.WorldMap?.GetPOI(x, y)?.Name : null;
                place = string.IsNullOrEmpty(settlement) ? $" · Map ({x}, {y})" : $" · {settlement} ({x}, {y})";
                if (depth > 0) place += $", depth {depth}";
            }
            int day = WorldClock.DayIndex(WorldClock.CurrentTick) + 1;
            if (!string.IsNullOrEmpty(itemName) && units > 0 && drams > 0)
            {
                string action = buying ? "Bought" : "Sold";
                string currency = drams == 1 ? "dram" : "drams";
                WritePrice(traveler, Good(itemName, buying),
                    $"{action} {units} for {drams} {currency} · {name}{place} · Day {day}");
            }
            int next = Next(traveler);
            traveler.Properties[Slot + next] = $"Day {day} · {name}{place}\n{exchange}";
            traveler.IntProperties[Cursor] = (next + 1) % Capacity;
        }

        public static IReadOnlyList<string> Read(Entity owner)
        {
            var receipts = new List<string>();
            if (owner == null) return receipts;
            int next = Next(owner);
            for (int age = 1; age <= Capacity; age++)
            {
                string receipt = owner.GetProperty(Slot + ((next + Capacity - age) % Capacity));
                if (!string.IsNullOrWhiteSpace(receipt)) receipts.Add(receipt);
            }
            return receipts;
        }

        public static AnnouncementDocument Journal(Entity owner)
        {
            var sections = new List<AnnouncementSection>();
            foreach (string receipt in Read(owner))
            {
                int split = receipt.IndexOf('\n');
                sections.Add(split > 0 ? new AnnouncementSection(receipt.Substring(0, split), receipt.Substring(split + 1))
                    : new AnnouncementSection("", receipt));
            }
            if (sections.Count == 0)
                sections.Add(new AnnouncementSection("", "Your purchases, sales, swaps and collected delivery payments will appear here."));
            return new AnnouncementDocument("Trade receipts", "ROUTE JOURNAL", sections);
        }
    }
}
