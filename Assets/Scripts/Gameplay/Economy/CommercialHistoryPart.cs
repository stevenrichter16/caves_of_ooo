using System;
using System.Globalization;
using System.Linq;

namespace CavesOfOoo.Core
{
    /// <summary>One monotonically numbered standing service at one counter.
    /// Only fully used receipts and refunded, detached bookings are reduced. Other work
    /// and missing deliveries keep their own identities and obligations.</summary>
    public sealed class CommercialHistoryPart : Part
    {
        public string Service, Purpose;
        public bool Back;
        public int Through = -1, Count, Cancellations, Units, Wages, Purchases, LastReceived = -1, LastUsed = -1;
        public string LastLot, LastWorker;
        public const int Recent = 8;

        int Serial(string id)
        {
            string prefix = Service + ".", end = Back ? ".home" : "";
            if (string.IsNullOrEmpty(Service) || string.IsNullOrEmpty(id)
                || id.Length <= prefix.Length + end.Length || !id.StartsWith(prefix, StringComparison.Ordinal)
                || !id.EndsWith(end, StringComparison.Ordinal)) return -1;
            string text = id.Substring(prefix.Length, id.Length - prefix.Length - end.Length);
            return int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out int tick)
                && tick >= 0 && text == tick.ToString(CultureInfo.InvariantCulture) ? tick : -1;
        }

        internal bool Closed(string id)
        {
            int serial = Serial(id);
            return serial >= 0 && serial <= Through;
        }

        internal void Reduce()
        {
            var counter = ParentEntity;
            var rows = counter.Parts.OfType<CommercialOrderPart>()
                .Where(row => row.Purpose == Purpose && row.ExternalBox == null && row.ForgeUntil < 0
                    && (row.Phase == CommercialPhase.Accepted && row.UsedAt >= row.ReceivedAt
                        && row.ReceivedAt >= 0 && !string.IsNullOrEmpty(row.ConsumedBy)
                        && row.Cargo?.HasPart<CommercialLotPart>() != true
                        || row.Phase == CommercialPhase.Canceled && row.CollectedAt < 0 && row.ReceivedAt < 0
                        && row.UsedAt < 0 && row.Cargo?.GetPart<CommercialLotPart>()?.OrderID != row.OrderID)
                    && row.Worker?.GetPart<JourneyPart>()?.WorkID != row.DutyID
                    && WorkEscrowPart.Find(counter, row.OrderID) == null && Serial(row.OrderID) > Through)
                .OrderBy(row => Serial(row.OrderID)).ToArray();
            for (int i = 0; i < rows.Length - Recent; i++)
            {
                var row = rows[i];
                int tick = Serial(row.OrderID);
                if (row.Phase == CommercialPhase.Canceled)
                {
                    if (tick <= Through || tick > WorldClock.CurrentTick || Cancellations == int.MaxValue) break;
                    Through = tick;
                    Cancellations++;
                    counter.RemovePart(row);
                    continue;
                }
                if (tick <= Through || tick > row.ReceivedAt || row.UsedAt > WorldClock.CurrentTick
                    || (long)Units + row.Units > int.MaxValue || (long)Purchases + row.Price > int.MaxValue
                    || (long)Wages + row.Wage > int.MaxValue || Count == int.MaxValue) break;
                Through = tick;
                Count++; Units += row.Units; Wages += row.Wage; Purchases += row.Price;
                LastReceived = row.ReceivedAt; LastUsed = row.UsedAt; LastLot = row.LotID; LastWorker = row.WorkerID;
                counter.RemovePart(row);
            }
        }

        internal static CommercialHistoryPart Ledger(Entity counter, string service, bool back)
            => counter?.Parts.OfType<CommercialHistoryPart>().FirstOrDefault(h => h.Service == service && h.Back == back);
    }
}
