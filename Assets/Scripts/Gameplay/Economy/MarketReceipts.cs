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

        private static int Next(Entity owner)
        {
            int next = owner.GetIntProperty(Cursor);
            return next >= 0 && next < Capacity ? next : 0;
        }

        internal static void Remember(Entity traveler, Entity counter, string exchange)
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
            int day = WorldClock.CurrentTick / WorldClock.DayLengthTicks + 1;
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
